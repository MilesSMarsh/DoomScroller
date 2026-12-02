# 02-qa-tester

## Prompt

Verify docs/tasks/007-revive-percent-upgrade.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 8 EditMode tests to `PlayerLoadoutTests.cs`: percent clamps at 100 from a 95 base, full fight-start HP heal at max level, shared potion asset not mutated, refused upgrade spends nothing, best Revive by effective percent, null when no Revive, Tavern refill stops at 3, and max-level save/load. I also corrected one of my own expectations after the first run (the starting Revive counts toward the cap).
2. Files touched: `Assets/Tests/EditMode/PlayerLoadoutTests.cs` only. No game code changed.
3. Result: 228/228 EditMode tests passed via Unity MCP (headless script exited 2 because the Editor has the project open). Active scene is still `Assets/Scenes/SampleScene.unity`. Spec criteria are covered except the manual check below.
4. Left undone: the save break is unverified in play. Delete `savegame.json` before playtesting; old flat-HP levels are not converted, and upgrade costs and the Tavern surcharge are placeholders. Spec status is still `review`. Manual, Miles: the spec's last checkbox (Alchemist % readout, Potions tab % after buying, Tavern stops at 3, Revive restores roughly the shown % in a real fight).
5. Questions for Miles: none.

RESULT: PASS
