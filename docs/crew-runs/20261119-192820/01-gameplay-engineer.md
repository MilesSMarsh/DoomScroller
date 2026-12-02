# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/017-client-fights-via-server.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

Enemy and Ambush fights now commit through the server, replay the returned result, and a pending fight replays on launch before the feed is usable. None of it has been run in the Editor; the view and coroutine flow is covered only by the manual check.
- **Changed:** `ServerFightService`, a new plain-C# class, commits with one fight id reused on retry, applies HP loss and Revive use once, and takes the new revision. A failed commit shows 014's screen, and Retry resends the same id. A pending fight is replayed and then acknowledged. Treasure and dungeon fights still resolve on the device.
- **Files:** new `Encounters/ServerFightService.cs` and `Tests/EditMode/ServerFightFlowTests.cs`; edited `CombatResolutionView`, `EncounterFlowController`, `ProfileController`, `CombatPlaybackView` and `ProfileSync`. `ProfileSync` (added `SetRevision`) wasn't on the spec's write list.
- **Tests:** 578 passed, 0 failed via Unity MCP, and `SampleScene` is still the open scene. The six new tests cover the stable fight id across retries, applying a loss once, and the pending replay followed by its ack.
- **Left undone:** manual check for Miles: lose a fight, force-quit during the replay, reopen. The same fight should replay with HP dropped once, and a won fight with a Revive carried should keep it. A pending replay approximates the starting HP (adds back the 25% penalty on a loss) and assumes a 50% Revive bar, because the loaded profile is already post-fight.
- **Questions for Miles:** none.
