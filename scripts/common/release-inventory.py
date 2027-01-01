#!/usr/bin/env python3
"""The inventory of what ships in 2.0.0 (AG-0.32).

Every file git tracks belongs to the first entry below whose pattern matches its path. An entry names the items of
the 2.0.0 plan (AGENTS_PLAN.md, in the root or in archive/) that update it, or says why it needs no change.

  release-inventory.py             write docs/RELEASE_INVENTORY_2.0.md
  release-inventory.py --check     fail when a file has no entry, an entry matches no file, an item does not exist, an
                                   entry called unaffected still uses a removed word, or the page is out of date
  release-inventory.py --open      also fail while any item that updates an entry is unfinished (AG-12.9)
"""
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PAGE = ROOT / "docs" / "RELEASE_INVENTORY_2.0.md"
PLANS = [ROOT / "AGENTS_PLAN.md", ROOT / "archive" / "AGENTS_PLAN.md"]
REMOVED_WORDS = re.compile(r"persona|ask armada", re.IGNORECASE)
TEXT = {".md", ".txt", ".json", ".yaml", ".yml", ".sh", ".bat", ".py", ".cs", ".ts", ".tsx", ".js", ".mjs", ".html", ".csproj"}

HISTORY = "History: a record of work already done. It keeps the words of its time"

