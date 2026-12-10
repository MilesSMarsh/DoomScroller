# 027 — QA: platform sign-in and account linking

**Owner:** qa-tester
**Size:** S
**Status:** on-hold
**GDD:** docs/gdd/GDD.md#persistence-and-save-rules, #technical-strategy
**Depends on:** 024, 025

## Goal
Confirm a player's profile survives losing the device's local data once they have signed
in with a platform account, and that install-id players are linked, never reset.

## Acceptance criteria
- [ ] Server suite passes (`tools/run-server-tests.sh`), including 024's linking tests.
- [ ] EditMode suite passes (`tools/run-editmode-tests.sh`), including 025's tests.
- [ ] Missing cases from this list are added as EditMode tests in
      `Assets/Tests/EditMode/PlatformSignInTests.cs` (fakes only, no network): token
      expiry during a linked session re-signs in through the platform, not anonymous;
      a failed platform sign-in on a linked device never calls `StartFresh`.
- [ ] Failures reported per test with file and line, sent back to the owning agent.

## Context
- Memory: memory/systems.md (Server move)
- May read: `Assets/Scripts/Network/`, `Assets/Tests/EditMode/ServerClientTests.cs`,
  `PlatformSignInTests.cs`, `ProfileSyncTests.cs`, `Server/tests/DoomScroller.Server.Tests/PlatformAuthTests.cs`
- May write: `Assets/Tests/EditMode/PlatformSignInTests.cs`

## Out of scope
- Device checks with real Game Center (026, manual for Miles).

## Notes
- Run the two suites one after the other; only one Unity process per project.
- On hold (Miles, 2026-12-02): server deploy (031–034) goes first; account sign-in waits until after the testing phase.
- Superseded (Miles, 2026-12-06): accounts are now username + password on our server (038–041, iOS and web). Game Center returns later as an extra iOS-only sign-in method linking to the same player; rewrite this spec against 038's `accounts` model before building.
