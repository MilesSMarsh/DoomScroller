# 02-qa-tester

## Prompt

Verify docs/tasks/016-server-fight-resolution.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

**Tests added:** 19 methods (22 cases) in `Assets/Tests/EditMode/FightResolutionQaTests.cs`: client fake-transport cases (409, 401, 404, ack path escaping, non-JSON 200, interface defaults), LoadoutMapper vs FightInputBuilder parity including identical fight resolution, Revive firing rules, and pinned defeat max-HP values.
**Files touched:** `Assets/Tests/EditMode/FightResolutionQaTests.cs` (+ `.meta`). No game code or server code changed.
**Result:** EditMode via Unity MCP: 505/505 passed; SampleScene still open. One of my own expectations was wrong on the first run (weapon index), fixed, then green. Server suite (`dotnet test DoomScroller.Server.slnx` in the SDK container): 33/33 passed. `tools/run-server-tests.sh` exited 0 without running anything in my attempt, so that script needs a look.
**Left undone / manual:** `- [ ] (manual, Miles)` `tools/run-server-dev.sh` against real Postgres, then POST /fights end to end. The 1000-fight timing number wasn't logged, but the under-1s test passed. The spec's open question on having `FightInputBuilder` delegate to `LoadoutMapper` is still open; the new parity test guards the duplication either way.
**Questions for Miles:** should `FightInputBuilder` delegate to `LoadoutMapper` now that parity is pinned by tests?

RESULT: PASS
