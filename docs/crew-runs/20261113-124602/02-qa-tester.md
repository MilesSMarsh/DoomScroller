# 02-qa-tester

## Prompt

Verify docs/tasks/022-odds-refresh-on-hp-change.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Tests added: none; existing coverage is `MaxHealthChangeTrackerTests` (refresh on decrease/increase, no refresh on unchanged, first value counts), `FeedOddsRefreshTests` (real PlayerHealth events drive the tracker; low-HP odds never beat high-HP across seeds 1–20), and the `LowerStartHp_NeverRaisesWinFraction` test in `WinOddsEstimatorTests`.
Files touched: none.
Result: EditMode full suite via Unity MCP (the headless script exited 2 because the Editor has the project open): 430 total, 430 passed, 0 failed. SampleScene is still the open scene.
Gaps: FeedController's unsubscribe in `OnDestroy` is code-reviewed only. `Start` needs the scene bootstrappers, so no EditMode test can reach it, and the existing test file says the same. The criterion for the odds re-estimate on `Health.Changed` is likewise only wired in `Start` and not directly tested.
Manual, Miles: lose a fight and check that a borderline badge drops a tier. Your note in the spec says this check failed because you couldn't find a borderline card, so it needs a card set that actually sits near a tier boundary before it can be judged.

RESULT: PASS
