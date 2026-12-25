#!/usr/bin/env bash
# =====================================================================
# set-release-date.sh -- put the day of the tag on the release headings of
# CHANGELOG.md and src/Armada.VSCode/CHANGELOG.md.
#
# Changes "## v<version> (unreleased)" in CHANGELOG.md and
# "## <version> (unreleased)" in src/Armada.VSCode/CHANGELOG.md to the date,
# and nothing else. Refuses, and changes neither file, unless each file has
# that heading exactly once. Run it on the maintainer's word, on the day of
# the tag, then commit the two files.
#
# Usage:
#   set-release-date.sh <version> [<yyyy-mm-dd>]
#
# The date defaults to today (local time). Example: set-release-date.sh 2.0.0
# =====================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
case "${1:-}" in -h|--help) usage; exit 0 ;; "") usage >&2; exit 2 ;; esac

VERSION="$1"
DAY="${2:-$(date +%Y-%m-%d)}"
[[ "$VERSION" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "ERROR: version must look like 2.0.0, not $VERSION" >&2; exit 2; }
[[ "$DAY" =~ ^[0-9]{4}-[0-9]{2}-[0-9]{2}$ ]] || { echo "ERROR: date must look like 2026-12-31, not $DAY" >&2; exit 2; }

ROOT_FILE="$REPO_ROOT/CHANGELOG.md"
VSCODE_FILE="$REPO_ROOT/src/Armada.VSCode/CHANGELOG.md"
ROOT_HEADING="## v$VERSION (unreleased)"
VSCODE_HEADING="## $VERSION (unreleased)"

count() { grep -cxF "$2" "$1" || true; }
for pair in "$ROOT_FILE|$ROOT_HEADING" "$VSCODE_FILE|$VSCODE_HEADING"; do
    file="${pair%%|*}"
    heading="${pair#*|}"
    n="$(count "$file" "$heading")"
    [ "$n" = "1" ] || { echo "FAIL: ${file#"$REPO_ROOT"/} has \"$heading\" $n times, not once; nothing changed" >&2; exit 1; }
done

set_day() {
    local file="$1" heading="$2" dated="$3" tmp
    tmp="$(mktemp)"
    awk -v h="$heading" -v d="$dated" '$0 == h { print d; next } { print }' "$file" > "$tmp"
    cat "$tmp" > "$file"
    rm -f "$tmp"
}
set_day "$ROOT_FILE" "$ROOT_HEADING" "## v$VERSION ($DAY)"
set_day "$VSCODE_FILE" "$VSCODE_HEADING" "## $VERSION ($DAY)"
echo "PASS CHANGELOG.md: ## v$VERSION ($DAY)"
echo "PASS src/Armada.VSCode/CHANGELOG.md: ## $VERSION ($DAY)"
