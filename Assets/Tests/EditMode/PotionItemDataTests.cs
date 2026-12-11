using System.IO;
using System.Linq;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // Task 005: the two potion ItemData assets under Resources/Items and the starting
    // potion loadout built from them.
    public class PotionItemDataTests
    {
        private const int ExpectedReviveAmount = 30;

        private static ItemData[] LoadItems() => Resources.LoadAll<ItemData>("Items");

        private static ItemData LoadRevive() =>
            LoadItems().FirstOrDefault(i => i.potionEffect == PotionEffect.Revive);

        private static ItemData LoadRestoration() =>
            LoadItems().FirstOrDefault(i => i.potionEffect == PotionEffect.MaxHealthRestore);

        // Mirrors the 3 Revive + 3 Restoration starting inventory set on ProfileController
        // in SampleScene.
        private static PlayerLoadout MakeStartingLoadout()
        {
            var revive = LoadRevive();
            var restoration = LoadRestoration();
            var starting = new[] { revive, revive, revive, restoration, restoration, restoration };
            return new PlayerLoadout(starting);
        }

        private static bool IsRevive(ItemData i) => i.potionEffect == PotionEffect.Revive;
        private static bool IsRestoration(ItemData i) => i.potionEffect == PotionEffect.MaxHealthRestore;

        [Test]
        public void StartingLoadout_KnowsReviveType_AndRefillTopsUpToCapacity()
        {
            var loadout = new PlayerLoadout(new[] { LoadRevive() });
            var wallet = new PlayerWallet(1000);

            Assert.IsNotNull(loadout.GetKnownRevivePotionType());

            var bought = loadout.RefillPotions(wallet, _ => 10, IsRevive);

            var revive = LoadRevive();
            Assert.AreEqual(2, bought, "Refill should buy up to capacity from one owned.");
            Assert.AreEqual(loadout.GetRefillCapacity(revive), loadout.GetPotions().Count(IsRevive));
            Assert.AreEqual(3, loadout.GetPotions().Count(IsRevive));
            Assert.AreEqual(1000 - 20, wallet.Gold);
        }

        [Test]
        public void StartingLoadout_ReviveTypeStaysKnown_AfterAllPotionsAreSpent()
        {
            var loadout = MakeStartingLoadout();
            var revive = LoadRevive();

            Assert.AreEqual(3, loadout.GetPotions().Count(IsRevive));
            for (var i = 0; i < 3; i++)
            {
                loadout.ConsumeRevivePotion(loadout.GetBestRevivePotion());
            }

            Assert.AreEqual(0, loadout.GetPotions().Count(IsRevive));
            Assert.AreSame(revive, loadout.GetKnownRevivePotionType(),
                "A consumed Revive type must still be known so the Tavern can refill it.");
        }

        [Test]
        public void Refill_WithTooLittleGold_BuysOnlyWhatIsAffordable()
        {
            var loadout = new PlayerLoadout(new[] { LoadRevive() });
            var wallet = new PlayerWallet(25);

            var bought = loadout.RefillPotions(wallet, _ => 10, IsRevive);

            Assert.AreEqual(2, bought, "25 gold at 10 each buys two of the two missing.");
            Assert.AreEqual(5, wallet.Gold);
            Assert.AreEqual(3, loadout.GetPotions().Count(IsRevive));
        }

        [Test]
        public void ReviveAndRestoration_RoundTripThroughSnapshot_RelinkToSameAsset()
        {
            var revive = LoadRevive();
            var restoration = LoadRestoration();

            Assert.AreSame(revive, ItemSnapshot.Capture(revive).Restore());
            Assert.AreSame(restoration, ItemSnapshot.Capture(restoration).Restore());
        }
    }
}
