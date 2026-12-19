---
type: "Reference"
title: "Security identities: session, personal, harness, Harbor and provisioning credentials, run tokens, proxy"
description: "CredentialKindEnum has Session, Personal, Harness, Harbor and Provisioning, each accepted only by its own surfaces; captains use run tokens (MCP only). The local API key and the loopback MCP caller of 1.x are gone."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:32:59.3558560Z"
slug: "security-identities"
category: "cat_muusxza5_YzPgstGgnd5CojTlWvb"
links: ["route-authorization-registry", "loopback-mcp-unauthenticated", "ask-thread-token-precedence", "local-api-key-system-identity"]
version: "2"
salience: "0.5"
---
- Session: a person signs in (POST /api/v1/authenticate, `armada login`). REST and /ws accept it; MCP does not. 30 days for the CLI and TUI, 24 hours otherwise.
- Personal token: `armada token create` or POST /api/v1/credentials. REST, /ws and MCP.
- Harness token (armada_harness_...): made by `armada mcp install` or POST /api/v1/credentials/harness. MCP only, with its owner's permissions; an act that needs a person answers PersonOnly unless the owner lent the token that approval.
- Harbor credential: for one Harbor. Its link, and its own status reads on REST.
- Provisioning credential: hosted mode only, for the account portal's calls.
- Run token (armada_rt_...): made by the Admiral for one mission launch or one conversation turn. MCP only; it decides who calls, whatever else is on the request, and ends with the run.
- Proxy: Armada.Proxy has a password of its own; relayed calls still need an Armada credential.

A credential is sent as `Authorization: Bearer <token>` or `X-Token`. Values are shown once; the database holds a hash, and for personal, harness and Harbor credentials an encrypted copy. Some acts need the person again: POST /api/v1/account/elevate with the password, then X-Armada-Elevation (ElevationRequired, PersonOnly). Read docs/REST_API.md#authentication and docs/SECURITY_REVIEW.md.
