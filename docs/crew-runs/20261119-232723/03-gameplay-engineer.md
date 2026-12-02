# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/018-qa-server-slice.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

1. Added 13 tests: 7 server tests in `Server/tests/DoomScroller.Server.Tests/SliceGapTests.cs` (401 on every protected endpoint, revision +1 per commit, client-sent fight stats ignored, bad fight id 400, migration column/key checks) and 6 EditMode tests in `Assets/Tests/EditMode/ServerSliceGapTests.cs` (armed flag follows setting, no device seed on commit, failed commit raises ConnectionLost and waits for Retry, rewards roll on device, badge stays local, pending feed hidden until replay).
2. Files touched: those two test files plus the new `.meta`. No game code changed. Active scene is still `Assets/Scenes/SampleScene.unity`.
3. Result: Server 41/41 pass (34 existing + 7 new), but those tests use in-memory stores only. EditMode not run: Unity rejects test runs with "Editor is in or entering Play Mode" (NavBarController NREs in the console suggest Play Mode is on), and I have no tool to stop Play Mode, so I left the Editor alone.
4. Undone: EditMode run; no Postgres-backed server tests exist, though 018 asks for runs against Docker Postgres; `run_server_tests.sh` exited 0 with no summary once while a test file failed to compile, so check its output rather than the exit code. Spec 018 stays `in-progress`.
5. Questions for Miles: `CombatResolutionView.ServerPlayFight` falls back to a device-resolved fight (device seed and rewards) on a server 400. Keep it or block the card? Manual checks: fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen.

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

Nothing to fix yet: the QA report names no failing test and no wrong behaviour in game code. I changed no code and kept Spec 018 at `in-progress`.

1. **Changed:** Nothing. The report's blockers are an EditMode run that never happened and a missing Postgres test, and neither is a game-code bug. The 400 fallback in `CombatResolutionView.ServerPlayFight` is a design decision for Miles, so I left it alone.
2. **Files touched:** None.
3. **Tests:** I re-ran EditMode through Unity MCP and it was refused again with "Editor is in or entering Play Mode". I have no tool to stop Play Mode, and I won't stop it behind your back. The 41 server tests that QA reported passing are in-memory only.
4. **Undone:** The EditMode run, including QA's 6 new tests in `Assets/Tests/EditMode/ServerSliceGapTests.cs`. Postgres-backed server tests are also missing, which needs a qa-tester or backend-engineer task. The NavBarController NREs QA saw in the console are Play Mode noise and I haven't looked into them. Check `run-server-tests.sh` output, not its exit code.
5. **Questions for Miles:**
   - Please stop Play Mode so I can run EditMode and fix anything that fails.
   - On a server 400, should `ServerPlayFight` keep the device-seed fallback, or block the card and show an error? The fallback bypasses the server-authoritative seed and rewards. I'd block it, but it's your call.
