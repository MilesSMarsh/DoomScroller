using System.Text.Json.Nodes;
using DoomScroller.Server;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

/// <summary>
/// Runs the real Npgsql stores against a throwaway database (created, migrated and dropped per test class
/// instance) on the server named by env DS_TEST_PG (admin connection string, e.g. Host=postgres;Username=...;Password=...).
/// Without DS_TEST_PG these tests are skipped. Use `tools/run-server-tests.sh --postgres`.
/// </summary>
public sealed class PgFactAttribute : FactAttribute
{
    public PgFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DS_TEST_PG")))
            Skip = "DS_TEST_PG not set (run tools/run-server-tests.sh --postgres).";
    }
}

public sealed class PostgresStoreTests : IAsyncLifetime
{
    readonly string? admin = Environment.GetEnvironmentVariable("DS_TEST_PG");
    readonly string dbName = "ds_test_" + Guid.NewGuid().ToString("N");
    NpgsqlDataSource db = null!;
    NpgsqlProfileStore profiles = null!;
    NpgsqlFightStore fights = null!;

    public async Task InitializeAsync()
    {
        if (string.IsNullOrEmpty(admin)) return;
        await using (var a = NpgsqlDataSource.Create(admin))
        {
            await using var c = a.CreateCommand($"CREATE DATABASE \"{dbName}\"");
            await c.ExecuteNonQueryAsync();
        }
        db = NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(admin) { Database = dbName }.ConnectionString);
        await Migrator.RunAsync(db, NullLogger.Instance, CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrEmpty(admin)) return;
        await db.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var a = NpgsqlDataSource.Create(admin);
        await using var c = a.CreateCommand($"DROP DATABASE IF EXISTS \"{dbName}\" WITH (FORCE)");
        await c.ExecuteNonQueryAsync();
    }

    async Task<Guid> NewPlayer(Guid? installId = null)
    {
        var id = Guid.NewGuid();
        await using var c = db.CreateCommand("INSERT INTO players (id, install_id) VALUES ($1, $2)");
        c.Parameters.AddWithValue(id);
        c.Parameters.AddWithValue(installId ?? Guid.NewGuid());
        await c.ExecuteNonQueryAsync();
        return id;
    }

    void Init() { profiles = new NpgsqlProfileStore(db); fights = new NpgsqlFightStore(db); }

    static StoredFight Fight(Guid id) => new(id, "Enc", 1234567890123L, "Win", false, "{\"outcome\":\"Win\",\"events\":[1,2]}", false);

    async Task<long> Count(string table, Guid player)
    {
        await using var c = db.CreateCommand($"SELECT count(*) FROM {table} WHERE player_id = $1");
        c.Parameters.AddWithValue(player);
        return (long)(await c.ExecuteScalarAsync())!;
    }

    [PgFact]
    public async Task MigrationsApplyAndAreRerunnable()
    {
        await Migrator.RunAsync(db, NullLogger.Instance, CancellationToken.None);
        await using var c = db.CreateCommand("SELECT count(*) FROM migrations_applied");
        Assert.Equal(5L, (long)(await c.ExecuteScalarAsync())!);
    }

    [PgFact]
    public async Task Profile_JsonbRoundTrip_KeepsContentAndStartsAtRevision1()
    {
        Init();
        var p = await NewPlayer();
        Assert.Null(await profiles.GetAsync(p, default));
        Assert.True(await profiles.CreateAsync(p, "{\"gold\":77,\"itemPool\":[{\"a\":[1,2]}],\"name\":\"h\\u00e9\"}", default));
        var got = (await profiles.GetAsync(p, default))!;
        Assert.Equal(1, got.Revision);
        var j = JsonNode.Parse(got.Document)!;
        Assert.Equal(77, (int)j["gold"]!);
        Assert.Equal(2, (int)j["itemPool"]![0]!["a"]![1]!);
        Assert.Equal("hé", (string)j["name"]!);
    }

    [PgFact]
    public async Task Profile_SecondCreateIsRejected_AndKeepsOriginal()
    {
        Init();
        var p = await NewPlayer();
        Assert.True(await profiles.CreateAsync(p, "{\"gold\":1}", default));
        Assert.False(await profiles.CreateAsync(p, "{\"gold\":2}", default));
        Assert.Equal(1, (int)JsonNode.Parse((await profiles.GetAsync(p, default))!.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Profile_Update_BumpsRevision_StaleRevisionIsRejected()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        Assert.Equal(2, await profiles.UpdateAsync(p, "{\"gold\":2}", 1, default));
        Assert.Null(await profiles.UpdateAsync(p, "{\"gold\":99}", 1, default)); // stale -> 409 upstream
        var got = (await profiles.GetAsync(p, default))!;
        Assert.Equal(2, got.Revision);
        Assert.Equal(2, (int)JsonNode.Parse(got.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Profile_ConcurrentUpdatesWithSameRevision_ExactlyOneWins()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":0}", default);
        var results = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => profiles.UpdateAsync(p, $"{{\"gold\":{i}}}", 1, default)));
        Assert.Equal(1, results.Count(r => r is not null));
        Assert.Equal(2, (await profiles.GetAsync(p, default))!.Revision);
    }

    [PgFact]
    public async Task Players_InstallIdIsUnique()
    {
        var install = Guid.NewGuid();
        await NewPlayer(install);
        await Assert.ThrowsAsync<PostgresException>(() => NewPlayer(install));
    }

    [PgFact]
    public async Task Profile_RequiresExistingPlayer()
    {
        Init();
        await Assert.ThrowsAsync<PostgresException>(() => profiles.CreateAsync(Guid.NewGuid(), "{}", default));
    }

    [PgFact]
    public async Task Commit_WritesFightAndProfileTogether()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        var f = Fight(Guid.NewGuid());
        var (status, rev) = await fights.CommitAsync(p, f, "{\"gold\":2}", 1, default);
        Assert.Equal(CommitStatus.Committed, status);
        Assert.Equal(2, rev);
        var stored = (await fights.GetAsync(p, f.FightId, default))!;
        Assert.Equal(f.Seed, stored.Seed);
        Assert.Equal("Win", stored.Outcome);
        Assert.False(stored.Acknowledged);
        Assert.Equal(2, (int)JsonNode.Parse(stored.ResultJson)!["events"]![1]!);
        Assert.Equal(2, (int)JsonNode.Parse((await profiles.GetAsync(p, default))!.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Commit_StaleRevision_RollsBackFightRow_LeavesNeither()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        await profiles.UpdateAsync(p, "{\"gold\":5}", 1, default); // revision now 2
        var f = Fight(Guid.NewGuid());
        var (status, _) = await fights.CommitAsync(p, f, "{\"gold\":999}", 1, default);
        Assert.Equal(CommitStatus.Conflict, status);
        Assert.Null(await fights.GetAsync(p, f.FightId, default));
        Assert.Equal(0L, await Count("fight_records", p));
        var got = (await profiles.GetAsync(p, default))!;
        Assert.Equal(2, got.Revision);
        Assert.Equal(5, (int)JsonNode.Parse(got.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Commit_WithoutProfile_RollsBackFightRow()
    {
        Init();
        var p = await NewPlayer(); // player exists, profile does not
        var (status, _) = await fights.CommitAsync(p, Fight(Guid.NewGuid()), "{}", 1, default);
        Assert.Equal(CommitStatus.Conflict, status);
        Assert.Equal(0L, await Count("fight_records", p));
    }

    [PgFact]
    public async Task Commit_FailureMidTransaction_LeavesNeither()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        // Invalid JSON for the profile jsonb makes the second statement throw after the fight insert succeeded.
        await Assert.ThrowsAnyAsync<Exception>(() => fights.CommitAsync(p, Fight(Guid.NewGuid()), "{not json", 1, default));
        Assert.Equal(0L, await Count("fight_records", p));
        var got = (await profiles.GetAsync(p, default))!;
        Assert.Equal(1, got.Revision);
        Assert.Equal(1, (int)JsonNode.Parse(got.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Commit_DuplicateFightId_IsIdempotent_NoSecondRowOrProfileWrite()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        var f = Fight(Guid.NewGuid());
        await fights.CommitAsync(p, f, "{\"gold\":2}", 1, default);
        var (status, _) = await fights.CommitAsync(p, f with { Seed = 1, Outcome = "Loss" }, "{\"gold\":3}", 2, default);
        Assert.Equal(CommitStatus.Duplicate, status);
        Assert.Equal(1L, await Count("fight_records", p));
        var stored = (await fights.GetAsync(p, f.FightId, default))!;
        Assert.Equal(1234567890123L, stored.Seed); // original roll kept
        Assert.Equal("Win", stored.Outcome);
        var got = (await profiles.GetAsync(p, default))!;
        Assert.Equal(2, got.Revision);
        Assert.Equal(2, (int)JsonNode.Parse(got.Document)!["gold"]!);
    }

    [PgFact]
    public async Task Commit_StoresBossExtraJson()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{\"gold\":1}", default);
        var f = Fight(Guid.NewGuid()) with { ExtraJson = "{\"bossHpAfter\":7}" };
        await fights.CommitAsync(p, f, "{\"gold\":2}", 1, default);
        Assert.Equal(7, (int)JsonNode.Parse((await fights.GetAsync(p, f.FightId, default))!.ExtraJson!)!["bossHpAfter"]!);
        var plain = Fight(Guid.NewGuid());
        await fights.CommitAsync(p, plain, "{\"gold\":3}", 2, default);
        Assert.Null((await fights.GetAsync(p, plain.FightId, default))!.ExtraJson);
    }

    [PgFact]
    public async Task Commit_SameFightIdForDifferentPlayers_AreIndependent()
    {
        Init();
        var a = await NewPlayer(); var b = await NewPlayer();
        await profiles.CreateAsync(a, "{}", default); await profiles.CreateAsync(b, "{}", default);
        var id = Guid.NewGuid();
        Assert.Equal(CommitStatus.Committed, (await fights.CommitAsync(a, Fight(id), "{}", 1, default)).Item1);
        Assert.Equal(CommitStatus.Committed, (await fights.CommitAsync(b, Fight(id), "{}", 1, default)).Item1);
    }

    [PgFact]
    public async Task PendingAndAcknowledge_OldestFirst_AckClearsPending()
    {
        Init();
        var p = await NewPlayer();
        await profiles.CreateAsync(p, "{}", default);
        var f1 = Fight(Guid.NewGuid()); var f2 = Fight(Guid.NewGuid());
        await fights.CommitAsync(p, f1, "{}", 1, default);
        await fights.CommitAsync(p, f2, "{}", 2, default);
        Assert.Equal(f1.FightId, (await fights.PendingAsync(p, default))!.FightId);
        Assert.True(await fights.AcknowledgeAsync(p, f1.FightId, default));
        Assert.Equal(f2.FightId, (await fights.PendingAsync(p, default))!.FightId);
        Assert.True(await fights.AcknowledgeAsync(p, f2.FightId, default));
        Assert.Null(await fights.PendingAsync(p, default));
        Assert.False(await fights.AcknowledgeAsync(p, Guid.NewGuid(), default));
    }

    [PgFact]
    public async Task Accounts_RegisterCreatesPlayer_CaseInsensitiveUnique_AndConcurrentSafe()
    {
        var accounts = new NpgsqlAccountStore(db);
        var id = (await accounts.CreateAsync("Hero", "hero", "h", default))!.Value;
        Assert.Equal("Hero", await accounts.GetUsernameAsync(id, default));
        Assert.Equal(id, (await accounts.FindAsync("hero", default))!.PlayerId);
        Assert.Null(await accounts.CreateAsync("HERO", "hero", "h2", default));
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => accounts.CreateAsync("Racer", "racer", "h", default)));
        Assert.Equal(1, results.Count(r => r is not null));
        await using var c = db.CreateCommand("SELECT count(*) FROM players");
        Assert.Equal(2L, (long)(await c.ExecuteScalarAsync())!); // no orphan players from losers
        await accounts.UpdateHashAsync(id, "new", default);
        Assert.Equal("new", (await accounts.FindAsync("hero", default))!.PasswordHash);
    }

    [PgFact]
    public async Task Players_OldShapeRowsWithInstallIdStillLoad_AndAccountPlayersHaveNone()
    {
        Init();
        var old = await NewPlayer(Guid.NewGuid());
        Assert.True(await profiles.CreateAsync(old, "{\"gold\":1}", default));
        var acct = (await new NpgsqlAccountStore(db).CreateAsync("Newbie", "newbie", "h", default))!.Value;
        Assert.True(await profiles.CreateAsync(acct, "{\"gold\":2}", default));
        Assert.Equal(1, (int)JsonNode.Parse((await profiles.GetAsync(old, default))!.Document)!["gold"]!);
        await using var c = db.CreateCommand("SELECT install_id FROM players WHERE id = $1");
        c.Parameters.AddWithValue(acct);
        Assert.Equal(DBNull.Value, await c.ExecuteScalarAsync());
    }
}
