# 04-qa-tester

## Prompt

Verify docs/tasks/019-named-drops-and-starter-hand.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 2 tests to `NamedDropsTests.cs` (weapon titles equal `TitleFor`; a valid armor piece in Head survives restore). Together with the existing tests in that file and `StarterWeaponEquipTests`, every 019 criterion has coverage.
2. Touched only `Assets/Tests/EditMode/NamedDropsTests.cs`. No game code changed. The headless script exited 2 because the Editor is open, so I ran the suite through Unity MCP.
3. 283 EditMode tests ran: 272 passed, 11 failed. All 11 failures are `CombatCoreAcceptanceTests`/`CombatCoreContractTests` (task 008, not built), which the spec already flags. No 019 test failed. `SampleScene` is still the open scene.
4. Spec box "All EditMode tests pass" stays unchecked until the CombatCore failures are resolved. The fallback path for a category with no authored definition is untested, because every equipment category has authored content.
5. Manual for Miles: (a) fresh save shows the Hallow Wood Sword in a hand slot; (b) clear a dungeon or kill a Rogue Slime and confirm the drops have real names.

RESULT: FAIL
