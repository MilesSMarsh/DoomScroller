using System.Net;
using System.Net.Http.Json;
using DoomScroller.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

public class CorsTests
{
    const string Origins = "https://html-classic.itch.zone,https://*.itch.zone,https://*.itch.io";
    const string Itch = "https://html-classic.itch.zone";

    static HttpClient Client(string? origins = Origins) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("JWT_SIGNING_KEY", "test-signing-key-0123456789abcdef");
            if (origins != null) b.UseSetting("CORS_ALLOWED_ORIGINS", origins);
            b.ConfigureServices(s => s.Replace(ServiceDescriptor.Singleton<IPlayerStore>(new InMemoryPlayerStore())));
        }).CreateClient();

    static HttpRequestMessage Req(HttpMethod m, string path, string? origin)
    {
        var r = new HttpRequestMessage(m, path);
        if (origin != null) r.Headers.Add("Origin", origin);
        return r;
    }

    static string? Allow(HttpResponseMessage r) =>
        r.Headers.TryGetValues("Access-Control-Allow-Origin", out var v) ? v.Single() : null;

    static HttpRequestMessage Preflight(string origin)
    {
        var r = Req(HttpMethod.Options, "/profile", origin);
        r.Headers.Add("Access-Control-Request-Method", "PUT");
        r.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        return r;
    }

    [Theory]
    [InlineData(Itch)]
    [InlineData("https://abc123.itch.zone")]
    [InlineData("https://someone.itch.io")]
    public async Task Allowed_origin_is_echoed_on_health(string origin)
    {
        var res = await Client().SendAsync(Req(HttpMethod.Get, "/health", origin));
        Assert.Equal(origin, Allow(res));
    }

    [Fact]
    public async Task Allowed_origin_is_echoed_on_anonymous_auth_and_token_endpoint()
    {
        var c = Client();
        var post = Req(HttpMethod.Post, "/auth/anonymous", Itch);
        post.Content = JsonContent.Create(new { installId = Guid.NewGuid() });
        var res = await c.SendAsync(post);
        Assert.Equal(Itch, Allow(res));
        var me = await c.SendAsync(Req(HttpMethod.Get, "/auth/me", Itch)); // 401, still carries CORS
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(Itch, Allow(me));
    }

    [Fact]
    public async Task Preflight_from_allowed_origin_succeeds_without_token()
    {
        var res = await Client().SendAsync(Preflight(Itch));
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        Assert.Equal(Itch, Allow(res));
        Assert.Contains("PUT", string.Join(",", res.Headers.GetValues("Access-Control-Allow-Methods")));
        var h = string.Join(",", res.Headers.GetValues("Access-Control-Allow-Headers"));
        Assert.Contains("Authorization", h, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Content-Type", h, StringComparison.OrdinalIgnoreCase);
        Assert.False(res.Headers.Contains("Access-Control-Allow-Credentials"));
        Assert.True(int.Parse(res.Headers.GetValues("Access-Control-Max-Age").Single()) >= 600);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("https://itch.zone.evil.example")]
    [InlineData("https://evilitch.zone")]
    [InlineData("http://abc.itch.zone")]
    public async Task Disallowed_origin_gets_no_cors_headers(string origin)
    {
        var c = Client();
        Assert.Null(Allow(await c.SendAsync(Req(HttpMethod.Get, "/health", origin))));
        var pre = await c.SendAsync(Preflight(origin));
        Assert.Null(Allow(pre));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Unset_or_empty_config_allows_no_cross_origin(string? cfg)
    {
        var c = Client(cfg);
        Assert.Null(Allow(await c.SendAsync(Req(HttpMethod.Get, "/health", Itch))));
        Assert.Null(Allow(await c.SendAsync(Preflight(Itch))));
    }

    [Fact]
    public async Task Requests_without_origin_are_unaffected()
    {
        var res = await Client(null).GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Null(Allow(res));
    }
}
