# 02-qa-tester

## Prompt

Verify docs/tasks/008-unity-free-combat-library.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **What changed:** Spec 008 is not built. `Assets/Scripts/CombatCore/` doesn't exist and `CastManualAbility`/`ManualAbilityCasting` are still in place. The gameplay-engineer's last run (`docs/crew-runs/20261112-182039`) stopped at its file plan, waiting for Miles's go-ahead. I added reflection-based acceptance checks that compile now and go green as the criteria land. The determinism and round-trip tests are not written, since they need the types first.
2. **Files touched:** `Assets/Tests/EditMode/CombatCoreAcceptanceTests.cs` and its `.meta`. No game code touched.
3. **Test result:** Unity MCP run (Editor open), 266 tests: 258 passed, 8 failed. SampleScene is still the active scene. Failures, all criterion → test → what happened:
   - Criterion 1 → `CombatCore_AsmdefExistsWithNoEngineReferences` → asmdef missing.
   - Criterion 1–2 → `CombatCore_SourceHasNoUnityOrScriptableObjectReferences` → folder missing.
   - Criterion 2–3 → `CombatCore_PlainDataTypeExistsAndIsSerializable` (FightInput, FightResult, CombatBeat, 3 cases) → types don't exist.
   - Criterion 4 → `FightInputBuilder_ExistsInCombatNamespace` → missing.
   - Criterion 5 → `CombatSimulator_HasNoCastManualAbilityMethod` and `GameSettings_HasNoManualAbilityCastingProperty` → both still exist.
   - Save compat (`SaveData_OldSaveWithManualAbilityCastingStillLoads`) passes.
4. **Left undone:** determinism and `JsonUtility` round-trip tests, plus the existing combat/badge suite under the new API, need the CombatCore code first. Manual for Miles: a feed fight, a dungeon fight and a resource node still play and look the same in the Editor.
5. **Questions for Miles:** approve the gameplay-engineer's file plan (its questions: a separate test assembly vs. the existing one, and whether to keep a `Step` API on the core sim until 009).

RESULT: FAIL
