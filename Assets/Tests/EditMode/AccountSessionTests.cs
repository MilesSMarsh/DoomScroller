using System.Threading.Tasks;
using DoomScroller.Encounters;
using DoomScroller.Inventory;
using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    // Register/login/logout logic behind ProfileController, plus the mid-fight account guard.
    public class AccountSessionTests
    {
        class FakeClient : IServerClient
        {
            public bool IsSignedIn { get; set; }
            public string PlayerId { get; set; }
            public AuthResult NextAuth = new AuthResult(AuthError.None, "p1", "ann");
            public long SaveStatus = 200;
            public int LoadCount, LogoutCount, SaveCount;

            public Task<AuthResult> RegisterAsync(string u, string p) => Auth();
            public Task<AuthResult> LoginAsync(string u, string p) => Auth();
            Task<AuthResult> Auth()
            {
                if (NextAuth.Ok) { IsSignedIn = true; PlayerId = NextAuth.PlayerId; }
                return Task.FromResult(NextAuth);
            }
            public void Logout() { LogoutCount++; IsSignedIn = false; PlayerId = null; }
            public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
                Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync()
            {
                LoadCount++;
                return Task.FromResult(new ProfileResponse(200, false, "{}", 3, "2026-12-06T00:00:00Z"));
            }
            public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision)
            {
                SaveCount++;
                return Task.FromResult(new ProfileResponse(SaveStatus, false, saveJson, baseRevision + 1, "2026-12-06T00:00:00Z"));
            }
        }

        FakeClient _client;
        ProfileSync _sync;
        AccountSession _session;
        int _applied, _cleared, _loaded;

        [SetUp]
        public void SetUp()
        {
            _applied = _cleared = _loaded = 0;
            _client = new FakeClient();
            _sync = new ProfileSync(_client, () => "{}", () => 0.0, 1.0);
            _session = new AccountSession(_client, _sync, (o, k) => _applied++, () => _cleared++, () => _loaded++);
        }

        // Loads once so the sync counts as loaded and can save.
        void SignInAndLoad()
        {
            _client.IsSignedIn = true;
            _client.PlayerId = "p1";
            _session.RunStartupAsync().Wait();
        }

        [Test]
        public void Register_Success_LoggedIn_AndProfileLoaded()
        {
            var r = _session.RegisterAsync("ann", "pw").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(AccountState.LoggedIn, _session.State);
            Assert.AreEqual(1, _client.LoadCount);
            Assert.AreEqual(1, _applied);
            Assert.AreEqual(1, _loaded);
        }

        [Test]
        public void Login_Success_LoggedIn_AndProfileLoaded()
        {
            var r = _session.LoginAsync("ann", "pw").Result;
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(AccountState.LoggedIn, _session.State);
            Assert.AreEqual(1, _client.LoadCount);
        }

        [Test]
        public void Login_AuthError_StaysLoginRequired_NoProfileLoad()
        {
            _session.SetState(AccountState.LoginRequired);
            _client.NextAuth = new AuthResult(AuthError.WrongCredentials);
            var r = _session.LoginAsync("ann", "bad").Result;
            Assert.AreEqual(AuthError.WrongCredentials, r.Error);
            Assert.AreEqual(AccountState.LoginRequired, _session.State);
            Assert.AreEqual(0, _client.LoadCount);
            Assert.AreEqual(0, _loaded);
        }

        [Test]
        public void Register_AuthError_StaysLoginRequired()
        {
            _session.SetState(AccountState.LoginRequired);
            _client.NextAuth = new AuthResult(AuthError.Taken);
            var r = _session.RegisterAsync("ann", "pw").Result;
            Assert.AreEqual(AuthError.Taken, r.Error);
            Assert.AreEqual(AccountState.LoginRequired, _session.State);
            Assert.AreEqual(0, _client.LoadCount);
        }

        [Test]
        public void Logout_FlushFails_RefusesAndStaysLoggedIn()
        {
            SignInAndLoad();
            _sync.RequestSave();
            _client.SaveStatus = 0;
            Assert.IsFalse(_session.LogoutAsync().Result);
            Assert.AreEqual(0, _client.LogoutCount);
            Assert.AreEqual(AccountState.LoggedIn, _session.State);
            Assert.AreEqual(0, _cleared);
        }

        [Test]
        public void Logout_FlushesFirst_ThenClearsProfile_AndLoginRequired()
        {
            SignInAndLoad();
            _sync.RequestSave();
            Assert.IsTrue(_session.LogoutAsync().Result);
            Assert.AreEqual(1, _client.SaveCount);
            Assert.AreEqual(1, _client.LogoutCount);
            Assert.AreEqual(1, _cleared);
            Assert.AreEqual(AccountState.LoginRequired, _session.State);
            Assert.IsFalse(_sync.IsLoaded);
        }

        [Test]
        public void FightGuard_SamePlayer_Resumes_DifferentOrLoggedOut_Drops()
        {
            var g = new FightAccountGuard("p1");
            Assert.IsTrue(g.ShouldResume("p1"));
            Assert.IsFalse(g.ShouldResume("p2"));
            Assert.IsFalse(g.ShouldResume(null));
        }
    }
}
