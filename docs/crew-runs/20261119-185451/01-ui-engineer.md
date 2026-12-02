# 01-ui-engineer

## Prompt

Build the task in docs/tasks/014-connection-lost-screen.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

Added the connection-lost overlay: a full-screen greybox "Can't reach the server" with a Retry button, plus a "Connecting..." state while retrying. It appears on `ProfileController.ConnectionLost`, covers the feed, Village and nav bar, and hides once `RunStartupAsync` loads the profile. The feed is only covered, never touched, so scroll position stays. I didn't test the overlay in a running scene.
- **Files:** new `Assets/Scripts/UI/ConnectionLostModel.cs` (plain C# state), `Assets/Scripts/UI/ConnectionLostView.cs` (runtime-built, hooked in by `RuntimeInitializeOnLoadMethod`, so no scene edit), and `Assets/Tests/EditMode/ConnectionLostModelTests.cs`. Spec status is now `review`.
- **Tests:** 550/550 EditMode passed via MCP. The console has one error, "Invalid AssetDatabase path: /UI/ConnectionLostView.cs", which I didn't trace. `SampleScene` is still the open scene.
- **Left undone (manual, Miles):** stop the dev server mid-session and check the overlay shows on the next save. Then restart it, tap Retry, and check it hides and play continues. Also check that feed scroll position survives.
- **Questions for Miles:** none.
