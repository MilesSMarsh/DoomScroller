# 03-gameplay-engineer

## Prompt

QA found failures on docs/tasks/018-qa-server-slice.md. Fix the game code (not the tests, unless a test is wrong; say so if it is). QA report:

1. **Changed:** No new tests. Every criterion for 011, 012, 013, 016 and 017 that's testable without a device already has a test, and the gap tests from the earlier session (`ServerSliceGapTests.cs`, `SliceGapTests.cs`) cover the rest. SampleScene is still the active scene and not dirty.
2. **Files touched:** none.
3. **Tests:** EditMode 610/610 passed (MCP run, 0 failed). Server 41/41 passed, exit 0, but against in-memory stores, not Postgres.
4. **Undone:** The Postgres-backed server test run Miles approved on 2026-11-20 doesn't exist yet, so the spec's "against the local Docker Postgres" criterion and the JSONB/unique-key/transaction checks are still unverified in tests. The 2026-11-15 manual run against real Postgres covered part of this. Manual checks for Miles: fresh install; reinstall keeps progress; force-quit mid-fight replays the same fight with HP dropped once; stop the server → overlay → Retry; change the device clock → regen unchanged.
5. **Question for Miles:** Should I write the Postgres-backed server test now (the dev Postgres container has no host port, so it needs to run inside the compose network)?

RESULT: FAIL

Report in the five-line format from CLAUDE.md.

## Report

1. **Changed:** nothing. The QA report lists no failing game-code criterion, so there was nothing for me to fix. EditMode passed 610/610 and server tests passed 41/41. The FAIL appears to come only from the missing Postgres-backed test run.
2. **Files touched:** none.
3. **Tests:** I didn't run any. I changed nothing, and QA's results are 610/610 and 41/41.
4. **Left undone:** the Postgres-backed server test. It needs the compose network, since the dev Postgres container has no host port. That is server and test-project work for `backend-engineer` or `qa-tester`, outside my scope. The QA report has no failure report with a file, criterion, and observed versus expected result for me to act on. The manual checks for Miles still stand: fresh install, reinstall keeps progress, force-quit mid-fight replays the same fight with HP dropped once, server stopped shows the overlay then Retry, and a device clock change leaves regen unchanged.
5. **Question for Miles:** if QA saw a specific game-code failure, which file and criterion was it? Otherwise, should 018 go to `backend-engineer` for the Postgres test and not come back to me?
