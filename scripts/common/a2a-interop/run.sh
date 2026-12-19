#!/bin/sh
# Runs Armada's A2A server and client against software that shares no code with them (docs/A2A_API.md, "Conformance").
#
#   run.sh checklist [check ...]        the checklist with the A2A project's Python SDK
#   run.sh cli                          the CLI against an agent written with that SDK; build src/Armada.Helm first
#   run.sh postman                      the Postman folders about secrets and agents, with newman; needs Node and not uv
#   run.sh garrison <garrison folder>   Armada and Garrison calling each other; the folder is a Garrison git repository,
#                                       which is only read: its last commit is copied and built in a temporary folder
#   run.sh tck [pytest argument ...]    the A2A project's compatibility kit (fetched from GitHub at a fixed commit)
#
# Needs the .NET SDK, git and uv. Everything else goes to a temporary folder that is removed at the end; set
# A2A_INTEROP_WORK to a folder to keep it there and reuse it. Build src/Test.Automated first.
set -eu

KIT=https://github.com/a2aproject/a2a-tck
KIT_COMMIT=5e6f37c2d38eb3d7684686243c34d365c83df49b
here=$(cd "$(dirname "$0")" && pwd)
what=${1:-}
[ $# -gt 0 ] && shift

usage() {
    sed -n '2,13s/^# \{0,1\}//p' "$0"
    exit 2
}

case "$what" in
    checklist | cli | tck) ;;
    postman) exec python3 "$here/postman.py" ;;
    garrison)
        [ $# -eq 1 ] || usage
        git -C "$1" rev-parse --verify -q HEAD >/dev/null || { echo "$1 is not a git repository with a commit." >&2; exit 2; }
        [ -d "$1/src/Garrison.Server" ] || { echo "$1 holds no src/Garrison.Server." >&2; exit 2; }
        garrison=$(cd "$1" && pwd) ;;
    *) usage ;;
esac

if [ -n "${A2A_INTEROP_WORK:-}" ]; then
    mkdir -p "$A2A_INTEROP_WORK"
    work=$(cd "$A2A_INTEROP_WORK" && pwd -P)
else
    work=$(mktemp -d "${TMPDIR:-/tmp}/a2a-interop.XXXXXX")
    # A path through a link, as TMPDIR is on macOS, loses project references in a build.
    work=$(cd "$work" && pwd -P)
    trap 'rm -rf "$work"' EXIT
    trap 'exit 130' INT TERM
fi

if [ ! -x "$work/client/bin/python" ]; then
    uv venv -q -p 3.12 "$work/client"
    uv pip install -q -p "$work/client/bin/python" a2a-sdk==1.4.1 httpx==0.29.0 pyjwt==2.15.1 cryptography
fi

case "$what" in
    checklist)
        "$work/client/bin/python" "$here/checklist.py" "$@" ;;
    cli)
        uv pip install -q -p "$work/client/bin/python" 'a2a-sdk[http-server]==1.4.1' uvicorn 'starlette<1'
        "$work/client/bin/python" "$here/cli.py" ;;
    garrison)
        commit=$(git -C "$garrison" rev-parse HEAD)
        copy=$work/garrison-$commit
        if [ ! -f "$copy/built" ]; then
            mkdir -p "$copy"
            git -C "$garrison" archive "$commit" src sdk/csharp | tar -x -C "$copy"
            for project in Server Worker FakeHarness; do
                dotnet build "$copy/src/Garrison.$project" -f net10.0 -v q --nologo
            done
            touch "$copy/built"
        fi
        echo "Garrison $commit"
        "$work/client/bin/python" "$here/garrison.py" "$copy" ;;
    tck)
        if [ ! -d "$work/kit-python" ]; then
            [ -d "$work/kit" ] || git init -q "$work/kit"
            git -C "$work/kit" fetch -q --depth 1 "$KIT" "$KIT_COMMIT"
            git -C "$work/kit" checkout -q FETCH_HEAD
            uv venv -q -p 3.15 "$work/kit-python"
            uv pip install -q -p "$work/kit-python/bin/python" -e "$work/kit"
        fi
        "$work/kit-python/bin/python" "$here/tck.py" "$work/kit" "$work/kit-python/bin/python" "$@" ;;
esac
