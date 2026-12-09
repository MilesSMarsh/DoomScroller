using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class ServerClientTests
    {
        class FakeStore : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        class FakeTransport : IServerTransport
        {
            public readonly List<(string url, string token)> Calls = new List<(string, string)>();
            public Func<string, string, ServerResponse> Handler;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Calls.Add((url, token));
                return Task.FromResult(Handler(url, token));
            }
        }

        static ServerResponse AuthOk(string player = "p1", string token = "tok", string user = "Miles") =>
            new ServerResponse(200, "{\"playerId\":\"" + player + "\",\"token\":\"" + token + "\",\"username\":\"" + user + "\"}");

        static ServerClient Make(IServerTransport t, FakeStore s) =>
            new ServerClient(t, s, "http://x/", TimeSpan.FromSeconds(1));

        [Test]
        public void Login_PostsCredentials_AndStoresTokenPlayerAndUsername_NotPassword()
        {
            var store = new FakeStore { InstallId = "install-1" };
            string method = null, url = null, body = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { method = m; url = u; body = b; return AuthOk(); } };
            var c = Make(t, store);
            var r = c.LoginAsync("Miles", "hunter2hunter2").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("POST", method);
            Assert.AreEqual("http://x/auth/login", url);
            StringAssert.Contains("\"username\":\"Miles\"", body);
            StringAssert.Contains("\"password\":\"hunter2hunter2\"", body);
            Assert.AreEqual("tok", store.Token);
            Assert.AreEqual("p1", store.PlayerId);
            Assert.AreEqual("Miles", store.Username);
            Assert.AreEqual("install-1", store.InstallId, "install id is left alone");
            Assert.IsTrue(c.IsSignedIn);
            Assert.AreEqual("p1", c.PlayerId);
            Assert.AreEqual("Miles", c.Username);
        }

        [Test]
        public void Register_PostsToRegister_AndSignsIn()
        {
            var store = new FakeStore();
            var t = new FakeTransport { Handler = (u, k) => AuthOk("p2", "t2", "Neo") };
            var r = Make(t, store).RegisterAsync("Neo", "password123").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual("p2", r.PlayerId);
            Assert.AreEqual("Neo", r.Username);
            Assert.AreEqual("http://x/auth/register", t.Calls[0].url);
            Assert.IsNull(t.Calls[0].token, "no bearer on register");
        }

        [TestCase(409, AuthError.Taken)]
        [TestCase(400, AuthError.Invalid)]
        [TestCase(401, AuthError.WrongCredentials)]
        [TestCase(429, AuthError.RateLimited)]
        [TestCase(0, AuthError.Offline)]
        [TestCase(500, AuthError.Offline)]
        public void AuthErrors_MapFromStatus_AndStoreNothing(int status, AuthError expected)
        {
            var store = new FakeStore();
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(status, null) };
            var c = Make(t, store);
            Assert.AreEqual(expected, c.LoginAsync("a", "b").Result.Error);
            Assert.AreEqual(expected, c.RegisterAsync("a", "b").Result.Error);
            Assert.IsNull(store.Token);
            Assert.IsFalse(c.IsSignedIn);
        }

        [Test]
        public void Auth_OkButUnreadableOrTokenless_IsOffline()
        {
            var store = new FakeStore();
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "not json {") };
            Assert.AreEqual(AuthError.Offline, Make(t, store).LoginAsync("a", "b").Result.Error);
            t.Handler = (u, k) => new ServerResponse(200, "{\"playerId\":\"p1\"}");
            Assert.AreEqual(AuthError.Offline, Make(t, store).LoginAsync("a", "b").Result.Error);
            Assert.IsNull(store.Token);
        }

        [Test]
        public void FailedLogin_KeepsExistingToken()
        {
            var store = new FakeStore { Token = "existing", PlayerId = "p0", Username = "old" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(401, null) };
            Make(t, store).LoginAsync("a", "b").Wait();
            Assert.AreEqual("existing", store.Token);
        }

        [Test]
        public void Send_AttachesStoredToken()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{}") };
            var res = Make(t, store).SendAsync("GET", "/auth/me").Result;
            Assert.IsTrue(res.Ok);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual("stored", t.Calls[0].token);
            Assert.AreEqual("http://x/auth/me", t.Calls[0].url);
        }

        [Test]
        public void Send_Unauthorized_ClearsToken_RaisesLoginRequired_NoAnonymousCall_NoRetry()
        {
            var store = new FakeStore { Token = "stale", PlayerId = "p1", Username = "Miles" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(401, null) };
            var c = Make(t, store);
            int raised = 0;
            c.LoginRequired += () => raised++;
            var res = c.SendAsync("GET", "/auth/me").Result;
            Assert.AreEqual(401, res.Status);
            Assert.AreEqual(1, t.Calls.Count, "no re-sign-in, no retry");
            StringAssert.DoesNotContain("anonymous", t.Calls[0].url);
            Assert.IsNull(store.Token);
            Assert.IsFalse(c.IsSignedIn);
            Assert.IsNull(c.Username);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Send_WithNoToken_SendsNothing_AndRaisesLoginRequired()
        {
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{}") };
            var c = Make(t, new FakeStore());
            int raised = 0;
            c.LoginRequired += () => raised++;
            var res = c.SendAsync("GET", "/profile").Result;
            Assert.AreEqual(401, res.Status);
            Assert.AreEqual(0, t.Calls.Count);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void Send_NoResponse_IsStatusZero_KeepsTokenAndDoesNotRaiseLoginRequired()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(0, null) };
            var c = Make(t, store);
            bool raised = false;
            c.LoginRequired += () => raised = true;
            Assert.AreEqual(0, c.SendAsync("GET", "/auth/me").Result.Status);
            Assert.AreEqual("stored", store.Token);
            Assert.IsFalse(raised);
        }

        [Test]
        public void Send_ServerError_KeepsToken()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(500, null) };
            var res = Make(t, store).SendAsync("GET", "/auth/me").Result;
            Assert.AreEqual(500, res.Status);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual("stored", store.Token);
        }

        [Test]
        public void Logout_ClearsTokenPlayerAndUsername_KeepsInstallId()
        {
            var store = new FakeStore { InstallId = "i", Token = "t", PlayerId = "p", Username = "u" };
            var c = Make(new FakeTransport(), store);
            c.Logout();
            Assert.IsNull(store.Token);
            Assert.IsNull(store.PlayerId);
            Assert.IsNull(store.Username);
            Assert.AreEqual("i", store.InstallId);
            Assert.IsFalse(c.IsSignedIn);
            Assert.IsNull(c.PlayerId);
        }

        [Test]
        public void StoredToken_IsSignedIn_WithStoredPlayerAndUsername()
        {
            var c = Make(new FakeTransport(), new FakeStore { Token = "t", PlayerId = "p9", Username = "Zed" });
            Assert.IsTrue(c.IsSignedIn);
            Assert.AreEqual("p9", c.PlayerId);
            Assert.AreEqual("Zed", c.Username);
        }

        [Test]
        public void Client_UsesConfiguredBaseUrl_WithoutDoubleSlash()
        {
            var store = new FakeStore { Token = "stored" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{}") };
            new ServerClient(t, store, "http://example.test:9000//", TimeSpan.FromSeconds(1))
                .SendAsync("GET", "/auth/me").Wait();
            Assert.AreEqual("http://example.test:9000/auth/me", t.Calls[0].url);
        }

        class BodyCapturingTransport : IServerTransport
        {
            readonly Action<string> onBody;
            readonly Func<string, string, ServerResponse> handler;
            public BodyCapturingTransport(Action<string> onBody, Func<string, string, ServerResponse> handler)
            {
                this.onBody = onBody;
                this.handler = handler;
            }
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                onBody(body);
                return Task.FromResult(handler(url, token));
            }
        }

        [Test]
        public void LoadProfile_ParsesEnvelope_AndNewMarker()
        {
            var store = new FakeStore { Token = "t" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(200,
                "{\"isNew\":false,\"revision\":4,\"serverTimeUtc\":\"2026-11-13T12:00:00Z\",\"profile\":\"{\\\"gold\\\":5}\"}") };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.IsTrue(r.Ok);
            Assert.IsFalse(r.IsNew);
            Assert.AreEqual(4, r.Revision);
            Assert.AreEqual("{\"gold\":5}", r.Json);
            Assert.AreEqual("2026-11-13T12:00:00Z", r.ServerTimeUtc);
            Assert.AreEqual("http://x/profile", t.Calls[0].url);

            t.Handler = (u, k) => new ServerResponse(200, "{\"isNew\":true,\"revision\":0,\"serverTimeUtc\":\"x\",\"profile\":null}");
            var n = Make(t, store).LoadProfileAsync().Result;
            Assert.IsTrue(n.IsNew);
            Assert.IsNull(n.Json);
        }

        [Test]
        public void SaveProfile_SendsRevisionAndBody_AndReportsConflict()
        {
            var store = new FakeStore { Token = "t" };
            string sentMethod = null, sentBody = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { sentMethod = m; sentBody = b; return new ServerResponse(409, "{\"error\":\"Stale revision.\",\"revision\":7}"); } };
            var r = Make(t, store).SaveProfileAsync("{\"gold\":1}", 3).Result;
            Assert.AreEqual("PUT", sentMethod);
            Assert.AreEqual("{\"gold\":1}", sentBody);
            Assert.AreEqual("http://x/profile?revision=3", t.LastUrl);
            Assert.IsTrue(r.Conflict);
            Assert.AreEqual(7, r.Revision);
        }

        [Test]
        public void LoadProfile_NetworkFailure_IsStatusZero()
        {
            var store = new FakeStore { Token = "t" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(0, null) };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(0, r.Status);
        }

        const string FightBody = "{\"hasPending\":true,\"fightId\":\"f1\",\"encounterId\":\"Enemy_X\",\"seed\":42,\"reviveFired\":true,\"revision\":5," +
            "\"serverTimeUtc\":\"t\",\"result\":{\"outcome\":1,\"beats\":[{\"Actor\":0,\"IsRanged\":false,\"WasMiss\":false,\"DisplayDamage\":9,\"AbilityName\":null,\"IsDotTick\":false}]," +
            "\"reviveFired\":true,\"reviveBeatIndex\":0,\"finalPlayerHp\":0,\"finalEnemyHp\":3}}";

        [Test]
        public void CommitFight_PostsIdEncounterAndFlag_AndParsesResult()
        {
            var store = new FakeStore { Token = "t" };
            string sentMethod = null, sentBody = null;
            var t = new CapturingTransport { Handler = (m, u, b) => { sentMethod = m; sentBody = b; return new ServerResponse(200, FightBody); } };
            var r = Make(t, store).CommitFightAsync("f1", "Enemy_X", true).Result;
            Assert.AreEqual("POST", sentMethod);
            Assert.AreEqual("http://x/fights", t.LastUrl);
            StringAssert.Contains("\"fightId\":\"f1\"", sentBody);
            StringAssert.Contains("\"encounterId\":\"Enemy_X\"", sentBody);
            StringAssert.Contains("\"reviveArmed\":true", sentBody);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(5, r.Revision);
            Assert.AreEqual(42, r.Seed);
            Assert.IsTrue(r.ReviveFired);
            Assert.AreEqual(FightOutcome.Loss, r.Result.outcome);
            Assert.AreEqual(1, r.Result.beats.Length);
            Assert.AreEqual(9, r.Result.beats[0].DisplayDamage);
            Assert.AreEqual(3, r.Result.finalEnemyHp);
        }

        [Test]
        public void CommitFight_BadRequest_CarriesReason_AndNoResult()
        {
            var store = new FakeStore { Token = "t" };
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(400, "{\"error\":\"Unknown encounter id.\"}") };
            var r = Make(t, store).CommitFightAsync("f1", "nope", false).Result;
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(400, r.Status);
            Assert.AreEqual("Unknown encounter id.", r.Error);
            Assert.IsNull(r.Result);
        }

        [Test]
        public void CommitFight_NetworkFailure_IsStatusZero()
        {
            var t = new FakeTransport { Handler = (u, k) => new ServerResponse(0, null) };
            var r = Make(t, new FakeStore { Token = "t" }).CommitFightAsync("f1", "e", false).Result;
            Assert.AreEqual(0, r.Status);
            Assert.IsFalse(r.Ok);
        }

        [Test]
        public void GetPendingFight_ParsesPending_AndEmpty()
        {
            var store = new FakeStore { Token = "t" };
            var t = new CapturingTransport { Handler = (m, u, b) => new ServerResponse(200, FightBody) };
            var r = Make(t, store).GetPendingFightAsync().Result;
            Assert.AreEqual("http://x/fights/pending", t.LastUrl);
            Assert.IsTrue(r.HasPending);
            Assert.AreEqual("f1", r.FightId);
            Assert.AreEqual("Enemy_X", r.EncounterId);
            Assert.AreEqual(1, r.Result.beats.Length);

            var empty = new FakeTransport { Handler = (u, k) => new ServerResponse(200, "{\"hasPending\":false}") };
            var e = Make(empty, store).GetPendingFightAsync().Result;
            Assert.IsTrue(e.Ok);
            Assert.IsFalse(e.HasPending);
            Assert.IsNull(e.Result);
        }

        [Test]
        public void AcknowledgeFight_PostsToAckPath()
        {
            var t = new CapturingTransport { Handler = (m, u, b) => new ServerResponse(204, "") };
            Assert.IsTrue(Make(t, new FakeStore { Token = "t" }).AcknowledgeFightAsync("f1").Result);
            Assert.AreEqual("http://x/fights/f1/ack", t.LastUrl);
        }

        class CapturingTransport : IServerTransport
        {
            public Func<string, string, string, ServerResponse> Handler;
            public string LastUrl;
            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                LastUrl = url;
                return Task.FromResult(Handler(method, url, body));
            }
        }
    }
}
