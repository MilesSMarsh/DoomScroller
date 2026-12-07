using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Npgsql;

namespace DoomScroller.Server;

public sealed record AccountRecord(Guid PlayerId, string Username, string PasswordHash);

public interface IAccountStore
{
    /// <summary>Creates a new player and its account in one transaction. Null if the normalized username is taken.</summary>
    Task<Guid?> CreateAsync(string username, string normalized, string passwordHash, CancellationToken ct);
    Task<AccountRecord?> FindAsync(string normalized, CancellationToken ct);
    Task<string?> GetUsernameAsync(Guid playerId, CancellationToken ct);
    Task UpdateHashAsync(Guid playerId, string passwordHash, CancellationToken ct);
}

public sealed class NpgsqlAccountStore(NpgsqlDataSource db) : IAccountStore
{
    public async Task<Guid?> CreateAsync(string username, string normalized, string passwordHash, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);
        try
        {
            await using (var p = new NpgsqlCommand("INSERT INTO players (id) VALUES ($1)", conn, tx))
            {
                p.Parameters.AddWithValue(id);
                await p.ExecuteNonQueryAsync(ct);
            }
            await using (var a = new NpgsqlCommand(
                "INSERT INTO accounts (player_id, username, username_normalized, password_hash) VALUES ($1, $2, $3, $4)", conn, tx))
            {
                a.Parameters.AddWithValue(id);
                a.Parameters.AddWithValue(username);
                a.Parameters.AddWithValue(normalized);
                a.Parameters.AddWithValue(passwordHash);
                await a.ExecuteNonQueryAsync(ct);
            }
            await tx.CommitAsync(ct);
            return id;
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return null; // transaction rolls back on dispose: no orphan player
        }
    }

    public async Task<AccountRecord?> FindAsync(string normalized, CancellationToken ct)
    {
        await using var cmd = db.CreateCommand("SELECT player_id, username, password_hash FROM accounts WHERE username_normalized = $1");
        cmd.Parameters.AddWithValue(normalized);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? new AccountRecord(r.GetGuid(0), r.GetString(1), r.GetString(2)) : null;
    }

    public async Task<string?> GetUsernameAsync(Guid playerId, CancellationToken ct)
    {
        await using var cmd = db.CreateCommand("SELECT username FROM accounts WHERE player_id = $1");
        cmd.Parameters.AddWithValue(playerId);
        return await cmd.ExecuteScalarAsync(ct) as string;
    }

    public async Task UpdateHashAsync(Guid playerId, string passwordHash, CancellationToken ct)
    {
        await using var cmd = db.CreateCommand("UPDATE accounts SET password_hash = $2 WHERE player_id = $1");
        cmd.Parameters.AddWithValue(playerId);
        cmd.Parameters.AddWithValue(passwordHash);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

public sealed class InMemoryAccountStore : IAccountStore
{
    readonly Dictionary<string, AccountRecord> byName = new();
    public Task<Guid?> CreateAsync(string username, string normalized, string passwordHash, CancellationToken ct)
    {
        lock (byName)
        {
            if (byName.ContainsKey(normalized)) return Task.FromResult<Guid?>(null);
            var id = Guid.NewGuid();
            byName[normalized] = new AccountRecord(id, username, passwordHash);
            return Task.FromResult<Guid?>(id);
        }
    }
    public Task<AccountRecord?> FindAsync(string normalized, CancellationToken ct)
    {
        lock (byName) return Task.FromResult(byName.GetValueOrDefault(normalized));
    }
    public Task<string?> GetUsernameAsync(Guid playerId, CancellationToken ct)
    {
        lock (byName) return Task.FromResult(byName.Values.FirstOrDefault(a => a.PlayerId == playerId)?.Username);
    }
    public Task UpdateHashAsync(Guid playerId, string passwordHash, CancellationToken ct)
    {
        lock (byName)
            foreach (var (k, a) in byName.ToList())
                if (a.PlayerId == playerId) byName[k] = a with { PasswordHash = passwordHash };
        return Task.CompletedTask;
    }
}

/// <summary>PBKDF2-SHA256 with a random salt. Format "v1.iterations.salt.hash" (base64). Never logged.</summary>
public sealed class PasswordService(int iterations)
{
    const int SaltBytes = 16, HashBytes = 32;
    // Verified against when the username is unknown, so both failures cost the same time.
    string? dummy;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltBytes);
        var h = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashBytes);
        return $"v1.{iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(h)}";
    }

    /// <summary>needsRehash is true when the stored cost differs from the configured one.</summary>
    public bool Verify(string password, string stored, out bool needsRehash)
    {
        needsRehash = false;
        var parts = stored.Split('.');
        if (parts.Length != 4 || parts[0] != "v1" || !int.TryParse(parts[1], out var iter) || iter < 1) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iter, HashAlgorithmName.SHA256, expected.Length);
            if (!CryptographicOperations.FixedTimeEquals(actual, expected)) return false;
            needsRehash = iter < iterations;
            return true;
        }
        catch (FormatException) { return false; }
    }

    public void BurnTime(string password) => Verify(password, dummy ??= Hash("dummy-password-for-timing"), out _);
}

/// <summary>Failed-login limiter per normalized username: Max failures inside Window blocks further attempts (429).</summary>
public sealed class LoginThrottle(int maxFailures, TimeSpan window, TimeProvider time)
{
    readonly Dictionary<string, List<DateTimeOffset>> failures = new();

    public bool IsBlocked(string key)
    {
        lock (failures)
        {
            if (!failures.TryGetValue(key, out var list)) return false;
            Prune(list);
            if (list.Count == 0) { failures.Remove(key); return false; }
            return list.Count >= maxFailures;
        }
    }

    public void RecordFailure(string key)
    {
        lock (failures)
        {
            if (failures.Count > 10000)
                foreach (var k in failures.Keys.ToList()) { Prune(failures[k]); if (failures[k].Count == 0) failures.Remove(k); }
            if (!failures.TryGetValue(key, out var list)) failures[key] = list = new();
            Prune(list);
            list.Add(time.GetUtcNow());
        }
    }

    public void Clear(string key) { lock (failures) failures.Remove(key); }

    void Prune(List<DateTimeOffset> list)
    {
        var cutoff = time.GetUtcNow() - window;
        list.RemoveAll(t => t <= cutoff);
    }
}

public static class AccountRules
{
    static readonly Regex UsernameRx = new("^[A-Za-z0-9_]{3,20}$", RegexOptions.Compiled);
    public static bool ValidUsername(string? u) => u is not null && UsernameRx.IsMatch(u);
    public static bool ValidPassword(string? p) => p is not null && p.Length is >= 8 and <= 128;
    public static string Normalize(string u) => u.ToLowerInvariant();
}

public sealed record AccountRequest(string? Username, string? Password);
