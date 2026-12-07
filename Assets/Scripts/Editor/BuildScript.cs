using System;
using System.IO;
using System.Linq;
using DoomScroller.Network;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;

namespace DoomScroller.Editor
{
    // Command-line build entry points. Invoked by tools/build-ios.sh / tools/build-webgl.sh via -executeMethod.
    // iOS: exports the Xcode project to Builds/iOS/; tools/build-ios-xcode.sh (on a Mac) builds it.
    // WebGL: online browser build to Builds/WebGL/ (itch.io); -serverUrl bakes the server URL (temp
    // ServerSettings, as iOS); -offline adds DOOMSCROLLER_OFFLINE for that build only (offline demo).
    // BuildWebGLRelease / BuildWebGLDev / BuildWebGL differ only in options and URL validation.
    public static class BuildScript
    {
        public const string IosOutputPath = "Builds/iOS";
        public const string WebGLOutputPath = "Builds/WebGL";
        public const string BundleId = "com.fealtygames.doomscroller";
        public const string MinIosVersion = "15.0";
        public const string AppIconPath = "Assets/Art/Icons/AppIcon.png";

        const string TempSettingsPath = "Assets/Resources/ServerSettings.asset";

        public static void BuildIosDev() => BuildIos(development: true);

        public static void BuildIosRelease() => BuildIos(development: false);

        public static void BuildWebGL() => BuildWebGL(development: false, release: false);

        public static void BuildWebGLDev() => BuildWebGL(development: true, release: false);

        // Release: requires an https -serverUrl (the online build must not ship pointing at localhost).
        public static void BuildWebGLRelease() => BuildWebGL(development: false, release: true);

        public const string OfflineDefine = "DOOMSCROLLER_OFFLINE";

        static void BuildWebGL(bool development, bool release)
        {
            int code;
            try { code = RunWebGL(development, release); }
            catch (Exception e) { Debug.LogError("BUILD FAILED: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        // Null = valid. -offline can't be combined with a server URL; release needs https.
        public static string ValidateWebGlArgs(bool release, bool offline, string url)
        {
            if (offline && !string.IsNullOrEmpty(url)) return "-offline can't be combined with -serverUrl.";
            if (release && !offline) return ValidateServerUrl(false, url);
            return null;
        }

        static int RunWebGL(bool development, bool release)
        {
            var serverUrl = GetArg("-serverUrl");
            var offline = Array.IndexOf(Environment.GetCommandLineArgs(), "-offline") >= 0;
            var argError = ValidateWebGlArgs(release, offline, serverUrl);
            if (argError != null) return Fail(argError);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                return Fail("No enabled scenes in EditorBuildSettings.");

            ApplyWebGLPlayerSettings();

            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var output = Path.Combine(projectRoot, WebGLOutputPath);
            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output);

            var target = NamedBuildTarget.WebGL;
            var oldDefines = PlayerSettings.GetScriptingDefineSymbols(target);
            var createdSettings = false;
            try
            {
                if (offline)
                    PlayerSettings.SetScriptingDefineSymbols(target, oldDefines + (oldDefines.Length > 0 ? ";" : "") + OfflineDefine);
                if (!string.IsNullOrEmpty(serverUrl))
                    createdSettings = WriteTempServerSettings(serverUrl);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.WebGL,
                    options = development ? BuildOptions.Development : BuildOptions.None,
                });

                if (report.summary.result != BuildResult.Succeeded)
                    return Fail($"Build {report.summary.result}: {report.summary.totalErrors} error(s).");
                if (!File.Exists(Path.Combine(output, "index.html")))
                    return Fail("index.html missing from " + output);
                Debug.Log($"BUILD SUCCEEDED: {output} ({(development ? "development" : "release")}, " +
                          $"{(offline ? "offline" : "server=" + (string.IsNullOrEmpty(serverUrl) ? "default" : serverUrl))})");
                return 0;
            }
            finally
            {
                PlayerSettings.SetScriptingDefineSymbols(target, oldDefines);
                if (createdSettings) DeleteTempServerSettings();
            }
        }