# (section, what it is, path pattern, items, why it needs no change)
ENTRIES = [
    ("Projects", "Admiral and its database, services and settings", r"src/Armada\.(Core|Server)/", "AG-1.35 AG-11.10", ""),
    ("Projects", "Runtime adapters", r"src/Armada\.Runtimes/", "AG-1.9 AG-2.1", ""),
    ("Projects", ".NET client", r"src/Armada\.Client/", "AG-1.23 AG-2.36", ""),
    ("Projects", "TypeScript client", r"sdk/typescript/", "AG-1.23 AG-1.24 AG-2.36", ""),
    ("Projects", "Python client", r"sdk/python/", "AG-1.26", ""),
    ("Projects", "Dashboard", r"src/Armada\.Dashboard/", "AG-1.24 AG-1.29 AG-2.39", ""),
    ("Projects", "CLI", r"src/Armada\.Helm/", "AG-1.27 AG-2.9", ""),
    ("Projects", "TUI", r"src/Armada\.Tui/", "AG-1.28 AG-2.38", ""),
    ("Projects", "Store listing and store screenshots", r"src/Armada\.Mobile/store/", "AG-12.9 AG-14.2", ""),
    ("Projects", "Mobile app", r"src/Armada\.Mobile/", "AG-1.30 AG-2.40 AG-14.1", ""),
    ("Projects", "VS Code extension", r"src/Armada\.VSCode/", "AG-1.31 AG-2.41", ""),
    ("Projects", "Harbor app", r"src/Armada\.Harbor/", "AG-1.32 AG-2.42", ""),
    ("Projects", "Proxy", r"src/Armada\.Proxy/", "AG-1.32 AG-4.17", ""),
    ("Projects", "Onboarding service and portal", r"src/Armada\.Onboarding/", "AG-1.32 AG-2.42", ""),
    ("Projects", "Publisher and the installer definition", r"(src/Armada\.Publisher/|publisher\.json$)", "AG-12.9", ""),
    ("Projects", "Performance seed, load generator and benchmark", r"src/Armada\.(PerfSeed|LoadGenerator|Benchmark)/", "AG-11.7", ""),
    ("Projects", "Demo seed", r"src/Armada\.DemoSeed/", "AG-10.7 AG-14.3", ""),
    ("Projects", "Reliability gate", r"src/Armada\.Gate/", "AG-1.38", ""),
    ("Projects", "Tests", r"src/Test\.", "AG-1.35 AG-11.10", ""),
    ("Projects", "Solution and shared build properties", r"src/(Armada\.sln|Directory\.Build\.props)$", "AG-0.3", ""),

    ("Root documents", "README and Docker Hub page, getting started, fast track", r"(README|DOCKERHUB_README|GETTING_STARTED|FAST_TRACK_SETUP)\.md$", "AG-12.4", ""),
    ("Root documents", "Changelog", r"CHANGELOG\.md$", "AG-12.10", ""),
    ("Root documents", "Security policy", r"SECURITY\.md$", "AG-2.9 AG-12.9", ""),
    ("Root documents", "Building installers", r"BUILDING_INSTALLERS\.md$", "AG-12.9", ""),
    ("Root documents", "Instructions for coding agents", r"(CLAUDE|AGENTS)\.md$", "AG-12.11", ""),
    ("Root documents", "License", r"LICENSE\.md$", "", "The license does not change"),
    ("Root documents", "Plans", r"(RESTART_DURABILITY|RELIABILITY_SIMPLICITY)_PLAN\.md$", "", "Working documents. They plan work after 2.0.0 and do not ship"),
    ("Root documents", "Archived plans and reviews", r"archive/", "", HISTORY),

    ("API artifacts", "Postman collections, mocks and simulations", r"(Armada\.postman_collection\.json$|postman/)", "AG-1.23 AG-2.36", ""),
    ("API artifacts", "The frozen 1.x surface", r"docs/(api-surface-1\.0\.json|API_SURFACE_1\.0\.md)$", "", "Frozen at 1.8.0 on purpose. The removal list is checked against it"),
    ("API artifacts", "The 2.0 surface", r"docs/(api-surface-2\.0\.json|API_SURFACE_2\.0\.md)$", "AG-12.3", ""),
    ("API artifacts", "API references, with the error codes and the CLI reference", r"docs/((REST|MCP|WEBSOCKET|PROXY|A2A)_API|ERRORS|CLI_REFERENCE)\.md$", "AG-12.3", ""),
    ("API artifacts", "Black box record schema", r"docs/(BLACKBOX_SCHEMA\.md|blackbox-record\.schema\.json)$", "AG-1.9 AG-12.2", ""),

    ("Docs", "Employee and duty pages", r"docs/(EMPLOYEES(_GUIDE)?|DUTIES)\.md$", "AG-1.34", ""),
    ("Docs", "The organization on one page, the glossary, and the page for people who know Garrison", r"docs/(ORGANIZATIONS|GLOSSARY|GARRISON_PARITY)\.md$", "AG-12.1 AG-12.6", ""),
    ("Docs", "Findings and feedback", r"docs/FEEDBACK\.md$", "AG-7.30", ""),
    ("Docs", "Budgets", r"docs/BUDGETS\.md$", "AG-7.30", ""),
    ("Docs", "Executives, authority, freezes, guards and lineages", r"docs/(EXECUTIVES|AUTHORITY|FREEZES|GUARDS|LINEAGE)\.md$", "AG-2.44", ""),
    ("Docs", "The vault: secrets, reveals and the outbound address policy", r"docs/VAULT\.md$", "AG-4.33", ""),
    ("Docs", "Publishing: registries, the release pipeline, dependent updates and outward posts", r"docs/(PUBLISHING|REGISTRIES)\.md$", "AG-8.35", ""),
    ("Docs", "Workspaces and artifacts", r"docs/(WORKSPACES|ARTIFACTS)\.md$", "AG-6.30", ""),
    ("Docs", "Tool servers: registration, grants and what a run is given", r"docs/TOOL_SERVERS\.md$", "AG-6.10", ""),
    ("Docs", "Employee memory, lessons and session continuity", r"docs/EMPLOYEE_MEMORY\.md$", "AG-5.29", ""),
    ("Docs", "Desks, reports, briefs and notifications", r"docs/(REPORTS_AND_BRIEFS|NOTIFICATIONS)\.md$", "AG-5.29", ""),
    ("Docs", "The organization: assigning work and agent tasks, the directory, Agent Cards and skills", r"docs/(AGENT_TASKS|CONSULTS_AND_MESSAGES|DIRECTORY|AGENT_CARDS|SKILLS)\.md$", "AG-3.29", ""),
    ("Docs", "Escalations, disputes and waiting work", r"docs/ESCALATIONS\.md$", "AG-7.19", ""),
    ("Docs", "The organization: manifests, their schema and an example", r"(docs/ORG_MANIFESTS\.md$|docs/schemas/organization-manifest\.|examples/organizations/)", "AG-3.12", ""),
    ("Docs", "The organization: retunes, locks, trials and shadow runs", r"docs/RETUNING\.md$", "AG-3.6 AG-3.7", ""),
    ("Docs", "Work breakdown: slices, envelopes and the fit check", r"docs/WORK_BREAKDOWN\.md$", "AG-6.30", ""),
    ("Docs", "The organization: hiring and employee templates, with the 31 role templates", r"(docs/HIRING\.md$|examples/employee-templates/)", "AG-3.1 AG-3.2", ""),
    ("Docs", "Peers, remote employees and employees as MCP tools", r"docs/(PEERS|REMOTE_EMPLOYEES)\.md$", "AG-4.12 AG-4.13 AG-4.14 AG-4.15 AG-4.33", ""),
    ("Docs", "New repositories", r"docs/NEW_REPOSITORIES\.md$", "AG-6.16", ""),
    ("Docs", "Standing orders and wakes", r"docs/STANDING_ORDERS\.md$", "AG-5.29", ""),
    ("Docs", "Chat: Slack and Microsoft Teams, and when to use A2A, MCP or chat", r"docs/(CHAT|CHAT_REAL_WORKSPACE_CHECK|A2A_MCP_AND_CHAT|SETUP_SLACK|SETUP_TEAMS)\.md$", "AG-16.1 AG-16.2 AG-16.14 AG-16.19", ""),
    ("Docs", "Triggers", r"docs/TRIGGERS\.md$", "AG-5.29", ""),
    ("Docs", "Harness guides", r"docs/(INSTRUCTIONS_FOR_\w+|\w+_HARNESS)\.md$", "AG-2.9 AG-12.7", ""),
    ("Docs", "Stubs at the old paths of the harness guides, which outside links still use", r"docs/\w+_AS_ORCHESTRATOR\.md$", "AG-12.7", ""),
    ("Docs", "What is new, upgrading and compatibility", r"docs/(UPGRADING|COMPATIBILITY|REMOVED_IN_2\.0|SDKS|WHATS_NEW_2\.0)\.md$", "AG-12.5", ""),
    ("Docs", "Routing, pipelines, recovery and captains", r"docs/(CAPTAIN_ROUTING|PIPELINES|RECOVERY|CAPTAINS|OPEN_MODELS|MODEL_HETEROGENEITY)\.md$", "AG-2.1 AG-6.30 AG-7.30", ""),
    ("Docs", "Releases and delivery", r"docs/(RELEASING|DELIVERY_OPERATIONS)\.md$", "AG-8.35", ""),
    ("Docs", "Harbor, its protocol and runtime logins", r"docs/(HARBOR|HARBOR_PROTOCOL|RUNTIME_LOGINS)\.md$", "AG-1.32 AG-8.35", ""),
    ("Docs", "Operations, telemetry, usage and security review", r"docs/(OPERATIONS|TELEMETRY|ALERTS|USAGE_COST|INSIGHTS|SECURITY_REVIEW)\.md$", "AG-9.25 AG-11.1", ""),
    ("Docs", "Navigation and localization", r"docs/(DASHBOARD_NAVIGATION|LOCALIZATION)\.md$", "AG-1.29 AG-2.29", ""),
    ("Docs", "How text from outside is marked", r"docs/(CONTAINMENT|UNTRUSTED_CONTENT)\.md$", "AG-2.28", ""),
    ("Docs", "Demo Admiral", r"docs/DEMO_ADMIRAL\.md$", "AG-14.3", ""),
    ("Docs", "Deployment shapes", r"docs/(KUBERNETES|DOCKER|RUN_ON_STARTUP|SERVER_REBUILD)\.md$", "AG-12.8", ""),
    ("Docs", "Tunnel operation", r"docs/TUNNEL_OPERATIONS\.md$", "AG-4.33", ""),
    ("Docs", "Hosted mode and its contract", r"docs/HOSTED_(MODE|PLATFORM_CONTRACT)\.md$", "AG-12.2", ""),
    ("Docs", "Pages that still use a removed word", r"docs/(BACKLOG|BLACKBOX|CAPTAIN_ACTIVE|CODEHUB_CAPABILITIES|CONCURRENCY_TESTING|ENUMERATION|FLEET_ACTIONS|HARBOR_AWARE_TOOL_PROBE|MESSAGE_TEMPLATES|MOBILE|MODEL_GUIDANCE|PERFORMANCE|REMOTE_SERVER|SCHEDULING|TESTING|TESTING_PIPELINES|TUI|VESSEL_HEALTH)\.md$", "AG-12.2", ""),
    ("Docs", "Pages whose subject does not change", r"docs/(MERGING|ONBOARDING|REMOTE_MGMT|SYNTHETIC_ACTIVITY|TUI_PERFORMANCE|TUNNEL_PROTOCOL)\.md$", "", "Nothing in them is renamed or removed"),
    ("Docs", "Migration guides of earlier releases", r"docs/SDK_MIGRATION_1\.\d\.md$", "", HISTORY),
    ("Docs", "Migration guide of this release", r"docs/SDK_MIGRATION_2\.0\.md$", "AG-1.23", ""),
    ("Docs", "Results and validation records", r"docs/(HYBRID_DEVELOPMENT_RESULTS\.md$|SIMULATED_USER_TESTING_RESULTS|captain-usage-plan/|concurrency/|deployment/|runtime-logins/|usage-selection/)", "", HISTORY),
    ("Docs", "Walkthroughs, one for each reference organization", r"docs/walkthroughs/", "AG-10.7", ""),
    ("Docs", "The tour of 2.0 for a reviewer", r"docs/REVIEW_2\.0\.md$", "AG-10.7", ""),
    ("Docs", "TUI screens shown in the docs", r"docs/tui-screens/", "AG-12.9", ""),
    ("Docs", "Readiness of 2.0.0", r"docs/READINESS_2\.0\.md$", "AG-11.12", ""),
    ("Docs", "This inventory", r"docs/RELEASE_INVENTORY_2\.0\.md$", "", "Generated"),

    ("Deployment", "Grafana dashboards, Prometheus and the collector", r"(docker/armada/observability/|assets/grafana/)", "AG-1.33 AG-2.43 AG-9.25", ""),
    ("Deployment", "Docker Compose, Kubernetes, k3s and minikube", r"(docker|k8s|k3s|minikube)/", "AG-12.8", ""),
    ("Deployment", "Docker build context", r"\.dockerignore$", "", "The projects it leaves out do not change"),
    ("Deployment", "Factory reset and its settings", r"factory/", "AG-12.9", ""),
    ("Deployment", "Migration scripts up to 0.9.0", r"migrations/", "", HISTORY),

    ("Scripts and workflows", "Prompt and employee evaluation scripts", r"scripts/common/(apply-prompt-improvements|evaluate-prompt-handoffs|prompt-evaluations|tests/)", "AG-1.9", ""),
    ("Scripts and workflows", "Generators of the parity manifests", r"scripts/(mobile|tui|vscode|dashboard)/", "AG-1.28 AG-1.30 AG-1.31", ""),
    ("Scripts and workflows", "MCP install and removal", r"scripts/\w+/(install|remove)-mcp\.\w+$", "AG-2.9", ""),
    ("Scripts and workflows", "Upgrade test", r"scripts/\w+/(run-upgrade-test|upgrade-baseline-host)", "AG-1.35 AG-11.8", ""),
    ("Scripts and workflows", "Build, install, run and test scripts", r"(scripts/|build-[\w-]+\.(sh|bat)$)", "AG-11.10", ""),
    ("Scripts and workflows", "Continuous integration", r"\.github/", "AG-11.10", ""),
    ("Scripts and workflows", "Benchmarks, chaos runs and the gate's configuration", r"benchmarks/(?!baselines/|e2e/reports/|VERIFICATION_|RESULTS)", "AG-11.7 AG-12.9", ""),
    ("Scripts and workflows", "Benchmark results of earlier releases", r"benchmarks/", "", HISTORY),
    ("Scripts and workflows", "Model battery packs", r"battery/", "AG-1.9", ""),

    ("Pictures", "Logos", r"assets/logo", "", "The brand does not change"),
    ("Pictures", "Screenshots of the clients and both stores", r"assets/", "AG-12.9", ""),

    ("Repository files", "Cursor's Armada entry", r"\.cursor/", "AG-2.9 AG-12.9", ""),
    ("Repository files", "Project notes that coding agents read", r"\.okf/", "AG-12.9", ""),
    ("Repository files", "Git settings", r"\.git(ignore|attributes)$", "", "They do not depend on the release"),
]

