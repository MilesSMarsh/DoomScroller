# Deploying the Doom Scroller server to AWS

One small Linux box (EC2) runs everything: Postgres, the game server and Caddy (HTTPS).
Region: **us-east-2 (Ohio)**. Instance: **t3.small** (x86, 2 GB RAM). OS: **Ubuntu Server LTS (x86)** — 24.04 or 26.04 both work (live box: 26.04),
chosen because the scripts and Docker's install steps are written for it and it is the most documented
option for beginners. Replace `fealtygames.net` / `api.fealtygames.net`, `<key>` and `<ip>` below with your values.
Nothing secret goes in git: the key file lives in `~/.ssh/`, passwords live only in `/opt/doomscroller/Server/.env` on the box.

Rough cost: t3.small about $15/month (covered by credits at first), 30 GB disk about $2.40, public IPv4 about $3.60,
EBS snapshots a few cents to well under $1. Total is far below the $50 budget.

## Part 1 - AWS account safety (once)

1. Go to https://console.aws.amazon.com and sign in as the **root user** (the email you signed up with).
2. Top right, click your account name -> **Security credentials** -> **Multi-factor authentication (MFA)** -> **Assign MFA device**. Pick **Authenticator app**, scan the QR code with an authenticator app (Google Authenticator, Authy, 1Password), enter two consecutive codes, **Add MFA**.
3. Search bar (top) -> type `IAM` -> open **IAM** -> **Users** -> **Create user**. Name `miles-admin`. Tick **Provide user access to the AWS Management Console** -> **I want to create an IAM user**, set a password, **Next**.
4. **Attach policies directly** -> tick **AdministratorAccess** -> **Next** -> **Create user**. Save the sign-in URL shown.
5. Sign out of root. Sign in at the sign-in URL as `miles-admin`. Add MFA to this user too (IAM -> Users -> miles-admin -> **Security credentials** -> **Assign MFA device**). From now on use only this user; keep root for billing emergencies.
6. Top right, region dropdown -> choose **US East (Ohio) us-east-2**. Check it says Ohio every time you open EC2.

## Part 2 - Billing alert (once)

1. Search `Billing and Cost Management` -> **Budgets** (left menu) -> **Create budget**.
2. Choose **Use a template (simplified)** -> **Monthly cost budget**. Name `doomscroller-monthly`, amount **10** USD (a $10 tripwire; the hard GDD limit is $50), your email, **Create budget**.
3. If you want the extra GDD-limit alert too, repeat with a second budget of **50** USD.
4. Billing -> **Billing preferences** -> tick **Receive Free Tier usage alerts** and **Receive CloudWatch billing alerts**, enter your email, **Save**.
(The simplified template alerts at 85% actual, 100% actual and 100% forecast. To get 20%/50% too, use **Customize (advanced)** -> **Cost budget** and add alert thresholds.)

## Part 3 - Key pair, firewall, instance

**Key pair** (your SSH login): EC2 -> **Key pairs** (left menu, under Network & Security) -> **Create key pair**. Name `doomscroller`, type **ED25519**, format **.pem**, **Create**. The browser downloads `doomscroller.pem`. In a terminal:
```
mv ~/Downloads/doomscroller.pem ~/.ssh/doomscroller.pem
chmod 400 ~/.ssh/doomscroller.pem
```
Never put this file in the repo.

**Security group** (the firewall). Free-plan accounts: the launch wizard creates one named `launch-wizard-1` (names can't be changed; that's fine) — set the rules below in the wizard or afterwards via Security groups -> `launch-wizard-1` -> **Inbound rules** -> **Edit inbound rules**. Otherwise: EC2 -> **Security groups** -> **Create security group**.
- Name `doomscroller-server`, description `doomscroller server`, VPC leave the default.
- **Inbound rules** -> **Add rule** three times:
  - Type **SSH**, Source **Custom** = your public **IPv4** address with `/32` (e.g. `174.50.188.149/32`; find it with `curl -4 https://checkip.amazonaws.com`). Don't trust **My IP** blindly: if the browser uses IPv6 it fills in an IPv6 range, and SSH (IPv4) then times out. If your home IP changes, edit this rule.
  - Type **HTTP** (80), Source **Anywhere-IPv4** and add another for **Anywhere-IPv6**.
  - Type **HTTPS** (443), Source **Anywhere-IPv4** and **Anywhere-IPv6**. Add one more rule: **Custom UDP**, port **443**, Anywhere-IPv4 and IPv6 (HTTP/3).
