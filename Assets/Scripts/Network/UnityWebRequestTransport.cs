using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace DoomScroller.Network
{
    // Must be called from the main thread (UnityWebRequest). Awaiting from the Unity
    // synchronization context keeps continuations on the main thread.
    public class UnityWebRequestTransport : IServerTransport
    {
        public async Task<ServerResponse> SendAsync(string method, string url, string jsonBody, string bearerToken, TimeSpan timeout)
        {
            using (var req = new UnityWebRequest(url, method))
            {
                req.downloadHandler = new DownloadHandlerBuffer();
                if (jsonBody != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                if (!string.IsNullOrEmpty(bearerToken)) req.SetRequestHeader("Authorization", "Bearer " + bearerToken);
                req.timeout = Math.Max(1, (int)timeout.TotalSeconds);

                var op = req.SendWebRequest();
                // Poll once per frame (single-threaded safe on WebGL; no Task.Delay/threads). The
                // frame-time check ends a hung request even where the browser ignores req.timeout.
                var start = Time.realtimeSinceStartupAsDouble;
                var limit = Math.Max(1, timeout.TotalSeconds) + 2;
                while (!op.isDone)
                {
                    if (Time.realtimeSinceStartupAsDouble - start > limit) { req.Abort(); break; }
                    await Task.Yield();
                }
                if (!op.isDone) return new ServerResponse(0, null);

                // responseCode is 0 on timeout / connection failure.
                return new ServerResponse(req.responseCode, req.downloadHandler.text);
            }
        }
    }
}
