#!/usr/bin/env bash
# Usage: tools/deploy-server.sh <ssh-host> [--ref <git ref>] [--allow-dirty] [--rollback]
#   <ssh-host> is anything ssh accepts, e.g. ubuntu@1.2.3.4 (use SSH_OPTS="-i ~/.ssh/<key>.pem" for the key).
# Ships `git archive <ref>` of Server, CombatCore and the server tools to /opt/doomscroller (never touches
# Server/.env), builds on the box, restarts, and polls /health until it reports the deployed version.
# --rollback restarts the stack on the :previous image. Env: SSH_OPTS, REMOTE_DIR, HEALTH_URL (override).
set -euo pipefail
cd "$(dirname "$0")/.."
host="${1:?usage: deploy-server.sh <ssh-host> [--ref <ref>] [--allow-dirty] [--rollback]}"; shift
ref=HEAD; dirty_ok=0; rollback=0
while [ $# -gt 0 ]; do
  case "$1" in
    --ref) [ $# -ge 2 ] || { echo "--ref needs a value" >&2; exit 64; }; ref="$2"; shift 2;;
    --allow-dirty) dirty_ok=1; shift;;
    --rollback) rollback=1; shift;;
    *) echo "unknown arg: $1" >&2; exit 64;;
  esac
done
remote_dir="${REMOTE_DIR:-/opt/doomscroller}"
# shellcheck disable=SC2206
ssh_cmd=(ssh ${SSH_OPTS:-} "$host")
sha="$(git rev-parse --short=9 "$ref^{commit}")"

if [ "$rollback" -eq 0 ]; then
  if [ "$dirty_ok" -eq 0 ] && [ -n "$(git status --porcelain -- Server Assets/Scripts/CombatCore)" ]; then
    echo "Uncommitted changes under Server/ or Assets/Scripts/CombatCore/ (commit them or pass --allow-dirty)." >&2; exit 1
  fi
  echo "== shipping $sha"
  git archive "$ref" -- Server Assets/Scripts/CombatCore 'tools/server-*.sh' | "${ssh_cmd[@]}" "mkdir -p '$remote_dir' && tar -x -C '$remote_dir'"
fi

echo "== remote ($([ $rollback -eq 1 ] && echo rollback || echo "deploy $sha"))"
"${ssh_cmd[@]}" "ROLLBACK=$rollback SHA=$sha REMOTE_DIR='$remote_dir' HEALTH_URL='${HEALTH_URL:-}' bash -s" <<'REMOTE'
set -euo pipefail
cd "$REMOTE_DIR"
chmod +x tools/server-*.sh 2>/dev/null || true
tools/server-check-env.sh
cd Server
compose=(docker compose -f docker-compose.prod.yml)
img=doomscroller-server
if [ "$ROLLBACK" = 1 ]; then
  docker image inspect "$img:previous" >/dev/null 2>&1 || { echo "No :previous image to roll back to." >&2; exit 1; }
  docker tag "$img:current" "$img:rolledback" 2>/dev/null || true
  docker tag "$img:previous" "$img:current"
  "${compose[@]}" up -d --no-build
  want=""
else
  docker image inspect "$img:current" >/dev/null 2>&1 && docker tag "$img:current" "$img:previous"
  VERSION="$SHA" "${compose[@]}" build server
  VERSION="$SHA" "${compose[@]}" up -d
  want="$SHA"
fi
set -a; . ./.env; set +a
url="${HEALTH_URL:-https://$SERVER_DOMAIN/health}"
for _ in $(seq 1 60); do
  body="$(curl -fsk --max-time 5 "$url" 2>/dev/null || true)"
  if echo "$body" | grep -q '"databaseReachable":true' && { [ -z "$want" ] || echo "$body" | grep -q "\"version\":\"$want"; }; then
    echo "healthy: $body"; exit 0
  fi
  sleep 2
done
echo "UNHEALTHY after ~2 min. Last health response: ${body:-<none>}" >&2
"${compose[@]}" logs --tail 50 server >&2 || true
exit 1
REMOTE
