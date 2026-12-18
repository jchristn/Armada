#!/usr/bin/env bash
# Ephemeral-image split-mode smoke test. Builds the Armada Server image fresh, boots it as a throwaway
# (--rm) container in split-mode config, waits for the unauthenticated health endpoint, asserts the
# containerized Admiral is serving, then tears everything down. This is the "ephemeral image" harness that
# validates the containerized Admiral half of the split-mode deployment without leaving any state behind.
#
# What this proves automatically:
#   - The server image builds and boots in a container with split-mode settings applied.
#   - The Admiral REST/link port (7890) and MCP port (7891) are reachable from the host, so a host-side
#     Harbor could dial in and captains could call the advertised MCP URL (127.0.0.1:7891) back.
#
# What still needs a human + a host Harbor (documented, not run here): attaching the Harbor app, minting a
# credential, and dispatching a real captain that lands a branch. The deterministic in-process equivalent of
# that path is covered by the Services.HarborSplitModeE2E Touchstone suite (real git land through the seam).
#
# Usage:
#   e2e-split-mode.sh            # build image, boot ephemeral container, health-check, tear down
#   ARMADA_E2E_KEEP=1 e2e-split-mode.sh   # leave the container running for manual Harbor attach
#   e2e-split-mode.sh --logins [--from-ref <git ref>] [--framework net10.0] [--keep]
# The script gives the Admiral its first admin password in ARMADA_INITIAL_ADMIN_PASSWORD (yours when set, otherwise a
# generated throwaway value).
#
# --logins runs E2E.SplitModeRuntimeLogins without Docker: real Admiral and Harbor (--headless) processes on
# 127.0.0.1 with random ports, each with its own data directory and HOME under a temp directory, and a fake
# `codex` first on PATH that records the CODEX_HOME it was started with (no vendor account is used; a Harbor is
# not started unless its PATH, login shell included, resolves codex to the fake). The older side is built from
# --from-ref (default v1.5.0) with git archive. Three cases:
#   1. current Admiral + current Harbor: the Harbor advertises runtime-logins, a login is created and verified on
#      the Harbor, an Admiral-host captain cannot bind it (400), and a bound captain's mission runs on the Harbor
#      with CODEX_HOME set to the login directory.
#   2. current Admiral + older Harbor: no runtime-logins capability, the Admiral recommends an update, a bound
#      captain's mission is held with HarborLacksRuntimeLogins (or the login is refused) with a message naming the
#      capability, and a captain with no login still runs there.
#   3. older Admiral + current Harbor: the Harbor connects and runs a captain with no login (the capability is
#      ignored).
# Requires git, dotnet, curl, jq and python3. --keep leaves the work directory (logs, settings) in place.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/../.." && pwd)"
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
case "${1:-}" in -h|--help) usage; exit 0 ;; esac
LOGINS=0
FROM_REF="v1.5.0"
FRAMEWORK="net10.0"
KEEP=0
while [ "$#" -gt 0 ]; do
    case "$1" in
        --logins) LOGINS=1; shift ;;
        --from-ref|--framework)
            if [ "$#" -lt 2 ] || [ -z "$2" ]; then echo "ERROR: Missing value after $1" >&2; exit 2; fi
            if [ "$1" = "--from-ref" ]; then FROM_REF="$2"; else FRAMEWORK="$2"; fi
            shift 2 ;;
        --keep) KEEP=1; shift ;;
        -h|--help) usage; exit 0 ;;
        *) echo "ERROR: Unexpected argument: $1 (run with -h for usage)" >&2; exit 2 ;;
    esac
done

# Armada targets net10.0 only (.NET 8 support was dropped in 1.6.0).
# shellcheck source=scripts/common/resolve-framework.sh
. "${REPO_ROOT}/scripts/common/resolve-framework.sh"
armada_require_supported_framework "$FRAMEWORK"
if [ "$LOGINS" -eq 0 ] && { [ "$FROM_REF" != "v1.5.0" ] || [ "$FRAMEWORK" != "net10.0" ] || [ "$KEEP" -ne 0 ]; }; then
    echo "ERROR: --from-ref, --framework and --keep apply only with --logins (run with -h for usage)" >&2
    exit 2
fi

# ---------------------------------------------------------------------------------------------------------------
# --logins: E2E.SplitModeRuntimeLogins (archive/MULTIPLE_HARNESS_LOGINS_PLAN.md ML-13.4, gate A7). Real Admiral and Harbor
# processes on loopback, each with its own data directory, HOME and random ports, and a fake `codex` on PATH that
# records the environment it was started with (no vendor account is ever used).
# ---------------------------------------------------------------------------------------------------------------

LOG_PREFIX="[e2e-split-logins]"
LOGINS_PASS=0
LOGINS_FAIL=0
LOGINS_SUMMARY=()
LOGINS_PIDS=()

say() { echo "${LOG_PREFIX} $*"; }
pass() { LOGINS_PASS=$((LOGINS_PASS + 1)); LOGINS_SUMMARY+=("PASS  $1"); say "PASS: $1"; }
fail() { LOGINS_FAIL=$((LOGINS_FAIL + 1)); LOGINS_SUMMARY+=("FAIL  $1"); say "FAIL: $1" >&2; }
check() { local name="$1"; shift; if "$@"; then pass "$name"; else fail "$name"; fi; }

