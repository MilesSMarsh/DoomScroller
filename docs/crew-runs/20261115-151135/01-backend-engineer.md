# 01-backend-engineer

## Prompt

Build the task in docs/tasks/016-server-fight-resolution.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `POST /fights`, `GET /fights/pending` and `POST /fights/{id}/ack` are in. The server draws the seed, runs CombatCore from the stored profile and commits the fight row and profile update in one transaction. A repeat fight id returns the stored result. Client `CommitFightAsync`, `GetPendingFightAsync` and `AcknowledgeFightAsync` are added with default implementations, so the three existing test fakes still compile.
2. **Files:** new `Assets/Scripts/CombatCore/LoadoutMapper.cs` (+`.meta`), `Server/src/DoomScroller.Server/{Fights,Encounters}.cs` and `Server/tests/.../FightTests.cs`. Edited `Program.cs`, `Profile.cs`, the server `.csproj`, `Dockerfile`, `docker-compose.yml`, `tools/run-server-tests.sh`, `IServerClient.cs`, `ServerClient.cs`, `ServerClientTests.cs` and the spec. The Docker and test-script edits were needed so the build can see CombatCore.
3. **Tests:** server 33/33 pass; 1000 fights ran in 291 ms. Unity EditMode (via MCP) 483/483 pass, and `SampleScene` is still the open scene. I stopped Play Mode in the Editor so the tests could run.
4. **Undone:**
   - The Postgres store hasn't run against a real database, only the in-memory stores.
   - Only `Enemy` encounters resolve; `Ambush` returns 400.
   - `FightInputBuilder` still has its own copy of the item mapping, because I couldn't write to `Combat/`.
5. **Question for Miles:** can the gameplay-engineer make `FightInputBuilder` call `LoadoutMapper`? It also needs a manual run of `tools/run-server-dev.sh` with a real POST /fights. Both are noted in the spec, which is set to `review`.
