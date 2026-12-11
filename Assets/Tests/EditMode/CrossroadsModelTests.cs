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
        public void LockedRow_HasGateLabel_OthersDont()
        {
            var model = Model(out var progress);
            progress.Unlock("forest");

            var rows = model.Rows();

            Assert.AreEqual("Beat the previous region's boss to unlock", rows[2].Label);
            Assert.AreEqual("", rows[0].Label);
            Assert.AreEqual("", rows[1].Label);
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
    }
}
