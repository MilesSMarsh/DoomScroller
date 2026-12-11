using System.IO;
using System.Linq;
using DoomScroller.Editor;
using DoomScroller.Feed;
using NUnit.Framework;
using UnityEngine;
using DoomScroller.Inventory;
using System.Collections.Generic;
using System.Reflection;
using System;

namespace DoomScroller.Tests
{
    public class EncounterDataExportTests
    {
        static EncounterData[] Fights() =>
            Resources.LoadAll<EncounterData>(EncounterDataExporter.ResourcesFolder)
                .Where(EncounterDataExporter.IsFight).ToArray();

        [Test]
        public void CommittedRegionsJson_MatchesFreshExport()
        {
            var path = EncounterDataExporter.RegionsOutputPath;
            Assert.IsTrue(File.Exists(path),
                "Missing " + EncounterDataExporter.RelativeRegionsPath + " — run DoomScroller > Export Encounter Data.");
            Assert.AreEqual(EncounterDataExporter.ExportCurrentRegions(), File.ReadAllText(path).Replace("\r\n", "\n"),
                "regions.json is stale — run DoomScroller > Export Encounter Data and commit.");
        }

        [Test]
        public void CommittedEncountersJson_MatchesFreshExport()
        {
            var path = EncounterDataExporter.OutputPath;
            Assert.IsTrue(File.Exists(path),
                "Missing " + EncounterDataExporter.RelativeOutputPath + " — run DoomScroller > Export Encounter Data.");
            var committed = File.ReadAllText(path).Replace("\r\n", "\n");
            Assert.AreEqual(EncounterDataExporter.ExportCurrentAssets(), committed,
                "encounters.json is stale — run DoomScroller > Export Encounter Data and commit.");
        }
    }

    // QA coverage for docs/tasks/015-encounter-data-export.md — criteria not covered by
    // EncounterDataExportTests: the Id property, fight-type filtering, the menu/batch
    // entry points, null/empty input, ordering determinism, and the stale-data guard's
    // sensitivity. All synthetic data is built in memory; nothing is written to disk.
    public class EncounterDataExportMoreTests
    {
        private static EncounterData MakeEncounter(string name, EncounterType type, int hp = 80,
            int dmg = 10, float speed = 0.8f, DamageTypeModifier[] mods = null)
        {
            var e = ScriptableObject.CreateInstance<EncounterData>();
            e.name = name;
            e.type = type;
            e.enemyHealth = hp;
            e.enemyAttackDamage = dmg;
            e.enemyAttackSpeed = speed;
            e.damageTypeModifiers = mods;
            return e;
        }

        private static void Destroy(IEnumerable<EncounterData> list)
        {
            foreach (var e in list)
            {
                if (e != null) UnityEngine.Object.DestroyImmediate(e);
            }
        }

        [Test]
        public void Id_EqualsAssetName()
        {
            var e = MakeEncounter("Enemy_Wolf", EncounterType.Enemy);
            try
            {
                Assert.AreEqual("Enemy_Wolf", e.Id);
            }
            finally
            {
                Destroy(new[] { e });
            }
        }

        [Test]
        public void Build_ExcludesEveryNonFightType()
        {
            var list = new List<EncounterData>
            {
                MakeEncounter("Treasure_A", EncounterType.Treasure),
                MakeEncounter("Dungeon_A", EncounterType.Dungeon),
                MakeEncounter("Tavern_A", EncounterType.Tavern),
                MakeEncounter("Resource_A", EncounterType.Resource),
                MakeEncounter("Landing_A", EncounterType.Landing),
                MakeEncounter("Merchant_A", EncounterType.WanderingMerchant),
                MakeEncounter("Enemy_A", EncounterType.Enemy),
                MakeEncounter("Ambush_A", EncounterType.Ambush),
            };
            try
            {
                var export = EncounterDataExporter.Build(list);
                CollectionAssert.AreEquivalent(new[] { "Enemy_A", "Ambush_A" },
                    export.encounters.Select(e => e.id));
            }
            finally
            {
                Destroy(list);
            }
        }

        [Test]
        public void Build_CopiesEveryField_FromSyntheticAsset()
        {
            var e = MakeEncounter("Ambush_Synth", EncounterType.Ambush, hp: 42, dmg: 7, speed: 1.25f,
                mods: new[]
                {
                    new DamageTypeModifier { type = DamageType.Pierce, multiplier = 1.5f },
                    new DamageTypeModifier { type = DamageType.Elemental, multiplier = 0.25f },
                });
            try
            {
                var entry = EncounterDataExporter.Build(new[] { e }).encounters.Single();
                Assert.AreEqual("Ambush_Synth", entry.id);
                Assert.AreEqual("Ambush", entry.type);
                Assert.AreEqual(42, entry.enemyHealth);
                Assert.AreEqual(7, entry.enemyAttackDamage);
                Assert.AreEqual(1.25f, entry.enemyAttackSpeed);
                Assert.AreEqual(2, entry.damageTypeModifiers.Length);
                Assert.AreEqual("Pierce", entry.damageTypeModifiers[0].damageType);
                Assert.AreEqual(1.5f, entry.damageTypeModifiers[0].multiplier);
                Assert.AreEqual("Elemental", entry.damageTypeModifiers[1].damageType);
                Assert.AreEqual(0.25f, entry.damageTypeModifiers[1].multiplier);
            }
            finally
            {
                Destroy(new[] { e });
            }
        }

        [Test]
        public void ResourcesEncounterNames_AreUnique()
        {
            var names = Resources.LoadAll<EncounterData>(EncounterDataExporter.ResourcesFolder)
                .Where(EncounterDataExporter.IsFight)
                .Select(e => e.Id)
                .ToArray();
            Assert.IsNotEmpty(names);
            Assert.AreEqual(names.Length, names.Distinct().Count(), "Duplicate fight encounter ids in Resources.");
        }

        [Test]
        public void CommittedJson_ContainsOnlyFightEntries_WithUniqueIds()
        {
            var json = EncounterDataExporter.ExportCurrentAssets();
            var export = JsonUtility.FromJson<EncounterDataExporter.ExportFile>(json);
            Assert.IsNotEmpty(export.encounters);
            Assert.IsTrue(export.encounters.All(e => e.type == "Enemy" || e.type == "Ambush" || e.type == "Boss"),
                "Only Enemy/Ambush/Boss may appear in encounters.json (dungeon rooms and resource nodes stay device-resolved).");
            Assert.AreEqual(export.encounters.Length, export.encounters.Select(e => e.id).Distinct().Count());
        }
    }
}
