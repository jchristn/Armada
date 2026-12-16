#!/usr/bin/env bash
# =============================================================================
#  reset.sh - delete the armada namespace in minikube, with its volumes: the
#  Admiral database, the onboarding database, logs and docks. Destructive.
#
#  Usage:   ./reset.sh [--yes] [--delete-cluster]
#    --yes             do not ask for confirmation
#    --delete-cluster  also delete the whole minikube profile
#  Environment: MINIKUBE_PROFILE (armada)
# =============================================================================
set -euo pipefail

PROFILE="${MINIKUBE_PROFILE:-armada}"
YES="false"
DELETE_CLUSTER="false"
for arg in "$@"; do
  case "$arg" in
    --yes) YES="true" ;;
    --delete-cluster) DELETE_CLUSTER="true" ;;
    -h|--help) sed -n '2,11p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $arg (see --help)"; exit 1 ;;
  esac
done

if [ "$YES" != "true" ]; then
  read -r -p "Delete the armada namespace and all its data in minikube profile ${PROFILE}? Type yes: " answer
  if [ "$answer" != "yes" ]; then
    echo "Cancelled."
    exit 1
  fi
fi

kubectl --context "$PROFILE" delete namespace armada --ignore-not-found --wait=true
echo "Namespace armada deleted with its volumes. Run start.sh to start fresh."

if [ "$DELETE_CLUSTER" = "true" ]; then
  minikube delete -p "$PROFILE"
fi
