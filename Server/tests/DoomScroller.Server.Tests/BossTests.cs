using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoomScroller.CombatCore;
using DoomScroller.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

public class BossTests
{
    sealed class FakeTime(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    sealed class CountingSeed : ISeedSource
    {
        public int Calls;
        public int Next() => ++Calls;
    }

    static readonly DamageMultiplierInput[] None = new DamageMultiplierInput[0];
    // Region 1 boss: one hit kills it. Region 2 boss: unbeatable at this loadout, regenerates 1% of max per hour.
    static readonly EncounterDef Easy = new("BossEasy", "Boss", 1, 1, 1f, None, 0f);
    static readonly EncounterDef Hard = new("BossHard", "Boss", 1_000_000, 500, 1f, None, 1f);
    static readonly EncounterDef R1Enemy = new("R1Enemy", "Enemy", 1, 1, 1f, None);
    static readonly EncounterDef R2Enemy = new("R2Enemy", "Enemy", 1, 1, 1f, None);
    static readonly EncounterDef Free = new("Free", "Enemy", 1, 1, 1f, None);
    static EncounterCatalog Encounters => new(new[] { Easy, Hard, R1Enemy, R2Enemy, Free });
    static RegionCatalog Regions => new(new[]
    {
        new RegionDef("r1", 1, new[] { "R1Enemy" }, "BossEasy", "Gate1", "r2"),
        new RegionDef("r2", 2, new[] { "R2Enemy" }, "BossHard", "Gate2", "r9"), // r9 doesn't exist yet
    });

    static JsonObject Profile(params string[] unlocked)
    {
        var doc = JsonNode.Parse("""
        {"itemPool":[
          {"category":1,"slotType":4,"powerValue":9,"attackSpeed":1.2,"isRanged":false,"damageType":2,"attributeScalingEntries":[],"abilities":[]}],
         "inventory":[0],"equipped":[{"slot":4,"itemIndex":0}],"reviveUpgrades":[],"attributeValues":[5,5,5,5],"gold":1}
        """)!.AsObject();
        doc["healthTrueMax"] = 100;
        doc["healthCurrentMax"] = 100;
        doc["healthLastRegenUtcTicks"] = new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc).Ticks;
        if (unlocked.Length > 0)
        {
            doc["unlockedRegionIds"] = new JsonArray(unlocked.Select(u => (JsonNode)u).ToArray());
            doc["currentRegionId"] = unlocked[0];
        }
        return doc;
    }

    sealed class Rig
    {
        public readonly Guid Player = Guid.NewGuid();
        public readonly InMemoryProfileStore Profiles = new();
        public readonly InMemoryFightStore Fights;
        public readonly FakeTime Time = new(new DateTimeOffset(2026, 11, 13, 12, 0, 0, TimeSpan.Zero));
        public readonly FightService Service;
        public readonly RegionService Regs;
        public readonly ProfileService ProfileSvc;
        public Rig(JsonObject doc)
        {
            Fights = new InMemoryFightStore(Profiles);
            ProfileSvc = new ProfileService(Profiles, new ProfileOptions(), Time, Regions);
            Service = new FightService(Profiles, Fights, Encounters, new CountingSeed(), ProfileSvc, Regions, Time);
            Regs = new RegionService(Profiles, Encounters, Regions, Time);
            Profiles.CreateAsync(Player, doc.ToJsonString(), default).Wait();
        }
        public Task<FightOutcomeDto> Fight(string enc, Guid? id = null) =>
            Service.ResolveAsync(Player, (id ?? Guid.NewGuid()).ToString(), enc, false, default);
        public async Task<JsonObject> Doc() => (JsonObject)JsonNode.Parse((await Profiles.GetAsync(Player, default))!.Document)!;
        public static JsonObject Extra(FightOutcomeDto r) => (JsonObject)JsonNode.Parse(r.Fight!.ExtraJson!)!;
    }

