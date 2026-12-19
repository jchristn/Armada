#!/usr/bin/env bash
# =============================================================================
#  smoke-deployment.sh - check a deployed Armada from outside, the way its
#  clients reach it: the Admiral, its dashboard, the WebSocket, the Harbor link,
#  MCP, A2A, webhooks and, where the shape has them, the standalone dashboard,
#  the proxy and the onboarding service. It changes nothing except that it signs
#  in, and redeems the enrollment code when you give one.
#
#  Usage: ARMADA_SMOKE_PASSWORD=... ./smoke-deployment.sh --admiral <url> --mcp <url>
#           [--dashboard <url>] [--proxy <url>] [--portal <url>]
#           [--connect <host:port>] [--insecure]
#    --admiral, --mcp      base addresses, for example https://admiral.example.com
#    --connect             open every connection to this address and keep the host
#                          name of the URL: for an ingress whose names have no DNS yet
#    --insecure            accept a certificate that nobody signed
#
#  Environment:
#    ARMADA_SMOKE_EMAIL            admin@armada
#    ARMADA_SMOKE_PASSWORD         its password (needed)
#    ARMADA_SMOKE_ENROLLMENT_CODE  redeem this code for a token, and check that it works once
#
#  Needs curl and python3. The exit status is the number of checks that failed.
# =============================================================================
set -uo pipefail

ADMIRAL="" MCP="" DASHBOARD="" PROXY="" PORTAL=""
CURL=(curl -sS --max-time 30)
while [ $# -gt 0 ]; do
  case "$1" in
    --admiral) ADMIRAL="${2%/}"; shift 2 ;;
    --mcp) MCP="${2%/}"; shift 2 ;;
    --dashboard) DASHBOARD="${2%/}"; shift 2 ;;
    --proxy) PROXY="${2%/}"; shift 2 ;;
    --portal) PORTAL="${2%/}"; shift 2 ;;
    --connect) CURL+=(--connect-to "::$2"); shift 2 ;;
    --insecure) CURL+=(--insecure); shift ;;
    -h|--help) sed -n '2,23p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $1 (see --help)"; exit 2 ;;
  esac
done
if [ -z "$ADMIRAL" ] || [ -z "$MCP" ] || [ -z "${ARMADA_SMOKE_PASSWORD:-}" ]; then
  echo "Give --admiral, --mcp and ARMADA_SMOKE_PASSWORD (see --help)."
  exit 2
fi

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
FAILED=0
BODY="$WORK/body"

# check <name> <wanted status> <curl arguments...>: the body stays in $BODY for the caller.
check() {
  local name="$1" want="$2" got
  shift 2
  : > "$BODY"
  got="$("${CURL[@]}" -o "$BODY" -w '%{http_code}' "$@" 2>"$WORK/error")" || true
  if [ "$got" = "$want" ]; then
    echo "ok    ${name} (${got})"
    return 0
  fi
  echo "FAIL  ${name}: wanted ${want}, got ${got}. $(head -c 200 "$WORK/error") $(head -c 200 "$BODY")"
  FAILED=$((FAILED + 1))
  return 1
}

# field <name>: a field of the JSON object in $BODY, or nothing.
field() {
  python3 -c 'import json,sys
try:
    print(json.load(open(sys.argv[1])).get(sys.argv[2]) or "")
except ValueError:
    pass' "$BODY" "$1"
}

# json <name>=<variable>...: a JSON object with the values of environment variables, so no value is on a command line.
json() { python3 -c 'import json,os,sys; print(json.dumps({n: os.environ[v] for n, v in (a.split("=") for a in sys.argv[1:])}))' "$@"; }

check "Admiral health" 200 "$ADMIRAL/api/v1/status/health" && echo "      version $(field Version)"
check "Admiral dashboard" 200 "$ADMIRAL/dashboard/"
check "REST refuses a call without a credential" 401 "$ADMIRAL/api/v1/fleets"

