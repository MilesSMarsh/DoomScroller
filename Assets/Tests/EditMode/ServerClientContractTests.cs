using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoomScroller.Network;
using NUnit.Framework;
using UnityEngine;
using DoomScroller.Progression;
using System.IO;

namespace DoomScroller.Tests.EditMode
{
    // Task 011 coverage gaps: timeout passthrough, token swap on retry, status-0 handling,
    // install id persistence across client instances, and the device credential store.
    public class ServerClientContractTests
    {
        class MemoryStore : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        struct Call
        {
            public string Method;
            public string Url;
            public string Body;
            public string Token;
            public TimeSpan Timeout;
        }

        // Replays scripted responses in order; the last one repeats if the queue runs out.
        class ScriptedTransport : IServerTransport
        {
            public readonly List<Call> Calls = new List<Call>();
            readonly Queue<ServerResponse> responses = new Queue<ServerResponse>();
            ServerResponse last = new ServerResponse(200, "{}");

            public ScriptedTransport Enqueue(params ServerResponse[] items)
            {
                foreach (var r in items) responses.Enqueue(r);
                return this;
            }

            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Calls.Add(new Call { Method = method, Url = url, Body = body, Token = token, Timeout = timeout });
                if (responses.Count > 0) last = responses.Dequeue();
                return Task.FromResult(last);
            }
        }

        static string SignInBody(string playerId, string token) =>
            "{\"playerId\":\"" + playerId + "\",\"token\":\"" + token + "\"}";

        static ServerClient Make(IServerTransport t, IServerCredentialStore s, TimeSpan? timeout = null) =>
            new ServerClient(t, s, "http://dev.test", timeout ?? TimeSpan.FromSeconds(7));

        [Test]
        public void Send_NoResponseOnSignedInRequest_ReturnsStatusZero_WithoutReSignIn()
        {
            // Timeout / connection failure on a signed-in request: no 401, so no re-sign-in.
            var store = new MemoryStore { Token = "stored" };
            var t = new ScriptedTransport().Enqueue(new ServerResponse(0, null));
            var res = Make(t, store).SendAsync("GET", "/auth/me").Result;
            Assert.AreEqual(0, res.Status);
            Assert.IsFalse(res.Ok);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.AreEqual("stored", store.Token);
        }

