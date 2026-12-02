# 031 — Production server stack: compose, HTTPS and nightly backups

**Owner:** backend-engineer
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 3: backend and persistence; prerequisite for Must 7), #scaling-and-cost-control (pay-as-you-go hosting, budget alert)
**Depends on:** 010, 012, 016

## Goal
The existing server + Postgres stack can run on one small Linux box behind automatic
HTTPS, with secrets kept off git and a nightly database backup, so iOS release builds
(which refuse plain http) can play against it.

## Acceptance criteria
- [ ] `Server/docker-compose.prod.yml` — a standalone file (not an override, so no dev
      `ports` are inherited) with three services:
      - `postgres` (postgres:17): no published ports, named volume, healthcheck,
        `restart: unless-stopped`.
      - `server`: built from `Server/Dockerfile`, no published ports (reached only by
        Caddy on the compose network), `RUN_MIGRATIONS=true`, `JWT_SIGNING_KEY` and DB
        credentials from `Server/.env`, `ASPNETCORE_ENVIRONMENT=Production`,
        `restart: unless-stopped`. No dev-only variables (e.g. 024's
        `PLATFORM_AUTH_DEV`) appear in it.
      - `caddy` (official `caddy:2` image): publishes 80 and 443 (tcp, plus 443/udp),
        reverse-proxies to `server:8080`, named volumes for `/data` and `/config` so
        certificates survive restarts, `restart: unless-stopped`.
      - Every service uses the `json-file` log driver with size rotation (e.g. 10 MB × 3)
        so logs can't fill a small disk.
- [ ] `Server/Caddyfile` serves the site at `{$SERVER_DOMAIN}` (from `.env`) with
      Caddy's automatic Let's Encrypt certificate and http→https redirect;
      `{$ACME_EMAIL}` used for the ACME account. Nothing else is exposed.
- [ ] `Server/.env.production.example` (committed, placeholder values only):
      `SERVER_DOMAIN`, `ACME_EMAIL`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`,
      `JWT_SIGNING_KEY`, `BACKUP_KEEP_DAYS`. Comments say how to generate the secrets
      (`openssl rand -base64 48`). The real file is `Server/.env` on the box, already
      git-ignored.
- [ ] The prod compose refuses to start when `JWT_SIGNING_KEY` or `POSTGRES_PASSWORD`
      is missing (`:?` like the dev file). A small `tools/server-check-env.sh` (run by
      032's deploy before `up`) also fails when either secret contains `change-me` or the
      JWT key is shorter than 32 characters.
- [ ] `Server/Dockerfile` builds natively on both `linux/amd64` (t3.micro) and
      `linux/arm64` (t4g.small): the SDK stage uses `--platform=$BUILDPLATFORM` and
      `dotnet publish -a $TARGETARCH`, so a cross-build doesn't run the SDK under
      emulation. A `VERSION` build arg (default `dev`) sets the informational version, so
      `GET /health` reports the deployed git short sha.
- [ ] `tools/server-backup.sh` (runs on the box, from cron): `pg_dump -Fc` through
      `docker compose -f docker-compose.prod.yml exec -T postgres` into
      `/var/backups/doomscroller/doomscroller-<UTC timestamp>.dump` (directory mode 700),
      deletes dumps older than `BACKUP_KEEP_DAYS` (default 7), exits non-zero and logs
      on failure, never deletes the newest dump.
- [ ] Restore is a documented, tested procedure (in 032's runbook; the commands live
      in `tools/server-restore.sh <dump>`): stops `server`, restores with
      `pg_restore --clean --if-exists` into the running Postgres, starts `server`,
      checks `/health`.
- [ ] Dev setup unchanged: `tools/run-server-dev.sh`, `Server/docker-compose.yml` and
      `tools/run-server-tests.sh` behave as before; server tests pass.
- [ ] Local check (agent): `docker compose -f Server/docker-compose.prod.yml config`
      succeeds with a filled-in test `.env`; the stack starts locally with
      `SERVER_DOMAIN=localhost` (Caddy's internal CA) and `curl -k https://localhost/health`
      returns `databaseReachable: true`; Postgres and the server port are not reachable
      from the host.
- [ ] `docker buildx build --platform linux/arm64 -f Server/Dockerfile .` succeeds
      on the dev machine (proves the arm64 path without an ARM box).

## Context
- Memory: memory/systems.md (Server move)
- May read: `Server/` (compose, Dockerfile, `.env.example`, `Dockerfile.dockerignore`,
  `src/DoomScroller.Server/Program.cs`, `DoomScroller.Server.csproj`),
  `tools/run-server-dev.sh`, `tools/run-server-tests.sh`, `.gitignore`
- May write: `Server/docker-compose.prod.yml`, `Server/Caddyfile`,
  `Server/.env.production.example`, `Server/Dockerfile`, `Server/Dockerfile.dockerignore`
  (only if the Caddyfile must enter a build context — prefer a bind mount instead),
  `tools/server-backup.sh`, `tools/server-restore.sh`, `tools/server-check-env.sh`,
  `.gitignore` (only to ignore local test env files)

## Out of scope
- AWS console work, instance bootstrap and the deploy script (032); client build
  changes (033); managed database (RDS), load balancer, autoscaling, CI/CD, rate
  limiting, off-box backup copies (see questions).

## Notes
- Placement: Must 3 (backend and persistence); first hosted environment, needed before
  TestFlight/soft launch (Must 7). Replaces the "leaning Azure Container Apps" line in
  `memory/systems.md` once merged (producer updates memory after merge).
- Postgres runs in a container on the same box, not a managed database: a deliberate
  cost choice for the semester; the GDD's "managed database" line is a later step.
- 1 GB instances: `dotnet publish` on the box needs the swap file 032 creates; keep the
  Postgres container's defaults small (no tuning beyond `shared_buffers` if needed).
- Anonymous sign-in (`/auth/anonymous`) stays on in production: it is the game's only
  identity until 025 ships, not a dev bypass. No CORS is needed (iOS only; the WebGL
  build is offline and unchanged).
- `RUN_MIGRATIONS=true` at startup is acceptable at this scale (one server copy).
- Question for Miles: is a copy of each nightly dump off the box wanted (S3 bucket, a few cents/month, needs an IAM role), or are on-box dumps plus daily EBS snapshots (032) enough for now? (answered below)
  - Answered (Miles, 2026-12-02): I dnt know yet I want to keep it as free as possible
- Question for Miles: the arm64 build check needs the docker buildx plugin, which this machine lacks (`docker buildx` unknown; `$BUILDPLATFORM` Dockerfile needs it). I was blocked from installing it. Install it (`sudo pacman -S docker-buildx`, plus `qemu-user-static-binfmt` for the arm64 run) or approve a user-level download, then run `docker buildx build --platform linux/arm64 -f Server/Dockerfile .`. The box (Docker 23+) has buildx by default. (answered below)
  - Answered (Miles, 2026-12-02): done
- [x] (manual, Miles) arm64 buildx build as above; full Dockerfile with `--platform=$BUILDPLATFORM` untested on this machine (stack verified locally with a temp Dockerfile minus the platform flags).
- Backup note (agent): off-box copy dropped per Miles's answer; on-box dumps only. Scripts honour `COMPOSE_ENV_FILE`, `BACKUP_DIR`, `HEALTH_URL`.
- Approved for merge (Miles, 2026-12-02).
