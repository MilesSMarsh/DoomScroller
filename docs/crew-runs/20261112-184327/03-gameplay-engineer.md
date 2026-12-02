# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/019-named-drops-and-starter-hand.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

Five-line report:

1. **Tests added:** 7 in `NamedDropsTests.cs`, covering the old-save hand migration (weapon in Head moves to first free hand, no-free-hand stays unequipped, valid hand kept), stale-slot `Equip` for shields and armor, a save round-trip, and `GenerateItem` for the Weapon category. Existing tests already covered the loot-table, Shield, RightHand-default and starter-sword criteria.
2. **Files touched:** `Assets/Tests/EditMode/NamedDropsTests.cs` only. No game code changed.
3. **Result:** Unity MCP run (headless script exited 2 because the Editor is open): 282 run, 271 passed, 11 failed. All 11 failures are pre-existing CombatCore tests (`CombatCoreAcceptanceTests`, `CombatCoreContractTests`), not 019, and none of the 019 tests failed. SampleScene is the open scene. Refresh timed out waiting for readiness twice, but `run_tests` still ran.
4. **Left undone:** The "{rarity} {slot}" fallback in `GenerateItem` can't be tested, because every equipable category has an authored definition; testing it would mean removing catalog assets. The spec's "All EditMode tests pass" box stays unchecked until the CombatCore failures are resolved. Manual checks for Miles: a fresh save shows the sword in a hand slot, and a Rogue Slime kill drops named items.
5. **Questions for Miles:** Should 019 be approved while the 11 CombatCore failures remain, or should they block the merge?

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** Nothing. No 019 test failed. The FAIL comes from 11 CombatCore tests (`CombatCoreAcceptanceTests`, `CombatCoreContractTests`), which fail because `Assets/Scripts/CombatCore` and its types don't exist yet. That is a separate task, not a 019 regression.
2. **Files touched:** None. I'm not building the CombatCore library under 019, and the 019 spec doesn't allow it.
3. **Test result:** Per QA's Unity MCP run: 282 run, 271 passed, 11 failed. All 11 are CombatCore, and every 019 test passes, including QA's 7 new ones. I found no wrong tests.
4. **Undone:** The "All EditMode tests pass" box stays unticked until the CombatCore task lands. The manual checks for Miles are still open: a fresh save shows the sword in a hand slot, and a Rogue Slime kill drops named items. The "{rarity} {slot}" fallback in `GenerateItem` is untested, as QA noted.
5. **Questions:** Same as QA's: should 019 merge with the 11 CombatCore failures present? I recommend yes, since they are independent of it.