free_port() { python3 -c 'import socket; s = socket.socket(); s.bind(("127.0.0.1", 0)); print(s.getsockname()[1]); s.close()'; }

# api <base> <key> <method> <path> [json]: prints the body; the HTTP status goes to $API_STATUS_FILE. A personal token
# (2.0) is sent as a bearer token, and the API key of an older Admiral as X-Api-Key.
api() {
    local base="$1" key="$2" method="$3" path="$4" body="${5:-}"
    local out status auth="X-Api-Key: ${key}"
    case "$key" in armada_*) auth="Authorization: Bearer ${key}" ;; esac
    out="$(mktemp "${WORK}/api.XXXXXX")"
    if [ -n "$body" ]; then
        status="$(curl -s -o "$out" -w '%{http_code}' -X "$method" -H "$auth" -H 'Content-Type: application/json' --data "$body" "${base}${path}" || true)"
    else
        status="$(curl -s -o "$out" -w '%{http_code}' -X "$method" -H "$auth" "${base}${path}" || true)"
    fi
    echo "$status" > "${WORK}/api.status"
    cat "$out"
    rm -f "$out"
}
api_status() { cat "${WORK}/api.status"; }

# person <base> <path> <json>: POST as the signed-in, elevated administrator of a 2.0 Admiral; prints the body.
person() {
    curl -sf -X POST -H "X-Token: ${ADMIRAL_SESSION}" -H "X-Armada-Elevation: ${ADMIRAL_ELEVATION}" \
        -H 'Content-Type: application/json' --data "$3" "${1}${2}"
}

# sign_in <base> <password>: signs in and elevates (ADMIRAL_SESSION, ADMIRAL_ELEVATION), then creates the personal token
# that api uses (ADMIRAL_KEY).
sign_in() {
    ADMIRAL_ELEVATION=""
    ADMIRAL_SESSION="$(curl -sf -X POST -H 'Content-Type: application/json' \
        --data "{\"TenantId\":\"default\",\"Email\":\"admin@armada\",\"Password\":\"${2}\"}" "${1}/api/v1/authenticate" | jq -r '.Token // empty')"
    ADMIRAL_ELEVATION="$(person "$1" /api/v1/account/elevate "{\"Password\":\"${2}\"}" | jq -r '.Elevation // empty')"
    ADMIRAL_KEY="$(person "$1" /api/v1/credentials '{"Name":"e2e"}' | jq -r '.BearerToken // empty')"
    [ -n "$ADMIRAL_KEY" ]
}

# harbor_key <base> <harbor id>: prints a credential for that Harbor; an older Admiral takes its API key for it.
harbor_key() {
    case "$ADMIRAL_KEY" in
        armada_*) person "$1" /api/v1/credentials/harbor "{\"Name\":\"${2}\",\"HarborId\":\"${2}\"}" | jq -r '.BearerToken // empty' ;;
        *) echo "$ADMIRAL_KEY" ;;
    esac
}

# make_fake <dir> <tag> <log>: a fake Codex CLI. `login status` (after any -c options) reports a ChatGPT sign-in and
# `--version` a version; every other call (a mission's `exec`) appends one line (tag, CODEX_HOME, working directory,
# arguments) to <log> and exits 0.
make_fake() {
    local dir="$1" tag="$2" log="$3"
    mkdir -p "$dir"
    cat > "${dir}/codex" <<FAKE
#!/bin/sh
# Fake Codex CLI for e2e-split-mode.sh --logins. It never contacts a vendor.
case "\$1" in --version|-V) echo "codex-cli 0.99.0"; exit 0 ;; esac
prev=""
for a in "\$@"; do
  if [ "\$prev" = "login" ] && [ "\$a" = "status" ]; then echo "Logged in using ChatGPT"; exit 0; fi
  prev="\$a"
done
case " \$* " in *" login "*) echo "fake codex: no sign-in here"; exit 0 ;; esac
printf 'tag=%s codex_home=%s cwd=%s args=%s\n' "${tag}" "\${CODEX_HOME:-<unset>}" "\$PWD" "\$*" >> "${log}"
cat >/dev/null 2>&1 || true
echo '{"type":"thread.started"}'
exit 0
FAKE
    chmod +x "${dir}/codex"
}

# The PATH every process gets: the fake first, then only system directories, dotnet and git. The user's own
# ~/.local/bin (where a real codex lives) is never on it, and HOME points into the work directory.
base_path() {
    local p="/usr/bin:/bin:/usr/sbin:/sbin"
    local d
    for tool in dotnet git; do
        d="$(dirname "$(command -v "$tool")")"
        case ":${p}:" in *":${d}:"*) ;; *) p="${p}:${d}" ;; esac
    done
    echo "$p"
}

build_side() {
    local label="$1" src="$2" out="$3"
    say "Building ${label} Admiral and Harbor (${FRAMEWORK})..."
    ( cd "$src" && dotnet build src/Armada.Server -c Release -f "$FRAMEWORK" -p:TargetFramework="$FRAMEWORK" -p:TargetFrameworks="$FRAMEWORK" -o "${out}/server" --nologo -v q ) \
        > "${WORK}/build-${label}-server.log" 2>&1 || { tail -30 "${WORK}/build-${label}-server.log" >&2; return 1; }
    ( cd "$src" && dotnet build src/Armada.Harbor -c Release -f "$FRAMEWORK" -p:TargetFramework="$FRAMEWORK" -p:TargetFrameworks="$FRAMEWORK" -o "${out}/harbor" --nologo -v q ) \
        > "${WORK}/build-${label}-harbor.log" 2>&1 || { tail -30 "${WORK}/build-${label}-harbor.log" >&2; return 1; }
}

