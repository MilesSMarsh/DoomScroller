# 02-qa-tester

## Prompt

Verify docs/tasks/018-qa-server-slice.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. **Tests added:** none this run. Gap tests already exist as untracked files: `Assets/Tests/EditMode/ServerSliceGapTests.cs` and `Server/tests/DoomScroller.Server.Tests/SliceGapTests.cs`. Criteria 011–017 are covered except the gaps in line 4.
2. **Files touched:** none this run. Spec 018 is unchanged.
3. **Results:** EditMode via MCP 610/610 pass, SampleScene still open. Server 41/41 pass only from a /tmp copy in the .NET SDK container, against in-memory stores. `tools/run-server-tests.sh` itself exits 1 (CS0579 duplicate attributes from the shared `/tmp/obj`).
4. **Failure:** 018's "full runs pass" criterion → `tools/run-server-tests.sh` → exit 1, build error from the stale `/tmp/obj` clash. Gap: server tests never touch Postgres, so 016's single-transaction write and the JSONB/unique-key behaviour are unverified at runtime.
5. **Manual for Miles:** fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen; overlay blocks Village input.

RESULT: FAIL
