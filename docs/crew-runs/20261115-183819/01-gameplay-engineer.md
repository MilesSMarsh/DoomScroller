# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/013-client-profile-via-server.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. I couldn't reproduce the reset. In two Editor Play runs against the rebuilt dev server, the first run created and saved the profile (PUT `revision=0`, 200). The second run loaded it with no new save. The earlier failure matches players with no stored profile, so those saves probably never reached the server.
2. I added `[ProfileSync]` warnings for load, save and connection-lost failures, because failures were silent before. I did not test that a gold or gear change survives a restart. Files touched: `Assets/Scripts/Inventory/ProfileSync.cs` and `docs/tasks/013-client-profile-via-server.md`, whose Status is now `review`.
3. Tests, run through Unity MCP: 505 passed, 0 failed. `SampleScene` is still the open scene.
4. Left undone: the manual check (play, change gold or gear, quit, delete the persistent data folder, play again). Please rerun it against the rebuilt server; if gold or gear are still lost, the new warnings in the console should say why.
5. Question for Miles: the install id and token live in PlayerPrefs, not the persistent data folder. Deleting that folder won't make you a new player, so the check tests the server round trip. Is that what you want?
