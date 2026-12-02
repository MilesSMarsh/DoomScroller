# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/007-revive-percent-upgrade.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

Revive now restores a percentage of the fight-start HP (30% base, +10 per Alchemist level, 7 levels to 100%), and the carry cap is back to 3.
- **Files:** `PlayerLoadout.cs`, `VillageAlchemistView.cs`, `VillageTavernView.cs`, `PotionInventoryView.cs`, `CombatPlaybackView.cs`, `SaveData.cs`, `PlayerLoadoutTests.cs`. I also edited `PotionItemDataTests.cs`, which the spec doesn't list, for one renamed-method line.
- **Tests:** 220/220 passed through Unity MCP, since the Editor had the project open. `SampleScene` is still the open scene.
- **Left undone:** SAVE BREAK, as approved. `capacityLevel` is deleted, `qualityLevel` is now read as the percent level, and there is no migration or refund. Delete `savegame.json` before playtesting. Costs (15 gold + 10/level, 2 materials + 1/level) and the Tavern surcharge are placeholders, now extended to 7 levels. The manual checks are for Miles, covering the Alchemist % readout, the Potions tab, Tavern refill stopping at 3, and revive HP in a real fight.
- **Questions for Miles:** none.
