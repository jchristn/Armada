#!/bin/bash
set -e

# Work relative to this script (docker/armada/factory) so it is safe to run from any directory.
cd "$(dirname "${BASH_SOURCE[0]}")"

echo "========================================"
echo " Armada Factory Reset"
echo "========================================"
echo ""
echo "This will delete local SQLite database files, log files and the stored files of the Admiral."
echo "Configuration (armada.json) and the master key (secrets/) will be preserved."
echo "If docker/armada/armada.json points at an external database,"
echo "that external database will NOT be modified by this script."
echo ""
read -p "Type 'RESET' to confirm: " confirm
if [ "$confirm" != "RESET" ]; then
    echo "Cancelled."
    exit 1
fi
echo ""

echo "[1/3] Stopping containers..."
pushd .. >/dev/null
docker compose down
popd >/dev/null
# Artifacts, scratch workspaces, docks and repository clones belong to the database that goes.
docker volume rm "${COMPOSE_PROJECT_NAME:-armada}_admiral-data" >/dev/null 2>&1 || true
echo ""

echo "[2/3] Deleting local database files..."
if [ -d "../db" ]; then
    rm -f ../db/*
    echo "  Local database files deleted."
else
    echo "  No database directory found."
fi
echo ""

echo "[3/3] Deleting log files..."
if [ -d "../logs" ]; then
    rm -f ../logs/*
    echo "  Log files deleted."
else
    echo "  No logs directory found."
fi
echo ""

echo "========================================"
echo " Factory reset complete."
echo " Run 'cd docker/armada && docker compose up -d' to restart."
echo "========================================"
