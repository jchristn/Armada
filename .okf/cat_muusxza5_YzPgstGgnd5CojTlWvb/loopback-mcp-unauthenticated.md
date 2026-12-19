---
type: "Reference"
title: "MCP needs a credential on every address (since 2.0.0)"
description: "The loopback exception of 1.x (mcp.allowUnauthenticatedLoopback) is gone: every MCP call needs a personal, harness or run token, also from the Admiral's own machine; anything else gets 401."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:34:11.5357900Z"
slug: "loopback-mcp-unauthenticated"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["decision-v1-mcp-auth-d2", "open-o20-loopback-mcp-default-tenant", "mcp-tool-authorization-registry", "lesson-mcp-host-binding"]
version: "2"
salience: "0.5"
---
Since 2.0.0 (F-57, docs/SECURITY_REVIEW.md) the setting mcp.allowUnauthenticatedLoopback and the exception it stood for are removed, and the key is ignored in settings.json. A missing, invalid or expired credential gets 401 with a WWW-Authenticate header on every listener.

What MCP accepts: a personal token, a harness token (armada_harness_..., made by `armada mcp install`), and the run token (armada_rt_...) that the Admiral gives each mission launch and conversation turn. A person's session and a Harbor credential are refused. Until 2.0.0 a loopback caller with no credential acted as the tenant admin of the default tenant (O-20, closed). Test: E2E.SecurityDefaults, E2E.HarnessTokens. Read docs/MCP_API.md#authentication.
