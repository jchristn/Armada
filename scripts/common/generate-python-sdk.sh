#!/usr/bin/env bash
# =====================================================================
# generate-python-sdk.sh -- regenerate the generated part of the Python
# client (sdk/python/armada_client: api/, models/ and types.py) from the
# OpenAPI document of the Admiral in this checkout. Run it after a route,
# or a type that a route takes or returns, changed.
#
# Boots a throwaway in-process Admiral (temp data directory, random free
# ports; never ~/.armada) through src/Test.Automated. The pinned generator is
# installed into sdk/python/.venv (git-ignored), which needs the package index
# once. Needs the .NET SDK and Python 3.11 or later.
#
# Usage:
#   generate-python-sdk.sh [--check] [--no-build] [--document <file>]
#
#   --check            change nothing; fail when the committed code differs
#   --no-build         use src/Test.Automated as it was last built
#   --document <file>  generate from this OpenAPI document, start no Admiral
#
# Both forms fail when a route would get no method, or an untyped one.
# ARMADA_PYTHON names the Python to use (default: the first one that fits).
# =====================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
die() { echo "ERROR: $*" >&2; exit 1; }
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
case "${1:-}" in -h|--help) usage; exit 0 ;; esac

ARGS=("$@")
while [ $# -gt 0 ]; do
    case "$1" in
        --check|--no-build) shift ;;
        --document)
            [ -n "${2:-}" ] || { echo "ERROR: --document needs a file" >&2; exit 2; }
            shift 2
            ;;
        *)
            echo "ERROR: unknown argument $1 (run with -h for usage)" >&2
            exit 2
            ;;
    esac
done

PYTHON=""
for candidate in ${ARMADA_PYTHON:+"$ARMADA_PYTHON"} python3 python3.14 python3.13 python3.12 python3.11; do
    if "$candidate" -c 'import sys; sys.exit(sys.version_info < (3, 11))' >/dev/null 2>&1; then
        PYTHON="$candidate"
        break
    fi
done
[ -n "$PYTHON" ] || die "Python 3.11 or later was not found. Install it, or name it in ARMADA_PYTHON."
command -v dotnet >/dev/null 2>&1 || die "dotnet was not found on PATH. Install the .NET SDK: https://dotnet.microsoft.com/download"

exec "$PYTHON" "$REPO_ROOT/sdk/python/generator/generate.py" ${ARGS[@]+"${ARGS[@]}"}
