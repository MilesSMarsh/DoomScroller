using System;
using DoomScroller.Progression;

namespace DoomScroller.Feed
{
    // Skimming the feed costs something (GDD: Swiping has a cost). Each card swiped past
    // without committing adds pressure, a quick swipe adds quick-swipe pressure too.
    // Pressure and the no-risk streak thin Treasure/Resource draws and quick-swipe pressure slightly raises
    // Ambush; committing a real fight clears both. Plain C#; every number is in FeedTuning.
    public class SwipePressure
    {
        private readonly FeedTuning _tuning;

        private readonly NoRiskStreak _streak;

        public SwipePressure(FeedTuning tuning, NoRiskStreak streak = null)
        {
            _tuning = tuning;
            _streak = streak;
        }

        public int Pressure { get; private set; }
        public int QuickPressure { get; private set; }

        public event Action Changed;

        // One card swiped past without committing, after being shown `shownSeconds`.
        public void RegisterSwipePast(float shownSeconds)
        {
            Pressure++;
            if (shownSeconds < _tuning.quickSwipeSeconds)
            {
                QuickPressure++;
            }

            Changed?.Invoke();
        }

        public void Reset()
        {
            if (Pressure == 0 && QuickPressure == 0)
            {
                return;
            }

            Pressure = 0;
            QuickPressure = 0;
            Changed?.Invoke();
        }

        // Called when the player commits to a card; clears pressure if it's a real fight.
        public void OnCommit(EncounterData card)
        {
            if (ResetsPressure(card))
            {
                Reset();
            }
        }

        public bool ResetsPressure(EncounterData card)
        {
            return card != null
                && (card.type == EncounterType.Enemy || card.type == EncounterType.Ambush || card.type == EncounterType.Boss)
                && card.difficultyTier >= _tuning.pressureResetMinTier;
        }

        public void LoadState(int pressure, int quickPressure)
        {
            Pressure = Math.Max(0, pressure);
            QuickPressure = Math.Max(0, quickPressure);
        }

        // Draw-weight multiplier for a card type under the current pressure.
        public float WeightMultiplier(EncounterType type)
        {
            switch (type)
            {
                case EncounterType.Treasure:
                case EncounterType.Resource:
                    var byPressure = Math.Max(_tuning.treasureResourceFloor, 1f - Pressure * _tuning.treasureResourceDropPerPressure);
                    var plays = _streak == null ? 0 : _streak.Count;
                    var byStreak = Math.Max(_tuning.noRiskStreakFloor, 1f - plays * _tuning.noRiskDropPerPlay);
                    return byPressure * byStreak;
                case EncounterType.Ambush:
                    return Math.Min(Math.Max(1f, _tuning.ambushMultiplierCap), 1f + QuickPressure * _tuning.ambushRisePerQuickPressure);
                default:
                    return 1f;
            }
        }
    }
}
