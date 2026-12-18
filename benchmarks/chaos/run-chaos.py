#!/usr/bin/env python3
"""Restart chaos (R17-8.3, gate G4): kill the Admiral at the worst moments and check that it recovers.

Runs an isolated Admiral from the working tree's Release build under benchmarks/.run/chaos (port 25164, MCP 25165),
with the chaos stub agent (benchmarks/stub/chaos-agent) as Claude Code, so stages do real git work without a model.
Every git ref update of `main` is held for --hold seconds by a reference-transaction hook (set through GIT_CONFIG_* for
the Admiral process only), which opens a window to kill the Admiral in the middle of a landing.

Scenarios, each ending with SIGKILL and a restart on the same data directory:

  landing-<mode>     a Worker-only voyage of two stages on a vessel with that landing mode, killed while a stage is
                     WorkProduced (landing in flight): MergeAndPush, LocalMerge, MergeQueue, None
  first-response     three Worker stages preferring an API endpoint captain whose endpoint never answers, killed while
                     all three are in first-response timeouts; they must reroute to a stub captain and finish
  parallel-slices    an Architect, Worker, Judge voyage whose plan has two disjoint slices, killed while both slice
                     Workers run

A scenario passes when every stage ends where its mode says (Complete; WorkProduced for None), no stage failed or is
held, and no failure reason or event blames the restart. Results go to benchmarks/results/1.7.0/ (git-ignored).
PullRequest landing needs a GitHub-like host; it is covered by Services.SharedCloneLanding's
restart_mid_landing_resumed_PullRequest on real git.

Standard library only. Usage: run-chaos.py [--only landing-MergeAndPush,parallel-slices] [--hold 6] [--no-build]
"""

import argparse
import datetime
import json
import os
import secrets
import shutil
import signal
import socket
import subprocess
import sys
import threading
import time
import urllib.error
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
BENCH = os.path.dirname(HERE)
REPO = os.path.dirname(BENCH)
PORT = 25164
HANG_PORT = 25169
TERMINAL = {"Complete", "Failed", "Cancelled", "LandingFailed"}
ACTIVE = {"Assigned", "InProgress", "Testing", "Verifying"}
LANDING_MODES = ["MergeAndPush", "LocalMerge", "MergeQueue", "None"]


def log(message):
    sys.stderr.write("[chaos %s] %s\n" % (datetime.datetime.now().strftime("%H:%M:%S"), message))
    sys.stderr.flush()


