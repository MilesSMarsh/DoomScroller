# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/008-unity-free-combat-library.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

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

Report in the five-line format from CLAUDE.md.

## Report

Nothing is built yet. The only failures are the missing code, and the build is still waiting on your approval of the file plan.

1. **What changed:** No code changes this round. Spec 008 requires me to show Miles a file plan and wait for his go-ahead. The QA relay doesn't count as that approval, and the plan's two questions are still unanswered.
2. **Files touched:** None. I haven't touched the 8 failing tests, and they look correct as written.
3. **Test result:** Not re-run. QA's last run was 258 passed and 8 failed, and every failure is the missing CombatCore, `FightInputBuilder` or manual-casting removal.
4. **Left undone:** The whole spec. Once you approve, I build CombatCore, the adapter and the manual-casting removal, then write the determinism and `JsonUtility` round-trip tests. I run the full suite and check that `SampleScene` is still open afterwards.
5. **Questions for Miles:** (a) Do you approve the file plan from my earlier report? (b) Should the new tests go in a separate `DoomScroller.CombatCore.Tests` assembly or the existing EditMode one? (c) May I keep a `Step`/`RunForDuration` API on the core sim until 009 lands? A "go, default answers" reply is enough and I'll start straight away.
