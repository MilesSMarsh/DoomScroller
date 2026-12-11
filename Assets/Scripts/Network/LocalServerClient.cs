using System;
using System.Globalization;
using System.Threading.Tasks;
using DoomScroller.Progression;
using UnityEngine;

namespace DoomScroller.Network
{
    // Offline IServerClient for the browser build: no network, the profile lives in local
    // storage. Fights are not resolved here: CommitFight answers 400 so the existing
    // device fallback in CombatResolutionView resolves them (bosses too, with their HP kept
    // in the local profile; gate entry is applied locally by RegionGateService). Regen is credited by
    // PlayerHealth from healthLastRegenUtcTicks, so nothing extra is needed for time away.
    public sealed class LocalServerClient : IServerClient
    {
        public const string LocalPlayerId = "local";

        readonly ILocalProfileStore _store;
        readonly Func<DateTime> _utcNow;

        public LocalServerClient(ILocalProfileStore store, Func<DateTime> utcNow = null)
        {
            _store = store;
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public bool IsOffline => true;
        public bool IsSignedIn => true;
        public string PlayerId => LocalPlayerId;
        public string Username => LocalPlayerId;

        string NowIso => _utcNow().ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);

        public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
            Task.FromResult(new ServerResponse(200, ""));

        public Task<ProfileResponse> LoadProfileAsync()
        {
            string json = null;
            int revision = 0;
            try
            {
                json = _store.Json;
                revision = _store.Revision;
            }
            catch (Exception e) { Debug.LogWarning("[LocalServer] Read failed: " + e.Message); json = null; }

            if (string.IsNullOrEmpty(json))
                return Task.FromResult(new ProfileResponse(200, true, null, 0, NowIso));

            bool parsed;
            try { parsed = JsonUtility.FromJson<SaveData>(json) != null; }
            catch (Exception) { parsed = false; }
            if (!parsed)
            {
                Debug.LogWarning("[LocalServer] Stored profile is unreadable, starting new.");
                return Task.FromResult(new ProfileResponse(200, true, null, 0, NowIso));
            }

            return Task.FromResult(new ProfileResponse(200, false, json, revision, NowIso));
        }

        public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision)
        {
            int revision;
            try { revision = _store.Revision + 1; }
            catch (Exception) { revision = baseRevision + 1; }
            try { _store.Write(saveJson, revision); }
            catch (Exception e) { Debug.LogWarning("[LocalServer] Save failed: " + e.Message); }
            return Task.FromResult(new ProfileResponse(200, false, saveJson, revision, NowIso));
        }

        public Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed) =>
            Task.FromResult(new FightResponse(400, false, null, encounterId, 0, false, 0, null,
                "Offline: the fight resolves on the device."));

        public Task<FightResponse> GetPendingFightAsync() =>
            Task.FromResult(new FightResponse(200, false, null, null, 0, false, 0, null, null));

        public Task<bool> AcknowledgeFightAsync(string fightId) => Task.FromResult(true);
    }
}
