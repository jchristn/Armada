---
type: "Project"
title: "O-04 (Medium, open by design): split-mode captains receive no MCP credential"
description: "Closed (F-29, F-36): a captain that a Harbor launches gets a run token for its MCP calls. The token acts for the run and is visible to the Harbor host while the run lasts."
timestamp: "2026-10-05T05:36:09.4914290Z"
created: "2026-10-05T05:36:09.2644800Z"
slug: "open-o04-harbor-mcp-credential"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["harbor-link-authentication", "open-o20-loopback-mcp-default-tenant", "harbor-setup-split-mode"]
version: "1"
salience: "0.5"
---
Until F-36 the Harbor runner wrote no MCP credential, so with authenticated MCP on a non-loopback Admiral the call-home tool calls of its captains were refused. Now every launch, on a Harbor too, has a run token of its own that ends with the run ([[rt-ask-thread-mcp-token]]). Id takeover was closed by F-29. What stays: the Harbor host can see the token while the run lasts, so use a Harbor only on a computer that you trust. docs/SECURITY_REVIEW.md, O-04.