# start_admiral <name> <bin>: sets ADMIRAL_URL, ADMIRAL_KEY, ADMIRAL_PID, ADMIRAL_FAKE_LOG.
start_admiral() {
    local name="$1" bin="$2"
    local dir="${WORK}/${name}"
    mkdir -p "${dir}/data" "${dir}/home" "${dir}/fake"
    local rest mcp
    rest="$(free_port)"; mcp="$(free_port)"
    # The current Admiral has no API key: it gets a first password, and the script signs in. The older one has a key.
    ADMIRAL_KEY="" ADMIRAL_SESSION="" ADMIRAL_ELEVATION=""
    local password="E2e-Logins-${RANDOM}${RANDOM}-Pw1" key_line=""
    if [ "$bin" != "${WORK}/bin-current" ]; then
        ADMIRAL_KEY="e2e-${name}-key-${RANDOM}${RANDOM}"
        key_line="\"apiKey\": \"${ADMIRAL_KEY}\","
    fi
    ADMIRAL_URL="http://127.0.0.1:${rest}"
    ADMIRAL_FAKE_LOG="${dir}/fake-codex.log"
    : > "$ADMIRAL_FAKE_LOG"
    make_fake "${dir}/fake" "admiral-host" "$ADMIRAL_FAKE_LOG"
    cat > "${dir}/data/settings.json" <<JSON
{
  "dataDirectory": "${dir}/data",
  "logDirectory": "${dir}/data/logs",
  "docksDirectory": "${dir}/data/docks",
  "reposDirectory": "${dir}/data/repos",
  "admiralPort": ${rest},
  "mcpPort": ${mcp},
  ${key_line}
  "webSocketEnabled": true,
  "rest": { "hostname": "127.0.0.1" },
  "harbor": { "advertisedMcpBaseUrl": "http://127.0.0.1:${mcp}/mcp" },
  "syslogServers": [],
  "database": { "type": "Sqlite", "filename": "${dir}/data/armada.db" },
  "telemetry": { "enabled": false, "prometheusEnabled": false },
  "weathertop": { "enabled": false }
}
JSON
    ( cd "${dir}" && exec env -i HOME="${dir}/home" USER="${USER:-e2e}" TMPDIR="${dir}/home" PATH="${dir}/fake:$(base_path)" \
        ARMADA_DATA_DIR="${dir}/data" ARMADA_INITIAL_ADMIN_PASSWORD="$password" DOTNET_CLI_HOME="${dir}/home" DOTNET_NOLOGO=1 \
        dotnet "${bin}/server/Armada.Server.dll" ) > "${dir}/admiral.out" 2>&1 &
    ADMIRAL_PID=$!
    LOGINS_PIDS+=("$ADMIRAL_PID")
    for _ in $(seq 1 90); do
        if curl -sf -o /dev/null "${ADMIRAL_URL}/api/v1/status/health"; then
            say "${name} Admiral up at ${ADMIRAL_URL} (pid ${ADMIRAL_PID})"
            [ -n "$ADMIRAL_KEY" ] || sign_in "$ADMIRAL_URL" "$password" || { say "ERROR: signing in failed" >&2; return 1; }
            return 0
        fi
        if ! kill -0 "$ADMIRAL_PID" 2>/dev/null; then tail -30 "${dir}/admiral.out" >&2; return 1; fi
        sleep 1
    done
    tail -30 "${dir}/admiral.out" >&2
    return 1
}

