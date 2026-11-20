using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Network;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    // Task 018 gaps not pinned by ServerFightAcceptanceTests / ServerFightFlowTests /
    // ServerFightFlowQaTests / ServerClientTests: the AutoConsumeRevivePotions-on flag,
    // no device-side seed on the commit call, the 014 screen on a failed commit, the
    // rewards rolling on device after a server result, and the badge staying local.
    public class ServerSliceGapTests
    {
        private static string ReadScript(string relative) =>
            File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath, "Scripts", relative));

        private static string MethodBody(string src, string signature)
        {
            var start = src.IndexOf(signature, StringComparison.Ordinal);
            Assert.GreaterOrEqual(start, 0, "missing " + signature);
            var open = src.IndexOf('{', start);
            var depth = 0;
            for (var i = open; i < src.Length; i++)
            {
                if (src[i] == '{') depth++;
                else if (src[i] == '}' && --depth == 0) return src.Substring(start, i - start + 1);
            }
            Assert.Fail("unterminated " + signature);
            return null;
        }

        private class ArmedRecordingClient : IServerClient
        {
            public bool IsSignedIn => true;
            public string PlayerId => "p";
            public readonly System.Collections.Generic.List<bool> ArmedFlags = new System.Collections.Generic.List<bool>();

            public Task<bool> SignInAsync() => Task.FromResult(true);
            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r) => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));

            public Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed)
            {
                ArmedFlags.Add(reviveArmed);
                return Task.FromResult(new FightResponse(200, false, fightId, encounterId, 1, false, 2,
                    new FightResult { outcome = FightOutcome.Win }, null));
            }

            public Task<FightResponse> GetPendingFightAsync() =>
                Task.FromResult(new FightResponse(200, false, null, null, 0, false, 0, null, null));
            public Task<bool> AcknowledgeFightAsync(string fightId) => Task.FromResult(true);
        }

        [Test]
        public void Setting_on_sends_armed_true_on_commit()
        {
            var client = new ArmedRecordingClient();
            var service = new ServerFightService(client, () => true, r => { }, () => "armed-id");

            var response = service.CommitAsync(service.Begin("enc", 100, 50, 50, 1)).Result;

            Assert.IsTrue(response.Ok);
            Assert.AreEqual(new[] { true }, client.ArmedFlags);
        }

        [Test]
        public void CommitFight_TakesNoDeviceSeed_ServerDrawsIt()
        {
            // 017: "No device-side seed for these fights" — the commit call carries only the
            // fight id, encounter id and armed flag; the seed comes back from the server.
            var parameters = typeof(IServerClient).GetMethod("CommitFightAsync").GetParameters()
                .Select(p => p.Name).ToArray();

            CollectionAssert.AreEqual(new[] { "fightId", "encounterId", "reviveArmed" }, parameters);
            CollectionAssert.DoesNotContain(parameters.Select(n => n.ToLowerInvariant()), "seed");
        }

        [Test]
        public void FailedCommit_ReportsConnectionLost_AndResendsTheSameAttempt()
        {
            // 017: a network failure on tap-in shows 014's screen; Retry resends the same fight id.
            var src = ReadScript("Encounters/CombatResolutionView.cs");
            var body = MethodBody(src, "private IEnumerator ServerPlayFight(");

            var commit = body.IndexOf("_fights.CommitAsync(attempt)", StringComparison.Ordinal);
            var report = body.IndexOf("_profile.ReportConnectionLost();", StringComparison.Ordinal);
            var waitForRetry = body.IndexOf("while (!_reconnected)", StringComparison.Ordinal);

            Assert.GreaterOrEqual(commit, 0, "commit must go through the same attempt");
            Assert.Greater(report, commit, "ConnectionLost must be raised after a failed commit");
            Assert.Greater(waitForRetry, report, "the flow must wait for Retry before resending");
            var reject = body.IndexOf("response.Status == 400", StringComparison.Ordinal);
            var local = body.IndexOf("CombatResolver.ResolveEncounter", StringComparison.Ordinal);
            Assert.Greater(local, reject, "a device-resolved fight may only appear in the 400 fallback branch");
        }

        [Test]
        public void ServerFight_RewardsRollOnDevice_AfterTheServerResult()
        {
            // 017: rewards still roll on the device and save via SaveProfile.
            var src = ReadScript("Encounters/CombatResolutionView.cs");
            var reveal = MethodBody(src, "private IEnumerator RevealSequence(");
            var serverPlay = MethodBody(src, "private IEnumerator ServerPlayFight(");

            Assert.IsTrue(reveal.Contains("RewardGenerator.RollLootTable"), "loot must roll in the reveal after a win");
            Assert.IsFalse(serverPlay.Contains("RewardGenerator"), "the server result path must not roll rewards itself");
        }

        [Test]
        public void Badge_WinOddsEstimator_StaysOnDevice()
        {
            // 017: the feed badge is computed locally and never asks the server.
            var src = ReadScript("Combat/WinOddsEstimator.cs");
            foreach (var forbidden in new[] { "DoomScroller.Network", "IServerClient", "ServerClient", "ServerFightService", "CommitFight" })
            {
                Assert.IsFalse(src.Contains(forbidden), "WinOddsEstimator must not reference " + forbidden);
            }
        }

        [Test]
        public void PendingFight_FeedIsHiddenUntilTheReplayCanStart()
        {
            // 017: a pending fight opens its replay before the feed is usable.
            var src = ReadScript("Encounters/EncounterFlowController.cs");
            var body = MethodBody(src, "private async Task CheckPendingFightAsync(");

            var hide = body.IndexOf("feedController.gameObject.SetActive(false)", StringComparison.Ordinal);
            var fetch = body.IndexOf("fights.GetPendingAsync()", StringComparison.Ordinal);
            var show = body.IndexOf("_resolutionView.ShowPending(", StringComparison.Ordinal);

            Assert.GreaterOrEqual(hide, 0, "feed must be hidden while the pending check runs");
            Assert.Greater(fetch, hide);
            Assert.Greater(show, fetch, "the pending replay must be opened after the fetch");
        }
    }
}
