# 02-qa-tester

## Prompt

Verify docs/tasks/023-debug-borderline-odds-hp.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Tests added: `BorderlineOddsDebugGapTests.cs` (8 cases): null-feed paths of both debug actions, menu validators greyed out outside Play Mode, Likely-everywhere returns none, and tiny-ceiling finder bounds.
2. Files touched: `Assets/Tests/EditMode/BorderlineOddsDebugGapTests.cs` and its `.meta`. No game code changed.
3. Result: EditMode via Unity MCP, 436 total, 436 passed, 0 failed. Headless script exited 2 (Editor open). SampleScene is still the active scene.
4. Left for Miles: the two manual checks in the spec (in-game panel run-through, optional Long-shot loss). Risk: the feed rolls each card's odds with a fresh random seed, but the finder checks one seed, so the borderline HP may show a different tier in the feed. The panel also installs itself at runtime, not via a scene edit (the spec allows either).
5. Question for Miles: is a seed-dependent borderline HP acceptable, or should the finder check several seeds?

RESULT: PASS
