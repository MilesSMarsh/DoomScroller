# 02-qa-tester

## Prompt

Verify docs/tasks/009-replay-precomputed-fight.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Verified spec 009's automated criteria. Added `FightReplayQaTests`: Revive HP parity with `CombatSimulator`, a 200-seed fight sweep checking per-beat HP and final HP, `ResolveStep` room handling, and source checks that the views replay the result and spend the Revive only when it fired.
2. Files: `Assets/Tests/EditMode/FightReplayQaTests.cs` and its `.meta`. No game code touched.
3. Unity MCP EditMode run: 359 passed, 0 failed (the headless script exited 2 because the Editor has the project open). `SampleScene` is still the open scene.
4. Not verified in EditMode: cooldown-bar animation, the REVIVED popup, and the view's runtime behaviour. Stale comments remain in `CombatResolutionView.cs` (line 16 says "CombatSimulator instance", line 156 names `CreateSimulator`). The spec's manual check (criterion 6) is still open for Miles.
5. Questions for Miles: none beyond the one already in the spec (should the manual check grant a Revive so it can be tested?).

RESULT: PASS
