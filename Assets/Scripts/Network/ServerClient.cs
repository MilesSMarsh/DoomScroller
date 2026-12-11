using System;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using UnityEngine;

namespace DoomScroller.Network
{
    public class ServerClient : IServerClient
    {
        [Serializable] class AuthRequest { public string username; public string password; }
        [Serializable] class AuthResponse { public string playerId; public string token; public string username; }

        readonly IServerTransport transport;
        readonly IServerCredentialStore store;
        readonly string baseUrl;
        readonly TimeSpan timeout;

        public ServerClient(IServerTransport transport, IServerCredentialStore store, string baseUrl, TimeSpan timeout)
        {
            this.transport = transport;
            this.store = store;
            this.baseUrl = baseUrl.TrimEnd('/');
            this.timeout = timeout;
        }

        public bool IsSignedIn => !string.IsNullOrEmpty(store.Token);
        public string PlayerId => IsSignedIn ? store.PlayerId : null;
        public string Username => IsSignedIn ? store.Username : null;

        public event Action LoginRequired;

        public Task<AuthResult> RegisterAsync(string username, string password) => AuthAsync("/auth/register", username, password);
        public Task<AuthResult> LoginAsync(string username, string password) => AuthAsync("/auth/login", username, password);

        async Task<AuthResult> AuthAsync(string path, string username, string password)
        {
            var body = JsonUtility.ToJson(new AuthRequest { username = username, password = password });
            var res = await transport.SendAsync("POST", baseUrl + path, body, null, timeout);
            switch (res.Status)
            {
                case 409: return new AuthResult(AuthError.Taken);
                case 400: return new AuthResult(AuthError.Invalid);
                case 401: return new AuthResult(AuthError.WrongCredentials);
                case 429: return new AuthResult(AuthError.RateLimited);
            }
            if (!res.Ok) return new AuthResult(AuthError.Offline);
            AuthResponse parsed;
            try { parsed = JsonUtility.FromJson<AuthResponse>(res.Body); }
            catch (ArgumentException) { return new AuthResult(AuthError.Offline); }
            if (parsed == null || string.IsNullOrEmpty(parsed.token)) return new AuthResult(AuthError.Offline);
            var name = string.IsNullOrEmpty(parsed.username) ? username : parsed.username;
            store.Token = parsed.token;
            store.PlayerId = parsed.playerId;
            store.Username = name;
            return new AuthResult(AuthError.None, parsed.playerId, name);
        }

        public void Logout()
        {
            store.Token = null;
            store.PlayerId = null;
            store.Username = null;
        }

        public async Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null)
        {
            if (!IsSignedIn)
            {
                LoginRequired?.Invoke();
                return new ServerResponse(401, null);
            }
            var res = await transport.SendAsync(method, baseUrl + path, jsonBody, store.Token, timeout);
            if (res.Status == 401)
            {
                // Token rejected (expired or invalid): no silent retry, the player logs in again.
                store.Token = null;
                LoginRequired?.Invoke();
            }
            return res;
        }

        [Serializable]
        class ProfileEnvelope { public bool isNew; public int revision; public string serverTimeUtc; public string profile; }

        public async Task<ProfileResponse> LoadProfileAsync() =>
            ParseProfile(await SendAsync("GET", "/profile"));

