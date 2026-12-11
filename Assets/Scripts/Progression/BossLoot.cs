using System;
using DoomScroller.Feed;
using DoomScroller.Inventory;

namespace DoomScroller.Progression
{
    // The boss's key item: a chance drop on every win, scaled by current max HP like every
    // other reward (RewardScaling). The boss's loot package itself is its lootTable.
    public static class BossLoot
    {
        public static bool KeyItemDrops(float chance, float factor, Random rng)
        {
            var p = Math.Max(0f, Math.Min(1f, chance)) * Math.Max(0f, Math.Min(1f, factor));
            return p > 0f && (rng ?? new Random()).NextDouble() < p;
        }

        // Null when the boss has no key item or the roll fails.
        public static ItemData RollKeyItem(EncounterData boss, float factor, Random rng)
        {
            if (boss == null || boss.type != EncounterType.Boss || boss.keyItem == null ||
                !KeyItemDrops(boss.keyItemDropChance, factor, rng))
            {
                return null;
            }

            return MaterialGenerator.GenerateFromDefinition(boss.keyItem, boss.keyItemRarity);
        }
    }
}
