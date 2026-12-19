---
type: "Project"
title: "O-13 (Low, partly closed): process output in WebSocket broadcasts"
description: "2.0.0 cleans check-run output and every broadcast of the values handed to runs; planning sessions, the other half of the finding, are removed. docs/SECURITY_REVIEW.md still lists it."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:36:55.5854690Z"
slug: "open-o13-unscrubbed-broadcasts"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["secrets-redaction-and-request-history", "websocket-authentication"]
version: "2"
salience: "0.5"
---
Found in 1.x: planning-session tool output and check-run output reached every socket in the tenant without SecretRedactor. Since 2.0.0 planning sessions do not exist, and check-run output and every broadcast are cleaned of the secret values handed to runs. docs/SECURITY_REVIEW.md keeps the entry for owner-only delivery. A new broadcast payload with process output must pass the same cleaning.
