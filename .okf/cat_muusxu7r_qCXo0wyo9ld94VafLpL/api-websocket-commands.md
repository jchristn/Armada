---
type: "Reference"
title: "WebSocket commands: one for every route"
description: "Since 2.0.0 every REST route has a command on /ws with the route's own authorization, declared in WebSocketSurface. No longer for global admins only."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:50:11.5662930Z"
slug: "api-websocket-commands"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["api-websocket-connection", "arch-websocket-hub"]
version: "2"
salience: "0.5"
---
Send {"Route":"command","action":"<name>", ...}. The hub maps the command to its route and sends it through the same request pipeline, so scoping, elevation and errors are those of REST. docs/WEBSOCKET_API.md has the generated table (command, route, fields, body, role) and the routes that have no command, each with its reason. A run token is refused. When you add a route, add its command or an exception in src/Armada.Server/WebSocket, or E2E.WebSocketParity fails; then run scripts/common/generate-api-surface.sh.
