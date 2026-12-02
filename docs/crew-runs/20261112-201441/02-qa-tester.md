# 02-qa-tester

## Prompt

Verify docs/tasks/009-replay-precomputed-fight.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added coverage in `FightReplayTests.cs` (rewritten, 12 tests): the HP timeline across a Revive, a simulator round-trip, misses, overkill floor, close-call edge, `ResolveEncounter` (Treasure → null, deterministic enemy), and a source guard that `CombatPlaybackView` no longer calls `RunUntilDeathOrVictory` or `CastManualAbility`. No game code touched.
2. Files touched: `Assets/Tests/EditMode/FightReplayTests.cs` only.
3. Tests: full EditMode suite via Unity MCP (Editor open, headless script exited 2): 351 passed, 0 failed, 0 skipped; FightReplayTests 12/12. Compile clean. `SampleScene` is still the active scene.
4. Not covered by EditMode: Revive potion consumption, the "REVIVED!" popup, and the HP bar tween live in `CombatPlaybackView` (a MonoBehaviour), so they rest on review only. Stale comment at `CombatResolutionView.cs:16` still mentions a "CombatSimulator instance". Spec 009 stays `review`: the manual check below is open.
5. Questions for Miles: manual check: feed and dungeon fights look as before, and a losing fight with a Revive carried shows the revive and continues.

RESULT: PASS
