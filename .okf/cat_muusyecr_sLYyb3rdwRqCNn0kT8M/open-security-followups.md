---
type: "Project"
title: "Open security findings: where they stand"
description: "docs/SECURITY_REVIEW.md has the table. Closed since 1.0: O-03, O-04, O-06, O-17, O-18, O-20. O-11 (proxy identity and TLS validation), O-13 (owner-only broadcasts) and O-19 (locale strings) are the ones to read there."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:27:00.2341700Z"
slug: "open-security-followups"
category: "cat_muusyecr_sLYyb3rdwRqCNn0kT8M"
links: ["decision-v1-mcp-auth-d2", "open-v1-readiness-remaining"]
version: "2"
salience: "0.5"
---
docs/SECURITY_REVIEW.md is the authoritative table; read the row before relying on this note. Closed: O-03 status scope, O-04 split-mode captains (run tokens), O-06 and O-17 tenant seeding and password change (F-37), O-18 stdio MCP (F-58), O-20 loopback MCP (F-57). Still described there: O-05 (the WebSocket upgrade and the Harbor link are not rate limited), O-11 (Armada.Proxy has one shared password with no per-user identity; AllowInvalidCertificates disables tunnel TLS validation), O-13 (owner-only delivery of process output), O-19 (new security strings in English in some locales).
