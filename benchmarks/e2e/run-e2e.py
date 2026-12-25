#!/usr/bin/env python3
"""End-to-end matrix: real voyages that land on a temporary GitHub repository.

Each cell is one task run by one staffing (which model fills the Plan, Build, Test and Judge stages). A cell gets its
own branch on the temporary repository, cut from the task's seed (an empty project or an existing codebase), and its own
vessel on the Admiral whose default branch is that branch, with landing mode MergeAndPush. After the voyage ends the
driver fetches the branch from GitHub and grades it: the repository's own tests must pass and the task's hidden
acceptance tests (never shown to the captains) must pass.

Standard library only. Commands:

  run-e2e.py setup   --matrix M --state S          create the private repository and push the seeds
  run-e2e.py run     --matrix M --state S          dispatch and grade every cell not yet graded (resumable)
  run-e2e.py report  --state S                     write the summary (also written at the end of run)
  run-e2e.py cleanup --state S [--keep-repo]       delete the cell vessels and the repository

The Admiral token comes from ARMADA_E2E_TOKEN (default "default", a local Admiral's bearer token).
"""

import argparse
import datetime
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.parse
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
TERMINAL = {"Complete", "Failed", "Cancelled", "LandingFailed"}
RUNNING = {"Assigned", "InProgress", "Verifying", "Testing", "PullRequestOpen"}
PIPELINE = "E2E-Full"
# The four stages, by duty. Matrix files name a stage by its duty; the 1.x names (Architect, Worker, TestEngineer) still
# work and mean the same stage.
STAGES = ["Plan", "Build", "Test", "Judge"]
LEGACY_STAGE_NAMES = {"Architect": "Plan", "Worker": "Build", "TestEngineer": "Test", "Test Engineer": "Test"}
# The employee that holds each duty: its 2.0 name first (a fresh Admiral), then its 1.x name (an Admiral upgraded from
# 1.x that kept it). The driver asks the Admiral which one it has.
STAGE_EMPLOYEES = {
    "Plan": ["Principal Architect", "Architect"],
    "Build": ["Software Engineer", "Worker"],
    "Test": ["QA Engineer", "Test Engineer", "TestEngineer"],
    "Judge": ["Code Reviewer", "Judge"],
}
TEST_COMMAND = "python3 -m unittest discover -s tests -t ."
# 1.7.0 events the report counts per cell: time budgets, reroutes and tier-ups, plan sizing, landing conflicts,
# speed routing, and the recovery owner's actions.
KEY_EVENTS = [
    "mission.stage_over_budget", "mission.stage_rerouted", "mission.stage_tiered_up_for_time", "mission.tiered_up",
    "voyage.plan_over_cap", "mission.landing_conflict_rework", "mission.routing_speed", "mission.restarted",
    "mission.orphan_recovered", "mission.landing_handoff_requeued", "voyage.blockers_changed",
]
RESCUE_EVENTS = ("mission.stage_rerouted", "mission.stage_tiered_up_for_time", "mission.tiered_up")
CAUSES = [("model_timeout", "ModelTimeoutRecoveries"), ("process_exit", "ProcessExitRecoveries"),
          ("admiral_restart", "AdmiralRestartRecoveries"), ("host_lost", "HostLostRecoveries")]


def log(message):
    sys.stderr.write("[e2e %s] %s\n" % (datetime.datetime.now(datetime.timezone.utc).strftime("%H:%M:%S"), message))
    sys.stderr.flush()


def sh(args, cwd=None, check=True, timeout=600):
    result = subprocess.run(args, cwd=cwd, capture_output=True, text=True, timeout=timeout)
    if check and result.returncode != 0:
        raise RuntimeError("%s failed (%d): %s" % (" ".join(args[:3]), result.returncode, (result.stderr or result.stdout).strip()[-800:]))
    return result


class Admiral:
    def __init__(self, url, token):
        self.url = url.rstrip("/")
        self.headers = {"Authorization": "Bearer " + token, "Content-Type": "application/json"}

    def call(self, method, path, body=None, retries=30):
        data = None if body is None else json.dumps(body).encode("utf-8")
        for attempt in range(retries):
            request = urllib.request.Request(self.url + path, data=data, headers=self.headers, method=method)
            try:
                with urllib.request.urlopen(request, timeout=120) as response:
                    text = response.read().decode("utf-8")
                    return json.loads(text) if text else None
            except urllib.error.HTTPError as error:
                detail = error.read().decode("utf-8", "replace")
                if error.code >= 500 and attempt < retries - 1:
                    time.sleep(10)
                    continue
                raise RuntimeError("%s %s -> %d %s" % (method, path, error.code, detail[:600]))
            except (urllib.error.URLError, ConnectionError, TimeoutError) as error:
                if attempt == retries - 1:
                    raise
                log("Admiral unreachable (%s); retrying" % (error,))
                time.sleep(10)

    def objects(self, path):
        data = self.call("GET", path)
        return data.get("Objects", data) if isinstance(data, dict) else data


def load_json(path, default=None):
    if not os.path.exists(path):
        return default
    with open(path, "r", encoding="utf-8") as handle:
        return json.load(handle)


