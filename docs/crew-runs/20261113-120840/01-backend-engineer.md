# 01-backend-engineer

## Prompt

Build the task in docs/tasks/012-server-profile-storage.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** The server now has `GET /profile` and `PUT /profile?revision=N`, which store the whole save as one JSONB row with a revision. A stale revision gets 409, and bodies that are oversized (1 MB by default) or malformed get 400. The server owns the regen clock and current max HP: uploads can't raise it, regen runs on server time, and the floor is 20% of true max. I also created the `fight_records` table for 016. On the client, `IServerClient` gained `LoadProfileAsync` and `SaveProfileAsync`, and `ProfileController` is unchanged.
2. **Files:** In `Server/`: `src/DoomScroller.Server/Profile.cs` and `Program.cs`, `Migrations/003_profiles_and_fights.sql`, `tests/DoomScroller.Server.Tests/ProfileTests.cs`, its `.csproj`, and `tests/fixtures/savedata_sample.json`. In Unity: `Assets/Scripts/Network/IServerClient.cs` and `ServerClient.cs`, and `Assets/Tests/EditMode/ServerClientTests.cs`. The spec status is now `review`.
3. **Tests:** Server tests pass, 22 of 22, run through Docker. The EditMode `ServerClientTests` pass, 16 of 16, run through Unity MCP because the Editor has the project open. `SampleScene` is still the open scene.
4. **Left undone:**
   - The fixture is hand-written in the `JsonUtility` shape, not exported from a real Unity save. Please replace it with a real `savegame.json` when convenient.
   - The Postgres store and migration 003 have no automated test. Only the in-memory store is covered, so please run `tools/run-server-dev.sh` once and try them.
   - The full EditMode suite wasn't run.
5. **Questions for Miles:** None.
