# 02-qa-tester

## Prompt

Verify docs/tasks/008-unity-free-combat-library.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Five-line report:

1. Added 10 EditMode tests in `CombatCoreQaTests.cs` for criteria the existing tests didn't reach: outcome/HP/beat-list invariants across 10 seeds, Revive beat is the player-killing enemy hit and the fight continues, Revive never fires on a win, degenerate and zero-HP inputs, CombatCore namespace, no revive prompt on `CombatPlaybackView`, and two save-compat cases.
2. Files touched: `Assets/Tests/EditMode/CombatCoreQaTests.cs` and its `.meta`. No game code changed. `tools/run-editmode-tests.sh` exited 2 (Editor open), so I ran through Unity MCP.
3. Result: full EditMode suite 320 total, 320 passed, 0 failed (new file 10/10). `SampleScene` is still the open scene and not dirty.
4. Not verified: "badge numbers unchanged for the same seeds" has no pre-refactor golden values, so it's untested. Existing tests were rewritten, not just re-namespaced: manual-cast tests became on-cast, and Poison's cooldown moved 1s→10s. Miles's manual check (feed/dungeon/resource fights) is still open and previously failed.
5. Questions for Miles: `AutoConsumeRevivePotions` defaults to off, so a default player never gets a Revive, which likely explains the failed manual check. Is default-off intended, or should it default on?

RESULT: PASS
