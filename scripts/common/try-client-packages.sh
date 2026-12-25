#!/usr/bin/env bash
# =====================================================================
# try-client-packages.sh -- build the TypeScript and Python clients of this
# checkout, push them to a local npm registry and Python index, install each
# from there into a throwaway folder, and use it once.
#
# The registry is LocalRegistryHost of src/Test.Shared, the one that
# E2E.ReleasePipeline publishes to, on a free loopback port. Nothing is sent to
# npm, PyPI, TestPyPI or NuGet. Downloads come from the public indexes only for
# what the packages need (Python's build module and the Python client's
# dependencies). The npm copy that is pushed has "private" taken out, in the
# temp folder only.
#
# Usage:
#   try-client-packages.sh [--url <admiral> --token <token>] [--keep]
#
# --url and --token make one call with each client (list the vessels) against
#   a running Admiral, for example one from benchmarks/start-bench-server.sh.
#   Without them, each client is only imported.
# --keep keeps the temp folder and prints where it is.
# Needs the .NET SDK, Node.js with npm, and Python 3.11 or later.
# =====================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
usage() { awk 'NR == 1 { next } /^#/ { sub(/^# ?/, ""); print; next } { exit }' "${BASH_SOURCE[0]}"; }
die() { echo "FAIL: $*" >&2; exit 1; }
case "${1:-}" in -h|--help) usage; exit 0 ;; esac

URL=""
TOKEN=""
KEEP=0
while [ $# -gt 0 ]; do
    case "$1" in
        --url) URL="${2:?--url needs an address}"; shift 2 ;;
        --token) TOKEN="${2:?--token needs a value}"; shift 2 ;;
        --keep) KEEP=1; shift ;;
        *) echo "ERROR: unknown argument $1 (run with -h for usage)" >&2; exit 2 ;;
    esac
done
for tool in dotnet npm node; do command -v "$tool" >/dev/null 2>&1 || die "$tool was not found on PATH"; done
PYTHON="${ARMADA_PYTHON:-}"
if [ -z "$PYTHON" ]; then
    for candidate in python3.14 python3.13 python3.12 python3.11 python3; do
        if command -v "$candidate" >/dev/null 2>&1 && "$candidate" -c 'import sys; sys.exit(0 if sys.version_info >= (3, 11) else 1)'; then
            PYTHON="$candidate"
            break
        fi
    done
fi
[ -n "$PYTHON" ] || die "no Python 3.11 or later found (set ARMADA_PYTHON)"

# The real path: /var is a link on macOS, and a relative project path from the linked folder points nowhere.
WORK="$(cd "$(mktemp -d)" && pwd -P)"
HOST_PID=""
cleanup() {
    if [ -n "$HOST_PID" ]; then touch "$WORK/urls.txt.stop"; sleep 1; kill "$HOST_PID" 2>/dev/null || true; fi
    if [ "$KEEP" -eq 1 ]; then echo "kept $WORK"; else rm -rf "$WORK"; fi
}
trap cleanup EXIT
mkdir -p "$WORK/out" "$WORK/host" "$WORK/npm-home"

VERSION_TS="$(node -p "require('$REPO_ROOT/sdk/typescript/package.json').version")"
NAME_TS="$(node -p "require('$REPO_ROOT/sdk/typescript/package.json').name")"
VERSION_PY="$(sed -n 's/^version = "\(.*\)"/\1/p' "$REPO_ROOT/sdk/python/pyproject.toml")"
NAME_PY="$(sed -n 's/^name = "\(.*\)"/\1/p' "$REPO_ROOT/sdk/python/pyproject.toml")"

echo "== building the TypeScript client $NAME_TS $VERSION_TS"
(cd "$REPO_ROOT/sdk/typescript" && npm pack --pack-destination "$WORK/out" > "$WORK/ts-pack.log" 2>&1) || { cat "$WORK/ts-pack.log" >&2; die "npm pack"; }
echo "== building the Python client $NAME_PY $VERSION_PY"
"$PYTHON" -m venv "$WORK/build-venv"
"$WORK/build-venv/bin/pip" -q install build > "$WORK/py-build.log" 2>&1
"$WORK/build-venv/bin/python" -m build --outdir "$WORK/out" "$REPO_ROOT/sdk/python" >> "$WORK/py-build.log" 2>&1 || { cat "$WORK/py-build.log" >&2; die "python -m build"; }
ls "$WORK/out"

echo "== starting the local registry"
cat > "$WORK/host/RegistryHost.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$REPO_ROOT/src/Test.Shared/Test.Shared.csproj" />
  </ItemGroup>
