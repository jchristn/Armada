#!/usr/bin/env bash
# Start the review environment: a complete Armada of its own with a made-up organization and six weeks of history, to try
# every feature (docs/REVIEW_2.0.md). It builds what is missing, seeds its own folder, starts an Admiral on free ports and
# prints the address and how to sign in. It never reads or changes ~/.armada or an Admiral that already runs.
#
# Usage:
#   start-review.sh [--real-captains] [--no-build]   start it, or say where it runs
#   start-review.sh --stop                           stop it; everything stays (also stop-review.sh)
#   start-review.sh --reset [--real-captains]        throw its folder away and start anew (also reset-review.sh)
#
#   --real-captains  let the agent CLIs on this computer do new work, on the accounts they are signed in to. THIS SPENDS
#                    TOKENS. It holds until the next reset. Without it, stand-ins play every role and cost nothing.
#   --no-build       use what an earlier start built
#
# ARMADA_REVIEW_DIR is its folder. Default: ~/armada-review
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/../.." && pwd)"
die() { echo "ERROR: $*" >&2; exit 1; }
say() { echo "[review] $*"; }
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }

ACTION=start
CAPTAINS=scripted
BUILD=1
while [ "$#" -gt 0 ]; do
    case "$1" in
        -h|--help) usage; exit 0 ;;
        --stop) ACTION=stop ;;
        --reset) ACTION=reset ;;
        --real-captains) CAPTAINS=real ;;
        --no-build) BUILD=0 ;;
        *) echo "ERROR: Unexpected argument: $1 (run with -h for usage)" >&2; exit 2 ;;
    esac
    shift
done