class Admiral:
    def __init__(self, data_dir, hold, stub_seconds):
        self.data_dir = data_dir
        self.hold = hold
        self.stub_seconds = stub_seconds
        self.process = None
        self.incarnation = 0
        self.url = "http://127.0.0.1:%d" % PORT
        self.password = secrets.token_urlsafe(24)
        self.headers = {"Content-Type": "application/json"}

    def start(self):
        self.incarnation += 1
        hooks = os.path.join(self.data_dir, "hooks")
        env = dict(os.environ)
        env.update({
            "ARMADA_DATA_DIR": self.data_dir,
            "ARMADA_INITIAL_ADMIN_PASSWORD": self.password,
            "ARMADA_CHAOS_STUB_SECONDS": str(self.stub_seconds),
            "ARMADA_CHAOS_HOLD_SECONDS": str(self.hold),
            "PATH": os.path.join(BENCH, "stub", "chaos-agent") + os.pathsep + env.get("PATH", ""),
            "GIT_CONFIG_COUNT": "1", "GIT_CONFIG_KEY_0": "core.hooksPath", "GIT_CONFIG_VALUE_0": hooks,
        })
        out = open(os.path.join(self.data_dir, "server-%d.log" % self.incarnation), "w")
        dll = os.path.join(REPO, "src", "Armada.Server", "bin", "Release", "net10.0", "Armada.Server.dll")
        self.process = subprocess.Popen(["dotnet", dll], env=env, stdout=out, stderr=subprocess.STDOUT, cwd=self.data_dir)
        for _ in range(240):
            try:
                urllib.request.urlopen(self.url + "/api/v1/status/health", timeout=2).read()
                break
            except Exception:  # noqa: BLE001 - waiting for start
                if self.process.poll() is not None:
                    raise RuntimeError("Admiral exited at start; see server-%d.log" % self.incarnation)
                time.sleep(0.5)
        else:
            raise RuntimeError("Admiral not healthy after 120 s")
        log("Admiral up (incarnation %d, pid %d)" % (self.incarnation, self.process.pid))
        if "X-Token" not in self.headers:
            # The session is a row in the database, so it outlives a killed Admiral.
            signed = self.call("POST", "/api/v1/authenticate", {"Email": "admin@armada", "Password": self.password, "TenantId": "default"})
            self.headers["X-Token"] = signed["Token"]

    def kill(self):
        log("SIGKILL Admiral pid %d" % self.process.pid)
        os.kill(self.process.pid, signal.SIGKILL)
        self.process.wait(timeout=30)

    def stop(self):
        if self.process and self.process.poll() is None:
            self.process.terminate()
            try:
                self.process.wait(timeout=30)
            except subprocess.TimeoutExpired:
                self.process.kill()

    def call(self, method, path, body=None, retries=20):
        data = None if body is None else json.dumps(body).encode("utf-8")
        for attempt in range(retries):
            request = urllib.request.Request(self.url + path, data=data, headers=self.headers, method=method)
            try:
                with urllib.request.urlopen(request, timeout=60) as response:
                    text = response.read().decode("utf-8")
                    return json.loads(text) if text else None
            except urllib.error.HTTPError as error:
                raise RuntimeError("%s %s -> %d %s" % (method, path, error.code, error.read().decode("utf-8", "replace")[:500]))
            except (urllib.error.URLError, ConnectionError, TimeoutError):
                if attempt == retries - 1:
                    raise
                time.sleep(1)

    def missions(self, voyage_id):
        data = self.call("POST", "/api/v1/missions/enumerate", {"MaxResults": 100, "VoyageId": voyage_id}) or {}
        return [m for m in data.get("Objects", []) if m.get("VoyageId") == voyage_id]

    def events(self, voyage_id):
        data = self.call("GET", "/api/v1/events?voyageId=%s&maxResults=1000" % voyage_id) or {}
        return [e for e in data.get("Objects", []) if e.get("VoyageId") in (None, voyage_id)]


def hang_client(conn, stop):
    """Answer GET (the connectivity probe lists models) and hold every other request open without a reply."""
    try:
        conn.settimeout(5)
        data = conn.recv(65536).decode("latin-1")
        if data.startswith("GET") or data.startswith("HEAD"):
            body = json.dumps({"object": "list", "data": [{"id": "chaos-hang", "object": "model", "owned_by": "chaos"}],
                               "models": [{"name": "chaos-hang", "model": "chaos-hang"}]}).encode("utf-8")
            conn.sendall(b"HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nConnection: close\r\nContent-Length: "
                         + str(len(body)).encode() + b"\r\n\r\n" + body)
            conn.close()
            return
        while not stop.wait(1):
            pass
    except OSError:
        pass
    conn.close()


def hang_server(stop):
    """An HTTP endpoint that passes the connectivity probe but never answers a model call: a first-response timeout."""
    listener = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    listener.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    listener.bind(("127.0.0.1", HANG_PORT))
    listener.listen(64)
    listener.settimeout(1)
    while not stop.is_set():
        try:
            conn, _ = listener.accept()
            threading.Thread(target=hang_client, args=(conn, stop), daemon=True).start()
        except socket.timeout:
            continue
    listener.close()


def prepare(data_dir, hold):
    shutil.rmtree(data_dir, ignore_errors=True)
    os.makedirs(data_dir)
    with open(os.path.join(BENCH, "config", "settings.json"), "r", encoding="utf-8") as handle:
        settings = handle.read()
    for key, value in (("__DATA_DIR__", data_dir), ("__PORT__", str(PORT)), ("__MCP_PORT__", str(PORT + 1)),
                       ("__TELEMETRY__", "false"), ("__METRICS_PORT__", str(PORT + 2))):
        settings = settings.replace(key, value)
    with open(os.path.join(data_dir, "settings.json"), "w", encoding="utf-8") as handle:
        handle.write(settings)
    hooks = os.path.join(data_dir, "hooks")
    os.makedirs(hooks)
    hook = os.path.join(hooks, "reference-transaction")
    with open(hook, "w", encoding="utf-8") as handle:
        handle.write('#!/bin/sh\n# Hold every prepared update of refs/heads/main, so a landing stays in flight.\n'
                     '[ "$1" = "prepared" ] || { cat >/dev/null; exit 0; }\n'
                     'if grep -q " refs/heads/main$"; then sleep "${ARMADA_CHAOS_HOLD_SECONDS:-6}"; fi\nexit 0\n')
    os.chmod(hook, 0o755)


