using System;
using System.Collections.Generic;
using DoomScroller.Combat;
using DoomScroller.CombatCore;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA coverage for the feed win-odds badge (task 002): exhaustive enum sweeps, label
    // hygiene, and cross-checks between FeedBadge and WinOddsEstimator. Plain C# only.
    public class FeedBadgeCoverageTests
    {
        // Expected visibility for every EncounterType. Keyed explicitly so that appending a
        // new enum member fails EveryEncounterType_IsClassified until someone decides.
        private static readonly Dictionary<EncounterType, bool> ExpectedVisible = new Dictionary<EncounterType, bool>
        {
            { EncounterType.Treasure, false },
            { EncounterType.Enemy, true },
            { EncounterType.Dungeon, false },
            { EncounterType.Tavern, false },
            { EncounterType.Resource, false },
            { EncounterType.Landing, false },
            { EncounterType.WanderingMerchant, false },
            { EncounterType.Ambush, true },
            { EncounterType.Boss, true },
            { EncounterType.RegionGate, false },
        };

        private static EncounterData MakeEncounter(EncounterType type, int hp, int dmg, float speed)
        {
            var data = ScriptableObject.CreateInstance<EncounterData>();
            data.type = type;
            data.enemyHealth = hp;
            data.enemyAttackDamage = dmg;
            data.enemyAttackSpeed = speed;
            return data;
        }

        [Test]
        public void EveryEncounterType_IsClassified()
        {
            var all = (EncounterType[])Enum.GetValues(typeof(EncounterType));
            Assert.AreEqual(all.Length, ExpectedVisible.Count, "New EncounterType added; decide its badge visibility.");
            foreach (var type in all)
            {
                Assert.IsTrue(ExpectedVisible.ContainsKey(type), type.ToString());
            }
        }

        [Test]
        public void IsVisible_AgreesWithEstimatorIsNonFight_ForEveryType()
        {
            // Drift guard: the badge must be hidden exactly where the estimator skips the sim.
            foreach (var type in (EncounterType[])Enum.GetValues(typeof(EncounterType)))
            {
                Assert.AreEqual(!WinOddsEstimator.IsNonFight(type), FeedBadge.IsVisible(type), type.ToString());
            }
        }

        [Test]
        public void HiddenBadge_TypesShortCircuitWithoutSimulating()
        {
            // Hidden badges come from non-fight types; those must return Likely without touching
            // loadout/attributes (null would throw if a fight ran). Visible types must simulate.
            foreach (var pair in ExpectedVisible)
            {
                var data = MakeEncounter(pair.Key, 100000, 500, 3f);
                if (pair.Value)
                {
                    Assert.Throws<ArgumentNullException>(() =>
                        WinOddsEstimator.Estimate(null, null, 100, data, 1), pair.Key.ToString());
                }
                else
                {
                    var r = WinOddsEstimator.Estimate(null, null, 100, data, 1);
                    Assert.AreEqual(WinOddsTier.Likely, r.Tier, pair.Key.ToString());
                    Assert.AreEqual(1f, r.WinFraction, 0f, pair.Key.ToString());
                }
            }
        }

        [Test]
        public void Pipeline_StrongLoadout_ShowsLikely()
        {
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 500, attackSpeed: 2f));
            var data = MakeEncounter(EncounterType.Enemy, 20, 1, 0.5f);
            var odds = WinOddsEstimator.Estimate(loadout, new PlayerAttributes(), 1000, data, 1);
            Assert.AreEqual("Likely", FeedBadge.LabelFor(odds.Tier));
        }

        [Test]
        public void Pipeline_HopelessLoadout_ShowsLongShot()
        {
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 1, attackSpeed: 0.5f));
            var data = MakeEncounter(EncounterType.Enemy, 100000, 500, 3f);
            var odds = WinOddsEstimator.Estimate(loadout, new PlayerAttributes(), 50, data, 1);
            Assert.AreEqual("Long shot", FeedBadge.LabelFor(odds.Tier));
        }

        [Test]
        public void Pipeline_NonFightCard_ReportsHiddenAndLikely()
        {
            // A hidden badge still carries a valid tier from the estimator, so SetLocked's
            // re-apply path (new WinOddsResult(0f, _tier)) stays on a real tier.
            var odds = WinOddsEstimator.Estimate(null, null, 100, MakeEncounter(EncounterType.Tavern, 1, 1, 1f), 1);
            Assert.IsFalse(FeedBadge.IsVisible(EncounterType.Tavern));
            Assert.AreEqual("Likely", FeedBadge.LabelFor(odds.Tier));
        }
    }
}
