---
type: "Project"
title: "O-20 (closed in 2.0.0): a local process could call MCP without a credential"
description: "The loopback exception is removed. Every mission launch and conversation turn has a run token of its own, and a person's harness has a harness token."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:37:29.9164570Z"
slug: "open-o20-loopback-mcp-default-tenant"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["loopback-mcp-unauthenticated", "open-o04-harbor-mcp-credential", "decision-v1-mcp-auth-d2", "mcp-tool-caller-scoping"]
version: "2"
salience: "0.5"
---
In 1.x any process on the Admiral host could call MCP as the default tenant's tenant admin (O-20). Closed in two steps: run tokens for each mission launch (F-36), then in 2.0.0 the removal of the exception itself (F-57). A run token (armada_rt_...) is accepted only by MCP, acts as the mission's employee and not as the administrator it works for, and ends with its run. Antigravity missions get no token and report through their output. Read docs/MCP_API.md#run-tokens.
