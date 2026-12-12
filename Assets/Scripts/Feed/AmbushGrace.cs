using System;

namespace DoomScroller.Feed
{
    // No Ambush while a player is new (account-lifetime cards) or just opened the game
    // (cards this session). The session only restarts once sessionGraceResetMinutes of
    // server time have passed, so closing and reopening the app buys no fresh grace.
    // Plain C#; every number is in FeedTuning (placeholders).
    public class AmbushGrace
    {
        // Old saves count as past the new-account grace.
        public const int OldSaveLifetimeCards = 30;

        private readonly FeedTuning _tuning;
        private readonly Func<DateTime> _utcNow;

        public AmbushGrace(FeedTuning tuning, Func<DateTime> utcNow)
        {
            _tuning = tuning;
            _utcNow = utcNow;
            SessionStartedUtcTicks = utcNow().Ticks;
        }

        public int LifetimeCardsShown { get; private set; }
        public int SessionCardsShown { get; private set; }
        public long SessionStartedUtcTicks { get; private set; }

        public event Action Changed;

        // True while Ambush must not be drawn.
        public bool IsActive =>
            LifetimeCardsShown < _tuning.newAccountAmbushGraceCards
            || SessionCardsShown < _tuning.sessionAmbushGraceCards;

        // Whole-and-fractional minutes until a reopen would restart the session grace (0 = now).
        public double MinutesUntilSessionReset()
        {
            var elapsed = _utcNow() - new DateTime(SessionStartedUtcTicks, DateTimeKind.Utc);
            return Math.Max(0, _tuning.sessionGraceResetMinutes - elapsed.TotalMinutes);
        }

        // One feed card (never Landing) was drawn into the feed.
        public void RegisterCardShown()
        {
            LifetimeCardsShown++;
            SessionCardsShown++;
            Changed?.Invoke();
        }

        // Profile load / app open. A missing start (0) begins a session now.
        public void LoadState(int lifetimeCards, int sessionCards, long sessionStartedUtcTicks)
        {
            LifetimeCardsShown = Math.Max(0, lifetimeCards);
            SessionCardsShown = Math.Max(0, sessionCards);
            SessionStartedUtcTicks = sessionStartedUtcTicks;
            var now = _utcNow();
            if (sessionStartedUtcTicks <= 0
                || (now - new DateTime(sessionStartedUtcTicks, DateTimeKind.Utc)).TotalMinutes >= _tuning.sessionGraceResetMinutes)
            {
                SessionCardsShown = 0;
                SessionStartedUtcTicks = now.Ticks;
            }
        }
    }
}