# Built and not tracked, so no pattern can find them.
BUILT_OUTPUTS = [
    ("`installers/`", "Installers of each release", "AG-12.9"),
    ("`vsix/`", "The packaged VS Code extension", "AG-12.9"),
    ("The PyPI package of `sdk/python`", "New in 2.0.0", "AG-1.26, AG-15.3"),
    ("The npm package of `sdk/typescript`", "New in 2.0.0", "AG-1.24, AG-15.3"),
]


def tracked():
    out = subprocess.run(["git", "ls-files", "-co", "--exclude-standard", "-z"], cwd=ROOT, capture_output=True, check=True).stdout
    return sorted(p for p in out.decode("utf-8").split("\0") if p and (ROOT / p).is_file())


def classify(paths):
    groups = [[] for _ in ENTRIES]
    orphans = []
    patterns = [re.compile(e[2]) for e in ENTRIES]
    for path in paths:
        for index, pattern in enumerate(patterns):
            if pattern.match(path):
                groups[index].append(path)
                break
        else:
            orphans.append(path)
    return groups, orphans


def render(groups):
    lines = [
        "# What ships in 2.0.0",
        "",
        "Every file in the repository belongs to one row. A row names the items of `archive/AGENTS_PLAN.md` that update it for 2.0.0,",
        "or says why it needs no change. `scripts/common/release-inventory.py` generates this page from its own table:",
        "change the table, not the page. With `--check` the script fails when a file has no row.",
    ]
    section = None
    for entry, paths in zip(ENTRIES, groups):
        if entry[0] != section:
            section = entry[0]
            lines += ["", "## " + section, "", "| What | Where | Updated by, or why not |", "|---|---|---|"]
        folders = sorted({("/".join(p.split("/")[:2]) + "/") if p.count("/") > 1 else p for p in paths})
        where = ", ".join("`" + f + "`" for f in folders[:4]) + (" and %d more" % (len(folders) - 4) if len(folders) > 4 else "")
        lines.append("| %s | %s | %s |" % (entry[1], where, ", ".join(entry[3].split()) or "No change. " + entry[4] + "."))
    lines += ["", "## Built, not tracked", "", "| Where | What | Updated by |", "|---|---|---|"]
    lines += ["| %s | %s | %s |" % row for row in BUILT_OUTPUTS]
    return "\n".join(lines) + "\n"


