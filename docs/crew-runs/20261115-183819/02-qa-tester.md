# 02-qa-tester

## Prompt

Verify docs/tasks/013-client-profile-via-server.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Added `ProfileSyncAcceptanceTests.cs` (3 tests, with its `.meta`) covering the one criterion no existing test pinned down (local savegame.json ignored) and the server max-HP apply on the save path; the other automated criteria were already covered by `ProfileSyncTests`, `ProfileSyncQaTests`, `ProfileSyncGapTests` and `ServerProfileQaTests`.
Files touched: `Assets/Tests/EditMode/ProfileSyncAcceptanceTests.cs` and `.cs.meta` (new). No game code touched.
Result: full EditMode suite via Unity MCP, 508 passed, 0 failed, 0 skipped; the 3 new tests passed in a filtered run. The headless script exited 2 (Editor open). SampleScene is still the active scene.
Not verified: the manual check (play, quit, delete persistent data, replay; gold/gear/HP restored) is still open. Miles's earlier attempt failed, and the fix (rebuilt dev server) hasn't been re-tested.
- [ ] (manual, Miles) Re-run the play/quit/delete-data/replay check against the rebuilt dev server (`tools/run-server-dev.sh`); gold, gear and HP should return.

RESULT: PASS
