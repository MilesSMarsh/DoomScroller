using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.CombatCore;
using DoomScroller.Encounters;
using DoomScroller.Inventory;
using DoomScroller.Network;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA coverage for task 017 criteria not exercised by ServerFightFlowTests: Revive spending
    // on the local profile, commit failure paths, the pending-check error path, recovered
    // start HP, and the revision reaching the next save.
    public class ServerFightFlowQaTests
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

            public Task<bool> SignInAsync() => Task.FromResult(true);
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
        public void Revive_not_fired_spends_nothing()
        {
            var loadout = new PlayerLoadout(new[] { Potion(PotionEffect.Revive), Potion(PotionEffect.Revive) });
            var service = Make(new QaClient());
            var attempt = service.Begin("enc", 100, 50, 50, 2);

            var changed = service.ApplyCommitted(attempt, Resp(200, FightOutcome.Win, reviveFired: false), new PlayerHealth(100, 10, 30f), loadout);

            Assert.IsFalse(changed);
            Assert.AreEqual(2, ServerFightService.CountRevivePotions(loadout));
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
        public void Revive_fired_with_no_loadout_does_not_throw_and_still_applies_the_loss()
        {
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);
            var attempt = service.Begin("enc", 100, 50, 50, 0);

            var changed = service.ApplyCommitted(attempt, Resp(200, FightOutcome.Loss, reviveFired: true), health, null);

            Assert.IsTrue(changed);
            Assert.AreEqual(75, health.CurrentMaxHealth);
        }

        [Test]
        public void Win_takes_the_server_revision_without_touching_hp()
        {
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);

            service.ApplyCommitted(service.Begin("enc", 100, 50, 50, 0), Resp(200, FightOutcome.Win, revision: 12), health, null);

            Assert.AreEqual(12, _revision);
            Assert.AreEqual(100, health.CurrentMaxHealth);
        }

        [Test]
        public void Loss_without_a_result_does_not_apply_hp_loss_but_takes_the_revision()
        {
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);
            var response = new FightResponse(200, false, "f", "enc", 1, false, 7, null, null);

            var changed = service.ApplyCommitted(service.Begin("enc", 100, 50, 50, 0), response, health, null);

            Assert.IsFalse(changed);
            Assert.AreEqual(100, health.CurrentMaxHealth);
            Assert.AreEqual(7, _revision);
        }

        [Test]
        public void Loss_penalty_respects_the_floor_on_a_very_low_max()
        {
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty();
            health.ApplyDefeatPenalty();
            health.ApplyDefeatPenalty(); // 100 -> 75 -> 50 -> 25 (floor)
            var attempt = service.Begin("enc", 25, 50, 50, 0);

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
        public void Commit_rejected_400_is_not_retried()
        {
            var client = new QaClient();
            client.Commits.Enqueue(() => Resp(400, error: "no such encounter"));
            var service = Make(client);

            var response = service.CommitAsync(service.Begin("enc", 100, 50, 50, 0)).Result;

            Assert.AreEqual(400, response.Status);
            Assert.AreEqual("no such encounter", response.Error);
            Assert.AreEqual(1, client.CommitIds.Count);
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

        [Test]
        public void Each_new_fight_gets_a_fresh_id_by_default_and_a_retry_reuses_it()
        {
            var service = new ServerFightService(new QaClient(), () => true, r => { });

            var a = service.Begin("enc", 100, 50, 50, 0);
            var b = service.Begin("enc", 100, 50, 50, 0);

            Assert.IsFalse(string.IsNullOrEmpty(a.FightId));
            Assert.AreNotEqual(a.FightId, b.FightId);
        }

        // --- Pending check and acknowledgement -----------------------------------------

        [Test]
        public void No_pending_fight_reports_no_pending_and_nothing_to_replay()
        {
            var client = new QaClient();
            var service = Make(client);

            var pending = service.GetPendingAsync().Result;

            Assert.IsTrue(pending.Ok);
            Assert.IsFalse(pending.HasPending);
        }

        [Test]
        public void Pending_check_network_failure_returns_not_ok_so_the_caller_can_retry()
        {
            var client = new QaClient { Pending = () => throw new Exception("offline") };
            var service = Make(client);

            var pending = service.GetPendingAsync().Result;

            Assert.IsFalse(pending.Ok);
            Assert.IsFalse(pending.HasPending);
        }

        [Test]
        public void Acknowledge_failure_returns_false_and_does_not_throw()
        {
            var client = new QaClient { Ack = () => throw new Exception("offline") };
            var service = Make(client);

            Assert.IsFalse(service.AcknowledgeAsync("f").Result);
        }

        [Test]
        public void Acknowledge_reports_the_servers_answer()
        {
            var client = new QaClient { Ack = () => false };
            var service = Make(client);

            Assert.IsFalse(service.AcknowledgeAsync("f").Result);
        }

        [Test]
        public void Pending_loss_replay_applies_nothing_even_if_not_marked_applied_twice()
        {
            // A pending loss was already applied by the loaded profile. Marking it applied
            // and then trying to apply it again (e.g. a second launch path) must not lower HP.
            var service = Make(new QaClient());
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty();
            var pending = Resp(200, FightOutcome.Loss, hasPending: true, id: "old");
            service.MarkAlreadyApplied("old");

            var changed = service.ApplyCommitted(new ServerFightAttempt { FightId = "old", StartHp = 100 }, pending, health, null);

            Assert.IsFalse(changed);
            Assert.AreEqual(75, health.CurrentMaxHealth);
        }

        // --- Recovered replay numbers ---------------------------------------------------

        [Test]
        public void Recovered_start_hp_is_unchanged_for_a_win()
        {
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty(); // 75

            Assert.AreEqual(75, ServerFightService.RecoveredStartHp(health, new FightResult { outcome = FightOutcome.Win }));
        }

        [Test]
        public void Recovered_start_hp_adds_the_penalty_back_for_a_loss()
        {
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty(); // 75

            Assert.AreEqual(100, ServerFightService.RecoveredStartHp(health, new FightResult { outcome = FightOutcome.Loss }));
        }

        [Test]
        public void Recovered_start_hp_is_capped_at_true_max_for_a_loss()
        {
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty(); // 75
            health.ApplyDefeatPenalty(); // 50
            health.ApplyDefeatPenalty(); // 25

            var start = ServerFightService.RecoveredStartHp(health, new FightResult { outcome = FightOutcome.Loss });

            Assert.AreEqual(50, start);
            Assert.LessOrEqual(start, health.TrueMaxHealth);
        }

        [Test]
        public void Recovered_start_hp_with_no_result_uses_current_max()
        {
            var health = new PlayerHealth(100, 10, 30f);
            health.ApplyDefeatPenalty();

            Assert.AreEqual(75, ServerFightService.RecoveredStartHp(health, null));
        }

        // --- Revive counting -----------------------------------------------------------

        [Test]
        public void Count_revive_potions_ignores_other_potions_and_empty_loadouts()
        {
            var loadout = new PlayerLoadout(new[] { Potion(PotionEffect.Revive), Potion(PotionEffect.MaxHealthRestore), Potion(PotionEffect.Revive) });

            Assert.AreEqual(2, ServerFightService.CountRevivePotions(loadout));
            Assert.AreEqual(0, ServerFightService.CountRevivePotions(new PlayerLoadout(new ItemData[0])));
        }

        // --- Revision reaches the next save ---------------------------------------------

        [Test]
        public void Taken_server_revision_is_the_base_revision_of_the_next_save()
        {
            var client = new QaClient();
            var sync = new ProfileSync(client, () => "{}", () => 0d, 0d);
            Assert.AreEqual(ProfileLoadOutcome.Existing, sync.LoadAsync().Result);

            var service = new ServerFightService(client, () => true, sync.SetRevision);
            service.ApplyCommitted(service.Begin("enc", 100, 50, 50, 0), Resp(200, FightOutcome.Win, revision: 9), new PlayerHealth(100, 10, 30f), null);
            sync.RequestSave();
            sync.Flush();

            Assert.AreEqual(1, client.SaveRevisions.Count);
            Assert.AreEqual(9, client.SaveRevisions[0]);
        }
    }
}
