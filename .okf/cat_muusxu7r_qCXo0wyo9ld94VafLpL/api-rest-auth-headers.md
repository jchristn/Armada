---
type: "Reference"
title: "REST authentication headers and authorization tiers (client view)"
description: "Send Authorization: Bearer <personal token> (scripts) or X-Token: <session from POST /api/v1/authenticate>; X-Api-Key is gone since 2.0.0. Some acts also need X-Armada-Elevation. 401 unauthenticated, 403 role or person, 404 cross-tenant, 429 locked out."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:48:19.9752220Z"
slug: "api-rest-auth-headers"
category: "cat_muusxu7r_qCXo0wyo9ld94VafLpL"
links: ["security-identities", "route-authorization-registry", "login-rate-limiting", "api-rest-error-response"]
version: "2"
salience: "0.5"
---
Client contract (docs/REST_API.md#authentication; identities in [[security-identities]], enforcement in [[route-authorization-registry]], lockout in [[login-rate-limiting]]).
- Authorization: Bearer <token>: a personal token (`armada token create`, POST /api/v1/credentials). Shown once.
- X-Token: <session>: from POST /api/v1/authenticate {Email, Password, TenantId}; 24 hours, or 30 days for the CLI and TUI. DELETE /api/v1/account/session ends it.
- X-Armada-Elevation: beside a session, for acts that need the person: POST /api/v1/account/elevate with the password. It ends access.elevationMinutes (15) after its last use. Without it: 403 with Data.Code ElevationRequired; a token gets PersonOnly.
- X-Api-Key was removed in 2.0.0 and answers 401 with the replacement.

Harness tokens and run tokens are for MCP only; REST answers 401. Tiers: NoAuthRequired, Authenticated, TenantAdmin, AdminOnly; docs/api-surface-2.0.json gives the tier of every route. Failures: 401, 403, 404 for a record of another tenant, 429 with Retry-After while an account or address is locked.
