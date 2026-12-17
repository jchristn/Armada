#!/usr/bin/env bash
# Regenerate the generated part of the Python client (sdk/python) from the OpenAPI document of a throwaway in-process
# Admiral (temp data directory, random free ports; never ~/.armada), or check that the committed code is current.
# WSL 2 version: uses the Linux dotnet and python3 in this distro; the work is in scripts/common/generate-python-sdk.sh.
#
# Usage: scripts/wsl2/generate-python-sdk.sh [--check] [--no-build] [--document <file>]
#   --check            change nothing; fail when the committed code differs
#   --no-build         use src/Test.Automated as it was last built
#   --document <file>  generate from this OpenAPI document, start no Admiral
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
die() { echo "ERROR: $*" >&2; exit 1; }
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }

# shellcheck disable=SC2034 # read by _wsl-common.sh
WSL_FLAVOR=wsl2
# shellcheck source=_wsl-common.sh
. "$SCRIPT_DIR/_wsl-common.sh"
# The helper's own errors get the same "ERROR:" prefix as every other Armada script.
wsl_die() { die "$@"; }
wsl_require
wsl_sanitize_path
wsl_check_repo "$REPO_ROOT"
case "${1:-}" in -h|--help) usage; exit 0 ;; esac

exec "$REPO_ROOT/scripts/common/generate-python-sdk.sh" "$@"
