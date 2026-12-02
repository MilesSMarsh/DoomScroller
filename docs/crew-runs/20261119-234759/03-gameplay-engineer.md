# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/018-qa-server-slice.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

1. **Tests added:** none this run. Gap tests already exist as untracked files: `Assets/Tests/EditMode/ServerSliceGapTests.cs` and `Server/tests/DoomScroller.Server.Tests/SliceGapTests.cs`. Criteria 011–017 are covered except the gaps in line 4.
2. **Files touched:** none this run. Spec 018 is unchanged.
3. **Results:** EditMode via MCP 610/610 pass, SampleScene still open. Server 41/41 pass only from a /tmp copy in the .NET SDK container, against in-memory stores. `tools/run-server-tests.sh` itself exits 1 (CS0579 duplicate attributes from the shared `/tmp/obj`).
4. **Failure:** 018's "full runs pass" criterion → `tools/run-server-tests.sh` → exit 1, build error from the stale `/tmp/obj` clash. Gap: server tests never touch Postgres, so 016's single-transaction write and the JSONB/unique-key behaviour are unverified at runtime.
5. **Manual for Miles:** fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight; server stopped → overlay → Retry; device clock change doesn't affect regen; overlay blocks Village input.

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** `tools/run-server-tests.sh` now exits 0. The Docker build gave both projects the same `/tmp/obj`, and the root-owned `obj/` folders in the repo were being compiled in as source. `Server/Directory.Build.props` now gives each project its own obj/bin outside the repo and excludes `obj/**` and `bin/**` from compilation.
2. **Files:** `tools/run-server-tests.sh`, `Server/Directory.Build.props` (new), `docs/tasks/018-qa-server-slice.md`. No game code or tests changed, and no test was wrong.
3. **Tests:** server 41/41 passed through the script itself (exit 0). I did not re-run EditMode because no C# under `Assets/` changed; it was 610/610 in the earlier run.
4. **Undone:** The Postgres-backed test run is not added. The server tests still use in-memory stores, so 016's single transaction and the JSONB/unique keys stay unverified at runtime. The root-owned `Server/src/DoomScroller.Server/obj` and `Server/tests/DoomScroller.Server.Tests/obj` folders are still there; they need `sudo rm -rf` to clear, and the script now ignores them.
5. **Question for Miles:** Should I add a Postgres-backed server test run against the local Docker Postgres?
