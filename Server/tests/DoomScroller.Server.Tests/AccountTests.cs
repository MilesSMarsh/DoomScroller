using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DoomScroller.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

public class AccountTests
{
    const string Key = "test-signing-key-0123456789abcdef";

    sealed class Env
    {
        public readonly InMemoryAccountStore Accounts = new();
        public readonly InMemoryProfileStore Profiles = new();
        readonly WebApplicationFactory<Program> factory;
        public Env(Dictionary<string, string>? settings = null, IAccountStore? accounts = null)
        {
            factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            {
                b.UseSetting("JWT_SIGNING_KEY", Key);
                b.UseSetting("AUTH_PBKDF2_ITERATIONS", "1000");
                b.UseSetting("AUTH_RATE_LIMIT_PER_MINUTE", "1000");
                foreach (var (k, v) in settings ?? new()) b.UseSetting(k, v);
                b.ConfigureServices(s =>
                {
                    s.Replace(ServiceDescriptor.Singleton<IPlayerStore>(new InMemoryPlayerStore()));
                    s.Replace(ServiceDescriptor.Singleton<IAccountStore>(accounts ?? Accounts));
                    s.Replace(ServiceDescriptor.Singleton<IProfileStore>(Profiles));
                });
            });
        }
        public HttpClient Client() => factory.CreateClient();
    }

    public static Task<HttpResponseMessage> Post(HttpClient c, string path, string? user, string? pass) =>
        c.PostAsJsonAsync(path, new { username = user, password = pass });

    static async Task<(Guid player, string token, string username)> Ok(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.Content.ReadFromJsonAsync<JsonElement>();
        return (j.GetProperty("playerId").GetGuid(), j.GetProperty("token").GetString()!, j.GetProperty("username").GetString()!);
    }

    static HttpClient Authed(HttpClient c, string token)
    {
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task Register_creates_player_with_fresh_profile_and_working_token()
    {
        var env = new Env();
        var (player, token, name) = await Ok(await Post(env.Client(), "/auth/register", "Hero_1", "password123"));
        Assert.Equal("Hero_1", name);
        var c = Authed(env.Client(), token);
        var me = await c.GetFromJsonAsync<JsonElement>("/auth/me");
        Assert.Equal(player, me.GetProperty("playerId").GetGuid());
        Assert.Equal("Hero_1", me.GetProperty("username").GetString());
        var prof = await c.GetFromJsonAsync<JsonElement>("/profile");
        Assert.True(prof.GetProperty("isNew").GetBoolean());
    }

    [Fact]
    public async Task Login_from_second_client_returns_same_player_and_profile_and_two_logins_save_in_turn()
    {
        var env = new Env();
        var (player, t1, _) = await Ok(await Post(env.Client(), "/auth/register", "hero", "password123"));
        var (player2, t2, name) = await Ok(await Post(env.Client(), "/auth/login", "HERO", "password123"));
        Assert.Equal(player, player2);
        Assert.Equal("hero", name);
        var a = Authed(env.Client(), t1);
        var b = Authed(env.Client(), t2);
        var doc = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixtures", "savedata_sample.json"));
        var put1 = await a.PutAsync("/profile", new StringContent(doc, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, put1.StatusCode);
        var seen = await b.GetFromJsonAsync<JsonElement>("/profile");
        Assert.False(seen.GetProperty("isNew").GetBoolean());
        var rev = seen.GetProperty("revision").GetInt32();
        Assert.Equal(HttpStatusCode.OK, (await b.PutAsync($"/profile?revision={rev}", new StringContent(doc, Encoding.UTF8, "application/json"))).StatusCode);
        // Device A still holds the old revision: stale save is a conflict.
        Assert.Equal(HttpStatusCode.Conflict, (await a.PutAsync($"/profile?revision={rev}", new StringContent(doc, Encoding.UTF8, "application/json"))).StatusCode);
    }

    [Fact]
    public async Task Duplicate_username_is_409_case_insensitive()
    {
        var env = new Env();
        Assert.Equal(HttpStatusCode.OK, (await Post(env.Client(), "/auth/register", "Hero", "password123")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Post(env.Client(), "/auth/register", "hERO", "password456")).StatusCode);
    }

    [Fact]
    public async Task Concurrent_registers_of_one_name_yield_one_account()
    {
        var env = new Env();
        var codes = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ => (await Post(env.Client(), "/auth/register", "racer", "password123")).StatusCode));
        Assert.Equal(1, codes.Count(c => c == HttpStatusCode.OK));
        Assert.Equal(7, codes.Count(c => c == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("ab", "password123")]
    [InlineData("abcdefghijklmnopqrstu", "password123")]
    [InlineData("bad name", "password123")]
    [InlineData("bad-name", "password123")]
    [InlineData("héro", "password123")]
    [InlineData(null, "password123")]
    [InlineData("okname", "short")]
    [InlineData("okname", null)]
    public async Task Invalid_register_is_400(string? user, string? pass) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(new Env().Client(), "/auth/register", user, pass)).StatusCode);

    [Fact]
    public async Task Password_longer_than_128_is_400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(new Env().Client(), "/auth/register", "okname", new string('x', 129))).StatusCode);

    [Fact]
    public async Task Wrong_password_and_unknown_user_give_identical_401()
    {
        var env = new Env();
        await Post(env.Client(), "/auth/register", "hero", "password123");
        var wrong = await Post(env.Client(), "/auth/login", "hero", "nope-nope-1");
        var unknown = await Post(env.Client(), "/auth/login", "ghost", "nope-nope-1");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(await wrong.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Login_failures_per_username_hit_429_then_other_users_unaffected()
    {
        var env = new Env(new() { ["AUTH_LOGIN_MAX_FAILURES"] = "3" });
        var c = env.Client();
        await Post(c, "/auth/register", "hero", "password123");
        for (var i = 0; i < 3; i++) Assert.Equal(HttpStatusCode.Unauthorized, (await Post(c, "/auth/login", "hero", "wrong-pass-1")).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await Post(c, "/auth/login", "hero", "password123")).StatusCode);
        await Post(c, "/auth/register", "other", "password123");
        Assert.Equal(HttpStatusCode.OK, (await Post(c, "/auth/login", "other", "password123")).StatusCode);
    }

    [Fact]
    public async Task Per_ip_rate_limit_returns_429()
    {
        var env = new Env(new() { ["AUTH_RATE_LIMIT_PER_MINUTE"] = "3" });
        var c = env.Client();
        for (var i = 0; i < 3; i++) await Post(c, "/auth/login", "ghost", "password123");
        Assert.Equal((HttpStatusCode)429, (await Post(c, "/auth/login", "ghost", "password123")).StatusCode);
        Assert.Equal((HttpStatusCode)429, (await Post(c, "/auth/register", "newbie", "password123")).StatusCode);
    }

    [Fact]
    public async Task Expired_token_is_401_on_profile()
    {
        var c = new Env().Client();
        var token = new TokenService(Key, TimeSpan.FromDays(30)).Issue(Guid.NewGuid(), DateTimeOffset.UtcNow.AddDays(-31));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Authed(c, token).GetAsync("/profile")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_sign_in_off_is_404_and_on_works()
    {
        var off = new Env(new() { ["AUTH_ALLOW_ANONYMOUS"] = "false" }).Client();
        Assert.Equal(HttpStatusCode.NotFound, (await off.PostAsJsonAsync("/auth/anonymous", new { installId = Guid.NewGuid() })).StatusCode);
        var on = new Env().Client();
        Assert.Equal(HttpStatusCode.OK, (await on.PostAsJsonAsync("/auth/anonymous", new { installId = Guid.NewGuid() })).StatusCode);
    }

    [Fact]
    public void Password_hash_verifies_and_flags_rehash_when_cost_rises()
    {
        var old = new PasswordService(1000).Hash("password123");
        var now = new PasswordService(2000);
        Assert.True(now.Verify("password123", old, out var rehash));
        Assert.True(rehash);
        Assert.False(now.Verify("password124", old, out _));
        Assert.DoesNotContain("password123", old);
        Assert.False(now.Verify("x", "garbage", out _));
    }

    [Fact]
    public async Task Login_rehashes_old_cost_hash()
    {
        var accounts = new InMemoryAccountStore();
        var oldHash = new PasswordService(1000).Hash("password123");
        await accounts.CreateAsync("hero", "hero", oldHash, default);
        var env = new Env(new() { ["AUTH_PBKDF2_ITERATIONS"] = "2000" }, accounts);
        Assert.Equal(HttpStatusCode.OK, (await Post(env.Client(), "/auth/login", "hero", "password123")).StatusCode);
        Assert.StartsWith("v1.2000.", (await accounts.FindAsync("hero", default))!.PasswordHash);
    }
}
