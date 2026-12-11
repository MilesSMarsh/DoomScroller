using System.Collections.Generic;
using DoomScroller.Feed;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class SwipePressureTests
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

        private EncounterData Card(EncounterType type, DifficultyTier tier = DifficultyTier.Base)
        {
            var c = Make<EncounterData>();
            c.type = type;
            c.difficultyTier = tier;
            c.name = type.ToString();
            return c;
        }

        private static (int treasureResource, int ambush) Shares(RegionFeedDrawer drawer, SwipePressure p, int draws)
        {
            var tr = 0;
            var amb = 0;
            for (var i = 0; i < draws; i++)
            {
                Assert.IsTrue(drawer.TryDraw(false, out var card, p));
                if (card.type == EncounterType.Treasure || card.type == EncounterType.Resource)
                {
                    tr++;
                }
                else if (card.type == EncounterType.Ambush)
                {
                    amb++;
                }
            }

            return (tr, amb);
        }

        private RegionFeedDrawer Drawer(int seed)
        {
            var resource = Card(EncounterType.Resource);
            resource.resourceThresholds = new[] { new ResourceThreshold() };
            var cards = new[] { Card(EncounterType.Treasure), resource, Card(EncounterType.Enemy), Card(EncounterType.Ambush) };
            return new RegionFeedDrawer(new System.Random(seed), cards);
        }

        [Test]
        public void Pressure_LowersTreasureResourceShare_AndRaisesAmbushShare()
        {
            var calm = new SwipePressure(_tuning);
            var pushed = new SwipePressure(_tuning);
            for (var i = 0; i < 40; i++)
            {
                pushed.RegisterSwipePast(0f);
            }

            var a = Shares(Drawer(7), calm, 4000);
            var b = Shares(Drawer(7), pushed, 4000);
            Assert.Less(b.treasureResource, a.treasureResource);
            Assert.Greater(b.ambush, a.ambush);
        }

        [Test]
        public void Multipliers_StopAtFloorAndCap()
        {
            var p = new SwipePressure(_tuning);
            for (var i = 0; i < 1000; i++)
            {
                p.RegisterSwipePast(0f);
            }

            Assert.AreEqual(_tuning.treasureResourceFloor, p.WeightMultiplier(EncounterType.Treasure), 1e-5f);
            Assert.AreEqual(_tuning.treasureResourceFloor, p.WeightMultiplier(EncounterType.Resource), 1e-5f);
            Assert.AreEqual(_tuning.ambushMultiplierCap, p.WeightMultiplier(EncounterType.Ambush), 1e-5f);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Enemy));
        }

        [Test]
        public void SlowSwipe_AddsPressureButNotQuickPressure()
        {
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(_tuning.quickSwipeSeconds + 1f);
            p.RegisterSwipePast(_tuning.quickSwipeSeconds - 0.1f);
            Assert.AreEqual(2, p.Pressure);
            Assert.AreEqual(1, p.QuickPressure);
        }

        [Test]
        public void Ambush_StillNeverDrawnAtFloor_UnderQuickPressure()
        {
            var p = new SwipePressure(_tuning);
            for (var i = 0; i < 100; i++)
            {
                p.RegisterSwipePast(0f);
            }

            var drawer = Drawer(3);
            for (var i = 0; i < 500; i++)
            {
                Assert.IsTrue(drawer.TryDraw(true, out var card, p));
                Assert.AreNotEqual(EncounterType.Ambush, card.type);
            }
        }

        [TestCase(EncounterType.Enemy, DifficultyTier.Base, true)]
        [TestCase(EncounterType.Enemy, DifficultyTier.Stretch, true)]
        [TestCase(EncounterType.Enemy, DifficultyTier.Easy, false)]
        [TestCase(EncounterType.Ambush, DifficultyTier.Base, true)]
        [TestCase(EncounterType.Boss, DifficultyTier.Base, true)]
        [TestCase(EncounterType.Treasure, DifficultyTier.Stretch, false)]
        [TestCase(EncounterType.Resource, DifficultyTier.Stretch, false)]
        [TestCase(EncounterType.WanderingMerchant, DifficultyTier.Stretch, false)]
        [TestCase(EncounterType.Tavern, DifficultyTier.Stretch, false)]
        [TestCase(EncounterType.Dungeon, DifficultyTier.Stretch, false)]
        [TestCase(EncounterType.RegionGate, DifficultyTier.Stretch, false)]
        public void Reset_OnlyForRealFights(EncounterType type, DifficultyTier tier, bool resets)
        {
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(0f);
            p.OnCommit(Card(type, tier));
            Assert.AreEqual(resets ? 0 : 1, p.Pressure);
            Assert.AreEqual(resets ? 0 : 1, p.QuickPressure);
        }

        [Test]
        public void Reset_ThresholdIsData()
        {
            _tuning.pressureResetMinTier = DifficultyTier.Stretch;
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(0f);
            p.OnCommit(Card(EncounterType.Enemy, DifficultyTier.Base));
            Assert.AreEqual(1, p.Pressure);
            p.OnCommit(Card(EncounterType.Enemy, DifficultyTier.Stretch));
            Assert.AreEqual(0, p.Pressure);
        }

        [Test]
        public void Encounter_DefaultsToBaseTier()
        {
            Assert.AreEqual(DifficultyTier.Base, Make<EncounterData>().difficultyTier);
        }

        [Test]
        public void Streak_LowersTreasureShare_OverSeededDraws_AndResetRestoresIt()
        {
            var s = new NoRiskStreak();
            var p = new SwipePressure(_tuning, s);
            var fresh = Shares(Drawer(11), p, 4000).treasureResource;

            for (var i = 0; i < 6; i++)
            {
                s.OnCommit(i % 2 == 0 ? EncounterType.Treasure : EncounterType.Resource);
            }

            var streaked = Shares(Drawer(11), p, 4000).treasureResource;
            Assert.Less(streaked, fresh);

            s.OnCommit(EncounterType.Enemy);
            Assert.AreEqual(fresh, Shares(Drawer(11), p, 4000).treasureResource);
        }

        [Test]
        public void Streak_KeepsThinningTreasure_ToTheFloor_OnTopOfPressure()
        {
            var s = new NoRiskStreak();
            var p = new SwipePressure(_tuning, s);
            var last = p.WeightMultiplier(EncounterType.Treasure);
            for (var i = 0; i < 5; i++)
            {
                s.OnCommit(EncounterType.Treasure);
                var now = p.WeightMultiplier(EncounterType.Treasure);
                Assert.Less(now, last);
                last = now;
            }

            p.RegisterSwipePast(5f);
            Assert.Less(p.WeightMultiplier(EncounterType.Treasure), last, "pressure stacks with the streak");

            for (var i = 0; i < 1000; i++)
            {
                s.OnCommit(EncounterType.Treasure);
            }

            var byPressure = 1f - 1 * _tuning.treasureResourceDropPerPressure;
            Assert.AreEqual(_tuning.noRiskStreakFloor * byPressure, p.WeightMultiplier(EncounterType.Treasure), 1e-6f);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Enemy));
        }

        [Test]
        public void Streak_SkippingDoesNotReset_NonFightCommitsLeaveItAlone()
        {
            var s = new NoRiskStreak();
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(EncounterType.Resource);
            s.OnCommit(EncounterType.Tavern);
            s.OnCommit(EncounterType.WanderingMerchant);
            Assert.AreEqual(2, s.Count);
        }

        [TestCase(EncounterType.Enemy)]
        [TestCase(EncounterType.Ambush)]
        [TestCase(EncounterType.Boss)]
        [TestCase(EncounterType.Dungeon)]
        public void Streak_ResetsOnFightOrDungeon(EncounterType type)
        {
            var s = new NoRiskStreak();
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(type);
            Assert.AreEqual(0, s.Count);
            s.OnCommit(EncounterType.Treasure);
            Assert.AreEqual(1, s.Count);
        }

        [Test]
        public void SaveRoundTrip_KeepsPressureAndStreak_OldSavesStartAtZero()
        {
            var data = new SaveData { swipePressure = 7, quickSwipePressure = 3, noRiskStreak = 2 };
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            var p = new SwipePressure(_tuning);
            var s = new NoRiskStreak();
            p.LoadState(loaded.swipePressure, loaded.quickSwipePressure);
            s.LoadState(loaded.noRiskStreak);
            Assert.AreEqual(7, p.Pressure);
            Assert.AreEqual(3, p.QuickPressure);
            Assert.AreEqual(2, s.Count);

            var old = JsonUtility.FromJson<SaveData>("{\"gold\":5}");
            p.LoadState(old.swipePressure, old.quickSwipePressure);
            s.LoadState(old.noRiskStreak);
            Assert.AreEqual(0, p.Pressure);
            Assert.AreEqual(0, p.QuickPressure);
            Assert.AreEqual(0, s.Count);
        }
    }
}
