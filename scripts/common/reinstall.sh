#!/usr/bin/env bash
# Uninstall the armada CLI (Armada global tool) when it is installed, then build, redeploy the dashboard
# and install it again from this checkout. Succeeds when the armada CLI was not installed. Fails while an Armada
# server is running (stop it with stop-armada-server.sh first).
#
# Usage: reinstall.sh [<framework> | -f <framework> | --framework <framework>] [-k|--insecure]
#   <framework>  net10.0 (default, or ARMADA_TARGET_FRAMEWORK; the only supported framework)
#   --insecure   also -k, --no-strict-ssl, --ignore-cert-errors: skip TLS certificate checks for npm/Node only
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# The per-OS directory named in messages; the scripts/linux and scripts/macos wrappers set it.
OS_DIR="${ARMADA_SCRIPT_OS:-$([ "$(uname -s)" = Darwin ] && echo macos || echo linux)}"
die() { echo "ERROR: $*" >&2; exit 1; }
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
case "${1:-}" in -h|--help) usage; exit 0 ;; esac

# shellcheck source=scripts/common/resolve-framework.sh
source "${SCRIPT_DIR}/resolve-framework.sh"
armada_resolve_framework "$@"
armada_reject_unexpected_args "$@"

# On Linux, install the system packages the armada CLI and its terminal UI needs when they are missing (ICU for .NET, xclip for the TUI's clipboard);
# INSTALL_SYSTEM_PACKAGES=0 only reports them. Nothing is installed before the arguments are checked.
if [ "$(uname -s)" = Linux ]; then
    # shellcheck source=scripts/common/native-libs.sh
    . "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/native-libs.sh"
    native_install_deps "Armada" icu clipboard
fi

command -v dotnet >/dev/null 2>&1 || die "dotnet was not found on PATH. Install the .NET SDK: https://dotnet.microsoft.com/download"
# Native-library checks (ICU, Avalonia, clipboard); they do nothing where there is no ldconfig (macOS).
# shellcheck source=scripts/common/native-libs.sh
. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/native-libs.sh"
native_check_icu

# The ids of the armada CLI global tool that are installed: Armada (2.0.0 on), and ArmadaAI, ArmadaAI.Helm and Armada.Helm (earlier builds).
installed_tool_ids() {
    dotnet tool list --global 2>/dev/null | awk 'tolower($1) == "armada" { print "Armada" } tolower($1) == "armadaai" { print "ArmadaAI" } tolower($1) == "armadaai.helm" { print "ArmadaAI.Helm" } tolower($1) == "armada.helm" { print "Armada.Helm" }'
}

# True when the armada CLI global tool is installed.
tool_installed() {
    [ -n "$(installed_tool_ids)" ]
}

echo
echo "[reinstall] Checking for a running Armada server..."
RUNNING="$("${SCRIPT_DIR}/stop-armada-server.sh" --list | tr '\n' ' ')"
if [ -n "${RUNNING// /}" ]; then
    die "An Armada server is running (PID ${RUNNING% }). Stop it with scripts/${OS_DIR}/stop-armada-server.sh and try again."
fi

echo
echo "[reinstall] Removing the existing global armada CLI tool..."
if tool_installed; then
    for TOOL_ID in $(installed_tool_ids); do dotnet tool uninstall --global "$TOOL_ID"; done
else
    echo "[reinstall] The armada CLI global tool is not installed; continuing."
fi

echo
echo "[reinstall] Running fresh install..."
"${SCRIPT_DIR}/install.sh" "$@"
