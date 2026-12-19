#!/usr/bin/env bash
# Build the web version of the phone app for capture-web-store-screenshots.cjs. The repository is not changed: the app
# and the folders it shares (dashboard sources, i18n catalog, TypeScript client) are copied to a work folder, which gets
# react-native-web, a localStorage stand-in for expo-secure-store (store-web/secure-store-web.js) and a handle on the
# router for the capture, and is exported
# with `expo export --platform web`. Nothing here is for a store or a user: the app ships no web build.
#
#   scripts/mobile/build-web-for-screenshots.sh <work folder> <output folder>
#
# src/Armada.Mobile/node_modules must be installed (npm ci). react-native-web is not a dependency of the app: it is
# installed into the copy with npm (network), or copied from RNW_NODE_MODULES, a node_modules folder that holds it and
# its dependencies.
set -euo pipefail
WORK="${1:?usage: build-web-for-screenshots.sh <work folder> <output folder>}"
OUT="${2:?usage: build-web-for-screenshots.sh <work folder> <output folder>}"
ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
[ -d "$ROOT/src/Armada.Mobile/node_modules" ] || { echo "install src/Armada.Mobile/node_modules first (npm ci)" >&2; exit 1; }
[ ! -e "$WORK" ] || [ -z "$(ls -A "$WORK")" ] || { echo "$WORK is not empty" >&2; exit 1; }
mkdir -p "$WORK/src/Armada.Core" "$WORK/sdk"
CP="cp -R"; cp -Rc "$ROOT/scripts/mobile/store-web" "$WORK/.probe" 2>/dev/null && { CP="cp -Rc"; rm -rf "$WORK/.probe"; }
$CP "$ROOT/src/Armada.Mobile" "$WORK/src/Armada.Mobile"
$CP "$ROOT/src/Armada.Dashboard" "$WORK/src/Armada.Dashboard"
$CP "$ROOT/src/Armada.Core/Resources" "$WORK/src/Armada.Core/Resources"
$CP "$ROOT/sdk/typescript" "$WORK/sdk/typescript"
APP="$WORK/src/Armada.Mobile"

if [ -n "${RNW_NODE_MODULES:-}" ]; then
  RNW_NODE_MODULES="$RNW_NODE_MODULES" APP_MODULES="$APP/node_modules" node -e '
    const fs = require("fs"), path = require("path"), from = process.env.RNW_NODE_MODULES, to = process.env.APP_MODULES;
    const queue = ["react-native-web"], seen = new Set();
    while (queue.length) { const name = queue.pop(); if (seen.has(name)) continue; seen.add(name);
      const pkg = JSON.parse(fs.readFileSync(path.join(from, name, "package.json"), "utf8"));
      if (!fs.existsSync(path.join(to, name))) { fs.mkdirSync(path.dirname(path.join(to, name)), { recursive: true }); fs.cpSync(path.join(from, name), path.join(to, name), { recursive: true }); }
      queue.push(...Object.keys(pkg.dependencies || {})); }'
else
  (cd "$APP" && npm install --no-save --no-audit --no-fund --loglevel=error react-native-web@~0.21.0 </dev/null)
fi

cp "$ROOT/scripts/mobile/store-web/secure-store-web.js" "$APP/secure-store-web.js"
cat >>"$APP/metro.config.js" <<'JS'

// Store screenshots only (scripts/mobile/build-web-for-screenshots.sh): the secure store has no web version.
const storeShotsResolve = config.resolver.resolveRequest;
config.resolver.resolveRequest = (context, moduleName, platform) =>
  platform === 'web' && moduleName === 'expo-secure-store'
    ? { type: 'sourceFile', filePath: path.join(projectRoot, 'secure-store-web.js') }
    : storeShotsResolve(context, moduleName, platform);
JS

# The capture opens each screen in the app with the router: loading a deep link afresh lands on the start screen.
printf "\nimport { router as storeShotsRouter } from 'expo-router';\n(globalThis as { __storeShotsRouter?: unknown }).__storeShotsRouter = storeShotsRouter;\n" >>"$APP/src/app/_layout.tsx"

(cd "$APP" && EXPO_OFFLINE=1 EXPO_NO_TELEMETRY=1 CI=1 npx --no-install expo export --platform web --output-dir "$OUT" </dev/null)
echo "web build: $OUT"
