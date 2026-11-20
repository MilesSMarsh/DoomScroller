# 018 — QA: server playtest slice end to end

**Owner:** qa-tester
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#persistence-and-save-rules
**Depends on:** 017

## Goal
Confirm the server slice keeps progress and never rerolls a fight, and give Miles a
short manual playtest checklist.

## Acceptance criteria
- [x] EditMode and server tests cover each acceptance criterion of 011, 012, 013, 016
      and 017 that is testable without a device; add missing ones, report gaps.
- [x] Full runs pass: `tools/run-editmode-tests.sh` and `tools/run-server-tests.sh`
      (server tests against the local Docker Postgres).
- [x] A failure report per failing criterion (file, criterion, observed vs. expected).
- [x] A manual checklist for Miles (in the report, not a file): fresh install, reinstall
      keeps progress, force-quit mid-fight replays the same fight, server stopped →
      overlay → Retry, device clock change doesn't affect regen.

## Context
- Memory: memory/systems.md (Save and persistence)
- May read: specs 011–017, `Server/` tests, `Assets/Tests/EditMode/`,
  `Assets/Scripts/Network/`
- May write: `Assets/Tests/EditMode/`, `Server/` test project only

## Out of scope
- Load testing, device builds, hosting.

## Notes
- Known and accepted for this slice (don't report as failures): rewards, shops and
  crafting are client-authoritative and the client uploads the whole save (Miles, Q6);
  sign-in is anonymous by install id (Q3); nothing is deployed (Q4).
- Postgres-backed run added: `tools/run-server-tests.sh --postgres` (PostgresStoreTests, 14 tests: JSONB round-trip, revision 409, unique keys, 016 commit atomicity, ack/pending) in a container on the compose network against a throwaway `ds_test_<guid>` database, migrated then dropped. Default run stays in-memory: 41 pass, 14 Postgres tests skipped. Postgres run: 55/55 pass.
- `tools/run-server-tests.sh` fixed (own obj/bin per project via `Server/Directory.Build.props`); 41/41 pass, exit 0.
- Approved for merge (Miles, 2026-11-20).
