#!/usr/bin/env bash
# Builds the offline WebGL demo to Builds/WebGL/ and zips it to Builds/WebGL.zip (Unity batch mode).
# Usage: tools/build-webgl.sh [--development]
#   --development  development build (Debug panel, dev console) for Miles's own testing;
#                  default is a release build with no Debug panel.
# Env: UNITY_PATH (Editor binary). Needs the WebGL Build Support module installed in Unity Hub.
# Exits 2 if the Editor has the project open. The build uses LocalServerClient (UNITY_WEBGL); no server.
#
# Upload to itch.io (Miles, manual):
#   1. New project -> Kind of project: HTML.
#   2. Upload Builds/WebGL.zip; tick "This file will be played in the browser".
#   3. Embed options: viewport 540 x 960; enable the Fullscreen button;
#      "Mobile friendly" with portrait orientation if wanted.
#   4. Visibility: Public, or Restricted with a secret link for the class.
# Test locally first: (cd Builds/WebGL && python3 -m http.server) -> http://localhost:8000
set -euo pipefail

UNITY="${UNITY_PATH:-$HOME/Unity/Hub/Editor/6000.5.10f1/Editor/Unity}"
PROJECT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${TMPDIR:-/tmp}/doomscroller-build"
mkdir -p "$OUT"
LOG="$OUT/build-webgl.log"

METHOD="DoomScroller.Editor.BuildScript.BuildWebGL"
while [ $# -gt 0 ]; do
  case "$1" in
    --development) METHOD="DoomScroller.Editor.BuildScript.BuildWebGLDev" ;;
    *) echo "Unknown argument: $1" >&2; exit 64 ;;
  esac
  shift
done

if [ -f "$PROJECT/Temp/UnityLockfile" ] && pgrep -f "Unity.*-projectpath.*DoomScroller" >/dev/null 2>&1; then
  echo "Unity Editor has this project open — close it and retry." >&2
  exit 2
fi

if [ ! -d "$(dirname "$UNITY")/Data/PlaybackEngines/WebGLSupport" ] && [ ! -d "$(dirname "$UNITY")/../PlaybackEngines/WebGLSupport" ]; then
  echo "WebGL Build Support module not found next to $UNITY — install it in Unity Hub." >&2
  exit 3
fi

START=$(date +%s)
rc=0
"$UNITY" -batchmode -nographics -quit -projectPath "$PROJECT" -buildTarget WebGL \
  -executeMethod "$METHOD" -logFile "$LOG" >/dev/null 2>&1 || rc=$?

if [ "$rc" -ne 0 ] || ! grep -q "BUILD SUCCEEDED" "$LOG"; then
  echo "WebGL build failed (exit $rc). Errors from $LOG:" >&2
  grep -E "error CS|BUILD FAILED|Compilation failed|Scripts have compiler errors|Error building Player|\\[ERROR\\]" "$LOG" | sort -u | head -30 >&2
  exit 1
fi

ZIP="$PROJECT/Builds/WebGL.zip"
rm -f "$ZIP"
( cd "$PROJECT/Builds/WebGL" && zip -qr "$ZIP" . )

grep "BUILD SUCCEEDED" "$LOG"
echo "Output folder: $PROJECT/Builds/WebGL"
echo "Upload zip:    $ZIP ($(du -h "$ZIP" | cut -f1), built in $(( $(date +%s) - START ))s)"
