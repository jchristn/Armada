#!/usr/bin/env bash
# =============================================================================
#  update.sh - pull the Armada images named in a compose file and recreate the stack.
#
#  Non-destructive: named volumes and the bind-mounted db/ and logs/ folders are
#  preserved. For a destructive reset use docker/armada/factory/reset.sh.
#
#  Usage:   ./update.sh [compose-file]
#  Default: docker/armada/compose.yaml
#  Example: ./update.sh armada/compose.split.yaml
#           ./update.sh proxy/compose.yaml
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
COMPOSE_FILE="${1:-armada/compose.yaml}"
case "$COMPOSE_FILE" in
  /*) ;;
  *) COMPOSE_FILE="${SCRIPT_DIR}/${COMPOSE_FILE}" ;;
esac

if [ ! -f "$COMPOSE_FILE" ]; then
  echo "Compose file not found: $COMPOSE_FILE"
  exit 1
fi

echo "========================================"
echo " Armada Update"
echo " Compose file: $COMPOSE_FILE"
echo "========================================"

# The Admiral's compose files mount the vault's master key from here (from 2.0.0). Without the file the stack does not start.
KEY_FILE="${ARMADA_MASTER_KEY_FILE:-$(dirname "$COMPOSE_FILE")/secrets/master.key}"
if grep -q "armada-master-key" "$COMPOSE_FILE" && [ ! -f "$KEY_FILE" ]; then
  echo
  echo "Creating the master key $KEY_FILE. Keep a copy of it, apart from the backups of db/."
  # The folder is closed to other accounts; the file itself must be readable by the container's user (UID 1654).
  mkdir -p "$(dirname "$KEY_FILE")"
  chmod 700 "$(dirname "$KEY_FILE")"
  (umask 022; head -c 32 /dev/urandom | base64 > "$KEY_FILE")
fi

echo
echo "[1/4] Pulling the images named in the compose file..."
# The compose files pin release tags (for example jchristn77/armada-server:v2.1.0); edit the tags to move
# to another release before running this.
docker compose -f "$COMPOSE_FILE" pull

echo
echo "[2/4] Stopping the stack (volumes are preserved)..."
# Never pass --timeout to "down": each container has its own stop time (stop_grace_period in the compose file), stored when
# it was created. An Admiral container from before that setting has none and would be killed after Docker's 10 seconds, so
# it is stopped here first, with the same 120 seconds.
for SERVICE in armada-server armada-demo; do
  for CONTAINER in $(docker compose -f "$COMPOSE_FILE" ps -q "$SERVICE" 2>/dev/null || true); do
    if [ "$(docker inspect -f '{{if not .Config.StopTimeout}}unset{{end}}' "$CONTAINER")" = "unset" ]; then
      docker stop -t 120 "$CONTAINER"
    fi
  done
done
docker compose -f "$COMPOSE_FILE" down

echo
echo "[3/4] Starting the stack..."
docker compose -f "$COMPOSE_FILE" up -d

echo
echo "[4/4] Container status:"
docker ps -a

echo
echo "Update complete."