def problems(groups, orphans, page, want_finished):
    found = ["no entry: " + path for path in orphans]
    source = next((p for p in PLANS if p.is_file()), None)
    if source is None:
        sys.exit("AGENTS_PLAN.md is in neither the repository root nor archive/")
    plan = source.read_text(encoding="utf-8")
    state = dict((m[1], m[0]) for m in re.findall(r"^- \[(.)\] \*\*(AG-\d+\.\d+)\*\*", plan, re.M))
    for entry, paths in zip(ENTRIES, groups):
        if not paths:
            found.append("matches no file: " + entry[1])
        if bool(entry[3]) == bool(entry[4]):
            found.append("needs items or a reason, and not both: " + entry[1])
        for item in entry[3].split():
            if item not in state:
                found.append("%s is not an item of the plan: %s" % (item, entry[1]))
            elif want_finished and state[item] != "x":
                found.append("%s is open: %s" % (item, entry[1]))
        if entry[4] and entry[4] != HISTORY and not re.search("Frozen|Working documents|Generated", entry[4]):
            for path in paths:
                file = ROOT / path
                if file.suffix in TEXT and REMOVED_WORDS.search(file.read_text(encoding="utf-8", errors="ignore")):
                    found.append("called unaffected, and uses a removed word: " + path)
    if not PAGE.is_file() or PAGE.read_text(encoding="utf-8") != page:
        found.append("docs/RELEASE_INVENTORY_2.0.md is out of date: run scripts/common/release-inventory.py")
    return found


def main():
    paths = tracked()
    if str(PAGE.relative_to(ROOT)) not in paths:
        paths.append(str(PAGE.relative_to(ROOT)))
    groups, orphans = classify(paths)
    page = render(groups)
    if "--check" not in sys.argv and "--open" not in sys.argv:
        PAGE.write_text(page, encoding="utf-8")
        print("%d files in %d entries, %d with no entry" % (len(paths), len(ENTRIES), len(orphans)))
        return 0
    found = problems(groups, orphans, page, "--open" in sys.argv)
    for line in found:
        print(line)
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main())
