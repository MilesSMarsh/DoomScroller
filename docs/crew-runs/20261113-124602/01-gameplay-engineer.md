# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/022-odds-refresh-on-hp-change.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `FeedController` now re-estimates visible odds when `PlayerHealth.CurrentMaxHealth` changes. A new `MaxHealthChangeTracker` skips unchanged values and always counts the first value. It also unsubscribes from `Health.Changed` in `OnDestroy`. The code was already in the working tree. I only verified it and set the spec Status to `review`.
2. **Files:** `Assets/Scripts/Feed/FeedController.cs`, `Assets/Scripts/Feed/MaxHealthChangeTracker.cs`, `Assets/Tests/EditMode/MaxHealthChangeTrackerTests.cs`, `Assets/Tests/EditMode/FeedOddsRefreshTests.cs`, `Assets/Tests/EditMode/WinOddsEstimatorTests.cs`.
3. **Tests:** The Editor had the project open, so I ran EditMode through Unity MCP. 430 passed, 0 failed. `SampleScene` is still the open scene.
4. **Undone:** The manual check is still unticked. Your note says you couldn't tell whether a badge changed, because the cards aren't balanced to show it. I didn't change that.
5. **Questions for Miles:** None.
