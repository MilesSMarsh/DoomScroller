using System;
using DoomScroller.Feed;

namespace DoomScroller.Progression
{
    // No farming streaks (GDD): consecutive no-risk plays (Treasure/Resource) make Treasure and
    // Resource cards rarer in the feed (SwipePressure.WeightMultiplier), never pay less.
    // Skipping cards between plays doesn't reset it; committing a fight or Dungeon does.
    public class NoRiskStreak
    {
        // No-risk plays in the current streak.
        public int Count { get; private set; }

        public event Action Changed;

        public static bool IsNoRisk(EncounterType type) =>
            type == EncounterType.Treasure || type == EncounterType.Resource;

        // Called when the player commits to a card.
        public void OnCommit(EncounterType type)
        {
            if (IsNoRisk(type))
            {
                Count++;
                Changed?.Invoke();
                return;
            }

            if (type == EncounterType.Enemy || type == EncounterType.Ambush || type == EncounterType.Boss
                || type == EncounterType.Dungeon)
            {
                Reset();
            }
        }

        public void Reset()
        {
            if (Count != 0)
            {
                Count = 0;
                Changed?.Invoke();
            }
        }

        public void LoadState(int count)
        {
            Count = Math.Max(0, count);
        }
    }
}
