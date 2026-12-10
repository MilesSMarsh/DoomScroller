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
    // Acceptance coverage for task 014 (connection-lost overlay). Wires ConnectionLostModel
    // to a real ProfileSync the same way ConnectionLostView + ProfileController do, against
    // a scripted server that can be taken down and brought back. Visual checks and the
    // feed scroll-position check stay manual (listed in the task spec).
    public class ConnectionLostAcceptanceTests
    {
        private sealed class ScriptedClient : IServerClient
        {
            public bool ServerUp = true;
            public string ServerJson = "{\"gold\":1}";
            public int ServerRevision = 1;
            public readonly List<string> SavedJsons = new List<string>();

            public bool IsSignedIn => true;
            public string PlayerId => "qa-014-acceptance";

            public Task<ServerResponse> SendAsync(string method, string path, string jsonBody = null) =>
                Task.FromResult(new ServerResponse(ServerUp ? 200 : 503, "{}"));

            public Task<ProfileResponse> LoadProfileAsync() =>
                Task.FromResult(ServerUp
                    ? new ProfileResponse(200, false, ServerJson, ServerRevision, null)
                    : new ProfileResponse(503, false, null, 0, null));

            public Task<ProfileResponse> SaveProfileAsync(string saveJson, int baseRevision)
            {
                if (!ServerUp)
                {
                    return Task.FromResult(new ProfileResponse(503, false, null, 0, null));
                }

                SavedJsons.Add(saveJson);
                ServerJson = saveJson;
                ServerRevision = baseRevision + 1;
                return Task.FromResult(new ProfileResponse(200, false, saveJson, ServerRevision, null));
            }
        }

        // Mirrors ConnectionLostView.Build: the retry re-runs the failed step (here the same
        // Reset + LoadAsync that ProfileController.RunStartupAsync performs), and the overlay
        // is shown from ProfileSync.ConnectionLost.
        private static ConnectionLostModel Wire(ProfileSync sync)
        {
            ConnectionLostModel model = null;
            model = new ConnectionLostModel(async () =>
            {
                sync.Reset();
                await sync.LoadAsync();
            }, () => sync.IsLoaded);
            sync.ConnectionLost += model.OnConnectionLost;
            return model;
        }

        // ---- ProfileSync.HasPendingSave (drives ProfileController's keep-local retry) ----

        [Test]
        public void HasPendingSave_TracksDirtyAndSuccessfulSave()
        {
            var c = new ScriptedClient();
            var json = "{\"gold\":1}";
            var sync = new ProfileSync(c, () => json, () => 0, 0);
            Assert.IsFalse(sync.HasPendingSave, "fresh sync has nothing pending");

            sync.LoadAsync().Wait();
            Assert.IsFalse(sync.HasPendingSave, "a load alone leaves nothing pending");

            json = "{\"gold\":2}";
            sync.RequestSave();
            Assert.IsTrue(sync.HasPendingSave);

            sync.Pump();
            Assert.IsFalse(sync.HasPendingSave, "a saved change is no longer pending");
        }

        [Test]
        public void HasPendingSave_StaysTrueAfterFailedSave_AndAcrossReset()
        {
            var c = new ScriptedClient();
            var sync = new ProfileSync(c, () => "{\"gold\":2}", () => 0, 0);
            sync.LoadAsync().Wait();

            sync.RequestSave();
            c.ServerUp = false;
            sync.Pump();
            Assert.IsTrue(sync.HasPendingSave, "a failed save keeps the change pending");

            sync.Reset();
            Assert.IsTrue(sync.HasPendingSave, "Reset (overlay retry) must not drop the pending change");
        }

        [Test]
        public void HasPendingSave_FalseAfterStartupLoadFailure()
        {
            var c = new ScriptedClient { ServerUp = false };
            var sync = new ProfileSync(c, () => "{}", () => 0, 0);
            sync.LoadAsync().Wait();
            Assert.IsFalse(sync.IsLoaded);
            Assert.IsFalse(sync.HasPendingSave, "a failed startup load has no local change to keep");
        }

        [Test]
        public void RequestSave_WhileNotLoaded_IsNotQueued()
        {
            var c = new ScriptedClient { ServerUp = false };
            var sync = new ProfileSync(c, () => "{}", () => 0, 0);
            sync.LoadAsync().Wait();

            sync.RequestSave();
            sync.Pump();
            Assert.IsFalse(sync.HasPendingSave);
            Assert.AreEqual(0, c.SavedJsons.Count);
        }

        // ---- End-to-end overlay flows against a scripted server ----

        [Test]
        public void StartupLoadFailure_ShowsOverlay_RetryWhileDown_StaysLost_RetryWhenUp_Hides()
        {
            var c = new ScriptedClient { ServerUp = false };
            var sync = new ProfileSync(c, () => "{\"gold\":1}", () => 0, 0);
            var model = Wire(sync);
            var lostEvents = 0;
            model.Changed += () => { if (model.State == ConnectionLostState.Lost) lostEvents++; };

            sync.LoadAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, model.State, "overlay appears when startup load fails");

            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, model.State, "still blocked while the server is down");
            Assert.IsFalse(sync.IsLoaded);

            c.ServerUp = true;
            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, model.State, "overlay hides once the retry succeeds");
            Assert.IsTrue(sync.IsLoaded);
            Assert.AreEqual("{\"gold\":1}", sync.LoadedProfile.Json);
            Assert.GreaterOrEqual(lostEvents, 2, "Lost was shown on the first failure and again on the failed retry");
        }

        [Test]
        public void SaveFailure_ShowsOverlay_KeepsChange_RetryResendsLocalState()
        {
            var c = new ScriptedClient();
            var json = "{\"gold\":1}";
            var sync = new ProfileSync(c, () => json, () => 0, 0);
            var model = Wire(sync);
            sync.LoadAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, model.State);

            json = "{\"gold\":2}";
            sync.RequestSave();
            c.ServerUp = false;
            sync.Pump();
            Assert.AreEqual(ConnectionLostState.Lost, model.State, "a failed save raises the overlay");
            Assert.AreEqual(0, c.SavedJsons.Count);

            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, model.State, "still blocked while the server is down");
            Assert.IsTrue(sync.HasPendingSave);

            c.ServerUp = true;
            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, model.State);
            Assert.IsTrue(sync.HasPendingSave, "the unsaved change survives the retry");

            sync.Pump();
            Assert.AreEqual(1, c.SavedJsons.Count, "the unsaved change is sent after the retry");
            Assert.AreEqual("{\"gold\":2}", c.SavedJsons[0]);
            Assert.IsFalse(sync.HasPendingSave);
        }

        [Test]
        public void ConnectionLostDuringRetrySave_StaysLost_NotStuckOnConnecting()
        {
            var c = new ScriptedClient();
            var json = "{\"gold\":1}";
            var sync = new ProfileSync(c, () => json, () => 0, 0);
            var model = Wire(sync);
            sync.LoadAsync().Wait();

            json = "{\"gold\":3}";
            sync.RequestSave();
            c.ServerUp = false;
            sync.Pump();
            Assert.AreEqual(ConnectionLostState.Lost, model.State);

            var states = new List<ConnectionLostState>();
            model.Changed += () => states.Add(model.State);
            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Lost, model.State);
            CollectionAssert.AreEqual(
                new[] { ConnectionLostState.Connecting, ConnectionLostState.Lost },
                states,
                "a failed retry goes Connecting -> Lost, never sticks on Connecting");
        }

        [Test]
        public void OverlayRetry_WhenHidden_DoesNothingToServer()
        {
            var c = new ScriptedClient();
            var sync = new ProfileSync(c, () => "{}", () => 0, 0);
            var model = Wire(sync);
            sync.LoadAsync().Wait();

            model.RetryAsync().Wait();
            Assert.AreEqual(ConnectionLostState.Hidden, model.State);
            Assert.AreEqual(0, c.SavedJsons.Count);
            Assert.IsTrue(sync.IsLoaded, "a stray retry must not reset a healthy profile");
        }

        // ---- Source wiring (the view must drive the real startup and listen to the event) ----

        [Test]
        public void ConnectionLostView_SourceWiresRetryToStartupAndEvent()
        {
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "UI", "ConnectionLostView.cs"));
            StringAssert.Contains("profile.RunStartupAsync", source, "Retry must re-run the failed startup step");
            StringAssert.Contains("profile.ConnectionLost += _model.OnConnectionLost", source);
            StringAssert.Contains("() => profile.IsLoaded", source);
            StringAssert.Contains("GetComponentInParent<Canvas>", source, "overlay lives on the existing canvas");
        }

        [Test]
        public void ProfileController_KeepsLocalChangesOnRetry()
        {
            var source = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Inventory", "ProfileController.cs"));
            var session = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts", "Inventory", "AccountSession.cs"));
            StringAssert.Contains("_sync.HasPendingSave", session);
            StringAssert.Contains("else if (!keepLocal)", source, "server copy must not overwrite an unsaved local change");
        }
    }
}
