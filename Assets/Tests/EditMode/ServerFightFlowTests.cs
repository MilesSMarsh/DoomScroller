using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class ServerFightFlowTests
    {
        private class FakeClient : IServerClient
        {
            public bool IsSignedIn => true;
            public string PlayerId => "p";
            public readonly List<string> Calls = new List<string>();
            public readonly List<string> CommitIds = new List<string>();
            public readonly List<bool> ArmedFlags = new List<bool>();
            public readonly Queue<FightResponse> CommitResponses = new Queue<FightResponse>();
            public FightResponse Pending;

            public Task<bool> SignInAsync() => Task.FromResult(true);
            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r) => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));

            public Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed)
            {
                Calls.Add("commit");
                CommitIds.Add(fightId);
                ArmedFlags.Add(reviveArmed);
                return Task.FromResult(CommitResponses.Dequeue());
            }

            public Task<FightResponse> GetPendingFightAsync() { Calls.Add("pending"); return Task.FromResult(Pending); }
            public Task<bool> AcknowledgeFightAsync(string fightId) { Calls.Add("ack:" + fightId); return Task.FromResult(true); }
        }

        private static FightResponse Fight(long status, FightOutcome outcome, int revision = 5, bool hasPending = false, string id = "f")
        {
            var result = status == 200 ? new FightResult { outcome = outcome } : null;
            return new FightResponse(status, hasPending, id, "enc", 1, false, revision, result, null);
        }

        private int _revision;

        private ServerFightService Make(FakeClient client, bool armed = true)
        {
            _revision = 0;
            return new ServerFightService(client, () => armed, r => _revision = r, () => "fixed-id");
        }

        [Test]
        public void Retry_resends_the_same_fight_id_and_armed_flag()
        {
            var client = new FakeClient();
            client.CommitResponses.Enqueue(Fight(0, FightOutcome.Win));
            client.CommitResponses.Enqueue(Fight(200, FightOutcome.Win));
            var service = Make(client);
            var attempt = service.Begin("enc", 100, 50, 50, 0);

            var first = service.CommitAsync(attempt).Result;
            var second = service.CommitAsync(attempt).Result;

            Assert.IsFalse(first.Ok);
            Assert.IsTrue(second.Ok);
            Assert.AreEqual(new[] { "fixed-id", "fixed-id" }, client.CommitIds);
            Assert.AreEqual(new[] { true, true }, client.ArmedFlags);
        }

        [Test]
        public void Conflict_is_resent_with_the_same_id_inside_one_commit()
        {
            var client = new FakeClient();
            client.CommitResponses.Enqueue(Fight(409, FightOutcome.Win));
            client.CommitResponses.Enqueue(Fight(200, FightOutcome.Win));
            var service = Make(client);

            var response = service.CommitAsync(service.Begin("enc", 100, 50, 50, 0)).Result;

            Assert.IsTrue(response.Ok);
            Assert.AreEqual(2, client.CommitIds.Count);
            Assert.AreEqual(client.CommitIds[0], client.CommitIds[1]);
        }

        [Test]
        public void Loss_applies_hp_loss_once_and_takes_the_revision()
        {
            var service = Make(new FakeClient());
            var health = new PlayerHealth(100, 10, 30f);
            var attempt = service.Begin("enc", health.CurrentMaxHealth, 50, 50, 0);
            var response = Fight(200, FightOutcome.Loss, revision: 9);

            Assert.IsTrue(service.ApplyCommitted(attempt, response, health, null));
            Assert.IsFalse(service.ApplyCommitted(attempt, response, health, null));

            Assert.AreEqual(75, health.CurrentMaxHealth);
            Assert.AreEqual(9, _revision);
        }

        [Test]
        public void Loss_already_reflected_by_a_reloaded_profile_is_not_applied_again()
        {
            var service = Make(new FakeClient());
            var health = new PlayerHealth(100, 10, 30f);
            var attempt = service.Begin("enc", 100, 50, 50, 0);
            health.ApplyDefeatPenalty(); // a profile reload already carried the server's loss

            service.ApplyCommitted(attempt, Fight(200, FightOutcome.Loss), health, null);

            Assert.AreEqual(75, health.CurrentMaxHealth);
        }

        [Test]
        public void Win_leaves_hp_alone()
        {
            var service = Make(new FakeClient());
            var health = new PlayerHealth(100, 10, 30f);

            service.ApplyCommitted(service.Begin("enc", 100, 50, 50, 0), Fight(200, FightOutcome.Win), health, null);

            Assert.AreEqual(100, health.CurrentMaxHealth);
        }

        [Test]
        public void Pending_fight_is_fetched_replayed_then_acknowledged_without_reapplying()
        {
            var client = new FakeClient { Pending = Fight(200, FightOutcome.Loss, hasPending: true, id: "old") };
            var service = Make(client);
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty(); // the loaded profile already has the loss

            var pending = service.GetPendingAsync().Result;
            Assert.IsTrue(pending.HasPending);
            Assert.AreEqual(100, ServerFightService.RecoveredStartHp(health, pending.Result));

            service.MarkAlreadyApplied(pending.FightId);
            var attempt = new ServerFightAttempt { FightId = pending.FightId, StartHp = 100 };
            Assert.IsFalse(service.ApplyCommitted(attempt, pending, health, null));
            Assert.IsTrue(service.AcknowledgeAsync(pending.FightId).Result);

            Assert.AreEqual(75, health.CurrentMaxHealth);
            Assert.AreEqual(new[] { "pending", "ack:old" }, client.Calls);
        }
    }
}