        // Values already committed in ProjectSettings; only written when they differ.
        static void ApplyWebGLPlayerSettings()
        {
            if (PlayerSettings.defaultWebScreenWidth != 540) PlayerSettings.defaultWebScreenWidth = 540;
            if (PlayerSettings.defaultWebScreenHeight != 960) PlayerSettings.defaultWebScreenHeight = 960;
            // Assets/WebGLTemplates/DoomScrollerFit: fits the 9:16 canvas to the window, no cropping.
            if (PlayerSettings.WebGL.template != "PROJECT:DoomScrollerFit")
                PlayerSettings.WebGL.template = "PROJECT:DoomScrollerFit";
            if (PlayerSettings.WebGL.compressionFormat != WebGLCompressionFormat.Gzip)
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            if (!PlayerSettings.WebGL.decompressionFallback) PlayerSettings.WebGL.decompressionFallback = true;
            if (!PlayerSettings.WebGL.dataCaching) PlayerSettings.WebGL.dataCaching = true;
            if (PlayerSettings.WebGL.threadsSupport) PlayerSettings.WebGL.threadsSupport = false;
            if (PlayerSettings.WebGL.exceptionSupport != WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly)
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        }

        static void BuildIos(bool development)
        {
            int code;
            try { code = Run(development); }
            catch (Exception e) { Debug.LogError("BUILD FAILED: " + e); code = 1; }
            EditorApplication.Exit(code);
        }

        static int Run(bool development)
        {
            var urlError = ValidateServerUrl(development, GetArg("-serverUrl"));
            if (urlError != null) return Fail(urlError);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
                return Fail("No enabled scenes in EditorBuildSettings.");

            ApplyIosPlayerSettings();

            var serverUrl = GetArg("-serverUrl");
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            var output = Path.Combine(projectRoot, IosOutputPath);
            Directory.CreateDirectory(output);

            // ATS: plain http only in development builds. Restored afterwards so the asset stays clean.
            var oldHttp = PlayerSettings.insecureHttpOption;
            PlayerSettings.insecureHttpOption = development ? InsecureHttpOption.AlwaysAllowed : InsecureHttpOption.NotAllowed;

            // Every TestFlight upload needs a higher build number: stamp one from the UTC time.
            // Restored afterwards so ProjectSettings stays clean.
            var oldBuildNumber = PlayerSettings.iOS.buildNumber;
            var buildNumber = ComputeBuildNumber(DateTime.UtcNow);
            PlayerSettings.iOS.buildNumber = buildNumber;

            var createdSettings = false;
            try
            {
                if (!string.IsNullOrEmpty(serverUrl))
                    createdSettings = WriteTempServerSettings(serverUrl);

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.iOS,
                    options = development ? BuildOptions.Development : BuildOptions.None,
                });

