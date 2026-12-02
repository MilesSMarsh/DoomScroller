# 02-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 13 tests: 7 server tests in `Server/tests/DoomScroller.Server.Tests/SliceGapTests.cs` (401 on every protected endpoint, revision +1 per commit, client-sent fight stats ignored, bad fight id 400, migration column/key checks) and 6 EditMode tests in `Assets/Tests/EditMode/ServerSliceGapTests.cs` (armed flag follows setting, no device seed on commit, failed commit raises ConnectionLost and waits for Retry, rewards roll on device, badge stays local, pending feed hidden until replay).
2. Files touched: those two test files plus the new `.meta`. No game code changed. Active scene is still `Assets/Scenes/SampleScene.unity`.
3. Result: Server 41/41 pass (34 existing + 7 new), but those tests use in-memory stores only. EditMode not run: Unity rejects test runs with "Editor is in or entering Play Mode" (NavBarController NREs in the console suggest Play Mode is on), and I have no tool to stop Play Mode, so I left the Editor alone.
4. Undone: EditMode run; no Postgres-backed server tests exist, though 018 asks for runs against Docker Postgres; `run_server_tests.sh` exited 0 with no summary once while a test file failed to compile, so check its output rather than the exit code. Spec 018 stays `in-progress`.
5. Questions for Miles: `CombatResolutionView.ServerPlayFight` falls back to a device-resolved fight (device seed and rewards) on a server 400. Keep it or block the card? Manual checks: fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen.

RESULT: FAIL
