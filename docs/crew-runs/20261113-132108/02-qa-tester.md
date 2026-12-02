# 02-qa-tester

## Prompt

Verify docs/tasks/013-client-profile-via-server.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Added:** 26 EditMode tests in `ProfileSyncQaTests.cs` covering the 013 criteria not already covered by `ProfileSyncTests.cs`: failure paths, revision chaining, debounce and flush edge cases, server-owned HP clamps, post-sync clock changes, and source guards for SaveSystem and pause/quit flush.
2. **Files:** `Assets/Tests/EditMode/ProfileSyncQaTests.cs` and its `.meta`. No game code touched.
3. **Result:** 471 passed, 1 failed of 472 (Unity MCP run; headless script blocked by the open Editor). SampleScene is still the open scene.
   - **Failure:** "regen… changing the device clock changes nothing" → `Regen_DeviceClockChangedAfterSync_CreditsNothing_ForwardOrBack`. A +1h device clock change after sync credited full regen (HP 40 → 100). `PlayerHealth.Now` is `device + fixed offset`, so later device clock changes still move the regen clock. The backward-jump assert in that test never ran because the forward assert stopped it.
4. **Undone:** Fix in `PlayerHealth` (gameplay-engineer) so regen measures elapsed time from a clock that device jumps can't move, e.g. a monotonic clock anchored at sync. `ProfileController` startup gating and "never StartFresh on failure" are only source-guarded, not behaviourally tested (MonoBehaviour).
5. **Manual, Miles:** `- [ ] (manual, Miles)` from the spec: dev server running, play, quit, delete the persistent data folder, play again; gold, gear and HP come back.

RESULT: FAIL
