"""Armada and Garrison over A2A, each calling the other: the card, a message, a long task, a failure and a cancel, both ways.

Garrison is another product's server that speaks A2A 1.0. This script runs a built copy of it, unchanged, on free loopback
ports with a temporary data directory and credentials made for the run. Its agent is its own test harness, which echoes
what it is asked, so no model is called. run.sh makes and builds the copy from the last commit of a Garrison repository,
which it only reads. A relay between the two keeps what went through; where it changes something, the result says so.

usage: garrison.py <folder of a built copy of Garrison>
"""

import json
import os
import pathlib
import socket
import subprocess
import sys
import tempfile
import threading
import time
import uuid

import httpx

from admiral import Admiral
from relay import Relay

TIMEOUT = 60
TENANT = "default"


def free_port():
    with socket.socket() as probe:
        probe.bind(("127.0.0.1", 0))
        return probe.getsockname()[1]


def check(condition, message):
    if not condition:
        raise AssertionError(message)


def until(read, done, what):
    deadline = time.monotonic() + TIMEOUT
    while True:
        value = read()
        if done(value):
            return value
        if time.monotonic() > deadline:
            raise AssertionError(what + ", last seen: " + json.dumps(value)[:1500])
        time.sleep(0.2)


class Garrison:
    """Garrison's server and one worker with its fake harness."""

    def __init__(self, copy):
        self._source = pathlib.Path(copy).resolve() / "src"
        self._directory = tempfile.TemporaryDirectory(prefix="garrison_a2a_interop_")
        self._processes = []
        self.log = pathlib.Path(self._directory.name) / "garrison.log"
        self.url = ""
        self.http = None
        self.token = ""

    def _dll(self, project, name):
        found = sorted((self._source / project / "bin").glob("*/net10.0/" + name))
        if not found:
            raise SystemExit(name + " is not built: dotnet build " + str(self._source / project) + " -f net10.0")
        return found[0]

    def _start(self, dll, arguments, values):
        # Only what a process needs: no GARRISON_ or provider variable of the person who runs this reaches it.
        environment = {key: os.environ[key] for key in ("PATH", "TMPDIR", "LANG", "DOTNET_ROOT") if key in os.environ}
        environment.update(values, HOME=self._directory.name, DOTNET_CLI_HOME=self._directory.name)
        with open(self.log, "ab") as log:
            self._processes.append(subprocess.Popen(["dotnet", str(dll), *arguments], env=environment, cwd=self._directory.name, stdin=subprocess.DEVNULL, stdout=log, stderr=log))

    def __enter__(self):
        try:
            self._run()
            return self
        except BaseException:
            print(self.log.read_text(errors="replace")[-3000:], file=sys.stderr)
            self.__exit__()
            raise

    def _run(self):
        home, port, key, secret = pathlib.Path(self._directory.name), free_port(), uuid.uuid4().hex, uuid.uuid4().hex
        self.url = "http://127.0.0.1:%d" % port
        self._start(self._dll("Garrison.Server", "Garrison.Server.dll"), [str(home / "garrison.json")], {
            "GARRISON_DB_TYPE": "Sqlite", "GARRISON_DB_FILENAME": str(home / "garrison.db"), "GARRISON_REST_PORT": str(port),
            "GARRISON_MCP_PORT": str(free_port()), "GARRISON_LIVENESS_PORT": str(free_port()), "GARRISON_EXTERNAL_BASE_URL": self.url,
            "GARRISON_AUTH_SIGNING_KEY": uuid.uuid4().hex * 2, "GARRISON_MASTER_KEY": uuid.uuid4().hex * 2, "GARRISON_ADMIN_API_KEY": key,
            "GARRISON_DEFAULT_ACCESS_KEY": key, "GARRISON_DEFAULT_SECRET_KEY": secret, "GARRISON_ALLOW_INSECURE_DEFAULTS": "true",
            "GARRISON_TELEMETRY_ENABLE": "false", "GARRISON_ARTIFACT_ROOT_DIRECTORY": str(home / "artifacts"), "GARRISON_ARCHIVE_DIRECTORY": str(home / "archive"),
        })
        self.http = httpx.Client(base_url=self.url, timeout=TIMEOUT)

        def token():
            try:
                answer = self.http.post("/v1.0/token", json={"tenantId": TENANT, "accessKey": key, "secretKey": secret})
                return answer.json() if answer.status_code < 300 else {"status": answer.status_code, "body": answer.text}
            except httpx.HTTPError as error:
                return {"error": str(error)}

        self.token = until(token, lambda value: value.get("token"), "Garrison gives a token")["token"]
        self.http.headers["Authorization"] = "Bearer " + self.token

        tools = home / "tools"
        tools.mkdir()
        harness = tools / "garrison-fake-harness"
        harness.write_text('#!/bin/sh\nexec dotnet "%s" "$@"\n' % self._dll("Garrison.FakeHarness", "garrison-fake-harness.dll"))
        harness.chmod(0o755)
        self._start(self._dll("Garrison.Worker", "Garrison.Worker.dll"), [], {
            "PATH": str(tools) + os.pathsep + os.environ["PATH"], "GARRISON_WORKER_SERVER_URL": self.url, "GARRISON_WORKER_NODE_NAME": "interop",
            "GARRISON_WORKER_WORK_ROOT": str(home / "work"), "GARRISON_WORKER_HEALTH_PORT": str(free_port()), "GARRISON_WORKER_ACCESS_KEY": key,
            "GARRISON_WORKER_SECRET_KEY": secret, "GARRISON_WORKER_TELEMETRY_ENABLE": "false", "GARRISON_WORKER_SETTINGS_FILE": str(home / "worker.json"),
        })

    def __exit__(self, *_):
        for process in reversed(self._processes):
            process.terminate()
        for process in self._processes:
            try:
                process.wait(timeout=20)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
        if self.http:
            self.http.close()
        self._directory.cleanup()

    def call(self, method, path, body=None):
        answer = self.http.request(method, "/v1.0/api/tenants/" + TENANT + path, json=body)
        check(answer.status_code < 300, "Garrison " + method + " " + path + ": " + str(answer.status_code) + " " + answer.text[:500])
        return answer.json() if answer.content else {}

    def hosted(self, name, **parameters):
        """An agent of Garrison's own, answered by the fake harness."""
        agent = self.call("POST", "/agents", {"name": name, "description": "Echoes", "exposeA2A": True})
        profile = next(p for p in self.call("GET", "/harness-profiles?maxResults=100")["objects"] if p["name"].endswith("fake"))
        self.call("POST", "/deployments", {"agentId": agent["id"], "name": name, "harnessProfileId": profile["id"], "timeoutSeconds": 60, "parameters": [
            {"name": key, "value": str(value)} for key, value in parameters.items()]})
        return self.url + "/v1.0/a2a/" + TENANT + "/" + name

    def describe(self, name, description):
        agent = self.call("GET", "/agents/" + name)
        self.call("PUT", "/agents/" + name, {**agent, "description": description})

    def remote(self, name, address, token):
        """A remote agent of Garrison's: someone else's, reached over A2A."""
        secret = self.call("POST", "/secrets", {"name": name, "kind": "BearerToken", "value": token})
        return self.call("POST", "/agents", {"name": name, "kind": "Remote", "remoteProtocol": "A2A", "remoteEndpointUrl": address, "remoteCredentialSecretId": secret["id"]})

    def run(self, run_id):
        return self.call("GET", "/runs/" + run_id)


