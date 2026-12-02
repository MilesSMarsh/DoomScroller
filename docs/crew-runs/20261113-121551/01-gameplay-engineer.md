# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/015-encounter-data-export.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

- **Changed:** `EncounterData.Id` now returns the asset name, with no new serialized field. The Editor menu item `DoomScroller/Export Encounter Data` and the batch method `EncounterDataExporter.ExportBatch` write `Server/data/encounters.json`. I generated that file from the 19 Enemy and Ambush encounters, and it holds id, type, HP, damage, speed and damage-type multipliers.
- **Files touched:** `Feed/EncounterData.cs`, new `Assets/Scripts/Editor/{EncounterDataExporter.cs, DoomScroller.Editor.asmdef}`, `Server/data/encounters.json`, new `Assets/Tests/EditMode/EncounterDataExportTests.cs`, the EditMode test asmdef (reference added), and spec 015 (Status `review`, criteria ticked).
- **Tests:** Run through Unity MCP with the Editor open. 382 passed, 0 failed, including the per-encounter values test and the stale-data guard. `SampleScene` is still the open scene.
- **Left undone:** I haven't run the batch method itself, only the menu item. The new asmdef was needed because `Assets/Scripts/Editor` sits inside the runtime assembly. Floats come out as `0.8999999761581421` because `JsonUtility` writes them that way.
- **Questions for Miles:** None.
