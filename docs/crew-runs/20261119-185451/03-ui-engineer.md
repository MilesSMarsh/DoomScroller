# 03-ui-engineer

## Prompt

QA found failures on docs/tasks/014-connection-lost-screen.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

1. Added 12 EditMode tests in `ConnectionLostQaTests.cs` (plus `.meta`) covering the model's re-entrancy, mid-retry state, event order, failure during retry, and the ProfileSync retry path. The existing `ConnectionLostModelTests` (4) still apply.
2. Files touched: `Assets/Tests/EditMode/ConnectionLostQaTests.cs`, `Assets/Tests/EditMode/ConnectionLostQaTests.cs.meta`. No game code changed.
3. Full EditMode suite via Unity MCP (Editor had the project open): 561 passed, 1 failed, 562 total. SampleScene is still the open scene.
4. Failure: criterion "Retry re-runs the failed step" → `Retry_AfterSaveFailure_ResendsUnsavedChange` → expected the failed save to be re-sent after Retry, got 1 save instead of 2. Cause: `ProfileSync.Reset()` clears the dirty flag, and `ProfileController.RunStartupAsync` then reloads and applies the server copy, so offline changes are dropped. The fix belongs to the building agent (ProfileSync/ProfileController), not QA.
5. Manual checks for Miles: `- [ ] (manual, Miles)` stop the dev server, make a change, and confirm the overlay appears; restart, tap Retry, and confirm it hides with the feed's scroll kept. Also confirm taps don't reach the feed under the overlay, the Retry flow shows "Connecting...", and a startup with the server down shows the overlay. Question for Miles: the overlay copies the hardcoded colours and font from NavBar/ProfileView because no shared style component exists yet. Is that acceptable for greybox?

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

Retry after a failed save now re-sends the unsaved change instead of dropping it. The full EditMode suite passes (562/562), and `SampleScene` is still the open scene.

1. **What changed:** `ProfileSync.Reset()` no longer clears the dirty flag, and there's a new `HasPendingSave` property. `ProfileController.RunStartupAsync` now skips applying the server copy when a save is pending, so local changes survive the retry. The QA test was right and I didn't edit it.
2. **Files touched:** `Assets/Scripts/Inventory/ProfileSync.cs` and `Assets/Scripts/Inventory/ProfileController.cs`.
3. **Tests:** 562 passed, 0 failed.
4. **Left undone (manual, Miles):** stop the server, make a change, confirm the overlay shows, restart and tap Retry. Check that the overlay hides, the change reaches the server, and the feed keeps its scroll. Also check that taps don't reach the feed under the overlay, that "Connecting..." shows during retry, and that a startup with the server down shows the overlay.
5. **Questions for Miles:**
   - After a failed save, Retry now keeps the local state and re-sends it using the freshly loaded server revision. If the server changed meanwhile (e.g. a server-resolved fight, task 017), that local state overwrites it. Is that acceptable, or should the retry take the server copy on a revision mismatch?
   - Are hardcoded greybox colours and font acceptable until a shared style component exists?
