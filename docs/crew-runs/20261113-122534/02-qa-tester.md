# 02-qa-tester

## Prompt

Verify docs/tasks/021-cli-android-dev-build.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Added:** 21 EditMode tests covering every automatable criterion in 021: build script shape and lock check, the `BuildScript` method and output path, debug-keystore hygiene, IL2CPP/ARM64 player settings, `Builds/` ignore, and the CLAUDE.md line. ProjectSettings already has IL2CPP and ARM64 committed, so there is no ProjectSettings change to report.
2. **Files touched:** `Assets/Tests/EditMode/AndroidDevBuildTests.cs` (+ `.meta` not yet generated, Unity will create it on next import).
3. **Tests:** Full EditMode suite via Unity MCP: 416 total, 416 passed, 0 failed, 0 skipped. The new `AndroidDevBuildTests` class ran 21/21. SampleScene is still the active scene. I did not run the real APK build: it's slow and needs the Editor closed.
4. **Left undone:** The actual `tools/build-android.sh` exit-0 path is untested. Minor: if Unity fails before writing a log, the failure-summary `grep` under `pipefail` could exit 2 instead of 1. The spec's question on the device server URL is still open.
5. **Manual, Miles:** (manual, Miles) Install `Builds/Android/DoomScroller-dev.apk` on an Android phone and confirm it reaches the feed (it will hit localhost:8088, so expect a server error unless the URL is handled). Questions for Miles: keep the localhost-only device build for now, or add a LAN server URL argument?

RESULT: PASS
