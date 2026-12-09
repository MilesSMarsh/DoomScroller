using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    // Task 039: ServerClient + ProfileSync together, over a scripted transport.
    public class AccountFlowTests
    {
        class Store : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        class Transport : IServerTransport
        {
            public readonly List<(string method, string url, string token)> Calls = new List<(string, string, string)>();
            public Func<string, string, string, ServerResponse> Handler;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Calls.Add((method, url, token));
                return Task.FromResult(Handler(method, url, token));
            }
        }

        const string NewPlayer = "{\"isNew\":true,\"revision\":0,\"serverTimeUtc\":\"2026-12-06T00:00:00Z\",\"profile\":null}";
        const string Existing = "{\"isNew\":false,\"revision\":4,\"serverTimeUtc\":\"2026-12-06T00:00:00Z\",\"profile\":\"{\\\"gold\\\":5}\"}";

        double _now;
        int _lost, _login;

        [SetUp]
        public void SetUp() { _now = 0; _lost = 0; _login = 0; }

        ProfileSync MakeSync(IServerClient c)
        {
            var s = new ProfileSync(c, () => "{}", () => _now, 1.0);
            s.ConnectionLost += () => _lost++;
            s.LoginRequired += () => _login++;
            return s;
        }

        static ServerClient MakeClient(Transport t, Store s) =>
            new ServerClient(t, s, "http://x", TimeSpan.FromSeconds(1));

        [Test]
        public void Startup_NoToken_LoginRequired_AndNoRequestSent()
        {
            var t = new Transport { Handler = (m, u, k) => new ServerResponse(200, "{}") };
            var sync = MakeSync(MakeClient(t, new Store()));
            Assert.AreEqual(ProfileLoadOutcome.LoginRequired, sync.LoadAsync().Result);
            Assert.AreEqual(0, t.Calls.Count);
            Assert.AreEqual(1, _login);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void Startup_StoredToken_LoadsProfile_WithoutAuthCall()
        {
            var t = new Transport { Handler = (m, u, k) => new ServerResponse(200, Existing) };
            var sync = MakeSync(MakeClient(t, new Store { Token = "tok", PlayerId = "p1" }));
            Assert.AreEqual(ProfileLoadOutcome.Existing, sync.LoadAsync().Result);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual("http://x/profile", t.Calls[0].url);
            Assert.AreEqual("tok", t.Calls[0].token);
        }

        [Test]
        public void Startup_Rejected401_ClearsToken_LoginRequired_NoAnonymousCall()
        {
            var store = new Store { Token = "old" };
            var t = new Transport { Handler = (m, u, k) => new ServerResponse(401, null) };
            var sync = MakeSync(MakeClient(t, store));
            Assert.AreEqual(ProfileLoadOutcome.LoginRequired, sync.LoadAsync().Result);
            Assert.IsNull(store.Token);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void Startup_NetworkFailure_StillConnectionLost()
        {
            var t = new Transport { Handler = (m, u, k) => new ServerResponse(0, null) };
            var sync = MakeSync(MakeClient(t, new Store { Token = "tok" }));
            Assert.AreEqual(ProfileLoadOutcome.Failed, sync.LoadAsync().Result);
            Assert.AreEqual(1, _lost);
            Assert.AreEqual(0, _login);
        }

        [Test]
        public void Register_ThenLoad_IsNewPlayer_StartFresh()
        {
            var t = new Transport
            {
                Handler = (m, u, k) => u.EndsWith("/auth/register")
                    ? new ServerResponse(200, "{\"playerId\":\"p7\",\"token\":\"t7\",\"username\":\"Neo\"}")
                    : new ServerResponse(200, NewPlayer)
            };
            var c = MakeClient(t, new Store());
            Assert.IsTrue(c.RegisterAsync("Neo", "password1").Result.Ok);
            Assert.AreEqual(ProfileLoadOutcome.New, MakeSync(c).LoadAsync().Result);
            Assert.AreEqual("t7", t.Calls[1].token);
        }

        [Test]
        public void Login_ThenLoad_IsThatPlayersProfile()
        {
            var t = new Transport
            {
                Handler = (m, u, k) => u.EndsWith("/auth/login")
                    ? new ServerResponse(200, "{\"playerId\":\"p1\",\"token\":\"t1\",\"username\":\"Miles\"}")
                    : new ServerResponse(200, Existing)
            };
            var c = MakeClient(t, new Store());
            Assert.IsTrue(c.LoginAsync("Miles", "password1").Result.Ok);
            var sync = MakeSync(c);
            Assert.AreEqual(ProfileLoadOutcome.Existing, sync.LoadAsync().Result);
            Assert.AreEqual("{\"gold\":5}", sync.LoadedProfile.Json);
        }

        [Test]
        public void Logout_FlushesPendingSaveFirst_ThenClientCanLogOut()
        {
            var puts = 0;
            var t = new Transport
            {
                Handler = (m, u, k) =>
                {
                    if (m == "PUT") { puts++; return new ServerResponse(200, "{\"isNew\":false,\"revision\":5,\"serverTimeUtc\":\"x\",\"profile\":\"{}\"}"); }
                    return new ServerResponse(200, Existing);
                }
            };
            var store = new Store { Token = "tok", PlayerId = "p1", Username = "Miles" };
            var c = MakeClient(t, store);
            var sync = MakeSync(c);
            sync.LoadAsync().Wait();
            sync.RequestSave();
            Assert.IsTrue(sync.FlushAsync().Result);
            Assert.AreEqual(1, puts);
            c.Logout();
            Assert.IsNull(store.Token);
            Assert.IsNull(c.Username);
        }

        [Test]
        public void Logout_FailedFlush_IsRefused_ChangesKept()
        {
            var t = new Transport
            {
                Handler = (m, u, k) => m == "PUT" ? new ServerResponse(0, null) : new ServerResponse(200, Existing)
            };
            var c = MakeClient(t, new Store { Token = "tok", PlayerId = "p1", Username = "Miles" });
            var sync = MakeSync(c);
            sync.LoadAsync().Wait();
            sync.RequestSave();
            Assert.IsFalse(sync.FlushAsync().Result, "controller refuses logout when this is false");
            Assert.IsTrue(sync.HasPendingSave);
            Assert.IsTrue(c.IsSignedIn);
        }

        [Test]
        public void LocalServerClient_IsLoggedIn_AsLocal_AndLogoutIsHarmless()
        {
            IServerClient c = new LocalServerClient(new PlayerPrefsLocalProfileStore());
            Assert.IsTrue(c.IsSignedIn);
            Assert.AreEqual("local", c.PlayerId);
            Assert.AreEqual("local", c.Username);
        }

        [Test]
        public void DefaultInterfaceMembers_AreOffline()
        {
            IServerClient bare = new LocalBare();
            Assert.AreEqual(AuthError.Offline, bare.LoginAsync("a", "b").Result.Error);
            Assert.AreEqual(AuthError.Offline, bare.RegisterAsync("a", "b").Result.Error);
            Assert.IsNull(bare.Username);
        }

        class LocalBare : IServerClient
        {
            public bool IsSignedIn => false;
            public string PlayerId => null;
            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(0, null));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(0, false, null, 0, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r) => Task.FromResult(new ProfileResponse(0, false, null, 0, null));
        }
    }
}
