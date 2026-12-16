#!/usr/bin/env bash
# Shared by install.sh, upgrade.sh and backup.sh: picks kubectl (or "k3s kubectl" on a k3s node without a
# separate kubectl). Not meant to be run on its own.

if command -v kubectl >/dev/null 2>&1; then
  KUBECTL=(kubectl)
elif command -v k3s >/dev/null 2>&1; then
  KUBECTL=(k3s kubectl)
else
  echo "Neither kubectl nor k3s is on PATH."
  exit 1
fi

kc() {
  "${KUBECTL[@]}" "$@"
}
