# 01-ui-engineer

## Prompt

Build the task in docs/tasks/023-debug-borderline-odds-hp.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

I added the in-game Debug panel. A "Debug" button (bottom-left) opens "Borderline Odds HP" and "Apply Defeat Penalty" buttons plus a result line. Both buttons and the Editor menu items now call the same shared actions class. The panel installs itself at runtime under `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so I didn't edit the scene. Its styling is placeholder.
Files: new `Feed/BorderlineOddsDebugActions.cs`, new `UI/DebugPanelController.cs` (both with `.meta`), `Editor/BorderlineOddsDebugMenu.cs` (now calls the shared actions), and the task spec (Status set to `review`, panel criterion ticked).
Tests: 428 of 428 EditMode tests passed through Unity MCP. SampleScene is still the open scene, and the console shows only the unrelated "NoSubscription" errors from `generators.ai.unity.com`.
Left undone, all manual for Miles:
- Press Play and check the Debug button shows and the panel opens.
- Check the panel names a card and its drop, and that the badge changes after "Apply Defeat Penalty".
- Check the button doesn't overlap the feed's tap or scroll area, and that the panel doesn't block swipes while it's closed.
- Check the optional lose-a-fight step.
Questions for Miles: none.
