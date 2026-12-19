#!/usr/bin/env bash
# =============================================================================
#  upgrade.sh - move the Armada hosted platform on k3s to another release.
#
#  Backs up first (backup.sh), changes the image tags in k3s/kustomization.yaml,
#  applies the overlay and waits. The Admiral stops before its replacement
#  starts (one replica, always); the new Admiral copies its SQLite database
#  under /app/data/backups and then runs the schema migrations at startup.
#
#  Usage:   ./upgrade.sh <version> [--skip-backup]
#  Example: ./upgrade.sh v2.0.1
#  Environment: ARMADA_ADMIN_TOKEN (passed to backup.sh)
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
. "${SCRIPT_DIR}/common.sh"

VERSION=""
BACKUP="true"
for arg in "$@"; do
  case "$arg" in
    --skip-backup) BACKUP="false" ;;
    -h|--help) sed -n '2,14p' "$0"; exit 0 ;;
    -*) echo "Unknown argument: $arg (see --help)"; exit 1 ;;
    *) VERSION="$arg" ;;
  esac
done
if [ -z "$VERSION" ]; then
  echo "Usage: upgrade.sh <version> [--skip-backup]"
  exit 1
fi
case "$VERSION" in
  v*) ;;
  *) VERSION="v${VERSION}" ;;
esac
if ! printf '%s' "$VERSION" | grep -Eq '^v[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.]+)?$'; then
  echo "Not a release version: ${VERSION} (expected for example v2.0.1)"
  exit 1
fi

if ! kc -n armada get secret armada-admiral-master-key >/dev/null 2>&1; then
  echo "The Secret armada-admiral-master-key is missing, and the Admiral of 2.0.0 and later does not start without it."
  echo "Add it to secrets.yaml from secrets.example.yaml, run kubectl apply -f secrets.yaml, and run upgrade.sh again."
  exit 1
fi

if [ "$BACKUP" = "true" ]; then
  echo "[1/3] Backing up..."
  "${SCRIPT_DIR}/backup.sh"
else
  echo "[1/3] Backup skipped"
fi

echo "[2/3] Image tags -> ${VERSION}..."
KUSTOMIZATION="${SCRIPT_DIR}/kustomization.yaml"
sed -i.bak -E "/name: jchristn77\/armada-/{n;s/newTag: .*/newTag: ${VERSION}/;}" "$KUSTOMIZATION"
rm -f "${KUSTOMIZATION}.bak"
grep -n "newTag:" "$KUSTOMIZATION"

echo "[3/3] Applying and waiting (migrations run at Admiral startup)..."
kc apply -k "$SCRIPT_DIR"
kc -n armada rollout status statefulset/armada-admiral --timeout=1800s
for d in armada-dashboard armada-proxy armada-onboarding; do
  kc -n armada rollout status "deployment/${d}" --timeout=600s
done
echo "Upgraded to ${VERSION}. Commit the change to k3s/kustomization.yaml in your copy."
