using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoomScroller.Feed
{
    [Serializable]
    public struct IntRange
    {
        public int min;
        public int max;

        public IntRange(int min, int max)
        {
            this.min = min;
            this.max = max;
        }

        public bool Contains(int value) => value >= min && value <= max;
    }

    // One draw weight for an EncounterType in a region's card mix. A type missing from the
    // list, or with weight <= 0, is never drawn there.
    [Serializable]
    public struct RegionTypeWeight
    {
        public EncounterType type;
        public float weight;
    }

    // A region of the world: the feed draws only from its cards, using its card mix.
    // Assets live in Assets/Resources/Regions/ and are picked up by folder (RegionCatalog).
    // A region opens only through its Region Gate (057/059/060); there is no unlock field
    // here.
    [CreateAssetMenu(menuName = "DoomScroller/Region", fileName = "NewRegion")]
    public class RegionDefinition : ScriptableObject
    {
        public const string ResourcesPath = "Regions";

        [Tooltip("Stable id saved in profiles, e.g. green_valley, forest, desert.")]
        public string regionId;
        public string displayName;
        public string tagline;

        [Tooltip("1 = the starting region, then ascending. The lowest order is unlocked for everyone.")]
        public int order = 1;

        [Header("Difficulty ranges (enemy-type cards must sit inside)")]
        public IntRange enemyHealth = new(1, 9999);
        public IntRange enemyAttackDamage = new(1, 999);
        public IntRange baseXpReward = new(0, 9999);

        [Header("Card mix")]
        public EncounterData[] cards;
        public RegionTypeWeight[] typeWeights;

        [Header("Boss and gate (not in cards; placed by the feed, 060)")]
        public EncounterData boss;
        public EncounterData gate;

        [Tooltip("Placeholder: chance per drawn card that the boss card is offered.")]
        [Range(0f, 1f)] public float bossChancePerCard = 0.05f;

        [Tooltip("The boss is guaranteed after this many cards without one.")]
        public int bossGuaranteeAfterCards = 20;

        [Tooltip("Placeholder: the gate (once unlocked) is guaranteed after this many cards without one.")]
        public int gateGuaranteeAfterCards = 20;

        // Offenders among enemy-type cards (Enemy, Ambush) whose HP, damage or XP fall
        // outside this region's ranges. Empty list = valid.
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (cards == null)
            {
                return problems;
            }

            foreach (var card in cards)
            {
                if (card == null || (card.type != EncounterType.Enemy && card.type != EncounterType.Ambush))
                {
                    continue;
                }

                CheckRange(problems, card, "enemyHealth", card.enemyHealth, enemyHealth);
                CheckRange(problems, card, "enemyAttackDamage", card.enemyAttackDamage, enemyAttackDamage);
                CheckRange(problems, card, "baseXpReward", card.baseXpReward, baseXpReward);
            }

            return problems;
        }

        // Boss/gate problems. Errors: a gate pointing at its own region, wrong card types,
        // boss HP or damage not above the region's enemy range. A target with no region
        // asset is allowed (closed gate); `info` receives a note for it.
        public List<string> ValidateBossAndGate(RegionCatalog catalog = null, List<string> info = null)
        {
            var problems = new List<string>();
            if (boss != null)
            {
                if (boss.type != EncounterType.Boss)
                {
                    problems.Add($"{regionId}: boss {boss.Id} is not of type Boss");
                }

                if (boss.enemyHealth <= enemyHealth.max)
                {
                    problems.Add($"{regionId}: boss {boss.Id} enemyHealth {boss.enemyHealth} not above region range max {enemyHealth.max}");
                }

                if (boss.enemyAttackDamage <= enemyAttackDamage.max)
                {
                    problems.Add($"{regionId}: boss {boss.Id} enemyAttackDamage {boss.enemyAttackDamage} not above region range max {enemyAttackDamage.max}");
                }
            }

            if (gate != null)
            {
                if (gate.type != EncounterType.RegionGate)
                {
                    problems.Add($"{regionId}: gate {gate.Id} is not of type RegionGate");
                }

                if (gate.targetRegionId == regionId)
                {
                    problems.Add($"{regionId}: gate {gate.Id} targets its own region");
                }
                else if (catalog != null && !string.IsNullOrEmpty(gate.targetRegionId) && !catalog.Contains(gate.targetRegionId))
                {
                    info?.Add($"{regionId}: gate {gate.Id} targets '{gate.targetRegionId}', which has no region asset yet (closed gate)");
                }
            }

            return problems;
        }

        private void CheckRange(List<string> problems, EncounterData card, string field, int value, IntRange range)
        {
            if (!range.Contains(value))
            {
                problems.Add($"{regionId}: {card.Id} {field} {value} outside {range.min}-{range.max}");
            }
        }
    }
}
