#!/usr/bin/env bash
# Render Harbor's Logins tab headless (Avalonia.Headless with Skia) in fixed states with example accounts, at the
# minimum window size (720x520) and a large one (1400x900), light and dark.
#
#   scripts/harbor/capture-logins.sh [OUTPUT_DIRECTORY]
#
# Default output: docs/runtime-logins/ux-pass-2/harbor. Nothing on this computer is probed and no Admiral is contacted;
# Harbor's settings and logs go to a temporary folder (ARMADA_HARBOR_HOME), never ~/.armada-harbor.
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
OUT="${1:-$ROOT/docs/runtime-logins/ux-pass-2/harbor}"
dotnet run --project "$ROOT/scripts/harbor/logins-capture/LoginsCapture.csproj" -c Release -- "$OUT"
