# 01-release-engineer

## Prompt

Build the task in docs/tasks/021-cli-ios-dev-build.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** Added `tools/build-ios.sh [--release] [--server-url <url>]`, which exports the Xcode project to `Builds/iOS/`. Added `tools/build-ios-xcode.sh dev|testflight [teamId]` for `xcodebuild` archive and export, reading `APPLE_TEAM_ID`, with optional `ASC_KEY_PATH`, `ASC_KEY_ID` and `ASC_ISSUER_ID`. `BuildScript.cs` builds the enabled scenes. A dev build allows plain http, while `--release` doesn't. `--server-url` writes a temporary `ServerSettings` asset that is deleted afterwards, and the ATS setting is restored after the build.
2. **Files:** `Assets/Scripts/Editor/BuildScript.cs`, `tools/build-ios.sh`, `tools/build-ios-xcode.sh`, the Build line in `CLAUDE.md`, and the spec status (now `review`). `.meta` for `BuildScript.cs` not checked. I made no `ProjectSettings` changes: bundle id `com.doomscroller.app` and min iOS 15.0 were already set, and IL2CPP/ARM64 are applied in code at build time. `Builds/` was already in `.gitignore`.
3. **Tests:** EditMode passed 522/522 through Unity MCP because the Editor had the project open, and `SampleScene` is still the open, clean scene. The new scripts compile cleanly. I haven't run `build-ios.sh` or `build-ios-xcode.sh`, because they need the iOS module and the Mac.
4. **Left for Miles:** On the Mac, run `tools/build-ios.sh --server-url http://<PC LAN IP>:8088` and then `tools/build-ios-xcode.sh dev` to check the dev build installs on an iPhone and reaches the feed. Then run `tools/build-ios.sh --release` and `tools/build-ios-xcode.sh testflight` to check the TestFlight upload and install. Set `APPLE_TEAM_ID`.
5. **Questions:** None.
