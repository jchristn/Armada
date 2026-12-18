#!/usr/bin/env python3
"""Upgrade from a 1.x release: seed an older Admiral, start this build on its database, compare.

2.0.0 upgrades from 1.7.0 or later, so the older Admiral is a Release build of the v1.7.0 tag (--from-dll).

For each provider (SQLite, and PostgreSQL in a throwaway Docker container):

1. Start the older Admiral on an empty data directory, port 25172, with the chaos stub agent
   (benchmarks/stub/chaos-agent) as Claude Code.
2. Seed it: three stub captains (one with a model and a concurrency of 3, one that may only take Worker and Judge), a
   custom persona with a captain priority, two pipelines (UpgradeWorker then Judge; Architect, Worker, Judge), a vessel
   per pipeline, and one voyage on each, run to completion.
3. Snapshot every captain, persona, pipeline, vessel, voyage and mission, then stop it.
4. Start this build's Admiral on the same database, snapshot again with employees in place of personas, and compare
   every field the older Admiral returned under the name it has now (RENAMED; the fields in REMOVED are gone). Nothing
   may be lost or changed. Fields that move on their own, such as timestamps and health, are left out.
5. Check that stage time settings, MaxParallelSlices and the recovery counters are still unset, that each persona
   became one employee with its duty, and then run one more voyage on each pipeline under this build: both must
   complete.

On PostgreSQL the Admiral asks for a confirmed backup before the 2.0 upgrade. The container is thrown away, so the run
confirms one for the schema version the refusal names.

Results go to benchmarks/results/2.0.0/ (git-ignored). Standard library only, plus docker for PostgreSQL.
Usage: run-upgrade.py --from-dll <path to the older Armada.Server.dll> [--providers sqlite,postgresql]
"""

import argparse
import datetime
import json
import os
import secrets
import re
import shutil
import subprocess
import sys
import time
import urllib.error
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
BENCH = os.path.dirname(HERE)
REPO = os.path.dirname(BENCH)
PORT = 25172
PG_PORT = 25179
PG_NAME = "armada-upgrade-pg"
TERMINAL = {"Complete", "Failed", "Cancelled", "LandingFailed"}
# Fields that change without anyone changing the row, or that only describe the moment they were read.
VOLATILE = {"LastUpdateUtc", "LastHeartbeatUtc", "HealthStatus", "LastHealthCheckUtc", "LastHealthError", "LastLatencyMs",
            "State", "ActiveMissionCount", "ActiveMissionIds", "CurrentSessionId", "ProcessId", "Usage", "UsageSummary",
            "LoginStatus", "Availability", "LastFetchUtc", "LastSyncUtc", "RepositoryHealth", "Health", "Progress",
            "Statistics", "Stats", "Counts", "MissionCounts", "LastActivityUtc", "LastSeenUtc"}
# Fields 2.0.0 renamed, and fields it removed, per area. docs/UPGRADING.md lists them.
RENAMED = {
    "employees": {"EscalationLadder": "Ladder"},
    "missions": {"Persona": "EmployeeName", "EscalationCount": "TierUpCount", "EscalatedFromCaptainId": "TieredUpFromCaptainId",
                 "EscalatedFromModel": "TieredUpFromModel", "EscalatedFromLoginId": "TieredUpFromLoginId",
                 "ReworkEscalated": "ReworkTieredUp"},
    "stages": {"PersonaName": "EmployeeName"},
}
REMOVED = {
    "captains": {"AllowedPersonas", "PreferredPersona"},
    "voyages": {"CaptainOverridesJson", "AutoPush", "AutoCreatePullRequests"},
}
# The duty each seeded persona's employee has to have. A custom persona becomes General.
DUTIES = {"Worker": "Build", "Architect": "Plan", "Judge": "Judge", "UpgradeWorker": "General"}


def log(message):
    sys.stderr.write("[upgrade %s] %s\n" % (datetime.datetime.now().strftime("%H:%M:%S"), message))
    sys.stderr.flush()


