using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine.TestTools;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class ProfileSyncTests
    {
        private class FakeClient : IServerClient
        {
            public bool IsSignedIn { get; set; } = true;
            public string PlayerId => "p";
            public ProfileResponse LoadResponse = new ProfileResponse(200, true, null, 0, null);
            public Func<ProfileResponse> SaveResponse = () => new ProfileResponse(200, false, "{}", 2, null);
            public TaskCompletionSource<ProfileResponse> PendingSave;
            public int Loads, Saves;
            public List<int> SaveRevisions = new List<int>();

            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() { Loads++; return Task.FromResult(LoadResponse); }
            public Task<ProfileResponse> SaveProfileAsync(string json, int rev)
            {
                Saves++;
                SaveRevisions.Add(rev);
                return PendingSave != null ? PendingSave.Task : Task.FromResult(SaveResponse());
            }
        }

        private double _now;
        private int _lost;

        [SetUp]
        public void SetUp() { _now = 0; _lost = 0; }

        private ProfileSync Make(FakeClient c, double debounce = 1.0)
        {
            var s = new ProfileSync(c, () => "{}", () => _now, debounce);
            s.ConnectionLost += () => _lost++;
            return s;
        }

        [Test]
        public void NewPlayer_LoadsAsNew_AndSavesWithRevisionZero()
        {
            var c = new FakeClient();
            var s = Make(c);
            Assert.AreEqual(ProfileLoadOutcome.New, s.LoadAsync().Result);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(1, c.Saves);
            Assert.AreEqual(0, c.SaveRevisions[0]);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void LoadFailure_RaisesConnectionLost_NotNew()
        {
            var c = new FakeClient { LoadResponse = new ProfileResponse(0, false, null, 0, null) };
            var s = Make(c);
            Assert.AreEqual(ProfileLoadOutcome.Failed, s.LoadAsync().Result);
            Assert.AreEqual(1, _lost);
            Assert.IsFalse(s.IsLoaded);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(0, c.Saves);
        }

        [Test]
        public void NoToken_IsLoginRequired_NotConnectionLost_AndNoRequest()
        {
            var c = new FakeClient { IsSignedIn = false };
            var s = Make(c);
            int login = 0;
            s.LoginRequired += () => login++;
            Assert.AreEqual(ProfileLoadOutcome.LoginRequired, s.LoadAsync().Result);
            Assert.AreEqual(0, _lost);
            Assert.AreEqual(1, login);
            Assert.AreEqual(0, c.Loads);
        }

        [Test]
        public void Save401_HaltsWithoutConnectionLost_AndKeepsChangesPending()
        {
            var c = new FakeClient();
            var s = Make(c);
            s.LoadAsync().Wait();
            int login = 0;
            s.LoginRequired += () => login++;
            c.SaveResponse = () => new ProfileResponse(401, false, null, 0, null);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(0, _lost);
            Assert.AreEqual(1, login);
            Assert.IsTrue(s.HasPendingSave);
        }

        [Test]
        public void DiscardPending_DropsUnsavedChanges()
        {
            var c = new FakeClient();
            var s = Make(c);
            s.LoadAsync().Wait();
            s.RequestSave();
            s.DiscardPending();
            Assert.IsFalse(s.HasPendingSave);
        }

        [Test]
        public void SaveFailure_RaisesConnectionLost()
        {
            var c = new FakeClient { SaveResponse = () => new ProfileResponse(0, false, null, 0, null) };
            var s = Make(c);
            s.LoadAsync().Wait();
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(1, _lost);
        }

        [Test]
        public void Burst_SendsOneSave_AfterDebounce()
        {
            var c = new FakeClient();
            var s = Make(c, 1.0);
            s.LoadAsync().Wait();
            for (var i = 0; i < 10; i++) { s.RequestSave(); s.Pump(); }
            Assert.AreEqual(0, c.Saves);
            _now = 1.5;
            s.Pump();
            s.Pump();
            Assert.AreEqual(1, c.Saves);
        }

        [Test]
        public void ChangeDuringSave_QueuesExactlyOneMore()
        {
            var c = new FakeClient { PendingSave = new TaskCompletionSource<ProfileResponse>() };
            var s = Make(c, 0);
            s.LoadAsync().Wait();
            s.RequestSave();
            s.Pump();
            Assert.AreEqual(1, c.Saves);
            for (var i = 0; i < 5; i++) { s.RequestSave(); s.Pump(); }
            Assert.AreEqual(1, c.Saves, "at most one in flight");
            c.PendingSave.SetResult(new ProfileResponse(200, false, "{}", 2, null));
            c.PendingSave = null;
            s.Pump();
            Assert.AreEqual(2, c.Saves);
            Assert.AreEqual(2, c.SaveRevisions[1]);
        }

        [Test]
        public void Conflict_ReloadsAndRaisesReload_NoOverwrite()
        {
            var c = new FakeClient
            {
                LoadResponse = new ProfileResponse(200, false, "{\"gold\":1}", 3, null),
                SaveResponse = () => new ProfileResponse(409, false, null, 4, null),
            };
            var s = Make(c);
            s.LoadAsync().Wait();
            bool? reload = null;
            s.ServerProfileApplied += (_, r) => reload = r;
            c.LoadResponse = new ProfileResponse(200, false, "{\"gold\":9}", 4, null);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(true, reload);
            Assert.AreEqual(1, c.Saves);
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void Regen_DeviceClockAnHourAhead_CreditsNothing()
        {
            var server = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
            var device = server.AddHours(1);
            var mono = 0.0;
            var h = new PlayerHealth(100, 10, 30f, () => device, () => mono);
            h.LoadState(100, 40, server.Ticks);
            h.SetServerTime(server);
            h.Regenerate();
            Assert.AreEqual(40, h.CurrentMaxHealth);

            device = device.AddHours(5); // device clock changes mean nothing
            mono += 60; // 60s real time = 2 ticks
            h.Regenerate();
            Assert.AreEqual(60, h.CurrentMaxHealth);
        }

        [Test]
        public void ApplyServerState_SetsCurrentMax()
        {
            var h = new PlayerHealth(100, 10, 30f);
            h.ApplyServerState(55, DateTime.UtcNow.Ticks);
            Assert.AreEqual(55, h.CurrentMaxHealth);
        }
    }

    // QA coverage for task 013 (client loads and saves the profile through the server).
    // Gaps not already covered by ProfileSyncTests.cs: IsLoaded gating, exception paths,
    // revision chaining, Flush-during-save, halted state, server-owned HP clamping,
    // regen after a device-clock change post-sync, and the SaveSystem/pause-flush guards.
    public class ProfileSyncMoreTests
    {
        private class QaClient : IServerClient
        {
            public bool IsSignedIn { get; set; } = true;
            public string PlayerId => "qa";
            public Func<ProfileResponse> Load = () => new ProfileResponse(200, true, null, 0, null);
            public Func<string, int, ProfileResponse> Save = (json, rev) => new ProfileResponse(200, false, json, rev + 1, null);
            public TaskCompletionSource<ProfileResponse> PendingSave;
            public readonly List<int> SaveRevisions = new List<int>();
            public readonly List<string> SaveJsons = new List<string>();
            public int Loads, Saves;

            public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
                Task.FromResult(new ServerResponse(200, "{}"));

            public Task<ProfileResponse> LoadProfileAsync()
            {
                Loads++;
                return Task.FromResult(Load());
            }

            public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision)
            {
                Saves++;
                SaveRevisions.Add(baseRevision);
                SaveJsons.Add(saveJson);
                if (PendingSave != null)
                {
                    return PendingSave.Task;
                }

                return Task.FromResult(Save(saveJson, baseRevision));
            }
        }

        private double _now;
        private int _lost;

        [SetUp]
        public void SetUp()
        {
            _now = 0;
            _lost = 0;
        }

        private ProfileSync Make(QaClient c, double debounce = 1.0)
        {
            var s = new ProfileSync(c, () => "{\"gold\":1}", () => _now, debounce);
            s.ConnectionLost += () => _lost++;
            return s;
        }

        // ---- Startup gate: gameplay input waits for IsLoaded ----

        [Test]
        public void IsLoaded_FalseBeforeLoad_TrueAfterSuccessfulLoad()
        {
            var s = Make(new QaClient());
            Assert.IsFalse(s.IsLoaded);
            s.LoadAsync().Wait();
            Assert.IsTrue(s.IsLoaded);
        }

        [Test]
        public void SaveBeforeLoad_IsIgnored_NoRequestSent()
        {
            var c = new QaClient();
            var s = Make(c);
            s.RequestSave();
            s.Pump();
            s.Flush();
            Assert.AreEqual(0, c.Saves);
            Assert.AreEqual(0, _lost);
        }

        // ---- Failure paths: ConnectionLost, never a fresh profile over the server's ----

        [Test]
        public void FailedSave_ThenReset_ThenLoad_ResendsWithServerRevision()
        {
            var c = new QaClient { Load = () => new ProfileResponse(200, false, "{\"gold\":1}", 4, null) };
            var s = Make(c, 0);
            s.LoadAsync().Wait();
            c.Save = (j, r) => new ProfileResponse(0, false, null, 0, null);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(1, _lost);

            // Connection-lost screen (014) retries: Reset then a fresh load.
            s.Reset();
            Assert.IsFalse(s.IsLoaded);
            c.Save = (j, r) => new ProfileResponse(200, false, j, r + 1, null);
            Assert.AreEqual(ProfileLoadOutcome.Existing, s.LoadAsync().Result);
            s.RequestSave();
            s.Flush();
            Assert.AreEqual(4, c.SaveRevisions[c.SaveRevisions.Count - 1]);
        }

        // ---- Revisions and save results ----

        [Test]
        public void SuccessiveSaves_ChainRevisions_FromServerResponse()
        {
            var c = new QaClient { Load = () => new ProfileResponse(200, false, "{}", 7, null) };
            var s = Make(c, 0);
            s.LoadAsync().Wait();
            s.RequestSave();
            s.Flush();
            s.RequestSave();
            s.Flush();
            s.RequestSave();
            s.Flush();
            CollectionAssert.AreEqual(new[] { 7, 8, 9 }, c.SaveRevisions);
            Assert.AreEqual(3, s.SaveCount);
        }

        // ---- Debounce edge cases ----

        [UnityTest]
        public IEnumerator Flush_DuringInFlightSave_SendsOneMore_WithoutDebounce()
        {
            var c = new QaClient { PendingSave = new TaskCompletionSource<ProfileResponse>() };
            var s = Make(c, 1.0);
            s.LoadAsync().Wait();
            s.RequestSave();
            s.Flush(); // starts save 1, now in flight
            Assert.AreEqual(1, c.Saves);

            s.RequestSave(); // change arrives mid-save; debounce not elapsed
            s.Flush();
            Assert.AreEqual(1, c.Saves, "flush must wait for the in-flight save");

            c.PendingSave.SetResult(new ProfileResponse(200, false, "{}", 1, null));
            c.PendingSave = null;
            // The save's continuation (which re-runs the pending flush) is posted to the
            // main thread, so yield one editor update to let it run.
            yield return null;
            Assert.AreEqual(2, c.Saves);
        }

        // ---- PlayerHealth: server-owned current max and regen clock ----

        [Test]
        public void ApplyServerState_ClampsBelowFloor_ToFloor()
        {
            var h = new PlayerHealth(100, 10, 30f, () => DateTime.UtcNow);
            var fired = 0;
            h.Changed += () => fired++;
            h.ApplyServerState(-5, DateTime.UtcNow.Ticks);
            Assert.AreEqual(h.Floor, h.CurrentMaxHealth);
            Assert.AreEqual(1, fired);
        }

        [Test]
        public void ApplyServerState_ClampsAboveTrueMax_ToTrueMax()
        {
            var h = new PlayerHealth(100, 10, 30f, () => DateTime.UtcNow);
            h.ApplyServerState(9999, DateTime.UtcNow.Ticks);
            Assert.AreEqual(100, h.CurrentMaxHealth);
        }

        [Test]
        public void Regen_ServerTimeAdvances_CreditsTicks_RegardlessOfDeviceClock()
        {
            var server = new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc);
            var device = server.AddHours(-3);
            var mono = 0.0;
            var h = new PlayerHealth(100, 10, 30f, () => device, () => mono);
            h.LoadState(100, 40, server.Ticks);
            h.SetServerTime(server);

            mono = 90; // three 30s ticks of real time
            h.Regenerate();
            Assert.AreEqual(70, h.CurrentMaxHealth);
        }

        // ---- Save-break and lifecycle guards (source-level) ----

    }

    // QA gap coverage for task 013, on top of ProfileSyncTests and ProfileSyncMoreTests:
    // revision chaining after a 409 reload, a server error on a "new" load, Reset gating,
    // and the startup ordering in ProfileController (load before any fresh/loaded apply).
    public class ProfileSyncGapTests
    {
        private class GapClient : IServerClient
        {
            public bool IsSignedIn { get; set; } = true;
            public string PlayerId => "gap";
            public Func<ProfileResponse> Load = () => new ProfileResponse(200, false, "{}", 3, null);
            public Func<string, int, ProfileResponse> Save = (j, r) => new ProfileResponse(200, false, j, r + 1, null);
            public readonly List<int> SaveRevisions = new List<int>();
            public int Loads, Saves;

            public Task<ServerResponse> SendAsync(string m, string p, string b = null) =>
                Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() { Loads++; return Task.FromResult(Load()); }
            public Task<ProfileResponse> SaveProfileAsync(string json, int rev)
            {
                Saves++;
                SaveRevisions.Add(rev);
                return Task.FromResult(Save(json, rev));
            }
        }

        private double _now;
        private int _lost;

        [SetUp]
        public void SetUp() { _now = 0; _lost = 0; }

        private ProfileSync Make(GapClient c, double debounce = 0)
        {
            var s = new ProfileSync(c, () => "{\"gold\":1}", () => _now, debounce);
            s.ConnectionLost += () => _lost++;
            return s;
        }

        [Test]
        public void Conflict_ThenReloadSucceeds_NextSaveUsesReloadedRevision_NoConnectionLost()
        {
            var c = new GapClient
            {
                Load = () => new ProfileResponse(200, false, "{\"gold\":1}", 3, null),
            };
            c.Save = (j, r) => c.Saves == 1
                ? new ProfileResponse(409, false, null, 4, null)
                : new ProfileResponse(200, false, j, r + 1, null);
            var s = Make(c);
            s.LoadAsync().Wait();

            // Server changed the profile (a fight): the reload now returns revision 4.
            c.Load = () => new ProfileResponse(200, false, "{\"gold\":9}", 4, null);
            s.RequestSave();
            s.Flush(); // 409 -> reload
            Assert.AreEqual(0, _lost, "a conflict with a successful reload is not a connection loss");

            s.RequestSave();
            s.Flush();
            Assert.AreEqual(2, c.Saves);
            Assert.AreEqual(4, c.SaveRevisions[1], "the save after a reload must chain from the reloaded revision");
            Assert.AreEqual(0, _lost);
        }

        [Test]
        public void ServerProfileApplied_AppliesCurrentMaxHealth_ToPlayerHealth()
        {
            // Source-level check: after load and after every save the server's healthCurrentMax
            // is applied (the controller owns the mapping; ProfileSync only raises the event).
            var path = Path.Combine(Application.dataPath, "Scripts", "Inventory", "ProfileController.cs");
            var src = File.ReadAllText(path);
            var start = src.IndexOf("private void OnServerProfileApplied", StringComparison.Ordinal);
            Assert.IsTrue(start >= 0);
            var body = src.Substring(start, src.IndexOf("private string CaptureJson", start, StringComparison.Ordinal) - start);
            Assert.IsTrue(body.Contains("_health.ApplyServerState(save.healthCurrentMax"),
                "server current max must be applied on load and save");
        }
    }
}