# start_harbor <name> <bin> <admiral url>: sets HARBOR_PID, HARBOR_FAKE_LOG, HARBOR_HOME_DIR.
start_harbor() {
    local name="$1" bin="$2" url="$3" id="hbr_${1//-/_}" key
    local dir="${WORK}/${name}"
    key="$(harbor_key "$url" "$id")"
    mkdir -p "${dir}/harbor-home" "${dir}/home" "${dir}/fake"
    HARBOR_HOME_DIR="${dir}/harbor-home"
    HARBOR_FAKE_LOG="${dir}/fake-codex.log"
    : > "$HARBOR_FAKE_LOG"
    make_fake "${dir}/fake" "${name}" "$HARBOR_FAKE_LOG"
    local link="${url/http:/ws:}/v1.0/harbor/connect"
    cat > "${HARBOR_HOME_DIR}/settings.json" <<JSON
{
  "ServerLinkUrl": "${link}",
  "DashboardUrl": "${url}/dashboard",
  "Name": "${name}",
  "HarborId": "${id}",
  "AccessKey": "${key}",
  "HeartbeatIntervalMs": 2000,
  "MaxConcurrentJobs": 4,
  "DocksDirectory": "${HARBOR_HOME_DIR}/docks",
  "ReposDirectory": "${HARBOR_HOME_DIR}/repos"
}
JSON
    local path="${dir}/fake:$(base_path)"
    # Fail closed: the PATH Harbor will compute (its login shell first) must resolve codex to the fake.
    local resolved
    resolved="$(env -i HOME="${dir}/home" PATH="$path" /bin/sh -c 'command -v codex' 2>/dev/null || true)"
    if [ "$resolved" != "${dir}/fake/codex" ]; then
        say "ERROR: codex resolves to '${resolved}', not the fake; refusing to start a Harbor." >&2
        return 1
    fi
    if [ -x /bin/zsh ]; then
        resolved="$(env -i HOME="${dir}/home" PATH="$path" /bin/zsh -l -c 'command -v codex' 2>/dev/null || true)"
        if [ -n "$resolved" ] && [ "$resolved" != "${dir}/fake/codex" ]; then
            say "ERROR: a login shell resolves codex to '${resolved}', not the fake; refusing to start a Harbor." >&2
            return 1
        fi
    fi
    ( cd "${dir}" && exec env -i HOME="${dir}/home" USER="${USER:-e2e}" TMPDIR="${dir}/home" SHELL=/bin/sh PATH="$path" \
        ARMADA_HARBOR_HOME="${HARBOR_HOME_DIR}" DOTNET_CLI_HOME="${dir}/home" DOTNET_NOLOGO=1 \
        dotnet "${bin}/harbor/Armada.Harbor.dll" --headless ) > "${dir}/harbor.out" 2>&1 &
    HARBOR_PID=$!
    LOGINS_PIDS+=("$HARBOR_PID")
    say "${name} Harbor started (pid ${HARBOR_PID})"
}

stop_pid() {
    local pid="$1"
    [ -n "$pid" ] || return 0
    if kill -0 "$pid" 2>/dev/null; then
        kill -TERM "$pid" 2>/dev/null || true
        for _ in $(seq 1 20); do kill -0 "$pid" 2>/dev/null || return 0; sleep 0.5; done
        kill -KILL "$pid" 2>/dev/null || true
    fi
}

# wait_harbor <url> <key> <name>: prints the Harbor JSON once it is connected.
wait_harbor() {
    local url="$1" key="$2" name="$3" json
    for _ in $(seq 1 60); do
        json="$(api "$url" "$key" POST /api/v1/harbors/enumerate '{"MaxResults":100}' | jq -c --arg n "$name" '[.Objects[]? | select(.Name == $n)][0] // empty' 2>/dev/null || true)"
        if [ -n "$json" ] && [ "$(echo "$json" | jq -r '.ConnectionStatus')" = "Connected" ]; then echo "$json"; return 0; fi
        sleep 1
    done
    return 1
}

# make_vessel <url> <key> <name>: a vessel on a local bare repository; prints its id.
make_vessel() {
    local url="$1" key="$2" name="$3"
    local origin="${WORK}/${name}.git"
    if [ ! -d "$origin" ]; then
        local seed="${WORK}/${name}-seed"
        git init -q -b main "$seed"
        echo "# e2e" > "${seed}/README.md"
        git -C "$seed" -c user.email=e2e@example.com -c user.name=e2e add README.md
        git -C "$seed" -c user.email=e2e@example.com -c user.name=e2e commit -q -m init
        git clone -q --bare "$seed" "$origin"
    fi
    api "$url" "$key" POST /api/v1/vessels "{\"Name\":\"${name}\",\"RepoUrl\":\"${origin}\",\"DefaultBranch\":\"main\"}" | jq -r '.Id // empty'
}

# wait_fake <log> <pattern> [seconds]: true once a line of the fake's log matches.
wait_fake() {
    local log="$1" pattern="$2" seconds="${3:-90}"
    for _ in $(seq 1 "$seconds"); do
        if grep -q -- "$pattern" "$log" 2>/dev/null; then return 0; fi
        sleep 1
    done
    return 1
}

# wait_blocker <url> <key> <mission> <reason>: prints the mission's assignment blocker once it has that reason.
wait_blocker() {
    local url="$1" key="$2" mission="$3" reason="$4" json
    for _ in $(seq 1 60); do
        json="$(api "$url" "$key" GET "/api/v1/missions/${mission}" | jq -c '.AssignmentBlocker // empty' 2>/dev/null || true)"
        if [ -n "$json" ] && [ "$(echo "$json" | jq -r '.Reason')" = "$reason" ]; then echo "$json"; return 0; fi
        sleep 1
    done
    echo "$json"
    return 1
}