class Admiral:
    def __init__(self, dll, data_dir, label):
        self.dll = dll
        self.data_dir = data_dir
        self.label = label
        self.process = None
        self.extra_env = {}
        self.url = "http://127.0.0.1:%d" % PORT
        self.password = secrets.token_urlsafe(24)
        self.headers = {"Content-Type": "application/json"}

    def start(self):
        env = dict(os.environ)
        env.update({"ARMADA_DATA_DIR": self.data_dir, "ARMADA_INITIAL_ADMIN_PASSWORD": self.password, "ARMADA_CHAOS_STUB_SECONDS": "2",
                    "PATH": os.path.join(BENCH, "stub", "chaos-agent") + os.pathsep + env.get("PATH", "")})
        env.update(self.extra_env)
        out = open(os.path.join(self.data_dir, "server-%s.log" % self.label), "w")
        self.process = subprocess.Popen(["dotnet", self.dll], env=env, stdout=out, stderr=subprocess.STDOUT, cwd=self.data_dir)
        for _ in range(360):
            try:
                urllib.request.urlopen(self.url + "/api/v1/status/health", timeout=2).read()
                break
            except Exception:  # noqa: BLE001 - waiting for start
                if self.process.poll() is not None:
                    raise RuntimeError("%s Admiral exited at start; see server-%s.log" % (self.label, self.label))
                time.sleep(0.5)
        else:
            raise RuntimeError("%s Admiral not healthy after 180 s" % self.label)
        log("%s Admiral up (pid %d)" % (self.label, self.process.pid))
        # A session of this Admiral: 1.8.0 takes the same request, and no token is known in advance on 2.0.
        signed = self.call("POST", "/api/v1/authenticate", {"Email": "admin@armada", "Password": self.password, "TenantId": "default"})
        self.headers["X-Token"] = signed["Token"]

    def stop(self):
        if self.process and self.process.poll() is None:
            self.process.terminate()
            try:
                self.process.wait(timeout=60)
            except subprocess.TimeoutExpired:
                self.process.kill()
                self.process.wait()

    def call(self, method, path, body=None):
        data = None if body is None else json.dumps(body).encode("utf-8")
        request = urllib.request.Request(self.url + path, data=data, headers=self.headers, method=method)
        try:
            with urllib.request.urlopen(request, timeout=120) as response:
                text = response.read().decode("utf-8")
                return json.loads(text) if text else None
        except urllib.error.HTTPError as error:
            raise RuntimeError("%s %s -> %d %s" % (method, path, error.code, error.read().decode("utf-8", "replace")[:400]))

    def all(self, area):
        """Every record of a list. 2.0 follows the continuation token; 1.x, whose pages have no MaxResults, has page numbers."""
        objects = []
        query = {"MaxResults": 500}
        while True:
            data = self.call("POST", "/api/v1/%s/enumerate" % area, query) or {}
            if "MaxResults" not in data:
                return self.all_by_page_number(area)
            objects.extend(data.get("Objects", []))
            if not data.get("ContinuationToken"):
                return objects
            query = {"MaxResults": 500, "ContinuationToken": data["ContinuationToken"]}

    def all_by_page_number(self, area):
        objects = []
        page = 1
        while True:
            data = self.call("POST", "/api/v1/%s/enumerate" % area, {"PageNumber": page, "PageSize": 500}) or {}
            objects.extend(data.get("Objects", []))
            if page >= (data.get("TotalPages") or 1):
                return objects
            page += 1


def settings_for(data_dir, provider):
    if provider == "sqlite":
        database = {"type": "Sqlite", "filename": os.path.join(data_dir, "armada.db")}
    else:
        database = {"type": "Postgresql", "hostname": "127.0.0.1", "port": PG_PORT, "username": "postgres",
                    "password": "upgradepass", "databaseName": "armada_upgrade"}
    return {"dataDirectory": data_dir, "databasePath": os.path.join(data_dir, "armada.db"), "logDirectory": os.path.join(data_dir, "logs"),
            "docksDirectory": os.path.join(data_dir, "docks"), "reposDirectory": os.path.join(data_dir, "repos"),
            "admiralPort": PORT, "mcpPort": PORT + 1, "dataRetentionDays": 0, "landingMode": "MergeAndPush",
            "rest": {"hostname": "127.0.0.1", "ssl": False}, "database": database, "repositoryHealth": {"intervalMinutes": 0}}


