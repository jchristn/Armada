#!/usr/bin/env python3
"""Measure Armada REST endpoint latency for the performance baseline.

Usage: perf-measure.py <base-url> <bearer-token> <runs> <warmup> <output.tsv> [perf-ids.json]

Endpoints whose path names a {placeholder} read it from the optional perf-ids.json written by Armada.PerfSeed;
they are skipped when the file or the identifier is missing.

Each endpoint gets <warmup> unmeasured requests, then <runs> measured requests over one persistent HTTP connection
(the dashboard's browser also reuses connections). Prints a Markdown table and writes name, method, path, p50, p95,
max (ms), response bytes, and HTTP status as TSV. Exits non-zero if any endpoint returned a non-2xx status.
"""
import http.client
import json
import statistics
import sys
import time
from urllib.parse import urlparse

ENDPOINTS = [
    # name, method, path, body (dict or None)
    ("status", "GET", "/api/v1/status", None),
    ("missions first page", "GET", "/api/v1/missions?maxResults=25", None),
    ("missions deep page (350)", "GET", "/api/v1/missions?maxResults=25&skip=8725", None),
    ("missions filtered (status)", "GET", "/api/v1/missions?maxResults=25&status=WorkProduced", None),
    ("mission summaries (dashboard)", "GET", "/api/v1/missions/summaries?maxResults=10", None),
    ("voyages first page", "GET", "/api/v1/voyages?maxResults=25", None),
    ("voyages deep page (35)", "GET", "/api/v1/voyages?maxResults=25&skip=850", None),
    ("vessels first page", "GET", "/api/v1/vessels?maxResults=25", None),
    ("vessels deep page (18)", "GET", "/api/v1/vessels?maxResults=25&skip=425", None),
    ("vessels all (dashboard, 9999)", "GET", "/api/v1/vessels?maxResults=9999", None),
    ("captains all (dashboard, 9999)", "GET", "/api/v1/captains?maxResults=9999", None),
    ("vessel health first page", "POST", "/api/v1/vessel-health/enumerate", {"MaxResults": 25}),
    ("vessel health deep page (18)", "POST", "/api/v1/vessel-health/enumerate", {"MaxResults": 25, "Skip": 425}),
    ("vessel health summary", "GET", "/api/v1/vessel-health/summary", None),
    ("jobs (unpaged list)", "GET", "/api/v1/jobs", None),
    ("jobs active (header poll)", "GET", "/api/v1/jobs?status=Queued,Running&maxResults=50", None),
    ("ask threads first page", "POST", "/api/v1/conversations/enumerate", {"MaxResults": 25}),
    ("fleet action runs count", "POST", "/api/v1/fleet-action-runs/enumerate", {"MaxResults": 1, "Status": "Running"}),
    ("latest account usage", "GET", "/api/v1/usage/latest?maxResults=25", None),
    ("selection summary", "GET", "/api/v1/missions/{selectionMissionId}/captain-selection", None),
    ("selection history first page", "GET", "/api/v1/missions/{selectionMissionId}/captain-selection/history?maxResults=25", None),
    ("selection history deep page (8)", "GET", "/api/v1/missions/{selectionMissionId}/captain-selection/history?maxResults=25&skip=175", None),
    ("selection history filtered", "POST", "/api/v1/missions/{selectionMissionId}/captain-selection/history/enumerate", {"MaxResults": 25, "Outcome": "Waiting"}),
    ("selection decision detail", "GET", "/api/v1/captain-selection-decisions/{selectionDecisionId}", None),
    ("selection candidates page", "GET", "/api/v1/captain-selection-decisions/{selectionDecisionId}/candidates?maxResults=25", None),
    ("selection preview (read-only)", "POST", "/api/v1/missions/{selectionMissionId}/captain-selection/preview", {}),
    ("runtime logins first page", "GET", "/api/v1/runtime-logins?maxResults=25", None),
    ("captains on one login", "GET", "/api/v1/captains?maxResults=25&loginId={runtimeLoginId}", None),
    ("captains bound to a login", "POST", "/api/v1/runtime-logins/{runtimeLoginId}/captains/enumerate", {"MaxResults": 25}),
]

