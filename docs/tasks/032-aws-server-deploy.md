# 032 — Deploy the server to one AWS EC2 instance

**Owner:** backend-engineer (code and runbook); Miles (AWS console steps)
**Size:** M
**Status:** approved
**GDD:** docs/gdd/GDD.md#semester-scope (Must 3; prerequisite for Must 7), #soft-launch-plan (hosting budget under $50/month with a budget alert)
**Depends on:** 031

## Goal
The game's server runs at a public https address on one EC2 instance, and Miles can
update it from git with one command and see it's healthy.

## Acceptance criteria
- [x] `tools/server-bootstrap.sh` — run once on a fresh Ubuntu 24.04 instance over SSH
      (idempotent, safe to re-run):
      - installs Docker Engine + compose plugin from Docker's apt repo, enables
        `unattended-upgrades`, adds the login user to the `docker` group;
      - creates a 2 GB swap file (persisted in `/etc/fstab`) when RAM < 2 GB;
      - creates `/opt/doomscroller` and, if `Server/.env` doesn't exist there, writes it
        from `.env.production.example` with freshly generated `POSTGRES_PASSWORD` and
        `JWT_SIGNING_KEY` (`openssl rand`), taking `SERVER_DOMAIN` and `ACME_EMAIL` as
        arguments; mode 600; never prints the secrets;
      - installs a cron entry running `tools/server-backup.sh` nightly (e.g. 03:30 UTC),
        output to a log file under `/var/log/`.
