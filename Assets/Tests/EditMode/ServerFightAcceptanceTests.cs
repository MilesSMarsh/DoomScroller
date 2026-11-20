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
    // Task 017 acceptance gaps not covered by ServerFightFlowTests / ServerFightFlowQaTests:
    // the armed-Revive flag following the setting, and a server Revive result against a
    // loadout that has none left.
    public class ServerFightAcceptanceTests
    {
        private class RecordingClient : IServerClient
        {
            public bool IsSignedIn => true;
            public string PlayerId => "p";
            public readonly List<bool> ArmedFlags = new List<bool>();
            public readonly List<string> CommitIds = new List<string>();

            public Task<bool> SignInAsync() => Task.FromResult(true);
            public Task<ServerResponse> SendAsync(string m, string p, string b = null) => Task.FromResult(new ServerResponse(200, "{}"));
            public Task<ProfileResponse> LoadProfileAsync() => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));
            public Task<ProfileResponse> SaveProfileAsync(string j, int r) => Task.FromResult(new ProfileResponse(200, false, "{}", 1, null));

            public Task<FightResponse> CommitFightAsync(string fightId, string encounterId, bool reviveArmed)
            {
                CommitIds.Add(fightId);
                ArmedFlags.Add(reviveArmed);
                return Task.FromResult(new FightResponse(200, false, fightId, encounterId, 1, false, 4,
                    new FightResult { outcome = FightOutcome.Win }, null));
            }

            public Task<FightResponse> GetPendingFightAsync() =>
                Task.FromResult(new FightResponse(200, false, null, null, 0, false, 0, null, null));
            public Task<bool> AcknowledgeFightAsync(string fightId) => Task.FromResult(true);
        }

        private static ItemData Potion(PotionEffect effect)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.category = ItemCategory.Potion;
            item.potionEffect = effect;
            item.potionAmount = 20;
            return item;
        }

        [Test]
        public void Tap_in_sends_one_commit_with_the_setting_off_as_armed_false()
        {
            var client = new RecordingClient();
            var service = new ServerFightService(client, () => false, r => { }, () => "tap-in");

            var response = service.CommitAsync(service.Begin("enc", 100, 50, 50, 0)).Result;

            Assert.IsTrue(response.Ok);
            Assert.AreEqual(new[] { "tap-in" }, client.CommitIds);
            Assert.AreEqual(new[] { false }, client.ArmedFlags);
        }

        [Test]
        public void Server_revive_result_with_no_revives_left_spends_nothing_and_does_not_throw()
        {
            var loadout = new PlayerLoadout(new ItemData[0]);
            var service = new ServerFightService(new RecordingClient(), () => true, r => { });
            var attempt = service.Begin("enc", 100, 50, 50, ServerFightService.CountRevivePotions(loadout));
            var response = new FightResponse(200, false, "f", "enc", 1, true, 6,
                new FightResult { outcome = FightOutcome.Win, reviveFired = true }, null);

            Assert.DoesNotThrow(() => service.ApplyCommitted(attempt, response, new PlayerHealth(100, 10, 30f), loadout));
            Assert.AreEqual(0, ServerFightService.CountRevivePotions(loadout));
        }
    }
}
