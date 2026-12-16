#!/usr/bin/env bash
# =============================================================================
#  install.sh - install (or re-apply) the Armada hosted platform on k3s.
#
#  Applies the Traefik timeouts for long-lived connections (traefik-config.yaml),
#  creates the namespace and the Secrets from k3s/secrets.yaml, applies the k3s
#  overlay and waits for the rollout. Run it again after editing the overlay.
#
#  Usage:   ./install.sh [--skip-traefik-config]
#    --skip-traefik-config  leave the cluster's Traefik settings alone
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
# shellcheck source=common.sh
. "${SCRIPT_DIR}/common.sh"

TRAEFIK_CONFIG="true"
for arg in "$@"; do
  case "$arg" in
    --skip-traefik-config) TRAEFIK_CONFIG="false" ;;
    -h|--help) sed -n '2,11p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $arg (see --help)"; exit 1 ;;
  esac
done

SECRETS_FILE="${SCRIPT_DIR}/secrets.yaml"
if [ ! -f "$SECRETS_FILE" ]; then
  echo "${SECRETS_FILE} not found. Copy secrets.example.yaml to secrets.yaml, replace the REPLACE_ME values, and run"
  echo "install.sh again."
  exit 1
fi
# Everything but the Admiral token (which needs a running Admiral) and the optional payment keys must be set.
if grep -E '^[[:space:]]*[A-Z_]+:[[:space:]]*.*REPLACE_ME' "$SECRETS_FILE" \
    | grep -Ev 'ARMADA_ONBOARDING_ADMIRAL_TOKEN|ARMADA_ONBOARDING_PAYMENT_' >/dev/null; then
  echo "${SECRETS_FILE} still has REPLACE_ME placeholders:"
  grep -nE '^[[:space:]]*[A-Z_]+:[[:space:]]*.*REPLACE_ME' "$SECRETS_FILE" \
    | grep -Ev 'ARMADA_ONBOARDING_ADMIRAL_TOKEN|ARMADA_ONBOARDING_PAYMENT_' | cut -d: -f1,2
  exit 1
fi

if [ "$TRAEFIK_CONFIG" = "true" ]; then
  echo "[1/4] Traefik timeouts for long-lived connections..."
  kc apply -f "${SCRIPT_DIR}/traefik-config.yaml"
else
  echo "[1/4] Traefik settings left alone"
fi

echo "[2/4] Namespace and Secrets..."
kc apply -f "${REPO_ROOT}/k8s/namespace.yaml"
kc apply -f "$SECRETS_FILE"

echo "[3/4] Applying the k3s overlay..."
kc apply -k "$SCRIPT_DIR"

echo "[4/4] Waiting for the rollout..."
kc -n armada rollout status statefulset/armada-onboarding-db --timeout=300s
kc -n armada rollout status statefulset/armada-admiral --timeout=900s
for d in armada-dashboard armada-proxy armada-onboarding; do
  if ! kc -n armada rollout status "deployment/${d}" --timeout=300s; then
    echo "WARNING: ${d} is not ready yet (kubectl -n armada describe deployment ${d})."
  fi
done

if grep -Eq '^[[:space:]]*ARMADA_ONBOARDING_ADMIRAL_TOKEN:[[:space:]]*REPLACE_ME' "$SECRETS_FILE"; then
  echo
  echo "Next: create the onboarding service's sysadmin token on the Admiral, put it in"
  echo "ARMADA_ONBOARDING_ADMIRAL_TOKEN in secrets.yaml, and run install.sh again (k3s/README.md)."
fi
echo "Done."