- [x] `tools/deploy-server.sh <ssh-host> [--ref <git ref>]`, run from Miles's machine:
      - refuses to run with uncommitted changes under `Server/` or
        `Assets/Scripts/CombatCore/` (unless `--allow-dirty`);
      - ships only what the image needs via `git archive <ref> -- Server
        Assets/Scripts/CombatCore tools/server-*.sh` piped over `ssh` into
        `/opt/doomscroller` (no git credentials, no LFS, no Unity project on the box;
        the box's `Server/.env` is never overwritten);
      - on the box: runs `tools/server-check-env.sh`, builds with
        `VERSION=<short sha>`, tags the previous image as `:previous`, `docker compose -f
        Server/docker-compose.prod.yml up -d`;
      - polls `https://$SERVER_DOMAIN/health` (up to ~2 min) until `version` equals the
        deployed sha and `databaseReachable` is true; exits non-zero and prints the last
        50 server log lines otherwise.
      - `--rollback` restarts the stack on the `:previous` image.
- [x] `Server/DEPLOY.md` runbook (short, current state only): the manual AWS steps
      below as a checklist; first-time setup (bootstrap → deploy); routine deploy;
      rollback; viewing logs; backup location and the restore procedure
      (`tools/server-restore.sh`); rotating `JWT_SIGNING_KEY` (signs every player out —
      they re-sign in by install id automatically); what to do when the health check
      fails; the iOS release build command against the production URL (see 033).
- [x] No key, password, IP-restricted rule or `.pem` path is committed; the runbook
      refers to them by placeholder (`<your-domain>`, `~/.ssh/<key>.pem`).
- [x] Agent check: the scripts pass `bash -n` and `shellcheck`; bootstrap + deploy run
      end to end against a local Ubuntu 24.04 container or VM if one is practical,
      otherwise listed as untested in the report.

### Manual steps (Miles, AWS console — in this order; the runbook repeats them)
- [x] (manual, Miles) Account safety: MFA on the root user; create an IAM user (or IAM
      Identity Center user) with admin rights for daily use; stop using root.
- [x] (manual, Miles) Billing: Billing → Budgets → create a monthly cost budget of $50
      (GDD limit) with email alerts at 20%, 50% and 100% actual, and 100% forecast. Turn
      on Free Tier usage alerts in Billing preferences.
- [x] (manual, Miles) Pick one region (see question) and use it for everything below.
- [x] (manual, Miles) EC2 → Key pairs → create an ed25519 key pair; save the `.pem` to
      `~/.ssh/` with `chmod 400`. Never put it in the repo.
- [x] (manual, Miles) EC2 → Security groups → new group `doomscroller-server`: inbound
      SSH 22 from "My IP" only; HTTP 80 and HTTPS 443 (TCP) and 443 (UDP) from
      0.0.0.0/0 and ::/0. No rule for 5432 or 8080.
- [x] (manual, Miles) Launch the instance: Ubuntu Server 24.04 LTS, architecture
      matching the type — `t3.micro` (x86_64) on the legacy free tier, or `t4g.small`
      (Arm64) on the credits plan; the key pair and security group above; 30 GB gp3
      root volume; tag `Name=doomscroller-server`.
- [x] (manual, Miles) EC2 → Elastic IPs → allocate one and associate it with the
      instance (an IP not attached to a running instance is billed; release it if the
      instance is terminated).
- [x] (manual, Miles) DNS: create an `A` record for the chosen hostname (e.g.
      `api.<your-domain>`) pointing at the Elastic IP; confirm with
      `dig +short api.<your-domain>` before bootstrapping (Caddy can't get a
      certificate until it resolves).
- [x] (manual, Miles) EBS snapshots: EC2 → Lifecycle Manager → policy on the
      instance's root volume (tag it), daily, keep 7.
- [x] (manual, Miles) Run `ssh -i ~/.ssh/<key>.pem ubuntu@<ip> 'bash -s' <
      tools/server-bootstrap.sh <domain> <email>` (exact form per the runbook), then
      `tools/deploy-server.sh ubuntu@<ip>`; open `https://<domain>/health` in a browser
      and see the version and `databaseReachable: true`.
- [x] (manual, Miles) Reboot the instance from the console; `/health` comes back on its
      own (restart policies) and the profile made before the reboot still loads.
- [x] (manual, Miles) The morning after: a dump exists in `/var/backups/doomscroller/`.

## Context
- Memory: memory/systems.md (Server move)
- May read: everything 031 wrote, `Server/docker-compose.yml`, `Server/.env.example`,
  `tools/run-server-dev.sh`, `tools/build-ios.sh` (header only), `.gitignore`
- May write: `tools/server-bootstrap.sh`, `tools/deploy-server.sh`, `Server/DEPLOY.md`;
  031's files only to fix something the deploy needs (say so in the report)

## Out of scope
- Terraform/CloudFormation, CI/CD, multiple instances, load balancer, RDS, CloudWatch
  agent, off-box backups (031 question), any client code.

## Notes
- Building on the box keeps the setup to one machine; with 1 GB RAM the first build is
  slow (several minutes) and relies on the swap file. If it proves too slow, building
  locally (`docker buildx --platform` from 031) and shipping with
  `docker save | ssh docker load` is the fallback — report it rather than switch.
- Public IPv4 addresses (including an attached Elastic IP) cost about $3.60/month
  outside any free-tier allowance; it fits the $50 budget.
- Question for Miles: do you already have an AWS account, and when was it created? Accounts from before 15 July 2025 are on the legacy 12-month free tier (t3.micro, 750 h/month); newer ones are on the credits-based free plan (t4g.small is the better pick there). This decides the instance type and CPU architecture. (answered below)
  - Answered (Miles, 2026-12-02): I created one today
- Question for Miles: do you have a domain, or want one? Options: buy one at a cheap registrar (Porkbun/Cloudflare, about $10/year) and add one A record; buy via Route 53 (about $14/year + $0.50/month hosted zone, all in AWS); or a free dynamic-DNS subdomain such as DuckDNS (free, works with Caddy, less professional and depends on a third party). (answered below)
  - Answered (Miles, 2026-12-02): I will get a domain
  - Update (Miles, 2026-12-02): bought `fealtygames.net` (studio domain). Server is `api.fealtygames.net`; production build URL is `https://api.fealtygames.net`.
- Question for Miles: which AWS region? Closest to you and your testers keeps fights snappy (e.g. us-east-1, us-west-2, eu-west-2); the soft-launch countries may suggest another later. (answered below)
  - Answered (Miles, 2026-12-02): just closest to me us west
- Agent check result: shellcheck clean on new scripts (docker image); bootstrap run twice against an Ubuntu 24.04 amd64 container over ssh (idempotent, .env mode 600, cron installed). Deploy tested over ssh against the same container with docker/curl shimmed (dirty refusal, ship, build/tag/up, health poll, rollback). Not tested: real Docker daemon on the box, Caddy certificate, arm64 box, swap path (RAM >= 2 GB in test).
- Changed 031's `Server/docker-compose.prod.yml`: server service now has `image: doomscroller-server:current` so deploy can keep `:previous`. Commit it before the first deploy.
- Ubuntu 24.04 chosen over Amazon Linux 2023: the spec, Docker's apt repo steps and most tutorials target it.
- Question for Miles: do you want a second $50 budget alongside the $10 one (runbook mentions it as optional)? (answered below)
  - Answered (Miles, 2026-12-03): no
- Approved for merge (Miles, 2026-12-03).
