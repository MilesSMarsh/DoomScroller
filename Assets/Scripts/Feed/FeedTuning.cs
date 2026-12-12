using UnityEngine;

namespace DoomScroller.Feed
{
    // Every number behind swipe pressure and the no-risk streak (054). One asset at
    // Resources/FeedTuning.asset; all values are PLACEHOLDERS until the balance specs tune them.
    [CreateAssetMenu(menuName = "DoomScroller/Feed Tuning", fileName = "FeedTuning")]
    public class FeedTuning : ScriptableObject
    {
        public const string ResourcesPath = "FeedTuning";

        [Header("Swipe pressure")]
        [Tooltip("PLACEHOLDER. A swipe that leaves a card shown for less than this many seconds also adds quick-swipe pressure.")]
        public float quickSwipeSeconds = 1.5f;

        [Tooltip("PLACEHOLDER. Treasure/Resource draw weight lost per point of pressure (multiplier = 1 - pressure * this, down to the floor).")]
        public float treasureResourceDropPerPressure = 0.02f;

        [Tooltip("PLACEHOLDER. Lowest Treasure/Resource weight multiplier pressure can reach.")]
        [Range(0f, 1f)] public float treasureResourceFloor = 0.35f;

        [Tooltip("PLACEHOLDER. Ambush weight gained per point of quick-swipe pressure (multiplier = 1 + quick * this, up to the cap).")]
        public float ambushRisePerQuickPressure = 0.05f;

        [Tooltip("PLACEHOLDER. Highest Ambush weight multiplier quick swiping can reach (kept low: Ambushes are toned down).")]
        public float ambushMultiplierCap = 1.5f;

        [Header("Pressure reset")]
        [Tooltip("PLACEHOLDER. Committing an Enemy/Ambush/Boss card at or above this tier clears pressure. " +
                 "Base difficulty is undecided: this threshold and each card's Easy/Base/Stretch tag are data, so the rule changes without code.")]
        public DifficultyTier pressureResetMinTier = DifficultyTier.Base;

        [Header("No-risk streak")]
        [Tooltip("PLACEHOLDER. Treasure/Resource draw weight lost per consecutive no-risk play (multiplier = 1 - streak * this, down to the floor), on top of swipe pressure. Rewards never shrink.")]
        public float noRiskDropPerPlay = 0.15f;

        [Tooltip("PLACEHOLDER. Lowest Treasure/Resource weight multiplier the streak can reach (near 0: chests keep getting rarer until a reset).")]
        [Range(0f, 1f)] public float noRiskStreakFloor = 0.02f;

        [Header("Ambush grace (071)")]
        [Tooltip("PLACEHOLDER. No Ambush is drawn until an account has been shown this many feed cards.")]
        public int newAccountAmbushGraceCards = 30;

        [Tooltip("PLACEHOLDER. No Ambush is drawn in the first this-many cards of each session (each app open).")]
        public int sessionAmbushGraceCards = 10;

        [Tooltip("PLACEHOLDER. Reopening the app restarts the session grace only after this many minutes of server time.")]
        public int sessionGraceResetMinutes = 60;

        private static FeedTuning _cached;

        // The Resources asset, or built-in defaults (with a warning) if it's missing.
        public static FeedTuning Load()
        {
            if (_cached == null)
            {
                _cached = Resources.Load<FeedTuning>(ResourcesPath);
                if (_cached == null)
                {
                    Debug.LogWarning("FeedTuning: Resources/FeedTuning.asset missing; using defaults.");
                    _cached = CreateInstance<FeedTuning>();
                }
            }

            return _cached;
        }
    }
}