def bare_repo(data_dir, name):
    work = os.path.join(data_dir, "seed-" + name)
    bare = os.path.join(data_dir, name + ".git")
    subprocess.run(["git", "init", "-q", "-b", "main", work], check=True)
    with open(os.path.join(work, "README.md"), "w") as handle:
        handle.write("# Upgrade repository\n")
    subprocess.run(["git", "-C", work, "add", "README.md"], check=True)
    subprocess.run(["git", "-C", work, "-c", "user.name=upgrade", "-c", "user.email=upgrade@example.invalid", "commit", "-q", "-m", "seed"], check=True)
    subprocess.run(["git", "clone", "-q", "--bare", work, bare], check=True)
    return "file://" + bare


def run_voyage(admiral, vessel_id, pipeline, title, timeout_s=600):
    voyage = admiral.call("POST", "/api/v1/voyages", {"Title": title, "Description": title, "VesselId": vessel_id, "Pipeline": pipeline,
                                                       "Missions": [{"Title": title, "Description": "Write slices/a.md and slices/b.md."}]})
    deadline = time.time() + timeout_s
    while time.time() < deadline:
        missions = [m for m in admiral.all("missions") if m.get("VoyageId") == voyage["Id"]]
        if missions and all(m["Status"] in TERMINAL for m in missions):
            return voyage["Id"], missions
        time.sleep(2)
    return voyage["Id"], [m for m in admiral.all("missions") if m.get("VoyageId") == voyage["Id"]]


def seed(admiral, data_dir):
    stubs = []
    for i, extra in enumerate(({}, {"Model": "stub-model", "MaxConcurrency": 3}, {})):
        body = {"Name": "upgrade-stub-%d" % (i + 1), "Runtime": "ClaudeCode"}
        body.update(extra)
        stubs.append(admiral.call("POST", "/api/v1/captains", body)["Id"])
    worker = next(p for p in admiral.all("personas") if p.get("Name") == "Worker")
    admiral.call("POST", "/api/v1/personas", {"Name": "UpgradeWorker", "Description": "Worker pinned to upgrade-stub-2 first",
                                              "PromptTemplateName": worker["PromptTemplateName"], "CaptainPriorities": [{"CaptainId": stubs[1]}],
                                              "PriorityAvailability": "FallThrough"})
    admiral.call("POST", "/api/v1/pipelines", {"Name": "UpgradeTwo", "Description": "UpgradeWorker then Judge",
                                               "Stages": [{"Order": 1, "PersonaName": "UpgradeWorker"}, {"Order": 2, "PersonaName": "Judge"}]})
    admiral.call("POST", "/api/v1/pipelines", {"Name": "UpgradeThree", "Description": "Architect, Worker, Judge",
                                               "Stages": [{"Order": 1, "PersonaName": "Architect"}, {"Order": 2, "PersonaName": "Worker"},
                                                          {"Order": 3, "PersonaName": "Judge"}]})
    vessels = {}
    for name in ("UpgradeTwo", "UpgradeThree"):
        vessels[name] = admiral.call("POST", "/api/v1/vessels", {"Name": "upgrade-" + name.lower(), "RepoUrl": bare_repo(data_dir, name.lower()),
                                                                 "DefaultBranch": "main", "LandingMode": "MergeAndPush"})["Id"]
    results = {}
    for name, vessel_id in vessels.items():
        voyage_id, missions = run_voyage(admiral, vessel_id, name, "Before upgrade " + name)
        results[name] = {"voyage": voyage_id, "statuses": sorted(m["Status"] for m in missions)}
        log("old %s voyage: %s" % (name, ", ".join(results[name]["statuses"])))
    return vessels, results


def snapshot(admiral, staff):
    """Every compared row by id. The staff area is personas on the older Admiral and employees on this build; both go
    under "employees", keyed by tenant and name, because a persona's employee has its own id and every tenant has the
    built-in ones."""
    rows = {area: {o["Id"]: o for o in admiral.all(area) if "Id" in o}
            for area in ("captains", "pipelines", "vessels", "voyages", "missions")}
    rows["employees"] = {"%s/%s" % (o["TenantId"], o["Name"]): o for o in admiral.all(staff)}
    return rows


def as_current(area, old):
    """A row the older Admiral returned, under the names and values this build uses for it."""
    row = {RENAMED.get(area, {}).get(key, key): value for key, value in old.items() if key not in REMOVED.get(area, ())}
    if area == "employees":
        row.pop("Id")
        row["Status"] = "Active" if row.pop("Active") else "Retired"
        row["PromptTemplateName"] = re.sub(r"^persona\.", "employee.", row["PromptTemplateName"])
    if area == "pipelines":
        row["Stages"] = [{RENAMED["stages"].get(key, key): value for key, value in stage.items()} for stage in row.get("Stages") or []]
    return row


