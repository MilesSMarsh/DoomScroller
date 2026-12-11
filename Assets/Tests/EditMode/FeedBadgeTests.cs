using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Feed;
using NUnit.Framework;

namespace DoomScroller.Tests.EditMode
{
    public class FeedBadgeTests
    {
        [TestCase(EncounterType.Treasure)]
        [TestCase(EncounterType.Tavern)]
        [TestCase(EncounterType.Resource)]
        [TestCase(EncounterType.Landing)]
        [TestCase(EncounterType.WanderingMerchant)]
        [TestCase(EncounterType.Dungeon)]
        public void IsVisible_FalseForNonFight(EncounterType type)
        {
            Assert.IsFalse(FeedBadge.IsVisible(type));
        }

        [TestCase(EncounterType.Enemy)]
        [TestCase(EncounterType.Ambush)]
        public void IsVisible_TrueForFights(EncounterType type)
        {
            Assert.IsTrue(FeedBadge.IsVisible(type));
        }

    }
}
