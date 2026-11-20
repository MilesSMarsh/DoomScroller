using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DoomScroller.CombatCore;
using DoomScroller.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

// Task 018 gaps not pinned by AuthTests / ProfileTests / FightTests: every protected
// endpoint rejects a missing token (011), a commit bumps the revision by exactly one (016),
// client-sent fight stats are ignored (016), and the migrations create the tables the
// spec names (011, 012).
public class SliceGapTests
{
    static readonly EncounterDef Fixture = new("Fixture", "Enemy", 90, 14, 0.9f, new[] { new DamageMultiplierInput { damageType = 2, multiplier = 1.5f } });
    static readonly EncounterDef Weak = new("Weak", "Enemy", 1, 1, 1f, new DamageMultiplierInput[0]);
    static readonly EncounterDef Ambush = new("Ambush", "Ambush", 50, 5, 1f, new DamageMultiplierInput[0]);

    static JsonObject Profile(int trueMax = 60, int current = 60)
    {
        var doc = JsonNode.Parse("""
        {"itemPool":[
          {"category":1,"slotType":4,"powerValue":9,"attackSpeed":1.2,"isRanged":false,"damageType":2,
           "attributeScalingEntries":[{"attribute":0,"coefficient":0.5}],"abilities":[]},
          {"category":4,"potionEffect":1,"potionAmount":50}],
         "inventory":[0,1],"equipped":[{"slot":4,"itemIndex":0}],
         "reviveUpgrades":[],"attributeValues":[5,5,5,5],"gold":0,"autoConsumeRevivePotions":false}
        """)!.AsObject();
        doc["healthTrueMax"] = trueMax;
        doc["healthCurrentMax"] = current;
        doc["healthLastRegenUtcTicks"] = new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc).Ticks;
        return doc;
    }

    sealed class FixedSeed(int seed) : ISeedSource
    {
        public int Next() => seed;
    }

    sealed class Env
    {
        readonly WebApplicationFactory<Program> factory;
        public Env()
        {
            var players = new InMemoryPlayerStore();
            var profiles = new InMemoryProfileStore();
            var fights = new InMemoryFightStore(profiles);
            var catalog = new EncounterCatalog(new[] { Fixture, Weak, Ambush });
            factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseSetting("JWT_SIGNING_KEY", "test-signing-key-0123456789abcdef");
                b.ConfigureServices(s =>
                {
                    s.Replace(ServiceDescriptor.Singleton<IPlayerStore>(players));
                    s.Replace(ServiceDescriptor.Singleton<IProfileStore>(profiles));
                    s.Replace(ServiceDescriptor.Singleton<IFightStore>(fights));
                    s.Replace(ServiceDescriptor.Singleton<EncounterCatalog>(catalog));
                    s.Replace(ServiceDescriptor.Singleton<ISeedSource>(new FixedSeed(42)));
                });
            });
        }

        public HttpClient Anonymous() => factory.CreateClient();

        public async Task<HttpClient> Player(JsonObject? profile = null)
        {
            var c = factory.CreateClient();
            var res = await c.PostAsJsonAsync("/auth/anonymous", new { installId = Guid.NewGuid() });
            var j = await res.Content.ReadFromJsonAsync<JsonElement>();
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", j.GetProperty("token").GetString());
            if (profile != null)
            {
                (await c.PutAsync("/profile?revision=0",
                    new StringContent(profile.ToJsonString(), Encoding.UTF8, "application/json"))).EnsureSuccessStatusCode();
            }
            return c;
        }
    }

    static async Task<int> RevisionOf(HttpClient c)
    {
        var j = await c.GetFromJsonAsync<JsonElement>("/profile");
        return j.GetProperty("revision").GetInt32();
    }

    [Fact]
    public async Task Every_protected_endpoint_rejects_a_missing_token_with_401()
    {
        var anon = new Env().Anonymous();
        var id = Guid.NewGuid();
        var body = new StringContent("{}", Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/profile")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PutAsync("/profile?revision=0", body)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsJsonAsync("/fights", new { fightId = id, encounterId = "Fixture" })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/fights/pending")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.PostAsync($"/fights/{id}/ack", null)).StatusCode);
    }

    [Fact]
    public async Task Commit_bumps_profile_revision_by_exactly_one()
    {
        var c = await new Env().Player(Profile());
        var before = await RevisionOf(c);

        var post = await c.PostAsJsonAsync("/fights", new { fightId = Guid.NewGuid(), encounterId = "Fixture", reviveArmed = false });
        post.EnsureSuccessStatusCode();
        var j = await post.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(before + 1, j.GetProperty("revision").GetInt32());
        Assert.Equal(before + 1, await RevisionOf(c));
    }

    [Fact]
    public async Task Client_sent_fight_stats_are_ignored_and_the_server_builds_the_fight()
    {
        var plain = await new Env().Player(Profile(60, 60));
        var cheating = await new Env().Player(Profile(60, 60));

        var clean = await (await plain.PostAsJsonAsync("/fights",
            new { fightId = Guid.NewGuid(), encounterId = "Fixture", reviveArmed = false })).Content.ReadFromJsonAsync<JsonElement>();
        var padded = await (await cheating.PostAsJsonAsync("/fights", new
        {
            fightId = Guid.NewGuid(), encounterId = "Fixture", reviveArmed = false,
            startHp = 999, playerHp = 999, enemyMaxHp = 1, enemyAttackDamage = 0, healthCurrentMax = 999,
            healthTrueMax = 999, seed = 5, attackDamage = 999, outcome = "Win",
        })).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(clean.GetProperty("seed").GetInt32(), padded.GetProperty("seed").GetInt32());
        Assert.Equal(clean.GetProperty("result").ToString(), padded.GetProperty("result").ToString());
    }

    [Fact]
    public async Task Unknown_fight_id_format_is_400_and_profile_untouched()
    {
        var c = await new Env().Player(Profile());
        var before = await RevisionOf(c);
        var res = await c.PostAsync("/fights", new StringContent("{\"fightId\":\"not-a-guid\",\"encounterId\":\"Fixture\"}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(before, await RevisionOf(c));
    }

    // ---- migrations: the tables the spec names exist with the required keys ----

    static string Migration(string file, [CallerFilePath] string me = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(me)!, "..", "..", "src", "DoomScroller.Server", "Migrations", file));

    [Fact]
    public void Players_table_is_one_row_per_install_with_unique_install_id()
    {
        var sql = Migration("002_players.sql");
        Assert.Contains("CREATE TABLE IF NOT EXISTS players", sql);
        Assert.Contains("install_id uuid NOT NULL UNIQUE", sql);
    }

    [Fact]
    public void Fight_records_table_has_the_spec_columns_and_player_fight_key()
    {
        var sql = Migration("003_profiles_and_fights.sql");
        Assert.Contains("CREATE TABLE IF NOT EXISTS fight_records", sql);
        foreach (var column in new[] { "player_id uuid", "fight_id uuid", "encounter_id text", "seed bigint", "outcome text",
                     "revive_fired boolean", "result jsonb", "acknowledged boolean", "created_utc timestamptz" })
        {
            Assert.Contains(column, sql);
        }
        Assert.Contains("PRIMARY KEY (player_id, fight_id)", sql);
    }

    [Fact]
    public void Profiles_table_is_one_jsonb_document_with_revision_per_player()
    {
        var sql = Migration("003_profiles_and_fights.sql");
        Assert.Contains("player_id uuid PRIMARY KEY", sql);
        Assert.Contains("document jsonb NOT NULL", sql);
        Assert.Contains("revision integer NOT NULL", sql);
    }
}
