# 072 — Server: Ambush grace counters can't be reset by a save upload

**Owner:** backend-engineer
**Size:** S
**Status:** done
**GDD:** docs/gdd/GDD.md#feed-generation (Ambush), #persistence-and-save-rules
**Depends on:** none (field names agreed with 071)

## Goal
The account-lifetime and session Ambush grace counters are held by the server profile and
can only move forward, so editing or re-uploading a save can't restart a grace period.

## Acceptance criteria
- [ ] `PUT /profile` guard for 071's fields: `lifetimeCardsShown` never decreases (server
      keeps the larger value); `sessionGraceStartedUtc` can't move earlier than stored or
      later than server now; `sessionCardsShown` can't decrease unless the upload starts a
      new session at least `sessionGraceResetMinutes` (60, server option) after the
      stored start. Out-of-rule values are replaced by stored ones, not rejected.
- [ ] New profiles start at 0 / no session; profiles without the fields accept the first
      upload's values, except `lifetimeCardsShown` below 30 for an existing account with
      fight records (treated as 30).
- [ ] Server tests for each guard rule and the old-profile cases. `tools/run-server-tests.sh`
      passes.
- [ ] No deploy in this task.

## Context
- Memory: memory/systems.md (Server move; Save and persistence)
- May read: `Server/src/DoomScroller.Server/Profile.cs`, `Program.cs`, `Server/tests/`,
  `docs/tasks/071-ambush-grace-periods.md`, `Assets/Scripts/Progression/SaveData.cs` (field names)
- May write: `Server/src/DoomScroller.Server/`, `Server/tests/`

## Out of scope
- Client logic (071), server-side Ambush resolution or draws.

## Notes
- Parallel: no Unity; runs alongside 071 or any Unity agent. Merge with or after 071.
- Built: guard in `ProfileService.GuardAmbushGrace` (PutAsync update path); option `SESSION_GRACE_RESET_MINUTES` (60). `sessionGraceStartedUtc` accepted as UTC ticks (long) or ISO string; 071 should use ticks like `healthLastRegenUtcTicks`.
- Old-profile rule uses "stored row lacks the field" as "existing account" (no fight-store lookup), so lifetime counts as 30 for any pre-071 row.
- Question for Miles: A brand-new profile's first upload is forced to 0/no session (per spec), so a player migrating a local save gets a fresh 30-card grace; keep, or accept the uploaded counters on create?
- Approved for merge (Miles, 2026-12-11).