    static int I(JsonObject o, string k) => o[k]!.GetValue<int>();

    [Fact]
    public async Task Damage_persists_across_attempts_and_regens_on_the_fake_clock()
    {
        var rig = new Rig(Profile("r1", "r2"));
        var a = await rig.Fight("BossHard");
        Assert.Equal("Loss", a.Fight!.Outcome);
        var ea = Rig.Extra(a);
        Assert.Equal(1_000_000, I(ea, "bossHpBefore"));
        Assert.Equal(1_000_000, I(ea, "bossMaxHp"));
        var after = I(ea, "bossHpAfter");
        Assert.InRange(after, 1, 999_999);

        var b = await rig.Fight("BossHard"); // no time passed: starts where the last one ended
        Assert.Equal(after, I(Rig.Extra(b), "bossHpBefore"));
        after = I(Rig.Extra(b), "bossHpAfter");
        Assert.True(after < 1_000_000);

        rig.Time.Now += TimeSpan.FromHours(3); // 1% of 1,000,000 per hour
        var c = await rig.Fight("BossHard");
        Assert.Equal(Math.Min(1_000_000, after + 30_000), I(Rig.Extra(c), "bossHpBefore"));

        rig.Time.Now += TimeSpan.FromDays(30); // capped at max
        Assert.Equal(1_000_000, I(Rig.Extra((await rig.Fight("BossHard"))), "bossHpBefore"));
    }

    [Fact]
    public async Task Loss_applies_the_defeat_penalty_and_starts_the_player_at_current_max()
    {
        var rig = new Rig(Profile("r1", "r2"));
        await rig.Fight("BossHard");
        Assert.Equal(90, I(await rig.Doc(), "healthCurrentMax")); // 10% of true max 100
    }

    [Fact]
    public async Task Win_respawns_at_full_counts_defeats_and_opens_the_gate_on_the_first_win_only()
    {
        var rig = new Rig(Profile());
        var first = await rig.Fight("BossEasy");
        Assert.Equal("Win", first.Fight!.Outcome);
        var e1 = Rig.Extra(first);
        Assert.Equal(1, I(e1, "timesDefeated"));
        Assert.Equal(1, I(e1, "bossHpAfter")); // full HP again
        Assert.True(e1["gateOpened"]!.GetValue<bool>());
        var doc = await rig.Doc(); // committed in the same transaction as the fight row
        Assert.True(RegionState.IsGateOpen(doc, "Gate1"));

        var second = Rig.Extra(await rig.Fight("BossEasy")); // still fightable
        Assert.Equal(2, I(second, "timesDefeated"));
        Assert.False(second["gateOpened"]!.GetValue<bool>());
        Assert.Equal(1, I(second, "bossHpBefore"));
    }

    [Fact]
    public async Task A_loss_does_not_open_the_gate()
    {
        var rig = new Rig(Profile("r1", "r2"));
        await rig.Fight("BossHard");
        Assert.False(RegionState.IsGateOpen(await rig.Doc(), "Gate2"));
        Assert.Equal(0, RegionState.TimesDefeated(await rig.Doc(), "BossHard"));
    }

    [Fact]
    public async Task Same_fight_id_replays_without_double_damage()
    {
        var rig = new Rig(Profile("r1", "r2"));
        var id = Guid.NewGuid();
        var a = await rig.Fight("BossHard", id);
        var docAfter = (await rig.Doc()).ToJsonString();
        var b = await rig.Fight("BossHard", id);
        Assert.Equal(a.Fight!.ExtraJson, b.Fight!.ExtraJson);
        Assert.Equal(a.Fight.Seed, b.Fight.Seed);
        Assert.Equal(docAfter, (await rig.Doc()).ToJsonString());
    }

