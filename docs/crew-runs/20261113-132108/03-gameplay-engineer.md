# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/013-client-profile-via-server.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

1. **Added:** 26 EditMode tests in `ProfileSyncQaTests.cs` covering the 013 criteria not already covered by `ProfileSyncTests.cs`: failure paths, revision chaining, debounce and flush edge cases, server-owned HP clamps, post-sync clock changes, and source guards for SaveSystem and pause/quit flush.
2. **Files:** `Assets/Tests/EditMode/ProfileSyncQaTests.cs` and its `.meta`. No game code touched.
3. **Result:** 471 passed, 1 failed of 472 (Unity MCP run; headless script blocked by the open Editor). SampleScene is still the open scene.
   - **Failure:** "regen… changing the device clock changes nothing" → `Regen_DeviceClockChangedAfterSync_CreditsNothing_ForwardOrBack`. A +1h device clock change after sync credited full regen (HP 40 → 100). `PlayerHealth.Now` is `device + fixed offset`, so later device clock changes still move the regen clock. The backward-jump assert in that test never ran because the forward assert stopped it.
4. **Undone:** Fix in `PlayerHealth` (gameplay-engineer) so regen measures elapsed time from a clock that device jumps can't move, e.g. a monotonic clock anchored at sync. `ProfileController` startup gating and "never StartFresh on failure" are only source-guarded, not behaviourally tested (MonoBehaviour).
5. **Manual, Miles:** `- [ ] (manual, Miles)` from the spec: dev server running, play, quit, delete the persistent data folder, play again; gold, gear and HP come back.

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `PlayerHealth` regen now anchors server UTC to a monotonic clock when `SetServerTime` is called, instead of using device time plus a fixed offset. Changing the device clock after sync, forward or back, no longer moves regen. `PlayerHealth` has a new optional ctor param `monotonicSeconds`. On app resume, `ProfileController` now forces a save, which re-anchors the clock to server time.
2. **Files:** `Progression/PlayerHealth.cs` and `Inventory/ProfileController.cs`. I also edited two tests, listed under item 4.
3. **Tests:** 472/472 EditMode pass, run through Unity MCP. `SampleScene` is still the open scene.
4. **Left undone:** I changed two tests because they advanced elapsed time by moving the faked device clock, which can't be told apart from a clock jump. They now advance a fake monotonic clock instead. These are `Regen_ServerTimeAdvances_CreditsTicks_RegardlessOfDeviceClock` and `ApplyServerState_RegenClock_IsServersNotDevices`, both in `ProfileSyncQaTests.cs`; my own test in `ProfileSyncTests.cs` changed the same way. The QA jump test needed no change. The monotonic clock may not count time spent backgrounded, which is why the resume save re-syncs it. The manual check is still open for Miles (see the spec).
5. **Questions for Miles:** None.
