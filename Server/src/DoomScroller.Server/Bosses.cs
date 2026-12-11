using System.Text.Json;
using System.Text.Json.Nodes;

namespace DoomScroller.Server;

public sealed record RegionDef(string Id, int Order, string[] CardIds, string BossId, string GateId, string GateTargetRegionId);

/// <summary>Static region data (Server/data/regions.json), read once. Empty when the file is absent.</summary>
public sealed class RegionCatalog
{
    readonly List<RegionDef> regions;
    public RegionCatalog(IEnumerable<RegionDef> defs) => regions = defs.OrderBy(r => r.Order).ToList();
    public static RegionCatalog Empty => new(Array.Empty<RegionDef>());

    public IReadOnlyList<RegionDef> All => regions;
    public RegionDef? Find(string id) => regions.FirstOrDefault(r => r.Id == id);
    /// <summary>Region with the lowest order: the one every new profile starts in.</summary>
    public RegionDef? First => regions.FirstOrDefault();
    public RegionDef? ByBoss(string bossId) => bossId.Length > 0 ? regions.FirstOrDefault(r => r.BossId == bossId) : null;
    public RegionDef? ByGate(string gateId) => gateId.Length > 0 ? regions.FirstOrDefault(r => r.GateId == gateId) : null;
    /// <summary>Regions an encounter belongs to (its cards, boss or gate); empty = unrestricted.</summary>
    public IEnumerable<RegionDef> Containing(string encounterId) =>
        regions.Where(r => r.CardIds.Contains(encounterId) || r.BossId == encounterId || r.GateId == encounterId);

    public static RegionCatalog LoadFile(string path)
    {
        if (!File.Exists(path)) return Empty;
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        static string Str(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        return new RegionCatalog(doc.RootElement.GetProperty("regions").EnumerateArray().Select(r => new RegionDef(
            r.GetProperty("id").GetString()!, r.GetProperty("order").GetInt32(),
            r.TryGetProperty("cardIds", out var c) ? c.EnumerateArray().Select(x => x.GetString()!).ToArray() : Array.Empty<string>(),
            Str(r, "bossId"), Str(r, "gateId"), Str(r, "gateTargetRegionId"))).ToArray());
    }
}

public sealed record BossFightInfo(int HpBefore, int HpAfter, int MaxHp, int TimesDefeated, bool GateOpened, string RegionUnlocked = "", string[]? UnlockedRegionIds = null);

/// <summary>
/// Server-owned boss/region state inside the profile JSON: "bossState" = { bosses: { id: { hp, lastUtcTicks, defeated } },
/// gatesOpen: [gateId] } plus the region unlock list (SaveData.unlockedRegionIds / currentRegionId). Pure functions
/// on the document; the caller commits.
/// </summary>
public static class RegionState
{
    public const string BossKey = "bossState", Unlocked = "unlockedRegionIds", Current = "currentRegionId";

    // ---- unlocked regions ----

    /// <summary>Makes the region fields valid: the order-1 region is always unlocked and the current region must be unlocked.</summary>
    public static void Normalize(JsonObject doc, RegionCatalog regions)
    {
        if (regions.First is not { } first) return;
        var list = (doc[Unlocked] as JsonArray)?.Select(n => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null)
            .Where(s => s is not null && regions.Find(s) is not null).Distinct().ToList() ?? new List<string?>();
        if (!list.Contains(first.Id)) list.Insert(0, first.Id);
        // An open gate means its boss was beaten: the target region is unlocked (backfills older profiles).
        foreach (var r in regions.All)
            if (r.GateId.Length > 0 && IsGateOpen(doc, r.GateId) && regions.Find(r.GateTargetRegionId) is { } t && !list.Contains(t.Id)) list.Add(t.Id);
        doc[Unlocked] = new JsonArray(list.Select(s => (JsonNode?)JsonValue.Create(s)).ToArray());
        var cur = doc[Current] is JsonValue c && c.TryGetValue<string>(out var cs) ? cs : null;
        if (cur is null || !list.Contains(cur)) doc[Current] = first.Id;
    }

    public static bool IsUnlocked(JsonObject doc, string regionId) =>
        (doc[Unlocked] as JsonArray)?.Any(n => n is JsonValue v && v.TryGetValue<string>(out var s) && s == regionId) == true;

