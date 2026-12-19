---
type: "Reference"
title: "Dashboard navigation groups (navModel.ts)"
description: "Dashboard and Executives top level, then OPERATIONS (Needs You, Dispatch, Fleet Actions, Missions, Activity, Insights), BUILD (Organization, Vessels, Captains, Delivery), CONFIGURATION, SYSTEM (API Explorer, Settings /server)."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:40:57.8197820Z"
slug: "dashboard-nav-groups"
category: "cat_muusy8qc_AsjfDxPplXsolcBQsiq"
links: ["dashboard-routes-and-hubs", "tui-routing-and-hubs", "tui-parity-generator-and-suite"]
version: "2"
salience: "0.5"
---
src/Armada.Dashboard/src/lib/navModel.ts is the one source of the navigation, shared with the mobile app; components/navConfig.tsx adds the icons. Top level: Dashboard (/) and Executives (/executives, never nested: the main way to drive Armada). OPERATIONS: Needs You, Dispatch (with a Backlog tab), Fleet Actions, Missions (Voyages, Merge Queue, Feedback and Black Box as tabs), Activity (requests, events, history, usage, agent acts, tasks, lineages), Insights. BUILD: Organization (chart, employees, standing orders, peers), Vessels, Captains, Delivery (deployments, environments, releases, registries, incidents, checks, runbooks). CONFIGURATION: the Configuration hub. SYSTEM: API Explorer and Settings (/server: storage, CLI tool permissions, diagnostics, tenants, users, access, vault, guards, notifications). flattenNavCommands() feeds the command palette. The TUI's Routing/NavCatalog.cs mirrors it, so a change needs the parity manifest regenerated.
