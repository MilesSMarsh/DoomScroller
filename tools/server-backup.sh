#!/usr/bin/env bash
# Nightly on-box Postgres dump (run from cron on the server). Keeps BACKUP_KEEP_DAYS days (default 7),
# never deleting the newest dump. Env: BACKUP_DIR (default /var/backups/doomscroller), COMPOSE_FILE.
set -euo pipefail
cd "$(dirname "$0")/../Server"
[ -f "${COMPOSE_ENV_FILE:-.env}" ] && { set -a; . "${COMPOSE_ENV_FILE:-.env}"; set +a; }
dir="${BACKUP_DIR:-/var/backups/doomscroller}"
keep="${BACKUP_KEEP_DAYS:-7}"
compose=(docker compose -f "${COMPOSE_FILE:-docker-compose.prod.yml}")
mkdir -p "$dir"; chmod 700 "$dir"
out="$dir/doomscroller-$(date -u +%Y%m%dT%H%M%SZ).dump"
trap 'rc=$?; [ $rc -ne 0 ] && { echo "backup FAILED (exit $rc)" >&2; rm -f "$out"; }' EXIT
umask 077
"${compose[@]}" exec -T postgres pg_dump -Fc -U "${POSTGRES_USER:-doomscroller}" "${POSTGRES_DB:-doomscroller}" > "$out"
[ -s "$out" ] || { echo "empty dump" >&2; exit 1; }
newest="$(ls -1t "$dir"/doomscroller-*.dump | head -1)"
find "$dir" -name 'doomscroller-*.dump' -mtime +"$keep" ! -path "$newest" -delete
echo "backup ok: $out"