</Project>
EOF
cat > "$WORK/host/Program.cs" <<'EOF'
using Test.Shared.Infrastructure;
LocalRegistryHost host = new LocalRegistryHost();
System.IO.File.WriteAllText(args[0], host.NpmUrl + "\n" + host.PythonUrl + "\n" + host.PythonUploadUrl + "\n");
while (!System.IO.File.Exists(args[0] + ".stop")) System.Threading.Thread.Sleep(250);
System.Console.WriteLine("taken: " + string.Join("; ", host.Taken));
host.Dispose();
EOF
dotnet build "$WORK/host/RegistryHost.csproj" -o "$WORK/host/bin" --nologo -v q > "$WORK/host/build.log" 2>&1 || { cat "$WORK/host/build.log" >&2; die "registry build"; }
dotnet "$WORK/host/bin/RegistryHost.dll" "$WORK/urls.txt" > "$WORK/host/run.log" 2>&1 &
HOST_PID=$!
for _ in $(seq 1 240); do [ -s "$WORK/urls.txt" ] && break; kill -0 "$HOST_PID" 2>/dev/null || break; sleep 0.5; done
[ -s "$WORK/urls.txt" ] || { cat "$WORK/host/run.log" >&2; die "the local registry did not start"; }
NPM_URL="$(sed -n 1p "$WORK/urls.txt")"
PY_INDEX="$(sed -n 2p "$WORK/urls.txt")"
PY_UPLOAD="$(sed -n 3p "$WORK/urls.txt")"
echo "npm $NPM_URL, python $PY_INDEX"

echo "== pushing to the local registry"
printf 'registry=%s\n//%s:_authToken=local-only\n' "$NPM_URL" "${NPM_URL#http://}" > "$WORK/npmrc"
mkdir -p "$WORK/npm-publish"
tar xzf "$WORK/out/$NAME_TS-$VERSION_TS.tgz" -C "$WORK/npm-publish"
(cd "$WORK/npm-publish/package" \
    && node -e "const f='package.json'; const p=require('./'+f); delete p.private; delete p.scripts; require('fs').writeFileSync(f, JSON.stringify(p, null, 2))" \
    && HOME="$WORK/npm-home" npm publish --userconfig "$WORK/npmrc" --registry "$NPM_URL" > "$WORK/npm-publish.log" 2>&1) || { cat "$WORK/npm-publish.log" >&2; die "npm publish to the local registry"; }
for file in "$WORK"/out/*.whl "$WORK"/out/*.tar.gz; do
    code="$(curl -s -o /dev/null -w '%{http_code}' -X PUT --data-binary "@$file" "$PY_UPLOAD/$(basename "$file")")"
    [ "$code" = "201" ] || die "upload of $(basename "$file") answered $code"
done
echo "PASS pushed $NAME_TS $VERSION_TS and $(ls "$WORK"/out/*.whl "$WORK"/out/*.tar.gz | wc -l | tr -d ' ') Python files"

echo "== installing the TypeScript client from the local registry"
mkdir -p "$WORK/ts-use"
(cd "$WORK/ts-use" && echo '{"name":"ts-use","version":"0.0.0","private":true}' > package.json \
    && HOME="$WORK/npm-home" npm install --userconfig "$WORK/npmrc" --registry "$NPM_URL" --cache "$WORK/npm-cache" "$NAME_TS@$VERSION_TS" > "$WORK/ts-install.log" 2>&1) || { cat "$WORK/ts-install.log" >&2; die "npm install"; }
cat > "$WORK/ts-use/use.mjs" <<'EOF'
import * as client from '__NAME__';
console.log('imported, contract', client.CONTRACT_VERSION + ',', Object.keys(client).length, 'exports');
if (process.env.TRY_URL) {
  client.configureClient({ baseUrl: process.env.TRY_URL, headers: { Authorization: 'Bearer ' + process.env.TRY_TOKEN } });
  const vessels = await client.listAll(client.listVessels);
  console.log('listed', vessels.objects.length, 'vessels');
}
EOF
sed -i.bak "s#__NAME__#$NAME_TS#" "$WORK/ts-use/use.mjs"
(cd "$WORK/ts-use" && TRY_URL="$URL" TRY_TOKEN="$TOKEN" node use.mjs) || die "the TypeScript client"
echo "PASS TypeScript client"

echo "== installing the Python client from the local index"
"$PYTHON" -m venv "$WORK/py-use"
DEPS="$("$PYTHON" -c "import tomllib,sys; print('\n'.join(tomllib.load(open(sys.argv[1],'rb'))['project']['dependencies']))" "$REPO_ROOT/sdk/python/pyproject.toml")"
printf '%s\n' "$DEPS" > "$WORK/py-deps.txt"
"$WORK/py-use/bin/pip" -q install -r "$WORK/py-deps.txt" > "$WORK/py-install.log" 2>&1 || { cat "$WORK/py-install.log" >&2; die "pip install of the dependencies"; }
"$WORK/py-use/bin/pip" install --no-deps --no-cache-dir --index-url "$PY_INDEX" "$NAME_PY==$VERSION_PY" >> "$WORK/py-install.log" 2>&1 || { cat "$WORK/py-install.log" >&2; die "pip install from the local index"; }
cat > "$WORK/py-use/use.py" <<'EOF'
import os
import armada_client
from armada_client import ArmadaClient
from armada_client.api.vessels import get_vessels
print("imported from", os.path.dirname(armada_client.__file__))
if os.environ.get("TRY_URL"):
    client = ArmadaClient(os.environ["TRY_URL"], token=os.environ["TRY_TOKEN"])
    page = get_vessels.sync(client=client, max_results=5)
    print("listed", page.total_records, "vessels")
EOF
(cd "$WORK/py-use" && TRY_URL="$URL" TRY_TOKEN="$TOKEN" ./bin/python -I use.py) || die "the Python client"
echo "PASS Python client"
