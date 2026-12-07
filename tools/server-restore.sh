#!/usr/bin/env bash
# Usage: tools/server-restore.sh <dump file>. Stops server, restores into the running Postgres
# (pg_restore --clean --if-exists), restarts server, checks /health. Env: COMPOSE_FILE, HEALTH_URL.
set -euo pipefail
dump="${1:?usage: server-restore.sh <dump file>}"
[ -s "$dump" ] || { echo "No such dump: $dump" >&2; exit 1; }
cd "$(dirname "$0")/../Server"
if [ -f "${COMPOSE_ENV_FILE:-.env}" ]; then
  set -a
  # shellcheck source=/dev/null
  . "${COMPOSE_ENV_FILE:-.env}"
  set +a
fi
compose=(docker compose -f "${COMPOSE_FILE:-docker-compose.prod.yml}")
"${compose[@]}" stop server
"${compose[@]}" exec -T postgres pg_restore --clean --if-exists --no-owner -U "${POSTGRES_USER:-doomscroller}" -d "${POSTGRES_DB:-doomscroller}" < "$dump"
"${compose[@]}" start server
url="${HEALTH_URL:-https://${SERVER_DOMAIN:?}/health}"
for _ in $(seq 1 30); do
  if curl -fsk "$url" | grep -q '"databaseReachable":true'; then echo "restore ok, /health reachable"; exit 0; fi
  sleep 2
done
echo "restored, but /health did not report databaseReachable" >&2; exit 1
