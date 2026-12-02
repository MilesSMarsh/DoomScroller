# 01-gameplay-engineer

## Prompt

Build the task in docs/tasks/018-qa-server-slice.md. Read only the files the spec names. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Don't commit. Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** I added no new code, because the gap tests from the earlier QA pass were already in place. This run verified them. There are no failing criteria, so no failure reports. The spec is now `review`.
2. **Files:** `Assets/Tests/EditMode/ServerSliceGapTests.cs`, `Server/tests/DoomScroller.Server.Tests/SliceGapTests.cs` and `PostgresStoreTests.cs` (existing, untouched); I edited only the spec's Status.
3. **Tests:** EditMode via MCP passed 610/610, and `tools/run-server-tests.sh --postgres` passed 55/55. `SampleScene` is still the open scene.
4. **Left undone:** I didn't check the 011–017 criteria against the tests again. The manual checklist for Miles (device only, not verified):
   - [ ] Fresh install starts a new profile.
   - [ ] Reinstall keeps progress.
   - [ ] Force-quit mid-fight, then relaunch: the same fight replays.
   - [ ] Stop the server: the overlay appears, then Retry reconnects.
   - [ ] Changing the device clock doesn't change regen.
5. **Questions:** none.
