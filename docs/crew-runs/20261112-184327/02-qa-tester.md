# 02-qa-tester

## Prompt

Verify docs/tasks/019-named-drops-and-starter-hand.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Five-line report:

1. **Tests added:** 7 in `NamedDropsTests.cs`, covering the old-save hand migration (weapon in Head moves to first free hand, no-free-hand stays unequipped, valid hand kept), stale-slot `Equip` for shields and armor, a save round-trip, and `GenerateItem` for the Weapon category. Existing tests already covered the loot-table, Shield, RightHand-default and starter-sword criteria.
2. **Files touched:** `Assets/Tests/EditMode/NamedDropsTests.cs` only. No game code changed.
3. **Result:** Unity MCP run (headless script exited 2 because the Editor is open): 282 run, 271 passed, 11 failed. All 11 failures are pre-existing CombatCore tests (`CombatCoreAcceptanceTests`, `CombatCoreContractTests`), not 019, and none of the 019 tests failed. SampleScene is the open scene. Refresh timed out waiting for readiness twice, but `run_tests` still ran.
4. **Left undone:** The "{rarity} {slot}" fallback in `GenerateItem` can't be tested, because every equipable category has an authored definition; testing it would mean removing catalog assets. The spec's "All EditMode tests pass" box stays unchecked until the CombatCore failures are resolved. Manual checks for Miles: a fresh save shows the sword in a hand slot, and a Rogue Slime kill drops named items.
5. **Questions for Miles:** Should 019 be approved while the 11 CombatCore failures remain, or should they block the merge?

RESULT: FAIL
