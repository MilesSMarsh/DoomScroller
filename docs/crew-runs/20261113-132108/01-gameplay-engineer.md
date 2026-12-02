# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/013-client-profile-via-server.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `ProfileController` now signs in, loads the profile from the server and applies it, or starts fresh for a new player. Saves are debounced, with one in flight and one queued, and pause/quit flush. After each load or save the client takes the server's `healthCurrentMax` and regen clock. `PlayerHealth` regen runs on server time. Any sign-in, load or save failure raises `ConnectionLost` and never starts a fresh profile. A 409 on save reloads the server profile. `SaveSystem` is no longer called.
2. **Files:** new `Inventory/ProfileSync.cs` and `Tests/EditMode/ProfileSyncTests.cs`. Edited `Inventory/ProfileController.cs`, `Progression/PlayerHealth.cs`, `Progression/SaveSystem.cs` (marked unused), and the spec (Status `review`).
3. **Tests:** 446/446 EditMode pass, run through Unity MCP because the Editor had the project open. `SampleScene` is still the open scene.
4. **Left undone:** The manual check is for Miles: with the dev server running, play, quit, delete the persistent data folder, play again, and confirm gold, gear and HP are back. Nothing blocks gameplay input yet; `ProfileController` only exposes `IsLoaded` and `Loaded`. I didn't touch the feed or nav bar because they're outside the spec's file list.
5. **Question for Miles:** Is it OK to leave the loading overlay and input block to 014? I put this question in the spec's Notes too.
