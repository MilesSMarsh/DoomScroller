using UnityEngine;

namespace DoomScroller.Network
{
    // Creates the shared client at startup and signs in once, so every later request is
    // authenticated. Runs without a scene object (RuntimeInitializeOnLoadMethod).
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
        static async void Start()
        {
            Client = CreateClient(OfflineBuild);
            if (OfflineBuild) Debug.Log("[Server] Offline mode: local profile");
            try
            {
                bool ok = await Client.SignInAsync();
                if (ok) Debug.Log($"[Server] Signed in as player {Client.PlayerId}");
                else Debug.LogWarning("[Server] Sign-in failed (is the dev server running?)");
            }
            catch (System.Exception e) { Debug.LogWarning("[Server] Sign-in error: " + e.Message); }
        }
    }
}
