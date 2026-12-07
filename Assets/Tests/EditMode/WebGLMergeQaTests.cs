using System.IO;
using System.Linq;
using System.Reflection;
using DoomScroller.Editor;
using DoomScroller.Feed;
using DoomScroller.Network;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // QA coverage for docs/tasks/035-merge-webgl-offline.md criteria not already pinned by
    // WebGLMergeAcceptanceTests: no leftover conflict markers, WebGL entry points routed to the
    // WebGL target, LocalServerClient overriding every fight method, and the encounter export.
    public class WebGLMergeQaTests
    {
        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        static string ReadProjectFile(string relPath) =>
            File.ReadAllText(Path.Combine(ProjectRoot, relPath));

        class MemoryStore : ILocalProfileStore
        {
            public string Json { get; set; }
            public int Revision { get; set; }
            public void Write(string json, int revision) { Json = json; Revision = revision; }
        }

        // Criterion: the three conflicted files (and the auto-merged files) carry no conflict markers.
        [Test]
        public void MergedFiles_HaveNoConflictMarkers()
        {
            var files = new[]
            {
                "Assets/Scripts/Editor/BuildScript.cs",
                "ProjectSettings/ProjectSettings.asset",
                "memory/systems.md",
                "CLAUDE.md",
                "README.md",
                "Assets/Scripts/Feed/FeedController.cs",
                "Assets/Scripts/Network/ServerSession.cs",
            };
            foreach (var f in files)
            {
                var text = ReadProjectFile(f);
                Assert.IsFalse(text.Contains("<<<<<<< ") || text.Contains("\n>>>>>>> ") || text.Contains("\n=======\n"),
                    f + " still contains merge conflict markers");
            }
        }

        // Criterion: BuildScript adds BuildWebGL / BuildWebGLDev that build the WebGL target to Builds/WebGL.
        [Test]
        public void BuildScript_WebGlEntryPoints_TargetWebGlAndWriteBuildsWebGl()
        {
            var src = ReadProjectFile("Assets/Scripts/Editor/BuildScript.cs");
            StringAssert.Contains("BuildWebGL() => BuildWebGL(development: false);", src);
            StringAssert.Contains("BuildWebGLDev() => BuildWebGL(development: true);", src);
            StringAssert.Contains("BuildTarget.WebGL", src);
            StringAssert.Contains("Builds/WebGL", src);
        }

        // Criterion: BuildScript keeps main's iOS methods (the iOS output path is unchanged).
        [Test]
        public void BuildScript_IosOutputPathUnchanged()
        {
            Assert.AreEqual("Builds/iOS", BuildScript.IosOutputPath);
        }

        // Criterion: tools/build-webgl.sh builds the WebGL target headlessly and zips Builds/WebGL to Builds/WebGL.zip.
        [Test]
        public void BuildWebGlScript_InvokesWebGlTargetAndZipsOutput()
        {
            var src = ReadProjectFile("tools/build-webgl.sh");
            StringAssert.Contains("-buildTarget WebGL", src);
            StringAssert.Contains("-executeMethod \"$METHOD\"", src);
            StringAssert.Contains("Builds/WebGL.zip", src);
            StringAssert.Contains("DoomScroller.Editor.BuildScript.BuildWebGL", src);
        }

        // Criterion: LocalServerClient implements the fight members (commit/pending/ack) itself rather than
        // inheriting IServerClient's defaults, so it cannot silently fall through to a default stub.
        [Test]
        public void LocalServerClient_OverridesEveryFightMember_NotInheritedDefaults()
        {
            var type = typeof(LocalServerClient);
            foreach (var name in new[] { "CommitFightAsync", "GetPendingFightAsync", "AcknowledgeFightAsync" })
            {
                var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance);
                Assert.IsNotNull(method, name + " missing on LocalServerClient");
                Assert.AreEqual(type, method.DeclaringType, name + " must be overridden by LocalServerClient");
            }
        }

        // Criterion: commit is a 400 "Offline" failure, with the encounter id echoed and no pending fight left behind.
        [Test]
        public void LocalServerClient_CommitThenPending_NoPendingFightLeftBehind()
        {
            IServerClient client = new LocalServerClient(new MemoryStore());

            var commit = client.CommitFightAsync("fight-9", "Enemy_StonehornRam", false).Result;
            Assert.AreEqual(400, commit.Status);
            Assert.AreEqual("Enemy_StonehornRam", commit.EncounterId);
            Assert.IsFalse(commit.HasPending);

            var pending = client.GetPendingFightAsync().Result;
            Assert.IsFalse(pending.HasPending);
            Assert.AreEqual(200, pending.Status);
        }

        // Edge: null/empty ids and reviveArmed=true must not throw and must not reach ConnectionLost (no network).
        [Test]
        public void LocalServerClient_FightMethods_NullAndEmptyIds_DoNotThrow()
        {
            IServerClient client = new LocalServerClient(new MemoryStore());

            var commit = client.CommitFightAsync(null, null, true).Result;
            Assert.AreEqual(400, commit.Status);
            Assert.IsFalse(commit.HasPending);
            Assert.IsTrue(client.AcknowledgeFightAsync("").Result);
            Assert.IsTrue(client.AcknowledgeFightAsync(null).Result);
        }

        // Criterion: the branch's encounter asset edits leave Server/data/encounters.json current.
        // Enemy_StonehornRam is a fight and must be exported; Resource_GrassyQuarry is a Resource node
        // (type 4) and must not be, matching EncounterDataExporter.IsFight.
        [Test]
        public void EncounterAssets_StonehornRamExported_GrassyQuarryIsNotAFight()
        {
            var all = Resources.LoadAll<EncounterData>(EncounterDataExporter.ResourcesFolder).ToArray();
            var ram = all.SingleOrDefault(e => e.name == "Enemy_StonehornRam");
            var quarry = all.SingleOrDefault(e => e.name == "Resource_GrassyQuarry");
            Assert.IsNotNull(ram, "Enemy_StonehornRam asset not loadable from Resources/Encounters");
            Assert.IsNotNull(quarry, "Resource_GrassyQuarry asset not loadable from Resources/Encounters");
            Assert.IsTrue(EncounterDataExporter.IsFight(ram));
            Assert.IsFalse(EncounterDataExporter.IsFight(quarry));

            var json = ReadProjectFile(EncounterDataExporter.RelativeOutputPath);
            StringAssert.Contains("\"id\": \"Enemy_StonehornRam\"", json);
            StringAssert.DoesNotContain("\"id\": \"Resource_GrassyQuarry\"", json);
        }

        // Criterion: ServerSession keeps main's ServerClient for non-web builds (LocalServerClient is web-only).
        [Test]
        public void ServerSession_OfflineBranchCompiledOutOfIos()
        {
            var src = ReadProjectFile("Assets/Scripts/Network/ServerSession.cs");
            int ifdef = src.IndexOf("#if UNITY_WEBGL || DOOMSCROLLER_OFFLINE", System.StringComparison.Ordinal);
            int els = src.IndexOf("#else", System.StringComparison.Ordinal);
            int endif = src.IndexOf("#endif", System.StringComparison.Ordinal);
            Assert.IsTrue(ifdef >= 0 && els > ifdef && endif > els, "offline #if/#else/#endif block malformed");
            Assert.IsTrue(src.Substring(els, endif - els).Contains("ServerClient.CreateDefault()"),
                "ServerClient.CreateDefault() must be the #else (iOS) branch");
        }
    }
}