    [Fact]
    public async Task Gate_endpoint_only_travels_after_the_boss_win_unlocked_the_target()
    {
        var rig = new Rig(Profile());
        await rig.Fight("BossEasy");
        var r = await rig.Regs.EnterGateAsync(rig.Player, "Gate1", default);
        Assert.Equal(RegionStatus.Ok, r.Status);
        Assert.Equal("r2", r.RegionId);
        var doc = await rig.Doc();
        Assert.Equal("r2", doc["currentRegionId"]!.GetValue<string>());
        Assert.True(RegionState.IsUnlocked(doc, "r2"));
        var rev = (await rig.Profiles.GetAsync(rig.Player, default))!.Revision;
        Assert.Equal(RegionStatus.Ok, (await rig.Regs.EnterGateAsync(rig.Player, "Gate1", default)).Status);
        Assert.Equal(2, ((JsonArray)(await rig.Doc())["unlockedRegionIds"]!).Count);
        Assert.True((await rig.Profiles.GetAsync(rig.Player, default))!.Revision >= rev);
    }

    [Fact]
    public async Task First_win_unlocks_next_region_keeps_current_and_later_wins_change_nothing()
    {
        var rig = new Rig(Profile());
        var first = Rig.Extra(await rig.Fight("BossEasy"));
        Assert.Equal("r2", first["regionUnlocked"]!.GetValue<string>());
        Assert.Equal(new[] { "r1", "r2" }, first["unlockedRegionIds"]!.AsArray().Select(n => n!.GetValue<string>()));
        var doc = await rig.Doc();
        Assert.True(RegionState.IsUnlocked(doc, "r2"));
        Assert.Equal("r1", doc["currentRegionId"]!.GetValue<string>());
        var second = Rig.Extra(await rig.Fight("BossEasy"));
        Assert.Equal("", second["regionUnlocked"]!.GetValue<string>());
        Assert.Equal(2, second["unlockedRegionIds"]!.AsArray().Count);
    }

