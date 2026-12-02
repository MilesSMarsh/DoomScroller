# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/019-named-drops-and-starter-hand.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** Loot and shop rolls now draw from the authored weapon and equipment catalogs. Generated weapons default to `RightHand`. `PlayerLoadout.Equip(item)` only uses slots the item's category allows. Old saves get fixed on load: a misplaced equipped item moves to its first free allowed slot, or is left unequipped if none is free.
2. **Files:** `RewardGenerator.cs`, `EquipmentGenerator.cs` (new `GenerateFromRandomDefinition`), `WeaponGenerator.cs`, `PlayerLoadout.cs`, new `NamedDropsTests.cs`, `StarterWeaponEquipTests.cs`, and the spec (Status set to `review`).
3. **Tests (via Unity MCP, since the Editor was open):** my new tests plus `StarterWeaponEquipTests` pass (6/6). The full run was 275 tests with 11 failures, all in `CombatCoreAcceptanceTests`/`CombatCoreContractTests` (the CombatCore asmdef and types don't exist yet). My one failing test (a too-strict title check) is fixed and was re-run only in the filtered run, not the full suite. `SampleScene` is still the open scene.
4. **Undone:** The "all tests pass" box stays unticked because of those 11 CombatCore failures. Your manual check is still open: fresh save shows the sword in a hand slot, and Rogue Slime/dungeon drops have real names. When a category has no authored definition, `GenerateItem` still falls back to the old "{rarity} {slot}" title.
5. **Questions:** none.
