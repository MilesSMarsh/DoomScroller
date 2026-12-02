# 02-qa-tester

## Prompt

Verify docs/tasks/011-dev-player-identity.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

1. Added 8 tests to `ServerClientTests.cs` (13 total): signed-out sign-in then token attach, failed re-sign-in ends at 401 with no retry, 500 doesn't trigger re-sign-in, install id sent in the body, sign-in rejected for missing token / malformed body / non-2xx, and base-URL trailing-slash trimming. The `Make` helper now takes `IServerTransport`.
2. Files touched: `Assets/Tests/EditMode/ServerClientTests.cs` only (no game code edited).
3. Full EditMode suite via Unity MCP: 241 passed, 0 failed (SampleScene still open, not dirty). `ServerClientTests` 13/13. Server tests (`tools/run-server-tests.sh`, Docker): 11/11 passed, covering new id, same id, and 401 for missing/bad/wrong-key/expired tokens.
4. Manual check still open: with the dev server running, Play mode signs in and the server logs one stable player id. Note: `Assets/Resources/` has no `ServerSettings` asset, so `ServerSettings.Load()` falls back to its serialized default `http://localhost:8088`.
5. Questions for Miles: none.

RESULT: PASS