DIR="${ARMADA_REVIEW_DIR:-${HOME}/armada-review}"
case "$DIR" in /*) ;; *) die "ARMADA_REVIEW_DIR must be an absolute path." ;; esac
# One spelling of the folder, whatever links or ".." it was given with: the process is found again by it.
PARENT="$(cd "$(dirname "$DIR")" 2>/dev/null && pwd -P)" || die "The folder that should hold ${DIR} does not exist."
DIR="${PARENT%/}/$(basename "$DIR")"
if [ -d "$DIR" ]; then DIR="$(cd "$DIR" && pwd -P)"; fi
HOME_REAL="$(cd "$HOME" && pwd -P)"
case "$DIR/" in "${HOME_REAL}/.armada"*|"${HOME_REAL}/"|"${HOME}/.armada"*|"${HOME}/"|/) die "${DIR} is not a place for the review environment." ;; esac
MARKER="${DIR}/.armada-review"
DATA="${DIR}/data"
PID_FILE="${DIR}/admiral.pid"
LOG="${DIR}/admiral.log"
# A folder that somebody else made is left alone.
if [ -d "$DIR" ] && [ ! -f "$MARKER" ] && [ -n "$(ls -A "$DIR")" ]; then
    die "${DIR} exists and is not a review environment. Set ARMADA_REVIEW_DIR to another folder."
fi

# The process must be the one this script started: the id can belong to something else after a restart of the computer.
running_pid() {
    local pid
    [ -f "$PID_FILE" ] || return 1
    pid="$(cat "$PID_FILE")"
    ps -p "$pid" -o command= 2>/dev/null | grep -qF "${DIR}/server/Armada.Server.dll" || return 1
    echo "$pid"
}

stop_admiral() {
    local pid
    if ! pid="$(running_pid)"; then rm -f "$PID_FILE"; return 0; fi
    say "Stopping the Admiral (process ${pid})..."
    kill "$pid"
    for _ in $(seq 1 60); do kill -0 "$pid" 2>/dev/null || break; sleep 0.5; done
    if kill -0 "$pid" 2>/dev/null; then die "The Admiral did not stop. Its log: ${LOG}"; fi
    rm -f "$PID_FILE"
}

describe() {
    # shellcheck disable=SC1091
    . "${DIR}/review.env"
    cat <<TEXT

  Armada 2.0 review environment

  Open       http://127.0.0.1:${REVIEW_PORT}/dashboard
  Sign in    email      admin@armada
             password   ${REVIEW_PASSWORD}
  A member   reviewer@example.com, same password (no administrator)

  The tour   docs/REVIEW_2.0.md
  Captains   ${REVIEW_CAPTAINS}$([ "$REVIEW_CAPTAINS" = real ] && echo " (NEW WORK SPENDS TOKENS)" || echo " stand-ins (nothing spends tokens)")
  CLI, TUI   "${DIR}/armada" status    "${DIR}/armada" tui
  Folder     ${DIR}
  Stop       scripts/common/stop-review.sh
  Start over scripts/common/reset-review.sh

TEXT
}

free_port() {
    local port="$1"
    while [ "$port" -lt "$(($1 + 400))" ]; do
        if ! (exec 3<>"/dev/tcp/127.0.0.1/${port}") 2>/dev/null; then echo "$port"; return 0; fi
        port=$((port + 2))
    done
    die "No free port from $1 on."
}

if [ "$ACTION" = stop ]; then stop_admiral; say "Stopped. ${DIR} is kept."; exit 0; fi
if [ "$ACTION" = reset ]; then
    stop_admiral
    if [ -f "$MARKER" ]; then say "Deleting ${DIR}..."; rm -rf "$DIR"; fi
elif running_pid >/dev/null; then
    say "It already runs."
    describe
    exit 0
fi

command -v dotnet >/dev/null 2>&1 || die "dotnet was not found on PATH. Install the .NET SDK: https://dotnet.microsoft.com/download"
command -v git >/dev/null 2>&1 || die "git was not found on PATH."
command -v curl >/dev/null 2>&1 || die "curl was not found on PATH."
DOTNET="$(command -v dotnet)"
mkdir -p "$DIR"
touch "$MARKER"
chmod 700 "$DIR"

if [ "$BUILD" = 1 ] || [ ! -f "${DIR}/server/Armada.Server.dll" ]; then
    command -v npm >/dev/null 2>&1 || die "npm was not found on PATH. Install Node.js: https://nodejs.org"
    say "Building the Admiral, the seeder and the CLI..."
    for part in Server:server DemoSeed:seeder Helm:cli; do
        rm -rf "${DIR:?}/${part#*:}"
        dotnet publish "${REPO_ROOT}/src/Armada.${part%%:*}/Armada.${part%%:*}.csproj" -c Release -f net10.0 -o "${DIR}/${part#*:}" --nologo -v quiet -clp:ErrorsOnly
    done
    say "Building the dashboard..."
    (
        cd "${REPO_ROOT}/src/Armada.Dashboard"
        [ -d node_modules ] || npm ci --no-audit --no-fund --loglevel=error </dev/null
        npm run build --silent </dev/null >"${DIR}/dashboard-build.log" 2>&1 || { tail -20 "${DIR}/dashboard-build.log" >&2; exit 1; }
        rm -rf "${DIR}/dashboard"
        cp -R dist "${DIR}/dashboard"
    )
fi

if [ ! -f "${DATA}/settings.json" ]; then
    REVIEW_PORT="$(free_port 17890)"
    REVIEW_MCP_PORT="$(free_port 17891)"
    REVIEW_PASSWORD="review-$(od -An -N5 -tx1 /dev/urandom | tr -d ' \n')"
    printf 'REVIEW_PORT=%s\nREVIEW_MCP_PORT=%s\nREVIEW_PASSWORD=%s\nREVIEW_CAPTAINS=%s\n' "$REVIEW_PORT" "$REVIEW_MCP_PORT" "$REVIEW_PASSWORD" "$CAPTAINS" >"${DIR}/review.env"
    chmod 600 "${DIR}/review.env"
    mkdir -p "${DIR}/bin" "${DIR}/home"
    printf '[user]\n\tname = Review\n\temail = review@example.com\n[init]\n\tdefaultBranch = main\n' >"${DIR}/home/.gitconfig"
    # The stand-ins are named like the CLIs, come first on the PATH of this Admiral, and reach nothing but it.
    for cli in claude codex mux agy gemini cursor-agent opencode pi; do
        printf '#!/bin/sh\nexec "%s" "%s" stand-in %s "$@"\n' "$DOTNET" "${DIR}/seeder/Armada.DemoSeed.dll" "$cli" >"${DIR}/bin/${cli}"
        chmod +x "${DIR}/bin/${cli}"
    done
    say "Seeding ${DATA}..."
    rm -rf "$DATA"
    ARMADA_DEMO_ADMIN_PASSWORD="$REVIEW_PASSWORD" ARMADA_DEMO_REVIEWER_PASSWORD="$REVIEW_PASSWORD" \
        "$DOTNET" "${DIR}/seeder/Armada.DemoSeed.dll" --data-dir "$DATA" --admiral-port "$REVIEW_PORT" --mcp-port "$REVIEW_MCP_PORT" --captains "$CAPTAINS" --owner admin >"${DIR}/seed.log" 2>&1 \
        || { cat "${DIR}/seed.log" >&2; rm -rf "$DATA"; die "The seeder failed."; }
fi

# shellcheck disable=SC1091
. "${DIR}/review.env"
# The CLI and the terminal UI of this environment. What they keep stays in its folder, also the sign-in. The address is
# always this one: without it, a CLI that is not signed in would start an Admiral of its own on the usual port.
cat >"${DIR}/armada" <<SHELL
#!/bin/sh
export HOME="${DIR}/home" ARMADA_DATA_DIR="${DIR}/home/.armada-cli" ARMADA_TUI_CREDENTIAL_STORE=file
export ARMADA_SERVER_URL="http://127.0.0.1:${REVIEW_PORT}"
unset ARMADA_URL ARMADA_TOKEN
exec "${DOTNET}" "${DIR}/cli/Armada.Helm.dll" "\$@"
SHELL
chmod +x "${DIR}/armada"
# The server reads this folder before any other place for its pages.
rm -rf "${DATA}/dashboard"
cp -R "${DIR}/dashboard" "${DATA}/dashboard"

# Another program on the port would answer in place of this Admiral, and get its password.
for port in "$REVIEW_PORT" "$REVIEW_MCP_PORT"; do
    if (exec 3<>"/dev/tcp/127.0.0.1/${port}") 2>/dev/null; then
        die "Another program uses port ${port}, which this environment was set up with. Stop that program, or start over on free ports: scripts/common/reset-review.sh"
    fi
done
say "Starting the Admiral..."
(
    # No setting of another Armada reaches this one.
    for name in $(env | sed -n 's/^\(ARMADA_[A-Z_]*\)=.*/\1/p'); do unset "$name"; done
    export ARMADA_DATA_DIR="$DATA"
    if [ "$REVIEW_CAPTAINS" != real ]; then
        # No CLI, no login and no configuration of this computer is in reach.
        PATH="${DIR}/bin:$(dirname "$DOTNET"):/usr/bin:/bin:/usr/sbin:/sbin"
        export PATH HOME="${DIR}/home" DOTNET_CLI_HOME="${DIR}/home" DOTNET_NOLOGO=1
        unset ANTHROPIC_API_KEY OPENAI_API_KEY GEMINI_API_KEY GOOGLE_API_KEY CLAUDE_CONFIG_DIR CODEX_HOME GH_TOKEN GITHUB_TOKEN || true
    fi
    cd "$DIR"
    nohup "$DOTNET" "${DIR}/server/Armada.Server.dll" >"$LOG" 2>&1 </dev/null &
    echo $! >"$PID_FILE"
)
for _ in $(seq 1 120); do
    running_pid >/dev/null || { tail -30 "$LOG" >&2; die "The Admiral ended. Its log: ${LOG}"; }
    if curl -sf -o /dev/null "http://127.0.0.1:${REVIEW_PORT}/api/v1/status/health"; then READY=1; break; fi
    sleep 0.5
