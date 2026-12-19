#!/usr/bin/env python3
"""Generate src/Armada.Tui/parity.json from the dashboard source.

The manifest maps every dashboard surface to its TUI implementation: routes (AppRoutes.tsx), hub tabs (pages with Tabs),
server-calling API functions (the TypeScript client's api/client.ts), WebSocket event types, and Server-page settings fields. Existing entries
keep their status and notes; new surfaces are added as "planned". Run after dashboard changes:

  python3 scripts/tui/generate-parity-manifest.py

Release gate (CI runs it on every push; it writes nothing):

  python3 scripts/tui/generate-parity-manifest.py --check

fails when the committed manifest differs from what the generator would write (a dashboard surface was added or
removed without regenerating), when any entry is still "planned", or when a "not-applicable" or "extension" entry
has no notes saying why. The Tui.Parity test suite parses the same sources and enforces the same rules.
"""
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(__file__))
from client_exports import server_exports, pascal, ROOT  # noqa: E402
from dashboard_surfaces import HUB_PAGES, events, read, routes, settings_fields, tabs  # noqa: E402

MANIFEST = os.path.join(ROOT, "src", "Armada.Tui", "parity.json")


def client_methods():
    """Map each api/client.ts export to its sub-client call ("Fleets.ListAsync") from the [DashboardExport] attributes."""
    found = {}
    folder = os.path.join(ROOT, "src", "Armada.Client")
    for name in sorted(os.listdir(folder)):
        m = re.match(r"(\w+)Client\.cs$", name)
        if not m or name == "ArmadaClient.cs":
            continue
        text = read(os.path.join(folder, name))
        for hit in re.finditer(r'\[DashboardExport\("(\w+)"\)\]\s*public [^\n(]*?\b(\w+Async)\(', text):
            found[hit.group(1)] = m.group(1) + "." + hit.group(2)
    return found


def check(entries, rendered):
    """Release gate: the committed manifest matches the generator output, nothing is planned, exceptions say why."""
    problems = []
    current = read(MANIFEST) if os.path.exists(MANIFEST) else ""
    if current != rendered:
        problems.append("src/Armada.Tui/parity.json is out of date with the dashboard source; run python3 scripts/tui/generate-parity-manifest.py and commit it")
    for e in entries:
        if e["status"] == "planned":
            problems.append("planned (not implemented): %s %s" % (e["kind"], e["key"]))
        elif e["status"] in ("not-applicable", "extension") and not e.get("notes", "").strip():
            problems.append("%s entry without notes: %s %s" % (e["status"], e["kind"], e["key"]))
    for p in problems:
        print("parity: " + p, file=sys.stderr)
    if problems:
        print("parity check failed (%d problem(s))" % len(problems), file=sys.stderr)
        return 1
    print("parity check passed: %d entries, none planned" % len(entries))
    return 0


