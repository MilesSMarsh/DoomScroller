# 039 — Client: mandatory username + password login (register, log in, log out)

**Owner:** gameplay-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#persistence-and-save-rules, #semester-scope (Must 3)
**Depends on:** 037, 038

## Goal
The game only plays once the player is logged in: a saved token goes straight to the
feed; no token, or one the server rejects, asks for register / log in; logging out
returns to that state without losing unsaved progress.

## Acceptance criteria
- [x] `IServerClient` gains `RegisterAsync(username, password)`,
      `LoginAsync(username, password)`, `Logout()` and `Username` (null when logged out),
      register/login returning a result with a typed error (taken, invalid, wrong
      credentials, rate limited, offline). `ServerClient` implements them against 038.
      `LocalServerClient` (offline build) is always logged in as player `"local"`, so the
      offline demo never asks for an account.
- [x] No anonymous sign-in: `ServerClient` no longer calls `/auth/anonymous` at startup
      or on a 401. Startup with a stored token loads the profile directly; with no token
      it raises a "login required" state instead of loading. A 401 on any call clears the
      token and raises "login required" (not `ConnectionLost`, no silent retry); network
      failures still raise `ConnectionLost` as today.
- [x] Credentials: the password is never stored; token, player id and `Username` are kept
      in the credential store (PlayerPrefs). The install id stays in PlayerPrefs untouched
      (no longer the identity).
- [x] Register and login store the token, then run `ProfileController.RunStartupAsync`
      (register → the server's new-player response → `StartFresh`; login → that player's
      profile); the feed and UI show the loaded profile.
- [x] Logout first flushes a pending save (if the flush fails, logout is refused with the
      offline error, so no local change is lost), then clears token, player id and
      username, clears the in-memory profile, and raises "login required".
- [x] A `ProfileController` / `ServerSession` event + state (`LoggedIn` / `LoginRequired`)
      the account screen (040) listens to; it fires once at startup either way.
- [x] EditMode tests with a fake transport: request shapes; each error mapping; startup
      with no token → login required and no request sent; stored token → profile load;
      401 → token cleared and login required (no `/auth/anonymous` call); register →
      fresh start; login → that profile; logout flushes first; a failed flush blocks
      logout; `LocalServerClient` reports logged in. Existing tests that assumed anonymous
      sign-in are updated, not deleted.
- [x] Full `tools/run-editmode-tests.sh` passes.

## Context
- Memory: memory/systems.md (Save and persistence, Server move)
- May read: `Assets/Scripts/Network/`, `Assets/Scripts/Inventory/ProfileSync.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Tests/EditMode/` (network,
  profile sync tests), specs 038, 037
- May write: `Assets/Scripts/Network/`, `Assets/Scripts/Inventory/ProfileSync.cs`,
  `Assets/Scripts/Inventory/ProfileController.cs`, `Assets/Tests/EditMode/`

## Out of scope
- The screen (040); guest play; password reset (none during testing; email reset before
  soft launch); token refresh; account deletion; Sign in with Game Center (later,
  iOS-only) / Sign in with Apple.

## Notes
- Unity tests: don't pair with another Unity agent; can run beside 038's follow-ups or an analyst.
- Decided (Miles, 2026-12-06): username + password accounts, same flow on iOS and web,
  and login is mandatory on every platform — no guest play.
- Tokens last 30 days (server); after that the player logs in again.
- ProfileController gained `AccountState` (`Unknown`/`LoggedIn`/`LoginRequired`), `AccountStateChanged`, `Username`, `RegisterAsync`, `LoginAsync`, `LogoutAsync` (false = flush failed, still logged in) for 040. ProfileController itself (MonoBehaviour) has no EditMode test; its logic is covered through ProfileSync/ServerClient in `AccountFlowTests`.
- A 401 during a fight commit/pending check still surfaces as the connection-lost screen (EncounterFlowController is out of scope); the client's `LoginRequired` event does fire, so 040 can route it.
- [ ] (manual, Miles) In the Editor with the dev server: first run has no token (login required, no feed); register -> fresh profile; log out and back in -> same profile; delete the token server-side or wait for expiry -> login required, not connection lost.
- Approved for merge (Miles, 2026-12-06).