done
[ "${READY:-0}" = 1 ] || die "The Admiral does not answer. Its log: ${LOG}"
# At every start, so that a session that ended, or a folder from before, can answer in Needs You again.
if SESSION="$(ARMADA_DEMO_ADMIN_PASSWORD="$REVIEW_PASSWORD" "$DOTNET" "${DIR}/seeder/Armada.DemoSeed.dll" session "http://127.0.0.1:${REVIEW_PORT}")"; then
    "${DIR}/armada" profile add review --server "http://127.0.0.1:${REVIEW_PORT}" --token "$SESSION" --use >>"${DIR}/seed.log" 2>&1 || say "The CLI is not signed in. Sign in with: ${DIR}/armada login --email admin@armada"
else
    # Something else can take the port between the choice of it and the start. Then that answered, and not this Admiral.
    sleep 2
    running_pid >/dev/null || die "Another program has port ${REVIEW_PORT}. Run reset-review.sh: it chooses another one."
    say "The CLI is not signed in. Sign in with: ${DIR}/armada login --email admin@armada"
fi
if [ ! -f "${DIR}/.played" ]; then
    # The stand-ins start a release and a hire, which then wait for an answer. Real captains start nothing by themselves.
    if [ "$REVIEW_CAPTAINS" != real ]; then
        say "Letting the stand-ins work for a moment..."
        ARMADA_DEMO_ADMIN_PASSWORD="$REVIEW_PASSWORD" "$DOTNET" "${DIR}/seeder/Armada.DemoSeed.dll" live "http://127.0.0.1:${REVIEW_PORT}" || say "That did not finish. Everything else is there."
    fi
    touch "${DIR}/.played"
fi
describe
