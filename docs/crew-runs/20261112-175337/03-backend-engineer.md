# 03-backend-engineer

## Prompt

QA found failures on docs/tasks/011-dev-player-identity.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

Task 011 verification is done. Automated criteria pass, but the manual Play-mode criterion is still open, so the spec isn't complete.

1. Added `ServerClientContractTests.cs` (9 tests) for the gaps: timeout passthrough, fresh token and original body on 401 retry, status-0 handling, install id surviving a new client, ServerSettings fallback, and PlayerPrefs store round-trip. Existing tests already covered token attach and 401 re-sign-in, and `AuthTests.cs` covers the server criteria.
2. Files: `Assets/Tests/EditMode/ServerClientContractTests.cs` and its `.meta`. No game code touched.
3. EditMode 252/252 pass (Unity MCP run). One of my new tests failed first: a missing PlayerPrefs key reads `""`, not `null`. I fixed the test; the store is fine because all consumers use `IsNullOrEmpty`. Server tests 11/11 pass (Docker). SampleScene is still the open scene.
4. Manual Play-mode check is still open. Cause: the dev server on :8088 is stale. `/health` returns 200, but `POST /auth/anonymous` returns 404, so it predates the auth code. Rebuild with `tools/run-server-dev.sh`, then re-check.
5. Question for Miles: rebuild the dev server and re-run the Play-mode check?

Manual checks for Miles:
- [ ] (manual, Miles) With the rebuilt dev server running, Play mode signs in and the server logs one player id that stays the same across Play sessions.

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** No game code changed. The failure is a stale dev server container, not a code bug. I confirmed it: `/health` returns 200, but `POST /auth/anonymous` returns 404, so the running image predates the auth code. The client and server code are fine, and QA's tests all pass.
2. **Files touched:** none.
3. **Tests:** QA reported EditMode 252/252 and server 11/11. I re-ran nothing.
4. **Left undone (Miles):** Rebuild and restart the dev server with `tools/run-server-dev.sh`. It runs `docker compose up --build`, and the running container may need `docker compose down` first. Then press Play. You should see a `Sign-in for player …` line in the server logs and `[Server] Signed in as player …` in the Unity console. Play again and check the id is the same. I didn't touch your running container.
5. **Questions:** none. Do you want a note in `Server/` or the README that code changes need a rebuild?
