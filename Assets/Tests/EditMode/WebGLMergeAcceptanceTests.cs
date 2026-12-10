using System;
using System.IO;
using System.Text.RegularExpressions;
using DoomScroller.Editor;
using DoomScroller.Network;
using NUnit.Framework;
using UnityEngine;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance coverage for docs/tasks/035-merge-webgl-offline.md (merge of webgl-offline into main).
    // Text checks read the merged files; the behaviour check exercises LocalServerClient's fight methods.
    public class WebGLMergeAcceptanceTests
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

        // Criterion: CLAUDE.md and README.md list both the iOS and the WebGL commands.
        [Test]
        public void ClaudeMd_ListsIosAndWebGlBuildCommands()
        {
            var text = ReadProjectFile("CLAUDE.md");
            StringAssert.Contains("tools/build-ios.sh", text);
            StringAssert.Contains("tools/build-webgl.sh", text);
        }

        [Test]
        public void Readme_ListsIosAndWebGlBuildCommands()
        {
            var text = ReadProjectFile("README.md");
            StringAssert.Contains("tools/build-webgl.sh", text, "README.md must list the WebGL build command");
            StringAssert.Contains("tools/build-ios.sh", text, "README.md must list the iOS build command");
        }

        // Criterion: FeedController keeps the branch's WebGL fix: mouse-wheel scroll is off (0) so the wheel can't leave the feed between cards (Miles, 2026-12-06).
        [Test]
        public void FeedController_MouseWheelScrollIsOff()
        {
            var text = ReadProjectFile("Assets/Scripts/Feed/FeedController.cs");
            var match = Regex.Match(text, @"scrollRect\.scrollSensitivity\s*=\s*([0-9.]+)f;");
            Assert.IsTrue(match.Success, "scrollSensitivity assignment not found");
            Assert.AreEqual(0f, float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture),
                "FeedController mouse-wheel sensitivity must be 0 (wheel scrolling skips the pager snap on WebGL)");
        }

        // Criterion: ProjectSettings keeps main's iOS values and the branch's WebGL-only values.
        [Test]
        public void ProjectSettings_KeepsIosBundleIdAndWebGlTemplateAndCompression()
        {
            var text = ReadProjectFile("ProjectSettings/ProjectSettings.asset");
            StringAssert.Contains("com.fealtygames.doomscroller", text);
            StringAssert.Contains("buildNumber:", text);
            StringAssert.Contains("webGLTemplate: PROJECT:DoomScrollerFit", text);
            StringAssert.Contains("webGLCompressionFormat: 1", text);
            StringAssert.Contains("webGLDecompressionFallback: 1", text);
        }

        // Criterion: BuildScript keeps main's iOS entry points and adds BuildWebGL / BuildWebGLDev.
        [Test]
        public void BuildScript_HasIosEntryPointsAndWebGlEntryPoints()
        {
            var type = typeof(BuildScript);
            foreach (var name in new[] { "BuildIosDev", "BuildIosRelease", "BuildWebGL", "BuildWebGLDev" })
            {
                var method = type.GetMethod(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                Assert.IsNotNull(method, "BuildScript." + name + " missing");
                Assert.AreEqual(typeof(void), method.ReturnType);
                Assert.AreEqual(0, method.GetParameters().Length, name + " must take no arguments (-executeMethod)");
            }
        }

        // Criterion: BuildScript keeps main's --server-url / temp ServerSettings handling.
        [Test]
        public void BuildScript_KeepsServerUrlValidationAndTempSettings()
        {
            var text = ReadProjectFile("Assets/Scripts/Editor/BuildScript.cs");
            StringAssert.Contains("ValidateServerUrl", text);
            StringAssert.Contains("WriteTempServerSettings", text);
            StringAssert.Contains("DeleteTempServerSettings", text);
        }

        // Criterion: memory/systems.md keeps main's text and carries the branch's offline lines (no conflict markers).
        [Test]
        public void SystemsMemory_HasNoConflictMarkersAndKeepsOfflineLines()
        {
            var text = ReadProjectFile("memory/systems.md");
            Assert.IsFalse(Regex.IsMatch(text, @"^(<{7}|={7}|>{7})", RegexOptions.Multiline), "conflict marker left in systems.md");
            StringAssert.Contains("Offline mode (`build-webgl.sh --offline` only)", text);
            StringAssert.Contains("Offline browser demo (itch.io", text);
        }

        // Criterion: ServerSession selects the offline client for WebGL and keeps ServerClient for iOS.
        [Test]
        public void ServerSession_SelectsLocalClientOnlyForOfflineDefine()
        {
            var text = ReadProjectFile("Assets/Scripts/Network/ServerSession.cs");
            StringAssert.Contains("#if DOOMSCROLLER_OFFLINE", text);
            StringAssert.DoesNotContain("UNITY_WEBGL", text);
            StringAssert.Contains("ServerClient.CreateDefault()", text);
        }

        // Criterion: LocalServerClient fight methods behave like 028's local path: commit is a 400 with
        // an "Offline" error (no ConnectionLost), pending is empty, ack is true.
        [Test]
        public void LocalServerClient_FightMethods_CommitOfflineFailure_PendingEmpty_AckTrue()
        {
            IServerClient client = new LocalServerClient(new MemoryStore());

            var commit = client.CommitFightAsync("fight-1", "enc-1", true).Result;
            Assert.AreEqual(400, commit.Status);
            StringAssert.Contains("Offline", commit.Error);
            Assert.IsFalse(commit.HasPending);

            var pending = client.GetPendingFightAsync().Result;
            Assert.AreEqual(200, pending.Status);
            Assert.IsFalse(pending.HasPending);

            Assert.IsTrue(client.AcknowledgeFightAsync("fight-1").Result);
        }

        // Criterion: the stored profile round-trips through LocalServerClient's load/save (200, no 409).
        [Test]
        public void LocalServerClient_ProfileSave_AlwaysOk_NoConflictOnStaleRevision()
        {
            var store = new MemoryStore();
            var client = new LocalServerClient(store);
            var save = client.SaveProfileAsync("{\"x\":1}", 999).Result;
            Assert.IsTrue(save.Ok);
            Assert.IsFalse(save.Conflict);
            Assert.AreEqual("{\"x\":1}", store.Json);
        }
    }
}
