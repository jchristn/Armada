#!/usr/bin/env python3
"""Capacity for organizations: three executives whose work shares one pool of captains (AG-6.12).

Runs against an isolated Admiral started with start-bench-server.sh (stub captains, no model, no network):

  benchmarks/start-bench-server.sh --name organizations --port 25164 --stub-seconds 4
  benchmarks/run-organizations.py --port 25164 --data-dir <DATA_DIR> --token <TOKEN>

Ada dispatches three plans of four disjoint slices, Ben two and Cleo one, in that order, all before the captains exist.
Each row sets the limits, adds ten captains of one slot and waits for all 24 missions. The lineage of each executive and the
slice numbers are written into the isolated database, because the stub plans nothing. Printed per row: the seconds until
everything ended, the mean of captains at work, and for each executive the seconds until its first and its last mission,
all counted from the start of the first mission.
Standard library only.
"""
import argparse
import concurrent.futures
import datetime
import json
import sqlite3
import sys
import time
import urllib.request
import uuid

PLANS = {"Ada": 3, "Ben": 2, "Cleo": 1}
ROWS = [  # shared vessel, MaxParallelVoyages, MaxParallelMissionsPerVoyage, MaxParallelSlices
    (True, 1, 4, 2), (True, 2, 4, 2), (True, 3, 4, 2), (True, 1, 4, 4), (True, 2, 4, 4), (True, 3, 4, 4), (True, 0, 0, 0),
    (False, 1, 4, 2), (False, 2, 4, 2), (False, 1, 4, 4), (False, 3, 4, 4)]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, required=True)
    parser.add_argument("--data-dir", required=True)
    parser.add_argument("--token", required=True)
    parser.add_argument("--captains", type=int, default=10)
    args = parser.parse_args()
    base = "http://127.0.0.1:%d/api/v1/" % args.port

    def call(method, path, body=None):
        request = urllib.request.Request(base + path, method=method, data=None if body is None else json.dumps(body).encode(),
                                         headers={"Content-Type": "application/json", "Authorization": "Bearer " + args.token})
        with urllib.request.urlopen(request, timeout=60) as response:
            raw = response.read()
        return json.loads(raw) if raw else None

    def stamp(value):
        return datetime.datetime.fromisoformat(value.replace("Z", "+00:00")[:26].split("+")[0]).replace(tzinfo=datetime.timezone.utc).timestamp()

    repo = "file://" + args.data_dir.rstrip("/") + "/bench-repo.git"
    database = sqlite3.connect(args.data_dir + "/armada.db", timeout=30)
    print("| Repositories | Voyages | Missions per voyage | Slices | All done | Captains at work | Ada first, last | Ben first, last | Cleo first, last |")
    print("|---|---|---|---|---|---|---|---|---|")
    for shared, voyages, per_voyage, slices in ROWS:
        run = uuid.uuid4().hex[:6]
        owners, vessels = {}, {}
        for name in PLANS:
            if not shared or not vessels:
                vessel = call("POST", "vessels", {"Name": "%s-%s" % (name, run), "RepoUrl": repo, "DefaultBranch": "main",
                                                  "MaxParallelVoyages": voyages, "MaxParallelMissionsPerVoyage": per_voyage})["Id"]
            vessels[name] = vessel
        now = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%S.%fZ")
        for name, count in PLANS.items():
            lineage = "lin_" + run + name
            database.execute("insert into lineages (id, tenant_id, root_kind, root_lineage_id, state, created_utc, last_activity_utc) values (?, 'default', 'Person', ?, 'Open', ?, ?)",
                             (lineage, lineage, now, now))
            database.commit()
            for plan in range(count):
                voyage = call("POST", "voyages", {"Title": name, "VesselId": vessels[name],
                                                  "Missions": [{"Title": "slice %d" % i, "Description": "Read it", "Mode": "Research"} for i in range(4)]})
                database.execute("update voyages set lineage_id = ?, max_parallel_slices = ? where id = ?", (lineage, slices, voyage["Id"]))
                ids = [row[0] for row in database.execute("select id from missions where voyage_id = ? order by title", (voyage["Id"],))]
                for index, mission in enumerate(ids):
                    owners[mission] = name
                    database.execute("update missions set lineage_id = ?, architect_source_mission_id = ?, architect_plan_index = ?, owned_paths_json = ? where id = ?",
                                     (lineage, "msn_plan" + run + name + str(plan), index, json.dumps(["part%d/" % index]), mission))
                database.commit()
        started = time.time()
        with concurrent.futures.ThreadPoolExecutor(args.captains) as pool:
            captains = list(pool.map(lambda i: call("POST", "captains", {"Name": "cap-%s-%d" % (run, i), "Runtime": "ClaudeCode", "Model": "opus", "MaxConcurrency": 1}), range(args.captains)))
        marks = ",".join("?" * len(owners))
        while True:
            rows = list(database.execute("select id, status, started_utc, completed_utc from missions where id in (%s)" % marks, list(owners)))
            if all(row[1] in ("Complete", "WorkProduced", "Failed", "LandingFailed", "Cancelled") and row[3] for row in rows):
                break
            if time.time() - started > 900:
                sys.exit("The run did not finish: " + str(sorted({row[1] for row in rows})))
            time.sleep(0.5)
        bad = [row[0] for row in rows if row[1] not in ("Complete", "WorkProduced")]
        if bad:
            sys.exit("Missions did not complete: " + ", ".join(bad))
        ends = {row[0]: stamp(row[3]) for row in rows}
        begins = {row[0]: stamp(row[2]) for row in rows}
        started = min(begins.values())  # creating the captains takes seconds of its own
        total = max(ends.values()) - started
        work = sum(ends[i] - begins[i] for i in owners)
        cells = []
        for name in PLANS:
            mine = [i for i in owners if owners[i] == name]
            cells.append("%.0f s, %.0f s" % (min(begins[i] for i in mine) - started, max(ends[i] for i in mine) - started))
        print("| %s | %d | %d | %d | %.0f s | %.1f of %d | %s |" % ("One" if shared else "One each", voyages, per_voyage, slices, total, work / total, args.captains, " | ".join(cells)), flush=True)
        for captain in captains:
            call("DELETE", "captains/" + captain["Id"])


if __name__ == "__main__":
    main()
