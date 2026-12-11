using System.Collections.Generic;
using System.Linq;
using DoomScroller.Feed;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace DoomScroller.Tests.EditMode
{
    public class RegionTests
    {
        private readonly List<Object> _made = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made)
            {
                Object.DestroyImmediate(o);
            }

            _made.Clear();
        }

        private EncounterData Card(string name, EncounterType type, int hp = 50, int dmg = 8, int xp = 60)
        {
            var e = ScriptableObject.CreateInstance<EncounterData>();
            e.name = name;
            e.type = type;
            e.enemyHealth = hp;
            e.enemyAttackDamage = dmg;
            e.baseXpReward = xp;
            e.resourceThresholds = new[] { new ResourceThreshold() };
            _made.Add(e);
            return e;
        }

        private RegionDefinition Region(string id, int order, params EncounterData[] cards)
        {
            var r = ScriptableObject.CreateInstance<RegionDefinition>();
            r.regionId = id;
            r.order = order;
            r.cards = cards;
            _made.Add(r);
            return r;
        }

        [Test]
        public void TypeWeights_AreRespected_Over10kDraws()
        {
            var region = Region("a", 1,
                Card("e1", EncounterType.Enemy), Card("e2", EncounterType.Enemy),
                Card("t1", EncounterType.Treasure), Card("r1", EncounterType.Resource));
            region.typeWeights = new[]
            {
                new RegionTypeWeight { type = EncounterType.Enemy, weight = 60 },
                new RegionTypeWeight { type = EncounterType.Treasure, weight = 30 },
                new RegionTypeWeight { type = EncounterType.Resource, weight = 10 },
            };
            var drawer = new RegionFeedDrawer(new System.Random(42), region.cards, region.typeWeights);

            var counts = new Dictionary<EncounterType, int>();
            for (var i = 0; i < 10000; i++)
            {
                Assert.IsTrue(drawer.TryDraw(false, out var c));
                counts[c.type] = counts.GetValueOrDefault(c.type) + 1;
            }

            Assert.AreEqual(0.60, counts[EncounterType.Enemy] / 10000.0, 0.02);
            Assert.AreEqual(0.30, counts[EncounterType.Treasure] / 10000.0, 0.02);
            Assert.AreEqual(0.10, counts[EncounterType.Resource] / 10000.0, 0.02);
        }

        [Test]
        public void OnlyRegionCardsAreDrawn_AndLandingNeverIs()
        {
            var mine = new[] { Card("e1", EncounterType.Enemy), Card("t1", EncounterType.Treasure), Card("land", EncounterType.Landing) };
            var drawer = new RegionFeedDrawer(new System.Random(1), mine, null);
            var allowed = new HashSet<EncounterData> { mine[0], mine[1] };
            for (var i = 0; i < 500; i++)
            {
                drawer.TryDraw(false, out var c);
                Assert.IsTrue(allowed.Contains(c));
            }
        }

        [Test]
        public void ZeroWeightOrMissingTypes_AreSkipped()
        {
            var cards = new[] { Card("e1", EncounterType.Enemy), Card("t1", EncounterType.Treasure) };
            var weights = new[] { new RegionTypeWeight { type = EncounterType.Enemy, weight = 1 } };
            var drawer = new RegionFeedDrawer(new System.Random(1), cards, weights);
            for (var i = 0; i < 200; i++)
            {
                drawer.TryDraw(false, out var c);
                Assert.AreEqual(EncounterType.Enemy, c.type);
            }
        }

        [Test]
        public void NoAmbushAtFloor_EvenWithHeavyWeight()
        {
            var cards = new[] { Card("a1", EncounterType.Ambush), Card("e1", EncounterType.Enemy) };
            var weights = new[]
            {
                new RegionTypeWeight { type = EncounterType.Ambush, weight = 99 },
                new RegionTypeWeight { type = EncounterType.Enemy, weight = 1 },
            };
            var drawer = new RegionFeedDrawer(new System.Random(5), cards, weights);
            for (var i = 0; i < 500; i++)
            {
                drawer.TryDraw(true, out var c);
                Assert.AreNotEqual(EncounterType.Ambush, c.type);
            }
        }

        [Test]
        public void Travel_RefusesLockedRegion_AndAllowsUnlocked()
        {
            var catalog = new RegionCatalog(new[] { Region("green_valley", 1), Region("forest", 2) });
            var progress = new RegionProgress(catalog);

            Assert.AreEqual("green_valley", progress.Current);
            Assert.IsFalse(progress.TravelTo("forest"));
            Assert.AreEqual("green_valley", progress.Current);

            Assert.IsTrue(progress.Unlock("forest"));
            Assert.IsTrue(progress.TravelTo("forest"));
            Assert.AreEqual("forest", progress.Current);
            Assert.IsFalse(progress.TravelTo("desert"));
        }

        [Test]
        public void OldSave_MissingFields_LoadsOrderOneRegion()
        {
            var catalog = new RegionCatalog(new[] { Region("forest", 2), Region("green_valley", 1) });
            var progress = new RegionProgress(catalog);
            progress.Unlock("forest");
            progress.TravelTo("forest");

            var save = JsonUtility.FromJson<SaveData>("{\"gold\":5}");
            progress.LoadState(save.currentRegionId, save.unlockedRegionIds);

            Assert.AreEqual("green_valley", progress.Current);
            CollectionAssert.AreEqual(new[] { "green_valley" }, progress.Unlocked);
        }

        [Test]
        public void SavedCurrentLockedOrMissing_FallsBackToOrderOne()
        {
            var catalog = new RegionCatalog(new[] { Region("green_valley", 1), Region("forest", 2) });
            var progress = new RegionProgress(catalog);

            progress.LoadState("forest", new[] { "green_valley" });
            Assert.AreEqual("green_valley", progress.Current);

            progress.LoadState("gone", new[] { "green_valley", "gone" });
            Assert.AreEqual("green_valley", progress.Current);
            CollectionAssert.AreEqual(new[] { "green_valley" }, progress.Unlocked);
        }

        [Test]
        public void SaveRoundTrip_KeepsRegionState()
        {
            var catalog = new RegionCatalog(new[] { Region("green_valley", 1), Region("forest", 2) });
            var progress = new RegionProgress(catalog);
            progress.Unlock("forest");
            progress.TravelTo("forest");

            var data = new SaveData();
            progress.CaptureInto(data);
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));
            var loaded = new RegionProgress(catalog);
            loaded.LoadState(back.currentRegionId, back.unlockedRegionIds);

            Assert.AreEqual("forest", loaded.Current);
            Assert.IsTrue(loaded.IsUnlocked("forest"));
        }

        [Test]
        public void Travel_RaisesChanged_ExactlyOncePerChange()
        {
            var catalog = new RegionCatalog(new[] { Region("green_valley", 1), Region("forest", 2) });
            var progress = new RegionProgress(catalog);
            progress.UnlockAll();
            var n = 0;
            progress.Changed += () => n++;

            progress.TravelTo("forest");
            progress.TravelTo("forest");
            Assert.AreEqual(1, n);
            Assert.IsTrue(progress.TravelToNext());
            Assert.AreEqual("green_valley", progress.Current);
        }

        [Test]
        public void NoRegions_ProgressHasNoCurrent_AndCatalogIsEmpty()
        {
            var progress = new RegionProgress(new RegionCatalog(new RegionDefinition[0]));
            Assert.IsNull(progress.Current);
            Assert.IsFalse(progress.TravelToNext());
        }

        [Test]
        public void Unassigned_ListsEncountersInNoRegion()
        {
            var a = Card("a", EncounterType.Enemy);
            var b = Card("b", EncounterType.Enemy);
            var land = Card("land", EncounterType.Landing);
            var catalog = new RegionCatalog(new[] { Region("green_valley", 1, a) });
            CollectionAssert.AreEqual(new[] { b }, catalog.Unassigned(new[] { a, b, land }));
        }

        [Test]
        public void Validate_ReportsOutOfRangeEnemyCards_OnlyEnemyTypes()
        {
            var ok = Card("ok", EncounterType.Enemy, 50, 8, 60);
            var bad = Card("bad", EncounterType.Ambush, 500, 8, 60);
            var treasure = Card("chest", EncounterType.Treasure, 9999, 999, 9999);
            var region = Region("green_valley", 1, ok, bad, treasure);
            region.enemyHealth = new IntRange(20, 100);
            region.enemyAttackDamage = new IntRange(5, 11);
            region.baseXpReward = new IntRange(50, 140);

            var problems = region.Validate();

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("bad", problems[0]);
            StringAssert.Contains("enemyHealth", problems[0]);
        }

        // Travel's feed reset is FeedController.RebuildForRegion, which needs a scene; the
        // data rule it relies on is that a new region's drawer holds none of the old cards.
        [Test]
        public void NewRegionDrawer_NeverReturnsOldRegionCards()
        {
            var oldCards = new[] { Card("old1", EncounterType.Enemy), Card("old2", EncounterType.Treasure) };
            var newCards = new[] { Card("new1", EncounterType.Enemy), Card("new2", EncounterType.Treasure) };
            var rng = new System.Random(3);
            var oldDrawer = new RegionFeedDrawer(rng, oldCards, null);
            for (var i = 0; i < 10; i++)
            {
                oldDrawer.TryDraw(false, out _);
            }

            var drawer = new RegionFeedDrawer(rng, newCards, null);
            for (var i = 0; i < 200; i++)
            {
                drawer.TryDraw(false, out var c);
                CollectionAssert.DoesNotContain(oldCards, c);
            }
        }
    }
}
