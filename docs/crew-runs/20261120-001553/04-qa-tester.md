# 04-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Five-line report:

1. **Added:** no new tests. Existing EditMode and server tests already cover the 011/012/013/016/017 criteria that can run without a device. The untracked `ServerSliceGapTests.cs` (from an earlier pass) compiles and passes.
2. **Files touched:** none by me. Test files read: `Assets/Tests/EditMode/*` (client, fight, profile, connection-lost suites), `Server/tests/DoomScroller.Server.Tests/*`.
3. **Result:** EditMode via Unity MCP 610/610 passed (Editor, not headless). Server `tools/run-server-tests.sh` 41/41 passed, exit 0, but against in-memory stores in Docker, not the local Postgres. SampleScene is still the active scene.
4. **Undone / gap:** the spec requires the server run "against the local Docker Postgres", and Miles answered yes to a Postgres-backed test. That isn't built. 016's single transaction and the JSONB/unique keys are still unverified at runtime. Failure report: criterion 018 "Full runs pass … against the local Docker Postgres" → no Postgres-backed test exists → only in-memory stores ran. Also unverified: the 1000-fight timing number, which must be logged on the dev machine.
5. **Manual checks for Miles:** `- [ ] (manual, Miles)` fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen.

Question for Miles: should the Postgres-backed server test be built now (needs `tools/run-server-dev.sh` up), or split into its own spec?

RESULT: FAIL
