using UnityEngine;

namespace DoomScroller.Network
{
    // Creates the shared client at startup. A stored token is used as is; with none the
    // player must register or log in (ProfileController raises the login-required state). Runs without a scene object (RuntimeInitializeOnLoadMethod).
    public static class ServerSession
    {
        public static IServerClient Client { get; private set; }

        // True only when the build was made with the DOOMSCROLLER_OFFLINE define (build-webgl.sh --offline).
#if DOOMSCROLLER_OFFLINE
        public const bool OfflineBuild = true;
#else
        public const bool OfflineBuild = false;
#endif

        // Every platform (iOS, WebGL, Editor) talks to the server unless built offline.
        public static IServerClient CreateClient(bool offline) =>
            offline ? new LocalServerClient(new PlayerPrefsLocalProfileStore()) : ServerClient.CreateDefault();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Start()
        {
            Client = CreateClient(OfflineBuild);
            if (OfflineBuild) Debug.Log("[Server] Offline mode: local profile");
            Debug.Log(Client.IsSignedIn ? $"[Server] Stored login for player {Client.PlayerId}" : "[Server] Login required");
        }
    }
}
