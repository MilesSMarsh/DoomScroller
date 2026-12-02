# 02-qa-tester

## Prompt

Verify docs/tasks/017-client-fights-via-server.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Added:** 24 EditMode tests in a new `ServerFightFlowQaTests.cs` (+ `.meta`), covering Revive spending (one spent, strongest first, no double-spend, reloaded profile, null loadout), commit failure paths (network error, 400 not retried, capped 409), pending-check and ack failures, recovered start HP, and the revision reaching the next save. The engineer's existing `ServerFightFlowTests.cs` is untouched.
2. **Files touched:** `Assets/Tests/EditMode/ServerFightFlowQaTests.cs`, `Assets/Tests/EditMode/ServerFightFlowQaTests.cs.meta`. No game code changed.
3. **Result:** full EditMode suite via Unity MCP (Editor had the project open): 602 total, 602 passed, 0 failed. The 24 new QA tests are included and pass. SampleScene is still the active scene and not dirty.
4. **Not covered by EditMode:** the `CombatResolutionView` tap-in wiring (CommitFight call, playback, armed flag from `AutoConsumeRevivePotions`), the pending-at-launch view/coroutine flow in `EncounterFlowController`, and the 014 screen on failure. These are MonoBehaviour/scene code and the spec already notes them as having no coverage. The badge criterion is unchanged in the diff and rests on the existing `WinOddsEstimatorTests`.
5. **Manual, Miles:** lose a fight, force-quit mid-replay, reopen (same fight replays, HP drops once); win with a Revive carried (Revive kept); tap an Enemy card with the network off (014 screen appears, Retry resends).

RESULT: PASS
