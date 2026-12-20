#!/usr/bin/env bash
# Retake the TUI screenshots (assets/screenshot-tui-*.png) from a throwaway demo Admiral.
#
#   scripts/tui/capture-screenshots.sh [--out DIR] [--port PORT] [--only screenshot-tui-1,...] [--text DIR] [--no-build]
#
# Seeds src/Armada.DemoSeed into a temporary data directory (--owner admin, so the admin sees the executives' work, and
# --freeze released, so no freeze banner stands above every page; --orders active, so a standing order shows as it runs),
# starts the Admiral on 127.0.0.1:PORT (default 39410,
# MCP PORT+1), signs in as admin@armada, and renders each shot of scripts/tui/capture-screenshots.py at 120x40 with one
# font and one dark palette. HOME, the TUI preferences and its credentials are temporary; ~/.armada is never read or
# written. The Admiral is stopped by PID on exit. Needs python3; pyte and Pillow go into a temporary virtual environment.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
FRAMEWORK="net10.0"
PORT=39410
OUT="$ROOT/assets"
EXTRA=()
BUILD=1
while [ $# -gt 0 ]; do
  case "$1" in
    --out) OUT="$2"; shift 2 ;;
    --port) PORT="$2"; shift 2 ;;
    --only) EXTRA+=(--only "$2"); shift 2 ;;
    --text) EXTRA+=(--text "$2"); shift 2 ;;
    --no-build) BUILD=0; shift ;;
    -h|--help) sed -n '2,11p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    *) echo "unknown option $1" >&2; exit 2 ;;
  esac
done
if [ "$PORT" = 7890 ] || [ "$PORT" = 7891 ]; then echo "Choose a port other than 7890 and 7891." >&2; exit 2; fi
if curl -fsS -o /dev/null "http://127.0.0.1:${PORT}/api/v1/status/health" 2>/dev/null; then
  echo "Something already listens on 127.0.0.1:${PORT}; pick another --port." >&2; exit 1
fi

WORK="$(mktemp -d "${TMPDIR:-/tmp}/armada-tui-shots.XXXXXX")"
SERVER_PID=""
cleanup() {
  if [ -n "$SERVER_PID" ] && kill -0 "$SERVER_PID" 2>/dev/null; then
    kill "$SERVER_PID" 2>/dev/null || true
    for _ in $(seq 1 20); do kill -0 "$SERVER_PID" 2>/dev/null || break; sleep 0.5; done
    kill -9 "$SERVER_PID" 2>/dev/null || true
  fi
  rm -rf "$WORK"
}
trap cleanup EXIT

if [ "$BUILD" -eq 1 ]; then
  for p in Armada.Server Armada.Helm Armada.DemoSeed; do
    dotnet build "$ROOT/src/$p/$p.csproj" -f "$FRAMEWORK" --nologo -v q >/dev/null
  done
fi
BIN="bin/Debug/$FRAMEWORK"

python3 -m venv "$WORK/venv"
"$WORK/venv/bin/pip" install -q --disable-pip-version-check pyte pillow

# No setting of another Armada reaches this one.
for name in $(env | sed -n 's/^\(ARMADA_[A-Z_]*\)=.*/\1/p'); do unset "$name"; done
mkdir -p "$WORK/home"
export HOME="$WORK/home" DOTNET_CLI_HOME="$WORK/home" DOTNET_NOLOGO=1
export ARMADA_DEMO_ADMIN_PASSWORD="shots-$(date +%s)-admin" ARMADA_DEMO_REVIEWER_PASSWORD="shots-$(date +%s)-reviewer"

echo "[tui-shots] seeding $WORK/data"
dotnet "$ROOT/src/Armada.DemoSeed/$BIN/Armada.DemoSeed.dll" --data-dir "$WORK/data" --admiral-port "$PORT" \
  --mcp-port "$((PORT + 1))" --owner admin --freeze released --orders active >"$WORK/seed.log" 2>&1 || { cat "$WORK/seed.log" >&2; exit 1; }

echo "[tui-shots] starting the Admiral on 127.0.0.1:${PORT}"
ARMADA_DATA_DIR="$WORK/data" dotnet "$ROOT/src/Armada.Server/$BIN/Armada.Server.dll" >"$WORK/server.log" 2>&1 </dev/null &
SERVER_PID=$!
for i in $(seq 1 120); do
  curl -fsS -o /dev/null "http://127.0.0.1:${PORT}/api/v1/status/health" 2>/dev/null && break
  kill -0 "$SERVER_PID" 2>/dev/null || { tail -30 "$WORK/server.log" >&2; exit 1; }
  sleep 0.5
  [ "$i" -lt 120 ] || { echo "The Admiral did not answer in 60 s." >&2; exit 1; }
done
SESSION="$(dotnet "$ROOT/src/Armada.DemoSeed/$BIN/Armada.DemoSeed.dll" session "http://127.0.0.1:${PORT}")"

"$WORK/venv/bin/python" "$ROOT/scripts/tui/capture-screenshots.py" --helm "$ROOT/src/Armada.Helm/$BIN/Armada.Helm.dll" \
  --server "http://127.0.0.1:${PORT}" --token "$SESSION" --out "$OUT" ${EXTRA[@]+"${EXTRA[@]}"}
echo "[tui-shots] written to $OUT"
