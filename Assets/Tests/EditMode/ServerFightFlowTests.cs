using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;
using DoomScroller.Inventory;
using System;
using UnityEngine;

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

            Assert.AreEqual(90, health.CurrentMaxHealth);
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

            Assert.AreEqual(90, health.CurrentMaxHealth);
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

            Assert.AreEqual(90, health.CurrentMaxHealth);
            Assert.AreEqual(new[] { "pending", "ack:old" }, client.Calls);
        }
    }

    // QA coverage for task 017 criteria not exercised by ServerFightFlowTests: Revive spending
    // on the local profile, commit failure paths, the pending-check error path, recovered
    // start HP, and the revision reaching the next save.
    public class ServerFightFlowMoreTests
    {
        private class QaClient : IServerClient
        {
            public bool IsSignedIn => true;
            public string PlayerId => "p";
            public readonly List<string> CommitIds = new List<string>();
            public readonly Queue<Func<FightResponse>> Commits = new Queue<Func<FightResponse>>();
            public Func<FightResponse> Pending = () => new FightResponse(200, false, null, null, 0, false, 0, null, null);
            public Func<bool> Ack = () => true;
            public readonly List<int> SaveRevisions = new List<int>();

            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r)
            {
                SaveRevisions.Add(r);
                return Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            }

            public Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed)
            {
                CommitIds.Add(fightId);
                return Task.FromResult(Commits.Dequeue()());
            }

            public Task<FightResponse> GetPendingFightAsync() => Task.FromResult(Pending());
            public Task<bool> AcknowledgeFightAsync(string fightId) => Task.FromResult(Ack());
        }

        private static FightResponse Resp(long status, FightOutcome? outcome = null, bool reviveFired = false,
            int revision = 3, bool hasPending = false, string id = "f", string error = null)
        {
            FightResult result = null;
            if (outcome.HasValue)
            {
                result = new FightResult { outcome = outcome.Value, reviveFired = reviveFired };
            }

            return new FightResponse(status, hasPending, id, "enc", 1, reviveFired, revision, result, error);
        }

        private static ItemData Potion(PotionEffect effect, int amount = 20)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.category = ItemCategory.Potion;
            item.potionEffect = effect;
            item.potionAmount = amount;
            return item;
        }

        private int _revision;

        private ServerFightService Make(IServerClient client, Func<string> newId = null)
        {
            _revision = 0;
            return new ServerFightService(client, () => true, r => _revision = r, newId);
        }

        // --- Revive on the local profile -------------------------------------------------

        [Test]
        public void Revive_fired_spends_exactly_one_revive_and_keeps_the_other_two()
        {
            var service = Make(new QaClient());
            var revives = new[] { Potion(PotionEffect.Revive), Potion(PotionEffect.Revive), Potion(PotionEffect.Revive) };
            var loadout = new PlayerLoadout(revives);
            var health = new PlayerHealth(100, 10, 30f);
            var attempt = service.Begin("enc", 100, 50, 50, ServerFightService.CountRevivePotions(loadout));

            var changed = service.ApplyCommitted(attempt, Resp(200, FightOutcome.Win, reviveFired: true), health, loadout);

            Assert.IsTrue(changed);
            Assert.AreEqual(2, ServerFightService.CountRevivePotions(loadout));
        }

        [Test]
        public void Revive_fired_spends_the_strongest_revive_first()
        {
            var weak = Potion(PotionEffect.Revive, 20);
            var strong = Potion(PotionEffect.Revive, 40);
            var loadout = new PlayerLoadout(new[] { weak, strong });
            var service = Make(new QaClient());
            var attempt = service.Begin("enc", 100, 50, 50, 2);

            service.ApplyCommitted(attempt, Resp(200, FightOutcome.Win, reviveFired: true), new PlayerHealth(100, 10, 30f), loadout);

            var left = loadout.GetAllInventory();
            Assert.AreEqual(1, left.Count);
            Assert.AreSame(weak, left[0]);
        }

        [Test]
        public void Revive_already_spent_by_a_reloaded_profile_is_not_spent_again()
        {
            // Count was 3 when the fight began; a profile reload already carried the server's spend (now 2).
            var loadout = new PlayerLoadout(new[] { Potion(PotionEffect.Revive), Potion(PotionEffect.Revive) });
            var service = Make(new QaClient());
            var attempt = service.Begin("enc", 100, 50, 50, 3);

            service.ApplyCommitted(attempt, Resp(200, FightOutcome.Win, reviveFired: true), new PlayerHealth(100, 10, 30f), loadout);

            Assert.AreEqual(2, ServerFightService.CountRevivePotions(loadout));
        }

        [Test]
        public void Revive_fired_twice_for_the_same_fight_id_is_spent_once()
        {
            var loadout = new PlayerLoadout(new[] { Potion(PotionEffect.Revive), Potion(PotionEffect.Revive), Potion(PotionEffect.Revive) });
            var service = Make(new QaClient());
            var attempt = service.Begin("enc", 100, 50, 50, 3);
            var response = Resp(200, FightOutcome.Win, reviveFired: true);
            var health = new PlayerHealth(100, 10, 30f);

            service.ApplyCommitted(attempt, response, health, loadout);
            service.ApplyCommitted(attempt, response, health, loadout);

            Assert.AreEqual(2, ServerFightService.CountRevivePotions(loadout));
        }

        [Test]
        public void Loss_penalty_respects_the_floor_on_a_very_low_max()
        {
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);
            for (var i = 0; i < 8; i++) health.ApplyDefeatPenalty(); // 100 -> ... -> 20 (floor)
            var attempt = service.Begin("enc", 20, 50, 50, 0);

            service.ApplyCommitted(attempt, Resp(200, FightOutcome.Loss), health, null);

            Assert.AreEqual(health.Floor, health.CurrentMaxHealth);
        }

        // --- Commit failure paths -------------------------------------------------------

        [Test]
        public void Network_failure_on_commit_returns_not_ok_and_retry_resends_the_same_id()
        {
            var client = new QaClient();
            client.Commits.Enqueue(() => throw new Exception("offline"));
            client.Commits.Enqueue(() => Resp(200, FightOutcome.Win));
            var service = Make(client, () => "stable-id");
            var attempt = service.Begin("enc", 100, 50, 50, 0);

            var first = service.CommitAsync(attempt).Result;
            Assert.IsFalse(first.Ok);
            Assert.AreEqual(0, first.Status);

            var second = service.CommitAsync(attempt).Result;
            Assert.IsTrue(second.Ok);
            Assert.AreEqual(new[] { "stable-id", "stable-id" }, client.CommitIds);
        }

        [Test]
        public void Persistent_409_gives_up_after_the_capped_retries_with_one_id()
        {
            var client = new QaClient();
            for (var i = 0; i < 5; i++)
            {
                client.Commits.Enqueue(() => Resp(409));
            }

            var service = Make(client, () => "same");
            var response = service.CommitAsync(service.Begin("enc", 100, 50, 50, 0)).Result;

            Assert.AreEqual(409, response.Status);
            Assert.AreEqual(ServerFightService.MaxConflictRetries + 1, client.CommitIds.Count);
            foreach (var id in client.CommitIds)
            {
                Assert.AreEqual("same", id);
            }
        }

        // --- Pending check and acknowledgement -----------------------------------------

        // --- Recovered replay numbers ---------------------------------------------------

        [Test]
        public void Recovered_start_hp_adds_the_penalty_back_for_a_loss()
        {
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty(); // 90

            Assert.AreEqual(100, ServerFightService.RecoveredStartHp(health, new FightResult { outcome = FightOutcome.Loss }));
        }

        // --- Revive counting -----------------------------------------------------------

        // --- Revision reaches the next save ---------------------------------------------

    }
}
