using System;
using System.Collections.Generic;
using DoomScroller.Feed;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA for 054 edge cases not covered by SwipePressureTests: exact boundaries, null/empty
    // tuning arrays, clamping on load, the shipped FeedTuning asset, and monotone draw shares.
    public class SwipePressureQaTests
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
        public void Pressure_IncrementsOncePerSwipe_AndFiresChanged()
        {
            var p = new SwipePressure(_tuning);
            var fired = 0;
            p.Changed += () => fired++;
            p.RegisterSwipePast(0f);
            p.RegisterSwipePast(0f);
            p.RegisterSwipePast(10f);
            Assert.AreEqual(3, p.Pressure);
            Assert.AreEqual(2, p.QuickPressure);
            Assert.AreEqual(3, fired);
        }

        [Test]
        public void Multipliers_AtZeroPressure_AreIdentity()
        {
            var p = new SwipePressure(_tuning);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Treasure));
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Resource));
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Ambush));
        }

        [Test]
        public void TreasureMultiplier_FallsLinearly_UntilFloor()
        {
            var p = new SwipePressure(_tuning);
            // Stay above the floor for a few steps and check the exact formula.
            for (var n = 1; n <= 3; n++)
            {
                p.RegisterSwipePast(10f);
                var expected = 1f - n * _tuning.treasureResourceDropPerPressure;
                Assert.AreEqual(expected, p.WeightMultiplier(EncounterType.Treasure), 1e-5f, $"pressure {n}");
            }
        }

        [Test]
        public void AmbushMultiplier_RisesWithQuickPressure_ToCap_AndSlowSwipesDoNotRaiseIt()
        {
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(_tuning.quickSwipeSeconds + 5f);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Ambush), 1e-5f, "slow swipe must not raise Ambush");

            p.RegisterSwipePast(0f);
            Assert.AreEqual(1f + _tuning.ambushRisePerQuickPressure, p.WeightMultiplier(EncounterType.Ambush), 1e-5f);

            for (var i = 0; i < 1000; i++)
            {
                p.RegisterSwipePast(0f);
            }

            Assert.AreEqual(Math.Max(1f, _tuning.ambushMultiplierCap), p.WeightMultiplier(EncounterType.Ambush), 1e-5f);
        }

        [Test]
        public void Pressure_LowersTreasureResourceShare_MonotonicallyAcrossLevels()
        {
            var previous = float.MaxValue;
            foreach (var swipes in new[] { 0, 5, 40 })
            {
                var p = new SwipePressure(_tuning);
                for (var i = 0; i < swipes; i++)
                {
                    p.RegisterSwipePast(10f); // slow swipes: Treasure/Resource pressure only
                }

                var share = TreasureResourceShare(Drawer(11), p, 4000);
                Assert.LessOrEqual(share, previous + 0.02f, $"share rose at {swipes} swipes");
                previous = share;
            }

        }

        [Test]
        public void Ambush_NeverDrawn_AtFloor_EvenAtMaxQuickPressure()
        {
            var p = new SwipePressure(_tuning);
            for (var i = 0; i < 500; i++)
            {
                p.RegisterSwipePast(0f);
            }

            var drawer = Drawer(21);
            for (var i = 0; i < 1000; i++)
            {
                Assert.IsTrue(drawer.TryDraw(true, out var card, p));
                Assert.AreNotEqual(EncounterType.Ambush, card.type);
            }
        }

        [Test]
        public void Reset_WhenAlreadyZero_DoesNotFireChanged()
        {
            var p = new SwipePressure(_tuning);
            var fired = 0;
            p.Changed += () => fired++;
            p.Reset();
            Assert.AreEqual(0, fired);
        }

        [Test]
        public void Reset_ClearsBothCounters_AndDrawsReturnToCalm()
        {
            var p = new SwipePressure(_tuning);
            for (var i = 0; i < 20; i++)
            {
                p.RegisterSwipePast(0f);
            }

            p.Reset();
            Assert.AreEqual(0, p.Pressure);
            Assert.AreEqual(0, p.QuickPressure);
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Treasure));
            Assert.AreEqual(1f, p.WeightMultiplier(EncounterType.Ambush));
        }

        [Test]
        public void OnCommit_NullCard_DoesNotReset()
        {
            var p = new SwipePressure(_tuning);
            p.RegisterSwipePast(0f);
            p.OnCommit(null);
            Assert.AreEqual(1, p.Pressure);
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
        public void Streak_ChangedFiresOnIncrementAndReset_NotOnNonNoRiskCommit()
        {
            var s = new NoRiskStreak();
            var fired = 0;
            s.Changed += () => fired++;
            s.OnCommit(EncounterType.Treasure);
            s.OnCommit(EncounterType.Tavern);
            Assert.AreEqual(1, fired);
            s.OnCommit(EncounterType.Enemy);
            Assert.AreEqual(2, fired);
            s.OnCommit(EncounterType.Enemy); // already 0: no change event
            Assert.AreEqual(2, fired);
        }

        [Test]
        public void Streak_TypeHelper_OnlyTreasureAndResourceAreNoRisk()
        {
            Assert.IsTrue(NoRiskStreak.IsNoRisk(EncounterType.Treasure));
            Assert.IsTrue(NoRiskStreak.IsNoRisk(EncounterType.Resource));
            Assert.IsFalse(NoRiskStreak.IsNoRisk(EncounterType.Enemy));
            Assert.IsFalse(NoRiskStreak.IsNoRisk(EncounterType.WanderingMerchant));
        }

        [Test]
        public void Streak_LoadState_NegativeClampsToZero()
        {
            var s = new NoRiskStreak();
            s.LoadState(-3);
            Assert.AreEqual(0, s.Count);
        }

        // --- Save shape and shipped data ---

        [Test]
        public void SaveData_FullRoundTrip_PreservesPressureAndStreak()
        {
            var data = new SaveData { swipePressure = 12, quickSwipePressure = 4, noRiskStreak = 3 };
            var json = JsonUtility.ToJson(data);
            StringAssert.Contains("\"swipePressure\":12", json);
            var loaded = JsonUtility.FromJson<SaveData>(json);
            Assert.AreEqual(12, loaded.swipePressure);
            Assert.AreEqual(4, loaded.quickSwipePressure);
            Assert.AreEqual(3, loaded.noRiskStreak);
        }

        [Test]
        public void FeedTuning_ShippedAsset_LoadsFromResources_WithSaneValues()
        {
            var asset = Resources.Load<FeedTuning>(FeedTuning.ResourcesPath);
            Assert.IsNotNull(asset, "Resources/FeedTuning.asset must exist");
            Assert.GreaterOrEqual(asset.treasureResourceFloor, 0f);
            Assert.LessOrEqual(asset.treasureResourceFloor, 1f);
            Assert.GreaterOrEqual(asset.ambushMultiplierCap, 1f);
            Assert.Greater(asset.noRiskDropPerPlay, 0f);
            Assert.GreaterOrEqual(asset.noRiskStreakFloor, 0f);
            Assert.LessOrEqual(asset.noRiskStreakFloor, 1f);
            Assert.AreSame(asset, FeedTuning.Load());
        }

        [Test]
        public void DifficultyTier_IsOrdinalEasyBaseStretch()
        {
            Assert.Less((int)DifficultyTier.Easy, (int)DifficultyTier.Base);
            Assert.Less((int)DifficultyTier.Base, (int)DifficultyTier.Stretch);
        }
    }
}
