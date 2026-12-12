#!/usr/bin/env bash
# Runs the headless balance simulation (064) in Unity batch mode.
# Usage: tools/run-balance-sim.sh [--region <id>] [--runs N] [--out <dir>] [--loadouts <file>]
#   --region    one region id (default: every region)
#   --runs N    fights per fight-table cell (default 200); sessions = N/10
#   --out       output dir (default docs/balance/sim/<timestamp>/): summary.md + CSVs
#   --loadouts  reference loadouts JSON (default docs/balance/reference-loadouts.json)
# Exits 2 if the Unity Editor has the project open (use the Editor menu/MCP then).
set -euo pipefail

if [ -n "${UNITY_PATH:-}" ]; then UNITY="$UNITY_PATH"
elif [ "$(uname)" = "Darwin" ]; then UNITY="/Applications/Unity/Hub/Editor/6000.5.10f1/Unity.app/Contents/MacOS/Unity"
else UNITY="$HOME/Unity/Hub/Editor/6000.5.10f1/Editor/Unity"; fi
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
LOG="${TMPDIR:-/tmp}/doomscroller-balance-sim.log"

ARGS=()
OUT="$PROJECT/docs/balance/sim/$(date +%Y%m%d-%H%M%S)"
while [ $# -gt 0 ]; do
  case "$1" in
    --region) ARGS+=(-balanceRegion "$2"); shift 2 ;;
    --runs) ARGS+=(-balanceRuns "$2"); shift 2 ;;
    --out) OUT="$(realpath -m "$2")"; shift 2 ;;
    --loadouts) ARGS+=(-balanceLoadouts "$(realpath -m "$2")"); shift 2 ;;
    *) echo "Unknown option: $1" >&2; exit 64 ;;
  esac
done
ARGS+=(-balanceOut "$OUT")

if [ -f "$PROJECT/Temp/UnityLockfile" ] && pgrep -f "Unity.*-projectpath.*DoomScroller" >/dev/null 2>&1; then
  echo "Unity Editor has this project open — close it first." >&2
  exit 2
fi

rc=0
"$UNITY" -batchmode -nographics -projectPath "$PROJECT" -quit \
  -executeMethod DoomScroller.Editor.BalanceSim.RunFromCommandLine \
  -logFile "$LOG" "${ARGS[@]}" >/dev/null 2>&1 || rc=$?

if [ "$rc" -ne 0 ] || [ ! -f "$OUT/summary.md" ]; then
  echo "Balance sim failed (exit $rc). Errors from $LOG:" >&2
  grep -E "error CS|BalanceSim failed|Exception" "$LOG" | sort -u | head -20 >&2
  exit 1
fi
echo "$OUT/summary.md"
