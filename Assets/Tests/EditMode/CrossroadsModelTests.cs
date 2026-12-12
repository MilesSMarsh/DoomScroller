using System.Collections.Generic;
using DoomScroller.Feed;
using DoomScroller.Progression;
using DoomScroller.UI;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class CrossroadsModelTests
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

        private RegionDefinition Region(string id, int order, string name)
        {
            var r = ScriptableObject.CreateInstance<RegionDefinition>();
            r.regionId = id;
            r.order = order;
            r.displayName = name;
            _made.Add(r);
            return r;
        }

        private EncounterData Boss(string id)
        {
            var b = ScriptableObject.CreateInstance<EncounterData>();
            b.name = id;
            _made.Add(b);
            return b;
        }

        private CrossroadsModel Model(out RegionProgress progress) => Model(out progress, out _);

        private CrossroadsModel Model(out RegionProgress progress, out BossProgress bosses)
        {
            var gv = Region("green_valley", 1, "Green Valley");
            gv.boss = Boss("gv_boss");
            var forest = Region("forest", 2, "Forest");
            forest.boss = Boss("forest_boss");
            var catalog = new RegionCatalog(new[] { forest, gv, Region("hollow", 3, "Hollow") });
            progress = new RegionProgress(catalog);
            bosses = new BossProgress();
            return new CrossroadsModel(progress, bosses);
        }

        [Test]
        public void Rows_AreInOrder_WithStates()
        {
            var model = Model(out var progress);
            progress.Unlock("forest");

            var rows = model.Rows();

            Assert.AreEqual(new[] { "green_valley", "forest", "hollow" }, rows.ConvertAll(r => r.Id).ToArray());
            Assert.AreEqual(RegionRowState.Current, rows[0].State);
            Assert.AreEqual(RegionRowState.Unlocked, rows[1].State);
            Assert.AreEqual(RegionRowState.Locked, rows[2].State);
            Assert.IsFalse(rows[0].CanTravel);
            Assert.IsTrue(rows[1].CanTravel);
            Assert.IsFalse(rows[2].CanTravel);
        }

        [Test]
        public void Travel_ToUnlocked_ChangesCurrent_AndMarksNewCurrent()
        {
            var model = Model(out var progress);
            progress.Unlock("forest");

            Assert.IsTrue(model.Travel("forest"));

            Assert.AreEqual("forest", progress.Current);
            Assert.AreEqual(RegionRowState.Current, model.Rows()[1].State);
        }

        [Test]
        public void Travel_ToLocked_IsRefused()
        {
            var model = Model(out var progress);

            Assert.IsFalse(model.Travel("hollow"));
            Assert.AreEqual("green_valley", progress.Current);
        }

        [Test]
        public void ExtraText_Hook_FeedsRows()
        {
            var model = Model(out _);
            model.ExtraText = r => r.regionId == "forest" ? "Boss defeated" : null;

            var rows = model.Rows();

            Assert.AreEqual("", rows[0].Extra);
            Assert.AreEqual("Boss defeated", rows[1].Extra);
        }

        [Test]
        public void NoRegionAssets_HasNoRows_AndIsUnavailable()
        {
            var model = new CrossroadsModel(new RegionProgress(new RegionCatalog(null)), new BossProgress());

            Assert.IsFalse(model.IsAvailable);
            Assert.IsEmpty(model.Rows());
        }

        [Test]
        public void IsAvailable_FalseBeforeGreenValleyBossWin()
        {
            var model = Model(out _, out var bosses);
            Assert.IsFalse(model.IsAvailable);

            bosses.ApplyFightResponse("gv_boss", 100, 0, false, null);
            Assert.IsFalse(model.IsAvailable);
        }

        [Test]
        public void IsAvailable_TrueAfterGreenValleyBossWin()
        {
            var model = Model(out _, out var bosses);

            bosses.ApplyFightResponse("gv_boss", 1000, 1, true, "gate");

            Assert.IsTrue(model.IsAvailable);
        }

        [Test]
        public void IsAvailable_FalseForAnotherRegionsBossWinAlone()
        {
            var model = Model(out _, out var bosses);

            bosses.ApplyFightResponse("forest_boss", 1000, 1, true, "gate2");

            Assert.IsFalse(model.IsAvailable);
        }

        // 061: boss and gate wording.
        [Test]
        public void BossText_Percent_NeverZeroWhileAlive_NorFullWhenDamaged()
        {
            Assert.AreEqual(100, BossText.HpPercent(1000, 1000));
            Assert.AreEqual(1, BossText.HpPercent(1, 1000));
            Assert.AreEqual(99, BossText.HpPercent(999, 1000));
            Assert.AreEqual(10, BossText.HpPercent(100, 1000));
            Assert.AreEqual("100/1000 (10%)", BossText.HpLabel(100, 1000));
        }

        [Test]
        public void BossText_Crossroads_StatusAndLockedBossName()
        {
            var model = Model(out var progress, out var bosses);
            var gv = progress.Catalog.Find("green_valley");
            gv.boss.title = "The Warden";
            gv.gate = Boss("gv_gate");

            Assert.AreEqual("Not yet beaten", BossText.CrossroadsStatus(gv, bosses));
            bosses.ApplyFightResponse("gv_boss", 1000, 1, false, null);
            Assert.AreEqual("Beaten", BossText.CrossroadsStatus(gv, bosses));
            bosses.ApplyFightResponse("gv_boss", 1000, 1, true, "gv_gate");
            Assert.AreEqual("Gate open", BossText.CrossroadsStatus(gv, bosses));

            var rows = model.Rows();
            Assert.AreEqual("Gate open", rows[0].Extra);
            Assert.AreEqual("Beat The Warden to unlock", rows[1].Label);
        }

        [Test]
        public void BossText_UnlockLine_OnlyBeforeFirstWin_AndOnlyWithNextRegion()
        {
            Model(out var progress);
            var catalog = progress.Catalog;
            var gv = catalog.Find("green_valley");
            gv.gate = Boss("gv_gate");
            gv.gate.targetRegionId = "forest";

            Assert.AreEqual("Beat it to unlock Forest", BossText.UnlockLine(gv.boss, catalog, 0));
            Assert.AreEqual("", BossText.UnlockLine(gv.boss, catalog, 1));
            gv.gate.targetRegionId = "nowhere";
            Assert.AreEqual("", BossText.UnlockLine(gv.boss, catalog, 0));
        }

        [Test]
        public void BossText_ClosedGate_AndDamageSummary()
        {
            Assert.AreEqual("The road to the Desert isn't open yet", BossText.GateClosedLine("Desert"));
            Assert.AreEqual("Damage dealt: 600\nBoss HP left: 400/1000 (40%)", BossText.DamageSummary(1000, 400, 1000));
            Assert.AreEqual("Damage dealt: 100\nBoss HP left: 0/1000 (0%)", BossText.DamageSummary(100, 0, 1000));
        }
    }
}
