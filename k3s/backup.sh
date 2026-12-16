#!/usr/bin/env bash
# =============================================================================
#  backup.sh - back up the Armada hosted platform on k3s to a local folder.
#
#  Admiral on SQLite: with ARMADA_ADMIN_TOKEN set (an admin bearer token), the
#    Admiral's own consistent backup (GET /api/v1/backup: database snapshot and
#    settings.json); otherwise a tar of /app/data/db and settings.json copied
#    from the live volume (the -wal file is included, but prefer the token).
#  Admiral on PostgreSQL (armada-admiral-db): pg_dump.
#  Onboarding on PostgreSQL (armada-onboarding-db): pg_dump; on SQLite: a tar
#    of its /app/data.
#
#  Backups contain password hashes and settings: store them as secrets.
#
#  Usage:   ./backup.sh [output-directory]
#  Default: ./backups/<UTC timestamp>
#  Environment: ARMADA_ADMIN_TOKEN
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=common.sh
. "${SCRIPT_DIR}/common.sh"

case "${1:-}" in
  -h|--help) sed -n '2,20p' "$0"; exit 0 ;;
esac
OUT="${1:-${SCRIPT_DIR}/backups/$(date -u +%Y%m%dT%H%M%SZ)}"
mkdir -p "$OUT"
chmod 700 "$OUT"

pod_exists() {
  kc -n armada get pod "$1" >/dev/null 2>&1
}

echo "Backing up to ${OUT}"

if pod_exists armada-admiral-db-0; then
  echo "- Admiral database (pg_dump)"
  kc -n armada exec armada-admiral-db-0 -- pg_dump -U armada -d armada -Fc > "${OUT}/admiral.pgdump"
fi

if [ -n "${ARMADA_ADMIN_TOKEN:-}" ]; then
  echo "- Admiral backup (GET /api/v1/backup)"
  # The token goes over stdin so it never appears in a process list.
  printf '%s\n' "$ARMADA_ADMIN_TOKEN" | kc -n armada exec -i armada-admiral-0 -c admiral -- \
    sh -c 'read -r T; curl -fsS -H "Authorization: Bearer $T" http://127.0.0.1:7890/api/v1/backup' \
    > "${OUT}/admiral-backup.zip"
elif ! pod_exists armada-admiral-db-0; then
  echo "- Admiral data (tar of the live volume; set ARMADA_ADMIN_TOKEN for a consistent snapshot)"
  kc -n armada exec armada-admiral-0 -c admiral -- tar -C /app/data -czf - db settings.json > "${OUT}/admiral-data.tgz"
fi

if pod_exists armada-onboarding-db-0; then
  echo "- Onboarding database (pg_dump)"
  kc -n armada exec armada-onboarding-db-0 -- pg_dump -U onboarding -d onboarding -Fc > "${OUT}/onboarding.pgdump"
else
  POD="$(kc -n armada get pod -l app.kubernetes.io/name=armada-onboarding -o jsonpath='{.items[0].metadata.name}')"
  echo "- Onboarding data (tar of ${POD}:/app/data)"
  kc -n armada exec "$POD" -- tar -C /app/data -czf - . > "${OUT}/onboarding-data.tgz"
fi

ls -l "$OUT"
echo "Done."
