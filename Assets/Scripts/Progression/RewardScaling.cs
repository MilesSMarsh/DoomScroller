using System;
using System.Collections.Generic;
using System.Linq;

namespace DoomScroller.Progression
{
    // Rewards shrink in line with current max HP (GDD: Rewards scale with max HP): a player
    // debuffed to 90% earns 90%, at the 20% floor 20%. Plain C# so it tests without a scene.
    // Apply once per reward path, at the point the reward is granted; multiply with any
    // other multiplier (e.g. a streak bonus) rather than replacing it.
    public static class RewardScaling
    {
        public static float Factor(int currentMax, int trueMax)
        {
            if (trueMax <= 0)
            {
                return 1f;
            }

            return Math.Max(0f, Math.Min(1f, currentMax / (float)trueMax));
        }

        public static float Factor(PlayerHealth health)
        {
            return health == null ? 1f : Factor(health.CurrentMaxHealth, health.TrueMaxHealth);
        }

        // XP or gold, rounded to the nearest whole number, never negative.
        public static int ScaleAmount(int amount, float factor)
        {
            if (amount <= 0)
            {
                return 0;
            }

            return Math.Max(0, (int)Math.Round(amount * (double)factor, MidpointRounding.AwayFromZero));
        }

        // Each rolled item is kept independently with probability = factor.
        public static T[] KeepItems<T>(IEnumerable<T> items, float factor, Random rng)
        {
            if (items == null)
            {
                return Array.Empty<T>();
            }

            rng ??= new Random();
            return items.Where(_ => factor >= 1f || rng.NextDouble() < factor).ToArray();
        }

        // Count version for materials that are generated one at a time.
        public static int KeepCount(int count, float factor, Random rng)
        {
            rng ??= new Random();
            var kept = 0;
            for (var i = 0; i < count; i++)
            {
                if (factor >= 1f || rng.NextDouble() < factor)
                {
                    kept++;
                }
            }

            return kept;
        }
    }
}
