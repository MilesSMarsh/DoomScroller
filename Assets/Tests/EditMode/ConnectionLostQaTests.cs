using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA coverage for task 014 (connection-lost overlay). ConnectionLostModelTests covers
    // the basic state transitions; this file adds the gaps: re-entrancy, mid-retry state,
    // event ordering, failure during a retry, and the ProfileSync retry path the overlay
    // drives (Reset + LoadAsync). Visual/input checks stay manual (see task 014).
    public class ConnectionLostQaTests
    {
        private sealed class FakeClient : IServerClient
        {
            public bool IsSignedIn { get; set; } = true;
            public string PlayerId => "qa-014";
            public Func<ProfileResponse> Load = () => new ProfileResponse(200, false, "{}", 1, null);
            public Func<string, int, ProfileResponse> Save = (json, rev) => new ProfileResponse(200, false, json, rev + 1, null);
            public readonly List<string> SaveJsons = new List<string>();

            public Task<bool> SignInAsync() => Task.FromResult(true);

            public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
                Task.FromResult(new ServerResponse(200, "{}"));

            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(Load());

            public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision)
            {
                SaveJsons.Add(saveJson);
                return Task.FromResult(Save(saveJson, baseRevision));
            }
        }

        private double _now;

        [SetUp]
        public void SetUp()
        {
            _now = 0;
        }

        // ---- ConnectionLostModel gaps ----

        [Test]
        public void OnConnectionLost_WhenAlreadyLost_RaisesNoExtraChanged()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => false);
            var events = 0;
            m.Changed += () => events++;
            m.OnConnectionLost();
            m.OnConnectionLost();
            Assert.AreEqual(1, events);
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void ChangedEvents_FireInOrder_LostConnectingHidden()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => true);
            var states = new List<ConnectionLostState>();
            m.Changed += () => states.Add(m.State);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            CollectionAssert.AreEqual(
                new[] { ConnectionLostState.Lost, ConnectionLostState.Connecting, ConnectionLostState.Hidden },
                states);
        }

        [Test]
        public void Retry_WhileConnecting_IsIgnored_NoSecondRetryStarted()
        {
            var calls = 0;
            ConnectionLostModel m = null;
            m = new ConnectionLostModel(() =>
            {
                calls++;
                // Second tap while the first retry is in flight.
                return m.RetryAsync();
            }, () => true);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(1, calls, "a tap during Connecting must not start another retry");
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        [Test]
        public void Retry_StaysConnecting_UntilRetryTaskCompletes()
        {
            var gate = new TaskCompletionSource<bool>();
            var m = new ConnectionLostModel(() => gate.Task, () => true);
            m.OnConnectionLost();
            var pending = m.RetryAsync();
            Assert.AreEqual(ConnectionLostState.Connecting, m.State, "spinner state while the retry is in flight");
            Assert.IsFalse(pending.IsCompleted);

            gate.SetResult(true);
            pending.Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        [Test]
        public void ConnectionLostRaisedDuringRetry_NeverLeavesModelStuckOnConnecting()
        {
            ConnectionLostModel m = null;
            m = new ConnectionLostModel(() =>
            {
                // ProfileSync raises ConnectionLost again when the retried load also fails.
                m.OnConnectionLost();
                return Task.CompletedTask;
            }, () => false);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_FromLost_WithProfileAlreadyLoaded_Hides()
        {
            // Save-failure case: the profile loaded earlier, so the overlay hides on success.
            var calls = 0;
            var m = new ConnectionLostModel(() => { calls++; return Task.CompletedTask; }, () => true);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        [Test]
        public void Hidden_ThenConnectionLostAgain_ReShowsOverlay()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => true);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
            m.OnConnectionLost();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_WhenHidden_DoesNotInvokeRetry_EvenIfLoaded()
        {
            var calls = 0;
            var m = new ConnectionLostModel(() => { calls++; return Task.CompletedTask; }, () => true);
            m.RetryAsync().Wait();
            Assert.AreEqual(0, calls);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        // ---- ProfileSync retry path (what ProfileController.RunStartupAsync drives) ----

        [Test]
        public void Retry_AfterLoadFailure_ServerBackUp_LoadsAndResumesSaves()
        {
            var c = new FakeClient { Load = () => new ProfileResponse(503, false, null, 0, null) };
            var lost = 0;
            var sync = new ProfileSync(c, () => "{\"gold\":1}", () => _now, 0);
            sync.ConnectionLost += () => lost++;

            sync.LoadAsync().Wait();
            Assert.IsFalse(sync.IsLoaded);
            Assert.AreEqual(1, lost);

            c.Load = () => new ProfileResponse(200, false, "{\"gold\":5}", 3, null);
            sync.Reset();
            var outcome = sync.LoadAsync().Result;
            Assert.AreEqual(ProfileLoadOutcome.Existing, outcome);
            Assert.IsTrue(sync.IsLoaded, "overlay hides on a successful retry");
            Assert.AreEqual("{\"gold\":5}", sync.LoadedProfile.Json);

            sync.RequestSave();
            sync.Pump();
            Assert.AreEqual(1, c.SaveJsons.Count, "saving resumes after a successful retry");
            Assert.AreEqual(1, lost, "no extra ConnectionLost on success");
        }

        [Test]
        public void Retry_AfterLoadFailure_ServerStillDown_StaysUnloaded_RaisesAgain()
        {
            var c = new FakeClient { Load = () => new ProfileResponse(503, false, null, 0, null) };
            var lost = 0;
            var sync = new ProfileSync(c, () => "{}", () => _now, 0);
            sync.ConnectionLost += () => lost++;

            sync.LoadAsync().Wait();
            sync.Reset();
            sync.LoadAsync().Wait();

            Assert.IsFalse(sync.IsLoaded);
            Assert.AreEqual(2, lost, "overlay stays up; each failed retry re-raises ConnectionLost");
        }

        [Test]
        public void Retry_AfterSaveFailure_ResendsUnsavedChange()
        {
            // Expected: the overlay's Retry re-runs the failed step (the save), so the
            // local change that failed to save is sent again once the server is back.
            // ProfileSync.Reset() currently clears the dirty flag, so the change is never
            // re-sent (ProfileController then applies the server copy over local state).
            var json = "{\"gold\":1}";
            var c = new FakeClient();
            var lost = 0;
            var sync = new ProfileSync(c, () => json, () => _now, 0);
            sync.ConnectionLost += () => lost++;
            sync.LoadAsync().Wait();

            json = "{\"gold\":2}";
            sync.RequestSave();
            c.Save = (_, __) => throw new Exception("socket reset");
            sync.Pump();
            Assert.AreEqual(1, lost);

            c.Save = (j, rev) => new ProfileResponse(200, false, j, rev + 1, null);
            sync.Reset();
            sync.LoadAsync().Wait();
            _now += 10;
            sync.Pump();

            Assert.AreEqual(2, c.SaveJsons.Count, "the failed save should be retried, not dropped");
            Assert.AreEqual("{\"gold\":2}", c.SaveJsons[c.SaveJsons.Count - 1]);
        }

        // ---- Source checks for the literal copy and input blocking in task 014 ----

        [Test]
        public void ConnectionLostView_SourceHasSpecCopyAndBlocksInput()
        {
            var path = Path.Combine(Application.dataPath, "Scripts", "UI", "ConnectionLostView.cs");
            var source = File.ReadAllText(path);
            StringAssert.Contains("Can't reach the server", source);
            StringAssert.Contains("Connecting...", source);
            StringAssert.Contains("Retry", source);
            StringAssert.Contains("raycastTarget = true", source, "full-screen overlay must swallow taps");
        }
    }
}
