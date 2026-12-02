# 02-qa-tester

## Prompt

Verify docs/tasks/008-unity-free-combat-library.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 18 EditMode tests in `CombatCoreAdapterTests.cs`, covering the criteria the earlier tests missed: adapter Revive arming (best of three potions, auto-consume off, null settings), enemy and resource mapping, the Revive min-1 floor and round-up, single fire with three potions, null arrays in `FightInput`, JSON round-trips of adapter-built fights, and manual-casting removal by reflection.
2. Files touched: `Assets/Tests/EditMode/CombatCoreAdapterTests.cs` and its `.meta`. No game code changed.
3. Result: Unity MCP full EditMode run, 310 passed / 0 failed (the 6 `DoomScroller.CombatCore.Tests` included). The first run had one failure, a bug in my test's null-vs-empty string comparison, which I fixed. The headless script exited 2 because the Editor has the project open. SampleScene is still the open scene and not dirty.
4. Undone or flagged: HEAD's `CombatPlaybackView` spent the Revive potion when it fired (`loadout.ConsumeRevivePotion`, old line 320). Nothing calls `ConsumeRevivePotion` now, so a carried potion can revive every fight. The spec doesn't name consumption, so I didn't fail it. The badge numbers are not compared against HEAD (only the existing WinOdds and FeedBadge tests cover them). Miles's manual check is still open.
5. Questions for Miles: should Revive consumption come back in 008 or move to 009?

RESULT: PASS
