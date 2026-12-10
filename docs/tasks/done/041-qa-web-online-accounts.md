# 041 — QA: web build online and username + password accounts across iOS and web

**Owner:** qa-tester
**Size:** M
**Status:** done
**GDD:** docs/gdd/GDD.md#persistence-and-save-rules, #semester-scope (Must 3)
**Depends on:** 035, 036, 037, 038, 039, 040

## Goal
Confirm login is required on iPhone and web, one account plays the same save on both,
and the offline demo and iOS build still work.

## Acceptance criteria
- [x] Full runs pass: `tools/run-editmode-tests.sh`, `tools/run-server-tests.sh` (+ `--postgres`).
- [x] Against `tools/run-server-dev.sh` with curl: CORS preflight/headers per 036 (allowed
      itch origin vs. a foreign origin); register creates a player with a fresh profile;
      login from a second client returns the same player and profile; duplicate username
      (other case) 409; wrong password 401 with the same body as unknown user; the login
      limit returns 429; a request with no / an expired token gets 401; two logins saving
      with the same base revision → second gets 409; with `AUTH_ALLOW_ANONYMOUS=false`
      `/auth/anonymous` is 404.
- [x] EditMode coverage exists (039/040 tests) for: no token → account screen and no
      request sent; 401 → token cleared, account screen, no `/auth/anonymous` call;
      offline build never shows the account screen.
- [x] `tools/build-webgl.sh --release --server-url https://api.fealtygames.net` and
      `--offline` both build; `--release` without https exits 64; project defines are
      unchanged after an `--offline` build.
- [x] A failure report per failing criterion (file, criterion, observed vs. expected).
- [x] A manual checklist for Miles (in the report, not a file), after deploying the
      server: first launch on iPhone (TestFlight) and on itch.io blocks on the account
      screen; create an account on iPhone, log in on the itch.io page — same gear, gold
      and max HP; reloading the page / reopening the app skips the screen; a fight on web
      then shows on the phone after reopening; a stale save on one device reloads rather
      than overwrites; clearing browser data brings the screen back and logging in
      restores the account; log out shows the screen and logging back in keeps progress;
      the offline zip still runs without a server or account screen.

## Context
- Memory: memory/systems.md (Save and persistence, Server move, Build and test)
- May read: specs 035–040, everything they wrote, `Server/tests/`, `Assets/Tests/EditMode/`
- May write: `Server/tests/`, `Assets/Tests/EditMode/` (only to cover a gap), a throwaway
  local `.env` outside the repo

## Out of scope
- Load testing, guest play, account deletion, password reset (none during testing), Sign in with
  Game Center (later, iOS-only) / Sign in with Apple.

## Notes
- Needs Docker plus one Unity process; don't pair with another Unity agent.
- Follow-up fixes: a fight commit interrupted by a 401 is dropped (back to the feed, nothing resent or applied) when a different player logs in (`FightAccountGuard`, used in `CombatResolutionView.ServerPlayFight`); register/login/logout/startup logic moved from `ProfileController` into `AccountSession` with EditMode tests (`AccountSessionTests`).
- Question for Miles: close the Unity Editor (it holds the project lock) so the WebGL release and offline builds can run through tools/build-webgl.sh; criteria 4 is unverified until then. (answered below)
  - Answered (Miles, 2026-12-10): done
- [x] (manual, Miles) After the builds: first launch on iPhone (TestFlight) and itch.io blocks on the account screen.
- [x] (manual, Miles) Create an account on iPhone, log in on the itch.io page: same gear, gold and max HP.
- [x] (manual, Miles) Reloading the page or reopening the app skips the screen.
- [x] (manual, Miles) A fight on web shows on the phone after reopening.
- [x] (manual, Miles) A stale save on one device reloads rather than overwriting.
- [x] (manual, Miles) Clearing browser data brings the screen back; logging in restores the account.
- [x] (manual, Miles) Log out shows the screen; logging back in keeps progress.
- [x] (manual, Miles) The offline zip runs with no server and no account screen.
- Approved for merge (Miles, 2026-12-10).
