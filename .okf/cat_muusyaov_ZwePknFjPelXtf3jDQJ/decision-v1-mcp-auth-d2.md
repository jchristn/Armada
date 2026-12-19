---
type: "Project"
title: "V1 D2: MCP authenticated by default, loopback exception"
description: "Decided for 1.0.0 and replaced in 2.0.0: MCP needed a credential except from loopback. Since 2.0.0 there is no exception."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:23:55.5514810Z"
slug: "decision-v1-mcp-auth-d2"
category: "cat_muusyaov_ZwePknFjPelXtf3jDQJ"
links: ["open-security-followups"]
version: "2"
salience: "0.5"
---
Decided 2026-10-04 for 1.0.0: MCP is authenticated, except for calls from loopback to a loopback-bound listener while Mcp.AllowUnauthenticatedLoopback was true, so that a local Claude Code worked without a token. Replaced in 2.0.0 (F-57): the setting and the exception are gone, and `armada mcp install` gives each harness a token instead. See [[loopback-mcp-unauthenticated]].
