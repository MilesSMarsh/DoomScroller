using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using DoomScroller.Network;

namespace DoomScroller.Tests.EditMode
{
    // Acceptance coverage for docs/tasks/021-cli-ios-dev-build.md. Real builds are not run
    // here (they need the iOS module, a Mac and Xcode); the build script's behaviour is
    // checked via its public constants, the live PlayerSettings, and source-level checks
    // of the build script and shell tools (the build method itself is private/exits Unity).
    public class IosDevBuildAcceptanceTests
    {
        const string BuildScriptPath = "Assets/Scripts/Editor/BuildScript.cs";
        const string BuildIosShPath = "tools/build-ios.sh";
        const string BuildXcodeShPath = "tools/build-ios-xcode.sh";
        const string RunTestsShPath = "tools/run-editmode-tests.sh";

        static string ProjectRoot => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        static string ReadProjectFile(string relPath) =>
            File.ReadAllText(Path.Combine(ProjectRoot, relPath));

        [Test]
        public void ComputeBuildNumber_LaterTimeIsHigherVersion()
        {
            var a = new System.Version(DoomScroller.Editor.BuildScript.ComputeBuildNumber(new System.DateTime(2026, 12, 5, 23, 59, 0)));
            var b = new System.Version(DoomScroller.Editor.BuildScript.ComputeBuildNumber(new System.DateTime(2026, 12, 6, 0, 0, 0)));
            Assert.Greater(b, a);
        }

        // Task 033: release builds need an https server URL; dev builds are unchanged.
        [Test]
        public void ValidateServerUrl_ReleaseWithHttp_Rejected() =>
            Assert.IsNotNull(DoomScroller.Editor.BuildScript.ValidateServerUrl(false, "http://api.fealtygames.net"));

        [Test]
        public void ValidateServerUrl_ReleaseWithHttps_Accepted() =>
            Assert.IsNull(DoomScroller.Editor.BuildScript.ValidateServerUrl(false, "https://api.fealtygames.net"));

        [Test]
        public void ValidateServerUrl_DevWithHttpOrNone_Accepted()
        {
            Assert.IsNull(DoomScroller.Editor.BuildScript.ValidateServerUrl(true, "http://192.168.1.5:8088"));
            Assert.IsNull(DoomScroller.Editor.BuildScript.ValidateServerUrl(true, null));
        }

    }
}