    [Fact]
    public async Task Winning_a_boss_whose_target_region_does_not_exist_unlocks_nothing()
    {
        var rig = new Rig(Profile("r1", "r2"));
        await rig.Regs.DebugBossAsync(rig.Player, "BossHard", null, true, default);
        var doc = await rig.Doc();
        Assert.True(RegionState.IsGateOpen(doc, "Gate2"));
        Assert.Equal(new[] { "r1", "r2" }, doc["unlockedRegionIds"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    [Fact]
    public async Task Gate_entry_with_the_boss_unbeaten_is_refused_and_never_unlocks()
    {
        var rig = new Rig(Profile());
        var r = await rig.Regs.EnterGateAsync(rig.Player, "Gate1", default);
        Assert.Equal(RegionStatus.BadRequest, r.Status);
        Assert.Contains("not open yet", r.Error);
        Assert.False(RegionState.IsUnlocked(await rig.Doc(), "r2"));
    }

    [Fact]
    public void Normalize_backfills_unlock_for_open_gates()
    {
        var doc = Profile();
        doc["bossState"] = new JsonObject { ["gatesOpen"] = new JsonArray("Gate1", "Gate2") };
        RegionState.Normalize(doc, Regions);
        Assert.Equal(new[] { "r1", "r2" }, doc["unlockedRegionIds"]!.AsArray().Select(n => n!.GetValue<string>()));
    }

    [Fact]
    public async Task Gate_endpoint_refuses_closed_unknown_and_missing_target_leaving_the_profile_untouched()
    {
        var rig = new Rig(Profile("r1", "r2"));
        var before = await rig.Profiles.GetAsync(rig.Player, default);
        Assert.Equal(RegionStatus.BadRequest, (await rig.Regs.EnterGateAsync(rig.Player, "Gate1", default)).Status); // closed
        Assert.Equal(RegionStatus.BadRequest, (await rig.Regs.EnterGateAsync(rig.Player, "Nope", default)).Status);
        Assert.Equal(RegionStatus.BadRequest, (await rig.Regs.EnterGateAsync(rig.Player, null, default)).Status);
        // Open, but its target region (r9) doesn't exist yet.
        await rig.Regs.DebugBossAsync(rig.Player, "BossHard", null, true, default);
        var missing = await rig.Regs.EnterGateAsync(rig.Player, "Gate2", default);
        Assert.Equal(RegionStatus.BadRequest, missing.Status);
        Assert.Contains("not open yet", missing.Error);
        Assert.False(RegionState.IsUnlocked(await rig.Doc(), "r9"));
        Assert.NotNull(before);
    }

    [Fact]
    public async Task Fights_in_a_locked_region_are_refused_and_write_nothing()
    {
        var rig = new Rig(Profile());
        var before = (await rig.Profiles.GetAsync(rig.Player, default))!;
        var enemy = await rig.Fight("R2Enemy");
        Assert.Equal(FightStatus.BadRequest, enemy.Status);
        Assert.Equal(FightStatus.BadRequest, (await rig.Fight("BossHard")).Status);
        Assert.Equal(before.Revision, (await rig.Profiles.GetAsync(rig.Player, default))!.Revision); // profile untouched
        Assert.Null(await rig.Fights.PendingAsync(rig.Player, default));
        Assert.Equal(FightStatus.Ok, (await rig.Fight("R1Enemy")).Status);
        Assert.Equal(FightStatus.Ok, (await rig.Fight("Free")).Status); // in no region: unrestricted
    }

    [Fact]
    public async Task Upload_cannot_change_boss_state_gates_or_unlocked_regions()
    {
        var rig = new Rig(Profile("r1", "r2"));
        await rig.Fight("BossHard");
        var stored = await rig.Doc();
        var up = (JsonObject)stored.DeepClone();
        up["bossState"] = new JsonObject();
        up["unlockedRegionIds"] = new JsonArray("r1", "r2", "r3");
        up["currentRegionId"] = "r3";
        var row = (await rig.Profiles.GetAsync(rig.Player, default))!;
        var res = await rig.ProfileSvc.PutAsync(rig.Player, up.ToJsonString(), row.Revision, default);
        Assert.Equal(ProfileStatus.Ok, res.Status);
        var after = await rig.Doc();
        Assert.Equal(stored["bossState"]!.ToJsonString(), after["bossState"]!.ToJsonString());
        Assert.Equal(new[] { "r1", "r2" }, after["unlockedRegionIds"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal("r1", after["currentRegionId"]!.GetValue<string>()); // not unlocked -> reset to the order-1 region
    }

    [Fact]
    public async Task New_profile_starts_with_only_the_first_region_even_if_the_upload_claims_more()
    {
        var store = new InMemoryProfileStore();
        var svc = new ProfileService(store, new ProfileOptions(), new FakeTime(DateTimeOffset.UtcNow), Regions);
        var up = Profile("r1", "r2");
        up["currentRegionId"] = "r2";
        up["bossState"] = new JsonObject { ["gatesOpen"] = new JsonArray("Gate1") };
        var p = Guid.NewGuid();
        Assert.Equal(ProfileStatus.Ok, (await svc.PutAsync(p, up.ToJsonString(), 0, default)).Status);
        var doc = (JsonObject)JsonNode.Parse((await store.GetAsync(p, default))!.Document)!;
        Assert.Equal(new[] { "r1" }, doc["unlockedRegionIds"]!.AsArray().Select(n => n!.GetValue<string>()));
        Assert.Equal("r1", doc["currentRegionId"]!.GetValue<string>());
        Assert.Null(doc["bossState"]);
    }

    [Fact]
    public async Task Debug_set_boss_hp_and_defeat_boss_change_state()
    {
        var rig = new Rig(Profile("r1", "r2"));
        Assert.Equal(RegionStatus.Ok, (await rig.Regs.DebugBossAsync(rig.Player, "BossHard", 500, false, default)).Status);
        Assert.Equal(500, I(Rig.Extra(await rig.Fight("BossHard")), "bossHpBefore"));
        Assert.Equal(RegionStatus.BadRequest, (await rig.Regs.DebugBossAsync(rig.Player, "R1Enemy", 5, false, default)).Status);
    }

    // ---- HTTP: debug endpoints are 404 unless DEBUG_ENDPOINTS is on ----

    static async Task<HttpClient> HttpPlayer(bool debug, InMemoryProfileStore? profiles = null)
    {
        profiles ??= new InMemoryProfileStore();
        var fights = new InMemoryFightStore(profiles);
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("JWT_SIGNING_KEY", "test-signing-key-0123456789abcdef");
            if (debug) b.UseSetting("DEBUG_ENDPOINTS", "true");
            b.ConfigureServices(s =>
            {
                s.Replace(ServiceDescriptor.Singleton<IPlayerStore>(new InMemoryPlayerStore()));
                s.Replace(ServiceDescriptor.Singleton<IProfileStore>(profiles));
                s.Replace(ServiceDescriptor.Singleton<IFightStore>(fights));
                s.Replace(ServiceDescriptor.Singleton<EncounterCatalog>(Encounters));
                s.Replace(ServiceDescriptor.Singleton<RegionCatalog>(Regions));
            });
        });
        var c = factory.CreateClient();
        var j = await (await c.PostAsJsonAsync("/auth/anonymous", new { installId = Guid.NewGuid() })).Content.ReadFromJsonAsync<JsonElement>();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", j.GetProperty("token").GetString());
        (await c.PutAsync("/profile?revision=0", new StringContent(Profile().ToJsonString(), Encoding.UTF8, "application/json"))).EnsureSuccessStatusCode();
        return c;
    }

    [Fact]
    public async Task Debug_endpoints_are_404_when_the_flag_is_off()
    {
        var c = await HttpPlayer(debug: false);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/debug/defeat-boss", new { bossId = "BossEasy" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync("/debug/set-boss-hp", new { bossId = "BossEasy", hp = 1 })).StatusCode);
    }

    static string Src([System.Runtime.CompilerServices.CallerFilePath] string p = "") => p;

    [Fact]
    public void Prod_compose_does_not_enable_debug_endpoints()
    {
        var prod = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Src())!, "..", "..", "docker-compose.prod.yml"));
        Assert.DoesNotContain("DEBUG_ENDPOINTS: \"true\"", prod);
        Assert.DoesNotContain("DEBUG_ENDPOINTS: ${DEBUG_ENDPOINTS:-true}", prod);
    }

