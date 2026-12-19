"""Runs the Postman folders about secrets and agents, top to bottom, with newman against a throwaway Admiral.

Every request has to answer 2xx, except those whose own test expects a refusal. The mock in postman/mocks/a2a-peer stands in for the agent
that the folder "Peers and remote employees" calls.
"""

import json
import os
import pathlib
import socket
import subprocess
import sys
import tempfile

from admiral import REPOSITORY, Admiral

FOLDERS = ["Vault", "Agent Tasks", "A2A", "Peers and remote employees"]
NEWMAN = "newman@6.2.3"


def main():
    collection = json.loads((REPOSITORY / "Armada.postman_collection.json").read_text())
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        port = probe.getsockname()[1]
    peer = subprocess.Popen(["node", str(REPOSITORY / "postman" / "mocks" / "a2a-peer" / "default.js")], env={**os.environ, "PORT": str(port)}, stdin=subprocess.DEVNULL)
    try:
        with Admiral() as admiral, tempfile.TemporaryDirectory() as folder:
            values = {"baseUrl": admiral.info["BaseUrl"], "bearerToken": admiral.info["AdminSession"], "sessionToken": admiral.info["AdminSession"], "elevation": admiral.info["AdminElevation"], "remoteAgentUrl": "http://127.0.0.1:%d" % port}
            for variable in collection["variable"]:
                variable["value"] = values.get(variable["key"], variable.get("value"))
            source, report = pathlib.Path(folder) / "collection.json", pathlib.Path(folder) / "report.json"
            source.write_text(json.dumps(collection))
            command = ["npx", "--yes", NEWMAN, "run", str(source), "-r", "json", "--reporter-json-export", str(report), "--timeout-request", "70000"]
            for name in FOLDERS:
                command += ["--folder", name]
            done = subprocess.run(command, cwd=folder, stdin=subprocess.DEVNULL, capture_output=True, text=True)
            if not report.exists():
                sys.exit(done.stdout + done.stderr)
            run = json.loads(report.read_text())["run"]
    finally:
        peer.terminate()
        peer.wait()
    failed = 0
    for item in run["executions"]:
        tests = item.get("assertions", [])
        errors = [t["error"]["message"] for t in tests if t.get("error")]
        status = item.get("response", {}).get("code", 0)
        expected = any(str(status) in t["assertion"] for t in tests)
        good = not errors and (200 <= status < 300 or expected)
        failed += not good
        body = bytes(item.get("response", {}).get("stream", {}).get("data", [])).decode(errors="replace")
        print("%s %d %s%s" % ("pass " if good else "FAIL ", status, item["item"]["name"], "" if good else ": " + "; ".join(errors) + " " + body[:300]))
    failed += sum(1 for f in run["failures"] if "response" not in f.get("at", "") and "assertion" not in f.get("at", ""))
    print("%d requests, %d failed" % (len(run["executions"]), failed))
    sys.exit(1 if failed or not run["executions"] else 0)


if __name__ == "__main__":
    main()