def save_json(path, data):
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8") as handle:
        json.dump(data, handle, indent=2, sort_keys=True)
    os.replace(tmp, path)


def load_tasks(matrix):
    tasks = []
    for task_id in matrix["tasks"]:
        task = load_json(os.path.join(HERE, "tasks", task_id, "task.json"))
        task["id"] = task_id
        tasks.append(task)
    return tasks


def cells(matrix):
    """Every (staffing, task, run) cell, interleaved so each staffing and task advances together."""
    out = []
    for run in range(1, int(matrix.get("runs", 1)) + 1):
        for task_id in matrix["tasks"]:
            for staffing in matrix["staffings"]:
                out.append({"id": "%s--%s--r%d" % (staffing["name"], task_id, run), "staffing": staffing["name"], "task": task_id, "run": run})
    return out


# ---------------------------------------------------------------- setup

def cmd_setup(args):
    state = load_json(args.state, {})
    if state.get("repo"):
        log("repository already set up: " + state["repo"])
        return 0
    owner = args.owner or sh(["gh", "api", "user", "--jq", ".login"]).stdout.strip()
    name = args.repo_name or "armada-e2e-" + datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%d-%H%M")
    full = owner + "/" + name
    sh(["gh", "repo", "create", full, "--private", "--description", "Temporary: Armada end-to-end test matrix (deleted after the run)"])
    state.update({"repo": full, "url": "https://github.com/%s.git" % full, "created_utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "seeds": {}, "vessels": {}, "results": {}})
    save_json(args.state, state)
    log("created private repository " + full)

    work = tempfile.mkdtemp(prefix="armada-e2e-seed-")
    try:
        sh(["git", "init", "-q", "-b", "main"], cwd=work)
        sh(["git", "config", "user.name", "Armada E2E"], cwd=work)
        sh(["git", "config", "user.email", "armada-e2e@localhost"], cwd=work)
        sh(["git", "remote", "add", "origin", state["url"]], cwd=work)
        first = True
        for seed in ("fresh", "existing"):
            branch = "seed/" + seed
            if first:
                sh(["git", "checkout", "-q", "-b", branch], cwd=work)
            else:
                sh(["git", "checkout", "-q", "--orphan", branch], cwd=work)
                sh(["git", "rm", "-rq", "--cached", "."], cwd=work, check=False)
            for entry in os.listdir(work):
                if entry != ".git":
                    path = os.path.join(work, entry)
                    shutil.rmtree(path) if os.path.isdir(path) else os.remove(path)
            source = os.path.join(HERE, "seeds", seed)
            for entry in os.listdir(source):
                if entry == "__pycache__":
                    continue
                src = os.path.join(source, entry)
                dst = os.path.join(work, entry)
                shutil.copytree(src, dst, ignore=shutil.ignore_patterns("__pycache__")) if os.path.isdir(src) else shutil.copy2(src, dst)
            sh(["git", "add", "-A"], cwd=work)
            sh(["git", "commit", "-q", "-m", "Seed: " + seed], cwd=work)
            state["seeds"][seed] = sh(["git", "rev-parse", "HEAD"], cwd=work).stdout.strip()
            sh(["git", "push", "-q", "origin", branch], cwd=work)
            if first:
                sh(["git", "push", "-q", "origin", branch + ":refs/heads/main"], cwd=work)
                first = False
        save_json(args.state, state)
        log("pushed seeds: " + ", ".join("%s=%s" % (k, v[:8]) for k, v in state["seeds"].items()))
    finally:
        shutil.rmtree(work, ignore_errors=True)
    return 0


# ---------------------------------------------------------------- run

def pipeline_name(matrix):
    return (matrix.get("pipeline") or {}).get("name") or PIPELINE


def stage_duty(key):
    """The duty a matrix names a stage by: the duty itself, or the 1.x employee name that did it."""
    return LEGACY_STAGE_NAMES.get(key, key)


def normalize_matrix(matrix):
    """Rewrite the stage keys of a matrix (staffing roles, preferred, pipeline stage settings) to duties, so a matrix
    written with the 1.x names works the same."""
    for staffing in matrix.get("staffings") or []:
        staffing["roles"] = dict((stage_duty(k), v) for k, v in (staffing.get("roles") or {}).items())
        if staffing.get("preferred"):
            staffing["preferred"] = [stage_duty(k) for k in staffing["preferred"]]
    pipeline = matrix.get("pipeline") or {}
    if pipeline.get("stages"):
        pipeline["stages"] = dict((stage_duty(k), v) for k, v in pipeline["stages"].items())
    return matrix


def is_test_stage(mission):
    """A Test stage's mission: by its duty, or for a mission recorded without one, by the employee name."""
    if mission.get("duty"):
        return mission["duty"] == "Test"
    return mission.get("employee") in STAGE_EMPLOYEES["Test"]


def stage_employees(admiral):
    """The employee of each duty on this Admiral: the first of its known names that the Admiral has."""
    found = {}
    for duty in STAGES:
        for name in STAGE_EMPLOYEES[duty]:
            try:
                employee = admiral.call("GET", "/api/v1/employees/by-name/" + urllib.parse.quote(name, safe=""), retries=2)
            except RuntimeError:
                continue
            if employee and employee.get("Name"):
                found[duty] = employee["Name"]
                break
        if duty not in found:
            raise SystemExit("the Admiral has no employee for the %s stage (looked for %s)" % (duty, ", ".join(STAGE_EMPLOYEES[duty])))
    return found


def pipeline_stages(matrix, employees):
    """The four stages, each with its duty, the Admiral's employee for it, and the matrix's stage time settings
    (StageBudgetMinutes, FirstResponseTimeoutMs, OverrunAction) when it names any."""
    settings = (matrix.get("pipeline") or {}).get("stages") or {}
    stages = []
    for i, duty in enumerate(STAGES):
        stage = {"Order": i + 1, "EmployeeName": employees[duty], "Duty": duty}
        stage.update(settings.get(duty) or {})
        stages.append(stage)
    return stages


def ensure_pipeline(admiral, matrix, employees):
    """Create the matrix's pipeline, or bring an existing one's stage time settings in line with the matrix."""
    name = pipeline_name(matrix)
    stages = pipeline_stages(matrix, employees)
    for pipeline in admiral.objects("/api/v1/pipelines"):
        if pipeline.get("Name") == name:
            if (matrix.get("pipeline") or {}).get("stages"):
                admiral.call("PUT", "/api/v1/pipelines/" + urllib.parse.quote(name, safe=""), {"Stages": stages})
                log("applied stage settings to pipeline " + name)
            return
    admiral.call("POST", "/api/v1/pipelines", {
        "Name": name,
        "Description": "End-to-end matrix: Plan, then Build, then Test, then Judge.",
        "Stages": stages,
    })
    log("created pipeline " + name)


def check_matrix(matrix):
    normalize_matrix(matrix)
    for staffing in matrix["staffings"]:
        unknown = set(staffing["roles"]) - set(STAGES)
        if unknown:
            raise SystemExit("staffing %s names stage(s) that are not %s: %s" % (staffing["name"], ", ".join(STAGES), ", ".join(sorted(unknown))))
        unknown = set(staffing.get("preferred") or []) - set(staffing["roles"])
        if unknown:
            raise SystemExit("staffing %s lists preferred role(s) it does not staff: %s" % (staffing["name"], ", ".join(sorted(unknown))))


def captain_ids(admiral, matrix):
    by_name = {c["Name"]: c["Id"] for c in admiral.objects("/api/v1/captains")}
    ids = {}
    for role, name in matrix["roles"].items():
        if name not in by_name:
            raise RuntimeError("role %s names captain %r, which the Admiral does not have" % (role, name))
        ids[role] = by_name[name]
    return ids


def ensure_cell(admiral, state, cell, task):
    """Cut the cell's branch from its seed and create its vessel (idempotent)."""
    branch = "e2e/" + cell["id"]
    if cell["id"] in state["vessels"]:
        return state["vessels"][cell["id"]]
    seed = state["seeds"][task["scenario"]]
    work = tempfile.mkdtemp(prefix="armada-e2e-cut-")
    try:
        sh(["git", "init", "-q"], cwd=work)
        sh(["git", "fetch", "-q", state["url"], "seed/" + task["scenario"]], cwd=work)
        sh(["git", "push", "-q", "-f", state["url"], seed + ":refs/heads/" + branch], cwd=work)
    finally:
        shutil.rmtree(work, ignore_errors=True)
    vessel = admiral.call("POST", "/api/v1/vessels", {
        "Name": "e2e-" + cell["id"],
        "RepoUrl": state["url"],
        "DefaultBranch": branch,
        "LandingMode": "MergeAndPush",
        "TestCommand": TEST_COMMAND,
        "ProjectContext": "Python 3, standard library only. Tests: " + TEST_COMMAND,
        "MaxParallelVoyages": 1,
    })
    state["vessels"][cell["id"]] = {"id": vessel["Id"], "branch": branch, "seed": seed}
    return state["vessels"][cell["id"]]


def dispatch(admiral, cell, task, vessel, staffing, captains, pipeline, employees):
    # A role is a strict pin unless the staffing lists it as preferred: a preferred captain can be rerouted away from
    # when its stage runs over budget; a strict pin is held for a person instead (R17-4.5).
    preferred = set(staffing.get("preferred") or [])
    assignments = [{"EmployeeName": employees[duty], "CaptainId": captains[role], "StrictCaptain": duty not in preferred}
                   for duty, role in staffing["roles"].items()]
    voyage = admiral.call("POST", "/api/v1/voyages", {
        "Title": "E2E %s" % cell["id"],
        "Description": task["title"],
        "VesselId": vessel["id"],
        "Missions": [{"Title": task["title"], "Description": task["prompt"]}],
        "Pipeline": pipeline,
        "CaptainAssignments": assignments,
        "LandingMode": "MergeAndPush",
    })
    return voyage["Id"]


def voyage_missions(admiral, voyage_id):
    data = admiral.call("POST", "/api/v1/missions/enumerate", {"MaxResults": 100, "VoyageId": voyage_id})
    return [m for m in data.get("Objects", []) if m.get("VoyageId") == voyage_id]


def record_blockers(admiral, cell_state, now):
    """Remember every blocker reason the voyage showed while it ran: first and last time seen, polls seen, and the
    first sentence. A 1.6.0 Admiral has no blockers route; that is not an error."""
    try:
        report = admiral.call("GET", "/api/v1/voyages/%s/blockers" % cell_state["voyage"], retries=2) or {}
    except Exception:  # noqa: BLE001 - blockers are evidence, not control
        return
    seen = cell_state.setdefault("blockers", {})
    for blocker in report.get("Blockers") or []:
        reason = blocker.get("Reason") or "Unknown"
        entry = seen.setdefault(reason, {"first_min": round((now - cell_state["dispatched_at"]) / 60.0, 1), "polls": 0,
                                         "employee": blocker.get("EmployeeName"),
                                         "sentence": (blocker.get("Summary") or "")[:240]})
        entry["polls"] += 1
        entry["last_min"] = round((now - cell_state["dispatched_at"]) / 60.0, 1)


def voyage_events(admiral, voyage_id):
    """Every event of the voyage, counted by type, and the 1.7.0 key events in order."""
    counts = {}
    key = []
    following = ""
    for _ in range(50):
        data = admiral.call("GET", "/api/v1/events?voyageId=%s&maxResults=500%s" % (voyage_id, following), retries=3) or {}
        objects = data.get("Objects", []) if isinstance(data, dict) else data
        for e in objects:
            if e.get("VoyageId") not in (None, voyage_id):
                continue
            kind = e.get("EventType") or ""
            counts[kind] = counts.get(kind, 0) + 1
            if kind in KEY_EVENTS and kind != "voyage.blockers_changed":
                key.append({"type": kind, "mission": e.get("MissionId"), "captain": e.get("CaptainId"),
                            "utc": e.get("CreatedUtc"), "message": (e.get("Message") or "")[:300]})
        if not isinstance(data, dict) or not data.get("ContinuationToken"):
            break
        following = "&continuationToken=" + data["ContinuationToken"]
    key.sort(key=lambda x: x.get("utc") or "")
    return counts, key


def settle(admiral, cell_state, missions, now, timeout_s, review_grace_s):
    """Return a finish reason, or None while the voyage is still moving."""
    if missions and all(m["Status"] in TERMINAL for m in missions):
        return "terminal"
    if now - cell_state["dispatched_at"] > timeout_s:
        return "timeout"
    # A Pending stage whose dependency has produced its work is waiting for a captain (a strict assignment to a busy
    # captain queues), not held; only a voyage with nothing running and nothing ready to run is held for review.
    status_of = dict((m["Id"], m["Status"]) for m in missions)
    ready = [m for m in missions if m["Status"] == "Pending"
             and status_of.get(m.get("DependsOnMissionId") or "", "Complete") in ("WorkProduced", "Complete")]
    running = [m for m in missions if m["Status"] in RUNNING] + ready
    # Blocked is a stage held for a person, for example over its time budget with no captain to reroute to.
    if not running and any(m["Status"] in ("Review", "WorkProduced", "Blocked") for m in missions):
        last = max(m.get("LastUpdateUtc") or "" for m in missions)
        if last and last != cell_state.get("last_change"):
            cell_state["last_change"] = last
            cell_state["still_since"] = now
        elif now - cell_state.get("still_since", now) > review_grace_s:
            return "held"
    return None


def cancel_open(admiral, missions):
    for m in missions:
        if m["Status"] not in TERMINAL:
            try:
                admiral.call("DELETE", "/api/v1/missions/" + m["Id"], retries=2)
            except Exception as error:  # noqa: BLE001 - report and continue
                log("could not cancel %s: %s" % (m["Id"], error))


def run_tests(directory, start_dir):
    result = subprocess.run([sys.executable, "-m", "unittest", "discover", "-s", start_dir, "-t", "."], cwd=directory, capture_output=True, text=True, timeout=300)
    tail = (result.stderr or "").strip().splitlines()
    ran = 0
    for line in tail:
        if line.startswith("Ran "):
            try:
                ran = int(line.split()[1])
            except ValueError:
                pass
    failed = 0
    for line in tail:
        if line.startswith("FAILED"):
            for part in line.replace("(", " ").replace(")", " ").replace(",", " ").split():
                if "=" in part:
                    failed += int(part.split("=")[1])
    return {"ok": result.returncode == 0, "ran": ran, "failed": failed if result.returncode != 0 else 0, "tail": "\n".join(tail[-12:])}


def grade(state, cell, task, vessel, missions):
    out = {"landed": False}
    work = tempfile.mkdtemp(prefix="armada-e2e-grade-")
    try:
        sh(["git", "clone", "-q", "--branch", vessel["branch"], "--single-branch", state["url"], work])
        head = sh(["git", "rev-parse", "HEAD"], cwd=work).stdout.strip()
        out["head"] = head
        out["landed"] = head != vessel["seed"]
        out["commits"] = int(sh(["git", "rev-list", "--count", vessel["seed"] + ".." + head], cwd=work).stdout.strip() or 0)
        changed = sh(["git", "diff", "--name-only", vessel["seed"], head], cwd=work).stdout.split()
        out["files_changed"] = len(changed)
        test_files = [f for f in changed if f.startswith("tests/") and os.path.basename(f).startswith("test") and f.endswith(".py")]
        out["test_files_changed"] = len(test_files)
        out["visible"] = run_tests(work, "tests") if os.path.isdir(os.path.join(work, "tests")) else {"ok": False, "ran": 0, "failed": 0, "tail": "no tests/ directory"}
        hidden_dir = os.path.join(work, "_hidden_acceptance")
        os.makedirs(hidden_dir)
        open(os.path.join(hidden_dir, "__init__.py"), "w").close()
        source = os.path.join(HERE, "tasks", task["id"], "hidden")
        for name in os.listdir(source):
            if name.endswith(".py"):
                shutil.copy2(os.path.join(source, name), hidden_dir)
        out["hidden"] = run_tests(work, "_hidden_acceptance")
    except Exception as error:  # noqa: BLE001 - grading problems are reported, not fatal
        out["grade_error"] = str(error)[:600]
    finally:
        shutil.rmtree(work, ignore_errors=True)
    return out


def summarize_missions(missions):
    rows = []
    for m in sorted(missions, key=lambda x: x.get("CreatedUtc") or ""):
        rows.append({
            "id": m["Id"], "employee": m.get("EmployeeName"), "duty": m.get("Duty"), "status": m["Status"], "captain": m.get("CaptainId"),
            "rework": m.get("ReworkRound") or 0, "tier_ups": m.get("TierUpCount") or 0,
            "redispatch": m.get("RedispatchAttempts") or 0, "failure_kind": m.get("FailureKind"),
            "failure": (m.get("FailureReason") or "")[:300],
            "reroutes": m.get("StageReroutes") or 0, "first_response_timeouts": m.get("FirstResponseTimeouts") or 0,
            "stage_elapsed_ms": m.get("StageElapsedMs") or 0,
            "prompt_chars": m.get("PromptChars"), "prompt_tokens": m.get("PromptTokens"),
            "recoveries": dict((cause, m.get(field) or 0) for cause, field in CAUSES),
        })
    return rows


def outcome_of(result):
    if result.get("finish") == "dispatch_error":
        return "Infra"
    g = result.get("grade", {})
    hidden_ok = g.get("hidden", {}).get("ok")
    visible_ok = g.get("visible", {}).get("ok")
    if result.get("voyage_complete") and g.get("landed") and hidden_ok and visible_ok:
        return "Pass"
    if g.get("landed") and hidden_ok:
        return "Pass*"  # the code is right but the voyage did not end cleanly or the repository's own tests fail
    return "Fail"


def cmd_run(args):
    matrix = load_json(args.matrix)
    check_matrix(matrix)
    state = load_json(args.state)
    if not state or not state.get("repo"):
        raise SystemExit("run setup first")
    admiral = Admiral(args.url, os.environ.get("ARMADA_E2E_TOKEN", "default"))
    employees = stage_employees(admiral)
    log("stage employees: " + ", ".join("%s %s" % (d, employees[d]) for d in STAGES))
    ensure_pipeline(admiral, matrix, employees)
    pipeline = pipeline_name(matrix)
    captains = captain_ids(admiral, matrix)
    tasks = {t["id"]: t for t in load_tasks(matrix)}
    staffings = {s["name"]: s for s in matrix["staffings"]}
    todo = [c for c in cells(matrix) if c["id"] not in state["results"]]
    if args.only:
        todo = [c for c in todo if any(part in c["id"] for part in args.only.split(","))]
    inflight = state.setdefault("inflight", {})
    todo = [c for c in todo if c["id"] not in inflight]
    if args.defer:
        # Cells that queue on one slow captain go last, so they do not hold every slot while other captains sit idle.
        deferred = args.defer.split(",")
        todo = sorted(todo, key=lambda c: any(part in c["id"] for part in deferred))
    log("%d cell(s) to run, %d in flight, %d done; concurrency %d" % (len(todo), len(inflight), len(state["results"]), args.concurrency))
    timeout_s = (args.timeout_min or int(matrix.get("timeoutMinutes", 120))) * 60
    while todo or inflight:
        while todo and len(inflight) < args.concurrency:
            cell = todo.pop(0)
            task = tasks[cell["task"]]
            try:
                vessel = ensure_cell(admiral, state, cell, task)
                voyage_id = dispatch(admiral, cell, task, vessel, staffings[cell["staffing"]], captains, pipeline, employees)
                inflight[cell["id"]] = dict(cell, voyage=voyage_id, dispatched_at=time.time())
                log("dispatched %s as %s" % (cell["id"], voyage_id))
            except Exception as error:  # noqa: BLE001
                state["results"][cell["id"]] = dict(cell, finish="dispatch_error", error=str(error)[:800], outcome="Infra")
                log("dispatch failed for %s: %s" % (cell["id"], error))
            save_json(args.state, state)
        time.sleep(args.poll)
        now = time.time()
        for cell_id in list(inflight):
            cell_state = inflight[cell_id]
            missions = voyage_missions(admiral, cell_state["voyage"])
            finish = settle(admiral, cell_state, missions, now, timeout_s, args.review_grace_min * 60)
            if not finish:
                record_blockers(admiral, cell_state, now)
                save_json(args.state, state)
                continue
            if finish != "terminal":
                cancel_open(admiral, missions)
                time.sleep(3)
                missions = voyage_missions(admiral, cell_state["voyage"])
            task = tasks[cell_state["task"]]
            vessel = state["vessels"][cell_id]
            result = dict((k, v) for k, v in cell_state.items() if k not in ("last_change", "still_since"))
            result["finish"] = finish
            result["minutes"] = round((now - cell_state["dispatched_at"]) / 60.0, 1)
            result["missions"] = summarize_missions(missions)
            try:
                result["event_counts"], result["events"] = voyage_events(admiral, cell_state["voyage"])
            except Exception as error:  # noqa: BLE001 - events are evidence, not control
                result["event_counts"], result["events"] = {}, []
                log("could not read events of %s: %s" % (cell_state["voyage"], error))
            result["voyage_complete"] = bool(missions) and all(m["Status"] == "Complete" for m in missions)
            result["grade"] = grade(state, cell_state, task, vessel, missions)
            result["outcome"] = outcome_of(result)
            state["results"][cell_id] = result
            del inflight[cell_id]
            save_json(args.state, state)
            g = result["grade"]
            log("%-55s %-5s finish=%-8s %5.1f min hidden %s/%s" % (cell_id, result["outcome"], finish, result["minutes"],
                g.get("hidden", {}).get("ran", 0) - g.get("hidden", {}).get("failed", 0), g.get("hidden", {}).get("ran", 0)))
    write_report(state, matrix, args.state)
    return 0


# ---------------------------------------------------------------- report

def write_report(state, matrix, state_path):
    results = state.get("results", {})
    staffings = [s["name"] for s in matrix["staffings"]]
    kinds = {s["name"]: s.get("kind", "") for s in matrix["staffings"]}
    tasks = matrix["tasks"]
    scenario = {t["id"]: t["scenario"] for t in load_tasks(matrix)}
    lines = ["# Armada end-to-end matrix", "",
             "Repository: %s (private, temporary). Generated %s UTC." % (state.get("repo"), datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%d %H:%M")), "",
             "Pass: the voyage completed, landed on GitHub, the repository's tests pass and every hidden acceptance test passes. "
             "Pass*: the landed code passes the hidden tests but the voyage did not end cleanly or the repository's own tests fail. "
             "Cells show outcome, hidden tests passed / run, and minutes.", ""]
    lines.append("| Staffing | Kind | " + " | ".join(tasks) + " | Pass |")
    lines.append("|---|---|" + "---|" * len(tasks) + "---|")

    def cell_text(r):
        if not r:
            return "-"
        h = r.get("grade", {}).get("hidden", {})
        return "%s %d/%d %.0fm" % (r.get("outcome"), h.get("ran", 0) - h.get("failed", 0), h.get("ran", 0), r.get("minutes", 0))

    groups = {}
    for s in staffings:
        row = []
        passed = total = 0
        for t in tasks:
            rs = [r for r in results.values() if r.get("staffing") == s and r.get("task") == t]
            row.append("<br>".join(cell_text(r) for r in sorted(rs, key=lambda x: x.get("run", 0))) or "-")
            for r in rs:
                total += 1
                ok = r.get("outcome") == "Pass"
                passed += ok
                for key in (kinds[s], kinds[s] + " / " + scenario[t], scenario[t]):
                    g = groups.setdefault(key, [0, 0])
                    g[0] += ok
                    g[1] += 1
        lines.append("| %s | %s | %s | %d/%d |" % (s, kinds[s], " | ".join(row), passed, total))
    lines += ["", "| Group | Pass |", "|---|---|"]
    for key in sorted(groups):
        lines.append("| %s | %d/%d |" % (key, groups[key][0], groups[key][1]))

    lines += ["", "## Failures", ""]
    for cell_id in sorted(results):
        r = results[cell_id]
        if r.get("outcome") == "Pass":
            continue
        g = r.get("grade", {})
        bad = [m for m in r.get("missions", []) if m["status"] != "Complete"]
        detail = "; ".join("%s %s%s" % (m["employee"], m["status"], (": " + m["failure"][:160]) if m["failure"] else "") for m in bad) or r.get("error", "")
        lines.append("- **%s** (%s, finish %s, landed %s, visible tests %s, hidden %s): %s" % (
            cell_id, r.get("outcome"), r.get("finish"), g.get("landed"), g.get("visible", {}).get("ok"), g.get("hidden", {}).get("ok"), detail))
    rework = sum(m["rework"] > 0 for r in results.values() for m in r.get("missions", []))
    esc = sum(m["tier_ups"] for r in results.values() for m in r.get("missions", []))
    redis = sum(m["redispatch"] for r in results.values() for m in r.get("missions", []))
    lines += ["", "Stages reworked: %d. Tier-ups: %d. Redispatches: %d." % (rework, esc, redis), ""]
    lines += report_reliability(results)
    lines += report_prompts(results, tasks)
    lines += report_gates(results, matrix)
    path = os.path.splitext(state_path)[0] + "-report.md"
    with open(path, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))
    log("report: " + path)
    return path


def median(values):
    values = sorted(v for v in values if v is not None)
    if not values:
        return None
    middle = len(values) // 2
    return values[middle] if len(values) % 2 else (values[middle - 1] + values[middle]) / 2.0


def rescue_events(r):
    counts = r.get("event_counts") or {}
    return sum(counts.get(kind, 0) for kind in RESCUE_EVENTS) or sum(m.get("reroutes", 0) for m in r.get("missions", []))


def report_reliability(results):
    """Per cell: time budget events, reroutes, tier-ups, recoveries by cause, and the blockers the voyage showed."""
    lines = ["## Time budgets, reroutes and recovery", "",
             "Over budget, rerouted and tiered up for time count events; recoveries are the stages' per-cause counters "
             "(model timeout / process exit / Admiral restart / host lost); blockers are the reasons the voyage showed while "
             "it ran, with the minute first seen.", "",
             "| Cell | Outcome | Min | Over budget | Rerouted | Tiered up for time | Tier-ups | Recoveries | Plan over cap | Blockers |",
             "|---|---|---|---|---|---|---|---|---|---|"]
    totals = {"over": 0, "rerouted": 0, "time": 0, "esc": 0, "cap": 0}
    cause_totals = dict((cause, 0) for cause, _ in CAUSES)
    blocker_totals = {}
    for cell_id in sorted(results):
        r = results[cell_id]
        counts = r.get("event_counts") or {}
        over = counts.get("mission.stage_over_budget", 0)
        rerouted = counts.get("mission.stage_rerouted", 0)
        for_time = counts.get("mission.stage_tiered_up_for_time", 0)
        esc = counts.get("mission.tiered_up", 0)
        cap = counts.get("voyage.plan_over_cap", 0)
        causes = dict((cause, sum(m.get("recoveries", {}).get(cause, 0) for m in r.get("missions", []))) for cause, _ in CAUSES)
        blockers = r.get("blockers") or {}
        for key, value in (("over", over), ("rerouted", rerouted), ("time", for_time), ("esc", esc), ("cap", cap)):
            totals[key] += value
        for cause in causes:
            cause_totals[cause] += causes[cause]
        for reason in blockers:
            blocker_totals[reason] = blocker_totals.get(reason, 0) + 1
        lines.append("| %s | %s | %.0f | %d | %d | %d | %d | %s | %d | %s |" % (
            cell_id, r.get("outcome"), r.get("minutes", 0), over, rerouted, for_time, esc,
            "/".join(str(causes[c]) for c, _ in CAUSES), cap,
            ", ".join("%s@%sm" % (reason, b.get("first_min")) for reason, b in sorted(blockers.items(), key=lambda x: x[1].get("first_min", 0))) or "-"))
    lines += ["", "Totals: over budget %d, rerouted %d, tiered up for time %d, tier-ups %d, plans over cap %d. "
              "Recoveries: %s. Cells that showed each blocker: %s." % (
                  totals["over"], totals["rerouted"], totals["time"], totals["esc"], totals["cap"],
                  ", ".join("%s %d" % (c, cause_totals[c]) for c, _ in CAUSES),
                  ", ".join("%s %d" % (k, v) for k, v in sorted(blocker_totals.items())) or "none"), ""]
    return lines


def report_prompts(results, tasks):
    """Median estimated prompt tokens per employee, and the Test stage's per task (G5)."""
    lines = ["## Prompt sizes", "", "Estimated tokens of the instructions each stage was last launched with (`PromptTokens`).", "",
             "| Employee | Stages measured | Median tokens | Largest |", "|---|---|---|---|"]
    by_employee = {}
    for r in results.values():
        for m in r.get("missions", []):
            if m.get("prompt_tokens"):
                by_employee.setdefault(m.get("employee") or "?", []).append(m["prompt_tokens"])
    for employee in sorted(by_employee):
        values = by_employee[employee]
        lines.append("| %s | %d | %.0f | %d |" % (employee, len(values), median(values), max(values)))
    if not by_employee:
        lines.append("| - | 0 | - | - |")
    lines += ["", "| Task | Test stage median tokens |", "|---|---|"]
    for t in tasks:
        values = [m["prompt_tokens"] for r in results.values() if r.get("task") == t for m in r.get("missions", [])
                  if is_test_stage(m) and m.get("prompt_tokens")]
        lines.append("| %s | %s |" % (t, "%.0f" % median(values) if values else "-"))
    return lines + [""]


def report_gates(results, matrix):
    """G2 and G5 verdicts when the matrix names its gates (matrix.release.json)."""
    gates = matrix.get("gates")
    if not gates:
        return []
    lines = ["## Release gate", ""]
    staffings = matrix["staffings"]
    cap = float(matrix.get("timeoutMinutes", 120))
    expected = len(matrix["tasks"]) * int(matrix.get("runs", 1))
    normal = [s["name"] for s in staffings if not s.get("rescue")]
    rescue = [s["name"] for s in staffings if s.get("rescue")]
    normal_results = [r for r in results.values() if r.get("staffing") in normal]
    normal_pass = sum(r.get("outcome") == "Pass" for r in normal_results)
    g2_normal = normal_pass == len(normal) * expected
    lines.append("- **G2, staffings without a rescue stage:** %d/%d Pass. %s" % (normal_pass, len(normal) * expected, "PASS" if g2_normal else "FAIL"))
    g2_rescue = True
    for name in rescue:
        rs = [r for r in results.values() if r.get("staffing") == name]
        finished = [r for r in rs if r.get("finish") == "terminal" and r.get("minutes", cap + 1) <= cap]
        events = sum(rescue_events(r) for r in rs)
        ok = len(finished) == expected and events >= 1
        g2_rescue = g2_rescue and ok
        lines.append("- **G2, %s:** %d/%d cells finished inside %.0f minutes (%s); reroutes and tier-ups: %d. %s" % (
            name, len(finished), expected, cap, ", ".join("%s %s %.0fm" % (r.get("task"), r.get("outcome"), r.get("minutes", 0)) for r in sorted(rs, key=lambda x: x.get("task"))),
            events, "PASS" if ok else "FAIL"))
    speed = gates.get("speed") or {}
    g5 = True
    for staffing, limit in sorted((speed.get("staffings") or {}).items()):
        rs = [r for r in results.values() if r.get("staffing") == staffing and r.get("task") == speed.get("task")]
        minutes = [r.get("minutes") for r in rs if r.get("outcome") == "Pass"]
        ok = bool(minutes) and max(minutes) <= float(limit)
        g5 = g5 and ok
        lines.append("- **G5, %s on %s:** %s minutes (limit %s). %s" % (staffing, speed.get("task"),
                     ", ".join("%.1f" % m for m in minutes) or "no Pass", limit, "PASS" if ok else "FAIL"))
    baseline = gates.get("testPromptBaselineTokens") or gates.get("testEngineerPromptBaselineTokens")
    if baseline:
        values = [m["prompt_tokens"] for r in results.values() for m in r.get("missions", [])
                  if is_test_stage(m) and m.get("prompt_tokens")]
        med = median(values)
        ok = med is not None and med <= float(baseline) / 2
        g5 = g5 and ok
        lines.append("- **G5, Test stage prompt:** median %s estimated tokens over %d stages, baseline %s, target at most %.0f. %s" % (
            "%.0f" % med if med is not None else "-", len(values), baseline, float(baseline) / 2, "PASS" if ok else "FAIL"))
    lines += ["", "G2 %s. G5 %s." % ("PASS" if g2_normal and g2_rescue else "FAIL", "PASS" if g5 else "FAIL"), ""]
    return lines


def cmd_report(args):
    state = load_json(args.state)
    print(open(write_report(state, load_json(args.matrix), args.state), encoding="utf-8").read())
    return 0


# ---------------------------------------------------------------- cleanup

def cmd_cleanup(args):
    state = load_json(args.state)
    admiral = Admiral(args.url, os.environ.get("ARMADA_E2E_TOKEN", "default"))
    for cell_id, inflight in list(state.get("inflight", {}).items()):
        cancel_open(admiral, voyage_missions(admiral, inflight["voyage"]))
    for cell_id, vessel in list(state.get("vessels", {}).items()):
        try:
            admiral.call("DELETE", "/api/v1/vessels/" + vessel["id"], retries=2)
            log("deleted vessel e2e-" + cell_id)
        except Exception as error:  # noqa: BLE001
            log("could not delete vessel %s: %s" % (vessel["id"], error))
    if state.get("repo") and not args.keep_repo:
        result = sh(["gh", "repo", "delete", state["repo"], "--yes"], check=False)
        if result.returncode != 0:
            log("could not delete %s: %s" % (state["repo"], result.stderr.strip()))
            log("grant the scope with: gh auth refresh -h github.com -s delete_repo, then run cleanup again")
            return 1
        log("deleted repository " + state["repo"])
        state["deleted_utc"] = datetime.datetime.now(datetime.timezone.utc).isoformat()
    save_json(args.state, state)
    return 0


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("command", choices=["setup", "run", "report", "cleanup"])
    parser.add_argument("--url", default="http://127.0.0.1:25160", help="Admiral URL")
    parser.add_argument("--matrix", default=os.path.join(HERE, "matrix.local.json"))
    parser.add_argument("--state", required=True, help="state file (JSON); the report is written beside it")
    parser.add_argument("--owner", help="GitHub owner for setup (default: the gh user)")
    parser.add_argument("--repo-name", help="repository name for setup (default: armada-e2e-<timestamp>)")
    parser.add_argument("--concurrency", type=int, default=6, help="voyages in flight at once")
    parser.add_argument("--timeout-min", type=int, help="per-voyage limit from dispatch (default: the matrix's timeoutMinutes, else 120)")
    parser.add_argument("--review-grace-min", type=int, default=10, help="a voyage held for review with nothing running this long is ended")
    parser.add_argument("--poll", type=int, default=20)
    parser.add_argument("--only", help="comma-separated substrings; run only matching cells")
    parser.add_argument("--defer", help="comma-separated substrings; run matching cells after all others")
    parser.add_argument("--keep-repo", action="store_true", help="cleanup: keep the GitHub repository")
    args = parser.parse_args()
    return {"setup": cmd_setup, "run": cmd_run, "report": cmd_report, "cleanup": cmd_cleanup}[args.command](args)


if __name__ == "__main__":
    sys.exit(main())
