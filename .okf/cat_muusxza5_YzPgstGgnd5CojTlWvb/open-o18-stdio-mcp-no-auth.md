---
type: "Project"
title: "O-18 (closed in 2.0.0): `armada mcp stdio` is a bridge with a token"
description: "armada mcp stdio no longer opens the database. It passes messages to the running Admiral's MCP endpoint with a run token or a harness token."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:37:19.6268520Z"
slug: "open-o18-stdio-mcp-no-auth"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["helm-cli-server-commands", "mcp-tool-authorization-registry"]
version: "2"
salience: "0.5"
---
Until 2.0.0 `armada mcp stdio` ran the tool handlers itself, opened the database directly and had no authentication (O-18). Closed by F-58: it is a bridge that sends each message to the Admiral's MCP endpoint. In a captain's run it uses ARMADA_MCP_TOKEN and ARMADA_MCP_URL and nothing else; otherwise --token, ARMADA_TOKEN, or the harness token that `armada mcp install` stored. A session is refused, and the Admiral must run. Test: E2E.HarnessTokens (bridge_is_the_admiral). Read docs/MCP_API.md#stdio-transport.
