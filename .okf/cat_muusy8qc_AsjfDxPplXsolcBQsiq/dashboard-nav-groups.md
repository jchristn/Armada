---
type: "Reference"
title: "Dashboard navigation groups (navModel.ts)"
description: "Dashboard, Executives and Needs You top level, then AGENTS (Organization, Captains), WORK (Dispatch, Missions, Fleet Actions, Delivery, Vessels), INSIGHTS (Insights, Activity), SETUP (Configuration, Settings /server, API Explorer)."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:40:57.8197820Z"
slug: "dashboard-nav-groups"
category: "cat_muusy8qc_AsjfDxPplXsolcBQsiq"
links: ["dashboard-routes-and-hubs", "tui-routing-and-hubs", "tui-parity-generator-and-suite"]
version: "2"
salience: "0.5"
---
src/Armada.Dashboard/src/lib/navModel.ts is the one source of the navigation, shared with the mobile app; components/navConfig.tsx adds the icons. Top level: Dashboard (/), Executives (/executives) and Needs You (/inbox). AGENTS: Organization (Org Chart, Employees, Directory, Templates, Standing Orders, Peers) and Captains. WORK: Dispatch (with a Backlog tab), Missions (Voyages, Merge Queue, Feedback and Black Box as tabs), Fleet Actions, Delivery, Vessels. INSIGHTS: Insights and Activity. SETUP: Configuration, Settings (/server: Server, Access, Security, Integrations, Diagnostics) and API Explorer. docs/DASHBOARD_NAVIGATION.md describes every page. flattenNavCommands() feeds the command palette. The TUI's Routing/NavCatalog.cs mirrors it, so a change needs the parity manifest regenerated.