    [Fact]
    public async Task Http_debug_defeat_then_gate_flow_and_fight_response_fields()
    {
        var c = await HttpPlayer(debug: true);
        var gate = await c.PostAsJsonAsync("/regions/gate", new { gateEncounterId = "Gate1" });
        Assert.Equal(HttpStatusCode.BadRequest, gate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsJsonAsync("/debug/defeat-boss", new { bossId = "BossEasy" })).StatusCode);
        var ok = await c.PostAsJsonAsync("/regions/gate", new { gateEncounterId = "Gate1" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal("r2", (await ok.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("regionId").GetString());

        var f = await (await c.PostAsJsonAsync("/fights", new { fightId = Guid.NewGuid(), encounterId = "BossEasy" })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, f.GetProperty("timesDefeated").GetInt32()); // the debug defeat counted as one
        Assert.False(f.GetProperty("gateOpened").GetBoolean());
        Assert.Equal("", f.GetProperty("regionUnlocked").GetString());
        Assert.Equal(2, f.GetProperty("unlockedRegionIds").GetArrayLength());
        Assert.Equal(1, f.GetProperty("bossMaxHp").GetInt32());
        Assert.True(f.TryGetProperty("bossHpBefore", out _) && f.TryGetProperty("bossHpAfter", out _));
        var pending = await (await c.GetAsync("/fights/pending")).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, pending.GetProperty("timesDefeated").GetInt32());
    }
}
