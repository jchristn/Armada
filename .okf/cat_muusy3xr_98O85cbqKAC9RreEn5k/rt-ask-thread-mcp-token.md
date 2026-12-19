---
type: "Reference"
title: "Run tokens: what a turn or a mission signs its MCP calls with"
description: "Each conversation turn and each mission launch gets its own run token (armada_rt_..., rtk_). Only MCP accepts it, and it ends with the run."
timestamp: "2026-12-19T00:00:00.0000000Z"
created: "2026-10-05T05:35:30.6809000Z"
slug: "rt-ask-thread-mcp-token"
category: "cat_muusy3xr_98O85cbqKAC9RreEn5k"
links: ["api-mcp-ask-gate", "arch-ask-armada-flow", "rt-launch-isolation"]
version: "2"
salience: "0.5"
---
RunTokenService issues it; CaptainThreadMcpPlanner writes the captain's MCP configuration with it and without the person's own Armada entry. The token names the run, its employee and its lineage, so the server knows who acts without trusting anything the agent says. REST and the WebSocket answer 401 to it. It stops working when the turn ends, or when the mission is no longer Assigned or InProgress on that captain. See docs/MCP_API.md#run-tokens.
