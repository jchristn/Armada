---
type: "Reference"
title: "WebSocket event types and who receives them"
description: "docs/WEBSOCKET_API.md describes every event and docs/api-surface-2.0.json lists them. Record events go to those who may read the record, conversation.*, turn.* and proposal.* to the owning user, status.snapshot to the subscriber."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:50:02.7941750Z"
slug: "api-websocket-events"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["api-websocket-connection", "arch-websocket-hub", "term-armada-event"]
version: "2"
salience: "0.5"
---
The list is declared in WebSocketSurface and frozen in docs/api-surface-2.0.json (webSocket.events); docs/WEBSOCKET_API.md gives the payload of each and its delivery table.

Families: the <entity>.changed events (mission, voyage, captain, employee, check-run, objective, deployment, incident, lineage, freeze, trigger, escalation, finding and others), mission.* steps, approval-needed, cli_permission.*, conversation.* (changed, message, chunk, thinking, tool, work), turn.changed, proposal.changed, blackbox.*, secret.*, release.*, and status.snapshot on subscribe. 2.0.0 replaced ask.* with conversation.*, turn.* and proposal.*, and removed planning-session.* and objective-refinement-session.*. A server broadcast of process output is cleaned of the secret values handed to runs.
