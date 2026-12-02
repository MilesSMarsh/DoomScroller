# 02-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Changed:** No new tests. Every criterion for 011, 012, 013, 016 and 017 that's testable without a device already has a test, and the gap tests from the earlier session (`ServerSliceGapTests.cs`, `SliceGapTests.cs`) cover the rest. SampleScene is still the active scene and not dirty.
2. **Files touched:** none.
3. **Tests:** EditMode 610/610 passed (MCP run, 0 failed). Server 41/41 passed, exit 0, but against in-memory stores, not Postgres.
4. **Undone:** The Postgres-backed server test run Miles approved on 2026-11-20 doesn't exist yet, so the spec's "against the local Docker Postgres" criterion and the JSONB/unique-key/transaction checks are still unverified in tests. The 2026-11-15 manual run against real Postgres covered part of this. Manual checks for Miles: fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight with HP dropped once; stop the server → overlay → Retry; change the device clock → regen unchanged.
5. **Question for Miles:** Should I write the Postgres-backed server test now (the dev Postgres container has no host port, so it needs to run inside the compose network)?

RESULT: FAIL