    /// <summary>Copies the server-owned fields from the stored doc over an uploaded one.</summary>
    public static void KeepServerOwned(JsonObject incoming, JsonObject stored, RegionCatalog regions)
    {
        incoming.Remove(BossKey);
        if (stored[BossKey] is { } b) incoming[BossKey] = b.DeepClone();
        incoming.Remove(Unlocked);
        if (stored[Unlocked] is { } u) incoming[Unlocked] = u.DeepClone();
        Normalize(incoming, regions);
    }

    // ---- boss state ----

    static JsonObject Root(JsonObject doc) =>
        doc[BossKey] as JsonObject ?? (JsonObject)(doc[BossKey] = new JsonObject());
    static JsonObject Bosses(JsonObject doc) =>
        Root(doc)["bosses"] as JsonObject ?? (JsonObject)(Root(doc)["bosses"] = new JsonObject());
    static JsonArray Gates(JsonObject doc) =>
        Root(doc)["gatesOpen"] as JsonArray ?? (JsonArray)(Root(doc)["gatesOpen"] = new JsonArray());

    public static bool IsGateOpen(JsonObject doc, string gateId) =>
        (doc[BossKey]?["gatesOpen"] as JsonArray)?.Any(n => n is JsonValue v && v.TryGetValue<string>(out var s) && s == gateId) == true;

    public static int TimesDefeated(JsonObject doc, string bossId) =>
        ProfileService.ReadInt(doc[BossKey]?["bosses"]?[bossId] as JsonObject ?? new JsonObject(), "defeated");

    /// <summary>Remaining HP after crediting regen on the server clock (applied to the doc, capped at max). Full when never fought.</summary>
    public static int ApplyRegen(JsonObject doc, EncounterDef boss, DateTime now)
    {
        var max = boss.Health;
        if (doc[BossKey]?["bosses"]?[boss.Id] is not JsonObject st) return max;
        var hp = st.ContainsKey("hp") ? Math.Clamp(ProfileService.ReadInt(st, "hp"), 1, max) : max;
        var last = new DateTime(Math.Clamp(ProfileService.ReadLong(st, "lastUtcTicks"), 0, now.Ticks), DateTimeKind.Utc);
        var perHour = max * boss.BossHpRegenPercentPerHour / 100.0;
        if (hp >= max) last = now;
        else if (perHour > 0)
        {
            var gain = (long)Math.Floor((now - last).TotalHours * perHour + 1e-9);
            if (gain > 0)
            {
                // Spend only the time that paid for the HP granted; the remainder stays on the clock.
                hp = (int)Math.Min(max, hp + gain);
                last = hp >= max ? now : last + TimeSpan.FromHours(gain / perHour);
            }
        }
        st["hp"] = hp;
        st["lastUtcTicks"] = last.Ticks;
        return hp;
    }

    /// <summary>Records the fight: a win respawns the boss at full HP, +1 defeated, opens the region's gate; otherwise damage persists.</summary>
    public static BossFightInfo RecordFight(JsonObject doc, EncounterDef boss, RegionCatalog regions, int hpBefore, bool won, int finalEnemyHp, DateTime now)
    {
        var st = Bosses(doc)[boss.Id] as JsonObject ?? (JsonObject)(Bosses(doc)[boss.Id] = new JsonObject());
        var defeated = ProfileService.ReadInt(st, "defeated");
        var gateOpened = false;
        var unlockedNow = "";
        int hpAfter;
        if (won)
        {
            defeated++;
            hpAfter = boss.Health;
            var home = regions.ByBoss(boss.Id);
            gateOpened = OpenGate(doc, home);
            if (home is not null && regions.Find(home.GateTargetRegionId) is { } target && !IsUnlocked(doc, target.Id))
            {
                (doc[Unlocked] as JsonArray ?? (JsonArray)(doc[Unlocked] = new JsonArray())).Add(target.Id);
                unlockedNow = target.Id;
            }
        }
        else hpAfter = Math.Clamp(finalEnemyHp, 1, boss.Health);
        st["hp"] = hpAfter;
        st["lastUtcTicks"] = now.Ticks;
        st["defeated"] = defeated;
        var ids = (doc[Unlocked] as JsonArray)?.Select(n => n!.GetValue<string>()).ToArray() ?? Array.Empty<string>();
        return new BossFightInfo(hpBefore, hpAfter, boss.Health, defeated, gateOpened, unlockedNow, ids);
    }

