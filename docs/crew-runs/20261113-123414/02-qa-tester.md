# 02-qa-tester

## Prompt

Verify docs/tasks/022-odds-refresh-on-hp-change.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added `FeedOddsRefreshTests.cs` (+ `.meta`): odds refresh driven by real `PlayerHealth` events (defeat, regen, true-max change, no-op changes, defeat at floor doesn't refresh) and a 20-seed check that lower start HP never raises win fraction. Existing `MaxHealthChangeTrackerTests` and `WinOddsEstimatorTests.LowerStartHp_NeverRaisesWinFraction` cover the rest.
2. Files touched: `Assets/Tests/EditMode/FeedOddsRefreshTests.cs`, `Assets/Tests/EditMode/FeedOddsRefreshTests.cs.meta`. No game code changed.
3. Result (Unity MCP, EditMode, full suite): 430 total, 430 passed, 0 failed. SampleScene is still the open scene. One earlier run had a red test from my fixture (fake `ProfileController` reads as null to Unity, so `OnDestroy` returned early); I removed that assertion rather than touch game code.
4. Not covered by tests: the `FeedController` unsubscribe-on-destroy criterion. It can't be observed in EditMode without a live `ProfileController`, so it is verified by code review only. `Start` wiring and the badge update itself are also untested in EditMode.
5. Manual, Miles (still unchecked in the spec): lose a fight, return to the feed, and confirm a borderline badge drops a tier. Also check that the unsubscribe on scene exit causes no errors.

RESULT: PASS
