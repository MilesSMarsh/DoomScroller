# 02-qa-tester

## Prompt

Verify docs/tasks/011-dev-player-identity.md against its acceptance criteria. Add EditMode tests for uncovered criteria, then run the full suite. If the Unity Editor has the project open, run tests through Unity MCP and afterwards make sure Assets/Scenes/SampleScene.unity is still the open scene. Report in the five-line format from CLAUDE.md. Then end with exactly one line: RESULT: PASS or RESULT: FAIL

## Report

Task 011 verification is done. Automated criteria pass, but the manual Play-mode criterion is still open, so the spec isn't complete.

1. Added `ServerClientContractTests.cs` (9 tests) for the gaps: timeout passthrough, fresh token and original body on 401 retry, status-0 handling, install id surviving a new client, ServerSettings fallback, and PlayerPrefs store round-trip. Existing tests already covered token attach and 401 re-sign-in, and `AuthTests.cs` covers the server criteria.
2. Files: `Assets/Tests/EditMode/ServerClientContractTests.cs` and its `.meta`. No game code touched.
3. EditMode 252/252 pass (Unity MCP run). One of my new tests failed first: a missing PlayerPrefs key reads `""`, not `null`. I fixed the test; the store is fine because all consumers use `IsNullOrEmpty`. Server tests 11/11 pass (Docker). SampleScene is still the open scene.
4. Manual Play-mode check is still open. Cause: the dev server on :8088 is stale. `/health` returns 200, but `POST /auth/anonymous` returns 404, so it predates the auth code. Rebuild with `tools/run-server-dev.sh`, then re-check.
5. Question for Miles: rebuild the dev server and re-run the Play-mode check?

Manual checks for Miles:
- [ ] (manual, Miles) With the rebuilt dev server running, Play mode signs in and the server logs one player id that stays the same across Play sessions.

RESULT: FAIL