        public async Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision) =>
            ParseProfile(await SendAsync("PUT", "/profile?revision=" + baseRevision, saveJson));

        static ProfileResponse ParseProfile(ServerResponse res)
        {
            if (res.Status == 0 || string.IsNullOrEmpty(res.Body)) return new ProfileResponse(res.Status, false, null, 0, null);
            ProfileEnvelope env;
            try { env = JsonUtility.FromJson<ProfileEnvelope>(res.Body); }
            catch (ArgumentException) { return new ProfileResponse(res.Ok ? 0 : res.Status, false, null, 0, null); }
            if (env == null) return new ProfileResponse(res.Ok ? 0 : res.Status, false, null, 0, null);
            var json = string.IsNullOrEmpty(env.profile) ? null : env.profile;
            return new ProfileResponse(res.Status, env.isNew, json, env.revision, env.serverTimeUtc);
        }

        [Serializable]
        class FightRequest { public string fightId; public string encounterId; public bool reviveArmed; }

        [Serializable]
        class FightEnvelope
        {
            public bool hasPending; public string fightId; public string encounterId; public int seed;
            public bool reviveFired; public int revision; public FightResult result; public string error;
            public int bossHpBefore; public int bossHpAfter; public int bossMaxHp; public int timesDefeated; public bool gateOpened;
            public string[] unlockedRegionIds;
        }

        public async Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed)
        {
            var body = JsonUtility.ToJson(new FightRequest { fightId = fightId, encounterId = encounterId, reviveArmed = reviveArmed });
            return ParseFight(await SendAsync("POST", "/fights", body));
        }

        public async Task<FightResponse> GetPendingFightAsync() => ParseFight(await SendAsync("GET", "/fights/pending"));

        public async Task<bool> AcknowledgeFightAsync(string fightId) =>
            (await SendAsync("POST", "/fights/" + Uri.EscapeDataString(fightId) + "/ack")).Ok;

        [Serializable] class GateRequest { public string gateEncounterId; }
        [Serializable] class BossDebugRequest { public string bossId; public int hp; }
        [Serializable]
        class GateEnvelope { public int revision; public string currentRegionId; public string[] unlockedRegionIds; public string error; }

        public async Task<GateResponse> EnterGateAsync(string gateEncounterId)
        {
            var res = await SendAsync("POST", "/regions/gate", JsonUtility.ToJson(new GateRequest { gateEncounterId = gateEncounterId }));
            GateEnvelope env = null;
            if (!string.IsNullOrEmpty(res.Body))
            {
                try { env = JsonUtility.FromJson<GateEnvelope>(res.Body); }
                catch (ArgumentException) { env = null; }
            }
            if (env == null) return new GateResponse(res.Status, null);
            return new GateResponse(res.Status, env.error, env.currentRegionId, env.unlockedRegionIds, env.revision);
        }

        public async Task<bool> DebugSetBossHpAsync(string bossId, int hp) =>
            (await SendAsync("POST", "/debug/set-boss-hp", JsonUtility.ToJson(new BossDebugRequest { bossId = bossId, hp = hp }))).Ok;

        public async Task<bool> DebugDefeatBossAsync(string bossId) =>
            (await SendAsync("POST", "/debug/defeat-boss", JsonUtility.ToJson(new BossDebugRequest { bossId = bossId }))).Ok;

        static FightResponse ParseFight(ServerResponse res)
        {
            if (res.Status == 0 || string.IsNullOrEmpty(res.Body)) return new FightResponse(res.Status, false, null, null, 0, false, 0, null, null);
            FightEnvelope env;
            try { env = JsonUtility.FromJson<FightEnvelope>(res.Body); }
            catch (ArgumentException) { env = null; }
            if (env == null) return new FightResponse(res.Ok ? 0 : res.Status, false, null, null, 0, false, 0, null, null);
            return new FightResponse(res.Status, env.hasPending, env.fightId, env.encounterId, env.seed, env.reviveFired,
                env.revision, env.hasPending ? env.result : null, env.error,
                env.bossHpBefore, env.bossHpAfter, env.bossMaxHp, env.timesDefeated, env.gateOpened, env.unlockedRegionIds);
        }

        public static ServerClient CreateDefault()
        {
            var settings = ServerSettings.Load();
            return new ServerClient(new UnityWebRequestTransport(), new PlayerPrefsCredentialStore(),
                settings.BaseUrl, TimeSpan.FromSeconds(settings.TimeoutSeconds));
        }
    }
}
