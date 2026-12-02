# 04-qa-tester

## Prompt

Verify docs/tasks/008-unity-free-combat-library.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Tests added:** `CombatCoreContractTests.cs` (+ `.meta`): same-seed replay identical, different seeds diverge, JSON round-trip for `FightInput`/`FightResult`, and a same-input resolver determinism check. The two round-trip and resolver checks use reflection, so they stay red until the CombatCore types exist. The existing `CombatCoreAcceptanceTests.cs` already covers the asmdef, banned references, and manual-casting removal.
2. **Files touched:** `Assets/Tests/EditMode/CombatCoreContractTests.cs`, `CombatCoreContractTests.cs.meta`. No game code changed.
3. **Result:** the headless script exited 2 (Editor open), so I ran through Unity MCP after a compile refresh. Job finished with 271 tests: 11 failed, 260 passed (assumes no skips). Scene check: SampleScene is still open and clean.
4. **Undone (spec 008 is not implemented):** no `Assets/Scripts/CombatCore/` folder or asmdef; `FightInput`, `FightResult`, `CombatBeat` (in CombatCore), and `FightInputBuilder` don't exist; `CastManualAbility`, `GameSettings.ManualAbilityCasting`, and the Revive dialog are still present. Revive-fires-once-at-a-beat has no test yet because the result shape doesn't exist. The 11 failures are all the expected red checks from those gaps; the new seed-replay tests pass on today's sim.
5. **Questions for Miles:** manual checks (unverified by me): (manual, Miles) feed fight, dungeon fight, and resource node still play and look the same in the Editor. Also, the file-plan go-ahead before the refactor is still pending, since no code has landed yet.

RESULT: FAIL