class Armada:
    """The isolated Admiral, managed over REST as its administrator."""

    def __init__(self, info):
        self.info = info
        self._hired = None
        self.http = httpx.Client(base_url=info["BaseUrl"], timeout=TIMEOUT, headers={
            "Authorization": "Bearer " + info["AdminSession"], info["ElevationHeader"]: info["AdminElevation"]})

    def call(self, method, path, body=None):
        answer = self.http.request(method, "/api/v1" + path, json=body)
        check(answer.status_code < 300, "Armada " + method + " " + path + ": " + str(answer.status_code) + " " + answer.text[:800])
        return answer.json() if answer.content else {}

    def tasks(self, employee):
        return self.call("POST", "/agent-tasks/enumerate", {"MaxResults": 100, "EmployeeId": employee})["Objects"]

    def remote(self, name, address, token):
        """A remote employee: someone else's agent, offered to people as an MCP tool. Answers the employee's id and its tool.
        The one hired before is retired, so that the manager keeps within the Span guard."""
        if self._hired:
            self.call("POST", "/employees/" + self._hired + "/retire")
        secret = self.call("POST", "/secrets", {"Name": name.lower().replace(" ", "-"), "Value": token})
        remote = self.call("POST", "/remote-employees", {
            "Name": name, "Protocol": "A2A", "Endpoint": address, "CredentialSecretId": secret["Id"], "Duties": ["Judge"], "ParentEmployeeId": self.info["EmployeeId"]})
        self._hired = employee = remote["Employee"]["Id"]
        return employee, self.call("PUT", "/employees/" + employee + "/mcp-tool")["ToolName"]

    def refused(self, name, arguments):
        """Call an MCP tool that must answer an error."""
        answer = self.tool(name, arguments)
        check(answer.get("isError") or "RemoteUnavailable" in json.dumps(answer), "the tool refuses: " + json.dumps(answer)[:800])

    def tool(self, name, arguments):
        """Call an MCP tool as the administrator."""
        headers = {"Accept": "application/json, text/event-stream", "Authorization": "Bearer " + self.info["AdminToken"]}

        def post(number, method, parameters):
            answer = self.http.post(self.info["McpUrl"], headers=headers, json={"jsonrpc": "2.0", "id": number, "method": method, "params": parameters})
            check(answer.status_code < 300, method + ": " + str(answer.status_code) + " " + answer.text[:500])
            if "Mcp-Session-Id" in answer.headers:
                headers["Mcp-Session-Id"] = answer.headers["Mcp-Session-Id"]
            lines = [line[5:] for line in answer.text.splitlines() if line.startswith("data:")]
            return json.loads(lines[-1] if lines else answer.text)

        post(1, "initialize", {"protocolVersion": "2025-03-26", "capabilities": {}, "clientInfo": {"name": "interop", "version": "1"}})
        answer = post(2, "tools/call", {"name": name, "arguments": arguments})
        check("result" in answer, "the tool answers: " + json.dumps(answer)[:800])
        return answer["result"]