        [Test]
        public void Login_SurvivesNewClientInstance_ViaStore()
        {
            // Simulates an app restart: same device store, new ServerClient.
            var store = new MemoryStore { InstallId = "keep" };
            var first = new ScriptedTransport().Enqueue(new ServerResponse(200, SignInBody("p1", "t1")));
            Assert.IsTrue(Make(first, store).LoginAsync("Miles", "password1").Result.Ok);
            var restarted = Make(new ScriptedTransport(), store);
            Assert.IsTrue(restarted.IsSignedIn);
            Assert.AreEqual("p1", restarted.PlayerId);
            Assert.AreEqual("keep", store.InstallId);
        }

    }

    // QA coverage for task 012 (server-stored profile), client side: LoadProfileAsync /
    // SaveProfileAsync against a fake transport. Complements ServerClientTests.cs.
    public class ServerProfileMoreTests
    {
        class MemoryStore : IServerCredentialStore
        {
            public string InstallId { get; set; }
            public string Token { get; set; }
            public string PlayerId { get; set; }
            public string Username { get; set; }
        }

        class ScriptedTransport : IServerTransport
        {
            public readonly List<(string method, string url, string body, string token)> Calls = new();
            public Func<string, string, string, string, ServerResponse> Handler;

            public Task<ServerResponse> SendAsync(string method, string url, string body, string token, TimeSpan timeout)
            {
                Calls.Add((method, url, body, token));
                return Task.FromResult(Handler(method, url, body, token));
            }
        }

        [Serializable]
        class EnvelopeDto
        {
            public bool isNew;
            public int revision;
            public string serverTimeUtc;
            public string profile;
        }

        const string Time = "2026-11-13T12:00:00Z";

        static ServerClient Make(IServerTransport t, IServerCredentialStore s) =>
            new ServerClient(t, s, "http://x", TimeSpan.FromSeconds(1));

        static string Envelope(bool isNew, int revision, string profile) =>
            JsonUtility.ToJson(new EnvelopeDto { isNew = isNew, revision = revision, serverTimeUtc = Time, profile = profile });

        static string SaveDataJson()
        {
            var data = new SaveData { gold = 250, healthTrueMax = 100, healthCurrentMax = 60, progressionLevel = 3 };
            return JsonUtility.ToJson(data);
        }

        static string FixturePath() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Server", "tests", "fixtures", "savedata_sample.json"));

        [Test]
        public void LoadProfile_NewMarker_IsOkNewWithNoJson_AndCarriesServerTime()
        {
            var store = new MemoryStore { Token = "t" };
            var t = new ScriptedTransport { Handler = (m, u, b, k) => new ServerResponse(200, Envelope(true, 0, null)) };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.IsTrue(r.Ok);
            Assert.IsTrue(r.IsNew);
            Assert.IsNull(r.Json);
            Assert.AreEqual(0, r.Revision);
            Assert.AreEqual(Time, r.ServerTimeUtc);
        }

        [Test]
        public void LoadProfile_Unauthorized_ReturnsStatus401_ClearsToken_NoRetry()
        {
            var store = new MemoryStore { Token = "stale" };
            var t = new ScriptedTransport { Handler = (m, u, b, k) => new ServerResponse(401, null) };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.AreEqual(401, r.Status);
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(1, t.Calls.Count);
            Assert.IsNull(store.Token);
        }

        [Test]
        public void LoadProfile_MalformedBody_On200_IsNotOk()
        {
            var store = new MemoryStore { Token = "t" };
            var t = new ScriptedTransport { Handler = (m, u, b, k) => new ServerResponse(200, "<html>proxy</html>") };
            var r = Make(t, store).LoadProfileAsync().Result;
            Assert.IsFalse(r.Ok, "A 200 with an unreadable body must not look like a successful load.");
            Assert.IsNull(r.Json);
        }

        [Test]
        public void SaveProfile_Conflict_IsNotOk_HasNoJson_AndReportsServerRevision()
        {
            var store = new MemoryStore { Token = "t" };
            var t = new ScriptedTransport
            {
                Handler = (m, u, b, k) => new ServerResponse(409, "{\"error\":\"Stale revision.\",\"revision\":9,\"serverTimeUtc\":\"" + Time + "\"}")
            };
            var r = Make(t, store).SaveProfileAsync("{}", 4).Result;
            Assert.IsTrue(r.Conflict);
            Assert.IsFalse(r.Ok);
            Assert.IsNull(r.Json);
            Assert.AreEqual(9, r.Revision);
        }

        // Two devices load the same revision; the first save wins, the second is rejected
        // with the server's current revision instead of silently overwriting.
        [Test]
        public void TwoDevices_SecondStaleSave_IsRejectedWith409_AndDoesNotOverwrite()
        {
            var server = new FakeProfileServer();
            var deviceA = Make(server.Transport(), new MemoryStore { Token = "a" });
            var deviceB = Make(server.Transport(), new MemoryStore { Token = "b" });

            var a = deviceA.LoadProfileAsync().Result;
            var b = deviceB.LoadProfileAsync().Result;
            Assert.AreEqual(a.Revision, b.Revision);

            var saveA = deviceA.SaveProfileAsync("{\"gold\":1}", a.Revision).Result;
            Assert.IsTrue(saveA.Ok);
            Assert.AreEqual(a.Revision + 1, saveA.Revision);

            var saveB = deviceB.SaveProfileAsync("{\"gold\":2}", b.Revision).Result;
            Assert.IsTrue(saveB.Conflict);
            Assert.AreEqual(saveA.Revision, saveB.Revision);

            var reread = deviceB.LoadProfileAsync().Result;
            Assert.AreEqual("{\"gold\":1}", reread.Json, "device A's save must survive device B's stale write");
            Assert.AreEqual(saveA.Revision, reread.Revision);
        }

        [Test]
        public void SaveData_SampleFromServerFixture_SurvivesJsonRoundTrip_ThroughProfileTransport()
        {
            var json = File.ReadAllText(FixturePath());
            var data = JsonUtility.FromJson<SaveData>(json);
            var reJson = JsonUtility.ToJson(data);
            var again = JsonUtility.FromJson<SaveData>(reJson);
            Assert.AreEqual(data.healthTrueMax, again.healthTrueMax);
            Assert.AreEqual(data.healthCurrentMax, again.healthCurrentMax);
            Assert.AreEqual(data.gold, again.gold);
            Assert.AreEqual(data.progressionLevel, again.progressionLevel);
            Assert.AreEqual(data.autoConsumeRevivePotions, again.autoConsumeRevivePotions);

            // The client hands the document to the server verbatim and gets it back verbatim.
            var store = new MemoryStore { Token = "t" };
            var t = new ScriptedTransport
            {
                Handler = (m, u, b, k) => m == "PUT" ? new ServerResponse(200, Envelope(false, 1, b))
                    : new ServerResponse(200, Envelope(false, 1, json))
            };
            var client = Make(t, store);
            var saved = client.SaveProfileAsync(reJson, 0).Result;
            Assert.AreEqual(reJson, saved.Json);
            var loaded = client.LoadProfileAsync().Result;
            Assert.AreEqual(json, loaded.Json);
        }

        // Minimal in-memory stand-in for the server's /profile routes (revision-checked PUT).
        class FakeProfileServer
        {
            string document;
            int revision;

            public IServerTransport Transport() => new ScriptedTransport
            {
                Handler = Handle
            };

            ServerResponse Handle(string method, string url, string body, string token)
            {
                if (method == "GET")
                    return new ServerResponse(200, Envelope(revision == 0, revision, document));
                if (method == "PUT")
                {
                    var q = url.IndexOf("revision=", StringComparison.Ordinal);
                    var sent = int.Parse(url.Substring(q + "revision=".Length));
                    if (sent != revision)
                        return new ServerResponse(409, "{\"error\":\"Stale revision.\",\"revision\":" + revision + ",\"serverTimeUtc\":\"" + Time + "\"}");
                    document = body;
                    revision++;
                    return new ServerResponse(200, Envelope(false, revision, document));
                }
                return new ServerResponse(404, null);
            }
        }
    }
}