def main():
    check_only = "--check" in sys.argv[1:]
    old = {}
    if os.path.exists(MANIFEST):
        for e in json.loads(read(MANIFEST)).get("entries", []):
            old[(e["kind"], e["key"])] = e
    entries = []

    def add(kind, key, status, tui, workstream="", notes=""):
        prev = old.get((kind, key))
        if prev:
            # The dashboard now has what only the TUI had: the entry becomes an ordinary one.
            if prev["status"] == "extension" and status != "extension":
                prev = dict(prev, status="implemented", notes=prev.get("notes", "").split(" (the dashboard ")[0])
            entries.append(prev)
            return
        entries.append({"kind": kind, "key": key, "status": status, "tui": tui, "workstream": workstream, "notes": notes})

    route_list, redirects = routes()
    for r in route_list:
        if r in redirects:
            add("route", r, "implemented", "Router", "W1.12", "redirect to " + redirects[r])
        else:
            add("route", r, "planned", "", "", "")
    for page, key, label in tabs():
        route, param = HUB_PAGES[page]
        add("tab", page + ":" + key, "planned", route + "?" + param + "=" + key, "", label)
    for area, name, kind, text in server_exports():
        add("api", name, "implemented", "ArmadaClient." + client_methods().get(name, pascal(name) + "Async"), "W0.2", area)
    entity = {"mission.changed", "voyage.changed", "captain.changed", "deployment.changed", "objective.changed", "incident.changed"}
    for ev in events():
        if ev in entity:
            add("event", ev, "implemented", "NotificationService", "W1.10", "toast and notification history")
        elif ev.startswith(("conversation.", "turn.", "proposal.")):
            add("event", ev, "planned", "AskScreen", "W2.8", "")
        elif ev.startswith("planning-session"):
            add("event", ev, "planned", "PlanningScreen", "W3.4", "")
        else:
            add("event", ev, "planned", "BacklogItemScreen", "W3.6", "")
    for field in settings_fields():
        add("setting", field, "planned", "ServerSettingsScreen", "W7.7", "")
    for route in ["/setup"]:
        add("route", route, "extension", "", "", "TUI-only route")
    # Addresses and tabs that only the TUI has, with where the dashboard shows the same thing. Once the dashboard has one
    # of them, its own entry above stands.
    tab = " (the dashboard opens the tab itself)"
    mission = " (the dashboard shows it on the page of the mission, lineage or conversation)"
    executives = " (the dashboard shows it on the Executives page)"
    for key, screen, workstream, notes in [
            ("/agent-tasks", "AgentTasksScreen", "AG-4.27", "Opens the Tasks tab of Activity" + tab),
            ("/agent-tasks/:id", "AgentTaskScreen", "AG-4.27", "One agent task: who asked, the answer, its steps and artifacts" + tab),
            ("/peers", "PeersScreen", "AG-4.27", "Opens the Peers tab of Organization" + tab),
            ("/peers/:id", "PeerScreen", "AG-4.27", "One peer: the employees it reaches and its rates" + tab),
            ("/plans/:id", "PlanReviewScreen", "AG-6.24", "Plan review: who does each slice, why it fits, and giving a slice to somebody else" + mission),
            ("/artifacts", "ArtifactsScreen", "AG-6.24", "The files work was given or handed in, also of one mission, lineage or conversation" + mission),
            ("/artifacts/:id", "ArtifactScreen", "AG-6.24", "One artifact: a text preview, its details, saving and deleting" + tab),
            ("/tool-servers", "ToolServersScreen", "AG-6.24", "Opens the Tool Servers tab of Configuration" + tab),
            ("/tool-servers/:id", "ToolServerScreen", "AG-6.24", "One tool server: what its tools can do, its last check, and giving it to an employee" + tab),
            ("/workspace/scratch/:id", "ScratchWorkspaceScreen", "AG-6.24", "One scratch workspace: its files, search, editing and cleaning up" + tab),
            ("/standing-orders", "StandingOrdersScreen", "AG-5.23", "Opens the Standing Orders tab of Organization" + tab),
            ("/standing-orders/:id", "StandingOrderScreen", "AG-5.23", "One standing order: its next look, its wakes with the interval drawn over time, and its revisions" + tab),
            ("/wakes", "WakesScreen", "AG-5.23", "Opens the Wakes tab of Organization" + tab),
            ("/wakes/:id", "WakeScreen", "AG-5.23", "One wake: what it found, what it said and why it woke" + tab),
            ("/triggers", "TriggersScreen", "AG-5.23", "Opens the Triggers tab of Organization" + tab),
            ("/triggers/:id", "TriggerScreen", "AG-5.23", "One trigger: how the sender is set up, and the log of what arrived" + tab),
            ("/reports", "ReportsScreen", "AG-5.23", "Opens the Reports tab of Organization" + executives),
            ("/reports/:id", "ReportScreen", "AG-5.23", "One report or brief, with the records behind each figure" + executives),
            ("/registries", "RegistriesScreen", "AG-8.29", "Opens the Registries tab of Delivery" + tab),
            ("/registries/:id", "RegistryScreen", "AG-8.29", "One registry: its key, its packages, and asking it about a version" + tab),
            ("/vault", "VaultSectionsScreen", "AG-8.29", "Opens the Vault tab of Server" + tab)]:
        if not any(e["kind"] == "route" and e["key"] == key for e in entries):
            add("route", key, "extension", screen, workstream, notes)
    # Short addresses of the Feedback lists; the dashboard has the records' pages and the tab.
    for key, screen, notes in [
            ("/findings", "FindingsScreen", "Opens the Findings list of Missions, Feedback"),
            ("/disputes", "DisputesScreen", "Opens the Disputes list of Missions, Feedback"),
            ("/disputes/:id", "FindingScreen", "Opens the finding in dispute, whose page shows the dispute"),
            ("/escalations", "EscalationsScreen", "Opens the Escalations list of Missions, Feedback"),
            ("/consults", "ConsultsScreen", "Opens the Consults list of Missions, Feedback"),
            ("/message-threads", "MessageThreadsScreen", "Opens the Messages list of Missions, Feedback")]:
        if not any(e["kind"] == "route" and e["key"] == key for e in entries):
            add("route", key, "extension", screen, "AG-7.24", notes)
    for key, screen, workstream, notes in [
            ("OrganizationHub:directory", "DirectoryScreen", "AG-3.23", "Directory: find employees by words, duty, skill or tag, with how to reach each (the dashboard tab comes with AG-3.24)"),
            ("OrganizationHub:peers", "PeersScreen", "AG-4.27", "Peers: agent systems of others that may send tasks, what each may ask for" + tab),
            ("Activity:tasks", "AgentTasksScreen", "AG-4.27", "Tasks employees were given, with who asked and where each stands" + tab),
            ("ServerHub:vault", "VaultScreen", "AG-4.27", "Vault: secrets by name and kind; a value is shown after a reason" + tab),
            ("ServerHub:a2a", "A2AScreen", "AG-4.27", "The keys that sign Agent Cards" + tab),
            ("OrganizationHub:orders", "StandingOrdersScreen", "AG-5.23", "Standing Orders: what employees look after by themselves, and when they look next. Wakes and Triggers are views of the same tab" + tab),
            ("Configuration:tool-servers", "ToolServersScreen", "AG-6.24", "Tool Servers: programs that give employees more tools" + tab),
            ("OrganizationHub:reports", "ReportsScreen", "AG-5.23", "Reports and briefs" + executives),
            ("ServerHub:notifications", "NotificationsScreen", "AG-5.23", "Notifications: what reaches you, webhooks and their deliveries" + tab),
            ("DeliveryHub:registries", "RegistriesScreen", "AG-8.29", "Registries: where releases publish packages, and the key for each" + tab)]:
        if not any(e["kind"] == "tab" and e["key"] == key for e in entries):
            add("tab", key, "extension", screen, workstream, notes)
    for name in ["Support.GetI18nCatalogAsync", "Support.GetOpenApiDocumentAsync", "SendRawAsync"]:
        add("api", "tui:" + name.split(".")[-1], "extension", "ArmadaClient." + name, "W0.2", "TUI-only client call")

    entries.sort(key=lambda e: (["route", "tab", "api", "event", "setting"].index(e["kind"]), e["key"]))
    doc = {
        "description": "Dashboard-to-TUI parity manifest (TUI_APP_PLAN.md, Parity enforcement). Generated by scripts/tui/generate-parity-manifest.py; statuses are maintained by hand.",
        "statuses": ["implemented", "planned", "not-applicable", "extension"],
        "entries": entries,
    }
    rendered = json.dumps(doc, indent=2, ensure_ascii=True) + "\n"
    if check_only:
        return check(entries, rendered)
    with open(MANIFEST, "w", encoding="utf-8", newline="\n") as f:
        f.write(rendered)
    counts = {}
    for e in entries:
        counts.setdefault(e["kind"], {}).setdefault(e["status"], 0)
        counts[e["kind"]][e["status"]] += 1
    print(json.dumps(counts))
    return 0


if __name__ == "__main__":
    sys.exit(main())