def old_scopes(card):
    """The card with the scopes of securityRequirements as a bare array, the only form Garrison's Voltaic 2.4.0 reads."""
    value = json.loads(card)
    for requirement in value.get("securityRequirements", []):
        requirement["schemes"] = {name: scopes.get("list", []) for name, scopes in requirement["schemes"].items()}
    return json.dumps(value)


def immediately(body):
    """Garrison's SendMessage, asking for the task at once, so that its own client follows the task with GetTask and can
    cancel it by id. Garrison always asks to wait, and then knows no id until the task has ended."""
    request = json.loads(body)
    if request.get("method") == "SendMessage":
        request["params"]["configuration"]["returnImmediately"] = True
    return json.dumps(request).encode()


def armada_asks_garrison(armada, garrison, report):
    """A remote employee of Armada's is an agent of Garrison's."""
    quick, slow = garrison.hosted("quick"), garrison.hosted("slow", delayMs=4000)
    stuck, broken = garrison.hosted("stuck", delayMs=50000), garrison.hosted("broken", exitCode=3)
    with Relay(garrison.url) as relay:
        employee, tool = armada.remote("Garrison quick", relay.address(quick), garrison.token)
        answer = armada.tool(tool, {"text": "Hello, Garrison."})
        check("Echo: " in json.dumps(answer) and "Hello, Garrison." in json.dumps(answer), "the echo comes back: " + json.dumps(answer)[:800])
        result = armada.tasks(employee)[0]["ResultText"]
        check(result.startswith("[UNTRUSTED") and "[/UNTRUSTED" in result, "wrapped as untrusted content: " + result[:300])
        report("Armada -> Garrison", "message", "completed with the agent's answer, marked untrusted; Armada sent " + ", ".join(relay.methods()))

        garrison.describe("quick", "Echoes, and says so.")
        changed = armada.call("POST", "/remote-employees/" + employee + "/refresh")
        check(changed["Agent"]["State"] == "CardChanged" and changed["CardChanges"], "a changed card is kept aside: " + json.dumps(changed)[:800])
        relay.seen.clear()
        armada.refused(tool, {"text": "Not yet."})
        check(not relay.methods(), "nothing is sent on a card nobody accepted")
        accepted = armada.call("POST", "/remote-employees/" + employee + "/accept-card", {"PendingCardHash": changed["PendingCardHash"]})
        check(accepted["Agent"]["State"] == "Available", "accepted")
        check("Echo: " in json.dumps(armada.tool(tool, {"text": "Again."})), "work goes out again")
        report("Armada -> Garrison", "changed card", "no work until a person accepted it, then completed")

        employee, tool = armada.remote("Garrison broken", relay.address(broken), garrison.token)
        armada.tool(tool, {"text": "Try."})
        task = until(lambda: armada.tasks(employee), lambda rows: rows and rows[0]["State"] not in ("Submitted", "Working"), "the failed task ends")[0]
        check(task["State"] == "Failed" and task.get("ErrorText"), "failed with a reason: " + json.dumps(task)[:800])
        report("Armada -> Garrison", "failing agent", "Failed: " + task["ErrorText"].splitlines()[0][:120])

        employee, tool = armada.remote("Garrison stranger", relay.address(quick), "not-a-credential")
        armada.tool(tool, {"text": "Let me in."})
        task = until(lambda: armada.tasks(employee), lambda rows: rows and rows[0]["State"] not in ("Submitted", "Working"), "the refused task ends")[0]
        check(task["State"] == "Failed" and task.get("ErrorText"), "failed with a reason: " + json.dumps(task)[:800])
        report("Armada -> Garrison", "bad credential", "Failed: " + task["ErrorText"].splitlines()[0][:120])

        relay.seen.clear()
        employee, tool = armada.remote("Garrison slow", relay.address(slow), garrison.token)
        armada.tool(tool, {"text": "Take a moment."})
        task = until(lambda: armada.tasks(employee), lambda rows: rows and rows[0]["State"] == "Completed", "the streamed task completes")[0]
        stream = next(entry for entry in relay.seen if entry["method"] == "SendStreamingMessage")
        events = stream["body"].count(b"data:")
        check(stream["type"].startswith("text/event-stream") and events > 1, "events came over the stream")
        check("Echo: " in json.dumps(task), "with the answer: " + json.dumps(task)[:800])
        report("Armada -> Garrison", "streamed task", "completed after 4 s over SendStreamingMessage, %d events" % events)

        relay.seen.clear()
        employee, tool = armada.remote("Garrison stuck", relay.address(stuck), garrison.token)
        threading.Thread(target=lambda: armada.tool(tool, {"text": "Never mind."}), daemon=True).start()
        task = until(lambda: armada.tasks(employee), lambda rows: rows and rows[0]["State"] == "Working", "the task runs")[0]
        runs = lambda: garrison.call("GET", "/runs?maxResults=20")["objects"]
        run = until(runs, lambda rows: any(row["agentName"] == "stuck" and row["status"] == "Running" for row in rows), "Garrison runs it")
        run = next(row for row in run if row["agentName"] == "stuck")
        armada.call("POST", "/agent-tasks/" + task["Id"] + "/cancel")
        until(lambda: garrison.run(run["id"]), lambda row: row["status"] == "Cancelled", "Garrison's run is cancelled")
        check("CancelTask" in relay.methods(), "by CancelTask: " + ", ".join(relay.methods()))
        check(armada.tasks(employee)[0]["State"] == "Canceled", "Armada's task is cancelled")
        report("Armada -> Garrison", "cancel", "Armada sent CancelTask; its task is Canceled and Garrison's run Cancelled")


