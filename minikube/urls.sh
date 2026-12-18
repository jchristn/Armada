#!/usr/bin/env bash
# =============================================================================
#  urls.sh - print the URLs of Armada running in minikube, the hosts-file line
#  they need, and the Harbor and mobile app settings.
#
#  Usage:   ./urls.sh
#  Environment: MINIKUBE_PROFILE (armada)
# =============================================================================
set -euo pipefail

PROFILE="${MINIKUBE_PROFILE:-armada}"
case "${1:-}" in
  "") ;;
  -h|--help) sed -n '2,9p' "$0"; exit 0 ;;
  *) echo "Unknown argument: $1 (see --help)"; exit 1 ;;
esac

if ! IP="$(minikube -p "$PROFILE" ip 2>/dev/null)"; then
  IP="<minikube ip>"
fi
HOSTS="admiral.armada.test mcp.armada.test dashboard.armada.test proxy.armada.test portal.armada.test"

cat <<TEXT
Hosts file (/etc/hosts) line:
  ${IP} ${HOSTS}
  With the docker driver on macOS or Windows the node IP is not reachable: run
  "minikube -p ${PROFILE} tunnel" in another terminal and use 127.0.0.1 instead.

Admiral (REST, dashboard)  http://admiral.armada.test/dashboard
Admiral MCP                http://mcp.armada.test/mcp
Standalone dashboard       http://dashboard.armada.test/dashboard/
Onboarding portal          http://portal.armada.test/
Proxy                      http://proxy.armada.test/

Harbor on this machine:
  ServerLinkUrl  ws://admiral.armada.test/v1.0/harbor/connect
  AccessKey      from: armada token create --kind harbor --harbor HARBOR_ID

Without ingress, forward the ports instead (then use 127.0.0.1:7890 and 127.0.0.1:7891):
  kubectl --context ${PROFILE} -n armada port-forward svc/armada-admiral 7890:7890 7891:7891
Mobile app on a phone on the same network: add --address 0.0.0.0 to that command and use
  http://<this machine's LAN address>:7890 as the server URL.
TEXT
