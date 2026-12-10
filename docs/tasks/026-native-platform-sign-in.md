# 026 — Game Center plugin on device

**Owner:** release-engineer
**Size:** M
**Status:** on-hold
**GDD:** docs/gdd/GDD.md#technical-strategy (Game Center sign-in), #semester-scope (Must 3; prerequisite for Must 7 soft launch)
**Depends on:** 025

## Goal
On an iPhone the game signs in with Game Center and hands the server a credential it
can verify.

## Acceptance criteria
- [ ] Plugin added: Apple's GameKit Unity plugin, with licence checked and
      `.gitattributes` covering any new binary types (`.a`, `.framework` contents,
      `.tgz`) before import. Version recorded in the report.
- [ ] `GameCenterSignIn : IPlatformSignIn` (iOS only, `#if UNITY_IOS`): authenticates
      the local player and fetches the identity-verification signature, returning the
      fields `/auth/platform` expects (024).
- [ ] `ServerSession` picks `GameCenterSignIn` on iOS and the 025 Editor choice
      otherwise; Editor and EditMode tests still compile and pass without the plugin's
      native code running.
- [ ] Project config: Game Center capability/entitlement for the iOS export (no
      certificate or provisioning profile committed).
- [ ] Existing EditMode suite passes (`tools/run-editmode-tests.sh`).
- [ ] (manual, Miles) iPhone signed into Game Center: install, play, delete the app,
      reinstall, play; gold and gear are back. Needs a hosted or LAN-reachable server
      with real Game Center verification configured.

## Context
- Memory: memory/systems.md (Server move; Build and test)
- May read: `Assets/Scripts/Network/` (`IPlatformSignIn.cs`, `ServerSession.cs`,
  `ServerSettings.cs`), `Packages/manifest.json`, `.gitattributes`,
  `ProjectSettings/ProjectSettings.asset`, the `/auth/platform` request shape from 024
- May write: `Packages/manifest.json`, imported plugin folders under `Assets/`,
  `Assets/Scripts/Network/GameCenterSignIn.cs` (+ `.meta`), `ServerSession.cs`
  (implementation choice only), `.gitattributes`, `ProjectSettings/ProjectSettings.asset`
  (iOS identity settings only)

## Out of scope
- Server verification (024), sign-in order and fallback logic (025), achievements and
  leaderboards, store listing, release signing.

## Notes
- Device testing needs the Apple Developer account, the iOS dev build (021) and a server
  the phone can reach (021's server-URL question). Build and compile can be done now;
  the manual check waits.
- Apple's GameKit plugin is distributed as source to build into a `.tgz`, not a
  registry package; check the current install route.
- Question for Miles: is iOS testable now (a Mac with Xcode, an iPhone, an Apple Developer account)? If not, this spec should wait. (answered below)
  - Answered (Miles, 2026-11-16): yes it is accessible and testable
- On hold (Miles, 2026-12-02): server deploy (031–034) goes first; account sign-in waits until after the testing phase.
- Superseded (Miles, 2026-12-06): accounts are now username + password on our server (038–041, iOS and web). Game Center returns later as an extra iOS-only sign-in method linking to the same player; rewrite this spec against 038's `accounts` model before building.
