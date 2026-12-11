using System.Text.Json.Nodes;
using DoomScroller.Server;
using Xunit;

public class AmbushGraceTests
{
    sealed class FakeTime(DateTimeOffset start) : TimeProvider
    {
        public DateTimeOffset Now = start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    readonly FakeTime time = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    readonly InMemoryProfileStore store = new();
    readonly Guid player = Guid.NewGuid();
    ProfileService Svc => new(store, new ProfileOptions(), time);

    long T(int minutesFromNow) => time.Now.UtcDateTime.AddMinutes(minutesFromNow).Ticks;

    static string Doc(int? life, int? cards, long? start)
    {
        var o = new JsonObject { ["healthTrueMax"] = 100, ["healthCurrentMax"] = 100 };
        if (life != null) o["lifetimeCardsShown"] = life;
        if (cards != null) o["sessionCardsShown"] = cards;
        if (start != null) o["sessionGraceStartedUtc"] = start;
        return o.ToJsonString();
    }

    async Task<JsonObject> Put(string body, int rev)
    {
        var r = await Svc.PutAsync(player, body, rev, default);
        Assert.Equal(ProfileStatus.Ok, r.Status);
        return (JsonObject)JsonNode.Parse(r.Document!)!;
    }

    [Fact]
    public async Task New_profile_starts_at_zero_with_no_session()
    {
        var d = await Put(Doc(99, 50, T(-5)), 0);
        Assert.Equal(0, (int)d["lifetimeCardsShown"]!);
        Assert.Equal(0, (int)d["sessionCardsShown"]!);
        Assert.False(d.ContainsKey("sessionGraceStartedUtc"));
    }

    [Fact]
    public async Task Lifetime_never_decreases_but_can_grow()
    {
        await Put(Doc(null, null, null), 0);
        Assert.Equal(40, (int)(await Put(Doc(40, 0, null), 1))["lifetimeCardsShown"]!);
        Assert.Equal(40, (int)(await Put(Doc(5, 0, null), 2))["lifetimeCardsShown"]!);
        Assert.Equal(41, (int)(await Put(Doc(41, 0, null), 3))["lifetimeCardsShown"]!);
    }

    [Fact]
    public async Task Old_profile_without_fields_counts_lifetime_as_30_and_accepts_session()
    {
        await store.CreateAsync(player, Doc(null, null, null), default);
        var d = await Put(Doc(2, 4, T(-3)), 1);
        Assert.Equal(30, (int)d["lifetimeCardsShown"]!);
        Assert.Equal(4, (int)d["sessionCardsShown"]!);
        Assert.Equal(T(-3), (long)d["sessionGraceStartedUtc"]!);
    }

    [Fact]
    public async Task First_upload_session_start_in_the_future_is_clamped_to_now()
    {
        await store.CreateAsync(player, Doc(null, null, null), default);
        var d = await Put(Doc(30, 0, T(500)), 1);
        Assert.Equal(T(0), (long)d["sessionGraceStartedUtc"]!);
    }

    async Task SeedSession(int cards, int startMinutes)
    {
        await Put(Doc(30, 0, null), 0);
        await Put(Doc(30, cards, T(startMinutes)), 1);
    }

    [Fact]
    public async Task Session_start_cannot_move_earlier_or_later_than_now()
    {
        await SeedSession(5, -30);
        var d = await Put(Doc(30, 5, T(-50)), 2);
        Assert.Equal(T(-30), (long)d["sessionGraceStartedUtc"]!);   // earlier -> stored
        d = await Put(Doc(30, 5, T(20)), 3);
        Assert.Equal(T(0), (long)d["sessionGraceStartedUtc"]!);      // later than now -> now
    }

    [Fact]
    public async Task Session_cards_cannot_decrease_within_the_hour()
    {
        await SeedSession(8, -30);
        Assert.Equal(8, (int)(await Put(Doc(30, 0, T(-30)), 2))["sessionCardsShown"]!);
        // A "new session" claimed at 59 minutes after the stored start is not honoured.
        var d = await Put(Doc(30, 0, T(-30 + 59)), 3);
        Assert.Equal(8, (int)d["sessionCardsShown"]!);
        Assert.Equal(T(0), (long)d["sessionGraceStartedUtc"]!);   // clamped to now, not a reset
    }

    [Fact]
    public async Task Session_can_restart_after_the_reset_minutes()
    {
        await SeedSession(8, -90);
        var d = await Put(Doc(30, 0, T(-30)), 2);   // exactly 60 min after stored start
        Assert.Equal(0, (int)d["sessionCardsShown"]!);
        Assert.Equal(T(-30), (long)d["sessionGraceStartedUtc"]!);
    }

    [Fact]
    public async Task Missing_session_fields_in_upload_keep_stored_values()
    {
        await SeedSession(8, -30);
        var d = await Put(Doc(null, null, null), 2);
        Assert.Equal(8, (int)d["sessionCardsShown"]!);
        Assert.Equal(T(-30), (long)d["sessionGraceStartedUtc"]!);
        Assert.Equal(30, (int)d["lifetimeCardsShown"]!);
    }
}