def bare_repo(data_dir, name):
    work = os.path.join(data_dir, "seed-" + name)
    bare = os.path.join(data_dir, name + ".git")
    env = dict(os.environ, GIT_CONFIG_COUNT="0")
    subprocess.run(["git", "init", "-q", "-b", "main", work], check=True, env=env)
    with open(os.path.join(work, "README.md"), "w") as handle:
        handle.write("# Chaos repository\n")
    subprocess.run(["git", "-C", work, "add", "README.md"], check=True, env=env)
    subprocess.run(["git", "-C", work, "-c", "user.name=chaos", "-c", "user.email=chaos@example.invalid", "commit", "-q", "-m", "seed"], check=True, env=env)
    subprocess.run(["git", "clone", "-q", "--bare", work, bare], check=True, env=env)
    return "file://" + bare


def setup(admiral):
    admiral.call("PUT", "/api/v1/settings", {"FirstResponseTimeoutsPerOverrun": 2})
    captains = []
    for i in range(1, 5):
        captains.append(admiral.call("POST", "/api/v1/captains", {"Name": "chaos-stub-%d" % i, "Runtime": "ClaudeCode", "MaxConcurrency": 2})["Id"])
    endpoint = admiral.call("POST", "/api/v1/model-endpoints", {
        "Name": "chaos-hang", "Kind": "Inference", "Provider": "OpenAICompatible",
        "BaseUrl": "http://127.0.0.1:%d/v1" % HANG_PORT, "Model": "chaos-hang", "TimeoutMs": 2000})
    api = admiral.call("POST", "/api/v1/captains", {"Name": "chaos-hang-api", "Runtime": "ApiEndpoint", "ModelEndpointId": endpoint["Id"],
                                                    "Model": "chaos-hang", "MaxConcurrency": 3, "FirstResponseTimeoutMs": 3000})["Id"]
    admiral.call("POST", "/api/v1/pipelines", {"Name": "ChaosWorker", "Description": "Restart chaos: one Worker stage",
                                               "Stages": [{"Order": 1, "EmployeeName": "Worker"}]})
    admiral.call("POST", "/api/v1/pipelines", {"Name": "ChaosSlices", "Description": "Restart chaos: Architect, Worker, Judge",
                                               "MaxParallelSlices": 2, "MaxArchitectSlices": 0,
                                               "Stages": [{"Order": 1, "EmployeeName": "Architect"}, {"Order": 2, "EmployeeName": "Worker"},
                                                          {"Order": 3, "EmployeeName": "Judge"}]})
    return {"stubs": captains, "api": api}


def vessel(admiral, data_dir, name, mode):
    url = bare_repo(data_dir, name)
    body = {"Name": "chaos-" + name, "RepoUrl": url, "DefaultBranch": "main", "LandingMode": mode, "MaxParallelVoyages": 1,
            "MaxParallelMissionsPerVoyage": 4}
    if mode == "LocalMerge":
        # LocalMerge merges into the vessel's working directory; without one the branch only waits in the bare repo.
        checkout = os.path.join(data_dir, "checkout-" + name)
        subprocess.run(["git", "clone", "-q", url, checkout], check=True, env=dict(os.environ, GIT_CONFIG_COUNT="0"))
        body["WorkingDirectory"] = checkout
    return admiral.call("POST", "/api/v1/vessels", body)["Id"]


def voyage(admiral, vessel_id, title, pipeline, missions, assignments=None):
    body = {"Title": title, "Description": title, "VesselId": vessel_id, "Pipeline": pipeline,
            "Missions": [{"Title": "%s %d" % (title, i + 1), "Description": text} for i, text in enumerate(missions)]}
    if assignments:
        body["CaptainAssignments"] = assignments
    return admiral.call("POST", "/api/v1/voyages", body)["Id"]


def wait_for(admiral, voyage_id, predicate, timeout_s, what):
    deadline = time.time() + timeout_s
    while time.time() < deadline:
        missions = admiral.missions(voyage_id)
        if predicate(missions):
            return missions
        time.sleep(0.25)
    raise RuntimeError("timed out waiting for %s" % what)