- Do **not** add 5432 or 8080. Leave outbound as is. **Create security group**.

**Launch the instance**: EC2 -> **Instances** -> **Launch instances**.
1. Name `doomscroller-server`.
2. Application image: click the **Ubuntu** tile and check the image name says Ubuntu (the default is Amazon Linux, which the scripts don't support; its login is `ec2-user`). Choose the newest **Ubuntu Server LTS**, architecture **64-bit (x86)**.
3. Instance type **t3.small**.
4. Key pair: `doomscroller`.
5. Network settings -> **Edit** -> use the security group above (or let the wizard create `launch-wizard-1` and set its rules). Auto-assign public IP: Enable.
6. Storage: **30 GiB**, type **gp3**.
7. **Launch instance**. Wait until Instance state is **Running**.

**Elastic IP** (a fixed address): EC2 -> **Elastic IPs** -> **Allocate Elastic IP address** -> **Allocate**. Select it -> **Actions** -> **Associate Elastic IP address** -> pick your instance -> **Associate**. Note the address as `<ip>`. (An Elastic IP not attached to a running instance costs money; release it if you ever terminate the instance.)

**Daily snapshots** (cheap insurance, a few cents a month): EC2 -> **Instances** -> select the instance -> **Storage** tab -> click the Volume ID -> **Actions** -> **Manage tags** -> add `backup` = `daily`. Then EC2 -> **Lifecycle Manager** -> **Create lifecycle policy** -> type **EBS snapshot policy**, target resource **Volume**, target tag `backup`=`daily`, schedule every 24 hours, retain **7** snapshots, **Create policy**.

## Part 4 - Domain name

Buy a domain at any registrar (about $10/year). In its DNS settings add an **A record**: host `api` (so `api.fealtygames.net`), value `<ip>`, TTL low (300). Check from your machine until it prints your IP:
```
dig +short api.fealtygames.net
```
Do this **before** Part 5; Caddy can't get its HTTPS certificate until the name resolves.

## Part 5 - First setup and first deploy

From the repo root on your machine (commit your work first; `deploy-server.sh` ships what is committed).

1. Log in once to accept the host fingerprint (type `yes`), then `exit`:
   `ssh -i ~/.ssh/doomscroller.pem ubuntu@<ip>`
2. Bootstrap the box (installs Docker, swap, creates `/opt/doomscroller` and generates the secrets; safe to re-run):
   ```
   ssh -i ~/.ssh/doomscroller.pem ubuntu@<ip> 'bash -s -- api.fealtygames.net <your-email>' < tools/server-bootstrap.sh
   ```
   The email is used by Let's Encrypt for certificate notices.
3. Deploy (the first Docker build on the box takes several minutes):
   ```
   SSH_OPTS="-i ~/.ssh/doomscroller.pem" tools/deploy-server.sh ubuntu@<ip>
   ```
   It ends with `healthy: {"version":"<sha>","databaseReachable":true}`.
4. Open `https://api.fealtygames.net/health` in a browser: you should see the version and `"databaseReachable":true`.
5. Reboot test: EC2 -> select instance -> **Instance state** -> **Reboot**. After a minute `/health` should come back by itself.
6. Next morning: `ssh ... ubuntu@<ip> 'ls -l /var/backups/doomscroller'` shows a `.dump` file.

## Routine deploy

Commit, then: `SSH_OPTS="-i ~/.ssh/doomscroller.pem" tools/deploy-server.sh ubuntu@<ip>` (options: `--ref <git ref>` to deploy another commit, `--allow-dirty` to skip the uncommitted-changes check; the box's `Server/.env` is never overwritten). Database migrations run on server start. If health doesn't report the new version within about 2 minutes the script exits non-zero and prints the last 50 server log lines.

## Rollback

`SSH_OPTS="-i ~/.ssh/doomscroller.pem" tools/deploy-server.sh ubuntu@<ip> --rollback` restarts on the previous image (the one running before the last deploy). It only swaps code, not the database; if a migration changed the schema, also restore a backup (below). One step back only.

## Logs and checks

```
ssh -i ~/.ssh/doomscroller.pem ubuntu@<ip>
cd /opt/doomscroller/Server
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs --tail 100 server     # also: postgres, caddy
```
Health check fails? (1) `dig +short api.fealtygames.net` must be the Elastic IP; (2) security group still has 80/443 open; (3) `logs caddy` shows certificate problems (wrong DNS, or port 80 blocked); (4) `logs server` shows startup or database errors; (5) `free -m` / `df -h` for memory or disk; (6) roll back.

## Backups and restore

Nightly at 03:30 UTC a cron job writes a Postgres dump to `/var/backups/doomscroller/` on the box (keeps 7 days; log in `/var/log/doomscroller-backup.log`). The daily EBS snapshots (Part 3) are the off-instance copy. Restore a dump:
```
ssh -i ~/.ssh/doomscroller.pem ubuntu@<ip>
cd /opt/doomscroller
tools/server-restore.sh /var/backups/doomscroller/<file>.dump
```
This stops the server, restores, restarts, and checks `/health`. Last resort: create a volume from an EBS snapshot and attach it to a new instance (EC2 -> Snapshots -> Create volume), then repeat Part 3 onward.

## Browser (WebGL) access: CORS_ALLOWED_ORIGINS

`CORS_ALLOWED_ORIGINS` in `Server/.env` (comma-separated; `https://*.example` allows subdomains) lists the web origins that may call the API. If it is unset the prod compose file defaults to `https://html-classic.itch.zone,https://*.itch.zone,https://*.itch.io`; set it empty for no cross-origin access. iOS is unaffected. Changing it needs `docker compose -f docker-compose.prod.yml up -d --force-recreate server`. Check after a deploy:
```
curl -i -X OPTIONS https://api.fealtygames.net/profile -H 'Origin: https://html-classic.itch.zone' -H 'Access-Control-Request-Method: PUT' -H 'Access-Control-Request-Headers: authorization,content-type'
```

## Accounts (username + password)

Migration `004_accounts.sql` runs on server start (adds `accounts`, makes `players.install_id` nullable; old rows keep working). Players are created by `POST /auth/register`; `POST /auth/login` returns a 30-day token. Production must run with `AUTH_ALLOW_ANONYMOUS=false` (the prod compose default; `/auth/anonymous` then returns 404), so anonymous test saves are unreachable. `FORWARDED_HEADERS=true` (set in the prod compose) makes rate limits use the client IP from Caddy. Optional tuning in `Server/.env`: `AUTH_RATE_LIMIT_PER_MINUTE` (10, per IP, register + login), `AUTH_LOGIN_MAX_FAILURES` (5) per `AUTH_LOGIN_FAILURE_WINDOW_MINUTES` (15) per username, `AUTH_PBKDF2_ITERATIONS` (600000). There is no password reset: a forgotten password means a lost account. Roll back by redeploying the previous image; the migration is additive.

## Rotating JWT_SIGNING_KEY

This signs every player out; they log in again with their username and password.
```
ssh ... ubuntu@<ip>
cd /opt/doomscroller/Server
sed -i "s|^JWT_SIGNING_KEY=.*|JWT_SIGNING_KEY=$(openssl rand -base64 48 | tr -d '\n')|" .env
docker compose -f docker-compose.prod.yml up -d --force-recreate server
```

## iOS build against production

On the Mac: `tools/build-ios.sh --release --server-url https://api.fealtygames.net` (see task 033).

## Stopping costs

To stop everything: terminate the instance, release the Elastic IP, delete the snapshots and the lifecycle policy.
