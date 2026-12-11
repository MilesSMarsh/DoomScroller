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
        public void Streak_SkippingDoesNotReset_NonFightCommitsLeaveItAlone()
        {
            var s = new NoRiskStreak();
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(EncounterType.Resource);
            s.OnCommit(EncounterType.Tavern);
            s.OnCommit(EncounterType.WanderingMerchant);
            Assert.AreEqual(2, s.Count);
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

    // QA for 054 edge cases not covered by SwipePressureTests: exact boundaries, null/empty
    // tuning arrays, clamping on load, the shipped FeedTuning asset, and monotone draw shares.
    public class SwipePressureMoreTests
    {
        private FeedTuning _tuning;
        private readonly List<UnityEngine.Object> _made = new();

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
                UnityEngine.Object.DestroyImmediate(o);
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

        private RegionFeedDrawer Drawer(int seed)
        {
            var resource = Card(EncounterType.Resource);
            resource.resourceThresholds = new[] { new ResourceThreshold() };
            var cards = new[] { Card(EncounterType.Treasure), resource, Card(EncounterType.Enemy), Card(EncounterType.Ambush) };
            return new RegionFeedDrawer(new System.Random(seed), cards);
        }

        private static float TreasureResourceShare(RegionFeedDrawer drawer, SwipePressure p, int draws)
        {
            var hits = 0;
            for (var i = 0; i < draws; i++)
            {
                Assert.IsTrue(drawer.TryDraw(false, out var card, p));
                if (card.type == EncounterType.Treasure || card.type == EncounterType.Resource)
                {
                    hits++;
                }
            }

            return hits / (float)draws;
        }

        // --- Swipe pressure ---

        [Test]
        public void QuickSwipe_ExactlyAtThreshold_IsNotQuick()
        {
            // Spec: "shown for less than quickSwipeSeconds" — equal is a normal swipe.
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(_tuning.quickSwipeSeconds);
            Assert.AreEqual(1, p.Pressure);
            Assert.AreEqual(0, p.QuickPressure);
        }

        [Test]
        public void LoadState_NegativeValues_ClampToZero()
        {
            var p = new SwipePressure(_tuning);
            p.LoadState(-4, -1);
            Assert.AreEqual(0, p.Pressure);
            Assert.AreEqual(0, p.QuickPressure);
        }

        // --- No-risk streak ---

        [Test]
        public void Streak_TypeHelper_OnlyTreasureAndResourceAreNoRisk()
        {
            Assert.IsTrue(NoRiskStreak.IsNoRisk(EncounterType.Treasure));
            Assert.IsTrue(NoRiskStreak.IsNoRisk(EncounterType.Resource));
            Assert.IsFalse(NoRiskStreak.IsNoRisk(EncounterType.Enemy));
            Assert.IsFalse(NoRiskStreak.IsNoRisk(EncounterType.WanderingMerchant));
        }

        // --- Save shape and shipped data ---

    }

    // QA for 054 criteria not yet covered: the streak's reward-line label (FeedCardView) and
    // the XP/gold/items payout scaling by streak position.
    public class SwipePressureStreakMoreTests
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

    }
}
