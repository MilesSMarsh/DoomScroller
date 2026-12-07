# 036 — Server accepts browser requests (CORS)

**Owner:** backend-engineer
**Size:** S
**Status:** approved
**GDD:** docs/gdd/GDD.md#technical-strategy, #semester-scope (Must 3: backend and persistence)
**Depends on:** none

## Goal
A browser build hosted on itch.io (or localhost) can call https://api.fealtygames.net;
other sites can't.

## Acceptance criteria
- [x] ASP.NET Core CORS policy (in the app, not Caddy, so it is unit-tested) applied to
      every endpoint, origins from config `CORS_ALLOWED_ORIGINS` (comma-separated; a
      `https://*.example` entry allows subdomains via `SetIsOriginAllowedToAllowWildcardSubdomains`
      or an explicit predicate).
- [x] Defaults in `.env.production.example` and the prod compose file:
      `https://html-classic.itch.zone,https://*.itch.zone,https://*.itch.io`.
      Dev compose / `run-server-dev.sh` adds `http://localhost:8000` and
      `http://localhost:8080`. Empty/unset → no cross-origin access (iOS unaffected:
      native requests send no Origin).
- [x] Allowed: methods GET, POST, PUT, OPTIONS; request headers `Authorization`,
      `Content-Type`; no credentials mode (the token travels in `Authorization`, no
      cookies); preflight max-age ≥ 10 min.
- [x] Preflight `OPTIONS` reaches the app through Caddy and is answered before the
      token check (a preflight with no token is not 401).
- [x] xUnit tests: allowed itch origin gets `Access-Control-Allow-Origin` echoed on
      `/health`, `/auth/anonymous` and a token endpoint; a preflight for `PUT /profile`
      from an allowed origin succeeds with no token; `https://evil.example` and
      `https://itch.zone.evil.example` get no CORS headers; behaviour with config unset.
- [x] `tools/run-server-tests.sh` (and `--postgres`) pass; `Server/DEPLOY.md` notes the
      new variable.
- [x] (manual, Miles) After deploy, `curl -i -X OPTIONS https://api.fealtygames.net/profile
      -H 'Origin: https://html-classic.itch.zone' -H 'Access-Control-Request-Method: PUT'
      -H 'Access-Control-Request-Headers: authorization,content-type'` shows the allow headers.

## Context
- Memory: memory/systems.md (Server move)
- May read: `Server/src/DoomScroller.Server/` (Program.cs, Auth.cs), `Server/tests/`,
  `Server/Caddyfile`, `Server/docker-compose*.yml`, `Server/.env.production.example`,
  `Server/DEPLOY.md`, `tools/run-server-dev.sh`, `tools/server-check-env.sh`
- May write: those server files and tests

## Out of scope
- Client changes (037), accounts (038), deploying (Miles runs `tools/deploy-server.sh`).

## Notes
- No Unity; can run beside 035.
- `server-check-env.sh` should not reject an unset `CORS_ALLOWED_ORIGINS` (iOS-only deploys stay valid).
- Built and verified locally (tests 67/67 incl. Postgres; prod compose via Caddy checked). Needs `tools/deploy-server.sh`; prod `.env` unset gets the itch default, so no box edit is required.
- Approved for merge (Miles, 2026-12-06).
