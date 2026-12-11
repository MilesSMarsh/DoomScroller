using System.Collections.Generic;
using System.Linq;
using DoomScroller.Combat;
using DoomScroller.Editor;
using DoomScroller.CombatCore;
using DoomScroller.Feed;
using DoomScroller.Inventory;
using DoomScroller.Progression;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    public class BossDataTests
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

        private T Make<T>() where T : ScriptableObject
        {
            var o = ScriptableObject.CreateInstance<T>();
            _made.Add(o);
            return o;
        }

        private MaterialDefinition Mat(string name, bool bossDrop)
        {
            var m = Make<MaterialDefinition>();
            m.materialName = name;
            m.bossDrop = bossDrop;
            return m;
        }

        private EncounterData Enc(string name, EncounterType type, int hp = 50, int dmg = 8)
        {
            var e = Make<EncounterData>();
            e.name = name;
            e.type = type;
            e.enemyHealth = hp;
            e.enemyAttackDamage = dmg;
            return e;
        }

        [Test]
        public void EncounterType_NewValuesAppendedKeepingOrdinals()
        {
            Assert.AreEqual(0, (int)EncounterType.Treasure);
            Assert.AreEqual(7, (int)EncounterType.Ambush);
            Assert.AreEqual(8, (int)EncounterType.Boss);
            Assert.AreEqual(9, (int)EncounterType.RegionGate);
        }

        [Test]
        public void MaterialDefinition_BossDropDefaultsFalse()
        {
            Assert.IsFalse(Make<MaterialDefinition>().bossDrop);
        }

        [Test]
        public void Drawer_NeverDrawsBossOrGate()
        {
            var cards = new[]
            {
                Enc("e", EncounterType.Enemy), Enc("b", EncounterType.Boss), Enc("g", EncounterType.RegionGate)
            };
            var drawer = new RegionFeedDrawer(new System.Random(1), cards);
            for (var i = 0; i < 200; i++)
            {
                Assert.IsTrue(drawer.TryDraw(false, out var card));
                Assert.AreEqual(EncounterType.Enemy, card.type);
                Assert.AreEqual(EncounterType.Enemy, drawer.DrawAny().type);
            }

            Assert.IsFalse(new RegionFeedDrawer(new System.Random(1), cards.Skip(1)).HasCards);
        }

        [Test]
        public void RegionDefaults_ForBossAndGate()
        {
            var r = Make<RegionDefinition>();
            Assert.AreEqual(20, r.bossGuaranteeAfterCards);
            Assert.AreEqual(20, r.gateGuaranteeAfterCards);
        }

        [Test]
        public void Validation_GateTargetingOwnRegion_IsAnError()
        {
            var r = Make<RegionDefinition>();
            r.regionId = "a";
            r.gate = Enc("g", EncounterType.RegionGate);
            r.gate.targetRegionId = "a";
            Assert.That(r.ValidateBossAndGate(), Has.Some.Contain("own region"));
        }

        [Test]
        public void Validation_GateTargetWithNoRegionAsset_IsInfoNotError()
        {
            var r = Make<RegionDefinition>();
            r.regionId = "a";
            r.gate = Enc("g", EncounterType.RegionGate);
            r.gate.targetRegionId = "desert";
            var info = new List<string>();
            Assert.IsEmpty(r.ValidateBossAndGate(new RegionCatalog(new[] { r }), info));
            Assert.That(info, Has.Some.Contain("desert"));

            var target = Make<RegionDefinition>();
            target.regionId = "desert";
            info.Clear();
            Assert.IsEmpty(r.ValidateBossAndGate(new RegionCatalog(new[] { r, target }), info));
            Assert.IsEmpty(info);
        }

        [Test]
        public void Validation_BossMustExceedRegionRange_AndIsNotCountedInEnemyChecks()
        {
            var r = Make<RegionDefinition>();
            r.regionId = "a";
            r.enemyHealth = new IntRange(10, 100);
            r.enemyAttackDamage = new IntRange(1, 10);
            r.boss = Enc("b", EncounterType.Boss, hp: 100, dmg: 20);
            Assert.That(r.ValidateBossAndGate(), Has.Some.Contain("enemyHealth"));
            Assert.That(r.ValidateBossAndGate(), Has.None.Contain("enemyAttackDamage"));
            r.boss.enemyHealth = 400;
            Assert.IsEmpty(r.ValidateBossAndGate());
            r.cards = new[] { r.boss };
            Assert.IsEmpty(r.Validate());
        }

        [Test]
        public void StartHp_DefaultMatchesExplicitMax_AndIsDeterministic()
        {
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 6, attackSpeed: 1f));
            var attrs = new PlayerAttributes();
            var a = CombatSimulator.Resolve(FightInputBuilder.Build(loadout, attrs, null, 100, 5, 60, 4, 1f, null, true));
            var b = CombatSimulator.Resolve(FightInputBuilder.Build(loadout, attrs, null, 100, 5, 60, 4, 1f, null, true, 60));
            Assert.AreEqual(JsonUtility.ToJson(a), JsonUtility.ToJson(b));
            Assert.AreEqual(JsonUtility.ToJson(a),
                JsonUtility.ToJson(CombatSimulator.Resolve(FightInputBuilder.Build(loadout, attrs, null, 100, 5, 60, 4, 1f, null, true))));
        }

        [Test]
        public void StartHp_LowerStartIsShorterFight_ReportsFinalEnemyHp_AndRoundTrips()
        {
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 1, attackSpeed: 1f));
            var attrs = new PlayerAttributes();
            var input = FightInputBuilder.Build(loadout, attrs, null, 5, 3, 1000, 50, 1f, null, true, 400);
            Assert.AreEqual(400, input.enemy.startHp);
            var back = JsonUtility.FromJson<FightInput>(JsonUtility.ToJson(input));
            Assert.AreEqual(400, back.enemy.startHp);

            var result = CombatSimulator.Resolve(input);
            Assert.AreEqual(FightOutcome.Loss, result.outcome);
            Assert.LessOrEqual(result.finalEnemyHp, 400);
            Assert.Greater(result.finalEnemyHp, 0);

            var clamped = FightInputBuilder.Build(loadout, attrs, null, 5, 3, 1000, 50, 1f, null, true, 5000);
            Assert.AreEqual(1000, new CombatSimulator(clamped).EnemyHp);
        }

        [Test]
        public void WinOdds_StartHpRaisesOdds_GateIsNonFight()
        {
            var loadout = TestFixtures.MakeLoadout(TestFixtures.MakeWeapon(power: 10, attackSpeed: 1f));
            var attrs = new PlayerAttributes();
            var boss = Enc("b", EncounterType.Boss, hp: 2000, dmg: 12);
            var full = WinOddsEstimator.Estimate(loadout, attrs, 100, boss, 7, 32);
            var low = WinOddsEstimator.Estimate(loadout, attrs, 100, boss, 7, 32, enemyStartHp: 20);
            Assert.Greater(low.WinFraction, full.WinFraction);
            Assert.AreEqual(1f, WinOddsEstimator.Estimate(null, null, 1, Enc("g", EncounterType.RegionGate), 1).WinFraction);
        }

        [Test]
        public void BossDropMaterials_NeverStockedByMarket()
        {
            var key = Mat("Key", true);
            var plain = Mat("Ore", false);
            Assert.IsNull(MarketGenerator.GenerateMaterialItem(new System.Random(1), new[] { key }));
            for (var i = 0; i < 300; i++)
            {
                var item = MarketGenerator.GenerateMaterialItem(new System.Random(i), new[] { key, plain });
                Assert.AreSame(plain, item.materialSource);
            }

            foreach (var d in Resources.LoadAll<MaterialDefinition>("MaterialDefinitions").Where(d => d.bossDrop))
            {
                for (var i = 0; i < 100; i++)
                {
                    Assert.AreNotSame(d, MarketGenerator.GenerateMaterialItem(new System.Random(i))?.materialSource);
                }
            }

            for (var i = 0; i < 100; i++)
            {
                Assert.IsTrue(MarketGenerator.GenerateStock(new System.Random(i))
                    .All(e => e.Item.materialSource == null || !e.Item.materialSource.bossDrop));
            }
        }

        [Test]
        public void BossDropMaterials_NeverInMerchantStock_OrGenericLootRolls()
        {
            var key = Mat("Key", true);
            var plain = Mat("Ore", false);
            for (var i = 0; i < 100; i++)
            {
                Assert.IsTrue(WanderingMerchantGenerator.GenerateStock(new System.Random(i))
                    .All(e => e.Item.category != ItemCategory.Material));
            }

            var table = new LootTable { materials = new[] { key, plain }, minItemCount = 3, maxItemCount = 3 };
            for (var i = 0; i < 200; i++)
            {
                foreach (var item in RewardGenerator.RollLootTable(table, new System.Random(i)))
                {
                    Assert.IsFalse(item.IsBossDrop);
                }
            }
        }

        [Test]
        public void BossDropMaterial_CannotBeSold_ButStacksAndGeneratesNormally()
        {
            var key = Mat("Key", true);
            var ore = Mat("Ore", false);
            var keyItem = MaterialGenerator.GenerateFromDefinition(key, ItemRarity.Runed);
            var oreItem = MaterialGenerator.GenerateFromDefinition(ore, ItemRarity.Plain);
            _made.Add(keyItem);
            _made.Add(oreItem);
            var loadout = new PlayerLoadout(new List<ItemData> { keyItem, oreItem });
            var wallet = new PlayerWallet(0);

            Assert.IsTrue(keyItem.IsBossDrop);
            Assert.AreEqual(ItemCategory.Material, keyItem.category);
            CollectionAssert.DoesNotContain(loadout.GetSellableItems().ToList(), keyItem);
            Assert.IsFalse(loadout.SellItem(keyItem, wallet));
            Assert.AreEqual(0, wallet.Gold);
            Assert.IsTrue(loadout.GetMaterials().Contains(keyItem));
            Assert.IsTrue(loadout.SellItem(oreItem, wallet));
        }

        [Test]
        public void Exporter_WritesBossWithRegen_AndRegionsFile()
        {
            var boss = Enc("Boss_X", EncounterType.Boss, hp: 900, dmg: 30);
            boss.bossHpRegenPercentPerHour = 12.5f;
            var gate = Enc("Gate_Y", EncounterType.RegionGate);
            gate.targetRegionId = "forest";
            var treasure = Enc("T_1", EncounterType.Treasure);
            var enemy = Enc("E_1", EncounterType.Enemy);

            var export = EncounterDataExporter.Build(new[] { boss, gate, treasure, enemy });
            Assert.AreEqual(new[] { "Boss_X", "E_1" }, export.encounters.Select(e => e.id).ToArray());
            var b = export.encounters[0];
            Assert.AreEqual("Boss", b.type);
            Assert.AreEqual(12.5f, b.bossHpRegenPercentPerHour);
            Assert.AreEqual(0f, export.encounters[1].bossHpRegenPercentPerHour);

            var region = Make<RegionDefinition>();
            region.regionId = "green_valley";
            region.order = 1;
            region.cards = new[] { enemy, treasure };
            region.boss = boss;
            region.gate = gate;
            var regions = EncounterDataExporter.BuildRegions(new[] { region }).regions;
            Assert.AreEqual(1, regions.Length);
            Assert.AreEqual("green_valley", regions[0].id);
            Assert.AreEqual(new[] { "E_1", "T_1" }, regions[0].cardIds);
            Assert.AreEqual("Boss_X", regions[0].bossId);
            Assert.AreEqual("Gate_Y", regions[0].gateId);
            Assert.AreEqual("forest", regions[0].gateTargetRegionId);

            region.boss = null;
            region.gate = null;
            var bare = EncounterDataExporter.BuildRegions(new[] { region }).regions[0];
            Assert.AreEqual("", bare.bossId);
            Assert.AreEqual("", bare.gateId);
        }
    }
}
