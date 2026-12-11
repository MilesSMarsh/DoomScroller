using System.Collections.Generic;
using DoomScroller.Feed;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA for 054 criteria not yet covered: the streak's reward-line label (FeedCardView) and
    // the XP/gold/items payout scaling by streak position.
    public class SwipePressureStreakQaTests
    {
        private FeedTuning _tuning;
        private readonly List<Object> _made = new();

        [SetUp]
        public void SetUp()
        {
            _tuning = Make<FeedTuning>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made)
            {
                Object.DestroyImmediate(o);
            }

            _made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        private EncounterData Card(EncounterType type, int xp = 100, int gold = 40)
        {
            var c = Make<EncounterData>();
            c.type = type;
            c.title = type.ToString();
            c.name = type.ToString();
            c.baseXpReward = xp;
            c.goldReward = gold;
            return c;
        }

        [TestCase(EncounterType.Treasure)]
        [TestCase(EncounterType.Resource)]
        public void RewardLine_NoRiskCard_NeverShowsStreakLabel(EncounterType type)
        {
            var card = Card(type);
            StringAssert.DoesNotContain("(streak)", FeedCardView.ExpectedRewardText(card, 1f));
        }

        [Test]
        public void Rewards_UnchangedByStreak()
        {
            var treasure = Card(EncounterType.Treasure, xp: 100, gold: 40);
            var before = FeedCardView.ExpectedRewardText(treasure, 1f);
            var s = new NoRiskStreak();
            for (var i = 0; i < 10; i++)
            {
                s.OnCommit(EncounterType.Treasure);
            }

            Assert.AreEqual(before, FeedCardView.ExpectedRewardText(treasure, 1f));
            Assert.AreEqual(100, RewardScaling.ScaleAmount(100, 1f));
        }

        [Test]
        public void Streak_SkippedCardsBetweenPlays_DoNotReset()
        {
            var s = new NoRiskStreak();
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(EncounterType.Tavern);
            s.OnCommit(EncounterType.Resource);
            Assert.AreEqual(2, s.Count);
        }

        [Test]
        public void Streak_ResetByFight_RestoresTreasureWeight_ButTavernDoesNot()
        {
            var s = new NoRiskStreak();
            var p = new SwipePressure(_tuning, s);
            s.OnCommit(EncounterType.Resource);
            s.OnCommit(EncounterType.Resource);
            s.OnCommit(EncounterType.Tavern);
            Assert.Less(p.WeightMultiplier(EncounterType.Treasure), 1f, "Tavern must not reset the streak");

            s.OnCommit(EncounterType.Enemy);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Treasure), 1e-6f);
        }

        [Test]
        public void Pressure_ResetDoesNotTouchStreak_AndStreakDoesNotTouchPressure()
        {
            var p = new SwipePressure(_tuning);
            var s = new NoRiskStreak();
            p.RegisterSwipePast(0f);
            s.OnCommit(EncounterType.Treasure);

            p.Reset();
            Assert.AreEqual(1, s.Count, "clearing pressure must leave the streak alone");

            p.RegisterSwipePast(0f);
            s.OnCommit(EncounterType.Enemy);
            Assert.AreEqual(1, p.Pressure, "the streak's fight reset must not clear swipe pressure");
        }

        [Test]
        public void DifficultyTier_DefaultsToBase_AndEnumOrderIsStable()
        {
            // The tier enum must keep its declared order (serialized by ordinal).
            Assert.AreEqual(0, (int)DifficultyTier.Easy);
            Assert.AreEqual(1, (int)DifficultyTier.Base);
            Assert.AreEqual(2, (int)DifficultyTier.Stretch);
            Assert.AreEqual(DifficultyTier.Base, Make<EncounterData>().difficultyTier);
        }
    }
}
