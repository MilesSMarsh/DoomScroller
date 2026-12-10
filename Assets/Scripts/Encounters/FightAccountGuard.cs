namespace DoomScroller.Encounters
{
    // A fight commit that hit a 401 resumes after login only for the same player. A different
    // player id means the fight id belongs to the old account: drop it, don't resend or apply.
    public sealed class FightAccountGuard
    {
        private readonly string _playerId;

        public FightAccountGuard(string playerIdAtStart) { _playerId = playerIdAtStart; }

        public bool ShouldResume(string currentPlayerId) => currentPlayerId == _playerId;
    }
}
