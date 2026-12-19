#!/usr/bin/env bash
# =============================================================================
#  start.sh - run the Armada hosted platform on minikube.
#
#  Starts (or reuses) the minikube profile "armada" with the ingress addon,
#  builds the Armada images into minikube from this checkout, creates the
#  Secrets from minikube/secrets.yaml, applies the minikube overlay and waits
#  for the rollout. Safe to run again: it applies changes and restarts nothing
#  that did not change.
#
#  Usage:   ./start.sh [--load | --skip-images]
#    --load         load images already built in the local Docker daemon
#                   (minikube image load) instead of building them in minikube
#    --skip-images  use the images already in minikube
#
#  Environment: MINIKUBE_PROFILE (armada), MINIKUBE_MEMORY (6144),
#               MINIKUBE_CPUS (4), MINIKUBE_CNI (calico; enforces NetworkPolicy)
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"
PROFILE="${MINIKUBE_PROFILE:-armada}"
MEMORY="${MINIKUBE_MEMORY:-6144}"
CPUS="${MINIKUBE_CPUS:-4}"
CNI="${MINIKUBE_CNI:-calico}"
IMAGES="build"

for arg in "$@"; do
  case "$arg" in
    --load) IMAGES="load" ;;
    --skip-images) IMAGES="skip" ;;
    -h|--help) sed -n '2,20p' "$0"; exit 0 ;;
    *) echo "Unknown argument: $arg (see --help)"; exit 1 ;;
  esac
done

for tool in minikube kubectl; do
  if ! command -v "$tool" >/dev/null 2>&1; then
    echo "$tool is not on PATH."
    exit 1
  fi
done

# The release tag pinned in the base manifests (for example v2.0.0).
TAG="$(grep -m1 -o 'jchristn77/armada-server:v[^[:space:]]*' "${REPO_ROOT}/k8s/admiral/statefulset.yaml" | cut -d: -f2)"

SECRETS_FILE="${SCRIPT_DIR}/secrets.yaml"
if [ ! -f "$SECRETS_FILE" ]; then
  cp "${SCRIPT_DIR}/secrets.example.yaml" "$SECRETS_FILE"
  echo "Created ${SECRETS_FILE} from secrets.example.yaml."
  echo "Replace the REPLACE_ME values (at least the admin password, the master key and the proxy password), then run start.sh again."
  exit 1
fi
if grep -Eq '^[[:space:]]*(ARMADA_INITIAL_ADMIN_PASSWORD|ARMADA_MASTER_KEY|ARMADA_PROXY_PASSWORD):[[:space:]]*REPLACE_ME' "$SECRETS_FILE"; then
  echo "${SECRETS_FILE} still has a placeholder admin password, master key or proxy password. Replace it, then run start.sh again."
  exit 1
fi

echo "[1/5] Starting minikube profile ${PROFILE}..."
if minikube -p "$PROFILE" status >/dev/null 2>&1; then
  echo "      already running"
else
  minikube start -p "$PROFILE" --memory="$MEMORY" --cpus="$CPUS" --cni="$CNI"
fi
minikube -p "$PROFILE" addons enable ingress

echo "[2/5] Images (${IMAGES}, tag ${TAG})..."
build_or_load() {
  local name="$1" dockerfile="$2"
  local image="jchristn77/${name}:${TAG}"
  if [ "$IMAGES" = "skip" ]; then
    return 0
  fi
  if [ "$IMAGES" = "load" ]; then
    echo "      loading ${image}"
    minikube -p "$PROFILE" image load "$image"
    return 0
  fi
  if [ ! -f "${REPO_ROOT}/${dockerfile}" ]; then
    echo "      WARNING: ${dockerfile} not found; ${image} was not built (its pods will not start)."
    return 0
  fi
  echo "      building ${image}"
  (cd "$REPO_ROOT" && minikube -p "$PROFILE" image build -t "$image" -f "$dockerfile" .)
}
build_or_load armada-server src/Armada.Server/Dockerfile
build_or_load armada-dashboard src/Armada.Dashboard/Dockerfile
build_or_load armada-proxy src/Armada.Proxy/Dockerfile
build_or_load armada-onboarding src/Armada.Onboarding/Dockerfile

echo "[3/5] Namespace and Secrets..."
kubectl --context "$PROFILE" apply -f "${REPO_ROOT}/k8s/namespace.yaml"
kubectl --context "$PROFILE" apply -f "$SECRETS_FILE"

echo "[4/5] Applying the minikube overlay..."
kubectl --context "$PROFILE" apply -k "$SCRIPT_DIR"

echo "[5/5] Waiting for the rollout..."
kubectl --context "$PROFILE" -n armada rollout status statefulset/armada-admiral --timeout=600s
for d in armada-dashboard armada-proxy armada-onboarding; do
  if ! kubectl --context "$PROFILE" -n armada rollout status "deployment/${d}" --timeout=180s; then
    echo "WARNING: ${d} is not ready yet (kubectl -n armada describe deployment ${d})."
  fi
done

echo
"${SCRIPT_DIR}/urls.sh"
