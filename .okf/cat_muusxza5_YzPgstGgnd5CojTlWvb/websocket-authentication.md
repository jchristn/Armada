---
type: "Reference"
title: "WebSocket /ws authentication and tenant-scoped events"
description: "The /ws upgrade requires a session or a personal token (browsers send it as ?token=); a command has the permissions of its route; events reach only those who may read the record (conversation events only the owning user); allTenants for global admins only."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:35:41.4341500Z"
slug: "websocket-authentication"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["open-o03-status-server-wide", "open-o13-unscrubbed-broadcasts", "dashboard-websocket"]
version: "2"
salience: "0.5"
---
The WebSocket hub on the Admiral port at /ws requires a credential at upgrade. Browsers cannot set Authorization on a WebSocket, so the dashboard and TUI pass the session token as the token query parameter (request logs omit query strings, F-15). Since 2.0.0 a command has the permissions of the route it stands for (1.x asked for a global admin). Server broadcasts (mission, voyage, captain, check-run, objective, deployment, incident, runbook-execution, approval-needed, conversation.*) reach only sockets in the entity's tenant that may read the record; conversation.*, turn.* and proposal.* go to the owning user only; the subscribe route's allTenants flag is honored for global admins only. Run tokens and harness tokens are refused on WebSocket. The status snapshot is scoped to the caller's tenant (O-03, closed). Open: the upgrade is not login rate limited (O-05). Test: E2E.WebSocketSecurity.
