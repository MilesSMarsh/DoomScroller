# 033 — iOS release builds point at the production server

**Owner:** release-engineer
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 7: soft launch / TestFlight)
**Depends on:** 021 (031/032 for the manual check)

## Goal
A TestFlight build talks to the hosted server over https, and a release build can't be
made by mistake with a URL that iOS would block.

## Acceptance criteria
- [x] `tools/build-ios.sh --release` fails fast (exit 64, clear message) when
      `--server-url` is missing or doesn't start with `https://`; `BuildScript`
      enforces the same for `BuildIosRelease` so an Editor-menu release build can't
      bypass it. Dev builds keep their current behaviour (http allowed, localhost
      default).
- [x] The `tools/build-ios.sh` header shows the production usage, e.g.
      `tools/build-ios.sh --release --server-url https://<your-domain>`, and points to
      `Server/DEPLOY.md`.
- [x] EditMode tests (extend `Assets/Tests/EditMode/IosDevBuildAcceptanceTests.cs`):
      release + http URL rejected, release + no URL rejected, release + https URL
      accepted, dev + http accepted. URL validation sits in a small testable method,
      not only in the shell script.
- [x] Offline WebGL build and its settings untouched.
- [x] (manual, Miles) After 032 is live: `tools/build-ios.sh --release --server-url
      https://<your-domain>` then `tools/build-ios-xcode.sh testflight`; install from
      TestFlight on the iPhone, play a fight, force-quit, reopen — progress is kept and
      the server's `/health` is the one answering (check the Caddy access log or the
      player count in Postgres).

## Context
- Memory: memory/systems.md (Server move; Build pipeline entry if present)
- May read: `tools/build-ios.sh`, `tools/build-ios-xcode.sh` (header),
  `Assets/Scripts/Editor/BuildScript.cs`, `Assets/Scripts/Network/ServerSettings.cs`,
  `Assets/Tests/EditMode/IosDevBuildAcceptanceTests.cs`
- May write: `tools/build-ios.sh`, `Assets/Scripts/Editor/BuildScript.cs`,
  `Assets/Tests/EditMode/IosDevBuildAcceptanceTests.cs`

## Out of scope
- Server code and hosting (031, 032); a committed production `ServerSettings` asset
  (the URL stays a build argument); runtime server switching.

## Notes
- The ATS rule already in `BuildScript` (plain http only in development builds) is why
  release needs https; this task only makes the failure early and obvious.
- Verified 2026-12-05 by Miles: TestFlight build installed on iPhone, fails offline
  (Airplane Mode), progress kept across force-quit.
- Added during the TestFlight run: bundle id `com.fealtygames.doomscroller`; build number
  stamped from UTC time per export; placeholder app icon `Assets/Art/Icons/AppIcon.png`
  rewritten to Xcode's single-size format post-export (App Store Connect 91111);
  `ITSAppUsesNonExemptEncryption = NO` in Info.plist.