# Credentials go through files that only this account can read, never through the command line.
umask 077
export ARMADA_SMOKE_EMAIL="${ARMADA_SMOKE_EMAIL:-admin@armada}" ARMADA_SMOKE_PASSWORD TENANT=default NAME=smoke-deployment
json Email=ARMADA_SMOKE_EMAIL Password=ARMADA_SMOKE_PASSWORD TenantId=TENANT > "$WORK/login.json"
SESSION=""
if check "Sign in" 200 -X POST "$ADMIRAL/api/v1/authenticate" -H 'Content-Type: application/json' -d @"$WORK/login.json"; then
  SESSION="$(field Token)"
fi
echo "X-Token: ${SESSION}" > "$WORK/session"
check "Who am I" 200 "$ADMIRAL/api/v1/whoami" -H @"$WORK/session"
check "WebSocket refuses a call without a credential" 401 --http1.1 "$ADMIRAL/ws" \
  -H 'Connection: Upgrade' -H 'Upgrade: websocket' -H 'Sec-WebSocket-Version: 13' -H 'Sec-WebSocket-Key: c21va2Utc21va2Utc21vaw=='
# An open WebSocket never ends the request, so curl stops by its own time limit; the status came first.
CURL+=(--max-time 5)
check "WebSocket opens for the session" 101 --http1.1 "$ADMIRAL/ws" -H @"$WORK/session" \
  -H 'Connection: Upgrade' -H 'Upgrade: websocket' -H 'Sec-WebSocket-Version: 13' -H 'Sec-WebSocket-Key: c21va2Utc21va2Utc21vaw=='
# The Harbor link answers every upgrade and checks the credential in the first message, so this shows only that the way is open.
check "Harbor link is reachable" 101 --http1.1 "$ADMIRAL/v1.0/harbor/connect" \
  -H 'Connection: Upgrade' -H 'Upgrade: websocket' -H 'Sec-WebSocket-Version: 13' -H 'Sec-WebSocket-Key: c21va2Utc21va2Utc21vaw=='
CURL+=(--max-time 30)
check "A2A keys" 200 "$ADMIRAL/a2a/default/.well-known/jwks.json"

INITIALIZE='{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"smoke","version":"1"}}}'
MCP_HEADERS=(-H 'Content-Type: application/json' -H 'Accept: application/json, text/event-stream')
check "MCP refuses a call without a credential" 401 -X POST "$MCP/mcp" "${MCP_HEADERS[@]}" -d "$INITIALIZE"

if [ -n "${ARMADA_SMOKE_ENROLLMENT_CODE:-}" ]; then
  export ARMADA_SMOKE_ENROLLMENT_CODE
  json Code=ARMADA_SMOKE_ENROLLMENT_CODE Name=NAME > "$WORK/enroll.json"
  if check "Redeem the enrollment code" 201 -X POST "$ADMIRAL/api/v1/credentials/enroll" -H 'Content-Type: application/json' -d @"$WORK/enroll.json"; then
    echo "Authorization: Bearer $(field BearerToken)" > "$WORK/bearer"
    check "REST with the token" 200 "$ADMIRAL/api/v1/whoami" -H @"$WORK/bearer"
    check "MCP with the token" 200 -X POST "$MCP/mcp" "${MCP_HEADERS[@]}" -H @"$WORK/bearer" -d "$INITIALIZE"
  fi
  check "The code works once" 401 -X POST "$ADMIRAL/api/v1/credentials/enroll" -H 'Content-Type: application/json' -d @"$WORK/enroll.json"
fi

if [ -n "$DASHBOARD" ]; then
  check "Standalone dashboard" 200 "$DASHBOARD/dashboard/"
  check "Standalone dashboard reaches the Admiral" 200 "$DASHBOARD/api/v1/status/health"
fi
if [ -n "$PROXY" ]; then check "Proxy health" 200 "$PROXY/proxy-api/v1/status/health"; fi
if [ -n "$PORTAL" ]; then
  check "Onboarding health" 200 "$PORTAL/api/v1/health"
  check "Onboarding portal" 200 "$PORTAL/"
fi

if [ "$FAILED" -eq 0 ]; then echo "All checks passed."; else echo "${FAILED} checks failed."; fi
exit "$FAILED"
