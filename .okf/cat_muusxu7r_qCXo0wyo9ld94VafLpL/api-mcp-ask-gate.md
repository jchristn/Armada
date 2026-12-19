---
type: "Reference"
title: "MCP calls of a turn are decided by authority"
description: "Since 2.0.0 a turn's tool call runs when it only reads or when an authority item covers it; otherwise it becomes a proposal (aap_). The per-thread auto-approve switch is gone."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:49:35.2145770Z"
slug: "api-mcp-ask-gate"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["arch-ask-armada-flow", "rt-ask-thread-mcp-token", "term-ask-thread", "api-ask-rest-routes"]
version: "2"
salience: "0.5"
---
The decision order is AuthorityDecisionTable (src/Armada.Core/Authorization), applied by AuthorityService. Every tool declares its resource, operation, permission level and authority kind in McpToolAuthorizationRegistry; a tool without a declaration is refused. Acts only a person may do are in PersonOnlyActs and answer PersonOnly.

A held call in a conversation answers that it was proposed and must not be retried. In a mission of an employee that directs others the mission waits (WaitingForApproval). A stage worker gets AuthorityRequired with MissingKind, MissingScopes and Approvers. See docs/AUTHORITY.md and docs/MCP_API.md#conversation-turn-calls.