# Measured when the run seeds employees (--employees), so that the executive is there.
ORGANIZATION = [
    ("org tree, first page", "GET", "/api/v1/organization/tree", None),
    ("org tree, 50 executives", "GET", "/api/v1/organization/tree?maxResults=50", None),
    ("org subtree", "GET", "/api/v1/organization/tree/{executiveId}", None),
    ("directory by duty", "POST", "/api/v1/employees/enumerate", {"MaxResults": 25, "Duty": "Judge"}),
    ("employee by name", "GET", "/api/v1/employees/by-name/Perf%20Employee%200123", None),
    ("directory first page", "POST", "/api/v1/employees/enumerate", {"MaxResults": 25}),
    ("executives first page", "POST", "/api/v1/executives/enumerate", {"MaxResults": 25}),
    ("executive desk", "GET", "/api/v1/employees/{executiveId}/desk", None),
    ("employee inbox", "POST", "/api/v1/employees/{executiveId}/inbox/enumerate", {"MaxResults": 25}),
    ("needs you", "POST", "/api/v1/inbox/enumerate", {"MaxResults": 25}),
    ("standing orders", "POST", "/api/v1/standing-orders/enumerate", {"MaxResults": 25}),
    ("insights: organization", "GET", "/api/v1/insights/organization", None),
]


def percentile(values, pct):
    ordered = sorted(values)
    if not ordered:
        return 0.0
    k = (len(ordered) - 1) * pct / 100.0
    lo = int(k)
    hi = min(lo + 1, len(ordered) - 1)
    return ordered[lo] + (ordered[hi] - ordered[lo]) * (k - lo)


def main():
    if len(sys.argv) not in (6, 7):
        print(__doc__, file=sys.stderr)
        return 2
    base, token, runs, warmup, output = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
    ids = {}
    if len(sys.argv) == 7:
        try:
            with open(sys.argv[6]) as fh:
                ids = {k: v for k, v in json.load(fh).items() if v}
        except (OSError, ValueError):
            ids = {}
    url = urlparse(base)
    conn = http.client.HTTPConnection(url.hostname, url.port, timeout=120)
    headers = {"Authorization": "Bearer " + token, "Content-Type": "application/json", "Connection": "keep-alive"}
    rows = []
    failed = False
    for name, method, path, body in ENDPOINTS + (ORGANIZATION if "executiveId" in ids else []):
        try:
            path = path.format(**ids)
        except KeyError:
            print("skipped %s: no seeded identifier" % name, file=sys.stderr)
            continue
        payload = json.dumps(body) if body is not None else None
        timings = []
        size = 0
        status = 0
        for i in range(warmup + runs):
            start = time.perf_counter()
            conn.request(method, path, body=payload, headers=headers)
            resp = conn.getresponse()
            data = resp.read()
            elapsed = (time.perf_counter() - start) * 1000.0
            status = resp.status
            size = len(data)
            if i >= warmup:
                timings.append(elapsed)
        if status < 200 or status >= 300:
            failed = True
        rows.append((name, method, path, percentile(timings, 50), percentile(timings, 95), max(timings), size, status))

    with open(output, "w") as fh:
        fh.write("name\tmethod\tpath\tp50_ms\tp95_ms\tmax_ms\tbytes\tstatus\n")
        for r in rows:
            fh.write("%s\t%s\t%s\t%.1f\t%.1f\t%.1f\t%d\t%d\n" % r)

    print("| Endpoint | Request | p50 (ms) | p95 (ms) | max (ms) | Response bytes | HTTP |")
    print("|---|---|---:|---:|---:|---:|---:|")
    for r in rows:
        print("| %s | `%s %s` | %.1f | %.1f | %.1f | %d | %d |" % r)
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