    /// <summary>True only when this call newly opened it.</summary>
    public static bool OpenGate(JsonObject doc, RegionDef? region)
    {
        if (region is null || region.GateId.Length == 0 || IsGateOpen(doc, region.GateId)) return false;
        Gates(doc).Add(region.GateId);
        return true;
    }

    public static void SetBossHp(JsonObject doc, EncounterDef boss, int hp, DateTime now)
    {
        var st = Bosses(doc)[boss.Id] as JsonObject ?? (JsonObject)(Bosses(doc)[boss.Id] = new JsonObject());
        st["hp"] = Math.Clamp(hp, 1, boss.Health);
        st["lastUtcTicks"] = now.Ticks;
        if (!st.ContainsKey("defeated")) st["defeated"] = 0;
    }
}

public enum RegionStatus { Ok, BadRequest, NotFound, Conflict }

public sealed record GateResult(RegionStatus Status, string? Error = null, string? RegionId = null, int Order = 0, string[]? UnlockedRegionIds = null, int Revision = 0);

/// <summary>Region Gate travel (never unlocks) and dev-only boss debug operations.</summary>
public sealed class RegionService(IProfileStore profiles, EncounterCatalog encounters, RegionCatalog regions, TimeProvider time)
{
    public async Task<GateResult> EnterGateAsync(Guid playerId, string? gateId, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var row = await profiles.GetAsync(playerId, ct);
            if (row is null) return new(RegionStatus.BadRequest, "No profile; upload one first.");
            var src = string.IsNullOrEmpty(gateId) ? null : regions.ByGate(gateId);
            if (src is null) return new(RegionStatus.BadRequest, "Unknown region gate.");
            var doc = (JsonObject)JsonNode.Parse(row.Document)!;
            RegionState.Normalize(doc, regions);
            if (!RegionState.IsGateOpen(doc, src.GateId)) return new(RegionStatus.BadRequest, "Gate is not open yet.");
            var target = regions.Find(src.GateTargetRegionId);
            if (target is null) return new(RegionStatus.BadRequest, "Gate target region is not open yet.");

            if (!RegionState.IsUnlocked(doc, target.Id)) return new(RegionStatus.BadRequest, "Gate target region is not open yet.");
            doc[RegionState.Current] = target.Id;
            var json = doc.ToJsonString();
            var rev = json == row.Document ? row.Revision : await profiles.UpdateAsync(playerId, json, row.Revision, ct);
            if (rev is null) continue; // profile moved; re-read
            var unlocked = ((JsonArray)doc[RegionState.Unlocked]!).Select(n => n!.GetValue<string>()).ToArray();
            return new(RegionStatus.Ok, null, target.Id, target.Order, unlocked, rev.Value);
        }
        return new(RegionStatus.Conflict, "Profile changed; retry.");
    }

    /// <summary>Dev only. hp null with won=true is /debug/defeat-boss.</summary>
    public async Task<GateResult> DebugBossAsync(Guid playerId, string? bossId, int? hp, bool defeat, CancellationToken ct)
    {
        var boss = string.IsNullOrEmpty(bossId) ? null : encounters.Find(bossId);
        if (boss is null || !boss.IsBoss) return new(RegionStatus.BadRequest, "Unknown boss id.");
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var row = await profiles.GetAsync(playerId, ct);
            if (row is null) return new(RegionStatus.BadRequest, "No profile; upload one first.");
            var doc = (JsonObject)JsonNode.Parse(row.Document)!;
            var now = time.GetUtcNow().UtcDateTime;
            if (defeat) RegionState.RecordFight(doc, boss, regions, boss.Health, true, 0, now);
            else RegionState.SetBossHp(doc, boss, hp ?? boss.Health, now);
            var rev = await profiles.UpdateAsync(playerId, doc.ToJsonString(), row.Revision, ct);
            if (rev is not null) return new(RegionStatus.Ok, Revision: rev.Value);
        }
        return new(RegionStatus.Conflict, "Profile changed; retry.");
    }
}
