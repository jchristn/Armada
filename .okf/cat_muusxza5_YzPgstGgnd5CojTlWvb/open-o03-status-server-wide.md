---
type: "Project"
title: "O-03 (closed): GET /api/v1/status is scoped to the caller's tenant"
description: "Status on REST, the MCP status tool and the WebSocket snapshot show the caller's tenant; global admins see every tenant. Test: E2E.SurfaceScoping."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:36:04.0987280Z"
slug: "open-o03-status-server-wide"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["websocket-authentication", "security-review-living-document"]
version: "2"
salience: "0.5"
---
In early 1.x the status shape was server-wide: counts, active voyage titles and the last signals of every tenant reached any authenticated user. Closed: REST, MCP and the WebSocket snapshot scope it to the caller's tenant, and global admins still see every tenant (E2E.SurfaceScoping). The server-wide fields RemoteTunnel and MemoryPressureDeferrals remain visible. Do not add cross-tenant fields to these payloads. Since 2.0.0 the field is RecentEvents, not RecentSignals.
