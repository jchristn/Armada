---
type: "Project"
title: "Harbor settings.json keys are PascalCase and case-sensitive; link is on port 7890"
description: "HarborAppSettings uses default System.Text.Json (PascalCase, case-sensitive), so camelCase keys in the Harbor's settings.json are ignored and overwritten; default ServerLinkUrl is ws://127.0.0.1:7890/v1.0/harbor/connect, not 7891."
timestamp: "2026-10-05T05:36:12.3076960Z"
created: "2026-10-05T05:36:12.0561900Z"
slug: "harbor-settings-pascalcase-and-link-port"
category: "cat_muusycl1_gCgWgPNmexMeVNveUK6"
version: "1"
salience: "0.5"
---
Found 2026-10-04 while updating the README for v1.0. src/Armada.Harbor/HarborAppSettings.cs loads and saves with JsonSerializer default options (no naming policy, no PropertyNameCaseInsensitive), so ~/.armada-harbor/settings.json is written in PascalCase (ServerLinkUrl, AccessKey, Capabilities, MaxConcurrentJobs, ...) and camelCase keys are silently ignored, then overwritten on the next Save() at startup. docs/HARBOR.md says so too. The code default of the link URL is ws://127.0.0.1:7890/v1.0/harbor/connect (the link lives on the Admiral port, per docs/OPERATIONS.md and compose.split.yaml).