def garrison_asks_armada(armada, garrison, report):
    """A remote agent of Garrison's is an employee of Armada's, reached with the credential of a peer."""
    info = armada.info
    direct = garrison.remote("armada-direct", info["AgentUrl"], info["PeerToken"])
    run = garrison.call("POST", "/agents/" + direct["id"] + "/invoke", {"input": "[[say Hello.]]"})
    report("Garrison -> Armada", "message, direct", run["status"] + (": " + run["errorMessage"] if run.get("errorMessage") else ""))

    with Relay(info["BaseUrl"], card=old_scopes) as relay:
        agent = garrison.remote("armada", relay.address(info["AgentUrl"]), info["PeerToken"])
        invoke = "/agents/" + agent["id"] + "/invoke"
        run = garrison.call("POST", invoke, {"input": "[[say Hello, Garrison.]]"})
        check(run["status"] == "Succeeded" and run["resultText"] == "Hello, Garrison.", "Garrison has the answer: " + json.dumps(run)[:1500])
        report("Garrison -> Armada", "message", "completed with the employee's answer; Garrison sent " + ", ".join(relay.methods()))

        relay.seen.clear()
        run = garrison.call("POST", invoke, {"input": "[[wait 5]]"})
        check(run["status"] == "Succeeded" and run["resultText"] == "Waited 5 seconds.", "Garrison waits for a long task: " + json.dumps(run)[:1500])
        report("Garrison -> Armada", "long task", "completed after 5 s; Garrison sent " + ", ".join(relay.methods()) + " and does not stream")

        relay.seen.clear()
        run = garrison.call("POST", invoke, {"input": "[[wait 30]]", "wait": False})
        until(lambda: armada.tasks(info["EmployeeId"]), lambda rows: any(row["State"] == "Working" for row in rows), "Armada works on it")
        garrison.call("POST", "/runs/" + run["id"] + "/cancel")
        until(lambda: garrison.run(run["id"]), lambda row: row["status"] == "Cancelled", "Garrison's run is cancelled")
        time.sleep(3)
        working = any(row["State"] == "Working" for row in armada.tasks(info["EmployeeId"]))
        report("Garrison -> Armada", "cancel while it waits", "Garrison's run is Cancelled; it sent " + ", ".join(relay.methods()) + " and no CancelTask; Armada's task is " + ("still Working" if working else "ended"))
        for row in armada.tasks(info["EmployeeId"]):
            if row["State"] == "Working":
                armada.call("POST", "/agent-tasks/" + row["Id"] + "/cancel")

        relay.seen.clear()
        relay.message = immediately
        run = garrison.call("POST", invoke, {"input": "[[wait 2]]"})
        check(run["status"] == "Succeeded" and run["resultText"] == "Waited 2 seconds.", "Garrison follows the task: " + json.dumps(run)[:1500])
        check("GetTask" in relay.methods(), "by GetTask: " + ", ".join(relay.methods()))
        report("Garrison -> Armada", "get (relay asks to return at once)", "completed; Garrison sent SendMessage and %d x GetTask" % relay.methods().count("GetTask"))

        relay.seen.clear()
        run = garrison.call("POST", invoke, {"input": "[[wait 120]]", "wait": False})
        until(relay.methods, lambda methods: "GetTask" in methods, "Garrison follows the task")
        garrison.call("POST", "/runs/" + run["id"] + "/cancel")
        until(lambda: garrison.run(run["id"]), lambda row: row["status"] == "Cancelled", "Garrison's run is cancelled")
        until(relay.methods, lambda methods: "CancelTask" in methods, "Garrison cancels the task")
        until(lambda: armada.tasks(info["EmployeeId"]), lambda rows: not any(row["State"] in ("Submitted", "Working") for row in rows), "Armada's task is cancelled")
        check(any(row["State"] == "Canceled" and "[[wait 120]]" in json.dumps(row) for row in armada.tasks(info["EmployeeId"])), "Armada's task is Canceled")
        report("Garrison -> Armada", "cancel (relay asks to return at once)", "Garrison sent CancelTask; Armada's task is Canceled")
        relay.message = None

        freeze = armada.call("POST", "/freezes", {"scope": "Employee", "scopeId": info["EmployeeId"], "reason": "interop"})["Freeze"]["Id"]
        run = garrison.call("POST", invoke, {"input": "Anything"})
        armada.call("POST", "/freezes/" + freeze + "/release", {"reason": "over"})
        check(run["status"] == "Failed" and "Rejected" in (run.get("errorMessage") or ""), "a frozen employee rejects: " + json.dumps(run)[:1500])
        report("Garrison -> Armada", "rejected", "Failed: " + run["errorMessage"])

        stranger = garrison.remote("armada-stranger", relay.address(info["AgentUrl"]), "not-a-credential")
        run = garrison.call("POST", "/agents/" + stranger["id"] + "/invoke", {"input": "Let me in."})
        check(run["status"] == "Failed" and run.get("errorMessage"), "a bad credential fails: " + json.dumps(run)[:1500])
        report("Garrison -> Armada", "bad credential", "Failed: " + run["errorMessage"])


def main():
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    rows = []

    def report(direction, what, result):
        rows.append((direction, what, result))
        print(direction + ", " + what + ": " + result, flush=True)

    with Admiral() as admiral, Garrison(sys.argv[1]) as garrison:
        armada = Armada(admiral.info)
        armada.call("PUT", "/outbound/allowed-networks", {"Networks": [{"Network": "127.0.0.0/8"}]})
        armada_asks_garrison(armada, garrison, report)
        garrison_asks_armada(armada, garrison, report)
    print("\n| Direction | What | Result |\n|---|---|---|")
    for row in rows:
        print("| " + " | ".join(row) + " |")
    return 0


if __name__ == "__main__":
    sys.exit(main())
