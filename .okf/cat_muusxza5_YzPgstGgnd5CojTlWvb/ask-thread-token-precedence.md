---
type: "Reference"
title: "The run token always wins; mixed identities are refused (F-31)"
description: "A run token (a conversation turn's or a mission's) decides who calls MCP, whatever other credential is on the request, and a refused run token is not rescued by a good credential beside it."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:34:16.9279600Z"
slug: "ask-thread-token-precedence"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["ask-captain-auto-approve-off", "security-identities", "tui-approvals-center"]
version: "3"
salience: "0.5"
---
A conversation turn and a mission launch each carry a run token (armada_rt_...), called the thread token until 2.0.0. It is accepted by MCP only; REST and /ws refuse it. F-31: a captain CLI that also sent its owner's bearer token was authenticated by that token and passed the approval gate. Since then a run token wins over any other credential on the request, and when it is refused the request is refused. It stops with its run (401 RunEnded). Test: Services.RunTokens. Read docs/MCP_API.md#run-tokens and docs/AUTHORITY.md.
