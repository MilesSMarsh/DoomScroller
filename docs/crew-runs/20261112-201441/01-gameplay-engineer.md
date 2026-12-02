# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/009-replay-precomputed-fight.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `CombatPlaybackView.Play` now replays a `FightResult`, with start HP, enemy max HP and revive HP passed in. It no longer calls the simulator, and the Revive potion is consumed only if `reviveFired` is set. A new `FightReplay` helper builds the HP timeline, close-call flag and revive HP. `CombatResolver.ResolveEncounter` and `ResolveStep` resolve locally with a `System.Random` seed, and both callers use them.
2. **Files:** `Combat/FightReplay.cs` (new), `Combat/CombatResolver.cs`, `Combat/CombatPlaybackView.cs`, `Encounters/CombatResolutionView.cs`, `Encounters/DungeonStepPageView.cs`, `Assets/Tests/EditMode/FightReplayTests.cs` (new), and the spec (Status `review`, criteria ticked).
3. **Tests:** run through Unity MCP because the Editor had the project open. 345 of 345 passed, no compile errors, and `SampleScene` is still the open scene.
4. **Left undone:**
   - Manual check for Miles: feed and dungeon fights look as before, and a losing fight with a Revive carried shows the revive and continues.
   - `FightResult` doesn't carry the HP a Revive restores, so `FightReplay.ReviveHp` repeats the simulator's formula, taking the percent from `FightInput.revivePercent`. A server-resolved fight will need that percent too, or `reviveHp` added to `FightResult`.
   - `PlayTimedWindow` (resource minigame) still takes a live simulator, since it's outside this spec.
5. **Questions for Miles:** none.
