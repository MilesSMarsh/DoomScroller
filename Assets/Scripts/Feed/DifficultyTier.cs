namespace DoomScroller.Feed
{
    // Where a fight card sits in its region's difficulty range. Appended enum on
    // EncounterData (default Base); what counts as "base" for the pressure reset is data
    // (FeedTuning.pressureResetMinTier), not code. Ordinal-serialized: only append.
    public enum DifficultyTier
    {
        Easy,
        Base,
        Stretch
    }
}
