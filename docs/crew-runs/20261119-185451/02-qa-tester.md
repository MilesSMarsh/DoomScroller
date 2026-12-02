# 02-qa-tester

## Prompt

Verify docs/tasks/014-connection-lost-screen.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 12 EditMode tests in `ConnectionLostQaTests.cs` (plus `.meta`) covering the model's re-entrancy, mid-retry state, event order, failure during retry, and the ProfileSync retry path. The existing `ConnectionLostModelTests` (4) still apply.
2. Files touched: `Assets/Tests/EditMode/ConnectionLostQaTests.cs`, `Assets/Tests/EditMode/ConnectionLostQaTests.cs.meta`. No game code changed.
3. Full EditMode suite via Unity MCP (Editor had the project open): 561 passed, 1 failed, 562 total. SampleScene is still the open scene.
4. Failure: criterion "Retry re-runs the failed step" → `Retry_AfterSaveFailure_ResendsUnsavedChange` → expected the failed save to be re-sent after Retry, got 1 save instead of 2. Cause: `ProfileSync.Reset()` clears the dirty flag, and `ProfileController.RunStartupAsync` then reloads and applies the server copy, so offline changes are dropped. The fix belongs to the building agent (ProfileSync/ProfileController), not QA.
5. Manual checks for Miles: `- [ ] (manual, Miles)` stop the dev server, make a change, and confirm the overlay appears; restart, tap Retry, and confirm it hides with the feed's scroll kept. Also confirm taps don't reach the feed under the overlay, the Retry flow shows "Connecting...", and a startup with the server down shows the overlay. Question for Miles: the overlay copies the hardcoded colours and font from NavBar/ProfileView because no shared style component exists yet. Is that acceptable for greybox?

RESULT: FAIL
