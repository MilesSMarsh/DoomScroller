# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/022-odds-refresh-on-hp-change.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

Feed odds now re-estimate when `CurrentMaxHealth` changes, and only then. A new plain-C# `MaxHealthChangeTracker` makes that decision. `FeedController` subscribes to `Health.Changed`, and a new `OnDestroy` unsubscribes both `Health.Changed` and `Loadout.Changed`, which was missing before.
Files: `Feed/MaxHealthChangeTracker.cs` (new), `Feed/FeedController.cs`, `Tests/EditMode/MaxHealthChangeTrackerTests.cs` (new), `Tests/EditMode/WinOddsEstimatorTests.cs` (lower-HP test added; none existed). Two new `.meta` files and the spec Status (now `review`, criteria ticked) also changed.
Tests: 421 passed, 0 failed, run through Unity MCP because the Editor had the project open. `SampleScene` is still the active scene.
Left for Miles (manual): lose a fight and return to the feed; a borderline card's badge should drop a tier without opening the Profile.
Questions for Miles: none.