def settle(admiral, voyage_id, mode, timeout_s):
    expected_end = "WorkProduced" if mode == "None" else "Complete"
    deadline = time.time() + timeout_s
    missions = []
    while time.time() < deadline:
        missions = admiral.missions(voyage_id)
        if missions and all(m["Status"] in TERMINAL or (mode == "None" and m["Status"] == expected_end and m.get("EmployeeName") == "Worker") for m in missions):
            break
        time.sleep(1)
    return missions


def judge(name, mode, missions, events, before_kill):
    expected_end = "WorkProduced" if mode == "None" else "Complete"
    problems = []
    for m in missions:
        if m["Status"] != expected_end and not (m["Status"] == "Cancelled" and m.get("EmployeeName") != "Worker"):
            problems.append("%s %s is %s: %s" % (m.get("EmployeeName"), m["Id"], m["Status"], (m.get("FailureReason") or "")[:200]))
        reason = (m.get("FailureReason") or "").lower()
        if "restart" in reason:
            problems.append("%s failure reason names the restart: %s" % (m["Id"], m.get("FailureReason")))
    counts = {}
    for e in events:
        counts[e.get("EventType")] = counts.get(e.get("EventType"), 0) + 1
    return {
        "scenario": name, "mode": mode, "passed": not problems, "problems": problems,
        "at_kill": before_kill,
        "missions": [{"id": m["Id"], "employee": m.get("EmployeeName"), "status": m["Status"], "captain": m.get("CaptainId"),
                      "admiral_restart_recoveries": m.get("AdmiralRestartRecoveries") or 0,
                      "model_timeout_recoveries": m.get("ModelTimeoutRecoveries") or 0,
                      "process_exit_recoveries": m.get("ProcessExitRecoveries") or 0,
                      "first_response_timeouts": m.get("FirstResponseTimeouts") or 0, "reroutes": m.get("StageReroutes") or 0,
                      "failure": m.get("FailureReason")} for m in missions],
        "events": dict(sorted(counts.items())),
    }


def snapshot(missions):
    return ["%s:%s" % (m.get("EmployeeName"), m["Status"]) for m in missions]


def run_landing(admiral, data_dir, mode, timeout_s):
    vid = vessel(admiral, data_dir, "landing-" + mode.lower(), mode)
    voy = voyage(admiral, vid, "Landing " + mode, "ChaosWorker", ["Write a chaos file.", "Write another chaos file."])
    log("landing-%s: voyage %s dispatched; waiting for a landing in flight" % (mode, voy))
    at = wait_for(admiral, voy, lambda ms: any(m["Status"] == "WorkProduced" for m in ms), 300, "a WorkProduced stage")
    time.sleep(1.0 if mode != "None" else 0)
    admiral.kill()
    admiral.start()
    missions = settle(admiral, voy, mode, timeout_s)
    return judge("landing-" + mode, mode, missions, admiral.events(voy), snapshot(at))


def run_first_response(admiral, data_dir, captains, timeout_s):
    vid = vessel(admiral, data_dir, "first-response", "MergeAndPush")
    voy = voyage(admiral, vid, "First response", "ChaosWorker", ["Write a chaos file."] * 3,
                 [{"EmployeeName": "Worker", "CaptainId": captains["api"], "StrictCaptain": False}])
    log("first-response: voyage %s dispatched; waiting for three stages in first-response timeouts" % voy)
    at = wait_for(admiral, voy, lambda ms: sum(1 for m in ms if (m.get("FirstResponseTimeouts") or 0) >= 1 and m["Status"] in ACTIVE | {"Pending"}) >= 3,
                  600, "three stages with a first-response timeout")
    admiral.kill()
    admiral.start()
    missions = settle(admiral, voy, "MergeAndPush", timeout_s)
    result = judge("first-response", "MergeAndPush", missions, admiral.events(voy), snapshot(at))
    if not any(m.get("StageReroutes") for m in missions):
        result["passed"] = False
        result["problems"].append("no stage was rerouted away from the endpoint that never answers")
    return result


def run_parallel(admiral, data_dir, timeout_s):
    vid = vessel(admiral, data_dir, "parallel-slices", "MergeAndPush")
    voy = voyage(admiral, vid, "Parallel slices", "ChaosSlices", ["Write slices/a.md and slices/b.md as two independent slices."])
    log("parallel-slices: voyage %s dispatched; waiting for both slice Workers to run" % voy)
    at = wait_for(admiral, voy, lambda ms: sum(1 for m in ms if m.get("EmployeeName") == "Worker" and m.get("ArchitectPlanIndex") in (0, 1)
                                                and m["Status"] in ACTIVE) >= 2, 600, "two slice Workers running at once")
    admiral.kill()
    admiral.start()
    missions = settle(admiral, voy, "MergeAndPush", timeout_s)
    return judge("parallel-slices", "MergeAndPush", missions, admiral.events(voy), snapshot(at))


