namespace DoomScroller.Network
{
    // Device-local storage for the offline profile (browser build). Behind an interface so
    // tests use an in-memory fake. Writes may throw; LocalServerClient handles that.
    public interface ILocalProfileStore
    {
        // Null when nothing is stored.
        string Json { get; }
        int Revision { get; }
        void Write(string json, int revision);
    }
}
