# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/023-debug-borderline-odds-hp.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** I added the borderline-HP finder (`BorderlineOddsFinder.TryFind`) and the two Play Mode menu items, `DoomScroller/Debug/Borderline Odds HP` and `Apply Defeat Penalty`. The runtime hooks are `PlayerHealth.DebugSetCurrentMaxHealth` (fires `Changed`) and `FeedController.DebugProfile` / `DebugVisibleFightCards`, all behind `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. No content, balance or save changes.
2. **Files:** `Feed/BorderlineOddsFinder.cs`, `Editor/BorderlineOddsDebugMenu.cs`, `Tests/EditMode/BorderlineOddsFinderTests.cs` (each with a `.meta`), plus small edits to `PlayerHealth.cs`, `FeedController.cs` and the spec (Status `review`, code criteria ticked).
3. **Tests:** 413/413 EditMode passed via Unity MCP, because the Editor has the project open. `SampleScene` is still the active scene.
4. **Undone:** The two manual checks for Miles are still unticked, because the menu items need Play Mode. The finder uses one fixed seed, but the feed re-estimates with random seeds. A badge right at the HP edge can therefore differ slightly, so if the badge doesn't drop, run Borderline again.
5. **Question for Miles:** Is an Editor menu item acceptable for this, or do you want an in-game dev panel? (Already in the spec Notes.)
