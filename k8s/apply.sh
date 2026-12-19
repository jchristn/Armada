#!/usr/bin/env bash
# =============================================================================
#  apply.sh - apply the Armada hosted platform base (or an overlay of it) to the
#  current kubectl context and wait for the rollout.
#
#  Creates the namespace and the Secrets from secrets.yaml (copy
#  secrets.example.yaml and replace every REPLACE_ME value), then applies the
#  kustomization. For minikube and k3s use their own scripts instead.
#
#  Usage:   ./apply.sh [kustomization-directory]
#  Default: this directory (k8s/)
#  Example: ./apply.sh ../my-overlay
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TARGET="${1:-$SCRIPT_DIR}"
case "$TARGET" in
  -h|--help) sed -n '2,13p' "$0"; exit 0 ;;
esac

if ! command -v kubectl >/dev/null 2>&1; then
  echo "kubectl is not on PATH."
  exit 1
fi

SECRETS_FILE="${SCRIPT_DIR}/secrets.yaml"
if [ ! -f "$SECRETS_FILE" ]; then
  echo "${SECRETS_FILE} not found. Copy secrets.example.yaml to secrets.yaml and replace the REPLACE_ME values."
  exit 1
fi
if grep -Eq '^[[:space:]]*(ARMADA_INITIAL_ADMIN_PASSWORD|ARMADA_MASTER_KEY|ARMADA_PROXY_PASSWORD):[[:space:]]*REPLACE_ME' "$SECRETS_FILE"; then
  echo "${SECRETS_FILE} still has a placeholder admin password, master key or proxy password."
  exit 1
fi

echo "Context: $(kubectl config current-context)"
kubectl apply -f "${SCRIPT_DIR}/namespace.yaml"
kubectl apply -f "$SECRETS_FILE"
kubectl apply -k "$TARGET"

kubectl -n armada rollout status statefulset/armada-admiral --timeout=900s
for d in armada-dashboard armada-proxy armada-onboarding; do
  if ! kubectl -n armada rollout status "deployment/${d}" --timeout=300s; then
    echo "WARNING: ${d} is not ready yet (kubectl -n armada describe deployment ${d})."
  fi
done
echo "Done."
