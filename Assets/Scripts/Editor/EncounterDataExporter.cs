using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DoomScroller.Feed;
using UnityEditor;
using UnityEngine;

namespace DoomScroller.Editor
{
    // Writes the fight-type encounters' combat stats to Server/data/encounters.json so the
    // server reads the same authored assets the game does.
    public static class EncounterDataExporter
    {
        public const string ResourcesFolder = "Encounters";
        public const string RelativeOutputPath = "Server/data/encounters.json";
        public const string RelativeRegionsPath = "Server/data/regions.json";

        [Serializable]
        public class ModifierEntry
        {
            public string damageType;
            public float multiplier;
        }

        [Serializable]
        public class EncounterEntry
        {
            public string id;
            public string type;
            public int enemyHealth;
            public int enemyAttackDamage;
            public float enemyAttackSpeed;
            public ModifierEntry[] damageTypeModifiers;

            // Boss only; 0 for every other type.
            public float bossHpRegenPercentPerHour;
        }

        [Serializable]
        public class RegionEntry
        {
            public string id;
            public int order;
            public string[] cardIds;
            public string bossId;
            public string gateId;
            public string gateTargetRegionId;
        }

        [Serializable]
        public class RegionsFile
        {
            public RegionEntry[] regions;
        }

        [Serializable]
        public class ExportFile
        {
            public EncounterEntry[] encounters;
        }

        public static bool IsFight(EncounterData e) =>
            e.type == EncounterType.Enemy || e.type == EncounterType.Ambush || e.type == EncounterType.Boss;

        public static ExportFile Build(IEnumerable<EncounterData> all)
        {
            var entries = all
                .Where(e => e != null && IsFight(e))
                .OrderBy(e => e.Id, StringComparer.Ordinal)
                .Select(e => new EncounterEntry
                {
                    id = e.Id,
                    type = e.type.ToString(),
                    enemyHealth = e.enemyHealth,
                    enemyAttackDamage = e.enemyAttackDamage,
                    enemyAttackSpeed = e.enemyAttackSpeed,
                    bossHpRegenPercentPerHour = e.type == EncounterType.Boss ? e.bossHpRegenPercentPerHour : 0f,
                    damageTypeModifiers = (e.damageTypeModifiers ?? new DamageTypeModifier[0])
                        .Select(m => new ModifierEntry { damageType = m.type.ToString(), multiplier = m.multiplier })
                        .ToArray(),
                })
                .ToArray();
            return new ExportFile { encounters = entries };
        }

        public static string ToJson(IEnumerable<EncounterData> all) =>
            JsonUtility.ToJson(Build(all), true) + "\n";

        public static string ExportCurrentAssets() =>
            ToJson(Resources.LoadAll<EncounterData>(ResourcesFolder));

        public static RegionsFile BuildRegions(IEnumerable<RegionDefinition> all) =>
            new RegionsFile
            {
                regions = new RegionCatalog(all).Regions.Select(r => new RegionEntry
                {
                    id = r.regionId,
                    order = r.order,
                    cardIds = (r.cards ?? new EncounterData[0]).Where(c => c != null).Select(c => c.Id).ToArray(),
                    bossId = r.boss != null ? r.boss.Id : "",
                    gateId = r.gate != null ? r.gate.Id : "",
                    gateTargetRegionId = r.gate != null ? r.gate.targetRegionId ?? "" : "",
                }).ToArray()
            };

        public static string RegionsToJson(IEnumerable<RegionDefinition> all) =>
            JsonUtility.ToJson(BuildRegions(all), true) + "\n";

        public static string ExportCurrentRegions() =>
            RegionsToJson(Resources.LoadAll<RegionDefinition>(RegionDefinition.ResourcesPath));

        public static string RegionsOutputPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", RelativeRegionsPath));

        public static string OutputPath =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", RelativeOutputPath));

        public static void WriteFile()
        {
            var path = OutputPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, ExportCurrentAssets());
            File.WriteAllText(RegionsOutputPath, ExportCurrentRegions());
            Debug.Log("Exported encounters to " + path + " and regions to " + RegionsOutputPath);
        }

        [MenuItem("DoomScroller/Export Encounter Data")]
        public static void ExportMenu() => WriteFile();

        // Batch: Unity -batchmode -quit -executeMethod DoomScroller.Editor.EncounterDataExporter.ExportBatch
        public static void ExportBatch()
        {
            try { WriteFile(); }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }
    }
}
