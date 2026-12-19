---
type: "Reference"
title: "The local API key of 1.x is gone (settings.json apiKey, X-Api-Key)"
description: "2.0.0 removed the generated ak_ key, the X-Api-Key header and the identity system@armada that they stood for. The CLI uses the session of armada login; a script uses a personal token."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:34:46.8341760Z"
slug: "local-api-key-system-identity"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["security-identities", "helm-cli-server-commands", "secrets-redaction-and-request-history"]
version: "2"
salience: "0.5"
---
Until 2.0.0 the Admiral generated an API key into settings.json, and a request with X-Api-Key acted as the global admin system@armada. Since 2.0.0 the key is ignored, and X-Api-Key is answered with 401 whose message says to send `Authorization: Bearer <token>`.

Instead: `armada login` (a session of 30 days, shared by the CLI and the TUI through the OS keychain or a file only the user can read), `armada token create` for a script (--token or ARMADA_TOKEN), and `armada mcp install` for an agent harness. A global admin stops and restarts the server with their session. Read docs/UPGRADING.md#scripts-that-sent-x-api-key and [[security-identities]].
