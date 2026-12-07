# 038 — Server: username + password accounts (register, log in) as the only player identity

**Owner:** backend-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#technical-strategy, #persistence-and-save-rules, #semester-scope (Must 3; Must 7 account deletion builds on this)
**Depends on:** 036

## Goal
Every player has an account: registering creates the player, and logging in to it from
any iPhone or browser, or after a reinstall / cleared browser data, returns the same
player and progress.

## Acceptance criteria
Accounts are username + password on our own server, the same on iOS and web, and login is
mandatory on every platform: no guest play (Miles, 2026-12-06). No other sign-in method
in this task.
- [ ] Migration `004_accounts.sql`: `accounts (player_id PK/FK → players, username text,
      username_normalized text UNIQUE, password_hash text, created_utc)`. Existing
      `players` rows and columns stay as they are (nullable `install_id`), so old rows
      and rollbacks still work.
- [ ] `POST /auth/register` (no token) `{ username, password }`: creates a new player and
      its account in one transaction and returns `{ playerId, token, username }`; the
      first `GET /profile` is the new-player response (client starts fresh). 409 username
      taken (also under two concurrent registers of one name); 400 invalid. Username 3–20
      chars `[A-Za-z0-9_]`, unique case-insensitively; password 8–128 chars.
- [ ] `POST /auth/login` (no token) `{ username, password }` → `{ playerId, token, username }`
      for the account's player. Wrong username or wrong password → the same 401 body (no
      user enumeration). `GET /auth/me` adds `username`.
- [ ] Tokens are the existing 30-day JWT; an expired or invalid token keeps returning
      401 on every endpoint (the client then shows the account screen). No refresh
      endpoint. Logout is client-side only (039 drops the token); no server endpoint.
- [ ] `/auth/anonymous` stays, but only because the existing server tests (`AuthTests`,
      `ProfileTests`, `FightTests`, `SliceGapTests`, `CorsTests`) use it to get a token and
      local dev tools may: behind config `AUTH_ALLOW_ANONYMOUS` (default on in
      `docker-compose.yml` and tests, off in `docker-compose.prod.yml` /
      `.env.production.example`; off → 404). The offline WebGL build doesn't need it
      (`LocalServerClient` never calls the server). Shipped clients no longer call it (039).
- [ ] Passwords hashed with ASP.NET Core `PasswordHasher` (PBKDF2) or an equivalent
      vetted KDF; never logged; rehash-on-verify when the hasher says so.
- [ ] Rate limit (ASP.NET `RateLimiter`): `/auth/login` and `/auth/register` per client IP
      (via `ForwardedHeaders` from Caddy only) — e.g. 10/min — and per username for login
      (e.g. 5 failures / 15 min → 429). Limits configurable.
- [ ] Concurrency: two devices logged in to one player keep using the existing profile
      revision check (stale `PUT /profile` → 409); fights stay keyed by fight id. No
      change needed, but a test covers two logins of one player saving in turn.
- [ ] xUnit tests (in-memory and `--postgres`): register creates a player with a fresh
      profile and returns a working token; login from a second client returns the same
      player and profile; duplicate username (case-insensitive, and concurrent); invalid
      username/password 400; wrong password and unknown user give the identical 401;
      limits return 429; expired token 401; `AUTH_ALLOW_ANONYMOUS` off → 404; old-shape
      `players` rows still load after the migration.
- [ ] `tools/run-server-tests.sh` (+ `--postgres`) pass; `Server/DEPLOY.md` notes the
      migration and new config (incl. `AUTH_ALLOW_ANONYMOUS=false` in production).

## Context
- Memory: memory/systems.md (Server move)
- May read: `Server/src/DoomScroller.Server/` (Auth.cs, Program.cs, Profile.cs, Migrations/),
  `Server/tests/`, `Server/docker-compose*.yml`, `Server/.env*.example`, `Server/Caddyfile`,
  `Server/DEPLOY.md`
- May write: those server files, a new migration, tests

## Out of scope
- Guest play and upgrading an anonymous player to an account (no guests).
- Password reset / email: none during testing (a forgotten password means a lost
  account — the client says so); email reset is a separate task before soft launch.
- Server-side logout / token revocation; account deletion (Must 7, own task); merging
  two players' progress.
- Sign in with Game Center on iPhone (later, iOS-only, an extra sign-in method linking to
  the same player; 026 on hold) and Sign in with Apple.

## Notes
- No Unity; can run beside 037.
- Decided (Miles, 2026-12-06): username + password now; Game Center later as an iOS-only
  extra method (026 on hold, 024/025/027 superseded by 038–041); no password reset during
  testing, email reset before soft launch.
- Players created anonymously before this ships (today's live test saves) have no
  account and can't be reached once production turns anonymous sign-in off.
- Question for Miles: OK that existing anonymous test saves on the live server are abandoned when accounts ship (everyone registers fresh), rather than adding a one-off way to claim them? (answered below)
  - Answered (Miles, 2026-12-06): yes
- Approved for merge (Miles, 2026-12-06).
