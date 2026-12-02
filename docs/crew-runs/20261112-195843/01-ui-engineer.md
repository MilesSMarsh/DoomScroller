# 01-ui-engineer

## Prompt

Build the task in docs/tasks/020-lock-fight-reward-swipe.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `CombatResolutionView` now clamps the live drag to the reachable pages, so a locked fight or defeat can't be dragged toward the reward page. A Treasure card is pinned to page 1. `OnDrag` and `OnEndDrag` share a new `MaxReachablePage` helper, and the clamp is the static `ClampDragX(rawX, minPage, maxPage, pageWidth)`.
2. **Files:** `Assets/Scripts/Encounters/CombatResolutionView.cs`, new `Assets/Tests/EditMode/CombatResolutionDragClampTests.cs` and its `.meta`, and the spec status set to `review`.
3. **Tests:** run through Unity MCP because the Editor has the project open, 324/324 passed. That includes 4 new tests: locked clamps to 0, unlocked allows down to `-pageWidth`, Treasure pins both ways. The console shows only the existing Unity AI `NoSubscription` errors. `SampleScene` is still the active scene.
4. **Manual checks for Miles, in Play:** drag left during a fight and after a loss and the screen shouldn't move; win and swipe to the chest; open a Treasure card and drag right.
5. **Questions:** none.