run_logins_mode() {
    command -v git >/dev/null 2>&1 || { echo "${LOG_PREFIX} ERROR: git was not found on PATH." >&2; exit 1; }
    command -v dotnet >/dev/null 2>&1 || { echo "${LOG_PREFIX} ERROR: dotnet was not found on PATH." >&2; exit 1; }
    command -v curl >/dev/null 2>&1 || { echo "${LOG_PREFIX} ERROR: curl was not found on PATH." >&2; exit 1; }
    command -v jq >/dev/null 2>&1 || { echo "${LOG_PREFIX} ERROR: jq was not found on PATH." >&2; exit 1; }
    command -v python3 >/dev/null 2>&1 || { echo "${LOG_PREFIX} ERROR: python3 was not found on PATH." >&2; exit 1; }

    local resolved short
    resolved="$(git -C "$REPO_ROOT" rev-parse --verify "${FROM_REF}^{commit}" 2>/dev/null)" || { echo "${LOG_PREFIX} ERROR: unknown git ref: ${FROM_REF}" >&2; exit 2; }
    short="$(git -C "$REPO_ROOT" rev-parse --short "$resolved")"

    WORK="$(mktemp -d)"
    logins_cleanup() {
        local pid
        for pid in "${LOGINS_PIDS[@]:-}"; do stop_pid "$pid"; done
        if [ "$KEEP" -eq 1 ]; then echo "${LOG_PREFIX} Work directory kept: ${WORK}"; else rm -rf "$WORK" 2>/dev/null || true; fi
    }
    trap logins_cleanup EXIT INT TERM

    say "Current: $(git -C "$REPO_ROOT" rev-parse --short HEAD); older side: ${FROM_REF} (${short}); work: ${WORK}"
    mkdir -p "${WORK}/src-old"
    git -C "$REPO_ROOT" archive "$resolved" | tar -x -C "${WORK}/src-old" || { echo "${LOG_PREFIX} ERROR: git archive failed" >&2; exit 1; }
    build_side current "$REPO_ROOT" "${WORK}/bin-current" || exit 1
    build_side old "${WORK}/src-old" "${WORK}/bin-old" || exit 1
    local cur="${WORK}/bin-current" old="${WORK}/bin-old"

    # ---- Case 1: current Admiral, current Harbor, a login on the Harbor ----
    say "Case 1: current Admiral + current Harbor with a Harbor login"
    start_admiral admiral-a "$cur" || { fail "case1: Admiral starts"; return; }
    local url1="$ADMIRAL_URL" key1="$ADMIRAL_KEY" admiral1_pid="$ADMIRAL_PID" admiral1_fake="$ADMIRAL_FAKE_LOG"
    start_harbor harbor-new-a "$cur" "$url1" || { fail "case1: Harbor starts"; return; }
    local harbor1_pid="$HARBOR_PID" harbor1_fake="$HARBOR_FAKE_LOG" harbor1_home="$HARBOR_HOME_DIR"
    local h1 h1id
    h1="$(wait_harbor "$url1" "$key1" harbor-new-a || true)"
    h1id="$(echo "$h1" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case1: current Harbor connects" test -n "$h1id"
    check "case1: current Harbor advertises runtime-logins" test "$(echo "$h1" | jq -r '[.Capabilities[]? | select(.Name == "runtime-logins" and .Available == true)] | length' 2>/dev/null)" = "1"
    check "case1: current Harbor needs no update" test "$(echo "$h1" | jq -r '.UpdateRecommended' 2>/dev/null)" = "false"

    local login1 login1id login1dir
    login1="$(api "$url1" "$key1" POST /api/v1/runtime-logins "{\"Name\":\"e2e-codex-harbor\",\"Runtime\":\"Codex\",\"HarborId\":\"${h1id}\",\"Mode\":\"ConfigDirectory\"}")"
    login1id="$(echo "$login1" | jq -r '.Id // empty' 2>/dev/null || true)"
    login1dir="$(echo "$login1" | jq -r '.ConfigDirectory // empty' 2>/dev/null || true)"
    check "case1: login created on the Harbor (HTTP $(api_status))" test -n "$login1id"
    check "case1: a new managed login has no directory until sign-in" test -z "$login1dir"
    # Sign-in assigns the managed directory on the Harbor (<ARMADA_HARBOR_HOME>/logins/<id>) and returns the command
    # to run there; the fake CLI needs no actual sign-in.
    local signin
    signin="$(api "$url1" "$key1" GET "/api/v1/runtime-logins/${login1id}/sign-in")"
    say "  sign-in on the Harbor: HTTP $(api_status): $(echo "$signin" | jq -r '[.Commands[]?.Command] | join(" | ")' 2>/dev/null)"
    login1dir="$(api "$url1" "$key1" GET "/api/v1/runtime-logins/${login1id}" | jq -r '.ConfigDirectory // empty' 2>/dev/null || true)"
    say "  login ${login1id} directory ${login1dir}"
    check "case1: the Harbor chose the login directory under its own home" test "${login1dir#"${harbor1_home}"}" != "$login1dir"
    # Showing the sign-in writes nothing on the host; the operator runs the command. Do its first step here (the
    # directory, owner-only); the fake CLI then reports a ChatGPT sign-in for it.
    case "$login1dir" in "${harbor1_home}"/*) (umask 077 && mkdir -p "$login1dir") ;; esac
    local verified
    verified="$(api "$url1" "$key1" POST "/api/v1/runtime-logins/${login1id}/verify" '{}' | jq -r '.Status // empty' 2>/dev/null || true)"
    say "  verify on the Harbor: ${verified:-<none>} (HTTP $(api_status))"
    check "case1: the Harbor verifies its login with the fake CLI" test "$verified" = "SignedIn"
    local discovered
    discovered="$(api "$url1" "$key1" GET "/api/v1/runtime-logins/discover?harborId=${h1id}" | jq -r '.HarborId // empty' 2>/dev/null || true)"
    check "case1: the Harbor answers login discovery (HTTP $(api_status))" test "$discovered" = "$h1id"

    local bad bad_status
    bad="$(api "$url1" "$key1" POST /api/v1/captains "{\"Name\":\"e2e-admiral-host-codex\",\"Runtime\":\"Codex\",\"LoginId\":\"${login1id}\"}")"
    bad_status="$(api_status)"
    say "  binding an Admiral-host captain to the Harbor login: HTTP ${bad_status}: $(echo "$bad" | jq -r '.Message // empty' 2>/dev/null)"
    check "case1: a captain on another host cannot bind the Harbor login" test "$bad_status" = "400"

    local cap1 cap1id vessel1 mission1
    cap1="$(api "$url1" "$key1" POST /api/v1/captains "{\"Name\":\"e2e-harbor-codex\",\"Runtime\":\"Codex\",\"UsageCaptureHarborId\":\"${h1id}\",\"LoginId\":\"${login1id}\"}")"
    cap1id="$(echo "$cap1" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case1: captain on the Harbor bound to the Harbor login (HTTP $(api_status))" test -n "$cap1id"
    vessel1="$(make_vessel "$url1" "$key1" e2e-vessel-a)"
    mission1="$(api "$url1" "$key1" POST /api/v1/missions "{\"Title\":\"e2e login mission\",\"Description\":\"Fake harness run.\",\"VesselId\":\"${vessel1}\",\"CaptainTarget\":{\"Kind\":\"Captain\",\"CaptainId\":\"${cap1id}\",\"Strict\":true}}" | jq -r '.MissionId // .Id // empty' 2>/dev/null || true)"
    say "  mission ${mission1} on vessel ${vessel1}"
    check "case1: the bound captain's mission runs on the Harbor as the login (CODEX_HOME=${login1dir})" wait_fake "$harbor1_fake" "codex_home=${login1dir} .*args=.*exec"
    check "case1: nothing ran on the Admiral host" test ! -s "$admiral1_fake"

    # ---- Case 2: current Admiral, older Harbor ----
    say "Case 2: current Admiral + ${FROM_REF} Harbor"
    stop_pid "$harbor1_pid"
    start_harbor harbor-old-b "$old" "$url1" || { fail "case2: older Harbor starts"; return; }
    local harbor2_pid="$HARBOR_PID" harbor2_fake="$HARBOR_FAKE_LOG"
    local h2 h2id
    h2="$(wait_harbor "$url1" "$key1" harbor-old-b || true)"
    h2id="$(echo "$h2" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case2: older Harbor connects to the current Admiral" test -n "$h2id"
    check "case2: older Harbor does not advertise runtime-logins" test "$(echo "$h2" | jq -r '[.Capabilities[]? | select(.Name == "runtime-logins" and .Available == true)] | length' 2>/dev/null)" = "0"
    check "case2: the Admiral recommends updating it (MissingCapabilities has runtime-logins)" test "$(echo "$h2" | jq -r '[.MissingCapabilities[]? | select(. == "runtime-logins")] | length' 2>/dev/null)" = "1"

    local login2 login2id login2_status login2_msg
    login2="$(api "$url1" "$key1" POST /api/v1/runtime-logins "{\"Name\":\"e2e-codex-old-harbor\",\"Runtime\":\"Codex\",\"HarborId\":\"${h2id}\",\"Mode\":\"ConfigDirectory\",\"ConfigDirectory\":\"~/.armada/logins/e2e-old\"}")"
    login2_status="$(api_status)"
    login2id="$(echo "$login2" | jq -r '.Id // empty' 2>/dev/null || true)"
    login2_msg="$(echo "$login2" | jq -r '.Message // .StatusDetail // empty' 2>/dev/null || true)"
    say "  login on the older Harbor: HTTP ${login2_status} ${login2id} ${login2_msg}"
    if [ -n "$login2id" ]; then
        local v2 v2msg
        v2="$(api "$url1" "$key1" POST "/api/v1/runtime-logins/${login2id}/verify" '{}')"
        v2msg="$(echo "$v2" | jq -r '.StatusDetail // .Message // empty' 2>/dev/null || true)"
        say "  verify on the older Harbor: HTTP $(api_status) $(echo "$v2" | jq -r '.Status // empty' 2>/dev/null): ${v2msg}"
        check "case2: verifying a login on the older Harbor says to update it" sh -c 'case "$1" in *"runtime logins"*update*|*"runtime-logins"*) exit 0 ;; *) exit 1 ;; esac' _ "$v2msg"
        local cap2 cap2id vessel2 mission2 blocker
        cap2="$(api "$url1" "$key1" POST /api/v1/captains "{\"Name\":\"e2e-old-harbor-bound\",\"Runtime\":\"Codex\",\"UsageCaptureHarborId\":\"${h2id}\",\"LoginId\":\"${login2id}\"}")"
        cap2id="$(echo "$cap2" | jq -r '.Id // empty' 2>/dev/null || true)"
        check "case2: captain on the older Harbor bound to a login (HTTP $(api_status))" test -n "$cap2id"
        vessel2="$(make_vessel "$url1" "$key1" e2e-vessel-b)"
        mission2="$(api "$url1" "$key1" POST /api/v1/missions "{\"Title\":\"e2e held mission\",\"Description\":\"Must wait for a Harbor update.\",\"VesselId\":\"${vessel2}\",\"CaptainTarget\":{\"Kind\":\"Captain\",\"CaptainId\":\"${cap2id}\",\"Strict\":true}}" | jq -r '.MissionId // .Id // empty' 2>/dev/null || true)"
        blocker="$(wait_blocker "$url1" "$key1" "$mission2" HarborLacksRuntimeLogins || true)"
        say "  blocker: $(echo "$blocker" | jq -r '.Summary // empty' 2>/dev/null)"
        check "case2: the bound captain's mission is held with HarborLacksRuntimeLogins" test "$(echo "$blocker" | jq -r '.Reason // empty' 2>/dev/null)" = "HarborLacksRuntimeLogins"
        check "case2: the hold message names the capability and says to update the Harbor" sh -c 'case "$1" in *runtime-logins*) exit 0 ;; *) exit 1 ;; esac' _ "$(echo "$blocker" | jq -r '[.Summary, (.Advice[]? | tostring)] | join(" ")' 2>/dev/null)"
        check "case2: the held mission never launched on the older Harbor" test ! -s "$harbor2_fake"
        api "$url1" "$key1" DELETE "/api/v1/missions/${mission2}" >/dev/null
        api "$url1" "$key1" DELETE "/api/v1/captains/${cap2id}" >/dev/null
    else
        check "case2: the Admiral refuses a login on the older Harbor with a clear message" sh -c 'case "$1" in *"runtime logins"*|*runtime-logins*) exit 0 ;; *) exit 1 ;; esac' _ "$login2_msg"
    fi
    local cap2u cap2uid vessel2u mission2u
    cap2u="$(api "$url1" "$key1" POST /api/v1/captains "{\"Name\":\"e2e-old-harbor-default\",\"Runtime\":\"Codex\",\"UsageCaptureHarborId\":\"${h2id}\"}")"
    cap2uid="$(echo "$cap2u" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case2: captain with no login on the older Harbor (HTTP $(api_status))" test -n "$cap2uid"
    vessel2u="$(make_vessel "$url1" "$key1" e2e-vessel-c)"
    mission2u="$(api "$url1" "$key1" POST /api/v1/missions "{\"Title\":\"e2e default login mission\",\"Description\":\"Fake harness run.\",\"VesselId\":\"${vessel2u}\",\"CaptainTarget\":{\"Kind\":\"Captain\",\"CaptainId\":\"${cap2uid}\",\"Strict\":true}}" | jq -r '.MissionId // .Id // empty' 2>/dev/null || true)"
    say "  mission ${mission2u}"
    check "case2: a captain with no login still runs on the older Harbor, as the host default" wait_fake "$harbor2_fake" "codex_home=<unset> .*args=.*exec"
    check "case2: nothing ran on the Admiral host" test ! -s "$admiral1_fake"
    stop_pid "$harbor2_pid"
    stop_pid "$admiral1_pid"

    # ---- Case 3: older Admiral, current Harbor ----
    say "Case 3: ${FROM_REF} Admiral + current Harbor"
    start_admiral admiral-old-c "$old" || { fail "case3: older Admiral starts"; return; }
    local url3="$ADMIRAL_URL" key3="$ADMIRAL_KEY" admiral3_fake="$ADMIRAL_FAKE_LOG"
    start_harbor harbor-new-c "$cur" "$url3" || { fail "case3: current Harbor starts"; return; }
    local harbor3_fake="$HARBOR_FAKE_LOG" harbor3_dir="${WORK}/harbor-new-c"
    local h3 h3id
    h3="$(wait_harbor "$url3" "$key3" harbor-new-c || true)"
    h3id="$(echo "$h3" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case3: current Harbor connects to the older Admiral" test -n "$h3id"
    say "  capabilities the older Admiral recorded: $(echo "$h3" | jq -r '[.Capabilities[]?.Name] | join(",")' 2>/dev/null)"
    local cap3 cap3id vessel3 mission3
    cap3="$(api "$url3" "$key3" POST /api/v1/captains "{\"Name\":\"e2e-new-harbor-on-old-admiral\",\"Runtime\":\"Codex\"}")"
    cap3id="$(echo "$cap3" | jq -r '.Id // empty' 2>/dev/null || true)"
    check "case3: captain created on the older Admiral (HTTP $(api_status))" test -n "$cap3id"
    vessel3="$(make_vessel "$url3" "$key3" e2e-vessel-d)"
    mission3="$(api "$url3" "$key3" POST /api/v1/missions "{\"Title\":\"e2e old admiral mission\",\"Description\":\"Fake harness run.\",\"VesselId\":\"${vessel3}\",\"RequestedCaptainId\":\"${cap3id}\"}" | jq -r '.MissionId // .Id // empty' 2>/dev/null || true)"
    say "  mission ${mission3}"
    check "case3: the older Admiral's mission runs on the current Harbor with no login" wait_fake "$harbor3_fake" "codex_home=<unset> .*args=.*exec"
    check "case3: nothing ran on the Admiral host" test ! -s "$admiral3_fake"
    check "case3: the Harbor log shows no protocol error" sh -c '[ -f "$1" ] && ! grep -qi -e "unknown message" -e "protocol error" -e "handshake refused" "$1"' _ "$(ls "${HARBOR_HOME_DIR}"/logs/harbor.log* 2>/dev/null | head -1)"
}

logins_report() {
    echo ""
    echo "================ E2E.SplitModeRuntimeLogins SUMMARY ================"
    for line in "${LOGINS_SUMMARY[@]:-}"; do echo "  $line"; done
    echo "  Passed: ${LOGINS_PASS}  Failed: ${LOGINS_FAIL}"
    echo "===================================================================="
    if [ "$LOGINS_FAIL" -ne 0 ] || [ "$LOGINS_PASS" -eq 0 ]; then echo "RESULT: SPLIT-MODE LOGINS FAILED"; return 1; fi
    echo "RESULT: SPLIT-MODE LOGINS OK"
}

if [ "$LOGINS" -eq 1 ]; then
    run_logins_mode
    logins_report
    exit $?
fi

IMAGE_TAG="armada-server:e2e-split"
CONTAINER_NAME="armada-e2e-split"
HEALTH_URL="http://127.0.0.1:7890/api/v1/status/health"
MCP_URL="http://127.0.0.1:7891/mcp"
ADMIN_PASSWORD="${ARMADA_INITIAL_ADMIN_PASSWORD:-E2e-Split-${RANDOM}${RANDOM}-Pw1}"

if ! command -v docker >/dev/null 2>&1; then
    echo "[e2e-split] ERROR: docker is not installed or not on PATH." >&2
    exit 1
fi
if ! docker info >/dev/null 2>&1; then
    echo "[e2e-split] ERROR: the Docker engine is not reachable. Start Docker and try again." >&2
    exit 1
fi
if ! command -v curl >/dev/null 2>&1; then
    echo "[e2e-split] ERROR: curl is not installed or not on PATH." >&2
    exit 1
fi

cleanup() {
    if [ "${ARMADA_E2E_KEEP:-0}" = "1" ]; then
        echo "[e2e-split] ARMADA_E2E_KEEP=1 -- leaving container '${CONTAINER_NAME}' running for manual Harbor attach."
        return
    fi
    echo "[e2e-split] Tearing down ephemeral container..."
    docker rm -f "${CONTAINER_NAME}" >/dev/null 2>&1 || true
}
trap cleanup EXIT INT TERM

echo "[e2e-split] Building server image (${IMAGE_TAG})..."
docker build -t "${IMAGE_TAG}" -f "${REPO_ROOT}/src/Armada.Server/Dockerfile" "${REPO_ROOT}"

# Remove any leftover container from a prior aborted run.
docker rm -f "${CONTAINER_NAME}" >/dev/null 2>&1 || true

echo "[e2e-split] Booting ephemeral Admiral (split mode)..."
docker run -d --rm \
    --name "${CONTAINER_NAME}" \
    -p 7890:7890 -p 7891:7891 -p 9464:9464 \
    -e "ARMADA_INITIAL_ADMIN_PASSWORD=${ADMIN_PASSWORD}" \
    -v "${REPO_ROOT}/docker/armada/armada.split.json:/app/data/settings.json:ro" \
    "${IMAGE_TAG}" >/dev/null

echo "[e2e-split] Waiting for Admiral health at ${HEALTH_URL}..."
HEALTHY=0
for _ in $(seq 1 60); do
    # Capture first: under pipefail, grep -q exiting early can fail the docker ps side of a pipe.
    RUNNING_NAMES="$(docker ps --format '{{.Names}}' 2>/dev/null || true)"
    if ! printf '%s\n' "$RUNNING_NAMES" | awk -v n="${CONTAINER_NAME}" '$0 == n { found = 1 } END { exit !found }'; then
        echo "[e2e-split] ERROR: container exited before becoming healthy. Logs:" >&2
        docker logs "${CONTAINER_NAME}" 2>&1 | tail -40 >&2 || true
        exit 1
    fi
    if curl -sf -o /dev/null "${HEALTH_URL}"; then
        HEALTHY=1
        break
    fi
    sleep 1
done

if [ "${HEALTHY}" -ne 1 ]; then
    echo "[e2e-split] ERROR: Admiral did not become healthy within 60s. Logs:" >&2
    docker logs "${CONTAINER_NAME}" 2>&1 | tail -40 >&2 || true
    exit 1
fi
echo "[e2e-split] PASS: containerized Admiral is healthy."

# The MCP port must accept connections so a host Harbor's captains can call home. An unauthenticated
# probe is expected to be rejected at the JSON-RPC layer (not connection-refused); either a response or a
# well-formed error means the port is served.
echo "[e2e-split] Probing MCP endpoint at ${MCP_URL}..."
MCP_STATUS="$(curl -s -o /dev/null -w '%{http_code}' "${MCP_URL}" 2>/dev/null || true)"
if [ -n "$MCP_STATUS" ] && [ "$MCP_STATUS" != "000" ]; then
    echo "[e2e-split] PASS: MCP endpoint is reachable from the host."
else
    echo "[e2e-split] WARNING: MCP endpoint did not answer; a host Harbor's captains could not call home." >&2
fi

echo "[e2e-split] Split-mode ephemeral smoke test complete."
echo "[e2e-split] Next (manual): sign in with 'armada login', run 'armada token create --kind harbor --harbor <its id>',"
echo "[e2e-split] start the Harbor app on the host with its link URL set to"
echo "[e2e-split] ws://127.0.0.1:7890/v1.0/harbor/connect and that credential as its AccessKey, and dispatch a"
echo "[e2e-split] captain. Re-run with ARMADA_E2E_KEEP=1 to keep the Admiral up for that step."
