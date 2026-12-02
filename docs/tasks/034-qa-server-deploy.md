# 034 — QA: production stack, backups and deploy scripts

**Owner:** qa-tester
**Size:** M
**Status:** todo
**GDD:** docs/gdd/GDD.md#persistence-and-save-rules
**Depends on:** 031, 032, 033

## Goal
Confirm the hosted setup keeps progress through restarts, deploys and a restore, and
exposes nothing but https.

## Acceptance criteria
- [ ] Full runs pass: `tools/run-editmode-tests.sh` and `tools/run-server-tests.sh`
      (plus `--postgres`).
- [ ] Local prod-stack check (`Server/docker-compose.prod.yml`, `SERVER_DOMAIN=localhost`,
      throwaway `.env`): `/health` over https answers with `databaseReachable: true`;
      ports 5432 and 8080 are not reachable from the host; http redirects to https;
      `docker compose restart` keeps a profile created via `/auth/anonymous` +
      `PUT /profile`.
- [ ] Backup/restore round trip: create a profile, run `tools/server-backup.sh`, change
      the profile, run `tools/server-restore.sh <dump>`, the original profile and
      revision are back; rotation deletes dumps older than `BACKUP_KEEP_DAYS` and keeps
      the newest.
- [ ] `tools/server-check-env.sh` rejects a `change-me` secret and a short JWT key;
      `tools/deploy-server.sh` refuses a dirty tree; all `tools/server-*.sh` and
      `tools/deploy-server.sh` pass `shellcheck`.
- [ ] The prod compose file and `.env.production.example` contain no real secrets and
      no dev-only flags (`PLATFORM_AUTH_DEV`, published DB/server ports).
- [ ] A failure report per failing criterion (file, criterion, observed vs. expected).
- [ ] A manual checklist for Miles (in the report, not a file): against the live
      server — `/health` in a browser, TestFlight build signs in and keeps progress
      across app restarts (a reinstall still makes a new anonymous player until 025),
      instance reboot keeps progress, a deploy changes `/health` version,
      `--rollback` restores the previous version, next morning's dump exists.

## Context
- Memory: memory/systems.md (Server move)
- May read: specs 031–033, everything they wrote, `Server/tests/`,
  `Assets/Tests/EditMode/IosDevBuildAcceptanceTests.cs`
- May write: `Server/tests/` (if a server-side gap needs a test), a throwaway local
  `.env` outside the repo

## Out of scope
- Load testing (GDD: before soft launch, separate task), the live AWS instance itself
  (Miles's manual checks), Game Center (027).

## Notes
- Needs Docker; runs one Unity process for the EditMode run, so don't pair with
  another Unity agent.