def compare(before, after):
    problems = []
    for area, rows in before.items():
        for row_id, old in rows.items():
            new = after[area].get(row_id)
            if new is None:
                problems.append("%s %s is missing after the upgrade" % (area, row_id))
                continue
            for key, value in as_current(area, old).items():
                if key in VOLATILE:
                    continue
                if key not in new:
                    problems.append("%s %s lost field %s" % (area, row_id, key))
                elif not same(value, new[key]):
                    problems.append("%s %s field %s changed: %s -> %s" % (area, row_id, key, json.dumps(value)[:120], json.dumps(new[key])[:120]))
    return problems


def same(old, new):
    if isinstance(old, dict) and isinstance(new, dict):
        return all(k in VOLATILE or (k in new and same(v, new[k])) for k, v in old.items())
    if isinstance(old, list) and isinstance(new, list):
        return len(old) == len(new) and all(same(a, b) for a, b in zip(old, new))
    return old == new


def new_fields_unset(after):
    problems = []
    for pipeline in after["pipelines"].values():
        if pipeline.get("MaxParallelSlices") is not None:
            problems.append("pipeline %s has MaxParallelSlices %s" % (pipeline.get("Name"), pipeline.get("MaxParallelSlices")))
        for stage in pipeline.get("Stages") or []:
            for key in ("FirstResponseTimeoutMs", "StageBudgetMinutes", "OverrunAction"):
                if stage.get(key) is not None:
                    problems.append("pipeline %s stage %s has %s %s" % (pipeline.get("Name"), stage.get("EmployeeName"), key, stage.get(key)))
    for area in ("employees", "captains"):
        for row in after[area].values():
            for key in ("FirstResponseTimeoutMs", "StageBudgetMinutes", "OverrunAction"):
                if row.get(key) is not None:
                    problems.append("%s %s has %s %s" % (area, row.get("Name"), key, row.get(key)))
    for mission in after["missions"].values():
        for key in ("ModelTimeoutRecoveries", "ProcessExitRecoveries", "AdmiralRestartRecoveries", "HostLostRecoveries", "FirstResponseTimeouts", "StageReroutes"):
            if mission.get(key):
                problems.append("mission %s has %s %s" % (mission["Id"], key, mission.get(key)))
    return problems


def duties_moved(after):
    problems = []
    for name, duty in DUTIES.items():
        duties = (after["employees"].get("default/" + name) or {}).get("Duties")
        if duties != [duty]:
            problems.append("employee %s has duties %s, expected %s" % (name, duties, duty))
    return problems


def start_confirmed(admiral, data_dir, provider):
    """Start this build. On PostgreSQL the first start refuses until a backup is confirmed for the exact schema version."""
    if provider != "postgresql":
        admiral.start()
        return
    try:
        admiral.start()
    except RuntimeError:
        with open(os.path.join(data_dir, "server-%s.log" % admiral.label), encoding="utf-8", errors="replace") as handle:
            asked = re.search(r"confirmed for exactly v(\d+)", handle.read())
        if not asked:
            raise
        log("confirming a backup for schema v%s" % asked.group(1))
        admiral.extra_env["ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION"] = asked.group(1)
        admiral.start()
        return
    raise RuntimeError("this build upgraded a PostgreSQL database without a confirmed backup")


def start_postgres():
    subprocess.run(["docker", "rm", "-f", PG_NAME], capture_output=True)
    subprocess.run(["docker", "run", "-d", "--name", PG_NAME, "-e", "POSTGRES_PASSWORD=upgradepass", "-e", "POSTGRES_DB=armada_upgrade",
                    "-p", "%d:5432" % PG_PORT, os.environ.get("ARMADA_POSTGRES_IMAGE", "postgres:17-alpine")], check=True, capture_output=True)
    for _ in range(60):
        if subprocess.run(["docker", "exec", PG_NAME, "pg_isready", "-U", "postgres", "-q"], capture_output=True).returncode == 0:
            time.sleep(1)
            return
        time.sleep(1)
    raise RuntimeError("PostgreSQL did not become ready")


