# 024 — Server links a Game Center account to a player

**Owner:** backend-engineer
**Size:** M
**Status:** on-hold
**GDD:** docs/gdd/GDD.md#technical-strategy (Game Center sign-in), #persistence-and-save-rules, #semester-scope (Must 3: backend and persistence)
**Depends on:** 011, 012

## Goal
The server can verify a Game Center identity and tie it to one player, so the same
Game Center account always gets the same profile back after an
uninstall, cleared app data or a new device.

## Acceptance criteria
- [ ] `POST /auth/platform` (no token required, like `/auth/anonymous`) takes
      `{ kind: "gamecenter", credential fields, installId }` plus an
      optional bearer token of the player the device is signed in as now. It verifies
      the credential with the platform, then returns `{ playerId, token, linked, switched }`.
- [ ] Linking rules (the stored `players.platform_kind` / `platform_id`, already reserved
      by `002_players.sql`; a new migration if the shape must change):
      - platform id unknown + current player unlinked → link it to the current player
        (`linked = true`); the existing install-id profile is kept, never reset.
      - platform id unknown + no current player (or current player already linked to
        another platform id) → create a new player linked to it.
      - platform id already linked to player B → return B (`switched = true` when the
        caller's current player differs); the caller's old player is left untouched.
      - concurrent first calls for one platform id converge on one player (unique index).
- [ ] Game Center: verifies the identity-verification signature (`publicKeyURL` must be
      https on an `apple.com` host, certificate fetched and cached, RSA-SHA256 over
      teamPlayerID + bundle id + big-endian timestamp + salt, timestamp within a
      configured window, bundle id from config). Stores the teamPlayerID.
- [ ] Verifiers sit behind an `IPlatformVerifier` interface so tests use fakes; no test
      calls Apple.
- [ ] Dev verifier: when env var `PLATFORM_AUTH_DEV=true` (off by default, never set in
      hosted config), `kind: "dev"` with any non-empty `platformId` is accepted, so the
      flow runs in the Editor against `tools/run-server-dev.sh`.
- [ ] Bad, expired or unverifiable credentials → 401, nothing linked or created. A
      platform kind whose secrets aren't configured → 503.
- [ ] Server tests (`tools/run-server-tests.sh`): each linking rule above; a reinstall
      (new install id, same platform id) gets the original player and profile; a bad
      signature, wrong bundle id and stale timestamp each get 401; dev kind rejected
      when the flag is off.

## Context
- Memory: memory/systems.md (Server move)
- May read: `Server/src/DoomScroller.Server/Auth.cs`, `Program.cs`, `Migrations/`,
  `Server/tests/DoomScroller.Server.Tests/AuthTests.cs`, `docker-compose`/dev config
  used by `tools/run-server-dev.sh`
- May write: `Server/src/DoomScroller.Server/` (new `PlatformAuth.cs` or similar,
  `Auth.cs`, `Program.cs`, a new migration if needed), `Server/tests/DoomScroller.Server.Tests/PlatformAuthTests.cs`,
  dev compose env (add `PLATFORM_AUTH_DEV=true` for local dev only)

## Out of scope
- Any client code (025, 026), account deletion and the per-device boss limit (Must 7 /
  live bosses), merging two players' profiles, unlinking.

## Notes
- Placement: Must, part of item 3 (backend and persistence: "progress that is never
  lost"); account deletion in item 7 builds on it. `memory/systems.md` had it as "before
  soft launch"; this moves it into the persistence workstream now.
- Check current Apple (GameKit `fetchItems(forIdentityVerificationSignature:)`) docs
  before coding; field names above are from memory.
- `install_id` stays unique per player row. After a switch to player B the device's
  install id still maps to its old player; 025 stops falling back to anonymous sign-in
  once a device is linked, so that row is never reused by mistake.
- Question for Miles: when a device has played anonymously (player A has progress) and then signs into a platform account already linked to player B, the plan is "B wins, A is kept but orphaned, no merge". OK, or should the player be asked which profile to keep? (answered below)
  - Answered (Miles, 2026-11-17): Player is asked
- Question for Miles: do you have (or plan) an Apple Developer account with Game Center enabled for `com.fealtygames.doomscroller` (was `com.doomscroller.app`)? Real verification can't be tested without it; until then only the dev verifier is testable. (answered below)
  - Answered (Miles, 2026-11-16, on 026): a Mac with Xcode, an iPhone and an Apple Developer account are accessible and testable; release is Apple only.
- On hold (Miles, 2026-12-02): server deploy (031–034) goes first; account sign-in waits until after the testing phase.
- Superseded (Miles, 2026-12-06): accounts are now username + password on our server (038–041, iOS and web). Game Center returns later as an extra iOS-only sign-in method linking to the same player; rewrite this spec against 038's `accounts` model before building.
