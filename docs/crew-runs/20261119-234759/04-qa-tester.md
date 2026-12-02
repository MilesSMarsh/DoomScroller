# 04-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Tests added:** none this run. Coverage of 011–017 was checked against existing files plus the untracked `ServerSliceGapTests.cs` (6 tests, from an earlier pass). Files touched: none.
2. **Result:** EditMode via Unity MCP 610/610 passed, 0 failed. Server `tools/run-server-tests.sh` 41/41 passed, exit 0. SampleScene is still the active scene. Git shows the Editor run was not a headless batch run.
3. **Failure:** 018 criterion "server tests against the local Docker Postgres" → the server suite uses in-memory stores only, so the Postgres criterion is not met. The spec ticks it [x], which is wrong. Related: 016's single transaction and the JSONB/unique keys have never run against Postgres. Fix is to add a Postgres-backed run (backend-engineer or Miles's decision, Q in spec notes), then re-tick.
4. **Manual checks for Miles (not run by me):** fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight with HP dropped once; server stopped → connection-lost overlay → Retry resends the same fight; device clock change doesn't alter regen. Also run 016's `tools/run-server-dev.sh` POST /fights against real Postgres.
5. **Questions for Miles:** should I flip 018's Postgres checkbox back to [ ] until a Postgres-backed run exists, and do you want that run added to the server suite?

RESULT: FAIL