def run_provider(provider, from_dll, current_dll):
    data_dir = os.path.join(BENCH, ".run", "upgrade-" + provider)
    shutil.rmtree(data_dir, ignore_errors=True)
    os.makedirs(data_dir)
    with open(os.path.join(data_dir, "settings.json"), "w") as handle:
        json.dump(settings_for(data_dir, provider), handle, indent=2)
    if provider == "postgresql":
        start_postgres()
    result = {"provider": provider, "problems": []}
    old = Admiral(from_dll, data_dir, "old")
    new = Admiral(current_dll, data_dir, "new")
    new.password = old.password
    try:
        old.start()
        result["from_version"] = (old.call("GET", "/api/v1/status/health") or {}).get("Version")
        vessels, result["before"] = seed(old, data_dir)
        for name, run in result["before"].items():
            if any(s != "Complete" for s in run["statuses"]):
                result["problems"].append("old %s voyage did not complete: %s" % (name, run["statuses"]))
        before = snapshot(old, "personas")
        old.stop()
        start_confirmed(new, data_dir, provider)
        result["to_version"] = (new.call("GET", "/api/v1/status/health") or {}).get("Version")
        after = snapshot(new, "employees")
        result["rows"] = {area: len(rows) for area, rows in before.items()}
        result["problems"].extend(compare(before, after))
        result["problems"].extend(new_fields_unset(after))
        result["problems"].extend(duties_moved(after))
        result["after"] = {}
        for name, vessel_id in vessels.items():
            voyage_id, missions = run_voyage(new, vessel_id, name, "After upgrade " + name)
            result["after"][name] = {"voyage": voyage_id, "statuses": sorted(m["Status"] for m in missions)}
            log("new %s voyage: %s" % (name, ", ".join(result["after"][name]["statuses"])))
            if any(s != "Complete" for s in result["after"][name]["statuses"]):
                result["problems"].append("new %s voyage did not complete: %s" % (name, result["after"][name]["statuses"]))
    except Exception as error:  # noqa: BLE001 - a broken run is a result
        result["problems"].append("run failed: %s" % str(error)[:400])
    finally:
        old.stop()
        new.stop()
        if provider == "postgresql":
            subprocess.run(["docker", "rm", "-f", PG_NAME], capture_output=True)
    result["passed"] = not result["problems"]
    return result


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--from-dll", required=True, help="Armada.Server.dll of a 1.7.0 or later 1.x Release build")
    parser.add_argument("--providers", default="sqlite,postgresql")
    args = parser.parse_args()
    current = os.path.join(REPO, "src", "Armada.Server", "bin", "Release", "net10.0", "Armada.Server.dll")
    results = [run_provider(p, os.path.abspath(args.from_dll), current) for p in args.providers.split(",")]
    out_dir = os.path.join(BENCH, "results", "2.0.0")
    os.makedirs(out_dir, exist_ok=True)
    stamp = datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    with open(os.path.join(out_dir, "upgrade-%s.local.json" % stamp), "w") as handle:
        json.dump(results, handle, indent=2)
    lines = ["# Upgrade to this build", "", "| Provider | Result | Versions | Rows compared | Before (older release) | After (this build) |", "|---|---|---|---|---|---|"]
    for r in results:
        rows = ", ".join("%s %d" % (k, v) for k, v in (r.get("rows") or {}).items())
        before = "; ".join("%s %s" % (k, "/".join(v["statuses"])) for k, v in (r.get("before") or {}).items())
        after = "; ".join("%s %s" % (k, "/".join(v["statuses"])) for k, v in (r.get("after") or {}).items())
        lines.append("| %s | %s | %s to %s | %s | %s | %s |" % (r["provider"], "PASS" if r["passed"] else "FAIL", r.get("from_version"), r.get("to_version"), rows, before, after))
    for r in results:
        for problem in r["problems"][:40]:
            lines.append("- %s: %s" % (r["provider"], problem))
    lines.append("")
    lines.append("Upgrade %s." % ("PASS" if all(r["passed"] for r in results) else "FAIL"))
    text = "\n".join(lines) + "\n"
    with open(os.path.join(out_dir, "upgrade-%s.local.md" % stamp), "w") as handle:
        handle.write(text)
    print(text)
    return 0 if all(r["passed"] for r in results) else 1


if __name__ == "__main__":
    sys.exit(main())