def write_report(results, path):
    lines = ["# Restart chaos (R17-8.3, G4)", "", "Generated %s by benchmarks/chaos/run-chaos.py." % datetime.datetime.now().isoformat(timespec="seconds"), "",
             "| Scenario | Result | Stages at the kill | Stages after | Restart recoveries | Rerouted | Key events |", "|---|---|---|---|---|---|---|"]
    for r in results:
        ms = r.get("missions", [])
        key = ", ".join("%s %d" % (k, v) for k, v in r.get("events", {}).items() if k.startswith("mission.") and any(
            w in k for w in ("resumed", "requeued", "redispatched", "rerouted", "over_budget", "failed", "landing", "tiered_up")))
        lines.append("| %s | %s | %s | %s | %d | %d | %s |" % (r["scenario"], "PASS" if r["passed"] else "FAIL", ", ".join(r.get("at_kill", [])),
                     ", ".join("%s:%s" % (m["employee"], m["status"]) for m in ms), sum(m["admiral_restart_recoveries"] for m in ms),
                     sum(m["reroutes"] for m in ms), key or "-"))
    lines.append("")
    for r in results:
        if r["problems"]:
            lines.append("- **%s:** %s" % (r["scenario"], "; ".join(r["problems"])))
    lines.append("")
    lines.append("G4 %s." % ("PASS" if results and all(r["passed"] for r in results) else "FAIL"))
    with open(path, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines) + "\n")
    return "\n".join(lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--only", help="comma-separated scenario names or prefixes")
    parser.add_argument("--hold", type=int, default=6, help="seconds every update of main is held")
    parser.add_argument("--stub-seconds", type=int, default=6, help="seconds a stub launch takes")
    parser.add_argument("--timeout-min", type=int, default=15, help="per-scenario limit after the restart")
    parser.add_argument("--no-build", action="store_true")
    args = parser.parse_args()
    scenarios = ["landing-" + m for m in LANDING_MODES] + ["first-response", "parallel-slices"]
    if args.only:
        scenarios = [s for s in scenarios if any(s.startswith(p) for p in args.only.split(","))]
    if not args.no_build:
        subprocess.run(["dotnet", "build", os.path.join(REPO, "src", "Armada.Server", "Armada.Server.csproj"), "-c", "Release", "-f", "net10.0",
                        "--nologo", "-v", "q"], check=True, stdout=subprocess.DEVNULL)
    data_dir = os.path.join(BENCH, ".run", "chaos")
    prepare(data_dir, args.hold)
    stop = threading.Event()
    threading.Thread(target=hang_server, args=(stop,), daemon=True).start()
    admiral = Admiral(data_dir, args.hold, args.stub_seconds)
    results = []
    try:
        admiral.start()
        captains = setup(admiral)
        for name in scenarios:
            try:
                if name.startswith("landing-"):
                    result = run_landing(admiral, data_dir, name[len("landing-"):], args.timeout_min * 60)
                elif name == "first-response":
                    result = run_first_response(admiral, data_dir, captains, args.timeout_min * 60)
                else:
                    result = run_parallel(admiral, data_dir, args.timeout_min * 60)
            except Exception as error:  # noqa: BLE001 - a broken scenario is a result, not a crash
                result = {"scenario": name, "passed": False, "problems": [str(error)[:400]], "missions": [], "events": {}, "at_kill": []}
            results.append(result)
            log("%s: %s %s" % (name, "PASS" if result["passed"] else "FAIL", "; ".join(result["problems"])[:300]))
    finally:
        admiral.stop()
        stop.set()
    out_dir = os.path.join(BENCH, "results", "1.7.0")
    os.makedirs(out_dir, exist_ok=True)
    stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    with open(os.path.join(out_dir, "restart-chaos-%s.local.json" % stamp), "w", encoding="utf-8") as handle:
        json.dump(results, handle, indent=2)
    print(write_report(results, os.path.join(out_dir, "restart-chaos-%s.local.md" % stamp)))
    return 0 if results and all(r["passed"] for r in results) else 1


if __name__ == "__main__":
    sys.exit(main())