                if (report.summary.result != BuildResult.Succeeded)
                    return Fail($"Build {report.summary.result}: {report.summary.totalErrors} error(s).");
                Debug.Log($"BUILD SUCCEEDED: {output} ({(development ? "development" : "release")}, server={(string.IsNullOrEmpty(serverUrl) ? "default" : serverUrl)}, build={buildNumber})");
                return 0;
            }
            finally
            {
                PlayerSettings.insecureHttpOption = oldHttp;
                PlayerSettings.iOS.buildNumber = oldBuildNumber;
                if (createdSettings) DeleteTempServerSettings();
            }
        }

        // CFBundleVersion "yyyyMMdd.<minute of day>" (UTC, no leading zeros): always increases
        // between builds a minute or more apart, with no counter to keep in the repo.
        public static string ComputeBuildNumber(DateTime utc) =>
            utc.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)
            + "." + (int)utc.TimeOfDay.TotalMinutes;

        // Release builds need an explicit https:// server URL (ATS blocks plain http there).
        // Dev builds accept anything, including no URL (localhost default). Null = valid.
        public static string ValidateServerUrl(bool development, string url)
        {
            if (development) return null;
            if (string.IsNullOrWhiteSpace(url))
                return "Release builds need -serverUrl https://<host> (see Server/DEPLOY.md).";
            if (!url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return $"Release builds need an https:// server URL (got '{url}'); iOS blocks plain http.";
            return null;
        }

        // Values already committed in ProjectSettings; only written when they differ.
        static void ApplyIosPlayerSettings()
        {
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS) != BundleId)
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS) != ScriptingImplementation.IL2CPP)
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            if (PlayerSettings.GetArchitecture(NamedBuildTarget.iOS) != 1) // 1 = ARM64
                PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1);
            if (PlayerSettings.iOS.targetOSVersionString != MinIosVersion)
                PlayerSettings.iOS.targetOSVersionString = MinIosVersion;
            var team = Environment.GetEnvironmentVariable("APPLE_TEAM_ID");
            if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;
            ApplyAppIcon();
        }

        // App Store Connect rejects builds without a 1024px marketing icon. Fills every empty
        // iOS icon slot (all sizes, incl. Marketing) with AppIconPath; slots already set stay.
        static void ApplyAppIcon()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (tex == null) throw new InvalidOperationException("Missing app icon " + AppIconPath);
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.iOS))
            {
                var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.iOS, kind);
                var changed = false;
                foreach (var icon in icons)
                {
                    if (icon.GetTexture() != null) continue;
                    icon.SetTexture(tex);
                    changed = true;
                }
                if (changed) PlayerSettings.SetPlatformIcons(NamedBuildTarget.iOS, kind, icons);
            }
        }

        const string IconSetDir = "Unity-iPhone/Images.xcassets/AppIcon.appiconset";
        const string StoreIconFile = "Icon-Store-1024.png";

        // Unity exports the legacy per-size icon set; App Store Connect (error 91111) wants the
        // single-size "Any Appearance" icon. Rewrite the set to one universal 1024px entry —
        // Xcode generates every other size from it (iOS 12+).
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var dir = Path.Combine(path, IconSetDir);
            if (!File.Exists(Path.Combine(dir, StoreIconFile)))
                throw new InvalidOperationException("No 1024px store icon exported at " + dir);
            foreach (var png in Directory.GetFiles(dir, "*.png"))
                if (Path.GetFileName(png) != StoreIconFile) File.Delete(png);
            File.WriteAllText(Path.Combine(dir, "Contents.json"), SingleSizeIconContents());

            // Only https via iOS's own networking: exempt, so TestFlight skips the
            // export-compliance question on every upload.
            var plistPath = Path.Combine(path, "Info.plist");
            var plist = new UnityEditor.iOS.Xcode.PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(plistPath);
        }

        public static string SingleSizeIconContents() =>
            "{\n  \"images\" : [\n    {\n      \"filename\" : \"" + StoreIconFile + "\",\n" +
            "      \"idiom\" : \"universal\",\n      \"platform\" : \"ios\",\n      \"size\" : \"1024x1024\"\n    }\n  ],\n" +
            "  \"info\" : {\n    \"author\" : \"xcode\",\n    \"version\" : 1\n  }\n}\n";

        // Writes Assets/Resources/ServerSettings.asset for the build only (deleted afterwards).
        // Returns false (and leaves it alone) if an authored asset already exists.
        static bool WriteTempServerSettings(string url)
        {
            if (File.Exists(TempSettingsPath))
                throw new InvalidOperationException(TempSettingsPath + " already exists; remove it or drop --server-url.");
            var settings = ScriptableObject.CreateInstance<ServerSettings>();
            var so = new SerializedObject(settings);
            so.FindProperty("baseUrl").stringValue = url;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(settings, TempSettingsPath);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void DeleteTempServerSettings()
        {
            AssetDatabase.DeleteAsset(TempSettingsPath);
        }

        static string GetArg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == name) return args[i + 1];
            return null;
        }

        static int Fail(string message)
        {
            Debug.LogError("BUILD FAILED: " + message);
            return 1;
        }
    }
}
