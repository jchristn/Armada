---
type: "Reference"
title: "Signal (1.x) is an event, a finding or a message since 2.0.0"
description: "2.0.0 removed signals (sig_). What Armada wrote is an event (evt_), a defect found in work is a finding, and telling an employee something is a message (send_message). Read docs/UPGRADING.md."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:29:29.7982870Z"
slug: "term-signal"
category: "cat_muusxrxu_YBcdiRddqNsX3iS6xvM"
links: ["rt-armada-protocol-lines", "term-armada-event"]
version: "2"
salience: "0.5"
---
Removed in 2.0.0: the Signal model, sig_ ids, /api/v1/signals, the MCP tools send_signal and delete_signals, the WebSocket commands list_signals and send_signal, and the Activity source "signals". The removed names answer with a notice that names the replacement (docs/REMOVED_IN_2.0.md).

Instead: events (/api/v1/events, MCP enumerate events with eventType, for example mission.assigned and captain.progress), findings (/api/v1/findings, MCP file_finding), and messages to an employee (POST /api/v1/messages, MCP send_message). Migration 255 carried the stored signals over as events with the id evt_ followed by the signal's id. Agent progress is still carried by [ARMADA:*] output lines ([[rt-armada-protocol-lines]]).
