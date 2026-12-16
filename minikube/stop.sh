#!/usr/bin/env bash
# =============================================================================
#  stop.sh - stop the minikube profile that runs Armada. Data is kept; start.sh
#  brings it back.
#
#  Usage:   ./stop.sh
#  Environment: MINIKUBE_PROFILE (armada)
# =============================================================================
set -euo pipefail

PROFILE="${MINIKUBE_PROFILE:-armada}"
case "${1:-}" in
  "") ;;
  -h|--help) sed -n '2,8p' "$0"; exit 0 ;;
  *) echo "Unknown argument: $1 (see --help)"; exit 1 ;;
esac

minikube -p "$PROFILE" stop
