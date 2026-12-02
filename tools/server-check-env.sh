#!/usr/bin/env bash
# Fails if Server/.env is missing production secrets or still has placeholders. Run before `up`.
set -euo pipefail
f="$(dirname "$0")/../Server/.env"
[ -f "$f" ] || { echo "Missing $f" >&2; exit 1; }
get() { grep -E "^$1=" "$f" | tail -1 | cut -d= -f2-; }
bad=0
for k in JWT_SIGNING_KEY POSTGRES_PASSWORD SERVER_DOMAIN ACME_EMAIL; do
  v="$(get $k)"
  [ -n "$v" ] || { echo "$k is empty or missing" >&2; bad=1; continue; }
  case "$k" in JWT_SIGNING_KEY|POSTGRES_PASSWORD) case "$v" in *change-me*) echo "$k still contains change-me" >&2; bad=1;; esac;; esac
done
j="$(get JWT_SIGNING_KEY)"
[ "${#j}" -ge 32 ] || { echo "JWT_SIGNING_KEY must be at least 32 characters" >&2; bad=1; }
exit $bad
