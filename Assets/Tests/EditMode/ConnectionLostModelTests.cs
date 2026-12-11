using System.Threading.Tasks;
using DoomScroller.UI;
using NUnit.Framework;
using DoomScroller.Inventory;
using DoomScroller.Network;
using System.Collections.Generic;
using System.IO;
using System;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class ConnectionLostModelTests
    {
        [Test]
        public void StartsHidden_LostShows()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => true);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
            m.OnConnectionLost();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_Success_Hides_AndPassesThroughConnecting()
        {
            var seen = new System.Collections.Generic.List<ConnectionLostState>();
            ConnectionLostModel m = null;
            m = new ConnectionLostModel(() => { seen.Add(m.State); return Task.CompletedTask; }, () => true);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            CollectionAssert.AreEqual(new[] { ConnectionLostState.Connecting }, seen);
            Assert.AreEqual(ConnectionLostState.Hidden, m.State);
        }

        [Test]
        public void Retry_Failure_ReturnsToLost()
        {
            var m = new ConnectionLostModel(() => Task.CompletedTask, () => false);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }

        [Test]
        public void Retry_Throwing_ReturnsToLost_AndIgnoredWhenHidden()
        {
            var calls = 0;
            var m = new ConnectionLostModel(() => { calls++; throw new System.Exception("x"); }, () => false);
            m.RetryAsync().Wait();
            Assert.AreEqual(0, calls);
            m.OnConnectionLost();
            m.RetryAsync().Wait();
            Assert.AreEqual(1, calls);
            Assert.AreEqual(ConnectionLostState.Lost, m.State);
        }
    }

    // QA coverage for task 014 (connection-lost overlay). ConnectionLostModelTests covers
    // the basic state transitions; this file adds the gaps: re-entrancy, mid-retry state,
    // event ordering, failure during a retry, and the ProfileSync retry path the overlay
    // drives (Reset + LoadAsync). Visual/input checks stay manual (see task 014).
    public class ConnectionLostMoreTests
    {
        private sealed class FakeClient : IServerClient
        {
            public bool IsSignedIn { get; set; } = true;
            public string PlayerId => "qa-014";
            public Func<ProfileResponse> Load = () => new ProfileResponse(200, false, "{}", 1, null);
            public Func<string, int, ProfileResponse> Save = (json, rev) => new ProfileResponse(200, false, json, rev + 1, null);
            public readonly List<string> SaveJsons = new List<string>();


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

    }
}
