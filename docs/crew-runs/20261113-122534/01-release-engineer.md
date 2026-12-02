# 01-release-engineer

## Prompt

Build the task in docs/tasks/021-cli-android-dev-build.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** I added `tools/build-android.sh`, which builds a development APK headlessly. It uses the same `UNITY_PATH` default and Editor-lock check (exit 2) as the test script. It calls `BuildScript.BuildAndroidDev`, which builds the enabled `EditorBuildSettings` scenes with the debug keystore into `Builds/Android/DoomScroller-dev.apk`. On failure the script prints an error summary from the log and exits 1. The `CLAUDE.md` Build line now names the command.
2. **Files:** `tools/build-android.sh`, `Assets/Scripts/Editor/BuildScript.cs` (+ `.meta`), `CLAUDE.md`. The existing `ProjectSettings` (IL2CPP, ARM64) and `.gitignore` (`Builds/`) already met the spec, so I didn't change them.
3. **Test:** EditMode via MCP passed 395/395, and `SampleScene` is still the open scene. I did not run the build because the Editor has the project open, so the script is untested.
4. **Undone (Miles):**
   - Close the Editor, run `tools/build-android.sh`, then install the APK on a phone and check that it reaches the feed.
   - Check the Android SDK/NDK/JDK are available to Unity. The build script doesn't check this.
5. **Question:** I haven't addressed the localhost server issue from the spec. Is it OK to leave the LAN dev URL for a follow-up task?
