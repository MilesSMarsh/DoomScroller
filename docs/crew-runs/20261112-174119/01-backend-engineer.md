# 01-backend-engineer

## Prompt

Build the task in docs/tasks/011-dev-player-identity.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **What changed:** `POST /auth/anonymous` takes an install id and returns the player id plus a signed token (HMAC-SHA256, key from `JWT_SIGNING_KEY`, 30-day life). A new `players` table, with nullable platform columns ready for later linking, holds one row per install. A token check returns 401 on every path except `/health` and `/auth/anonymous`. I added `GET /auth/me` as a minimal authenticated endpoint. On the client, `ServerClient` implements `IServerClient`, with the transport, credential store and settings behind interfaces. It makes one re-sign-in and one retry on a 401.
2. **Files touched:** Server: `Auth.cs`, `Program.cs`, `Migrations/002_players.sql`, `AuthTests.cs`, `.env.example`, `docker-compose.yml`, and the git-ignored `.env`, which got a dev key. Client: `Assets/Scripts/Network/*.cs` (5 files), `Assets/Tests/EditMode/ServerClientTests.cs`, plus the spec status set to `review`.
3. **Tests:** Server tests pass, 11 of 11, including 8 new auth tests. The 5 new EditMode `ServerClientTests` pass through Unity MCP. I did not run the full EditMode suite. `SampleScene` is still the active scene.
4. **Left undone:**
   - **Manual check (Miles):** run the dev server, enter Play mode, and confirm the server logs one player id that stays the same across sessions. Nothing calls `ServerClient.CreateDefault()` yet, so you'll need to hook it into startup first. The spec limited me to reading `ProfileController` for startup order, not editing it.
   - **Settings asset:** I did not create a `Resources/ServerSettings` asset. Without one, the base URL falls back to `http://localhost:8088`. Create it via Assets > Create > DoomScroller > Server Settings.
   - **Postgres path:** the real Postgres player store isn't tested against a live database. The server tests use an in-memory store.
5. **Questions for Miles:** none.
