# Armada REST API Reference

### v1.3.0 configurable captain selection

`POST /api/v1/missions/{id}/captain-selection/recovery` authorizes or revokes mission-specific recovery permissions. It requires a tenant/system administrator with a user identity, a visible Pending mission, and `{ "ExpectedRevision": 0, "AllowFallback": false, "ReserveException": false, "Reason": "Operator explanation" }`. Read the current revision from the selection summary first. A stale revision or already-admitted mission returns 409; viewers receive 403 and foreign resources remain 404. Every revision retains actor, reason and time. An admitted decision references its exact authorization, available as `Recovery` in historical detail. Neither permission overrides hard quota, cooldown, strict routing, scope or capacity. Summary also returns role-aware `CanManageRecovery`.

The live `UsageSelection` settings group supports `FirstAvailable`, `MostRemainingAllowance` (shown as Lowest usage), `MostUsedAllowance` (shown as Drain one login first) and (1.7.0) `Fastest` (lowest observed stage duration for the employee) strategies. GET settings reports the current revision/capabilities; PUT accepts `ExpectedUsageSelectionRevision` and returns 409 for stale revisions. Enforce is available as an explicit opt-in; Observe/FirstAvailable remains the default. New authenticated mission selection summary/history/preview and retained decision/candidate routes are documented in [live configuration and Observe history](usage-selection/LIVE_CONFIGURATION_AND_OBSERVE.md). Observe preserves actual legacy routing and records the configured strategy's hypothetical choice. See the [enforcement and inspection guide](usage-selection/ENFORCEMENT_AND_MISSION_INSPECTION.md) for operational behavior. Preview is read-only; internal account keys are excluded from selection DTOs.


### v1.3.0 concurrency schema boundary

Migrations 119–121 complete the storage transition. Captain responses contain `MaxConcurrency`, `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; `CurrentMissionId` and `CurrentDockId` are removed. Read each mission for its `DockId`, `ProcessId`, heartbeat and recovery attempts. Captain `ProcessId` is reserved for exclusive sessions. Vessel requests use `MaxParallelVoyages` and `MaxParallelMissionsPerVoyage`; `AllowConcurrentMissions` is removed. Helm rejects `--allow-concurrent` with replacement options.

Mission metadata adds `RescueOfMissionId`, `BranchStrategy`, `BaseBranchName`, `ReadyUtc`, `AssignedUtc`, `Depth`, `OwnedPathsJson` and `ReadsPathsJson`. Rescue links migrate out of `ParentMissionId`; deleting the original clears the rescue link. Assignment time is recorded atomically with the slot claim. A live agent's `Testing` marker is progress information; execution remains `InProgress` so capacity and exit ownership are retained. Migration 121 normalizes live legacy Testing jobs and preserves their process handles.

This is an owner-approved compatibility exception for v1.3.0; see [compatibility](COMPATIBILITY.md#history) and [upgrade guidance](UPGRADING.md#v120-to-v130). Back up before upgrading and restore that backup before running an older release.


## v1.3.0: parallelization and concurrency

Captain create/update accepts `MaxConcurrency` (JSON `maxConcurrency`), clamped to 1..`Concurrency.MaxCaptainConcurrency` (hard ceiling 256). Creation defaults to 1 for CLI runtimes and 4 for ApiEndpoint/Mux, or configured server defaults. Updates that omit it preserve the current value. Lowering it does not stop running work. REST, MCP and WebSocket return server-owned `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; client writes cannot replace these ownership fields. Analysis is exclusive, and a quarantined captain accepts no new missions while existing work continues. The singular `CurrentMissionId` and `CurrentDockId` fields were removed in migration 121; use active mission IDs to find each mission's dock and process. Admission serializes vessel checks separately from shared capacity claims, with bounded lock waits. A lock timeout leaves the mission Pending for retry; no new endpoint or request field is needed. Equivalent captains with fewer occupied slots are preferred after explicit/employee/tier routing. See [testing](CONCURRENCY_TESTING.md).

**Version:** 2.1.0
**Base URL:** `http://localhost:7890`
**Content-Type:** `application/json`

Machine-readable OpenAPI 3.1 is available at `GET /openapi.json` without a credential, and the interactive Swagger UI is available at `/swagger`. To generate a client, fetch that document from the server you will call; see [OpenAPI Discovery](#openapi-discovery). When this document and the live server ever diverge, the OpenAPI output is the canonical route and schema source.

The route list, with the authorization each route requires, is in [API_SURFACE_2.0.md](API_SURFACE_2.0.md);
what the compatibility promise covers is in [COMPATIBILITY.md](COMPATIBILITY.md). Routes whose OpenAPI summary starts
with `[Experimental]` (tag `Experimental`: the Harbor management routes and server rebuild/rollback) are outside that
promise.

**JSON casing.** REST request and response bodies use PascalCase property names (`MaxResults`, `VesselId`), enum values
as strings, and omit null-valued properties. Request bodies are matched case-insensitively, so camelCase input is
accepted. The WebSocket API uses camelCase instead (see [WEBSOCKET_API.md](WEBSOCKET_API.md)); MCP tool arguments are
camelCase while tool results keep the PascalCase entity shapes (see [MCP_API.md](MCP_API.md)). The dashboard client
camelizes REST responses.

---

## Table of Contents

- [Authentication](#authentication)
  - [Elevation](#elevation)
  - [Run Tokens](#run-tokens)
  - [The First Sign-In](#the-first-sign-in)
  - [Password Storage](#password-storage)
  - [Login Rate Limiting](#login-rate-limiting)
  - [Authorization Tiers](#authorization-tiers)
  - [Data Scoping (who sees and edits what)](#data-scoping-who-sees-and-edits-what)
  - [Authorization Matrix](#authorization-matrix)
- [Pagination](#pagination)
  - [Breaking changes: whole-list routes retired](#breaking-changes-whole-list-routes-retired)
- [Idempotency keys](#idempotency-keys)
- [Attention signals](#attention-signals)
- [Contract version](#contract-version)
- [Error Responses](#error-responses)
- [Endpoints](#endpoints)
  - [Authentication Endpoints](#authentication-endpoints)
  - [Tenant Management](#tenant-management)
  - [User Management](#user-management)
  - [Credential Management](#credential-management)
  - [Status](#status)
  - [Fleets](#fleets)
  - [Vessels](#vessels)
  - [Vessel Import](#vessel-import)
  - [Vessel Health](#vessel-health)
  - [Voyages](#voyages)
  - [Missions](#missions)
  - [Captain Selection](#captain-selection)
  - [Captains](#captains)
  - [Runtime Logins](#runtime-logins)
  - [Conversations and executives](#conversations-and-executives)
  - [CLI Permissions](#cli-permissions)
  - [Stage Outcomes and Failure-Cause Rules](#stage-outcomes-and-failure-cause-rules)
  - [Handoff Artifacts](#handoff-artifacts)
  - [Stage Submissions](#stage-submissions)
  - [Reliability](#reliability)
  - [Black Box](#black-box)
  - [Evaluate (Model Probe Runs)](#evaluate-model-probe-runs)
  - [Model Profiles](#model-profiles)
  - [Model scorecard](#model-scorecard)
  - [Model Alerts](#model-alerts)
  - [Fixture Battery](#fixture-battery)
  - [Push Notifications](#push-notifications)
  - [Events](#events)
  - [Docks](#docks)
  - [Merge Queue](#merge-queue)
  - [Harbors](#harbors)
  - [Jobs](#jobs)
  - [Fleet Actions](#fleet-actions)
  - [Inbox](#inbox)
  - [Skills](#skills)
  - [Project Profiles](#project-profiles)
  - [Playbooks](#playbooks)
  - [Prompt Templates](#prompt-templates)
  - [Employees](#employees)
  - [Moves, retirements, retunes and trials](#moves-retirements-retunes-and-trials)
  - [Envelopes and the fit check](#envelopes-and-the-fit-check)
  - [Employee authority](#employee-authority)
  - [Organization](#organization)
  - [Agent audit](#agent-audit)
  - [Pipelines](#pipelines)
  - [Model Endpoints](#model-endpoints)
  - [Memories](#memories)
  - [Backup and Restore](#backup-and-restore)
  - [Workspace](#workspace)
  - [Findings](#findings)
  - [Freezes](#freezes)
  - [Guards](#guards)
  - [Hiring](#hiring)
  - [Employee templates](#employee-templates)
  - [Budgets](#budgets)
  - [Lineages](#lineages)
  - [Insights](#insights)
  - [Escalations and disputes](#escalations-and-disputes)
  - [Agent tasks](#agent-tasks)
  - [Inboxes, desks and reports](#inboxes-desks-and-reports)
  - [Notification endpoints and delivery preferences](#notification-endpoints-and-delivery-preferences)
  - [Standing orders and wakes](#standing-orders-and-wakes)
  - [Consults and messages](#consults-and-messages)
  - [Peers, remote employees and employee tools](#peers-remote-employees-and-employee-tools)
  - [Planning Sessions (removed in 2.0.0)](#planning-sessions-removed-in-200)
  - [Objectives](#objectives)
  - [Workflow Profiles](#workflow-profiles)
  - [Check Runs](#check-runs)
  - [Environments](#environments)
  - [Deployments](#deployments)
  - [Releases](#releases)
  - [Incidents](#incidents)
  - [Runbooks](#runbooks)
  - [History](#history)
  - [Runtime Helpers](#runtime-helpers)
  - [Request History](#request-history)
  - [Account Usage](#account-usage)
  - [Token Usage](#token-usage)
  - [OpenAPI Discovery](#openapi-discovery)
- [Per-Step Captain Selection](#per-step-captain-selection)
- [Data Types](#data-types)
  - [Models](#models)
  - [Enumerations](#enumerations)
  - [Request Types](#request-types)
  - [Response Wrappers](#response-wrappers)
- [Quick Endpoint Summary](#quick-endpoint-summary)
- [Additional Ports](#additional-ports)
- [CORS](#cors)

---

## Authentication

Every endpoint needs a credential, except those listed as exempt. There are two ways to present one:

```
X-Token: <session>
Authorization: Bearer <token>
```

| Kind | Where it comes from | What accepts it |
|---|---|---|
| `Session` | A person signs in: `POST /api/v1/authenticate`, `armada login` | REST and the WebSocket |
| `Personal` | `POST /api/v1/credentials`, `armada token create` | REST, the WebSocket and MCP |
| `Harness` | `POST /api/v1/credentials/harness` | MCP |
| `Harbor` | `POST /api/v1/credentials/harbor`, for one Harbor | That Harbor's link, and its own status reads on REST |
| `Provisioning` | `POST /api/v1/credentials/provisioning`, in hosted mode | The [calls of the account portal](HOSTED_PLATFORM_CONTRACT.md#the-provisioning-credential) on REST, and no others |

The route decides the kind. A value is shown once, when it is created. The Admiral stores its SHA-256 hash, and for
personal, harness and Harbor tokens an encrypted copy. Lists and reads show neither. A session of the CLI or the
TUI lasts 30 days, any other 24 hours. `DELETE /api/v1/account/session` ends it.

The Admiral also gives its own captains narrower tokens: one for a conversation turn and one for each mission launch. Only
the MCP server accepts them. A mission's token stops working when the mission is no longer `Assigned` or `InProgress` on
that captain, and it never carries global admin rights.

### Elevation

Some acts need the person, not only the session. `POST /api/v1/account/elevate` with the password answers an
`Elevation`; send it as `X-Armada-Elevation` beside the session. It works for that session only and ends
`access.elevationMinutes` (15) after its last use, at sign-out, and when the Admiral restarts. Keep it in memory.

| Answer (`403`, `Data.Code`) | Meaning |
|---|---|
| `ElevationRequired` | Sign in again with the password, then repeat the request |
| `PersonOnly` | A token asked for something that only a signed-in person may do, or the act stays at the Admiral and the request came through the Proxy |
| `AccountHeld` | Somebody outside the tenant changed the account, so it may not do acts that stay at the Admiral yet |

Creating, replacing, enabling and revealing a token need elevation from every client. A wrong password counts as a
failed sign-in of the account ([Login Rate Limiting](#login-rate-limiting)).

### Run Tokens

The Admiral gives each mission launch and each conversation turn a run token (`armada_rt_...`). It is accepted only by the
MCP server. REST answers `401` to a request that carries one, whatever other credential is beside it. See
[MCP_API.md](MCP_API.md#run-tokens).

### The First Sign-In

No password or token is known in advance. The first administrator, `admin@armada`, gets the password in
`ARMADA_INITIAL_ADMIN_PASSWORD`, or a generated one that the Admiral prints once and keeps in `first-sign-in.txt` in the
data directory until the first sign-in. An installation that nobody signs in to can set `ARMADA_ENROLLMENT_CODE` and
redeem it once for a personal token: `POST /api/v1/credentials/enroll`, or `armada token enroll --redeem`.

### Password Storage

Passwords are stored salted and stretched: PBKDF2-HMAC-SHA256 with a 16-byte random salt per user and 600,000
iterations, in the form `pbkdf2-sha256$<iterations>$<salt>$<hash>`. The value stretched is the hex SHA-256 of the
password, so the `PasswordSha256` field of `POST /api/v1/users` and `PUT /api/v1/users/{id}` keeps working unchanged (send either `Password`
or the hex SHA-256 as `PasswordSha256`); the server never stores or returns the unsalted value. Hashes written by
earlier releases (unsalted SHA-256) are upgraded when the Admiral starts and, failing that, on the user's next
successful login. An upgraded database cannot be used by an older Admiral for password login.

### Login Rate Limiting

Failed authentications are counted in memory (counters reset when the Admiral restarts) and locked out with
exponential backoff, configured by the `loginRateLimit` settings:

| Setting | Default | Meaning |
|---------|---------|---------|
| `loginRateLimit.enabled` | `true` | Turn rate limiting on or off |
| `loginRateLimit.maxFailuresPerAccount` | `10` | Failed password logins for one account (tenant and email) within the window before the account is locked |
| `loginRateLimit.maxFailuresPerAddress` | `50` | Failed password logins, one-time codes and bearer tokens from one client address within the window before the address is locked; also the budget of `POST /api/v1/tenants/lookup` and `POST /api/v1/onboarding` requests per address (counted separately) |
| `loginRateLimit.windowMinutes` | `15` | Window over which failures are counted |
| `loginRateLimit.lockoutMinutes` | `15` | First lockout; each further lockout of the same key doubles it |
| `loginRateLimit.maxLockoutMinutes` | `1440` | Cap on a doubled lockout |

While an account or address is locked, `POST /api/v1/authenticate` (even with the right password), requests that
present `Authorization` from the locked address (REST and MCP), and the lookup and onboarding routes
return `429` with a `Retry-After` header (seconds) and `{"Error": "SlowDown"}`. A successful password login clears the
account's counter. Session tokens (`X-Token`) are not guessable and keep working from a locked address. The client
address is the TCP peer address (`X-Forwarded-For` is not trusted): behind a reverse proxy every client shares the
proxy's address, so raise `maxFailuresPerAddress` there.

**Suspended accounts (2.0.0).** When the password is right but the user's tenant is `Suspended` or
`PendingDeletion`, `POST /api/v1/authenticate` returns `403` with no token and
`{ "Success": false, "AccountState": "Suspended", "StateReason": "...", "PortalUrl": "https://..." }` (`PortalUrl` is
the `portalUrl` setting, or null). A wrong password still returns `401` and says nothing about the account. Existing
sessions and bearer tokens of such a tenant return `401`.

### Authorization Tiers

All endpoints fall into one of four authorization levels:

| Level | Description |
|-------|-------------|
| `NoAuthRequired` | Health check, tenant lookup, onboarding, authenticate |
| `Authenticated` | Reads and enumeration within the caller's scope, self-service account and credential routes, and ownership-gated writes to some shared configuration (employees, pipelines, prompt templates, model endpoints) |
| `TenantAdmin` | Tenant administrator or global administrator: create, update, delete, and action routes on operational entities (fleets, vessels, captains, missions, voyages, dispatch, merge queue, check runs, deployments, playbooks, workflow profiles, and so on) |
| `AdminOnly` | Global administrator: tenant management, server control (stop, restart, rebuild), and settings |

Armada distinguishes three effective caller roles:

- `IsAdmin = true`: global system admin. Can access any tenant and any object in the system.
- `IsAdmin = false`, `IsTenantAdmin = true`: tenant-scoped admin. Can access and manage any object within the caller's tenant, including users and credentials in that tenant.
- `IsAdmin = false`, `IsTenantAdmin = false`: regular user. Can read tenant-scoped operational data within the caller's tenant, but self-service routes are limited to the caller's own user account and own credentials. Server-controlled fields and protected resources cannot be modified directly.

Operational entities persist both `TenantId` and `UserId`. Those ownership columns are indexed and enforced by foreign keys across SQLite and PostgreSQL.

### Data Scoping (who sees and edits what)

Beyond the coarse authorization tiers above, Armada applies per-user data scoping within a tenant.
Entities fall into two categories:

**Category A: owned operational entities** (fleets, vessels, voyages, captains, missions, docks,
events, merge queue entries, objectives/backlog):

- A regular user sees only rows they own (`UserId` matches the caller). Writes to these entities require a tenant
  admin (see the matrix below).
- A tenant admin sees and manages every row in their tenant.
- A global admin sees and manages every row in the system.
- Enumeration is scoped automatically from the caller's identity. Admins may **narrow** the view with
  the `userId` and `tenantId` query filters (see Entity-Specific Filters). For example, a tenant admin
  can pass `?userId=usr_...` to view a single user's records, or omit it to see the whole tenant.
  A regular user cannot widen their scope; these filters are ignored when they would exceed the
  caller's own ownership.

**Category B: shared configuration entities** (model endpoints, playbooks, skills, prompt templates,
employees, pipelines, workflow profiles, project profiles, runbooks):

- Each object carries an ownership scope: `TenantWide` or `UserSpecific`. (Workflow profiles and
  project profiles expose this as `ownershipScope` because their existing `scope` field already means
  application scope (Global/Fleet/Vessel); all other Category B entities use `scope`.)
- Enumeration and reads for a regular user return **all tenant-wide objects plus the caller's own
  user-specific objects**. Tenant/global admins see everything in their tenant/system.
- A regular user may create only `UserSpecific` objects (the requested scope is coerced); tenant and
  global admins may create either and default to `TenantWide`. Playbooks, runbooks, and workflow profiles are
  the exception: every write to them requires a tenant admin.
- Editing/deleting a `UserSpecific` object requires being its owner (or an admin). Editing/deleting a
  `TenantWide` object requires a tenant or global admin. A regular user attempting to modify a
  tenant-wide object receives `403`; an object they cannot even see reads as `404`.
- Only tenant/global admins may change an existing object's ownership scope on update.
- Built-in/seeded objects are `TenantWide`.

> MCP tools run as the MCP caller, check a declared permission level per tool, and apply the same scoping: every tool
> that takes an entity id resolves it in the caller's scope (global admin any tenant, tenant admin own tenant, regular
> user own entities) and answers a missing id and an out-of-scope id with the same not-found error. Every MCP call needs a
> token. Missions and conversation turns use a [run token](MCP_API.md#run-tokens). See [MCP_API.md](MCP_API.md) and
> [SECURITY_REVIEW.md](SECURITY_REVIEW.md).

### Authorization Matrix

Every route declares its requirement (resource type, operation, permission level) in
`Armada.Core/Authorization/RouteAuthorizationRegistry.cs`, checked centrally before the handler runs; a route
without a declaration requires a global admin. The complete per-route list is the REST table in
[SECURITY_REVIEW.md](SECURITY_REVIEW.md#rest-routes). Highlights:

| Endpoint | Method | Permission | Notes |
|----------|--------|------------|-------|
| `/api/v1/server/stop` | POST | AdminOnly | Always requires a global admin |
| `/api/v1/server/restart` | POST | AdminOnly | |
| `/api/v1/server/rebuild` | POST | AdminOnly | Rebuild the Admiral from source and cut over |
| `/api/v1/server/rebuild/status` | GET | AdminOnly | Latest rebuild status and build log |
| `/api/v1/server/rollback` | POST | AdminOnly | Roll back the last rebuild |
| `/api/v1/account/password` | PUT | Authenticated | Change the caller's password (current password required) and end their other sessions |
| `/api/v1/check-runs`, `/api/v1/check-runs/import`, `/api/v1/check-runs/sync/github-actions`, `/api/v1/check-runs/{id}/retry` | POST | TenantAdmin | Check runs execute shell commands (`DELETE /api/v1/check-runs/{id}` is also TenantAdmin) |
| `/api/v1/harbors/{id}/probe` | POST | TenantAdmin | Runs a listed version or status command on the Harbor host: only for the Harbor's owner or a server admin, signed in with an elevation (O-26) |
| `/api/v1/harbors/{id}/jobs/{jobId}/stop` | POST | TenantAdmin | Stops a job on the Harbor host |
| `/api/v1/workspace/vessels/{vesselId}/exec` | POST | TenantAdmin | A signed-in person with an elevation (O-26). Writes an `audit.command` event |
| `/api/v1/workspace/vessels/{vesselId}/open-terminal` | POST | Authenticated | Opens a terminal window: on a Harbor only for its owner or an admin of its tenant, on the Admiral's computer only for an admin calling from that computer |
| `/api/v1/*/enumerate` | POST | Authenticated | Scoped exactly like the matching `GET` list |
| `/api/v1/status/health` | GET | NoAuthRequired | |
| `/api/v1/authenticate` | POST | NoAuthRequired | |
| `/api/v1/tenants/lookup` | POST | NoAuthRequired | Input: email and paging, returns one page of matching tenants with totals |
| `/api/v1/onboarding` | POST | NoAuthRequired | Gated by `AllowSelfRegistration` setting (default `false`) |
| `/api/v1/whoami` | GET | Authenticated | |
| `/api/v1/status` | GET | Authenticated | Aggregate counts and recent events. A global admin sees every tenant, any other caller its own |
| `/api/v1/settings` | GET | AdminOnly | Server configuration and remote-control settings |
| `/api/v1/settings` | PUT | AdminOnly | Partial update of server configuration and remote-control settings |
| `/api/v1/fleets` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/vessels` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/vessels/import/browse` | GET | TenantAdmin | Lists directories on the Admiral host inside the allowed import roots |
| `/api/v1/vessels/import/discover` | POST | TenantAdmin | Scans the Admiral host filesystem for git repositories |
| `/api/v1/vessels/import` | POST | TenantAdmin | Creates vessels from a discovered batch |
| `/api/v1/vessels/import/batches/enumerate` | POST | Authenticated | Tenant-scoped import history |
| `/api/v1/vessels/import/batches/{id}` | GET | Authenticated | Tenant-scoped; another tenant's batch returns 404 |
| `/api/v1/vessels/import/categorization/default-prompt` | GET | TenantAdmin | Default fleet categorization instructions |
| `/api/v1/vessels/import/batches/{id}/categorize` | POST | TenantAdmin | Runs or retries captain fleet categorization for a batch |
| `/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` | POST | TenantAdmin | Creates or reuses fleets and assigns the batch's vessels |
| `/api/v1/vessel-health/enumerate` | POST | Authenticated | Tenant-scoped vessel health rows |
| `/api/v1/vessel-health/summary` | GET | Authenticated | Tenant-scoped KPI counts |
| `/api/v1/vessel-health/evaluate` | POST | TenantAdmin | Starts an evaluation job (409 when one is running) |
| `/api/v1/vessels/{id}/health` | GET | Authenticated | Tenant-scoped; 404 for another tenant's vessel |
| `/api/v1/vessels/{id}/health/dependencies` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped page of dependency rows; 404 for another tenant's vessel |
| `/api/v1/vessels/{id}/health/overrides/{criterion}` | PUT, DELETE | TenantAdmin | Manual overrides |
| `/api/v1/captains` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/runtime-logins` | GET, POST `.../enumerate`, GET `.../summary`, GET `/{id}`, `/{id}/usage`, `/{id}/captains` | Authenticated | Tenant-scoped reads (captain read permission). Create, update, delete, adopt, import, api-key, drain, verify, sign-in, open-terminal and discover are TenantAdmin (captain write permission); another tenant's login is 404 |
| `/api/v1/captain-selection/preview` | POST | Authenticated | Tenant and user come from the caller; a referenced captain, login or vessel outside the caller's scope is 404 |
| `/api/v1/captain-selection/employee-priorities/preview` | POST | Authenticated | Tenant and user come from the caller; only captains in the caller's scope are counted, and an employee or vessel outside it is 404 |
| `/api/v1/captains/{id}/cli-permission-policy` | PUT | TenantAdmin | Global admin, or a tenant admin of the captain's tenant |
| `/api/v1/cli-permissions/requests/enumerate` | POST | Authenticated | Global admins see all; tenant admins their tenant; other users requests from their own conversations and missions |
| `/api/v1/cli-permissions/requests/{id}/decide` | POST | Authenticated | Checked per request: global admin, tenant admin of the request's tenant, or the owner when `Permissions.AllowOwnerApproval` is true (`403` otherwise); `AllowAndRemember` needs an admin |
| `/api/v1/cli-permissions/rules/enumerate` | POST | Authenticated | Caller's tenant plus rules for every tenant. `POST /api/v1/cli-permissions/rules`, `PUT`, and `DELETE` (`.../rules/{id}`) are TenantAdmin (a tenant admin only within their tenant) |
| `/api/v1/stage-outcomes` | GET, POST `.../enumerate`; `GET .../{id}`, `PUT .../{id}/cause`, `POST .../{id}/rule` | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` for another tenant's outcome). Captain sessions get `403` |
| `/api/v1/stage-outcomes/reclassify` | POST | TenantAdmin | A tenant admin only within their tenant; global admins any tenant or every tenant |
| `/api/v1/handoff-artifacts/{id}`, `/api/v1/missions/{id}/handoff-artifacts` (also `POST .../enumerate`) | GET | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` otherwise). A mission (run token) sees its own voyage, or its own mission and the stage it depends on; conversation turns get `403` |
| `/api/v1/missions/{id}/submissions` | GET | Authenticated | Same scope as handoff artifacts; conversation turns get `403` |
| `/api/v1/failure-cause-rules` | GET, POST, POST `.../enumerate`; `GET`, `PUT`, `DELETE .../{id}` | Authenticated | The caller's tenant plus rules for every tenant. Anyone in the tenant may write the tenant's rules; rules for every tenant (`TenantId` null) and built-in rules need a global admin (`403`) |
| `/api/v1/captains/{id}/evaluate` | POST | TenantAdmin | Global admin, or a tenant admin of the captain's tenant (`404` for another tenant's captain). Captain sessions get `403` |
| `/api/v1/model-endpoints/{id}/evaluate` | POST | Authenticated | Quick: anyone who can read the endpoint (the `GET /api/v1/model-endpoints/{id}` rules); `404` otherwise. Full: a global admin or a tenant admin (`403` otherwise) |
| `/api/v1/model-probe-runs` | GET, POST `.../enumerate`; `GET .../{id}` | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` for another tenant's run). Captain sessions get `403` |
| `/api/v1/model-probe-runs/{id}/cancel` | POST | TenantAdmin | Global admin, or a tenant admin of the run's tenant (`404` for another tenant's run) |
| `/api/v1/model-profiles` | GET, POST `.../enumerate`; `GET .../{id}`, `GET .../{id}/scorecard` | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` for another tenant's profile) |
| `/api/v1/model-alerts` | GET, POST `.../enumerate`; `GET .../{id}`, `GET .../thresholds` | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` for another tenant's alert) |
| `/api/v1/model-alerts/evaluate`, `.../{id}/apply`, `.../{id}/ignore` | POST | Authenticated | Global admin, or a tenant admin of the alert's tenant (`403` otherwise, `404` for another tenant's alert, checked before the body). Captain sessions get `403` |
| `/api/v1/model-alerts/thresholds` | PUT | Authenticated | Global admins only (`403` otherwise): the thresholds are server settings |
| `/api/v1/model-profiles/{id}`, `.../revisions/{revisionId}/compatible-with` | PUT | TenantAdmin | Global admin, or a tenant admin of the profile's tenant (`404` for another tenant's profile). Captain sessions get `403` |
| `/api/v1/battery/packs` | GET, POST `.../enumerate` | Authenticated | Any signed-in person. Captain sessions get `403` |
| `/api/v1/battery/runs` | POST | TenantAdmin | Global admin, or a tenant admin of the captain's tenant (`404` for another tenant's captain). Captain sessions get `403` |
| `/api/v1/battery/reviewer-runs` | POST | TenantAdmin | Global admin or tenant admin, for the employees and captains of their own tenant. Captain sessions get `403` |
| `/api/v1/battery/runs/{id}`, `/api/v1/battery/runs/{id}/results`, POST `/api/v1/battery/runs/{id}/results/enumerate` | GET | Authenticated | Global admins see every tenant; everyone else their own tenant (`404` for another tenant's run). Captain sessions get `403` |
| `/api/v1/conversations/{id}` | PUT | Authenticated | Only the person who started it (`404` otherwise); `CliPermissionPolicy` `Bypass` requires a global or tenant admin (`403`) |
| `/api/v1/conversations/{id}/questions/{questionSetId}/answer`, `.../dismiss` | POST | Authenticated | A signed-in person who may write in the conversation (`404` otherwise). Every token gets `403` `PersonOnly` |
| `/api/v1/conversations/{id}/work/enumerate`, `.../work/{workId}/missions/enumerate`, `.../work/{workId}/targets/enumerate`, `.../proposals/enumerate`, `.../tool-calls/enumerate` | POST | Authenticated | Thread owner only (`404` otherwise) |
| `/api/v1/push/devices`, `/api/v1/push/devices/enumerate` | POST | Authenticated | Register for yourself (captain sessions get `403`); enumerate your own devices, or (`userId`) another user's as a tenant admin of their tenant or a global admin (`403` otherwise) |
| `/api/v1/push/devices/{id}` | PUT, DELETE | Authenticated | Owner, tenant admins of the device's tenant, global admins; `404` otherwise (also `POST .../test`) |
| `/api/v1/missions` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/voyages` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/docks` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/workspace/vessels/{vesselId}/...` | ALL | Authenticated | Vessel-scoped workspace browsing/editing rooted at the vessel's checkout (its working directory on the Admiral host, or a connected Harbor's checkout) |
| `/api/v1/objectives` | GET | Authenticated | List scoped objective/intake records |
| `/api/v1/objectives` | POST | TenantAdmin | Create one scoped objective/intake record |
| `/api/v1/objectives/enumerate` | POST | Authenticated | Body/query-driven objective enumeration |
| `/api/v1/objectives/reorder` | POST | TenantAdmin | Apply explicit ranked backlog updates |
| `/api/v1/objectives/import/github` | POST | TenantAdmin | Import or refresh one objective from GitHub issue or pull-request metadata |
| `/api/v1/objectives/{id}` | GET | Authenticated | Read one objective in scope |
| `/api/v1/objectives/{id}` | PUT/DELETE | TenantAdmin | Update or delete one objective in scope |
| `/api/v1/events` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/merge-queue` | GET, POST `.../enumerate` | Authenticated | Tenant-scoped reads. Every create, update, delete, and action route under the prefix is TenantAdmin |
| `/api/v1/fleet-actions/enumerate`, `/api/v1/fleet-action-runs/enumerate`, `/api/v1/fleet-action-runs/{id}/targets/enumerate` | POST | Authenticated | Tenant-scoped |
| `/api/v1/fleet-actions/{id}`, `/api/v1/fleet-action-runs/{id}`, `/api/v1/fleet-action-runs/{id}/targets/{targetId}` | GET | Authenticated | Tenant-scoped |
| `/api/v1/fleet-actions`, `/api/v1/fleet-actions/run`, `/api/v1/fleet-actions/{id}/run`, `/api/v1/fleet-action-runs/{id}/cancel` | POST | TenantAdmin | Tenant-scoped; Command-kind actions are also checked in the handler |
| `/api/v1/fleet-actions/{id}` | PUT/DELETE | TenantAdmin | Tenant-scoped |
| `/api/v1/harbors` (POST), `/api/v1/harbors/enumerate` (POST) | POST | Authenticated | Tenant-scoped. Register one Harbor, or read one page of Harbors (`EnumerationResult<Harbor>`) |
| `/api/v1/harbors/{id}/jobs`, `/api/v1/harbors/{id}/jobs/enumerate` | GET, POST | Authenticated | One page of one Harbor's jobs in scope |
| `/api/v1/harbors/{id}` | GET/PUT/DELETE | Authenticated | Read, update (`name`, `maxConcurrentJobs`, `enabled`), or delete one Harbor in scope |
| `/api/v1/harbors/{id}/enable` | POST | Authenticated | Enable one Harbor |
| `/api/v1/harbors/{id}/disable` | POST | Authenticated | Disable one Harbor; it keeps its docks but receives no new missions |
| `/api/v1/workflow-profiles`, `/api/v1/workflow-profiles/{id}` | GET | Authenticated | Category B (ownership scope via `ownershipScope`). Reads return tenant-wide + own. |
| `/api/v1/workflow-profiles` (POST), `/api/v1/workflow-profiles/{id}` (PUT/DELETE), `/api/v1/workflow-profiles/delete/multiple` (POST) | POST/PUT/DELETE | TenantAdmin | Writes require a tenant admin |
| `/api/v1/workflow-profiles/validate` | POST | TenantAdmin | Validate a workflow profile without saving it |
| `/api/v1/workflow-profiles/resolve/vessels/{vesselId}` | GET | Authenticated | Resolve the active workflow profile for one vessel |
| `/api/v1/workflow-profiles/preview/vessels/{vesselId}` | GET | Authenticated | Preview the resolved workflow commands for one vessel |
| `/api/v1/check-runs` | GET | Authenticated | List structured checks within caller scope |
| `/api/v1/check-runs` | POST | TenantAdmin | Execute a structured check |
| `/api/v1/check-runs/import` | POST | TenantAdmin | Import an externally executed/provider check into Armada history |
| `/api/v1/check-runs/sync/github-actions` | POST | TenantAdmin | Pull recent GitHub Actions workflow runs into Armada check history |
| `/api/v1/check-runs/{id}` | GET | Authenticated | Read one structured check run within scope |
| `/api/v1/check-runs/{id}` | DELETE | TenantAdmin | Delete one structured check run within scope |
| `/api/v1/check-runs/{id}/retry` | POST | TenantAdmin | Re-run a prior structured check |
| `/api/v1/environments` | GET | Authenticated | List deployment environments in caller scope |
| `/api/v1/environments` | POST | TenantAdmin | Create one deployment environment |
| `/api/v1/environments/enumerate` | POST | Authenticated | Body/query-driven environment enumeration |
| `/api/v1/environments/{id}` | GET | Authenticated | Read one environment in scope |
| `/api/v1/environments/{id}` | PUT/DELETE | TenantAdmin | Update or delete one environment |
| `/api/v1/deployments` | GET | Authenticated | List deployment records in caller scope |
| `/api/v1/deployments` | POST | TenantAdmin | Create a deployment record |
| `/api/v1/deployments/enumerate` | POST | Authenticated | Body/query-driven deployment enumeration |
| `/api/v1/deployments/{id}` | GET | Authenticated | Read one deployment in scope |
| `/api/v1/deployments/{id}` | PUT/DELETE | TenantAdmin | Update or delete one deployment |
| `/api/v1/deployments/{id}/approve` | POST | TenantAdmin | Approve a pending deployment |
| `/api/v1/deployments/{id}/deny` | POST | TenantAdmin | Deny a pending deployment |
| `/api/v1/deployments/{id}/verify` | POST | TenantAdmin | Re-run deployment verification |
| `/api/v1/deployments/{id}/rollback` | POST | TenantAdmin | Run the configured rollback flow |
| `/api/v1/releases` | GET | Authenticated | List release records in caller scope |
| `/api/v1/releases` | POST | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/releases/{id}` | GET | Authenticated | Read one release in scope |
| `/api/v1/releases/{id}/github/pull-requests/enumerate` | POST | Authenticated | One page of GitHub PR evidence derived from linked mission PR URLs |
| `/api/v1/releases/{id}` | PUT/DELETE | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/releases/{id}/refresh` | POST | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/incidents` | GET | Authenticated | List incident records in caller scope |
| `/api/v1/incidents` | POST | TenantAdmin | Create an incident record |
| `/api/v1/incidents/enumerate` | POST | Authenticated | Body/query-driven incident enumeration |
| `/api/v1/incidents/{id}` | GET | Authenticated | Read one incident in scope |
| `/api/v1/incidents/{id}` | PUT/DELETE | TenantAdmin | Update or delete one incident |
| `/api/v1/runbooks` | GET | Authenticated | List playbook-backed runbooks in caller scope |
| `/api/v1/runbooks` | POST | TenantAdmin | Create a playbook-backed runbook |
| `/api/v1/runbooks/enumerate` | POST | Authenticated | Body/query-driven runbook enumeration |
| `/api/v1/runbooks/{id}` | GET | Authenticated | Category B (`scope`, mirrored from the backing playbook). Reads return tenant-wide + own. |
| `/api/v1/runbooks/{id}` | PUT/DELETE | TenantAdmin | Update or delete one runbook |
| `/api/v1/runbook-executions` | GET | Authenticated | List runbook executions in caller scope |
| `/api/v1/runbook-executions/enumerate` | POST | Authenticated | Body/query-driven runbook-execution enumeration |
| `/api/v1/runbook-executions/{id}` | GET | Authenticated | Read one runbook execution in scope |
| `/api/v1/runbook-executions/{id}` | PUT/DELETE | TenantAdmin | Update or delete one runbook execution |
| `/api/v1/runbooks/{id}/executions` | POST | TenantAdmin | Start one runbook execution |
| `/api/v1/history` | GET | Authenticated | One page of the cross-entity timeline of current Armada lifecycle entities |
| `/api/v1/history/enumerate` | POST | Authenticated | Body/query-driven timeline enumeration (`HistoricalTimelineQuery`) |
| `/api/v1/request-history` | GET, POST `.../enumerate` | Authenticated | Regular user: own entries. Tenant admin: tenant entries. Global admin: all entries |
| `/api/v1/request-history/{id}` | GET | Authenticated | Read one captured request within scope |
| `/api/v1/request-history/{id}` | DELETE | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/request-history/delete/multiple` | POST | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/request-history/delete/by-filter` | POST | TenantAdmin | Tenant admin or global admin only |
| `/api/v1/request-history/summary` | GET | Authenticated | Summary cards/charts for visible request history |
| `/api/v1/token-usage/summary` | GET | Authenticated | Token usage aggregated into time buckets + per-model totals (dashboard charts) |
| `/api/v1/token-usage` | GET, POST `.../enumerate` | Authenticated | Paginated token-usage records within scope |
| `/api/v1/token-usage/delete/by-filter` | POST | Authenticated | Deletes matching records within the caller's scope |
| `/api/v1/missions/{id}/github/pull-request` | GET | Authenticated | Read GitHub PR review, comment, and required-check evidence for one mission |
| `/api/v1/missions/{id}/evaluate-autoland` | GET | Authenticated | Dry-run the vessel's auto-land predicate against the mission diff |
| `/api/v1/missions/{id}/blackbox`, `/api/v1/voyages/{id}/blackbox`, `/api/v1/blackbox/*` reads, enumerate, search, bundle, hotspots, fingerprints | GET/POST | Authenticated | Black box reads: global admin every tenant, tenant admin own tenant, regular user own entries; an invisible entry is `404` `BlackBoxNotFound` (see [Black Box](#black-box)) |
| `/api/v1/blackbox/{id}/notes`, `/api/v1/blackbox/{id}/resolve`, `/api/v1/blackbox/{id}/pin`, `/api/v1/blackbox/{id}/unpin` | POST | Authenticated | On entries the caller can see |
| `/api/v1/blackbox/{id}/recovery/{pathId}`, `/api/v1/blackbox/{id}/recommendations/{recommendationId}/apply` | POST | Authenticated | Each recorded step is authorized as its MCP tool (TenantAdmin for the supported tools) |
| `/api/v1/blackbox/retention`, `/api/v1/blackbox/{id}/reanalyze`, `/api/v1/blackbox/{id}` (DELETE), `/api/v1/blackbox/delete` | GET/POST/DELETE | TenantAdmin | Tenant admin or global admin |
| `/api/v1/blackbox/storage`, `/api/v1/blackbox/storage/migrate`, `/api/v1/blackbox/storage/migrations/{id}`, `/api/v1/blackbox/purge`, `/api/v1/blackbox/gc`, `/api/v1/blackbox/backfill`, `/api/v1/blackbox/{id}/export-fixture` | GET/POST | AdminOnly | Global admin only |
| `/api/v1/runtimes/installed` | GET | Authenticated | The runtimes installed on the Admiral host (`AdmiralRuntimeInventory`), in the Harbor capability shape |
| `/api/v1/runtimes/mux/endpoints`, `/api/v1/runtimes/mux/endpoints/enumerate` (POST) | GET/POST | Authenticated | One page of the saved Mux endpoints (`MuxEndpointPage`), optionally from `configDirectory` |
| `/api/v1/runtimes/mux/endpoints/{name}` | GET | Authenticated | Show one saved Mux endpoint |
| `/api/v1/playbooks`, `/api/v1/playbooks/{id}` | GET | Authenticated | Category B (`scope`). Reads return tenant-wide + own. |
| `/api/v1/playbooks` (POST), `/api/v1/playbooks/{id}` (PUT/DELETE) | POST/PUT/DELETE | TenantAdmin | Writes require a tenant admin |
| `/api/v1/prompt-templates` | ALL | Authenticated | Category B (`scope`). Reads return tenant-wide + own; edits/deletes/reset gated by ownership. Tenant-wide requires a tenant admin. |
| `/api/v1/guards` | ALL | Authenticated | Everyone in the tenant reads. A limit for the tenant takes a tenant admin, one for a team an approver of that executive, and both a signed-in person ([Guards](#guards)) |
| `/api/v1/freezes` | ALL | Authenticated | The service decides who may place and who may release one ([Freezes](#freezes)) |
| `/api/v1/budgets` | ALL | Authenticated | Setting and clearing take a signed-in person who may release a freeze of the scope ([Budgets](#budgets)) |
| `/api/v1/lineages` | ALL | Authenticated | A person sees the lineages that run for them, an admin those of the tenant |
| `/api/v1/employees` | ALL | Authenticated | Reads return tenant-wide employees and the caller's own. A caller who is no admin creates, changes and retires only its own user-specific employees (`403` on a tenant-wide one). An employee the caller may not see is `404` |
| `/api/v1/organization/tree`, `/api/v1/organization/tree/{id}` | GET | Authenticated | The employees the caller may see |
| `/api/v1/audit/agents` | POST `.../enumerate`, GET `.../export`, GET `.../{id}` | Authenticated | The calls of employees and peers. Tenant admin: the tenant. Other person: acts done for them. Employee: its own and those of its reports |
| `/api/v1/pipelines` | ALL | Authenticated | Category B (`scope`). Reads return tenant-wide + own; edits/deletes gated by ownership. Tenant-wide requires a tenant admin. |
| `/api/v1/model-endpoints` (POST), `/api/v1/model-endpoints/enumerate` (POST), `/api/v1/model-endpoints/{id}` (GET/PUT/DELETE) | GET/POST/PUT/DELETE | Authenticated | Category B (`scope`). Reads return tenant-wide + own; edits/deletes gated by ownership. Tenant-wide requires a tenant admin. The stored `ApiKey` is write-only and never returned on reads. |
| `/api/v1/model-endpoints/{id}/validate` | POST | Authenticated | Issue a real embedding or completion request against one endpoint and persist its health status |
| `/api/v1/model-endpoints/health-check` | POST | Authenticated | Probe all enabled endpoints, deduplicated by base URL |
| `/api/v1/tenants` | GET (one page), POST `.../enumerate` | AdminOnly | Global admin only |
| `/api/v1/tenants` | POST | AdminOnly | Global admin only |
| `/api/v1/tenants/{id}` | GET | Authenticated | Global admin: any; tenant admin or regular user: own tenant only |
| `/api/v1/tenants/{id}` | PUT/DELETE | AdminOnly | Global admin only |
| `/api/v1/users` | GET (one page), POST `.../enumerate` | Authenticated | Global admin: all users. Tenant admin: users in own tenant. Regular user: self only |
| `/api/v1/users` | POST | TenantAdmin | Global admin: any tenant. Tenant admin: own tenant only |
| `/api/v1/users/{id}` | GET | Authenticated | Global admin: any. Tenant admin: users in own tenant. Regular user: self only |
| `/api/v1/users/{id}` | PUT/DELETE | Authenticated | Global admin: any. Tenant admin: users in own tenant. Regular user: self-update only (delete returns 403) |
| `/api/v1/credentials` | GET (one page), POST `.../enumerate` | Authenticated | Global admin: all. Tenant admin: credentials in own tenant. Regular user: own only. Tokens masked |
| `/api/v1/credentials` | POST | Authenticated | Global admin: any tenant/user. Tenant admin: own tenant (not for a global admin). Regular user: self only. Token returned once |
| `/api/v1/credentials/{id}` | GET | Authenticated | Global admin: any. Tenant admin: own tenant. Regular user: own only |
| `/api/v1/credentials/{id}` | PUT | Authenticated | Global admin: any. Tenant admin: own tenant. Regular user: own only |
| `/api/v1/credentials/{id}` | DELETE | Authenticated | Global admin: any. Tenant admin: own tenant. Regular user: own only |
| `/api/v1/credentials/{id}/approvals` | GET | Authenticated | Global admin: any. Tenant admin: own tenant. Regular user: own only |
| `/api/v1/credentials/{id}/approvals` | PUT | Authenticated | The owner of the token, signed in |

**A person's acts (2.0.0).** Some acts need a signed-in person whatever the caller's role is. Send a session (`X-Token`). A
bearer credential gets `403 Forbidden` with `Data.Code` `PersonOnly`. The acts are:

- Approvals: approving a proposal, a deployment, a mission review or a command permission request, settling a propagation,
  turning on a standing approval, and letting commands run without asking.
- Versions: approving a release, declaring its push lost or withdrawing it, approving the version work of an objective, and
  changing the version of a release.
- Authority: granting authority, creating an executive or changing its office, changing the owner of an employee, locking a
  definition, restoring an employee, applying a manifest that grants authority, reverting one, adopting the company
  structure, writing or testing a trigger, and approving or deleting an evaluation set.
- Identity: creating or changing a user or a tenant, creating or replacing a credential, changing a sign-in setting,
  restoring a backup and resetting the server.
- Secrets: writing, sharing or deleting a secret, rotating the master key, revealing a token, and lending an approval or a
  reveal to a token.
- Guards: changing guard settings or a budget, and releasing the freeze of a guard.
- The outside: connecting and linking chat, registering or changing a peer, raising the exposure of an employee, and accepting a
  changed Agent Card.
- Hosts: running a chosen command on a host, and storing one that Armada runs later.

Two credentials reach a few of them. A harness token may answer the approval kinds that its owner
[lent it](#put-apiv1credentialsidapprovals). The provisioning credential of a hosted Admiral may create and change
users and tenants and create personal tokens. The whole table is `PersonOnlyActs` in `Armada.Core/Authorization`;
[AUTHORITY.md](AUTHORITY.md) explains it.

**Exempt routes** (no authentication required):
- `GET /api/v1/status/health`
- `POST /api/v1/authenticate`
- `POST /api/v1/tenants/lookup`
- `POST /api/v1/onboarding` (when `AllowSelfRegistration` is enabled)
- `POST /api/v1/credentials/enroll` (the enrollment code is the proof)
- `POST /api/v1/triggers/{id}/webhook` and `POST /api/v1/chat/connections/{id}/teams` (a signature is the proof)
- `POST /api/v1/remote-employees/announcements` (the peer's credential, `armada_peer_...`, is required)
- `GET /openapi.json` and `GET /swagger`
- `GET /dashboard` and all `/dashboard/*` paths
- `GET /` (redirects to `/dashboard`)

---

## Pagination

Entity list endpoints return paginated results wrapped in `EnumerationResult<T>`. There are two ways to query:

### GET with Query String Parameters

```
GET /api/v1/missions?maxResults=25&status=InProgress&order=CreatedAscending
```

Send the `ContinuationToken` of the reply back as `continuationToken`, with the same filter and order, to read the next
page, and stop when it is null.

### POST /enumerate with JSON Body

```
POST /api/v1/missions/enumerate
Content-Type: application/json

{
  "MaxResults": 25,
  "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
  "Status": "InProgress",
  "Order": "CreatedAscending"
}
```

Query string parameters **override** body values on POST enumerate endpoints, allowing defaults in the body with per-request overrides via URL.

### Pagination Parameters

| Parameter | Type | Default | Range | Description |
|---|---|---|---|---|
| `maxResults` | int | 10 | 1 - 1000 (clamped) | Most results in the page. A few routes have another default or a lower maximum and say so |
| `skip` | int | 0 | >= 0 | Records to pass over from the start of the list. Not with `continuationToken` |
| `continuationToken` | string | null | | `ContinuationToken` of the last reply. Opaque; never build one |
| `order` | string | `CreatedDescending` | `CreatedAscending`, `CreatedDescending` | Sort order by creation date |
| `createdAfter` | datetime | null | ISO 8601 | Filter: created after this timestamp |
| `createdBefore` | datetime | null | ISO 8601 | Filter: created before this timestamp |
| `search` | string | null | any text | Filter: text to find in every page, in either case; `%` and `_` are plain characters. Missions: title, branch, ID. Voyages: title, ID. Docks: branch, worktree path, ID. Merge queue: branch, target branch, ID. Events: message, event type, entity type, entity ID, ID. Memories: see [below](#memory-enumeration) |

A refused paging value is 400 with a code in `Data.Code`:

| Code | When |
|---|---|
| `PagingStyleMixed` | `skip` was sent together with `continuationToken`, which already says where the page starts |
| `Removed` | `pageNumber` or `pageSize` was sent, in the querystring or in the body. 2.0.0 removed page numbers: use `maxResults` with `skip` or `continuationToken`. The request does nothing else |
| `ContinuationTokenInvalid` | The token is damaged, changed or of another version |
| `ContinuationTokenMismatch` | The token is from another list, filter or order |
| `PagingValueInvalid` | A number in the querystring is not a whole number |

[ENUMERATION.md](ENUMERATION.md) has the whole contract, with the lists that stay exact while rows are added.

### Entity-Specific Filters

| Parameter | Applies To | Description |
|---|---|---|
| `userId` | Category A entities | Admin-only scope narrowing: view one user's owned records. Ignored for regular users. |
| `tenantId` | Category A entities | Global-admin scope narrowing: view one tenant's records. |
| `status` | missions, voyages, captains | Filter by status value |
| `fleetId` | vessels | Filter by fleet ID |
| `vesselId` | missions, docks, events | Filter by vessel ID |
| `captainId` | missions, docks, events | Filter by captain ID |
| `voyageId` | missions, events | Filter by voyage ID |
| `employee` | missions | Filter by the employee that does the work: an employee ID, or a name in any case. A name finds the missions that recorded it and those of the employee that has it now (2.0.0) |
| `missionId` | events | Filter by mission ID |
| `type` | events | Filter by event type (alias for `eventType`) |

### Paginated Response Shape

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
  "TotalRecords": 87,
  "Objects": [ ... ],
  "TotalMs": 3.14
}
```

No route returns a whole stored collection in one response. The whole-list routes were retired in 1.3.0 (see [Breaking changes: whole-list routes retired](#breaking-changes-whole-list-routes-retired)
and [DEPRECATION.md](../archive/DEPRECATION.md)). A few bounded routes are not paged and return a plain array or a
purpose-built wrapper. They are listed here so clients do not expect `EnumerationResult<T>`:

| Route | Shape |
|---|---|
| Bounded: `GET /api/v1/conversations/actions` (fixed catalog), `GET /api/v1/doctor` | JSON array |
| `POST /api/v1/conversations/{id}/messages/enumerate` | `ConversationMessagePage { Messages, HasMore, ContinuationToken }` (no `Skip`, no total) |
| `GET /api/v1/workspace/vessels/{id}/search`, `GET /api/v1/workspace/scratch/{id}/search` | `WorkspaceSearchResult { Query, TotalMatches, Truncated, Matches }` |
| `GET /api/v1/workspace/vessels/{id}/tree`, `GET /api/v1/workspace/scratch/{id}/tree`, `GET /api/v1/workspace/vessels/{id}/changes`, `GET /api/v1/vessels/import/browse` | One page plus `MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords` next to the directory or branch fields (`Entries` / `Changes` is the page) |
| `GET /api/v1/captains/{id}/log`, `GET /api/v1/missions/{id}/log` | `{ Log, Lines, TotalLines, ... }` (line offsets, not pages) |

### Removed routes

A route that 2.0.0 removed answers `410 Gone` with the `Error` code `Removed`. `Data` says what to call
instead:

```json
{
  "Error": "Removed",
  "StatusCode": 410,
  "Description": "The requested operation was removed.",
  "Message": "GET /api/v1/personas was removed in 2.0.0. Use POST /api/v1/employees/enumerate instead. See https://github.com/jchristn/Armada/blob/main/docs/UPGRADING.md. If an Armada app showed you this, update the app to 2.0.0.",
  "Data": {
    "Code": "Removed",
    "Kind": "Route",
    "Name": "GET /api/v1/personas",
    "Replacement": "POST /api/v1/employees/enumerate",
    "RemovedIn": "2.0.0",
    "Link": "https://github.com/jchristn/Armada/blob/main/docs/UPGRADING.md"
  }
}
```

### Breaking changes: whole-list routes retired

Every route that returned an entire stored collection in one response was removed in 1.3.0. Since 2.0.0 they answer `404` like any unknown
path; each replacement returns one page (`MaxResults` 1 to 1000, `Skip`, `ContinuationToken`,
`TotalRecords`). [DEPRECATION.md](../archive/DEPRECATION.md#removed) is the authoritative list (IDs D-001 to D-018).

| Removed | Replacement |
|---|---|
| `GET /api/v1/harbors` | `POST /api/v1/harbors/enumerate` |
| `GET /api/v1/model-endpoints` | `POST /api/v1/model-endpoints/enumerate` |
| `GET /api/v1/inbox` | `POST /api/v1/inbox/enumerate` |
| `GET /api/v1/cli-permissions/rules` | `POST /api/v1/cli-permissions/rules/enumerate` |
| `GET /api/v1/cli-permissions/requests` | `POST /api/v1/cli-permissions/requests/enumerate` |
| `GET /api/v1/push/devices` | `POST /api/v1/push/devices/enumerate` |
| `GET /api/v1/releases/{id}/github/pull-requests` | `POST /api/v1/releases/{id}/github/pull-requests/enumerate` |
| `GET /api/v1/vessels/{id}/branches` | `POST /api/v1/vessels/{id}/branches/enumerate` |
| `GET /api/v1/jobs` without parameters (returned every job) | Still served, but always one page (first page of 100 without parameters); `POST /api/v1/jobs/enumerate` |

Paged `POST .../enumerate` forms were also added beside existing paged `GET` lists: `/api/v1/tenants/enumerate`,
`/api/v1/users/enumerate`, `/api/v1/credentials/enumerate`, `/api/v1/jobs/enumerate`, `/api/v1/token-usage/enumerate`,
`/api/v1/request-history/enumerate`, `/api/v1/stage-outcomes/enumerate`, `/api/v1/failure-cause-rules/enumerate`,
`/api/v1/model-probe-runs/enumerate`, `/api/v1/battery/packs/enumerate`, `/api/v1/harbors/{id}/jobs/enumerate`,
`/api/v1/missions/{id}/handoff-artifacts/enumerate`, and `/api/v1/cli-permissions/requests/enumerate`. The History
routes (`GET /api/v1/history`, `POST /api/v1/history/enumerate`) now take the standard paging (1 to 1000, default 50)
and `Order`. The MCP and WebSocket counterparts are in [MCP_API.md](MCP_API.md#enumerate) and
[WEBSOCKET_API.md](WEBSOCKET_API.md#command-actions).

---

## Idempotency keys

Every `POST` route that creates something or starts work takes the header `Idempotency-Key` (2.0.0): 1 to 128 printable ASCII
characters that the caller chooses for one call, for example a new UUID. Send the same key when you send the same call again,
after a lost connection for instance. The routes that take it list the header in the [OpenAPI document](#openapi-discovery).
Sign-in, onboarding, restore, and the routes that only read or that stop or replace the Admiral do not take it and ignore it.

| What arrives | Answer |
|--------------|--------|
| A new key | The call runs |
| The same key and the same request | The first answer with its status, and the header `Idempotency-Replayed: true`. Nothing runs |
| The same key while the first call runs | Waits up to 10 seconds for it, then `409` with `Retry-After: 2` |
| The same key with another path, query or body | `409` with `Data.Code` `IdempotencyConflict`. The order and spacing of JSON do not matter |
| The same key after the Admiral stopped during the first call | `409`: it is not known whether that call took effect. Look for what it makes, then use a new key |
| A key that is empty, too long or not printable | `400` |

A key belongs to its caller: the same key of another person, agent or tenant is another key. It is kept for 24 hours. A call that
fails frees its key, so the corrected request may use it again.

An answer that carries a credential or a password is never stored. Its repeat answers `208` with
`{ "Id": "crd_...", "Message": "...", "ValueShownOnce": true }`: the call took effect once, and the value was shown only in the
first answer. An answer of more than 256 KB is not kept either, and answers `208` with `ValueShownOnce` `false`.

The .NET and TypeScript clients send a key with each such call and repeat it once when the connection is lost.

## Attention signals

Armada keeps one row for each act of a person that answers something or steps in (2.0.0): a decision on a proposal, a CLI
permission request, a review, a deployment or a model alert, a retry, a cancellation, an edit of open work, a rolled back
employee, and a message to a conversation whose work is open. A row holds the act, the item, how long the item waited, and the
client. These rows are never pruned. Agents and machines leave none.

A client may add these query parameters to such a call. All are optional, and a value that does not read is ignored.

| Parameter | Meaning |
|-----------|---------|
| `attentionClient` | `Dashboard`, `Mobile`, `Tui`, `VsCode`, `Cli`, `Harbor`, `Mcp` or `Api`. Left out, the `User-Agent` decides |
| `attentionOpenMs` | How long the item was open on the screen, in milliseconds |
| `attentionFollowedLink` | `true` when the person opened a link of the item before deciding |

## Contract version

A client may name the contract it was built for in the request header `X-Armada-Contract` (`major.minor`, for example `2.0`).
The Admiral reads it on every request, the WebSocket handshake included, before it looks at the route or the credential. A
request whose major differs from the Admiral's is refused with `422 Unprocessable Entity`:

```json
{
  "Error": "UnprocessableEntity",
  "StatusCode": 422,
  "Description": "The request was understood but the operation was rejected.",
  "Message": "This client speaks contract 1.8 and the Admiral speaks contract 2.0. Update the client to a release that speaks contract 2.0. See ...",
  "Data": {
    "Code": "ContractMismatch",
    "ClientContract": "1.8",
    "AdmiralContract": "2.0",
    "Update": "Client",
    "Link": "..."
  }
}
```

`Update` is `Client` or `Admiral`: the older side. A request without the header is served, and a different minor part is too.
Every reply carries the Admiral's own contract in the same header. `GET /api/v1/status/health` reports it as `ContractVersion`;
a client that must learn the version of an Admiral of any major asks there, without the header. `ArmadaClient`, `ArmadaSocket`,
the CLI and the TUI send the header and check the Admiral before their first request.

## Error Responses

Every REST error is an `ApiErrorResponse` with a stable `Error` code that matches the HTTP status code:

```json
{
  "Error": "NotFound",
  "StatusCode": 404,
  "Description": "The requested resource was not found.",
  "Message": "Mission not found: msn_abc123",
  "Data": null
}
```

| Field | Type | Description |
|---|---|---|
| `Error` | string | Stable error code (see table below). Clients may branch on it. |
| `StatusCode` | int | The HTTP status code of the error code (same as the response status for the codes below) |
| `Description` | string | Standard description of the error code |
| `Message` | string | Human-readable detail. Not stable: do not parse it. |
| `Data` | object \| null | Optional structured detail (for example `VesselImportErrorDetail { Code, Path }` on vessel import errors, or [DuplicateEntityErrorDetail](#duplicateentityerrordetail) on a duplicate) |

### Error Codes

[ERRORS.md](ERRORS.md) lists every `Data.Code` with its status and what to do about it.

| Error Code | HTTP Status | When Used |
|---|---|---|
| `BadRequest` | 400 | Invalid input, missing required fields, invalid state transition. A body that is not JSON has `Data.Code` `MalformedJson`, and a value of the wrong type `InvalidJsonValue` with its `Field` |
| `NotAuthorized` | 401 | Missing, invalid, or expired credentials |
| `Forbidden` | 403 | Authenticated, but the caller's role does not allow the operation on a resource it can see |
| `NotFound` | 404 | No such route or entity, or the entity belongs to another tenant (or, for user-scoped records, another user). The message names the id that was asked for, and reads the same in both cases |
| `Conflict` | 409 | The operation conflicts with the current state (deleting an active voyage, purging a non-terminal merge entry), or a value that must be unique (a name, email, or file name) is already taken (see [Duplicate entities](#duplicate-entities)) |
| `RequestTimeout` | 408 | The request timed out |
| `SlowDown` | 429 | Rate limited |
| `InternalError` | 500 | Unexpected server error |
| `UnprocessableEntity` | 422 | Vessel branch push or merge rejected |
| `NotImplemented` | 501 | Model context building unavailable on this server |
| `ServiceUnavailable` | 503 | Git service unavailable on this server |
| `GatewayTimeout` | 504 | Model context build timed out |

### Notes

- **Cross-tenant access is 404.** Reading, changing, or deleting an entity in another tenant returns `404 NotFound`,
  never `403`, so a caller cannot learn that the id exists. `403 Forbidden` means the caller can see the resource but
  its role cannot perform the operation (for example a non-admin deleting a tenant-wide employee).
- Work that a freeze or a guard holds back answers `409` with `Data.Code` `Frozen` or `GuardTripped` ([Freezes](#freezes)).
- A removed route answers `410` with the code `Removed` ([Removed routes](#removed-routes)).
- `422`, `501`, `503`, and `504` responses use the same body shape with the codes `UnprocessableEntity`,
  `NotImplemented`, `ServiceUnavailable`, and `GatewayTimeout` (and the matching `StatusCode`). Earlier builds sent these
  as `BadRequest` (or `NotFound` for `503`); treat an unrecognized `Error` by its HTTP status.
- Routes choose the status by the service exception's type, never by its message: a missing or invisible entity is
  `404 NotFound`, including an id referenced in a request body (for example `VesselId`, `EnvironmentId`, or
  `ObjectiveIds` when creating a deployment, release, or incident; a vessel or objective when creating a
  conversation), invalid input is `400 BadRequest`, a state that blocks the operation is
  `400 BadRequest` or `409 Conflict` as each route documents (delete routes use `409`), and a role that cannot
  perform the operation is `403 Forbidden`.
- Unhandled exceptions become `500 InternalError` with the exception message in `Message`. A database unique-constraint
  violation is never one of them: it is a `409 Conflict` duplicate (below) whose message is Armada's own, so database
  provider text (for example `SQLite Error 19: UNIQUE constraint failed`) never reaches a client.
- Exceptions to the shape, documented with their routes: `POST /api/v1/authenticate` returns
  `AuthenticateResult { Success: false, ... }` with 401 on bad credentials, `POST /api/v1/onboarding` returns
  `OnboardingResult { Success: false, ErrorMessage }` with 400/403/409, and the vessel git helpers
  (`GET /api/v1/vessels/{id}/git-status`, `POST /api/v1/vessels/{id}/branches/enumerate`, `GET /api/v1/vessels/{id}/history/activity`,
  `GET /api/v1/vessels/{id}/history/commits`) report a git failure in an `Error` field of a `200` result.
- The black box routes add `410` (an object whose bytes the store lost; `Error` `NotFound`) and put a black box code
  in `Data.Code` (`BlackBoxNotFound`, `BlackBoxDeleting`, `BlackBoxObjectCorrupt`, `BlackBoxConfirmationRequired`,
  `BlackBoxObjectMissing`, `BlackBoxStoreUnavailable`, `BlackBoxActionsUnavailable`, `InvalidArgument` with `Data.Field`); see
  [Black box errors](#black-box-errors).
- Clients should check the HTTP status code first, then read `Error`.

### Duplicate entities

A create or update that would store a value that must be unique and is already taken answers `409 Conflict` with a
[DuplicateEntityErrorDetail](#duplicateentityerrordetail) in `Data`:

```json
{
  "Error": "Conflict",
  "StatusCode": 409,
  "Description": "The request conflicts with the current state of the resource.",
  "Message": "A captain named 'claude-1' already exists.",
  "Data": { "Code": "DuplicateEntity", "EntityType": "Captain", "Field": "Name", "Value": "claude-1" }
}
```

Branch on `Data.Code` (`DuplicateEntity`) and `Data.Field`; show `Message` to people. The routes check these values
before writing:

| Entity | Field | Unique within | Routes |
|---|---|---|---|
| `Fleet` | `Name` | the tenant | `POST /api/v1/fleets`, `PUT /api/v1/fleets/{id}` |
| `Vessel` | `Name` | the tenant | `POST /api/v1/vessels`, `PUT /api/v1/vessels/{id}` |
| `Captain` | `Name` | the tenant | `POST /api/v1/captains`, `PUT /api/v1/captains/{id}` |
| `Employee` | `Name` | the tenant, retired employees included | `POST /api/v1/employees`, `PUT /api/v1/employees/{id}` |
| `Pipeline` | `Name` | the tenant | `POST /api/v1/pipelines` |
| `PromptTemplate` | `Name` | the server (built-in names included) | `POST /api/v1/prompt-templates` |
| `Playbook` | `FileName` | the tenant | `POST /api/v1/playbooks`, `PUT /api/v1/playbooks/{id}` |
| `User` | `Email` | the tenant | `POST /api/v1/users`, `PUT /api/v1/users/{id}` |

An update that keeps the entity's own value is not a duplicate. Any other unique-constraint violation the database
reports on any route (two concurrent creates of one name, a reused `Id`, a bearer or push token) is also a
`409 Conflict` with `Data.Code` `DuplicateEntity` and `EntityType`, but with `Field` and `Value` null and a generic
message such as `A captain with the same name or ID already exists.`. On SQLite, fleet, vessel, and captain
names are also unique across tenants by schema, so a name used in another tenant is refused with that generic
message. `POST /api/v1/onboarding` keeps its documented `OnboardingResult` shape (`409`, `Success: false`).

---

## Endpoints

### Authentication Endpoints

#### POST /api/v1/authenticate

Sign in, with an email and password or with a one-time sign-in code, and receive a session.

**Permission:** NoAuthRequired

**Request Body:** [AuthenticateRequest](#authenticaterequest)

```json
{
  "TenantId": "default",
  "Email": "admin@armada",
  "Password": "your-password",
  "Client": "Dashboard",
  "Locale": "de"
}
```

`Locale` is optional: the language the client shows. At a person's first sign-in it becomes their language
(`UserMaster.Locale`); the `Accept-Language` header is used when it is missing or not shipped. Later sign-ins do not
change it.

**Response:** `200 OK` - [AuthenticateResult](#authenticateresult)

```json
{
  "Success": true,
  "Token": "armada_session_...",
  "ExpiresUtc": "2026-03-16T12:00:00Z"
}
```

With a credential header and no body the answer says whether that credential works. It gives no new session: a token is
not a person.

**Errors:**
- `400 Bad Request` - `ElevationSecret` is shorter than 32 characters
- `401 Unauthorized` - Invalid credentials or code, or inactive tenant/user
- `429 Too Many Requests` - The account or client address is locked out after repeated failures; `Retry-After` gives the seconds to wait (see [Login Rate Limiting](#login-rate-limiting))

---

#### DELETE /api/v1/account/session

Sign out: ends the session that sends the request, and its elevation. **Permission:** Authenticated.

---

#### POST /api/v1/account/elevate

Prove that the person of the session is present. See [Elevation](#elevation).

**Permission:** Authenticated, with a session

**Request Body:** `Password`, or the `ElevationSecret` that the client gave when it signed in. A one-time code's session
of an account without a password needs `NewPassword` first (`PUT /api/v1/account/password`).

**Response:** `200 OK` with `Elevation` and `ExpiresUtc`, `Cache-Control: no-store`. `400` when nothing is given, `403` when
the proof is wrong or the caller has a token (`PersonOnly`), `429` while the account is locked.

---

#### GET /api/v1/whoami

Returns the authenticated user's tenant and user information.

**Permission:** Authenticated

**Request Headers:** `Authorization: Bearer <token>` or `X-Token: <session-token>`

**Response:** `200 OK` - [WhoAmIResult](#whoamiresult)

```json
{
  "Tenant": {
    "Id": "default",
    "Name": "Default Tenant",
    "Active": true,
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:00:00Z"
  },
  "User": {
    "Id": "default",
    "TenantId": "default",
    "Email": "admin@armada",
    "PasswordSha256": "********",
    "FirstName": null,
    "LastName": null,
    "IsAdmin": true,
    "Active": true,
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:00:00Z"
  }
}
```

**Errors:**
- `401 Unauthorized` - Not authenticated

---

#### PUT /api/v1/account/password

Change the authenticated user's password. After a sign-in with a one-time code the account may have no password yet:
`POST /api/v1/authenticate` and `GET /api/v1/whoami` then report `PasswordChangeRequired: true`.

**Permission:** Authenticated

**Request Body:** `PasswordChangeRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `CurrentPassword` | string | unless the account has none yet | The caller's current password |
| `NewPassword` | string | yes | At least 8 characters; not `password`; different from the current password |

**Response:** `200 OK` - [WhoAmIResult](#whoamiresult). `400` for a missing or weak new password, `403` when
`CurrentPassword` is wrong.

The change ends every other session of the user. The session that made it stays, and tokens keep working.

---

#### POST /api/v1/tenants/lookup

Look up which tenants a given email address belongs to. Used by the login flows (dashboard, mobile, TUI) to determine the tenant before authentication. Returns one page of the active tenants in which a user with the email exists, ordered by tenant name then id, paged and counted in the database. An email without an account is answered with the default tenant, so the answer does not tell whether the email exists. `MaxResults` (1 to 1000, default 10), `Skip` and `ContinuationToken` come from the body; querystring `maxResults`, `skip` and `continuationToken` override them. A login picker that needs every tenant follows `ContinuationToken` until it is null.

**Permission:** NoAuthRequired

**Request Body:** [TenantLookupRequest](#tenantlookuprequest)

```json
{
  "Email": "admin@armada",
  "MaxResults": 100
}
```

**Response:** `200 OK` - [TenantLookupResult](#tenantlookupresult)

```json
{
  "Tenants": [
    {
      "Id": "default",
      "Name": "Default Tenant"
    }
  ],
  "MaxResults": 100,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1
}
```

**Errors:**
- `400 Bad Request` - Missing email

---

#### POST /api/v1/onboarding

Self-register a new user within an existing tenant. Requires `AllowSelfRegistration` to be enabled in settings (default: `false`).

Creates a new user and an associated bearer token credential.

**Permission:** NoAuthRequired (gated by `AllowSelfRegistration` setting)

**Request Body:** [OnboardingRequest](#onboardingrequest)

```json
{
  "TenantId": "default",
  "Email": "newuser@example.com",
  "Password": "securepassword",
  "FirstName": "Jane",
  "LastName": "Doe"
}
```

**Response:** `200 OK` - [OnboardingResult](#onboardingresult)

```json
{
  "Success": true,
  "Tenant": {
    "Id": "default",
    "Name": "Default Tenant",
    "Active": true,
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:00:00Z"
  },
  "User": {
    "Id": "usr_abc123",
    "TenantId": "default",
    "Email": "newuser@example.com",
    "PasswordSha256": "********",
    "FirstName": "Jane",
    "LastName": "Doe",
    "IsAdmin": false,
    "Active": true,
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:00:00Z"
  },
  "Credential": {
    "Id": "crd_abc123",
    "TenantId": "default",
    "UserId": "usr_abc123",
    "Name": null,
    "BearerToken": "aBcDeFgH...",
    "Active": true,
    "CreatedUtc": "2026-03-07T12:00:00Z",
    "LastUpdateUtc": "2026-03-07T12:00:00Z"
  },
  "ErrorMessage": null
}
```

**Errors:**
- `400 Bad Request` - Missing required fields, email already exists in tenant
- `403 Forbidden` - Self-registration is disabled
- `404 Not Found` - Tenant not found

---

### Tenant Management

> **Permission:** Global admin for list, create, update, delete. Authenticated users can read their own tenant.

#### GET /api/v1/tenants

List all tenants (paginated). Global admin only.

**Permission:** AdminOnly

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[TenantMetadata](#tenantmetadata)\>


#### POST /api/v1/tenants/enumerate

One page of tenants (the system tenant excluded). Global admin only.

**Permission:** AdminOnly

**Request Body:** [EnumerationQuery](#enumerationquery) (optional): `MaxResults` (1 to 1000, default 10), `Skip`, `ContinuationToken`. Querystring `maxResults`, `skip` and `continuationToken` override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[TenantMetadata](#tenantmetadata)\>

---

#### POST /api/v1/tenants

Create a new tenant. Global admin only. The tenant's admin account `admin@armada` is seeded with `AdminPassword` when
supplied (at least 8 characters, not the default password; otherwise `400`), or with a random password that is returned
once in the response and never again.

**Permission:** AdminOnly

**Request Body:** [TenantMetadata](#tenantmetadata) plus optional `AdminPassword`

```json
{
  "Name": "Acme Corp",
  "AdminPassword": "a-strong-password"
}
```

**Response:** `201 Created` - `TenantCreateResult`: the [TenantMetadata](#tenantmetadata) fields plus `AdminEmail`
(`admin@armada`) and `AdminPassword` (the generated password; omitted when you supplied one). Both are omitted when
no tenant admin was seeded (an `admin@armada` user already exists in the tenant).

```json
{
  "Id": "ten_...",
  "Name": "Acme Corp",
  "Active": true,
  "AdminEmail": "admin@armada",
  "AdminPassword": "q3Zt...generated..."
}
```

**With an owner (2.0.0).** Set `Owner` to create the tenant's first user as its tenant admin instead of seeding
`admin@armada`, and `CreateCredential` to also create a bearer credential for that user. The tenant, owner and
credential are created together; if any step fails, none remain. With `UniqueEmailAcrossTenants` on, an owner email
already used in any tenant is `409`. `CreateCredential` needs an [elevated](#elevation) session or a provisioning
credential.

```json
{
  "Name": "Acme Corp",
  "Owner": { "Email": "ada@acme.example", "FirstName": "Ada", "LastName": "Lovelace", "Password": "a-strong-password" },
  "CreateCredential": true,
  "CredentialName": "onboarding"
}
```

The response adds `OwnerUserId`, `OwnerEmail` and `Credential` (`Id`, `Name`, `BearerToken`; the token is shown in
this response only).

**Idempotency-Key header.** Makes the call safe to retry; see [Idempotency keys](#idempotency-keys). With
`CreateCredential`, a repeat answers `208` with the tenant's `Id` and not the credential, which is never stored. A caller that
lost the first answer creates another credential with `POST /api/v1/credentials`. Without `CreateCredential`, a repeat returns
`201` with the whole first answer.

---

#### GET /api/v1/tenants/{id}

Get a tenant by ID. Non-admin users can only read their own tenant.

**Permission:** Authenticated

**Response:** `200 OK` - [TenantMetadata](#tenantmetadata)

---

#### PUT /api/v1/tenants/{id}

Update a tenant. Global admin only.

**Permission:** AdminOnly

`Id`, `CreatedUtc`, `LastUpdateUtc`, `IsProtected`, `State`, `StateReason`, `StateChangedUtc` and `DeletionScheduledUtc` are preserved
server-side. Change the state with `PUT /api/v1/tenants/{id}/state`.

**Request Body:** [TenantMetadata](#tenantmetadata)

**Response:** `200 OK` - [TenantMetadata](#tenantmetadata)

---

#### DELETE /api/v1/tenants/{id}

Delete a tenant. Global admin only.

**Permission:** AdminOnly

If the tenant is protected, the server returns `403 Forbidden`.

Deleting an unprotected tenant cascades through all tenant-scoped subordinate resources, including protected users and credentials seeded for that tenant.

The delete flow is ownership-aware: direct delete of a protected tenant, user, or credential returns `403`, but protected child auth records can still be removed as part of an allowed parent delete.

**Response:** `200 OK`

**`?purge=true` (2.0.0).** Also removes every row of every table with the tenant's `tenant_id`, the tenant's data
exports and its mission and captain log files, and returns a `TenantPurgeReceipt`:

```json
{ "TenantId": "ten_...", "PurgedUtc": "2026-12-15T10:00:00Z", "Tables": [ { "Table": "missions", "Rows": 40 } ], "FilesDeleted": 12 }
```

---

#### PUT /api/v1/tenants/{id}/state

Set a tenant's state (2.0.0). Global admin only. The protected default tenant cannot be changed (`403`).

**Request Body:** `{ "State": "Suspended", "Reason": "Payment failed", "DeletionScheduledUtc": null }`. `State` is
`Active`, `Suspended` or `PendingDeletion`; `PendingDeletion` needs a future `DeletionScheduledUtc` (`400` otherwise).
`Reason` is at most 1024 characters.

While a tenant is not `Active`, its users and credentials cannot authenticate (REST, MCP, WebSocket, Harbor links),
and its pending missions wait with the blocker reason `TenantSuspended`. The Admiral purges a `PendingDeletion` tenant
once `DeletionScheduledUtc` passes (checked every 5 minutes). Each change records a `tenant.state_changed` event.

**Response:** `200 OK` - [TenantMetadata](#tenantmetadata), now with `State`, `StateReason`, `StateChangedUtc` and
`DeletionScheduledUtc`.

---

#### GET /api/v1/tenants/{id}/entitlements

The tenant's plan limits (2.0.0). Global admins, or a tenant admin of the tenant.

**Response:** `200 OK` - `TenantEntitlements`: `TenantId`, `PlanName`, `MaxUsers`, `MaxCaptains`, `MaxHarbors`,
`MaxVessels`, `MaxEmployees`, `MaxExecutives`, `MaxShadowReplaysPerDay`, `FindingRetentionDays`, `MessageRetentionDays`,
`MaxPeers`, `MaxPeerTasksPerHour`, `MaxConcurrentMissions`, `MaxScratchStorageBytes`, `MaxArtifactStorageBytes`, `MaxToolServers`,
`MaxSecrets`, `MaxRegistries`, `MaxStandingOrders`, `MaxWakesPerDay`, `MaxTriggers`, `RetentionDays`, `LastUpdateUtc`. A null limit is unlimited; a tenant that was
never given entitlements returns all nulls.

#### PUT /api/v1/tenants/{id}/entitlements

Replace the tenant's limits (2.0.0). Global admin only. Limits are 0 to 1,000,000, `RetentionDays` 1 to 3650.
Lowering a limit below current use removes nothing; it only refuses new creations. Creating a user, captain, Harbor,
vessel, employee or executive past a limit is `409`:

```json
{ "Error": "Conflict", "Message": "...", "Data": { "Code": "TenantLimitExceeded", "Kind": "Captains", "Limit": 3 } }
```

`Kind` is `Users`, `Captains`, `Harbors`, `Vessels`, `Employees`, `Executives`, `ShadowReplays`, `Peers`, `ToolServers`, `Secrets`,
`Registries`, `Triggers`, `StandingOrders` or `WakesPerDay`. An executive counts as an employee too.
The employees that Armada creates for every tenant (`IsBuiltIn`) and retired ones count toward neither limit.

A mission past `MaxConcurrentMissions` waits with the blocker reason `TenantConcurrencyLimit`. Past
`MaxScratchStorageBytes` no new scratch workspace is made, and past `MaxArtifactStorageBytes` an upload is `409`
`StorageLimitExceeded`.

---

#### GET /api/v1/tenants/{id}/usage

Counts and token use (2.0.0). Global admins, or a tenant admin of the tenant. Query `fromUtc` and `toUtc`
(ISO 8601; default the last 30 days).

**Response:** `200 OK` - `TenantUsageSummary`: `TenantId`, `Users`, `Captains`, `Harbors`, `HarborsConnected`, `Vessels`,
`Fleets`, `Employees`, `Executives` (both without built-in and retired ones), `MissionsTotal`, `MissionsInRange`, `VoyagesTotal`, `VoyagesInRange`, `InputTokensInRange`,
`OutputTokensInRange`, `ArtifactStorageBytes`, `ScratchStorageBytes`, `ToolServers`, `Secrets`, `Registries`, `ReleasesInRange`, `WakesInRange`, `A2ATasksInRange` (tasks from peers and to remote agents), with `FromUtc` and `ToUtc`.

---

#### POST /api/v1/tenants/{id}/exports

Start a data export (2.0.0). Global admins, or a tenant admin of the tenant. Returns `202 Accepted` with a
`TenantExport` (`Id` with the `tex_` prefix, `Status` `Pending`). Poll `GET /api/v1/tenants/{id}/exports/{exportId}`
until `Status` is `Completed` or `Failed`. The zip holds one JSON file per entity type (users without password
hashes, credentials without tokens) and `manifest.json` with counts. A completed export expires after 7 days.

#### GET /api/v1/tenants/{id}/exports

One `EnumerationResult<TenantExport>` page, newest first.

#### GET /api/v1/tenants/{id}/exports/{exportId}

One `TenantExport`: `Id`, `TenantId`, `RequestedByUserId`, `Status` (`Pending`, `Running`, `Completed`, `Failed`,
`Expired`), `CreatedUtc`, `CompletedUtc`, `ExpiresUtc`, `SizeBytes`, `Error`.

#### GET /api/v1/tenants/{id}/exports/{exportId}/download

The zip (`application/zip`) while the export is `Completed`; `404` otherwise.

---

#### POST /api/v1/users/verify-password

Check a user's password without opening a session, whatever the tenant's state (2.0.0). Global admin only; rate
limited per client address like sign-in. The onboarding service uses it to sign in the owner of a suspended tenant.

**Request Body:** `{ "TenantId": "ten_...", "Email": "ada@acme.example", "Password": "..." }`

**Response:** `200 OK` - `{ "Valid": true, "UserId": "usr_...", "Email": "...", "FirstName": "...", "LastName":
"...", "IsTenantAdmin": true, "TenantState": "Suspended", "TenantActive": true }`. A wrong password or unknown user
returns `Valid: false` with the other fields empty.

---

### User Management

> **Permission:** Global admins can manage users across the system. Tenant admins can manage users within their own tenant. Regular users can read and update only their own user record.

#### GET /api/v1/users

List users (paginated). Global admins can list all users. Tenant admins can list users in their own tenant.

**Permission:** Authenticated

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[UserMaster](#usermaster)\>

Password fields are redacted in responses.


#### POST /api/v1/users/enumerate

One page of users, redacted, scoped like `GET /api/v1/users` (global admin: every tenant; tenant admin: own tenant; regular user: self).

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional): `MaxResults` (1 to 1000, default 10), `Skip`, `ContinuationToken`. Querystring `maxResults`, `skip` and `continuationToken` override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[UserMaster](#usermaster)\>

---

#### POST /api/v1/users

Create a new user. Global admins can create users in any tenant. Tenant admins can create users only in their own tenant and cannot grant global admin.

**Permission:** TenantAdmin

`IsProtected` is server-controlled and ignored if supplied by the client.
`Password` is plaintext in the request body and is hashed server-side before persistence. `PasswordSha256` is accepted only for backward compatibility.

**Request Body:** user upsert payload

```json
{
  "TenantId": "default",
  "Email": "newuser@example.com",
  "Password": "securepassword",
  "FirstName": "Jane",
  "LastName": "Doe",
  "IsAdmin": false,
  "IsTenantAdmin": false
}
```

**Response:** `201 Created` - [UserMaster](#usermaster) (password redacted)
**Error:** `409 Conflict` - A user with that email already exists in the tenant (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `User`, `Field` `Email`)

---

#### GET /api/v1/users/{id}

Get a user by ID. Global admins can read any user. Tenant admins can read users in their own tenant. Regular users can read only their own user record.

**Permission:** Authenticated

**Response:** `200 OK` - [UserMaster](#usermaster) (password redacted)

---

#### PUT /api/v1/users/{id}

Update a user. Global admins can update any user. Tenant admins can update users in their own tenant. Regular users can update only their own user record.

**Permission:** Authenticated

`Id`, `TenantId`, `CreatedUtc`, `LastUpdateUtc`, and `IsProtected` are server-controlled and cannot be modified by API clients.
If `Password` is supplied, the server hashes and stores the new password. If `Password` is omitted or empty, the current password is preserved.
When the caller changes **their own** password this way, `CurrentPassword` is required and verified: `400 Bad Request` when it is missing, `403 Forbidden` when it is wrong (as for `PUT /api/v1/account/password`). An administrator setting another user's password does not send it. A new password ends the user's other sessions.

`Locale` is the person's language, which employees write to them in: `en`, `es`, `zh-Hans`, `zh-Hant`, `yue-Hant`, `ja`,
`de`, `fr` or `it`, or a regional form such as `de-AT`. Omitted keeps the stored one, an empty string clears it, and an
unknown one is refused with `400`.

**Request Body:** user upsert payload

```json
{
  "Email": "updated@example.com",
  "Password": "newpassword",
  "CurrentPassword": "oldpassword",
  "FirstName": "Jane",
  "LastName": "Smith",
  "IsAdmin": false,
  "IsTenantAdmin": false,
  "Active": true
}
```

**Response:** `200 OK` - [UserMaster](#usermaster) (password redacted)
**Error:** `409 Conflict` - Another user in the tenant already has that email (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `User`, `Field` `Email`)

---

#### GET /api/v1/account-notices

Changes that somebody outside a tenant made to the account of one of its administrators (2.0.0), newest first. The operator
of a hosted Admiral, the sign-up service, and an account that is itself waiting count as outside. In hosted mode, or
where `access.outsideChangeHoldHours` is above 0, each of these adds a notice:

| `Change` | What was done | The account waits |
|---|---|---|
| `Created` | An administrator was added | Yes |
| `Promoted` | An account was made an administrator | Yes |
| `PasswordReset` | An administrator got a new password | Yes |
| `Reactivated` | An administrator's account was turned on again | Yes |
| `EmailChanged` | An administrator got another address | No |

Until `HeldUntilUtc` the account gets `403` `AccountHeld` when it reveals a token or lends an approval. Everything else
works. `access.outsideChangeHoldHours` is 0 to 168 hours, 24 by default in hosted mode and 0 otherwise. Changing the
setting does not change a wait that has begun. Creating a tenant with its first administrator adds no notice.

**Permission:** Authenticated. A global admin sees every tenant's, a tenant admin the tenant's, other users those of their
own account.

**Query:** `unsent=true` for those whose emails were not sent yet, and the paging parameters.
`POST /api/v1/account-notices/enumerate` takes the paging in its body.

**Response:** `200 OK` - one page of `AccountNotice`: `Id` (`acn_`), `TenantId`, `UserId`, `Email` (before the change),
`Change`, `ChangedByUserId`, `BySignUpService`, `Recipients`, `HeldUntilUtc`, `SentUtc`, `CreatedUtc`

#### POST /api/v1/account-notices/{id}/sent

Record that everybody in `Recipients` was sent the email. The account portal calls it; the Admiral sends no email itself.
A repeat keeps the first time. **Permission:** AdminOnly. **Response:** `200 OK` - the `AccountNotice`, or `404`.

---

#### DELETE /api/v1/users/{id}

Delete a user. Global admins can delete any unprotected user. Tenant admins can delete unprotected users in their own tenant. Regular users cannot delete users directly.

**Permission:** Authenticated

If the user is protected, the server returns `403 Forbidden`.

Deleting an unprotected user cascades through that user's subordinate resources inside the tenant.

**Response:** `200 OK`

---

### Credential Management

> **Permission:** Authenticated. Global admins can manage all credentials. Tenant admins can manage credentials in their own tenant. Regular users can list, read, create, update, and delete only their own credentials.

#### GET /api/v1/credentials

List credentials (paginated). Global admin: all credentials. Tenant admin: credentials in own tenant. Regular user: own credentials only.

**Permission:** Authenticated

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Credential](#credential)\>


#### POST /api/v1/credentials/enumerate

One page of credentials with bearer tokens masked, scoped like `GET /api/v1/credentials`.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional): `MaxResults` (1 to 1000, default 10), `Skip`, `ContinuationToken`. Querystring `maxResults`, `skip` and `continuationToken` override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Credential](#credential)\>

---

#### POST /api/v1/credentials

Create a personal token. Global admin: for any user. Tenant admin: users in their own tenant (`400` when the user is not
in the tenant; `403` for a global admin account other than their own). Regular user: for themselves only.

**Permission:** Authenticated, with an [elevated](#elevation) session from every client. A token gets `403` `PersonOnly`.

**Request Body:** `Name`, `ExpiresUtc`, and for administrators `TenantId` and `UserId`. Everything else is ignored; the
route decides the kind.

```json
{
  "Name": "My API Token",
  "ExpiresUtc": "2027-01-01T00:00:00Z"
}
```

**Response:** `201 Created` - [Credential](#credential), with `BearerToken` (returned only this once), `Cache-Control: no-store`

These create the other kinds in the same way:

| Route | Creates |
|---|---|
| `POST /api/v1/credentials/harness` | A harness token, for MCP only |
| `POST /api/v1/credentials/harbor` | The Harbor token of the Harbor named by `HarborId` (required) |
| `POST /api/v1/credentials/provisioning` | Hosted mode, global admins: a credential for the account portal, which makes [the portal's calls](HOSTED_PLATFORM_CONTRACT.md#the-provisioning-credential) and nothing else |
| `POST /api/v1/credentials/enrollment-codes` | A code that yields one personal token or Harbor token, once. 24 hours unless `ExpiresUtc` says otherwise |

---

#### POST /api/v1/credentials/enroll

Trade an enrollment code for its credential. **Permission:** NoAuthRequired. **Request Body:** `Code`, `Name`.
**Response:** `201 Created`, or `401` for a code that is wrong, used or expired. Wrong codes lock the address like wrong
sign-ins.

---

#### POST /api/v1/credentials/{id}/rotate

Give a credential a new value. The old one stops working at once. Needs an elevated session.
**Response:** `201 Created` with the new `BearerToken`. `POST /api/v1/credentials/rotate-issued-before-upgrade` does it for
up to 1,000 tokens that came from a 1.x database, and lists them without values: show each with a reveal. Call again
while `Remaining` is not 0.

---

#### POST /api/v1/credentials/{id}/reveal

Show the value of a personal, harness or Harbor credential again. **Permission:** TenantAdmin, with an elevated session.

**Request Body:** `{ "Reason": "Set up the new build agent" }`, 1 to 1,000 characters.

**Response:** `200 OK` with `BearerToken` and `RevealId`, `Cache-Control: no-store`

- A tenant admin reveals the tokens of the tenant, but not those of a global admin. A global admin reveals another
  tenant's only where the Admiral is not hosted.
- `409` `NotRevealable` for a credential without a copy: sessions, run tokens (`rtk_` ids), and tokens whose key was lost.
- `403` `AccountHeld` while the caller's account waits because somebody outside the tenant changed it. See
  [Account notices](#get-apiv1account-notices).
- Every reveal adds a record (`POST /api/v1/reveals/enumerate`, `GET /api/v1/reveals`) with who, when, from where and why,
  and sends `credential.revealed` to the tenant's administrators and the token's owner.
- The value is kept out of the request history, events, logs and the black box. No MCP tool reveals, and neither the
  proxy relay nor a socket that came through it does.

---

#### Artifacts (2.0.0)

Files that are not commits: see [ARTIFACTS.md](ARTIFACTS.md) for the rules.

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/artifacts`, `POST /api/v1/artifacts/enumerate` | Authenticated | One page without the bytes: `Id` (`atf_`), `Name`, `MediaType`, `SizeBytes`, `Sha256`, `Origin`, `MissionId`, `EmployeeId`, `LineageId`, `WrittenByAgent`, `ExpiresUtc`. Filters `missionId`, `employee`, `lineageId`, `conversationId` (stored by one of its turns or attached to one), `createdAfter`, `createdBefore` |
| `POST /api/v1/artifacts` | Authenticated, or a run token | `multipart/form-data` with the part `file` and optional `Name`, `MediaType`, `MissionId`, `AttachTo`, `AttachToId`, `RetentionDays`; or the same fields as JSON with `Text` or `ContentBase64`. `201`; `400` `SecretInContent` with `Data.Rule`; `409` `StorageLimitExceeded` with `Data.Limit`, `LimitBytes`, `UsedBytes`, `RequestedBytes` |
| `GET /api/v1/artifacts/{id}` | Authenticated, or a run token | The record with its `Attachments` |
| `GET /api/v1/artifacts/{id}/content` | Authenticated, or a run token | The bytes, as an attachment with the artifact's media type |
| `POST /api/v1/artifacts/{id}/attachments` | Authenticated, or a run token | `{ "Kind": "Mission", "TargetId": "msn_..." }`; `Kind` is `Mission`, `Turn`, `Report`, `Finding` or `A2AFilePart`. Attaching again changes nothing |
| `DELETE /api/v1/artifacts/{id}` | Who stored it, or an admin | `204` |

---

#### Scratch workspaces (2.0.0)

The directories of missions whose `WorkspaceKind` is `Scratch` or `None`: see [WORKSPACES.md](WORKSPACES.md).

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/scratch-workspaces`, `POST /api/v1/scratch-workspaces/enumerate` | Authenticated | One page: `Id` (`swk_`), `Kind`, `Status`, `MissionId`, `EmployeeId`, `HarborId`, `Path`, `BytesUsed`, `MaxBytes`, `ExpiresUtc`. Filters `status`, `missionId`, `voyageId`, `employee`, `createdAfter`, `createdBefore` |
| `GET /api/v1/scratch-workspaces/{id}` | Authenticated | One workspace |
| `POST /api/v1/scratch-workspaces/{id}/clean` | Its owner, or an admin | Deletes the directory now; `409` while its mission runs |
| `GET /api/v1/workspace/scratch/{id}/tree` | Authenticated | One page of a directory (`path`), a `WorkspaceTreeResult` |
| `GET /api/v1/workspace/scratch/{id}/file` | Authenticated | One file (`path`), a `WorkspaceFileResponse` |
| `PUT /api/v1/workspace/scratch/{id}/file` | Its owner, or an admin | Save a text file, a `WorkspaceSaveRequest` |
| `GET /api/v1/workspace/scratch/{id}/search` | Authenticated | Matches in its text files (`q`, `maxResults`) |

---

#### Secrets and outbound addresses (2.0.0)

The vault: see [VAULT.md](VAULT.md) for the rules. No route returns a value except the reveal.

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/secrets`, `POST /api/v1/secrets/enumerate` | Authenticated | The tenant's secrets: `Id` (`sec_`), `Name`, `Kind`, `Description`, `HasValue`, `ValuePreview`, `Location` (`Admiral`, `Harbor`, `Host`, `Provider`, `Lease`), `Provider`, `HarborId`, `ReferenceKey`, `ReferenceField`, `Lease`, `ExpiresUtc`, `ExpiryStage`, `LastRevealedUtc` |
| `GET /api/v1/secrets/{id}` | Authenticated | By id or name, with `ValueChanges`: who wrote the value and when, newest first, at most 100 |
| `POST /api/v1/secrets` | TenantAdmin, elevated session | `{ "Name", "Kind", "Description", "Value", "ExpiresUtc" }` for one the Admiral stores (8 to 65,536 characters); `"HarborId"` without a value for one that lives on a Harbor; `"Provider"`, `"ReferenceKey"`, `"ReferenceField"`, `"Lease"` for a reference. `201`, `409` for a name in use, `403` where the value may not live there or `MaxSecrets` is reached. The program of a `LeaseCommand` secret and a lease's `RevokeCommand` are [stored commands](AUTHORITY.md#stored-commands) (`403` `AccountHeld`, or `AdmiralHostAdminOnly` for one the Admiral host runs while it holds more than one tenant) |
| `PUT /api/v1/secrets/{id}` | TenantAdmin, elevated session | Rename, describe, change the reference or expiry (`RemoveExpiry`), or replace the value; a field left out is kept. `Kind`, `Provider` and `HarborId` do not change. A new lease program or revoke command is a [stored command](AUTHORITY.md#stored-commands). `409` for renaming the key of an endpoint or vessel |
| `DELETE /api/v1/secrets/{id}` | TenantAdmin, elevated session | Also deletes the reveal scopes that name it. `409` for the key of an endpoint or vessel |
| `POST /api/v1/vault/rotate-key` | AdminOnly, elevated session | Changes the master key and encrypts every stored secret and token again. Answers `Secrets`, `Tokens`, `Unreadable` and `Location`; `409` for a key mounted read-only. See [VAULT.md](VAULT.md#changing-the-master-key) |
| `POST /api/v1/secrets/{id}/reveal` | Elevated tenant admin session with `Reason`, or a personal token whose scope names it | `200` with `Value` and `RevealId`, `Cache-Control: no-store`; `403` `PersonOnly`, `OutsideRevealScope`, `RevealScopeSuspended`; `409` `NotRevealable` |
| `GET /api/v1/secret-grants`, `POST /api/v1/secret-grants/enumerate` | Authenticated | Who may use which secret, where and how ([VAULT.md](VAULT.md#giving-a-secret-to-an-employee)), with `State` and `Containment`. The body may name `SecretId`, `EmployeeId`, `WorkflowProfileId`, `GrantedByEmployeeId` and `IncludeRevoked` |
| `GET /api/v1/secret-grants/{id}` | Authenticated | One grant |
| `POST /api/v1/secret-grants` | TenantAdmin, elevated session | `{ "Secret", "Employee" or "ToolServer" or "WorkflowProfileId", "Scopes": [{ "Kind": "Vessel", "Value": "vsl_..." }], "DeliveryMode", "VariableName", "FileName", "HarborId", "KeyReach", "ExpiresUtc", "Delegable" }`. `403` `PersonOnly` for a token |
| `POST /api/v1/secret-grants/preview` | TenantAdmin | The same body. Answers the runs that would receive the value, why the others would not, warnings, and `Refusal` when the grant would be refused. Stores nothing |
| `DELETE /api/v1/secret-grants/{id}` | TenantAdmin | Takes it back, with the grants passed down from it |
| `GET /api/v1/secret-uses`, `POST /api/v1/secret-uses/enumerate` | Authenticated | Which run received which secret, when, and when the run ended. The body may name `SecretId`, `GrantId`, `EmployeeId` and `RunId` |
| `GET /api/v1/credentials/{id}/reveal-scope` | The token's owner or an admin | The secrets a personal token may reveal, `Suspended` per row |
| `PUT /api/v1/credentials/{id}/reveal-scope` | TenantAdmin, elevated session | `{ "Secrets": ["name-or-id"] }`, at most 100; an empty list takes the right away |
| `GET /api/v1/outbound/allowed-networks` | TenantAdmin | The private addresses and CIDR ranges the tenant's outbound requests may reach |
| `PUT /api/v1/outbound/allowed-networks` | TenantAdmin | `{ "Networks": [{ "Network": "10.20.0.0/16", "Reason": "..." }] }`, at most 100; host names are refused; ignored in hosted mode |

#### Triggers (2.0.0)

What starts work on a signed webhook, an Armada event or a GitHub delivery: see [TRIGGERS.md](TRIGGERS.md) for the rules
and how a sender signs. A write is a person's act (`403 PersonOnly` for a token or a run).

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/triggers`, `POST /api/v1/triggers/enumerate` | Authenticated | The tenant's triggers (`trg_`); filters `kind`, `employeeId`, `enabled` |
| `GET /api/v1/triggers/{id}` | Authenticated | By id or name. Never the secret: `HasSigningSecret` and `WebhookPath` |
| `POST /api/v1/triggers` | TenantAdmin, signed-in session | `{ "Name", "Kind", "TargetKind", "Employee", "AuthorityKinds", ... }`, for `Kind` `Chat` also `ChatLinkId` and `ChatSender` ([TRIGGERS.md](TRIGGERS.md#chat-triggers)); `201` with `{ "Trigger", "SigningSecret" }`, the secret shown this once; `400 AuthorityNotHeld`; `409` for a name in use, or `409 TenantLimitExceeded` over `MaxTriggers` |
| `PUT /api/v1/triggers/{id}` | TenantAdmin, signed-in session | A field left out is kept; `Kind` does not change; `RotateSecret: true` answers the new secret once |
| `DELETE /api/v1/triggers/{id}` | TenantAdmin, signed-in session | Deletes its signing secret; its fires stay |
| `POST /api/v1/triggers/{id}/test` | TenantAdmin, signed-in session | `{ "Payload", "EventName", "Fire" }`: what it would start, for whom and with which authority; `Fire: true` fires a test fire at once |
| `POST /api/v1/triggers/{id}/fires/enumerate` | Authenticated | Its deliveries (`tfr_`), newest first, without payloads; filter `status` (an outcome) |
| `GET /api/v1/triggers/{id}/fires/{fireId}` | Authenticated | One fire with its payload, wrapped as outside text |
| `POST /api/v1/triggers/{id}/webhook` | None: the signature is the proof | `202` accepted, `200` `Replayed` or ignored, `401 BadSignature`, `403 TriggerDisabled`, `404`, `413 PayloadTooLarge`, `429 SlowDown` |

A trigger with the target `Pipeline` takes `Pipeline`, or `WorkEmployee` (name or id), `WorkDuty` or both, to say who does the work. Both
kinds in one request answer `400`. The answer has them in `WorkEmployeeId` and `WorkDuty`, and a test names the employee in
`WorkEmployeeName`. See [TRIGGERS.md](TRIGGERS.md#who-does-the-work).

---

#### Chat: Slack and Microsoft Teams (2.0.0)

What connects Armada to a workspace and ties its channels to executives and teams: see [CHAT.md](CHAT.md). Connecting and
linking are a person's acts (`403 PersonOnly` for a token or a run). No answer holds a credential.

| Route | Permission | Notes |
|---|---|---|
| `POST /api/v1/chat/connections/enumerate` | Authenticated | The tenant's connections (`chc_`); filter `provider` |
| `GET /api/v1/chat/connections/{id}` | Authenticated | By id or name, with `State` (`Off`, `Connecting`, `Connected`, `Failed`), `LastError`, `SecretExpiresUtc` (Teams) and `MissingPermissions` with the effect of each (Slack) |
| `POST /api/v1/chat/connections` | TenantAdmin, signed-in session | Slack: `{ "Name", "Provider": "Slack", "BotToken", "AppToken" }`. Teams: `{ "Name", "Provider": "Teams", "WorkspaceId", "AppId", "ClientSecret", "SecretExpiresUtc", "Delivery" }`. `201`; `409` for a name in use |
| `PUT /api/v1/chat/connections/{id}` | TenantAdmin, signed-in session | A field left out is kept; a credential replaces the stored one; `Enabled: false` closes the connection |
| `DELETE /api/v1/chat/connections/{id}` | TenantAdmin, signed-in session | With its credentials, links, linked accounts, events and posts |
| `POST /api/v1/chat/connections/{id}/check-channel` | TenantAdmin | `{ "ChannelId" }`, an id or the link to the channel. Asks the service and stores nothing: `Ready`, `Exists`, `AppIsIn`, `Name`, `HasOutsidePeople`, `LinkId`, `Code` (`linked`, `not_found`, `not_in_channel`, `archived`, `off` or the service's own) and `Message` |
| `GET /api/v1/chat/manifests/{provider}` | Authenticated | What creates the app at `Slack` or `Teams`: `Content`, `CreateUrl`, and for Teams `Package` (a zip in base64) and `MessagingEndpoint`. Query `name`, `connectionId`, `appId`, `address` (default `a2a.publicBaseUrl`) |
| `POST /api/v1/chat/connections/{id}/link-code` | A signed-in person | `{ "Code", "ExpiresUtc", "Instruction" }`: links the caller's chat account once, within ten minutes |
| `POST /api/v1/chat/connections/{id}/teams` | None: Microsoft's signed token is the proof | `200` taken, `401`, `403` another tenant or bot, `404`, `413`, `501` for an invoke such as `Action.Execute` (a card's `Action.Submit` button arrives as a message and is taken), `503` when Microsoft's keys cannot be read |
| `POST /api/v1/chat/links/enumerate` | Authenticated | The tenant's linked channels (`chl_`); filters `connectionId`, `employeeId` |
| `GET /api/v1/chat/links/{id}` | Authenticated | One link |
| `POST /api/v1/chat/links` | TenantAdmin, signed-in session | `{ "ConnectionId", "ChannelId", "Kind", "Employee", "LineageId", "Posters", "UserIds", "Listen", "Show", "HasOutsidePeople", "OutsidersMayWake", "AnswerKinds" }`. `201`. `AnswerKinds` is for `NeedsYou` and empty at first ([CHAT.md](CHAT.md#deciding-in-chat)). `Listen` `Everything` on an `Office` wakes its executive for the other messages too, and `OutsidersMayWake` lets people who have not linked an account wake it ([CHAT.md](CHAT.md#listening-to-a-channel)) |
| `PUT /api/v1/chat/links/{id}` | TenantAdmin, signed-in session | A field left out is kept; connection, channel and `Kind` do not change |
| `DELETE /api/v1/chat/links/{id}` | TenantAdmin, signed-in session | Conversations in Armada stay |
| `POST /api/v1/chat/links/{id}/test` | TenantAdmin, signed-in session | `202` with the post, which waits to be sent |
| `POST /api/v1/chat/people/enumerate` | Authenticated | Linked accounts (`chp_`): the caller's own, or the tenant's for an admin; filters `connectionId`, `userId` |
| `DELETE /api/v1/chat/people/{id}` | Authenticated | Unlinks the caller's own account, or any of the tenant for an admin |
| `POST /api/v1/chat/posts/enumerate` | TenantAdmin | What was posted (`cho_`), and why a post waits or is `Undelivered`; filters `connectionId`, `state` |

---

#### Publishing (2.0.0)

What follows a release, and what it needs: see [PUBLISHING.md](PUBLISHING.md) for the rules. No answer holds a secret value.

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/fleets/{id}/dependencies`, `POST .../dependencies/enumerate` | Authenticated | One page of what the fleet's vessels use and another vessel publishes |
| `POST /api/v1/fleets/{id}/dependencies/scan` | Authenticated | Reads the manifests now. `Unread` names vessels that could not be read |
| `GET /api/v1/propagations`, `POST /api/v1/propagations/enumerate` | Authenticated | One page without targets; filters `status`, `vesselId`, `employeeId`, dates and the query `releaseId` |
| `GET /api/v1/propagations/{id}` | Authenticated | With its targets and why one was left for a person |
| `POST /api/v1/propagations` | TenantAdmin | `{ "ReleaseId": "rel_abc123", "Packages": [] }`. `201`; `409` when the release has not shipped |
| `GET /api/v1/outward-posts`, `POST /api/v1/outward-posts/enumerate` | Authenticated | One page; filters `status`, `vesselId`, `missionId`, `employeeId`, dates and the query `releaseId` |
| `GET /api/v1/outward-posts/{id}` | Authenticated | One post: the text as it was sent, its hash, its link |
| `POST /api/v1/outward-posts` | TenantAdmin | `Kind`, `VesselId`, `Target` and `Text` are required. `201` with `State`: `Posted`, `Failed` or `Unconfirmed`. `429` when the channel's rate is used |
| `GET /api/v1/toolchains`, `POST /api/v1/toolchains/enumerate` | Authenticated | The tools on each host; query `hostId` |
| `POST /api/v1/toolchains/probe` | TenantAdmin | Asks every connected host now |
| `GET /api/v1/vessels/{id}/remote-protection` | Authenticated | What GitHub protects on the release branch and tags. `200` also when it could not be read |
| `POST /api/v1/propagations/{id}/settle` | A person who started it, or an admin | Takes it out of Needs You; `403` for a token |
| `GET /api/v1/registries`, `POST /api/v1/registries/enumerate`, `GET /api/v1/registries/{id}` | Authenticated | Where packages go ([REGISTRIES.md](REGISTRIES.md)), with `Key`: its stage, never its value |
| `POST /api/v1/registries`, `PUT` and `DELETE /api/v1/registries/{id}` | TenantAdmin | `Name`, `Kind`, `Url`, `PublishUrl`, `SecretId`, `Brokered`, `KeyReach`, `Packages: [{ "VesselId", "Package", "ArtifactPattern" }]`. `409` over `MaxRegistries`. A new package command is [a stored command](AUTHORITY.md#stored-commands) (`403` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`) |
| `POST /api/v1/registries/{id}/probe` | Authenticated | `{ "Package", "Version" }`. What the registry holds now: `State` and `Digest` |
| `GET`, `PUT /api/v1/vessels/{id}/release-settings` | Authenticated, TenantAdmin | `TagPattern`, `SmokeCommand`, `GuardVersions` and `Locations` |
| `GET`, `POST /api/v1/objectives/{id}/versions`, `DELETE .../versions/{version}` | Authenticated; a person to change | The versions the work of an objective may write outside a release |
| `POST /api/v1/releases/preview` | Authenticated | `{ "VesselId", "EmployeeId" }`. Version, packages, commands and what is missing. Changes nothing |
| `POST /api/v1/releases/start` | A person | The same body with `DryRun` and `Title`. `201` with the `ReleaseRun`; `403` `PersonOnly` for a token |
| `GET /api/v1/releases/{id}/run` | Authenticated | The stage, its state and message, the commit, the packages with their hashes |
| `POST /api/v1/releases/{id}/retry`, `/cancel`, `/withdraw` | Whoever started it, or an admin | Go on after it waited for a person; stop it; ask for a withdrawal, with `Reason` |
| `POST /api/v1/releases/{id}/version` | The release's employee | Proposes another version while it is prepared |
| `GET /api/v1/release-approvals`, `POST .../enumerate`, `GET /api/v1/release-approvals/{id}` | Authenticated | Versions and withdrawals that people were asked for |
| `POST /api/v1/release-approvals/{id}/approve`, `/deny` | A person, elevated session | `Version` (to approve another number) and `Comment`. `409` when the commit moved on; a new one is asked |
| `GET /api/v1/publish-intents`, `POST .../enumerate`, `GET /api/v1/publish-intents/{id}` | Authenticated | The claim of one release on one version, its state and digests |
| `POST /api/v1/publish-intents/{id}/abandon` | Whoever started the release, or an admin | `Reason` is required. Frees the version; `409` after a push began |
| `GET /api/v1/releases/{id}/workflow` | Authenticated | The workflow that publishes the release; `404` when none was started |
| `POST /api/v1/releases/{id}/workflow` | TenantAdmin | Starts it. `409` says what is missing: the approval, the commit, or the remote's protection |
| `GET /api/v1/releases/{id}/audit` | Authenticated | The release's record |

```bash
curl -X POST http://localhost:7890/api/v1/outward-posts -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "Kind": "IssueComment", "VesselId": "vsl_abc123", "Target": "42", "Text": "Fixed in 2.0.0." }'
```

---

#### Tool servers (2.0.0)

MCP servers that employees may be given: see [TOOL_SERVERS.md](TOOL_SERVERS.md) for the fields and the rules. `{id}` is an id
(`tls_`) or a name.

| Route | Permission | Notes |
|---|---|---|
| `GET /api/v1/tool-servers`, `POST /api/v1/tool-servers/enumerate` | Authenticated | One page; filters `status` (a health) and dates |
| `GET /api/v1/tool-servers/{id}` | Authenticated | A `ToolServer`, with the names of its secrets and never a value |
| `POST /api/v1/tool-servers` | TenantAdmin | `Name`, `Transport` and `EffectClass` are required, with a `Command` or a `Url`. `201`; `400` says what is wrong; `409` for a name in use. A new stdio `Command`, `Arguments` or `Hosts` is [a stored command](AUTHORITY.md#stored-commands) (`403` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`) |
| `PUT /api/v1/tool-servers/{id}` | TenantAdmin | A field left out is kept. A new command or address sets the health back to `Unknown`. A new stdio `Command`, `Arguments` or `Hosts` is [a stored command](AUTHORITY.md#stored-commands) (`403` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`) |
| `DELETE /api/v1/tool-servers/{id}` | TenantAdmin | Also removes every grant of it |
| `POST /api/v1/tool-servers/{id}/probe` | TenantAdmin | `200` with `Health`, `Message`, `Tools` and `DurationMs`, also when the server does not answer |
| `GET /api/v1/employees/{id}/tool-grants` | Authenticated | The servers granted to an employee |
| `POST /api/v1/employees/{id}/tool-grants` | TenantAdmin | `{ "ToolServerId": "docs" }`, an id or a name; `201`. Granting it again changes nothing |
| `DELETE /api/v1/employees/{id}/tool-grants/{serverId}` | TenantAdmin | `404` when it was not granted |

---

#### GET /api/v1/credentials/{id}

Get a credential by ID. Non-admin users can only read their own credentials.

**Permission:** Authenticated

**Response:** `200 OK` - [Credential](#credential)

---

#### PUT /api/v1/credentials/{id}

Update a credential. Global admins can update any credential. Tenant admins can update credentials inside their tenant. Regular users can update only their own credentials.

**Permission:** Authenticated

Only `Name`, `Active` and `ExpiresUtc` change. Enabling a credential again, or letting it last longer, needs an
elevated session; disabling it does not.

**Request Body:** [Credential](#credential)

**Response:** `200 OK` - [Credential](#credential)

---

#### DELETE /api/v1/credentials/{id}

Delete a credential. Global admin: any. Tenant admin: credentials in own tenant. Regular user: own credentials only.

**Permission:** Authenticated

If the credential is protected, the server returns `403 Forbidden`.

**Response:** `200 OK`

#### GET /api/v1/credentials/{id}/approvals

The approvals the owner of a token lent it (2.0.0): `LentApprovals`, with `CredentialId` and `Approvals`. Each has `Kind`
(`Proposal`, `Deployment`, `MissionReview` or `CommandRequest`), `VesselId` (null for every vessel), `ExpiresUtc`, `LentByUserId`,
`LentUtc` and `LastUsedUtc`. A credential the caller may not see is `404`.

**Permission:** Authenticated

#### PUT /api/v1/credentials/{id}/approvals

Replaces what is lent. An empty list takes everything back. Only a harness token of a person can be lent anything (create one
with `armada token create --kind harness`), and only its owner may call this, signed in and [elevated](#post-apiv1accountelevate);
anyone else who sees the credential gets `403`. `400` names a kind listed twice for one vessel, an unknown vessel or an expiry in the past.

A token uses what is lent to it over MCP (`approve_proposal`, `approve_deployment`, `approve_mission_review`, and
`decide_cli_permission_request` with `AllowOnce`), never on REST, and only within its owner's role. Each use writes an
`approval.delegated` event that names the token. A lent `Proposal` does not cover a proposal that hires or retunes an employee,
administers Armada, or approves something else. Turning something down needs no loan.

**Permission:** Authenticated, with a session and an elevation

```bash
curl -X PUT http://localhost:7890/api/v1/credentials/crd_abc123/approvals -H "X-Token: $SESSION" -H "X-Armada-Elevation: $ELEVATION" -H "Content-Type: application/json" \
  -d '{ "Approvals": [ { "Kind": "Deployment", "VesselId": "vsl_abc123", "ExpiresUtc": "2027-01-31T00:00:00Z" } ] }'
```

---

### Status

#### GET /api/v1/status

Returns aggregate status including captain counts, mission breakdown, active voyage counts (`ActiveVoyages`,
`InProgressVoyages`, `OpenVoyages`), and the 10 most recent events. The snapshot embeds no voyage list: page the active
voyages with progress through [POST /api/v1/voyages/progress/enumerate](#post-apiv1voyagesprogressenumerate). A global
administrator sees every tenant; any other caller (tenant admin or user) sees only its own tenant's captains, missions,
voyages, and events. The same scoping applies to the MCP `status` tool and the WebSocket `status.snapshot`.

**Permission:** Authenticated

**Response:** `200 OK` - [ArmadaStatus](#armadastatus)

```json
{
  "TotalCaptains": 5,
  "IdleCaptains": 2,
  "WorkingCaptains": 3,
  "StalledCaptains": 0,
  "ActiveVoyages": 1,
  "InProgressVoyages": 1,
  "OpenVoyages": 0,
  "MissionsByStatus": {
    "Pending": 3,
    "InProgress": 2,
    "Complete": 10
  },
  "RecentEvents": [],
  "RemoteTunnel": {
    "Enabled": false,
    "State": "Disabled",
    "TunnelUrl": null,
    "InstanceId": "armada-1f2e3d4c5b6a",
    "LastError": null,
    "ReconnectAttempts": 0,
    "LatencyMs": null,
    "CapabilityManifest": {
      "ProtocolVersion": "2026-04-03",
      "ArmadaVersion": "2.1.0",
      "Features": [
        "remoteControl.handshake",
        "remoteControl.heartbeat",
        "status.health",
        "status.snapshot",
        "settings.remoteControl"
      ]
    }
  },
  "TimestampUtc": "2026-03-07T12:00:00Z"
}
```

---

#### GET /api/v1/status/health

Health check endpoint. **Does not require authentication.** `BuildVersion` and `CommitHash` identify the source revision embedded in the running binary; `CommitHash` is null for a build without source revision information. These fields are not read from the current checkout.

`ContractVersion` (`major.minor`) is the version of the client contract. Clients that are not served by the Admiral, such as the VS Code extension, read it before anything else and compare its major part with the one they were built for: a lower server major means the Admiral is too old for the client, a higher one means the client is too old. The minor part grows with compatible additions; the major part changes only with a breaking change in a major release ([COMPATIBILITY.md](COMPATIBILITY.md)).

**Permission:** NoAuthRequired

**Response:** `200 OK`

```json
{
  "Status": "healthy",
  "Timestamp": "2026-03-07T12:00:00Z",
  "StartUtc": "2026-03-07T08:00:00Z",
  "Uptime": "0.04:00:00",
  "Version": "2.1.0",
  "ContractVersion": "2.1",
  "BuildVersion": "2.1.0+<source-revision>",
  "CommitHash": "<source-revision>",
  "Ports": {
    "Admiral": 7890,
    "Mcp": 7891
  },
  "RemoteTunnel": {
    "Enabled": false,
    "State": "Disabled",
    "TunnelUrl": null,
    "InstanceId": "armada-1f2e3d4c5b6a",
    "LastError": null,
    "ReconnectAttempts": 0,
    "LatencyMs": null
  },
  "RuntimeLogins": {
    "Status": "Warning",
    "Total": 4,
    "SignedOut": 1,
    "Expired": 0,
    "Expiring": 1,
    "Unreachable": 0,
    "Message": "Runtime logins need attention: 1 signed out, 1 expiring within 7 day(s). Captains on other logins keep running."
  }
}
```

`RuntimeLogins` (1.6.0) counts active runtime logins across every tenant that are signed out, expired, expiring within
`RuntimeLogins.ExpiryWarningDays` or unreachable. Its `Status` is `Ok` or `Warning`; a warning never changes the top-level
`Status`, and the section never names a login or an account because this route is unauthenticated. It is null when
the login store cannot be read.

---

#### GET /api/v1/doctor

Runs a set of system health diagnostics and returns the results as a JSON array. The checks cover the settings file, git availability, the database, the Admiral server, stalled captains, failed missions, captains that Armada paused, employee routing, each agent CLI (Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, Pi, Antigravity), black box storage, the migration ledger, containment and harness entries, who can approve with a token, scratch storage, and the wake scheduler.

**Permission:** Authenticated

**Response:** `200 OK` - an array of check results

```json
[
  { "Name": "Settings", "Status": "Pass", "Message": "Settings loaded from /home/user/.armada/settings.json" },
  { "Name": "Git", "Status": "Pass", "Message": "git version 2.44.0" },
  { "Name": "Database", "Status": "Pass", "Message": "Database exists (256 KB) at /home/user/.armada/armada.db" },
  { "Name": "Admiral Server", "Status": "Pass", "Message": "Server is healthy" },
  { "Name": "Stalled Captains", "Status": "Pass", "Message": "No stalled captains" },
  { "Name": "Failed Missions", "Status": "Warn", "Message": "2 mission(s) have failed" },
  { "Name": "Employee Routing", "Status": "Warn", "Message": "1 employee captain priority matches no captain and is skipped at dispatch: no Mux captain uses the endpoint qwen-3-8-27b, they use qwen3-8-27b (Software Engineer priority 3). An installed CLI is not a captain: add a captain, or change the priority on the employee's page." },
  { "Name": "Claude Code", "Status": "Pass", "Message": "Claude Code found on Harbor macbook at /Users/dev/.local/bin/claude" },
  { "Name": "Black Box Storage", "Status": "Pass", "Message": "Database target healthy (0 ms): Database store reachable." },
  { "Name": "Containment", "Status": "Pass", "Message": "Level: Shared account. Captains may run under the Admiral's own account, because Armada does not require a Harbor for them. ..." }
]
```

Three rows are about access (2.0.0). `Tokens That Approve` lists every harness token lent approval kinds, with when it
last approved and was last used, and warns when captains may run under the account the tokens are stored under (any
containment level but a separate account). `Master Key` says where the master key is and who can read it, and warns
when other accounts of the computer can read it (or the settings file that holds a database password). `Executive
Captains` warns when an executive has no captain whose runtime can hold an act for approval.
`armada doctor` adds the settings 2.0.0 removed that the settings file still holds (`apiKey` among them).

`Wake Scheduler` says whether an Admiral holds the scheduler's lease, and `Wake Lag` how late the oldest due wake is.
`Migration Ledger` compares the migrations of this build with those the database records. `Scratch Storage` warns about workspaces near
their limits. Admins also read `Tokens That Reveal`, `Tool Servers`, `Toolchains` and `A2A Address`. `Triggers` appears only when one
needs a person, and `Budgets` only when a budget is in force.

Chat adds up to three rows: `Chat Connections` (down, or without a permission), `Chat Secrets` (a client secret that runs out) and
`Chat Channels` (a linked channel that is gone). See [CHAT.md](CHAT.md#when-a-connection-does-not-work).

`Containment` states the [containment level](CONTAINMENT.md). It warns when other accounts can read the Admiral's data or when the
level cannot be told. `Harness entries` fails when a captain that runs on the Admiral host uses an Antigravity profile with an Armada entry in it: such a
captain is refused at launch, and the message names the captain and the file. `Containment Recommendation` and `Shared Harbor` are present only when they have something to warn about.

Each result has a `Status` of `Pass`, `Warn`, or `Fail`. Stalled-captain and failed-mission counts are scoped to the caller's tenant for non-admin callers. The `Employee Routing` check warns when an employee captain priority matches no active captain in its tenant (a misspelled Mux endpoint, a deleted captain or login, a runtime with no captain); dispatch skips such a priority silently, so a fallback the operator configured never runs. The rows of the agent CLIs say where each CLI is: on the Harbors, as each reported when it connected, and on the Admiral's own host (in Docker, the container). They warn only when an active captain has no host to start on: its Harbor is not connected or lacks the CLI, or no host has it. A CLI that no captain uses passes. A caller who is not an admin reads "on a Harbor" for a Harbor of somebody else, with no name or path. `Paused Captains` is present only when Armada paused a captain, for example because its usage is used up, and says why and until when. The `Black Box Storage` check passes when the configured storage target (`blackBox.storage.target`) is valid and reachable, warns when the black box is disabled or not running, and fails otherwise; the message names the target and the reason (never a secret) and says whether writes fall back to the database.

---

#### GET /api/v1/upgrade-report

The report of the last finished upgrade from an older major version, for the What Changed page. `Report` is null on a server
that was never upgraded. `Show` says whether the client named in `client` (`Dashboard`, `Tui` or `Mobile`) should open the
page by itself: the caller had an account before the upgrade and has not seen the page in that client. Without `client` it
is false. A caller who is no global administrator gets only the employees of its own tenant, and `Restricted` is true.
`Harbors` lists the caller's Harbors from before the upgrade that take no work until they are updated.

**Permission:** Authenticated

**Response:** `200 OK` - `Report`, `Show`, `Restricted`, `Harbors`. `400` for an unknown client.

#### POST /api/v1/upgrade-report/seen

Records that the caller saw the page in a client, with the body `{ "Client": "Dashboard" }`. Answers as the `GET` does. A repeat
changes nothing.

**Permission:** Authenticated

---

#### GET /api/v1/settings

Returns current server settings including ports, agent configuration, system paths, and remote-control tunnel configuration. `LandingMode` is the global (default) landing mode, `MergeAndPush` unless changed (see [MERGING.md](MERGING.md#landing-mode)). `RemoteControl.Password` and `RemoteControl.EnrollmentToken` are returned as `********` when set, and as null when not. The secrets of this response are kept in the [vault](VAULT.md): the member named after each with `Secret` at its end (`PasswordSecret`, `EnrollmentTokenSecret`, `ExpoAccessTokenSecret`) names its vault secret.

The `Concurrency` group and `ConcurrencyRevision` are part of this response and editable through `PUT /api/v1/settings`; see [v1.3.0 mission tree, waits and concurrency](#v130-mission-tree-waits-and-concurrency).

**Permission:** AdminOnly

**Response:** `200 OK`

```json
{
  "AdmiralPort": 7890,
  "McpPort": 7891,
  "MaxCaptains": 0,
  "HeartbeatIntervalSeconds": 10,
  "StallThresholdMinutes": 10,
  "StageCheckTimeoutMinutes": 15,
  "LandingMode": "MergeAndPush",
  "DataDirectory": "/home/user/.armada",
  "DatabasePath": "/home/user/.armada/armada.db",
  "LogDirectory": "/home/user/.armada/logs",
  "DocksDirectory": "/home/user/.armada/docks",
  "ReposDirectory": "/home/user/.armada/repos",
  "SelfVesselId": null,
  "RebuildSlotRetentionCount": 3,
  "RemoteControl": {
    "Enabled": false,
    "TunnelUrl": "http://proxy.armadago.ai:7893/tunnel",
    "InstanceId": null,
    "EnrollmentToken": null,
    "EnrollmentTokenSecret": null,
    "Password": "********",
    "PasswordSecret": "settings.remote-control-password",
    "ConnectTimeoutSeconds": 15,
    "HeartbeatIntervalSeconds": 30,
    "ReconnectBaseDelaySeconds": 5,
    "ReconnectMaxDelaySeconds": 60,
    "AllowInvalidCertificates": false
  },
  "Import": {
    "AllowedRoots": [],
    "MaxDepth": 6,
    "CategorizationTimeoutMinutes": 20,
    "ExcludedDirectoryNames": ["bin", "obj", "node_modules", "dist", ".git", ".vs", "packages", "TestResults", ".armada", "target", "venv", ".venv", "__pycache__"],
    "InlineBatchLimit": 25
  },
  "RepositoryHealth": { "...": "see Vessel health settings below" },
  "FleetActions": {
    "MaxConcurrency": 8,
    "DefaultTimeoutSeconds": 300,
    "MaxOutputBytes": 65536,
    "RunRetentionDays": 30
  },
  "Retention": {
    "ConversationArchiveAfterDays": 90,
    "ConversationDeleteAfterDays": 0,
    "JobRetentionDays": 30,
    "ImportBatchRetentionDays": 90,
    "CliPermissionRequestRetentionDays": 90,
    "AgentAuditRetentionDays": 90,
    "InboxItemRetentionDays": 90,
    "WakeRetentionDays": 90,
    "TriggerFireRetentionDays": 90,
    "NotificationDeliveryRetentionDays": 90,
    "ReportArchiveAfterDays": 90,
    "ReportDeleteAfterDays": 0
  },
  "Permissions": {
    "TurnDefaultPolicy": "ApproveInArmada",
    "MissionDefaultPolicy": "Bypass",
    "AllowOwnerApproval": false,
    "PromptParkSeconds": 600
  },
  "Executives": { "...": "see Executive settings below" },
  "Conversations": { "ReadingDockIdleMinutes": 120 },
  "Weathertop": { "Enabled": true, "BaseUrl": "https://weathertop.info", "RefreshIntervalMinutes": 60, "RequestTimeoutSeconds": 15 },
  "Push": {
    "Enabled": true,
    "ExpoAccessToken": "********",
    "Categories": ["Proposal", "CliPermission", "MissionReview", "..."],
    "MaxPerUserPerMinute": 20,
    "DedupeWindowSeconds": 300,
    "MaxDevicesPerUser": 10
  }
}
```

The example leaves out the reliability, usage, storage and routing members. [PUT /api/v1/settings](#put-apiv1settings) names
them. `RequireHarborForLaunch`, `UsageCapture`, `Storage` and `A2A` are returned too; `A2A` is changed only in `settings.json`.

The `BlackBox` group (capture, storage target, retention and sweeper settings; see [BLACKBOX.md](BLACKBOX.md))
is returned with its storage secrets masked as `********`: `Storage.S3.AccessKey`, `Storage.S3.SecretKey`,
`Storage.AzureBlob.AccessKey`, `Storage.AzureBlob.ConnectionString`, `Storage.GoogleCloud.CredentialsPath` and
`Storage.Cifs.Password` (an unset secret stays null). All but `CredentialsPath` have a `...Secret` member that names the vault secret. `PUT /api/v1/settings` keeps the stored secret wherever the body
carries `********`, and validates the storage target's settings (missing bucket, bad endpoint, unknown target) before
anything is applied (`400` otherwise).

```json
{
  "BlackBox": {
    "Enabled": true,
    "CaptureTimeoutMs": 2000,
    "Storage": {
      "Target": "S3",
      "KeyPrefix": "armada/blackbox",
      "Compress": true,
      "FallbackToDatabase": true,
      "S3": {
        "Bucket": "armada-blackbox",
        "Region": "us-east-1",
        "AccessKey": "********",
        "SecretKey": "********"
      }
    },
    "Retention": {
      "RetentionDays": 180,
      "ResolvedRetentionDays": 30,
      "GcIntervalMinutes": 60
    },
    "Sweeper": {
      "IntervalSeconds": 60,
      "PageSize": 100,
      "MaxEnrichmentAttempts": 5
    }
  }
}
```

---

#### PUT /api/v1/settings

`ToolWaitHardLimitMinutes` is configured in `settings.json` (default 60, minimum 1).
Set it above `StallThresholdMinutes` to allow long quiet tool calls. Claude Code, Codex,
Mux and API runtime tool start/completion events suppress output stalls only while a
call is outstanding and younger than this hard limit. Merely being alive does not
refresh the output heartbeat. A failed stall recovery retains the mission's dock
(including uncommitted and untracked work); inspect or recover it before explicitly
reclaiming it. `MaxMissionRuntimeMinutes`, when enabled, remains an independent cap.

Accepts partial updates to editable server settings and saves them to `settings.json`. Editable top-level fields: `DataRetentionDays`, `RequestHistoryRetentionDays`, `AdmiralPort`, `McpPort`, `MaxCaptains`, `HeartbeatIntervalSeconds`, `StallThresholdMinutes`, `StageCheckTimeoutMinutes` (1 to 240), `BlockDependentsOfFailedStages`, `OutputRepairNormalizerCaptainId` (an empty string clears it), `DispatchRouting` (`RerouteAndWarn`, `WarnOnly` or `Off`), `LandingMode` (the global landing mode: `LocalMerge`, `MergeAndPush`, `PullRequest`, `MergeQueue`, or `None`), `SelfVesselId`, `RebuildSlotRetentionCount`, `RemoteControl`, `Import`, `FleetActions`, `RepositoryHealth`, `Retention`, `Permissions`, `Executives`, `Conversations`, `Push`, `BlackBox`, `Storage`, `Weathertop`, `UsageCapture`, `RequireHarborForLaunch`, `UsageSelection` and `Concurrency` (with `ExpectedUsageSelectionRevision` and `ExpectedConcurrencyRevision`), plus the 1.5.0 reliability settings `TimeoutScaleReferenceTokensPerSecond` (0 to 1000), `PromptVariantCompactMaxContextTokens` and `PromptVariantLeanMaxContextTokens` (0 to 2097152; out of range is `400` before anything changes), `MergeQueueRequeueLimit` (clamped 0-10), `MergeQueueBatchSize` (1-20), `MergeQueueLeaseSeconds` (5-14400), `UnclassifiedResumeLimit` (0-3), `JudgeReworkRounds` (1-5), `MaxTierUps` (0-5), `MaxModelTimeoutRecoveries` (0-10), `MaxProcessExitRecoveries` (0-10), `MaxAdmiralRestartRecoveries` (1-20), `MaxHostLostRecoveries` (0-10), the 1.7.0 stage time settings `FirstResponseTimeoutMs` (1000 to 1800000, `0` clears it), `StageBudgetMinutes` (1 to 1440, `0` clears it), `StageOverrunAction` (`RerouteThenTierUp` default, `WarnOnly`, `Fail`), `FirstResponseTimeoutsPerOverrun` (1-10, default 2) and `FirstResponseObservationWindow` (5-1000, default 50), `ArchitectSliceCapSmall`, `ArchitectSliceCapMedium` and `ArchitectSliceCapLarge` (1-50, defaults 1, 2 and 4: the slice cap for a request the size probe classes Small, Medium or Large when the pipeline sets no `MaxArchitectSlices`), `StageInstructionsByReference` (default `true`: Software Engineer, QA Engineer and Code Reviewer stages whose captain can read files get the prior stage, its diff and the repository context as files under `.armada/` in the dock; `false` pastes them as in 1.6.0), `StageDurationObservationWindow` (5 to 1000, default 50: completed stages per captain and employee the observed stage speed covers), `MaxParallelSlices` (0 to 20, default 2: most slices of one Principal Architect plan that run at once when the pipeline sets none; 0 is no slice limit, 1 runs them one at a time; see PIPELINES.md, Parallel slices), `TierUpOnOpenEndpointBreaker`, `RoutingData` (replaces the full object: `RankByOutcomes`, `SuggestTiers`, `MinimumSamples` 5-1000, `HalfLifeDays` 1-365), `Verification` (a person only; replaces the full object: `MinDetectionRate` with `Economy`, `Standard` and `Premium`, each 0 to 1 or null for unset, which is the default; out of range is `400`), and the 1.6.0 `RuntimeLogins` object (only the members sent change, `Launch` likewise member by member; a sent list or `ApiKeyVariables` map replaces the current one; `ApiKeyVariables` keys are runtime names, returned exactly and accepted in any letter case: `ManagedRoot`, `VerificationEnabled` and `RenewalEnabled` (both default `true`), `VerifyIntervalMinutes` 5-1440, `ProbeTimeoutSeconds` 5-120, `ExpiryWarningDays` 1-90, `IdentityDisplay` `Full` or `Masked`, `AdmiralOpensSignInTerminal` (default false), `RenewalLeadMinutes` 5-240, `UsageRefreshMinutes` 5-120, `Launch` with `InheritedCredentialVariables`, `ApiKeyFileName`, `MaxApiKeyFileBytes`, `ApiKeyVariables` and `GeminiForceFileStorage`, `AntigravityMinimumVersion` default `1.5.7`, `AntigravityKnownGoodVersions` default `1.5.7` and `1.5.18`, `AntigravityProbeTimeoutSeconds` 1-120; an invalid `AntigravityMinimumVersion` is `400` before anything changes); omitted members keep their current values. GET returns every one of them. When `RemoteControl` is supplied, it replaces the full `RemoteControl` settings object (send `Password` or `EnrollmentToken` as `********` to keep the stored value). When `Import` is supplied, it replaces the full `Import` (vessel import) settings object; see [Vessel Import](#vessel-import) for the fields and their ranges. When `FleetActions` is supplied, it replaces the full `FleetActions` object (omitted fields take their defaults; values are clamped: `MaxConcurrency` 1-32, `DefaultTimeoutSeconds` 5-7200, `MaxOutputBytes` 1024-1048576, `RunRetentionDays` 1-3650) and applies immediately.

Lists in settings are bounded (see [ENUMERATION.md](ENUMERATION.md)): `Import.AllowedRoots`, `Import.ExcludedDirectoryNames`, and `FleetActions.OfflineHarborIds` hold at most 256 entries each, and an update with more is rejected with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` naming the list) before anything is applied. `RepositoryHealth.ScoredCriteria` and `Push.Categories` keep one entry per defined value (duplicates and unknown values are dropped).

**Permission:** AdminOnly

Captain selection settings (see [usage selection operations](usage-selection/OPERATIONS.md)): `GET /api/v1/settings` returns `UsageSelection`, `UsageSelectionRevision` and `UsageSelectionCapabilities`. When `UsageSelection` is supplied on PUT, only the members sent change; omitted members keep their current values. `UsageSelection.ApiKeyWindowHours` (default 5, clamped to 1 to 168) is the token-spend window used to rank API-key logins. Send `ExpectedUsageSelectionRevision` with the revision you read: a stale revision returns 409 with `Data.Code` naming the conflict and `Data.Field` `UsageSelection`. Out-of-range or cross-field values return 400 with `Data.Code` `InvalidUsageSelection` before anything changes. Environment overrides make the group read-only (409).

```json
{ "UsageSelection": { "Mode": "Enforce" }, "ExpectedUsageSelectionRevision": 3 }
```

Self-rebuild fields (see [SERVER_REBUILD.md](SERVER_REBUILD.md)):

| Field | Type | Description |
|-------|------|-------------|
| `SelfVesselId` | string | Vessel (`vsl_` prefix) holding Armada's own source for the "Rebuild Armada" feature. Send an empty string to clear. |
| `RebuildSlotRetentionCount` | int | Published build slots to retain for rollback. Minimum 1. |

`RebuildSupervisorHarborId` (the optional on-box Harbor that performs the health-gated cutover) is not editable here; set it
in `settings.json`.

Vessel health settings (see [VESSEL_HEALTH.md](VESSEL_HEALTH.md)): `GET /api/v1/settings` returns a `RepositoryHealth` object, and when `RepositoryHealth` is supplied on PUT it replaces the whole object. Out-of-range values are clamped, and every value applies live (the next scheduler tick or evaluation uses it).

Retention settings (see [UPGRADING.md](UPGRADING.md#data-retention)): `GET /api/v1/settings` returns a `Retention` object, and when `Retention` is supplied on PUT it replaces the whole object: an omitted field of 1.x takes its default, and an omitted field added in 2.0.0 (`AgentAuditRetentionDays` and the rows below it) keeps its stored value, so an older client does not reset it. Every field is a number of days from 0 to 3650, where 0 means never; values outside the range are clamped. Changes apply live; pruning runs on the health-check loop's slow cadence (every 100 health-check cycles).

| Field | Default | Effect |
|-------|---------|--------|
| `ConversationArchiveAfterDays` | 90 | Archive conversations with no activity (last message, or creation when empty) for this many days. Pinned conversations are never archived. |
| `ConversationDeleteAfterDays` | 0 | Delete conversations (with messages, tool calls, proposals, and tracked work) inactive for this many days, archived or not. Pinned conversations are never deleted. |
| `JobRetentionDays` | 30 | Delete finished background jobs (Succeeded, Failed, Cancelled) older than this; the newest finished job of each kind and name per tenant is kept. Harbor metrics (ended Harbor job records, link samples, and link events except each Harbor's latest) follow the same retention. |
| `ImportBatchRetentionDays` | 90 | Delete finished vessel import batches (Completed, CompletedWithFailures, Failed) with their items and recommendations; imported vessels are not affected. |
| `CliPermissionRequestRetentionDays` | 90 | Delete CLI permission requests that were allowed, denied, expired, or cancelled more than this many days ago. Pending requests are never deleted, and remembered rules are not affected. Deleting a conversation also deletes its requests. |
| `AgentAuditRetentionDays` | 90 | Delete rows of the [agent audit](#agent-audit) older than this. 1 to 3650: the audit is never switched off and never kept without end. |
| `InboxItemRetentionDays` | 90 | Delete items of an employee's inbox this long after they were done. |
| `WakeRetentionDays` | 90 | Delete ended wakes older than this. The five latest of each standing order are kept. |
| `TriggerFireRetentionDays` | 90 | Delete fires from a trigger's log. |
| `NotificationDeliveryRetentionDays` | 90 | Delete deliveries from a notification endpoint's log. |
| `ReportArchiveAfterDays` | 90 | Archive reports and briefs: still readable, and out of the recent lists. |
| `ReportDeleteAfterDays` | 0 | Delete archived reports and briefs. |

CLI tool permission settings (see [CLI Permissions](#cli-permissions) and [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions)): `GET /api/v1/settings` returns a `Permissions` object, and when `Permissions` is supplied on PUT it replaces the whole object (omitted fields take their defaults). Changes apply live to the next captain launch; a pending permission request keeps its time.

| Field | Default | Effect |
|-------|---------|--------|
| `TurnDefaultPolicy` | `ApproveInArmada` | Policy for an executive's turns, conversation turns included, when no conversation, employee or captain sets one (`Refuse`, `ApproveInArmada`, or `Bypass`). Narrations and summaries run `ApproveInArmada` as `Refuse`. |
| `MissionDefaultPolicy` | `Bypass` | Policy for missions when neither the employee nor its captain sets one. |
| `AllowOwnerApproval` | `false` | When true, the owner of the conversation or mission may allow once or deny its requests. Global admins and the tenant's tenant admins can always decide; remembering a decision as a rule always needs an admin. |
| `PromptParkSeconds` | 600 | Seconds a run waits for an answer before it is stopped with its work kept. The request stays open ([CAPTAINS.md](CAPTAINS.md#when-nobody-answers)). Clamped to 10..3600. |

Executive settings (see [Conversations and executives](#conversations-and-executives) and [EXECUTIVES.md](EXECUTIVES.md#settings)): `GET /api/v1/settings` returns an `Executives` object, and a PUT changes only the fields of `Executives` that it sends. Out-of-range numbers are clamped, and every value applies live.

| Field | Default | Effect |
|-------|---------|--------|
| `HistoryTurns` | 20 | Recent messages replayed to the captain each turn. Clamped to 2..200. |
| `TrackerIntervalSeconds` | 5 | Seconds between work-tracker sweeps. Clamped to 2..300. |
| `NarrateMilestones` | `true` | Milestones are worded by the conversation's captain when it is idle. The final milestone of a voyage, mission, or fleet action run is never narrated (it carries the deterministic outcome). |
| `ReportResultsOnCompletion` | `true` | After the final milestone of a voyage, mission, or fleet action run that succeeded or failed, the conversation's captain posts a short report of the outcome (a `WorkReport` message). When false only the final milestone, which always carries the outcome, is posted. |
| `NarrationTimeoutSeconds` | 60 | Seconds a milestone narration may take before the deterministic sentence is used. Clamped to 10..600. |
| `TurnTimeoutMinutes` | 15 | Minutes a captain turn may run before it is stopped and marked failed. Clamped to 1..120. |
| `ResumeSessions` | `false` | A conversation whose captain runs Claude Code on the Admiral's host continues the harness session of its last completed turn and sends only what is new. A session that cannot be continued runs the turn fresh. See [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md#session-continuity). |
| `CaptainPriorities` | `[]` | Captains that answer conversation turns when neither the conversation nor the employee names one, in order. The entries are those of `Employee.CaptainPriorities`. A sent list replaces the whole list; an empty one lets any usable captain answer. Missions do not read it. See [EXECUTIVES.md](EXECUTIVES.md#captains-for-conversations-and-disputes). |
| `PriorityExhaustion` | `Wait` | `Wait` keeps the turn waiting until a listed captain is free; `UseEligibleCaptain` tries the others after the listed ones. |

An entry that is not valid, or that names a captain or login that does not exist, is refused with 400 and `Data.Code`
`InvalidExecutiveCaptains`, and nothing is saved. An entry already saved is not refused because its captain was deleted since. In
hosted mode an entry must name a `Runtime` or a `Model` and may not name a captain or login. `ExecutiveCaptainsWarning`, at the top
level of the response, is set while no active captain matches the list and `PriorityExhaustion` is `Wait`.

Memory settings (see [Employee memory](#employee-memory)) are the `memory` group of `settings.json`. This route neither
returns nor changes them. Out-of-range values are clamped.

| Field | Default | Effect |
|-------|---------|--------|
| `PinnedNotesPerEmployee` | 10 | Pinned notes an employee may own. Clamped to 1..50. |
| `PinnedBytesPerEmployee` | 4096 | Bytes of pinned notes an employee may own, and the size of the pinned notes section of a `Current` prompt (half for `Lean`, a quarter for `Compact`). Clamped to 256..32768. |
| `LessonsAtLineageClose` | `true` | Closing a lineage writes lessons into the notes of the employees whose missions in it were sent back, failed for a cause they can act on, or needed a stronger captain. |
| `LessonMaxBytes` | 1024 | Longest lesson. Clamped to 128..8192. |

Push notification settings (see [Push Notifications](#push-notifications)): `GET /api/v1/settings` returns a `Push` object with
`ExpoAccessToken` redacted as `********` when one is set, and when `Push` is supplied on PUT it replaces the whole object
(omitted fields take their defaults; send `ExpoAccessToken` as `********` to keep the stored token, or empty to clear it).
Changes apply live.

| Field | Default | Effect |
|-------|---------|--------|
| `Enabled` | `true` | Whether pushes are sent. With no registered devices nothing is sent either way. |
| `ExpoAccessToken` | `null` | Optional Expo access token, sent as a bearer token to the Expo Push Service when the Expo project has enhanced push security enabled. A secret: redacted on GET. |
| `Categories` | every category | [PushCategoryEnum](#pushcategoryenum) values enabled on a newly registered device when the app does not choose. |
| `MaxPerUserPerMinute` | 20 | Pushes per user per minute across their devices; further pushes in the minute are dropped and logged. Clamped to 1..600. |
| `DedupeWindowSeconds` | 300 | A repeat push about the same item (same user, kind, and entity) inside the window is suppressed. Clamped to 0..86400 (0 disables). |
| `MaxDevicesPerUser` | 10 | Active devices per user. Registering (or reactivating) a device beyond the cap deactivates the user's least recently seen active devices (they receive nothing until they register again), so one account cannot multiply every push by registering many tokens. Clamped to 1..100. |

```json
{
  "RepositoryHealth": {
    "IntervalMinutes": 360,
    "MaxConcurrency": 4,
    "FetchBeforeEvaluate": true,
    "DependencyMaxAgeHours": 24,
    "DependencyCommandTimeoutSeconds": 120,
    "StaleBranchDays": 90,
    "MissionWindowDays": 7,
    "ScoredCriteria": ["GitDivergence", "WorkingTree", "Branches", "Dependencies", "Vulnerabilities", "TestInfrastructure", "ArmadaReadiness", "MissionOutcomes"],
    "Thresholds": { "BehindWarn": 1, "BehindFail": 21, "StaleBranchWarn": 4, "StaleBranchFail": 11, "MissionFailureWarn": 1, "MissionFailureFail": 3 }
  }
}
```

**Request Body:** partial settings object

```json
{
  "RemoteControl": {
    "Enabled": true,
    "TunnelUrl": "wss://proxy.example.com/tunnel",
    "InstanceId": null,
    "EnrollmentToken": "bootstrap-token",
    "ConnectTimeoutSeconds": 15,
    "HeartbeatIntervalSeconds": 30,
    "ReconnectBaseDelaySeconds": 5,
    "ReconnectMaxDelaySeconds": 60,
    "AllowInvalidCertificates": false
  }
}
```

**Response:** `200 OK`

Returns the updated settings payload in the same shape as `GET /api/v1/settings`.

---

#### POST /api/v1/server/stop

Initiates a graceful shutdown of the Admiral server.

**Permission:** AdminOnly (global admin).

**Response:** `200 OK`

```json
{
  "Status": "shutting_down"
}
```

---

#### POST /api/v1/server/rebuild

**Experimental:** excluded from the compatibility promise; the Harbor-supervised cutover is not yet live-verified (see [COMPATIBILITY.md](COMPATIBILITY.md)).

Rebuilds the Admiral from source and cuts over to the new build. Publishes the configured Armada source (resolved from `SelfVesselId`, or an explicit `SourcePath`) into a fresh versioned slot from a detached `git worktree` at the requested ref, backs up the database, flips the active-slot pointer, and hands over to the new build. The build runs while the current instance keeps serving; only a successful server publish triggers a cutover. Returns immediately with the initial status; poll `GET /api/v1/server/rebuild/status` for progress. See [SERVER_REBUILD.md](SERVER_REBUILD.md).

**Permission:** AdminOnly (global admin).

**Request Body:** (all fields optional)

| Field | Type | Description |
|-------|------|-------------|
| `SourcePath` | string | Explicit source directory. When omitted, resolved from `SelfVesselId`. |
| `Ref` | string | Branch, tag, or commit to build. Omitted/blank builds current HEAD. |
| `SkipDashboard` | bool | Skip the dashboard rebuild (server only). Default `false`. |
| `RollbackTimeoutSeconds` | int | Seconds a supervising Harbor waits for health before rollback. Clamped to `[10, 600]`; default `120`. |

**Response:** `200 OK` - a `ServerRebuildStatus`. `409 Conflict` when a rebuild is already in progress.

```json
{
  "RebuildId": "rbd_...",
  "Slot": "2026-09-11_120000_a1b2c3d",
  "Sha": "a1b2c3d...",
  "Status": "Building",
  "StartedUtc": "2026-09-11T12:00:00Z"
}
```

---

#### GET /api/v1/server/rebuild/status

**Experimental:** excluded from the compatibility promise; the Harbor-supervised cutover is not yet live-verified (see [COMPATIBILITY.md](COMPATIBILITY.md)).

Returns the most recent rebuild status and its accumulated build log, or `{"Status":null}` when no rebuild has run. Values for `Status`: `Building`, `CuttingOver`, `Succeeded`, `Failed`, `RolledBack`.

**Permission:** AdminOnly.

**Response:** `200 OK` - a `ServerRebuildStatus` (includes `Slot`, `PreviousSlot`, `Sha`, `BackupPath`, `Error`, and `Log`).

---

#### POST /api/v1/server/rollback

**Experimental:** excluded from the compatibility promise; the Harbor-supervised cutover is not yet live-verified (see [COMPATIBILITY.md](COMPATIBILITY.md)).

Rolls the last rebuild back to the previous slot. When the rebuild migrated the database schema (the live schema version differs from the version recorded before the rebuild), the pre-rebuild backup is restored first, discarding any data written since the cutover; otherwise the previous slot is relaunched with no restore. Then this instance stops so the previous slot binds.

**Permission:** AdminOnly (global admin).

**Response:** `200 OK` - the updated `ServerRebuildStatus` (`Status` = `RolledBack`). `400 Bad Request` when there is no previous slot, the previous executable is missing, or a required backup is absent.

---

#### POST /api/v1/server/restart

Launches a replacement Admiral process that waits for this instance to exit, then gracefully stops this instance so the replacement can bind the listening port. When the active slot pointer resolves to a rebuilt slot, the replacement comes up on that build.

**Permission:** AdminOnly (global admin).

**Response:** `200 OK`

```json
{
  "Status": "restarting"
}
```

**Error:** `500 Internal Error` - Unable to launch a replacement Admiral process; server was not restarted.

---

#### POST /api/v1/server/reset

Performs a factory reset: replaces the SQLite database with a new one, then deletes the docks, repos and log directories
and re-creates them empty. The settings file is preserved. **This cannot be undone.** The new database is copied over the
open one with SQLite's online backup, so the running Admiral reads it at once and the file is never deleted under it.
Restart Armada afterwards: the default administrator and the built-in employees, pipelines and templates are created on
start.

**Permission:** AdminOnly

**Response:** `200 OK`

```json
{
  "Status": "reset_complete",
  "Message": "Factory reset complete. Reset: database, docks, repos, logs. Settings file preserved. Restart Armada to create the default administrator again.",
  "Deleted": ["database", "docks", "repos", "logs"]
}
```

**Errors:** each with `Data.Code`, and nothing is deleted unless it says so.

- `400` `FactoryResetSqliteOnly`: the database is PostgreSQL, which Armada does not own. Stop Armada, drop and create the
  database with PostgreSQL's tools, delete the docks and repos directories, then start Armada.
- `409` `FactoryResetWorkRunning`: a captain is working (or stopping, or analyzing). Stop all captains, then reset again.
- `500` `FactoryResetIncomplete`: a step failed. `Data.Deleted` lists what was already reset and `Data.Failed` the step
  that failed. Stop Armada, delete what is left by hand, then start Armada.

---

### Fleets

A fleet is a named collection of repositories (vessels) under management.

#### GET /api/v1/fleets

List all fleets with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Fleet](#fleet)\>

```bash
curl http://localhost:7890/api/v1/fleets?maxResults=10
```

---

#### POST /api/v1/fleets/enumerate

Paginated enumeration of fleets with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Fleet](#fleet)\>

```bash
curl -X POST http://localhost:7890/api/v1/fleets/enumerate \
  -H "Content-Type: application/json" \
  -d '{"MaxResults": 10, "Order": "CreatedAscending"}'
```

---

#### POST /api/v1/fleets

Create a new fleet.

**Permission:** TenantAdmin

**Request Body:** [Fleet](#fleet)

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Fleet name |
| `Description` | string | no | Fleet description |

**Response:** `201 Created` - [Fleet](#fleet)
**Error:** `409 Conflict` - A fleet with that name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Fleet`, `Field` `Name`)

```bash
curl -X POST http://localhost:7890/api/v1/fleets \
  -H "Content-Type: application/json" \
  -d '{"Name": "Production Fleet", "Description": "Production repositories"}'
```

---

#### GET /api/v1/fleets/{id}

Get a single fleet by ID with the number of vessels it holds in the caller's scope. The vessels are not embedded: page
them with `POST /api/v1/vessels/enumerate` (or `GET /api/v1/vessels`) and `fleetId`.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Fleet ID (`flt_` prefix) |

**Response:** `200 OK` - `FleetDetailResponse`: `{ Fleet: Fleet, VesselCount: number }`
**Error:** `404` - Fleet not found

```bash
curl http://localhost:7890/api/v1/fleets/flt_abc123
```

---

#### PUT /api/v1/fleets/{id}

Update an existing fleet.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Fleet ID (`flt_` prefix) |

**Request Body:** [Fleet](#fleet). The editable fields (`name`, `description`, `defaultPipelineId`, `active`) are
replaced, so send every field you want to keep. `id`, `tenantId`, `userId`, and `createdUtc` are server-owned and always
kept from the stored record (values in the body are ignored).

**Response:** `200 OK` - [Fleet](#fleet)
**Error:** `404` - Fleet not found
**Error:** `409 Conflict` - Another fleet already has that name (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Fleet`, `Field` `Name`)

```bash
curl -X PUT http://localhost:7890/api/v1/fleets/flt_abc123 \
  -H "Content-Type: application/json" \
  -d '{"Name": "Renamed Fleet"}'
```

---

#### DELETE /api/v1/fleets/{id}

Delete a fleet. Vessels in the fleet are not deleted; their `FleetId` is set to null.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Fleet ID (`flt_` prefix) |

**Response:** `204 No Content`

```bash
curl -X DELETE http://localhost:7890/api/v1/fleets/flt_abc123
```

---

#### `POST /api/v1/fleets/delete/multiple`

Batch delete multiple fleets from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Permission:** TenantAdmin

`Ids` holds at most 1000 entries (`CollectionLimits.MaxRequestItems`); a longer list is rejected with `400` and
`Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit`, `Actual`) and nothing is deleted. `Skipped` is bounded by
the request.

**Request Body:**

```json
{
  "Ids": ["flt_abc123", "flt_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found" or "Empty ID").

---

### Vessels

A vessel is a git repository registered with Armada.

`SerializeOverlappingMissions` defaults to `true` for new vessels. Overlapping missions are chained through `DependsOnMissionId`; explicitly set `false` to receive overlap warnings without automatic chaining. Existing stored values remain unchanged.

The configuration lists stored on a vessel (`ProtectedBranchPatterns`, `ProtectedPathPatterns`,
`PrivateIdentifierDenylist`, `AutoLandPathAllowGlobs`, `AutoLandPathDenyGlobs`) hold at most 256 entries each
(`CollectionLimits.MaxConfigItems`). Every write path (REST create, update, and context patch, MCP `add_vessel`,
`update_vessel`, and `update_vessel_context`, WebSocket `create_vessel`/`update_vessel`, import) rejects a longer list:
REST `400` with `Data.Code` `CollectionLimitExceeded`, MCP `InvalidArgument` with `Code` `CollectionLimitExceeded`,
WebSocket `command.error` with `InvalidArgument`. Lists are never truncated.

#### GET /api/v1/vessels

List all vessels with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus:

| Parameter | Type | Description |
|---|---|---|
| `fleetId` | string | Filter by fleet ID |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Vessel](#vessel)\>

```bash
curl http://localhost:7890/api/v1/vessels?fleetId=flt_abc123
```

---

#### POST /api/v1/vessels/enumerate

Paginated enumeration of vessels with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Vessel](#vessel)\>

```bash
curl -X POST http://localhost:7890/api/v1/vessels/enumerate \
  -H "Content-Type: application/json" \
  -d '{"FleetId": "flt_abc123", "MaxResults": 50}'
```

---

#### POST /api/v1/vessels

Register a new vessel (git repository).

**Permission:** TenantAdmin. A body that sets a new stored command (`TestCommand`, `LintCommand`, `AuditCommand`, `DefinitionOfDoneBuildCommand`, `DefinitionOfDoneTestCommand`) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

**Request Body:** [Vessel](#vessel)

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Vessel name |
| `RepoUrl` | string | yes | Remote repository URL |
| `FleetId` | string | no | Fleet to assign to |
| `DefaultBranch` | string | no | Default branch name (default: `"main"`) |
| `GitHubTokenOverride` | string | no | Optional per-vessel GitHub token override. Omit to inherit the global token. Accepted only on create/update and never returned on reads. |

**Response:** `201 Created` - [Vessel](#vessel)
**Error:** `409 Conflict` - A vessel with that name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Vessel`, `Field` `Name`)

```bash
curl -X POST http://localhost:7890/api/v1/vessels \
  -H "Content-Type: application/json" \
  -d '{"Name": "MyRepo", "RepoUrl": "https://github.com/org/repo.git", "FleetId": "flt_abc123", "GitHubTokenOverride": "ghp_example"}'
```

---

#### POST /api/v1/vessels/scaffold

Create a new repository and register it as a vessel. The rules are in [NEW_REPOSITORIES.md](NEW_REPOSITORIES.md).

**Permission:** TenantAdmin

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Repository name |
| `Account` | string | yes | User or organization that owns it |
| `FleetId` | string | yes | Fleet the vessel joins |
| `Visibility` | string | no | `Private` (default), `Internal` or `Public` |
| `Template` | string | no | Template the Admiral offers; omit to start from nothing |
| `Description` | string | no | One line about the repository |
| `Instructions` | string | no | What a mission writes before the first commit |
| `DefaultBranch` | string | no | Default `main` |

**Response:** `201 Created` with the `Vessel` and the `Scaffold`, or `202 Accepted` when a mission writes it first
**Error:** `400` with the result and its `Problems` in `Data`

#### POST /api/v1/vessels/scaffold/preview

The same body. Returns the `Outcome` (`Registered`, `Scaffolding`, `Proposed` or `Refused`), `Host`, `RemoteUrl` and
`Problems`, and creates nothing.

**Permission:** TenantAdmin

---

#### GET /api/v1/vessels/{id}

Get a single vessel by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Response:** `200 OK` - [Vessel](#vessel)
**Error:** `404` - Vessel not found

---

#### PUT /api/v1/vessels/{id}

Update an existing vessel.

**Permission:** TenantAdmin. A body that sets a new stored command (`TestCommand`, `LintCommand`, `AuditCommand`, `DefinitionOfDoneBuildCommand`, `DefinitionOfDoneTestCommand`) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Request Body:** [Vessel](#vessel), the whole vessel. `PUT` replaces the stored vessel, so an omitted field takes its
default: to change one setting (for example `MaxParallelVoyages`, which `EditVessel` blocker advice names), read the
vessel with `GET /api/v1/vessels/{id}`, change the field, and send the whole body back. A body without `Name` or
`RepoUrl`, or with `DefaultBranch` null, is refused with `400` naming the missing fields, and nothing is changed.

`GitHubTokenOverride` is write-only. Omit it to preserve the current override, or send `""` / `null` to clear the stored per-vessel override and fall back to the global `GitHubToken`.

**Response:** `200 OK` - [Vessel](#vessel)
**Error:** `400` - The body is missing `Name`, `RepoUrl` or `DefaultBranch` (the message names them)
**Error:** `404` - Vessel not found
**Error:** `409 Conflict` - Another vessel already has that name (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Vessel`, `Field` `Name`)

---

#### DELETE /api/v1/vessels/{id}

Delete a vessel.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Response:** `204 No Content`

---

#### `POST /api/v1/vessels/delete/multiple`

Batch delete multiple vessels from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Permission:** TenantAdmin

`Ids` holds at most 1000 entries (`CollectionLimits.MaxRequestItems`); a longer list is rejected with `400` and
`Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit`, `Actual`) and nothing is deleted. `Skipped` is bounded by
the request.

**Request Body:**

```json
{
  "Ids": ["vsl_abc123", "vsl_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found" or "Empty ID").

---

#### PATCH /api/v1/vessels/{id}/context

Update only the `ProjectContext`, `StyleGuide`, and `ModelContext` fields of a vessel.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Request Body:**

| Field | Type | Required | Description |
|---|---|---|---|
| `ProjectContext` | string | no | Project context describing architecture, key files, and dependencies |
| `StyleGuide` | string | no | Style guide describing naming conventions, patterns, and library preferences |
| `ModelContext` | string | no | Agent-accumulated context about this repository |

```bash
curl -X PATCH http://localhost:7890/api/v1/vessels/vsl_abc123/context \
  -H "Content-Type: application/json" \
  -d '{"ProjectContext": "C# .NET 8 project with SQLite", "StyleGuide": "Use PascalCase for public members"}'
```

**Response:** `200 OK` - [Vessel](#vessel)
**Error:** `404` - Vessel not found

---

#### GET /api/v1/vessels/{id}/git-status

Return how far the vessel working directory is ahead of and behind the remote default branch. Performs a best-effort `git fetch` first. The Admiral reuses a result for up to two minutes (15 seconds when it carries an `Error`), keyed by vessel and user, and concurrent requests share one read, so a list that asks for every vessel on each refresh does not run git (on a Harbor, processes on the developer's machine) each time.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Response:** `200 OK`

```json
{
  "VesselId": "vsl_abc123",
  "CommitsAhead": 2,
  "CommitsBehind": 0
}
```

When no working directory is configured or a git error occurs, `CommitsAhead` and `CommitsBehind` are `null` and an `Error` field describes the problem.

**Error:** `404` - Vessel not found

---

#### POST /api/v1/vessels/{id}/branches/enumerate

One page of a vessel's branches as a `BranchEnumerationResult`: the page plus `VesselId`, `DefaultBranch`, and `Error` (set, with an empty page, when git could not list them; `404` for a vessel that is not visible). Paging and filters come from the JSON body (`EnumerationQuery`: `MaxResults` 1 to 1000, `Skip`, `ContinuationToken`, default 10) or the matching querystring parameters. `Ahead` and `Behind` are measured (one `git rev-list` each) only for the branches on the returned page, so a one-branch page is a cheap way to read the count (`TotalRecords`). git has no offset paging for refs, so the ref list (one line per branch, no per-branch work) is read with one command and cut to the page with an exact total. A malformed body is `400`.

**Permission:** Authenticated (tenant-scoped; this replaces the removed `GET /api/v1/vessels/{id}/branches`)

**Response:** `200 OK` - `EnumerationResult<T>` (`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`)

---

#### GET /api/v1/vessels/{id}/history/activity

Per-day commit counts on a vessel branch, for the history heatmap. Days are bucketed by the commit date (committer
date) shifted by `utcOffsetMinutes`; `Days` holds one entry per day from `From` to `To` inclusive, in date order,
including days with no commits. `FirstCommitUtc` and `LastCommitUtc` cover the whole branch, not just the range (use
them to bound year navigation). Git runs on the Admiral against the same repository as the branches route (the
vessel's bare clone, else its working directory).

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Query Parameters:**
| Parameter | Description |
|---|---|
| `branch` | Branch to read (default: the vessel's `DefaultBranch`, else `main`) |
| `from` | First day, `yyyy-MM-dd` (default: 364 days before `to`) |
| `to` | Last day, `yyyy-MM-dd`, inclusive (default: today in the offset); at most 1830 days after `from` |
| `utcOffsetMinutes` | UTC offset in minutes to bucket days in, `-840` to `840` (default `0`); for example `-420` for UTC-7 |

**Response:** `200 OK` - `VesselCommitActivity`

```json
{
  "VesselId": "vsl_abc123",
  "Branch": "main",
  "From": "2025-10-07",
  "To": "2026-10-06",
  "UtcOffsetMinutes": -420,
  "Days": [ { "Date": "2025-10-07", "Count": 0 }, { "Date": "2025-10-08", "Count": 3 } ],
  "TotalCommits": 412,
  "MaxDayCount": 17,
  "FirstCommitUtc": "2024-03-01T17:02:11Z",
  "LastCommitUtc": "2026-10-06T22:40:05Z",
  "Error": null
}
```

When the repository cannot be resolved, the branch does not exist or has no commits, or git fails, the response is
still `200` with `Error` set and zero-filled `Days`.

**Error:** `400` - `BadRequest`: `from` or `to` not a `yyyy-MM-dd` date, `from` after `to`, a range over 1830 days, an
offset outside -840..840 or not an integer, or an invalid branch name
**Error:** `404` - Vessel not found
**Error:** `503` - Git service is not available

---

#### GET /api/v1/vessels/{id}/history/commits

One page of a vessel branch's commit history, newest commit date first (`git log --date-order`: a commit never
appears after its parents). Each commit carries its full and short SHA, subject and body, author and committer with
dates (UTC), parent SHAs, `IsMerge`, and its changed files (`GitChangedFile`: `Kind`, `Path`, `OldPath` for a rename
or copy, `AddedLines`, `DeletedLines`, `IsBinary`) with totals. Merge commits are measured against their first parent;
binary files count zero lines. `Files` lists at most 200 files; `FilesChanged` and the line totals always count every
file, and `FilesTruncated` is `true` when more were changed. `ParentShas` lists at most 64 parents (the first in git
order); `ParentCount` is the full count.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Query Parameters:**
| Parameter | Description |
|---|---|
| `branch` | Branch to read (default: the vessel's `DefaultBranch`, else `main`); ignored with `cursor` |
| `before` | Only commits with a commit date strictly before this instant: ISO 8601, and a bare `yyyy-MM-dd` means the start of that day in UTC (to jump to a local day, send the next local midnight with its offset); ignored with `cursor` |
| `cursor` | `NextCursor` from the previous page, unchanged |
| `limit` | Page size, 1-200 (default 50) |

**Paging:** `NextCursor` is an opaque string, or `null` on the last page. Pass it back as `cursor` (with `limit` if you
like); `branch` and `before` are then taken from the cursor. The cursor pins the tip commit the first page resolved,
so commits that land on the branch while you page do not shift, duplicate, or skip entries; start again without a
cursor to see them. A cursor that is not one the server issued is a `400`.

**Response:** `200 OK` - `VesselCommitPage`

```json
{
  "VesselId": "vsl_abc123",
  "Branch": "main",
  "Commits": [
    {
      "Sha": "3f9c2d1e8a7b6c5d4e3f2a1b0c9d8e7f6a5b4c3d",
      "ShortSha": "3f9c2d1",
      "Subject": "Fix the login redirect",
      "Body": "The redirect lost the return URL.",
      "AuthorName": "Ada",
      "AuthorEmail": "ada@example.com",
      "AuthoredUtc": "2026-10-06T21:12:00Z",
      "CommitterName": "Ada",
      "CommitterEmail": "ada@example.com",
      "CommittedUtc": "2026-10-06T21:15:42Z",
      "ParentShas": [ "9a8b7c6d5e4f3a2b1c0d9e8f7a6b5c4d3e2f1a0b" ],
      "ParentCount": 1,
      "IsMerge": false,
      "FilesChanged": 2,
      "AddedLines": 14,
      "DeletedLines": 3,
      "Files": [
        { "Kind": "Modified", "Path": "src/login.ts", "OldPath": null, "AddedLines": 12, "DeletedLines": 3, "IsBinary": false },
        { "Kind": "Renamed", "Path": "docs/auth.md", "OldPath": "docs/login.md", "AddedLines": 2, "DeletedLines": 0, "IsBinary": false }
      ],
      "FilesTruncated": false
    }
  ],
  "NextCursor": "eyJWIjoxLCJCcmFuY2giOiJtYWluIiwiVGlwIjoi...",
  "Error": null
}
```

Repository problems (no repository, unknown branch, a cursor whose tip commit no longer exists, git failure) return
`200` with `Error` set and no commits.

**Error:** `400` - `BadRequest`: `limit` outside 1-200 or not an integer, an invalid `before`, a malformed `cursor`, or
an invalid branch name
**Error:** `404` - Vessel not found
**Error:** `503` - Git service is not available

---

#### POST /api/v1/vessels/{id}/branches/push

Push the named local branch to the vessel's remote.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Request Body:** `BranchActionRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Branch` | string | yes | Branch name to push |

**Response:** `200 OK` - `BranchPushResponse`

```json
{
  "VesselId": "vsl_abc123",
  "Branch": "armada/msn_abc123",
  "Pushed": true
}
```

**Error:** `400` - Branch is required
**Error:** `404` - Vessel not found, or no repository found for this vessel
**Error:** `409` - The vessel's branch policy protects the target branch; see [MERGING.md](MERGING.md#protected-branches)
**Error:** `422` - Push failed
**Error:** `503` - Git service is not available

---

#### POST /api/v1/vessels/{id}/branches/merge

Merge the source branch into the target branch, optionally pushing the target afterward.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Request Body:** `BranchMergeRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Source` | string | yes | Branch to merge from |
| `Target` | string | yes | Branch to merge into |
| `Push` | bool | no | Push the target after a successful merge (default: `false`) |

**Response:** `200 OK` - `BranchMergeResponse`

```json
{
  "VesselId": "vsl_abc123",
  "Source": "armada/msn_abc123",
  "Target": "main",
  "Merged": true,
  "Pushed": false
}
```

After a successful merge the Admiral reconciles manual landings for the vessel: every `WorkProduced` mission whose
effective landing mode is `None` and whose work is now contained in its target branch moves to `Complete`. This is how
the dashboard's Manage Branches merge finishes missions that Armada never lands itself. The Admiral health check runs
the same reconciliation periodically for branches merged outside Armada.

**Error:** `400` - Source and target are required
**Error:** `404` - Vessel not found, or no repository found for this vessel
**Error:** `409` - The vessel's branch policy protects the target branch; see [MERGING.md](MERGING.md#protected-branches)
**Error:** `422` - Merge failed
**Error:** `503` - Git service is not available

---

#### GET /api/v1/vessels/{id}/readiness

Return readiness warnings and blocking issues for a vessel, optionally scoped to a requested workflow check.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `workflowProfileId` | string | Optional explicit workflow-profile override |
| `checkType` | string | Optional check type to evaluate as a preflight |
| `environmentName` | string | Optional environment name for deploy, rollback, smoke-test, or health-check readiness |
| `includeWorkflowRequirements` | bool | When `false`, only vessel and repository basics are evaluated (default: `true`) |

**Response:** `200 OK` - `VesselReadinessResult`. `Issues` lists at most 200 issues (errors first when there are more);
`IssueCount`, `ErrorCount`, and `WarningCount` count every issue. `DeploymentEnvironments` holds the distinct names of the
workflow profile's environments (at most 256). When the vessel has no working directory on the Admiral host and a connected Harbor has a checkout of it, `HasWorkingDirectory` is true, `HarborId`, `HarborName` (the Harbor's name alone), and `CheckoutPath` name the Harbor and its path, an Info issue `working_directory_on_harbor` says so, and git state, toolchains, and command dependencies are probed on the Harbor. When neither exists, the `working_directory_missing` issue carries the reason and what to set, and `CheckoutErrorCode` is `NoHarborConnected` or `NoHarborCheckout`.
**Error:** `400` - Invalid `checkType`
**Error:** `404` - Vessel not found

---

#### PUT /api/v1/vessels/{id}/landing-mode and PUT /api/v1/voyages/{id}/landing-mode

Set only a landing-mode override with `{ "LandingMode": "PullRequest" }`. The required
field accepts `None`, `LocalMerge`, `MergeAndPush`, `PullRequest`, `MergeQueue`, or
explicit `null` to inherit. Missing fields, invalid values and malformed bodies return
400. LocalMerge requires a working directory and local path on the affected vessel
(or every repository vessel in the voyage). Both routes require TenantAdmin, with the
same tenant/owner scope as other changing routes; inaccessible IDs return 404.
The 200 response contains the saved `LandingMode`. No other vessel fields, including
secrets and stored commands, are replaced. Each change records a
`vessel.landing_mode_changed` or `voyage.landing_mode_changed` event.

This is configuration only: it never lands finished work or releases a held landing.
Work that finished while the effective mode was `None` stays `WorkProduced`, whichever way the mode
changes afterwards (these routes, `PUT /api/v1/vessels/{id}`, MCP `update_vessel` or the server setting)
and after an Admiral restart. Armada stores that when the work is produced. Land it with
`POST /api/v1/missions/{id}/retry-landing`, which uses the mode of that moment, or merge its branch by hand.
A landing that was lost under any other mode is still recovered, but work that finished before
Armada stored this is treated as before: a change to an automatic mode can land it. Protected branch rules still apply.
Preview responses include `EffectiveLandingModeSource` (`Voyage`, `Vessel`, `Server`,
`BuiltInDefault`) and `VoyageId` for mission previews with a voyage, even when it inherits.
The precedence remains voyage, vessel, server, then built-in MergeAndPush. The dashboard
sets a vessel override when the server default decides; it never changes the global setting.

#### GET /api/v1/vessels/{id}/landing-preview

Predict how Armada would land a branch for this vessel, including branch policy, check requirements, and likely blockers.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `sourceBranch` | string | Optional branch name to preview |

**Response:** `200 OK` - `LandingPreviewResult`
**Error:** `404` - Vessel not found

`LandingMode` is the mode stored on the vessel (null when it inherits one). `EffectiveLandingMode` is the mode that applies
(the vessel mode, then the Admiral default, then `MergeAndPush`), and `ExpectedLandingAction` and the branch-policy issues
are computed from it.

---

#### POST /api/v1/vessels/{id}/build-context

Launch the chosen captain in a worktree of the vessel repository to analyze it and write a Model Context document, refining the existing context when one is present. Runs synchronously and can take several minutes.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Vessel ID (`vsl_` prefix) |

**Request Body:** `VesselBuildContextRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `CaptainId` | string | yes | Captain (`cpt_` prefix) whose runtime analyzes the repository |
| `Notes` | string | no | Optional operator guidance for the captain to focus on |

**Response:** `200 OK` - [Vessel](#vessel) (with the new Model Context)
**Error:** `400` - `captainId` is required
**Error:** `404` - Vessel not found
**Error:** `409` - A build is already in progress for this vessel
**Error:** `501` - Model Context building is not available on this server
**Error:** `504` - The build timed out

---

#### GET /api/v1/vessels/{id}/cleanup

Read-only inventory summary of the vessel's docks, orphaned worktrees, and Armada-managed local branches (`armada/`
prefix): `VesselId`, `VesselName`, `ScannedUtc`, `ResourceCount`, `SafeCount`, `InUseCount`, `UnknownCount`,
`SafeMeasuredBytes`, and `SafeUnmeasuredCount`. The resources are not embedded: page them with
`GET /api/v1/vessels/{id}/cleanup/resources`. Nothing is deleted.

**Permission:** Authenticated (tenant/user-scoped; `404` when the vessel is not visible)

#### GET /api/v1/vessels/{id}/cleanup/resources

One page of the cleanup inventory: docks (oldest first, read from the database in bounded pages), then each
repository's orphaned worktrees and managed branches, each classified `Safe`, `InUse`, or `Unknown` with a reason, the
owning mission, voyage, and dock, and a measured size when available. The inventory comes from git and the file system on
the owning host (the Admiral or a Harbor), which have no paging of their own, so it is classified as a whole on every
request and the page is cut from it; `TotalRecords` is exact. `POST /api/v1/vessels/{id}/cleanup/resources/enumerate`
takes the `EnumerationQuery` in the body (querystring values override it).

**Permission:** Authenticated

- Query: `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`, `status` (`Safe`, `InUse`, or `Unknown`; any other
  value is `400`)
- Response: `200 OK` - `EnumerationResult<VesselCleanupResource>`

#### POST /api/v1/vessels/{id}/cleanup

Remove the selected resources (`Keys` from the resources page). Each key is re-inventoried immediately before removal
and removed only if it is still `Safe`. `Keys` holds at most 1000 entries; more is `400` with `Data.Code`
`CollectionLimitExceeded` and nothing is removed. Returns per-item `Results` (one per distinct key), `Deleted`, `Skipped`,
`Failed`, and the refreshed `Inventory` summary.

**Permission:** TenantAdmin

---

### Vessel Import

Bulk onboarding of existing local repositories happens in two steps. **Discover** scans directories on the Admiral host and saves the result as an import batch (status `Discovered`); it creates no vessels. **Import** then creates vessels for the candidates the operator kept. Batches persist, so a review screen survives a reload, and they form the import history.

Every vessel created by an import gets `RepoUrl` set to the repository's `origin` URL (or the local path when there is no origin), `WorkingDirectory` set to the discovered path, and **`LocalPath` left unset**, so deleting the vessel never deletes the operator's checkout.

**Permissions.** Browse, discover, and import require **TenantAdmin** because they read the Admiral host filesystem. Batch history reads require authentication. All batches are scoped to the caller's tenant; another tenant's batch ID returns `404`.

**Allowed roots.** Every browsed or discovered path must lie inside `Import.AllowedRoots` after full normalization (`.`/`..` collapsed, `~` expanded, symbolic links resolved), so `../` cannot escape. When `Import.AllowedRoots` is empty, paths are limited to the user profile directory of the account running the Admiral. A path outside the allowed roots returns `403` with `Data.Code = "PathNotAllowed"`.

**Settings** (`Import` in `GET/PUT /api/v1/settings`, applied live):

| Field | Default | Range | Description |
|---|---|---|---|
| `AllowedRoots` | `[]` | none | Roots that browse and discover are limited to. Empty means the user profile directory. |
| `MaxDepth` | `6` | 1-16 | Directory levels below a scan root that discovery searches. |
| `ExcludedDirectoryNames` | `bin`, `obj`, `node_modules`, `dist`, `.git`, `.vs`, `packages`, `TestResults`, `.armada`, `target`, `venv`, `.venv`, `__pycache__` | none | Names never descended into. Names starting with `.` are always skipped. |
| `InlineBatchLimit` | `25` | 1-500 | Largest selection imported inside the request; larger selections run as a background job. |
| `CategorizationTimeoutMinutes` | `20` | 1-240 | Longest a captain may spend recommending fleets for an import before its process is stopped and the categorization fails. |

**Discovery rules.**

- A directory is a repository when it contains a `.git` **directory**. Discovery never descends into a repository, so nested repositories and submodules are not reported separately.
- A directory whose `.git` entry is a **file** is a worktree or submodule and is reported with status `Worktree` (not preselected).
- Armada's own `ReposDirectory`, `DocksDirectory`, and `DataDirectory` are reported as `ArmadaManaged` and never scanned.
- Symbolic links are not followed. Duplicate paths are removed case-insensitively on Windows and macOS and case-sensitively on Linux, and paths are reported with their on-disk casing.
- Discovery stops at 1,000 candidates (the request limit, so a batch's items and every import built from them stay bounded) and reports `Truncated: true` with a `CandidateLimitReached` hint. One request holds at most 1,000 `Directories` and `Roots` together; more is `400` with `Data.Code` `CollectionLimitExceeded` (`Field` `Paths`). An import request's `Paths` and a fleet-recommendations apply request's `Fleets` and each fleet's `VesselIds` hold at most 1,000 entries (same error).
- The remote is `git remote get-url origin`. The default branch is `git symbolic-ref --short refs/remotes/origin/HEAD` (without `origin/`), then the current branch, then `main`.
- A candidate whose path matches an existing vessel's `WorkingDirectory`, or whose normalized remote matches an existing vessel's `RepoUrl` (scheme, credentials, port, host case, trailing `/` and `.git` ignored, so HTTPS and SSH forms match), gets status `AlreadyOnboarded` and `ExistingVesselId`.
- `ProposedName` is the folder name, made unique within the tenant (and the batch) with `-2`, `-3`, ... suffixes. An `AlreadyOnboarded` candidate shows the existing vessel's name.

**Candidate statuses (`CandidateStatus`):** `New`, `AlreadyOnboarded`, `Worktree`, `ArmadaManaged`, `NotFound` (the path does not exist on the Admiral host), `NotGit` (exists but contains no repository within the depth), `AccessDenied` (the input directory could not be read).

**Item outcomes (`Outcome`) with `OutcomeReason` codes:**

| Outcome | OutcomeReason | Meaning |
|---|---|---|
| `Pending` | null, or `Cancelled` | Not processed yet, or the background job was cancelled first |
| `Created` | null | A vessel was created; `VesselId` is set |
| `SkippedExisting` | `VesselAlreadyExists` | A matching vessel already exists; `ExistingVesselId` is set |
| `SkippedNotSelected` | `NotSelected` | The candidate was not in `Paths` |
| `Failed` | `NotImportable`, `PathMissing`, `CreateFailed` | The candidate's status cannot be imported, the directory disappeared, or vessel creation failed (`OutcomeMessage` has details) |

**Batch statuses:** `Discovering` (background discovery is running), `Discovered`, `Importing`, `Completed`, `CompletedWithFailures`, `Failed` (discovery or the import as a whole failed, or a background job was cancelled; `ErrorMessage` says why).

**Background work.** Discovery runs inside the request unless `RunInBackground` is `true`; larger imports always run as a job. Each background step is a [job](#jobs) with its own `Kind`: `VesselDiscovery`, `VesselImport`, and `FleetCategorization`. Cancel any of them with `POST /api/v1/jobs/{id}/cancel`. If the Admiral restarts while discovery, a background import, or categorization is running, the batch is marked `Failed` (categorization `Failed`) at startup with an explanatory message, and its job is failed. Vessels an interrupted import already created are kept; importing the batch again finishes the rest.

**Fleet categorization.** An import can ask a captain to recommend fleets for the imported repositories (`Categorization.Enabled`). After the vessels are created, the Admiral:

1. Collects the batch's **selected** vessels: candidates that were `Created`, plus selected candidates that were `SkippedExisting` (their existing vessel).
2. Reserves the captain atomically (`Idle` to `Analyzing`). A captain that is not `Idle` is not used; the categorization fails with a clear message and can be retried.
3. Creates a scratch directory under `<DataDirectory>/fleet-categorization/<jobId>` (never a user repository) with a generated `REPOSITORIES.md`: for each vessel its ID, name, absolute path, remote URL, default branch, detected languages and top-level manifests (`*.sln`, `*.csproj`, `package.json`, `pyproject.toml`, `go.mod`, `Cargo.toml`, ...), and the first 60 lines of its README.
4. Runs the captain once on the Admiral host in that directory with the operator's instructions (default: the editable `import.fleet_categorization` prompt template under Configuration > Prompts) followed by an Admiral-owned **output contract** that is always appended, so editing the instructions cannot break parsing. The captain may read the repositories at their paths but is told to treat them as read-only.
5. Reads `fleet-recommendations.json` (`{ "fleets": [ { "name", "description", "rationale", "vesselIds": [] } ] }`), validates it, and stores the result as structured recommendations. Unknown vessel IDs and duplicate assignments are dropped with a warning (listed in the job's `ResultJson`), fleets with the same name are merged, and vessels the captain left out go into an `Uncategorized` bucket. A missing, empty, or malformed file, or one that assigns none of the vessels, fails the categorization. If the file is missing but the captain's reply contains the JSON object, the reply is used (with a warning).
6. With `ApplyAutomatically`, applies the recommendations immediately; otherwise they wait for review and [apply](#post-apiv1vesselsimportbatchesidfleet-recommendationsapply).

The run is limited by `Import.CategorizationTimeoutMinutes` and honors job cancellation; either stops the captain's process. The captain returns to `Idle` when the job ends. Captains on Harbors are not used for categorization; the captain runs on the Admiral host.

**Categorization statuses (`CategorizationStatus` on the batch):** `None` (not requested), `Pending` (requested; waiting for the import or the job to start), `Running`, `Completed` (recommendations ready to review), `Failed` (see `CategorizationError`), `Applied`.

**Error responses** carry a machine-readable `Data` object, `{"Code": "...", "Path": "..."}`, with one of these codes: `InvalidRequest` (400), `CategorizationCaptainRequired` (400; categorization enabled without a captain), `CategorizationCaptainNotFound` (400; the categorization captain is not in the caller's tenant), `HarborNotSupported` (400), `PathNotAllowed` (403), `DirectoryNotFound` (404), `BatchNotFound` (404), `BatchBusy` (409; the batch is being imported or discovered, or its fleet categorization is running).

---

#### GET /api/v1/vessels/import/browse

List one page of the browsable subdirectories of a directory on the Admiral host by name, for building a folder picker. Excluded names, names starting with `.`, and symbolic links are skipped. Without `path`, lists the allowed roots. Only the entries on the page are inspected for git state. `MaxResults`, `Skip`, `ContinuationToken`, and `TotalRecords` describe the whole directory; `Truncated` is `true` when the directory has more entries than the browse examines (5,000 by default), and `TotalRecords` then counts the examined ones.

**Permission:** TenantAdmin

**Query Parameters:**

| Parameter | Description |
|---|---|
| `path` | Optional. Directory to list, **base64url-encoded UTF-8** (`+` to `-`, `/` to `_`, padding optional). A plain, percent-encoded absolute path is also accepted. Omit to list the allowed roots. |
| `maxResults` | Optional. Most records in the page, 1 to 1000 (default 10). |
| `skip` | Optional. Records to pass over from the start (default 0) |
| `continuationToken` | Optional. Token of the last result, to read the next page; not with `skip` |

**Response:** `200 OK` - `VesselBrowseResult`

```json
{
  "Path": "/Users/alex/Code",
  "Parent": "/Users/alex",
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 2,
  "Truncated": false,
  "Entries": [
    { "Name": "api", "Path": "/Users/alex/Code/api", "IsGitRepository": true, "IsWorktree": false, "HasSubdirectories": true },
    { "Name": "experiments", "Path": "/Users/alex/Code/experiments", "IsGitRepository": false, "IsWorktree": false, "HasSubdirectories": true }
  ]
}
```

| Field | Type | Description |
|---|---|---|
| `Path` | string | The directory listed, or null when the allowed roots were listed |
| `Parent` | string | Parent directory when it is still inside an allowed root, otherwise null |
| `Entries[].Name` | string | Directory name |
| `Entries[].Path` | string | Full path |
| `Entries[].IsGitRepository` | bool | Contains a `.git` directory |
| `Entries[].IsWorktree` | bool | Contains a `.git` file (worktree or submodule) |
| `Entries[].HasSubdirectories` | bool | Has at least one browsable subdirectory |

**Errors:** `400` relative or malformed path; `401`; `403` not a tenant admin, or path outside the allowed roots (`PathNotAllowed`); `404` directory not found (`DirectoryNotFound`).

```bash
# base64url of /Users/alex/Code
curl "http://localhost:7890/api/v1/vessels/import/browse?path=L1VzZXJzL2FsZXgvQ29kZQ" \
  -H "Authorization: Bearer <token>"
```

---

#### POST /api/v1/vessels/import/discover

Scan directories and roots on the Admiral host for git repositories and persist the result as an import batch. Creates no vessels.

**Permission:** TenantAdmin

**Request Body:** `VesselDiscoveryRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Directories` | string[] | one of the two | Absolute directories. A repository becomes one candidate; any other directory is scanned like a root. `~` is expanded. |
| `Roots` | string[] | one of the two | Absolute roots to scan breadth-first. |
| `MaxDepth` | int | no | Levels below each root to search (1-16, clamped). Default `Import.MaxDepth`. |
| `HarborId` | string | no | Reserved for Harbor-side discovery; not supported yet (returns 400 `HarborNotSupported`). |
| `RunInBackground` | bool | no | Default `false`. When `true`, the request is validated (bad paths still return 400/403 immediately), the batch is created with status `Discovering`, and the scan runs as a `VesselDiscovery` job. The response is `202 Accepted` with `RunsInBackground: true`, `JobId`, the batch, and no candidates; poll `GET /api/v1/vessels/import/batches/{id}` until the status is `Discovered` (candidates are then in `Items`, hints in `Hints`) or `Failed` (`ErrorMessage`). |

At most 1,000 paths per request.

```json
{
  "Directories": ["/Users/alex/Code/api"],
  "Roots": ["/Users/alex/Code"],
  "MaxDepth": 4
}
```

**Response:** `200 OK` - `VesselImportDiscoverResponse`

```json
{
  "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
  "Batch": {
    "Id": "vib_mut1abcd_Rp7EygrpeVo",
    "TenantId": "ten_system",
    "UserId": "usr_system",
    "Status": "Discovered",
    "HarborId": null,
    "FleetId": null,
    "JobId": null,
    "RequestedPathCount": 2,
    "CandidateCount": 2,
    "CreatedCount": 0,
    "SkippedCount": 0,
    "FailedCount": 0,
    "CreatedUtc": "2026-10-04T03:54:07.034657Z",
    "LastUpdateUtc": "2026-10-04T03:54:07.034936Z",
    "CompletedUtc": null
  },
  "Candidates": [
    {
      "Id": "vii_mut1abce_xpuNadgd3wH",
      "TenantId": "ten_system",
      "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
      "Path": "/Users/alex/Code/api",
      "ProposedName": "api",
      "RemoteUrl": "git@github.com:acme/api.git",
      "DefaultBranch": "main",
      "CandidateStatus": "New",
      "ExistingVesselId": null,
      "Outcome": "Pending",
      "OutcomeReason": null,
      "OutcomeMessage": null,
      "VesselId": null,
      "CreatedUtc": "2026-10-04T03:54:07.036208Z",
      "LastUpdateUtc": "2026-10-04T03:54:07.036524Z"
    },
    {
      "Id": "vii_mut1abcf_ovNmui3k3aq",
      "TenantId": "ten_system",
      "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
      "Path": "/Users/alex/Code/api-feature",
      "ProposedName": "api-feature",
      "RemoteUrl": "git@github.com:acme/api.git",
      "DefaultBranch": "feature/x",
      "CandidateStatus": "Worktree",
      "ExistingVesselId": null,
      "Outcome": "Pending",
      "OutcomeReason": null,
      "OutcomeMessage": null,
      "VesselId": null,
      "CreatedUtc": "2026-10-04T03:54:07.036292Z",
      "LastUpdateUtc": "2026-10-04T03:54:07.036531Z"
    }
  ],
  "Truncated": false,
  "Hints": []
}
```

**Response (background):** `202 Accepted` - `VesselImportDiscoverResponse` with `"RunsInBackground": true`, `"JobId": "job_..."`, `"Batch": { "Status": "Discovering", "DiscoveryJobId": "job_...", ... }`, and an empty `Candidates` list.

`Hints` is a list of `{"Code", "Message"}`. Codes: `PathNotVisibleToAdmiral` (every requested path is `NotFound`; typical for a containerized Admiral that cannot see the host directories, so mount them or use a Harbor) and `CandidateLimitReached`.

**Errors:** `400` no paths, too many paths, relative path, or `HarborId` set; `401`; `403` not a tenant admin, or a path outside the allowed roots (`PathNotAllowed`).

```bash
curl -X POST http://localhost:7890/api/v1/vessels/import/discover \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Roots": ["/Users/alex/Code"]}'
```

---

#### POST /api/v1/vessels/import

Create vessels for the selected candidates of a discovered batch. Selections at or below `Import.InlineBatchLimit` run inside the request; larger selections run as a background [job](#jobs) and the response returns immediately.

Import is idempotent: a selected path that already has a vessel (by working directory or remote) is recorded as `SkippedExisting`, so re-running an import never creates duplicates. Unselected candidates are recorded as `SkippedNotSelected` (or `SkippedExisting` when already onboarded). A selected `Worktree` candidate is imported; selected `NotFound`, `NotGit`, `AccessDenied`, and `ArmadaManaged` candidates fail with `NotImportable`. Names are re-checked at import time and suffixed again if another vessel took the proposed name in the meantime.

**Permission:** TenantAdmin

**Request Body:** `VesselImportRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `BatchId` | string | yes | Batch ID (`vib_` prefix) from discover |
| `Paths` | string[] | yes | Candidate paths to import, exactly as returned in `Candidates[].Path`. Must not be empty; every path must belong to the batch. |
| `FleetId` | string | no | Fleet (`flt_` prefix) to assign the vessels to; must exist in the tenant |
| `Defaults.DefaultPipelineId` | string | no | Default pipeline (`ppl_` prefix) for the vessels |
| `Defaults.LandingMode` | string | no | `LocalMerge`, `MergeAndPush`, `PullRequest`, `MergeQueue`, or `None` |
| `Categorization.Enabled` | bool | no | Default `false`. When `true`, a `FleetCategorization` job starts after the vessels exist (see Fleet categorization above). |
| `Categorization.CaptainId` | string | when enabled | Captain (`cpt_` prefix) that recommends fleets. Must exist in the caller's tenant (`400 InvalidRequest` otherwise); it must be `Idle` when the job starts. |
| `Categorization.Prompt` | string | no | Instructions for the captain (max 32,768 characters). Omit or leave empty to use the `import.fleet_categorization` prompt template. The output contract is always appended. |
| `Categorization.ApplyAutomatically` | bool | no | Default `false`. Apply the recommendations as soon as the captain finishes. |

The request is rejected with `409 BatchBusy` while the batch is `Discovering` or its categorization is `Pending`/`Running`. Categorization is validated before any vessel is created.

```json
{
  "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
  "Paths": ["/Users/alex/Code/api"],
  "FleetId": "flt_abc123",
  "Defaults": { "DefaultPipelineId": null, "LandingMode": "PullRequest" },
  "Categorization": { "Enabled": true, "CaptainId": "cpt_mut1c000_Ab12Cd34Ef5", "Prompt": null, "ApplyAutomatically": false }
}
```

**Response (inline):** `200 OK` - `VesselImportResponse`

```json
{
  "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
  "JobId": null,
  "RunsInBackground": false,
  "Batch": { "Id": "vib_mut1abcd_Rp7EygrpeVo", "Status": "Completed", "FleetId": "flt_abc123", "CreatedCount": 1, "SkippedCount": 1, "FailedCount": 0, "CompletedUtc": "2026-10-04T03:55:10.120000Z", "...": "..." },
  "Items": [
    { "Id": "vii_mut1abce_xpuNadgd3wH", "Path": "/Users/alex/Code/api", "CandidateStatus": "New", "Outcome": "Created", "OutcomeReason": null, "VesselId": "vsl_mut1b000_Q2w3e4r5t6y", "...": "..." },
    { "Id": "vii_mut1abcf_ovNmui3k3aq", "Path": "/Users/alex/Code/api-feature", "CandidateStatus": "Worktree", "Outcome": "SkippedNotSelected", "OutcomeReason": "NotSelected", "...": "..." }
  ]
}
```

When categorization was requested, `Batch.CategorizationStatus` is `Pending` and `Batch.CategorizationJobId` is set once its job is enqueued (inline imports return with the job already queued).

**Response (background):** `202 Accepted` - `VesselImportResponse` with `RunsInBackground: true`, `JobId`, the batch in status `Importing`, and no items. Poll the batch until it leaves `Importing` (and, when categorization was requested, until `CategorizationStatus` is `Completed`, `Failed`, or `Applied`).

**Errors:** `400` missing `BatchId` or `Paths`, a path not in the batch, unknown fleet, or a categorization without a valid captain; `401`; `403`; `404` batch not found; `409` batch busy.

---

#### POST /api/v1/vessels/import/batches/enumerate

Paged import history for the caller's tenant, newest first by default. Honors `MaxResults`, `Skip`, `ContinuationToken`, `Order`, `CreatedAfter`, `CreatedBefore`, and `Status` (a batch status name).

**Permission:** Authenticated

**Response:** `200 OK` - `EnumerationResult<VesselImportBatch>`

---

#### GET /api/v1/vessels/import/batches/{id}

An import batch with all of its items, discovery hints rebuilt from the batch, and the fleet recommendations of its latest categorization run.

**Permission:** Authenticated

**Response:** `200 OK` - `VesselImportBatchDetail`

```json
{
  "Batch": {
    "Id": "vib_mut1abcd_Rp7EygrpeVo",
    "Status": "Completed",
    "DiscoveryJobId": "job_mut1a000_Zx9Yw8Vu7Ts",
    "Truncated": false,
    "ErrorMessage": null,
    "CategorizationStatus": "Completed",
    "CategorizationCaptainId": "cpt_mut1c000_Ab12Cd34Ef5",
    "CategorizationJobId": "job_mut1d000_Gh56Ij78Kl9",
    "CategorizationPrompt": "Look at all of the repositories listed in REPOSITORIES.md ...",
    "CategorizationApplyAutomatically": false,
    "CategorizationError": null,
    "CategorizationStartedUtc": "2026-10-04T04:01:02.000000Z",
    "CategorizationCompletedUtc": "2026-10-04T04:03:40.000000Z",
    "...": "..."
  },
  "Items": [ { "Path": "/Users/alex/Code/api", "Selected": true, "Outcome": "Created", "VesselId": "vsl_mut1b000_Q2w3e4r5t6y", "...": "..." } ],
  "Hints": [],
  "FleetRecommendations": [
    {
      "Id": "vfr_mut1e000_Mn01Op23Qr4",
      "TenantId": "ten_system",
      "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
      "Name": "Payments Platform",
      "Description": "Services that move money.",
      "Rationale": "Both repositories implement the card-payment flow and share a ledger.",
      "SortOrder": 0,
      "AppliedFleetId": null,
      "VesselIds": ["vsl_mut1b000_Q2w3e4r5t6y", "vsl_mut1b001_Uv45Wx67Yz8"],
      "CreatedUtc": "2026-10-04T04:03:40.000000Z",
      "LastUpdateUtc": "2026-10-04T04:03:40.000000Z"
    }
  ]
}
```

**Errors:** `401`; `404` batch not found in the caller's tenant.

---

#### GET /api/v1/vessels/import/categorization/default-prompt

The default categorization instructions: the current text of the `import.fleet_categorization` prompt template (as edited under Configuration > Prompts), plus the run time limit. The dashboard pre-fills its prompt box from this.

**Permission:** TenantAdmin

**Response:** `200 OK` - `FleetCategorizationDefaultPrompt`

```json
{ "TemplateName": "import.fleet_categorization", "Prompt": "Look at all of the repositories listed in REPOSITORIES.md, ...", "TimeoutMinutes": 20 }
```

---

#### POST /api/v1/vessels/import/batches/{id}/categorize

Run, or retry, fleet categorization for a batch whose import finished (`Completed` or `CompletedWithFailures`). Fields omitted from the body reuse the batch's previous captain, prompt, and auto-apply choice, so an empty body retries the last run. Replaces earlier recommendations of the batch.

**Permission:** TenantAdmin

**Request Body:** optional `VesselImportCategorizationRequest` (`CaptainId`, `Prompt`, `ApplyAutomatically`; `Enabled` is implied).

**Response:** `202 Accepted` - the `VesselImportBatch` with `CategorizationStatus: "Pending"` and the new `CategorizationJobId`.

**Errors:** `400` no captain known, or the captain does not exist in the tenant; `401`; `403`; `404` batch not found; `409` the import has not finished or categorization is already running.

```bash
curl -X POST http://localhost:7890/api/v1/vessels/import/batches/vib_mut1abcd_Rp7EygrpeVo/categorize \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d '{}'
```

---

#### POST /api/v1/vessels/import/batches/{id}/fleet-recommendations/apply

Apply fleet recommendations, possibly edited by the operator. For each fleet with vessels, an existing tenant fleet with the same name (case-insensitive, trimmed) is reused; otherwise a fleet is created with the given description. Each listed vessel's `FleetId` is set to its fleet. The applied list replaces the batch's stored recommendations (with `AppliedFleetId` set), and the batch's `CategorizationStatus` becomes `Applied`. A fleet named `Uncategorized` is never created; its vessels keep their current fleet. Applying again later is allowed.

**Permission:** TenantAdmin

**Request Body:** `FleetRecommendationApplyRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Fleets[].Name` | string | yes, for fleets with vessels | Fleet name (max 256 characters) |
| `Fleets[].Description` | string | no | Description for a newly created fleet (ignored when an existing fleet is reused) |
| `Fleets[].VesselIds` | string[] | yes | Vessels to assign. Every vessel must belong to the batch (a selected candidate that was created or already existed) and may appear in only one fleet. Fleets with no vessels are skipped. |

```json
{
  "Fleets": [
    { "Name": "Payments Platform", "Description": "Services that move money.", "VesselIds": ["vsl_mut1b000_Q2w3e4r5t6y", "vsl_mut1b001_Uv45Wx67Yz8"] },
    { "Name": "Developer Tooling", "Description": null, "VesselIds": ["vsl_mut1b002_Ab98Cd76Ef5"] }
  ]
}
```

**Response:** `200 OK` - `FleetRecommendationApplyResult`

```json
{
  "BatchId": "vib_mut1abcd_Rp7EygrpeVo",
  "Fleets": [ { "Id": "flt_abc123", "Name": "Payments Platform", "...": "..." }, { "Id": "flt_mut1f000_St12Uv34Wx5", "Name": "Developer Tooling", "...": "..." } ],
  "CreatedFleetIds": ["flt_mut1f000_St12Uv34Wx5"],
  "Assignments": [
    { "VesselId": "vsl_mut1b000_Q2w3e4r5t6y", "VesselName": "api", "FleetId": "flt_abc123", "FleetName": "Payments Platform", "PreviousFleetId": null }
  ],
  "Batch": { "Id": "vib_mut1abcd_Rp7EygrpeVo", "CategorizationStatus": "Applied", "...": "..." }
}
```

**Errors:** `400` a fleet without a name, a vessel listed twice, or a vessel that is not part of the batch; `401`; `403` not a tenant admin; `404` batch not found in the caller's tenant; `409` discovery, the import, or categorization is still running.

### Vessel Health

Vessel health grades every vessel against a fixed set of criteria (git divergence, working tree, branches, commit recency, dependencies, vulnerabilities, test infrastructure, continuous integration, Armada readiness, and recent mission outcomes) and stores one current row per vessel plus one finding per criterion. The status columns on the row are *effective* values: manual overrides are already applied, so the list, detail, and summary endpoints always agree. Findings keep the *raw* evaluated status. See [VESSEL_HEALTH.md](VESSEL_HEALTH.md) for what each criterion measures and how it is graded.

All vessel health routes are scoped to the caller's tenant, which comes from the authentication context and never from the request body. A vessel in another tenant returns `404`. Like every other Armada route, responses are serialized with PascalCase property names, enum values as strings, and null-valued properties omitted (the dashboard client camelizes keys).

#### POST /api/v1/vessel-health/enumerate

Filtered, sorted, paged health rows. Permission: Authenticated. Filtering, sorting, and paging run in SQL against indexed columns. Every active vessel in the tenant is a candidate row, including vessels that have never been evaluated; those rows have no `Id`, `Unknown` statuses, and no measurements, so they match an `Unknown` status filter.

**Request body** (`VesselHealthEnumerateRequest`, every field optional; an empty body uses the defaults):

| Field | Type | Default | Notes |
|-------|------|---------|-------|
| `MaxResults` | int | 25 | Clamped to 1..1000 |
| `Skip`, `ContinuationToken` | | | See [Pagination](#pagination) |
| `SortBy` | string | `VesselName` | One of `VesselName`, `FleetName`, `OverallStatus`, `Divergence` (ahead + behind), `AheadOfDefault`, `BehindDefault`, `IsDirty`, `BranchCount`, `StaleBranchCount`, `OutdatedCount`, `OutdatedMajorCount`, `VulnerableCount`, `DependencyStatus`, `TestInfraStatus`, `CiStatus`, `LastCommitUtc`, `EvaluatedUtc` |
| `SortDescending` | bool | false | Status columns sort by rank (Fail, Warn, Pass, then Unknown and NotApplicable); nulls always sort last; ties break on vessel name then id |
| `NameContains` | string | null | Case-insensitive substring of the vessel name |
| `FleetId` | string | null | Exact fleet id |
| `PrimaryLanguage` | string | null | Case-insensitive exact match, for example `CSharp` |
| `CurrentBranchContains` | string | null | Case-insensitive substring |
| `OverallStatus` | string[] | `[]` | Any of `Pass`, `Warn`, `Fail`, `NotApplicable`, `Unknown` |
| `DependencyStatus` | string[] | `[]` | Same values |
| `TestInfraStatus` | string[] | `[]` | Same values |
| `IsDirty` | bool | null | |
| `HasCiConfig` | bool | null | |
| `Divergence` | string | null | `Ahead` (ahead, not behind), `Behind` (behind, not ahead), `Diverged` (both), `Even` (neither; evaluated vessels only) |
| `MinBranchCount` / `MaxBranchCount` | int | null | Inclusive |
| `LastCommitAfterUtc` / `LastCommitBeforeUtc` | datetime | null | Exclusive |
| `IncludeInactive` | bool | false | Include inactive vessels |

```json
{ "MaxResults": 25, "SortBy": "OverallStatus", "SortDescending": true, "OverallStatus": ["Fail", "Warn"], "FleetId": "flt_..." }
```

**Response** `200`: the standard [paginated response shape](#paginated-response-shape) (`EnumerationResult<VesselHealth>`). Vessel health uses the same envelope as every other Armada enumeration, so existing dashboard tables can consume it without a new adapter:

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 2,
  "Objects": [
    {
      "Id": "vhl_...",
      "TenantId": "ten_system",
      "VesselId": "vsl_...",
      "OverallStatus": "Fail",
      "EvaluatedUtc": "2026-10-04T04:31:02.83Z",
      "EvaluationDurationMs": 11661,
      "EvaluatedPath": "/Users/me/code/app",
      "CurrentBranch": "main",
      "IsDirty": true,
      "UntrackedCount": 3,
      "AheadOfDefault": 0,
      "BehindDefault": 4,
      "AheadOfUpstream": 0,
      "BehindUpstream": 4,
      "LastCommitUtc": "2026-09-30T18:02:11Z",
      "BranchCount": 5,
      "StaleBranchCount": 1,
      "ArmadaBranchCount": 0,
      "PrimaryLanguage": "CSharp",
      "ProjectCount": 12,
      "OutdatedCount": 23,
      "OutdatedMajorCount": 5,
      "VulnerableCount": 3,
      "MaxVulnerabilitySeverity": "High",
      "DependencyStatus": "Fail",
      "VulnerabilityStatus": "Fail",
      "TestInfraStatus": "Warn",
      "CiStatus": "Pass",
      "DivergenceStatus": "Warn",
      "WorkingTreeStatus": "Fail",
      "BranchStatus": "Pass",
      "ReadinessStatus": "Warn",
      "MissionOutcomeStatus": "Pass",
      "LastCheckRunStatus": "Passed",
      "HasCiConfig": true,
      "HasLicense": true,
      "HasReadme": true,
      "ReadinessErrorCount": 0,
      "RecentMissionFailureCount": 0,
      "ManifestHash": "5f2c...",
      "DependenciesEvaluatedUtc": "2026-10-04T04:31:02.83Z",
      "CreatedUtc": "2026-10-04T04:31:02.83Z",
      "LastUpdateUtc": "2026-10-04T04:31:02.83Z",
      "VesselName": "app",
      "FleetId": "flt_...",
      "FleetName": "Default"
    },
    {
      "TenantId": "ten_system",
      "VesselId": "vsl_...",
      "OverallStatus": "Unknown",
      "MaxVulnerabilitySeverity": "None",
      "DependencyStatus": "Unknown",
      "VulnerabilityStatus": "Unknown",
      "TestInfraStatus": "Unknown",
      "CiStatus": "Unknown",
      "DivergenceStatus": "Unknown",
      "WorkingTreeStatus": "Unknown",
      "BranchStatus": "Unknown",
      "ReadinessStatus": "Unknown",
      "MissionOutcomeStatus": "Unknown",
      "VesselName": "never-evaluated"
    }
  ],
  "TotalMs": 3.66
}
```

Notes on the row:

- `ErrorCode` appears only when the evaluation itself could not reach a repository; its only value today is `RepositoryUnavailable`.
- `LastCheckRunStatus` is the status of the latest completed test check run (`Passed`, `Failed`, or `Canceled`), or absent.
- `ManifestHash` and `DependenciesEvaluatedUtc` describe when dependency and vulnerability checks last ran. `DependenciesEvaluatedUtc` is absent after a dependency tool failure so the next evaluation retries.
- There is no status column for `CommitRecency` (it is informational); use `LastCommitUtc`.

Errors: `400` when the body is not valid JSON or contains an unknown enum value.

#### GET /api/v1/vessel-health/summary

KPI counts for the caller's tenant, based on effective statuses, over active vessels only. Permission: Authenticated.

```json
{
  "TotalVessels": 42,
  "Pass": 20,
  "Warn": 9,
  "Fail": 6,
  "Unknown": 2,
  "NotApplicable": 0,
  "NotEvaluated": 5,
  "OutdatedMajorVessels": 7,
  "HighOrCriticalVulnerabilityVessels": 3
}
```

`Pass + Warn + Fail + Unknown + NotApplicable + NotEvaluated = TotalVessels`. `OutdatedMajorVessels` counts vessels with `OutdatedMajorCount > 0`; `HighOrCriticalVulnerabilityVessels` counts vessels whose `MaxVulnerabilitySeverity` is `High` or `Critical`.

#### GET /api/v1/vessels/{id}/health

The vessel's row, raw findings, the number of outdated or vulnerable dependencies (`DependencyCount`), and overrides. Permission: Authenticated. Returns `404` when the vessel does not exist in the caller's tenant. For a vessel that has never been evaluated, `Health` has no `Id`, carries `VesselName`, `FleetId`, and `FleetName`, and the lists are empty. The dependency rows are not embedded: page them with [`GET /api/v1/vessels/{id}/health/dependencies`](#get-apiv1vesselsidhealthdependencies). The override `PUT` and `DELETE` routes return the same shape.

```json
{
  "Health": { "Id": "vhl_...", "VesselId": "vsl_...", "OverallStatus": "Fail", "...": "same fields as an enumerate row" },
  "Findings": [
    {
      "Id": "vhf_...",
      "TenantId": "ten_system",
      "VesselId": "vsl_...",
      "Criterion": "Dependencies",
      "Status": "Fail",
      "DetailCode": "OutdatedPackages",
      "ValueA": 23,
      "ValueB": 5,
      "EvaluatedUtc": "2026-10-04T04:31:02.83Z",
      "CreatedUtc": "2026-10-04T04:31:02.83Z",
      "LastUpdateUtc": "2026-10-04T04:31:02.83Z"
    }
  ],
  "DependencyCount": 1,
  "Overrides": [
    {
      "Id": "vho_...",
      "TenantId": "ten_system",
      "VesselId": "vsl_...",
      "UserId": "usr_...",
      "Criterion": "Dependencies",
      "Status": "Pass",
      "Note": "Pinned on purpose until the v13 migration",
      "CreatedUtc": "...",
      "LastUpdateUtc": "..."
    }
  ]
}
```

`Findings` hold one entry per criterion (`GitDivergence`, `WorkingTree`, `Branches`, `CommitRecency`, `Dependencies`, `Vulnerabilities`, `TestInfrastructure`, `ContinuousIntegration`, `ArmadaReadiness`, `MissionOutcomes`); there is no `Overall` finding. `Ecosystem` is `NuGet` or `npm`; `ProjectPath` is repository-relative (the project file for NuGet, the `package.json` for npm). `Drift` is `None`, `Patch`, `Minor`, or `Major`; `Severity` is `None`, `Low`, `Moderate`, `High`, or `Critical`. A dependency that is both outdated and vulnerable appears once with both sets of fields. For npm vulnerabilities, `CurrentVersion` holds the vulnerable range reported by `npm audit` and `AdvisoryUrl` is absent.

#### GET /api/v1/vessels/{id}/health/dependencies

One page of the vessel's outdated or vulnerable dependency rows from its last evaluation, cut in the database and ordered by ecosystem, package name, project path, then id (the query's `order` is not used). Permission: Authenticated (tenant-scoped; `404` when the vessel is not visible). Querystring: `maxResults` (1 to 1000, default 10; out-of-range values are normalized), `skip`, `continuationToken`. `POST /api/v1/vessels/{id}/health/dependencies/enumerate` takes the same `EnumerationQuery` in the body (querystring values override it; a malformed body is `400`). MCP twin: `list_vessel_dependencies`.

```json
{
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Id": "vdp_...",
      "TenantId": "ten_system",
      "VesselId": "vsl_...",
      "Ecosystem": "NuGet",
      "ProjectPath": "src/App/App.csproj",
      "PackageName": "Newtonsoft.Json",
      "CurrentVersion": "12.0.1",
      "LatestVersion": "13.0.4",
      "Drift": "Major",
      "IsVulnerable": true,
      "Severity": "High",
      "AdvisoryUrl": "https://github.com/advisories/GHSA-5crp-9r3c-p9vr",
      "CreatedUtc": "...",
      "LastUpdateUtc": "..."
    }
  ]
}
```

#### POST /api/v1/vessel-health/evaluate

Starts a background evaluation job. Permission: TenantAdmin.

```json
{ "VesselIds": ["vsl_..."], "FleetId": null, "Force": true }
```

| Field | Notes |
|-------|-------|
| `VesselIds` | Evaluate exactly these vessels (inactive ones included). Each must exist in the tenant, otherwise `404` |
| `FleetId` | When `VesselIds` is empty: evaluate the fleet's active vessels. Unknown fleet returns `404` |
| `Force` | Run dependency and vulnerability checks even when fresh. Absent or null means `true` for manual evaluation; scheduled evaluations never force |

With an empty body every active vessel in the tenant is evaluated. Only one evaluation job runs per tenant at a time.

**Response** `202` (started) or `409` (an evaluation is already running; nothing was started). Both use the same shape:

```json
{ "JobId": "job_...", "AlreadyRunning": false, "VesselCount": 12 }
```

```json
{ "JobId": "job_...", "AlreadyRunning": true, "VesselCount": 0 }
```

The job is an ordinary [job](#jobs) with `Kind = "Report"` and `Name = "Vessel health evaluation"`. Poll `GET /api/v1/jobs/{JobId}` for `Status` (`Queued`, `Running`, `Succeeded`, `Failed`, `Cancelled`) and `Progress` (0..100, updated after each vessel). Cancel with `POST /api/v1/jobs/{JobId}/cancel`; remaining vessels are skipped within a few seconds. When the job finishes, `ResultJson` holds a camelCase summary:

```json
{ "requested": 12, "evaluated": 11, "failed": 1, "force": true, "scheduled": false }
```

Per-vessel failures are isolated: one vessel failing does not fail the job.

#### PUT /api/v1/vessels/{id}/health/overrides/{criterion}

Sets a manual status for one criterion, or for `Overall`, and immediately recomputes the vessel's effective status columns from its stored findings (no re-evaluation). Permission: TenantAdmin. `{criterion}` is a criterion name, matched case-insensitively: `GitDivergence`, `WorkingTree`, `Branches`, `CommitRecency`, `Dependencies`, `Vulnerabilities`, `TestInfrastructure`, `ContinuousIntegration`, `ArmadaReadiness`, `MissionOutcomes`, or `Overall`. Numeric values are rejected.

```json
{ "Status": "Pass", "Note": "Pinned on purpose until the v13 migration" }
```

`Status` is required (`Pass`, `Warn`, `Fail`, `NotApplicable`, `Unknown`). `Note` is optional, trimmed, and truncated to 4000 characters. Setting an override again replaces it. An override on a vessel that has never been evaluated is stored and applied at its first evaluation.

**Response** `200`: the same body as `GET /api/v1/vessels/{id}/health`. Errors: `400` for an unknown criterion, a missing or invalid status, or invalid JSON; `404` when the vessel is not in the tenant.

#### DELETE /api/v1/vessels/{id}/health/overrides/{criterion}

Removes the override for one criterion and recomputes the effective statuses. Permission: TenantAdmin. **Response** `200`: the same body as `GET /api/v1/vessels/{id}/health`. Deleting an override that does not exist is not an error. Errors: `400` for an unknown criterion; `404` when the vessel is not in the tenant.

#### Vessel health detail codes

Findings carry a stable `DetailCode` plus two integers, `ValueA` and `ValueB`, so clients can render localized text such as "23 outdated packages (5 major)". Values not listed are absent (null).

| DetailCode | Criterion | Status | ValueA | ValueB |
|------------|-----------|--------|--------|--------|
| `EvaluationError` | any | Unknown | | |
| `RepositoryUnavailable` | any criterion that needs a repository | Unknown | | |
| `BareRepository` | WorkingTree, TestInfrastructure, Dependencies, Vulnerabilities | NotApplicable | | |
| `NotApplicable` | any | NotApplicable | | |
| `Even` | GitDivergence | Pass | commits ahead (0) | commits behind (0) |
| `Ahead` | GitDivergence | Pass | commits ahead | commits behind (0) |
| `Behind` | GitDivergence | Warn or Fail | commits ahead (0) | commits behind |
| `Diverged` | GitDivergence | Fail | commits ahead of default | commits behind default |
| `FetchFailed` | GitDivergence | Unknown | | |
| `DefaultBranchMissing` | GitDivergence | Unknown | | |
| `NoCommits` | GitDivergence, CommitRecency | Unknown | | |
| `Clean` | WorkingTree | Pass | modified tracked files (0) | untracked files (0) |
| `UntrackedOnly` | WorkingTree | Warn | modified tracked files (0) | untracked files |
| `Modified` | WorkingTree | Fail | modified tracked files | untracked files |
| `BranchesOk` | Branches | Pass | stale branches | armada/* branches (0) |
| `StaleBranches` | Branches | Warn or Fail | stale branches | armada/* branches |
| `ArmadaBranches` | Branches | Warn | stale branches | armada/* branches |
| `LastCommitAge` | CommitRecency | Pass | whole days since the last commit | |
| `NoOutdatedPackages` | Dependencies | Pass | 0 | 0 |
| `OutdatedPackages` | Dependencies | Warn or Fail | distinct outdated packages | distinct packages with major drift |
| `NoVulnerabilities` | Vulnerabilities | Pass | 0 | 0 |
| `VulnerablePackages` | Vulnerabilities | Warn or Fail | distinct vulnerable packages | highest severity rank (1 Low, 2 Moderate, 3 High, 4 Critical) |
| `NoPackageManifests` | Dependencies, Vulnerabilities | NotApplicable | | |
| `ToolMissing` | Dependencies, Vulnerabilities | Unknown | | |
| `RestoreRequired` | Dependencies, Vulnerabilities | Unknown | | |
| `Timeout` | Dependencies, Vulnerabilities | Unknown | timeout in seconds | |
| `ParseError` | Dependencies, Vulnerabilities | Unknown | | |
| `ToolFailed` | Dependencies, Vulnerabilities | Unknown | exit code (when known) | |
| `TestsPassing` | TestInfrastructure | Pass | test indicators found | |
| `NoTestRun` | TestInfrastructure | Warn | test indicators found | |
| `LastTestRunFailed` | TestInfrastructure | Warn | test indicators found | |
| `NoTestsFound` | TestInfrastructure | Fail | recognized projects | |
| `NoRecognizedProject` | TestInfrastructure | NotApplicable | | |
| `CiConfigured` | ContinuousIntegration | Pass | CI configuration files | |
| `NoCiConfig` | ContinuousIntegration | Fail | 0 | |
| `ReadinessOk` | ArmadaReadiness | Pass | errors (0) | warnings (0) |
| `ReadinessWarnings` | ArmadaReadiness | Warn | errors (0) | warnings |
| `ReadinessErrors` | ArmadaReadiness | Fail | errors | warnings |
| `NoRecentFailures` | MissionOutcomes | Pass | failures (0) | window in days |
| `RecentFailures` | MissionOutcomes | Pass, Warn, or Fail | failed and landing-failed missions | window in days |

`RecentFailures` grades Pass only when the failure count is below `Thresholds.MissionFailureWarn` (possible when that threshold is raised above 1).

---

### Voyages

A voyage is a batch of related missions tracked together.

#### Per-run approvals

Dispatch and Apply Fleet Action offer **Approve all** and, when you ask for a limit, an approval countdown (10–3600 seconds, initially 600) with a default answer (**Deny** initially, or **Approve**). The dashboard sends nothing until you choose one of them: a mission review then waits for `ReviewTimeoutMinutes`, and its work is kept. These cover tool permissions and human mission reviews. Automated checks, endpoint tool restrictions, tenant boundaries, landing modes, merge policies, and deployment approvals continue to apply.

Pass this optional object as `ApprovalOptions` in `POST /api/v1/voyages`, or as `Overrides.ApprovalOptions` when starting a saved/ad hoc fleet action:

```json
{
  "ApproveAll": false,
  "TimeoutSeconds": 600,
  "TimeoutDecision": "Deny"
}
```

`ApproveAll: true` takes precedence over every command policy and rule for that run and skips human mission review gates. It does not mutate saved captains, vessels, pipelines, or actions. The snapshot is persisted before the first mission is assigned and applies to pipeline stages, fan-out, retries, and rework in the same voyage. Fleet action targets inherit the run snapshot. Command actions already execute their configured commands without captain approval prompts; these choices govern Mission actions.

Only global/tenant administrators using their own credentials can choose `ApproveAll` or timeout `Approve`; scoped captain tokens cannot authorize either. Existing dispatch authorization remains in force: REST voyage creation requires a tenant/global administrator, and selecting a timeout does not grant additional dispatch privileges. Unauthorized elevated choices return 403; invalid countdowns return 400. Omitting `ApprovalOptions` retains existing behavior.

With `TimeoutDecision: Approve` the server allows a tool request that nobody answered in time. With `Deny` it stops the run with its work kept and leaves the request open ([CAPTAINS.md](CAPTAINS.md#when-nobody-answers)). A manual decision before the deadline wins; cancellation, failed delivery, and abandoned tool sessions still deny/cancel regardless of the timeout default. Timeout decisions record `DecisionSource: Timeout` and never name a reviewer. Timed mission review `Approve` continues through the normal review lifecycle; timed `Deny` fails the pipeline. The dashboard shows the server deadline and default answer in Needs You, tool-permission cards, and mission review dialogs. Countdown zero can precede the mission watchdog's next sweep by one heartbeat.

For tool requests outside a run override (conversations included), `Permissions.PromptParkSeconds` is the time. A settings change affects new requests only. Existing reviews without run approval options retain their previous overdue-review behavior.

The C# SDK exposes `VoyageCreateRequest.ApprovalOptions` and `FleetActionRunOverrides.ApprovalOptions`. CLI equivalents:

```bash
armada go "Update dependencies" --approve-all
armada go "Update dependencies" --approval-timeout 600 --approval-default Deny
armada action run <action> --vessel <vessel> --approval-timeout 60 --approval-default Approve
```


#### GET /api/v1/voyages

List all voyages with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus:

| Parameter | Type | Description |
|---|---|---|
| `status` | string | Filter by voyage status, a [VoyageStatusEnum](#voyagestatusenum) value |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Voyage](#voyage)\>

```bash
curl http://localhost:7890/api/v1/voyages?status=InProgress
```

---

#### POST /api/v1/voyages/enumerate

Paginated enumeration of voyages with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Voyage](#voyage)\>

---

#### POST /api/v1/voyages/progress/enumerate

One page of voyages with mission counts ([VoyageProgress](#voyageprogress)), paged in the database. With no `Status`
filter the view is the active voyages (the ones `GET /api/v1/status` counts in `ActiveVoyages`): InProgress first, then
Open, newest first within each (`Order` CreatedAscending reverses the time order). A `Status` filter selects one voyage
status. The caller's tenant and user scope applies before counting, as for `POST /api/v1/voyages/enumerate`.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional; `maxResults` 1 to 1000 default 10, `skip`, `continuationToken`,
`status`, `order`, `createdAfter`, `createdBefore`; querystring values override the body)

With the querystring `includeBlockers=true` each voyage carries `Blockers` ([VoyageBlockerReport](#voyageblockerreport),
1.7.0); the page size is then at most 100, and a larger one is lowered to 100.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[VoyageProgress](#voyageprogress)\>

**Error:** `400` - Unknown status or malformed body

---

#### POST /api/v1/voyages

Create a voyage and dispatch its missions to the target vessel. A voyage without a vessel or without missions answers `400`,
unless `Draft` is `true`: then it is created empty, and its missions are added later with `POST /api/v1/missions` and its `VoyageId`.

**Permission:** TenantAdmin

**Request Body:** [VoyageRequest](#voyagerequest)

| Field | Type | Required | Description |
|---|---|---|---|
| `Title` | string | yes | Voyage title |
| `Description` | string | no | Voyage description |
| `VesselId` | string | yes, unless a draft | Target vessel ID |
| `Missions` | array | yes, unless a draft | List of [MissionRequest](#missionrequest) objects, at least one |
| `Draft` | bool | no | `true` to create the voyage empty; it then takes no `Missions`. Default `false` |
| `SelectedPlaybooks` | array | no | Ordered [SelectedPlaybook](#selectedplaybook) rows to apply to all created missions |
| `PipelineId` | string | no | Pipeline ID to use for this voyage (overrides vessel/fleet default) |
| `Pipeline` | string | no | Pipeline name to use for this voyage (alternative to `PipelineId`) |
| `LandingMode` | string | no | [LandingModeEnum](#landingmodeenum) for this voyage's missions; omit to inherit the vessel's, then the global default |
| `IsEvaluation` | bool | no | `true` for evaluation work (fixture battery, model evaluation). The voyage and every mission it creates (including later pipeline stages, architect fan-out and rework) are flagged, and their stage outcomes are tagged `IsEvaluation` so they never count as production data. Default `false` |
| `CaptainTarget` | object | no | Default [CaptainTarget](#captaintarget) for every mission that names neither its own `CaptainTarget` nor `RequestedCaptainId` (for example any Codex, or lowest usage Claude Code). Omit to route as 1.5.0 |
| `CaptainAssignments` | array | no | Per-employee [CaptainAssignmentOverride](#captainassignmentoverride) rows |

Each [MissionRequest](#missionrequest) may carry its own `CaptainTarget`. An invalid target (on a mission, the voyage
or an assignment), or a target or assignment naming a captain or login that does not exist in the vessel's tenant, is
`400` and creates nothing.

```json
{
  "Title": "Review sweep",
  "VesselId": "vsl_abc123",
  "Pipeline": "Reviewed",
  "CaptainTarget": { "Kind": "Runtime", "Runtime": "ClaudeCode", "Strategy": "MostRemainingAllowance" },
  "CaptainAssignments": [ { "EmployeeName": "Code Reviewer", "Runtime": "Codex", "StrictCaptain": false } ],
  "Missions": [ { "Title": "Fix flaky test", "Description": "Stabilize the login test" } ]
}
```

**Response:** `201 Created` - [Voyage](#voyage)

**Errors:** `404` when `ObjectiveId`, `PipelineId`, or `Pipeline` names something that does not exist (an unknown
pipeline is not replaced by the vessel or fleet default), or when `VesselId` is not visible to the caller (another
tenant's vessel, or for a regular user another user's vessel); `400` for other validation failures, including more than 1000
`Missions` or more than 256 `SelectedPlaybooks` (`Data.Code` `CollectionLimitExceeded`).

```bash
curl -X POST http://localhost:7890/api/v1/voyages \
  -H "Content-Type: application/json" \
  -d '{
    "Title": "API Hardening",
    "Description": "Security improvements",
    "VesselId": "vsl_abc123",
    "SelectedPlaybooks": [
      {"PlaybookId": "pbk_abc123", "DeliveryMode": "InlineFullContent"}
    ],
    "Missions": [
      {"Title": "Add rate limiting", "Description": "Add rate limiting middleware"},
      {"Title": "Add input validation", "Description": "Validate all POST endpoints"}
    ]
  }'
```

---

#### GET /api/v1/voyages/{id}

Get a voyage with counts of its missions. The missions are not embedded: page them with `GET /api/v1/missions?voyageId=`
or `POST /api/v1/missions/enumerate` with `VoyageId`; a Pending mission's `AssignmentBlocker` comes from
`GET /api/v1/missions/{id}`.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Voyage ID (`vyg_` prefix) |

**Response:** `200 OK` - [VoyageProgress](#voyageprogress)

```json
{
  "Voyage": { "Id": "vyg_abc123", "Status": "InProgress", "SelectedPlaybooks": [], "..." : "..." },
  "TotalMissions": 3,
  "CompletedMissions": 1,
  "FailedMissions": 0,
  "InProgressMissions": 1,
  "MissionCountsByStatus": { "Complete": 1, "InProgress": 1, "Pending": 1 },
  "VesselId": "vsl_abc123",
  "VesselCount": 1
}
```

`Voyage.LastBlackBoxEntryId` names the voyage's current [black box](#black-box) entry when it has failed.

With `?includeBlockers=true` the response also carries `Blockers`
([VoyageBlockerReport](#voyageblockerreport), as `GET /api/v1/voyages/{id}/blockers`).

A voyage stays `InProgress`
while any of its `WorkProduced` missions still has a merge-queue entry that is `Queued`, `Testing`, or `Passed`; it
completes once the entry lands (or fails, or is cancelled).

**Error:** `404` - Voyage not found

---

#### GET /api/v1/voyages/{id}/blockers

Why a voyage is not finished (1.7.0). The server computes one blocker per unfinished stage that is not simply running,
from current state: mission statuses, the assignment blocker a Pending stage would get, open waits, the merge queue,
stage budgets, and the captains of running stages. It reads; it never acts. The stage holding the voyage longest comes
first; stages that only wait on another stage come after the stages holding them. A finished voyage (`Complete`,
`Failed`, `Cancelled`) has none. An open voyage that no stage explains gets one `Unknown` blocker.

| Reason | When |
|---|---|
| `Frozen` | A freeze holds the stage's employee, lineage, tenant or the server (2.0.0) |
| `WaitingForCapacity` | Pending: every captain busy, a concurrency or slot limit, a branch or slice lock, or the next dispatch pass |
| `WaitingOnDependency` | Pending behind an earlier stage, its parent, or the voyage's workers |
| `HeldForReview` | `Review`: waits for a person to approve or deny (`EstimatedClearUtc` is the review deadline when one is set) |
| `WaitingForApproval` | `WaitingForApproval`: waits for a person to answer a command prompt in Needs You |
| `AwaitingAnswer` | `AwaitingAnswer`: waits for the answer to an escalation (2.0.0) |
| `AwaitingAmendment` | `AwaitingAmendment`: waits for its plan to be amended (2.0.0) |
| `AwaitingLanding` | `WorkProduced` waiting in the merge queue or to land, or `PullRequestOpen` waiting for the merge |
| `LandingInProgress` | The merge queue is testing or merging the stage's work |
| `LandingFailed` | `LandingFailed`, or a failed merge queue entry |
| `BackingOff` | Pending after failed launches (`EstimatedClearUtc` is the next attempt) |
| `OverBudget` | Held `Blocked` after its time budget with no other captain, or still running past its stage budget (`WarnOnly`) |
| `PausedForPerson` | `Blocked` or `Failed` for another reason, or a missing or misconfigured vessel |
| `RecoveryPending` | Running on a captain that is gone, idle, stalled, stopping or quarantined |
| `NoEligibleCaptain` | Pending with no captain that can take it (none, none matching, login or endpoint unavailable) |
| `Unknown` | The voyage is open and no stage explains why |

Each blocker suggests actions, each an existing endpoint: `RetryLanding` (`POST .../retry-landing`), `ReleaseHold`
(`POST .../review/approve`), `ExtendBudget` and `ChooseCaptain` (`POST .../restart` with `StageBudgetMinutes` or
`RequestedCaptainId`), and `RestartStage` (`POST .../restart`, or `PUT .../status` to `Pending` for a `Blocked` stage).

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Voyage ID (`vyg_` prefix) |

**Response:** `200 OK` - [VoyageBlockerReport](#voyageblockerreport)

```json
{
  "VoyageId": "vyg_abc123",
  "VoyageStatus": "InProgress",
  "Finished": false,
  "Summary": "Stage \"Write tests\" is held for review and waits for a person to approve or deny it.",
  "MainReason": "HeldForReview",
  "RunningMissions": 1,
  "Blockers": [
    {
      "Reason": "HeldForReview",
      "MissionId": "msn_abc123",
      "MissionTitle": "Write tests",
      "EmployeeName": "QA Engineer",
      "MissionStatus": "Review",
      "SinceUtc": "2026-12-03T10:02:00Z",
      "EstimatedClearUtc": null,
      "Summary": "Stage \"Write tests\" is held for review and waits for a person to approve or deny it.",
      "Actions": [ { "Kind": "ReleaseHold", "Method": "POST", "Path": "/api/v1/missions/msn_abc123/review/approve", "Summary": "Approve the review and continue" } ]
    }
  ],
  "BlockerCount": 1,
  "ComputedUtc": "2026-12-03T10:15:00Z"
}
```

The WebSocket event `voyage.blockers_changed` announces a change to the set of blockers.

**Error:** `404` - Voyage not found

---

#### GET /api/v1/voyages/{id}/flow

The whole journey of the voyage, as summaries: who asked, and every logical mission, oldest first, with its stages, runs, reworks
and rescues. The dashboard draws it as a flowchart.

**Permission:** Authenticated, with the same tenant and owner scope as `GET /api/v1/voyages/{id}`

**Response:** `200 OK` - `VoyageFlow`
**Error:** `404` - Voyage not found, or not visible to the caller

Each entry of `Missions` names its first stage (`MissionId`), its parent (`ParentMissionId`, any stage of another mission), its
`BranchStrategy`, and whether it waits for every other mission (`WaitForVoyageWorkers`, an integration mission). Its `Stages` are the
same as in [GET /api/v1/missions/{id}/flow](#get-apiv1missionsidflow). A rescue stands with the mission it rescues, after its
stages. A value that was not recorded is null.

An answer holds at most 300 stages, in whole missions; only a first mission that is longer than that is cut. `Truncated` is true
when stages were left out, and `MissionCount` counts every mission. A voyage without missions answers with an empty list.

---

#### DELETE /api/v1/voyages/{id}

Cancel a voyage. Sets the voyage status to `Cancelled` and cancels its `Pending`, `Assigned`, and `Blocked` missions the same way `DELETE /api/v1/missions/{id}` does (a running agent is stopped first). Missions that are running, in review or landing go on: `ContinuingMissions` counts them and `Continuing` names the first 20. A mission whose agent did not confirm it stopped is left unchanged and counted in `NotCancelledMissions` (the first reason is in `FirstNotCancelledReason`); read which missions remain with the missions enumeration filtered by `voyageId` and `status`.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Voyage ID (`vyg_` prefix) |

**Response:** `200 OK` - `VoyageCancelResult`

```json
{
  "Voyage": { "Id": "vyg_abc123", "Status": "Cancelled", "..." : "..." },
  "CancelledMissions": 3,
  "NotCancelledMissions": 1,
  "FirstNotCancelledReason": "msn_def456: The mission was not cancelled because its agent process ...",
  "ContinuingMissions": 1,
  "Continuing": [{ "Id": "msn_ghi789", "Title": "Add login form", "Status": "InProgress" }]
}
```

**Error:** `404` - Voyage not found

---

#### DELETE /api/v1/voyages/{id}/purge

Permanently delete a voyage and all its associated missions from the database. **This cannot be undone.**

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Voyage ID (`vyg_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "VoyageId": "vyg_abc123",
  "MissionsDeleted": 5
}
```

**Error:** `404` - Voyage not found

---

#### `POST /api/v1/voyages/delete/multiple`

Batch delete multiple voyages and their associated missions from the database by ID. Voyages that are Open/InProgress or have active missions are skipped. Returns a summary of deleted and skipped entries. **This cannot be undone.**

`Ids` holds at most 1000 ids; more is rejected with `400` and `Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit` 1000, `Actual`), and nothing is deleted. `Skipped` therefore holds at most 1000 entries.

**Permission:** TenantAdmin

**Request Body:**

```json
{
  "Ids": ["vyg_abc123", "vyg_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found", "Cannot delete voyage while status is Open", or "Cannot delete voyage with N active mission(s)").

---

### Missions

A mission is an atomic unit of work assigned to a captain (AI agent).

#### GET /api/v1/missions

List all missions with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus:

| Parameter | Type | Description |
|---|---|---|
| `status` | string | Filter by mission status |
| `vesselId` | string | Filter by vessel ID |
| `captainId` | string | Filter by captain ID |
| `voyageId` | string | Filter by voyage ID |
| `employee` | string | Filter by the employee that does the work: an employee ID or a name |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Mission](#mission)\>

> **Note:** The `DiffSnapshot` field is excluded from mission list responses to keep payloads compact. Use `GET /api/v1/missions/{id}/diff` to retrieve the full diff.

```bash
curl http://localhost:7890/api/v1/missions?status=InProgress&vesselId=vsl_abc123
```

---

#### POST /api/v1/missions/enumerate

Paginated enumeration of missions with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Mission](#mission)\>

```bash
curl -X POST http://localhost:7890/api/v1/missions/enumerate \
  -H "Content-Type: application/json" \
  -d '{"Status": "InProgress", "VesselId": "vsl_abc123", "MaxResults": 25}'
```

---

#### GET /api/v1/missions/summaries

List lightweight mission summaries without large description, diff, or agent-output payloads. Useful for context-conserving overviews.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus `status`, `vesselId`, `captainId`, `voyageId` and `employee` filters.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`MissionSummary`\>

---

#### POST /api/v1/missions/summaries/enumerate

Paginated enumeration of lightweight mission summaries with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`MissionSummary`\>

---

#### GET /api/v1/missions/history

Return aggregated mission counts by time bucket for dashboard history charts. Missions are counted per bucket and
status in the database (vessel and fleet filters included), never loaded one row each. The window divided by
`bucketMinutes` may produce at most 1000 buckets; a request that would produce more is rejected with `400` and
`Data.Code` `CollectionLimitExceeded` (use a larger bucket or a shorter window). Default: the last 7 days in 60-minute
buckets (169 buckets at most).

**Permission:** Authenticated

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `fromUtc` | datetime | Inclusive UTC start time |
| `toUtc` | datetime | Exclusive UTC end time |
| `bucketMinutes` | int | Bucket size in minutes |
| `fleetId` | string | Optional fleet filter |
| `vesselId` | string | Optional vessel filter |

**Response:** `200 OK` - `MissionHistorySummaryResult`

---

#### POST /api/v1/missions

Create and dispatch a new mission. If a `VesselId` is provided, the Admiral will assign a captain and set up a worktree.

**Permission:** TenantAdmin

**Request Body:** [Mission](#mission)

| Field | Type | Required | Description |
|---|---|---|---|
| `Title` | string | yes | Mission title |
| `Description` | string | no | Detailed instructions for the AI agent |
| `VesselId` | string | no | Target vessel (required for auto-dispatch) |
| `VoyageId` | string | no | Parent voyage ID |
| `Priority` | int | no | Priority (lower = higher priority, default: 100) |
| `EmployeeName` | string | no | Employee for this mission (e.g. Software Engineer, Principal Architect, Code Reviewer) |
| `Mode` | string | no | Execution mode: `Implementation` (default), `Audit`, or `Research`. Audit and Research are read-only modes that produce a written report instead of a commit; their empty diff is treated as success rather than a no-op failure. |
| `SelectedPlaybooks` | array | no | Ordered [SelectedPlaybook](#selectedplaybook) rows for this standalone mission |
| `RequestedCaptainId` | string | no | Preferred captain; used when idle, otherwise dispatch falls back by `Tier` |
| `CaptainTarget` | object | no | [CaptainTarget](#captaintarget): a captain, any captain on a runtime login, or any captain of a runtime, with optional `Model`, `Strategy` and `Strict`. When it differs from `RequestedCaptainId` the target wins and the `X-Armada-Captain-Target` response header says so |

**Response:** `201 Created` - [Mission](#mission). The response arrives once the mission is admitted: with a vessel it is
usually `Assigned` while the Admiral provisions the dock and launches the agent in the background; poll the mission (or
watch `mission.status_changed`) for `InProgress`. A failed launch returns it to `Pending`. A mission no captain can take
yet stays `Pending` and the response carries an `X-Armada-Warning` header.

**Errors:** `404` when `VesselId` or `VoyageId` is not visible to the caller (another tenant's, or for a regular user
another user's); `400` for an invalid worker envelope or an invalid `CaptainTarget` (missing or extra fields for its kind).

```bash
curl -X POST http://localhost:7890/api/v1/missions \
  -H "Content-Type: application/json" \
  -d '{"Title": "Fix login bug", "Description": "The login form does not validate email addresses", "VesselId": "vsl_abc123"}'
```

---

#### GET /api/v1/missions/{id}

Get a single mission by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK` - [Mission](#mission)
**Error:** `404` - Mission not found

> **Note:** The `DiffSnapshot` field is excluded from responses to keep payloads compact. Use `GET /api/v1/missions/{id}/diff` to retrieve the full diff.

A `Pending` mission also carries `AssignmentBlocker`, computed when it is read (not stored): why no captain has taken it
yet. `Reason` is one of `AwaitingDispatch`, `VesselMissing`, `VesselMisconfigured`, `DependencyNotFinished`,
`DependencyHandoffPending`, `WaitingForVoyageWorkers`, `VesselBroadScopeMissionActive`, `BroadScopeWaitingForVessel`,
`VesselVoyageLimit`, `VoyageMissionLimit`, `GlobalMissionLimit`, `CaptainConcurrencyLimit`, `RuntimeMissionLimit`,
`EndpointMissionLimit`, `EndpointUnavailable`, `NoCaptains`, `NoIdleCaptain`, `NoEligibleCaptain`, `LaunchFailing`,
`PlacementWaiting`, `BranchInUse`, or (1.6.0) `LoginConcurrencyLimit` (every captain that may take it is bound to a runtime
login already running its `MaxConcurrentMissions`), `HarborLacksRuntimeLogins` (the captain's login is on a connected
Harbor that does not advertise the `runtime-logins` capability; update the Harbor) or `LoginInactive` (the captain's
login is inactive or drained; reactivate it), or (1.7.0) `SliceParallelLimit` (the first stage of a plan slice waits
because the plan already runs its `MaxParallelSlices` slices) or `SliceOverlap` (it waits for an earlier or running slice
of the same plan that it is not disjoint from; `Summary` names the shared path), or (2.0.0) `NoCaptainInAllowedSet` (no
captain that the employee that asked for it may use can take it), `DispatchParallelLimit` (2.0.0: the employee that dispatched the
work runs as much as its Dispatch authority allows), `ParentNotFinished`, `TenantSuspended`, `TenantConcurrencyLimit`, `Frozen` (a freeze holds it),
`AwaitingAmendment` (its plan is being changed), `RemoteUnavailable` (its employee is remote and cannot be reached), `BranchHeld` (2.2.0: another worktree on the
host still has the branch it continues; `Summary` names the dock, its mission, its Harbor and since when, or the path of the worktree), `LoginSignedOut` or `AllowanceExhausted` (the captain's
login must sign in again, or has used up its allowance; only turns wait with these two); `Summary` is an English sentence;
`UntilUtc` is when it clears on its own (for example when the only captain's quarantine ends); `DependsOnMissionId` and
`BlockingMissionIds` name the missions it waits for (the first 25; `BlockingMissionCount` is the full count);
`WaitingAheadCount` (2.0.0) is how many ready missions of the tenant are tried before it when it waits for a free captain or a
free place, and null for other reasons; and
`Captains` lists what each captain in the tenant is doing (the first 25 by name; `CaptainCount` is the full count:
`State`, `Detail`, and the `MissionId`, `ObjectiveId`, or
`QuarantineUntilUtc` and `QuarantineReason` that hold it). The field is absent for other statuses and in list responses.
`PlaybookSnapshots` holds one snapshot per selected playbook (at most 256, the dispatch limit on `SelectedPlaybooks`).
`LastBlackBoxEntryId` names the mission's current [black box](#black-box) entry (`bbx_`) when it has failed, so a
client finds the entry without knowing the black box routes.

An unfinished mission also carries `Standing` (2.2.0), computed when it is read (not stored; a value sent on `POST` or `PUT` is
ignored): why it stands still and what comes next. `Reason` is what Armada recorded, or null when it recorded nothing;
`NextStep` is never empty; `Command` is the `armada` command of the next step, or null when there is none or the caller may not
run it. `ReasonKey` with `ReasonParams`, and `NextStepKey` with `NextStepParams`, are the catalog key and its values, null for a
text that exists in English only. For a stage that rests in `WorkProduced` because other stages follow it, the answer comes from
those of them that the caller may read; the rest are not mentioned. The field is absent for `Complete`, `Failed` and `Cancelled` missions and in
list responses. `armada status --work` prints it.

```json
"Standing": {
  "Reason": "The stage after it was cancelled.",
  "ReasonKey": "The stage after it was cancelled.",
  "ReasonParams": null,
  "NextStep": "Restart that stage, or cancel this one",
  "NextStepKey": "Restart that stage, or cancel this one",
  "NextStepParams": null,
  "Command": "armada mission restart msn_abc"
}
```

A mission whose captain is running also carries `Activity` when its runtime streams structured output (Claude Code and
Codex missions; see [Mission progress streaming](CAPTAINS.md#mission-progress-streaming)): the captain's latest tool
call, text, or reasoning, kept in memory while it runs (not stored). `Kind` is `ToolCall`, `Text`, or `Thinking`;
`ToolName`, `Description`, and `Detail` (the command or path, at most 200 characters) describe a tool call; `Summary` is
one line such as `Running tests: dotnet test src/App.sln`; `TimestampUtc` is when it was observed. The field is absent
when the captain is not running and in list responses; the `mission.activity` WebSocket event carries updates.

```json
"AssignmentBlocker": {
  "Reason": "NoIdleCaptain",
  "Summary": "Waiting for a captain: Setup Captain is working on mission 'Add retries'.",
  "UntilUtc": null,
  "DependsOnMissionId": null,
  "BlockingMissionIds": [],
  "BlockingMissionCount": 0,
  "WaitingAheadCount": null,
  "CaptainCount": 1,
  "Captains": [
    { "CaptainId": "cpt_abc", "CaptainName": "Setup Captain", "State": "Working", "Detail": "working on mission 'Add retries'", "MissionId": "msn_abc" }
  ],
  "ComputedUtc": "2026-10-05T12:00:00Z"
}
```

---

#### GET /api/v1/missions/{id}/github/pull-request

Read normalized GitHub pull-request evidence for one mission when that mission has a `PrUrl`.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK` - `GitHubPullRequestDetail`
**Error:** `400` - Mission is missing a PR URL or GitHub repository context
**Error:** `404` - Mission not found

> **Note:** The response includes PR state, review status, the first 100 requested reviewers and labels with their full counts (`RequestedReviewerCount`, `LabelCount`), and `ReviewCount`, `CommentCount`, and `CheckCount`. It embeds no review, comment, or check list. `ReviewStatus` is computed over every review (read from GitHub in pages of 100, up to 1000; `ReviewStatusComplete` is false beyond that). Token resolution follows `GitHubTokenOverride` first, then the global `GitHubToken`.

#### POST /api/v1/missions/{id}/github/pull-request/reviews/enumerate

One page of the reviews on the mission's pull request, paged by GitHub (`per_page`/`page`), with an exact `TotalRecords`.
The same shape is served by `.../comments/enumerate` (issue comments, `GitHubPullRequestComment`) and
`.../checks/enumerate` (provider checks on the head commit, `GitHubPullRequestCheck`; an empty page when there is no
head commit).

**Permission:** Authenticated (same scope as `GET /api/v1/missions/{id}`)

**Request Body:** [EnumerationQuery](#enumerationquery) (optional): `MaxResults` 1 to 100, `Skip`, `ContinuationToken` (GitHub's largest
page; a larger value is normalized to 100), default 10, and `Order` (`CreatedAscending` is GitHub's order, oldest first;
`CreatedDescending`, the default, is newest first). Querystring values override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`GitHubPullRequestReview`\>
**Error:** `400` - Mission is missing a PR URL or GitHub fails
**Error:** `404` - Mission not found

---

#### GET /api/v1/missions/{id}/flow

The whole journey of the logical mission that this mission is a stage of, as summaries: who asked, every stage in order with
its runs, reworks and rescues, and the linked missions. The dashboard draws it as a flowchart.

**Permission:** Authenticated, with the same tenant and owner scope as `GET /api/v1/missions/{id}`

**Response:** `200 OK` - `MissionFlow`
**Error:** `404` - Mission not found, or not visible to the caller

A stage has its employee, times, commit, usage, diff size, verdict and counts, and never a log, a diff or a whole brief. A value
that was not recorded is null. `Links` holds at most 50 missions; `LinkCount` counts them all. `Truncated` is true when the
journey has more stages than one answer holds.

#### GET /api/v1/missions/{id}/landing-preview

Predict how Armada would land this mission, including branch policy, check requirements, and likely blockers.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK` - `LandingPreviewResult`
**Error:** `400` - Mission does not have an associated vessel
**Error:** `404` - Mission not found, or mission vessel not found

For a mission, `IsReadyToLand` is true only while the mission is waiting to land (`WorkProduced`, `PullRequestOpen`, or
`LandingFailed`) and an automatic landing mode applies. `LandingMode` is the mode stored on the vessel (null when it
inherits one). The mission preview also returns `EffectiveLandingMode` (voyage, then vessel, then the Admiral default, then
`MergeAndPush`; `ExpectedLandingAction` and the branch-policy issues are computed from it), `ManualLandingOnly` (true when that mode is `None`: Land is refused, so merge the
branch yourself, for example from Manage Branches), and `MissionStatus`. A `Complete` mission reports the
`mission_already_landed` issue.

---

#### PUT /api/v1/missions/{id}

Update a mission. Does not change status - use the status transition endpoint for that.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Request Body:** [Mission](#mission)

`Title`, `Description`, `Priority`, `VesselId`, `VoyageId`, `BranchName`, `PrUrl` and `ParentMissionId` take the values of
the body, so read the mission, change it and send it whole: one left out goes back to its default. A vessel or voyage you
may not see is `404`.

`EmployeeId`, `EmployeeName` or `employee` (an id or a name) and `Duty` change who does the work, as `update_mission` does over
MCP. Left out, `null` or unchanged they stay. A duty alone goes to the built-in employee for it. An employee that is unknown or
retired, or that does not have the duty, is `400`. Once the mission has started (it is no longer `Pending`, or `Assigned` and
not started) another employee or duty is `409`; the same one is accepted on any status. `employee` works on `POST /api/v1/missions` too.

`workerEnvelope`: omitted or `null` keeps the stored envelope and `{}` clears it. A changed envelope is validated like dispatch (it may only tighten the vessel default; invalid or looser is `400` with the reason) and may only change while the mission is `Pending`, or `Assigned` and not started (otherwise `409`). Sending the stored value back is accepted on any status.

**Response:** `200 OK` - [Mission](#mission)
**Error:** `400` - Invalid or loosened `workerEnvelope`, or an employee or duty that cannot have the work; `404` - Mission, vessel or voyage not found; `409` - the employee, the duty or `workerEnvelope` changed on a started mission

---

#### PUT /api/v1/missions/{id}/status

Transition a mission to a new status. Only valid transitions are allowed.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Request Body:** [StatusTransitionRequest](#statustransitionrequest)

| Field | Type | Required | Description |
|---|---|---|---|
| `Status` | string | yes | Target status name |
| `TargetBranch` | string | no | Published integration branch on origin for Complete of WorkProduced work with landing mode None. Defaults to the vessel default branch; use e.g. `feature/v2.0.0` when integration happens there. Armada mission branches and revision expressions are refused. |

**Response:** `200 OK` - [Mission](#mission)
**Response:** `202 Accepted` - `{ "Status": "in_progress", "MissionId": "msn_...", "MissionStatus": "WorkProduced" }` when the merge queue or a pull request is still landing the work. This is not completion.
**Error:** `400` - Invalid transition or invalid status name
**Error:** `404` - Mission not found
**Error:** `409` - The agent or its exit handling owns the mission, its work cannot be landed, or its status changed meanwhile

Stage checks persist `Verifying` while queued or executing, including in `mission_status`. The mission event log records `mission.stage_check_started` and `mission.stage_check` with outcome and duration. `CouldNotRun` is an unverified warning and permits handoff; only a confirmed regression blocks it.

Manual `WorkProduced` or `Complete` returns HTTP 409 (MCP `Conflict`) while the agent or exit/check handoff owns the mission. For WorkProduced work with landing mode None, Complete verifies the recorded commit, any surviving mission branch, and any active dock HEAD against the freshly fetched origin target. The active dock must be clean. Verification runs on the owning Harbor when applicable. Successful verification sets CompletedUtc, emits the usual completion events, reevaluates the voyage, reclaims the dock, and releases the captain using the existing ownership checks. If the commit, branch, host, or remote cannot be verified, it returns Conflict and retains the work. Merge and push the work, connect its host, and retry with the correct TargetBranch. Other implementation handoffs require an active dock and a resolvable commit, then use the normal vessel landing mode. A raw status write cannot mark unlanded implementation work Complete. Audit/Research may complete without code landing. A late check cannot replace a newer row version or terminal result.

MCP `transition_mission_status` uses the same contract, with optional `targetBranch`. It returns `Conflict` for refusal, or a landing result with `Status: "in_progress"` and the actual `MissionStatus` while landing continues. Review gates and held landings still require their existing approval actions. TargetBranch is a verification target only; it does not change landing configuration or request a merge.

REST distinguishes an explicit review gate (`Status: Review` with `RequiresReview: true`) from ordinary Review lifecycle transitions. Without an explicit gate, returning to InProgress, failing, and completing a read-only mission remain available. Implementation missions still require landing evidence to complete. MCP retains its existing restriction on leaving Review through this tool.

`StageCheckTimeoutMinutes` is one shared execution budget for head and baseline commands. `StageCheckConcurrencyPerHarbor` in server settings defaults to 1 (range 1-64); set it before starting the server. Queue time is excluded. Baseline outcomes are cached in memory by vessel, commit, and command; timeouts and unavailable commands are not cached as failures. Existing vessel workflow overrides are preserved. New Armada defaults run the `Services` suites through `Test.Automated`; the xUnit/NUnit hosts aggregate all shared suites and would still include end-to-end tests.

**Valid Status Transitions:**

| From | Allowed Targets |
|---|---|
| `Pending` | `Assigned`, `Blocked`, `Cancelled` |
| `Blocked` | `Pending`, `Cancelled` |
| `Assigned` | `InProgress`, `Cancelled` |
| `InProgress` | `WorkProduced`, `Testing`, `Review`, `Complete`, `Failed`, `Cancelled` |
| `WorkProduced` | `PullRequestOpen`, `Complete`, `LandingFailed`, `Cancelled` |
| `PullRequestOpen` | `Complete`, `LandingFailed`, `Cancelled` |
| `Testing` | `Review`, `InProgress`, `Complete`, `Failed` |
| `Verifying` | `Failed`, `Cancelled` (`WorkProduced` and `Complete` are refused while the exit handler owns it) |
| `WaitingForApproval`, `AwaitingAnswer`, `AwaitingAmendment` | `Cancelled` |
| `Review` | `Complete`, `InProgress`, `Failed` |
| `LandingFailed` | `WorkProduced`, `Complete`, `Failed`, `Cancelled` |
| `Complete` | (terminal) |
| `Failed` | (terminal) |
| `Cancelled` | (terminal) |

Automatic completion is blocked while the latest stage check is Failed. CouldNotRun and TimedOut checks are recorded as unverified, never as passing; such work reaches Complete only through a confirmed landing. LocalMerge and MergeAndPush retain WorkProduced when the diff snapshot or source branch cannot be confirmed; missing evidence never counts as successful landing and does not trigger branch deletion. In-place resumes retain ownership until the replacement process is attached. Orphan recovery does not treat a vanished process as a successful exit: unverified orphan work is held in WorkProduced, and a mission whose claimed exit or resume is still being handled is left alone.

```bash
curl -X PUT http://localhost:7890/api/v1/missions/msn_abc123/status \
  -H "Content-Type: application/json" \
  -d '{"Status": "Assigned"}'
```

---

#### POST /api/v1/missions/{id}/review/approve

Approve a mission waiting at a review gate. Non-terminal stages continue to the next pipeline stage; terminal stages continue to landing.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Request Body:** `MissionReviewDecisionRequest` (optional)

| Field | Type | Required | Description |
|---|---|---|---|
| `SeenReviewUtc` | datetime | no | `ReviewRequestedUtc` of the review that was read. When the stage ran again since, the answer is `Stale` and nothing is applied |
| `Comment` | string | no | Reviewer comment |
| `Conditional` | bool | no | When `true`, the comment is attached to the next pipeline stage as guidance the next captain must take into account ("Conditionally Approve"). Ignored when there is no downstream stage. |

**Response:** `200 OK` - [Mission](#mission)
**Error:** `400` - Mission is not waiting at a review gate
**Error:** `404` - Mission not found

---

#### POST /api/v1/missions/{id}/review/deny

Deny a mission waiting at a review gate. The mission either returns for rework or fails the pipeline, depending on its review policy or the supplied action.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Request Body:** `MissionReviewDecisionRequest` (optional)

| Field | Type | Required | Description |
|---|---|---|---|
| `SeenReviewUtc` | datetime | no | As for an approval |
| `Comment` | string | no | Reviewer comment (injected into the re-run mission prompt) |
| `Action` | string | no | Overrides the mission's configured deny action. `RetryStage` revisits the same stage with the feedback ("More Work Required"); `FailPipeline` rejects the stage and cancels dependents ("Deny"). When omitted, the mission's configured deny action is used. |

**Response:** `200 OK` - [Mission](#mission)
**Error:** `400` - Mission is not waiting at a review gate
**Error:** `404` - Mission not found

---

#### DELETE /api/v1/missions/{id}

Cancel a mission. Returns the full updated mission. Cancelling stops the mission's agent first: the captain's process is stopped through the lifecycle that owns it (on its Harbor when it runs there) and the exit is confirmed, then the captain is released when it holds no other active mission, then the mission is set to `Cancelled`. The dock is kept for inspection. When the stop is not confirmed (for example the owning Harbor is disconnected), nothing changes and the cancel is refused, so no other work is assigned to a captain whose agent may still run.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK` - [Mission](#mission) (with `Status: "Cancelled"`)

**Errors:** `404` - Mission not found; `409` - the agent did not confirm it stopped (the mission is unchanged; reconnect the owning Harbor and retry)

---

#### DELETE /api/v1/missions/{id}/purge

Permanently delete a mission from the database, removing telemetry events that referenced it. **This cannot be undone.**

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "MissionId": "msn_abc123"
}
```

**Error:** `404` - Mission not found

---

#### `POST /api/v1/missions/delete/multiple`

Batch delete multiple missions from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

`Ids` holds at most 1000 ids; more is rejected with `400` and `Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit` 1000, `Actual`), and nothing is deleted. `Skipped` therefore holds at most 1000 entries.

**Permission:** TenantAdmin

**Request Body:**

```json
{
  "Ids": ["msn_abc123", "msn_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found" or "Empty ID").

---

#### POST /api/v1/missions/{id}/restart

Restart a `Failed`, `LandingFailed`, or `Cancelled` mission by resetting it to `Pending` for re-dispatch, or start a `Pending` mission as it is. A stage held `Blocked` after its time budget (`FailureKind` `MaxRuntimeExceeded`, 1.7.0) can be restarted too: it continues on its branch, optionally with a longer `StageBudgetMinutes` or a `RequestedCaptainId`. A restart of a failed or cancelled mission clears captain assignment, branch, PR URL, and timing fields; a `Pending` mission only takes the new title and description, if any. Optionally update the title and description (instructions) before restarting.

The mission is then dispatched at once under the normal dispatch rules (voyage status, pipeline dependencies, vessel concurrency, requested captain). When a captain is free the response shows it `Assigned` or `InProgress`; when none is, it stays `Pending`, the response is still `200`, and the regular dispatcher picks it up later.

A verifier stage (QA Engineer, Code Quality Engineer, UX Designer) that failed because it reported a blocking product defect (`FailureKind` `JudgeRejected` with a standalone `[ARMADA:STAGE-OUTCOME] BLOCKED` line, for example after the automatic rework budget ran out) is not re-run on the unchanged product code: the restart sends the work back to its Software Engineer as one more operator-approved rework round on the preserved branch (normal captain routing, outside the automatic budget), followed by a fresh verifier and the stages that followed the blocked one. The blocked stage keeps its affected case and becomes produced work, the voyage is reopened, and the result is the new rework Software Engineer mission (a different id). A given description is added to that Software Engineer as operator guidance; the title is ignored. `409 Conflict` when the Software Engineer cannot be found in the dependency chain.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Request Body (optional):**
```json
{
  "Title": "Updated mission title",
  "Description": "Updated instructions for the captain"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `Title` | string | No | New mission title. Omit to keep the original. |
| `Description` | string | No | New mission description/instructions. Omit to keep the original. |
| `StageBudgetMinutes` | int | No | New stage budget, 1 to 1440, above the time the stage already ran (1.7.0). Clears the stage's reroute exclusions. |
| `RequestedCaptainId` | string | No | Captain to run the stage; it becomes a strict Captain target and clears the stage's reroute exclusions (1.7.0). |

**Response:** `200 OK` - [Mission](#mission) (with `Status` `Pending`, `Assigned`, or `InProgress`)

**Errors:**
- `400` - Request body is not a valid restart request, the budget is out of range or not above the time already run, or the captain does not exist in the mission's tenant
- `404` - Mission not found
- `409` - Mission is not `Pending`, `Failed`, `LandingFailed`, `Cancelled`, or a stage held over its time budget

---

#### POST /api/v1/missions/{id}/retry-landing

Rebase the mission branch onto the current target and land it. Only available for `WorkProduced` or `LandingFailed` missions.

The call also allows a landing that is held (`LandingHeld`, 2.0.0) because the employee that asked for the work may not land
it. It allows the run as it is now. A later run of the mission is held again.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "landed",
  "MissionId": "msn_abc123",
  "MissionStatus": "Complete"
}
```

`Status` is `landed`, `pull_request_open` when a pull request waits to be merged, or `queued` when the merge queue lands the
work (both 2.0.0; they were `409` before).

**Errors:**
- `400` - Mission is not in `WorkProduced` or `LandingFailed` status
- `404` - Mission not found
- `409` - Landing did not complete (for example, the branch has conflicts, has no branch/vessel, or no automatic landing mode is configured); the response message explains the specific reason. With an effective landing mode of `None` the work stays `WorkProduced` and the branch is left for manual integration: merge it yourself (for example with [POST /api/v1/vessels/{id}/branches/merge](#post-apiv1vesselsidbranchesmerge), the dashboard's Manage Branches), and the mission moves to `Complete`

---

#### GET /api/v1/missions/{id}/evaluate-autoland

Dry-run the vessel's auto-land predicate against the mission's captured diff without landing it. A mission that changed no file reports `Land: true`: auto-land holds nothing it has no change to decide on. A held mission waits in `Review` with `RequiresReview` set; answer it with `review/approve` or `review/deny`.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK` - `{ "Land": true }` or `{ "Land": false, "HoldReason": "..." }`
**Errors:** `404` mission not found; `400` mission has no associated vessel

---

#### GET /api/v1/missions/{id}/diff

Returns the git diff of changes made by a captain in the mission's worktree. Checks for a saved diff file first (captured at completion), then the database snapshot, then a live worktree diff on the dock's owning Admiral or Harbor host. An unavailable Harbor returns HTTP 503 with connection guidance; an inaccessible worktree without a saved diff returns HTTP 404. A Harbor path does not need to exist on the Admiral host.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK`

```json
{
  "MissionId": "msn_abc123",
  "Branch": "armada/msn_abc123",
  "Diff": "diff --git a/src/auth.ts b/src/auth.ts\n..."
}
```

**Error:** `404` - Mission not found or no diff available

---

#### GET /api/v1/missions/{id}/log

Returns the session log (captured stdout/stderr) for a mission. Log files are written to disk when a captain executes a mission. Supports pagination via query parameters.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Query Parameters:**
| Parameter | Type | Default | Description |
|---|---|---|---|
| `lines` | integer | 100 | Number of lines to return |
| `offset` | integer | 0 | Line offset (0-based, skip this many lines from start) |

**Response:** `200 OK`

```json
{
  "MissionId": "msn_abc123",
  "Log": "Starting mission...\nCloning repository...\n...",
  "Lines": 100,
  "TotalLines": 542
}
```

If the mission exists but has no log file yet, returns an empty log:

```json
{
  "MissionId": "msn_abc123",
  "Log": "",
  "Lines": 0,
  "TotalLines": 0
}
```

**Error:** `404` - Mission not found

```bash
# Get first 50 lines
curl http://localhost:7890/api/v1/missions/msn_abc123/log?lines=50 \
  -H "Authorization: Bearer <token>"

# Get lines 100-200
curl http://localhost:7890/api/v1/missions/msn_abc123/log?offset=100&lines=100 \
  -H "Authorization: Bearer <token>"
```

---

#### GET /api/v1/missions/{id}/instructions

Return the instructions file the captain was given for a mission. Resolves the live dock/worktree first (using the runtime-specific instructions file name, then common fallbacks such as `CLAUDE.md`, `AGENTS.override.md`, `ARMADA.md`, `AGENTS.md`), and falls back to a saved instructions snapshot when no live worktree exists.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Mission ID (`msn_` prefix) |

**Response:** `200 OK`

```json
{
  "MissionId": "msn_abc123",
  "FileName": "CLAUDE.md",
  "Content": "You are an Armada captain executing a mission..."
}
```

**Error:** `404` - Mission not found, or instructions are unavailable (no live dock/worktree and no saved snapshot)

---

### Captain Selection

Usage-based captain selection records why a captain was chosen (or why a mission waits) as immutable decisions with
candidate and window evidence. The selection policy itself is the `UsageSelection` settings group (see
[PUT /api/v1/settings](#put-apiv1settings)). Every route below authorizes the mission (or the decision's mission) before paging or
counting, returns `404` for resources the caller cannot see, and never returns internal account keys. Reason codes are
stable identifiers; clients translate them for display.

| Method | Path | Purpose |
|---|---|---|
| GET | `/api/v1/missions/{id}/captain-selection` | Summary: current mode and strategy, the current admitted attempt, the latest retained decision, recovery permissions, and `CanManageRecovery` |
| GET | `/api/v1/missions/{id}/captain-selection/history` | Paged decisions. Query: `maxResults` (1-1000, default 25), `skip`, `continuationToken`, `trigger`, `outcome` (`Admitted`, `Waiting`), `from`, `to` (UTC, `[from,to)`) |
| POST | `/api/v1/missions/{id}/captain-selection/history/enumerate` | Same as history with a JSON `CaptainSelectionHistoryQuery` body |
| POST | `/api/v1/missions/{id}/captain-selection/preview` | Read-only evaluation of current state for a Pending mission. Query: `maxResults`, `skip`, `continuationToken`. No capture, history write, claim or launch |
| POST | `/api/v1/captain-selection/preview` | Read-only preview without a mission (1.6.0): who would run work for a captain target and optional employee now, and the runner-up |
| POST | `/api/v1/captain-selection/employee-priorities/preview` | Read-only "matches now" per captain priority of an [employee](#employees): matching, eligible and free captains for each row of a saved or unsaved list |
| POST | `/api/v1/missions/{id}/captain-selection/recovery` | Authorize or revoke recovery permissions for a Pending mission (tenant or system administrator) |
| GET | `/api/v1/captain-selection-decisions/{id}` | Immutable decision detail: decision, recorded policy, recovery revision applied, candidate page and execution events. Query: `tenantId` (global administrators only), `maxResults`, `skip`, `continuationToken` |
| GET | `/api/v1/captain-selection-decisions/{id}/candidates` | Candidate page for a decision (same query as detail) |
| POST | `/api/v1/captain-selection-decisions/{id}/candidates/enumerate` | Candidate page with a JSON paging body |

Selection bodies follow the REST conventions above: PascalCase properties, string enums, null properties omitted, and
the standard error envelope (`Error`, `Message`, `Data`). A mission that has never recorded a decision returns `200`
without `CurrentAttempt` or `LatestDecision`; no historical decision is invented. Preview returns `200` with a blocked `ReasonCode` when scheduling cannot proceed, for
example `MissionNotPending`, `BelowReserve` or `CandidateLimitExceeded`. A preview is not a promise of admission: actual
admission re-checks placement, capacity and usage inside its transaction. Candidates carry optional `ActiveMissionCount` and `MaxConcurrency` (1.7.0); a captain the
mission would run on whose slots are all in use has `ReasonCode` `AtCapacity` and its expected free slot in
`NextReconsiderUtc` (see [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#explained-decisions)).

```json
GET /api/v1/missions/msn_abc123/captain-selection

{
  "MissionId": "msn_abc123",
  "CurrentMode": "Enforce",
  "CurrentStrategy": "MostRemainingAllowance",
  "HistoryAvailable": true,
  "CanManageRecovery": false,
  "Recovery": null,
  "CurrentAttempt": {
    "Id": "csd_abc123",
    "Outcome": "Admitted",
    "SelectedCaptainId": "cpt_abc123",
    "SelectedCaptainName": "claude-1",
    "IntendedModel": "claude-opus-5-5",
    "ReportedModel": null,
    "ReasonCode": "SelectedForHeadroom",
    "EvaluatedUtc": "2026-11-03T12:00:00Z"
  },
  "LatestDecision": { "Id": "csd_abc123" }
}
```

`IntendedModel` is the configured model at admission; `ReportedModel` is set only when the runtime reports the model it
actually used. In Observe, `HypotheticalCaptainId` names the captain the configured strategy would have chosen; other modes omit
it. Each decision also returns `Trigger`, `Mode`, `Strategy`,
`ExecutionAttemptId`, `SelectedCaptainAvailable`, `AlgorithmVersion`, `PolicyRevisionId` and `NextReconsiderUtc`.
An admitted decision's `ReasonCode` says what chose the captain: `SelectedByRouting` (Observe; routing is unchanged),
`SelectedForHeadroom` (the strategy's ranking), `AuthorizedFallback` or `AuthorizedReserveException` (an administrator's
recovery permission). History filters accept `outcome` `Admitted` or `Waiting` and `trigger` `Dispatch`, `Repair` or
`Waiting` in any letter case; other values return 400. Query-string `maxResults` outside 1..1000 returns 400, and a
malformed JSON body returns 400.

A decision stores the candidates that explain it, not every captain it evaluated. An admission stores the captain that
ran, the captain Observe proposed and the captain the mission requested. A wait (or an Observe decision whose policy
would wait) also stores the 25 candidates nearest to eligibility. Every other evaluated candidate is counted:
decision detail returns `OmittedCandidates`, a list of `{ "ReasonCode": "BelowReserve", "Count": 812 }` entries,
largest first. Counts follow the same visibility rule as candidate rows, so a caller never counts captains it cannot
see. The candidate page and its `TotalRecords` cover stored rows only; preview still evaluates and pages every
current captain.

Recovery request body:

```json
{ "ExpectedRevision": 0, "AllowFallback": true, "ReserveException": false, "Reason": "Preferred captain is offline" }
```

`ExpectedRevision` is the revision in the summary's `Recovery` (0 when none). The reason is required (1-512
characters) and retained with the actor and time. Permissions affect future admissions only; running work continues.
A fallback never bypasses a strict assignment, and a reserve exception never bypasses exhausted quota, a provider
cooldown, capacity or eligibility.

| Status | Meaning |
|---|---|
| 200 | Success, including an explicit no-history summary and a blocked preview |
| 400 | Malformed paging or filter values |
| 401 | Missing or invalid credentials |
| 403 | Authenticated but not allowed (for example a viewer posting recovery) |
| 404 | Unknown mission or decision, or one the caller cannot see |
| 409 | Stale `ExpectedRevision`, or the mission is no longer Pending (`Data.Code` `RecoveryRevisionConflict`) |
| 503 | Selection storage unavailable; retry later |

After each committed change (admission, a new material waiting decision, or a recovery authorization) the Admiral
broadcasts [`captain-selection.changed`](WEBSOCKET_API.md#captain-selectionchanged) to the mission's tenant. It
carries identifiers only; clients re-read this API.

#### POST /api/v1/captain-selection/preview

Who would run work for a [CaptainTarget](#captaintarget) (and an optional employee, vessel and tier) right now, and the
runner-up, without a mission, so a form can show "will run on: Claude Code, foundation@example.org (62% left)" before
it submits. It uses the same routing, eligibility and usage ranking as admission and never writes, reserves or
launches.

**Permission:** Authenticated. The tenant and user come from the caller (a global administrator may name `TenantId`);
a captain, login or vessel the target names outside the caller's scope is `404`.

**Request Body:** `CaptainTargetPreviewRequest` (optional): `Target` (a [CaptainTarget](#captaintarget), or null to
preview employee and general routing), `Employee` (an id or a name; default Software Engineer), `Duty`, `VesselId`, `Tier`,
`MaxResults` (comparison rows, 1 to 1000, default 25), `Skip` and `ContinuationToken`.

```json
{ "Target": { "Kind": "Runtime", "Runtime": "ClaudeCode", "Strategy": "MostRemainingAllowance" }, "Employee": "Software Engineer" }
```

**Response:** `200 OK` - `CaptainSelectionPreview` with an empty `MissionId`: `ActualCaptainId`, `HypotheticalCaptainId`,
`RunnerUpCaptainId`, `ReasonCode`, `Target`, `TargetSource`, `EffectiveStrategy`, `StrategySource`, `SelectedLoginId`,
`SelectedBand`, `SelectedAvailablePercent`, `SelectedRoutingBucket`, `CandidateCount`, `EligibleCount` and a
`Candidates` page (each row carries `LoginId`). `CandidateCount` is every candidate the evaluation considered (the
same as `Candidates.TotalRecords`) and `EligibleCount` how many of them could be picked right now (`CanSelect`),
both counted across all pages, so a surface can show exactly how many captains match a target or employee priority now
without paging. A tenant administrator's preview counts every captain in the tenant, whoever owns it. `400` for an
invalid target; `503` when the selection service is unavailable.

Each materially new waiting decision also records a `mission.selection_waiting` event (Events API) whose payload holds
the decision ID, mode, reason code and recheck hint, without candidates or account identity. Long operator-actionable
waits appear in the inbox as `selection_blocked`.

#### POST /api/v1/captain-selection/employee-priorities/preview

"Matches now" for the captain priorities of an [employee](#employees) (2.0.0): for each row of the saved list, or of an
unsaved list sent while the employee is being edited, how many captains the row matches, how many of those pass the
router's eligibility rules right now, and how many of those could start work now. It never writes, reserves or launches.

**Request Body:** `EmployeePriorityPreviewRequest` (optional):

| Field | Type | Description |
|---|---|---|
| `Employee` | string? | Employee id or name, or null for one that does not exist yet |
| `Duty` | string? | Duty of the work, which decides the captains that may do it. Default: the duty the employee's name stands for, else its first ([EMPLOYEES.md](EMPLOYEES.md#several-duties); the Technical Writer's is `Document`), or `Build` with no employee |
| `CaptainPriorities` | object[]? | Unsaved matchers to count in place of the stored list, at most 256 |
| `PriorityAvailability`, `PriorityExhaustion` | string? | Policies to use in place of the stored ones |
| `VesselId`, `Tier` | string? | Vessel and fallback tier of the work |
| `TenantId` | string? | Global administrators only |

**Response:** `200 OK` - `EmployeePriorityPreview`: `EmployeeId`, `EmployeeName`, `Duty`, `Unsaved`, the two policies (`PriorityAvailability`, `PriorityExhaustion`),
`GeneralFallback`, `SelectedIndex`, `CaptainCount`, `EvaluatedUtc` and `Priorities`, one `EmployeePriorityMatch` per
row in list order.

Each `EmployeePriorityMatch` carries `Index` (zero-based), `Priority` (the matcher), `Considered` (false for every row
after the first under `WaitForFirstPriority`), `MatchCount` (captains in scope whose set fields all match, in any
state), `EligibleCount` (matching captains that pass the router's eligibility rules now: active, not quarantined, login
signed in and active, envelope, tier and employee fences and the priority policy; busy captains still count),
`FreeCount` (eligible captains with a free slot within the runtime, endpoint and login capacity limits) and
`ReasonCode` (null when a captain is free; otherwise `NoMatchingCaptain`, `NotConsidered`, the most common eligibility
reason among the matching captains such as `CaptainInactive`, `LoginInactive` or `LoginSignedOut`, a capacity reason
such as `LoginConcurrencyLimit`, or `NoIdleCaptain` when every eligible captain is busy).

`400` for an invalid matcher, `404` for an employee or vessel outside the caller's
scope. MCP: `preview_employee_priorities`.

### Captains

A captain is an AI agent instance (Claude Code, Codex, etc.) that executes missions.

#### GET /api/v1/captains

List all captains with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus:

| Parameter | Type | Description |
|---|---|---|
| `status` | string | Filter by captain state, a [CaptainStateEnum](#captainstateenum) value |
| `loginId` | string | Only captains bound to this runtime login (`rlg_` prefix) |

Each captain bound to a runtime login carries a read-only `Login` summary (see [Captain](#captain)).

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Captain](#captain)\>

```bash
curl http://localhost:7890/api/v1/captains?status=Working
```

---

#### POST /api/v1/captains/enumerate

Paginated enumeration of captains with optional filtering and sorting. `LoginId` in the body (or `loginId` in the
querystring) returns only captains bound to that runtime login. Each bound captain carries its `Login` summary.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Captain](#captain)\>

---

#### POST /api/v1/captains

Register a new captain (AI agent).

**Permission:** TenantAdmin

**Request Body:** [Captain](#captain)

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Captain name |
| `Runtime` | string | no | Agent runtime type (default: `ClaudeCode`) |
| `Model` | string | no | Optional model override for this captain. When omitted, the runtime selects its default model |
| `CliPermissionPolicy` | string | no | CLI tool permission policy: `Refuse`, `ApproveInArmada`, `Bypass`, or null to inherit (see [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions)) |
| `LoginId` | string? | no | [Runtime login](#runtime-logins) the captain runs as; its runtime and host must match the captain's (`400` with `Data.Code` `RuntimeLoginMismatch` otherwise). Omit for the host default login. On `PUT`, an empty string returns the captain to the host default login |

Server-owned operational fields in the body are ignored: a new captain always starts `Idle` with no active missions, session, process, recovery attempts, quarantine, heartbeat or model profile, and with server creation timestamps. Configuration fields (including `MaxConcurrency`, the usage capture settings and `Active`) and an optional `Id` are kept. The tenant and owner come from the caller.

**Response:** `201 Created` - [Captain](#captain)
**Error:** `400 Bad Request` - Invalid or unavailable model. `Data` is a `CaptainModelValidationFailure`: `{"Reason": "...", "Message": "..."}` with `Reason` one of `EndpointRequired`, `EndpointNotFound`, `EndpointNotInference`, `EndpointDisabled`, `RuntimeUnavailable`, `ModelRejected`, `TimedOut`, `InvalidRuntimeOptions`, `NamedEndpointRequired`, `UnsupportedContractVersion`, `EndpointProbeFailed`, `EndpointNotToolEnabled` (the same on `PUT /api/v1/captains/{id}`; MCP `create_captain` / `update_captain` return `ErrorCode` `InvalidArgument` with `Code` = the reason).
**Error:** `409 Conflict` - A captain with that name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Captain`, `Field` `Name`)

Named CLI model validation follows normal Harbor routing and the captain owner's tenant/user scope. A Harbor-required deployment does not require that CLI on the Admiral container. Validation uses a scratch directory and a 30-second process limit; missing/unavailable execution hosts return `RuntimeUnavailable`, while a CLI-rejected model returns `ModelRejected`. An omitted model retains the runtime default. Mux captain validation performs actual backend inference with a bounded 120-second process deadline; endpoint list/show metadata inspection retains a ten-second deadline. An inference timeout remains a validation failure and does not trigger an automatic retry.

```bash
curl -X POST http://localhost:7890/api/v1/captains \
  -H "Content-Type: application/json" \
  -d '{"Name": "captain-1", "Runtime": "ClaudeCode", "Model": "claude-sonnet-4-20250514", "SystemInstructions": "You are a testing specialist. Always run tests before committing."}'
```

---

#### GET /api/v1/captains/{id}

Get a single captain by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `200 OK` - [Captain](#captain), with the `Login` summary when the captain is bound to a runtime login
**Error:** `404` - Captain not found

---

#### GET /api/v1/captains/{id}/first-response

Observed time to first response of a captain over its most recent stage attempts (1.7.0): the window is
`FirstResponseObservationWindow` (default 50). Display only: use it to choose a first-response timeout. Armada never
changes a timeout from it.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `200 OK` - [FirstResponseObservation](#firstresponseobservation): `SubjectId`, `SubjectKind` (`captain`),
`Window`, `Samples`, `P50Ms`, `P95Ms`, `MaxMs` (null with no samples), `ComputedUtc`
**Error:** `404` - Captain not found or out of scope

---

#### GET /api/v1/captains/{id}/stage-speed

Observed stage duration of a captain per employee over its most recent completed stages (1.7.0): the window is
`StageDurationObservationWindow` (default 50) per employee. Evaluation runs and attempts that did not complete are left
out. Routing prefers the faster of otherwise equal captains and the `Fastest` strategy ranks by it (see
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#speed)). Cached for 60 seconds.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `200 OK` - [CaptainStageSpeed](#captainstagespeed); `Employees` is empty when the captain has no completed
stages
**Error:** `404` - Captain not found or out of scope

---

#### GET /api/v1/stage-speed

Observed stage duration per employee of every captain with completed stages in the caller's tenant (every tenant for an
administrator), 1.7.0. The captain list shows the *slow* chip from it. Cached for 60 seconds.

**Permission:** Authenticated

**Response:** `200 OK` - [StageSpeedReport](#stagespeedreport)

---

#### GET /api/v1/captains/{id}/tools

Describe the tool sources and tools available through a specific captain, including runtime-specific availability notes.
`Servers` lists the tool sources (at most 256; a runtime configuration with more is a `400` with `Data.Code`
`CollectionLimitExceeded`, never a silent cut). `Tools` is one page (`EnumerationResult<CaptainToolSummary>`) ordered by
source kind, source, and name; `ToolCount`, `McpToolCount`, and `RuntimeBuiltInToolCount` count the whole inventory. The
runtime is probed once and the snapshot (`SnapshotUtc`) is reused for 60 seconds so reading further pages does not
probe again; `refresh=true` probes again. `POST /api/v1/captains/{id}/tools/enumerate` takes the same query
(`CaptainToolsQuery`: `MaxResults`, `Skip`, `ContinuationToken`, `SourceKind`, `Refresh`) in the JSON body.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Query Parameters:** `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`, `sourceKind` (`McpServer`,
`RuntimeBuiltIn`, or `Internal`; filters `Tools` before counting), `refresh` (`true` to probe again).

**Response:** `200 OK`

```json
{
  "CaptainId": "cpt_abc123",
  "CaptainName": "captain-1",
  "Runtime": "Mux",
  "ToolsAccessible": true,
  "AvailabilityVerified": true,
  "AvailabilitySource": "mux-probe",
  "Summary": "Mux probe succeeded and the endpoint reported tool calling enabled.",
  "EndpointName": "local-codex",
  "ToolsEnabled": true,
  "EffectiveToolCount": 42,
  "ArmadaToolCount": 37,
  "AskApprovalGated": true,
  "Servers": [],
  "ToolCount": 37,
  "McpToolCount": 37,
  "RuntimeBuiltInToolCount": 0,
  "SnapshotUtc": "2026-10-28T12:00:00Z",
  "Tools": {
    "MaxResults": 10,
    "Skip": 0,
    "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
    "TotalRecords": 37,
    "Objects": [
      {
        "Name": "get_status",
        "Description": "Get current Admiral status snapshot",
        "InputSchemaJson": "{\"type\":\"object\",\"properties\":{}}",
        "RegistrationSource": "armada",
        "SourceKind": "McpServer"
      }
    ]
  }
}
```

**Error:** `400` - Unknown `sourceKind`, a malformed body (POST), or more than 256 tool sources (`CollectionLimitExceeded`)
**Error:** `404` - Captain not found

---

#### PUT /api/v1/captains/{id}

Update a captain's name, runtime, or model. `tenantId`, `userId`, `createdUtc`, `CliPermissionPolicy` (change it with
[`PUT /api/v1/captains/{id}/cli-permission-policy`](#put-apiv1captainsidcli-permission-policy)), and the operational
fields (state, current mission and dock, process, recovery attempts, quarantine, heartbeats) are preserved.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Request Body:**
```json
{
  "name": "captain-bravo",
  "runtime": "Codex",
  "model": "gpt-5.4",
  "systemInstructions": "Focus on code quality and always run linting before commits."
}
```

**Response:** `200 OK` - [Captain](#captain)
**Error:** `400 Bad Request` - Invalid or unavailable model
**Error:** `404` - Captain not found
**Error:** `409 Conflict` - Another captain already has that name (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Captain`, `Field` `Name`)

```bash
curl -X PUT http://localhost:7890/api/v1/captains/cpt_abc123 \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <token>" \
  -d '{"name": "captain-bravo", "runtime": "Codex"}'
```

---

#### PUT /api/v1/captains/{id}/cli-permission-policy

Set or clear the captain's CLI tool permission policy: how the CLI's own tools (shell commands, web fetches, file tools
outside the accepted edits) are permitted on its missions and conversation turns. `null` clears it, so the next level of the
resolution order applies (the server default). The policy of the employee that runs on the captain wins over it. For
turns a captain-level `Bypass` is honored only when `Permissions.TurnDefaultPolicy` is `Bypass`. See [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions).

**Permission:** TenantAdmin (a global admin, or a tenant admin of the captain's tenant)

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Request Body:** [CliPermissionPolicyUpdateRequest](#clipermissionpolicyupdaterequest)

```json
{ "Policy": "ApproveInArmada" }
```

**Response:** `200 OK` - [Captain](#captain)
**Error:** `403` - Not an admin of the captain's tenant; `404` - Captain not found (or in another tenant)

```bash
curl -X PUT http://localhost:7890/api/v1/captains/cpt_abc123/cli-permission-policy \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <token>" \
  -d '{"Policy": "Refuse"}'
```

---

#### POST /api/v1/captains/{id}/unquarantine

Lift a captain's quarantine, returning it to `Idle` and clearing the quarantine deadline and reason.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `200 OK` - [Captain](#captain) (with `State: "Idle"`). When the captain is not quarantined, returns `{ "Status": "not_quarantined", "CaptainId": "cpt_abc123" }` and makes no change.

**Error:** `404` - Captain not found

---

#### POST /api/v1/captains/{id}/stop

Stop a running captain through its owning lifecycle. The captain is recalled to idle only after exit is confirmed; a Harbor process handle is never treated as an Admiral-local PID.

The mission the captain was running is set to `Cancelled` with failure kind `OperatorAction`, and its failure reason records who stopped it, through which surface, and when (for example `Stopped by operator (usr_...) via stop_captain (REST) at 2026-10-28T02:37:59Z.`). A `mission.stopped_by_operator` event carries the same data. Before the dock is reclaimed, uncommitted work in it is committed to the mission branch as `WIP: preserved on operator stop` and pushed, best effort; the commit hash is added to the failure reason and the event.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "stopped"
}
```

**Errors:** `404` - Captain not found; `409 Conflict` - exit was not confirmed or the captain is reserved by another coordinated session. An unconfirmed stop retains the captain/mission assignment and returns remediation.

---

#### GET /api/v1/captains/{id}/log

Returns the current session log for a captain. The captain's `.current` pointer file is resolved to find the active mission's log file. Supports pagination via query parameters.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Query Parameters:**
| Parameter | Type | Default | Description |
|---|---|---|---|
| `lines` | integer | 100 | Number of lines to return |
| `offset` | integer | 0 | Line offset (0-based, skip this many lines from start) |

**Response:** `200 OK`

```json
{
  "CaptainId": "cpt_abc123",
  "Log": "[2026-03-07] Processing task...\nRunning tests...\n...",
  "Lines": 100,
  "TotalLines": 203
}
```

If the captain has no active log (no pointer file or target file missing), returns an empty log:

```json
{
  "CaptainId": "cpt_abc123",
  "Log": "",
  "Lines": 0,
  "TotalLines": 0
}
```

**Error:** `404` - Captain not found

```bash
curl http://localhost:7890/api/v1/captains/cpt_abc123/log?lines=200 \
  -H "Authorization: Bearer <token>"
```

---

#### DELETE /api/v1/captains/{id}

Delete a captain. Blocked if the captain is currently working or has active missions.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Response:** `204 No Content`
**Error:** `404` - Captain not found
**Error:** `409 Conflict` - Cannot delete captain while state is Working. Stop the captain first.
**Error:** `409 Conflict` - Cannot delete captain with active missions in Assigned or InProgress status. Cancel or complete them first.

---

#### `POST /api/v1/captains/delete/multiple`

Batch delete multiple captains from the database by ID. Captains that are Working or have active missions are skipped. Returns a summary of deleted and skipped entries. `Ids` may hold at most 1000 entries; more is a `400` with `Data.Code` `CollectionLimitExceeded` and nothing is deleted, which also bounds `Skipped`. **This cannot be undone.**

**Permission:** TenantAdmin

**Request Body:**

```json
{
  "Ids": ["cpt_abc123", "cpt_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found", "Cannot delete captain while state is Working", or "Cannot delete captain with N active mission(s)").

---

### Runtime Logins

A runtime login (`rlg_` prefix) is one vendor account for one harness (Claude Code, Codex, Gemini, Antigravity, Cursor,
OpenCode, Pi or Mux) on one host: the Admiral host or a Harbor. A captain bound to a login (`Captain.LoginId`) runs as
that account; a captain with no login uses the host default login exactly as in 1.5.0. Several captains may share one
login, and then share its quota and its cooldowns.

A login is a pointer to a CLI config directory on its host plus what Armada observed about it (account email,
organization, plan, status, expiry). Subscription tokens stay where the vendor CLI keeps them and are never read into
the Admiral. An API key (mode `ApiKey`) is accepted once, written on the login's host with owner-only access, and never
stored by the Admiral, returned, logged, sent in events or kept in request history: responses carry only `HasApiKey`,
the four-character `ApiKeyPreview` and `ApiKeyUpdatedUtc`. The request body of `PUT /api/v1/runtime-logins/{id}/api-key`
is replaced in request history by `[REDACTED: write-only secret]`, and an `apiKey` field in any other JSON body is
redacted as before.

Account emails follow the `RuntimeLogins.IdentityDisplay` setting on every response: `Full` (default) shows the email
as observed, `Masked` shows the first character and the domain (`personal@example.com` becomes `p***@example.com`).

**Scope and permissions.** Reads (list, enumerate, summary, get, usage, captains) need captain read permission (any authenticated
caller). Writes and host operations (create, update, delete, adopt, import, api-key, drain, verify, sign-in, discover)
need captain write permission (`TenantAdmin`). Every route is tenant scoped: a global administrator sees every tenant,
everyone else sees only their own tenant's logins, and a login (or Harbor) of another tenant is `404`.

| Method | Path | Permission | Purpose |
|---|---|---|---|
| GET | `/api/v1/runtime-logins` | Authenticated | One page of logins; filters in the querystring |
| POST | `/api/v1/runtime-logins/enumerate` | Authenticated | One page of logins; `RuntimeLoginEnumerateRequest` body |
| GET | `/api/v1/runtime-logins/summary` | Authenticated | Every matching login aggregated: counts, attention, closest to each limit |
| POST | `/api/v1/runtime-logins` | TenantAdmin | Create a login |
| GET | `/api/v1/runtime-logins/discover` | TenantAdmin | List untracked login locations on a host |
| POST | `/api/v1/runtime-logins/adopt` | TenantAdmin | Track a discovered login and verify it |
| GET | `/api/v1/runtime-logins/{id}` | Authenticated | Get one login |
| PUT | `/api/v1/runtime-logins/{id}` | TenantAdmin | Update a login (omitted fields keep their values) |
| DELETE | `/api/v1/runtime-logins/{id}` | TenantAdmin | Delete a login, moving or unbinding its captains |
| POST | `/api/v1/runtime-logins/{id}/verify` | TenantAdmin | Probe the login on its host now |
| GET | `/api/v1/runtime-logins/{id}/sign-in` | TenantAdmin | Sign-in commands for the login's host |
| POST | `/api/v1/runtime-logins/{id}/open-terminal` | TenantAdmin | Open a terminal running the sign-in command on the login's host |
| GET | `/api/v1/runtime-logins/{id}/usage` | Authenticated | Latest usage of the accounts its captains report |
| GET | `/api/v1/runtime-logins/{id}/captains` | Authenticated | One page of the captains bound to the login |
| POST | `/api/v1/runtime-logins/{id}/captains/enumerate` | Authenticated | The POST form of the captains route |
| POST | `/api/v1/runtime-logins/{id}/import` | TenantAdmin | Copy a credential into the login's directory, then verify |
| PUT | `/api/v1/runtime-logins/{id}/api-key` | TenantAdmin | Set the API key (write-only; returns the preview) |
| POST | `/api/v1/runtime-logins/{id}/drain` | TenantAdmin | Stop new missions on the login and report what still runs |

**Host operations.** Verify, sign-in, open-terminal, discover, adopt, import and API key writes run on the login's host (the Admiral,
or its Harbor over the Harbor link). When this Admiral has no host-side login operations registered, or no host can
store an API key, these routes answer `503` with `Data.Code` `RuntimeLoginOperationsUnavailable` and a message that
says what to do; when the login's Harbor is offline or too old they answer `503` with `Data.Code`
`RuntimeLoginUnavailable`.

**Errors.** Every route uses the standard error envelope. `Data` is a `RuntimeLoginErrorDetail` (`Code`, `LoginId`,
`Reason`, `CaptainIds`, `RunningMissionIds`) for the login-specific cases:

| Status | `Data.Code` | When |
|---|---|---|
| 400 | (none) | Malformed JSON (with `Data` a `JsonValueError`), a missing `Name` or (on create) `Runtime`, an unknown enum value, a `ConfigDirectory` the Admiral host cannot use (relative, or missing outside the home and `ManagedRoot`), `MaxConcurrentMissions` outside 1 to 64, paging outside 1..1000, a runtime that is not a harness (`ApiEndpoint`, `Custom`), or a mode and directory that disagree |
| 400 | `RuntimeLoginMismatch` | Changing the runtime or host while captains are bound, or a replacement login whose runtime or host differs from the captains' (`Reason` names the mismatch) |
| 400 | `RuntimeLoginConflict` | The runtime's configuration conflicts with the login (for example an option the harness cannot isolate) |
| 401 / 403 | (none) | Not authenticated, or a write without tenant admin |
| 409 | `RuntimeLoginUnsupportedOnHost` | The login's host cannot carry out the operation: it cannot open a sign-in terminal, or its Harbor lacks a capability the operation needs |
| 404 | (none) | The login, or a named Harbor, does not exist in the caller's scope |
| 409 | `DuplicateEntity` | Another login of the tenant has that name on the same host and runtime |
| 409 | `RuntimeLoginInUse` | Delete with bound captains and neither `replacementLoginId` nor `unbind=true` (`CaptainIds` lists them) |
| 409 | `RuntimeLoginBusy` | Sign-in, import, key rotation or a directory change while missions run on the login (`RunningMissionIds` lists them); drain the login and retry when idle |
| 503 | `RuntimeLoginOperationsUnavailable` | No host-side login operations on this Admiral |
| 503 | `RuntimeLoginUnavailable` | The login's host cannot be reached |

**CLI.** `armada runtime-login list|show|add|update|remove|verify|sign-in|discover|adopt|import|set-key|drain`
covers every route above; each takes a login ID or name and `--json`. `armada runtime-login add personal --runtime
claude` creates the login, prints the sign-in commands for the host's shell, and verifies when you press Enter (or pass
`--verify`). `set-key` and `add --api-key-stdin` read the API key from standard input only, never from an argument
(`armada runtime-login set-key billing < key.txt`), and print only its preview. `armada runtime-login remove <login>
--replacement <login>` or `--unbind` handles bound captains; without a terminal it needs `--yes`. Exit codes are listed
in [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md#scripting-the-cli). `armada captain add|update --login <id|name>` binds a
captain (`--host-default` unbinds it), and `armada captain list --login <id|name>` filters by login and shows a Login
column. Over REST, `PUT /api/v1/captains/{id}` with `{"LoginId": null}` (or `""`) unbinds a captain and keeps its other
fields; an omitted `LoginId` keeps the binding. The .NET client sends that body with
`client.Captains.ClearLoginAsync(id)`, because `Captains.UpdateAsync` omits null members.

#### GET /api/v1/runtime-logins

One page of logins in the caller's scope.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters) (`maxResults` 1 to 1000 default 10, `skip`, `continuationToken`,
`order`, `createdAfter`, `createdBefore`), plus:

| Parameter | Type | Description |
|---|---|---|
| `runtime` | string | Only logins for this runtime (`AgentRuntimeEnum`) |
| `harborId` | string | Only logins on this Harbor |
| `admiralHostOnly` | bool | Only logins on the Admiral host |
| `status` | string | Login status: `Unverified`, `SignedIn`, `SignedOut`, `Expired`, `Unreachable`, `Error` |
| `name` | string | Name contains, without regard to case |
| `accountEmail` | string | Account email equals, without regard to case |
| `active` | bool | Only active (`true`) or inactive (`false`) logins |
| `sortBy` | string | `CreatedUtc` (default), `Name`, `LastVerifiedUtc`, `LoginExpiresUtc` or `Usage`; `order` sets the direction (`CreatedAscending` ascending, `CreatedDescending` descending). See [runtime login sort keys](#runtime-login-sort-keys) |
| `includeUsage` | bool | `true` adds `Usage` (a [RuntimeLoginUsageSummary](#runtimeloginusagesummary)) to each row, so one call shows every login's plan usage; default `false` (rows carry no `Usage` field) |

##### Runtime login sort keys

| `sortBy` | Orders by | Unknown values | Notes |
|---|---|---|---|
| `CreatedUtc` | Creation time | | Default |
| `Name` | Display name | | |
| `LastVerifiedUtc` | Last completed check (signed in, signed out or expired) | First ascending, last descending | |
| `LoginExpiresUtc` | Sign-in expiry | Last in both directions | Soonest first with `order=CreatedAscending` (1.6.0) |
| `Usage` | Percent used of the binding plan window: the higher of `Usage.FiveHourUsedPercent` and `Usage.WeeklyUsedPercent` | Last in both directions (nothing captured, or an API-key login without plan windows) | Most used first by default, least used first with `order=CreatedAscending`. The Admiral ranks every login that matches the filters before paging, so pages are stable; rows carry `Usage` only with `includeUsage=true`. More than 10,000 matching logins is `400` (narrow the filters) (1.6.0) |

The login id breaks ties in the same direction, so consecutive pages never overlap or skip a row.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[RuntimeLogin](#runtimelogin)\>

```bash
curl "http://127.0.0.1:7890/api/v1/runtime-logins?runtime=ClaudeCode&status=SignedIn&includeUsage=true" -H "Authorization: Bearer YOUR_TOKEN"
```

#### POST /api/v1/runtime-logins/enumerate

The same page with a JSON body. `RuntimeLoginEnumerateRequest` is the shared [EnumerationQuery](#enumerationquery)
(`MaxResults`, `Skip`, `ContinuationToken`, `Order`, `CreatedAfter`, `CreatedBefore`, `Status` as the login status) plus `Runtime`,
`HarborId`, `AdmiralHostOnly`, `Name`, `AccountEmail`, `Active`, `SortBy` (any [sort key](#runtime-login-sort-keys)) and
`IncludeUsage` (as on the list route).
Querystring values override the body.

```json
{ "MaxResults": 25, "Runtime": "Codex", "Active": true, "SortBy": "Name", "Order": "CreatedAscending" }
```

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[RuntimeLogin](#runtimelogin)\>

#### GET /api/v1/runtime-logins/summary

Every login that matches the filters, aggregated in one small read (the dashboard's and the mobile app's Logins
summary strip): counts by status, harness and host, the logins that need attention (most urgent first, at most 25
named, `AttentionCount` counts them all) and the active login closest to its weekly and to its five-hour limit. A
drained login is never the closest. Filters are the list route's (`runtime`, `harborId`, `admiralHostOnly`, `status`,
`name`, `accountEmail`, `active`); paging, sort and `includeUsage` are ignored. Account emails follow
`RuntimeLogins.IdentityDisplay`. More matching logins than the usage sort limit (default 10,000) is `400`.

**Permission:** Authenticated (tenant scoped)

**Response:** `200 OK` - [RuntimeLoginOverview](#runtimeloginoverview)

```bash
curl "http://127.0.0.1:7890/api/v1/runtime-logins/summary" -H "Authorization: Bearer YOUR_TOKEN"
```

```json
{
  "Total": 3, "Active": 3, "SignedIn": 2,
  "ByStatus": [{ "Status": "SignedIn", "Count": 2 }, { "Status": "SignedOut", "Count": 1 }],
  "ByRuntime": [{ "Runtime": "ClaudeCode", "Count": 2, "SignedIn": 2 }, { "Runtime": "Codex", "Count": 1, "SignedIn": 0 }],
  "ByHost": [{ "HarborId": null, "HostName": "Admiral", "Count": 3, "SignedIn": 2 }],
  "AttentionCount": 1,
  "Attention": [{ "Login": { "Id": "rlg_abc123", "Name": "work", "AccountEmail": "work@example.net", "Status": "SignedOut", "Active": true }, "Reason": "SignedOut", "LoginExpiresUtc": null }],
  "ClosestWeekly": { "Login": { "Id": "rlg_def456", "Name": "personal", "AccountEmail": "personal@example.com" }, "LeftPercent": 12, "ResetsUtc": "2026-12-02T00:00:00Z" },
  "ClosestFiveHour": { "Login": { "Id": "rlg_ghi789", "Name": "foundation", "AccountEmail": "foundation@example.org" }, "LeftPercent": 38, "ResetsUtc": "2026-11-28T15:00:00Z" },
  "ExpiryWarningDays": 7, "ComputedUtc": "2026-11-28T10:00:00Z", "TotalMs": 4.2
}
```

#### POST /api/v1/runtime-logins

Create a login in the caller's tenant. It starts `Unverified`: sign it in on its host (see
[sign-in](#get-apiv1runtime-loginsidsign-in)), then [verify](#post-apiv1runtime-loginsidverify) it.

**Permission:** TenantAdmin

**Request Body:** `RuntimeLoginRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Display name, 1 to 64 characters, unique per tenant, host and runtime |
| `Runtime` | string | yes | Harness (`AgentRuntimeEnum`); `400` when omitted. `ApiEndpoint` and `Custom` are refused |
| `HarborId` | string? | no | Harbor that hosts the login (must be in the caller's tenant); omit for the Admiral host |
| `Mode` | string | no | `HostDefault` (the CLI's default location), `ConfigDirectory` (default; a directory of its own) or `ApiKey` |
| `ConfigDirectory` | string? | no | CLI config directory on the host, in the host's form (for example `~/.armada/logins/personal`). Omitted, the host picks the managed directory `<ManagedRoot>/<login id>`: at sign-in for `ConfigDirectory` mode, when the key is written for `ApiKey` mode. On the Admiral host a relative path, or a missing directory outside the host user's home and `ManagedRoot`, is `400` on create and update |
| `apiKey` | string? | no | Write-only API key for `ApiKey` logins, written on the login's host; never returned or stored by the Admiral |
| `MaxConcurrentMissions` | int? | no | Most missions at once across every captain on the login, 1 to 64; omit for unlimited |
| `Notes` | string? | no | Operator notes |
| `Active` | bool | no | Whether the login accepts new missions; default `true` |

```json
{ "Name": "Personal", "Runtime": "ClaudeCode", "Mode": "ConfigDirectory", "ConfigDirectory": "~/.armada/logins/personal" }
```

**Response:** `201 Created` - [RuntimeLogin](#runtimelogin)

#### GET /api/v1/runtime-logins/discover

List login locations on the Admiral host, or on the Harbor named by `harborId`, that Armada does not track yet.
Read-only: nothing is created or moved.

**Permission:** TenantAdmin

**Query Parameters:** `harborId` (optional; omit for the Admiral host)

**Response:** `200 OK` - `RuntimeLoginDiscoveryResult`: `HarborId`, `DiscoveredUtc` and `Candidates` (at most 256
`RuntimeLoginCandidate` rows: `Runtime`, `HarborId`, `Mode`, `ConfigDirectory`, `Status`, `AccountEmail` per the
identity display setting, `AccountPlan`, `ProbedUtc`).

#### POST /api/v1/runtime-logins/adopt

Track a discovered login in the caller's tenant and verify it. The source directory is used in place, never moved.

**Permission:** TenantAdmin

**Request Body:** `RuntimeLoginAdoptRequest`: `Name` (required), `Runtime`, `HarborId`, `Mode` (default
`HostDefault`), `ConfigDirectory`.

```json
{ "Name": "Work", "Runtime": "Codex", "Mode": "ConfigDirectory", "ConfigDirectory": "~/.armada/logins/work" }
```

**Response:** `201 Created` - [RuntimeLogin](#runtimelogin)

#### GET /api/v1/runtime-logins/{id}

One login: host, mode, directory, observed account (email per the identity display setting, organization, plan),
status, expiry and renewal state. Never a credential.

**Permission:** Authenticated

**Response:** `200 OK` - [RuntimeLogin](#runtimelogin); `404` when missing or in another tenant

#### PUT /api/v1/runtime-logins/{id}

Update a login with a `RuntimeLoginRequest`. Omitted (null) fields keep their values; an empty string clears
`ConfigDirectory`, `HarborId` (back to the Admiral host) and `Notes`; `MaxConcurrentMissions` `0` clears the cap.
Changing the mode or directory resets the status to `Unverified`. Changing the runtime or host while captains are bound
is `400` (`RuntimeLoginMismatch`). Setting `Active` to `false` stops new missions on the login; `true` reactivates a
drained login.

**Permission:** TenantAdmin

```json
{ "Notes": "Shared by the review captains", "MaxConcurrentMissions": 2 }
```

**Response:** `200 OK` - [RuntimeLogin](#runtimelogin)

#### DELETE /api/v1/runtime-logins/{id}

Delete a login. When captains are bound, pass `replacementLoginId` (a login of the same runtime and host) to move
them, or `unbind=true` to return them to the host default login; with neither the delete is `409`
(`RuntimeLoginInUse`, `Data.CaptainIds`). Giving both is `400`. Options come from the querystring or a
`RuntimeLoginDeleteOptions` body (`ReplacementLoginId`, `Unbind`).

**Permission:** TenantAdmin

```bash
curl -X DELETE "http://127.0.0.1:7890/api/v1/runtime-logins/rlg_abc123?replacementLoginId=rlg_def456" -H "Authorization: Bearer YOUR_TOKEN"
```

**Response:** `200 OK` - `RuntimeLoginDeleteResult`: `LoginId`, `ReplacementLoginId` (null when the captains were
unbound or there were none) and `CaptainIds` (the captains that were bound).

#### POST /api/v1/runtime-logins/{id}/verify

Probe the login on its host now and record the observed status, account and expiry.

**Permission:** TenantAdmin

**Response:** `200 OK` - [RuntimeLogin](#runtimelogin) with its observed status; `503` when host operations are
unavailable

#### GET /api/v1/runtime-logins/{id}/sign-in

The exact command that signs this login in on its host. Armada never runs it; the operator does, then verifies.
Asking for the commands writes nothing on the host. A login with no directory is assigned
`<ManagedRoot>/<login id>` (stored on the login, returned as `ConfigDirectory`); while that directory does not exist,
each command starts by creating it owner-only, so it appears only when the sign-in runs (1.6.0).

**Permission:** TenantAdmin

**Response:** `200 OK` - `RuntimeLoginSignIn`: `LoginId`, `HostPlatform`, `ConfigDirectory`, `Commands` (one
`{ "Shell": "Posix" | "PowerShell" | "Cmd", "Command": "..." }` per shell the host supports, the host's preferred
shell first: Posix and PowerShell on macOS and Linux, PowerShell and Cmd on Windows),
`Notes` (operator notes in English), `NoteDetails` (the same notes, in the same order, in a localizable form; 1.6.0)
and `CanOpenTerminal` (whether [open-terminal](#post-apiv1runtime-loginsidopen-terminal) can
open a terminal with the command ready: true only when the login's Harbor is connected and advertises
`runtime-login-terminal`, or, for a login on the Admiral host, when `RuntimeLogins.AdmiralOpensSignInTerminal` is true
and the Admiral runs in a desktop session; always false for an API-key login).

```json
{
  "LoginId": "rlg_abc123",
  "HostPlatform": "MacOs",
  "ConfigDirectory": "/Users/example/.armada/logins/rlg_abc123",
  "Commands": [
    { "Shell": "Posix", "Command": "CLAUDE_CONFIG_DIR=/Users/example/.armada/logins/rlg_abc123 CLAUDE_SECURESTORAGE_CONFIG_DIR=/Users/example/.armada/logins/rlg_abc123 ANTHROPIC_CONFIG_DIR=/Users/example/.armada/logins/rlg_abc123/anthropic claude auth login --email personal@example.com" },
    { "Shell": "PowerShell", "Command": "$env:CLAUDE_CONFIG_DIR = '/Users/example/.armada/logins/rlg_abc123'; $env:CLAUDE_SECURESTORAGE_CONFIG_DIR = '/Users/example/.armada/logins/rlg_abc123'; $env:ANTHROPIC_CONFIG_DIR = '/Users/example/.armada/logins/rlg_abc123/anthropic'; claude auth login --email personal@example.com" }
  ],
  "Notes": [ "Armada does not run this command. Run it in a terminal on the login's MacOs host, finish the sign-in, then choose Verify." ],
  "NoteDetails": [
    {
      "Key": "runtimeLogins.signIn.runOnPlatformHost",
      "Template": "Armada does not run this command. Run it in a terminal on the login's {{platform}} host, finish the sign-in, then choose Verify.",
      "Parameters": { "platform": "MacOs" },
      "Text": "Armada does not run this command. Run it in a terminal on the login's MacOs host, finish the sign-in, then choose Verify."
    }
  ],
  "CanOpenTerminal": false
}
```

Each `NoteDetails` entry is a `RuntimeLoginSignInNote`: `Key` (stable, `runtimeLogins.signIn.*`), `Template` (the
English text with `{{name}}` placeholders, which is also the phrase key of the shared i18n catalog (`/dashboard/i18n/`),
translated in every locale), `Parameters` (placeholder values that are never translated: `platform`, `runtime`,
`email`) and `Text` (the English text, the same as the matching `Notes` entry). A client localizes a note by
translating `Template` and filling in `Parameters`, and falls back to `Text`. A Harbor that predates note keys sends
English text only; the Admiral keys the notes it recognizes and leaves `Key` and `Template` null on the rest.

| Key | Parameters | When |
|---|---|---|
| `runtimeLogins.signIn.apiKeyNoSignIn` | | API-key login |
| `runtimeLogins.signIn.muxNoSignIn` | | Mux |
| `runtimeLogins.signIn.noSignInCommand` | `runtime` | A harness without a sign-in command |
| `runtimeLogins.signIn.cmdOmitted` | | The cmd command was left out (the directory holds `%` or `!`) |
| `runtimeLogins.signIn.runOnHost`, `runtimeLogins.signIn.runOnPlatformHost` | `platform` (the second) | Always: Armada does not run the command |
| `runtimeLogins.signIn.hostDefault` | | Host default login |
| `runtimeLogins.signIn.claudeEmailHint` | `email` | Claude Code with an email-shaped name |
| `runtimeLogins.signIn.codexDeviceAuth`, `geminiGoogle`, `antigravityCode`, `cursorUnverified`, `piLogin` | | Per harness |
| `runtimeLogins.signIn.confirmAccount` | | Browser sign-ins (every harness except Mux, Pi and OpenCode) |

#### POST /api/v1/runtime-logins/{id}/open-terminal

Open a terminal on the login's host desktop that runs its sign-in command, so the operator can finish the sign-in
there, then [verify](#post-apiv1runtime-loginsidverify). The host creates the login's directory owner-only when it is
missing, as a sign-in does. Offer it only when the sign-in guidance reports `CanOpenTerminal`. A login on a Harbor
needs a connected Harbor that advertises `runtime-login-terminal` (a 1.6.0 tray Harbor with a desktop session). A login
on the Admiral host is refused unless `RuntimeLogins.AdmiralOpensSignInTerminal` is true (default false, because an
Admiral usually runs as a service, in a container or on a remote server) and the Admiral runs in a desktop session.

**Permission:** TenantAdmin

**Request body:** none.

**Response:** `200 OK` - `RuntimeLoginTerminalResult`: `LoginId`, `HarborId` (null for the Admiral host),
`HostPlatform`, `Opened`, `Message` (why no terminal started, null when one did), `Command` (the command the terminal
runs, to copy when it did not open) and `WorkingDirectory`. A host that tried and could not start a terminal (no desktop
session, no terminal program) answers `200` with `Opened` false.

```json
{
  "LoginId": "rlg_abc123",
  "HarborId": "hbr_abc123",
  "HostPlatform": "MacOs",
  "Opened": true,
  "Message": null,
  "Command": "/Users/example/.armada/launchers/sign-in-claudecode-1a2b3c4d5e6f.command",
  "WorkingDirectory": "/Users/example/.armada/logins/rlg_abc123"
}
```

**Errors:** `400` for an API-key login (it needs no sign-in); `404` for a login outside the caller's tenant; `409` with
`Data.Code` `RuntimeLoginUnsupportedOnHost` when the host cannot open sign-in terminals; `409` when the login's Harbor
is not connected; `503` (`RuntimeLoginOperationsUnavailable`) when this Admiral has no host-side login operations.

#### GET /api/v1/runtime-logins/{id}/usage

The latest usage snapshot for each account observed under this login (five-hour, weekly and model windows, band,
freshness). A snapshot belongs to the login it was captured under: after a captain is bound to another login, the
usage it reported before stays with the login it was captured under, and the new login shows only what is captured
under it.

**Permission:** Authenticated

**Response:** `200 OK` - `RuntimeLoginUsage`: `LoginId`, `CaptainIds` (bound captains read, at most 100), `Snapshots`
(at most 100 [UsageSnapshotView](#account-usage) rows, newest first) and `EvaluatedUtc`. `Snapshots` is empty when
nothing was captured under this login yet, for example a login that was just added and bound.

#### GET /api/v1/runtime-logins/{id}/captains

One page of the captains that run as this login, ordered by name. Regular users see only their own captains. Each
captain carries its `Login` summary.

**Permission:** Authenticated

**Query Parameters:** `maxResults` (1 to 1000, default 25), `skip`, `continuationToken`

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Captain](#captain)\>

#### POST /api/v1/runtime-logins/{id}/captains/enumerate

The POST form of the captains route, for clients that page with a body. Same ordering, scope and response.

**Permission:** Authenticated

**Request Body:** `EnumerationQuery` (optional): `MaxResults` (1 to 1000, default 25), `Skip`, `ContinuationToken`. Querystring values
override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Captain](#captain)\>

#### POST /api/v1/runtime-logins/{id}/import

Copy the host's current login (`Source` `CurrentLogin`, default) or a credential file on the host (`Source`
`CredentialFile` with `Path`) into this login's directory, never moving or editing the source, then verify. `409`
(`RuntimeLoginBusy`) while missions run on the login.

**Permission:** TenantAdmin

**Request Body:** `RuntimeLoginImportRequest` (optional): `Source`, `Path`

**Response:** `200 OK` - [RuntimeLogin](#runtimelogin)

#### PUT /api/v1/runtime-logins/{id}/api-key

Write-only. Send the key once; it is written on the login's host with owner-only access and takes effect at the next
launch. The login's mode must be `ApiKey` (otherwise `400`). A login with no `ConfigDirectory` gets the managed directory
`<ManagedRoot>/<login id>` on its host first. `409` (`RuntimeLoginBusy`) while missions run on the login; `503` when no
host can store the key. The request body is never recorded in request history.

**Permission:** TenantAdmin

**Request Body:** `RuntimeLoginApiKeyRequest`

```json
{ "apiKey": "YOUR_API_KEY" }
```

**Response:** `200 OK` - `RuntimeLoginApiKeyResult`: `LoginId`, `HasApiKey`, `ApiKeyPreview` (last four characters)
and `ApiKeyUpdatedUtc`. Never the key.

#### POST /api/v1/runtime-logins/{id}/drain

Stop new missions on the login (it becomes inactive) and report the missions still running. While the login is
inactive, admission holds every new mission whose captains are all on it with the blocker `LoginInactive` (the one
dispatcher re-evaluates it on every pass; nothing is cancelled). The call is idempotent: draining an already inactive
login changes nothing and reports the current state, so poll it until `Idle` is true, then sign in, import, rotate the
key or delete. Reactivate with `PUT` and `"Active": true`, which wakes dispatch so held missions are admitted.

**Permission:** TenantAdmin

**Response:** `200 OK` - `RuntimeLoginDrainResult`:

| Field | Type | Description |
|---|---|---|
| `LoginId` | string | `rlg_` prefix |
| `Active` | bool | Always false after a drain |
| `Changed` | bool | True when this call made the login inactive, false when it already was |
| `RunningMissionIds` | string[] | Missions still running on the login's captains (at most 1000) |
| `RunningMissionCount` | int | Full count of running missions, even when the list is truncated |
| `Idle` | bool | True when no mission runs on the login |
| `HoldReasonCode` | string | `LoginInactive`, the reason new missions on the login wait with |
| `CheckedUtc` | datetime | When the running missions were counted |

```json
{ "LoginId": "rlg_work", "Active": false, "Changed": true, "RunningMissionIds": ["msn_a1"], "RunningMissionCount": 1,
  "Idle": false, "HoldReasonCode": "LoginInactive", "CheckedUtc": "2026-11-28T10:00:00Z" }
```

#### RuntimeLogin

| Field | Type | Description |
|---|---|---|
| `Id` | string | `rlg_` prefix |
| `TenantId`, `UserId` | string? | Owning tenant and creating user |
| `Name` | string | Display name, unique per tenant, host and runtime |
| `Runtime` | [AgentRuntimeEnum](#agentruntimeenum) | Harness |
| `HarborId` | string? | Harbor that hosts the login; null for the Admiral host |
| `HostName` | string | Host label for display (1.6.0): the Harbor's name, or `Admiral` for the Admiral host (the Harbor id when the Harbor no longer exists). On every list, enumerate and read response; ignored on input |
| `HostPlatform` | string | Host platform observed at the last probe (`Unknown` until then) |
| `Mode` | string | `HostDefault`, `ConfigDirectory` or `ApiKey` |
| `ConfigDirectory` | string? | Config directory on the host, in the host's form |
| `HasApiKey`, `ApiKeyPreview`, `ApiKeyUpdatedUtc` | bool, string?, datetime? | Whether a key is stored on the host, its last four characters, and when it was set. `apiKey` is accepted on input only and is never present in a response (not even as null) |
| `AccountEmail`, `AccountOrganization`, `AccountPlan` | string? | What the harness reported; the email follows `RuntimeLogins.IdentityDisplay` |
| `Status` | string | `Unverified`, `SignedIn`, `SignedOut`, `Expired`, `Unreachable` or `Error` |
| `StatusDetail` | string? | Detail of the last observation |
| `LoginExpiresUtc`, `LastVerifiedUtc` | datetime? | Sign-in expiry (cleared when a check finds the login signed out) and the last completed check: one that found the login signed in, signed out or expired. Unreachable and Error leave it |
| `LastRenewedUtc`, `LastRenewalAttemptUtc`, `LastRenewalOutcome`, `RenewalFailureStreak` | | Idle renewal state |
| `MaxConcurrentMissions` | int? | Cap across every captain on the login; null is unlimited |
| `Notes` | string? | Operator notes |
| `Active` | bool | Whether new missions may start on the login |
| `CreatedUtc`, `LastUpdateUtc` | datetime | Timestamps |
| `Usage` | [RuntimeLoginUsageSummary](#runtimeloginusagesummary)? | Only on list and enumerate rows requested with `includeUsage`; absent otherwise |

#### RuntimeLoginUsageSummary

Compact usage of a login, from the newest usage snapshot captured under the login (whole-account windows only, not
per-model ones). Percentages and times only; no account keys. A snapshot a captain reported while bound to another
login never counts here. A login with nothing captured under it yet has `Band` `Unknown`, `Stale` true and
`SnapshotCount` 0.

| Field | Type | Description |
|---|---|---|
| `FiveHourUsedPercent`, `FiveHourResetsUtc` | double?, datetime? | Five-hour window percent used (0 to 100) and its reset |
| `WeeklyUsedPercent`, `WeeklyResetsUtc` | double?, datetime? | Weekly window percent used (0 to 100) and its reset |
| `RemainingPercent` | double? | 100 minus the higher of the two, or null when neither is known |
| `Band` | string | `Comfortable` (remaining at or above `UsageSelection.ComfortableHeadroomPercent`), `Constrained`, `Blocked` (nothing left) or `Unknown` |
| `ObservedUtc` | datetime? | Newest successful observation |
| `Stale` | bool | The observation is older than twice its capture interval, the last capture failed, or there is none |
| `Status` | string? | Status of the newest capture (`UsageSnapshotStatusEnum`) |
| `SnapshotCount` | int | Account snapshots captured under the login |
| `Groups` | array? | For an account with separate limits per model group (Antigravity), one entry per group: `Key`, `Name`, `FiveHourUsedPercent`, `FiveHourResetsUtc`, `WeeklyUsedPercent`, `WeeklyResetsUtc`. The percents above are then the fullest of any group. Null for every other runtime |

#### RuntimeLoginOverview

Response of [GET /api/v1/runtime-logins/summary](#get-apiv1runtime-loginssummary). Logins are summarized as
[RuntimeLoginSummary](#captain) objects (`Id`, `Name`, `Runtime`, `HarborId`, `HostName`, `Mode`, `AccountEmail`,
`Status`, `Active`); never a credential.

| Field | Type | Description |
|---|---|---|
| `Total`, `Active`, `SignedIn` | int | Matching logins, those that accept new missions, and those whose status is `SignedIn` |
| `ByStatus` | array | `{ Status, Count }` per login status, in status order; statuses with no login are left out |
| `ByRuntime` | array | `{ Runtime, Count, SignedIn }` per harness, most logins first |
| `ByHost` | array | `{ HarborId, HostName, Count, SignedIn }` per host, the Admiral host (`HarborId` null) first |
| `AttentionCount` | int | Logins that need an operator |
| `Attention` | array | At most 25 `{ Login, Reason, LoginExpiresUtc }`, most urgent first: `SignedOut`, `Expired`, `Unreachable`, `Error`, `RenewalFailing` (two or more renewals failed in a row), `Expiring` (within `ExpiryWarningDays`), then by name |
| `ClosestWeekly`, `ClosestFiveHour` | object? | `{ Login, LeftPercent, ResetsUtc }`: the active login with the least allowance left in that window, or null when no active login reports it |
| `ExpiryWarningDays` | int | `RuntimeLogins.ExpiryWarningDays` |
| `ComputedUtc`, `TotalMs` | datetime, double | When the summary was computed and how long it took |

---

### Conversations and executives

People talk to executives in conversations. An executive is an employee with an office (`HasOffice`); every tenant has a built-in
one, and a conversation that names no executive is with it. There is also a direct chat channel to a captain's configured
model. The `/api/v1/ask/...` routes of 1.x were removed in 2.0.0: each answers `410` with its replacement (see
[SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md)).

#### POST /api/v1/captains/{id}/chat

Send a chat turn directly to a captain's configured model (Mux/Ollama endpoints) and return the reply plus per-turn timing and token metrics.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Captain ID (`cpt_` prefix) |

**Request Body:** `CaptainChatRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Message` | string | yes | The new user message to send to the captain's model |
| `History` | array | no | Prior conversation turns (oldest first), excluding the new message |
| `TurnId` | string | no | Client-generated turn id; when set, the reply is also streamed as `conversation.chunk` WebSocket events tagged with this id (to the caller's own sockets only) |
| `ShowThinking` | bool | no | When `true`, ask the runtime to surface the model's reasoning (honored by the Mux runtime) |

**Response:** `200 OK` - `CaptainChatResponse`

```json
{
  "Success": true,
  "Reply": "Here is a summary of the changes...",
  "Model": "gpt-oss:20b",
  "Metrics": {},
  "Error": null,
  "ErrorCode": null,
  "Thinking": null
}
```

The turn runs where a mission for the same captain would: on a connected, eligible Harbor (its output and final message
stream back over the link) or, when there is none and `requireHarborForLaunch` is off, on the Admiral host. ApiEndpoint
captains always run in-process on the Admiral. See [CAPTAINS.md](CAPTAINS.md#where-interactive-turns-run).

A failed turn returns `200` with `Success: false`, the reason in `Error`, and, for failures a client can act on,
`ErrorCode` (`CaptainChatErrorCodeEnum`):

| ErrorCode | Meaning |
|---|---|
| `HarborRequired` | `requireHarborForLaunch` is on, or the turn is bound to one Harbor, and no Harbor could take it. A Harbor that was connected in the last 5 minutes is waited for, up to 30 seconds. `Error` gives the cause: none is paired, the one needed is not connected, none can run the captain, or no slot is free; nothing ran on the Admiral host |
| `RuntimeNotInstalled` | The runtime's CLI is not installed on the Admiral host (and no Harbor ran the turn) |
| `ContextWindowTooSmall` | The prompt and the tools do not fit in the context window of the captain's model. The message gives the window, what is needed, and what to change |
| `HarborLaunchFailed` | The chosen Harbor could not start the captain; `Error` names the Harbor and carries its reason (for example the CLI is not installed there) |

Conversation turns fail the same way: the reason becomes the turn's error message in the conversation.


#### Executives

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/executives/enumerate` | `EmployeeEnumerateRequest` | `200` `EnumerationResult<Employee>`: the employees with an office the caller may see |
| GET | `/api/v1/executives/templates` | | `200` `ExecutiveTemplateList`: `Templates`, each with `Id`, `Title`, `Description`, `PromptTemplateName` and `StandingOrder`, the draft it brings. A template carries no authority |
| POST | `/api/v1/executives/preview` | `ExecutiveCreateRequest`, the name may be missing | `200` `ExecutivePreview`. Writes nothing |
| POST | `/api/v1/executives` | `ExecutiveCreateRequest` | `201` `Employee`. The executive and its authority are stored together or not at all |
| GET | `/api/v1/executives/{id}` | | `200` `Employee`; `404` for an employee without an office |
| GET | `/api/v1/executives/{id}/readiness?captainId=&includeCaptains=` | | `200` `TurnReadiness`: whether a captain can answer the caller now (`Ready`, `Busy`, `Paused`, `SignedOut`, `NoCaptain`), which captain holds it, until when, and who can change it. Read it before sending; a message is accepted in every state. With `includeCaptains=true`, `Captains` lists the captains you may choose for a conversation (`CaptainId`, `CaptainName`, `State`, `UntilUtc`), the soonest answer first |
| PUT | `/api/v1/executives/{id}` | `EmployeeUpdateRequest` | `200` `Employee`, by the rules of `PUT /api/v1/employees/{id}`. `OwnerUserId` names the person it answers to; only a signed-in person may change it or `ParentEmployeeId` |
| DELETE | `/api/v1/executives/{id}?successorId=` | | `200` `Employee` (retired). Its conversations stay and take no more messages. The built-in executive cannot be retired |
| POST | `/api/v1/executives/{id}/members/enumerate` | `EnumerationQuery` | `200` `EnumerationResult<OfficeMember>`, oldest first |
| PUT | `/api/v1/executives/{id}/members/{userId}` | `OfficeMemberRequest { CanApprove }` | `200` `OfficeMember`: adds the person, or changes whether they may approve |
| DELETE | `/api/v1/executives/{id}/members/{userId}` | | `204`; `404` when the person is not a member |

Changing who is in an office is for the executive's owner or a tenant admin, in a signed-in session (a key or token gets `403`
`PersonOnly`).

**Creating an executive.** `ExecutiveCreateRequest` needs only `Name`. With nothing else the executive may do nothing without
asking, answers to the caller, and may use any captain.

| Field | Meaning |
|---|---|
| `Title`, `Description`, `PromptTemplateName` | Left out, those of the template; a blank executive uses `executive.system` |
| `Template` | Id of a template (`VpOfProduct`), or nothing for a blank one |
| `OwnerUserId` | The person it answers to. Only an admin may name somebody else |
| `CaptainPriorities` | The captains it may use, in order. Empty is any. `ChooseCaptain` gets the same captains, so with a starting point each entry names exactly one captain, login or runtime |
| `StartingPoint` | `AskFirst` (no authority, the default), `Dispatch` (`Dispatch`, `ChoosePipeline`, `ChooseCaptain`), `RunATeam` (adds `Hire`, `Retune`, `Retire`) or `Ship` (adds `OpenPullRequest` or `Land`) |
| `Reach` | Fleets and vessels it may work on: `AuthorityScope` entries of kind `Fleet` or `Vessel`, or the value `*`. Needed as soon as an authority needs a place (`400` without it) |
| `ShipBy` | With `Ship`: `OpenPullRequest` (default) or `Land` |
| `HeadcountLimit` | With `RunATeam` and `Ship`: most employees below it (default 5) |
| `StandingOrder`, `StartStandingOrder` | A `StandingOrderRequest` stored with the executive. It is a draft unless `StartStandingOrder` is `true` |
| `Authority` | More `AuthorityGrantRequest` entries. One without scopes gets `Reach`, the captains, or any pipeline or duty |
| `Reason` | Kept with the first revision and the authority |

A token, key or run gets `403` `PersonOnly`. A request that gives authority needs a fresh elevation from every client (`403`
`ElevationRequired`), and the caller must be able to do each act (`403`). Past the plan's limits the answer is `409` with
`Data.Code` `TenantLimitExceeded`, `Data.Kind` `Executives` or `Employees` and `Data.Limit`.

`ExecutivePreview` is an `AuthorityPreview` (see [Employee authority](#employee-authority)) with `Authority`, the request written out
item by item, and `Captains`: `Allowed`, `SupportApproval` and `SupportedRuntimes`. An executive needs a captain whose runtime can
hold an act for approval; with `SupportApproval` 0 it cannot answer yet. After creation, read the same words from
`POST /api/v1/employees/{id}/authority/preview`.

**Who may talk to an executive.** While it has no owner, everyone in the tenant. Once it has one: the owner, the members of
its office, and the tenant admins; anyone else gets `403`. A member who is removed keeps the conversations they started, and
sending in them answers `403`. A retired executive takes no message (`409`).

`OfficeMember`: `EmployeeId`, `UserId`, `TenantId`, `CanApprove`, `AddedByUserId`, `CreatedUtc`.

#### Conversations

A conversation belongs to the person who started it and is private to them: another user's (even an admin's, or one in the
same tenant) returns `404`. With `Shared` on, the executive's owner and the members of its office read it too: the
conversation, its messages, tool calls, proposals and work, and they may send messages in it. Changing it and marking it
read stay with the person who started it. The work a conversation starts stays visible tenant-wide on the normal pages.
Live updates arrive over the WebSocket (`conversation.*`, `turn.changed` and `proposal.changed`; see WEBSOCKET_API.md).
Retention: see `ConversationArchiveAfterDays` and `ConversationDeleteAfterDays`.

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/conversations/enumerate` | `ConversationEnumerateRequest` | `200` `EnumerationResult<Conversation>`, pinned first, then most recent activity. `FolderId` lists one [folder](#conversation-folders) in its own order and `Unfiled: true` only what is outside folders; `400` with both, or with either and `SharedWithMe` |
| POST | `/api/v1/conversations` | `ConversationCreateRequest` | `201` `Conversation`. `FolderId` starts it at the top of that folder; `400` for a Harbor outside the caller's tenant or a `WorkingDirectory` over 1024 characters |
| GET | `/api/v1/conversations/{id}` | | `200` `ConversationDetail` |
| PUT | `/api/v1/conversations/{id}` | `ConversationUpdateRequest` | `200` `Conversation`; `400` as for create. `HarborId` and `WorkingDirectory` are unchanged when null or absent and cleared when empty |
| DELETE | `/api/v1/conversations/{id}` | | `204` (stops a running turn; deletes messages, tool calls, proposals, tracked-work rows; the work itself is untouched) |
| POST | `/api/v1/conversations/delete/multiple` | `DeleteMultipleRequest` | `200` `ConversationDeleteMultipleResult` (`Status`, `Deleted`, `DeletedIds`, `Skipped` with `Id` and `Reason`); `400` when `Ids` is missing or empty, and `400` `CollectionLimitExceeded` (nothing deleted) when it holds more than 1000 IDs. Another user's or an unknown ID is skipped, never deleted |
| POST | `/api/v1/conversations/{id}/messages/enumerate` | `ConversationMessageEnumerateRequest` | `200` `ConversationMessagePage` |
| POST | `/api/v1/conversations/{id}/messages` | `ConversationMessageSendRequest` | `202` `ConversationMessageSendResponse`: `TurnId`, or `QueuePosition` when the message waits; `409` when the executive is retired or 50 messages wait |
| POST | `/api/v1/conversations/{id}/cancel` | | `200` `{ "Cancelled": true }`; `409` when no turn runs |
| POST | `/api/v1/conversations/{id}/captain-reassign` | `ConversationCaptainReassignRequest`: `CaptainId`, required, `null` for any free captain | `200` `Conversation`. Moves the reply that has not started to that captain, with the same message, turn and place, and gives the conversation the same captain; `400` for a captain that is unknown, inactive or cannot hold approvals; `404` unless you started the conversation; `409` when no reply waits, and nothing is changed |
| POST | `/api/v1/conversations/{id}/summarize` | | `202` `ConversationMessageSendResponse` (`TurnId` null without a captain); `409` while a turn runs |
| POST | `/api/v1/conversations/{id}/read` | | `200` `Conversation` with `UnreadCount = 0` |
| POST | `/api/v1/conversations/{id}/unread` | | `200` `Conversation` with `UnreadCount = 1` when it was 0 (a non-zero count is kept) |
| POST | `/api/v1/conversations/{id}/actions` | `ConversationActionRequest` | `200` `Proposal` (executed or failed); `400` unknown tool |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/approve` | `{ Reason?, ArgumentsBasis? }` | `200` `Proposal` (`Executed` or `Failed`); `403` when your role does not cover the act; `409` when not pending, lapsed, `Stale`, or `ProposalChanged` (the proposal's `ArgumentsBasis` is no longer the one sent: it asks for something else now) |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/deny` | `{ Reason? }` | `200` `Proposal` (`Rejected`); `409` when not pending |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/answer` | [`ConversationQuestionAnswerRequest`](#questions-in-a-conversation) | `200` `ConversationQuestionAnswerResponse`; `400` for a wrong option number, two choices where one is taken, or a question without an answer; `403` `PersonOnly` for a token; `404` when the caller may not write in the conversation, or the set is not in it; `409` `QuestionClosed` when the set is closed |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/dismiss` | | `200` `ConversationQuestionSet` (`Dismissed`); `403`, `404` and `409` as for `answer`. Starts no turn |
| GET | `/api/v1/conversations/{id}/work/{workId}` | | `200` `TrackedWorkSnapshot` (counts; rows are paged below) |
| POST | `/api/v1/conversations/{id}/work/enumerate` | `EnumerationQuery` (`Status`, compared with the `State` of an item: `Active`, `Succeeded`, `Failed`, `Cancelled`; its own `Status` is that of the voyage or mission, such as `Complete`) | `200` `EnumerationResult<TrackedWork>`, newest first by default; `400` for an unknown `Status` |
| POST | `/api/v1/conversations/{id}/work/{workId}/missions/enumerate` | `EnumerationQuery` | `200` `EnumerationResult<TrackedWorkMissionSnapshot>`: a voyage's missions paged in the database, or the one row of tracked Mission work; `400` for other work types (fleet action runs use `targets`) |
| POST | `/api/v1/conversations/{id}/work/{workId}/targets/enumerate` | `EnumerationQuery` | `200` `EnumerationResult<TrackedWorkTargetSnapshot>` for tracked FleetActionRun work; `400` for other work types |
| POST | `/api/v1/conversations/{id}/proposals/enumerate` | `EnumerationQuery` (`Status`: `Pending`, `Approved`, `Rejected`, `Expired`, `Executed`, `Failed`, `Stale`) | `200` `EnumerationResult<Proposal>`; `400` for an unknown `Status` |
| POST | `/api/v1/conversations/{id}/tool-calls/enumerate` | `ConversationToolCallQuery` (paging, and `MessageId` or `TurnId`) | `200` `EnumerationResult<ConversationToolCall>`: the calls of a stored message, or those the running turn has made so far (an empty page when that turn does not run); `400` with neither or both; `404` when the message is not in the conversation |
| PUT | `/api/v1/employees/{id}/cli-permission-policy` | `CliPermissionPolicyUpdateRequest` | `200` `Employee`. `null` inherits the captain's policy, then the server default. TenantAdmin; `Bypass` needs a signed-in person. Updating the employee keeps the stored policy |
| GET | `/api/v1/conversations/actions` | | `200` `ConversationAction[]` |

**Turn flow.** `POST .../messages` persists the user message (the first message also names a conversation still titled
"New conversation"), returns `202 { MessageId, TurnId }`, and, when the conversation has a captain, runs the turn in the
background. The prompt is built server-side from the conversation summary plus the last `Executives.HistoryTurns` messages. The
captain reaches Armada's MCP server with the turn's **run token** (ApiEndpoint captains through
`ARMADA_MCP_URL`/`ARMADA_MCP_TOKEN`, Claude Code through a per-launch `--strict-mcp-config` file carrying an `X-Token`
header). Read-only tools run. So does an act that the executive's authority covers, which posts an `ActionResult`. Any other
tool becomes a `Pending` proposal with an `ActionProposal` confirm-card message. The reply and its tool calls are
persisted as one `Assistant` message; failures post an `Error` message. One turn runs per conversation at a time, and it starts
when the dispatcher admits it, under the limits missions have: until then `ActiveTurn.WaitReason` and `WaitDetail` say
what it waits for. A message sent meanwhile waits in the executive's queue, which is stored: its response has
`QueuePosition` and no `TurnId`, `ConversationDetail.Queue` lists what waits, and the next turn answers all of it at once.
`cancel` stops the turn and keeps the queue. A turn that was open when the Admiral stopped is `Interrupted` and never run
again: the conversation says so where the reply would have been, the next turn is told what the cut-off one had already
done, and messages it had not begun to answer still wait. The turn is limited to `Executives.TurnTimeoutMinutes`, or the
executive's own `TurnSettings.TurnTimeoutMinutes`.

The prompt consists of `executive.system`, the executive's instructions, its organization (its team, the objectives it
owns, open proposals, freezes), the work in flight, and the conversation with the name of each speaker when several people
write in it. The captain is the conversation's own when it names one, else the first free captain of the executive's
routing. `Employee.TurnSettings` (`HistoryTurns`, `TurnTimeoutMinutes`, `NarrateMilestones`, `NarrationTimeoutSeconds`,
`ReportResultsOnCompletion`, each null to follow the server) overrides the `Executives` settings for one executive.

**Approvals.** Approve executes the tool in-process through the same MCP tool handler (same validation and tenant
scoping as a direct MCP call by the approving user), records `ResultText`, posts an `ActionResult` (or `Error`) message,
starts tracking the work the result created, and runs a short follow-up captain turn. A proposal waits until a person
answers it: the executive's owner, an approver of its office, a tenant admin, or the person whose request raised it when that
person could do the act. A `Reason` reaches the executive. **Quick actions** use the same path: the form is the confirmation, so the proposal is
created `Approved` (`Source: QuickAction`) and executes immediately. Tool names and argument shapes are exactly those of
the MCP API, for example `{ "ToolName": "dispatch", "Arguments": { "title": "...", "vesselId": "vsl_...", "missions": [{ "title": "...", "description": "..." }] } }`.

**Work linking.** `dispatch` tracks the Voyage; `create_mission` and `restart_mission` the Mission; `run_fleet_action` the FleetActionRun; `evaluate_vessel_health` the Job;
`import_vessels` and `discover_vessels` the VesselImportBatch (and its Job when it runs in the background);
`cancel_voyage`, `cancel_mission`, and `cancel_fleet_action_run` refresh the item if the conversation tracks it.

**Monitoring.** Active tracked work is re-snapshotted on entity change events and every `Executives.TrackerIntervalSeconds`.
When a snapshot changes, `conversation.work` is pushed; milestones (work started, a mission failed, produced its work, landed,
opened a pull request, or could not land, and the item succeeded, failed, or was cancelled) post `WorkUpdate` messages, worded by the
conversation's captain when it is idle (`Executives.NarrateMilestones`, bounded by `Executives.NarrationTimeoutSeconds`) and otherwise a
deterministic sentence. The final milestone of a voyage, mission, or fleet action run that succeeded or failed is not
narrated: after the sentence it carries an **Outcome** block built from typed fields (elapsed time; per mission its
vessel, status, landing and pull request, failure reason, runtime, finished check runs with exit code and test counts,
and an excerpt of the captain's final message; per fleet action target its status, exit code, and reason). When the
conversation has a captain and `Executives.ReportResultsOnCompletion` is on, a short captain turn then reports the outcome as a
`WorkReport` message linked to the work (`TrackedWorkId`): once per tracked item, after any running turn ends, and not
when the user posted after the final milestone or the conversation was archived or deleted. It is a normal turn (`turn.changed`
events, CLI permission policy, telemetry). Captain and Armada messages increment `UnreadCount`; `POST .../read` resets it.

#### Questions in a conversation

An executive asks the person it talks to with the MCP tool [`ask_user`](MCP_API.md#ask_user): 1 to 4 questions in one set. The
set is a message of kind `Question` in the conversation, and its answer starts the next turn. Nothing waits in between, so an
answer may come after days or after a restart of the Admiral.

`ConversationQuestionSet`: `Id` (`cqs_`), `TenantId`, `UserId` (the person of the conversation), `ConversationId`, `MessageId` (the
`Question` message), `TurnId`, `EmployeeId` (who asks), `State`, `Questions`, `Answers` (empty until `Answered`),
`AnswerMessageId`, `ClosedByUserId`, `CreatedUtc`, `ClosedUtc`.

| `State` | Meaning |
|---|---|
| `Open` | It waits. A conversation has at most one open set |
| `Answered` | A person answered. `Answers` holds what they chose, `AnswerMessageId` the message that says it in words |
| `Dismissed` | A person closed it without an answer. No turn starts |
| `Superseded` | The person wrote an ordinary message instead. The turn that answers this message is told which questions were open, so a typed answer works |

`ConversationQuestion`:

| Field | Type | Description |
|---|---|---|
| `Question` | string | The question, at most 1000 characters |
| `Kind` | string | `SingleChoice`, `MultiChoice`, `YesNo` or `OpenText` |
| `Header` | string? | Its subject in a few words, at most 60 characters |
| `Options` | array | 2 to 6 of `{ Label, Detail? }` for `SingleChoice` and `MultiChoice`; `Label` at most 200 characters, `Detail` at most 500. Empty for `YesNo` and `OpenText` |
| `Recommendation` | integer? | Number of the option the executive recommends, from 1 |

A `YesNo` question has two options that are not in `Options`: 1 is yes and 2 is no. A client shows them in the reader's
language. Every kind also takes free text, so a client offers a text field ("Other") beside the options.

`ConversationQuestionAnswerRequest`: `{ Answers: [{ Question, Choices, Text? }] }`, one entry for each question of the set.
`Question` is its number from 1, `Choices` holds option numbers from 1, and `Text` is free text of at most 4000 characters. Each entry
needs a choice, text, or both. `SingleChoice` and `YesNo` take one choice, `MultiChoice` any number, `OpenText` none.

```bash
curl -X POST http://localhost:7890/api/v1/conversations/ath_abc123/questions/cqs_abc123/answer \
  -H "Authorization: Bearer <session>" -H "Content-Type: application/json" \
  -d '{ "Answers": [{ "Question": 1, "Choices": [2] }, { "Question": 2, "Choices": [1, 3], "Text": "Linux first" }] }'
```

`ConversationQuestionAnswerResponse`: `{ QuestionSet, MessageId, TurnId, QueuePosition }`. The answer is a `User` message with
each question as a quote and the chosen labels and text below it. `TurnId` is the turn it started. While another turn runs,
`TurnId` is null and `QueuePosition` is the place of the answer in the queue. The first answer counts; every later one gets `409`.

Only a signed-in person answers or dismisses: the one who started the conversation, or anyone who may write in it while it is
shared. Employees and tokens cannot, and the inbox routes cannot either: an item of kind `question` has no options, only a link.

An open set is in Needs You (kind `question`), sends a push notification, and is announced with
[`question.asked` and `question.closed`](WEBSOCKET_API.md#question-events). `conversation.message` is sent again when it closes.

A client that does not know the kind `Question` shows `ContentText`, which holds the questions with numbered options, and the
person replies with an ordinary message. Slack and Teams work this way.

#### Conversation folders

Folders sort one person's conversations with one executive. Every route needs a signed-in caller and sees only that caller's
folders; anyone else's is `404`, for an admin too.

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/conversation-folders/enumerate` | `ConversationFolderEnumerateRequest` (`EmployeeId`, paging) | `200` `EnumerationResult<ConversationFolder>` in tree order: each folder is followed by its subfolders |
| POST | `/api/v1/conversation-folders` | `ConversationFolderCreateRequest`: `Name`, and optional `EmployeeId` (the built-in executive otherwise) and `ParentFolderId` | `201` `ConversationFolder`, the first in its parent; `409` `FolderTooDeep` or `TooManyFolders` |
| GET | `/api/v1/conversation-folders/{id}` | | `200` `ConversationFolder` |
| PUT | `/api/v1/conversation-folders/{id}` | `ConversationFolderUpdateRequest`: `Name`, `Collapsed`, `ParentFolderId`, `BeforeFolderId` | `200` `ConversationFolder`; `409` `FolderCycle` or `FolderTooDeep` |
| DELETE | `/api/v1/conversation-folders/{id}?keepConversations=false` | | `200` `ConversationFolderDeleteResult`; `409` `FolderFull` when kept conversations do not fit in the parent |
| POST | `/api/v1/conversations/move` | `ConversationMoveRequest`: `ConversationIds`, `FolderId`, optional `BeforeConversationId` | `200` `ConversationMoveResult` (`Moved`); `409` `FolderFull` |

**Limits.** A name has 1 to 100 characters after trimming and may repeat. Folders nest five levels deep, one person has at most
200 with one executive, and a folder holds at most 1000 conversations directly.

**Fields.** `ConversationFolder` has `Id` (`cfl_`), `EmployeeId`, `ParentFolderId`, `Name`, `Position`, `Collapsed`, `Depth` (1 at
the top level) and `ConversationCount` (directly in it). `TotalFolders`, `TotalConversations`, `TotalUnread`, `TotalArchived`
and `TotalPinned` count its whole branch. Archived conversations count only in `TotalArchived`. A `Conversation` has `FolderId` and
`FolderPosition`, which only its owner receives.

**Changing a folder.** Absent fields stay as they are. An empty `ParentFolderId` means the top level. `BeforeFolderId` is a folder
with the same parent, and an empty one puts the folder last. A new parent without a place puts it first.

**Moving conversations.** `FolderId` must be present: `null` or an empty string takes the conversations out of their folder, and a
request without the field is `400`. They go to the top of the folder in the order given, in front of `BeforeConversationId`
when it names one in that folder, or to the end when it is empty. A move takes at most 1000 conversations and is all or nothing: an unknown
conversation is `404`, and one with another executive is `400`.

```json
{ "ConversationIds": ["ath_1", "ath_2"], "FolderId": "cfl_9", "BeforeConversationId": "ath_7" }
```

**Deleting.** The folder goes with every folder below it and all their conversations, archived and pinned ones too. One
request deletes at most 1000 conversations. Repeat it until `Complete` is `true`:

```json
{ "Complete": false, "DeletedFolders": 0, "DeletedConversations": 1000, "RemainingConversations": 240, "Skipped": [] }
```

`Skipped` names what could not be deleted, with the reason; stop repeating when a request deletes nothing. With
`keepConversations=true` only the folder goes, and what is in it moves up one level.

After every change the owner's sockets get [`conversation.folders.changed`](WEBSOCKET_API.md#conversation-events).

**Where turns run.** A conversation's `HarborId` pins every turn to that Harbor (it must be a Harbor in the owner's tenant or a
shared one): the captain runs on that Harbor's machine, and while the Harbor is not connected the turn fails with an
`Error` message instead of running on the Admiral host. `WorkingDirectory` is the folder the captain runs in on the
machine that runs the turn (the pinned Harbor's host, or the Admiral host without a Harbor); a leading `~` is that
machine's home directory, and a missing folder fails the turn rather than falling back to a scratch folder. Without a
working directory a turn runs in a temporary scratch folder, as before. The prompt tells the captain which machine and
folder it is in, so questions about "files" or "here" are answered by inspecting that machine.

**CLI tool permissions.** The CLI's own tools (shell commands, web fetches, file tools outside its temporary working
directory) follow the turn's CLI tool permission policy, resolved in this order: the conversation's `CliPermissionPolicy`; the
employee's `CliPermissionPolicy`; the captain's `CliPermissionPolicy` (a captain-level `Bypass` only when `Permissions.TurnDefaultPolicy` is `Bypass`);
`Permissions.TurnDefaultPolicy` (default `ApproveInArmada`). Under `ApproveInArmada` a Claude Code, pi or Mux (1.5.0 or later) captain's
permission prompt (or an ApiEndpoint captain's `run_process` call) becomes a [CLI permission request](#cli-permissions)
and a `CliPermission` card in the conversation; the tool waits until an approver decides. After `Permissions.PromptParkSeconds` the call is refused and the request stays
open. When the answer comes, the executive is woken and told, and its answer applies when it makes the same call again. Other runtimes, and Claude Code, pi or Mux turns without a run token, run
`ApproveInArmada` as `Refuse`. Narrations and
summaries never prompt (`ApproveInArmada` runs them as `Refuse`). Armada's own MCP tools stay available to the captain in
every policy (state changes become proposals). `PUT /api/v1/conversations/{id}` sets the conversation's policy with
`CliPermissionPolicy`; `null` clears the override, and `Bypass` requires the owner to be a global admin or a
tenant admin. See [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions).

**Models.**

`Conversation`: `Id` (ath_), `TenantId`, `UserId` (who started it), `UserName`, `EmployeeId` (the executive), `VesselId`, `DockId`, `ObjectiveId`, `SelectedPlaybooks`, `Shared`, `Title`, `CaptainId`, `CliPermissionPolicy` (`Refuse`,
`ApproveInArmada`, `Bypass`, or null to inherit), `CliPermission` (computed [CliPermissionResolution](#clipermissionresolution)
for the next turn, or null without a captain), `HarborId` (hbr_, or null), `WorkingDirectory` (or null), `SummaryText`, `SummaryUtc`, `Pinned`, `Archived`, `LastMessageUtc`,
`MessageCount`, `UnreadCount`, `ActiveWorkCount` (computed), `ActiveTurnId` (computed; set while a turn runs),
`CreatedUtc`, `LastUpdateUtc`.

`ConversationDetail`: `{ Conversation, TrackedWorkCount, PendingProposalCount, PendingCliPermissionCount, OpenQuestions: ConversationQuestionSet | null, ActiveTurn: ConversationTurnProgress | null, Queue: QueuedMessage[] }`. `OpenQuestions` is the set that waits for an [answer](#questions-in-a-conversation). `Queue` lists the
messages that wait for the next answer, oldest first, at most 50: `{ ItemId, MessageId, Position, CreatedUtc }`.
The collections are read page by page: tracked work with `POST .../work/enumerate`, pending proposals with
`POST .../proposals/enumerate` (`Status: Pending`), and the conversation's pending CLI requests with
`POST /api/v1/cli-permissions/requests/enumerate` (`ConversationId`, `Status: Pending`). `ActiveTurn` is set only while a captain turn runs (its `TurnId` equals the conversation's
`ActiveTurnId`): `{ TurnId, MessageId (the reserved reply), Text, ThinkingText, ToolCallCount, StartedUtc, WaitReason, WaitDetail }` with what
the turn has streamed so far; its calls are read with `POST .../tool-calls/enumerate` (a call still running has a
null `Ok` and no `ResultText`). The reply and its tool
calls are persisted only when the turn ends, so a client that opens the conversation mid-turn restores the live reply from it.
A turn that is stopped or fails keeps the tool calls it already made on its `Error` message. A turn that runs past
`executives.turnTimeoutMinutes` says so with the limit ("The captain reached the 15 min turn limit."), adds how many tool
calls it made first when there were any, and keeps its `DurationMs` and `Metrics`.

`ConversationMessage`: `Id` (amg_), `ConversationId`, `UserId` and `UserName` (who wrote it), `ChatSource` (the outside chat it came from, or null), `Sequence` (per conversation, strictly increasing), `Role` (`User`, `Assistant`,
`System`), `Kind` (`Text`, `ActionProposal`, `ActionResult`, `WorkUpdate`, `Summary`, `Error`, `CliPermission`,
`WorkReport` (the captain's automatic report of finished work; clients that do not know it render it as assistant text),
`Question` (a card with `QuestionSet`, see [Questions in a conversation](#questions-in-a-conversation))),
`ContentText`, `ThinkingText`, `ProposalId`, `TrackedWorkId`, `CaptainId`, `DurationMs`, `Metrics`, `CreatedUtc`,
`LastUpdateUtc`, `ToolCallCount` (the calls themselves are read with `POST .../tool-calls/enumerate`;
`ConversationToolCall`: `Id` atc_, `CallId`, `ToolName`, `ArgumentsText`, `ResultText`, `Ok`,
`ElapsedMs`, `PermissionDenied` (true when the CLI refused the call because the turn's CLI tool permission policy did not
grant it; null when unknown)), plus embedded `Proposal`, `TrackedWork` (with `Snapshot`), and `CliPermissionRequest` (on a
`CliPermission` card, a `System` message whose `ContentText` is `<Tool>: <summary>`; refreshed through `conversation.message` when
the request is decided).

`Metrics` (`CaptainChatMetrics`, null for user messages, cards, and replies written before migration 82) is the
telemetry of the captain turn that wrote the reply, recorded by the Admiral for every runtime whether the turn ran on
the Admiral host or on a Harbor: `TimeToFirstTokenMs` (first output of any kind: reasoning, a tool call, or text),
`TimeToFirstTextMs` (first visible reply text), `StreamingMs` (total minus time to first token), `TotalMs` (equals
`DurationMs`), `PromptTokens` (input, cached included), `CompletionTokens` (output), `CachedTokens` (cache reads),
`TotalTokens`, `CostUsd`, `TokensEstimated` (true when `CompletionTokens` is estimated from the reply because the
runtime reported no usage), `TokensPerSecond` (completion tokens over the streaming window), `ToolCallCount`, and
`ToolTimeMs`. Token counts and cost are null unless the runtime reports them: Claude Code (stream-json `result`: input,
output, cache, cost), Codex (`turn.completed` usage: input, cached, output), OpenCode (`step_finish`: tokens and
cost), and pi (each assistant `message_end` usage: input, output, cache, cost). Durations are measured on the monotonic clock.

`ConversationMessagePage`: `{ Messages, HasMore, ContinuationToken }`. Without `BeforeSequence` the newest page is returned; messages are in ascending
sequence within the page; for older pages send `ContinuationToken` back, or pass the oldest loaded `Sequence` as `BeforeSequence`, not both. `MaxResults` 1-200
(default 50).

`Proposal`: `Id` (aap_), `TenantId`, `UserId`, `ConversationId`, `TurnId`, `MessageId`, `ToolName`, `ArgumentsText` (exact JSON arguments),
`SummaryText`, `Source` (`Captain`, `QuickAction`), `Status` (`Pending`, `Approved`, `Rejected`, `Expired`, `Executed`,
`Failed`, `Stale`), `ResultText`, `ErrorText`, `DecidedByUserId`, `DecidedByEmployeeId` (a manager that decided it), `StandingApprovalId` (the standing approval that did), `DecidedClient`, `DecidedCredentialId` (the token, when one
answered), `DecisionReason`, `DecidedUtc`, `ExecutedUtc`, `ExpiresUtc` (only when the employee set a deadline), `EmployeeId`,
`ExecutiveId`, `MissionId`, `LineageId`, `Reason` and `MissingKind` (why it was not allowed, and the authority that would have
allowed it), `ReasonText` (the employee's words), `BasisKind` (`BranchHead`, `MissionRun`, `EmployeeRevision`), `BasisReference`
and `BasisValue`, `WaitReason` (`WaitingForApproval`, or `WaitingForApprover` when the person who asked could not do the act),
`GrantedItemId`, `FilesChanged`, `LinesAdded`, `LinesRemoved`, `CreatedUtc`, `LastUpdateUtc`. A read of one inbox item adds
`DiffText`, `Approvers` and `StandingAllow`. `ConversationId` is empty for a proposal of a mission.

`TrackedWork`: `Id` (atw_), `TenantId`, `UserId`, `ConversationId`, `EmployeeId`, `LineageId`, `EntityType` (`Voyage`, `Mission`, `FleetActionRun`, `Job`,
`VesselImportBatch`), `EntityId`, `Title`, `Status`, `State` (`Active`, `Succeeded`, `Failed`, `Cancelled`),
`SnapshotHash`, `LastChangeUtc`, `CompletedUtc`, `CreatedUtc`, `LastUpdateUtc`, `Snapshot` (embedded on reads).

`TrackedWorkSnapshot` (flat): `TrackedWorkId`, `ConversationId`, `EntityType`, `EntityId`, `Title`, `Status`, `State`, `Found`,
`TotalCount`, `CompletedCount`, `FailedCount`, `ActiveCount`, `Progress` (0-100), `Counts` (status -> count),
`MissionCount`, `TargetCount`. The rows are paged: mission rows (`TrackedWorkMissionSnapshot`: `Id`, `Title`, `Status`, `VoyageId`, `VesselId`, `EmployeeName`, `PipelineStage`, `CaptainId`, `CaptainName`,
`BranchName`, `CheckRunId`, `CheckRunStatus`, `MergeEntryId`, `MergeQueueStatus` (alias `MergeStatus`), `PrUrl`,
`LandingOutcome` (`Landed`, `PullRequestOpen`, `PullRequestMerged`, `LandingFailed`), `FailureReason`, `StartedUtc`,
`CompletedUtc`) with `POST .../work/{workId}/missions/enumerate`, and fleet action run targets (`TrackedWorkTargetSnapshot`:
`Id`, `VesselId`, `VesselName`, `Status`, `Reason`, `VoyageId`, `MissionId`, `ExitCode`) with
`POST .../work/{workId}/targets/enumerate`. Remaining fields: `ErrorText`, `StartedUtc`, `CompletedUtc`, `CapturedUtc`.

`ConversationAction`: `Name`, `Command`, `Title`, `Description`, `ToolName`, `ReadOnly`, `RequiresTenantAdmin`,
`Arguments[]` (`Name`, `Label`, `Type`, `Required`, `Description`, `DefaultValue`), `ArgumentsSchema` (JSON schema). The
catalog: `/dispatch` (`dispatch`), `/fleet-action` (`run_fleet_action`), `/status` (`status`), `/health`
(`evaluate_vessel_health`, all arguments optional), `/import` (`discover_vessels`).

Requests: `ConversationEnumerateRequest { MaxResults (25, 1-100), Skip?, ContinuationToken?, Search?, IncludeArchived, EmployeeId?, VesselId?,
ObjectiveId?, SharedWithMe }` (`SharedWithMe` lists what others share in your offices, instead of your own);
`ConversationCreateRequest { Title?, EmployeeId?, VesselId?, ObjectiveId?, SelectedPlaybooks?, Shared?, CaptainId?, HarborId?, WorkingDirectory? }`; `ConversationUpdateRequest { Title?, CaptainId?,
CliPermissionPolicy?, VesselId?, ObjectiveId?, SelectedPlaybooks?, Shared?, Pinned?, Archived?, HarborId?, WorkingDirectory? }` (absent fields unchanged; `"CaptainId": null` clears the captain and `"CliPermissionPolicy": null` the policy; an empty `VesselId`, `ObjectiveId`, `HarborId` or `WorkingDirectory` clears that field);
`ConversationMessageEnumerateRequest { BeforeSequence?, MaxResults?, ContinuationToken? }`; `ConversationMessageSendRequest { Content (required, max 32000),
ShowThinking? }`; `ConversationActionRequest { ToolName, Arguments }`.

---

### CLI Permissions

CLI tool permissions govern a CLI captain's own tools (shell commands, web fetches, file tools outside the accepted
edits; not Armada's MCP tools, which are governed by proposals and per-tool authorization). When a launch runs with
the `ApproveInArmada` policy, Claude Code (and pi, and Mux 1.5.0 or later) sends each permission prompt to Armada's `cli_permission_prompt` MCP tool and a
**CLI permission request** (`cpr_`) waits for an approver; a matching **rule** (`cpl_`) decides it without asking. See
[CAPTAINS.md](CAPTAINS.md#cli-tool-permissions) for the policy resolution and the per-runtime flags.

Who may act (`CliPermissionAccess`, the same on REST, MCP, WebSocket, and the inbox):

| Action | Who |
|---|---|
| See a request | Global admins; tenant admins of the request's tenant; the owner of the conversation or mission. Other requests return `404` |
| Decide (`AllowOnce`, `Deny`) | Global admins; tenant admins of the request's tenant; the person the executive answers to, for a run in an executive's organization; otherwise the owner, only when `Permissions.AllowOwnerApproval` is true |
| `AllowAndRemember` (also stores an allow rule) | Global admins; tenant admins of the request's tenant |
| `AllowForConversation` (also sets the request's conversation to `Bypass`) | The conversation's owner, when a global admin or a tenant admin of the request's tenant (the same people who may set `Bypass` on the conversation). Requests without a conversation return `403` |
| List and read rules | Every authenticated user (the caller's tenant plus rules for every tenant; global admins see all) |
| Create, update, delete rules | Global admins (any tenant, or no tenant for every tenant); tenant admins (their own tenant) |

Captains (run tokens) can never decide; REST already refuses their tokens.
Request inputs are stored redacted (`InputText`, `SummaryText`, `SuggestedRule`); the original input is held only in
memory by the waiting call. When no approver decides in time, the run is stopped with its work kept and the request stays `Pending` with `ParkedUtc`
set, unless the run was dispatched with `TimeoutDecision: Approve`, which allows it. A request whose turn or mission
process ends first becomes `Cancelled`, a denial for the captain. The answer to a parked request starts the mission again.

**Rules** use Claude Code permission rule syntax:

| Pattern | Matches |
|---|---|
| `*` | Every tool. A `Deny` rule with it also turns a `Bypass` launch into `Refuse` |
| `Bash` (or `Bash(*)`) | Every shell command |
| `Bash(git status:*)` | A command equal to `git status` or starting with `git status ` |
| `Bash(npm run *)` | Glob: `*` matches any characters |
| `Bash(make test)` | Exactly that command |
| `WebFetch(domain:example.com)`, `WebFetch(domain:*.example.com)` | The URL's host, or its subdomains |
| `Read(...)`, `Edit(...)` | Gitignore-style paths: `//abs/path/**` is absolute, `~/path` is under the home directory, `path`, `./path`, or `/path` are relative to the mission's dock. `*` stays within a segment, `**` crosses segments. `Edit` covers Edit, Write, MultiEdit, NotebookEdit; `Read` covers Read, Glob, Grep, LS |
| `mcp__server`, `mcp__server__*`, `mcp__server__tool` | Every tool of an MCP server, or one tool |

A matching deny rule denies without asking and wins over allow rules; otherwise a matching allow rule allows. A Bash
command line is split at `&&`, `||`, `;`, `|`, `|&`, `&`, and newlines outside quotes: it is allowed only when every
subcommand matches an allow rule, and denied when any subcommand matches a deny rule. A command with command substitution
or unbalanced quotes is never allowed by a `Bash(...)` rule, so it goes to an approver. A specifier on any other tool is
not interpreted and never matches. Rule scope: `Global` (every captain of the rule's tenant, or of every tenant when a
global admin leaves `TenantId` empty), `Vessel` (missions on one vessel), `Captain` (one captain, missions and conversations
turns), or `Employee` (one employee, whichever captain it runs on).

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/cli-permissions/requests/enumerate` | `CliPermissionRequestEnumerateRequest` (optional: every `EnumerationQuery` field plus `ConversationId`) | `200` `EnumerationResult<CliPermissionRequest>`, one page, newest first, with `TotalRecords`. Filters (body or querystring): `Status` (`Pending`, `Allowed`, `Denied`, `Expired`, `Cancelled`), `MissionId`, `ConversationId`, `CaptainId`, `VesselId`; `MaxResults` (1-1000, default 10), `Skip`, `ContinuationToken`; querystring values override the body. `400` for an invalid status. Replaces the removed `GET /api/v1/cli-permissions/requests` (D-015), which answers `410 Gone` |
| GET | `/api/v1/cli-permissions/requests/{id}` | | `200` `CliPermissionRequest`; `404` when missing or not visible |
| POST | `/api/v1/cli-permissions/requests/{id}/decide` | `CliPermissionDecisionRequest` | `200` the decided `CliPermissionRequest`; `400` invalid rule pattern or scope; `403` the caller may not decide (or remember); `404`; `409` no longer pending |
| POST | `/api/v1/cli-permissions/rules/enumerate` | `EnumerationQuery` (optional) | `200` `EnumerationResult<CliPermissionRule>`, one page. Filters: `VesselId`, `CaptainId` (body or querystring), `employeeId` and `scope` (querystring) |
| POST | `/api/v1/cli-permissions/rules` | `CliPermissionRule` | `201` `CliPermissionRule`; `400` invalid pattern, or a `Vessel`, `Captain` or `Employee` rule without its id; `403` not an admin; `404` target not visible |
| GET | `/api/v1/cli-permissions/rules/{id}` | | `200` `CliPermissionRule`; `404` |
| PUT | `/api/v1/cli-permissions/rules/{id}` | `CliPermissionRule` (`Pattern`, `Action`, `Description`) | `200` `CliPermissionRule`; `400`; `403` not an admin of the rule's tenant; `404`. Scope and target are fixed (delete and recreate to change them) |
| DELETE | `/api/v1/cli-permissions/rules/{id}` | | `204`; `403`; `404` |
| PUT | `/api/v1/captains/{id}/cli-permission-policy` | `CliPermissionPolicyUpdateRequest` | `200` `Captain`; see [Captains](#put-apiv1captainsidcli-permission-policy) |
| PUT | `/api/v1/employees/{id}/cli-permission-policy` | `CliPermissionPolicyUpdateRequest` | `200` `Employee`. `null` inherits the captain's policy, then the server default. TenantAdmin; `Bypass` needs a signed-in person. Updating the employee keeps the stored policy |
| PUT | `/api/v1/conversations/{id}` | `ConversationUpdateRequest` with `CliPermissionPolicy` | `200` `Conversation`; see [Conversations](#conversations) |

Every list and decision is the same set of rows the dashboard's Settings > Security > CLI Tool Permissions section, Needs You in the dashboard and the TUI,
the inbox (`cli_permission`), MCP, and WebSocket show. Events: `cli_permission.requested` and `cli_permission.resolved`
(see [WEBSOCKET_API.md](WEBSOCKET_API.md)).

```bash
# Allow a pending request once
curl -X POST http://localhost:7890/api/v1/cli-permissions/requests/cpr_abc123/decide \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Decision": "AllowOnce"}'

# Allow it and remember an allow rule for this captain
curl -X POST http://localhost:7890/api/v1/cli-permissions/requests/cpr_abc123/decide \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Decision": "AllowAndRemember", "RulePattern": "Bash(npm test:*)", "RuleScope": "Captain"}'

# Deny every force push for the tenant
curl -X POST http://localhost:7890/api/v1/cli-permissions/rules \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Pattern": "Bash(git push --force:*)", "Action": "Deny", "Scope": "Global"}'
```

---

### Stage Outcomes and Failure-Cause Rules

A **stage outcome** (`sto_`) is stored for every stage attempt Armada handles: who ran it (captain, runtime, model,
endpoint, Harbor, sampling, tools, prompt and Armada version), what was observed (exit code, runtime failure kind,
stage-check status and reason, failure kind and reason), what Armada did next (`Disposition`: `Completed`,
`Relaunched`, `OutputRepair`, `TieredUp`, `Failed`, `Interrupted`, `Cancelled`, `Pending`), and, for a shortfall, a
**suspected cause** (`Protocol`, `InstructionFollowing`, `ToolUse`, `Context`, `Capability`, `NotTheModel`, `OwnershipViolation`, `Unknown`,
`Mixed`; `None` when nothing fell short). The cause comes from the first enabled **failure-cause rule** (`fcr_`) that
matches, in ascending `Priority` (`CauseSource` `Rule`), or from a person (`Manual`). See
[MODEL_HETEROGENEITY.md](MODEL_HETEROGENEITY.md), Part 4.

A rule's `Match` lists criteria: every criterion given must match (AND), and within a list any value matches (OR):
`Employees` (case-insensitive), `Runtimes`, `FailureKinds`, `RuntimeFailureKinds`, `StageCheckStatuses`,
`StageCheckReasons`, `Dispositions`, and `TextPattern` (a case-insensitive regular expression matched against the
failure reason). A rule is rejected with `400` when it has no name, a name over 200 characters, no criterion, cause
`None`, or a `TextPattern` that is not a valid regular expression (or is over 1000 characters); the message says which.
Names are unique per tenant (`409`).

**Built-in rules.** Armada seeds 14 built-in rules (`IsBuiltIn` true, `TenantId` null) at startup, matched by name and
never overwriting a stored rule, so an edited built-in keeps its edits. A global admin may edit, disable, or delete a
built-in; a deleted built-in is stored again the next time the Admiral starts, so disable it (`Enabled` false) to keep
it out of classification for good.

Who may act (`StageOutcomeAccessService`, the same on REST and MCP):

| Action | Who |
|---|---|
| List, read, and classify outcomes; draft a rule from one | Global admins (every tenant); everyone else within their own tenant. Another tenant's outcome is `404` |
| Re-apply the rules (`reclassify`) | Global admins (any tenant, or every tenant without `TenantId`); tenant admins (their own tenant). Others `403` |
| List and read rules | Every authenticated user: the caller's tenant plus rules for every tenant (global admins see all) |
| Create, update, delete the tenant's rules | Any user of the tenant. A global admin may create a rule for any tenant, or for every tenant by omitting `TenantId` |
| Update or delete a rule for every tenant, or a built-in rule | Global admins only (`403`) |

Captains (run tokens) are refused (`403`).

| Method | Path | Body | Response |
|---|---|---|---|
| GET | `/api/v1/stage-outcomes` | | `200` `EnumerationResult<StageOutcome>`, newest (`EndedUtc`) first. Query: `tenantId` (global admins), `missionId`, `voyageId`, `vesselId`, `captainId`, `employee`, `duty`, `model`, `suspectedCause`, `causeSource`, `disposition`, `isEvaluation`, `fromUtc`, `toUtc`, `maxResults` (1-1000, default 100), `skip`, `continuationToken`; `400` for a value that does not parse or `fromUtc` after `toUtc` |
| POST | `/api/v1/stage-outcomes/enumerate` | `StageOutcomeQuery` (optional): `TenantId` (global admins), `MissionId`, `VoyageId`, `VesselId`, `CaptainId`, `Employee`, `Duty`, `Model`, `SuspectedCause`, `CauseSource`, `Disposition`, `IsEvaluation`, `FromUtc`, `ToUtc`, `MaxResults` (1-1000, default 100), `Skip`, `ContinuationToken` | `200` the same page as the GET; querystring `maxResults`, `skip` and `continuationToken` override the body; `400` for a body that does not parse |
| GET | `/api/v1/stage-outcomes/{id}` | | `200` `StageOutcome`; `404` when missing or in another tenant |
| PUT | `/api/v1/stage-outcomes/{id}/cause` | `StageOutcomeClassifyRequest` (`Cause`, `Note`) | `200` `StageOutcome` with `CauseSource` `Manual`, `ClassifiedByUserId` the caller, `ClassifiedUtc` now; rules never overwrite a manual cause. A null `Cause` clears the manual cause and re-applies the rules. `400` for `Cause` `None`; `404` |
| POST | `/api/v1/stage-outcomes/{id}/rule` | | `200` an **unsaved** `FailureCauseRule` drafted from the outcome: its `Cause` and `TenantId`, `Priority` 5 (ahead of the built-ins), and a `Match` on its failure kind, runtime failure kind, stage-check status and reason, disposition, and employee. Nothing is stored: edit the draft and `POST` it to `/api/v1/failure-cause-rules`. `404`; `409` when the outcome's cause is `None` |
| POST | `/api/v1/stage-outcomes/reclassify` | `StageOutcomeQuery` (optional; paging ignored) | `200` `StageOutcomeReclassifyResult` (`Examined`, `Changed`, `SkippedManual`); `400`; `403` not an admin |
| GET | `/api/v1/failure-cause-rules` | | `200` `EnumerationResult<FailureCauseRule>` in evaluation order (priority, then name, then id), paged in the database. Query: `maxResults` (1-1000, default 10), `skip`, `continuationToken` |
| POST | `/api/v1/failure-cause-rules/enumerate` | `EnumerationQuery` (optional): `MaxResults` (1-1000, default 10), `Skip`, `ContinuationToken` | `200` `EnumerationResult<FailureCauseRule>` in evaluation order, the same page as the GET; querystring paging overrides the body |
| POST | `/api/v1/failure-cause-rules` | `FailureCauseRule` (`Name`, `Description`, `Priority`, `Enabled`, `Match`, `Cause`; `TenantId` for global admins). Each `Match` list holds at most 256 entries | `201` `FailureCauseRule` (`IsBuiltIn` false, `CreatedByUserId` the caller); `400` invalid (a `Match` list over 256 is `400` with `Data.Code` `CollectionLimitExceeded`, also on update); `409` duplicate name |
| GET | `/api/v1/failure-cause-rules/{id}` | | `200` `FailureCauseRule`; `404` when missing or another tenant's |
| PUT | `/api/v1/failure-cause-rules/{id}` | `FailureCauseRule` | `200` `FailureCauseRule`: replaces `Name`, `Description`, `Priority`, `Enabled`, `Match`, `Cause` (`TenantId` and `IsBuiltIn` are fixed); `400`; `403`; `404`; `409` |
| DELETE | `/api/v1/failure-cause-rules/{id}` | | `204`; `403`; `404` |

```bash
# Outcomes of one employee that the rules could not explain
curl "http://localhost:7890/api/v1/stage-outcomes?employee=Software%20Engineer&suspectedCause=Unknown&maxResults=25" \
  -H "Authorization: Bearer <token>"

# Classify one by hand, then turn the classification into a rule
curl -X PUT http://localhost:7890/api/v1/stage-outcomes/sto_abc123/cause \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Cause": "Protocol", "Note": "Wrote the result in prose instead of the required block"}'
curl -X POST http://localhost:7890/api/v1/stage-outcomes/sto_abc123/rule -H "Authorization: Bearer <token>"

# Create the (edited) rule and apply it to past attempts
curl -X POST http://localhost:7890/api/v1/failure-cause-rules \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Name": "Prose instead of result block", "Priority": 5, "Cause": "Protocol", "Match": {"FailureKinds": ["InvalidOutput"], "TextPattern": "result block"}}'
curl -X POST http://localhost:7890/api/v1/stage-outcomes/reclassify \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d '{"SuspectedCause": "Unknown"}'
```

---

### Handoff Artifacts

A **handoff artifact** is the durable, versioned record one stage attempt hands to the next stage
(docs/MODEL_HETEROGENEITY.md, 3.1). Armada stores one per stage attempt (Build, Test, Judge and the other duties) when the
stage completes, in the same database write that prepares the next stage, linked to its stage outcome (`StageOutcomeId`),
mission, employee and captain. `AttemptId` names the attempt: the mission id and the captain's launch time to the
millisecond (for example `msn_abc123@20261126T090000123`, or `msn_abc123@unstarted`); it is null on artifacts stored
before 1.5.0 (migration 137). It holds:
`SchemaVersion` (2 since 2.0.0; version 1 still reads), numbered `Findings` (each with its `FindingId` (`fnd_`, see
[Findings](#findings); null in version 1), `File`, `Line`, `Severity` `Blocking`/`NonBlocking`/`Unknown`,
`Summary` and `RequiredFix`, parsed from the stage's `Affected Case`, `Findings` and `Issues` sections), `Verdict`
(`PASS`, `NEEDS_REVISION`, `BLOCKED`, `COMPLETE`, ...), `AcceptanceCriteria` (from the task description),
`RequiredActions`, `CheckResults` (`StageCheckResult`: passed, failed, skipped with a reason, could not run),
`CommitReferences` (the produced commit first), `CompletionLines` (the `[ARMADA:...]` protocol lines), the full `Output`
and `Diff` (up to 1,000,000 characters each; a longer one is not stored, `OutputComplete`/`DiffComplete` are false and
`OutputLength`/`DiffLength` keep the size) and `DiffPointer` (where to regenerate the diff). `Findings`,
`AcceptanceCriteria` and `CompletionLines` come from agent output and the task description, so they are bounded when
the artifact is built: each holds at most 256 entries, and a longer list keeps its first 255 and ends with one marker
entry that names how many more there were (a `CompletionLines` marker starts with `[ARMADA:TRUNCATED]`). The verdict
and `RequiredActions` (at most 8) are decided from the full lists; `CheckResults` holds at most 1 and
`CommitReferences` at most 20.

When the next stage launches, Armada renders the prior stage's artifact for that captain within a token budget: one
eighth of the captain's served context when its model endpoint sets a context length, otherwise the `handoffBudgetTokens`
setting (default 4000). Unresolved findings and required actions come first, then check results, then diff sections of
files named in findings, other diff sections, and the stage output (its tail when only part fits); then a pointer to the
complete artifact through a tool the captain has (MCP `get_handoff_artifact`, or for a captain that can only read files
the file `.armada/handoff/<employee>-<missionId>.md` written into its worktree, git-excluded and never committed), and an
explicit list of what did not fit. A captain with neither MCP nor file access is told that nothing beyond the block can
reach it. Nothing is inlined past the budget.

A stage whose prior stage has earlier stages of its own (a Code Reviewer after a QA Engineer after a Software Engineer) also gets an
`Earlier stages (newest first)` section: the prior stage's artifact gets two thirds of the budget, and the earlier
stages, up to 8 and only within the same voyage, share what is left, each with its verdict, required actions, open
findings and the tail of its output. An earlier stage that does not fit is named with its artifact id. The launch only
reads stored artifacts; a stage that completed before 1.5.0 has none, so Armada builds one from the stage for that
launch without storing it and logs it as a legacy handoff.

| Method | Path | Body | Response |
|--------|------|------|----------|
| GET | `/api/v1/missions/{id}/handoff-artifacts` | | `200` `EnumerationResult<HandoffArtifact>` of the mission, newest first, **without** `Output` and `Diff` (their lengths stay). Query: `maxResults` (1-1000, default 25), `skip`, `continuationToken`; `400` for a value that does not parse; `404` when the mission is missing or out of scope |
| POST | `/api/v1/missions/{id}/handoff-artifacts/enumerate` | `EnumerationQuery` (optional): `MaxResults` (1-1000, default 10), `Skip`, `ContinuationToken` | `200` the same page as the GET (without `Output` and `Diff`); querystring paging overrides the body; `404` when the mission is missing or out of scope |
| GET | `/api/v1/handoff-artifacts/{id}` | | `200` `HandoffArtifact` with output and diff; `404` when missing or out of scope |

```bash
curl "http://localhost:7890/api/v1/missions/msn_abc123/handoff-artifacts?maxResults=5" -H "Authorization: Bearer <token>"
curl http://localhost:7890/api/v1/handoff-artifacts/hoa_abc123 -H "Authorization: Bearer <token>"
```

---

### Stage Submissions

A **stage submission** (`sbm_`) is what a captain submitted for its stage through `armada_submit_plan`,
`armada_submit_verdict`, `armada_submit_result`, `armada_submit_report`, `armada_submit_triage` or
`armada_submit_release` (MCP only, with the mission's run token; see
[MCP_API.md](MCP_API.md#stage-submissions)). Each accepted submission is stored on the mission attempt
(`stage_submissions`, migration 138). The latest one of an attempt decides that attempt's output over
any marker line in the output; at completion it is appended to `AgentOutput` as an `[ARMADA:SUBMISSION]` block.

| Method | Path | Body | Response |
|--------|------|------|----------|
| GET | `/api/v1/missions/{id}/submissions` | | `200` `StageSubmission[]` of the mission, newest first and at most the newest 200: `Id`, `TenantId`, `MissionId`, `AttemptId`, `EmployeeName`, `EmployeeId`, `Kind` (`Plan`, `Verdict`, `Result`, `Report`, `Triage`, `Release`), `Source` (`Mcp`, or `Native` for an API endpoint captain without MCP), `Submission` (`Kind` and the member of that name: `Plan`, `Verdict`, `Result`, `Report`, `Triage` or `Release`), `FindingIds` (the findings it filed) and `CreatedUtc`; `404` when the mission is missing or out of scope |

Access follows the handoff artifact rules: global admins see every tenant, everyone else their own tenant, a captain
session its own voyage or its own mission and the stage it depends on; conversation turns get `403`.

```bash
curl http://localhost:7890/api/v1/missions/msn_abc123/submissions -H "Authorization: Bearer <token>"
```

---

### Reliability

Pipeline reliability reads (1.5.0). Rules live in `ReliabilityAccessService`, shared with the MCP tools
`get_mission_attempts`, `get_reliability_summary`, `list_gate_reports` and `get_gate_report`.

| Method | Path | Body | Response |
|--------|------|------|----------|
| GET | `/api/v1/missions/{id}/attempts` | | `200` `MissionAttemptHistory`: `MissionId`, `VoyageId`, `EmployeeName`, `Mode`, `Status`, `CaptainId`, `Tier`, `TierUpCount`, `TieredUpFromCaptainId`, `TieredUpFromModel`, `ReworkTieredUp`, `RedispatchAttempts`, `OutputRepairAttempts`, `NoOpRedispatchAttempts`, `StallRecoveryAttempts`, `ModelTimeoutRecoveries`, `ProcessExitRecoveries`, `AdmiralRestartRecoveries`, `HostLostRecoveries` (recoveries per cause, 1.7.0), and `Attempts` oldest first (`OutcomeId`, `Attempt`, `ReworkRound`, `CaptainId`, `CaptainName`, `Runtime`, `Model`, `ModelProvider`, `ModelEndpointId`, `Disposition`, `FailureKind`, `FailureReason`, `RuntimeFailureKind`, `ContractRepairKind`, `IsRepair`, `TieredUp`, `NextCaptainId`, `JudgeVerdict`, `SuspectedCause`, `IsEvaluation`, `StartedUtc`, `EndedUtc`, `DurationMs`); `404` when the mission is missing or out of scope |
| GET | `/api/v1/reliability/summary` | | `200` `ReliabilitySummary`: `FromUtc`, `ToUtc`, `OutcomesRead`, `Truncated`, `Totals`, paging, and `Rows` per (model, employee): `Attempts`, `Completed`, `Failed`, `Relaunched`, `Repairs`, `TierUps`, `Unclassified`, `CompletionRate`, `UnclassifiedRate`, `FailureKinds`, `RuntimeFailureKinds`, `Tiers` (attempts per captain tier), `MedianDurationMs` |
| GET | `/api/v1/reliability/gate-reports` | | `200` `EnumerationResult<GateReport>`, newest first (`maxResults` 1-100, default 10) |
| POST | `/api/v1/reliability/gate-reports` | `GateReport` | `201` the stored report with `Id` (`gate-` prefix) and `UploadedUtc` |
| GET | `/api/v1/reliability/gate-reports/{id}` | | `200` one `GateReport`; `latest` returns the newest; `404` when none |

CLI: `armada mission attempts <id>` and `armada battery report [id]`. `armada mission create` takes `--employee`, `--duty` and
`--mode`; `armada employee ladder <name> --rung runtime=...,model=...,endpoint=...,tier=...` (repeat in order, or
`--clear`) replaces an employee's ladder; `armada model-profile update <id>` sets `--tier` and one recovery or
timeout override per flag (`-1` clears it), reading the profile first so the other overrides keep their values.

Attempts follow the mission read rules: a global admin sees every tenant, a tenant admin the tenant, a user their own
missions. Each attempt is one stage outcome. `IsRepair` is true for an output repair rerun or a deterministic or
format-only contract repair. `TieredUp` is true when the mission moved to `NextCaptainId` after the attempt.

The summary counts stage outcomes in a window: the last 14 days by default (`fromUtc`, `toUtc`), at most 90.
`CompletionRate` is completed over completed, failed and tiered-up attempts. `UnclassifiedRate` is the share of
attempts whose runtime exit was `Unclassified`. Production attempts only, unless `includeEvaluation=true`. Filters:
`tenantId` (global admins; ignored otherwise), `model`, `employee`, `duty`, `vesselId`. Sort: `sort` (`Attempts` (default),
`CompletionRate`, `UnclassifiedRate`, `Repairs`, `TierUps`, `Failures`, `Model`, `EmployeeName`) and `descending`
(default true), paged with `maxResults` (1-1000, default 50), `skip` and `continuationToken`. At most 50,000 outcomes are read
(newest first); past that `Truncated` is true. Captain sessions get `403`.

Gate reports are the acceptance gate output of `src/Armada.Gate` (G1 to G12 with per-pipeline counts). The runner
uploads the report it wrote to `benchmarks/results` unless run with `--no-upload`. Only a global admin uploads.
Global and tenant admins read. The Admiral keeps the newest 200 under `<data>/gate-reports/`. A report must hold at
least one measure or pipeline and be at most 1 MiB.

```bash
curl "http://localhost:7890/api/v1/reliability/summary?employee=Software%20Engineer&sort=CompletionRate" -H "Authorization: Bearer <token>"
```

---

### Black Box

A **black box entry** (`bbx_`) records where, how and why a mission or voyage failed: the failure site (phase, step,
host, source file and method), the mechanism (exception, exit code, failing command or git operation), the status
before and after, the workspace and conflict state, the configuration in effect and where each value came from, the
evidence (stored as objects), and the advisor's analysis (findings, a triage verdict, configuration recommendations,
Armada improvements and ranked recovery paths). Armada captures one entry per failed attempt; the newest one is the
subject's **current** entry (`IsCurrent`), and `LastBlackBoxEntryId` on the mission (`GET /api/v1/missions/{id}`) and on
the voyage names it. The record is versioned (`SchemaVersion`; see [BLACKBOX_SCHEMA.md](BLACKBOX_SCHEMA.md)) and the
concepts, retention and storage targets are in [BLACKBOX.md](BLACKBOX.md). Every route calls `IBlackBoxService`, the
same service the MCP tools and WebSocket commands use, so scoping and errors match on every surface.

**Visibility.** A global admin sees every tenant's entries, a tenant admin the entries of their tenant, and a regular
user their own entries (the entry's `UserId`). An entry the caller cannot see is `404` `BlackBoxNotFound`, never `403`,
so nothing leaks whether another tenant's entry exists. An entry being deleted reads as `409` `BlackBoxDeleting`.

**Authorization.** The permission levels below are declared in `RouteAuthorizationRegistry` (resource `BlackBox`).
The handlers narrow further: the recovery and recommendation routes authorize each recorded step as if the caller had
called that MCP tool directly (`restart_mission`, `retry_landing`, `update_vessel` and the other supported tools need a
tenant admin, so a regular user's confirmed run is `403`), and storage migration needs a global admin.

| Routes | Permission |
|---|---|
| The entry, mission, voyage, brief, section, object, download and notes reads (`GET`) and their `POST .../enumerate` twins, `GET /api/v1/blackbox`, `POST /api/v1/blackbox/enumerate`, `POST /api/v1/blackbox/search`, `POST /api/v1/blackbox/bundle`, `POST /api/v1/blackbox/hotspots/enumerate`, `POST /api/v1/blackbox/fingerprints/enumerate`, `POST /api/v1/blackbox/resilience-gaps/enumerate`, `GET .../fingerprints/{fingerprint}/trend` | Authenticated |
| `POST /api/v1/blackbox/{id}/notes`, `POST .../resolve`, `POST .../pin`, `POST .../unpin` | Authenticated |
| `POST /api/v1/blackbox/{id}/recovery/{pathId}`, `POST /api/v1/blackbox/{id}/recommendations/{recommendationId}/apply` | Authenticated (each step authorized as its tool) |
| `GET /api/v1/blackbox/retention`, `POST /api/v1/blackbox/{id}/reanalyze`, `DELETE /api/v1/blackbox/{id}`, `POST /api/v1/blackbox/delete` | TenantAdmin |
| `POST /api/v1/blackbox/{id}/export-fixture`, `GET /api/v1/blackbox/storage`, `POST /api/v1/blackbox/storage/migrate`, `GET /api/v1/blackbox/storage/migrations/{id}`, `POST /api/v1/blackbox/purge`, `POST /api/v1/blackbox/gc`, `POST /api/v1/blackbox/backfill` | AdminOnly |

#### Black box errors

Black box errors use the standard [error body](#error-responses) with a `BlackBoxErrorDetail` in `Data`: `Code` is
the black box code and `Field` names the offending parameter for `InvalidArgument`. Branch on `Data.Code`.

| HTTP | `Error` | `Data.Code` | When |
|---|---|---|---|
| 400 | `BadRequest` | `InvalidArgument` | A bad parameter or body (`Data.Field` names it when known): an unknown section, a `redactHosts` that is not `true` or `false`, an object `offset` below 0 or `length` outside 1 to 1048576, a note body outside 1 to 8000 characters, a search query outside 1 to 200 characters, a resolve note over 2000 or link over 1000 characters, an invalid filter value, an advice-only recommendation, or a recovery step that names an unsupported tool or another subject |
| 400 | `BadRequest` | `CollectionLimitExceeded` | More than 1000 ids in `POST /api/v1/blackbox/delete` (a `CollectionLimitErrorDetail`; nothing is deleted) |
| 403 | `Forbidden` | (none) | The route's permission level, a recovery step the caller could not call directly, or storage migration without a global admin |
| 404 | `NotFound` | `BlackBoxNotFound` | The entry, the mission's or voyage's entry, the object, the recovery path or the recommendation does not exist or is not visible |
| 409 | `Conflict` | `BlackBoxDeleting` | The entry is being deleted |
| 409 | `Conflict` | `BlackBoxObjectCorrupt` | The object's bytes do not match its stored SHA-256 |
| 409 | `Conflict` | `BlackBoxConfirmationRequired` | A confirmed recovery or recommendation run without a valid `ConfirmToken`, or a path marked `DataLossRisk` without `AcknowledgeDataLoss` |
| 410 | `NotFound` | `BlackBoxObjectMissing` | The object's row exists but the store lost its bytes |
| 503 | `ServiceUnavailable` | `BlackBoxStoreUnavailable` | The storage target is unreachable, the target is not implemented, or the black box is not wired on this server (every route then answers `503`) |
| 503 | `ServiceUnavailable` | `BlackBoxActionsUnavailable` | A confirmed recovery or recommendation run on a host with no action executor wired |

```json
{
  "Error": "NotFound",
  "StatusCode": 404,
  "Description": "The requested resource was not found.",
  "Message": "Black box entry bbx_doesnotexist_0000000000 not found.",
  "Data": { "Code": "BlackBoxNotFound" }
}
```

```json
{
  "Error": "BadRequest",
  "StatusCode": 400,
  "Description": "The request was invalid or malformed.",
  "Message": "section must be one of Subject, Status, Site, Mechanism, Classification, Workspace, Conflict, Scope, Configuration, Attempts, Evidence, Analysis, Related, Voyage, Redaction or Truncation.",
  "Data": { "Code": "InvalidArgument", "Field": "section" }
}
```

Other service errors keep the standard mapping: `InvalidOperationException` (another storage migration still running)
is `409` `Conflict` without a black box code.

#### GET /api/v1/missions/{id}/blackbox

The mission's current black box entry with its versioned record.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Mission ID (`msn_` prefix) |
| `includeRecord` | query | `false` returns the index row only (no `Record`). Default `true` |

**Response:** `200 OK` with a `BlackBoxEntry` (the index fields plus `Record`, a `BlackBoxRecord`; see
[BLACKBOX_SCHEMA.md](BLACKBOX_SCHEMA.md)). Trimmed:

```json
{
  "Id": "bbx_mvu1ftcv_zcdofOBmjhY",
  "TenantId": "default",
  "UserId": "default",
  "SubjectType": "Mission",
  "MissionId": "msn_mvu1fjp0_9Wd6Uuyp262",
  "VoyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
  "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
  "FleetId": "flt_mvu1fcwu_pUQGp88qTcb",
  "MissionTitle": "Retry landings deferred on a dirty checkout",
  "VesselName": "demo-api",
  "Attempt": 1,
  "IsCurrent": true,
  "Phase": "Execution",
  "Step": "ProcessCrash",
  "FailureKind": "Crash",
  "StatusAfter": "Failed",
  "Triage": "Transient",
  "Fingerprint": "9eab364095ddc8148f79ed0e7a81303bb19a5f115eba491962241d1a1403cead",
  "CaptureMode": "Backfill",
  "State": "Analyzed",
  "Resolution": "Open",
  "Pinned": false,
  "StorageTarget": "Database",
  "TotalBytes": 9635,
  "ObjectCount": 5,
  "SchemaVersion": 1,
  "RulesVersion": 1,
  "ArmadaVersion": "2.1.0+5de469cff2709733b1ffb68fbc45d1303e9e41be",
  "ArmadaCommit": "5de469cff2709733b1ffb68fbc45d1303e9e41be",
  "ReasonExcerpt": "Captain process exited with code 134 after 4m12s while running dotnet test (Test.Automated aborted: Fatal error. System.AccessViolationException in SQLitePCL.raw.sqlite3_step). Retry once the test host is stable.",
  "Summary": "Mission \"Retry landings deferred on a dirty checkout\" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step ProcessCrash (kind Crash). The captain's process exited with code unknown before finishing. Triage: Transient (low confidence). Suggested next step: restart the mission (bbx-exec-006.restart).",
  "EnrichmentAttempts": 0,
  "ExpiresUtc": "2027-04-27T21:11:05.310433Z",
  "CreatedUtc": "2026-10-29T21:11:05.310433Z",
  "EnrichedUtc": "2026-10-29T21:11:05.416673Z",
  "AnalyzedUtc": "2026-10-29T21:11:05.430708Z",
  "LastUpdateUtc": "2026-10-29T21:11:05.436313Z",
  "Record": {
    "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
    "SchemaVersion": 1,
    "RulesVersion": 1,
    "CaptureMode": "Backfill",
    "State": "Analyzed",
    "CreatedUtc": "2026-10-29T21:11:05.310433Z",
    "Subject": { "SubjectType": "Mission", "MissionId": "msn_mvu1fjp0_9Wd6Uuyp262", "Title": "Retry landings deferred on a dirty checkout", "VesselName": "demo-api", "VesselRepoUrl": "/Users/alex/src/demo-api", "VesselDefaultBranch": "main", "Attempt": 1 },
    "Status": { "After": "Failed", "ChangedUtc": "2026-10-29T21:11:05.290000Z", "Timeline": [ { "Status": "Failed", "Utc": "2026-10-29T21:11:05.290000Z", "Source": "failure write" } ] },
    "Site": { "Phase": "Execution", "Step": "ProcessCrash", "HostKind": "Admiral", "Host": "Admiral", "Component": "BlackBoxSweeper" },
    "Classification": { "Kind": "Crash", "RawReason": "Captain process exited with code 134 after 4m12s while running dotnet test ...", "SuspectedCause": "None" },
    "Configuration": { "Values": [ { "Setting": "LandingMode", "Value": "MergeAndPush", "Source": "Global" }, { "Setting": "BlackBoxRetentionDays", "Value": "180", "Source": "Global" } ] },
    "Analysis": {
      "Summary": "Mission \"Retry landings deferred on a dirty checkout\" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step ProcessCrash (kind Crash). ...",
      "Why": [ { "RuleId": "BBX-EXEC-006", "Statement": "The captain's process exited with code unknown before finishing.", "Confidence": "Medium", "EvidenceRefs": [ "mechanism.exitCode", "evidence/agent-output.txt" ] } ],
      "RecoveryPaths": [
        {
          "Id": "bbx-exec-006.restart",
          "Rank": 1,
          "Title": "Restart the mission",
          "Steps": [ { "Order": 1, "Description": "Restart msn_mvu1fjp0_9Wd6Uuyp262.", "McpCommand": "restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}", "RestCommand": "POST /api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/restart", "CliCommand": "armada mission restart msn_mvu1fjp0_9Wd6Uuyp262", "Action": { "Tool": "restart_mission", "Arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262" } }, "DataLossRisk": false } ],
          "Risk": "Low",
          "DataLossRisk": false,
          "ExpectedOutcome": "A fresh process runs the mission.",
          "RuleId": "BBX-EXEC-006"
        }
      ],
      "Triage": { "Verdict": "Transient", "Confidence": "Low", "Votes": [ { "RuleId": "BBX-EXEC-006", "Verdict": "Transient", "Weight": 1 } ], "TiedWith": [] }
    },
    "Truncation": { "Fields": [], "FieldTotal": 0, "TimedOut": false, "Notes": [ "Captured by the backfill after the fact; the failure site's volatile facts (git state, exception, command output) are missing." ] }
  }
}
```

The full record also carries `Mechanism`, `Workspace`, `Conflict`, `Scope`, `Attempts`, `Evidence`, `Related`,
`Voyage` and `Redaction` (null-valued properties are omitted on REST, as everywhere).

**Errors:** `404` `BlackBoxNotFound` when the mission has no entry, does not exist, or belongs to another tenant; `409`
`BlackBoxDeleting`.

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox?includeRecord=false"
```

#### GET /api/v1/missions/{id}/blackbox/brief

The **FIX THIS** brief of the mission's current entry, as Markdown, rendered live from the record (so renderer
improvements apply to old entries) with the ten newest notes. There is one brief per entry, written for a coding agent
asked to FIX THIS: it triages the failure (UserConfig, MissionBrief, Transient, ArmadaDefect or External) and fixes it
with evidence.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Mission ID (`msn_` prefix) |
| `redactHosts` | query | `true` strips absolute paths, host names and user names (for sharing outside the installation). Default `false` |

**Response:** `200 OK`, `Content-Type: text/markdown; charset=utf-8`, with an `ETag` (the SHA-256 of the brief). A
request whose `If-None-Match` matches the ETag gets `304 Not Modified` with no body.

```http
HTTP/1.1 200 OK
Content-Type: text/markdown; charset=utf-8
ETag: "8ab20f3e79e66833196d2ae57c1f21ae858d88fbb3ea58c236770ff4fd7aa1d8"
```

```markdown
# FIX THIS: Retry landings deferred on a dirty checkout (mission msn_mvu1fjp0_9Wd6Uuyp262)

You are asked to FIX THIS. This brief is a self-contained black box entry from Armada, a multi-agent orchestration system. It records where, how and why a mission failed, with evidence.

Before changing anything, triage the failure. Decide which one it is, and say why, quoting the evidence below:

1. **UserConfig**: the user's Armada configuration (vessel, captain, employee, landing mode, commands).
...

## Summary

Mission "Retry landings deferred on a dirty checkout" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step ProcessCrash (kind Crash). ...

## Recovery

### 1. Restart the mission (bbx-exec-006.restart)

Risk: Low. Expected: A fresh process runs the mission.
...
```

**Errors:** `400` `InvalidArgument` (`Field` `redactHosts`) when `redactHosts` is not `true` or `false`; `404`
`BlackBoxNotFound` when there is no visible entry.

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox/brief?redactHosts=true"
```

#### GET /api/v1/missions/{id}/blackbox/entries

One page of the mission's entries (one per failed attempt, current and superseded), newest first.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Mission ID (`msn_` prefix) |
| `maxResults` | query | 1 to 1000 (normalized), default 10 |
| `skip` | query | Records to pass over from the start (default 0) |
| `continuationToken` | query | Token of the last result, to read the next page; not with `skip` |
| `order` | query | `CreatedDescending` (default) or `CreatedAscending` |

**Response:** `200 OK` with `EnumerationResult<BlackBoxEntrySummary>`. An unknown or invisible mission is an empty page,
not a `404`.

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Id": "bbx_mvu1ftcv_zcdofOBmjhY",
      "SubjectType": "Mission",
      "MissionId": "msn_mvu1fjp0_9Wd6Uuyp262",
      "VoyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
      "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
      "MissionTitle": "Retry landings deferred on a dirty checkout",
      "VesselName": "demo-api",
      "Attempt": 1,
      "IsCurrent": true,
      "Phase": "Execution",
      "Step": "ProcessCrash",
      "FailureKind": "Crash",
      "StatusAfter": "Failed",
      "Triage": "Transient",
      "Fingerprint": "9eab364095ddc8148f79ed0e7a81303bb19a5f115eba491962241d1a1403cead",
      "CaptureMode": "Backfill",
      "State": "Analyzed",
      "Resolution": "Open",
      "Pinned": false,
      "ReasonExcerpt": "Captain process exited with code 134 after 4m12s while running dotnet test (Test.Automated aborted: Fatal error. System.AccessViolationException in SQLitePCL.raw.sqlite3_step). Retry once the test host is stable.",
      "TotalBytes": 9635,
      "ObjectCount": 5,
      "CreatedUtc": "2026-10-29T21:11:05.310433Z",
      "ExpiresUtc": "2027-04-27T21:11:05.310433Z"
    }
  ],
  "TotalMs": 0
}
```

#### POST /api/v1/missions/{id}/blackbox/entries/enumerate

POST twin of `GET /api/v1/missions/{id}/blackbox/entries`: the paging in the body (`EnumerationQuery`: `MaxResults`,
`Skip`, `ContinuationToken`, `Order`); querystring values override the body. Same response.

**Permission:** Authenticated

```json
{ "MaxResults": 25, "Order": "CreatedDescending" }
```

#### GET /api/v1/voyages/{id}/blackbox

The voyage's current entry with its record (`includeRecord=false` for the index row). A voyage entry has
`SubjectType` `Voyage`, phase `Voyage`, and a `Record.Voyage` rollup that points at the root failed mission.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Voyage ID (`vyg_` prefix) |
| `includeRecord` | query | Default `true` |

```json
{
  "Id": "bbx_mvu1ftew_95PyT7WmtrV",
  "SubjectType": "Voyage",
  "VoyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
  "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
  "MissionTitle": "Harden landing retries",
  "VesselName": "demo-api",
  "Attempt": 1,
  "IsCurrent": true,
  "Phase": "Voyage",
  "Step": "SettlementFailed",
  "FailureKind": "Crash",
  "StatusAfter": "Failed",
  "Triage": "Transient",
  "CaptureMode": "Backfill",
  "State": "Analyzed",
  "Resolution": "Open",
  "ReasonExcerpt": "Mission msn_mvu1fjp0_9Wd6Uuyp262 failed: Captain process exited with code 134 after 4m12s while running dotnet test ...",
  "Summary": "Voyage \"Harden landing retries\" (vyg_mvu1fjoz_xO6urNkcaHp) failed during Voyage at step SettlementFailed (kind Crash). ... Suggested next step: recover the root mission first (bbx-voy-001.recover-root).",
  "CreatedUtc": "2026-10-29T21:11:05.382585Z"
}
```

**Errors:** `404` `BlackBoxNotFound` when the voyage has no entry or is not visible; `409` `BlackBoxDeleting`.

#### GET /api/v1/voyages/{id}/blackbox/brief

The brief of the voyage's current entry; the same `redactHosts` parameter, `ETag` and errors as
[the mission brief](#get-apiv1missionsidblackboxbrief).

**Permission:** Authenticated

#### GET /api/v1/blackbox

One page of the entries visible to the caller, newest first.

**Permission:** Authenticated

| Parameter | Description |
|---|---|
| `tenantId` | Tenant filter (global admins only; ignored otherwise) |
| `fleetId`, `vesselId`, `voyageId`, `missionId`, `captainId`, `harborId` | Id filters |
| `subjectType` | `Mission` or `Voyage` |
| `phase` | `BlackBoxPhaseEnum`: `Dispatch`, `Provision`, `Execution`, `Completion`, `Review`, `Handoff`, `Landing`, `MergeQueue`, `Recovery`, `Voyage`, `External` |
| `step` | `BlackBoxStepEnum` name (for example `DirtyCheckout`, `ProcessCrash`) |
| `kind` | `MissionFailureKindEnum` name (for example `LandingConflict`, `Crash`) |
| `triage` | `Unknown`, `UserConfig`, `MissionBrief`, `Transient`, `ArmadaDefect`, `External` |
| `resolution` | `Open`, `Resolved`, `Duplicate`, `WontFix`, `ArmadaFixed` |
| `state` | `Captured`, `Enriched`, `Analyzed`, `EnrichmentFailed`, `ObjectMissing`, or `Deleting` (entries being deleted are hidden unless this filter asks for them) |
| `captureMode` | `Inline`, `Sweeper` or `Backfill` |
| `fingerprint` | Failure fingerprint (entries of the same failure mode) |
| `pinned`, `isCurrent` | `true` or `false` |
| `resilienceScope` | `true` for entries in Armada's handoff and landing scope (phases `Handoff`, `Landing`, `MergeQueue`, `Recovery` and `Provision`, the `InvalidOutput` and `ReviewApprovedDockMissing` steps and the `InvalidOutput` kind), `false` for the rest |
| `path` | Repository path recorded in any file role (conflicted, dirty, out of scope, changed) |
| `createdAfter`, `createdBefore` | ISO 8601 UTC |
| `maxResults`, `skip`, `continuationToken`, `order` | Paging (page size 1 to 1000, default 10); `CreatedDescending` (default, id as the tie-break) or `CreatedAscending` |

Enum values are case-insensitive. **Response:** `200 OK` with `EnumerationResult<BlackBoxEntrySummary>` (rows as in
[the mission entries](#get-apiv1missionsidblackboxentries)). **Errors:** `400` `InvalidArgument` (with `Field`) for a
value that does not parse.

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/blackbox?vesselId=vsl_mvu1ffz5_4Vb0gY5fhKv&resolution=Open&maxResults=25"
```

#### POST /api/v1/blackbox/enumerate

POST twin of `GET /api/v1/blackbox`: the same filters and paging in a `BlackBoxEnumerateRequest` body (PascalCase or
camelCase); `maxResults`, `skip` and `continuationToken` in the querystring override the body. A malformed body is `400`.

**Permission:** Authenticated

```json
{
  "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
  "Phase": "Landing",
  "Triage": "UserConfig",
  "IsCurrent": true,
  "MaxResults": 25
}
```

#### POST /api/v1/blackbox/search

Full-text search (case-insensitive substring) over the reason, summary and notes of the visible entries, with the same
filters and paging as `POST /api/v1/blackbox/enumerate`.

**Permission:** Authenticated

```json
{ "Query": "SQLitePCL", "MaxResults": 10 }
```

**Response:** `200 OK` with `EnumerationResult<BlackBoxEntrySummary>`. **Errors:** `400` `InvalidArgument` when `Query`
is empty or over 200 characters.

#### POST /api/v1/blackbox/bundle

A maintainer bundle: up to `Max` (1 to 50, default 50) of the newest matching entries grouped by fingerprint (highest
resilience severity first, then most frequent), as one Markdown document with the FIX THIS brief, the proposed Armada
changes and the regression test of each failure mode (`Format` `Markdown`, the default) or JSON summaries (`Format`
`Json`; each `BlackBoxBundleGroup` adds `Severity`, `SelfHealable`, `ProposedChanges` and `RegressionTest`). The body
takes the `BlackBoxEnumerateRequest` filters plus `Max`, `Format`, `RedactHosts` and `AllFailures`. By default
(`AllFailures` false and neither `Triage` nor `ResilienceScope` set) the bundle holds the Armada resilience gaps:
entries in handoff and landing scope triaged `ArmadaDefect`, with a preamble asking for Armada missions; set
`AllFailures` true to bundle every failure. Content is capped at 1 MB (`Truncated` true when cut).

**Permission:** Authenticated

```json
{ "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Max": 20, "Format": "Markdown", "RedactHosts": true, "AllFailures": false }
```

```json
{
  "Format": "Markdown",
  "EntryCount": 3,
  "FingerprintCount": 3,
  "Content": "# Armada black box maintainer bundle\n\nThese are 3 Armada black box entries in 3 failure modes, grouped by fingerprint (most frequent first). You are asked to improve Armada itself. ...",
  "Truncated": false
}
```

#### POST /api/v1/blackbox/hotspots/enumerate

One page of directories that recur in black box file rows, most files first (then vessel and directory).

**Permission:** Authenticated

| Body field | Description |
|---|---|
| `VesselId` | Vessel filter |
| `Role` | `BlackBoxFileRoleEnum`: `Conflicted` (the default), `DirtyInCheckout`, `OutOfScope`, `ChangedByMission`, `ChangedByConflictingMission`, `BoundaryViolation`; `null` counts every role |
| `CreatedAfter`, `CreatedBefore` | Date range of the entries |
| `MaxResults`, `Skip`, `ContinuationToken` | Paging (1 to 1000, default 10; the querystring overrides) |

```json
{ "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Role": "DirtyInCheckout", "MaxResults": 3 }
```

```json
{
  "Success": true,
  "MaxResults": 3,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 3,
  "Objects": [
    { "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Directory": "src/Armada.Server/Routes", "FileCount": 12, "EntryCount": 1, "LastSeenUtc": "2026-10-29T21:11:05.310433Z" },
    { "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Directory": "src/Armada.Core/Services", "FileCount": 8, "EntryCount": 1, "LastSeenUtc": "2026-10-29T21:11:05.310433Z" },
    { "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Directory": "src/Armada.Dashboard/src/pages", "FileCount": 4, "EntryCount": 1, "LastSeenUtc": "2026-10-29T21:11:05.310433Z" }
  ],
  "TotalMs": 0
}
```

`Directory` is empty for files at the repository root.

#### POST /api/v1/blackbox/resilience-gaps/enumerate

One page of Armada resilience gaps: failure modes (fingerprints) in Armada's own handoff and landing that the black box
triaged `ArmadaDefect`, grouped by fingerprint and ordered most severe first within the page (then occurrences, then
last seen). Body (`BlackBoxResilienceGapRequest`): `VesselId`, `Resolution`, `Phase`, `CreatedAfter`, `CreatedBefore`,
`MaxResults` (at most 50; larger values are capped), `Skip`, `ContinuationToken`. Scoped like the other lists.

**Permission:** Authenticated

```json
{ "MaxResults": 10, "Resolution": "Open" }
```

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Fingerprint": "9c1f0e6d2a7b4c3e8f5a1d0b6c2e7f4a9b3d8c1e5f0a2b7c4d9e6f3a8b1c5d2e",
      "Phase": "Landing",
      "Step": "TargetIntegration",
      "FailureKind": "LandingConflict",
      "Occurrences": 3,
      "OpenCount": 3,
      "FirstSeenUtc": "2026-10-27T09:14:02.110000Z",
      "LastSeenUtc": "2026-10-29T21:11:05.310433Z",
      "LatestEntryId": "bbx_mvu1ftew_95PyT7WmtrV",
      "LatestMissionId": "msn_mvu1fjp0_9Wd6Uuyp262",
      "LatestMissionTitle": "Retry landings deferred on a dirty checkout",
      "VesselName": "demo-api",
      "ArmadaVersions": [ "2.1.0" ],
      "Severity": "High",
      "SelfHealable": "Yes",
      "Suspected": false,
      "TopProposedChange": {
        "Rank": 1,
        "Title": "Recreate a missing dock worktree from the branch before landing",
        "Change": "Before landing, EnsureLandingDockAsync should check that the dock worktree exists ...",
        "AcceptanceTest": "Services.LandingPipeline: delete the dock directory of a WorkProduced mission, land it, and assert ...",
        "Severity": "High",
        "RuleId": "BBX-LAND-002",
        "CodePointers": [ "src/Armada.Server/MissionLandingHandler.cs:EnsureLandingDockAsync" ],
        "MissionBrief": null
      },
      "DetectionGap": "The dock was reclaimed or its directory removed while the mission still had to land ...",
      "RuleIds": [ "BBX-LAND-002", "BBX-PRIOR-ARMADA" ]
    }
  ],
  "TotalMs": 0
}
```

| Field | Type | Description |
|---|---|---|
| `Fingerprint` | string | Failure-mode fingerprint |
| `Phase`, `Step`, `FailureKind` | enum | Of the newest entry |
| `Occurrences`, `OpenCount` | long | Entries with the fingerprint that match the filter, and how many are open |
| `FirstSeenUtc`, `LastSeenUtc` | datetime | First and last sighting |
| `LatestEntryId`, `LatestMissionId`, `LatestMissionTitle`, `VesselName` | string | The newest entry and its mission |
| `ArmadaVersions` | string[] | Armada versions the fingerprint was seen in (at most 20) |
| `Severity` | enum | Resilience severity, escalated by recurrence (1 Medium, 3 High, 5 or 2 Armada versions Critical) |
| `SelfHealable` | enum | `Yes`, `No` or `Unknown`: whether Armada could have healed it by itself |
| `Suspected` | bool | The `ArmadaDefect` verdict rests on the handoff and landing prior (`BBX-PRIOR-ARMADA`) alone |
| `TopProposedChange` | object | The most impactful proposed Armada change (`BlackBoxProposedChange`, its `MissionBrief` left out), or null |
| `DetectionGap` | string | Why Armada did not catch it earlier, or null |
| `RuleIds` | string[] | Rules behind the newest entry's resilience section |

**Errors:** `400` `InvalidArgument` when `CreatedAfter` is after `CreatedBefore` or a body field does not parse.

#### POST /api/v1/blackbox/fingerprints/enumerate

One page of failure modes (entries grouped by fingerprint), ordered by count, then last seen, then fingerprint. Body:
`VesselId`, `Resolution` (count only entries with this resolution), `CreatedAfter`, `CreatedBefore`, `MaxResults`,
`Skip`, `ContinuationToken`.

**Permission:** Authenticated

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 3,
  "Objects": [
    {
      "Fingerprint": "9eab364095ddc8148f79ed0e7a81303bb19a5f115eba491962241d1a1403cead",
      "Count": 1,
      "OpenCount": 1,
      "FirstSeenUtc": "2026-10-29T21:11:05.310433Z",
      "LastSeenUtc": "2026-10-29T21:11:05.310433Z",
      "LatestEntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
      "Phase": "Execution",
      "Step": "ProcessCrash",
      "FailureKind": "Crash"
    }
  ],
  "TotalMs": 0
}
```

#### GET /api/v1/blackbox/fingerprints/{fingerprint}/trend

Occurrences of one fingerprint per Armada version, ordered by first sighting, with open and `ArmadaFixed` counts, so a
maintainer can tell whether a release fixed it. Scoped to what the caller can see; at most 1000 entries and 100
versions (`Truncated` true when cut).

**Permission:** Authenticated

```json
{
  "Fingerprint": "9eab364095ddc8148f79ed0e7a81303bb19a5f115eba491962241d1a1403cead",
  "Phase": "Execution",
  "Step": "ProcessCrash",
  "Total": 1,
  "Truncated": false,
  "Versions": [
    {
      "ArmadaVersion": "2.1.0+5de469cff2709733b1ffb68fbc45d1303e9e41be",
      "Count": 1,
      "OpenCount": 1,
      "ArmadaFixedCount": 0,
      "FirstSeenUtc": "2026-10-29T21:11:05.310433Z",
      "LastSeenUtc": "2026-10-29T21:11:05.310433Z"
    }
  ]
}
```

**Errors:** `400` `InvalidArgument` for an empty fingerprint.

#### GET /api/v1/blackbox/{id}

One entry with its record (`includeRecord=false` for the index row only). Same shape as
[the mission entry](#get-apiv1missionsidblackbox).

**Permission:** Authenticated

**Errors:** `404` `BlackBoxNotFound` when missing or not visible; `409` `BlackBoxDeleting` while it is being deleted.

#### GET /api/v1/blackbox/{id}/brief

The brief of one entry; the same `redactHosts` parameter, `ETag` and errors as
[the mission brief](#get-apiv1missionsidblackboxbrief).

**Permission:** Authenticated

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/brief"
```

#### GET /api/v1/blackbox/{id}/sections/{section}

One record section, so a client reads only what it needs. `section` (case-insensitive) is one of `Subject`, `Status`,
`Site`, `Mechanism`, `Classification`, `Workspace`, `Conflict`, `Scope`, `Configuration`, `Attempts`, `Evidence`,
`Analysis`, `Resilience` (the record's `Analysis` holding only `Resilience` and `Triage`: whether Armada could have
healed it, the detection gap, code pointers, proposed Armada changes and the regression test), `Handoff` (the handoff
and landing trail: ordered steps, automatic recoveries, dock transitions, target movement), `Related`, `Voyage`,
`Redaction` or `Truncation`.

**Permission:** Authenticated

**Response:** `200 OK` with a `BlackBoxSectionResult` (`EntryId`, `Section`, `Record`). The record carries its header
fields and the requested section; the other sections are null (omitted on REST), except `Attempts` (an empty list),
`Redaction` and `Truncation`, which are always present.

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "Section": "Analysis",
  "Record": {
    "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
    "SchemaVersion": 1,
    "RulesVersion": 1,
    "CaptureMode": "Backfill",
    "State": "Analyzed",
    "CreatedUtc": "2026-10-29T21:11:05.310433Z",
    "Attempts": [],
    "Analysis": {
      "Summary": "Mission \"Retry landings deferred on a dirty checkout\" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step ProcessCrash (kind Crash). ...",
      "SummaryIsModelWritten": false,
      "Why": [ { "RuleId": "BBX-EXEC-006", "Statement": "The captain's process exited with code unknown before finishing.", "Confidence": "Medium", "EvidenceRefs": [ "mechanism.exitCode", "evidence/agent-output.txt" ] } ],
      "ConfigRecommendations": [],
      "ArmadaImprovements": [],
      "RecoveryPaths": [ { "Id": "bbx-exec-006.restart", "Rank": 1, "Title": "Restart the mission", "Risk": "Low", "DataLossRisk": false } ],
      "Triage": { "Verdict": "Transient", "Confidence": "Low", "Votes": [ { "RuleId": "BBX-EXEC-006", "Verdict": "Transient", "Weight": 1 } ], "TiedWith": [] }
    },
    "Redaction": { "RulesApplied": [], "RedactedCount": 0 },
    "Truncation": { "Fields": [], "FieldTotal": 0, "TimedOut": false, "Notes": [] }
  }
}
```

**Errors:** `400` `InvalidArgument` (`Field` `section`) for any other name; `404` `BlackBoxNotFound`.

#### GET /api/v1/blackbox/{id}/objects

One page of the entry's objects (`record.json`, `brief.md` and evidence such as
`evidence/git-status.txt`, `evidence/diff.patch`, `evidence/events.json`; the names are in
[BLACKBOX.md](BLACKBOX.md)), ordered by name. Entries written by v1.2.0 pre-release builds may also list
`brief.user.md` and `brief.maintainer.md`; they read like any other object.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Entry ID (`bbx_` prefix) |
| `maxResults`, `skip`, `continuationToken` | query | Paging (1 to 1000, default 10) |

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 5,
  "Objects": [
    {
      "Name": "evidence/events.json",
      "ContentType": "application/json",
      "ContentEncoding": "gzip",
      "SizeBytes": 207,
      "UncompressedBytes": 238,
      "Sha256": "efcf0f7d2a43858636910889b4aea078a55ce48e738a0c4910beb6e25fbb0527",
      "IsMissing": false,
      "CreatedUtc": "2026-10-29T21:11:05.436198Z"
    },
    {
      "Name": "record.json",
      "ContentType": "application/json",
      "ContentEncoding": "gzip",
      "SizeBytes": 3022,
      "UncompressedBytes": 10545,
      "Sha256": "4b4a919cda321245e9d9fe725e3dfdc7b7c0533b85e8e1419b01ddf05cc81b3d",
      "IsMissing": false,
      "CreatedUtc": "2026-10-29T21:11:05.434517Z"
    }
  ],
  "TotalMs": 0
}
```

`SizeBytes` is the stored (compressed) size; `UncompressedBytes` is what a read returns. **Errors:** `404`
`BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/objects/enumerate

POST twin of `GET /api/v1/blackbox/{id}/objects`: paging in an `EnumerationQuery` body; querystring values override it.

**Permission:** Authenticated

#### GET /api/v1/blackbox/{id}/objects/{name}

The object's bytes (decoded), with the object's own `Content-Type`. Encode a name that has a folder as **one** path
segment: `evidence%2Fgit-status.txt`, not `evidence/git-status.txt`.

**Permission:** Authenticated

| Parameter | In | Description |
|---|---|---|
| `id` | path | Entry ID (`bbx_` prefix) |
| `name` | path | Object name, URL-encoded (`record.json`, `evidence%2Fdiff.patch`) |
| `offset` | query | Byte offset (default 0, not negative) |
| `length` | query | Bytes to read, 1 to 1048576 (default 1048576, 1 MB) |

| Response header | Meaning |
|---|---|
| `ETag` | The SHA-256 of the bytes in this response (quoted): the decoded object, or the range `offset` and `length` selected, so each range has its own ETag and it is a checksum of the body you received; `If-None-Match` with it answers `304 Not Modified` |
| `X-BlackBox-Stored-Sha256` | The stored object's SHA-256, computed over the stored (gzip-encoded when `blackBox.storage.compress` is on) bytes; the Admiral verifies it on every read (`409` `BlackBoxObjectCorrupt` on a mismatch). It identifies the object, not the body |
| `X-BlackBox-Total-Bytes` | The object's decoded size |
| `X-BlackBox-Offset` | Where this read started |
| `X-BlackBox-Next-Offset` | Present while more remains: the `offset` of the next read |

```bash
curl -i -H "Authorization: Bearer $ARMADA_TOKEN" \
  "$ARMADA_URL/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/objects/evidence%2Fevents.json?length=200"
```

```http
HTTP/1.1 200 OK
Content-Type: application/json
Content-Length: 200
X-BlackBox-Total-Bytes: 892
X-BlackBox-Offset: 0
X-BlackBox-Next-Offset: 200
ETag: "5e24fe18f6c54c862503ff3203ef61ff55bd21ad5fcb5f96e5140441fa70f326"
```

**Errors:** `400` `InvalidArgument` for a negative `offset` or a `length` outside 1 to 1048576; `404` `BlackBoxNotFound`
for an unknown entry or object; `409` `BlackBoxObjectCorrupt` when the bytes do not match the SHA-256 (or
`BlackBoxDeleting`); `410` `BlackBoxObjectMissing` when the store lost the bytes; `503` `BlackBoxStoreUnavailable`.

#### GET /api/v1/blackbox/{id}/download

A `.zip` of every object of the entry (decoded) plus `manifest.json` (`BlackBoxDownloadManifest`: `entryId`,
`schemaVersion`, `missionId`, `voyageId`, `armadaVersion`, `createdUtc`, `generatedUtc`, `objects` with each object's
stored SHA-256, and `missingObjects`, the objects the store could not read). The manifest is camelCase.

**Permission:** Authenticated

```http
HTTP/1.1 200 OK
Content-Type: application/zip
ETag: "a050a6bb20bcf44ddf2700b3542536a9fb6a9915b0a08e3d53838e2797a2ae09"
Content-Disposition: attachment; filename="bbx_mvu1ftcv_zcdofOBmjhY.zip"
```

The ETag is the SHA-256 of the archive. **Errors:** `404` `BlackBoxNotFound`.

```bash
curl -OJ -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/download"
```

#### GET /api/v1/blackbox/{id}/notes

One page of the entry's notes (operator, agent, executive and system annotations, including the record of every
recovery dry run and run), newest first. Paging: `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`.

**Permission:** Authenticated

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Id": "bbn_mvu1gjri_gmnRF09pl9P",
      "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
      "TenantId": "default",
      "UserId": "default",
      "AuthorKind": "Operator",
      "Body": "Reproduced locally: the test host crashes in SQLitePCL under parallel suites. Restarting after pinning the native library.",
      "CreatedUtc": "2026-10-29T21:11:39.534200Z"
    }
  ],
  "TotalMs": 0
}
```

#### POST /api/v1/blackbox/{id}/notes/enumerate

POST twin of `GET /api/v1/blackbox/{id}/notes`: paging in an `EnumerationQuery` body; querystring values override it.

**Permission:** Authenticated

#### POST /api/v1/blackbox/{id}/notes

Add a note. Briefs include the ten newest notes.

**Permission:** Authenticated

| Body field | Description |
|---|---|
| `Body` | Markdown, 1 to 8000 characters (required) |
| `AuthorKind` | `Operator` (the REST default), `Agent`, `AskArmada` or `System` |

```json
{ "Body": "Reproduced locally: the test host crashes in SQLitePCL under parallel suites. Restarting after pinning the native library." }
```

**Response:** `200 OK` with the `BlackBoxNote` (`bbn_` id), as in the list above. **Errors:** `400` `InvalidArgument`
for an empty or oversized body; `404` `BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/resolve

Set the resolution, recompute the expiry (a resolved entry keeps `ResolvedRetentionDays`, default 30) and emit
`blackbox.resolved`. `Open` reopens the entry and clears `ResolvedUtc`.

**Permission:** Authenticated

| Body field | Description |
|---|---|
| `Resolution` | `Open`, `Resolved` (the default), `Duplicate`, `WontFix` or `ArmadaFixed` |
| `Note` | What fixed it (up to 2000 characters) |
| `Link` | Link to what fixed it, for example the landed commit or a pull request (up to 1000 characters) |

```json
{ "Resolution": "Resolved", "Note": "Restarted after pinning SQLitePCL; landed.", "Link": "https://github.com/example/demo-api/pull/42" }
```

**Response:** `200 OK` with the updated entry (without the record):

```json
{
  "Id": "bbx_mvu1ftcv_zcdofOBmjhY",
  "Resolution": "Resolved",
  "ResolutionNote": "Restarted after pinning SQLitePCL; landed.",
  "ResolutionLink": "https://github.com/example/demo-api/pull/42",
  "Pinned": false,
  "ExpiresUtc": "2026-11-28T21:11:39.835334Z",
  "ResolvedUtc": "2026-10-29T21:11:39.835334Z",
  "LastUpdateUtc": "2026-10-29T21:11:39.835678Z"
}
```

(Trimmed; the response carries every index field.) **Errors:** `400` `InvalidArgument`; `404` `BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/pin

Pin the entry so garbage collection keeps it: `Pinned` becomes true and `ExpiresUtc` is cleared. No body.

**Permission:** Authenticated

**Response:** `200 OK` with the updated entry. **Errors:** `404` `BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/unpin

Unpin the entry and recompute `ExpiresUtc` from the retention policy. No body.

**Permission:** Authenticated

**Response:** `200 OK` with the updated entry. **Errors:** `404` `BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/recovery/{pathId}

Run one recovery path recorded in the entry's analysis (`Record.Analysis.RecoveryPaths[].Id`, for example
`bbx-land-001.stash-retry`). It never takes a free-form command: only the recorded steps run, and each is authorized
as if the caller had called that tool directly. The supported tools are `retry_landing`, `restart_mission`,
`cancel_mission`, `unstick_dock`, `repair_dock`, `update_vessel` and `update_mission`; a step must target the entry's
own mission, vessel or dock. A manual step is reported, not run.

**Permission:** Authenticated (each step authorized as its tool)

| Body field | Description |
|---|---|
| `DryRun` | Default `true`: return the plan and a confirm token, run nothing |
| `ConfirmToken` | The token from the dry run; required when `DryRun` is `false` |
| `AcknowledgeDataLoss` | Required (`true`) for a path marked `DataLossRisk` (steps that use `cancel_mission` or `unstick_dock`), after the user agreed |
| `AuthorKind` | Author of the note the run adds (default `Operator` on REST) |

The flow is a dry run, then a confirmed run:

1. **Dry run.** `{ "DryRun": true }` (or an empty body) returns the plan and a `ConfirmToken` (`bbc_...`) that expires
   in 10 minutes. The token binds the entry, the path, the caller, the plan and the subject's current version (the
   mission's or voyage's status and last update).
2. **Confirm.** `{ "DryRun": false, "ConfirmToken": "bbc_..." }` runs the steps in order; the first failed step stops
   the run and the rest report "Not run". The token is single use and is consumed whatever happens.

A confirmed call without a token, with an unknown, used or expired token, a token for another entry, path or caller, or
after the mission or the plan changed (for example a re-analysis) is `409` `BlackBoxConfirmationRequired`: run a new
dry run. Every dry run and run is noted on the entry and emits `blackbox.recovery_run`.

Each step's preconditions are checked on the dry run and again on the confirm: `restart_mission` needs a Failed,
LandingFailed or Cancelled mission (a Pending mission was already restarted), `retry_landing` a LandingFailed or
WorkProduced one, `cancel_mission` one that is not already Cancelled or Complete, and the other steps need their
mission, vessel or dock to still exist. When one is not met the response is `200` with `Refused` `true`, `Succeeded`
`false` and `UnmetPreconditions` naming each step; a refused dry run issues no `ConfirmToken`, and a refused confirm
runs nothing (every step reports "Not run") and notes the refusal on the entry.

Dry run response:

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "PathId": "bbx-exec-006.restart",
  "DryRun": true,
  "ConfirmToken": "bbc_db902eef4c9155c21cce09b96116f9e4",
  "ConfirmTokenExpiresUtc": "2026-10-29T21:21:39.754998Z",
  "Plan": [
    {
      "Order": 1,
      "Description": "Restart msn_mvu1fjp0_9Wd6Uuyp262.",
      "McpCommand": "restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}",
      "RestCommand": "POST /api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/restart",
      "CliCommand": "armada mission restart msn_mvu1fjp0_9Wd6Uuyp262",
      "Action": { "Tool": "restart_mission", "Arguments": { "missionId": "msn_mvu1fjp0_9Wd6Uuyp262" } },
      "DataLossRisk": false
    }
  ],
  "StepResults": [],
  "Succeeded": true,
  "Refused": false,
  "UnmetPreconditions": [],
  "Message": "Would run: restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}. Confirm with confirmToken before 2026-10-29 21:21:39Z."
}
```

For a path with `DataLossRisk` the dry run message adds that the confirmed call needs `acknowledgeDataLoss=true`
after the user agrees; without it the confirmed call is `409` `BlackBoxConfirmationRequired` (checked before the token
is used).

Confirmed run response (`Plan` as above, trimmed):

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "PathId": "bbx-exec-006.restart",
  "DryRun": false,
  "StepResults": [
    {
      "Order": 1,
      "Tool": "restart_mission",
      "Succeeded": true,
      "Message": "{\"id\":\"msn_mvu1fjp0_9Wd6Uuyp262\",\"tenantId\":\"default\",\"title\":\"Retry landings deferred on a dirty checkout\", ..."
    }
  ],
  "Succeeded": true,
  "Refused": false,
  "UnmetPreconditions": [],
  "Message": "Recovery path bbx-exec-006.restart ran. 1 of 1 Armada steps ran."
}
```

A confirmed call without a token, and a reused token:

```json
{
  "Error": "Conflict",
  "StatusCode": 409,
  "Description": "The request conflicts with the current state of the resource.",
  "Message": "A confirmToken is required: do a dry run of this recovery path first (dryRun true) and confirm with the token it returns.",
  "Data": { "Code": "BlackBoxConfirmationRequired" }
}
```

```json
{
  "Error": "Conflict",
  "StatusCode": 409,
  "Description": "The request conflicts with the current state of the resource.",
  "Message": "The confirmToken is unknown or was already used; run a new dry run.",
  "Data": { "Code": "BlackBoxConfirmationRequired" }
}
```

**Errors:** `400` `InvalidArgument` when a step names an unsupported tool or another subject; `403` when the caller may
not call a step's tool; `404` `BlackBoxNotFound` for an unknown entry or path; `409` `BlackBoxConfirmationRequired`; `503`
`BlackBoxActionsUnavailable` when no action executor is wired. Entry visibility is checked first, so an invisible entry is `404`
whatever the state of the runner.

```bash
# Dry run, then confirm with the token it returned
curl -X POST -H "Authorization: Bearer $ARMADA_TOKEN" -H "Content-Type: application/json" -d '{"DryRun": true}' \
  "$ARMADA_URL/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/recovery/bbx-exec-006.restart"
curl -X POST -H "Authorization: Bearer $ARMADA_TOKEN" -H "Content-Type: application/json" \
  -d '{"DryRun": false, "ConfirmToken": "bbc_db902eef4c9155c21cce09b96116f9e4"}' \
  "$ARMADA_URL/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/recovery/bbx-exec-006.restart"
```

#### POST /api/v1/blackbox/{id}/recommendations/{recommendationId}/apply

Apply one configuration recommendation's recorded `ApplyAction` (`Record.Analysis.ConfigRecommendations[].Id`, for
example `bbx-land-001.landing-mode`, whose action is an `update_vessel` patch) to prevent the failure next time. Same
flow as recovery: `DryRun` defaults to `true` and returns the action and a `ConfirmToken` (10 minutes; it also binds
the vessel's last update); the confirmed call (`DryRun` false plus the token) is authorized as the underlying tool.
Body: `DryRun`, `ConfirmToken`, `AuthorKind` (default `Operator`).

**Permission:** Authenticated (authorized as the action's tool)

```json
{
  "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY",
  "RecommendationId": "bbx-land-001.landing-mode",
  "DryRun": true,
  "ConfirmToken": "bbc_7f3c0b2a91d84e55a6b1c2d3e4f50617",
  "ConfirmTokenExpiresUtc": "2026-10-29T21:21:39.754998Z",
  "Action": { "Tool": "update_vessel", "Arguments": { "vesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "landingMode": "PullRequest" } },
  "Succeeded": true,
  "Message": "Would run update_vessel {\"vesselId\": \"vsl_mvu1ffz5_4Vb0gY5fhKv\", \"landingMode\": \"PullRequest\"} (set LandingMode from MergeAndPush to PullRequest). Confirm with confirmToken before 2026-10-29 21:21:39Z."
}
```

**Errors:** `400` `InvalidArgument` for an advice-only recommendation (no `ApplyAction`); `403`; `404`
`BlackBoxNotFound` for an unknown recommendation (`Recommendation nope is not recorded on black box entry ...`); `409`
`BlackBoxConfirmationRequired` without a valid token; `503` `BlackBoxActionsUnavailable` when no action executor is
wired.

#### POST /api/v1/blackbox/{id}/reanalyze

Re-run the enrichers and the advisor on the entry with the current rules and rewrite `record.json` and the briefs. No
body.

**Permission:** TenantAdmin

**Response:** `200 OK` with the re-analyzed entry (new `EnrichedUtc` and `AnalyzedUtc`; `RulesVersion` is the current
rules version). A `blackbox.analyzed` event follows. **Errors:** `403`; `404` `BlackBoxNotFound`.

#### POST /api/v1/blackbox/{id}/export-fixture

The entry as a sanitized regression fixture for `src/Test.Shared/Fixtures/BlackBox`: the record with secrets, tenant
and user ids, host paths and the repository URL removed, plus the rule ids and triage the advisor produces now. Body:
`{ "Name": "..." }` (optional file name without `.json`, slugged; without it the name is derived from the record, as `exec-006-process-crash` below).

**Permission:** AdminOnly

```json
{
  "Name": "exec-006-process-crash",
  "Description": "Black box fixture for Execution / ProcessCrash.",
  "Source": "msn_mvu1fjp0_9Wd6Uuyp262",
  "RulesVersion": 1,
  "ExpectedRuleIds": [ "BBX-EXEC-006" ],
  "ExpectedTriage": "Transient",
  "Record": { "EntryId": "bbx_mvu1ftcv_zcdofOBmjhY", "SchemaVersion": 1, "Subject": { "TenantId": null, "UserId": null, "VesselRepoUrl": "https://example.invalid/demo-api.git" } }
}
```

(`Record` trimmed.) **Errors:** `403` not a global admin; `404` `BlackBoxNotFound`.

#### DELETE /api/v1/blackbox/{id}

Delete the entry and its objects, files, links and notes. The delete is two-phase (objects first); an entry whose store
delete fails stays `Deleting`, is counted in `Pending`, and is retried by garbage collection. Emits `blackbox.deleted`.

**Permission:** TenantAdmin

```json
{ "Requested": 1, "Deleted": 1, "Pending": 0, "BytesFreed": 9635, "Skipped": [] }
```

**Errors:** `403`; `404` `BlackBoxNotFound` when missing or not visible.

#### POST /api/v1/blackbox/delete

Delete up to 1000 entries by id. Ids that are missing or not visible are skipped (listed in `Skipped`), not an error.

**Permission:** TenantAdmin

```json
{ "Ids": [ "bbx_mvu1ftcv_zcdofOBmjhY", "bbx_doesnotexist_0000000000" ] }
```

```json
{ "Requested": 2, "Deleted": 1, "Pending": 0, "BytesFreed": 9635, "Skipped": [ "bbx_doesnotexist_0000000000" ] }
```

**Errors:** `400` `CollectionLimitExceeded` for more than 1000 ids (nothing is deleted); `403`.

#### POST /api/v1/blackbox/purge

Delete every entry matching the filters (the `BlackBoxEnumerateRequest` fields; paging is ignored), oldest first, up to
`MaxEntries` (1 to 100000, default 10000). `DryRun` defaults to **true** and reports what would go (`Matched`, a sample
of ids, bytes) without deleting; pinned entries are skipped unless `IncludePinned`.

**Permission:** AdminOnly

```json
{ "VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "Resolution": "Resolved", "DryRun": true }
```

```json
{ "DryRun": true, "Matched": 0, "Deleted": 0, "Pending": 0, "SkippedPinned": 0, "BytesFreed": 0, "SampleEntryIds": [] }
```

**Errors:** `403` not a global admin.

#### POST /api/v1/blackbox/gc

Run one garbage collection pass now (expiry, quotas, cascades, retried deletes, orphan sweep) and return its report.
Body: `{ "DryRun": false }` (the default); `DryRun` true lists the candidate entries without deleting. Emits
`blackbox.gc_completed`.

**Permission:** AdminOnly

```json
{
  "DryRun": true,
  "StartedUtc": "2026-10-29T21:11:39.927512Z",
  "FinishedUtc": "2026-10-29T21:11:39.933498Z",
  "DurationMs": 5,
  "Expired": 0,
  "Evicted": 0,
  "Cascaded": 0,
  "RetriedDeletes": 0,
  "OrphansRemoved": 0,
  "ObjectsMissing": 0,
  "BytesFreed": 0,
  "Failures": 0,
  "CandidateEntryIds": [],
  "Errors": []
}
```

**Errors:** `403` not a global admin.

#### GET /api/v1/blackbox/retention

The effective retention policy, entry counts (total, pinned, deleting, expired), bytes, the next garbage collection run
and the last run's report (`LastRun`, omitted until a pass has run). A tenant admin sees their tenant's counts; a
global admin every tenant.

**Permission:** TenantAdmin

```json
{
  "Policy": {
    "RetentionDays": 180,
    "ResolvedRetentionDays": 30,
    "KeepLatestPerMission": true,
    "MaxEntriesPerVessel": 1000,
    "MaxTotalBytes": 1073741824,
    "DeleteWithMission": false,
    "DeleteWithVessel": true,
    "GcIntervalMinutes": 60,
    "GcBatchSize": 200,
    "OrphanGraceHours": 24
  },
  "TotalEntries": 3,
  "TotalBytes": 28653,
  "PinnedEntries": 0,
  "DeletingEntries": 0,
  "ExpiredEntries": 0,
  "NextRunUtc": "2026-10-29T22:10:34.416490Z"
}
```

**Errors:** `403` not a tenant admin.

#### GET /api/v1/blackbox/storage

The configured storage target (`Database`, `Disk`, `S3`, `AzureBlob`, `GoogleCloud`, `Cifs` or `Nfs`), its health
check, whether writes fall back to the database (`FallbackToDatabase`), bytes and entries per target, and
`ActiveMigrationId` while a migration is unfinished. A misconfigured target is reported unhealthy with the reason.
`Target` is the configured target for new entries; `Usage` shows where existing entries are, which differs after a
migration until the setting is changed.

**Permission:** AdminOnly

```json
{
  "Target": "Database",
  "Health": {
    "Target": "Database",
    "Healthy": true,
    "Message": "Database store reachable.",
    "LatencyMs": 0,
    "CheckedUtc": "2026-10-29T21:11:39.911573Z"
  },
  "FallbackToDatabase": true,
  "Usage": [ { "Target": "Database", "Entries": 3, "Bytes": 28653 } ]
}
```

**Errors:** `403` not a global admin.

#### POST /api/v1/blackbox/storage/migrate

Start a resumable job that copies every entry's objects to another target, verifies them, switches the entry, and
optionally deletes the source copy. Returns the job; poll
[`GET /api/v1/blackbox/storage/migrations/{id}`](#get-apiv1blackboxstoragemigrationsid). Starting the move that is
already unfinished returns that job.

**Permission:** AdminOnly

| Body field | Description |
|---|---|
| `To` | Target to move entries to (required; not `Unknown`, not equal to `From`, and configured) |
| `From` | Only move entries currently on this target; null moves every other target |
| `DeleteSource` | Delete the source copy after the copy is verified (default `true`) |
| `BatchSize` | Entries per batch, 1 to 1000 (default 50) |

```json
{ "To": "Disk", "DeleteSource": false, "BatchSize": 100 }
```

```json
{
  "Id": "bbm_mvu1gk3j_HlaYvqBefrk",
  "State": "Pending",
  "To": "Disk",
  "DeleteSource": false,
  "BatchSize": 100,
  "TotalEntries": 3,
  "MigratedEntries": 0,
  "FailedEntries": 0,
  "BytesCopied": 0,
  "CreatedUtc": "2026-10-29T21:11:39.967161Z",
  "LastUpdateUtc": "2026-10-29T21:11:39.967774Z"
}
```

**Errors:** `400` for an unknown, equal-to-`From` or misconfigured target; `403` not a global admin; `409` `Conflict`
while a different migration is unfinished; `503` `BlackBoxStoreUnavailable` when the target fails its health check.

#### GET /api/v1/blackbox/storage/migrations/{id}

One storage migration job (`bbm_` id) with its progress. `State` is `Pending`, `Running`, `Completed`, `Failed` or
`Cancelled`; `LastEntryId` is where a resumed job continues and `LastError` the last failure.

**Permission:** AdminOnly

```json
{
  "Id": "bbm_mvu1gk3j_HlaYvqBefrk",
  "State": "Completed",
  "To": "Disk",
  "DeleteSource": false,
  "BatchSize": 100,
  "TotalEntries": 3,
  "MigratedEntries": 3,
  "FailedEntries": 0,
  "BytesCopied": 28653,
  "LastEntryId": "bbx_mvu1ftew_95PyT7WmtrV",
  "CreatedUtc": "2026-10-29T21:11:39.967161Z",
  "StartedUtc": "2026-10-29T21:11:39.970439Z",
  "FinishedUtc": "2026-10-29T21:11:39.982809Z",
  "LastUpdateUtc": "2026-10-29T21:11:39.982810Z"
}
```

**Errors:** `403`; `404` `BlackBoxNotFound` for an unknown job.

#### POST /api/v1/blackbox/backfill

Capture entries (`CaptureMode` `Backfill`) for failed missions and voyages that have none, and re-queue entries whose
enrichment did not finish. Runs synchronously and returns counts. Body: `Since` (only subjects updated at or after this
UTC time; null for all) and `MaxSubjects` (1 to 100000, default 1000). Backfilled entries are lower fidelity: the failure
site's volatile facts (git state, exception, command output) are gone by then, as `Record.Truncation.Notes` says.

**Permission:** AdminOnly

```json
{ "Since": "2026-10-01T00:00:00Z", "MaxSubjects": 500 }
```

```json
{
  "Mode": "Backfill",
  "Scanned": 0,
  "Captured": 0,
  "Skipped": 0,
  "Failed": 0,
  "EnrichmentRequeued": 0,
  "StartedUtc": "2026-10-29T21:11:40.016805Z",
  "FinishedUtc": "2026-10-29T21:11:40.016934Z"
}
```

**Errors:** `403` not a global admin.

---


### Evaluate (Model Probe Runs)

**Evaluate** runs probe-only mechanical probes against a captain (through its own runtime, as Harbor jobs of kind
`ModelProbe`, with the same tool loop it uses in production) or a model endpoint (through the API endpoint runtime, as a
transient captain that is never saved). Depth `Quick` (the default) runs only the probes; depth `Full` is described
below. Each run records six results, one per probe: `OutputContract` (Armada's real `[ARMADA:RESULT]`,
`[ARMADA:VERDICT]` and `armada-plan` output, and whether the repair path would be needed), `ServedContext` (served versus
configured context; a mismatch is a configuration error), `AsciiFormat` (em dashes, smart quotes, ANSI codes),
`ToolCalling` (single, sequential and parallel calls, an error result, a large result), `Speed` (time to first token and
output tokens per second at about 4K and 32K input; advice for inference request, inactivity and stall timeouts only)
and `Determinism` (one short task three times). A probe a runtime cannot run (for example served context on a vendor CLI,
or a runtime that cannot launch) is `CouldNotRun` with the reason, never `Failed`. Each probe records an observation, not a
capacity. Runs record the captain, runtime, runtime version, model, model digest, configured and served context and the
probe-set version, are tagged `IsEvaluation`, never count in stage outcomes, and change no routing or captain settings.
The `Evaluation` server settings set the token budgets (per run, per day, per day per inference host) and the
concurrency limits (overall, and per inference host, so models sharing one host run one at a time).

**Full Evaluate** (`Depth` `Full`, only when asked) runs the Quick probes, then a fixture battery run for the candidate
(for a model endpoint, through a captain of the tenant that drives it; with none, the battery is reported as could not
run). `Packs` defaults to the packs matching the languages of the tenant's repositories (with a note and the first
installed pack when none match); `Employees` defaults to every employee the captain is allowed and must stay within them;
`RunCount` is 1 to 10 (default 3). An evaluator captain (`EvaluatorCaptainId`, same tenant; default the highest-tier idle
captain of a different model family, a same-family one only when no other is idle with a warning in the report, none at
all skips the subjective grading with the reason) grades the battery attempts that need a subjective grade and writes
strengths and weaknesses that must cite the mechanical counts exactly, plus observed problems and a short "how to work
with this model" note. A reply that does not parse or cites a wrong count is kept out (`Narrative.Status` `Rejected`
with the reason); the mechanical counts always stand. The run's `Report` carries per-employee counts (total and per task),
probe counts, packs, employees, evaluator, warnings, notes, the narrative and `Complete`; the report is also recorded as
a new advisory model profile revision (`EvaluationRunId`, `EvaluationReport`, marked compatible with the revision it was
recorded on; an incomplete report sets `EvaluationIncomplete` and never fills the profile's `Measured` block). Nothing changes routing, employee captain lists or prompts. A Full run holds the evaluation
slot of its inference host for the probes, the battery and the grading, spends at most `Evaluation.FullRunTokenBudget`
estimated battery tokens (default 3,000,000, within the daily budgets), and stops after
`Evaluation.FullRunTimeoutMinutes` (default 720). Battery missions are flagged `IsEvaluation`, so their stage outcomes
never count in scorecards or alerts.

**Cancel** stops a Quick or Full run: no further probe, battery task or grading starts, the open battery mission is
cancelled (releasing its dock and captain), and the run ends `Cancelled` with what finished kept; a Full run keeps a
partial report with `Complete` false and the reason. A timeout ends the same way.

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/captains/{id}/evaluate` | `EvaluateCaptainRequest` (optional; `Depth`, default `Quick`; for `Full` also `EvaluatorCaptainId`, `Packs`, `Employees`, `RunCount`) | `201` `ModelProbeRun` (queued; the work runs in the background). `400` for an unknown depth, an unknown or malformed pack, an employee the captain is not allowed or a run count outside 1 to 10; `403` not an admin; `404` the captain or the evaluator is missing or in another tenant |
| POST | `/api/v1/model-endpoints/{id}/evaluate` | `EvaluateCaptainRequest` (optional) | `201` `ModelProbeRun`; `400`; `403` for `Full` by a caller who is not an admin; `404` when the caller cannot read the endpoint |
| GET | `/api/v1/model-probe-runs` | | `200` `EnumerationResult<ModelProbeRun>` (without results), newest first. Query: `tenantId` (global admins), `captainId`, `modelEndpointId`, `status` (`Queued`, `Running`, `Completed`, `Failed`, `Cancelled`), `maxResults` (1-1000, default 100), `skip`, `continuationToken`; `400` for a value that does not parse |
| POST | `/api/v1/model-probe-runs/enumerate` | `ModelProbeRunQuery` (optional): `TenantId` (global admins), `CaptainId`, `ModelEndpointId`, `Status`, `FromUtc`, `MaxResults` (1-1000, default 100), `Skip`, `ContinuationToken` | `200` the same page as the GET; querystring paging overrides the body; `400` for a body that does not parse |
| GET | `/api/v1/model-probe-runs/{id}` | | `200` `ModelProbeRun` with `Results` (`Probe`, `Outcome` `Passed`/`Failed`/`CouldNotRun`, `Summary`, `Reason`, `Metrics`), and for Full `BatteryRunId` and `Report`; `404` when missing or in another tenant |
| POST | `/api/v1/model-probe-runs/{id}/cancel` | | `200` `ModelProbeRun` after the cancellation (it may still be stopping; a finished run is returned unchanged); `403` not an admin; `404` when missing or in another tenant |

A run is `Failed` only when the run itself could not finish (for example the Admiral restarted while it ran); poll
`GET /api/v1/model-probe-runs/{id}` until `Status` is `Completed`, `Failed` or `Cancelled`.

```bash
curl -X POST http://localhost:7890/api/v1/captains/cpt_abc123/evaluate \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d '{"depth":"Quick"}'
curl http://localhost:7890/api/v1/model-probe-runs/mpr_abc123 -H "Authorization: Bearer <token>"
```

---

## Model Profiles

A model profile is the model as served: a stable identity of runtime, provider, model and served context, shared by
every captain and Harbor that runs it (docs/MODEL_HETEROGENEITY.md, The model profile). Most of it is
advisory, but four sections are applied: `Rendering`, `Recovery`, `Timeouts` and `Tiering.Tier` change how the
profile's captains are prompted, recovered, timed out and routed (a captain's own `Tier` still wins). Armada creates profiles itself when it records a captain's
runtime and model (each stage outcome, and each Quick Evaluate run), and points the captain at its profile
(`Captain.ModelProfileId`, server-owned; a captain update cannot set it). What changes over time is kept as immutable
revisions (`mdv_` prefix): runtime version, model digest, sampling (`Temperature`, `TopP`), tool configuration and
`FirstSeenUtc`. A new runtime major version, a new model digest or a change in sampling starts a new revision; a runtime
minor or patch release pools into the current one; a change in served context is a new identity, so a new profile. An
administrator can mark revisions compatible (`CompatibleWith`) so their results may be pooled; revisions themselves are
never edited. Profile ids use the `mdl_` prefix.

| Method | Path | Body | Response |
|---|---|---|---|
| GET | `/api/v1/model-profiles` | | `200` `EnumerationResult<ModelProfile>` (without revisions), newest first. Query: `tenantId` (global admins), `runtime`, `provider` (case-insensitive), `model` (contains, case-insensitive), `maxResults` (1-1000, default 100), `skip`, `continuationToken`; `400` for a page value that does not parse |
| POST | `/api/v1/model-profiles/enumerate` | `ModelProfileQuery` (optional): `TenantId` (global admins), `Runtime`, `Provider`, `ModelContains`, `MaxResults`, `Skip`, `ContinuationToken` | `200` the same page as the GET; `400` for a body that does not parse |
| GET | `/api/v1/model-profiles/{id}` | | `200` `ModelProfile` with `Identity`, `Capabilities`, `Rendering`, `Recovery`, `EffectiveRecovery`, `Tiering` (`Tier`, `SuggestedTier`, `SuggestedReason`, `SuggestedSamples`, `SuggestedUtc`), `Timeouts`, `Speed` (`TokensPerSecond`, `FirstOutputMs`, `MeasuredUtc`, written by probe runs), `EffectiveTimeouts`, `Notes`, `Revisions` (oldest first) and `Measured` (see below); `404` when missing or in another tenant |
| PUT | `/api/v1/model-profiles/{id}` | `ModelProfileUpdateRequest`: `Capabilities` (`ToolsAvailable`, `McpAvailable`; the read-only `ProbedToolsAvailable`, `ProbedMcpAvailable` and `ProbedUtc` are written by model probes and kept, and `EffectiveToolsAvailable` / `EffectiveMcpAvailable` are the administrator's value, else the probed one), `Rendering` (`Template`: `Current`, `Lean` or `Compact`, case-insensitive and stored in its canonical spelling: the employee prompt variant the profile's captains render; `RepeatContractAtEnd`: true repeats the output contract at the end of the launch prompt; `MaxFilesPerMission` 1 or more: writing employees are told to change at most that many files; null means no override), `Recovery` (see below; null values use the global setting), `Tiering` (only `Tier` is read: `Economy`, `Standard`, `Premium`, or null to classify from the model name; routing uses it for captains on the profile that set no tier), `Timeouts` (see below; null values use the measured-speed default or the global setting), `Notes` (empty clears). `Speed` is server-owned and ignored. An omitted section keeps its value | `200` the profile with revisions; `400` invalid value (including an unknown `Template`); `403` not an admin; `404` |
| PUT | `/api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with` | `ModelProfileCompatibilityRequest`: `CompatibleWith` (revision ids of the same tenant; empty removes every mark). Symmetric | `200` `ModelProfileRevision` with `CompatibleWith`; `400` missing list or unknown revision; `403`; `404` profile or revision (of that profile) not found |
| GET | `/api/v1/model-profiles/{id}/scorecard` | | `200` `ModelScorecard` for one employee (see [Model scorecard](#model-scorecard)). Query: `employee` (required), `vesselId`, `windowDays` (1-365, default 30), `windowMissions` (1-500, default 50); `400` missing employee, a window value out of range or not an integer; `404` when missing or in another tenant (checked before the query is validated) |

`Measured` is null until a complete Full Evaluate report is recorded on the profile; it then holds counts from the latest
complete report only, never a derived score: `RunId`, `RevisionId` (the advisory revision that carries the report),
`BatteryRunId`, `MeasuredUtc` (report time), `PackIds`, `Probes` (one per probe kind: `Key`, `Passed`, `Failed`,
`CouldNotRun`, `PendingEvaluation`, `Attempted`) and `Employees` (`EmployeeName`, `Packs`: the same counts with `Key` the pack
id). An incomplete report (a cancelled or timed-out run) is also recorded as an advisory revision, with
`EvaluationIncomplete` true, but it never fills `Measured`, never replaces a complete report, and observations never
pool into it. The list routes leave `Measured` null. MCP `get_model_profile` returns the same shape.

`Recovery` holds the per-model recovery policy overrides for missions run by captains linked to the profile. Each value
is null unless an administrator sets it, and null means the global setting applies:

| Field | Range | Overrides | Effect |
|---|---|---|---|
| `MaxResumes` | 0-10 | `MaxRecoveryAttempts` | In-place resumes after a transient or task failure |
| `UnclassifiedResumes` | 0-3 | `UnclassifiedResumeLimit` | In-place resumes after an `Unclassified` exit, never more than `MaxResumes` |
| `TransientGraceMinutes` | 0-120 | `TransientOutageGraceMinutes` | How long a transient endpoint outage is ridden out past the resumes |
| `JudgeReworkRounds` | 1-5 | `JudgeReworkRounds` | Automatic rework rounds after a Code Reviewer sends work back, for a Software Engineer slice; it can raise the global value but never lower it |
| `OutputRepairAttempts` | 0-3 | `MaxOutputRepairAttempts` | Output-contract repair turns per mission |
| `TierUpAfterResumes` | 0-10 | (`MaxResumes`) | Resumes after which a task or `Unclassified` failure moves up the employee's ladder instead of resuming; never more than `MaxResumes`; transient outages keep resuming |

`EffectiveRecovery` (single-profile reads only) is the policy in effect: the values after the overrides are
applied (six with `TierUpAfterResumes`), plus `ModelProfileId`. Stall recovery of a captain whose process stopped reporting keeps using
`MaxRecoveryAttempts`.

`Timeouts` holds per-model timeout overrides. Each value is null unless set:

| Field | Range | Overrides | Effect |
|---|---|---|---|
| `StallThresholdMinutes` | 1-240 | `StallThresholdMinutes` | Minutes without output before a captain counts as stalled |
| `ToolWaitHardLimitMinutes` | 1-1440 | `ToolWaitHardLimitMinutes` | Minutes a quiet runtime tool may run before the stall check applies anyway |
| `MaxRuntimeMinutes` | 1-2880 | `MaxMissionRuntimeMinutes` | Minutes before a mission is failed as a runaway; ignored while the global value is 0 (no cap) |
| `FirstOutputMinutes` | 1-240 | (the stall threshold) | Minutes a launched mission may wait for its first output; until then it replaces the stall threshold |

A value the profile leaves null is not simply the global setting. When the profile's `Speed` says the model generates
more slowly than `TimeoutScaleReferenceTokensPerSecond` (default 30), the global value is scaled up by the ratio, at
most four times, so a model measured at 10 tokens per second gets a 30 minute stall threshold where the global value is
10. `EffectiveTimeouts` (single-profile reads only) is the result: `ModelProfileId`, `SpeedScale` (1 to 4), each
resolved value and its source (`Global`, `Measured` or `Profile`).

```bash
curl "http://localhost:7890/api/v1/model-profiles?runtime=Mux&maxResults=10" -H "Authorization: Bearer <token>"
curl -X PUT http://localhost:7890/api/v1/model-profiles/mdl_abc123 \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"rendering":{"template":"Compact","maxFilesPerMission":3},"recovery":{"maxResumes":5,"judgeReworkRounds":3},"timeouts":{"stallThresholdMinutes":30},"tiering":{"tier":"Economy"},"notes":"Keep each mission to one objective."}'
```

### Model scorecard

`GET /api/v1/model-profiles/{id}/scorecard?employee=Software%20Engineer` returns a read-only scorecard of one (profile, employee),
optionally one vessel (docs/MODEL_HETEROGENEITY.md, The scorecard). It is computed on request from existing stage
outcomes, token usage and timing; nothing is stored and nothing changes routing or captains. There is no fleet-wide
listing.

- **Window:** the last `windowDays` days or the last `windowMissions` missions (by their latest counted attempt),
  whichever is smaller; `WindowLimitedBy` says which one applied. `Truncated` is true when more stage outcomes matched
  than the scorecard reads (20,000).
- **Groups:** one per revision, oldest first; revisions marked compatible are pooled into one group (`Pooled`). An
  attempt belongs to the newest revision it pools into that existed when it was recorded; attempts that match no
  recorded revision form a last group with no `RevisionIds`.
- **Metrics:** each group has a `Metrics` list of `ModelScorecardMetric` (`Key`, `Description`, `Available`,
  `UnavailableReason`, `Count`, `Of`, `Rate`, `Lower`, `Upper`, `Total`, `Value`, `Unit`). Rates are a count with its
  denominator plus the 95% Wilson score interval (`0` to `1` with no trials). Keys: `firstPassSuccess`, `acceptedResults`,
  `stageCheck.passed|failed|skipped|couldNotRun|notRecorded`, `stageCheck.skipped.<Reason>`,
  `judge.pass|needsRevision|fail|other`, `repairs.protocol`, `repairs.exhausted`, `toolFailures`, `resumesInPlace`,
  `stalls.exhausted`, `tierUps.away|inARow|nextFinished|priorWorkKept|priorWorkReplaced|priorWorkUnknown` (`inARow`:
  the newest attempts tiered up in a row),
  `cause.<Protocol|InstructionFollowing|ToolUse|Context|Capability|Unknown|Mixed|Unclassified>`,
  `cost.tokensPerAcceptedResult` and `cost.wallTimePerAcceptedResult` (summed over every attempt that led to the
  accepted result, fallback attempts and earlier rework rounds included). `judge.findingCategories`,
  `toolFailures.kinds` and `stalls.recovered` are `Available: false` with the reason: Armada does not record them today.
- **Exclusions:** every attribution rule with the number of items it removed: `Evaluation` (evaluation and battery
  missions), `NotTheModel` (suspected cause), `Infra`, `OperatorAction` (or cancelled), `RuntimeEnvironment`
  (interrupted, crash, usage limit, auth, model unavailable, transient; these three are skipped when a person
  classified the cause), `NotSettled` (pending), `OtherStage` (this profile's attempts in another employee are charged to
  that stage), `JudgeVerdictOtherCaptain` (a Code Reviewer verdict counts only when the reviewed work is this profile's attempt)
  and `JudgeVerdictExcluded` (evaluation or NotTheModel Code Reviewer verdicts).

```bash
curl "http://localhost:7890/api/v1/model-profiles/mdl_abc123/scorecard?employee=Software%20Engineer&windowDays=14" -H "Authorization: Bearer <token>"
```

---

## Model Alerts

**Model alerts** ([MODEL_HETEROGENEITY.md](MODEL_HETEROGENEITY.md)) turn the [Model scorecard](#model-scorecard) into
inbox items. An evaluation pass (every `ModelAlerts.IntervalMinutes`, default 60, while `ModelAlerts.Enabled`; or on
demand) computes the scorecard of every (model profile, employee) with production attempts in the last 30 days (and, with
`ModelAlerts.IncludeVessels`, of each vessel on its own) and checks every revision group against the employee's
thresholds. A crossed rule raises one `ModelAlert` (`mal_` prefix) per (profile, revision group, employee, vessel or all
vessels, rule); later passes keep the same row while the condition holds, resolve it when it no longer holds and reopen
the same row when it returns. The pass only reads scorecard data: it never changes captains, employees, priorities,
templates or routing. Open, unignored alerts appear in the inbox (`POST /api/v1/inbox/enumerate`, kind `model_alert`, with the
alert and its suggested actions in `ModelAlert`) for global admins and the tenant's admins.

**Rules and default thresholds** (Decision 13; per-employee overrides in `ModelAlerts.Thresholds`):

| Rule | Crossed when | Minimum |
|---|---|---|
| `FirstPassSuccess` | first-pass success below 0.5 (`FirstPassMinRate`) | 8 missions (`FirstPassMinMissions`) |
| `TierUpsInARow` | the newest attempts tiered up away in a row reach 3 (`TierUpsInARow`) | the streak itself |
| `ProtocolRepairRate` | protocol repairs above 0.3 of attempts (`ProtocolRepairMaxRate`); suggests the compact template, not a different model | 8 attempts (`ProtocolRepairMinAttempts`) |
| `CostPerAcceptedResult` | tokens per accepted result above 2x (`CostMedianMultiplier`) the median of the other profiles' groups in the same employee and vessel scope | 5 accepted results with recorded usage on this side and for each compared group (`CostMinAccepted`) |

A rule whose metric the scorecard does not report is `Unavailable` (inactive) with the reason, and a rule whose minimum is
not met is `MinimumNotMet`; neither raises an alert. `POST /api/v1/model-alerts/evaluate` returns every rule result.

**Suggested actions** (`SuggestedActions`, each with `Available` and `UnavailableReason`; applied only on request and
recorded in the alert's `Actions`):

| Action | Effect |
|---|---|
| `MoveDown` | Moves the employee's captain priority entries that name a model and select only this profile's captains to the bottom of the list (employee update) |
| `RemoveFromEmployee` | Removes those entries and clears the employee's default captain when it is on this profile (employee update) |
| `CompactTemplate` | Unavailable as an action: set the profile's `Rendering.Template` to `Compact` instead (it applies to every employee the profile's captains run, after a voyage captain override and the captain's `promptVariant`) |
| `Reevaluate` | Starts a Quick Evaluate of a captain on this profile (`evaluate_captain`), within the evaluation budgets |
| `Ignore` | Hides the alert from the inbox for `Days` (1-365, default `ModelAlerts.DefaultIgnoreDays`, 7) |
| `ApplyTier` | `TierSuggestion` alerts only (raised when `RoutingData.SuggestTiers` is on): sets the profile's `Tiering.Tier` to its suggested tier and resolves the alert. A `TierSuggestion` alert offers only `ApplyTier` and `Ignore`; another action returns `400` |

| Method | Path | Body | Response |
|---|---|---|---|
| GET | `/api/v1/model-alerts` | | `200` `EnumerationResult<ModelAlert>` (with suggested actions), most recently raised first. Query: `tenantId` (global admins), `status` (`Open`, `Resolved`), `profileId`, `employee`, `duty` (case-insensitive), `includeIgnored` (default true), `maxResults` (1-1000, default 100), `skip`, `continuationToken`; `400` for a value that does not parse |
| POST | `/api/v1/model-alerts/enumerate` | `ModelAlertQuery` (optional): `TenantId` (global admins), `Status`, `ProfileId`, `Employee`, `Duty`, `IncludeIgnored`, `MaxResults`, `Skip`, `ContinuationToken` | `200` the same page as the GET |
| GET | `/api/v1/model-alerts/{id}` | | `200` `ModelAlert`; `404` when missing or in another tenant |
| POST | `/api/v1/model-alerts/evaluate` | | `200` `ModelAlertEvaluation`: `Pairs`, `Targets` (each rule's `State`, counts, threshold and reason), `Raised`, `StillOpen`, `Resolved`; `403` not an admin. Tenant admins evaluate their tenant, global admins every tenant |
| GET | `/api/v1/model-alerts/thresholds` | | `200` `ModelAlertThresholds`: `Defaults` (every value set) and `Overrides` (per employee; null keeps the default) |
| PUT | `/api/v1/model-alerts/thresholds` | `ModelAlertThresholds` | `200` the stored thresholds; `400` rate outside 0-1, minimum outside 1-1000, multiplier outside 1-100, override without an employee or an employee twice; `403` not a global admin |
| POST | `/api/v1/model-alerts/{id}/apply` | `ModelAlertApplyRequest`: `Action` (required), `Days` (Ignore) | `200` `ModelAlertApplyResult` (`Record`, `Alert`); `400` missing, unknown or unavailable action; `403`; `404` (checked before the body) |
| POST | `/api/v1/model-alerts/{id}/ignore` | `ModelAlertIgnoreRequest` (optional): `Days` | `200` `ModelAlertApplyResult`; `400` days out of range; `403`; `404` |

`ModelAlerts.PushEnabled` (default false) also pushes a raised or reopened alert to the tenant admins' mobile devices
(category `ModelAlert`, kind `model_alert`).

```bash
curl -X POST http://localhost:7890/api/v1/model-alerts/evaluate -H "Authorization: Bearer <token>"
curl -X POST http://localhost:7890/api/v1/model-alerts/mal_abc123/apply \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" -d '{"Action": "MoveDown"}'
```

---

### Fixture Battery

The **fixture battery** runs fixed, versioned tasks against a captain through real dispatch, Harbor execution, stage
checks and completion parsing (docs/MODEL_HETEROGENEITY.md, Part 2). Tasks come in **packs**, defined as data under
`battery/<pack>/battery-pack.json`; the manifest schema is in [battery/README.md](../battery/README.md). Before each
task the pack's fixture is reset (a forward commit holding exactly the fixture plus the task's setup files). The task
is then dispatched as a mission on the pack's fixture vessel (`battery-<pack>`, or `battery-<pack>-<tenantId>` outside
the default tenant) under the built-in `ModelEvaluation` pipeline. It runs with the task's employee, is pinned to the
captain for every stage, and uses landing mode `None`. Each task is graded per its manifest:

- `Command`: build and test commands run in the worktree, optionally after a hidden overlay.
- `ByteComparison`: git blob hashes; the reason names a dropped BOM or CRLF converted to LF.
- `Mutation`: the tests must pass and kill every mutant.
- `SeededSet`: findings matched against seeded defects; false positives are counted, and an expected Code Reviewer verdict
  can be required.
- `Rubric`: recorded as `PendingEvaluation` with the raw output for the evaluator, after an optional
  `armada-plan` schema check.

A task whose toolchain the Harbor lacks is `CouldNotRun`, never `Failed`, and later tasks of the run that need the
same tool are not dispatched. Each run records its seed, sampling settings, run count (default 3, at most 10), battery
version (`csharp@1`) and configuration revision (SHA-256 of the full configuration, also returned as
`ConfigurationJson`). Battery voyages and missions are dispatched with `IsEvaluation` set, so their stage outcomes are
tagged `IsEvaluation` and never count in production outcomes; the mission flag, not the `ModelEvaluation` pipeline,
decides the tag. Quick probes create no missions or voyages. Runs share Evaluate's concurrency limits. `Evaluation.BatteryDirectory` overrides where packs are read from,
and `Evaluation.BatteryTaskTimeoutMinutes` (default 60) bounds each task's mission.

| Method | Path | Body | Response |
|---|---|---|---|
| GET | `/api/v1/battery/packs` | | `200` `EnumerationResult<BatteryPackInfo>` ordered by pack directory name (only the page's manifests are read): `Id`, `Version`, `Valid`, `Errors` (validation errors of a malformed manifest, at most 256), `Toolchain`, `ToolchainCount`, `Tasks` (`Id`, `EmployeeName`, `Grader`, `Toolchain`), `TaskCount`, `ManifestHash`. Every list in a manifest holds at most 256 entries; a manifest with more is malformed, and its info lists the first 256 with the true count. Query: `maxResults` (default 100), `skip`, `continuationToken` |
| POST | `/api/v1/battery/packs/enumerate` | `EnumerationQuery` (optional): `MaxResults` (1-1000, default 10), `Skip`, `ContinuationToken` | `200` `EnumerationResult<BatteryPackInfo>`, the same page as the GET; querystring paging overrides the body |
| GET | `/api/v1/battery/packs/{packId}` | | `200` `BatteryPackDetail`: directory `Id`, raw `ManifestJson`, validated `Info`, and `Files` (relative `Path`, byte `Size`) |
| GET | `/api/v1/battery/packs/{packId}/files` | Query `path` | `200` `BatteryPackTextFile` (`Path`, `Content`); UTF-8 text up to 1 MiB, binary refused |
| POST | `/api/v1/battery/packs` | `BatteryPackEditRequest`: `PackId`, `ManifestJson` | `200` `BatteryPackDetail`; creates folder, manifest, empty fixture/ and tasks/; `409` exists. A manifest's toolchain probes, stage checks and grader commands are [stored commands](AUTHORITY.md#stored-commands) (`403` `PersonOnly`, `ElevationRequired`, `AccountHeld`) |
| PUT | `/api/v1/battery/packs/{packId}/manifest` | `BatteryPackEditRequest`: `ManifestJson` | `200` `BatteryPackDetail`; saves parseable JSON even when validation errors remain; `400` invalid JSON. A new command is a [stored command](AUTHORITY.md#stored-commands) |
| PUT | `/api/v1/battery/packs/{packId}/files` | Query `path`; `BatteryPackTextFile`: `Content` | `200` updated `BatteryPackDetail`; create/overwrite text under fixture/ or tasks/. In a pack whose manifest names a command, held like a [stored command](AUTHORITY.md#stored-commands) |
| DELETE | `/api/v1/battery/packs/{packId}/files` | Query `path` | `200` updated `BatteryPackDetail`; manifest deletion refused |
| DELETE | `/api/v1/battery/packs/{packId}` | | `200` `{ Deleted: true }`; recursively deletes the pack |
| POST | `/api/v1/battery/packs/{packId}/validate` | | `200` `BatteryPackInfo` with validation errors, without writing |
| POST | `/api/v1/battery/runs` | `BatteryRunRequest`: `Packs` (required, at most 256), `CaptainId` (required), `RunCount` (1-10, default 3), `Seed` (optional), `CreateFixtureVessel` (default false), `PromptVariant` (optional), `Pipeline` (optional pipeline name: each Software Engineer task runs as a voyage through every stage, graded on the final branch; other employees' tasks are skipped), `CaptainOverrides` (required with `Pipeline`: `[{ "EmployeeName": "Code Reviewer", "CaptainId": "cpt_..." }]`, applied strictly) | `201` `BatteryRun` (queued; the tasks run in the background; `Pipeline` and the staffing are recorded in `ConfigurationJson`); `400` for no packs, an unknown or malformed pack, a bad run count, a missing fixture vessel without `CreateFixtureVessel`, an unknown pipeline, a pipeline without `CaptainOverrides`, or an unknown staffed captain; `403` not an admin; `404` unknown captain or a staffed captain in another tenant |
| POST | `/api/v1/battery/reviewer-runs` | `ReviewerBatteryRequest` (all optional): `Employees` (ids or names; default every verifying employee), `CaptainIds` (default the captains each employee uses), `Packs` (default `["review"]`), `RunCount` (1-10, default 3), `CreateFixtureVessel` (default false), `Preview` (default false) | `201` `ReviewerBatteryResult`: `ReviewsPerRun` and `Runs`, one for each employee on each captain with its `RunId` or `SkippedReason`, and the tokens it will roughly use in `EstimatedTokens`, judged by `EstimatedFromReviews` earlier reviews on that captain and model (`null` and 0 when there are none); `200` with `Preview`, when nothing starts; `400` an employee that verifies nothing, a pack without review tasks, a bad run count or more than 256 runs; `403` not an admin; `404` unknown employee or captain. The results enter the track record; see [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects) |
| GET | `/api/v1/battery/runs/{id}` | | `200` `BatteryRun` with its outcome counts (`TotalTasks`, `PassedCount`, `FailedCount`, `CouldNotRunCount`, `PendingEvaluationCount`). The per-task results are not embedded; page them with the routes below. `404` |
| GET | `/api/v1/battery/runs/{id}/results` | | `200` `EnumerationResult<BatteryTaskResult>` paged in the database, one per task attempt: `PackId`, `TaskId`, `EmployeeName`, `Grader`, `Attempt`, `Outcome` (`Passed`/`Failed`/`CouldNotRun`/`PendingEvaluation`), `Score`, `Summary`, `Reason`, `Details` (commands, files, mutants, matched/missed seeded items, the first 256 false positives with `FalsePositiveCount`, verdict, schema error, rubric), `Output`, `VoyageId`, `MissionId`, `FixtureCommit`. Query: `maxResults` (1-1000, default 10), `skip`, `continuationToken`, `status` (outcome filter), `order` (`CreatedDescending` default, `CreatedAscending`); `400` unknown outcome; `404` |
| POST | `/api/v1/battery/runs/{id}/results/enumerate` | `EnumerationQuery` (optional): `MaxResults`, `Skip`, `ContinuationToken`, `Order`, `Status` (outcome) | `200` the same page as the GET; querystring values override the body |

Pack management reads and validation require an authenticated person; all writes require a global admin (403 for
regular users and tenant admins). Pack ids must match `[a-z0-9][a-z0-9._-]*`. File paths must stay inside the pack:
absolute paths, dot segments, backslashes and symlinks are refused (400). Missing packs/files return 404. The
management tree is capped at 256 files/directories. Editing/deleting an in-process queued/running pack returns
409. The guard is best effort: concurrent run startup, external writers and other Admirals sharing the directory
are not locked. Configure `Evaluation.BatteryDirectory` to a writable mounted volume for durable container edits.

A run is `Failed` only when the run itself could not finish (for example the Admiral restarted while it ran). Poll
`GET /api/v1/battery/runs/{id}` until `Status` is `Completed` or `Failed`, then page
`GET /api/v1/battery/runs/{id}/results`.

```bash
curl -X POST http://localhost:7890/api/v1/battery/runs \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"packs":["csharp"],"captainId":"cpt_abc123","runCount":3,"createFixtureVessel":true}'
curl http://localhost:7890/api/v1/battery/runs/bat_abc123 -H "Authorization: Bearer <token>"
```

---

#### List and cancel runs

| Method | Path | Body | Response |
|--------|------|------|----------|
| GET | `/api/v1/battery/runs` | | `200` `EnumerationResult<BatteryRun>`, newest first, without per-task results. Filters `captainId`, `status` (`Queued`, `Running`, `Completed`, `Failed`, `Cancelled`), `tenantId` (global admins); `maxResults` 1-1000, default 25 |
| POST | `/api/v1/battery/runs/{id}/cancel` | optional `{ "Reason": "..." }` (at most 500 characters) | `200` the run after the stop |

Cancelling stops a run as a stopped Full Evaluate does. No further task is dispatched, the open mission is cancelled
(releasing its dock and captain), and the run ends `Cancelled` with the finished results kept and the reason in
`FailureReason`. The call waits up to 10 seconds. A run still stopping comes back `Running`; poll
`GET /api/v1/battery/runs/{id}`. A run this Admiral is not executing but still recorded `Queued` or `Running` is marked
`Cancelled` directly. A finished run is returned unchanged. Cancelling needs a global admin or a tenant admin of the
run's tenant (`403` otherwise, `404` for another tenant's run). The gate runner cancels its run when stopped with
Ctrl+C. CLI: `armada battery runs`, `armada battery cancel <run> [--reason]`, and `armada battery report [id]` (the
latest gate report, or one by ID).

### Push Notifications

The Armada mobile apps register their Expo push token so the Admiral can push the things that need a person: the same
occurrences Needs You shows. Delivery goes out from the Admiral to the Expo Push Service
(`https://exp.host/--/api/v2/push/send`, batches of at most 100), which relays to APNs and FCM, so it also works when
the app reaches the Admiral through Armada.Proxy. Receipts are fetched about 15 minutes later; a device the push service
reports as `DeviceNotRegistered` (on the ticket or the receipt) is deactivated until the app registers it again.
Delivery runs on a background worker: it never blocks or fails the operation that raised it, and transient failures
(HTTP 429 or 5xx, timeouts, connection errors) are retried with exponential backoff.

| Kind (`data.kind`) | Category | When | Recipients (within the entity's tenant) |
|---|---|---|---|
| `proposal` | `Proposal` | A proposal is created pending approval | Everyone who may approve it (actionable for one of a conversation) |
| `cli_permission` | `CliPermission` | A CLI permission request is raised (`cli_permission.requested`) | The owner and the tenant's admins (users of the tenant that are tenant admins or global admins); actionable for those who may decide (see [CLI Permissions](#cli-permissions)) |
| `review` | `MissionReview` | A mission enters `Review` | The owner and the tenant's admins |
| `deployment_approval` | `DeploymentApproval` | A deployment enters `PendingApproval` | The owner and the tenant's admins |
| `failed` | `MissionFailed` | A mission enters `Failed` | The owner; the tenant's admins when the mission has no active owner |
| `landing_failed` | `LandingFailed` | A mission enters `LandingFailed` | As `failed` |
| `release_approval` | `ReleaseApproval` | A release or a withdrawal asks for a person | Whoever started it and the tenant's admins |
| `key_expiry` | `KeyExpiry` | A registry key enters its last three days, expires or is refused, once for each | The tenant's admins |
| `release_published` | `ReleaseResult` | A release is published. A dry run sends nothing | As `failed` |
| `release_failed` | `ReleaseResult` | A release fails, or stops until a person acts | As `failed` |
| `stalled_captain` | `CaptainStalled` | A captain becomes `Stalled` | As `failed` |
| `voyage_finished` | `VoyageFinished` | A voyage becomes `Complete` or `Failed` | As `failed` |
| `tiered_up` | `MissionTieredUp` | A mission moves to a captain of a higher rung, or a stage ran over its time | As `failed` |
| `recovery_exhausted` | `RecoveryExhausted` | A failed mission has used its automatic rescues | The owner and the tenant's admins |
| `login_signed_out`, `login_renewal_failed` | `RuntimeLogin` | A runtime login signed out or expired, or its renewal failed twice in a row | The owner and the tenant's admins |
| `model_alert` | `ModelAlert` | A model alert is raised or reopened, only with `ModelAlerts.PushEnabled` | The tenant's admins |
| `escalation`, `dispute`, `guard_freeze`, `lineage_renewal` | `Proposal` | An escalation or a dispute reaches a person, or a guard placed a freeze | The people who may answer it |
| `question` | `Proposal` | An executive asks [questions in a conversation](#questions-in-a-conversation) | The person of the conversation, and while it is shared those who may read it. It opens the conversation, without answer buttons, and is taken back when the set closes |
| `brief` | `Brief` | A root executive files a brief | The executive's owner |
| `wake_attention`, `standing_order_paused` | `WakeAttention` | A wake holds its standing order until a person answers, or Armada paused the order | The person who requested the order |

Each status is announced once per entry into it. Users of other tenants never receive a push about an entity, and
inactive users and inactive devices are skipped. A device receives a push only when its `Categories` include the
category; the per-user rate limit and dedupe window apply (`Push` settings above).

**Payload.** `title` and `body` are short (at most 64 and 178 characters), single-line, and pass through the secret
redactor; they never carry diffs, failure reasons, or tool input beyond a truncated summary (at most 60 characters)
of a CLI permission request or proposal. They are in the device's language (`Locale` at registration), else the
person's (`users.locale`), else English; `data.titleKey`, `data.messageKey` and `data.messageParams` let the app word them
itself. They do name missions, voyages, captains, and tools, and that summary
is the start of a command, so they are not content-free: they pass through the Expo Push Service and APNs / FCM and
appear on the lock screen. `data` is `{ "url": "/missions/msn_...", "kind": "failed", "entityId":
"msn_...", "category": "MissionFailed", "deviceId": "pdv_...", "titleKey": "Mission failed", "messageKey":
"Mission \"{{mission}}\" failed.", "messageParams": { "mission": "..." } }`, plus `conversationId` for the owner of a proposal or
conversation's permission request. `deviceId` is the registered device the message was built for, so an app signed in to more
than one Admiral can tell which server a notification came from. `url` is a dashboard path (`/missions/{id}`, `/voyages/{id}`, `/captains/{id}`, `/deployments/{id}`,
`/conversations/{conversationId}`, `/releases/{id}`, `/inbox?item={id}`, or `/server?tab=cli-permissions&request={id}`, which opens Settings > Security > CLI Tool Permissions). `badge` is the recipient's pending approvals (mission reviews,
deployment approvals, proposals, and CLI permission requests in their inbox), `sound` is `default`, and recipients
who may approve or deny a proposal or CLI permission request get the iOS `categoryId` `armada_approve_deny`; the
app performs the action through the existing approve, deny, and decide routes. Because the text is a truncated
summary, a client must not approve from the notification itself: the Armada app's **Approve** action opens the full
request (from `POST /api/v1/inbox/enumerate`) and the user approves there, while **Deny** is sent directly. A client acts only on
a push whose `deviceId` names a device it registered with that Admiral; anything else may only open `url` (anyone
holding an Expo push token can send to it unless the Expo project uses enhanced push security with
`Push.ExpoAccessToken`).

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/v1/push/devices` | `PushDeviceRegisterRequest` | `201` [PushDevice](#pushdevice) for a token new to the caller, `200` when the caller had registered it (refreshed and reactivated); `400` invalid token, missing platform, or a field too long; `403` captain session |
| POST | `/api/v1/push/devices/enumerate` | `EnumerationQuery` (optional) | `200` `EnumerationResult<PushDevice>`, one page, oldest first; `UserId` filters to another user's devices (tenant admins: a user of their tenant; global admins: any user) and `TenantId` to a tenant (global admins); `403` otherwise. Replaces the removed `GET /api/v1/push/devices` |
| PUT | `/api/v1/push/devices/{id}` | `PushDeviceUpdateRequest` | `200` `PushDevice`; `400`; `404` when missing or not manageable by the caller |
| DELETE | `/api/v1/push/devices/{id}` | | `204`; `404` |
| POST | `/api/v1/push/devices/{id}/test` | | `200` [PushTestResult](#pushtestresult); `404` |

`PushDeviceRegisterRequest`: `Platform` (`Ios` or `Android`, required), `ExpoPushToken` (`ExponentPushToken[...]` or
`ExpoPushToken[...]`, required), `DeviceName` (at most 128 characters), `AppVersion` (64), `Locale` (35), `Categories`
(null keeps the categories of a device you already registered and uses `Push.Categories` for a new or moved device).
`PushDeviceUpdateRequest`: `DeviceName` and/or `Categories` (an empty list mutes the device); omitted fields are kept.
A device can be managed by its owner, tenant admins of its tenant, and global admins. Deleting a user or tenant deletes
its devices.

A token is one device of one user in one tenant. When a token another user (or the same user in another tenant)
registered is registered again, that device is deleted and a new one with a new `pdv_` id is created for the caller
(`201`, the server's default categories): the previous owner stops receiving pushes on it, and a push for the new
owner never carries an id the previous owner's app knows. Registering or reactivating a device beyond
`Push.MaxDevicesPerUser` active devices deactivates the caller's least recently seen active devices.

```bash
# Register (or refresh) this phone
curl -X POST http://localhost:7890/api/v1/push/devices \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Platform": "Ios", "ExpoPushToken": "ExponentPushToken[xxxxxxxxxxxxxxxxxxxxxx]", "DeviceName": "My iPhone", "AppVersion": "1.2.0", "Locale": "en-US"}'

# Send a test notification
curl -X POST http://localhost:7890/api/v1/push/devices/pdv_abc123/test -H "Authorization: Bearer <token>"
```

### Events

System events represent state changes and audit trail entries generated automatically by the server.

Version 1.5.0 records four new event types that explain routing and landing decisions. They sit in the event log like
any other and are the quickest way to see why a mission went where it did:

| Event type | Recorded when | Payload |
|---|---|---|
| `mission.routing_ranked` | Outcome ranking (`RoutingData.RankByOutcomes`) ordered the captains of a tier for a mission | JSON list (at most 10) of `CaptainId`, `CaptainName`, `Score` and `Samples`; `Score` and `Samples` are null for a captain below the minimum sample count |
| `mission.judge_strength_exception` | A pipeline with `JudgeStrength` `ProceedAndFlag` ran a Code Reviewer weaker than the work it reviews | none |
| `merge_queue.requeued` | A push was refused because the target branch moved, and the entry went back to the queue (`MergeQueueRequeueLimit`) | none |
| `mission.landing_handoff_requeued` | A lost landing handoff was enqueued again under the same limit | none |
| `voyage.plan_over_cap` | A Principal Architect's plan was accepted over its slice cap (1.7.0): the first over-cap plan goes back once through output repair with the reason, a second is accepted | `SliceCount`, `SliceCap`, `CapSource` (`Probe`, `Pipeline`), `SizeClass` (`Small`, `Medium`, `Large`) and `Bounces` (0 when the repair was not possible) |
| `mission.landing_conflict_rework` | A plan slice's branch conflicted with its target in the merge queue (1.7.0), and Armada sent the slice back for a rework round on its own branch (rework Software Engineer, its checks again, a new review) instead of failing it; the stage that tried to land stays `WorkProduced` | `LandingConflictReworkPayload`: `MergeEntryId`, `TargetBranch`, `ConflictedFiles`, `ReworkMissionId` |
| `mission.routing_speed` | Observed stage speed decided which captain took a stage (1.7.0): a tie between otherwise equal captains, or the `Fastest` strategy | Message only, for example "gate-claude chosen over gate-qwen: p50 1.2 min vs. 38 min for QA Engineer" |
| `mission.prompt_sized` | A stage was launched (1.7.0): the size of its instructions in characters and estimated tokens, with the runtime and each section's size; the black box carries it | `PromptSizeRecord`: `EmployeeName`, `Runtime`, `Chars`, `EstimatedTokens`, `ToolSchemaTokens`, `Sections` (`Name`, `Chars`, `Trimmed`) |

#### GET /api/v1/events

List system events with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters), plus:

| Parameter | Type | Description |
|---|---|---|
| `type` | string | Filter by event type (e.g. `mission.status_changed`) |
| `captainId` | string | Filter by captain ID |
| `missionId` | string | Filter by mission ID |
| `vesselId` | string | Filter by vessel ID |
| `voyageId` | string | Filter by voyage ID |
| `limit` | int | Alias for `maxResults` |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[ArmadaEvent](#armadaevent)\>

```bash
curl http://localhost:7890/api/v1/events?type=mission.status_changed&missionId=msn_abc123
```

---

#### POST /api/v1/events/enumerate

Paginated enumeration of events with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[ArmadaEvent](#armadaevent)\>

---

#### `GET /api/v1/events/{id}`

Get a single event by ID. Scoped like the event list: global admins read any event, tenant admins their tenant's
events, and users their own.

**Permission:** Authenticated

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Event ID (`evt_` prefix) |

**Response:** `200 OK` - [ArmadaEvent](#armadaevent)

**Error:** `404` - Event not found

---

#### `DELETE /api/v1/events/{id}`

Delete a single event by ID.

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Event ID (`evt_` prefix) |

**Response:** `204 No Content`

**Error:** `404` - Event not found

---

#### `POST /api/v1/events/delete/multiple`

Batch delete multiple events by ID. Returns a summary of deleted and skipped entries.

`Ids` holds at most 1000 ids; more is rejected with `400` and `Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit` 1000, `Actual`), and nothing is deleted. `Skipped` therefore holds at most 1000 entries.

**Permission:** TenantAdmin

**Request Body:**

```json
{
  "Ids": ["evt_abc123", "evt_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found" or "Empty ID").

---

### Docks

Docks are git worktrees provisioned for captains. These endpoints provide access to dock state and management.

#### `GET /api/v1/docks`

List all docks with optional filtering.

**Permission:** Authenticated

**Query Parameters:**

| Parameter | Type | Description |
|---|---|---|
| `vesselId` | string | Filter by vessel ID |
| `maxResults` | integer | Most records in the page (default 10, 1-1000) |
| `skip` | integer | Records to pass over from the start (default 0) |
| `continuationToken` | string | Token of the last result, to read the next page; not with `skip` |
| `order` | string | Sort order: `CreatedAscending`, `CreatedDescending` |

**Response:** `200 OK`

```json
{
  "Objects": [],
  "TotalRecords": 0,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "Success": true,
  "TotalMs": 0.5
}
```

---

#### `POST /api/v1/docks/enumerate`

Paginated enumeration of docks with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:**

```json
{
  "MaxResults": 25,
  "VesselId": "vsl_abc123"
}
```

**Response:** `200 OK` - Same shape as `GET /api/v1/docks`.

---

#### `GET /api/v1/docks/{id}`

Get a single dock by ID.

**Permission:** Authenticated

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Dock ID (`dck_` prefix) |

**Response:** `200 OK` - Dock object

**Error:** `404` - Dock not found

---

#### `DELETE /api/v1/docks/{id}`

Delete a dock and clean up its git worktree. Blocked if the dock is actively in use by a captain.

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Dock ID (`dck_` prefix) |

**Response:** `204 No Content`

**Error:** `404` - Dock not found
**Error:** `409` - Dock is actively in use by a captain, or its worktree is not confirmed removed (for example because its Harbor is
offline). The dock then stays in state `Reclaiming` and Armada keeps trying. Delete it again when `Active` is false.

---

#### `DELETE /api/v1/docks/{id}/purge`

Force purge a dock and its git worktree, even if a mission references it. **This cannot be undone.**

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Dock ID (`dck_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "purged",
  "DockId": "dck_abc123"
}
```

**Error:** `404` - Dock not found
**Error:** `409` - The worktree is not confirmed removed, as for `DELETE /api/v1/docks/{id}`. A dock whose Harbor is no longer
registered is purged anyway.

---

#### `POST /api/v1/docks/{id}/repair`

Run `git worktree repair` on the dock's worktree to fix a corrupted or relocated registration. Non-destructive: no work is removed.

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Dock ID (`dck_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "repaired",
  "DockId": "dck_abc123"
}
```

**Error:** `404` - Dock not found

---

#### `POST /api/v1/docks/{id}/unstick`

Release any captain still holding the dock back to `Idle` and reclaim its worktree so it stops pinning capacity. Committed branch history is preserved.

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Dock ID (`dck_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "unstuck",
  "DockId": "dck_abc123"
}
```

`Status` is `reclaiming` when the worktree is not confirmed removed, for example because the dock's Harbor is offline. The captain is
released all the same, the dock stays in state `Reclaiming`, and Armada keeps trying. The dock's `ReclaimLastError` says why.

**Error:** `404` - Dock not found

---

#### `POST /api/v1/docks/delete/multiple`

Batch delete multiple docks and their git worktrees from the database by ID. Returns a summary of deleted and skipped entries. **This cannot be undone.**

**Permission:** TenantAdmin

`Ids` holds at most 1000 entries (`CollectionLimits.MaxRequestItems`); a longer list is rejected with `400` and
`Data.Code` `CollectionLimitExceeded` (`Field` `Ids`, `Limit`, `Actual`) and nothing is deleted. `Skipped` is bounded by
the request.

**Request Body:**

```json
{
  "Ids": ["dck_abc123", "dck_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "deleted",
  "Deleted": 2,
  "Skipped": []
}
```

Skipped entries include the entity ID and the reason (e.g., "Not found" or "Empty ID").

---

### Merge Queue

A bors-style merge queue that batches branches, runs tests, and lands passing batches.

#### GET /api/v1/merge-queue

List merge queue entries with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[MergeEntry](#mergeentry)\>

```bash
curl http://localhost:7890/api/v1/merge-queue
```

---

#### POST /api/v1/merge-queue/enumerate

Paginated enumeration of merge queue entries with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[MergeEntry](#mergeentry)\>

---

#### POST /api/v1/merge-queue

Enqueue a branch for testing and merging. Returns `409 Conflict` for confirmed landed work (a Complete mission with a recorded commit, or a branch contained in the target). A Complete mission without landing evidence instead reports a status mismatch. An unavailable repository does not establish landing.

**Permission:** TenantAdmin. A body that sets a new stored command (`TestCommand`) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

**Request Body:** [MergeEntry](#mergeentry)

| Field | Type | Required | Description |
|---|---|---|---|
| `BranchName` | string | yes | Branch to merge |
| `TargetBranch` | string | no | Target branch (default: `"main"`) |
| `MissionId` | string | no | Parent mission ID |
| `VesselId` | string | no | Vessel ID |
| `Priority` | int | no | Queue priority (lower = higher, default: 0) |
| `TestCommand` | string | no | Test command for verification |

**Response:** `201 Created` - [MergeEntry](#mergeentry)

```bash
curl -X POST http://localhost:7890/api/v1/merge-queue \
  -H "Content-Type: application/json" \
  -d '{"BranchName": "armada/msn_abc123", "TargetBranch": "main", "MissionId": "msn_abc123"}'
```

---

#### GET /api/v1/merge-queue/{id}

Get a single merge queue entry by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Merge entry ID (`mrg_` prefix) |

**Response:** `200 OK` - [MergeEntry](#mergeentry)
**Error:** `404` - Merge entry not found

---

#### DELETE /api/v1/merge-queue/{id}

Cancel a queued merge entry.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Merge entry ID (`mrg_` prefix) |

**Response:** `204 No Content`

---

#### POST /api/v1/merge-queue/{id}/process

Process a single merge queue entry by ID: create the integration branch, run tests, and land it if passing.

**Permission:** TenantAdmin

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Merge entry ID (`mrg_` prefix) |

**Response:** `200 OK` - [MergeEntry](#mergeentry) (the processed entry)
**Error:** `404` - Merge entry not found or not in `Queued` status

---

#### POST /api/v1/merge-queue/process

Trigger processing of every queued entry of the caller's tenant (of every tenant for a global admin). Creates integration
branches, runs tests, and lands passing batches.

**Permission:** TenantAdmin

**Response:** `200 OK`

```json
{
  "Status": "processed"
}
```

---

#### `DELETE /api/v1/merge-queue/{id}/purge`

Permanently delete a single terminal merge queue entry from the database. Only entries in Landed, Failed, or Cancelled status can be purged. **This cannot be undone.**

**Permission:** TenantAdmin

**Path Parameters:**

| Parameter | Description |
|---|---|
| `id` | Merge entry ID (`mrg_` prefix) |

**Response:** `200 OK`

```json
{
  "Status": "purged",
  "EntryId": "mrg_abc123"
}
```

**Error:** `404` - Merge entry not found
**Error:** `409` - Entry is not in a terminal state

---

#### `POST /api/v1/merge-queue/purge`

Batch purge multiple terminal merge queue entries from the database by ID. Returns a summary of purged and skipped entries. **This cannot be undone.** `EntryIds` holds at most 1000 ids; more is `400` with `Data.Code` `CollectionLimitExceeded` and nothing is purged, so `Skipped` holds at most 1000 entries.

**Permission:** TenantAdmin

**Request Body:**

```json
{
  "EntryIds": ["mrg_abc123", "mrg_def456"]
}
```

**Response:** `200 OK`

```json
{
  "Status": "purged",
  "EntriesPurged": 2,
  "Skipped": []
}
```

Skipped entries include the entry ID and the reason (e.g., "Not found" or "Not in terminal state").

---

### Harbors

Harbor records register host-side runners that let the Admiral run detached (in Docker or on another host) while agent CLIs, git, and worktrees execute on a developer machine over an authenticated client-to-server link. These routes manage the Harbor registrations only: creating, reading, updating, enabling, disabling, and deleting them. Runtime state such as `ConnectionStatus`, `LastSeenUtc`, `ProtocolVersion`, `OsPlatform`, and `Architecture` is reported by the link and is not operator-editable; the operator-editable fields are `Name`, `MaxConcurrentJobs`, `Enabled`, and `PublishingHost`. **Experimental:** the Harbor routes are excluded from the compatibility promise (their OpenAPI summaries start with `[Experimental]`), because Harbor split mode and its link transport are experimental (see [docs/HARBOR.md](HARBOR.md), [docs/HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md), and [COMPATIBILITY.md](COMPATIBILITY.md)).

#### POST /api/v1/harbors/enumerate

One page of the Harbors visible to the caller, counted and cut in the database (`TotalRecords` is exact for the caller), newest first (`Order` `CreatedAscending` for oldest first; ties break by id). Paging and filters come from the JSON body (`EnumerationQuery`: `MaxResults` 1 to 1000, `Skip`, `ContinuationToken`, default 10, `CreatedAfter`, `CreatedBefore`) or the matching querystring parameters. Each Harbor's `Capabilities` holds at most 256 entries: a create (`POST /api/v1/harbors`) or a Harbor link handshake advertising more is rejected (`CollectionLimitExceeded`; the handshake is refused with the reason).

**Permission:** Authenticated (tenant-scoped; this replaces the removed `GET /api/v1/harbors`)

**Response:** `200 OK` - `EnumerationResult<T>` (`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`)

---

#### POST /api/v1/harbors

Register one Harbor. Only `Name`, `MaxConcurrentJobs`, and `Enabled` are honored on create; all other fields are managed by the link.

**Permission:** Authenticated

```json
{
  "name": "workstation-01",
  "maxConcurrentJobs": 4,
  "enabled": true
}
```

- Response: `201 Created` - `Harbor`

#### GET /api/v1/harbors/{id}

Read one Harbor.

**Permission:** Authenticated

- Response: `200 OK` - `Harbor`
- Errors: `404 Not Found`

#### GET /api/v1/harbors/{id}/metrics

Charts for one Harbor over a window, computed by the Admiral from what the Harbor link reported (see
[Harbor metrics](HARBOR.md#harbor-metrics)). Every series has one entry per bucket over the same buckets.

**Permission:** Authenticated. The caller must be able to read the Harbor (tenant scoping as for `GET /api/v1/harbors/{id}`).
Token usage follows the token-usage scope: an admin, a tenant admin, or the Harbor's owner sees every record on the
Harbor in the tenant; another user only their own. `Employees` names an employee only to people of the Harbor's own tenant who
may see it: the Harbor's own credential, its owner and a tenant admin see all, another user the scope of `GET /api/v1/insights/{view}`,
with the rest under `Others`. For a caller of another tenant, a global admin included, `Employees` is empty and
`EmployeesWithheld` says why.

- Query: `range` = `1h` (60 one-minute buckets), `24h` (48 thirty-minute buckets, the default), or `7d` (56 three-hour buckets)
- Response: `200 OK` - `HarborMetrics`
- Bounds: every per-bucket series has at most 60 entries. `LaunchSpeed` lists at most 16 runtimes: the 15 busiest one by
  one and the rest in one entry with `IsOther` (`Runtime` "Other", `RuntimeCount`). Token `Series` (overall and in each
  bucket) list at most 20 runtime and model pairs: the window's top 19 and one `IsOther` aggregate (`SeriesCount`).
  `Employees` lists at most 20: the 19 with the most seat time and one `IsOther` entry (`EmployeeCount`).
  `Link.Segments` holds at most 1000 stretches; a window with more is shown at bucket resolution with
  `SegmentsCoalesced` true and `RawSegmentCount` (ConnectedPercent still uses every stretch). Aggregates carry the
  totals, so nothing is dropped.
- Errors: `400 Bad Request` (unknown range), `404 Not Found` (no such Harbor, or not visible to the caller)

```json
{
  "HarborId": "hbr_...",
  "HarborName": "Studio Mac",
  "Range": "24h",
  "FromUtc": "2026-10-07T21:00:00Z",
  "ToUtc": "2026-10-08T21:00:00Z",
  "BucketMinutes": 30,
  "BucketCount": 48,
  "GeneratedUtc": "2026-10-08T20:47:12Z",
  "ConnectionStatus": "Connected",
  "Jobs": {
    "Buckets": [{ "BucketStartUtc": "...", "MissionsFinished": 1, "MissionsFailed": 0, "InteractiveFinished": 2, "InteractiveFailed": 0 }],
    "MissionsFinished": 43, "MissionsFailed": 4, "InteractiveFinished": 70, "InteractiveFailed": 14, "Running": 1
  },
  "Slots": {
    "MaxConcurrentJobs": 4,
    "Buckets": [{ "BucketStartUtc": "...", "Peak": 2, "Average": 0.85 }],
    "Peak": 3, "Average": 0.31
  },
  "LaunchSpeed": [{
    "Runtime": "ClaudeCode", "JobCount": 42,
    "FirstOutputCount": 42, "FirstOutputMedianMs": 3506, "FirstOutputP95Ms": 5091,
    "DurationCount": 42, "DurationMedianMs": 74500, "DurationP95Ms": 630000,
    "FirstOutputMedianMsByBucket": [null, 3400, 3650]
  }],
  "Link": {
    "Segments": [{ "State": "Connected", "StartUtc": "...", "EndUtc": "..." }, { "State": "Reconnecting", "StartUtc": "...", "EndUtc": "..." }],
    "RoundTrip": [{ "BucketStartUtc": "...", "HeartbeatCount": 120, "SampleCount": 120, "AverageMs": 18.4, "MaxMs": 312 }],
    "ConnectedPercent": 97.1, "Disconnects": 3, "ReconnectCount": 3, "LastReconnectUtc": "...", "RoundTripMedianMs": 18
  },
  "Tokens": {
    "Buckets": [{ "BucketStartUtc": "...", "InputTokens": 900, "OutputTokens": 300, "CachedTokens": 200, "TotalTokens": 1200,
                  "Series": [{ "Runtime": "ClaudeCode", "Model": "claude-sonnet-4", "InputTokens": 900, "OutputTokens": 300, "CachedTokens": 200, "TotalTokens": 1200 }] }],
    "Series": [{ "Runtime": "ClaudeCode", "Model": "claude-sonnet-4", "TotalTokens": 400336 }],
    "InputTokens": 878800, "OutputTokens": 293000, "CachedTokens": 351500, "TotalTokens": 1171806,
    "RecordCount": 129, "EstimatedCount": 50
  },
  "Employees": [{
    "EmployeeId": "emp_...", "EmployeeName": "Riley", "IsUnattributed": false, "IsOther": false, "EmployeeCount": 1,
    "JobCount": 21, "Running": 1,
    "SeatMs": 4560000, "PeakSeats": 3, "AverageSeatsByBucket": [0, 0.77, 1],
    "TokenRecordCount": 21, "EstimatedCount": 0,
    "InputTokens": 300000, "OutputTokens": 90000, "CachedTokens": 120000, "TotalTokens": 390000,
    "TotalTokensByBucket": [0, 62000, 0],
    "FirstOutputCount": 20, "FirstOutputMedianMs": 4200, "FirstOutputP95Ms": 7200,
    "FirstOutputMedianMsByBucket": [null, 4100, null]
  }],
  "EmployeesWithheld": null
}
```

- `Employees`: every job and token record is in exactly one entry, so the entries add up to the Harbor's seats and to `Tokens`.
  `IsUnattributed` is work that ran as no employee ("No employee"), `IsOther` the employees past the limit and those the caller
  may not see. `FirstOutputP95Ms` is null below 5 measured launches.
- `Jobs` counts a job in the bucket in which it ended; `Succeeded` and `Stopped` count as finished, `Failed` and `Lost`
  as failed. Interactive means every launch that is not a mission (conversation turns, wakes, consults, context
  builds, model and usage probes, other).
- `Slots`: a job holds a slot from its start until it ends; `Average` is time-weighted (over the elapsed part of the
  current bucket).
- `Link.Segments` cover the window up to now; `Unknown` means no link event is recorded for that stretch.
  `Reconnecting` lasts at most `harbor.heartbeatTimeoutSeconds`, after which the stretch is `Down`.
- `Tokens` holds token counts only; Armada records no prices, so there is no cost series.

#### PUT /api/v1/harbors/{id}

Update one Harbor. Only `Name`, `MaxConcurrentJobs`, `Enabled` and `PublishingHost` are updated; runtime state reported by the link is preserved server-side. Left out, `PublishingHost` keeps its value, and only a person may change it (`403`).

**Permission:** Authenticated

```json
{
  "name": "workstation-01",
  "maxConcurrentJobs": 8,
  "enabled": true
}
```

- Response: `200 OK` - `Harbor`
- Errors: `404 Not Found`

#### DELETE /api/v1/harbors/{id}

Delete one Harbor registration.

**Permission:** Authenticated

- Response: `204 No Content`
- Errors: `404 Not Found`

#### POST /api/v1/harbors/{id}/enable

Enable one Harbor so the router may route new missions to it.

**Permission:** Authenticated

- Response: `200 OK` - `Harbor`
- Errors: `404 Not Found`

#### POST /api/v1/harbors/{id}/disable

Disable one Harbor. A disabled Harbor keeps its docks but receives no new missions.

**Permission:** Authenticated

- Response: `200 OK` - `Harbor`
- Errors: `404 Not Found`

#### POST /api/v1/harbors/{id}/probe

Run a one-off host command on a connected Harbor over its link and return the result, verifying the end-to-end server-issues-work / Harbor-replies loop. Defaults to `git --version`.

**Permission:** TenantAdmin, and only the Harbor's owner or a server admin (2.0.0): another tenant admin gets `403` with `Data.Code` `HarborOwnerOnly`. A probe is [a command on a host](AUTHORITY.md#commands-on-hosts): a signed-in person with an elevation, refused through the Proxy and for a held account (`403` with `Data.Code` `PersonOnly`, `ElevationRequired` or `AccountHeld`).

A probe runs one of these commands and nothing else: `git --version`, `gh --version`, `gh auth status`, or `--version` of a
runtime's CLI (`claude`, `codex`, `gemini`, `agy`, `cursor-agent`, `opencode`, `pi`, `mux`). It runs in the Harbor's default
directory, for at most 60 seconds.

**Request Body:** `HarborProbeRequest` (optional)

| Field | Type | Required | Description |
|---|---|---|---|
| `Executable` | string | no | Executable to run on the Harbor host (default: `git`) |
| `Arguments` | array | no | Command-line arguments (default: `["--version"]`) |
| `WorkingDirectory` | string | no | Must be empty: the probe runs in the Harbor's default directory |
| `TimeoutMs` | int | no | Timeout in milliseconds, from 1 to 60000 (default: `15000`) |

- Response: `200 OK` - `HostCommandResult`
- Errors: `400 Bad Request` for a command off the list, a working directory, or a timeout outside 1 to 60000; `403 Forbidden`
  when the caller neither owns the Harbor nor is a server admin; `404 Not Found`; `409 Conflict` when the Harbor is not
  connected (no link to probe over)

#### GET /api/v1/harbors/{id}/jobs

One page of the captain launches the Admiral recorded on a Harbor, newest launch first (`order=CreatedAscending` for oldest first; ties break by id), counted and cut in the database. Use it with the stop route below to find and stop an agent no mission or captain still points at.

**Permission:** Authenticated (the Harbor must be visible to the caller)

**Query Parameters:**

| Parameter | Description |
|---|---|
| `open` | `true` to list only jobs that have not ended |
| `maxResults` | Most records in the page (1 to 1000, default 10) |
| `skip` | Records to pass over from the start (default 0) |
| `continuationToken` | Token of the last result, to read the next page; not with `skip` |
| `createdAfter`, `createdBefore` | Launch-time window when `open` is not set (default: the last 7 days) |

- Response: `200 OK` - `EnumerationResult<HarborJobRecord>` (`JobId`, `MissionId`, `CaptainId`, `Runtime`, `Model`, `LaunchedUtc`, `EndedUtc`, `Outcome`, `ExitCode`, `StopRequested`, ...)
- Errors: `404 Not Found` when the Harbor does not exist or is not visible

#### POST /api/v1/harbors/{id}/jobs/enumerate

The same page as `GET /api/v1/harbors/{id}/jobs`, with paging and the launch-time window in a JSON body.

**Permission:** Authenticated (the Harbor must be visible to the caller)

**Request Body:** [EnumerationQuery](#enumerationquery) (optional): `MaxResults` (1 to 1000, default 10), `Skip`, `ContinuationToken`, `CreatedAfter`, `CreatedBefore` (default: the last 7 days). `?open=true` in the querystring lists only jobs that have not ended; querystring `maxResults`, `skip` and `continuationToken` override the body.

- Response: `200 OK` - `EnumerationResult<HarborJobRecord>`
- Errors: `404 Not Found` when the Harbor does not exist or is not visible

```bash
curl -X POST "http://localhost:7890/api/v1/harbors/hbr_abc123/jobs/enumerate?open=true" \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"MaxResults": 25}'
```

#### POST /api/v1/harbors/{id}/jobs/{jobId}/stop

Ask a connected Harbor to stop one job. The Admiral stops tracking it at once; the Harbor stops the process and reports the exit, which closes the job record.

**Permission:** TenantAdmin

- Response: `202 Accepted` - `HarborJobStopResult` with `Status: "Requested"`; `200 OK` with `Status: "AlreadyEnded"` when the job had already ended (nothing is sent)
- Errors: `404 Not Found` (no such job on that Harbor); `409 Conflict` when the Harbor is not connected. A disconnected Harbor stops jobs this Admiral no longer owns when it reconnects.

---

### Jobs

Jobs are internal background tasks retained for workflow progress and status polling; the Dashboard has no dedicated Jobs page. Completed, failed and cancelled outcomes are recorded as scoped `job.succeeded`, `job.failed` and `job.cancelled` events. Only a winning terminal transition emits an outcome, with no heartbeat/progress noise. Event payloads include job ID, name, kind, status, progress, error reason and the related workflow URL; opaque `ResultJson` is not copied. The existing list/read/cancel APIs remain available. `/jobs` and `Activity?source=jobs` bookmarks redirect to Events.

`Kind` is one of `Generic`, `Cleanup`, `Sync`, `Report` (vessel health evaluation), `VesselDiscovery` (background import discovery), `VesselImport` (background vessel import), `FleetCategorization` (a captain recommending fleets for an import), and `UsageProbe` (captain account usage capture). Import-related job names include the batch ID (`vib_...`). Cancelling a `VesselDiscovery` or `FleetCategorization` job stops the scan or the captain's process within a few seconds.

#### GET /api/v1/jobs

List one page of background jobs, newest first, scoped to the caller (global admins see every tenant, tenant admins
their tenant, other users their own jobs). There is no unpaged form: without parameters the response is the first page
of 100 (see [DEPRECATION.md](../archive/DEPRECATION.md), D-014; before, the parameterless form returned every job). The
dashboard header polls `?status=Queued,Running`.

**Permission:** Authenticated

| Parameter | Description |
|-----------|-------------|
| `status` | Comma-separated statuses: `Queued`, `Running`, `Succeeded`, `Failed`, `Cancelled` (case-insensitive) |
| `kind` | One job kind, for example `Report` |
| `maxResults` | 1 to 1000 (default 100; larger values are clamped) |
| `skip` | Records to pass over from the start (default 0) |
| `continuationToken` | Token of the last result, to read the next page; not with `skip` |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`Job`\> (`Success`, `MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`). An unknown `status` or `kind` returns `400 Bad Request`.

#### POST /api/v1/jobs/enumerate

The same page with the filters in a JSON body.

**Permission:** Authenticated (scoped like `GET /api/v1/jobs`; a body `TenantId` or `UserId` only narrows a global admin's view)

**Request Body:** `JobQuery` (optional): `Statuses` (array of `Queued`, `Running`, `Succeeded`, `Failed`, `Cancelled`), `Kind`, `MaxResults` (1 to 1000, default 100), `Skip`, `ContinuationToken`. Querystring `maxResults`, `skip` and `continuationToken` override the body.

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`Job`\>

```bash
curl -X POST http://localhost:7890/api/v1/jobs/enumerate \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"Statuses": ["Queued", "Running"], "MaxResults": 25}'
```

#### GET /api/v1/jobs/{id}

Get a single background job by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Job ID (`job_` prefix) |

- Response: `200 OK` - `Job`
- Errors: `404 Not Found`

#### POST /api/v1/jobs/{id}/cancel

Cancel a background job.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Job ID (`job_` prefix) |

- Response: `200 OK` - `Job` (the cancelled job)
- Errors: `404 Not Found`; `409 Conflict` when the job cannot be cancelled in its current state

---

### Fleet Actions

Fleet actions apply one action across many vessels and record a per-vessel result. A **Command** action runs a shell command in each vessel's working directory and captures exit code and output. A **Mission** action dispatches one voyage per vessel through the normal dispatch path. Every invocation is a persisted, cancellable **run** with one **target** per vessel. See [FLEET_ACTIONS.md](FLEET_ACTIONS.md) for the operator guide.

**Permissions.** Enumerations and `GET` reads are `Authenticated`. Every other write under `/api/v1/fleet-actions` and `/api/v1/fleet-action-runs` is `TenantAdmin`, the same level as voyage dispatch. The service additionally requires tenant admin for anything that creates, edits, deletes, runs, or cancels a **Command** action, or an action with an applicability check, because that check depends on the body. All reads and writes are scoped to the caller's tenant; another tenant's ID returns `404`. Denials (`403`) are logged with the request ID.

**Template variables.** `CommandText`, `PromptTemplate`, and the applicability commands may use `{{vessel.name}}`, `{{vessel.id}}`, `{{vessel.defaultBranch}}`, `{{vessel.workingDirectory}}`, `{{vessel.ecosystems}}`, `{{vessel.buildCommand}}` (the vessel's `DefinitionOfDoneBuildCommand`, else the repository's build script or the ecosystem default), `{{vessel.testCommand}}`, `{{vessel.lintCommand}}`, `{{vessel.auditCommand}}`, `{{vessel.outdatedCommand}}`, `{{vessel.licensesCommand}}`, `{{health.summary}}`, `{{scan.summary}}` (Mission actions with a `ScanSourceActionKey`), and `{{input.<name>}}` for declared inputs. Names are case-insensitive and may have spaces inside the braces. Any other `{{name}}` is rejected with `400` and the message names it. Values are substituted verbatim in a single pass and never re-expanded.

**Error mapping.** `400` invalid input or unknown template variable; `403` permission; `404` action, run, target, or any target vessel not found in the caller's tenant; `409` cancelling a run that already finished.

#### POST /api/v1/fleet-actions/enumerate

Paged action definitions, newest first. Built-in actions are seeded into the caller's tenant on first use.

**Permission:** Authenticated

**Request Body** (`FleetActionEnumerateRequest`, all optional): the standard enumeration fields plus `IncludeInactive`.

```json
{ "MaxResults": 25, "IncludeInactive": false }
```

- Response: `200 OK` - `EnumerationResult<FleetAction>`

#### POST /api/v1/fleet-actions

Create an action. Command kind requires tenant admin.

**Permission:** TenantAdmin. A body that sets a new stored command (the command of a `Command` action, or an applicability command) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

**Request Body** (`FleetActionUpsertRequest`):

```json
{
  "Name": "Fast-forward default branch",
  "Description": "git pull --ff-only everywhere",
  "Kind": "Command",
  "CommandText": "git pull --ff-only",
  "PromptTemplate": null,
  "PipelineId": null,
  "Employee": null,
  "TimeoutSeconds": 300,
  "DefaultConcurrency": 4,
  "RequiresCleanWorkingTree": true
}
```

| Field | Type | Notes |
|---|---|---|
| `Name` | string | Required, 1-200 characters |
| `Kind` | `Command` \| `Mission` | Default `Command` |
| `CommandText` | string | Required for Command |
| `PromptTemplate` | string | Required for Mission |
| `PipelineId` | string | Mission only; optional |
| `Employee`, `Duty` | string | Mission only; the employee (id or name) or the duty that does the missions |
| `TimeoutSeconds` | int | Default `FleetActions.DefaultTimeoutSeconds`; clamped 5-7200 |
| `DefaultConcurrency` | int | Default 4; clamped 1-32 |
| `RequiresCleanWorkingTree` | bool | Default `true` for Command, `false` for Mission |
| `RequiredTools` | string[] | Executable names; at most 256 |
| `RequiresNetwork` | bool | Skip a target whose host has no network (`NetworkUnavailable`) |
| `CommandWindows`, `ApplicabilityCommand`, `ApplicabilityCommandWindows` | string | Command for Windows hosts; a check that skips a vessel when it exits non-zero, and its Windows form |
| `OutputParser`, `ScanSourceActionKey` | string | How the findings are read from the output; the action whose findings a Mission works on |
| `MissionMode` | string | Mission only; whether the missions change code or only report |
| `Inputs` | `FleetActionInput[]` | Typed runtime inputs; at most 256, each `AllowedValues` at most 256 |

- Response: `201 Created` - `FleetAction`
- Errors: `400`, `403`. A list over its limit (on create, update and ad hoc runs) is `400` with `Data: {"Code": "CollectionLimitExceeded", "Field", "Limit", "Actual"}` (MCP `InvalidArgument`, `Code` `CollectionLimitExceeded`). A command or prompt template that uses an unknown template variable is `400` with `Data: {"Code": "UnknownTemplateVariable", "VariableName": "<name>"}` (also on update and ad-hoc runs; MCP returns `Code` `UnknownTemplateVariable`).

#### GET /api/v1/fleet-actions/{id}

**Permission:** Authenticated

- Response: `200 OK` - `FleetAction`
- Errors: `404`

#### PUT /api/v1/fleet-actions/{id}

Partial update: only supplied (non-null) fields change. An empty string clears `Description`, `PipelineId` and `Employee`. Built-in actions can be edited.

**Permission:** TenantAdmin. A body that sets a new stored command (the command of a `Command` action, or an applicability command) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

- Request Body: `FleetActionUpsertRequest`
- Response: `200 OK` - `FleetAction`
- Errors: `400`, `403`, `404`

#### DELETE /api/v1/fleet-actions/{id}

Deletes an action. Built-ins are soft-deleted (`Active = false`) and are never re-seeded; other actions are removed. Past runs keep their snapshot.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `403`, `404`

#### POST /api/v1/fleet-actions/{id}/run

Start a run of a saved action. Every vessel is re-read with the tenant-scoped read before anything is written; a single unknown or cross-tenant vessel rejects the whole request with `404` and no run is created.

**Permission:** TenantAdmin. A run of an action that runs a command (kind `Command`, or one with an applicability command) is [a command on a host](AUTHORITY.md#commands-on-hosts): a signed-in person with an elevation, refused through the Proxy and for a held account, and while the Admiral holds more than one tenant a target on the Admiral's own host is for a server admin (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A `Mission` action without an applicability command stays with the role.

**Request Body** (`FleetActionRunRequest`):

```json
{
  "VesselIds": ["vsl_abc", "vsl_def"],
  "Concurrency": 2,
  "InputValues": { "package": "Newtonsoft.Json", "version": "13.0.4" },
  "Overrides": { "TimeoutSeconds": 600, "RequiresCleanWorkingTree": false, "PipelineId": null }
}
```

A follow-up run targets the vessels of an earlier run instead:

```json
{ "FromRunId": "far_...", "FromTargetStatuses": ["Findings", "Failed"] }
```

| Field | Type | Notes |
|---|---|---|
| `VesselIds` | string[] | Required unless `FromRunId` is set; 1-500 after de-duplication; more than 1000 entries is `400` `CollectionLimitExceeded` |
| `FromRunId` | string | Optional follow-up: the earlier run (`far_`) in the caller's tenant whose vessels to target; `VesselIds` must then be empty. `400` when both are set or no target matches |
| `FromTargetStatuses` | string[] | Target statuses selected from `FromRunId`; default `Findings` and `Failed`; `400` without `FromRunId` |
| `InputValues` | object | Values for the action's `Inputs`; at most 256 entries |
| `Concurrency` | int | Optional; defaults to the action's `DefaultConcurrency`; clamped 1-32 |
| `Overrides.TimeoutSeconds` | int | Optional; clamped 5-7200 |
| `Overrides.RequiresCleanWorkingTree` | bool | Optional; Command only |
| `Overrides.PipelineId` | string | Optional; Mission only; empty string clears |
| `Overrides.ApprovalOptions` | object | Optional; [approvals](#per-run-approvals) for this run |

**Response:** `202 Accepted` - `FleetActionRunStartResult` (never contains output)

```json
{
  "RunId": "far_...",
  "ActionId": "fac_...",
  "Kind": "Command",
  "Status": "Pending",
  "TargetCount": 2,
  "Concurrency": 2
}
```

- Errors: `400`, `403`, `404`

#### POST /api/v1/fleet-actions/run

Ad hoc run with an inline definition; the run's `ActionId` is null. Same body as above plus `Definition` (a `FleetActionUpsertRequest`, validated exactly as on create). `Overrides` are ignored for ad hoc runs; put the values in `Definition`.

**Permission:** TenantAdmin, and for a definition that runs a command the same as above.

```json
{
  "VesselIds": ["vsl_abc"],
  "Concurrency": 1,
  "Definition": { "Name": "Status", "Kind": "Command", "CommandText": "git status -sb", "RequiresCleanWorkingTree": false }
}
```

- Response: `202 Accepted` - `FleetActionRunStartResult`

#### POST /api/v1/fleet-action-runs/enumerate

Paged runs, newest first. `Status` filters by run status (`Pending`, `Running`, `Completed`, `CompletedWithFailures`, `Cancelled`, `Failed`); an unknown value is `400`.

**Permission:** Authenticated

```json
{ "MaxResults": 25, "Status": "Running" }
```

- Response: `200 OK` - `EnumerationResult<FleetActionRun>`

#### GET /api/v1/fleet-action-runs/{id}

The run with its target counts. Targets are not embedded (see [ENUMERATION.md](ENUMERATION.md)): page them with
`POST /api/v1/fleet-action-runs/{id}/targets/enumerate`.

**Permission:** Authenticated

```json
{
  "Run": { "Id": "far_...", "ActionName": "Build", "Kind": "Command", "Status": "Running", "TargetCount": 3, "SucceededCount": 1, "FailedCount": 0, "SkippedCount": 1, "CancelledCount": 0, "...": "..." }
}
```

- Errors: `404`

#### POST /api/v1/fleet-action-runs/{id}/targets/enumerate

Paged target summaries, ordered by creation. No output text.

```json
{
  "Id": "fat_...", "RunId": "far_...", "VesselId": "vsl_...", "VesselName": "api",
  "Status": "Succeeded", "SkipReason": null, "FailureReason": null, "ExitCode": 0,
  "OutputTruncated": false, "OutputLength": 1834, "ErrorLength": 0, "RenderedLength": 18,
  "VoyageId": null, "StartedUtc": "2026-10-03T20:00:00Z", "CompletedUtc": "2026-10-03T20:00:04Z",
  "DurationMs": 4021, "CreatedUtc": "...", "LastUpdateUtc": "..."
}
```

**Permission:** Authenticated

**Request Body** (`FleetActionTargetEnumerateRequest`): `MaxResults` (default 25, clamped 1-500), `Skip`, `ContinuationToken`, `Status` (optional target status).

- Response: `200 OK` - `EnumerationResult<FleetActionRunTargetSummary>`
- Errors: `404`

#### GET /api/v1/fleet-action-runs/{id}/targets/{targetId}

One target including `RenderedText`, `OutputText` and `ErrorText`. This is the only endpoint that returns captured output.

**Permission:** Authenticated

- Response: `200 OK` - `FleetActionRunTarget`
- Errors: `404`

#### POST /api/v1/fleet-action-runs/{id}/cancel

Cancel a run. Pending targets become `Cancelled`; running Command targets are killed and become `Cancelled`; running Mission targets have their voyage cancelled (pending and assigned missions are cancelled, missions already in progress finish) unless the voyage already finished. Cancelling an already cancelled run returns it unchanged. No body.

**Permission:** TenantAdmin

- Response: `200 OK` - `FleetActionRun`
- Errors: `403`, `404`, `409` (run already finished)

#### Fleet action models

`FleetAction`: `Id` (`fac_`), `TenantId`, `UserId`, `Name`, `Description`, `Kind`, `CommandText`, `CommandWindows`, `PromptTemplate`, `PipelineId`, `EmployeeName`, `EmployeeId`, `Duty`, `TimeoutSeconds`, `DefaultConcurrency`, `RequiresCleanWorkingTree`, `OutputParser` (a registered parser ID, or `auto` for the parser matching the vessel's audit command), `ScanSourceActionKey`, `RequiredTools`, `RequiresNetwork`, `Inputs` (`FleetActionInput`: `Name`, `Type` = `string`, `semver`, `enum`, or `package`, `Required`, `Default`, `AllowedValues`, `Description`), `ApplicabilityCommand` and `ApplicabilityCommandWindows` (optional check run in each working directory first; non-zero exit skips the vessel with `NotApplicable`), `MissionMode` (`Implementation`, or `Audit`/`Research` for report-only Mission actions: read-only, `WorkerOnly` pipeline, landing `None`, report stored on the target's `OutputText`), `IsBuiltIn`, `BuiltInKey`, `Active`, `CreatedUtc`, `LastUpdateUtc`. The create and update bodies (`FleetActionUpsertRequest`) take the same editable fields; on update an empty string clears the applicability commands.

`FleetActionRun`: `Id` (`far_`), `TenantId`, `UserId`, `ActionId` (null for ad hoc), snapshot fields `ActionName`, `Kind`, `CommandText`, `CommandWindows`, `PromptTemplate`, `PipelineId`, `EmployeeName`, `TimeoutSeconds`, `RequiresCleanWorkingTree`, `OutputParser`, `ScanSourceActionKey`, `RequiredTools`, `RequiresNetwork`, `Inputs`, `InputValues`, `ApplicabilityCommand`, `ApplicabilityCommandWindows`, `MissionMode`, `EmployeeId`, `Duty`, `ApprovalOptions`, plus `Concurrency`, `Status`, `TargetCount`, `SucceededCount`, `FailedCount` (Failed + TimedOut), `FindingsCount`, `SkippedCount`, `CancelledCount`, `StartedUtc`, `CompletedUtc`, `CreatedUtc`, `LastUpdateUtc`.

`FleetActionRunTarget`: `Id` (`fat_`), `TenantId`, `RunId`, `VesselId`, `VesselName`, `Status`, `SkipReason`, `FailureReason`, `RenderedText`, `ExitCode`, `OutputText`, `ErrorText`, `OutputTruncated`, `ScanSummary`, `VoyageId`, `LineageId`, `StartedUtc`, `CompletedUtc`, `DurationMs`, `CreatedUtc`, `LastUpdateUtc`. Command output is truncated to the last `FleetActions.MaxOutputBytes` bytes of each stream. A Mission target's `OutputText` is the captain's final message (for a report-only action, the report), kept from the start. `ScanSummary` is the parsed findings summary, or for a command without a parser its exit code and output tail.

Run status: `Pending`, `Running`, `Completed` (no failures), `CompletedWithFailures` (at least one Failed or TimedOut target), `Cancelled`, `Failed` (the runner itself failed). Target status: `Pending`, `Skipped`, `Running`, `Succeeded`, `Failed`, `Cancelled`, `TimedOut`, `Findings` (a parser found at least one finding).

Skip reasons: `NotConfigured`, `NoForgeCredentials`, `DirtyTree`, `NoWorkingDirectory`, `NoBuildCommand`, `NoMatchingEcosystem` (a referenced ecosystem command resolved to nothing), `NotApplicable` (the applicability check exited non-zero), `ToolMissing:<tool>`, `NetworkUnavailable`, `DispatchRejected` (validator message in `ErrorText`), `VesselNotFound`, `HarborUnavailable`, `NotAuthorized` (reserved). Failure reasons: `Interrupted`, `NonZeroExit`, `Timeout`, `GitStatusFailed`, `TemplateError`, `ExecutionError`, `DispatchFailed`, `DispatchUnavailable`, `VoyageFailed`, `VoyageMissing`.

---

### Inbox

The inbox is a consolidated, most-urgent-first list of items awaiting a human decision or intervention. Purely
informational changes (completions, normal progress) are not included. Items come kind by kind in a fixed order of urgency,
and newest first within a kind. Every item is returned (no category is capped); only pending CLI permission requests stop at 1000, since they expire within minutes.

| `Kind` | `Severity` | `EntityType` | Source |
|---|---|---|---|
| `review` | `Warning` (`Critical` once the review deadline has passed) | `mission` | Mission in `Review` |
| `landing_failed` | `Critical` | `mission` | Mission in `LandingFailed` |
| `failed` | `Warning` | `mission` | Mission in `Failed` |
| `wake_attention` | `Warning` | `wake` | A standing order held by a wake that ended `Attention` or `Escalated`, for the person who requested it, the owner of its employee and admins; `EntityId` is the wake. Answer with `resume` or `pause` |
| `background_job_failed` | `Warning` | `job` | Latest actionable failed background task attempt within the same tenant, user, kind and name; a new attempt supersedes it |
| `budget_warning` | `Info` | `budget` | A budget that warns is used up. One notice in its period; it goes when the period ends or the budget is changed or cleared |
| `org_alert` | `Info` | `org_alert` | An alert of an organization, for its owner, the members of its office and administrators: a question that waited on a person for a day, a first-pass rate that fell, a manager at its span limit, or a guard that tripped three times on one employee in seven days. It goes when the condition ends. See [ALERTS.md](ALERTS.md#alerts-of-an-organization) |
| `selection_blocked` | `Warning` | `mission` | A Pending mission whose latest Enforce-mode captain-selection decision has waited at least 15 minutes for a reason an operator must fix (account identity, capture configuration or failure, candidate limit, or a needed fallback permission). One item per mission; a new decision replaces it. Reserve, quota, cooldown and capacity waits are not listed |
| `turn_waiting` | `Warning` | `turn` | Another person's message to an executive that has waited at least 5 minutes because no captain may answer that person, or the login of the captain that would is signed out or turned off. For the tenant's admins (not the person who wrote it, who reads the same in the conversation). `EntityName` is the person, `EmployeeName` the executive, and `Href` is `/captains`. It goes when the message is answered |
| `card_changed` | `Warning` | `employee` | A [remote employee](REMOTE_EMPLOYEES.md) whose changed Agent Card waits for a person to accept it; the employee takes no work until then. Listed for its owner and administrators, and gone once the card is accepted |
| `stalled_captain` | `Warning` | `captain` | Captain in `Stalled` |
| `merge_failed` | `Critical` | `merge_entry` | Merge queue entry in `Failed` whose mission is not `Complete` (an entry without a mission is listed); the entry stays in the merge queue history |
| `deployment_approval` | `Warning` | `deployment` | Deployment pending approval |
| `deployment_failed` | `Critical` | `deployment` | Deployment `Failed` or `VerificationFailed` |
| `release_approval` | `Warning` | `release_approval` | [Version or withdrawal](PUBLISHING.md#the-release-pipeline) that waits for a person |
| `key_expiry` | `Info`, and `Warning` in the last three days, when expired, or when the registry refused it | `secret` | Key of an enabled registry, for tenant admins; `RegistryKey` holds its state. One item for each secret |
| `propagation_left` | `Warning` | `propagation` | Dependent updates with repositories left for a person, until `POST /api/v1/propagations/{id}/settle` |
| `proposal` | `Warning` | `proposal` | Pending proposal the caller may approve (`Href` is `/conversations/{conversationId}`, or `/missions/{id}` for one of a mission). `MissingKind` names the authority that would have allowed it. A proposal of `request_authority` asks for authority itself: its options are `approve_and_allow` (grant what it asks) and `deny`, with no plain `approve` |
| `dispute` | `Warning` | `dispute` | Dispute that reached a person, for the people who may decide it. `Dispute` holds both positions |
| `escalation` | `Info`, `Warning` when it blocks work or is `High`, `Critical` when it is `Critical` | `escalation` | Escalation that reached a person, for the people who may answer it. `Escalation` holds the question, the options and the recommendation |
| `question` | `Warning` | `conversation_question_set` | Open [questions of an executive](#questions-in-a-conversation), for those who may read the conversation. `QuestionSet` holds them, and `Href` is `/conversations/{conversationId}`. It has no options: answer in the conversation |
| `guard_freeze` | `Critical` | `freeze` | Freeze in force that a guard placed, for the people who may release it |
| `lineage_renewal` | `Critical` | `freeze` | Lineage that the guard on its age froze. Releasing it renews it |
| `model_alert` | `Warning` | `model_alert` | Open [model alert](#model-alerts) that nobody ignored, for the tenant's admins |
| `cli_permission` | `Warning` | `cli_permission_request` | Pending, unexpired [CLI permission request](#cli-permissions) the caller may see (`Href` is `/conversations/{conversationId}` for a request from the caller's own conversation, otherwise `/server?tab=cli-permissions&request={id}`) |

Operational items are scoped like other reads: a global admin sees everything, a tenant admin sees the tenant, and a
regular user sees only the items they own. A proposal is listed for the people who may approve it: the
executive's owner, the approvers of its office, tenant admins, and whoever asked for it, each only when their role covers the act. CLI permission
requests are visible to global admins, the tenant's tenant admins, and the owner of the conversation or mission; the owner can
decide only when `Permissions.AllowOwnerApproval` is on, otherwise `Detail` ends with "An admin must decide it."

Background task items are interventions, not approval requests. Successful/cancelled tasks and expected usage-capture discards stay out of Needs You. A newer attempt of the same `(TenantId, UserId, Kind, Name)` supersedes a failure, including while the retry is queued/running. A failed usage capture also goes when no captain is captured under its name any more (the name holds the runtime login), or when it failed with `HostUnavailable` and a later capture of the same tenant, host and runtime succeeded. Counts and pages are filtered in the database, not capped or collected into an unbounded history list. `Href` opens the existing usage, vessel-health, import or Events view; capture failures retain the runtime in the title and the host filter in their destination. This is a server policy, not a new Jobs API query option.

#### POST /api/v1/inbox/enumerate

One page of the needs-you inbox items (`TotalRecords` is the exact count). Each kind is read from its own source one page at a time (missions, merge entries, and deployments are paged and counted in the database under the caller's scope), and kinds follow a fixed urgency order: `review`, `landing_failed`, `merge_failed`, `deployment_failed`, `deployment_approval`, `proposal`, `cli_permission`, `release_approval`, `key_expiry`, `propagation_left`, `wake_attention`, `dispute`, `guard_freeze`, `escalation`, `lineage_renewal`, `failed`, `stalled_captain`, `selection_blocked`, `turn_waiting`, `card_changed`, `background_job_failed`, `model_alert`, `budget_warning`, `org_alert`, newest first within a kind. Paging comes from the JSON body (`EnumerationQuery`: `MaxResults` 1 to 1000, `Skip`, `ContinuationToken`, default 10) or the matching querystring parameters.

**Permission:** Authenticated (scoped as described above; this replaces the removed `GET /api/v1/inbox`)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`InboxItem`\> (`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`)

```json
{
  "Success": true,
  "MaxResults": 10,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Kind": "review",
      "Severity": "Warning",
      "Title": "Review: Add retry logic",
      "Detail": "Awaiting your review.",
      "EntityType": "mission",
      "EntityName": "Add retry logic",
      "EntityId": "msn_abc123",
      "Href": "/missions/msn_abc123"
    }
  ]
}
```

#### InboxItem fields

`Title` and `Detail` are English. `TitleKey` and `MessageKey` are their keys in the shared catalog
(`/dashboard/i18n/`), and `MessageParams` holds the values of both keys' `{{name}}` placeholders, so a client
words them in its own language. `MessageKey` is null when `Detail` is stored text, such as the recorded reason of a failed
mission. See `docs/LOCALIZATION.md`.

`Id` is what the routes below take, `Tier` is `Decision`, `Problem` or `Notice`, and `Options` names the answers the item takes.

`AskedBy` is the name of the employee that asks, `Recommendation` what it recommends and `Waits` what the item holds up
(`WaitsKey` is its key in the shared catalog); each is empty or null when unknown. Items of one kind from one lineage share
`GroupKey`, and `GroupAnswer` is true when one answer may go to all of them.

`EntityName` is the display name of the referenced entity (mission title, captain name, deployment environment, merge
target branch, or the proposal summary); use it instead of parsing `Title`. Deployment items also carry
`EnvironmentName` and `DeploymentTitle` (null for other kinds); their `Title` is the approval label
"Deploy to <environment>: <title>" ("Deploy to <environment>" without a title, "Deploy: <title>" without an
environment), which clients can rebuild and localize from those two fields.

`cli_permission` items also carry `CliPermission` (the [CliPermissionRequest](#clipermissionrequest): tool, input summary,
captain, vessel, mission or conversation, expiry, and the caller's `CanDecide` and `CanRemember`) and `ExpiresUtc` (the request
expiry); both are null for other kinds. Their `EntityName` is the tool name.

#### GET /api/v1/inbox/{id}

One item with its answers. **Permission:** Authenticated; `404` when the item is not the caller's.

**Response:** `InboxItemDetail`: `Id`, `Kind`, `Options[]` (`Name`, `PersonOnly`, `LendableKind`, `NeedsElevation`,
`NeedsConfirmation`) and, for a proposal, `Proposal` with `DiffText`, `Approvers` and `StandingAllow`. `StandingAllow` is the
authority that `approve_and_allow` would create: `EmployeeName`, `Kind`, `KindText`, `Scopes` as narrow as the act, `RevokeHref`
(where to take it back), and `ApprovedBefore` and `DeniedBefore` (how often this ask was answered). `WaitingPeerName` is the
name of the A2A peer whose task waits for the answer, or null.

#### POST /api/v1/inbox/{id}/answer

Answers an item. The routes a kind already has stay, and both call the same service.

| Field | Type | Description |
|---|---|---|
| `Option` | string | One of the item's options |
| `Reason` | string | Why. A proposal shows it to the employee, a review or a deployment keeps it as the comment |
| `SeenUtc` | string | When the person read the item. A review whose work changed since then answers `409` |
| `ArgumentsBasis` | string | For a proposal: its `ArgumentsBasis` as the person read it. A proposal whose tool or arguments changed since answers `409` with the code `ProposalChanged`; nothing runs and it still waits |
| `Choice` | string | What some options need, such as the action of a model alert |
| `Confirm` | boolean | `true` for `approve_and_allow`, after the person saw `StandingAllow` |
| `ExpiresUtc` | string | When an authority created by `approve_and_allow` ends |

An approval needs a signed-in person. `approve_and_allow` also needs an [elevation](#elevation) and `Confirm`. It creates the
authority and approves the act. An option the kind does not declare is refused. The options of each kind, and which a token
can be lent, are in [MCP_API.md](MCP_API.md#answer_inbox_item).

**Response:** `200` `InboxAnswer`; `400` unknown option or missing `Confirm`; `403` `PersonOnly`, `ElevationRequired`, or a role
that does not cover the act; `404`; `409` already answered, lapsed, `Stale`, or `ProposalChanged`.

#### POST /api/v1/inbox/{id}/snooze

Hides an item from the caller's own inbox. Body: `{ "Minutes": 1440 }`, 0 to 43200, where 0 shows it again.
**Response:** `200` `InboxSnooze` with `UntilUtc`.

#### POST /api/v1/inbox/dismiss

Takes notices (tier `Notice`) and failures (`background_job_failed`, `merge_failed`, `landing_failed`, `failed`,
`deployment_failed`) out of the caller's inbox. Body: `InboxDismissRequest` with `Ids` (at most 1000); leave it empty for all
notices. A failure goes only when it is named.

- A model alert is ignored, and any other notice is hidden from the caller for 30 days.
- A failure is hidden from the caller only. Nothing is deleted, cancelled or retried: the task, merge entry, mission,
  deployment, branch and dock and what others see do not change, and it is not listed with `Status` `Snoozed`.
- A dismissal covers the failure that was seen. A later failure of the same task is a new item; a mission that leaves
  `Failed` or `LandingFailed` loses its dismissals; a merge entry or deployment that is completed again later than the
  dismissal comes back. An unrelated update of the row brings nothing back.
- A `merge_failed` item that stands for a merge waiting for an unreachable remote, or for a release tag held back, is a live
  condition and stays in `Kept`. A failed merge held because a commit holds a secret value can be dismissed; the hold stays.
- A dismissal goes when its task, merge entry, mission or deployment is deleted.

No other item is ever dismissed: decisions and live conditions (`stalled_captain`, `selection_blocked`, `turn_waiting`,
`card_changed`, `propagation_left`) can only be snoozed.
**Response:** `200` `InboxDismissResult`: `Dismissed[]`, and `Kept[]` with the ids that cannot be dismissed, are gone, or are
not the caller's to see.

---

### Skills

Skills are Category B shared configuration entities (`scope`: `TenantWide` or `UserSpecific`). Reads return tenant-wide plus the caller's own user-specific skills; a regular user creates/edits/deletes only their own user-specific skills, and a tenant-wide skill requires a tenant admin.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap.

#### GET /api/v1/skills

One page of the skills visible to the caller (admins see all; tenant admins their tenant; others their tenant's
tenant-wide skills plus their own), ordered by name with ties broken by id. Visibility applies in the database before
counting, so `TotalRecords` is exact for the caller.

**Permission:** Authenticated

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `maxResults` | integer | Most records in the page |
| `skip` | integer | Records to pass over from the start (default 0) |
| `continuationToken` | string | Token of the last result, to read the next page; not with `skip` |
| `category` | string | Optional category filter |
| `search` | string | Optional name/description search |
| `active` | bool | Optional active-state filter |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`Skill`\>

#### POST /api/v1/skills/enumerate

Paginated enumeration of skills. Query-string parameters override body values.

**Permission:** Authenticated

**Request Body:** `SkillQuery` (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`Skill`\>

#### POST /api/v1/skills

Create a skill. A regular user may create only user-specific skills; the requested scope is coerced accordingly.

**Permission:** Authenticated

**Request Body:** `Skill`

- Response: `201 Created` - `Skill`
- Errors: `400 Bad Request` when `Name` is missing

#### GET /api/v1/skills/{id}

Get a single skill by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Skill ID (`skl_` prefix) |

- Response: `200 OK` - `Skill`
- Errors: `404 Not Found`

#### PUT /api/v1/skills/{id}

Update a skill. Only tenant/global admins may change an existing skill's ownership scope.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Skill ID (`skl_` prefix) |

**Request Body:** `Skill`

- Response: `200 OK` - `Skill`
- Errors: `404 Not Found`; `403 Forbidden` when modifying a skill the caller does not own

#### DELETE /api/v1/skills/{id}

Delete a skill.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Skill ID (`skl_` prefix) |

- Response: `204 No Content`
- Errors: `404 Not Found`; `403 Forbidden` when deleting a skill the caller does not own

---

### Project Profiles

Project profiles are Category B shared configuration entities that bundle a project's pipeline, workflow profile, employee overrides, and skills. Ownership is expressed via `ownershipScope` (`TenantWide` or `UserSpecific`), while `scope` carries the application scope (`Global`, `Fleet`, or `Vessel`). Reads return tenant-wide plus the caller's own user-specific profiles.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap. `EmployeeOverrides` and `Skills` hold at most 256 entries each (`CollectionLimits.MaxConfigItems`): create, update and
validate reject more with `400 Bad Request`, `Data.Code` `CollectionLimitExceeded` (`Field`, `Limit`, `Actual`).

#### GET /api/v1/project-profiles

List project profiles scoped to the authenticated tenant.

**Permission:** Authenticated

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `maxResults` | integer | Most records in the page |
| `skip` | integer | Records to pass over from the start (default 0) |
| `continuationToken` | string | Token of the last result, to read the next page; not with `skip` |
| `scope` | string | Optional scope filter (`Global`, `Fleet`, `Vessel`) |
| `fleetId` | string | Optional fleet filter |
| `vesselId` | string | Optional vessel filter |
| `search` | string | Optional name/description search |
| `active` | bool | Optional active-state filter |

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`ProjectProfile`\>

#### POST /api/v1/project-profiles/enumerate

Paginated enumeration of project profiles. Query-string parameters override body values.

**Permission:** Authenticated

**Request Body:** `ProjectProfileQuery` (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<`ProjectProfile`\>

#### POST /api/v1/project-profiles/validate

Validate a project-profile definition (scope consistency, referenced entities, employee overrides) without saving it.

**Permission:** Authenticated

**Request Body:** `ProjectProfile`

**Response:** `200 OK` - `ProjectProfileValidationResult`

#### GET /api/v1/project-profiles/resolve/vessels/{vesselId}

Resolve the best matching active project profile for a vessel using vessel, then fleet, then global precedence.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `vesselId` | Vessel ID (`vsl_` prefix) |

**Query Parameters:**
| Parameter | Type | Description |
|---|---|---|
| `projectProfileId` | string | Optional explicit project-profile override |

- Response: `200 OK` - `ProjectProfileResolutionResult`
- Errors: `404 Not Found` when the vessel is not found or no profile can be resolved

#### GET /api/v1/project-profiles/{id}/employee-preview/{employee}

Return the base and effective (override-applied) employee prompt so the dashboard can render a live diff.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Project profile ID (`ppf_` prefix) |
| `employee` | Employee name (e.g. `Principal Architect`, `Software Engineer`, `QA Engineer`) |

- Response: `200 OK` - `EmployeePromptPreview`
- Errors: `404 Not Found`

#### POST /api/v1/project-profiles

Create a project profile. A regular user may create only user-specific profiles; the requested ownership scope is coerced accordingly.

**Permission:** Authenticated

**Request Body:** `ProjectProfile`

- Response: `201 Created` - `ProjectProfile`
- Errors: `400 Bad Request` when validation fails

#### GET /api/v1/project-profiles/{id}

Get a single project profile by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Project profile ID (`ppf_` prefix) |

- Response: `200 OK` - `ProjectProfile`
- Errors: `404 Not Found`

#### PUT /api/v1/project-profiles/{id}

Update a project profile. Only tenant/global admins may change the ownership scope.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Project profile ID (`ppf_` prefix) |

**Request Body:** `ProjectProfile`

- Response: `200 OK` - `ProjectProfile`
- Errors: `404 Not Found`; `403 Forbidden` when modifying a profile the caller does not own; `400 Bad Request` when validation fails

#### DELETE /api/v1/project-profiles/{id}

Delete a project profile.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Project profile ID (`ppf_` prefix) |

- Response: `204 No Content`
- Errors: `404 Not Found`; `403 Forbidden` when deleting a profile the caller does not own

---

### Playbooks

Playbooks are tenant-scoped markdown documents that can be attached to voyages or standalone missions. Each selection carries its own delivery mode so the model receives either the full content inline or a file path it should read.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap.

#### GET /api/v1/playbooks

List playbooks with pagination.

**Permission:** Authenticated

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Playbook](#playbook)\>

#### POST /api/v1/playbooks/enumerate

Paginated enumeration of playbooks with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[Playbook](#playbook)\>

#### POST /api/v1/playbooks

Create a playbook.

**Permission:** TenantAdmin

**Request Body:** [Playbook](#playbook). `FileName` must end with `.md` (default `PLAYBOOK.md`) and `Content` must not be empty.

**Response:** `201 Created` - [Playbook](#playbook). `409 Conflict` when a playbook with that file name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Playbook`, `Field` `FileName`).

#### GET /api/v1/playbooks/{id}

Return a single playbook by ID.

**Permission:** Authenticated

**Response:** `200 OK` - [Playbook](#playbook)

#### PUT /api/v1/playbooks/{id}

Update a playbook's file name, description, content, or active state.

**Permission:** TenantAdmin

**Request Body:** [Playbook](#playbook)

**Response:** `200 OK` - [Playbook](#playbook). `404` when not found, `409` when the new file name is taken (`Data.Code` `DuplicateEntity`, `Data.Field` `FileName`).

#### DELETE /api/v1/playbooks/{id}

Delete a playbook. Existing mission snapshots remain immutable.

**Permission:** TenantAdmin

**Response:** `200 OK` - `{ "Status": "deleted", "PlaybookId": "pbk_..." }`. `404` when not found.

---

### Prompt Templates

Prompt templates define the instruction text used when generating captain mission briefs. Armada ships with built-in templates that can be customized. Custom templates can also be created per tenant.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap.

The built-in **`executive.system`** template (category `executive`; `ask.system` before 2.0.0) is what every executive reads at the start of a turn, before its own instructions, its organization and the conversation. It is seeded automatically on first run and is editable exactly like any other template - through **Configuration > Prompts** in the dashboard, through these REST endpoints (`GET`/`PUT /api/v1/prompt-templates/executive.system`, `POST /api/v1/prompt-templates/executive.system/reset`), or through the MCP tools (`get_prompt_template`, `update_prompt_template`, `reset_prompt_template` with `name = "executive.system"`).

#### GET /api/v1/prompt-templates

List all prompt templates with pagination.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<PromptTemplate\>

```bash
curl http://localhost:7890/api/v1/prompt-templates
```

---

#### POST /api/v1/prompt-templates/enumerate

Paginated enumeration of prompt templates with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<PromptTemplate\>

```bash
curl -X POST http://localhost:7890/api/v1/prompt-templates/enumerate \
  -H "Content-Type: application/json" \
  -d '{"MaxResults": 10}'
```

---

#### POST /api/v1/prompt-templates

Create a prompt template.

**Permission:** Authenticated

**Request Body:**

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Unique template name |
| `Category` | string | yes | Template category such as `employee`, `mission`, or `structure` |
| `Content` | string | yes | Template content text |
| `Description` | string | no | Template description |
| `Active` | bool | no | Whether the template is active |

**Response:** `201 Created` - PromptTemplate
**Error:** `409 Conflict` - A prompt template with that name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `PromptTemplate`, `Field` `Name`)

```bash
curl -X POST http://localhost:7890/api/v1/prompt-templates \
  -H "Content-Type: application/json" \
  -d '{"Name": "employee.product_manager.copy", "Category": "employee", "Content": "You are...", "Description": "Derived employee template"}'
```

---

#### GET /api/v1/prompt-templates/{name}

Get a prompt template by name.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Template name |

**Response:** `200 OK` - PromptTemplate
**Error:** `404` - Template not found

```bash
curl http://localhost:7890/api/v1/prompt-templates/employee.worker
```

---

#### PUT /api/v1/prompt-templates/{name}

Update a prompt template's content. Built-in templates can be customized by updating their content.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Template name |

**Request Body:**

| Field | Type | Required | Description |
|---|---|---|---|
| `Content` | string | yes | Template content text |
| `Description` | string | no | Template description |

**Response:** `200 OK` - PromptTemplate
**Error:** `404` - Template not found

```bash
curl -X PUT http://localhost:7890/api/v1/prompt-templates/employee.worker \
  -H "Content-Type: application/json" \
  -d '{"Content": "You are a captain. Follow these instructions...", "Description": "Custom default template"}'
```

---

#### POST /api/v1/prompt-templates/{name}/reset

Reset a prompt template to its built-in default content. Only applicable to built-in templates that have been customized.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Template name |

**Response:** `200 OK` - PromptTemplate
**Error:** `404` - Template not found

```bash
curl -X POST http://localhost:7890/api/v1/prompt-templates/employee.worker/reset
```

---

### Findings

A finding (`fnd_` prefix, 2.0.0) says that something is wrong with a piece of work and is addressed to whoever made it: a
change, a plan, a specification, instructions, a report or a release (`SubjectKind`). Reviews file the findings of their
verdict, and an employee files one with the MCP tool `file_finding`. Whoever it is addressed to must answer it, and its
author checks the answer.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/findings/enumerate` | One page, newest first. `FindingEnumerateRequest` |
| GET | `/api/v1/findings/{id}` | A `FindingDetail`: the finding and its history, oldest step first, at most 200 steps |
| POST | `/api/v1/findings/{id}/dispose` | Answer it. `FindingDisposeRequest` |
| POST | `/api/v1/findings/{id}/verify` | Agree with the answer, which closes it. `FindingVerifyRequest` |
| POST | `/api/v1/findings/{id}/reopen` | Disagree with the answer. `FindingVerifyRequest` with `Evidence` |

| `State` | Meaning |
|---|---|
| `Open` | Nobody has answered it |
| `Answered` | It has an answer that its author has not checked |
| `Reopened` | The author found that the answer does not hold |
| `Disputed` | The author does not accept a rejection, or the deferral of a blocking finding; a manager decides |
| `Closed` | Settled |

**Answers (`Disposition`):** `Fixed` needs `CommitHash` for a change. `Rejected`, `Deferred` and `Duplicate` need `Reason`,
and `Duplicate` also needs `DuplicateOfFindingId`. `Deferred` names the backlog objective that holds it in `ObjectiveId`;
without one, an objective is created.

```bash
curl -X POST http://localhost:7890/api/v1/findings/fnd_abc123/dispose \
  -H "X-Api-Key: your-key" -H "Content-Type: application/json" \
  -d '{"Disposition": "Fixed", "CommitHash": "4f2c9d1"}'
```

**Enumerate filters:** `Status` (the state), `SubjectKind`, `Severity`, `Disposition`, `EmployeeId` (its author or its
addressee), `LineageId`, `VoyageId`, `MissionId`, `VesselId`, `UnsettledOnly`, the dates and the order.

A person sees the findings of work that runs for them, and an admin those of the tenant. Any other answers `404`. An
employee's run may answer only a finding addressed to it and check only a finding it raised; a person may do either for
work they may manage. A step that the state does not allow answers `409`.

A blocking finding about a plan holds the slices that build on it (blocker `AwaitingAmendment`) until the planner's
amendment run has answered it with `armada_amend_plan` or `dispose_finding`. A plan is amended at most twice; the next
blocking finding about it goes to a manager. See [FEEDBACK.md](FEEDBACK.md).

---

### Freezes

A freeze (`frz_` prefix, 2.0.0) holds work until a person releases it. It is stored, so it holds across a restart. It takes
the place of `POST /api/v1/captains/stop-all`, which 2.0.0 removed. How to use one is in [FREEZES.md](FREEZES.md), and the guards that place them
are in [GUARDS.md](GUARDS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/freezes` | Place a freeze. `FreezeRequest`; `201` with a `FreezeDetail` |
| POST | `/api/v1/freezes/preview` | What it would hold and stop. `FreezeRequest`; `200` with a `FreezePreview`. Changes nothing |
| POST | `/api/v1/freezes/enumerate` | One page. `FreezeEnumerateRequest`; an active freeze carries `HeldCount`, `RunningCount` and `MayRelease` (whether the caller may release it) |
| GET | `/api/v1/freezes/{id}` | The freeze with the work it holds (`FreezeDetail`) |
| POST | `/api/v1/freezes/{id}/release` | Release it. Optional `FreezeReleaseRequest`; `200` with the `Freeze` |

**`FreezeRequest`:**

| Field | Description |
|---|---|
| `Scope` | `Employee`, `Subtree` (an employee with everyone below it), `Lineage` (everything under the same root), `Tenant` or `Server` |
| `ScopeId` | The employee or lineage. None for `Tenant` and `Server` |
| `TenantId` | Another tenant, with scope `Tenant`. Global admins only |
| `Reason` | Required, except for a preview. Everyone the freeze holds sees it |
| `Cancel` | `true` also stops what runs now |

**`FreezeReleaseRequest`:**

| Field | Description |
|---|---|
| `Reason` | Why, shown with the freeze |
| `Action` | `Release` (the default) or `CloseLineage`, which cancels the work left in a lineage that a guard froze and closes it |
| `Limit` | For a lineage that a guard froze: the new limit for that lineage only. `400` with the lowest that works when it is too low |

What a freeze does to the work in its scope:

| Work | While frozen |
|---|---|
| Queued mission, also one created later | Waits with the assignment blocker `Frozen`, and starts after the release |
| Running mission | Finishes, and its landing waits for the release. With `Cancel` it ends `Cancelled`, with what it did kept on its branch. It does not start again by itself |
| Check run, fleet action run, battery run | A new one is refused with `409` `Frozen`. One that runs finishes, or stops with `Cancel` |
| Dispatch by a run (a captain's own token) | Refused with `409` `Frozen`. A person's dispatch is accepted and waits |

`FreezeDetail.Work` has `HeldCount`, `RunningCount` and the items themselves. `FreezeDetail.Failures` names work that did
not confirm its stop: it stays as it is, and Armada tries again on each health check while the freeze is active. Placing the
same freeze twice returns the one that is there.

**Who may place one:** a person who belongs to an executive's office (its owner or a member) that executive and any employee,
subtree or lineage under it; a person the lineages of their own direct dispatches; a tenant admin anything in the tenant; and
an employee's run the employees below it. Scope `Server` takes a global admin. **Who may release one:** the approver set of
the frozen scope: the owner of its executive, the members of the office who may approve, and the tenant admins; for a lineage
of a direct dispatch, the people it runs for. Scope `Tenant` takes a tenant admin and scope `Server` a global admin. Anyone
else gets `403` with a message that names the executive whose approvers may. No run releases a freeze (`403` `PersonOnly`),
and one that a guard placed takes a signed-in session (`403` `PersonOnly` for every token).

**Enumerate filters** (body, or the query string in camel case, which wins): `Status` (`Active`, `Released`), `Scope`,
`ScopeId`, `PlacedBy` (`Person`, `Manager`, `Guard`), the dates and the order. A tenant sees its own freezes and those of the
server.

Refusals put a `HoldErrorDetail` in `Data`: `Code` (`Frozen`, `GuardTripped` or `PersonOnly`), and `FreezeId`, or `Guard`
with its `Limit` and `Used`. `ReleaseBlocked` adds `Condition`, the [release condition](PUBLISHING.md) that does not hold.

---

### Guards

A guard counts what agents cause and stops what passes a limit (2.0.0). The guards, their limits and which limit applies are in
[GUARDS.md](GUARDS.md).

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/guards` | `GuardTable`: `Server` (the limits of the server), `Set` (what was set in the tenant) and `StricterOnly` |
| PUT | `/api/v1/guards` | Set a limit. `GuardSetRequest`; `200` with the `GuardLimit`. Takes a signed-in person |
| DELETE | `/api/v1/guards/{setting}` | Remove a set limit, with `?employeeId=` for a team's; `200` with the `GuardLimitInForce` that applies now, `404` when none was set. Takes a signed-in person |
| GET | `/api/v1/guards/effective` | `GuardsInForce`: the limits that apply, where each comes from, what is used and what the guard does. `?guard=`, `?employeeId=` (ID or name) and `?lineageId=` narrow it |
| POST | `/api/v1/guards/events/enumerate` | One page of trips, newest first. `GuardEventEnumerateRequest` (`Guard`, `EmployeeId`, `LineageId`, `RootLineageId`, `FreezeId`) |

**`GuardSetRequest`:**

| Field | Description |
|---|---|
| `Setting` | Required. The name of the limit, for example `lineageWork` |
| `Limit` | The new limit, at least 1. Left out, the limit stays and only `Enabled` changes |
| `Enabled` | `false` switches the guard off. Not for a team |
| `EmployeeId` | An executive, for its team. None for the tenant |

Every token is refused with `403` `PersonOnly` on the two changes, and a session that gave no password lately with
`ElevationRequired`. A team's limit, and on a hosted server a tenant's, may only
be stricter than the one above it; anything looser answers `400`.

```bash
curl "http://localhost:7890/api/v1/guards/effective?guard=LineageWork&lineageId=lin_abc123"
```

```json
{
  "LineageId": "lin_abc123",
  "Guards": [
    {
      "Guard": "LineageWork",
      "Action": "FreezeLineage",
      "Limits": [ { "Setting": "lineageWork", "Enabled": true, "Limit": 200, "Source": "Server", "Used": 41 } ]
    }
  ]
}
```

**`GuardEvent`:** `Guard`, `Action`, `Limit`, `Used`, `Detail`, the lineage and its root, `EmployeeId`, `OtherEmployeeId` and
`Subject` for a pair of employees, `FreezeId` when it froze something, and `Chain`: the lineages from the root to the one that
tripped, then the newest turns and missions in it, at most 25.

---

### Hiring

A person, or an employee with `Hire` authority, adds an employee from a template or a definition (2.0.0). The rules,
guards and hire requests are in [HIRING.md](HIRING.md). REST callers are people; an employee hires through the MCP tool
`hire_employee`.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/employees/hire` | Hire. `HireRequest`; `201` with a `HireResult` (`Outcome` `Hired`), or `202` when it became a hire request (`Requested`, with `HireRequestId`) |
| POST | `/api/v1/employees/hire/preview` | What the hire would do. `HireRequest`; `200` with a `HirePreview` (the employee, `Authority` asked and granted, `Guards`, `Outcome`). Changes nothing |
| POST | `/api/v1/hire-requests/enumerate` | One page of the hire requests the caller may decide on. `HireRequestEnumerateRequest` (`EmployeeId`, `Status`) |
| GET | `/api/v1/hire-requests/{id}` | One hire request (`HireRequestRecord`) |
| POST | `/api/v1/hire-requests/{id}/approve` | Approve. Optional `HireRequestAnswer`: `Hire` replaces the hire asked for, `Reason`, `ArgumentsBasis` (the request's, as read before any edit; `409` `ProposalChanged` when it asks for another hire now, and nothing is stored) |
| POST | `/api/v1/hire-requests/{id}/deny` | Deny. Optional `HireRequestAnswer` (`Reason`) |

**`HireRequest`:** `Name` (required), `TemplateId` (id or name), `Title`, `Description`, `Duties` (default: the
template's), `Instructions`, `PromptTemplateName`, `ParentEmployeeId` (the manager), `DefaultCaptainId`,
`CaptainPriorities`, `Authority` (a list of `AuthorityGrantRequest`) and `Reason`. A guard that refuses answers `409` with
`Data.Code` `GuardTripped`.

---

### Employee templates

A template (`etp_` prefix, 2.0.0) is a job description an employee is hired from. Reads are for everyone in the tenant;
writes for a tenant admin. The built-in templates (`etp_builtin_<duty>`) come first in every list and cannot be changed.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/employee-templates` | Store a template. `EmployeeTemplateRequest`; `201` with the `EmployeeTemplate` |
| POST | `/api/v1/employee-templates/enumerate` | One page. `EmployeeTemplateEnumerateRequest` (`Source`, `Duty`, dates, order) |
| GET | `/api/v1/employee-templates/{id}` | One template, by id or name |
| PUT | `/api/v1/employee-templates/{id}` | Change it. `EmployeeTemplateRequest`, fields left null are kept |
| DELETE | `/api/v1/employee-templates/{id}` | Remove it. Employees hired from it keep what they were given |
| POST | `/api/v1/employee-templates/import` | Add one from a role file (`Markdown`) or the library (`LibraryName`); `Name` renames it |
| GET | `/api/v1/employee-templates/library` | The library of 31 roles, in hiring order (`EmployeeTemplateLibraryEntry`, `Added` when the tenant has it) |
| POST | `/api/v1/employee-templates/library/enumerate` | The same, as a POST list |
| GET | `/api/v1/employee-templates/library/{name}` | One role with its whole file (`Markdown`) |

A role file that cannot be read answers `400` with the line at fault.

---

### Budgets

A budget (`bdg_` prefix, 2.0.0) is a limit a person set on what an employee, a subtree, a root lineage or the tenant uses in a
period. There is none by default. See [BUDGETS.md](BUDGETS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/budgets` | Set one. `BudgetRequest`; `201` with a new `Budget`, or `200` when one with the same scope, measure, login, period and action got the new limit |
| POST | `/api/v1/budgets/enumerate` | One page, newest first. `BudgetEnumerateRequest` (`Scope`, `ScopeId`, `Measure`, dates, order) |
| GET | `/api/v1/budgets/{id}` | One budget |
| DELETE | `/api/v1/budgets/{id}` | Clear it; `200` with the `Budget`. A freeze it placed stays |

**`BudgetRequest`:**

| Field | Description |
|---|---|
| `Scope` | `Employee`, `Subtree`, `Lineage` (stored on the root) or `Tenant` |
| `ScopeId` | The employee or lineage. None for `Tenant` |
| `Measure` | `Tokens`, `Cost` (US dollars) or `Allowance` (percent of a login's window) |
| `LoginId` | The runtime login, with `Allowance` only |
| `Period` | `Day`, `Week`, `Month` or `Total` (UTC). With `Allowance`: `FiveHours` or `Week` |
| `Limit` | Whole tokens, dollars from 0.01, or percent from 1 to 100 |
| `Action` | `Warn` or `Freeze` |
| `Reason` | Optional, at most 500 characters |

Every answer carries `Status`: `Used` (null while it cannot be measured), `Limit` (higher than the budget's own after a release
of its freeze), `Estimated`, `Note`, the period, `Reached`, and `FreezeId` while its freeze is active. Setting and clearing
answer `403` `PersonOnly` to any token. A budget you may not see is `404`.

---

### Lineages

A lineage (`lin_` prefix, 2.0.0) is everything one piece of work caused. A person's dispatch opens one, and missions and
voyages carry its id in `LineageId` with `Hop` (how often agents handed the work on) and `LineageDepth`. What a run
dispatches joins the run's lineage, one hop further. It may add missions only to voyages of its own lineage, and it cannot move
a mission to another voyage or vessel. Work for one objective shares the objective's lineage. Armada sets these
fields; a value that a client sends is ignored.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/lineages/enumerate` | One page. `LineageEnumerateRequest` |
| GET | `/api/v1/lineages/{id}` | A `LineageDetail`: the lineage, totals of its root, its missions, the lineages it caused, the freeze that holds it and its guard events |
| GET | `/api/v1/lineages/{id}/summary` | The lineage in numbers ([Insights](#insights)) |
| GET | `/api/v1/lineages/{id}/timeline` | What happened in it, oldest first, one page |
| POST | `/api/v1/lineages/{id}/timeline/enumerate` | The same, with paging in the body |
| GET | `/api/v1/lineages/{id}/retrospective` | What it took (`LineageRetrospective`). Stored when it closes; while it is open it is counted now, with `Final` false |
| POST | `/api/v1/lineages/{id}/close` | Close it. `409` while work in it is left |

A person sees the lineages that run for them, and an admin those of the tenant. Any other answers `404`. A lineage closes by
itself once its work is finished and nothing new came for a while, and more work opens it again. `State` is `Open`, `Frozen`
or `Closed`.

**Enumerate filters:** `Status` (the state), `RootKind` (`Person`, `Objective`, `Schedule`, `Trigger`, `Peer`, `Release`),
`RootReference`, `RootEmployeeId`, `RootLineageId`, `CausedByLineageId`, the dates and the order.

---

### Insights

How the organization does (2.0.0). What the values mean, how to read an interval and who sees what is in
[INSIGHTS.md](INSIGHTS.md).

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/insights/{view}` | An `InsightsReport`. `{view}` is `attention`, `organization`, `people`, `feedback`, `escalations`, `guards`, `wakes`, `a2a`, `publishing`, `capacity`, `cost` |
| GET | `/api/v1/insights/{view}/export` | The same as a file. `format` is `csv` (default) or `json` |
| GET | `/api/v1/insights/definitions` | Every value: name, definition, numerator, denominator, kind, unit and filters |
| GET | `/api/v1/insights/status` | `InsightsRollupStatus`: the time zone, and how far each rollup table is behind |
| POST | `/api/v1/insights/rollup` | Count `From` to `To` again. Tenant administrators |
| PUT | `/api/v1/insights/time-zone` | Set `TimeZone`, an IANA name. Tenant administrators |
| GET | `/api/v1/employees/{id}/revisions/{number}/effect` | A `RevisionEffect`: the work under a revision against the work under the last one before it, or under `against` |
| GET | `/api/v1/lineages/{id}/summary` | A `LineageSummary` |
| GET | `/api/v1/lineages/{id}/timeline` | One page of `LineageTimelineEntry`, oldest first |
| POST | `/api/v1/lineages/{id}/timeline/enumerate` | The same, with paging in the body |

**Query of a view:** `range` (`7d`, `12w`; default `7d`) or `from` and `to` (`yyyy-MM-dd`, both included, in the tenant's time zone),
`bucket` (`day`, `week`, `month`), `executiveId` (`direct` is the work with no executive), `subtreeId`, `employeeId`, `duty`,
`captainId`, `loginId`, `vesselId`, `table` (only this table), `limit` (rows per table, at most 500) and `viewerTimeZone` (for the
hours of the heatmap).

A report has `Values` (the headline by definition id), `Comparisons` with the range of the same length before, `Tables` and
`Notes`. Each `InsightValue` has `Value`, `Numerator`, `Denominator`, `Lower`, `Upper`, `P90`, `Unit`, `Withheld`, `Estimated`,
`Unavailable`, `UnavailableReason` and `Text`. With `Withheld` or `Unavailable` there is no `Value`: show `Text`, and draw nothing.
A table's `Dropped` says how many rows `limit` left out.

A range that is not valid is `400`. A filter that names something outside the caller's scope is `404`.

---

### Escalations and disputes

Questions employees could not settle, and findings two employees disagree about (2.0.0). Raising an escalation is an
employee's act, so it has no route. See [ESCALATIONS.md](ESCALATIONS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/escalations/enumerate` | One page, newest first. `EscalationEnumerateRequest` |
| GET | `/api/v1/escalations/{id}` | An `EscalationDetail`: the escalation and its steps, oldest first |
| POST | `/api/v1/escalations/{id}/answer` | `EscalationAnswerRequest`: `Option` (from 1), `Answer`, or both |
| POST | `/api/v1/escalations/{id}/pass-up` | `EscalationPassUpRequest`: `Reason` is required. An employee's run only |
| POST | `/api/v1/disputes/enumerate` | One page, newest first. `DisputeEnumerateRequest` |
| GET | `/api/v1/disputes/{id}` | The dispute with both positions. The id is the finding's |
| POST | `/api/v1/disputes/{id}/decide` | `DisputeDecisionRequest`: `Decision` (`Uphold`, `Overrule`, `AmendPlan`, `AmendSpecification`, `Escalate`) and `Reason`, both required |

`403` with `PersonOnly` is a run or a token answering for a person. `409` is one that has ended, with the code
`DisputeDecided` for a decided dispute. One the caller may not see answers `404`.

---

### Agent tasks

A task (`tsk_` prefix, 2.0.0) is one piece of work a manager assigned to a direct report with the MCP tool `assign_work`, or
a question a person or another agent asked an employee. See [AGENT_TASKS.md](AGENT_TASKS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/agent-tasks` | A person asks an employee. `AgentTaskCreateRequest` (`Employee`, `Text`, `Title`); answers `201` with the task. `409` with `RemoteUnavailable` when a remote employee's agent takes no work now |
| POST | `/api/v1/agent-tasks/enumerate` | One page, newest first. `AgentTaskEnumerateRequest` |
| GET | `/api/v1/agent-tasks/{id}` | An `AgentTaskDetail`: the task and its history, oldest step first, at most 200 steps |
| POST | `/api/v1/agent-tasks/{id}/cancel` | Cancels a task that has not ended, with its voyage or at its remote agent |

`State` uses the names of A2A: `Submitted`, `Working`, `InputRequired`, `AuthRequired`, `Completed`, `Failed`, `Canceled`,
`Rejected`. `Kind` is `Objective`, `Voyage`, `Mission`, `Question` or `Consult`. A person sees the tasks they asked for or that run for
them, and an admin those of the tenant. Any other answers `404`.

**Enumerate filters:** `Status` (the state), `Kind`, `EmployeeId` (the employee that assigned or was assigned it),
`LineageId`, `VoyageId`, `MissionId`, `ObjectiveId`, the dates and the order.

### Inboxes, desks and reports

Added in 2.0.0. See [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/employees/{id}/inbox/enumerate` | One page of an employee's inbox, newest first. Filters `State`, `Kind`, `Urgency` |
| GET | `/api/v1/employees/{id}/desk` | The desk of an executive or manager, rebuilt from records when stale |
| POST | `/api/v1/reports/enumerate` | One page of the reports the caller may read. Filters `Kind`, `Health`, `EmployeeId`, `BelowEmployeeId`, the dates |
| GET | `/api/v1/reports/{id}` | One report or brief |

`{id}` of an employee takes an id or a name. An employee or report the caller may not read answers `404`. The
`report.filed` WebSocket event carries `id`, `employeeId`, `kind`, `health` and `audience`.

### Notification endpoints and delivery preferences

Added in 2.0.0. See [NOTIFICATIONS.md](NOTIFICATIONS.md).

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/v1/notification-endpoints/events` | The events an endpoint subscribes to |
| POST | `/api/v1/notification-endpoints` | Create an endpoint; `201` with the endpoint and its signing secret, once |
| POST | `/api/v1/notification-endpoints/enumerate` | One page of the tenant's endpoints, without secrets |
| GET, PUT, DELETE | `/api/v1/notification-endpoints/{id}` | Read, change (`RotateSecret` returns a new signing secret) or delete one |
| POST | `/api/v1/notification-endpoints/{id}/test` | Send one signed test event now |
| POST | `/api/v1/notification-endpoints/{id}/deliveries/enumerate` | The delivery log, newest first. Filters `Status` (the state), `EventName` |
| GET, PUT | `/api/v1/inbox/preferences` | The caller's delivery preferences: a mode per tier and per kind, and quiet hours |

The endpoint routes are for tenant admins; a run token is refused. An address that the outbound address policy refuses
answers `400`.

---

### Standing orders and wakes

A standing order (`sor_` prefix, 2.0.0) is a duty an employee keeps on Armada's schedule; each time it comes due Armada
wakes the employee (`wak_` prefix). See [STANDING_ORDERS.md](STANDING_ORDERS.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/standing-orders` | Set an order. `StandingOrderRequest`; answers `201` with the order. Takes `Idempotency-Key` |
| POST | `/api/v1/standing-orders/enumerate` | One page. `StandingOrderEnumerateRequest` |
| GET | `/api/v1/standing-orders/{id}` | A `StandingOrderDetail`: the order, its bounds, its open wake and its last five wakes |
| PUT | `/api/v1/standing-orders/{id}` | Change it; fields left out keep their values. Writes a revision |
| POST | `/api/v1/standing-orders/{id}/pause` | Pause it. `{ "Reason": "..." }` |
| POST | `/api/v1/standing-orders/{id}/resume` | Resume it at its minimum interval, or activate a draft |
| POST | `/api/v1/standing-orders/{id}/wake` | Wake it now; answers `201` with the wake. Does not move its schedule. `409` while a wake of it runs |
| POST | `/api/v1/standing-orders/{id}/revisions/enumerate` | Its revisions, newest first |
| POST | `/api/v1/wakes/enumerate` | One page of wakes. `WakeEnumerateRequest` |
| GET | `/api/v1/wakes/{id}` | One wake |
| POST | `/api/v1/wakes` | Wake an employee once. `ScheduleWakeRequest`: `EmployeeId`, `Note`, and either `AfterMinutes` or `AtUtc`; `201` with the `Waiting` wake. `WakeTimeOutOfBounds` answers `400`, `WakeLimitReached` `409`. Takes `Idempotency-Key` |
| POST | `/api/v1/wakes/{id}/cancel` | Cancel a one-time wake that still waits. `409` once it has started |
| GET | `/api/v1/employees/{id}/next-wake` | A `NextWake`: when the employee wakes next and why, or what could wake it and does not |

A `Dispatch` order takes `Pipeline`, or `WorkEmployee` (name or id), `WorkDuty` or both, to say who does the work. Both kinds in one
request answer `400`. The answer has them in `Definition.WorkEmployeeId` and `Definition.WorkDuty`. See
[STANDING_ORDERS.md](STANDING_ORDERS.md#who-does-the-work).

A person sees the orders of the employees they can see. A schedule out of bounds answers `400` with `Code`
`ScheduleOutOfBounds` or `CronNeverFires`.

**Enumerate filters:** orders take `Status` (the state), `EmployeeId`, `Action`; wakes take `StandingOrderId`,
`EmployeeId`, `Status` (the state), `Outcome`, `Source`, `LineageId`; both take the dates and the order.

---

### Consults and messages

A consult (`cns_` prefix, 2.0.0) is a question one employee asked another with the MCP tool `consult_employee`, so these
routes only read it. A message (`emg_` prefix) belongs to a thread (`mth_` prefix), and people send them too. See
[CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/consults/enumerate` | One page, newest first. `ConsultEnumerateRequest` |
| GET | `/api/v1/consults/{id}` | A `Consult` with its question and answer |
| POST | `/api/v1/messages` | Sends a message, or answers a thread. `MessageSendRequest`; `201` with the `AgentMessage`. Takes an `Idempotency-Key` |
| POST | `/api/v1/messages/enumerate` | One page, newest first. `AgentMessageEnumerateRequest` |
| POST | `/api/v1/message-threads/enumerate` | One page, newest first. `MessageThreadEnumerateRequest` |
| GET | `/api/v1/message-threads/{id}` | A `MessageThreadDetail`: the thread and its messages, oldest first, at most the latest 200 |

```json
{ "To": ["VP Engineering"], "Subject": "Release", "Body": "Hold the release until Friday.", "Urgency": "Urgent" }
```

`To` takes ids, names and handles, and may be left out with a `MessageThreadId` to reach everybody else in the thread. Sending
answers `400` for a missing body or recipient, `404` for an employee or a thread the caller cannot see, and `409` with the
code `Frozen`, `ThreadClosed` or `GuardTripped`. The state filter of consults takes `Queued`, `Running`, `Answered`,
`Unanswered`, `Failed` and `Cancelled`; that of threads takes `Open` and `Closed`. `EmployeeId` matches either side.

---

### Peers, remote employees and employee tools

2.0.0. See [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md).

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/a2a/peers` | Register a peer (`A2APeerRequest`). A person's act, tenant admin. Answers `A2APeerRegistration`: the peer and its credential, shown once |
| POST | `/api/v1/a2a/peers/enumerate` | One page of `A2APeer`. Filters: `State`, the dates and the order |
| GET | `/api/v1/a2a/peers/{id}` | One `A2APeer` |
| PUT | `/api/v1/a2a/peers/{id}` | Change its scope, rates or state (`Active`, `Suspended`). A person's act, tenant admin |
| DELETE | `/api/v1/a2a/peers/{id}` | Remove it: its credential stops working at once |
| POST | `/api/v1/remote-employees` | Fetch an agent's card and hire it as an employee (`RemoteEmployeeRequest`). Needs Hire for the manager |
| GET | `/api/v1/remote-employees/{id}` | A `RemoteEmployee`: the employee, its agent and the changes of a card that waits |
| POST | `/api/v1/remote-employees/{id}/refresh` | Fetch the card again |
| POST | `/api/v1/remote-employees/{id}/accept-card` | Accept the changed card that was read (`RemoteCardAcceptRequest`: the `PendingCardHash` of the `RemoteEmployee`). A person's act; `409` when no card waits or it changed again since |
| POST | `/api/v1/remote-employees/{id}/hire` | Accept an announced draft into a tree (`RemoteHireRequest`) |
| POST | `/api/v1/remote-employees/announcements` | A peer announces an agent with a lifetime (`RemoteAnnouncement`); its bearer token is the peer credential, `401` without one |
| GET | `/api/v1/employees/{id}/mcp-tool` | The `EmployeeTool` the employee is offered as; `404` when it is not |
| PUT | `/api/v1/employees/{id}/mcp-tool` | Offer it on the MCP server (`EmployeeToolRequest`), owner or admin; `409` when another employee has the name |
| DELETE | `/api/v1/employees/{id}/mcp-tool` | Stop offering it |

---

### Agent audit

One row for each call an employee or a peer makes (2.0.0): who, for which person, under which run, what, the decision and the
result. An act is written before it runs, and an act that cannot be recorded is refused. An administrator of the tenant reads
every row of the tenant, another person the acts done for them, and an employee its own acts and those of its reports.

| Method | Path | Answer |
|--------|------|--------|
| POST | `/api/v1/audit/agents/enumerate` | `EnumerationResult<AgentAct>`, newest first. Calls that only read are left out unless `IncludeReads` is true |
| GET | `/api/v1/audit/agents/{id}` | `AgentAct`. `404` when the caller may not see it |
| GET | `/api/v1/audit/agents/export` | CSV with a header row, oldest first. At most 50,000 acts; a filter that selects more is `400` |

Filters, as body members or query parameters: `EmployeeId`, `UserId`, `TurnId`, `MissionId`, `LineageId`, `Tool`, `Decision`
(`Allowed`, `NeedsApproval`, `Refused`), `Result` (`Started`, `Succeeded`, `Failed`, `NotPerformed`), `IncludeReads`,
`CreatedAfter`, `CreatedBefore`. The query parameter `order` takes `CreatedAscending`.

`Started` on an old row means the Admiral stopped during the act: it may or may not have taken effect. `Summary` is one line
about the act and holds no credential. `SubjectId` is what the act made or changed. Rows are kept for
`Retention.AgentAuditRetentionDays`.

### Employees

An employee (`emp_` prefix, 2.0.0) is who does the work: a name, one or more duties, a prompt template, captain
preferences, a command policy (`CliPermissionPolicy`, null to inherit) and a place in the [organization tree](#organization). Its **definition** is everything that decides how it
works: the description, prompt template, duties, captain settings and time limits. Each change to the definition is kept
as a **revision**. The name, title, scope, owner, manager, command policy and `Shared` are not part of it, and changing them writes none.

Reads return tenant-wide employees and the caller's own. A caller who is no admin creates user-specific employees and may
change only those. An employee the caller may not see, another tenant's included, answers `404`.

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/employees` | Create. `EmployeeCreateRequest`; `201` with the `Employee` |
| POST | `/api/v1/employees/enumerate` | One page. `EmployeeEnumerateRequest` |
| GET | `/api/v1/employees/{id}` | Read by id |
| GET | `/api/v1/employees/by-name/{name}` | Read by name, in the caller's tenant |
| PUT | `/api/v1/employees/{id}` | Change. `EmployeeUpdateRequest` |
| PUT | `/api/v1/employees/{id}/cli-permission-policy` | Set its command policy. `CliPermissionPolicyUpdateRequest`; admins only ([CLI tool permissions](CAPTAINS.md#cli-tool-permissions)) |
| DELETE | `/api/v1/employees/{id}` | Retire. Optional `successorId` in the query string |
| GET | `/api/v1/employees/{id}/duties` | Each duty with what Armada expects of a stage that carries it |
| GET | `/api/v1/employees/{id}/track-record` | Its work per duty, captain, model and revision (`Records`), the findings it raised (`Findings`, `Precision`), and how well it catches seeded defects (`Detection`), every rate with its counts and 95 percent interval |
| POST | `/api/v1/employees/{id}/revisions/enumerate` | One page of revisions, newest first |
| GET | `/api/v1/employees/{id}/revisions/{number}` | Read a revision by its number |
| POST | `/api/v1/employees/{id}/revisions/{number}/rollback` | Make an earlier definition the active one again |

**Create and update fields:**

| Field | Description |
|---|---|
| `Name` | Required on create. Unique in the tenant; a retired employee keeps its name. A built-in employee cannot be renamed |
| `Title`, `Description` | Text. An empty string clears on update |
| `ParentEmployeeId` | Manager. Without one the employee is a root. On update, null makes it a root |
| `OwnerUserId` | Person a root answers to, by default the caller. Not allowed with a manager |
| `Scope` | `TenantWide` or `UserSpecific`. A caller who is no admin gets `UserSpecific` |
| `Shared` | Whether every manager may give it work. Admins only |
| `Duties` | `General`, `Plan`, `Specify`, `Build`, `Test`, `Lint`, `ReviewUsability`, `Judge`, `Record`, `Manage`, `Converse`, `Research`, `Triage`, `Release`, `Operate`, `SecurityReview`, `Document`. None gives `General`. `Manage` and `Converse` run as turns, not stages |
| `PromptTemplateName` | Prompt template. On create, the default is the template of the first duty |
| `DefaultCaptainId` | Preferred captain. On update, null clears it |
| `CaptainPriorities`, `Ladder` | Captain matchers, described below, at most 256 each. `Ladder` runs from the lowest rung up. An empty list clears |
| `PriorityAvailability`, `PriorityExhaustion`, `SelectionStrategy` | Captain selection policies. Null clears `SelectionStrategy` |
| `FirstResponseTimeoutMs`, `StageBudgetMinutes`, `OverrunAction` | 1000 to 1800000; 1 to 1440; `RerouteThenTierUp`, `WarnOnly` or `Fail`. Null inherits |
| `TurnSettings` | How an executive's turns run ([Turn flow](#conversations)). Null follows the server |
| `InputSchema`, `ResultSchema` | JSON Schemas as text, or null. An update with an empty string removes one. See [DUTIES.md](DUTIES.md#schemas-and-checks-of-an-employee) |
| `OutputChecks` | Up to 8 of `{ "Kind", "Limit" }`: `SchemaValid`, `ArtifactPresent`, `LinksResolve`, `LengthWithin`. An update with an empty list removes them |
| `Reason`, `Evidence` | Kept on the revision: why, and the ids of the records that support the change |

Each priority has optional Runtime (AgentRuntimeEnum), Model (exact case-insensitive identifier, maximum 1024 characters), Endpoint (Mux endpoint name, case-insensitive, when Runtime is Mux; exact case-sensitive managed inference endpoint ID matching Captain.ModelEndpointId when Runtime is ApiEndpoint; maximum 1024 characters), MinimumTier (Economy, Standard, Premium), CaptainId (an exact captain, 1.6.0) and LoginId (an exact runtime login, 1.6.0). At least one field is required. Entries combine their fields with AND; array order defines priority. Other runtimes cannot specify Endpoint. For example, `{ "Runtime": "ApiEndpoint", "Endpoint": "mep_your_endpoint" }` restricts the priority to captains bound to that endpoint. Runtime ApiEndpoint without Endpoint preserves the legacy any-API-captain match. Invalid routing returns 400.

`Ladder` lists captain classes, lowest rung first, that a work stage of this employee moves up when
its captain cannot finish: after its resumes are spent (or after the model profile's `TierUpAfterResumes`), after an
`Unclassified` exit past its resume, after two unparsable tool calls in a row, after two iteration-limit stops in a row, after repeated no-op completions, or when
the Code Reviewer rejects the work past the rework budget. The mission goes, on the same branch with the work so far, to the
first eligible captain on a rung above the failed captain's rung (rung 1 when the failed captain matches none); past the
top rung there is no tier-up. With an empty ladder, tier-up goes only to a captain with a strictly higher effective
tier. A mission takes at most `MaxTierUps` hops (default 2). Planning, review, release and operations stages, and missions whose voyage
assigns the captain strictly, are never tiered up. Standalone missions tier up too.

An update keeps every field the body leaves out. Anything else in the body, for example `Id`, `TenantId` or `IsBuiltIn`,
is ignored.

**Enumerate filters** (body, or the query string in camel case, which wins): `Status` (`Active`, `Frozen`, `Retired`),
`ExcludeRetired`, `Duty`, `ParentEmployeeId` (direct reports), `Shared`, `HasOffice`, `IsBuiltIn`, and the usual
`MaxResults`, `Skip`, `ContinuationToken`, `Order`, `CreatedAfter` and `CreatedBefore`.

**Duties** are read here and changed with `PUT` on the employee. [DUTIES.md](DUTIES.md) explains them. Each entry has `Duty`, `OutputContract` (`Plan`,
`Verdict`, `Result`, `Report`, `Triage`, `Release`, or null for a free-form result), `RequiredSections`, `Tools`, `Verifies` and `RunsAs`.

**Retiring** keeps the record, its revisions and its history. The direct reports move to the successor, or to the
employee's manager when none is named, and they keep their own teams. A built-in employee answers `400`.

**Rolling back** writes a new revision that holds the old definition and names it in `RestoredRevisionId`. `400` when that
definition is in use already.

**Errors.** A taken name is `409` with `Data.Code` `DuplicateEntity`. A write the tree does not allow has its reason in
`Data.Code`:

| Code | Status | Meaning |
|---|---|---|
| `ManagerNotFound` | 400 | The manager or successor is not in the tenant, or the caller cannot see it |
| `ManagerRetired` | 409 | The manager or successor is retired |
| `Cycle` | 409 | The employee would end up below itself |
| `TooDeep` | 409 | The tree would pass its depth limit |
| `SuccessorRequired` | 409 | A root with direct reports was retired without a successor |
| `TooManyReports` | 409 | The manager has as many direct reports as one may have (1000) |

Each stored change raises [`employee.changed`](WEBSOCKET_API.md#employeechanged) on the WebSocket.

```bash
curl -X POST http://localhost:7890/api/v1/employees \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "Name": "Payments Builder", "Duties": ["Build"], "Reason": "First hire for payments" }'

curl -X PUT http://localhost:7890/api/v1/employees/emp_abc123 \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "ParentEmployeeId": "emp_def456", "StageBudgetMinutes": null }'

curl -X DELETE "http://localhost:7890/api/v1/employees/emp_abc123?successorId=emp_ghi789" -H "Authorization: Bearer $TOKEN"
```

---

### Moves, retirements, retunes and trials

Changing the tree and the definition of employees (2.0.0). Every act has a preview that writes nothing. A refusal answers
`409` with its code in `Data.Code` (`Locked`, `EvidenceRequired`, `TrialRequired`, `ShadowUnsupported`, `TrialRunning`,
`RetuneLimitReached`, `NotRetired`, `Cycle`, `TooManyReports`, `ManagerRetired`, `SuccessorRequired`, `Forbidden`), and a guard
answers `GuardTripped`. The guides are [EMPLOYEES.md](EMPLOYEES.md#moving-retiring-and-restoring) and [RETUNING.md](RETUNING.md).

| Method | Route | Response |
|---|---|---|
| POST | `/api/v1/employees/{id}/move/preview` | `MovePreview`. Body `MoveRequest` (`ManagerId`, `OwnerUserId`, `Reason`) |
| POST | `/api/v1/employees/{id}/move` | `TreeOperationResult` |
| POST | `/api/v1/employees/{id}/retire/preview` | `RetirePreview`. Body `RetireRequest` (`SuccessorId`, `Reason`), optional |
| POST | `/api/v1/employees/{id}/retire` | `TreeOperationResult` |
| POST | `/api/v1/employees/{id}/restore` | `TreeOperationResult`. Body `RestoreRequest`, optional. A signed-in person |
| POST | `/api/v1/employees/{id}/retune/preview` | `RetunePreview`. Body `RetuneRequest` |
| POST | `/api/v1/employees/{id}/retune` | `RetuneResult`: the preview, and the revision, trial, project profile or proposal it wrote |
| GET | `/api/v1/employees/{id}/locks` | `EmployeeLocks` |
| PUT | `/api/v1/employees/{id}/locks` | `EmployeeLocks`. Body `EmployeeLockRequest` (`Fields`, none for the whole definition; `Reason`). A signed-in person |
| DELETE | `/api/v1/employees/{id}/locks?fields=a,b` | `EmployeeLocks`. A signed-in person |
| POST | `/api/v1/employees/{id}/trials` | `201` and the `RetuneTrial`. Body `TrialStartRequest` (`RevisionNumber` of a draft, `Options`, `Reason`) |
| POST | `/api/v1/trials/enumerate` | `EnumerationResult<RetuneTrial>`. Filters `EmployeeId`, `Kind`, `Status` (`Running`, `Finished`, `Stopped`) |
| GET | `/api/v1/trials/{id}` | `RetuneTrial` |
| POST | `/api/v1/trials/{id}/stop` | The stopped `RetuneTrial` |
| GET | `/api/v1/evaluation-sets` | `EvaluationSetApproval[]` |
| PUT | `/api/v1/evaluation-sets/{packId}` | `EvaluationSetApproval`. Body `EvaluationSetApprovalRequest` (`AuthorEmployeeId`, `Reason`). A signed-in person |
| DELETE | `/api/v1/evaluation-sets/{packId}` | `204`. A signed-in person |

### Envelopes and the fit check

The largest task an employee does reliably, and the check that every slice of a plan fits (2.0.0). The guide is
[WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

| Method | Route | Response |
|---|---|---|
| GET | `/api/v1/employees/{id}/envelopes` | `EmployeeEnvelopeView`: `Configured`, and `Measured` from the employee's own finished slices |
| PUT | `/api/v1/employees/{id}/envelopes` | `EmployeeEnvelopeView`. Body `EmployeeEnvelopeRequest`: the scope (`Duty`, `Tier` or `CaptainTarget`), and `MaxFiles`, `MaxSteps`, `MaxContextTokens` and `Capabilities`, or `AcceptMeasured`. The same scope again replaces it; no limit clears it |
| POST | `/api/v1/plans/fit/preview` | `PlanFitReport`. Body `PlanFitPreviewRequest` (`Plan`, `VesselId`, `Executive`). It changes nothing |
| GET | `/api/v1/plans/{id}/fit` | `PlanFitReport` of the Plan stage mission `{id}`, with the choices made for its slices. It changes nothing. `409` when the plan is not there yet |
| PUT | `/api/v1/plans/{id}/slices/{n}/target` | `PlanFitReport`. Body `SliceTargetRequest` (`Employee`, `CaptainTarget`, `Tier`, `Reason`). `{id}` is the Plan stage mission and `{n}` counts from 1. `409` when the plan is not there yet, or is dispatched or failed |

Each slice has a `Result`: `Fits`, `TooLarge`, `NoCandidate` or `Unknown`. Only `TooLarge` and `NoCandidate` keep a plan
from being dispatched. Each finding has a `Slice`, a `Field` (`missions[2].estimate`), a `Code` and a `Message`.

A mission of `POST /api/v1/voyages` takes `Estimate` and `Verifier` beside `Employee`, `Duty`, `CaptainTarget` and `Tier`.
When any mission of the request has one of the two, the missions pass the same check before anything is created. A request
that does not fit answers `400` with the code `PlanDoesNotFit` and the `PlanFitReport` in `Data.Report`.

### Employee authority

What an employee may do without asking (2.0.0). An employee holds nothing until a person grants it. Anything else needs an
approval, and a person's act stays a person's. The guide is [AUTHORITY.md](AUTHORITY.md).

| Method | Route | Response |
|---|---|---|
| POST | `/api/v1/employees/{id}/authority/enumerate` | `EnumerationResult<AuthorityItem>`, for anyone who sees the employee |
| POST | `/api/v1/employees/{id}/authority` | `201` and the `AuthorityItem`. The body is an `AuthorityGrantRequest`. Needs a session with an elevation, of someone who may manage the employee and could do the act |
| DELETE | `/api/v1/employees/{id}/authority/{itemId}` | The revoked `AuthorityItem`. Needs no session |
| POST | `/api/v1/employees/{id}/authority/preview` | `AuthorityPreview`: one line for each kind, the decision on one tool call, `NotCovered`, and `Containment` (what the [level in use](CONTAINMENT.md) protects). Each line has `Grants` with their limits as sentences and catalog keys, `CanBeGranted`, and `CaptainsCanAnyway`: an active captain runs every command without asking, so it can do this act on its own host whatever Armada decides. Writes nothing |

An `AuthorityGrantRequest` has `Kind`, `Scopes`, `Delegable`, `ParallelLimit` (`Dispatch`), `HeadcountLimit` and `DepthLimit`
(`Hire`), `RetuneLimit`, `RetunePeriodHours` and `TrialRequired` (`Retune`), `AfterUntrusted` (`PostOutward`) and `RatePerHour` (`PostOutward`, `UseChat`), `ExpiresUtc` and `Reason`. A scope is a `Kind` and a `Value`, where `*` means any: a wide grant is written out, so a kind
that needs a scope is refused without one.

`ParallelLimit` counts the unfinished work the employee asked for: a voyage once, and each mission outside a voyage. Work that is
`Blocked` or waits to land does not count. At the limit, new work and restarts need approval; changing or cancelling work does not.

| Kind | Scopes | Covers |
|---|---|---|
| `Dispatch` | `Vessel` or `Fleet`, required; `WorkspaceKind` | Start, change, restart and cancel voyages and missions |
| `ChoosePipeline`, `ChooseCaptain` | `Pipeline`; `Captain`, `Login`, `Runtime`, `Model` or `Tier` | Naming one in a dispatch |
| `Hire` | `Duty` (required), `Captain` | Creating direct reports, within `HeadcountLimit` and `DepthLimit` |
| `Retune`, `Retire` | `Subtree`; `RetuneClass` for `Retune` | Employees below it, never itself and never those above it |
| `Land` | `Vessel` or `Fleet`, required; `LandingMode` | Landing finished work |
| `OpenPullRequest` | `Vessel` or `Fleet`, required | Opening and updating pull requests |
| `CreateVessel` | `Account` (required), `Visibility` | Registering a repository as a vessel |
| `ActForTeam` | `Subtree` | Deciding for its team what it may do itself and pass down |
| `ReadAcross` | `Subtree`, required | Reading another team |
| `UseToolServer` | | Held through [tool grants](TOOL_SERVERS.md), not granted here |
| `PostOutward` | `Channel`, required | Posts on that channel, such as `github:owner/repo/issues`. `RatePerHour` bounds them; `AfterUntrusted` (needs a rate and a named channel) covers a run that read text from outside |
| `UseChat` | `Channel`, required | Writing first in a linked channel (`chl_...`) or in every channel of a connection (`chc_...`). `RatePerHour` bounds it ([CHAT.md](CHAT.md#employees-write-first)) |
| `Publish` | `Registry` (required), `Vessel` | Publishing a release ([PUBLISHING.md](PUBLISHING.md)) |
| `ConsultOutside` | `RemoteEmployee`, required | Sending work and questions to a [remote employee](REMOTE_EMPLOYEES.md) |
| `SetStandingOrders` | | Creating and changing its own standing orders |

`State` of an item is `Active`, `Expired`, `Revoked` or `Stopped`. An item never outlives its grantor's rights: it is `Stopped` while
the person who granted it is gone, inactive or could no longer do the act, and while the item it was passed down from is not
active. The owner of the organization is told once, with an `authority.stopped` event. Granting and revoking write
`authority.granted` and `authority.revoked`.

`AuthorityPreviewRequest` has `Tool`, `Arguments` (the arguments as JSON text) and `Drafts` (`AuthorityGrantRequest` objects to judge
as if they were granted). `Decision` of the reply has `Outcome` (`Allowed`, `NeedsApproval` or `Refused`), `Reason`, `Message`,
`MissingKind`, `MissingScopes` and `Approvers`, nearest first.

```bash
curl -X POST http://localhost:7890/api/v1/employees/emp_abc123/authority -H "X-Token: $SESSION" -H "X-Armada-Elevation: $ELEVATION" -H "Content-Type: application/json" \
  -d '{ "Kind": "Dispatch", "Scopes": [ { "Kind": "Vessel", "Value": "vsl_abc123" } ], "Reason": "Runs the payments work" }'
```

---

### Organization

Who reports to whom (2.0.0), as far as the caller may see. An employee whose manager the caller may not see stands at the
top of a tree of its own. Retired employees are left out unless `includeRetired=true`.

| Method | Route | Response |
|---|---|---|
| GET | `/api/v1/organization/tree` | `EnumerationResult<OrganizationTreeNode>`: whole trees, by the name of the root. `maxResults` (1 to 1000, default 100), `skip`, `continuationToken` and `TotalRecords` count trees |
| GET | `/api/v1/organization/tree/{id}` | `OrganizationTreeNode`: the employee with everyone below it. `404` when the caller may not see it |

An `OrganizationTreeNode` has `Employee`, `Depth` (0 at the top of what was asked for) and `Reports`, sorted by name. Move
an employee with `PUT /api/v1/employees/{id}` and `ParentEmployeeId`.

#### Organization manifests

The organization as one YAML file: export it, preview what applying a file would do, apply it, and revert an
apply. The format, what an apply changes and the checklist are in [ORG_MANIFESTS.md](ORG_MANIFESTS.md).

| Method | Route | Response |
|---|---|---|
| GET | `/api/v1/organization/manifest` | `ManifestExport`: `Text` (the YAML), `EmployeeCount`, `Notes`. `employeeId` (id or name) writes the subtree below one employee; `name` names the file |
| POST | `/api/v1/organization/manifest/apply/preview` | `ManifestPlan`: `Valid`, `Errors` (each with `Line`, `Column`, `Path`, `Message`), `Steps`, `Checklist`, `WidensAuthority`. Writes nothing |
| POST | `/api/v1/organization/manifest/apply` | `201` `ManifestApply` (`mfa_` id): each step with its `Line`, `Outcome` and `Inverse`, and the setup `Checklist`. `400` with `Data.Code` `ManifestInvalid` and `Data.Errors` when the file does not validate. `GrantAuthority: true` takes a signed-in person (`403` `PersonOnly`) |
| POST | `/api/v1/organization/manifest/applies/enumerate` | `EnumerationResult<ManifestApply>`, newest first |
| GET | `/api/v1/organization/manifest/applies/{id}` | `ManifestApply` |
| POST | `/api/v1/organization/manifest/applies/{id}/revert` | `ManifestApply` with each step `Reverted` or `NotReverted` and why. A signed-in person only; `409` when reverted already |

The request body of a preview and an apply is `ManifestApplyRequest`: `Manifest` (the YAML), `Reason`, `GrantAuthority`,
and `Only` (names, to apply part of the file). A run of an employee applies what its Hire and Retune authority covers;
the rest becomes one request in Needs You, whose id is `ProposalId`.

#### Organization advice

`GET /api/v1/organization/advice` (and `POST /api/v1/organization/advice/enumerate`) returns
`EnumerationResult<OrganizationAdvice>`: employees with no work in 30 days (`Idle`), managers at their span
limit (`AtSpanLimit`), two employees with the same definition (`DuplicateDefinition`), employees no captain may serve
(`NoCaptain`) and Agent Cards that fail the lint (`CardLint`), each with `Message` and `Suggestion`. Filters: `kind`,
`employeeId` (the subtree below it). A run of an employee sees its own subtree. Advice changes nothing.

#### Who would do each stage

`POST /api/v1/pipelines/{name}/resolution/preview` with `StageResolutionPreviewRequest` (`DispatchingEmployee`,
`Employee`, `Duty`, all optional) returns `StageResolutionPreview`: for each stage the employee, its `Source`
(`Assignment`, `Stage`, `Subtree`, `Shared`, `BuiltIn` or `None`) and the explanation. When nobody has the duty,
`EmployeeName` is null. See [EMPLOYEES.md](EMPLOYEES.md#who-does-a-stage).

Add the mission (`Title`, `Description`, `Mode`, `OwnedPaths`, `WorkspaceKind`) to see whether its dispatch would be rerouted: `RoutingAdvice` then
holds the advice, and `Stages` the stages that would run. Set `PipelineIsDefault` when the pipeline is only the default of the
vessel or its fleet, because a pipeline you choose is never replaced. The stages are those of the dispatch: a default pipeline is
skipped when you set `Employee` or `Duty`, and the stages of a pipeline with several stages decide their own employees.

#### Work sent to the wrong employee

A dispatch whose text clearly asks for work of another duty answers with `RoutingAdvice`: one object on
`POST /api/v1/missions`, a list of at most 50 on `POST /api/v1/voyages`. It is absent when there is nothing to say. What it checks is in
[DUTIES.md](DUTIES.md#dispatch-routing).

| Field | Type | Description |
|---|---|---|
| `Action` | string | `Rerouted`: the mission went to `ToEmployee`. `Warned`: it stayed where it was |
| `RuleId` | string | The rule that matched, such as `operate.script` |
| `MissionId` | string? | The mission |
| `FromEmployee`, `FromDuty` | string? | Who would do the work without the check |
| `ToEmployee`, `ToEmployeeId`, `ToDuty` | string? | Who suits it better. The employee is null when nobody holds the duty |
| `ReviewEmployee` | string? | Who reviews rerouted work, when a review follows it |
| `Reason`, `Message` | string | Why, and the whole sentence to show |

`POST /api/v1/vessels/{id}/overlap-preview` returns the same `RoutingAdvice` before you dispatch. Give it what the dispatch would
name: `Mode`, `OwnedPaths`, `Employee`, `Duty`, `Pipeline` (a name or an id; an unknown one is `404`) and `WorkspaceKind`. Set
`Standalone` for a mission created with `POST /api/v1/missions`.

A mission that names an employee with only the duties `Manage` or `Converse` is refused with `400`: such an employee takes no
missions. Give it the work with [assign_work](MCP_API.md), or name one of its reports.

#### Why this employee on this captain

`GET /api/v1/missions/{id}/assignment` returns `MissionAssignmentExplanation`: the employee and `EmployeeReason`, the captain,
model, login and `Tier`, `Chooser` (`Person`, `Executive`, `Planner`, `Default` or `Ladder`), `ReasonCode`, `FitResult`,
`SizeBand`, `PassedOver`, `TrackRecord` and a one-sentence `Summary`. `404` when the caller cannot see the mission. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#why-this-employee-on-this-captain-200).

CLI: `armada org tree [name]` draws the tree (`--include-retired`); `armada org export`, `armada org apply <file>
[--dry-run]`, `armada org revert <id>` and `armada org advice` work with manifests and advice. `armada employee revisions <name>` lists the revisions,
`--number <n>` reads one, and `armada employee rollback <name> <number>` restores one (`--reason`, `--evidence <id>`, repeated
for more). `--json` on each prints the response.

---

### Pipelines

A pipeline defines an ordered sequence of stages, each associated with an employee. Pipelines control the multi-stage workflow that missions progress through. Armada ships with built-in pipelines that cannot be deleted.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap. `Stages` holds at most 256 entries (`CollectionLimits.MaxConfigItems`): `POST` and `PUT` (and the MCP and WebSocket
create/update forms) reject more with `400 Bad Request`, `Data.Code` `CollectionLimitExceeded`, and store nothing.

#### POST /api/v1/pipelines/compose

Check a stage list and store it for one voyage. Body `PipelineComposeRequest`: `Stages` (each `EmployeeName`, `Duty` or both),
`Description`, `JudgeStrength`. Returns `201` `PipelineComposition` whose `Pipeline.Id` dispatches the voyage, or `400` with every
objection. With `?preview=true` it returns `200` with `Valid` and `Findings` and stores nothing. The rules are in
[PIPELINES.md](PIPELINES.md#composed-pipelines).

#### POST /api/v1/pipelines/suggest

Rank pipelines for a piece of work. Body `PipelineSuggestRequest`: `Title`, `Description` (one is required), `MaxResults` (1 to
50, default 5). Returns `PipelineSuggestions`: each `Score` (0 to 1), `SimilarVoyages`, `SimilarCompleted`, `Voyages`,
`Completed` and `Reason`, best first.

#### GET /api/v1/pipelines

List all pipelines with pagination. Response includes the stages for each pipeline.

**Permission:** Authenticated

**Query Parameters:** [Pagination parameters](#pagination-parameters)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<Pipeline\>

```bash
curl http://localhost:7890/api/v1/pipelines
```

---

#### POST /api/v1/pipelines/enumerate

Paginated enumeration of pipelines with optional filtering and sorting.

**Permission:** Authenticated

**Request Body:** [EnumerationQuery](#enumerationquery) (optional)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<Pipeline\>

```bash
curl -X POST http://localhost:7890/api/v1/pipelines/enumerate \
  -H "Content-Type: application/json" \
  -d '{"MaxResults": 10}'
```

---

#### GET /api/v1/pipelines/{name}

Get a pipeline by name, including its stages.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Pipeline name |

**Response:** `200 OK` - Pipeline
**Error:** `404` - Pipeline not found

```bash
curl http://localhost:7890/api/v1/pipelines/Reviewed
```

---

#### POST /api/v1/pipelines

Create a new pipeline with stages.

**Permission:** Authenticated

**Request Body:**

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Pipeline name |
| `Description` | string | no | Pipeline description |
| `Stages` | array | yes | Ordered list of pipeline stages |
| `JudgeStrength` | string | no | Judge strength rule: `Wait` (default when omitted), `ProceedAndFlag` or `Off`. A Code Reviewer must be at least the highest tier among the stages it reviews; `Wait` holds it with a `judge_strength` blocker until such a captain is free, `ProceedAndFlag` runs the best available Code Reviewer and records a `mission.judge_strength_exception` event |
| `MaxArchitectSlices` | int | no | Most slices the pipeline's Principal Architect may plan (1.7.0): 0 is unlimited (the 1.6.0 behavior), 1 to 50 caps it. Null or omitted uses the size probe's recommendation for the request (server defaults 1, 2 and 4 for Small, Medium and Large; see [OPERATIONS.md](OPERATIONS.md#sizing-the-plan)). A value outside 0 to 50 is 400 |
| `MaxParallelSlices` | int | no | Most slices of one plan that run at once (1.7.0): 0 is no slice limit, 1 to 20 limits it. Null or omitted uses the server's `MaxParallelSlices` (default 2). Slices run together only when they are disjoint (see [PIPELINES.md](PIPELINES.md#parallel-slices)). A value outside 0 to 20 is 400 |

**Stage fields:**

| Field | Type | Required | Description |
|---|---|---|---|
| `EmployeeName` | string | yes | Name of the employee for this stage |
| `EmployeeId` | string | no | Id of that employee |
| `Duty` | string | no | Duty of the stage. Omitted, it is the one the name stands for |
| `IsOptional` | bool | no | Reserved: stored and returned, but dispatch runs every stage regardless (default: false) |
| `Description` | string | no | Stage description |
| `Order` | int | no | 1-based execution order (default 1). Set it on every stage of a multi-stage pipeline; the REST API does not number stages for you |
| `RequiresReview` | bool | no | Park the stage's mission in `Review` until a reviewer approves it (default: false) |
| `ReviewDenyAction` | string | no | `RetryStage` (default) or `FailPipeline` when the review is denied |
| `CaptainTarget` | object | no | [CaptainTarget](#captaintarget) for this stage (1.6.0), for example lowest usage Codex for a Code Reviewer. A mission target or voyage assignment for the stage's employee wins over it. An invalid target is `400` on create and update |
| `FirstResponseTimeoutMs` | int? | no | First-response timeout for this stage in milliseconds (1.7.0), 1000 to 1800000; null inherits from the employee, captain, endpoint (first response only) or server |
| `StageBudgetMinutes` | int? | no | Run-time budget for this stage in minutes (1.7.0), 1 to 1440; null inherits |
| `OverrunAction` | enum? | no | `RerouteThenTierUp`, `WarnOnly` or `Fail` (1.7.0); null inherits. See [OPERATIONS.md](OPERATIONS.md#stage-time) |

**Response:** `201 Created` - Pipeline
**Error:** `409 Conflict` - A pipeline with that name already exists (`Data`: [DuplicateEntityErrorDetail](#duplicateentityerrordetail) with `Code` `DuplicateEntity`, `EntityType` `Pipeline`, `Field` `Name`)

```bash
curl -X POST http://localhost:7890/api/v1/pipelines \
  -H "Content-Type: application/json" \
  -d '{"Name": "review-pipeline", "Description": "Code with review", "Stages": [{"Order": 1, "EmployeeName": "Software Engineer", "Description": "Implementation"}, {"Order": 2, "EmployeeName": "Code Reviewer", "IsOptional": false, "Description": "Code review"}]}'
```

---

#### PUT /api/v1/pipelines/{name}

Update an existing pipeline. A stage belongs to an employee by `EmployeeId`; `EmployeeName` is the name that employee has
now, also after a rename (2.0.0). A non-empty `Stages` list replaces the stages, but a member a stage omits (`Duty`, `Description`,
`CaptainTarget`, `IsOptional`, `RequiresReview`, `ReviewDenyAction`, and the 1.7.0 `FirstResponseTimeoutMs`,
`StageBudgetMinutes` and `OverrunAction`) keeps its stored value. Each sent stage is matched
to a stored stage by `Id` when sent, else by `Order` when sent, else by position, and only when the employee is the same,
so a stage whose employee changed inherits nothing. A sent member always wins; send `"CaptainTarget": null` to clear a
stage's target and `"Description": ""` to clear its description. The same rule applies to MCP `update_pipeline` and the
WebSocket `update_pipeline` command.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Pipeline name |

**Request Body:**

| Field | Type | Required | Description |
|---|---|---|---|
| `Description` | string | no | Updated description |
| `Stages` | array | no | Updated ordered list of pipeline stages (replaces all existing stages) |
| `JudgeStrength` | string | no | New Judge strength rule; omitted keeps the current rule. Voyages already created keep the rule they copied |
| `MaxArchitectSlices` | int \| null | no | New slice cap: 0 is unlimited, 1 to 50 caps the Principal Architect, an explicit null clears it so the size probe decides; omitted keeps it. Voyages already created keep the cap they copied |
| `MaxParallelSlices` | int \| null | no | New parallel slice limit: 0 is no slice limit, 1 to 20 limits it, an explicit null clears it so the server's `MaxParallelSlices` applies; omitted keeps it. Voyages already created keep the limit they copied |

**Response:** `200 OK` - Pipeline
**Error:** `404` - Pipeline not found

```bash
curl -X PUT http://localhost:7890/api/v1/pipelines/review-pipeline \
  -H "Content-Type: application/json" \
  -d '{"Description": "Updated pipeline", "Stages": [{"Order": 1, "EmployeeName": "Software Engineer"}, {"Order": 2, "EmployeeName": "Code Reviewer"}]}'
```

---

#### DELETE /api/v1/pipelines/{name}

Delete a pipeline. Built-in pipelines cannot be deleted.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `name` | Pipeline name |

**Response:** `204 No Content`
**Error:** `404` - Pipeline not found
**Error:** `403` - Built-in pipeline cannot be deleted

```bash
curl -X DELETE http://localhost:7890/api/v1/pipelines/review-pipeline
```

---

### Model Endpoints

A model endpoint is a managed reference to an external embedding or inference (chat/completion) model behind a provider API. Armada stores the endpoint, health-checks it (deduplicated by base URL), and can validate one with a real request. The stored `ApiKey` is write-only: it is accepted on create and update but is never returned on reads. Reads expose `HasApiKey` instead.

Two capability constraints are enforced:

- `Anthropic` cannot be used with `Kind` `Embedding` (no embeddings API).
- `VoyageAI` cannot be used with `Kind` `Inference` (embeddings only).

Requests that violate either constraint are rejected with `400 Bad Request`.

**Ollama Cloud and xAI endpoints**

`OllamaCloud` and `XAI` support both `Inference` and `Embedding` through PolyPrompt 5.0.1 (xAI embeddings use the OpenAI-compatible `/v1/embeddings` route). Both require an API key and accept only `ProviderDefault` or `Bearer` authentication. Credentials are write-only; omit the API key on update to preserve it.

Ollama Cloud uses the fixed URL `https://ollama.com:443` (omit the base URL or supply that address). Choose a hosted model; embedding availability depends on the cloud catalog. xAI defaults to `https://api.x.ai` when the base URL is omitted, uses the native Responses API for inference, and requires an explicit accessible embedding model for embeddings.

To use either for a captain, create an `Inference` endpoint, set the captain runtime to `ApiEndpoint`, and set `ModelEndpointId` to the endpoint ID. The chosen model must support tool calling for agent work.

CLI example: `armada captain add grok-worker --runtime api --model-endpoint <endpoint-id>`.

#### Inference execution controls

Endpoint create/update accepts `inferenceOptions`, returned on reads and shared with the .NET SDK. It controls tool enablement, read-only built-ins, scoped MCP tools, exact tool allowlists, maximum model turns/output tokens, temperature, top P and required Harbor execution. See [API endpoint captains in pipelines](CAPTAIN_ROUTING.md#api-endpoint-captains-in-pipelines) for fields, defaults, validation, examples and remaining configuration gaps.

Omit `inferenceOptions` on PUT to preserve the stored policy. Supplying an object replaces the policy; explicit null resets defaults. Invalid limits or duplicate/blank allowlist names return 400. The policy is snapshotted at launch and travels to the Harbor alongside the resolved endpoint. Nondefault settings require a policy-capable Harbor; `requireHarbor` prevents local fallback.

#### Duplicate an endpoint without re-entering credentials

`POST /api/v1/model-endpoints/{id}/duplicate` creates an edited copy when the caller can **edit** the source endpoint. Send the complete configuration for the new endpoint (the same fields as create). Omit `apiKey` to copy the source credential server-side, supply a string to replace it, or explicit null to clear it. Omit `headers` to copy all source headers; send a list to replace it, with null values inheriting by case-insensitive header name and `[]` removing all headers. Omitted `inferenceOptions` inherit the source policy. The source remains unchanged.

The result is 201 with a fresh endpoint ID, caller ownership, normal create-scope rules and fresh health state. Credentials remain write-only. The operation performs no inference request. A visible source the caller cannot edit returns 403; an invisible or missing source returns 404; malformed or invalid edited configuration returns 400; unauthenticated requests return 401. Read access to a shared endpoint does not authorize copying its secrets to a different address.

```json
{
  "name": "Ollama Cloud second model",
  "kind": "Inference",
  "provider": "OllamaCloud",
  "baseUrl": "https://ollama.com:443",
  "model": "your-second-model",
  "authType": "Bearer"
}
```

The dashboard row menu's **Duplicate** opens an unsaved, prefilled endpoint form. Edit the model, name or settings, then **Save Copy**; leaving the credential field blank inherits the source credential. Cancel creates nothing. The .NET SDK has `client.ModelEndpoints.DuplicateAsync(sourceId, editedConfiguration, apiKey: null)`. MCP exposes `duplicate_model_endpoint` with `endpointId` and `configuration` arguments.

In the dashboard's create/edit inference endpoint form, select **Create a captain for this endpoint** to create an `ApiEndpoint` captain after saving. The optional captain name defaults to the endpoint name. This also works when duplicating an inference endpoint. The captain references the saved endpoint ID and inherits its model and inference settings; credentials remain on the endpoint. The option is off by default and unavailable for embedding endpoints. If captain creation fails, the saved endpoint is retained and the form offers a retry without creating another endpoint.

#### Dashboard duplication coverage

Reusable configuration tables offer Duplicate: fleets, vessels, captains, endpoints, skills, project profiles, workflow profiles, employees, pipelines, prompt templates, playbooks, fleet actions, environments and runbooks. Harbors can copy their editable registration settings; the new registration does not reuse the source machine identity or link. Existing duplication flows open the copied record's editor. Newly added endpoint, skill, profile and Harbor actions prefill the create form for review before saving.

Memories copy editable content, tags, salience and vessel context into a new Manual memory; they do not reuse an upsert key, ID, version or agent provenance. Missions copy full instructions, mode, priority, employee, explicit requested captain, review policy and playbook references into an editable standalone Pending mission. Old voyage/dependency links, actual captain, process, branch, diff, review outcomes and landing state are excluded. Mission menus are also available on the home dashboard and captain/vessel/voyage detail tables; fleet detail vessel menus link to vessel duplication. Pipeline stage tables also offer Duplicate, opening the pipeline editor with an independent stage copy that is applied only on Save.

Deployment copies open the create form with immediate execution off. Release copies reset to Draft and clear version/tag identity; incident copies reset to Open and omit the old timeline and resolution. These actions never rerun a deployment, publish a release, or copy recorded outcomes merely by opening the menu.

Duplication is deliberately absent from observed or historical tables: voyages (execution graphs), docks/worktrees, checks, jobs, events, request/activity/history logs, merge queue entries, execution results, storage inventory, discovered runtime tools, git branch inventory, health/metrics and import results. Reuse their underlying definition, retry/run controls, or the individual mission duplication action instead. Tenant, user, credential and CLI permission-rule tables also do not clone identities, grants or credentials.

#### POST /api/v1/model-endpoints/enumerate

One page of the model endpoints visible to the caller (API keys are never returned), counted and cut in the database with the caller's visibility applied before counting, newest first with ties broken by id. Paging and filters come from the JSON body (`EnumerationQuery`: `MaxResults` 1 to 1000, `Skip`, `ContinuationToken`, default 10, `Order`, `CreatedAfter`, `CreatedBefore`) or the matching querystring parameters. Each endpoint embeds at most 500 `HealthHistory` records.

**Permission:** Authenticated (tenant-wide endpoints plus the caller's own; this replaces the removed `GET /api/v1/model-endpoints`)

**Response:** `200 OK` - [EnumerationResult](#enumerationresultt)\<[ModelEndpoint](#modelendpoint)\> (`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`). Each object has the shape below (`HasApiKey` instead of the key):

```json
{
  "Id": "mep_abc123",
  "TenantId": "default",
  "UserId": "default",
  "Name": "Primary embeddings",
  "Kind": "Embedding",
  "Provider": "OpenAI",
  "BaseUrl": "https://api.openai.com/v1",
  "Model": "text-embedding-3-small",
  "Dimensionality": 1536,
  "TimeoutMs": 120000,
  "Enabled": true,
  "HasApiKey": true,
  "HealthStatus": "Healthy",
  "LastHealthCheckUtc": "2026-03-07T12:00:00Z",
  "LastHealthError": null,
  "LastLatencyMs": 84,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"MaxResults": 25}' http://localhost:7890/api/v1/model-endpoints/enumerate
```

---

#### POST /api/v1/model-endpoints

Create a model endpoint. Supply `ApiKey` to store a provider key; it is write-only and is never returned on subsequent reads.

**Permission:** Authenticated

**Request Body:** [ModelEndpoint](#modelendpoint)

| Field | Type | Required | Description |
|---|---|---|---|
| `Name` | string | yes | Display name |
| `BaseUrl` | string | conditional | Provider API base URL. Omit for OllamaCloud (fixed) or XAI (hosted default); optional override for VertexAI and Bedrock. |
| `Kind` | string | no | `Inference` (default) or `Embedding` |
| `Provider` | string | no | `Ollama`, `OpenAI`, `OpenAICompatible`, `Anthropic`, `Gemini`, `VoyageAI`, `AzureOpenAI`, `VertexAI`, `Bedrock`, `OllamaCloud`, or `XAI` |
| `Model` | string | no | Model name to target (Azure OpenAI: deployment name; Bedrock: Bedrock model id) |
| `Region` | string | no | Cloud region. Required for `VertexAI` and `Bedrock`. |
| `Project` | string | no | GCP project id. Required for `VertexAI`. |
| `ApiVersion` | string | no | Ignored since 1.5.0. `AzureOpenAI` uses the v1 API (`{BaseUrl}/openai/v1`, Chat Completions, `api-key` header), which takes no API version. |
| `AccessKeyId` | string | no | AWS access key id for `Bedrock`. The paired secret access key is supplied write-only via `ApiKey`. |
| `Dimensionality` | int | no | Embedding dimensionality (default 0) |
| `TimeoutMs` | int | no | Request timeout in milliseconds (default 120000, clamped to 1000..600000) |
| `Enabled` | bool | no | Whether the endpoint participates in health sweeps (default true) |
| `ApiKey` | string | no | The secret: provider key, bearer token, Basic password, header or query value, Vertex service-account JSON, or AWS secret access key, depending on `AuthType`. Write-only: accepted here, never returned on reads. |
| `AuthType` | string | no | How requests authenticate: `ProviderDefault` (default; Bearer for Ollama/OpenAI/OpenAI-compatible/Voyage AI, `x-api-key` for Anthropic, `x-goog-api-key` for Gemini, `api-key` for Azure OpenAI, signing for Vertex AI and Bedrock), `None`, `Bearer` (`Authorization: Bearer <ApiKey>`), `Basic` (`AuthUsername` and `ApiKey`), `Header` (`<AuthHeaderName>: <ApiKey>`), or `QueryParameter` (`?<AuthQueryParameter>=<ApiKey>`). `VertexAI` and `Bedrock` accept only `ProviderDefault`. |
| `AuthUsername` | string | no | User name for `Basic`. |
| `AuthHeaderName` | string | no | Header that carries the secret for `Header`, for example `X-API-Key`. |
| `AuthQueryParameter` | string | no | Query parameter that carries the secret for `QueryParameter`, for example `key`. |
| `Headers` | array | no | Extra headers sent with every request, each `{ "Name", "Value" }` (for example Cloudflare Access headers). Values are write-only. On update a supplied list replaces the stored one, an entry without `Value` keeps the stored value of the header with the same name (case-insensitive), and an omitted list keeps the stored headers. |

For `VertexAI` and `Bedrock`, `BaseUrl` is optional (the endpoint is derived from `Region`).

```json
{
  "Name": "Primary embeddings",
  "Kind": "Embedding",
  "Provider": "OpenAI",
  "BaseUrl": "https://api.openai.com/v1",
  "Model": "text-embedding-3-small",
  "Dimensionality": 1536,
  "TimeoutMs": 120000,
  "Enabled": true,
  "ApiKey": "sk-example-key"
}
```

**Response:** `201 Created` - [ModelEndpoint](#modelendpoint) (note `HasApiKey: true`, and no `ApiKey` field)

```json
{
  "Id": "mep_abc123",
  "Name": "Primary embeddings",
  "Kind": "Embedding",
  "Provider": "OpenAI",
  "BaseUrl": "https://api.openai.com/v1",
  "Model": "text-embedding-3-small",
  "Dimensionality": 1536,
  "TimeoutMs": 120000,
  "Enabled": true,
  "HasApiKey": true,
  "HealthStatus": "Unknown",
  "LastHealthCheckUtc": null,
  "LastHealthError": null,
  "LastLatencyMs": null,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

**Errors:**
- `400 Bad Request` - Missing `Name` or `BaseUrl`, or a rejected provider/kind combination (`Anthropic` + `Embedding`, or `VoyageAI` + `Inference`)

---

#### GET /api/v1/model-endpoints/{id}

Get a single model endpoint by ID.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Model endpoint ID (`mep_` prefix) |

**Response:** `200 OK` - [ModelEndpoint](#modelendpoint)
**Error:** `404` - Model endpoint not found

---

#### GET /api/v1/model-endpoints/{id}/first-response

Observed time to first response of a model endpoint over the most recent stage attempts that ran on it (1.7.0). Display only, like the captain version.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Model endpoint ID (`mep_` prefix) |

**Response:** `200 OK` - [FirstResponseObservation](#firstresponseobservation) with `SubjectKind` `endpoint`
**Error:** `404` - Model endpoint not found

---

#### PUT /api/v1/model-endpoints/{id}

Update a model endpoint. Omit `ApiKey` to keep the stored key; send `ApiKey` to replace it.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Model endpoint ID (`mep_` prefix) |

**Request Body:** [ModelEndpoint](#modelendpoint) (fields to update)

```json
{
  "Name": "Primary embeddings (updated)",
  "Model": "text-embedding-3-large",
  "Dimensionality": 3072,
  "Enabled": true
}
```

**Response:** `200 OK` - [ModelEndpoint](#modelendpoint)
**Error:** `400` - Rejected provider/kind combination
**Error:** `404` - Model endpoint not found

---

#### DELETE /api/v1/model-endpoints/{id}

Delete a model endpoint.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Model endpoint ID (`mep_` prefix) |

**Response:** `204 No Content`
**Error:** `404` - Model endpoint not found

---

#### POST /api/v1/model-endpoints/{id}/validate

Validate one endpoint by issuing a real request against the provider: an embedding request for `Embedding` endpoints, or a completion request for `Inference` endpoints. The resulting health status, timestamp, latency, and any error are persisted on the endpoint.

**Permission:** Authenticated

**Path Parameters:**
| Parameter | Description |
|---|---|
| `id` | Model endpoint ID (`mep_` prefix) |

**Response:** `200 OK` - [ModelEndpointProbeResult](#modelendpointproberesult)

```json
{
  "Success": true,
  "BaseUrl": "https://api.openai.com/v1",
  "LatencyMs": 92,
  "StatusCode": 200,
  "Error": null,
  "EmbeddingDimensions": 1536,
  "SampleText": null,
  "TimestampUtc": "2026-03-07T12:00:00Z"
}
```

**Error:** `404` - Model endpoint not found

---

#### POST /api/v1/model-endpoints/health-check

Probe all enabled model endpoints, deduplicated by base URL, and persist each endpoint's health status. Returns the number of distinct base URLs that were probed.

**Permission:** Authenticated

**Response:** `200 OK` - [ModelEndpointHealthSweepResponse](#modelendpointhealthsweepresponse)

```json
{
  "DistinctBaseUrlsProbed": 3
}
```

---

### Memories

Durable agent memories distilled from voyages (episodic, semantic, procedural). Memories are Category B (shared
configuration) entities: reads return tenant-wide memories plus the caller's own user-specific ones, and edits and
deletes follow the same ownership rules (see [Data Scoping](#data-scoping-who-sees-and-edits-what)).

**Permission:** Authenticated (every route)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/v1/memories` | List/search memories visible to the caller. Accepts every [enumeration query](#memory-enumeration) field as a query parameter: `maxResults`, `skip`, `continuationToken`, `order`, `sortBy`, `createdAfter`, `createdBefore`, `vesselId`, `voyageId`, `missionId`, `tenantId`, `userId`, `search`, `type` (`Episodic`/`Semantic`/`Procedural`), `topic`, `topicContains`, `vesselName`, `summaryContains`, `scope`, `minSalience`. Without `sortBy` or `order`, ordered by salience then recency. Returns a paged [EnumerationResult](#enumerationresultt)\<`Memory`\>. |
| POST | `/api/v1/memories/enumerate` | Enumerate memories visible to the caller with a `MemoryEnumerateRequest` body (see [Memory enumeration](#memory-enumeration)). Query parameters override body fields, as on the other enumerate routes. Returns a paged [EnumerationResult](#enumerationresultt)\<`Memory`\>. |
| POST | `/api/v1/memories` | Create a memory, or update it in place when a memory with the same `Key` already exists in the caller's tenant (and the caller may edit it). Returns `201`; `400` for an invalid body. |
| GET | `/api/v1/memories/{id}` | Read one memory by id (`mem_` prefix). `404` when it does not exist or is not visible. |
| PUT | `/api/v1/memories/{id}` | Update a memory's fields; increments its `Version`. `403` when the caller cannot edit it, `404` when not found. |
| DELETE | `/api/v1/memories/{id}` | Delete a memory (e.g. a stale one). Returns `204`; `403` when the caller cannot edit it, `404` when not found. |

**Memory fields:** `Id`, `TenantId`, `UserId`, `Scope` (`TenantWide`\|`UserSpecific`), `Type`
(`Episodic`\|`Semantic`\|`Procedural`, default `Semantic`), `Topic`, `Key` (stable idempotency slug), `Summary`
(one-line recall hook), `Content`, `Salience` (0.0-1.0, default 0.5, orders recall), `Version` (starts at 1),
`SourceKind` (`Voyage`\|`Mission`\|`Vessel`\|`Conversation`\|`Manual`\|`Other`, default `Manual`), `SourceVoyageId`,
`SourceMissionId`, `SourceVesselId`, `SourceDetail`, `VesselId`, `Tags` (at most 256 on create and update; more is
`400` `CollectionLimitExceeded`), `CreatedUtc`, `LastUpdateUtc`. Only tenant and global admins can change `Scope` on
update.

**Employee notes are apart.** Since 2.0.0 these routes read and write tenant memories (`MemoryScope` `Tenant`) only; an
employee's notes are at [Employee memory](#employee-memory). A `Memory` also carries `MemoryScope`, `EmployeeId`,
`Pinned`, `FromUntrusted`, `WrittenByEmployeeId`, `WrittenByUserId`, `LineageId` and `RequestedByUserId`, and
`SourceKind` may be `Lesson`.

#### Employee memory

An employee's notes ([EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md)): its own (`MemoryScope` `Employee`), the team notes it
writes as a manager (`Team`, read by everyone below it) and the organization notes it writes as the root (`Organization`, read
by the whole organization). A person who can see the employee reads and writes them; a run of an employee writes only its own.

**Permission:** Authenticated (every route)

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/v1/employees/{id}/memory` | One page of the notes that belong to the employee; with `reads=true` also the notes its runs read (those below it, its managers' team notes, its organization's notes). Filters: `memoryScope`, `pinned`, `key`, `lineageId`, `search`, `type`, `topic`, `topicContains`, `summaryContains`, `minSalience`, `vesselId`, `createdAfter`, `createdBefore`, and paging. Ordered by salience, then newest. |
| POST | `/api/v1/employees/{id}/memory` | Write a note (`MemoryNoteRequest`: `MemoryScope`, `Type`, `Topic`, `Key`, `Summary`, `Content`, `Salience`, `Tags`, `Pinned`, `FromUntrusted`, `VesselId`, `SourceDetail`, `ExpectedVersion`). A note with a key the employee already has in that scope replaces it (`200`); otherwise `201`. `400` for Team without direct reports or Organization below the root. Idempotency-Key is honored. |
| GET | `/api/v1/employees/{id}/memory/{memoryId}` | One note of the employee. `404` when the note belongs to another employee. |
| PUT | `/api/v1/employees/{id}/memory/{memoryId}` | Change a note; fields left out are kept. `ExpectedVersion` is required (`400` without it). |
| DELETE | `/api/v1/employees/{id}/memory/{memoryId}` | Delete a note. `204`. |

Refusals carry `Data.Code` (`MemoryRefusalDetail`): `409` `MemoryVersionConflict` (with `Data.CurrentVersion`) or
`MemoryPinLimit` (the owner's pinned notes are at `Memory.PinnedNotesPerEmployee` or `Memory.PinnedBytesPerEmployee`);
`403` `MemoryNotAllowed` (a run writing another employee's note, or pinning its own note from untrusted content) or
`MemoryPrivateConversation` (a turn of a private conversation writing a note).

#### Memory enumeration

`POST /api/v1/memories/enumerate` takes a `MemoryEnumerateRequest`: every [EnumerationQuery](#enumerationquery) field
plus the memory filters below. Filtering, sorting, and paging all run in the database (on every provider), and
`TotalRecords` counts only the memories the caller can see. Text filters are case-insensitive substrings in which `%`
and `_` are literal characters.

| Field | Type | Description |
|-------|------|-------------|
| `MaxResults`, `Skip`, `ContinuationToken` | int, int, string | See [Pagination](#pagination); `MaxResults` is clamped to 1-1000 |
| `Order` | string | `CreatedAscending` or `CreatedDescending`: the sort direction. Ties break by created time, then ID, in the same direction |
| `SortBy` | string | `Created` (when omitted), `Updated`, `Salience`, `Vessel` (vessel name), `Type`, `Topic`, `Summary` (summary, else content), or `Visibility` |
| `CreatedAfter`, `CreatedBefore` | datetime | Exclusive creation-time bounds |
| `VesselId` | string | Matches the memory's `VesselId` or `SourceVesselId` |
| `VoyageId`, `MissionId` | string | Match `SourceVoyageId` and `SourceMissionId` |
| `TenantId`, `UserId` | string | Narrowing for admins, as on other enumerate routes: a global admin may filter by tenant and user, a tenant admin by owner within their tenant; ignored for regular users |
| `Search` | string | Matches content, topic, or any tag |
| `Type` | string | `Episodic`, `Semantic`, or `Procedural` |
| `Topic` | string | Exact topic |
| `TopicContains` | string | Topic substring |
| `VesselName` | string | Vessel name substring (the memory's vessel, else its source vessel) |
| `SummaryContains` | string | Summary substring (content when the summary is empty) |
| `Scope` | string | `TenantWide` or `UserSpecific` |
| `MinSalience` | number | Minimum salience (inclusive) |

When the request has neither `SortBy` nor `Order` (in the body or the query string), results keep the historical
relevance order: salience descending, then newest first. An explicit `Order` with no `SortBy` sorts by created time,
like the other enumerate routes. Malformed bodies, unknown enum values, and out-of-range page sizes behave exactly as
on `POST /api/v1/missions/enumerate`. Visibility is the same as reads: tenant-wide memories in the caller's tenant plus
the caller's own user-specific ones; tenant admins see their whole tenant and global admins every tenant.

```bash
curl -X POST http://127.0.0.1:7890/api/v1/memories/enumerate \
  -H "Authorization: Bearer $ARMADA_TOKEN" -H "Content-Type: application/json" \
  -d '{
    "MaxResults": 25,
    "SortBy": "Updated",
    "Order": "CreatedDescending",
    "Type": "Procedural",
    "VesselName": "billing",
    "MinSalience": 0.5
  }'
```

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": null,
  "TotalRecords": 1,
  "Objects": [
    {
      "Id": "mem_mvrhwjnm_NFnebbXk0WL",
      "Scope": "TenantWide",
      "Type": "Procedural",
      "Topic": "deployment",
      "Summary": "Billing deploy checklist",
      "Content": "Run the migration dry run before deploying billing-api.",
      "Salience": 0.8,
      "VesselId": "vsl_mvrhwjnm_yprmNsLjmco",
      "Tags": ["deploy"],
      "CreatedUtc": "2026-10-27T18:02:11.0000000Z",
      "LastUpdateUtc": "2026-10-27T18:40:03.0000000Z"
    }
  ],
  "TotalMs": 1.42
}
```

The same query as a GET: `GET /api/v1/memories?sortBy=Updated&order=CreatedDescending&type=Procedural&vesselName=billing&minSalience=0.5`.

**Create/upsert example:**

```bash
curl -X POST http://127.0.0.1:7890/api/v1/memories \
  -H "Authorization: Bearer $ARMADA_TOKEN" -H "Content-Type: application/json" \
  -d '{
    "Type": "Semantic",
    "Topic": "code-style",
    "Key": "code-style/no-var",
    "Summary": "No var in C#",
    "Content": "This user dislikes the use of var in C# code.",
    "Salience": 0.9,
    "Tags": ["csharp", "style"],
    "SourceKind": "Voyage"
  }'
```

---

### Backup and Restore

#### GET /api/v1/backup

Create and download a ZIP backup of the Armada database and settings.

**Permission:** AdminOnly

**Response:** `200 OK` - Binary ZIP file stream with `Content-Disposition: attachment; filename="armada-backup-{timestamp}.zip"` header.

**ZIP Contents:**

| File | Description |
|---|---|
| `armada.db` | SQLite database snapshot created via the SQLite online backup API |
| `settings.json` | Current Armada server configuration, including `GitHubToken` when configured |
| `manifest.json` | Backup metadata: timestamp, schema version, Armada version, record counts per table, and the black box objects that lie outside the database |

The database is copied from SQLite only; on PostgreSQL use the database's own tools.

**Example:**

```bash
curl -H "Authorization: Bearer <token>" http://localhost:7890/api/v1/backup -o backup.zip
```

---

#### POST /api/v1/restore

Restore Armada from a previously created backup ZIP file.

**Permission:** AdminOnly

**Request:** Binary ZIP file in the request body (`Content-Type: application/zip`).

**Headers:**

| Header | Required | Description |
|---|---|---|
| `Content-Type` | Yes | `application/zip` |
| `X-Original-Filename` | No | Original filename of the uploaded backup (used in the response message). If omitted, the server's temp filename is used. |

**Validation:**
- ZIP must contain `armada.db` with a valid `schema_migrations` table
- A safety backup is automatically created before overwriting the current database
- A body that is not a ZIP, a ZIP without `armada.db`, or an `armada.db` that is not an Armada SQLite database is rejected with `400 BadRequest` (`Error: "BadRequest"`) and nothing is changed

**Settings:** a `settings.json` in the ZIP replaces the current one. Names of 1.x in it become the names of 2.0, and the file
of the backup stays beside it as `settings.json.before-2.0-<time>`. When it is not valid JSON, the restore still succeeds and
`Message` says to correct the file before the restart.

**Response:** `200 OK`

```json
{
  "Status": "restored",
  "SafetyBackupPath": "~/.armada/backups/armada-safety-backup-20260311T120000Z.zip",
  "SchemaVersion": 9,
  "Message": "Database restored from backup.zip. Restart the server to reload the restored data."
}
```

**Example:**

```bash
curl -X POST -H "Authorization: Bearer <token>" \
  -H "Content-Type: application/zip" \
  -H "X-Original-Filename: backup.zip" \
  --data-binary @backup.zip \
  http://localhost:7890/api/v1/restore
```

> **Note:** Restart the server after restoring to ensure all in-memory state is refreshed.

---

### Workspace

Workspace is a first-class REST surface for browsing and editing a vessel working tree. All paths are repository-relative, normalized to forward slashes, and constrained to the vessel's checkout. Armada blocks traversal outside that root and reserves `.git` internals.

The checkout is the vessel `workingDirectory` when it exists on the Admiral host; otherwise it is the checkout of a connected Harbor that can serve the vessel (split mode), and every route below runs there with the same rules, the Harbor confining each request to that checkout (see [HARBOR.md](HARBOR.md#checkouts-outside-missions)). When neither exists, the routes return `409 Conflict` with `Data` a `VesselCheckoutErrorDetail` (`Code` `VesselCheckoutUnavailable`, `Reason` `NoHarborConnected` or `NoHarborCheckout`, `VesselId`, `VesselName`, `HarborReasons`) and a `Message` that says what to set; `GET .../status` instead returns `200` with `HasWorkingDirectory: false` and the reason in `Error`. `WorkspaceStatusResult` and `WorkspaceExecResult` carry `Host` (`Admiral` or `Harbor Name (hbr_...)`), and the status also `HarborId`.

#### GET /api/v1/workspace/vessels/{vesselId}/tree

List one page of one directory in the vessel workspace: folders first, then files, each by name. The page is cut on the
host that has the checkout (the Admiral, or a Harbor in split mode, whose file listing request carries the page), so
the reply over the Harbor link is bounded too.

**Permission:** Authenticated

- Query: optional `path`, `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`
- Response: `200 OK` - `WorkspaceTreeResult`: `RootPath`, `CurrentPath`, `ParentPath`, `MaxResults`, `Skip`, `ContinuationToken`,
  `TotalRecords` (every direct child), and `Entries` (one page)

#### GET /api/v1/workspace/vessels/{vesselId}/diff

Return a unified git diff of the vessel working tree against HEAD, optionally scoped to one path.

**Permission:** Authenticated

- Query: optional `path` to scope the diff
- Response: `200 OK` - `WorkspaceDiffResult`

#### GET /api/v1/workspace/vessels/{vesselId}/file

Read one file in the vessel workspace.

**Permission:** Authenticated

- Query: required `path`
- Response: `200 OK` - `WorkspaceFileResponse`
- Errors: `400` when `path` is missing, `404` when the file is not found

#### PUT /api/v1/workspace/vessels/{vesselId}/file

Save one text file with optimistic concurrency validation.

**Permission:** Authenticated

```json
{
  "Path": "src/Armada.Server/Routes/RequestHistoryRoutes.cs",
  "Content": "// updated file content",
  "ExpectedHash": "sha256:previous-hash"
}
```

- Response: `200 OK` - `WorkspaceSaveResult`
- Errors: `409 Conflict` when the on-disk hash no longer matches `ExpectedHash`

#### POST /api/v1/workspace/vessels/{vesselId}/exec

Execute a shell command in the vessel working tree (the in-browser dock terminal), bounded by a timeout. Tenant administrators only.

**Permission:** TenantAdmin, signed in with an elevation: [a command on a host](AUTHORITY.md#commands-on-hosts). A token gets `403` `PersonOnly`, a session without a fresh elevation `403` `ElevationRequired`, a held account `403` `AccountHeld`; it is refused through the Proxy. On the Admiral's own host, while it holds more than one tenant, only a server admin (`403` `AdmiralHostAdminOnly`).

**Request Body:** `WorkspaceExecRequest`

| Field | Type | Required | Description |
|---|---|---|---|
| `Command` | string | yes | The command line to execute in the workspace root via the platform shell |
| `TimeoutSeconds` | int | no | Timeout before the command (and its process tree) is killed. Clamped to `[1, 600]` (default: `60`) |

- Response: `200 OK` - `WorkspaceExecResult`
- Errors: `403 Forbidden` when the caller is not a tenant administrator; `404 Not Found` when the vessel is not found; `409 Conflict` (`VesselCheckoutErrorDetail`) when the vessel has no checkout on the Admiral host or a connected Harbor
- The `audit.command` event's `host` names the Harbor when the command ran on one.

#### POST /api/v1/workspace/vessels/{vesselId}/open-terminal

Open a terminal window at the vessel's checkout on the computer that holds it (the Workspace's Open in Terminal). No request body.

**Permission:** Authenticated, then checked by where the checkout is:

- **On a Harbor:** the Harbor's owner, a global admin, or a tenant admin of the Harbor's tenant (`403` otherwise). The Admiral sends the Harbor an `OpenTerminal` file operation (see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)) only when the Harbor advertised the `open-terminal` capability; the Harbor opens the terminal on its desktop and only in the checkout it maps the vessel to.
- **On the Admiral host:** a global or tenant admin (`403` otherwise), and only when the request comes from the Admiral's own computer (a loopback address and no `X-Forwarded-For` or `Forwarded` header) and the Admiral can reach a desktop (not in a container, not a Windows service, a Linux display).

- Response: `200 OK` - `WorkspaceOpenTerminalResult`, also when no terminal opened for an expected reason (`Opened: false` with `Path` and `Message`), so a client can offer the path instead
- Errors: `403 Forbidden` when the caller may not open a terminal on that host; `404 Not Found` when the vessel is not found

```json
{
  "Opened": false,
  "Path": "/Users/alex/Code/Timestamps",
  "Location": "Harbor",
  "HostName": "Alex-MacBook-Pro",
  "Message": "Update the Harbor on Alex-MacBook-Pro to open a terminal from the dashboard."
}
```

| Field | Type | Description |
|---|---|---|
| `Opened` | bool | True when a terminal window opened |
| `Path` | string? | The checkout's path on the host that holds it; null when the vessel has none |
| `Location` | [WorkspaceTerminalLocationEnum](#workspaceterminallocationenum) | `Harbor`, `AdmiralHost`, or `None` (no checkout) |
| `HostName` | string? | The Harbor's display name, or the Admiral computer's name |
| `Message` | string? | Why no terminal opened, as one sentence (for example the Harbor is offline or older, the browser is not on the Admiral's computer, or the Admiral runs in a container); null when one opened |

#### POST /api/v1/workspace/vessels/{vesselId}/directory

Create a directory inside the vessel workspace.

**Permission:** Authenticated

```json
{
  "Path": "docs/new-folder"
}
```

- Response: `201 Created` - `WorkspaceOperationResult`

#### POST /api/v1/workspace/vessels/{vesselId}/rename

Rename or move one file or directory.

**Permission:** Authenticated

```json
{
  "Path": "docs/old-name.md",
  "NewPath": "docs/new-name.md"
}
```

- Response: `200 OK` - `WorkspaceOperationResult`

#### DELETE /api/v1/workspace/vessels/{vesselId}/entry

Delete one file or directory.

**Permission:** Authenticated

- Query: required `path`
- Response: `200 OK` - `WorkspaceOperationResult`

#### GET /api/v1/workspace/vessels/{vesselId}/search

Search text files in the vessel workspace.

**Permission:** Authenticated

- Query: required `q`, optional `maxResults`
- Response: `200 OK` - `WorkspaceSearchResult`

#### GET /api/v1/workspace/vessels/{vesselId}/changes

Return branch state and one page of changed files in `git status` order. git status has no paging, so the whole status
is read and the page is cut from it; `IsDirty`, `CommitsAhead`, and `CommitsBehind` cover the whole tree.

**Permission:** Authenticated

- Query: `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`
- Response: `200 OK` - `WorkspaceChangesResult`: `BranchName`, `IsDirty`, `CommitsAhead`, `CommitsBehind`, `Error`,
  `MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords` (every changed file), and `Changes` (one page)

#### GET /api/v1/workspace/vessels/{vesselId}/status

Return high-level workspace health, git state, and the number of active missions (`ActiveMissionCount`). The active
missions are not embedded; page them with `GET /api/v1/workspace/vessels/{vesselId}/active-missions`.

**Permission:** Authenticated

- Response: `200 OK` - `WorkspaceStatusResult`

#### GET /api/v1/workspace/vessels/{vesselId}/active-missions

One page of the vessel's active missions (`Pending`, `Assigned`, `InProgress`, `Review`, `Testing`), newest first with an
id tie-break, each with the repository-relative files its description scopes it to ("Touch only ...", "Edit only ...",
"Modify only ...": `ScopedFiles` lists at most 256, `ScopedFileCount` is the full count). Read from the database one
bounded LIMIT/OFFSET page per status (tenant-scoped for non-admins), merged in order, with an exact total.
`POST /api/v1/workspace/vessels/{vesselId}/active-missions/enumerate` takes the `EnumerationQuery` in the body
(querystring values override it; a malformed body is `400`).

**Permission:** Authenticated

- Query: `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`
- Response: `200 OK` - `EnumerationResult<WorkspaceActiveMission>` (`MissionId`, `Title`, `Status`, `ScopedFiles`,
  `ScopedFileCount`)
- Error: `404` vessel not visible

---

### Planning Sessions (removed in 2.0.0)

The `/api/v1/planning-sessions` routes and the refinement session routes answer `410 Gone` with the route that
replaces them. Planning happens in a conversation on the vessel: `POST /api/v1/conversations` with `VesselId` (and
`ObjectiveId` to focus it on a backlog item), then `POST /api/v1/conversations/{id}/messages`. The upgrade carried
every stored session over as an archived conversation of the built-in executive, private to its holder, with the
same id (`psn_` or `ors_`). See [UPGRADING.md](UPGRADING.md).

---

### Objectives

Backlog is the user-facing label for future work in Armada; the record is `Objective` and its routes are `/api/v1/objectives/...`. The `/api/v1/backlog/...` aliases were removed in 2.0.0 and answer `410 Gone`.

Important shared `Objective` fields now include:

- `Kind`, `Category`, `Priority`, `Rank`, `BacklogState`, `Effort`
- `TargetVersion`, `DueUtc`
- `ParentObjectiveId`, `BlockedByObjectiveIds`
- `RefinementSummary`, `SuggestedPipelineId`
- `ConversationIds`: the conversations about the item (2.0.0 joined the planning and refinement session ids into it)
- all existing linkage fields for fleets, vessels, voyages, missions, checks, releases, deployments, and incidents

#### GET /api/v1/objectives

List objective or backlog records in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `owner`, `category`, `parentObjectiveId`, `vesselId`, `fleetId`, `conversationId`, `voyageId`, `missionId`, `checkRunId`, `releaseId`, `deploymentId`, `incidentId`, `tag`, `status`, `backlogState`, `kind`, `priority`, `effort`, `targetVersion`, `search`, `fromUtc`, `toUtc`
- Response: `200 OK` - `EnumerationResult<Objective>`

#### POST /api/v1/objectives/enumerate

Enumerate objectives or backlog items using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `ObjectiveQuery`
- Response: `200 OK` - `EnumerationResult<Objective>`

#### POST /api/v1/objectives

Create one scoped objective or backlog item.

**Permission:** TenantAdmin

```json
{
  "Title": "Stabilize May rollout",
  "Description": "Track the full rollout objective across the API and dashboard vessels.",
  "Status": "Scoped",
  "Kind": "Feature",
  "Category": "Delivery",
  "Priority": "P1",
  "Rank": 10,
  "BacklogState": "ReadyForPlanning",
  "Effort": "M",
  "Owner": "Delivery",
  "TargetVersion": "1.5.0",
  "AcceptanceCriteria": ["Deployment verified in staging", "Incident rollback documented"],
  "NonGoals": ["Do not change release cadence"],
  "RolloutConstraints": ["Keep existing rollback path intact"],
  "VesselIds": ["vsl_abc123"],
  "ReleaseIds": ["rel_def456"]
}
```

- Request body: `ObjectiveUpsertRequest`
- Response: `201 Created` - `Objective`
- Limits: `Tags`, `AcceptanceCriteria`, `NonGoals`, `RolloutConstraints`, `EvidenceLinks`, and `SuggestedPlaybooks` hold
  at most 256 entries each, and every id list (`FleetIds`, `VesselIds`, `ConversationIds`,
  `VoyageIds`, `MissionIds`, `CheckRunIds`, `ReleaseIds`, `DeploymentIds`, `IncidentIds`, `BlockedByObjectiveIds`) at
  most 1000. A larger list is `400` with `Data.Code` `CollectionLimitExceeded` naming the field; nothing is stored. The
  same limits apply to updates.

#### POST /api/v1/objectives/reorder

Apply one or more explicit backlog rank updates.

**Permission:** TenantAdmin

```json
{
  "Items": [
    { "ObjectiveId": "obj_abc123", "Rank": 10 },
    { "ObjectiveId": "obj_def456", "Rank": 20 }
  ]
}
```

- Request body: `ObjectiveReorderRequest` (at most 1000 `Items`; more is `400` `CollectionLimitExceeded`)
- Response: `200 OK` - `ObjectiveReorderResult`: `{ Updated, Items: [{ ObjectiveId, Rank }] }`, the ranks that were
  applied (it no longer returns the reordered objectives; read them with `POST /api/v1/objectives/enumerate`)

#### POST /api/v1/objectives/import/github

Import or refresh one objective from GitHub issue or pull-request metadata using the selected vessel's GitHub repository mapping.

**Permission:** TenantAdmin

Credential resolution order:

1. `Vessel.GitHubTokenOverride`
2. global `GitHubToken` from Armada configuration

```json
{
  "VesselId": "vsl_abc123",
  "SourceType": "Issue",
  "Number": 123
}
```

- Request body: `GitHubObjectiveImportRequest`
- Response: `201 Created` when a new objective is created, `200 OK` when an existing objective is refreshed
- Errors: `400 Bad Request`, `404 Not Found`
- Notes:
  - Set `SourceType` to `Issue` or `PullRequest`
  - Include `ObjectiveId` to refresh an already-linked objective in place
  - Reads never return the resolved GitHub token value

#### GET /api/v1/objectives/{id}

Read one objective or backlog item.

**Permission:** Authenticated

- Response: `200 OK` - `Objective`
- Errors: `404 Not Found`

#### PUT /api/v1/objectives/{id}

Update one objective or backlog item and its linked lifecycle scope.

**Permission:** TenantAdmin

- Request body: `ObjectiveUpsertRequest`
- Response: `200 OK` - `Objective`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/objectives/{id}

Delete one objective or backlog item.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Workflow Profiles

Workflow profiles define how a vessel or fleet builds, tests, versions, deploys, rolls back, and verifies itself. These routes back `Configuration > Workflow Profiles` and the preflight/resolution logic used by structured checks.

**Default profiles.** Every vessel gets a workflow profile out of the box. When a vessel is created, and on every server start, Armada gives each vessel that no active profile applies to (none scoped to the vessel, its fleet, or every vessel) a `Vessel`-scoped, `IsDefault` profile named `<vessel>: <toolchain>`. The toolchain is recognized from the repository's files: the vessel's working directory, else its bare clone, else a shallow clone of `RepoUrl` that fetches the file list only. Templates (`SourceTemplate`):

| `SourceTemplate` | Recognized by (checked in this order) | Lint / build / unit test / package |
|---|---|---|
| `dotnet` | any `.sln`, `.slnx`, `.csproj`, or `.fsproj` (the shallowest is the target) | `dotnet format "<target>" --verify-no-changes` / `dotnet build "<target>" -c Release` / `dotnet test "<target>" -c Release` / `dotnet pack "<target>" -c Release -o artifacts` |
| `node` | `package.json` at the root | `npm run lint --if-present` / `npm ci && npm run build --if-present` (`npm install --no-package-lock` without a lock file) / `npm test --if-present` / `npm pack` |
| `go` | `go.mod` at the root | `go vet ./...` / `go build ./...` / `go test ./...` / none |
| `rust` | `Cargo.toml` at the root | `cargo clippy` / `cargo build --release` / `cargo test` / `cargo package` |
| `maven` | `pom.xml` at the root | none / `mvn -B package -DskipTests` / `mvn -B test` / `mvn -B package` |
| `gradle` | `build.gradle` or `build.gradle.kts` at the root | none / `./gradlew build -x test` (`gradle` without a wrapper) / `./gradlew test` / `./gradlew assemble` |
| `python` | `pyproject.toml`, `setup.py`, or `requirements.txt` at the root | `python -m ruff check .` / `python -m pip install -r requirements.txt` (else `-e .`) / `python -m pytest` / `python -m build` (with `pyproject.toml`) |
| `generic` | anything else, or files that could not be read | `git diff --check` (conflict markers and whitespace errors in uncommitted changes) / none / none / none; named `<vessel>: basic checks`, and its description says to add the vessel's commands |

A `generic` profile is replaced with the matching template once the toolchain can be recognized. A profile a person created is never touched, and editing a default profile (`PUT`) clears its `SourceTemplate`, so Armada leaves it alone from then on.

**Paging and visibility:** list and enumerate routes page in the database with the caller's visibility applied before counting (a regular user sees the tenant-wide rows plus their own, a tenant admin the whole tenant), so every page is full and `TotalRecords` is exact for the caller. `maxResults` defaults to 10 and is normalized into 1..1000 (querystring and body alike); ties are broken by id, so pages never overlap. `LanguageHints`, `RequiredInputs`, `ExpectedArtifacts` and `Environments` hold at most 256 entries each
(`CollectionLimits.MaxConfigItems`); create, update and validate (REST and MCP) reject more with `400 Bad Request` /
MCP `InvalidArgument`, `Code` `CollectionLimitExceeded`. `CommandPreviews` therefore holds at most 15 + 6 x 256 = 1551
entries, and `Errors`, `Warnings` and `AvailableCheckTypes` are fixed by the validation rules and check types.

#### GET /api/v1/workflow-profiles

List workflow profiles in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `scope`, `fleetId`, `vesselId`, `search`, `active`
- Response: `200 OK` - `EnumerationResult<WorkflowProfile>`

#### POST /api/v1/workflow-profiles/enumerate

Enumerate workflow profiles using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `WorkflowProfileQuery`
- Response: `200 OK` - `EnumerationResult<WorkflowProfile>`

#### POST /api/v1/workflow-profiles/validate

Validate a workflow profile without saving it.

**Permission:** TenantAdmin

- Request body: `WorkflowProfile`
- Response: `200 OK` - `WorkflowProfileValidationResult`
- Notes: validation returns errors, warnings, resolved command previews, available check types, and required input issues

#### GET /api/v1/workflow-profiles/preview/vessels/{vesselId}

Preview the resolved workflow commands for one vessel.

**Permission:** Authenticated

- Query: optional `workflowProfileId`
- Response: `200 OK` - `WorkflowProfileResolutionPreviewResult`
- Errors: `404 Not Found` when the vessel does not exist or no workflow profile can be resolved

#### GET /api/v1/workflow-profiles/resolve/vessels/{vesselId}

Resolve the active workflow profile for one vessel.

**Permission:** Authenticated

- Query: optional `workflowProfileId`
- Response: `200 OK` - `WorkflowProfile`
- Errors: `404 Not Found`

#### POST /api/v1/workflow-profiles

Create a workflow profile.

**Permission:** TenantAdmin. A body that sets a new stored command (any of its commands or its environments' commands) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

- Request body: `WorkflowProfile`
- Response: `201 Created` - `WorkflowProfile`
- Notes: reads are available to any authenticated caller in scope; create/update/delete require tenant admin or global admin

#### GET /api/v1/workflow-profiles/{id}

Read one workflow profile by ID.

**Permission:** Authenticated

- Response: `200 OK` - `WorkflowProfile`
- Errors: `404 Not Found`

#### PUT /api/v1/workflow-profiles/{id}

Update one workflow profile.

**Permission:** TenantAdmin. A body that sets a new stored command (any of its commands or its environments' commands) is [a stored command](AUTHORITY.md#stored-commands): a signed-in person with an elevation, refused through the Proxy and for a held account, and where it can run on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A change that sets no new command stays with the role.

- Request body: `WorkflowProfile`
- Response: `200 OK` - `WorkflowProfile`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/workflow-profiles/{id}

Delete one workflow profile.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `403 Forbidden` (a profile the caller may not edit), `404 Not Found`

#### POST /api/v1/workflow-profiles/delete/multiple

Permanently delete several workflow profiles by ID. Ids that are empty, missing, in another tenant, or not editable by
the caller are skipped with a reason (`Empty ID`, `Not found`, `Not permitted`) instead of failing the batch.

**Permission:** TenantAdmin

- Request body: `DeleteMultipleRequest` - `{ "Ids": ["wfp_abc123", "wfp_def456"] }`
- Response: `200 OK` - `DeleteMultipleResult` (`Status`, `Deleted`, `Skipped[{Id, Reason}]`)
- Errors: `400 Bad Request` when `Ids` is missing or empty, or holds more than 1000 ids (`Data.Code`
  `CollectionLimitExceeded`; nothing is deleted). `Skipped` therefore holds at most 1000 entries.

The same create, update, delete, validate, resolve, and preview rules are available over MCP (`create_workflow_profile`,
`update_workflow_profile`, `delete_workflow_profile`, `delete_workflow_profiles`, `validate_workflow_profile`,
`resolve_workflow_profile`, `preview_workflow_profile`, `get_workflow_profile`); REST and MCP share
`WorkflowProfileAccessService`. On create, update, and validate, a `FleetId` or `VesselId` outside the caller's tenant is
refused with `400 Bad Request` ("Fleet not found" / "Vessel not found") for callers other than a global admin.

---

### Check Runs

Structured check runs are the delivery-memory record for build, test, packaging, publish, deploy, rollback, smoke-test, health-check, release-versioning, and other workflow-profile-backed commands.

#### GET /api/v1/check-runs

List structured check runs in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `workflowProfileId`, `vesselId`, `missionId`, `voyageId`, `type`, `status`, `source`, `providerName`, `environmentName`, `externalId`
- Response: `200 OK` - `EnumerationResult<CheckRun>`

#### POST /api/v1/check-runs/enumerate

Enumerate structured check runs using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `CheckRunQuery`
- Response: `200 OK` - `EnumerationResult<CheckRun>`

#### POST /api/v1/check-runs

Execute one structured check run.

**Permission:** TenantAdmin. A body with `CommandOverride` is [a command on a host](AUTHORITY.md#commands-on-hosts): a signed-in person with an elevation, refused through the Proxy and for a held account, and on the Admiral's own host of several tenants a server admin's (`403` with `Data.Code` `PersonOnly`, `ElevationRequired`, `AccountHeld` or `AdmiralHostAdminOnly`). A check of the workflow profile's own command stays with the role.

```json
{
  "VesselId": "vsl_abc123",
  "WorkflowProfileId": "wfp_def456",
  "Type": "UnitTest",
  "Label": "Unit tests",
  "EnvironmentName": null
}
```

- Response: `201 Created` - `CheckRun`
- Errors: `400 Bad Request` when readiness, workflow resolution, or command validation fails; `409 Conflict` with `Data` a `VesselCheckoutErrorDetail` (`Code` `VesselCheckoutUnavailable`, `Reason` `NoHarborConnected` or `NoHarborCheckout`) when the vessel has no working directory on the Admiral host and no connected Harbor has a checkout of it; the `Message` says what to set
- The check runs in the vessel's working directory on the Admiral host, or, when that does not exist, in the checkout of a connected Harbor that can serve the vessel (through the Harbor's login shell; `WorkingDirectory` is then the path on the Harbor, and expected artifacts are read from the Harbor). See [HARBOR.md](HARBOR.md#checkouts-outside-missions).

#### POST /api/v1/check-runs/import

Import an externally executed or provider-hosted check run into Armada history.

**Permission:** TenantAdmin

```json
{
  "VesselId": "vsl_abc123",
  "Type": "Build",
  "Status": "Passed",
  "ProviderName": "GitHub Actions",
  "Label": "CI build",
  "StartedUtc": "2026-05-04T16:00:00Z",
  "CompletedUtc": "2026-05-04T16:02:15Z"
}
```

- Request body: `CheckRunImportRequest`: `VesselId` (required), `WorkflowProfileId`, `MissionId`, `VoyageId`, `DeploymentId`, `Type`, `Status`, `ProviderName`, `ExternalId`, `ExternalUrl`, `EnvironmentName`, `Label`, `BranchName`, `CommitHash`, `Command`, `Summary`, `Output`, `ExitCode`, `TestSummary`, `CoverageSummary`, `Artifacts` (at most 256), `DurationMs`, `StartedUtc`, `CompletedUtc`
- Response: `201 Created` - `CheckRun`
- Errors: `400` with `Data.Code` `CollectionLimitExceeded` when `Artifacts` holds more than 256 entries. A run started by Armada collects one artifact per workflow profile `ExpectedArtifacts` entry; a profile with more than 256 is rejected before the check runs.

#### POST /api/v1/check-runs/sync/github-actions

Pull recent GitHub Actions workflow runs for one vessel into Armada check history. This is an on-demand pull surface; it does not require a webhook listener.

**Permission:** TenantAdmin

Credential resolution order:

1. `Vessel.GitHubTokenOverride`
2. global `GitHubToken` from Armada configuration

```json
{
  "VesselId": "vsl_abc123",
  "WorkflowProfileId": "wfp_def456",
  "DeploymentId": "dep_ghi789",
  "EnvironmentName": "staging",
  "BranchName": "main",
  "RunCount": 10,
  "PageNumber": 1
}
```

- Request body: `GitHubActionsSyncRequest`. `RunCount` is the GitHub page size (normalized to 1-100) and `PageNumber` the GitHub page (newest first, default 1); one call imports one page.
- Response: `200 OK` - `GitHubActionsSyncResult`: `ProviderName`, `VesselId`, `DeploymentId`, `CreatedCount`, `UpdatedCount`, `PageNumber`, `PageSize`, `SourceTotalCount` (GitHub's `total_count` for the branch, status and commit filters), `SourceTotalPages`, `FetchedCount` (runs on the page), `FilteredOutCount` (runs on the page that did not match `WorkflowName` or `CommitHash`), and `CheckRunIds` (the imported runs, at most 100; read them with `GET /api/v1/check-runs/{id}`). The result no longer embeds the check runs.
- Notes:
  - Imported runs are normalized into `CheckRun` records with `Source = External` and `ProviderName = GitHubActions`
  - When `DeploymentId` is supplied, synced runs are linked back to that deployment
  - Sync is idempotent by provider external run ID

#### GET /api/v1/check-runs/{id}

Read one structured check run.

**Permission:** Authenticated

- Response: `200 OK` - `CheckRun`
- Errors: `404 Not Found`

#### POST /api/v1/check-runs/{id}/retry

Retry a prior check run using the same resolved scope and command context.

**Permission:** TenantAdmin. The retry of a check that ran a command override is held like that check (above).

- Response: `201 Created` - `CheckRun`
- Errors: `404 Not Found`

#### DELETE /api/v1/check-runs/{id}

Delete one structured check run.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Environments

Environment records define named rollout targets such as `Development`, `Staging`, or `Production`, including verification definitions, approval requirements, and rollout monitoring settings.

#### GET /api/v1/environments

List environments in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `vesselId`, `kind`, `isDefault`, `active`, `search`
- Response: `200 OK` - `EnumerationResult<DeploymentEnvironment>`

#### POST /api/v1/environments/enumerate

Enumerate environments using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `DeploymentEnvironmentQuery`
- Response: `200 OK` - `EnumerationResult<DeploymentEnvironment>`

#### POST /api/v1/environments

Create one environment. `VerificationDefinitions` holds at most 256 definitions and each definition's `Headers` at most 256 entries; create and update (`PUT /api/v1/environments/{id}`) reject more with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` such as `VerificationDefinitions.Headers`).

**Permission:** TenantAdmin

```json
{
  "VesselId": "vsl_abc123",
  "Name": "Staging",
  "Kind": "Staging",
  "BaseUrl": "https://staging.example.com",
  "HealthEndpoint": "/api/v1/status/health",
  "RequiresApproval": true,
  "IsDefault": false
}
```

- Response: `201 Created` - `DeploymentEnvironment`

#### GET /api/v1/environments/{id}

Read one environment.

**Permission:** Authenticated

- Response: `200 OK` - `DeploymentEnvironment`
- Errors: `404 Not Found`

#### PUT /api/v1/environments/{id}

Update one environment.

**Permission:** TenantAdmin

- Request body: `DeploymentEnvironmentUpsertRequest`
- Response: `200 OK` - `DeploymentEnvironment`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/environments/{id}

Delete one environment.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Deployments

Deployment records track rollout approval, execution, verification, rollback, linked checks, and request-history evidence for a named environment.

#### GET /api/v1/deployments

List deployments in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `vesselId`, `workflowProfileId`, `environmentId`, `environmentName`, `releaseId`, `missionId`, `voyageId`, `checkRunId`, `status`, `verificationStatus`, `search`, `fromUtc`, `toUtc`
- Response: `200 OK` - `EnumerationResult<Deployment>`

#### POST /api/v1/deployments/enumerate

Enumerate deployments using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `DeploymentQuery`
- Response: `200 OK` - `EnumerationResult<Deployment>`

#### POST /api/v1/deployments

Create one deployment. When approval is not required and `AutoExecute` is `true`, the deployment begins immediately.

**Permission:** TenantAdmin

```json
{
  "VesselId": "vsl_abc123",
  "EnvironmentId": "env_def456",
  "ReleaseId": "rel_ghi789",
  "Title": "Deploy May release to staging",
  "SourceRef": "refs/tags/v1.4.2",
  "AutoExecute": true
}
```

- Response: `201 Created` - `Deployment`

#### GET /api/v1/deployments/{id}

Read one deployment.

**Permission:** Authenticated

- Response: `200 OK` - `Deployment`
- Errors: `404 Not Found`

#### PUT /api/v1/deployments/{id}

Update one deployment and its mutable metadata.

**Permission:** TenantAdmin

- Request body: `DeploymentUpsertRequest`
- Response: `200 OK` - `Deployment`
- Errors: `400 Bad Request`, `404 Not Found`

#### POST /api/v1/deployments/{id}/approve

Approve one pending deployment and begin execution.

**Permission:** TenantAdmin

- Request body: optional `{ "Comment": "Ship it" }`
- Response: `200 OK` - `Deployment`
- Errors: `400 Bad Request`, `404 Not Found`

#### POST /api/v1/deployments/{id}/deny

Deny one pending deployment without executing it.

**Permission:** TenantAdmin

- Request body: optional `{ "Comment": "Need one more verification run" }`
- Response: `200 OK` - `Deployment`
- Errors: `400 Bad Request`, `404 Not Found`

#### POST /api/v1/deployments/{id}/verify

Re-run the configured post-deploy verification for an existing deployment. Every verification run is linked in `CheckRunIds`, which holds at most 1000 ids: a verify, rollback, or link that would push it past the limit is rejected with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` `CheckRunIds`) before any check runs, and rollout monitoring stops for that deployment. Every check run also carries its `DeploymentId`, so `POST /api/v1/check-runs/enumerate` with `deploymentId` reads them all.

**Permission:** TenantAdmin

- Response: `200 OK` - `Deployment`
- Errors: `400 Bad Request`, `404 Not Found`

#### POST /api/v1/deployments/{id}/rollback

Run the configured rollback flow for an existing deployment.

**Permission:** TenantAdmin

- Response: `200 OK` - `Deployment`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/deployments/{id}

Delete one deployment record.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Releases

Release records group versions, notes, artifacts, and linked work so a user can inspect what is shipping and what evidence exists that it is ready.

#### GET /api/v1/releases

List release records in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `vesselId`, `workflowProfileId`, `voyageId`, `missionId`, `checkRunId`, `status`, `search`, `fromUtc`, `toUtc`
- Response: `200 OK` - `EnumerationResult<Release>`

#### POST /api/v1/releases/enumerate

Enumerate releases using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `ReleaseQuery`
- Response: `200 OK` - `EnumerationResult<Release>`

#### POST /api/v1/releases

Create a release from linked voyages, missions, and check runs. `VoyageIds`, `MissionIds`, `CheckRunIds`, and `ObjectiveIds` hold at most 1000 ids each. Linked voyages expand to every one of their missions, and a release may link at most 1000 missions and 1000 derived artifacts in all; a create, update, or refresh past any of these limits is rejected with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` naming the list) rather than cut short.

**Permission:** TenantAdmin

```json
{
  "VesselId": "vsl_abc123",
  "Title": "May release",
  "Version": "1.4.2",
  "Status": "Candidate",
  "VoyageIds": ["vyg_abc123"],
  "MissionIds": ["msn_def456"],
  "CheckRunIds": ["chk_ghi789"]
}
```

- Response: `201 Created` - `Release`
- Notes: draft/candidate/shipped state, derived artifacts, notes, and version inference are all supported by the current internal release surface

#### GET /api/v1/releases/{id}

Read one release.

**Permission:** Authenticated

- Response: `200 OK` - `Release`
- Errors: `404 Not Found`

#### POST /api/v1/releases/{id}/github/pull-requests/enumerate

One page of the GitHub pull requests linked to one release's missions (`404` when the release is not visible). The distinct pull requests are resolved from the release's mission links (at most 1000), ordered by pull request number (newest first) then repository, and only the requested page is read from GitHub, so `TotalRecords` is exact and each page costs at most `MaxResults` GitHub reads. Paging comes from the JSON body (`EnumerationQuery`: `MaxResults` 1 to 1000, `Skip`, `ContinuationToken`, default 10) or the matching querystring parameters.

**Permission:** Authenticated (release scope; this replaces the removed `GET /api/v1/releases/{id}/github/pull-requests`)

**Response:** `200 OK` - `EnumerationResult<T>` (`MaxResults`, `Skip`, `ContinuationToken`, `TotalRecords`, `Objects`)

---

#### PUT /api/v1/releases/{id}

Update one release and revalidate its linked work.

**Permission:** TenantAdmin

- Request body: `ReleaseUpsertRequest`
- Response: `200 OK` - `Release`
- Errors: `400 Bad Request`, `404 Not Found`

#### POST /api/v1/releases/{id}/refresh

Refresh one release from its current linked work.

**Permission:** TenantAdmin

- Response: `200 OK` - `Release`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/releases/{id}

Delete one release.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Incidents

Incident records capture operational failures, hotfix handoff, rollback linkage, and postmortem context tied to current deployment entities.

#### GET /api/v1/incidents

List incidents in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `vesselId`, `environmentId`, `deploymentId`, `releaseId`, `missionId`, `voyageId`, `status`, `severity`, `search`
- Response: `200 OK` - `EnumerationResult<Incident>`

#### POST /api/v1/incidents/enumerate

Enumerate incidents using a JSON body and optional querystring overrides. Incidents are stored one row each (their `incident.snapshot` events remain as history), so the filters (`VesselId`, `EnvironmentId`, `DeploymentId`, `ReleaseId`, `MissionId`, `VoyageId`, `Status`, `Severity`, `Search`) apply, the page is cut, and `TotalRecords` is counted in the database inside the caller's scope. Ordered by last update (newest first) then id. `MaxResults` 1 to 1000 (default 50).

**Permission:** Authenticated

- Request body: `IncidentQuery`
- Response: `200 OK` - `EnumerationResult<Incident>`

#### POST /api/v1/incidents

Create one incident. `RescueMissionIds` and `ObjectiveIds` hold at most 1000 ids (create and update reject more with `400`, `Data.Code` `CollectionLimitExceeded`); autonomous mission recovery appends at most `MaxMissionRecoveryAttempts` (5) rescues and never past the limit.

**Permission:** TenantAdmin

- Request body: `IncidentUpsertRequest`
- Response: `201 Created` - `Incident`
- Errors: `400 Bad Request`

#### GET /api/v1/incidents/{id}

Read one incident.

**Permission:** Authenticated

- Response: `200 OK` - `Incident`
- Errors: `404 Not Found`

#### PUT /api/v1/incidents/{id}

Update one incident, including status, impact, recovery, and postmortem details.

**Permission:** TenantAdmin

- Request body: `IncidentUpsertRequest`
- Response: `200 OK` - `Incident`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/incidents/{id}

Delete one incident.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### Runbooks

Runbooks extend playbooks into parameterized operational procedures with step tracking, deployment and incident linkage, and event-backed execution history.

#### GET /api/v1/runbooks

List runbooks in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `workflowProfileId`, `environmentId`, `defaultCheckType`, `active`, `search`
- Response: `200 OK` - `EnumerationResult<Runbook>`

#### POST /api/v1/runbooks/enumerate

Enumerate runbooks using a JSON body and optional querystring overrides. A runbook is a playbook row, so the list is filtered, paged, and counted in the playbooks table inside the caller's scope: `WorkflowProfileId`, `EnvironmentId`, and `DefaultCheckType` match the runbook metadata block, `Active` the playbook flag, and `Search` the file name, description, and content (title, steps, overview), ignoring case. Ordered by file name then id. `MaxResults` 1 to 1000 (default 50). `Parameters` and `Steps` hold at most 256 entries; a playbook written outside the runbook API with more reports the rest in `OmittedParameterCount` and `OmittedStepCount` (the text stays in `OverviewMarkdown`).

**Permission:** Authenticated

- Request body: `RunbookQuery`
- Response: `200 OK` - `EnumerationResult<Runbook>`

#### POST /api/v1/runbooks

Create one runbook backed by a playbook and optional explicit steps/parameters. `Steps` and `Parameters` hold at most 256 entries; create and update reject more with `400` (`Data.Code` `CollectionLimitExceeded`).

**Permission:** TenantAdmin

- Request body: `RunbookUpsertRequest`
- Response: `201 Created` - `Runbook`
- Errors: `400 Bad Request`

#### GET /api/v1/runbooks/{id}

Read one runbook.

**Permission:** Authenticated

- Response: `200 OK` - `Runbook`
- Errors: `404 Not Found`

#### PUT /api/v1/runbooks/{id}

Update one runbook.

**Permission:** TenantAdmin

- Request body: `RunbookUpsertRequest`
- Response: `200 OK` - `Runbook`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/runbooks/{id}

Delete one runbook.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

#### GET /api/v1/runbook-executions

List runbook executions in the caller scope.

**Permission:** Authenticated

- Query: `maxResults`, `skip`, `continuationToken`, `runbookId`, `deploymentId`, `incidentId`, `status`, `search`
- Response: `200 OK` - `EnumerationResult<RunbookExecution>`

#### POST /api/v1/runbook-executions/enumerate

Enumerate runbook executions using a JSON body and optional querystring overrides. Executions are stored one row each (their `runbook-execution.snapshot` events remain as history), so `RunbookId`, `DeploymentId`, `IncidentId`, `Status`, and `Search` filter, page, and count in the database inside the caller's scope. Ordered by last update (newest first) then id. `MaxResults` 1 to 1000 (default 50).

**Permission:** Authenticated

- Request body: `RunbookExecutionQuery`
- Response: `200 OK` - `EnumerationResult<RunbookExecution>`

#### POST /api/v1/runbooks/{id}/executions

Start one runbook execution. `ParameterValues` (the supplied values plus the runbook's defaults) holds at most 256 entries; more is rejected with `400` (`Data.Code` `CollectionLimitExceeded`).

**Permission:** TenantAdmin

- Request body: `RunbookExecutionStartRequest`
- Response: `201 Created` - `RunbookExecution`
- Errors: `400 Bad Request`, `404 Not Found`

#### GET /api/v1/runbook-executions/{id}

Read one runbook execution.

**Permission:** Authenticated

- Response: `200 OK` - `RunbookExecution`
- Errors: `404 Not Found`

#### PUT /api/v1/runbook-executions/{id}

Update one runbook execution, including step completion and notes. `CompletedStepIds` and `StepNotes` hold at most 256 entries; more is rejected with `400` (`Data.Code` `CollectionLimitExceeded`).

**Permission:** TenantAdmin

- Request body: `RunbookExecutionUpdateRequest`
- Response: `200 OK` - `RunbookExecution`
- Errors: `400 Bad Request`, `404 Not Found`

#### DELETE /api/v1/runbook-executions/{id}

Delete one runbook execution.

**Permission:** TenantAdmin

- Response: `204 No Content`
- Errors: `404 Not Found`

---

### History

`Activity` (All Activity) is backed by a cross-entity timeline that spans current Armada lifecycle entities such as objectives, releases, deployments, incidents, runbook executions, missions, voyages, merge entries, check runs, events, and request history.

#### GET /api/v1/history

List one page of historical timeline entries in the caller scope. The query is a `HistoricalTimelineQuery`, a
subclass of [EnumerationQuery](#enumerationquery): standard paging and `order` plus the timeline filters.

**Permission:** Authenticated

- Query: `maxResults` (1-1000, default 50; values outside the range are clamped; the cap was 500), `skip`, `continuationToken`, `order` (`CreatedDescending`, the default: newest `OccurredUtc` first; `CreatedAscending`: oldest first), `vesselId`, `missionId`, `voyageId`, `objectiveId`, `environmentId`, `deploymentId`, `incidentId`, `actor`, `text`, `sourceType` (comma-separated), `fromUtc`, `toUtc`, `postmortemOnly` (bool), `excludeReadRequests` (bool; leaves out request-history entries for `GET`, `HEAD`, and `OPTIONS` so the timeline is not dominated by polling)
- Response: `200 OK` - `EnumerationResult<HistoricalTimelineEntry>` in the requested order. `TotalRecords` counts every matching entry; entries with the same `OccurredUtc` are ordered by a stable tie-break, so consecutive pages never overlap or skip an entry while the data is unchanged. A page past the last returns an empty `Objects` list with the true totals.
- Scope: a global admin sees every tenant; a tenant admin sees the tenant; a regular user sees only their own entries
- Source types: `Objective`, `Voyage`, `Mission`, `MergeEntry`, `CheckRun`, `Release`, `Deployment`, `Incident`, `RunbookExecution`, `Event`, `Request`
- `HistoricalTimelineEntry`: `Id`, `SourceType`, `SourceId`, `EntityType`, `EntityId`, `ObjectiveId`, `VesselId`, `EnvironmentId`, `DeploymentId`, `IncidentId`, `MissionId`, `VoyageId`, `ActorId`, `ActorDisplay`, `Title`, `Description`, `Status`, `Severity`, `Route`, `OccurredUtc`, `MetadataJson`

#### POST /api/v1/history/enumerate

Enumerate historical timeline entries using a JSON body and optional querystring overrides.

**Permission:** Authenticated

- Request body: `HistoricalTimelineQuery` (optional): `ObjectiveId`, `VesselId`, `EnvironmentId`, `DeploymentId`, `IncidentId`, `MissionId`, `VoyageId`, `PostmortemOnly`, `ExcludeReadRequests` (default `false`), `Actor`, `Text`, `SourceTypes` (string array), `FromUtc`, `ToUtc`, `MaxResults` (1-1000, default 50), `Skip`, `ContinuationToken`, `Order` (`CreatedDescending` default, or `CreatedAscending`). `TenantId` and `UserId` narrow the view for admins only; they are overridden by the caller's scope otherwise.
- Querystring values (same names as `GET /api/v1/history`) override the body.
- Response: `200 OK` - `EnumerationResult<HistoricalTimelineEntry>`, with the same ordering, totals, and stable paging as the GET.

```bash
curl -X POST http://localhost:7890/api/v1/history/enumerate \
  -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  -d '{"MaxResults": 50, "Skip": 50, "Order": "CreatedAscending", "SourceTypes": ["Mission", "Voyage"]}'
```

---

### Runtime Helpers

These helper routes support runtime-specific UX and validation: Mux endpoint discovery for captain setup and editing.

#### GET /api/v1/runtimes/mux/endpoints

One page of the saved Mux endpoints, ordered by name, optionally from an explicit config directory. `mux` reads its
whole configuration file and cannot page, so the Admiral pages its answer: `Objects` is one page and `TotalRecords`
counts every saved endpoint. `POST /api/v1/runtimes/mux/endpoints/enumerate` is the POST twin (paging in the JSON body,
`configDirectory` and `harborId` in the querystring).

Mux runs where Mux captains run: on the caller's own connected Harbor, otherwise on another Harbor the tenant may use (unless `requireHarborForLaunch` restricts launches to the caller's own Harbors). Only an Admiral with no eligible Harbor runs `mux` itself. `configDirectory` is a path on that machine.

**Permission:** Authenticated

- Query: `maxResults` (1 to 1000, default 10), `skip`, `continuationToken`; optional `configDirectory`; optional `harborId` to ask a specific connected Harbor
- Response: `200 OK` - `MuxEndpointPage` (`EnumerationResult<MuxEndpointInfo>` plus `ContractVersion`, `ConfigDirectory`, `ErrorCode`, `ErrorMessage`), with `HarborId` set to the Harbor that answered (null when the Admiral ran mux). Each endpoint's `HeaderNames` and `Headers` hold at most 256 entries; mux reporting more is a `400` (`CollectionLimitExceeded`).
- Errors: `503` with `Error` `ServiceUnavailable` when Harbors are required and none of the caller's is connected; `400 Bad Request` when mux cannot be started on the chosen machine

#### GET /api/v1/runtimes/mux/endpoints/{name}

Inspect one saved Mux endpoint with redacted secret values. Mux runs on the same machine as for the list above.

**Permission:** Authenticated

- Query: optional `configDirectory`; optional `harborId`
- Response: `200 OK` - `MuxEndpointShowResult`, with `HarborId`
- Errors: `404 Not Found` when the named endpoint does not exist; `503` with `Error` `ServiceUnavailable` as above

---

### Request History

Armada captures sanitized REST request and response metadata for authenticated and unauthenticated traffic, excluding the request-history routes themselves. Secret-bearing headers and request bodies are redacted before persistence.

#### GET /api/v1/request-history

List captured request-history entries in the caller's scope.

**Permission:** Authenticated

- Query: `maxResults` (1-500, default 25), `skip`, `continuationToken`, `method`, `route`, `statusCode`, `principal`, `tenantId`, `userId`, `credentialId`, `isSuccess`, `fromUtc`, `toUtc`
- Response: `200 OK` - `EnumerationResult<RequestHistoryEntry>`

#### POST /api/v1/request-history/enumerate

The same page with the filters in a JSON body.

**Permission:** Authenticated (scoped like the GET)

- Request body: `RequestHistoryQuery` (optional): `TenantId`, `UserId`, `CredentialId`, `Principal`, `Method`, `Route`, `StatusCode`, `IsSuccess`, `FromUtc`, `ToUtc`, `MaxResults` (1-500, default 25), `Skip`, `ContinuationToken`. Querystring values override the body.
- Response: `200 OK` - `EnumerationResult<RequestHistoryEntry>`

#### GET /api/v1/request-history/summary

Return aggregate counts and time buckets for matching request-history entries.

**Permission:** Authenticated

- Query: `bucketMinutes` (1 to 527040), `fromUtc`, `toUtc`, `method`, `route`, `statusCode`, `principal`
- Defaults: last 24 hours, 15-minute buckets
- At most 1000 buckets: a window and `bucketMinutes` that would produce more are rejected with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` `Buckets`) before any entry is read
- Response: `200 OK` - `RequestHistorySummaryResult`

#### GET /api/v1/request-history/{id}

Read one captured request, including expanded headers, params, and body snapshots.

**Permission:** Authenticated

- Response: `200 OK` - `RequestHistoryRecord`
- Errors: `404 Not Found`

#### DELETE /api/v1/request-history/{id}

Delete one captured request-history entry within the caller's scope.

**Permission:** TenantAdmin

- Response: `204 No Content`

#### POST /api/v1/request-history/delete/multiple

Delete multiple request-history entries by identifier.

**Permission:** TenantAdmin

```json
{
  "Ids": ["req_abc123", "req_def456"]
}
```

- At most 1000 ids; more is rejected with `400` (`Data.Code` `CollectionLimitExceeded`) and nothing is deleted. `Skipped` has one entry per id that was not deleted, so it is bounded by the request.
- Response: `200 OK` - `DeleteMultipleResult`

#### POST /api/v1/request-history/delete/by-filter

Delete all request-history entries matching the supplied filters within the caller's scope.

**Permission:** TenantAdmin

```json
{
  "Method": "GET",
  "Route": "/api/v1/status",
  "FromUtc": "2026-05-01T00:00:00Z",
  "ToUtc": "2026-05-02T00:00:00Z"
}
```

- Response: `200 OK` - `DeleteMultipleResult`

---

### Account Usage

Account usage is owned by tenant + host + runtime + opaque account key. Captains
subscribe to that account; a shared account is never counted once per captain.
Reads require authentication and use the caller's tenant. A global administrator
may explicitly select `tenantId`; omitting it still selects only the current tenant.
Foreign captain and Harbor identifiers return 404 before secondary input validation.

| Method | Path | Result |
|---|---|---|
| GET | `/api/v1/usage/snapshots` | `EnumerationResult<UsageSnapshotView>` |
| GET | `/api/v1/usage/latest` | Paged account groups, last good windows and separate latest failure |
| POST | `/api/v1/captains/{id}/usage/capture` | 202 queued receipt, or 200 original passive observation |
| GET | `/api/v1/usage/series` | `UsageSeriesResult` |
| GET | `/api/v1/usage/missions` | Paged mission rows and coverage |
| GET | `/api/v1/usage/pricing` | `UsagePricingStatus` of the optional Weathertop rate catalog |
| POST | `/api/v1/usage/pricing/refresh` | Refresh the rate cards now (administrators); returns `UsagePricingStatus` |

Usage cost: while `Weathertop.Enabled` is on, the series, missions and token-usage summary reads also carry
`EstimatedCost` (API-equivalent USD at published rates, computed locally) and `Cost` (`UsageCost`: the displayed USD
amount, reported where the harness gave one, otherwise estimated, with `Basis`, coverage and `Partial`), plus `Pricing`
(rate source) and, on the summary, `CostByProvider`. While it is off those fields are null. `ReportedCost` is unchanged.
See [USAGE_COST.md](USAGE_COST.md) for the dimension mapping, model matching and the full contract.

`Captain.UsageCaptureHarborId` is a nullable credential-host selection, independent
of mission placement. Captain responses (REST, MCP and WebSocket payloads) also carry two read-only 1.6.0 fields
derived from it: `LaunchHarborId`, the Harbor the captain launches on for runtime login purposes (null for the Admiral
host, the same rule login binding enforces), and `LaunchesOnAdmiral` (true when `LaunchHarborId` is null). A login
picker offers only logins whose `HarborId` equals `LaunchHarborId`. Both are ignored on input. Dashboard, TUI and mobile captain editors expose it. Omitted
PUT fields keep the choice; explicit null restores automatic current-dock or
standalone-Admiral resolution. An idle captain in a split deployment needs a saved
credential Harbor. Migration 114 adds the nullable column on every provider.

For manual capture, `{ "HarborId": "hbr_example" }` selects and saves a same-tenant
Harbor for subsequent scheduled reads without overwriting mission or dock state.
An empty body uses the saved choice. Unresolved selection returns 409 with
`Data.Code: "HostUnresolved"` and recovery guidance. A disabled Harbor returns 409
`HostDisabled`; a disconnected selected Harbor returns 503 `HostUnavailable`.
A first manual read bypasses startup jitter; observed cooldowns, provider backoff
and single-flight leases still apply. A connected Harbor must advertise
`usage-probe` and have the runtime signed in locally.

Identity filters are `captainId`, `harborId`, `hostId`, `runtime`, `provider` and
`accountKey`. `maxResults` defaults to 25 and is bounded to 1..100.
Latest additionally accepts `captainIds`, a comma-separated batch of 1..100
unique nonempty captain IDs. Every ID must belong to the selected tenant;
missing/foreign IDs return 404 before secondary filters are parsed. Empty batches,
duplicates, more than 100 IDs, or combining `captainIds` with `captainId` return 400.
The filter is applied before account pagination. Shared accounts appear once and
keep their full tenant-scoped member list. Captains without observations produce
no row, not zero usage. The batch does not disable paging: request `maxResults=100`
and follow `ContinuationToken` when a selected captain has multiple account contexts.
Split visible pages larger than 100 captains into bounded batches. The other
usage endpoints reject this latest-only filter with 400.

Ranges use UTC ISO-8601 `from` and `to`, inclusive start and exclusive end.
Snapshots default to the last 24 hours; series and missions require both dates.
Latest has no implicit date cutoff: old observations remain visible with their original
age and stale flag. Explicit dates still restrict latest observations. Latest supports
`sortBy=captainId|hostId|runtime|limits|updated|interval|resets` (default `updated`) and
`sortDirection=ascending|descending` (default descending), before paging, with stable
account ID tie-breaking. `resets` (1.7.0) orders by the soonest reset among the account's limit windows; accounts
that report no reset time come last in either direction. The legacy `totalTokens` default maps to `updated`.
`UsageSnapshotView.AccountId` is the stable persisted `ust_` account-state ID;
`Id` remains the selected observation ID for compatibility. `UsageSnapshotView.LoginId`
(1.6.0) is the runtime login the shown observation was captured under (for latest,
the observation the windows come from), or null for the host default login and for
observations stored before migration 150. Unlike `CaptainIds`, it does not follow a
captain that was later bound to another login.

Migration 116 makes capture atomic across the raw observation, latest account state
and durable captain links on every database provider. Requested/effective intervals
and the capture-context fingerprint are stored with account state. After a restart,
an identity-less failure can update a uniquely matching persisted account while
retaining its provider, last-good windows and observation timestamp. Ambiguous or
changed credential contexts never invent an account identity. Upgrade recovers
missing latest projections from retained raw observations and backfills captain
links. Original observation dates are retained. Keep the configured database on
persistent storage; rebuilding an empty database cannot recover deleted history.

Invalid, reversed and over-90-day ranges return 400. Missions also require
`provider`. Empty reads return zero rows or points, never zero utilization samples.

Series accept `metric=limits|tokens`, `groupBy=provider|account` and
`bucketMinutes=5|60|360`. Limits retain separate account/window/model series;
percentages are never summed across accounts. Token totals use each recorded ID
once and use completion time. Cached tokens are not added again to TotalTokens.
Unknown costs remain null and different currencies are not summed. Missing account
attribution stays unattributed; an account filter excludes those records and reports
coverage. Mission drill-down is correlation, not evidence of quota consumption. A window
filter on tokens identifies quota context; token records are not allocated to quota
windows, and coverage explains that distinction. Hourly rollups crossing a requested
bucket boundary are omitted with a coverage warning; align historical bounds to UTC
hours for complete coverage. Historical Harbor-filtered rollups are omitted because
the retained rollup model has no Harbor attribution.

Capture requires tenant administration. An empty request body is accepted;
optional `HarborId` must match the resolved allowed host. Repeated requests while
an attempt is active join its JobId. The receipt contains `JobId`, `Status`,
`JoinedExisting` and `NextEligibleUtc`. Disabled capture returns 409, cooldown 429
with `Retry-After`, and unavailable host 503. Authentication failure is 401 and
insufficient role is 403. Errors use `ApiErrorResponse`; accepted probe failures
are recorded asynchronously rather than changing a previously returned 202.
Ordinary reads, series and events never contain raw excerpts or credentials.

#### Enumerate requests, settings and retained history

`POST /api/v1/usage/snapshots/enumerate`, `/latest/enumerate` and
`/missions/enumerate` accept a `UsageQuery` JSON body and return exactly the same
paged response as their GET equivalents. An empty body selects the same defaults;
missions still requires dates and provider. Querystring filters are not merged into
a POST body. A series request has no POST enumerate twin.

```http
POST /api/v1/usage/missions/enumerate
X-Token: {{sessionToken}}
Content-Type: application/json

{"FromUtc":"2026-11-01T00:00:00Z","ToUtc":"2026-11-02T00:00:00Z","Provider":"anthropic","MaxResults": 25}
```

Capture settings on captain create/update/read are `UsageCaptureEnabled`
(nullable; omitted/null inherits enabled), `UsageCaptureActive` (effective read-only
value), `UsageCaptureIntervalSeconds` (default 300, clamped 60..86400),
`UsageCaptureMode` (`Auto`, `Disabled`, `Custom`), `UsageCaptureCommand` and
`UsageCaptureHarborId`. Disabled mode always wins. Omitted update fields preserve
stored choices; explicit null on the Harbor restores automatic resolution.
Custom requires an administrator-supplied executable/argument JSON contract;
leaving Custom clears the command. The global `UsageCapture` settings are
GlobalAdmin-only: inherited Enabled and AllowPtyFallback default on,
MinimumIntervalSeconds=60, ProbeTimeoutSeconds=20, MaximumConcurrentProbes=4,
MaximumConcurrentProbesPerHost=1, MaximumBackoffSeconds=3600,
MaximumExcerptBytes=2048, RawSnapshotRetentionDays=7 and RollupRetentionDays=90.
A settings file without DefaultsRevision is stamped with revision 2 on load;
an Enabled or AllowPtyFallback value it states is kept (since 1.6.0; earlier
builds reset them to inherit once).

At most 576 points per series and 20 series are returned. More accounts set
`Coverage.SeriesTruncated`; narrow filters rather than treating the visible subset
as all usage. The 5-minute resolution is rejected outside raw retention. Older
60/360-minute limit views use hourly rollups and set `Resolution: "hourly"`.
Retention consumes closed UTC hours in bounded atomic batches: contributions and
raw deletion commit together, including on retries and late arrivals. Numeric
means are weighted by the number of numeric percentages, not status-only samples.
Raw rows may be kept up to one extra hour to avoid splitting the raw cutoff hour.
Rollups older than the configured 90-day cutoff expire separately. Latest-state
observation timestamps are never refreshed by retention. No continuous coverage
seconds are inferred from instantaneous samples; null coverage remains unknown.

Mission rows and tokens are retained independently of quota history. Missing
mission metadata can represent a deleted mission; a row's MissionUrl is then null.
If token records were removed, the drill-down cannot reconstruct their totals from
quota percentages. Coverage describes stored records only, not external account
work or deleted consumption. Different hosts using the same provider subscription
remain separate host-local identities.

Find host identities in **Activity > Captain Usage**, in the Host ID column of Account Limits,
with its copy button. The Account filter shows captured pseudonymous account
aliases; applying a selection preserves its full key in the URL. These keys are
not provider emails/account IDs. The table shows Captain ID, Host ID, Runtime,
Limits, Updated and Interval; shared accounts keep all member captain links.
**Activity > Captain Usage** holds quota and completion-token charts; **Token
Usage** has the token charts. These are peer Activity tabs.

The root Postman collection's Usage folder includes all read/enumerate forms,
queued/passive capture, invalid/foreign/unauthenticated reads and administrator,
disabled, cooldown and offline capture fixtures. Set its variables locally; negative
capture requests require dedicated fixture captains and a read-only session token.
The collection does not create these fixtures or contain real credentials.

### Token Usage

Armada records per-model token usage for every mission run and conversation turn. Counts are normalized across providers: `input` covers prompt tokens, `output` covers completion tokens, `cached` is the cache-read subset of input (informational), and `total` is input + output. Counts are measured where the runtime reports usage (for example Claude Code's `output_tokens`) and estimated from text length otherwise; estimated records set `estimated: true` and are counted in the summary's `estimatedCount`.

#### GET /api/v1/token-usage/summary

Return token usage aggregated into time buckets (each with a per-model breakdown), a whole-window per-model aggregate ordered most-used first, and grand totals. This is the data behind the dashboard Token Usage charts.

**Permission:** Authenticated

- Query: `fromUtc`, `toUtc`, `bucketMinutes` (fractional allowed, at most 527040), `modelLimit` (1 to 100, default 10), `model`, `runtime`, `source`, `sourceId`, `vesselId`, `captainId`, `harborId`, `tenantId`, `userId`
- `harborId` keeps the usage of work that ran on that Harbor (mission runs, chat and conversation turns
  launched there)
- Defaults: last 24 hours, 15-minute buckets
- `source` is one of `mission`, `chat`, `synthetic` (records from before 2.0.0 may also say `planning`)
- At most 1000 buckets: a window and `bucketMinutes` that would produce more are rejected with `400` (`Data.Code` `CollectionLimitExceeded`, `Data.Field` `Buckets`) before any record is read
- `byModel` lists the `modelLimit` most-used models (total tokens, then name); the remaining models are summed into `otherModels` (model `(other)`), and `otherModelCount` says how many. Each bucket's `models` lists only those top models, with its own `otherModels`/`otherModelCount`, so `byModel` plus `otherModels` always adds up to the totals
- Response: `200 OK` - `TokenUsageSummaryResult` (fields: `fromUtc`, `toUtc`, `bucketMinutes`, `recordCount`, `estimatedCount`, `syntheticCount`, `inputTokens`, `outputTokens`, `cachedTokens`, `totalTokens`, `modelLimit`, `modelCount`, `otherModelCount`, `otherModels`, `buckets[]`, `byModel[]`)

#### POST /api/v1/token-usage/synthetic

**Permission:** Global admin only. Imports screenshot history without model execution.
Body: `{ "BatchId": "demo-unique", "Records": [{ "Model": "demo", "Runtime": "mux", "CreatedUtc": "2026-10-01T12:00:00Z", "InputTokens": 1000, "OutputTokens": 200, "CachedTokens": 400 }] }`.

Batch IDs are 1–80 alphanumeric/dash/underscore characters; 1–500 records per request, timestamps within the past 366 days, counts 0–1,000,000,000. Server assigns tenant/user, synthetic source, source ID, estimated flag, and deterministic IDs. Total equals input + output; cached tokens are informational. Identical retries return existing counts; changed content returns 409. Invalid input returns 400 before writes. Response includes batch/source IDs, created/existing counts, UTC bounds, and total tokens. SDK: `client.TokenUsage.ImportSyntheticAsync`; TypeScript: `importSyntheticTokenUsage`.

Daily heatmaps request explicit UTC dates and `bucketMinutes=1440`. `syntheticCount` identifies included synthetic rows; `sourceId` filters a particular batch. See [generator procedure](../archive/TOKEN_USAGE_HEATMAP.md).

#### GET /api/v1/token-usage

List token-usage records in the caller's scope.

**Permission:** Authenticated

- Query: `maxResults` (1-500, default 25), `skip`, `continuationToken`, `model`, `runtime`, `source`, `sourceId`, `vesselId`, `captainId`, `harborId`, `fromUtc`, `toUtc`
- Response: `200 OK` - `EnumerationResult<TokenUsageRecord>`

#### POST /api/v1/token-usage/enumerate

The same page with the filters in a JSON body.

**Permission:** Authenticated (scoped like the GET)

- Request body: `TokenUsageQuery` (optional): `TenantId`, `UserId`, `Model`, `Runtime`, `Source`, `SourceId`, `VesselId`, `CaptainId`, `HarborId`, `FromUtc`, `ToUtc`, `MaxResults` (1-500, default 25), `Skip`, `ContinuationToken`. Querystring values override the body.
- Response: `200 OK` - `EnumerationResult<TokenUsageRecord>`

#### POST /api/v1/token-usage/delete/by-filter

Delete all token-usage records matching the supplied filters within the caller's scope.

**Permission:** Authenticated

```json
{
  "Model": "claude-sonnet-4",
  "Source": "mission",
  "FromUtc": "2026-05-01T00:00:00Z",
  "ToUtc": "2026-05-02T00:00:00Z"
}
```

- Response: `200 OK` - `DeleteMultipleResult`

---

### OpenAPI Discovery

Armada publishes live REST metadata for both human and machine consumers.

#### GET /openapi.json

Return the OpenAPI 3.1 document of this server. It is the source for generated clients and for the API Explorer.

**Permission:** NoAuthRequired

```bash
curl -s http://localhost:7890/openapi.json -o armada-openapi.json
```

The Python client in `sdk/python` is generated from it, with the generator settings in `sdk/python/generator`.

The document is made from the routes and types of the running server, so fetch it from the version you will call. What it
holds:

- **Bodies.** Each request and each answer refers to a schema under `components.schemas`. Property names are the PascalCase
  names the server sends, enums list their names, and dates are `date-time` strings in UTC.
- **`Input` schemas.** A type that is used both ways has two schemas: `Fleet` is what the server sends, and `FleetInput` is
  what a request may send. In `Fleet`, `required` lists the properties that are always present; the others are left out
  when they are null. `FleetInput` requires little and leaves out what the server computes.
- **Pages.** A list answer is `EnumerationResultOf` and the type, for example `EnumerationResultOfFleet`. Every list read
  with `GET` declares `maxResults`, `skip` and `continuationToken`.
- **Operation ids.** An id is the method and the path after `/api/v1/`, with `By` before each path parameter:
  `GET /api/v1/missions/{id}/captain-selection` is `getMissionsByIdCaptainSelection`. An id changes only when its route
  does, so it is safe to name client methods after it.
- **Errors.** Each operation has a `default` answer with the schema `ApiErrorResponse`. `Error` is the category and
  agrees with the HTTP status. `Data.Code`, when present, is the exact reason; the schema `ErrorCode` lists the codes with
  what each means. Accept a code you do not know, because a later release may add some. A few sign-in and Mux routes
  answer an error with their own result type, which they declare.
- **Credentials.** Operations that need a caller list the schemes `Bearer` (`Authorization: Bearer` with a credential's
  token) and `Session` (a session in `X-Token`); send one of them. An empty `security` list means that no credential is
  needed.
- **Files.** Backups, tenant exports and black box downloads are `application/zip`, briefs are `text/markdown`, and a
  stored black box object has the content type it was stored with.

#### GET /swagger

Return the interactive Swagger UI for the same document.

**Permission:** NoAuthRequired

---

## Per-Step Captain Selection

Employees can carry an ordered captain hierarchy or a legacy default captain, and dispatch can dictate which captain runs each pipeline step, with a capability-tier fallback when that captain is busy. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) for the full model.

- `POST /api/v1/employees` and `PUT /api/v1/employees/{id}` accept and return `defaultCaptainId` (a `cpt_` id). An invalid captain id is rejected with `400`. `PUT` changes it only when the body carries the field: an omitted value keeps it, and an explicit null or empty string clears it.
- `POST /api/v1/voyages` accepts `captainAssignments`, an array of `{ employeeName, captainId, fallbackTier, strictCaptain }` binding each pipeline step (employee) to a preferred captain and a fallback tier (`Economy` | `Standard` | `Premium`). Each entry in `missions` may also carry `requestedCaptainId` and `tier`. The overrides are stored on the voyage and resolved at assignment time, including for fan-out missions.
- Mission reads (`GET /api/v1/missions/{id}`, enumerate, summaries) include both `requestedCaptainId` (the preferred captain) and `captainId` (the captain that actually ran).

## Data Types

### Models

#### TenantMetadata

A tenant in the multi-tenant system.

```json
{
  "Id": "ten_abc123",
  "Name": "Acme Corp",
  "Active": true,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `ten_` prefix |
| `Name` | string | `"My Tenant"` | Tenant name |
| `Active` | bool | true | Whether tenant is active |
| `State` | string | `Active` | `Active`, `Suspended` or `PendingDeletion` (2.0.0). Sign-in and tokens work only while it is `Active` |
| `StateReason` | string? | null | Why the state was last changed |
| `StateChangedUtc` | datetime? | null | When it was last changed (UTC) |
| `DeletionScheduledUtc` | datetime? | null | When a `PendingDeletion` tenant is purged (UTC) |
| `TimeZone` | string? | null | IANA time zone in which the days of [Insights](#insights) begin. Null is UTC |
| `IsProtected` | bool | false | Protected tenants cannot be deleted directly |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### UserMaster

A user in the multi-tenant system. Passwords are stored salted and stretched (see [Password Storage](#password-storage)) and redacted in API responses.

```json
{
  "Id": "usr_abc123",
  "TenantId": "default",
  "Email": "admin@armada",
  "PasswordSha256": "********",
  "FirstName": "Jane",
  "LastName": "Doe",
  "IsAdmin": false,
  "IsTenantAdmin": false,
  "IsProtected": false,
  "Active": true,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `usr_` prefix |
| `TenantId` | string | `"default"` | Parent tenant |
| `Email` | string | `"admin@armada"` | Email address (unique within tenant) |
| `PasswordSha256` | string | none | Stored password hash (redacted in responses). On create/update, send `Password` (plaintext) or the hex SHA-256 of the password here |
| `FirstName` | string? | null | First name |
| `LastName` | string? | null | Last name |
| `Locale` | string? | null | Language of the person, taken from the first client they sign in with; what employees write for them is in it. Null means English |
| `IsAdmin` | bool | false | Global system admin privileges |
| `IsTenantAdmin` | bool | false | Tenant-scoped admin privileges |
| `IsProtected` | bool | false | Protected users cannot be deleted directly |
| `Active` | bool | true | Whether user is active |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### Credential

A credential: a session, a token, or a Harbor's.

```json
{
  "Id": "crd_abc123",
  "TenantId": "default",
  "UserId": "default",
  "Name": "My API Token",
  "Kind": "Personal",
  "Scope": null,
  "ExpiresUtc": null,
  "BearerToken": "armada_personal_...",
  "LastUsedUtc": null,
  "IsProtected": false,
  "Active": true,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `crd_` prefix |
| `TenantId` | string | `"default"` | Parent tenant |
| `UserId` | string | `"default"` | Owning user |
| `Name` | string? | null | Friendly name |
| `Kind` | string | from the route | `Session`, `Personal`, `Harness`, `Harbor` or `Provisioning` |
| `Scope` | string? | null | The Harbor id of a `Harbor` credential |
| `ExpiresUtc` | datetime? | null | When it stops working; null for never |
| `Client` | string? | null | The client that opened a session |
| `IssuedBeforeUpgrade` | bool | false | The value comes from a 1.x database, which held it in the clear. Replace it |
| `LastUsedUtc` | datetime? | null | Last use, to within a few minutes |
| `BearerToken` | string? | null | The value, only in the answer that creates or replaces it. `********` elsewhere |
| `IsProtected` | bool | false | Protected credentials cannot be deleted directly |
| `Active` | bool | true | Whether credential is active |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### AuthContext

Represents the authenticated identity context resolved from any authentication method.

```json
{
  "IsAuthenticated": true,
  "TenantId": "default",
  "UserId": "default",
  "IsAdmin": true,
  "IsTenantAdmin": true,
  "AuthMethod": "Bearer"
}
```

| Field | Type | Description |
|---|---|---|
| `IsAuthenticated` | bool | Whether the request is authenticated |
| `TenantId` | string? | Tenant identifier |
| `UserId` | string? | User identifier |
| `IsAdmin` | bool | Global system admin privileges |
| `IsTenantAdmin` | bool | Tenant-scoped admin privileges |
| `AuthMethod` | string? | `"Bearer"`, `"Session"`, `"Run"` (a run token), or null |
| `CredentialId` | string? | Credential used for bearer-token authentication, when available |
| `PrincipalDisplay` | string? | Human-readable principal label for diagnostics and request history |
| `PasswordChangeRequired` | bool | The account has no password yet, after a sign-in with a one-time code (a flag only; routes keep working) |
| `ConversationId` | string? | Conversation of the turn a run token belongs to |
| `MissionId` | string? | Mission a run token belongs to |
| `MissionCaptainId` | string? | Captain the mission's run token was minted for |
| `RunTokenId` | string? | Run token the call was made with |
| `TurnId` | string? | Turn the run token belongs to |
| `EmployeeId` | string? | Employee the run acts as |
| `LineageId` | string? | Lineage (`lin_`) the run belongs to |
| `CredentialKind`, `CredentialScope`, `CredentialClient`, `CredentialExpiresUtc` | string?, string?, string?, datetime? | Kind of the credential (null for a run token), the Harbor id of a Harbor token, the client that opened a session, and when it ends |
| `ElevatedUntilUtc` | datetime? | When the elevation of the session ends (UTC); null without a fresh one |
| `IsRelayed` | bool | The call arrived through the Proxy |
| `BlockedTenantState`, `BlockedTenantReason` | string? | Set only when a password was right and the tenant is not `Active` |
| `RefusalCode`, `RefusalMessage` | string? | Why a run token was refused (`RunEnded`, `Frozen`), on an unauthenticated context |

---

Role semantics:

- `IsAdmin = true`: global system-wide admin with access to every tenant and object.
- `IsAdmin = false`, `IsTenantAdmin = true`: tenant-scoped admin with full access inside that tenant.
- `IsAdmin = false`, `IsTenantAdmin = false`: regular user limited to read-only tenant visibility plus self-service on their own user account and credentials.

Immutable update fields:

- `Id`, creation timestamps, ownership identifiers (`TenantId`, `UserId` where applicable), and `IsProtected` are preserved server-side on update routes.

---

#### WhoAmIResult

Result of `GET /api/v1/whoami`.

```json
{
  "Tenant": { ... },
  "User": { ... }
}
```

| Field | Type | Description |
|---|---|---|
| `Tenant` | [TenantMetadata](#tenantmetadata) | Tenant information |
| `User` | [UserMaster](#usermaster) | User information (password redacted) |
| `PasswordChangeRequired` | bool | The account has no password yet, after a sign-in with a one-time code. Clients ask for one with `PUT /api/v1/account/password` |

---

#### AuthenticateResult

Result of `POST /api/v1/authenticate`.

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether authentication succeeded (`false` with HTTP 401 on bad credentials) |
| `Token` | string \| null | Session for the `X-Token` header |
| `ExpiresUtc` | string \| null | ISO 8601 token expiry |
| `PasswordChangeRequired` | bool | Same advisory flag as on [WhoAmIResult](#whoamiresult) |
| `GeneratedPassword` | bool | True on the first sign-in with the password that the Admiral made for itself. The file that held it is gone now |
| `AccountState` | string \| null | On a `403`: the password was right, but the tenant is `Suspended` or `PendingDeletion` |
| `StateReason` | string \| null | With `AccountState`: the reason the operator gave |
| `PortalUrl` | string \| null | With `AccountState`: the account portal where the owner can resolve it |

---

#### AuthenticateRequest

Request body for `POST /api/v1/authenticate`.

| Field | Type | Required | Description |
|---|---|---|---|
| `TenantId` | string | With `Password` | Tenant identifier |
| `Email` | string | With `Password` | User email address |
| `Password` | string | No | Plaintext password |
| `Code` | string | No | One-time sign-in code, in place of the three above |
| `Client` | string | No | `Dashboard`, `Cli`, `Tui`, `Mobile` or `VsCode`. A client that names none is treated like the CLI |
| `Locale` | string | No | Language the client shows. It becomes the language of a person who has none; without it `Accept-Language` is used |
| `ElevationSecret` | string | No | A secret of at least 32 characters that can elevate this session later, for a client that unlocks it with a fingerprint or face |

---

#### TenantLookupRequest

Request body for `POST /api/v1/tenants/lookup`.

| Field | Type | Required | Description |
|---|---|---|---|
| `Email` | string | Yes | Email address to look up |
| `MaxResults` | int | No | Tenants per page, 1 to 1000 (default 10) |
| `Skip` | int | No | Records to pass over from the start (default 0) |
| `ContinuationToken` | string | No | Token of the last result, to read the next page; not with `Skip` |

---

#### TenantLookupResult

Result of `POST /api/v1/tenants/lookup`: one page of the tenants matching the email.

| Field | Type | Description |
|---|---|---|
| `Tenants` | array | One page of `{ Id, Name }` entries matching the email (at most `MaxResults`) |
| `MaxResults` | int | Most tenants in a page, as used |
| `Skip` | int | Records passed over, or null when a token was followed |
| `ContinuationToken` | string | Reads the next page, or null on the last one |
| `TotalRecords` | long | Matching tenants across every page |

---

#### OnboardingRequest

Request body for `POST /api/v1/onboarding`.

| Field | Type | Required | Description |
|---|---|---|---|
| `TenantId` | string | Yes | Tenant to join |
| `Email` | string | Yes | Email address |
| `Password` | string | Yes | Plaintext password |
| `FirstName` | string? | No | First name |
| `LastName` | string? | No | Last name |

---

#### OnboardingResult

Result of `POST /api/v1/onboarding`.

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether onboarding succeeded |
| `Tenant` | [TenantMetadata](#tenantmetadata)? | Created/joined tenant |
| `User` | [UserMaster](#usermaster)? | Created user (password redacted) |
| `Credential` | [Credential](#credential)? | Created credential with bearer token |
| `ErrorMessage` | string? | Error message if failed |

---

#### Fleet

A named collection of repositories under management.

```json
{
  "Id": "flt_abc123",
  "Name": "Production Fleet",
  "Description": "Production repositories",
  "Active": true,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `flt_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `Name` | string | `"My Fleet"` | Fleet name |
| `Description` | string? | null | Fleet description |
| `Active` | bool | true | Whether fleet is active |
| `DefaultPipelineId` | string? | null | Default pipeline for dispatches to this fleet (a vessel setting overrides it; null uses `WorkerOnly`) |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### Vessel

A git repository registered with Armada.

```json
{
  "Id": "vsl_abc123",
  "FleetId": "flt_abc123",
  "Name": "MyRepo",
  "RepoUrl": "https://github.com/org/repo.git",
  "LocalPath": "/home/user/.armada/repos/MyRepo",
  "WorkingDirectory": null,
  "DefaultBranch": "main",
  "ProjectContext": null,
  "StyleGuide": null,
  "EnableModelContext": true,
  "ModelContext": null,
  "HasGitHubTokenOverride": false,
  "LandingMode": null,
  "BranchCleanupPolicy": null,
  "Active": true,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `vsl_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `FleetId` | string? | null | Parent fleet ID |
| `Name` | string | `"My Vessel"` | Vessel name |
| `RepoUrl` | string? | null | Remote repository URL |
| `LocalPath` | string? | null | Local path to bare repository clone |
| `WorkingDirectory` | string? | null | Local working directory for merge on completion |
| `DefaultBranch` | string | `"main"` | Default branch name |
| `ProjectContext` | string? | null | Project context describing architecture, key files, and dependencies |
| `StyleGuide` | string? | null | Style guide describing naming conventions, patterns, and library preferences |
| `EnableModelContext` | bool | true | Whether model context accumulation is enabled |
| `ModelContext` | string? | null | Agent-accumulated context about this repository |
| `HasGitHubTokenOverride` | bool | false | Indicates whether a per-vessel GitHub token override is stored. The raw override value is never returned by the API. |
| `LandingMode` | [LandingModeEnum](#landingmodeenum)? | null | Per-vessel landing policy override (null = use global setting) |
| `BranchCleanupPolicy` | [BranchCleanupPolicyEnum](#branchcleanuppolicyenum)? | null | Per-vessel branch cleanup policy override (null = use global setting) |
| `DefinitionOfDoneEnabled` | bool | false | When true, the build and unit-test commands below run inside a mission's own checkout before acceptance; a failure blocks landing with a classified reason (Compile/TestFail/Timeout/Infra) |
| `DefinitionOfDoneBuildCommand` | string? | null | Shell command that builds the project inside the mission checkout (e.g. `dotnet build`); a non-zero exit classifies as Compile |
| `DefinitionOfDoneTestCommand` | string? | null | Shell command that runs unit tests inside the mission checkout (e.g. `dotnet test`); a non-zero exit classifies as TestFail |
| `DefinitionOfDoneTimeoutSeconds` | int | 1800 | Per-phase timeout in seconds (clamped to [30, 7200]); exceeding it classifies as Timeout |
| `TestCommand` | string? | null | Command that runs the tests, in place of the detected one |
| `LintCommand` | string? | null | Command that lints, in place of the detected one |
| `AuditCommand` | string? | null | Command that audits dependencies, in place of the detected one |
| `WorkerEnvelope` | object? | null | Default eligibility envelope for this vessel's Software Engineer missions (docs/MODEL_HETEROGENEITY.md 3.3); null means no envelope and routing is unchanged. Fields (all optional): `maxFiles` (1-1000) and `maxSteps` (1-1000) guide the Principal Architect's slicing and the Code Reviewer; `minServedContextTokens` (1-100,000,000) and `requiredTools` (`tools`, `mcp`) restrict which captains may run the Software Engineer stage (only captains whose model profile records at least that served context and those capabilities are eligible). An envelope that sets nothing is stored as null. Out-of-range values or unknown tools are rejected on create/update with `400`. Missions may tighten it, never loosen it |
| `Active` | bool | true | Whether vessel is active |
| `DefaultPipelineId` | string? | null | Default pipeline for dispatches to this vessel (overrides the fleet setting; null uses `WorkerOnly`) |
| `PreferredHarborId` | string? | null | Preferred Harbor (host runner) for this vessel's missions; null lets the router choose |
| `RequiredCapabilities` | string? | null | Comma-separated capabilities a Harbor must advertise to run this vessel's missions (for example `claude,gh`) |
| `GitHubTokenOverrideInput` | string? | null | Write-only: supply a per-vessel GitHub token on create/update. Never returned; see `HasGitHubTokenOverride` |
| `MaxParallelVoyages` | int | 1 | Admitted voyage groups on this vessel, including review and landing; 0 is unlimited; clamped to 0..1000 (negative becomes 1) |
| `MaxParallelMissionsPerVoyage` | int | 4 | Running missions per voyage (Assigned/InProgress); 0 is unlimited; same bounds |
| `SerializeOverlappingMissions` | bool | true | Chain a mission whose likely files overlap those of an active mission, instead of running both at once |
| `BlackBoxRetentionDays` | int? | null | Days black box entries of this vessel are kept, 0 to 3650 (0 is forever); null uses the server setting |
| `ReleasePublisher` | string | `Agent` | Who publishes its releases: `Agent`, `WorkflowDispatch` or `WorkflowOnTag`. See [PUBLISHING.md](PUBLISHING.md) |
| `ReleaseWorkflow` | string? | null | File name of the publishing workflow, such as `release.yml` |
| `RequirePassingChecksToLand` | bool | false | Landing requires at least one passing structured check for the branch or mission |
| `ProtectedBranchPatterns` | string[] | [] | Protected-branch glob or exact-match patterns |
| `RequirePullRequestForProtectedBranches` | bool | false | Work lands on a protected branch only through a pull request or the merge queue; see [MERGING.md](MERGING.md#protected-branches) |
| `ReleaseBranchPrefix` | string | `"release/"` | Prefix that classifies release branches |
| `HotfixBranchPrefix` | string | `"hotfix/"` | Prefix that classifies hotfix branches |
| `RequireMergeQueueForReleaseBranches` | bool | false | Work of a release branch lands only through the merge queue; see [MERGING.md](MERGING.md#protected-branches) |
| `SecretScanEnabled` | bool | false | Run built-in secret detection in the pre-land scanner |
| `ProtectedPathPatterns` | string[] | [] | File-path globs the pre-land scanner blocks a mission from touching (for example `.github/**`) |
| `PrivateIdentifierDenylist` | string[] | [] | Private identifiers the pre-land scanner blocks from added diff lines |
| `AutoLandEnabled` | bool | false | Gate unattended landing on the auto-land predicate below |
| `AutoLandMaxFiles` | int | 0 | Maximum changed files that may auto-land (0 = no limit) |
| `AutoLandMaxLines` | int | 0 | Maximum changed lines (added + removed) that may auto-land (0 = no limit) |
| `AutoLandPathAllowGlobs` | string[] | [] | When non-empty, a mission touching any path outside these globs holds for review |
| `AutoLandPathDenyGlobs` | string[] | [] | A mission touching any matching path never auto-lands |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### Voyage

A batch of related missions tracked together.

```json
{
  "Id": "vyg_abc123",
  "Title": "API Hardening",
  "Description": "Security improvements across the API",
  "Status": "InProgress",
  "SelectedPlaybooks": [
    {
      "PlaybookId": "pbk_abc123",
      "DeliveryMode": "InlineFullContent"
    }
  ],
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "CompletedUtc": null,
  "LastUpdateUtc": "2026-03-07T12:00:00Z",
  "AutoMergePullRequests": null,
  "LandingMode": null
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `vyg_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `Title` | string | `"New Voyage"` | Voyage title |
| `Description` | string? | null | Voyage description |
| `Status` | [VoyageStatusEnum](#voyagestatusenum) | `Open` | Current status |
| `SelectedPlaybooks` | array\<[SelectedPlaybook](#selectedplaybook)\> | `[]` | Ordered playbook selections recorded on the voyage |
| `PipelineId` | string? | null | Pipeline the voyage ran (2.0.0). Server-owned |
| `CaptainAssignments` | array | `[]` | [CaptainAssignmentOverride](#captainassignmentoverride) rows chosen at dispatch, one per employee |
| `ApprovalOptions` | object? | null | [Approvals](#per-run-approvals) chosen for this run |
| `JudgeStrength` | string? | null | Judge strength rule copied from the pipeline; null is no rule |
| `MaxArchitectSlices`, `MaxParallelSlices` | int? | null | Slice limits copied from the pipeline; null uses the server, 0 is no limit |
| `LineageId`, `Hop`, `LineageDepth` | string?, int, int | null, 0, 0 | [Lineage](#lineages) (`lin_`) of the voyage, and the hand-offs and employee runs between its start and this voyage. Server-owned |
| `Assigned`, `OverlapWarnings`, `BriefLintWarnings`, `RoutingAdvice` | array? | null | Only in the answer to a dispatch: who does each mission (the first 100), and warnings (at most 50 each) |
| `SourceConversationId` | string? | null | Conversation this voyage was dispatched from (2.0.0 renamed `SourcePlanningSessionId`; a carried session keeps its `psn_` id) |
| `SourceMessageId` | string? | null | Conversation message the dispatch was created from (2.0.0 renamed `SourcePlanningMessageId`) |
| `RequestedByEmployeeId`, `AllowedCaptainSetId`, `LandingHeld` | string?, string?, bool | null, null, false | As on a [Mission](#mission), for every mission of the voyage (2.0.0). Server-owned |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `CompletedUtc` | datetime? | null | Completion timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |
| `AutoMergePullRequests` | bool? | null | Per-voyage auto-merge override for pull requests opened by the `PullRequest` landing mode (null = use the global setting) |
| `LandingMode` | [LandingModeEnum](#landingmodeenum)? | null | Per-voyage landing policy override (null = use vessel/global setting) |
| `IsEvaluation` | bool | false | Evaluation work (fixture battery, model evaluation), set at dispatch. Every mission of the voyage inherits it |
| `LastBlackBoxEntryId` | string? | null | The voyage's current [black box](#black-box) entry (`bbx_`), set when the voyage fails |

---

#### Mission

An atomic unit of work assigned to a captain.

```json
{
  "Id": "msn_abc123",
  "VoyageId": "vyg_abc123",
  "VesselId": "vsl_abc123",
  "CaptainId": "cpt_abc123",
  "Title": "Fix login bug",
  "Description": "The login form does not validate email addresses",
  "Status": "InProgress",
  "Mode": "Implementation",
  "Priority": 100,
  "SelectedPlaybooks": [
    {
      "PlaybookId": "pbk_abc123",
      "DeliveryMode": "InstructionWithReference"
    }
  ],
  "PlaybookSnapshots": [
    {
      "PlaybookId": "pbk_abc123",
      "FileName": "CSHARP_BACKEND_ARCHITECTURE.md",
      "DeliveryMode": "InstructionWithReference",
      "ResolvedPath": "C:\\Armada\\runtime\\playbooks\\msn_abc123\\01_CSHARP_BACKEND_ARCHITECTURE.md"
    }
  ],
  "ParentMissionId": null,
  "BranchName": "armada/msn_abc123",
  "DockId": null,
  "ProcessId": null,
  "PrUrl": null,
  "CommitHash": null,
  "DiffSnapshot": null,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "StartedUtc": "2026-03-07T12:05:00Z",
  "CompletedUtc": null,
  "LastUpdateUtc": "2026-03-07T12:10:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `msn_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `VoyageId` | string? | null | Parent voyage ID |
| `VesselId` | string? | null | Target vessel (repository) ID |
| `CaptainId` | string? | null | Assigned captain (agent) ID |
| `Title` | string | `"New Mission"` | Mission title |
| `Description` | string? | null | Detailed instructions for the AI agent |
| `Status` | [MissionStatusEnum](#missionstatusenum) | `Pending` | Current status |
| `Mode` | [MissionModeEnum](#missionmodeenum) | `Implementation` | Execution mode. `Audit` and `Research` are read-only modes whose empty diff is treated as success |
| `Priority` | int | 100 | Priority (lower number = higher priority) |
| `SelectedPlaybooks` | array\<[SelectedPlaybook](#selectedplaybook)\> | `[]` | Ordered playbook selections requested for the mission |
| `PlaybookSnapshots` | array\<[MissionPlaybookSnapshot](#missionplaybooksnapshot)\> | `[]` | Immutable playbook materialization used for execution |
| `ParentMissionId` | string? | null | Parent mission ID for sub-tasks |
| `RescueOfMissionId` | string? | null | Server-owned rescue provenance, separate from hierarchy; cleared if the original is purged |
| `IsRescue` | bool | false | Autonomous recovery dispatched this mission to rescue a failed one |
| `TierUpCount` | int | 0 | Times the mission was tiered up to a stronger captain; routing reads this, never the description |
| `TieredUpFromCaptainId` | string? | null | Captain that held the mission when it was last tiered up |
| `TieredUpFromModel` | string? | null | Model that held the mission when it was last tiered up |
| `TieredUpFromLoginId` | string? | null | Runtime login of the captain that held the mission when it was last tiered up |
| `FanOutCompletedUtc` | datetime? | null | When a Principal Architect's fan-out finished writing every slice and dependency |
| `ArchitectSourceMissionId` | string? | null | Principal Architect mission whose plan created this Software Engineer slice |
| `ArchitectPlanIndex` | int? | null | Zero-based index of this slice in its Principal Architect's plan |
| `LaunchIntentUtc` | datetime? | null | When the Admiral recorded its intent to launch the captain; null when no launch is in flight |
| `LaunchJobId` | string? | null | Identifier of the in-flight launch job |
| `Notes` | array\<MissionNote\> | `[]` | Notes Armada attached after creation (handoff, review feedback, reviewer guidance, prior Code Reviewer findings, output repair, resume, tier-up, integration merge), at most one per `Kind`, each with `Body` and `UpdatedUtc`. The description never changes; captains receive it followed by these notes |
| `WorkerEnvelope` | object? | null | Limits tightened for this mission; see the same field of a [Vessel](#vessel) |
| `ReworkRound`, `ReworkTieredUp` | int, bool | 0, false | Rework round of work the Code Reviewer sent back, and whether it went to another captain for it |
| `BranchStrategy` | string | `New` | How the branch relates to the parent mission: `New`, `ContinueParent` or `ForkFromParent` |
| `BaseBranchName` | string? | null | Recorded base branch of a forked mission. Server-owned |
| `Depth` | int | 0 | Server-owned hierarchy depth |
| `ReadyUtc` | datetime? | null | Server-owned readiness timestamp |
| `AssignedUtc` | datetime? | null | Server-owned time of the last atomic slot assignment |
| `OwnedPathsJson` | string? | null | Paths the mission may change, as JSON. Set at creation (`OwnedPaths`) or by a plan |
| `ReadsPathsJson` | string? | null | Paths the mission only reads, as JSON |
| `BranchName` | string? | null | Git branch name |
| `DockId` | string? | null | Dock identifier for the mission's worktree |
| `ProcessId` | int? | null | OS process ID of the agent working on the mission |
| `PrUrl` | string? | null | Pull request URL if created |
| `CommitHash` | string? | null | Git commit hash captured on completion |
| `StartCommit` | string? | null | Commit of the target branch the dock started from |
| `DiffSnapshot` | string? | null | Always `null` in list/status responses to keep payloads compact. Use `GET /api/v1/missions/{id}/diff` to retrieve the full diff. |
| `FailureReason` | string? | null | Human-readable reason for a failure or landing failure. Display text only; never parsed |
| `FailureKind` | string? | null | Structured failure classification set where the failure happens: `Compile`, `TestFail`, `Timeout`, `LandingConflict`, `Crash`, `NoOp`, `Boundary`, `ScopeViolation`, `JudgeRejected`, `Infra`, `Unknown`, `ReviewDenied`, `DependencyFailed`, `MaxRuntimeExceeded`, `StallRecoveryExhausted`, `OperatorAction`, `InvalidOutput`, `Blocked`, `ParentFailed`. Autonomous recovery reads this field |
| `LastBlackBoxEntryId` | string? | null | The mission's current [black box](#black-box) entry (`bbx_`), set when a failure is captured; read it with `GET /api/v1/blackbox/{id}` or `GET /api/v1/missions/{id}/blackbox` |
| `IsEvaluation` | bool | false | Evaluation work (fixture battery, model evaluation). Set at dispatch (`POST /api/v1/missions` body or the voyage's `IsEvaluation`); a mission created in an evaluation voyage, and every mission derived from it, is flagged too. Its stage outcomes are tagged `IsEvaluation` and excluded from production outcomes (`isEvaluation=false`). Also returned on mission summaries |
| `WaitForVoyageWorkers` | bool | false | When true, a Software Engineer waits for other implementation pipelines, including reviews and checks, to settle. Its own downstream stages and the Principal Architect are excluded; reworks inherit the barrier (set from an architect plan's `waitForOtherMissions`) |
| `EmployeeName` | string? | null | Employee for this mission (`Software Engineer`, `Principal Architect`, `Code Reviewer`, ...); null means `Software Engineer` |
| `Duty` | string? | null | Duty of the work, such as `Build` or `Judge`; null is the duty the employee stands for |
| `WorkspaceKind` | string | `Dock` | Where it works: `Dock`, `Scratch` (a plain directory) or `None` (tools only). Only a `Dock` needs a vessel and lands |
| `Tier` | string? | null | Required capability tier (`CaptainTierEnum`); dispatch picks an idle captain at or above it. Null means `Standard` |
| `RequestedCaptainId` | string? | null | Preferred captain (`cpt_`); used when idle, otherwise dispatch falls back by `Tier` |
| `CaptainTarget` | [CaptainTarget](#captaintarget)? | null | Captain target (1.6.0); wins over `RequestedCaptainId`. Stored as typed columns, never in the description |
| `CaptainTargetSource` | string? | null | `Mission` for a target named at dispatch, `Stage` for one copied from the pipeline stage |
| `AssignedHarborId` | string? | null | Harbor the mission was routed to; null on the Admiral's own host |
| `DependsOnMissionId` | string? | null | Mission that must complete successfully before this one can be assigned (pipeline stages) |
| `RedispatchAttempts` | int | 0 | Automatic re-dispatches and recovery launches |
| `NoOpRedispatchAttempts`, `OutputRepairAttempts`, `StallRecoveryAttempts` | int | 0 | Re-dispatches after a run that changed nothing, output repair turns, and stall recoveries used |
| `ModelTimeoutRecoveries`, `ProcessExitRecoveries`, `AdmiralRestartRecoveries`, `HostLostRecoveries` | int | 0 | Recoveries used for each cause, counted apart. See [RECOVERY.md](RECOVERY.md) |
| `RequiresReview` | bool | false | The mission needs review approval before the pipeline continues |
| `ReviewDenyAction` | string | `RetryStage` | What happens when the review is denied (`ReviewDenyActionEnum`) |
| `ReviewComment` | string? | null | Reviewer comment from the latest review decision |
| `ReviewedByUserId` | string? | null | User who made the latest review decision |
| `ReviewRequestedUtc` | datetime? | null | When the mission last entered the review gate |
| `ReviewDeadlineUtc` | datetime? | null | When a mission parked in `Review` is escalated and its dock and captain freed |
| `ReviewedUtc` | datetime? | null | When the latest review decision was made |
| `EmployeeId` | string? | null | Employee that does the mission (`emp_`, 2.0.0); null until the mission is given to an employee. Server-owned |
| `RevisionId` | string? | null | Revision of the employee's definition the mission ran under (`erv_`, 2.0.0). Server-owned |
| `RequestedByEmployeeId` | string? | null | Employee whose run dispatched the mission (2.0.0); null for a person's work. Server-owned |
| `LineageId`, `Hop`, `LineageDepth` | string?, int, int | null, 0, 0 | [Lineage](#lineages) (`lin_`) of the mission, and the hand-offs and employee runs between its start and this mission. Server-owned |
| `AllowedCaptainSetId` | string? | null | The only captains that may ever run it (`acs_`, 2.0.0); null means no limit. Server-owned |
| `LandingHeld` | bool | false | The employee that asked for it may not land it, so it stops at `WorkProduced` until someone allows the landing (2.0.0). Server-owned |
| `LandingReleasedUtc`, `LandingReleasedBy` | datetime?, string? | null | When a held landing was last allowed, and the user or employee that did; it counts for the run it was given for |
| `LandingProposedUtc` | datetime? | null | When the landing was last put before its approvers |
| `StageFirstResponseTimeoutMs` | int? | null | First-response timeout copied from the pipeline stage when the mission was created (1.7.0) |
| `StageBudgetMinutes` | int? | null | Stage budget in minutes copied from the pipeline stage (1.7.0) |
| `StageOverrunAction` | enum? | null | Overrun action copied from the pipeline stage (1.7.0) |
| `StageElapsedMs` | long | 0 | Run time the stage has spent in Assigned, InProgress, Testing or Verifying, summed across relaunches (1.7.0); waits do not count |
| `StageSegmentStartedUtc` | datetime? | null | When the current running segment started; null while the stage is not running |
| `FirstResponseTimeouts` | int | 0 | First-response timeouts on the current captain since the last reroute (1.7.0) |
| `StageReroutes` | int | 0 | Times the stage moved to another captain for time (1.7.0); the slow captain is excluded from the stage |
| `FirstOutputUtc` | datetime? | null | When the current attempt first produced output (1.7.0); server-owned |
| `PromptChars` | int? | null | Characters in the instructions the stage was last launched with (1.7.0); server-owned |
| `PromptTokens` | long? | null | Estimated tokens of those instructions (1.7.0); server-owned. Each launch also records a `mission.prompt_sized` event with the size of every section |
| `AgentOutput` | string? | null | Accumulated agent stdout (architect marker parsing and pipeline handoff) |
| `AssignmentBlocker` | object? | null | Why a `Pending` mission is still waiting for a captain; computed on single-mission reads, absent otherwise (see [GET /api/v1/missions/{id}](#get-apiv1missionsid)) |
| `Standing` | object? | null | Why an unfinished mission stands still, the next step and its command (2.2.0); computed on single-mission reads, absent otherwise (see [GET /api/v1/missions/{id}](#get-apiv1missionsid)) |
| `Activity` | object? | null | What the captain is doing now; only on single-mission reads while it runs |
| `Waits`, `RestoredMissionIds`, `OverlapWarnings`, `BriefLintWarnings` | array? | null | Set only on the answers that are about them: recorded waits, a restart, and a dispatch |
| `RoutingAdvice` | object? | null | Only in the answer to a dispatch: whether the mission was rerouted, or who suits it better |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `StartedUtc` | datetime? | null | Work start timestamp (UTC) |
| `LastHeartbeatUtc` | datetime? | null | Last output of this mission (UTC) |
| `CompletedUtc` | datetime? | null | Completion timestamp (UTC) |
| `TotalRuntimeMs` | long? | null | Total execution runtime in milliseconds |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### FirstResponseObservation

Observed time to first response (1.7.0), returned by `GET /api/v1/captains/{id}/first-response` and
`GET /api/v1/model-endpoints/{id}/first-response`. Display only.

| Field | Type | Default | Description |
|---|---|---|---|
| `SubjectId` | string | | Captain (`cpt_`) or model endpoint (`mep_`) ID |
| `SubjectKind` | string | | `captain` or `endpoint` |
| `Window` | int | 50 | Most recent attempts read (`FirstResponseObservationWindow`) |
| `Samples` | int | 0 | Attempts in the window that recorded a first response |
| `P50Ms` | long? | null | Median first response in milliseconds (nearest rank); null with no samples |
| `P95Ms` | long? | null | 95th percentile first response in milliseconds (nearest rank) |
| `MaxMs` | long? | null | Slowest first response in milliseconds |
| `ComputedUtc` | datetime | | When the observation was computed |

#### CaptainStageSpeed

Observed stage durations of one captain (1.7.0), returned by `GET /api/v1/captains/{id}/stage-speed` and inside
[StageSpeedReport](#stagespeedreport).

| Field | Type | Default | Description |
|---|---|---|---|
| `CaptainId` | string | | Captain ID |
| `Window` | int | 50 | Most recent completed stages read per employee (`StageDurationObservationWindow`) |
| `Employees` | array | | One [StageDurationObservation](#stagedurationobservation) per employee (at most 256) |
| `Slow` | bool | false | Whether the captain is slow for at least one employee |
| `ComputedUtc` | datetime | | When it was computed |

#### StageDurationObservation

| Field | Type | Default | Description |
|---|---|---|---|
| `CaptainId` | string | | Captain ID |
| `EmployeeName` | string | | Employee of the stages |
| `EmployeeId` | string? | null | Its id (`emp_`) |
| `Duty` | string? | null | Duty of the stages |
| `Samples` | int | 0 | Completed stages found (at most the window) |
| `P50Ms` | long? | null | Median stage duration in milliseconds (nearest rank) |
| `P95Ms` | long? | null | 95th percentile stage duration in milliseconds (nearest rank) |
| `Ranked` | bool | false | At least 3 samples, so routing compares this captain's speed for the employee |
| `FleetMedianMs` | long? | null | Median of the ranked captains' p50 for the employee; null with fewer than two ranked captains |
| `Slow` | bool | false | The p50 is more than 5 times the fleet median |

#### StageSpeedReport

Returned by `GET /api/v1/stage-speed` (1.7.0).

| Field | Type | Default | Description |
|---|---|---|---|
| `Window` | int | 50 | Most recent completed stages read per captain and employee |
| `MinimumSamples` | int | 3 | Samples a captain needs for an employee before routing compares its speed |
| `SlowFactor` | int | 5 | A captain is slow when its p50 is more than this many times the fleet median |
| `Captains` | array | | [CaptainStageSpeed](#captainstagespeed) for every captain with completed stages, by ID (at most 1,000) |
| `ComputedUtc` | datetime | | When it was computed |

#### Captain

A worker AI agent instance executing missions.

```json
{
  "Id": "cpt_abc123",
  "Name": "captain-1",
  "Runtime": "ClaudeCode",
  "Model": null,
  "SystemInstructions": null,
  "State": "Idle",
  "MaxConcurrency": 1,
  "ActiveMissionCount": 0,
  "ActiveMissionIds": [],
  "CurrentSessionId": null,
  "ProcessId": null,
  "RecoveryAttempts": 0,
  "LastHeartbeatUtc": null,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `cpt_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `Name` | string | `"Captain"` | Captain name |
| `Runtime` | [AgentRuntimeEnum](#agentruntimeenum) | `ClaudeCode` | Agent runtime type |
| `Model` | string? | null | Optional model override for this captain. When null, the runtime chooses its default model |
| `SystemInstructions` | string? | null | Per-captain system instructions injected into every mission prompt |
| `State` | [CaptainStateEnum](#captainstateenum) | `Idle` | Current state |
| `MaxConcurrency` | int | runtime default | Maximum simultaneous execution assignments, bounded by the server ceiling |
| `FirstResponseTimeoutMs` | int? | null | First-response timeout for stages this captain runs, in milliseconds (1.7.0), 1000 to 1800000; a stage or employee setting wins over it. On update, omitted keeps it and `null` clears it |
| `StageBudgetMinutes` | int? | null | Run-time budget for stages this captain runs, in minutes (1.7.0), 1 to 1440 |
| `OverrunAction` | enum? | null | `RerouteThenTierUp`, `WarnOnly` or `Fail` (1.7.0) |
| `ActiveMissionCount` | int | 0 | Server-owned Assigned/InProgress execution count |
| `ActiveMissionIds` | string[] | [] | Server-owned execution mission IDs |
| `CurrentSessionId` | string? | null | Analysis that holds the captain alone, when any |
| `ProcessId` | int? | null | Exclusive-session process ID; execution process IDs are on each mission |
| `RecoveryAttempts` | int | 0 | Exclusive-session recovery state; mission recovery is StallRecoveryAttempts |
| `LastHeartbeatUtc` | datetime? | null | Last heartbeat timestamp (UTC) |
| `ModelEndpointId` | string? | null | Inference model endpoint driven by an `ApiEndpoint` captain; null for CLI runtimes |
| `ModelProfileId` | string? | null | Model profile (`mdl_`) of the model it runs, once observed. Advisory and server-owned |
| `AllowedDuties` | array | `[]` | Duties the captain may carry (for example `["Build","Judge"]`); empty allows every duty |
| `ReasoningEffort` | string? | null | Reasoning-effort level (`ReasoningEffortEnum`) translated to each runtime's native control; null uses the runtime default |
| `Tier` | string? | null | Capability/cost tier (`CaptainTierEnum`); null auto-classifies from the model name (8B parameters or fewer is Economy, unknown is Standard; a Claude Code, Codex or Gemini captain with no model can also take Premium work) |
| `RuntimeOptionsJson` | string? | null | Runtime-specific options as JSON |
| `Active` | bool | true | New-work eligibility, independent of State. POST defaults true; PUT changes only when supplied. False excludes automatic and explicit assignments, conversations and evaluation. Running work is preserved; true restores eligibility. |
| `CliPermissionPolicy` | [CliPermissionPolicyEnum](#clipermissionpolicyenum)? | null | CLI tool permission policy for the captain's own tools; null inherits the server default. Accepted on create; captain updates keep it; change it with `PUT /api/v1/captains/{id}/cli-permission-policy` |
| `QuarantineUntilUtc` | datetime? | null | Captain is excluded from dispatch until this time |
| `QuarantineReason` | string? | null | Why the captain was quarantined |
| `LastProcessAliveUtc` | datetime? | null | When the captain's OS process was last seen alive (distinct from `LastHeartbeatUtc`, which advances only on agent output) |
| `LoginId` | string? | null | [Runtime login](#runtime-logins) (`rlg_`) the captain runs as; null uses the host default login (1.5.0 behavior) |
| `Login` | object? | computed | Read-only summary of the bound login on captain reads (list, enumerate, get, a login's captains): `Id`, `Name`, `Runtime`, `HarborId`, `HostName` (the Harbor's name, or `Admiral`), `Mode`, `AccountEmail` (per `RuntimeLogins.IdentityDisplay`, so `p***@example.com` when masked), `Status` and `Active`. Null without a login; ignored on input |
| `LaunchHarborId`, `LaunchesOnAdmiral` | string?, bool | computed | Harbor it launches on, or null and true for the Admiral host. Read-only |
| `UsageCaptureEnabled`, `UsageCaptureMode`, `UsageCaptureIntervalSeconds` | bool?, string, int | null, `Auto`, 300 | Account usage capture: null means on; `Auto`, `Disabled` or `Custom`; 60 to 86400 seconds. `UsageCaptureActive` is the computed result |
| `UsageCaptureCommand`, `UsageCaptureHarborId` | string? | null | The `Custom` command, and the Harbor whose sign-in is read |
| `HarborUpdateRecommended` | bool | computed | True on captain reads when the Harbor running this captain's exclusive session or an active mission is missing a capability flag this Admiral expects (read-only; see Harbor `updateRecommended`) |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### CaptainToolAccessResult

Captain-scoped Armada MCP tool availability and catalog metadata.

```json
{
  "CaptainId": "cpt_abc123",
  "CaptainName": "captain-1",
  "Runtime": "Mux",
  "ToolsAccessible": true,
  "AvailabilityVerified": true,
  "AvailabilitySource": "mux-probe",
  "Summary": "Mux probe succeeded and the endpoint reported tool calling enabled.",
  "EndpointName": "local-codex",
  "ToolsEnabled": true,
  "EffectiveToolCount": 42,
  "ArmadaToolCount": 37,
  "AskApprovalGated": true,
  "ConfiguredServerCount": 1,
  "ReachableServerCount": 1,
  "Servers": [],
  "ToolCount": 37,
  "McpToolCount": 37,
  "RuntimeBuiltInToolCount": 0,
  "SnapshotUtc": "2026-10-28T12:00:00Z",
  "Tools": { "MaxResults": 10, "Skip": 0, "TotalRecords": 37, "Objects": [ { "Name": "get_status", "Description": "Get current Admiral status snapshot" } ] }
}
```

| Field | Type | Description |
|---|---|---|
| `CaptainId` | string | Captain ID |
| `CaptainName` | string | Captain display name |
| `Runtime` | [AgentRuntimeEnum](#agentruntimeenum) | Captain runtime |
| `ToolsAccessible` | bool | Whether Armada currently considers the catalog reachable through this captain |
| `AvailabilityVerified` | bool | Whether Armada actively verified availability instead of inferring it |
| `AvailabilitySource` | string | Machine-readable availability source such as `mux-probe` or `runtime-assumption` |
| `Summary` | string | Human-readable explanation of availability and caveats |
| `EndpointName` | string? | Mux endpoint name when applicable |
| `ToolsEnabled` | bool? | Whether the runtime reported tool calling enabled when applicable |
| `EffectiveToolCount` | int? | Runtime-reported total tool count when applicable |
| `ArmadaToolCount` | int | Number of Armada MCP tools in the returned catalog |
| `AskApprovalGated` | bool | Whether conversation turns run by this captain connect to Armada with a run token, so mutating Armada tool calls are held as approval cards (true for every product runtime; false for `Custom`) |
| `ConfiguredServerCount`, `ReachableServerCount` | int | Tool sources that are configured, and those that answered |
| `Servers` | array | The tool sources (at most 256): `Name`, `SourceKind`, `Transport`, `Target`, `Enabled`, `Reachable`, `ToolCount`, `Status`, `ErrorMessage` and the counts of headers, variables and filters |
| `ToolCount`, `McpToolCount`, `RuntimeBuiltInToolCount` | int | Counts over the whole inventory, not the page |
| `SnapshotUtc` | datetime | When the runtime was probed |
| `Tools` | [EnumerationResult](#enumerationresultt)\<[CaptainToolSummary](#captaintoolsummary)\> | One page of the tools, by source kind, source and name |

---

#### CaptainToolSummary

One Armada MCP tool entry in a captain catalog response.

| Field | Type | Description |
|---|---|---|
| `Name` | string | Tool name |
| `Description` | string | Human-readable tool description |
| `InputSchemaJson` | string? | Serialized JSON input schema when available |
| `RegistrationSource` | string | Where the tool comes from, such as the name of an MCP server |
| `SourceKind` | string | `Internal`, `McpServer` or `RuntimeBuiltIn` |

---

#### ArmadaEvent

A recorded event representing a state change in the system.

```json
{
  "Id": "evt_abc123",
  "EventType": "mission.status_changed",
  "EntityType": "mission",
  "EntityId": "msn_abc123",
  "CaptainId": "cpt_abc123",
  "MissionId": "msn_abc123",
  "VesselId": "vsl_abc123",
  "VoyageId": "vyg_abc123",
  "Message": "Mission msn_abc123 transitioned to Complete",
  "Payload": "{\"Status\":\"Complete\",\"PreviousStatus\":\"Review\"}",
  "CreatedUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `evt_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `EventType` | string | `""` | Event type identifier |
| `EntityType` | string? | null | Related entity type |
| `EntityId` | string? | null | Related entity ID |
| `CaptainId` | string? | null | Related captain ID |
| `MissionId` | string? | null | Related mission ID |
| `VesselId` | string? | null | Related vessel ID |
| `VoyageId` | string? | null | Related voyage ID |
| `EmployeeId`, `RevisionId`, `Duty`, `ExecutiveId` | string? | null | Employee that did the work, its revision, the duty, and the root of its tree at the time (2.0.0) |
| `LineageId`, `ObjectiveId`, `TriggerKind`, `LoginId` | string? | null | Lineage, objective, what started the work, and the runtime login it ran on (2.0.0) |
| `Message` | string | `""` | Human-readable event message |
| `Payload` | string? | null | JSON payload with additional details |
| `CreatedUtc` | datetime | now | Event timestamp (UTC) |

**Known Event Types:**
- `mission.created` - Mission was created
- `mission.status_changed` - Mission status transitioned. `Payload` is a `MissionStatusChangedPayload` JSON object with `Status` (the new status) and `PreviousStatus`; the WebSocket event carries them as `status` and `previousStatus`. Read the status from these fields, not from `Message`.
- `mission.completed` - Mission completed successfully
- `mission.failed` - Mission failed; the message ends with the reason
- `mission.landing_failed` - The finished work could not be landed; the message ends with the reason
- `mission.routing_advice` - A dispatch was rerouted to the employee with the better duty, or warned that another one suits it better; the payload is the `RoutingAdvice`
- `mission.assigned` - A captain was given the mission and its dock is ready (2.0.0)
- `mission.launch_failed` - The captain's agent could not be started, or the mission moved on before it was; the message has the reason (2.0.0)
- `captain.progress` - The captain reported progress with a status line (2.0.0)
- `captain.recovery_attempted` - An agent that stopped responding was started again; the message says which attempt it was (2.0.0)
- `captain.recovery_abandoned` - The agent could not be started again, and the mission had already ended or moved on (2.0.0)
- `finding.changed` - A finding was raised, answered, checked or decided (2.0.0)
- `captain.launched` - Captain agent process started (1.6.0: for a captain bound to a runtime login, `Payload` is a `CaptainLaunchedPayload` with `LoginId`, `LoginName`, `LoginMode`, `AccountEmail` shown per `RuntimeLogins.IdentityDisplay`, `HarnessVersion` such as the `agy` version, and `HarborId`)
- `captain.stopped` - Captain agent process stopped
- `captain.stalled` - Captain detected as stalled, once per recovery attempt. `Payload` is a `CaptainStalledPayload` (`IdleMinutes`, `StallThresholdMinutes`, `Attempt`, `MaxAttempts`, `WaitingOnStop`, `RetryDelayMinutes`, `NextRetryUtc`)
- `captain.unreachable` - The captain's Harbor lost its link; the captain is held as unreachable, not stalled, once per outage. `Payload` is a `CaptainUnreachablePayload` (`HarborId`, `ProcessId`, `Since`, `DetectedUtc`, `LastActivityUtc`, `GraceMinutes`)
- `captain.stop_unconfirmed` - Recovery could not confirm the captain's stop and waits, once per episode. `Payload` is a `CaptainStopUnconfirmedPayload` (`HarborId`, `Purpose`, `Attempt`, `MaxAttempts`, `StopRequestedUtc`, `RetryDelayMinutes`, `NextRetryUtc`, `Reason`)
- `captain.stop_redelivered` - A pending stop was re-sent after the Harbor reconnected. `Payload` is a `CaptainStopRedeliveredPayload` (`HarborId`, `StopRequestedUtc`, `ReconnectedUtc`, `Confirmed`)
- `captain.reconciled` - An unreachable or stop-pending captain was settled. `Payload` is a `CaptainReconciledPayload` (`Outcome`: `Resumed`, `Stopped`, `Exited` or `Superseded`; `UnreachableSinceUtc`, `StopRequestedUtc`, `ReconnectedUtc`, `LastActivityUtc`)
- `voyage.created` - Voyage was created
- `voyage.completed` - All missions in voyage completed
- `voyage.deleted` - Voyage permanently deleted

---

#### MergeEntry

An entry in the merge queue representing a branch to be tested and merged.

```json
{
  "Id": "mrg_abc123",
  "MissionId": "msn_abc123",
  "VesselId": "vsl_abc123",
  "BranchName": "armada/msn_abc123",
  "TargetBranch": "main",
  "Status": "Queued",
  "Priority": 0,
  "BatchId": null,
  "TestCommand": "dotnet test",
  "TestOutput": null,
  "TestExitCode": null,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z",
  "TestStartedUtc": null,
  "CompletedUtc": null
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `mrg_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `MissionId` | string? | null | Parent mission ID |
| `VesselId` | string? | null | Vessel ID |
| `BranchName` | string | `"unknown"` | Branch to merge |
| `TargetBranch` | string | `"main"` | Target branch |
| `Status` | [MergeStatusEnum](#mergestatusenum) | `Queued` | Current status |
| `Priority` | int | 0 | Queue priority (lower = higher) |
| `BatchId` | string? | null | Batch ID during batch testing |
| `TestCommand` | string? | null | Test command for verification |
| `TestOutput` | string? | null | Test output or error message |
| `TestExitCode` | int? | null | Test process exit code |
| `RetryCount` | int | 0 | Processing attempts so far (bounds automatic retries) |
| `LeaseExpiresUtc` | datetime? | null | When the current processing lease expires; an expired non-terminal entry is recovered |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |
| `TestStartedUtc` | datetime? | null | Test start timestamp (UTC) |
| `CompletedUtc` | datetime? | null | Completion timestamp (UTC) |

---

#### ArmadaStatus

Aggregate status summary returned by the status endpoint.

```json
{
  "TotalCaptains": 5,
  "IdleCaptains": 2,
  "WorkingCaptains": 3,
  "StalledCaptains": 0,
  "ActiveVoyages": 1,
  "InProgressVoyages": 1,
  "OpenVoyages": 0,
  "MissionsByStatus": {
    "Pending": 3,
    "InProgress": 2,
    "Complete": 10
  },
  "RecentEvents": [],
  "RemoteTunnel": {
    "Enabled": false,
    "State": "Disabled",
    "TunnelUrl": null,
    "InstanceId": "armada-1f2e3d4c5b6a",
    "LastError": null,
    "ReconnectAttempts": 0,
    "LatencyMs": null,
    "CapabilityManifest": {
      "ProtocolVersion": "2026-04-03",
      "ArmadaVersion": "2.1.0",
      "Features": [
        "remoteControl.handshake",
        "remoteControl.heartbeat",
        "status.health",
        "status.snapshot",
        "settings.remoteControl"
      ]
    }
  },
  "TimestampUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `TotalCaptains` | int | Total registered captains |
| `IdleCaptains` | int | Number of idle captains |
| `WorkingCaptains` | int | Number of working captains |
| `StalledCaptains` | int | Number of stalled captains |
| `ActiveVoyages` | int | Total active (Open or InProgress) voyages; page them with `POST /api/v1/voyages/progress/enumerate` |
| `InProgressVoyages` | int | InProgress voyages |
| `OpenVoyages` | int | Open voyages |
| `MissionsByStatus` | dict\<string, int\> | Mission counts grouped by status (at most one entry per status) |
| `RecentEvents` | array | The 10 most recent [ArmadaEvent](#armadaevent) objects, newest first (2.0.0; `RecentSignals` is removed) |
| `RemoteTunnel` | [RemoteTunnelStatus](#remotetunnelstatus) | Current outbound remote tunnel status |
| `TimestampUtc` | datetime | Snapshot timestamp (UTC) |
| `HostedMode` | bool | Whether this Admiral runs in [hosted mode](HOSTED_MODE.md) |
| `MemoryPressureDeferrals` | long | Dispatch attempts deferred because the host was under memory pressure |

---

#### RemoteTunnelStatus

Current outbound remote tunnel status and telemetry.

| Field | Type | Description |
|---|---|---|
| `Enabled` | bool | Whether the remote tunnel feature is enabled |
| `State` | string | Tunnel state (`Disabled`, `Disconnected`, `Connecting`, `Connected`, `Error`, `Stopping`) |
| `TunnelUrl` | string? | Configured or normalized websocket endpoint |
| `InstanceId` | string? | Stable instance identifier advertised during handshake |
| `LastConnectAttemptUtc` | datetime? | Most recent connection attempt |
| `ConnectedUtc` | datetime? | Timestamp when the current/last successful connection was established |
| `LastHeartbeatUtc` | datetime? | Last heartbeat or inbound tunnel activity timestamp |
| `LastDisconnectUtc` | datetime? | Most recent disconnect timestamp |
| `LastError` | string? | Last recorded tunnel error |
| `ReconnectAttempts` | int | Consecutive reconnect attempts since the last successful connection |
| `LatencyMs` | int? | Round-trip latency from the last successful ping/pong |
| `CapabilityManifest` | object | Current handshake capability manifest |
| `LastErrorCode` | string? | Machine-readable code for `LastError` |

---

#### Dock

A git worktree provisioned for a captain. Docks are managed internally by the Admiral and are not directly created/deleted via API.

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `dck_` prefix |
| `TenantId` | string? | null | Owning tenant |
| `UserId` | string? | null | Owning user |
| `VesselId` | string | `""` | Vessel ID |
| `CaptainId` | string? | null | Captain currently using dock |
| `WorktreePath` | string? | null | Local filesystem path to worktree |
| `RepositoryPath`, `CheckoutPath` | string? | null | On a Harbor: the repository the worktree came from, and the checkout when it came from one |
| `BranchName` | string? | null | Branch name checked out |
| `Active` | bool | true | Whether dock is active/usable |
| `HarborId` | string? | null | Harbor that owns the dock; null on the Admiral's own host |
| `State` | string | `Available` | Lifecycle state (`DockStateEnum`). `Reclaiming`: the release was asked for, and the worktree is not confirmed removed |
| `LeaseExpiresUtc` | datetime? | null | When the current lease expires |
| `OwnerToken` | string? | null | Opaque lease-holder token |
| `GitAnchorsJson` | string? | null | Git anchors captured at provisioning (start commit, target and working branch, recent commits) as JSON |
| `ReclaimRequestedUtc` | datetime? | null | When the pending release was first asked for; null when none is pending |
| `ReclaimReason` | string? | null | Why a dock with unlanded work may be released anyway |
| `ReclaimAttempts` | int | 0 | How often the removal of the worktree was tried |
| `ReclaimLastError` | string? | null | Why the last attempt did not confirm the removal |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

---

#### Harbor

A registered host-side runner (see the [Harbors](#harbors) endpoints). Only `Name`, `MaxConcurrentJobs`, and `Enabled` are operator-editable; the remaining runtime fields are reported by the link and preserved server-side.

```json
{
  "Id": "hbr_abc123",
  "TenantId": "default",
  "UserId": "default",
  "Name": "workstation-01",
  "Capabilities": [
    { "Name": "claude", "Available": true, "Detail": "claude-code 1.0" },
    { "Name": "git", "Available": true, "Detail": null }
  ],
  "ConnectionStatus": "Connected",
  "MaxConcurrentJobs": 4,
  "Enabled": true,
  "ProtocolVersion": "1.0",
  "OsPlatform": "Windows",
  "Architecture": "X64",
  "LastSeenUtc": "2026-03-07T12:00:00Z",
  "LastConnectedUtc": "2026-03-07T11:30:00Z",
  "CreatedUtc": "2026-03-07T11:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `hbr_` prefix |
| `TenantId` | string? | null | Owning tenant ID |
| `UserId` | string? | null | Owning user ID |
| `Name` | string | `"New Harbor"` | Human-facing Harbor name (operator-editable) |
| `Capabilities` | array | [] | Advertised [HarborCapability](#harborcapability) entries (runtimes and host tools) |
| `ConnectionStatus` | [HarborConnectionStatusEnum](#harborconnectionstatusenum) | `Unknown` | Connection state as seen by the Admiral |
| `MaxConcurrentJobs` | int | 4 | Maximum concurrent jobs the Harbor accepts (clamped to a minimum of 1, operator-editable) |
| `Enabled` | bool | true | Whether the Harbor is enabled for routing (operator-editable). A disabled Harbor keeps its docks but receives no new missions. |
| `PublishingHost` | bool | false | A publishing host: work that receives no secret is not placed on it unless its captain asks for this Harbor |
| `ProtocolVersion` | string? | null | Protocol version reported at handshake |
| `OsPlatform` | string? | null | Operating-system platform reported at handshake (e.g. `Windows`, `Linux`, `macOS`) |
| `Architecture` | string? | null | Processor architecture reported at handshake (e.g. `X64`, `Arm64`) |
| `LastSeenUtc` | datetime? | null | Last heartbeat or message timestamp (UTC) |
| `LastConnectedUtc` | datetime? | null | Last link-establishment timestamp (UTC) |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |
| `MissingCapabilities` | string[] | [] | Read-only. Capability flags this Admiral expects that the Harbor did not advertise at its last handshake (see HARBOR_PROTOCOL.md, API captain capability flags); empty for a current or never-connected Harbor |
| `UpdateRecommended` | bool | false | Read-only. True when `MissingCapabilities` is not empty: the Admiral runs the earlier behavior for those features until the Harbor app is updated |

---

#### HarborCapability

One capability a Harbor advertises at handshake.

| Field | Type | Description |
|---|---|---|
| `Name` | string | Capability name (e.g. a runtime like `claude` or a host tool like `git`) |
| `Available` | bool | Whether the capability is currently available on the host |
| `Detail` | string? | Optional human-readable detail (e.g. a version string), or null |

---

#### Playbook

A reusable tenant-scoped markdown document selected during dispatch.

| Field | Type | Description |
|---|---|---|
| `Id` | string | Playbook ID (prefix `pbk_`) |
| `TenantId` | string \| null | Owning tenant |
| `UserId` | string \| null | Owning user |
| `Scope` | [ScopeEnum](#scopeenum) | Ownership scope: `TenantWide` or `UserSpecific`. Defaults `TenantWide`. See [Data Scoping](#data-scoping-who-sees-and-edits-what). |
| `FileName` | string | Markdown file name, typically ending in `.md` |
| `Description` | string \| null | Human-readable description |
| `Content` | string | Markdown body |
| `Active` | bool | Whether the playbook is available for new selections |
| `CreatedUtc` | datetime | Creation timestamp |
| `LastUpdateUtc` | datetime | Last update timestamp |

---

#### SelectedPlaybook

Playbook selection metadata stored on a voyage or mission request.

| Field | Type | Description |
|---|---|---|
| `PlaybookId` | string | Selected playbook ID |
| `DeliveryMode` | [PlaybookDeliveryModeEnum](#playbookdeliverymodeenum) | How the playbook is delivered to the model; `InstructionWithReference` when omitted |

---

#### MissionPlaybookSnapshot

Immutable mission-time snapshot of a selected playbook.

| Field | Type | Description |
|---|---|---|
| `PlaybookId` | string \| null | Source playbook ID |
| `FileName` | string | Source file name |
| `Description` | string \| null | Source description |
| `Content` | string | Frozen markdown body used for this mission |
| `DeliveryMode` | [PlaybookDeliveryModeEnum](#playbookdeliverymodeenum) | Resolved delivery mode |
| `ResolvedPath` | string \| null | Absolute runtime path when the playbook is materialized as a file |
| `WorktreeRelativePath` | string \| null | Relative dock path when attached into the worktree |
| `SourceLastUpdateUtc` | datetime? | Source playbook update timestamp captured into the snapshot |

---

#### ModelEndpoint

A managed reference to an external embedding or inference model behind a provider API.

```json
{
  "Id": "mep_abc123",
  "TenantId": "default",
  "UserId": "default",
  "Name": "Primary embeddings",
  "Kind": "Embedding",
  "Provider": "OpenAI",
  "BaseUrl": "https://api.openai.com/v1",
  "Model": "text-embedding-3-small",
  "Dimensionality": 1536,
  "TimeoutMs": 120000,
  "Enabled": true,
  "HasApiKey": true,
  "HealthStatus": "Healthy",
  "LastHealthCheckUtc": "2026-03-07T12:00:00Z",
  "LastHealthError": null,
  "LastLatencyMs": 84,
  "CreatedUtc": "2026-03-07T12:00:00Z",
  "LastUpdateUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Default | Description |
|---|---|---|---|
| `Id` | string | auto-generated | Unique ID with `mep_` prefix |
| `TenantId` | string? | null | Owning tenant ID |
| `UserId` | string? | null | Owning user ID |
| `Scope` | [ScopeEnum](#scopeenum) | `TenantWide` | Ownership scope: `TenantWide` or `UserSpecific`. See [Data Scoping](#data-scoping-who-sees-and-edits-what). |
| `Name` | string | required | Display name |
| `Kind` | string | `Inference` | `Embedding` or `Inference` |
| `Provider` | string | `OpenAI` | `Ollama`, `OpenAI`, `OpenAICompatible`, `Anthropic`, `Gemini`, `VoyageAI`, `AzureOpenAI`, `VertexAI`, `Bedrock`, `OllamaCloud`, or `XAI` |
| `BaseUrl` | string | required | Provider API base URL. Azure OpenAI: resource endpoint. Vertex AI / Bedrock: optional override (endpoint is derived from `Region`). OllamaCloud: fixed `https://ollama.com:443`. XAI: defaults to `https://api.x.ai`. |
| `Model` | string? | null | Model name to target. Azure OpenAI: deployment name. Bedrock: Bedrock model id. |
| `Region` | string? | null | Cloud region. Required for `VertexAI` and `Bedrock`. |
| `Project` | string? | null | GCP project id. Required for `VertexAI`. |
| `ApiVersion` | string? | null | Ignored since 1.5.0. `AzureOpenAI` uses the v1 API, which takes no API version. |
| `AccessKeyId` | string? | null | AWS access key id for `Bedrock`. The paired secret access key is supplied write-only via `ApiKey`. |
| `Dimensionality` | int | 0 | Embedding dimensionality |
| `TimeoutMs` | int | 120000 | Request timeout in milliseconds (clamped to [1000, 600000]) |
| `InferenceOptions` | object | defaults | Generation defaults and tool limits of an `Inference` endpoint; see Create Model Endpoint. Omit on update to keep them; null resets them |
| `Enabled` | bool | true | Whether the endpoint participates in health sweeps |
| `ApiKey` | string | none | Write-only input (provider key / service-account JSON / AWS secret). Accepted on create/update; never returned on reads. |
| `HasApiKey` | bool | false | Read-only. Indicates whether a provider key/credential is stored. |
| `AuthType` | string | `ProviderDefault` | `ProviderDefault`, `None`, `Bearer`, `Basic`, `Header`, or `QueryParameter`; see Create Model Endpoint. |
| `AuthUsername` | string? | null | User name for `Basic` authentication. |
| `AuthHeaderName` | string? | null | Header that carries the secret for `Header` authentication. |
| `AuthQueryParameter` | string? | null | Query parameter that carries the secret for `QueryParameter` authentication. |
| `Headers` | array | [] | Extra headers sent with every request. Reads return each `{ Name, Value: null, HasValue }`; values are never returned. |
| `HealthStatus` | string | `Unknown` | `Unknown`, `Healthy`, or `Unhealthy` |
| `LastHealthCheckUtc` | datetime? | null | Timestamp of the last probe (UTC) |
| `LastHealthError` | string? | null | Error text from the last failed probe |
| `LastLatencyMs` | int? | null | Latency of the last probe in milliseconds |
| `DiscoveredContextLength` | int? | null | Read-only. The context window the model server reported for this endpoint's model, when `InferenceOptions.ContextLength` is not set: Ollama's served window (`/api/ps`) or Modelfile `num_ctx` (`/api/show`), or `max_model_len` from an OpenAI-compatible `/v1/models` (vLLM). Read at validation and before an API captain's first turn; a Harbor reads it on its own host. A configured `ContextLength` always wins. Changing the provider, base URL, or model clears it. See [Context discovery](CAPTAIN_ROUTING.md#context-discovery). |
| `DiscoveredContextSource` | string? | null | Read-only. Where `DiscoveredContextLength` was read: `ollama /api/ps`, `ollama /api/show num_ctx`, or `/v1/models max_model_len`. |
| `ContextDiscoveredUtc` | datetime? | null | Read-only. When `DiscoveredContextLength` was last read (UTC). |
| `HealthHistory` | array | [] | Rolling series of recent probes (oldest first), each `{ TimestampUtc, Success }`, at most 500 records (the health check drops the oldest). Server-owned: a create or duplicate ignores a supplied history and an update leaves it unchanged. Drives the dashboard health-history bar. `Headers` and `InferenceOptions.AllowedTools` hold at most 256 entries each (400 `CollectionLimitExceeded`). |
| `UptimePercentage` | double | 0 | Read-only. Percentage of retained probes that succeeded (0-100), derived from `HealthHistory`. |
| `ConsecutiveSuccesses` | int | 0 | Read-only. Trailing run of successful probes, derived from `HealthHistory`. |
| `ConsecutiveFailures` | int | 0 | Read-only. Trailing run of failed probes, derived from `HealthHistory`. |
| `FirstHealthCheckUtc` | datetime? | null | Read-only. Timestamp of the earliest retained probe, derived from `HealthHistory`. |
| `LastHealthyUtc` | datetime? | null | Read-only. Timestamp of the most recent successful probe, derived from `HealthHistory`. |
| `LastUnhealthyUtc` | datetime? | null | Read-only. Timestamp of the most recent failed probe, derived from `HealthHistory`. |
| `CreatedUtc` | datetime | now | Creation timestamp (UTC) |
| `LastUpdateUtc` | datetime | now | Last update timestamp (UTC) |

The `Anthropic` provider cannot be paired with `Kind` `Embedding`, and the `VoyageAI` provider cannot be paired with `Kind` `Inference`; both combinations are rejected with `400 Bad Request`.

Each health probe (from the base-URL-deduplicated background sweep or from `/validate`) appends a `{ TimestampUtc, Success }` record to `HealthHistory`; the derived fields above are computed from that series.

---

#### CliPermissionRequest

A permission prompt a CLI captain raised for one of its own tools (see [CLI Permissions](#cli-permissions)).

```json
{
  "Id": "cpr_abc123",
  "TenantId": "ten_abc123",
  "UserId": "usr_abc123",
  "CaptainId": "cpt_abc123",
  "MissionId": null,
  "VoyageId": null,
  "VesselId": null,
  "ConversationId": "ath_abc123",
  "MessageId": "amg_abc123",
  "Runtime": "ClaudeCode",
  "ToolName": "Bash",
  "InputText": "{\"command\":\"npm test\",\"description\":\"Run the tests\"}",
  "SummaryText": "npm test",
  "SuggestedRule": "Bash(npm test:*)",
  "Status": "Pending",
  "DecisionSource": null,
  "RuleId": null,
  "DecidedByUserId": null,
  "DecisionMessage": null,
  "ExpiresUtc": "2026-10-05T12:10:00Z",
  "DecidedUtc": null,
  "CreatedUtc": "2026-10-05T12:00:00Z",
  "LastUpdateUtc": "2026-10-05T12:00:00Z",
  "CaptainName": "captain-1",
  "VesselName": null,
  "MissionTitle": null,
  "ConversationTitle": "Fix the flaky test",
  "CanDecide": true,
  "CanRemember": true
}
```

| Field | Type | Description |
|---|---|---|
| `Id` | string | `cpr_` prefix |
| `TenantId`, `UserId` | string? | Tenant and owner (the conversation or mission owner) |
| `CaptainId` | string? | Captain that asked |
| `MissionId`, `VoyageId`, `VesselId` | string? | The mission, its voyage and vessel; null for a conversation turn |
| `ConversationId`, `MessageId` | string? | The conversation and its `CliPermission` card message; null for a mission |
| `Runtime` | [AgentRuntimeEnum](#agentruntimeenum) | Runtime of the captain |
| `ToolName` | string | Tool as the CLI reported it (`Bash`, `WebFetch`, `Edit`, `mcp__server__tool`, ...) |
| `InputText` | string | Tool input JSON with secrets redacted (display only; the original input is never persisted) |
| `SummaryText` | string | One line: the command, URL, query, or path (redacted) |
| `SuggestedRule` | string? | Suggested allow rule, the starting pattern of `AllowAndRemember` (for Bash, the first subcommand's program and subcommand word as a prefix rule; for WebFetch the domain; for file tools the exact path) |
| `Status` | [CliPermissionRequestStatusEnum](#clipermissionrequeststatusenum) | |
| `DecisionSource` | [CliPermissionDecisionSourceEnum](#clipermissiondecisionsourceenum)? | What decided it; null while pending |
| `RuleId` | string? | Rule (`cpl_`) that decided it, or that `AllowAndRemember` created |
| `DecidedByUserId` | string? | Approver |
| `DecisionMessage` | string? | Message returned to the captain with a denial, or the approver's note |
| `ExpiresUtc` | datetime | When the run is stopped, or the request allowed for a run dispatched with `Approve` |
| `TimeoutDecision` | string? | `Approve` when the clock allows the request; null when the run is stopped instead |
| `ParkedUtc` | datetime? | When the run was stopped to wait for the answer, or null |
| `AppliedUtc` | datetime? | When the next run used the answer, or null |
| `EmployeeId`, `ExecutiveId` | string? | The employee of the run, and the executive whose organization it belongs to |
| `DecidedUtc`, `CreatedUtc`, `LastUpdateUtc` | datetime | Timestamps (UTC) |
| `CaptainName`, `VesselName`, `MissionTitle` | string? | Filled on read |
| `ConversationTitle` | string? | Filled on read for the conversation's owner only |
| `CanDecide`, `CanRemember` | bool | Whether the caller may decide this pending request, and also remember it as a rule (filled per caller) |
| `CanAllowForConversation` | bool | Whether the caller may also allow every later call in the request's conversation (`AllowForConversation`; filled per caller) |

---

#### PushDevice

A mobile app installation registered for push notifications (see [Push Notifications](#push-notifications)).

```json
{
  "Id": "pdv_abc123",
  "TenantId": "ten_abc123",
  "UserId": "usr_abc123",
  "Platform": "Ios",
  "ExpoPushToken": "ExponentPushToken[****wxyz]",
  "DeviceName": "My iPhone",
  "AppVersion": "1.5.0",
  "Locale": "en-US",
  "Categories": ["Proposal", "CliPermission"],
  "Active": true,
  "CreatedUtc": "2026-10-07T12:00:00Z",
  "LastSeenUtc": "2026-10-07T12:00:00Z",
  "LastUpdateUtc": "2026-10-07T12:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `Id` | string | `pdv_` prefix |
| `TenantId`, `UserId` | string? | Owner |
| `Platform` | [PushPlatformEnum](#pushplatformenum) | |
| `ExpoPushToken` | string | Masked in every response (prefix and the last four characters) |
| `DeviceName`, `AppVersion`, `Locale` | string? | As registered |
| `Categories` | [PushCategoryEnum](#pushcategoryenum)[] | Categories the device receives; empty mutes it |
| `Active` | bool | False after the push service reported the device as not registered; registering again reactivates it |
| `CreatedUtc`, `LastSeenUtc`, `LastUpdateUtc` | datetime | Creation, last registration, and last change (UTC) |

---

#### PushTestResult

| Field | Type | Description |
|---|---|---|
| `DeviceId` | string | `pdv_` prefix |
| `Status` | [PushTestStatusEnum](#pushteststatusenum) | Outcome |
| `TicketId` | string? | Expo ticket id when accepted |
| `Error` | [PushErrorCodeEnum](#pusherrorcodeenum)? | Error code reported by the push service |
| `Message` | string? | Human-readable detail |
| `MessageKey` | string? | Catalog key of `Message`; null when it is the text of the push service |

---

#### CliPermissionRule

```json
{
  "Id": "cpl_abc123",
  "TenantId": "ten_abc123",
  "Scope": "Captain",
  "VesselId": null,
  "CaptainId": "cpt_abc123",
  "EmployeeId": null,
  "Pattern": "Bash(npm test:*)",
  "Action": "Allow",
  "Description": "Remembered from cpr_abc123",
  "CreatedByUserId": "usr_admin",
  "CreatedUtc": "2026-10-05T12:01:00Z",
  "LastUpdateUtc": "2026-10-05T12:01:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `Id` | string | `cpl_` prefix |
| `TenantId` | string? | Tenant the rule applies to; null (global admins only) applies to every tenant. Tenant admins' rules always belong to their tenant; `Vessel`, `Captain` and `Employee` rules take the target's tenant |
| `Scope` | [CliPermissionRuleScopeEnum](#clipermissionrulescopeenum) | Default `Global` |
| `VesselId` | string? | Required for a `Vessel` rule |
| `CaptainId` | string? | Required for a `Captain` rule |
| `EmployeeId` | string? | Required for an `Employee` rule |
| `Pattern` | string | Rule in Claude Code permission rule syntax (validated; `400` when malformed) |
| `Action` | [CliPermissionRuleActionEnum](#clipermissionruleactionenum) | Default `Allow` |
| `Description` | string? | Optional note (max 1000 characters) |
| `CreatedByUserId` | string? | Creator (server-set) |
| `CreatedUtc`, `LastUpdateUtc` | datetime | Timestamps (UTC) |

---

#### CliPermissionResolution

The policy a captain launch runs with (`Conversation.CliPermission` for the conversation's next turn; mission logs print its
`Note`).

| Field | Type | Description |
|---|---|---|
| `Requested` | [CliPermissionPolicyEnum](#clipermissionpolicyenum) | The policy the resolution order selected |
| `Effective` | [CliPermissionPolicyEnum](#clipermissionpolicyenum) | The policy the launch uses (`Requested`, or `Refuse` after a fallback) |
| `Source` | string | `RunApproval`, `AskThread`, `Employee`, `Captain`, `DenyRule` (a `Deny` rule for every tool), or `ServerDefault` |
| `FallbackReason` | string? | Why `ApproveInArmada` runs as `Refuse`: `RuntimeUnsupported` (no permission prompt hook; only Claude Code, Mux 1.5.0 or later, pi, and ApiEndpoint have one), `NoSessionToken` (a Claude Code, Mux, or pi launch without a scoped MCP token), or `RemoteHarbor` (the launch runs on a Harbor that does not advertise the `cli-permission-prompt` capability for the runtime); null otherwise |
| `Note` | string | One-line English explanation, including where to change the policy |

---

### Enumerations

All enumerations serialize as strings in JSON (e.g., `"InProgress"`, not `2`).

#### ScopeEnum

Ownership scope for Category B configuration entities (see [Data Scoping](#data-scoping-who-sees-and-edits-what)). On workflow profiles and project profiles this is carried by the `ownershipScope` field (their `scope` field means application scope).

| Value | Description |
|---|---|
| `TenantWide` | Visible to everyone in the tenant; editable only by tenant/global admins. The default and the value for built-in/seeded objects. |
| `UserSpecific` | Owned by a single user (`UserId`); visible and editable only by that user (or an admin). |

---

#### MissionStatusEnum

| Value | Description |
|---|---|
| `Pending` | Created but not yet assigned to a captain |
| `Assigned` | Assigned to a captain, awaiting work start |
| `InProgress` | Captain is actively working |
| `WorkProduced` | Agent exited successfully; work ready for landing |
| `PullRequestOpen` | Pull request created, awaiting merge confirmation |
| `Testing` | Work complete, under automated testing |
| `Verifying` | Armada is running its checks on the finished work |
| `Review` | Awaiting human review |
| `WaitingForApproval` | The run was stopped on an unanswered command prompt with its work kept; the answer returns it to `Pending` |
| `AwaitingAnswer` | The run ended and the mission waits for the answer to an escalation, which starts it again |
| `AwaitingAmendment` | The run ended and the mission waits for an amended plan, or for its refusal |
| `Blocked` | A stage it depends on failed, and `BlockDependentsOfFailedStages` is on. Restarting that stage returns it to `Pending` |
| `Complete` | Successfully completed - code landed (terminal) |
| `Failed` | Mission failed (terminal) |
| `LandingFailed` | Landing (merge/PR) failed; may be retried |
| `Cancelled` | Mission cancelled (terminal) |

---

#### MissionModeEnum

| Value | Description |
|---|---|
| `Implementation` | Standard write mission: the captain changes the repository and the result lands or holds for review. An empty diff is treated as a no-op failure. This is the default. |
| `Audit` | Read-only audit: the captain inspects the repository and reports findings without modifying files. The landing gate treats "no commit" as success. |
| `Research` | Read-only research: the captain investigates a question and reports its conclusions without modifying files. The landing gate treats "no commit" as success. |

---

#### LandingModeEnum

| Value | Description |
|---|---|
| `LocalMerge` | Merge the branch into the default branch in the vessel's working directory; nothing is pushed |
| `MergeAndPush` | Integrate and verify in the mission dock, then push the exact verified commit to the remote target branch (the default); a dirty developer checkout is left untouched |
| `PullRequest` | Create a pull request and poll for merge confirmation |
| `MergeQueue` | Enqueue the branch into Armada's merge queue |
| `None` | No automated landing; leave work on the branch |

---

#### BranchCleanupPolicyEnum

| Value | Description |
|---|---|
| `LocalOnly` | Delete the local branch after landing |
| `LocalAndRemote` | Delete both local and remote branches after landing |
| `None` | Do not delete branches after landing |

---

#### VoyageStatusEnum

| Value | Description |
|---|---|
| `Building` | Being created: its missions are written in one transaction and none is admitted until the voyage is `Open`. A creation that does not finish (an error, or a restart part-way) is moved to `Failed` by the next health check and its missions are cancelled |
| `Open` | Every mission exists; waiting for its first mission to be admitted |
| `InProgress` | Has active missions in progress |
| `Complete` | All missions completed |
| `Failed` | A mission failed the voyage, or its creation did not finish |
| `Cancelled` | Voyage was cancelled |

---

#### PlaybookDeliveryModeEnum

| Value | Description |
|---|---|
| `InlineFullContent` | Include the entire markdown body directly in the rendered mission instructions |
| `InstructionWithReference` | **Default.** Materialize the playbook outside the worktree and instruct the model to read the resolved path (on a Harbor, where the captain cannot read the Admiral's files, it is attached into the dock instead) |
| `AttachIntoWorktree` | Materialize the playbook under the dock worktree and instruct the model to read it there |

---

#### CaptainStateEnum

| Value | Description |
|---|---|
| `Idle` | Available for assignment |
| `Working` | Actively working on a mission |
| `Stalled` | Process appears stalled (no heartbeat) |
| `Stopping` | In the process of stopping |
| `Quarantined` | Excluded from dispatch until its quarantine ends, for example at a usage limit |
| `Analyzing` | Reserved for one analysis job outside any mission |

---

#### AgentRuntimeEnum

| Value | Description |
|---|---|
| `ClaudeCode` | Anthropic Claude Code CLI |
| `Codex` | OpenAI Codex CLI |
| `Gemini` | Google Gemini CLI |
| `Cursor` | Cursor agent CLI |
| `Mux` | Mux CLI |
| `OpenCode` | OpenCode CLI (OpenAI-compatible providers) |
| `Pi` | pi coding agent CLI (pi.dev; many providers) |
| `Antigravity` | Google Antigravity CLI (`agy`) |
| `ApiEndpoint` | Armada's own agent loop over a [model endpoint](#modelendpoint) |
| `Custom` | Custom agent runtime |

---

#### MergeStatusEnum

| Value | Description |
|---|---|
| `Queued` | Waiting to be picked up |
| `Testing` | Currently being tested |
| `Passed` | Tests passed, ready to land |
| `Failed` | Tests failed |
| `Landed` | Successfully merged into target branch |
| `Cancelled` | Removed from queue |

---

#### HarborConnectionStatusEnum

| Value | Description |
|---|---|
| `Unknown` | No link has been established yet, or the state is not yet known |
| `Connected` | The Harbor currently has a live link to the Admiral |
| `Degraded` | The link is present but impaired (e.g. missed heartbeats) |
| `Disconnected` | The Harbor is registered but has no live link |

---

#### EnumerationOrderEnum

| Value | Description |
|---|---|
| `CreatedAscending` | Sort by creation date, oldest first |
| `CreatedDescending` | Sort by creation date, newest first (default) |

---

#### CliPermissionPolicyEnum

| Value | Description |
|---|---|
| `Refuse` | Tools that need approval are refused; the turn or mission continues without them |
| `ApproveInArmada` | The CLI's permission prompts become CLI permission requests that an approver decides (Claude Code, pi, Mux 1.5.0 or later, and the built-in `run_process` tool of ApiEndpoint captains; other runtimes run it as `Refuse`) |
| `Bypass` | The runtime's own permission-bypass flag (for example `--dangerously-skip-permissions`) |

---

#### PushPlatformEnum

`Ios`, `Android`.

#### PushCategoryEnum

`Proposal`, `CliPermission`, `MissionReview`, `DeploymentApproval`, `MissionFailed`, `LandingFailed`,
`CaptainStalled`, `VoyageFinished`, `ModelAlert`, `MissionTieredUp` (kind `tieredUp`, once per applied tier-up),
`RecoveryExhausted` (kind `recovery_exhausted`, once per recovery incident that used up its rescue budget; sent to the
owner and the tenant's admins), `RuntimeLogin` (1.6.0: kind `login_signed_out` when verification finds a login signed
out or expired, once until it verifies again, and kind `login_renewal_failed` when its automatic renewal fails twice in
a row; `entityId` is the login id and `url` is `/captains/logins/{id}`; sent to the login's owner and the tenant's
admins; expiry warnings are not pushed), `ReleaseApproval`, `KeyExpiry`, `ReleaseResult` (kinds `release_published` and
`release_failed`, `entityId` is the release), `Brief` and `WakeAttention` (see [Push Notifications](#push-notifications)).

#### PushTestStatusEnum

| Value | Meaning |
|---|---|
| `Sent` | Accepted by the Expo Push Service (final delivery is reported by a receipt later) |
| `Disabled` | `Push.Enabled` is false |
| `DeviceInactive` | The device is inactive; register it again from the app |
| `DeviceNotRegistered` | The push service reported the device as not registered; it was deactivated |
| `RateLimited` | The per-user rate limit was reached |
| `Failed` | The push service rejected the message or could not be reached |

#### PushErrorCodeEnum

`DeviceNotRegistered`, `MessageTooBig`, `MessageRateExceeded`, `MismatchSenderId`, `InvalidCredentials`, `Unknown`
(mapped from the Expo Push Service's `details.error`).

#### CliPermissionRequestStatusEnum

| Value | Description |
|---|---|
| `Pending` | Waiting for an approver |
| `Allowed` | Allowed by an approver or an allow rule; the tool ran with its original input |
| `Denied` | Denied by an approver or a deny rule |
| `Expired` | Only on rows from before 2.0.0: not answered in time, and denied |
| `Cancelled` | The turn or mission ended (or the Admiral restarted) before a decision; denied |

---

#### CliPermissionDecisionSourceEnum

`Approver`, `AllowRule`, `DenyRule`, `ConversationBypass` (allowed without asking because the conversation was set to
`Bypass` by `AllowForConversation`), `Timeout`, `Cancelled`, `DeliveryFailed`.

---

#### CliPermissionDecisionEnum

`AllowOnce`, `AllowAndRemember` (admins only; also stores an allow rule), `AllowForConversation` (the admin owner of the
conversation only: allows the call, sets the conversation's CLI permission policy to `Bypass`, allows the conversation's other pending
requests, and allows later prompts from the turn already running), `Deny`.

---

#### CliPermissionRuleActionEnum

`Allow`, `Deny` (deny rules win).

---

#### WorkspaceTerminalLocationEnum

`Harbor` (the Harbor that holds the vessel's checkout), `AdmiralHost` (the vessel's working directory on the Admiral's computer), `None` (no checkout).

---

#### CliPermissionRuleScopeEnum

`Global` (every captain of the rule's tenant, or of every tenant when the rule has no tenant), `Vessel` (missions on one
vessel), `Captain` (one captain), `Employee` (one employee, on any captain).

---

### Request Types

#### EnumerationQuery

Query parameters for paginated enumeration. Used as the POST body for all `/enumerate` endpoints.

```json
{
  "MaxResults": 25,
  "Order": "CreatedDescending",
  "CreatedAfter": "2026-03-01T00:00:00Z",
  "CreatedBefore": null,
  "Status": "InProgress",
  "FleetId": null,
  "VesselId": "vsl_abc123",
  "CaptainId": null,
  "VoyageId": null,
  "MissionId": null,
  "EventType": null
}
```

All fields are optional. Omitted fields use defaults. See [Pagination](#pagination) for full details.

| Field | Description |
|---|---|
| `MaxResults`, `Skip`, `ContinuationToken` | The page. `Skip` and `ContinuationToken` do not go together |
| `Order` | `CreatedDescending` (default) or `CreatedAscending` |
| `CreatedAfter`, `CreatedBefore` | Created in this range, both exclusive |
| `UpdatedAfter`, `UpdatedBefore` | Last updated in this range, both inclusive (missions) |
| `Search` | Text that an entry must contain, in either case |
| `Status` | Status of the listed type |
| `FleetId`, `VesselId`, `CaptainId`, `VoyageId`, `MissionId`, `LoginId`, `LineageId`, `ConversationId` | Entries that belong to this record |
| `Employee` | Id or name of the employee that does the work (missions) |
| `ParentMissionId`, `RootsOnly` | Children of one mission, or only missions without a parent |
| `WaitingGate`, `MaxConcurrency` | Missions held at this gate; captains with this limit |
| `EventType` | Type of event |
| `TenantId`, `UserId` | Narrow the view of an admin. Ignored for others |

A list ignores a filter that its type does not have.

---

#### VoyageRequest

Request body for creating a voyage with missions.

```json
{
  "Title": "API Hardening",
  "Description": "Security improvements",
  "VesselId": "vsl_abc123",
  "SelectedPlaybooks": [
    {"PlaybookId": "pbk_abc123", "DeliveryMode": "InlineFullContent"}
  ],
  "Pipeline": "FullPipeline",
  "Missions": [
    {"Title": "Add rate limiting", "Description": "Add rate limiting middleware"},
    {"Title": "Add input validation", "Description": "Validate all POST endpoints"}
  ]
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `Title` | string | yes | Voyage title |
| `Description` | string | no | Voyage description |
| `VesselId` | string | yes, unless a draft | Target vessel ID |
| `Missions` | array | yes, unless a draft | List of MissionRequest objects, at least one |
| `Draft` | bool | no | `true` to create the voyage empty; it then takes no `Missions`. Default `false` |
| `SelectedPlaybooks` | array | no | Ordered [SelectedPlaybook](#selectedplaybook) rows to apply to the voyage |
| `PipelineId` | string | no | Pipeline ID override |
| `Pipeline` | string | no | Pipeline name override |
| `ObjectiveId` | string? | null | Objective (backlog item) to link the voyage to |
| `CaptainAssignments` | array? | null | Per-employee captain overrides ([CaptainAssignmentOverride](#captainassignmentoverride)): each entry binds an employee to a preferred captain, a runtime login or a runtime (with optional model and strategy), and a fallback tier for every mission of that employee in the voyage |
| `CaptainTarget` | [CaptainTarget](#captaintarget)? | null | Default target for every mission that names neither a target nor `RequestedCaptainId` |
| `ApprovalOptions` | object? | null | [Approvals](#per-run-approvals) for this run: `ApproveAll`, `TimeoutSeconds` (10 to 3600, default 600), `TimeoutDecision` (default `Deny`) |
| `LandingMode` | [LandingModeEnum](#landingmodeenum)? | null | Landing mode for this voyage's missions; null inherits the vessel's, then the global default |
| `IsEvaluation` | bool | false | Evaluation work: the voyage and its missions are flagged and their stage outcomes never count as production data |

---

#### MissionRequest

A mission within a VoyageRequest.

| Field | Type | Required | Description |
|---|---|---|---|
| `Title` | string | yes | Mission title |
| `Description` | string | no | Mission description/instructions |
| `RequestedCaptainId` | string? | null | Preferred captain; used when idle, otherwise dispatch falls back by `Tier` |
| `CaptainTarget` | [CaptainTarget](#captaintarget)? | null | Captain target for the mission's first stage; wins over `RequestedCaptainId` |
| `Tier` | string? | null | Required/fallback capability tier (`CaptainTierEnum`) |
| `Employee` | string? | null | Employee for this mission (`Software Engineer`, `Code Reviewer`, `QA Engineer`, ...). When every mission names one and no pipeline is given, the vessel and fleet default pipelines are skipped and each mission runs as one stage with its employee; a single-stage pipeline takes it; a multi-stage pipeline picks its own employees and ignores it |
| `Duty` | string? | null | Duty of the work. Null is the duty the employee's name stands for, else its first ([EMPLOYEES.md](EMPLOYEES.md#several-duties); the Technical Writer's is `Document`); with no employee, the built-in employee of the duty does it |
| `Verifier` | string? | null | Employee (id or name) that does the verifying stages; never the one that builds |
| `Estimate` | object? | null | Size of the work: `Files`, `Steps`, `ContextTokens`. With one, the voyage is checked first and may be refused with `PlanDoesNotFit` |
| `WorkspaceKind` | string | `Dock` | `Dock`, `Scratch` or `None` |
| `Workspace` | object? | null | For `Scratch`: `Template`, `SeedArtifactIds`, `Persistent` |
| `Mode` | string? | null | `Implementation` (default), `Audit`, or `Research`. Audit and Research are read-only report modes whose empty diff counts as success; every stage of the mission gets this mode |
| `Key` | string? | null | Names this mission so a later one in the same request can name it as `ParentKey` |
| `ParentKey` | string? | null | Key of an earlier mission in the request: this mission becomes its child. An unknown or later key is a 400 and creates nothing |
| `StartFromMissionId` | string? | null | Finished mission (`msn_` prefix) on the same vessel whose work has not landed (its voyage has landing mode `None`): this mission starts from its branch instead of the default branch, and landing it lands both. Not with `ParentKey`. A mission that cannot be started from is a 400 that says what to do instead |
| `BranchStrategy` | string? | null | `New`, `ContinueParent` or `ForkFromParent` |
| `OwnedPaths` | string[]? | null | Files or directories (trailing `/` for a directory) this mission may change |


---

#### CaptainTarget

What a dispatch, mission, voyage, pipeline stage or preview asks for when choosing a captain (1.6.0).

| Field | Type | Default | Description |
|---|---|---|---|
| `Kind` | string | `Captain` | `Captain` (needs `CaptainId`), `Login` (needs `LoginId`: any captain on that runtime login) or `Runtime` (needs `Runtime`, optional `Model`: any captain of that runtime) |
| `CaptainId` | string? | null | Captain for kind `Captain` |
| `LoginId` | string? | null | Runtime login for kind `Login` |
| `Runtime` | string? | null | Runtime for kind `Runtime` |
| `Model` | string? | null | Exact model (case-insensitive) narrowing a `Runtime` target |
| `Strategy` | string? | null | `FirstAvailable`, `MostRemainingAllowance` (Lowest usage, measured per login), `MostUsedAllowance` (Drain one login first) or (1.7.0) `Fastest` (the lowest observed stage duration for the employee; captains without enough completed stages of it come after); null uses the server setting |
| `Strict` | bool | false | Wait for a matching captain instead of falling back to other routing |

A field the kind does not use, or a missing required one, is `400`. A `Captain` or `Login` target whose id does not
name a captain or runtime login in the caller's tenant is also `400`, with a message naming the field and the id (for
example `CaptainTarget.LoginId: runtime login 'rlg_x' was not found in this tenant.`). The same check applies on create
and update to employee `CaptainPriorities` and `Ladder` matchers (`CaptainId`, `LoginId`), pipeline stage
targets and voyage `CaptainAssignments` rows; nothing is stored when it fails.

```json
{ "Kind": "Runtime", "Runtime": "Codex", "Strategy": "MostRemainingAllowance" }
```

CLI: `armada go`, `armada mission create` and `armada voyage create` take `--captain <id|name>`, `--login <id|name>`,
`--runtime <runtime>`, `--model <model>` (with `--runtime`), `--strategy lowest-usage|first-available|drain` and
`--strict` / `--no-strict`. A target from `--login` or `--runtime` is strict unless `--no-strict` is given (so "any
Claude Code" never silently runs elsewhere); a `--captain` target may fall back unless `--strict` is given. With none of
the three, no target is sent. For example `armada go "Update dependencies" --runtime claude --strategy lowest-usage`.
`armada employee priorities <name> --priority login=personal --priority runtime=ClaudeCode --strategy lowest-usage`
replaces an employee's priorities (keys `captain=`, `login=`, `runtime=`, `model=`, `endpoint=`, `tier=`; captain and
login take an ID or name) and sets its strategy (`server` clears it); `armada employee ladder <name> --rung ...` takes
the same keys. `armada mission selection <id>` shows the target and its source, the strategy and where it came from,
the chosen login, its band and remaining percent, and why each listed runner-up lost.

#### CaptainAssignmentOverride

| Field | Type | Default | Description |
|---|---|---|---|
| `EmployeeName` | string | required | Employee the override applies to (for example `Software Engineer`, `Code Reviewer`) |
| `EmployeeId` | string? | null | Its id (`emp_`), or null when the name matches none |
| `CaptainId` | string? | null | Preferred captain |
| `LoginId` | string? | null | Any captain on this runtime login (1.6.0) |
| `Runtime` | string? | null | Any captain of this runtime (1.6.0) |
| `Model` | string? | null | Exact model narrowing `Runtime` (1.6.0) |
| `Strategy` | string? | null | Selection strategy for this employee (1.6.0); null uses the server setting |
| `FallbackTier` | string? | null | Fallback tier when the preferred captain is busy |
| `StrictCaptain` | bool | false | Wait for the named captain, login or runtime instead of falling back |
| `PromptVariant` | string? | null | Prompt variant for the employee's missions |

Name at most one of `CaptainId`, `LoginId` and `Runtime`.
---

#### StatusTransitionRequest

Request body for transitioning a mission status.

```json
{
  "Status": "InProgress"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `Status` | string | yes | Target status name (case-insensitive) |

---

#### CliPermissionDecisionRequest

Body of `POST /api/v1/cli-permissions/requests/{id}/decide` (and the WebSocket `decide_cli_permission_request` data).

```json
{
  "Decision": "AllowAndRemember",
  "Message": null,
  "RulePattern": "Bash(npm test:*)",
  "RuleScope": "Captain"
}
```

| Field | Type | Required | Description |
|---|---|---|---|
| `Decision` | [CliPermissionDecisionEnum](#clipermissiondecisionenum) | yes | `AllowOnce`, `AllowAndRemember`, `AllowForConversation`, or `Deny` (default `Deny`) |
| `Message` | string? | no | Returned to the captain with a denial; recorded with an allow (max 2000 characters) |
| `RulePattern` | string? | no | Rule stored by `AllowAndRemember`; defaults to the request's `SuggestedRule` |
| `RuleScope` | [CliPermissionRuleScopeEnum](#clipermissionrulescopeenum) | no | Scope of that rule (default `Captain`); `Vessel` uses the request's vessel (missions only), `Global` the request's tenant |

---

#### CliPermissionPolicyUpdateRequest

Body of `PUT /api/v1/captains/{id}/cli-permission-policy`.

| Field | Type | Required | Description |
|---|---|---|---|
| `Policy` | [CliPermissionPolicyEnum](#clipermissionpolicyenum)? | no | New policy, or null to clear the override (the next level of the resolution order applies) |

---

### Response Wrappers

#### DuplicateEntityErrorDetail

The `Data` of a `409 Conflict` for a value that must be unique and is already taken (see
[Duplicate entities](#duplicate-entities)).

| Field | Type | Description |
|---|---|---|
| `Code` | string | Always `DuplicateEntity` |
| `EntityType` | string | Entity type, for example `Captain`, `Fleet`, `User` |
| `Field` | string \| null | The unique field that is taken (`Name`, `Email`, `FileName`), or null when the database reported the duplicate without saying which field |
| `Value` | string \| null | The value that is taken, or null when unknown |

---

#### EnumerationResult\<T\>

Paginated result wrapper returned by all list and enumerate endpoints.

```json
{
  "Success": true,
  "MaxResults": 25,
  "Skip": 0,
  "ContinuationToken": "eyJ2IjoxLCJsIjoi...",
  "TotalRecords": 87,
  "Objects": [ ... ],
  "TotalMs": 3.14
}
```

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether the operation succeeded |
| `MaxResults` | int | Most records in a page, as used |
| `Skip` | int | Records passed over, or null when a token was followed |
| `ContinuationToken` | string | Reads the next page, or null on the last one |
| `TotalRecords` | long | Total records matching the query |
| `Objects` | array\<T\> | Result objects for this page |
| `TotalMs` | double | Query execution time in milliseconds |

---

#### VoyageProgress

Response from `GET /api/v1/voyages/{id}` and each row of `POST /api/v1/voyages/progress/enumerate`: a voyage with counts
of its missions (missions are never embedded).

| Field | Type | Description |
|---|---|---|
| `Voyage` | [Voyage](#voyage) | Voyage details |
| `TotalMissions` | int | Missions in the voyage |
| `CompletedMissions` | int | Complete or WorkProduced missions |
| `FailedMissions` | int | Failed or LandingFailed missions |
| `InProgressMissions` | int | Assigned, InProgress, Verifying, Testing, Review, or PullRequestOpen missions |
| `MissionCountsByStatus` | object | Count per mission status (only statuses with missions; at most one entry per status) |
| `VesselId` | string | Vessel of the earliest mission, or null |
| `VesselCount` | int | Distinct vessels the missions target |
| `Blockers` | [VoyageBlockerReport](#voyageblockerreport) | Only with `includeBlockers=true` (1.7.0); otherwise absent |

#### VoyageBlockerReport

Returned by `GET /api/v1/voyages/{id}/blockers` (1.7.0).

| Field | Type | Description |
|---|---|---|
| `VoyageId` | string | Voyage ID |
| `VoyageStatus` | string | Voyage status |
| `Finished` | bool | True for a `Complete`, `Failed` or `Cancelled` voyage; it then has no blockers |
| `Summary` | string | The main blocker's sentence, or what the voyage is doing when nothing blocks it (English) |
| `SummaryKey`, `SummaryParams` | string, object | The sentence as a key of the shared catalog and its values, for a client that translates |
| `MainReason` | string | The first blocker's reason, or null |
| `RunningMissions` | int | Stages running now that are not blocked |
| `Blockers` | array | [VoyageBlocker](#voyageblocker), the one holding the voyage longest first (at most 256) |
| `BlockerCount` | int | Total blockers |
| `ComputedUtc` | datetime | When it was computed |

#### VoyageBlocker

| Field | Type | Description |
|---|---|---|
| `Reason` | string | `WaitingForCapacity`, `Frozen`, `WaitingOnDependency`, `HeldForReview`, `WaitingForApproval`, `AwaitingAnswer`, `AwaitingAmendment`, `AwaitingLanding`, `LandingInProgress`, `LandingFailed`, `BackingOff`, `OverBudget`, `PausedForPerson`, `RecoveryPending`, `NoEligibleCaptain` or `Unknown` |
| `MissionId` | string | The stage, or null for a voyage-wide blocker |
| `MissionTitle` | string | The stage's title |
| `EmployeeName` | string | The stage's employee |
| `MissionStatus` | string | The stage's status |
| `DetailCode` | string | The finer reason: the assignment blocker reason (for example `NoIdleCaptain`), the merge entry status, the failure kind, or the captain state |
| `CaptainId` | string | The captain involved, or null |
| `SinceUtc` | datetime | Since when the stage has been held for this reason (best known start) |
| `EstimatedClearUtc` | datetime | When it is expected to clear, when computable (a backoff, a quota reset, a review deadline); otherwise null |
| `Summary` | string | One sentence (English) |
| `SummaryKey`, `SummaryParams` | string, object | The same sentence as a catalog key and its values |
| `Actions` | array | Suggested actions (at most 5): `Kind` (`RetryLanding`, `ReleaseHold`, `ExtendBudget`, `ChooseCaptain`, `RestartStage`), `Method`, `Path`, `Summary` |

---

#### MissionDiff

Response from `GET /api/v1/missions/{id}/diff`.

```json
{
  "MissionId": "msn_abc123",
  "Branch": "armada/msn_abc123",
  "Diff": "diff --git ..."
}
```

| Field | Type | Description |
|---|---|---|
| `MissionId` | string | Mission ID |
| `Branch` | string | Branch name |
| `Diff` | string | Git diff output |

---

#### MissionLog

Response from `GET /api/v1/missions/{id}/log`.

```json
{
  "MissionId": "msn_abc123",
  "Log": "line1\nline2\n...",
  "Lines": 100,
  "TotalLines": 542
}
```

| Field | Type | Description |
|---|---|---|
| `MissionId` | string | Mission ID |
| `Log` | string | Log content (newline-delimited) |
| `Lines` | integer | Number of lines returned |
| `TotalLines` | integer | Total lines in log file |

---

#### CaptainLog

Response from `GET /api/v1/captains/{id}/log`.

```json
{
  "CaptainId": "cpt_abc123",
  "Log": "line1\nline2\n...",
  "Lines": 100,
  "TotalLines": 203
}
```

| Field | Type | Description |
|---|---|---|
| `CaptainId` | string | Captain ID |
| `Log` | string | Log content (newline-delimited) |
| `Lines` | integer | Number of lines returned |
| `TotalLines` | integer | Total lines in log file |

---

#### ModelEndpointProbeResult

Result of `POST /api/v1/model-endpoints/{id}/validate`. Describes the outcome of a single real request against the provider.

```json
{
  "Success": true,
  "BaseUrl": "https://api.openai.com/v1",
  "LatencyMs": 92,
  "StatusCode": 200,
  "Error": null,
  "EmbeddingDimensions": 1536,
  "SampleText": null,
  "TimestampUtc": "2026-03-07T12:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `Success` | bool | Whether the probe request succeeded |
| `BaseUrl` | string \| null | Base URL that was probed |
| `LatencyMs` | int | Round-trip latency in milliseconds |
| `StatusCode` | int \| null | HTTP status code returned by the provider, when available |
| `Error` | string \| null | Error text when the probe failed |
| `EmbeddingDimensions` | int \| null | Dimensionality returned by an embedding probe |
| `SampleText` | string \| null | Sample completion text returned by an inference probe |
| `Note` | string \| null | Validation only: set for an Admiral-local address (`localhost`, a loopback IP), saying a Harbor-hosted mission calls that address on the Harbor's computer, which the check did not reach |
| `DiscoveredContextLength` | int \| null | Validation only: the context window the model server reported, when the endpoint sets no `contextLength` and does not require a Harbor; stored on the endpoint |
| `DiscoveredContextSource` | string \| null | Where `DiscoveredContextLength` was read |
| `ContextDiscoveryNote` | string \| null | Why discovery found no window (for example, the model is not loaded and its Modelfile sets no `num_ctx`) |
| `TimestampUtc` | datetime | When the probe ran (UTC) |

---

#### ModelEndpointHealthSweepResponse

Result of `POST /api/v1/model-endpoints/health-check`.

```json
{
  "DistinctBaseUrlsProbed": 3
}
```

| Field | Type | Description |
|---|---|---|
| `DistinctBaseUrlsProbed` | int | Number of distinct base URLs probed during the sweep |

---

## Quick Endpoint Summary

Every REST route of this version with the permission level it declares (`NoAuthRequired`, `Authenticated`, `TenantAdmin`,
`AdminOnly`; see [Authorization Tiers](#authorization-tiers)). A handler may narrow it further by ownership or role, as the matrix
and the section of each route say. `/openapi.json` and `/swagger` have the schemas.

<!-- BEGIN GENERATED: routes (scripts/common/generate-api-surface.sh) -->

903 routes.

| Method | Route | What it does | Body | Auth |
|---|---|---|---|---|
| POST | `/api/v1/a2a/peers` | Register a peer | `A2APeerRequest` | TenantAdmin |
| POST | `/api/v1/a2a/peers/enumerate` | Enumerate peers | `A2APeerEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/a2a/peers/{id}` | Remove a peer |  | TenantAdmin |
| GET | `/api/v1/a2a/peers/{id}` | Get a peer |  | Authenticated |
| PUT | `/api/v1/a2a/peers/{id}` | Change a peer | `A2APeerRequest` | TenantAdmin |
| GET | `/api/v1/a2a/signing-keys` | List the card signing keys |  | TenantAdmin |
| POST | `/api/v1/a2a/signing-keys/rotate` | Rotate the card signing key |  | TenantAdmin |
| GET | `/api/v1/account-notices` | List account notices |  | Authenticated |
| POST | `/api/v1/account-notices/enumerate` | Enumerate account notices | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/account-notices/{id}/sent` | Mark an account notice as sent (admin only) |  | AdminOnly |
| POST | `/api/v1/account/elevate` | Elevate the session | `ElevateRequest` | Authenticated |
| PUT | `/api/v1/account/password` | Change the caller's password | `PasswordChangeRequest` | Authenticated |
| DELETE | `/api/v1/account/session` | Sign out |  | Authenticated |
| POST | `/api/v1/activity/synthetic` | Generate historical synthetic activity for screenshots | `SyntheticActivityRequest` | AdminOnly |
| POST | `/api/v1/agent-tasks` | Ask an employee | `AgentTaskCreateRequest` | Authenticated |
| POST | `/api/v1/agent-tasks/enumerate` | Enumerate agent tasks | `AgentTaskEnumerateRequest` | Authenticated |
| GET | `/api/v1/agent-tasks/{id}` | Get an agent task |  | Authenticated |
| POST | `/api/v1/agent-tasks/{id}/cancel` | Cancel an agent task |  | Authenticated |
| GET | `/api/v1/artifacts` | List artifacts |  | Authenticated |
| POST | `/api/v1/artifacts` | Upload an artifact | `ArtifactPutRequest` | Authenticated |
| POST | `/api/v1/artifacts/enumerate` | Enumerate artifacts | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/artifacts/{id}` | Delete an artifact |  | Authenticated |
| GET | `/api/v1/artifacts/{id}` | Get an artifact |  | Authenticated |
| POST | `/api/v1/artifacts/{id}/attachments` | Attach an artifact | `ArtifactAttachRequest` | Authenticated |
| GET | `/api/v1/artifacts/{id}/content` | Download an artifact |  | Authenticated |
| POST | `/api/v1/audit/agents/enumerate` | Enumerate agent acts | `AgentActQuery` | Authenticated |
| GET | `/api/v1/audit/agents/export` | Export agent acts |  | Authenticated |
| GET | `/api/v1/audit/agents/{id}` | Get an agent act |  | Authenticated |
| POST | `/api/v1/authenticate` | Sign in | `AuthenticateRequest` | NoAuthRequired |
| GET | `/api/v1/backup` | Download backup |  | AdminOnly |
| GET | `/api/v1/battery/packs` | List battery packs |  | Authenticated |
| POST | `/api/v1/battery/packs` | Create battery pack | `BatteryPackEditRequest` | AdminOnly |
| POST | `/api/v1/battery/packs/enumerate` | Enumerate fixture battery packs | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/battery/packs/{packId}` | Delete battery pack |  | AdminOnly |
| GET | `/api/v1/battery/packs/{packId}` | Get battery pack |  | Authenticated |
| DELETE | `/api/v1/battery/packs/{packId}/files` | Delete battery pack file |  | AdminOnly |
| GET | `/api/v1/battery/packs/{packId}/files` | Read battery pack file |  | Authenticated |
| PUT | `/api/v1/battery/packs/{packId}/files` | Write battery pack file | `BatteryPackTextFile` | AdminOnly |
| PUT | `/api/v1/battery/packs/{packId}/manifest` | Update battery pack manifest | `BatteryPackEditRequest` | AdminOnly |
| POST | `/api/v1/battery/packs/{packId}/validate` | Validate battery pack |  | Authenticated |
| POST | `/api/v1/battery/reviewer-runs` | Measure whether the reviewers catch defects | `ReviewerBatteryRequest` | TenantAdmin |
| GET | `/api/v1/battery/runs` | List battery runs |  | Authenticated |
| POST | `/api/v1/battery/runs` | Run the fixture battery | `BatteryRunRequest` | TenantAdmin |
| POST | `/api/v1/battery/runs/enumerate` | Enumerate battery runs | `BatteryRunQuery` | Authenticated |
| GET | `/api/v1/battery/runs/{id}` | Get a battery run |  | Authenticated |
| POST | `/api/v1/battery/runs/{id}/cancel` | Cancel a battery run | `BatteryRunCancelRequest` | TenantAdmin |
| GET | `/api/v1/battery/runs/{id}/results` | List a battery run's results |  | Authenticated |
| POST | `/api/v1/battery/runs/{id}/results/enumerate` | Enumerate a battery run's results | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/blackbox` | List black box entries |  | Authenticated |
| POST | `/api/v1/blackbox/backfill` | Backfill black box entries | `BlackBoxBackfillRequest` | AdminOnly |
| POST | `/api/v1/blackbox/bundle` | Build a maintainer bundle | `BlackBoxBundleRequest` | Authenticated |
| POST | `/api/v1/blackbox/delete` | Delete black box entries | `BlackBoxDeleteManyRequest` | TenantAdmin |
| POST | `/api/v1/blackbox/enumerate` | Enumerate black box entries | `BlackBoxEnumerateRequest` | Authenticated |
| POST | `/api/v1/blackbox/fingerprints/enumerate` | Enumerate black box fingerprints | `BlackBoxFingerprintEnumerateRequest` | Authenticated |
| GET | `/api/v1/blackbox/fingerprints/{fingerprint}/trend` | Get the trend of a black box failure mode |  | Authenticated |
| POST | `/api/v1/blackbox/gc` | Run black box garbage collection now | `BlackBoxGcRunRequest` | AdminOnly |
| POST | `/api/v1/blackbox/hotspots/enumerate` | Enumerate black box hotspots | `BlackBoxHotspotEnumerateRequest` | Authenticated |
| POST | `/api/v1/blackbox/purge` | Purge black box entries by filter | `BlackBoxPurgeRequest` | AdminOnly |
| GET | `/api/v1/blackbox/recovery-stats` | Get black box recovery statistics |  | Authenticated |
| POST | `/api/v1/blackbox/recovery-stats/enumerate` | Enumerate black box recovery statistics | `BlackBoxRecoveryStatsRequest` | Authenticated |
| POST | `/api/v1/blackbox/resilience-gaps/enumerate` | Enumerate Armada resilience gaps | `BlackBoxResilienceGapRequest` | Authenticated |
| GET | `/api/v1/blackbox/retention` | Get black box retention status |  | TenantAdmin |
| POST | `/api/v1/blackbox/search` | Search black box entries | `BlackBoxSearchRequest` | Authenticated |
| GET | `/api/v1/blackbox/storage` | Get black box storage status |  | AdminOnly |
| POST | `/api/v1/blackbox/storage/migrate` | Start a black box storage migration | `BlackBoxStorageMigrationRequest` | AdminOnly |
| GET | `/api/v1/blackbox/storage/migrations/{id}` | Get a black box storage migration job |  | AdminOnly |
| DELETE | `/api/v1/blackbox/{id}` | Delete a black box entry |  | TenantAdmin |
| GET | `/api/v1/blackbox/{id}` | Get a black box entry |  | Authenticated |
| GET | `/api/v1/blackbox/{id}/brief` | Get the FIX THIS brief of a black box entry |  | Authenticated |
| GET | `/api/v1/blackbox/{id}/diff/{otherId}` | Diff two black box entries |  | Authenticated |
| GET | `/api/v1/blackbox/{id}/download` | Download a black box entry |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/export-fixture` | Export a black box entry as a regression fixture | `BlackBoxFixtureExportRequest` | AdminOnly |
| GET | `/api/v1/blackbox/{id}/nearby-successes` | List an entry's nearby successes |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/nearby-successes/enumerate` | Enumerate an entry's nearby successes | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/blackbox/{id}/notes` | List the notes on a black box entry |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/notes` | Add a note to a black box entry | `BlackBoxNoteAddRequest` | Authenticated |
| POST | `/api/v1/blackbox/{id}/notes/enumerate` | Enumerate the notes on a black box entry | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/blackbox/{id}/objects` | List the objects of a black box entry |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/objects/enumerate` | Enumerate the objects of a black box entry | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/blackbox/{id}/objects/{name}` | Read a black box object |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/pin` | Pin a black box entry |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/reanalyze` | Re-run enrichment and analysis of a black box entry |  | TenantAdmin |
| POST | `/api/v1/blackbox/{id}/recommendations/{recommendationId}/apply` | Apply a configuration recommendation of a black box entry | `BlackBoxRecommendationApplyRequest` | Authenticated |
| POST | `/api/v1/blackbox/{id}/recovery/{pathId}` | Run a recovery path of a black box entry | `BlackBoxRecoveryRunRequest` | Authenticated |
| POST | `/api/v1/blackbox/{id}/resolve` | Resolve a black box entry | `BlackBoxResolveRequest` | Authenticated |
| GET | `/api/v1/blackbox/{id}/sections/{section}` | Get one section of a black box record |  | Authenticated |
| GET | `/api/v1/blackbox/{id}/timeline` | Get an entry's combined timeline |  | Authenticated |
| POST | `/api/v1/blackbox/{id}/timeline/enumerate` | Enumerate an entry's combined timeline | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/blackbox/{id}/unpin` | Unpin a black box entry |  | Authenticated |
| POST | `/api/v1/budgets` | Set a budget | `BudgetRequest` | Authenticated |
| POST | `/api/v1/budgets/enumerate` | Enumerate budgets | `BudgetEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/budgets/{id}` | Clear a budget |  | Authenticated |
| GET | `/api/v1/budgets/{id}` | Get a budget |  | Authenticated |
| GET | `/api/v1/captain-selection-decisions/{id}` | Read captain selection detail |  | Authenticated |
| GET | `/api/v1/captain-selection-decisions/{id}/candidates` | Read captain selection candidates |  | Authenticated |
| POST | `/api/v1/captain-selection-decisions/{id}/candidates/enumerate` | Read captain selection candidates | `CaptainSelectionHistoryQuery` | Authenticated |
| POST | `/api/v1/captain-selection/employee-priorities/preview` | Preview employee captain priorities | `EmployeePriorityPreviewRequest` | Authenticated |
| POST | `/api/v1/captain-selection/preview` | Preview captain selection for a target | `CaptainTargetPreviewRequest` | Authenticated |
| GET | `/api/v1/captains` | List all captains |  | Authenticated |
| POST | `/api/v1/captains` | Create a captain | `Captain` | TenantAdmin |
| POST | `/api/v1/captains/delete/multiple` | Batch delete multiple captains | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/captains/enumerate` | Enumerate captains | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/captains/{id}` | Delete a captain |  | TenantAdmin |
| GET | `/api/v1/captains/{id}` | Get a captain |  | Authenticated |
| PUT | `/api/v1/captains/{id}` | Update a captain | `Captain` | TenantAdmin |
| POST | `/api/v1/captains/{id}/chat` | Chat with a captain | `CaptainChatRequest` | TenantAdmin |
| PUT | `/api/v1/captains/{id}/cli-permission-policy` | Set a captain's CLI tool permission policy | `CliPermissionPolicyUpdateRequest` | TenantAdmin |
| POST | `/api/v1/captains/{id}/evaluate` | Evaluate a captain | `EvaluateCaptainRequest` | TenantAdmin |
| GET | `/api/v1/captains/{id}/first-response` | Observed first-response time of a captain |  | Authenticated |
| GET | `/api/v1/captains/{id}/log` | Get current log for a captain |  | Authenticated |
| GET | `/api/v1/captains/{id}/stage-speed` | Observed stage speed of a captain |  | Authenticated |
| POST | `/api/v1/captains/{id}/stop` | Stop a captain |  | TenantAdmin |
| GET | `/api/v1/captains/{id}/tools` | Describe captain tools |  | Authenticated |
| POST | `/api/v1/captains/{id}/tools/enumerate` | Enumerate captain tools | `CaptainToolsQuery` | Authenticated |
| POST | `/api/v1/captains/{id}/unquarantine` | Lift a captain's quarantine |  | TenantAdmin |
| POST | `/api/v1/captains/{id}/usage/capture` | Capture captain account usage | `UsageCaptureArgs` | TenantAdmin |
| POST | `/api/v1/chat/connections` | Connect Slack or Teams | `ChatConnectionRequest` | TenantAdmin |
| POST | `/api/v1/chat/connections/enumerate` | Enumerate chat connections | `ChatConnectionEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/chat/connections/{id}` | Delete a chat connection |  | TenantAdmin |
| GET | `/api/v1/chat/connections/{id}` | Get a chat connection |  | Authenticated |
| PUT | `/api/v1/chat/connections/{id}` | Change a chat connection | `ChatConnectionRequest` | TenantAdmin |
| POST | `/api/v1/chat/connections/{id}/check-channel` | Check a channel before it is linked | `ChatChannelCheckRequest` | TenantAdmin |
| POST | `/api/v1/chat/connections/{id}/link-code` | Link your chat account |  | Authenticated |
| POST | `/api/v1/chat/connections/{id}/teams` | Deliver to a Teams connection |  | NoAuthRequired |
| POST | `/api/v1/chat/links` | Link a chat channel | `ChatLinkRequest` | TenantAdmin |
| POST | `/api/v1/chat/links/enumerate` | Enumerate chat links | `ChatLinkEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/chat/links/{id}` | Delete a chat link |  | TenantAdmin |
| GET | `/api/v1/chat/links/{id}` | Get a chat link |  | Authenticated |
| PUT | `/api/v1/chat/links/{id}` | Change a chat link | `ChatLinkRequest` | TenantAdmin |
| POST | `/api/v1/chat/links/{id}/test` | Test a chat link |  | TenantAdmin |
| GET | `/api/v1/chat/manifests/{provider}` | Get the app manifest for Slack or Teams |  | Authenticated |
| POST | `/api/v1/chat/people/enumerate` | Enumerate linked chat accounts | `ChatPersonEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/chat/people/{id}` | Unlink a chat account |  | Authenticated |
| POST | `/api/v1/chat/posts/enumerate` | Enumerate chat posts | `ChatPostEnumerateRequest` | TenantAdmin |
| GET | `/api/v1/check-runs` | List check runs |  | Authenticated |
| POST | `/api/v1/check-runs` | Run a check | `CheckRunRequest` | TenantAdmin |
| POST | `/api/v1/check-runs/enumerate` | Enumerate check runs | `CheckRunQuery` | Authenticated |
| POST | `/api/v1/check-runs/import` | Import an external check | `CheckRunImportRequest` | TenantAdmin |
| POST | `/api/v1/check-runs/sync/github-actions` | Sync GitHub Actions runs | `GitHubActionsSyncRequest` | TenantAdmin |
| DELETE | `/api/v1/check-runs/{id}` | Delete a check run |  | TenantAdmin |
| GET | `/api/v1/check-runs/{id}` | Get a check run |  | Authenticated |
| POST | `/api/v1/check-runs/{id}/retry` | Retry a check run |  | TenantAdmin |
| POST | `/api/v1/cli-permissions/requests/enumerate` | Enumerate CLI permission requests | `CliPermissionRequestEnumerateRequest` | Authenticated |
| GET | `/api/v1/cli-permissions/requests/{id}` | Get a CLI permission request |  | Authenticated |
| POST | `/api/v1/cli-permissions/requests/{id}/decide` | Decide a CLI permission request | `CliPermissionDecisionRequest` | Authenticated |
| POST | `/api/v1/cli-permissions/rules` | Create a CLI permission rule | `CliPermissionRule` | TenantAdmin |
| POST | `/api/v1/cli-permissions/rules/enumerate` | Enumerate CLI permission rules | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/cli-permissions/rules/{id}` | Delete a CLI permission rule |  | TenantAdmin |
| GET | `/api/v1/cli-permissions/rules/{id}` | Get a CLI permission rule |  | Authenticated |
| PUT | `/api/v1/cli-permissions/rules/{id}` | Update a CLI permission rule | `CliPermissionRule` | TenantAdmin |
| POST | `/api/v1/consults/enumerate` | Enumerate consults | `ConsultEnumerateRequest` | Authenticated |
| GET | `/api/v1/consults/{id}` | Get a consult |  | Authenticated |
| POST | `/api/v1/conversation-folders` | Create a conversation folder | `ConversationFolderCreateRequest` | Authenticated |
| POST | `/api/v1/conversation-folders/enumerate` | Enumerate conversation folders | `ConversationFolderEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/conversation-folders/{id}` | Delete a conversation folder |  | Authenticated |
| GET | `/api/v1/conversation-folders/{id}` | Read a conversation folder |  | Authenticated |
| PUT | `/api/v1/conversation-folders/{id}` | Update a conversation folder | `ConversationFolderUpdateRequest` | Authenticated |
| POST | `/api/v1/conversations` | Create a conversation | `ConversationCreateRequest` | Authenticated |
| GET | `/api/v1/conversations/actions` | List actions |  | Authenticated |
| POST | `/api/v1/conversations/delete/multiple` | Delete multiple conversations | `DeleteMultipleRequest` | Authenticated |
| POST | `/api/v1/conversations/enumerate` | Enumerate conversations | `ConversationEnumerateRequest` | Authenticated |
| POST | `/api/v1/conversations/move` | Move conversations | `ConversationMoveRequest` | Authenticated |
| DELETE | `/api/v1/conversations/{id}` | Delete a conversation |  | Authenticated |
| GET | `/api/v1/conversations/{id}` | Read a conversation |  | Authenticated |
| PUT | `/api/v1/conversations/{id}` | Update a conversation | `ConversationUpdateRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/actions` | Run an action | `ConversationActionRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/cancel` | Stop the running turn |  | Authenticated |
| POST | `/api/v1/conversations/{id}/captain-reassign` | Move a waiting reply to another captain | `ConversationCaptainReassignRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/messages` | Send a message | `ConversationMessageSendRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/messages/enumerate` | Enumerate conversation messages | `ConversationMessageEnumerateRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/proposals/enumerate` | Enumerate a conversation's proposals | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/approve` | Approve a proposal | `ProposalAnswerRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/deny` | Deny a proposal | `ProposalAnswerRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/answer` | Answer the questions of a conversation | `ConversationQuestionAnswerRequest` | Authenticated |
| POST | `/api/v1/conversations/{id}/questions/{questionSetId}/dismiss` | Dismiss the questions of a conversation |  | Authenticated |
| POST | `/api/v1/conversations/{id}/read` | Mark a conversation read |  | Authenticated |
| POST | `/api/v1/conversations/{id}/summarize` | Summarize a conversation |  | Authenticated |
| POST | `/api/v1/conversations/{id}/tool-calls/enumerate` | Enumerate tool calls | `ConversationToolCallQuery` | Authenticated |
| POST | `/api/v1/conversations/{id}/unread` | Mark a conversation unread |  | Authenticated |
| POST | `/api/v1/conversations/{id}/work/enumerate` | Enumerate a conversation's tracked work | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/conversations/{id}/work/{workId}` | Read a work snapshot |  | Authenticated |
| POST | `/api/v1/conversations/{id}/work/{workId}/missions/enumerate` | Enumerate a tracked work item's missions | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/conversations/{id}/work/{workId}/targets/enumerate` | Enumerate a tracked fleet action run's targets | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/credentials` | List credentials |  | Authenticated |
| POST | `/api/v1/credentials` | Create a personal token | `CredentialIssueRequest` | Authenticated |
| POST | `/api/v1/credentials/enroll` | Exchange an enrollment code | `EnrollRequest` | NoAuthRequired |
| POST | `/api/v1/credentials/enrollment-codes` | Create an enrollment code | `CredentialIssueRequest` | Authenticated |
| POST | `/api/v1/credentials/enumerate` | Enumerate credentials | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/credentials/harbor` | Create a Harbor token | `CredentialIssueRequest` | Authenticated |
| POST | `/api/v1/credentials/harness` | Create a harness token | `CredentialIssueRequest` | Authenticated |
| POST | `/api/v1/credentials/provisioning` | Create a provisioning credential | `CredentialIssueRequest` | AdminOnly |
| POST | `/api/v1/credentials/rotate-issued-before-upgrade` | Replace every token issued before 2.0 |  | TenantAdmin |
| DELETE | `/api/v1/credentials/{id}` | Delete credential |  | Authenticated |
| GET | `/api/v1/credentials/{id}` | Get credential by ID |  | Authenticated |
| PUT | `/api/v1/credentials/{id}` | Update credential | `Credential` | Authenticated |
| GET | `/api/v1/credentials/{id}/approvals` | Get the approvals lent to a token |  | Authenticated |
| PUT | `/api/v1/credentials/{id}/approvals` | Lend approvals to a token | `LentApprovals` | Authenticated |
| POST | `/api/v1/credentials/{id}/reveal` | Reveal a token | `RevealRequest` | TenantAdmin |
| GET | `/api/v1/credentials/{id}/reveal-scope` | Get the reveal scope of a token |  | Authenticated |
| PUT | `/api/v1/credentials/{id}/reveal-scope` | Set the reveal scope of a token | `RevealScopeRequest` | TenantAdmin |
| POST | `/api/v1/credentials/{id}/rotate` | Replace a token |  | Authenticated |
| GET | `/api/v1/deployments` | List deployments |  | Authenticated |
| POST | `/api/v1/deployments` | Create a deployment | `DeploymentUpsertRequest` | TenantAdmin |
| POST | `/api/v1/deployments/enumerate` | Enumerate deployments | `DeploymentQuery` | Authenticated |
| DELETE | `/api/v1/deployments/{id}` | Delete a deployment |  | TenantAdmin |
| GET | `/api/v1/deployments/{id}` | Get a deployment |  | Authenticated |
| PUT | `/api/v1/deployments/{id}` | Update a deployment | `DeploymentUpsertRequest` | TenantAdmin |
| POST | `/api/v1/deployments/{id}/approve` | Approve a deployment | `DeploymentApprovalBody` | TenantAdmin |
| POST | `/api/v1/deployments/{id}/deny` | Deny a deployment | `DeploymentApprovalBody` | TenantAdmin |
| POST | `/api/v1/deployments/{id}/rollback` | Rollback a deployment |  | TenantAdmin |
| POST | `/api/v1/deployments/{id}/verify` | Run post-deploy verification |  | TenantAdmin |
| GET | `/api/v1/directory` | Search the directory |  | Authenticated |
| POST | `/api/v1/disputes/enumerate` | Enumerate disputes | `DisputeEnumerateRequest` | Authenticated |
| GET | `/api/v1/disputes/{id}` | Get a dispute |  | Authenticated |
| POST | `/api/v1/disputes/{id}/decide` | Decide a dispute | `DisputeDecisionRequest` | Authenticated |
| GET | `/api/v1/docks` | List docks |  | Authenticated |
| POST | `/api/v1/docks/delete/multiple` | Batch delete multiple docks | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/docks/enumerate` | Enumerate docks | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/docks/{id}` | Delete a dock |  | TenantAdmin |
| GET | `/api/v1/docks/{id}` | Get a dock |  | Authenticated |
| DELETE | `/api/v1/docks/{id}/purge` | Force purge a dock |  | TenantAdmin |
| POST | `/api/v1/docks/{id}/repair` | Repair a dock worktree |  | TenantAdmin |
| POST | `/api/v1/docks/{id}/unstick` | Unstick a wedged dock |  | TenantAdmin |
| GET | `/api/v1/doctor` | Run system health diagnostics |  | Authenticated |
| POST | `/api/v1/employee-templates` | Create an employee template | `EmployeeTemplateRequest` | TenantAdmin |
| POST | `/api/v1/employee-templates/enumerate` | Enumerate employee templates | `EmployeeTemplateEnumerateRequest` | Authenticated |
| POST | `/api/v1/employee-templates/import` | Import an employee template | `EmployeeTemplateImportRequest` | TenantAdmin |
| GET | `/api/v1/employee-templates/library` | List the template library |  | Authenticated |
| POST | `/api/v1/employee-templates/library/enumerate` | Enumerate the template library | `PagedQuery` | Authenticated |
| GET | `/api/v1/employee-templates/library/{name}` | Get a library template |  | Authenticated |
| DELETE | `/api/v1/employee-templates/{id}` | Delete an employee template |  | TenantAdmin |
| GET | `/api/v1/employee-templates/{id}` | Get an employee template |  | Authenticated |
| PUT | `/api/v1/employee-templates/{id}` | Update an employee template | `EmployeeTemplateRequest` | TenantAdmin |
| POST | `/api/v1/employees` | Create an employee | `EmployeeCreateRequest` | Authenticated |
| GET | `/api/v1/employees/by-name/{name}` | Get an employee by name |  | Authenticated |
| POST | `/api/v1/employees/enumerate` | Enumerate employees | `EmployeeEnumerateRequest` | Authenticated |
| POST | `/api/v1/employees/hire` | Hire an employee | `HireRequest` | Authenticated |
| POST | `/api/v1/employees/hire/preview` | Preview a hire | `HireRequest` | Authenticated |
| DELETE | `/api/v1/employees/{id}` | Retire an employee |  | Authenticated |
| GET | `/api/v1/employees/{id}` | Get an employee |  | Authenticated |
| PUT | `/api/v1/employees/{id}` | Update an employee | `EmployeeUpdateRequest` | Authenticated |
| GET | `/api/v1/employees/{id}/agent-card` | Get an employee's Agent Card |  | Authenticated |
| PUT | `/api/v1/employees/{id}/agent-card` | Override an employee's Agent Card | `AgentCardOverrides` | Authenticated |
| GET | `/api/v1/employees/{id}/agent-card/lint` | Lint an employee's Agent Card |  | Authenticated |
| POST | `/api/v1/employees/{id}/authority` | Grant an authority | `AuthorityGrantRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/authority/enumerate` | Enumerate an employee's authority | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/employees/{id}/authority/preview` | Preview an employee's authority | `AuthorityPreviewRequest` | Authenticated |
| DELETE | `/api/v1/employees/{id}/authority/{itemId}` | Revoke an authority |  | Authenticated |
| PUT | `/api/v1/employees/{id}/cli-permission-policy` | Set an employee's CLI tool permission policy | `CliPermissionPolicyUpdateRequest` | TenantAdmin |
| GET | `/api/v1/employees/{id}/desk` | Get an employee's desk |  | Authenticated |
| GET | `/api/v1/employees/{id}/duties` | Get an employee's duties |  | Authenticated |
| GET | `/api/v1/employees/{id}/envelopes` | Get the envelopes of an employee |  | Authenticated |
| PUT | `/api/v1/employees/{id}/envelopes` | Set an envelope of an employee | `EmployeeEnvelopeRequest` | Authenticated |
| PUT | `/api/v1/employees/{id}/exposure` | Set an employee's exposure | `EmployeeExposureRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/inbox/enumerate` | Enumerate an employee's inbox | `EmployeeInboxEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/employees/{id}/locks` | Unlock an employee |  | Authenticated |
| GET | `/api/v1/employees/{id}/locks` | Get the locks of an employee |  | Authenticated |
| PUT | `/api/v1/employees/{id}/locks` | Lock an employee against retuning | `EmployeeLockRequest` | Authenticated |
| DELETE | `/api/v1/employees/{id}/mcp-tool` | Stop offering an employee as an MCP tool |  | Authenticated |
| GET | `/api/v1/employees/{id}/mcp-tool` | Get the MCP tool an employee is offered as |  | Authenticated |
| PUT | `/api/v1/employees/{id}/mcp-tool` | Offer an employee as an MCP tool | `EmployeeToolRequest` | Authenticated |
| GET | `/api/v1/employees/{id}/memory` | List an employee's notes |  | Authenticated |
| POST | `/api/v1/employees/{id}/memory` | Write a note | `MemoryNoteRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/memory/enumerate` | Enumerate an employee's notes | `EmployeeMemoryEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/employees/{id}/memory/{memoryId}` | Delete a note |  | Authenticated |
| GET | `/api/v1/employees/{id}/memory/{memoryId}` | Get a note |  | Authenticated |
| PUT | `/api/v1/employees/{id}/memory/{memoryId}` | Change a note | `MemoryNoteRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/move` | Move an employee | `MoveRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/move/preview` | Preview a move | `MoveRequest` | Authenticated |
| GET | `/api/v1/employees/{id}/next-wake` | Get the next wake of an employee |  | Authenticated |
| POST | `/api/v1/employees/{id}/restore` | Restore a retired employee | `RestoreRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/retire` | Retire an employee | `RetireRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/retire/preview` | Preview a retirement | `RetireRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/retune` | Retune an employee | `RetuneRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/retune/preview` | Preview a retune | `RetuneRequest` | Authenticated |
| POST | `/api/v1/employees/{id}/revisions/enumerate` | Enumerate an employee's revisions | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/employees/{id}/revisions/{number}` | Get a revision |  | Authenticated |
| GET | `/api/v1/employees/{id}/revisions/{number}/effect` | Compare a revision with the one before it |  | Authenticated |
| POST | `/api/v1/employees/{id}/revisions/{number}/rollback` | Roll an employee back | `EmployeeChangeNote` | Authenticated |
| GET | `/api/v1/employees/{id}/skills` | Get the skills of an employee |  | Authenticated |
| PUT | `/api/v1/employees/{id}/skills` | Set the skills of an employee | `EmployeeSkillsRequest` | Authenticated |
| GET | `/api/v1/employees/{id}/tool-grants` | List an employee's tool servers |  | Authenticated |
| POST | `/api/v1/employees/{id}/tool-grants` | Grant a tool server | `ToolGrantRequest` | TenantAdmin |
| DELETE | `/api/v1/employees/{id}/tool-grants/{serverId}` | Revoke a tool server grant |  | TenantAdmin |
| GET | `/api/v1/employees/{id}/track-record` | Get an employee's track record |  | Authenticated |
| POST | `/api/v1/employees/{id}/trials` | Start a trial | `TrialStartRequest` | Authenticated |
| GET | `/api/v1/environments` | List environments |  | Authenticated |
| POST | `/api/v1/environments` | Create an environment | `DeploymentEnvironmentUpsertRequest` | TenantAdmin |
| POST | `/api/v1/environments/enumerate` | Enumerate environments | `DeploymentEnvironmentQuery` | Authenticated |
| DELETE | `/api/v1/environments/{id}` | Delete an environment |  | TenantAdmin |
| GET | `/api/v1/environments/{id}` | Get an environment |  | Authenticated |
| PUT | `/api/v1/environments/{id}` | Update an environment | `DeploymentEnvironmentUpsertRequest` | TenantAdmin |
| POST | `/api/v1/escalations/enumerate` | Enumerate escalations | `EscalationEnumerateRequest` | Authenticated |
| GET | `/api/v1/escalations/{id}` | Get an escalation |  | Authenticated |
| POST | `/api/v1/escalations/{id}/answer` | Answer an escalation | `EscalationAnswerRequest` | Authenticated |
| POST | `/api/v1/escalations/{id}/pass-up` | Pass an escalation up | `EscalationPassUpRequest` | Authenticated |
| GET | `/api/v1/evaluation-sets` | List evaluation sets |  | Authenticated |
| DELETE | `/api/v1/evaluation-sets/{packId}` | Withdraw an evaluation set |  | Authenticated |
| PUT | `/api/v1/evaluation-sets/{packId}` | Approve an evaluation set | `EvaluationSetApprovalRequest` | Authenticated |
| GET | `/api/v1/events` | List events |  | Authenticated |
| POST | `/api/v1/events/delete/multiple` | Batch delete multiple events | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/events/enumerate` | Enumerate events | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/events/{id}` | Delete an event |  | TenantAdmin |
| GET | `/api/v1/events/{id}` | Get an event |  | Authenticated |
| POST | `/api/v1/executives` | Create an executive | `ExecutiveCreateRequest` | Authenticated |
| POST | `/api/v1/executives/enumerate` | Enumerate executives | `EmployeeEnumerateRequest` | Authenticated |
| POST | `/api/v1/executives/preview` | Preview an executive | `ExecutiveCreateRequest` | Authenticated |
| GET | `/api/v1/executives/templates` | List executive templates |  | Authenticated |
| DELETE | `/api/v1/executives/{id}` | Retire an executive |  | Authenticated |
| GET | `/api/v1/executives/{id}` | Get an executive |  | Authenticated |
| PUT | `/api/v1/executives/{id}` | Update an executive | `EmployeeUpdateRequest` | Authenticated |
| POST | `/api/v1/executives/{id}/members/enumerate` | Enumerate the members of an office | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/executives/{id}/members/{userId}` | Remove a member from an office |  | Authenticated |
| PUT | `/api/v1/executives/{id}/members/{userId}` | Add or change a member of an office | `OfficeMemberRequest` | Authenticated |
| GET | `/api/v1/executives/{id}/readiness` | Read whether an employee can answer now |  | Authenticated |
| GET | `/api/v1/failure-cause-rules` | List failure-cause rules |  | Authenticated |
| POST | `/api/v1/failure-cause-rules` | Create a failure-cause rule | `FailureCauseRule` | Authenticated |
| POST | `/api/v1/failure-cause-rules/enumerate` | Enumerate failure-cause rules | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/failure-cause-rules/{id}` | Delete a failure-cause rule |  | Authenticated |
| GET | `/api/v1/failure-cause-rules/{id}` | Get a failure-cause rule |  | Authenticated |
| PUT | `/api/v1/failure-cause-rules/{id}` | Update a failure-cause rule | `FailureCauseRule` | Authenticated |
| POST | `/api/v1/findings/enumerate` | Enumerate findings | `FindingEnumerateRequest` | Authenticated |
| GET | `/api/v1/findings/{id}` | Get a finding |  | Authenticated |
| POST | `/api/v1/findings/{id}/dispose` | Answer a finding | `FindingDisposeRequest` | Authenticated |
| POST | `/api/v1/findings/{id}/reopen` | Object to the answer to a finding | `FindingVerifyRequest` | Authenticated |
| POST | `/api/v1/findings/{id}/verify` | Agree with the answer to a finding | `FindingVerifyRequest` | Authenticated |
| POST | `/api/v1/fleet-action-runs/enumerate` | Enumerate fleet action runs | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/fleet-action-runs/{id}` | Get a fleet action run |  | Authenticated |
| POST | `/api/v1/fleet-action-runs/{id}/cancel` | Cancel a fleet action run |  | TenantAdmin |
| POST | `/api/v1/fleet-action-runs/{id}/targets/enumerate` | Enumerate fleet action run targets | `FleetActionTargetEnumerateRequest` | Authenticated |
| GET | `/api/v1/fleet-action-runs/{id}/targets/{targetId}` | Get a fleet action run target |  | Authenticated |
| POST | `/api/v1/fleet-actions` | Create a fleet action | `FleetActionUpsertRequest` | TenantAdmin |
| POST | `/api/v1/fleet-actions/enumerate` | Enumerate fleet actions | `FleetActionEnumerateRequest` | Authenticated |
| POST | `/api/v1/fleet-actions/run` | Start an ad hoc fleet action run | `FleetActionRunRequest` | TenantAdmin |
| DELETE | `/api/v1/fleet-actions/{id}` | Delete a fleet action |  | TenantAdmin |
| GET | `/api/v1/fleet-actions/{id}` | Get a fleet action |  | Authenticated |
| PUT | `/api/v1/fleet-actions/{id}` | Update a fleet action | `FleetActionUpsertRequest` | TenantAdmin |
| POST | `/api/v1/fleet-actions/{id}/run` | Run a fleet action | `FleetActionRunRequest` | TenantAdmin |
| GET | `/api/v1/fleets` | List all fleets |  | Authenticated |
| POST | `/api/v1/fleets` | Create a fleet | `Fleet` | TenantAdmin |
| POST | `/api/v1/fleets/delete/multiple` | Batch delete multiple fleets | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/fleets/enumerate` | Enumerate fleets | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/fleets/{id}` | Delete a fleet |  | TenantAdmin |
| GET | `/api/v1/fleets/{id}` | Get a fleet |  | Authenticated |
| PUT | `/api/v1/fleets/{id}` | Update a fleet | `Fleet` | TenantAdmin |
| GET | `/api/v1/fleets/{id}/dependencies` | List a fleet's dependencies |  | Authenticated |
| POST | `/api/v1/fleets/{id}/dependencies/enumerate` | Enumerate a fleet's dependencies | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/fleets/{id}/dependencies/scan` | Scan a fleet's manifests |  | Authenticated |
| POST | `/api/v1/freezes` | Place a freeze | `FreezeRequest` | Authenticated |
| POST | `/api/v1/freezes/enumerate` | Enumerate freezes | `FreezeEnumerateRequest` | Authenticated |
| POST | `/api/v1/freezes/preview` | Preview a freeze | `FreezeRequest` | Authenticated |
| GET | `/api/v1/freezes/{id}` | Get a freeze |  | Authenticated |
| POST | `/api/v1/freezes/{id}/release` | Release a freeze | `FreezeReleaseRequest` | Authenticated |
| GET | `/api/v1/guards` | Get the guards |  | Authenticated |
| PUT | `/api/v1/guards` | Set a guard's limit | `GuardSetRequest` | Authenticated |
| GET | `/api/v1/guards/effective` | Explain the guards in force |  | Authenticated |
| POST | `/api/v1/guards/events/enumerate` | Enumerate guard trips | `GuardEventEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/guards/{setting}` | Remove a guard's limit |  | Authenticated |
| GET | `/api/v1/handoff-artifacts/{id}` | Get a handoff artifact |  | Authenticated |
| POST | `/api/v1/harbors` | [Experimental] Register a Harbor (experimental) | `Harbor` | Authenticated |
| POST | `/api/v1/harbors/enumerate` | [Experimental] Enumerate Harbors (experimental) | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/harbors/{id}` | [Experimental] Delete a Harbor (experimental) |  | Authenticated |
| GET | `/api/v1/harbors/{id}` | [Experimental] Get a Harbor (experimental) |  | Authenticated |
| PUT | `/api/v1/harbors/{id}` | [Experimental] Update a Harbor (experimental) | `Harbor` | Authenticated |
| POST | `/api/v1/harbors/{id}/disable` | [Experimental] Disable a Harbor (experimental) |  | Authenticated |
| POST | `/api/v1/harbors/{id}/enable` | [Experimental] Enable a Harbor (experimental) |  | Authenticated |
| GET | `/api/v1/harbors/{id}/jobs` | [Experimental] List a Harbor's jobs (experimental) |  | Authenticated |
| POST | `/api/v1/harbors/{id}/jobs/enumerate` | [Experimental] Enumerate a Harbor's jobs (experimental) | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/harbors/{id}/jobs/{jobId}/stop` | [Experimental] Stop a Harbor job (experimental) |  | TenantAdmin |
| GET | `/api/v1/harbors/{id}/metrics` | [Experimental] Get a Harbor's metrics (experimental) |  | Authenticated |
| POST | `/api/v1/harbors/{id}/probe` | [Experimental] Probe a Harbor (experimental) | `HarborProbeRequest` | TenantAdmin |
| POST | `/api/v1/hire-requests/enumerate` | Enumerate hire requests | `HireRequestEnumerateRequest` | Authenticated |
| GET | `/api/v1/hire-requests/{id}` | Get a hire request |  | Authenticated |
| POST | `/api/v1/hire-requests/{id}/approve` | Approve a hire request | `HireRequestAnswer` | Authenticated |
| POST | `/api/v1/hire-requests/{id}/deny` | Deny a hire request | `HireRequestAnswer` | Authenticated |
| GET | `/api/v1/history` | List historical timeline entries |  | Authenticated |
| POST | `/api/v1/history/enumerate` | Enumerate historical timeline entries | `HistoricalTimelineQuery` | Authenticated |
| POST | `/api/v1/inbox/dismiss` | Dismiss notices and named failures | `InboxDismissRequest` | Authenticated |
| POST | `/api/v1/inbox/enumerate` | Enumerate the needs-you inbox | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/inbox/preferences` | Get your delivery preferences |  | Authenticated |
| PUT | `/api/v1/inbox/preferences` | Set your delivery preferences | `DeliveryPreferences` | Authenticated |
| GET | `/api/v1/inbox/{id}` | Read an inbox item |  | Authenticated |
| POST | `/api/v1/inbox/{id}/answer` | Answer an inbox item | `InboxAnswerRequest` | Authenticated |
| POST | `/api/v1/inbox/{id}/snooze` | Snooze an inbox item | `InboxSnoozeRequest` | Authenticated |
| GET | `/api/v1/incidents` | List incidents |  | Authenticated |
| POST | `/api/v1/incidents` | Create an incident | `IncidentUpsertRequest` | TenantAdmin |
| POST | `/api/v1/incidents/enumerate` | Enumerate incidents | `IncidentQuery` | Authenticated |
| DELETE | `/api/v1/incidents/{id}` | Delete an incident |  | TenantAdmin |
| GET | `/api/v1/incidents/{id}` | Get an incident |  | Authenticated |
| PUT | `/api/v1/incidents/{id}` | Update an incident | `IncidentUpsertRequest` | TenantAdmin |
| GET | `/api/v1/insights/a2a` | Tasks to and from other teams |  | Authenticated |
| GET | `/api/v1/insights/attention` | What the work took from people |  | Authenticated |
| GET | `/api/v1/insights/capacity` | Seats, allowance and waiting |  | Authenticated |
| GET | `/api/v1/insights/cost` | Tokens and their API-equivalent cost |  | Authenticated |
| GET | `/api/v1/insights/definitions` | List the Insights definitions |  | Authenticated |
| GET | `/api/v1/insights/escalations` | Questions that went up |  | Authenticated |
| GET | `/api/v1/insights/feedback` | Findings and what became of them |  | Authenticated |
| GET | `/api/v1/insights/guards` | Guards that stopped work |  | Authenticated |
| GET | `/api/v1/insights/organization` | How the organizations do |  | Authenticated |
| GET | `/api/v1/insights/people` | A scorecard per employee |  | Authenticated |
| GET | `/api/v1/insights/publishing` | Releases and what followed |  | Authenticated |
| POST | `/api/v1/insights/rollup` | Roll up days again | `InsightsRollupRequest` | TenantAdmin |
| GET | `/api/v1/insights/status` | Get the state of the rollups |  | Authenticated |
| PUT | `/api/v1/insights/time-zone` | Set the time zone of Insights | `InsightsTimeZoneRequest` | TenantAdmin |
| GET | `/api/v1/insights/wakes` | Wakes of standing orders |  | Authenticated |
| GET | `/api/v1/insights/{view}/export` | Export a view of Insights |  | Authenticated |
| GET | `/api/v1/jobs` | List one page of background jobs |  | Authenticated |
| POST | `/api/v1/jobs/enumerate` | Enumerate background jobs | `JobQuery` | Authenticated |
| GET | `/api/v1/jobs/{id}` | Get a background job |  | Authenticated |
| POST | `/api/v1/jobs/{id}/cancel` | Cancel a background job |  | Authenticated |
| POST | `/api/v1/lineages/enumerate` | Enumerate lineages | `LineageEnumerateRequest` | Authenticated |
| GET | `/api/v1/lineages/{id}` | Get a lineage |  | Authenticated |
| POST | `/api/v1/lineages/{id}/close` | Close a lineage |  | Authenticated |
| GET | `/api/v1/lineages/{id}/retrospective` | Get the retrospective of a lineage |  | Authenticated |
| GET | `/api/v1/lineages/{id}/summary` | Get the summary of a lineage |  | Authenticated |
| GET | `/api/v1/lineages/{id}/timeline` | List the timeline of a lineage |  | Authenticated |
| POST | `/api/v1/lineages/{id}/timeline/enumerate` | Enumerate the timeline of a lineage | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/memories` | List/search memories |  | Authenticated |
| POST | `/api/v1/memories` | Create or upsert a memory | `Memory` | Authenticated |
| POST | `/api/v1/memories/enumerate` | Enumerate memories | `MemoryEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/memories/{id}` | Delete a memory |  | Authenticated |
| GET | `/api/v1/memories/{id}` | Get a memory |  | Authenticated |
| PUT | `/api/v1/memories/{id}` | Update a memory | `Memory` | Authenticated |
| GET | `/api/v1/merge-queue` | List merge queue entries |  | Authenticated |
| POST | `/api/v1/merge-queue` | Enqueue a branch for merge | `MergeEntry` | TenantAdmin |
| POST | `/api/v1/merge-queue/enumerate` | Enumerate merge queue entries | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/merge-queue/process` | Process the merge queue |  | TenantAdmin |
| POST | `/api/v1/merge-queue/purge` | Batch purge merge queue entries | `PurgeMergeEntriesRequest` | TenantAdmin |
| DELETE | `/api/v1/merge-queue/{id}` | Delete or cancel a merge queue entry |  | TenantAdmin |
| GET | `/api/v1/merge-queue/{id}` | Get a merge queue entry |  | Authenticated |
| POST | `/api/v1/merge-queue/{id}/process` | Process a single merge queue entry |  | TenantAdmin |
| DELETE | `/api/v1/merge-queue/{id}/purge` | Purge a single merge queue entry |  | TenantAdmin |
| POST | `/api/v1/message-threads/enumerate` | Enumerate message threads | `MessageThreadEnumerateRequest` | Authenticated |
| GET | `/api/v1/message-threads/{id}` | Get a message thread |  | Authenticated |
| POST | `/api/v1/messages` | Send a message | `MessageSendRequest` | Authenticated |
| POST | `/api/v1/messages/enumerate` | Enumerate messages | `AgentMessageEnumerateRequest` | Authenticated |
| GET | `/api/v1/metrics/concurrency` | Get concurrency wait aggregates |  | Authenticated |
| GET | `/api/v1/missions` | List all missions |  | Authenticated |
| POST | `/api/v1/missions` | Create a mission | `Mission` | TenantAdmin |
| POST | `/api/v1/missions/delete/multiple` | Batch delete multiple missions | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/missions/enumerate` | Enumerate missions | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/missions/history` | Get aggregated mission history |  | Authenticated |
| POST | `/api/v1/missions/lint-brief` | Lint a mission brief | `BriefLintRequest` | Authenticated |
| GET | `/api/v1/missions/summaries` | List lightweight mission summaries |  | Authenticated |
| POST | `/api/v1/missions/summaries/enumerate` | Enumerate lightweight mission summaries | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/missions/{id}` | Cancel a mission |  | TenantAdmin |
| GET | `/api/v1/missions/{id}` | Get a mission |  | Authenticated |
| PUT | `/api/v1/missions/{id}` | Update a mission | `Mission` | TenantAdmin |
| GET | `/api/v1/missions/{id}/assignment` | Explain a mission's assignment |  | Authenticated |
| GET | `/api/v1/missions/{id}/attempts` | Get a mission's attempt history |  | Authenticated |
| GET | `/api/v1/missions/{id}/blackbox` | Get a mission's current black box entry |  | Authenticated |
| GET | `/api/v1/missions/{id}/blackbox/brief` | Get the FIX THIS brief of a mission's current black box entry |  | Authenticated |
| GET | `/api/v1/missions/{id}/blackbox/entries` | List a mission's black box entries |  | Authenticated |
| POST | `/api/v1/missions/{id}/blackbox/entries/enumerate` | Enumerate a mission's black box entries | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/missions/{id}/captain-selection` | Read captain selection summary |  | Authenticated |
| GET | `/api/v1/missions/{id}/captain-selection/history` | Read captain selection history |  | Authenticated |
| POST | `/api/v1/missions/{id}/captain-selection/history/enumerate` | Read captain selection history | `CaptainSelectionHistoryQuery` | Authenticated |
| POST | `/api/v1/missions/{id}/captain-selection/preview` | Read captain selection preview |  | Authenticated |
| POST | `/api/v1/missions/{id}/captain-selection/recovery` | Authorize captain selection recovery | `UsageSelectionRecoveryRequest` | TenantAdmin |
| GET | `/api/v1/missions/{id}/diff` | Get diff for a mission |  | Authenticated |
| GET | `/api/v1/missions/{id}/evaluate-autoland` | Dry-run the auto-land predicate for a mission |  | Authenticated |
| GET | `/api/v1/missions/{id}/flow` | Get a mission's journey |  | Authenticated |
| GET | `/api/v1/missions/{id}/github/pull-request` | Get GitHub pull-request evidence for a mission |  | Authenticated |
| POST | `/api/v1/missions/{id}/github/pull-request/checks/enumerate` | Enumerate the checks of a mission's GitHub pull request | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/missions/{id}/github/pull-request/comments/enumerate` | Enumerate the comments of a mission's GitHub pull request | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/missions/{id}/github/pull-request/reviews/enumerate` | Enumerate the reviews of a mission's GitHub pull request | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/missions/{id}/handoff-artifacts` | List a mission's handoff artifacts |  | Authenticated |
| POST | `/api/v1/missions/{id}/handoff-artifacts/enumerate` | Enumerate a mission's handoff artifacts | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/missions/{id}/instructions` | Get mission instructions |  | Authenticated |
| GET | `/api/v1/missions/{id}/landing-preview` | Preview mission landing readiness |  | Authenticated |
| GET | `/api/v1/missions/{id}/log` | Get log for a mission |  | Authenticated |
| DELETE | `/api/v1/missions/{id}/purge` | Permanently delete a mission |  | TenantAdmin |
| POST | `/api/v1/missions/{id}/restart` | Restart a failed or cancelled mission, or start a pending one | `MissionRestartRequest` | TenantAdmin |
| POST | `/api/v1/missions/{id}/retry-landing` | Retry landing for a mission |  | TenantAdmin |
| POST | `/api/v1/missions/{id}/review/approve` | Approve a mission review gate | `MissionReviewDecisionRequest` | TenantAdmin |
| POST | `/api/v1/missions/{id}/review/deny` | Deny a mission review gate | `MissionReviewDecisionRequest` | TenantAdmin |
| PUT | `/api/v1/missions/{id}/status` | Transition mission status | `StatusTransitionRequest` | TenantAdmin |
| GET | `/api/v1/missions/{id}/submissions` | List a mission's stage submissions |  | Authenticated |
| GET | `/api/v1/missions/{id}/waits` | Get a mission's wait intervals |  | Authenticated |
| POST | `/api/v1/missions/{id}/waits/enumerate` | Enumerate a mission's wait intervals | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/model-alerts` | List model alerts |  | Authenticated |
| POST | `/api/v1/model-alerts/enumerate` | Enumerate model alerts | `ModelAlertQuery` | Authenticated |
| POST | `/api/v1/model-alerts/evaluate` | Evaluate model alerts now |  | Authenticated |
| GET | `/api/v1/model-alerts/thresholds` | Get model alert thresholds |  | Authenticated |
| PUT | `/api/v1/model-alerts/thresholds` | Update model alert thresholds | `ModelAlertThresholds` | Authenticated |
| GET | `/api/v1/model-alerts/{id}` | Get a model alert |  | Authenticated |
| POST | `/api/v1/model-alerts/{id}/apply` | Apply a model alert suggested action | `ModelAlertApplyRequest` | Authenticated |
| POST | `/api/v1/model-alerts/{id}/ignore` | Ignore a model alert | `ModelAlertIgnoreRequest` | Authenticated |
| POST | `/api/v1/model-endpoints` | Create a model endpoint | `ModelEndpoint` | Authenticated |
| POST | `/api/v1/model-endpoints/enumerate` | Enumerate model endpoints | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/model-endpoints/health-check` | Run a health sweep |  | Authenticated |
| DELETE | `/api/v1/model-endpoints/{id}` | Delete a model endpoint |  | Authenticated |
| GET | `/api/v1/model-endpoints/{id}` | Get a model endpoint |  | Authenticated |
| PUT | `/api/v1/model-endpoints/{id}` | Update a model endpoint | `ModelEndpoint` | Authenticated |
| POST | `/api/v1/model-endpoints/{id}/duplicate` | Duplicate a model endpoint | `ModelEndpoint` | Authenticated |
| POST | `/api/v1/model-endpoints/{id}/evaluate` | Evaluate a model endpoint | `EvaluateCaptainRequest` | Authenticated |
| GET | `/api/v1/model-endpoints/{id}/first-response` | Observed first-response time of a model endpoint |  | Authenticated |
| POST | `/api/v1/model-endpoints/{id}/validate` | Validate a model endpoint |  | Authenticated |
| GET | `/api/v1/model-probe-runs` | List Evaluate runs |  | Authenticated |
| POST | `/api/v1/model-probe-runs/enumerate` | Enumerate model probe runs | `ModelProbeRunQuery` | Authenticated |
| GET | `/api/v1/model-probe-runs/{id}` | Get an Evaluate run |  | Authenticated |
| POST | `/api/v1/model-probe-runs/{id}/cancel` | Cancel an Evaluate run |  | TenantAdmin |
| GET | `/api/v1/model-profiles` | List model profiles |  | Authenticated |
| POST | `/api/v1/model-profiles/enumerate` | Enumerate model profiles | `ModelProfileQuery` | Authenticated |
| GET | `/api/v1/model-profiles/{id}` | Get a model profile |  | Authenticated |
| PUT | `/api/v1/model-profiles/{id}` | Update a model profile | `ModelProfileUpdateRequest` | TenantAdmin |
| PUT | `/api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with` | Mark model profile revisions compatible | `ModelProfileCompatibilityRequest` | TenantAdmin |
| GET | `/api/v1/model-profiles/{id}/scorecard` | Get a model scorecard |  | Authenticated |
| POST | `/api/v1/notification-endpoints` | Create a notification endpoint | `NotificationEndpointRequest` | TenantAdmin |
| POST | `/api/v1/notification-endpoints/enumerate` | Enumerate notification endpoints | `EnumerationQuery` | TenantAdmin |
| GET | `/api/v1/notification-endpoints/events` | List notification events |  | Authenticated |
| DELETE | `/api/v1/notification-endpoints/{id}` | Delete a notification endpoint |  | TenantAdmin |
| GET | `/api/v1/notification-endpoints/{id}` | Get a notification endpoint |  | TenantAdmin |
| PUT | `/api/v1/notification-endpoints/{id}` | Change a notification endpoint | `NotificationEndpointRequest` | TenantAdmin |
| POST | `/api/v1/notification-endpoints/{id}/deliveries/enumerate` | Enumerate the deliveries of a notification endpoint | `NotificationDeliveryQuery` | TenantAdmin |
| POST | `/api/v1/notification-endpoints/{id}/test` | Test a notification endpoint |  | TenantAdmin |
| GET | `/api/v1/objectives` | List objectives |  | Authenticated |
| POST | `/api/v1/objectives` | Create an objective | `ObjectiveUpsertRequest` | TenantAdmin |
| POST | `/api/v1/objectives/enumerate` | Enumerate objectives | `ObjectiveQuery` | Authenticated |
| POST | `/api/v1/objectives/import/github` | Import an objective from GitHub | `GitHubObjectiveImportRequest` | TenantAdmin |
| POST | `/api/v1/objectives/reorder` | Reorder objectives | `ObjectiveReorderRequest` | TenantAdmin |
| DELETE | `/api/v1/objectives/{id}` | Delete an objective |  | TenantAdmin |
| GET | `/api/v1/objectives/{id}` | Get an objective |  | Authenticated |
| PUT | `/api/v1/objectives/{id}` | Update an objective | `ObjectiveUpsertRequest` | TenantAdmin |
| GET | `/api/v1/objectives/{id}/versions` | List the versions an objective may write |  | Authenticated |
| POST | `/api/v1/objectives/{id}/versions` | Let an objective write a version | `ObjectiveVersionRequest` | Authenticated |
| DELETE | `/api/v1/objectives/{id}/versions/{version}` | Take back a version of an objective |  | Authenticated |
| POST | `/api/v1/onboarding` | Self-register a new user | `OnboardingRequest` | NoAuthRequired |
| GET | `/api/v1/organization/advice` | List organization advice |  | Authenticated |
| POST | `/api/v1/organization/advice/enumerate` | Enumerate organization advice | `OrganizationAdviceQuery` | Authenticated |
| GET | `/api/v1/organization/company-structure` | Preview the company structure |  | Authenticated |
| POST | `/api/v1/organization/company-structure/adopt` | Reorganize into the company structure | `CompanyReorganizationRequest` | TenantAdmin |
| GET | `/api/v1/organization/manifest` | Export the organization as a manifest |  | Authenticated |
| POST | `/api/v1/organization/manifest/applies/enumerate` | Enumerate manifest applies | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/organization/manifest/applies/{id}` | Get a manifest apply |  | Authenticated |
| POST | `/api/v1/organization/manifest/applies/{id}/revert` | Revert a manifest apply | `ManifestRevertRequest` | Authenticated |
| POST | `/api/v1/organization/manifest/apply` | Apply a manifest | `ManifestApplyRequest` | Authenticated |
| POST | `/api/v1/organization/manifest/apply/preview` | Preview a manifest apply | `ManifestApplyRequest` | Authenticated |
| GET | `/api/v1/organization/tree` | Get the organization tree |  | Authenticated |
| GET | `/api/v1/organization/tree/{id}` | Get the tree below an employee |  | Authenticated |
| GET | `/api/v1/outbound/allowed-networks` | List the allowed private networks |  | TenantAdmin |
| PUT | `/api/v1/outbound/allowed-networks` | Set the allowed private networks | `OutboundAllowedNetworksRequest` | TenantAdmin |
| GET | `/api/v1/outward-posts` | List outward posts |  | Authenticated |
| POST | `/api/v1/outward-posts` | Post where outsiders read | `OutwardPostRequest` | TenantAdmin |
| POST | `/api/v1/outward-posts/enumerate` | Enumerate outward posts | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/outward-posts/{id}` | Get an outward post |  | Authenticated |
| GET | `/api/v1/pipelines` | List all pipelines |  | Authenticated |
| POST | `/api/v1/pipelines` | Create a pipeline | `Pipeline` | Authenticated |
| POST | `/api/v1/pipelines/compose` | Compose a pipeline for one voyage | `PipelineComposeRequest` | Authenticated |
| POST | `/api/v1/pipelines/enumerate` | Enumerate pipelines | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/pipelines/suggest` | Suggest pipelines for a piece of work | `PipelineSuggestRequest` | Authenticated |
| DELETE | `/api/v1/pipelines/{name}` | Delete a pipeline |  | Authenticated |
| GET | `/api/v1/pipelines/{name}` | Get a pipeline by name |  | Authenticated |
| PUT | `/api/v1/pipelines/{name}` | Update a pipeline | `Pipeline` | Authenticated |
| POST | `/api/v1/pipelines/{name}/resolution/preview` | Preview who does each stage of a pipeline | `StageResolutionPreviewRequest` | Authenticated |
| POST | `/api/v1/plans/fit/preview` | Check whether a draft plan fits | `PlanFitPreviewRequest` | Authenticated |
| GET | `/api/v1/plans/{id}/fit` | Get a plan's slices with their fit |  | Authenticated |
| PUT | `/api/v1/plans/{id}/slices/{n}/target` | Change who does a slice | `SliceTargetRequest` | TenantAdmin |
| GET | `/api/v1/playbooks` | List playbooks |  | Authenticated |
| POST | `/api/v1/playbooks` | Create a playbook | `Playbook` | TenantAdmin |
| POST | `/api/v1/playbooks/enumerate` | Enumerate playbooks | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/playbooks/{id}` | Delete a playbook |  | TenantAdmin |
| GET | `/api/v1/playbooks/{id}` | Get a playbook |  | Authenticated |
| PUT | `/api/v1/playbooks/{id}` | Update a playbook | `Playbook` | TenantAdmin |
| GET | `/api/v1/project-profiles` | List project profiles |  | Authenticated |
| POST | `/api/v1/project-profiles` | Create a project profile | `ProjectProfile` | Authenticated |
| POST | `/api/v1/project-profiles/enumerate` | Enumerate project profiles | `ProjectProfileQuery` | Authenticated |
| GET | `/api/v1/project-profiles/resolve/vessels/{vesselId}` | Resolve the active project profile for a vessel |  | Authenticated |
| POST | `/api/v1/project-profiles/validate` | Validate a project profile | `ProjectProfile` | Authenticated |
| DELETE | `/api/v1/project-profiles/{id}` | Delete a project profile |  | Authenticated |
| GET | `/api/v1/project-profiles/{id}` | Get a project profile |  | Authenticated |
| PUT | `/api/v1/project-profiles/{id}` | Update a project profile | `ProjectProfile` | Authenticated |
| GET | `/api/v1/project-profiles/{id}/employee-preview/{employee}` | Preview an employee prompt for a project profile |  | Authenticated |
| GET | `/api/v1/prompt-templates` | List all prompt templates |  | Authenticated |
| POST | `/api/v1/prompt-templates` | Create a prompt template | `PromptTemplate` | Authenticated |
| POST | `/api/v1/prompt-templates/enumerate` | Enumerate prompt templates | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/prompt-templates/{name}` | Get a prompt template by name |  | Authenticated |
| PUT | `/api/v1/prompt-templates/{name}` | Update a prompt template | `PromptTemplate` | Authenticated |
| POST | `/api/v1/prompt-templates/{name}/reset` | Reset a prompt template to default |  | Authenticated |
| GET | `/api/v1/propagations` | List propagations |  | Authenticated |
| POST | `/api/v1/propagations` | Open dependent updates | `PropagationOpenRequest` | TenantAdmin |
| POST | `/api/v1/propagations/enumerate` | Enumerate propagations | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/propagations/{id}` | Get a propagation |  | Authenticated |
| POST | `/api/v1/propagations/{id}/settle` | Settle what was left |  | Authenticated |
| GET | `/api/v1/publish-intents` | List publish intents |  | Authenticated |
| POST | `/api/v1/publish-intents/enumerate` | Enumerate publish intents | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/publish-intents/{id}` | Get a publish intent |  | Authenticated |
| POST | `/api/v1/publish-intents/{id}/abandon` | Give up a publish intent | `PublishIntentAbandonRequest` | Authenticated |
| POST | `/api/v1/push/devices` | Register or refresh a push device | `PushDeviceRegisterRequest` | Authenticated |
| POST | `/api/v1/push/devices/enumerate` | Enumerate push devices | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/push/devices/{id}` | Delete a push device |  | Authenticated |
| PUT | `/api/v1/push/devices/{id}` | Update a push device | `PushDeviceUpdateRequest` | Authenticated |
| POST | `/api/v1/push/devices/{id}/test` | Send a test push |  | Authenticated |
| GET | `/api/v1/registries` | List registries |  | Authenticated |
| POST | `/api/v1/registries` | Add a registry | `PackageRegistry` | TenantAdmin |
| POST | `/api/v1/registries/enumerate` | Enumerate registries | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/registries/{id}` | Remove a registry |  | TenantAdmin |
| GET | `/api/v1/registries/{id}` | Get a registry |  | Authenticated |
| PUT | `/api/v1/registries/{id}` | Update a registry | `PackageRegistry` | TenantAdmin |
| POST | `/api/v1/registries/{id}/probe` | Ask a registry about a version | `RegistryProbeRequest` | Authenticated |
| GET | `/api/v1/release-approvals` | List release approvals |  | Authenticated |
| POST | `/api/v1/release-approvals/enumerate` | Enumerate release approvals | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/release-approvals/{id}` | Get a release approval |  | Authenticated |
| POST | `/api/v1/release-approvals/{id}/approve` | Approve a release | `ReleaseAnswerRequest` | Authenticated |
| POST | `/api/v1/release-approvals/{id}/deny` | Deny a release | `ReleaseAnswerRequest` | Authenticated |
| GET | `/api/v1/releases` | List releases |  | Authenticated |
| POST | `/api/v1/releases` | Create a release | `ReleaseUpsertRequest` | TenantAdmin |
| POST | `/api/v1/releases/enumerate` | Enumerate releases | `ReleaseQuery` | Authenticated |
| POST | `/api/v1/releases/preview` | Preview a release | `ReleaseStartRequest` | Authenticated |
| POST | `/api/v1/releases/start` | Start a release | `ReleaseStartRequest` | Authenticated |
| DELETE | `/api/v1/releases/{id}` | Delete a release |  | TenantAdmin |
| GET | `/api/v1/releases/{id}` | Get a release |  | Authenticated |
| PUT | `/api/v1/releases/{id}` | Update a release | `ReleaseUpsertRequest` | TenantAdmin |
| GET | `/api/v1/releases/{id}/audit` | Get a release's audit record |  | Authenticated |
| POST | `/api/v1/releases/{id}/cancel` | Cancel a release |  | Authenticated |
| POST | `/api/v1/releases/{id}/github/pull-requests/enumerate` | Enumerate a release's GitHub pull requests | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/releases/{id}/refresh` | Refresh a release |  | TenantAdmin |
| POST | `/api/v1/releases/{id}/retry` | Retry a release | `ReleaseResumeRequest` | Authenticated |
| GET | `/api/v1/releases/{id}/run` | Get how a release stands |  | Authenticated |
| POST | `/api/v1/releases/{id}/version` | Propose the version of a release | `ReleaseVersionProposalRequest` | Authenticated |
| POST | `/api/v1/releases/{id}/withdraw` | Propose to withdraw a release | `ReleaseWithdrawRequest` | Authenticated |
| GET | `/api/v1/releases/{id}/workflow` | Get a release's workflow |  | Authenticated |
| POST | `/api/v1/releases/{id}/workflow` | Start a release's workflow |  | TenantAdmin |
| GET | `/api/v1/reliability/gate-reports` | List gate reports |  | TenantAdmin |
| POST | `/api/v1/reliability/gate-reports` | Upload a gate report | `GateReport` | AdminOnly |
| POST | `/api/v1/reliability/gate-reports/enumerate` | Enumerate gate reports | `GateReportQuery` | TenantAdmin |
| GET | `/api/v1/reliability/gate-reports/{id}` | Get a gate report |  | TenantAdmin |
| GET | `/api/v1/reliability/summary` | Reliability per model and employee |  | Authenticated |
| POST | `/api/v1/remote-employees` | Add a remote employee | `RemoteEmployeeRequest` | Authenticated |
| POST | `/api/v1/remote-employees/announcements` | Announce an agent | `RemoteAnnouncement` | NoAuthRequired |
| GET | `/api/v1/remote-employees/{id}` | Get a remote employee |  | Authenticated |
| POST | `/api/v1/remote-employees/{id}/accept-card` | Accept a changed Agent Card | `RemoteCardAcceptRequest` | Authenticated |
| POST | `/api/v1/remote-employees/{id}/hire` | Accept an announced remote employee | `RemoteHireRequest` | Authenticated |
| POST | `/api/v1/remote-employees/{id}/refresh` | Refresh a remote employee's Agent Card |  | Authenticated |
| POST | `/api/v1/reports/enumerate` | Enumerate reports | `ReportEnumerateRequest` | Authenticated |
| GET | `/api/v1/reports/{id}` | Get a report |  | Authenticated |
| GET | `/api/v1/request-history` | List request-history entries |  | Authenticated |
| POST | `/api/v1/request-history/delete/by-filter` | Delete filtered request-history entries | `RequestHistoryQuery` | TenantAdmin |
| POST | `/api/v1/request-history/delete/multiple` | Delete multiple request-history entries | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/request-history/enumerate` | Enumerate request-history entries | `RequestHistoryQuery` | Authenticated |
| GET | `/api/v1/request-history/summary` | Summarize request history |  | Authenticated |
| DELETE | `/api/v1/request-history/{id}` | Delete one request-history entry |  | TenantAdmin |
| GET | `/api/v1/request-history/{id}` | Get one request-history entry |  | Authenticated |
| POST | `/api/v1/restore` | Restore from backup | `string` | AdminOnly |
| GET | `/api/v1/reveals` | List reveals |  | Authenticated |
| POST | `/api/v1/reveals/enumerate` | Enumerate reveals | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/runbook-executions` | List runbook executions |  | Authenticated |
| POST | `/api/v1/runbook-executions/enumerate` | Enumerate runbook executions | `RunbookExecutionQuery` | Authenticated |
| DELETE | `/api/v1/runbook-executions/{id}` | Delete a runbook execution |  | TenantAdmin |
| GET | `/api/v1/runbook-executions/{id}` | Get a runbook execution |  | Authenticated |
| PUT | `/api/v1/runbook-executions/{id}` | Update a runbook execution | `RunbookExecutionUpdateRequest` | TenantAdmin |
| GET | `/api/v1/runbooks` | List runbooks |  | Authenticated |
| POST | `/api/v1/runbooks` | Create a runbook | `RunbookUpsertRequest` | TenantAdmin |
| POST | `/api/v1/runbooks/enumerate` | Enumerate runbooks | `RunbookQuery` | Authenticated |
| DELETE | `/api/v1/runbooks/{id}` | Delete a runbook |  | TenantAdmin |
| GET | `/api/v1/runbooks/{id}` | Get a runbook |  | Authenticated |
| PUT | `/api/v1/runbooks/{id}` | Update a runbook | `RunbookUpsertRequest` | TenantAdmin |
| POST | `/api/v1/runbooks/{id}/executions` | Start a runbook execution | `RunbookExecutionStartRequest` | TenantAdmin |
| GET | `/api/v1/runtime-logins` | List runtime logins |  | Authenticated |
| POST | `/api/v1/runtime-logins` | Create a runtime login | `RuntimeLoginRequest` | TenantAdmin |
| POST | `/api/v1/runtime-logins/adopt` | Adopt a discovered runtime login | `RuntimeLoginAdoptRequest` | TenantAdmin |
| GET | `/api/v1/runtime-logins/discover` | Discover runtime logins on a host |  | TenantAdmin |
| POST | `/api/v1/runtime-logins/enumerate` | Enumerate runtime logins | `RuntimeLoginEnumerateRequest` | Authenticated |
| GET | `/api/v1/runtime-logins/summary` | Summarize runtime logins |  | Authenticated |
| DELETE | `/api/v1/runtime-logins/{id}` | Delete a runtime login | `RuntimeLoginDeleteOptions` | TenantAdmin |
| GET | `/api/v1/runtime-logins/{id}` | Get a runtime login |  | Authenticated |
| PUT | `/api/v1/runtime-logins/{id}` | Update a runtime login | `RuntimeLoginRequest` | TenantAdmin |
| PUT | `/api/v1/runtime-logins/{id}/api-key` | Set a runtime login's API key | `RuntimeLoginApiKeyRequest` | TenantAdmin |
| GET | `/api/v1/runtime-logins/{id}/captains` | List captains bound to a runtime login |  | Authenticated |
| POST | `/api/v1/runtime-logins/{id}/captains/enumerate` | Enumerate captains bound to a runtime login | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/runtime-logins/{id}/drain` | Drain a runtime login |  | TenantAdmin |
| POST | `/api/v1/runtime-logins/{id}/import` | Import a credential into a runtime login | `RuntimeLoginImportRequest` | TenantAdmin |
| POST | `/api/v1/runtime-logins/{id}/open-terminal` | Open a sign-in terminal for a runtime login |  | TenantAdmin |
| GET | `/api/v1/runtime-logins/{id}/sign-in` | Get sign-in commands for a runtime login |  | TenantAdmin |
| GET | `/api/v1/runtime-logins/{id}/usage` | Get usage for a runtime login |  | Authenticated |
| POST | `/api/v1/runtime-logins/{id}/verify` | Verify a runtime login |  | TenantAdmin |
| GET | `/api/v1/runtimes/installed` | List the runtimes installed on the Admiral host |  | Authenticated |
| GET | `/api/v1/runtimes/mux/endpoints` | Enumerate saved Mux endpoints |  | Authenticated |
| POST | `/api/v1/runtimes/mux/endpoints/enumerate` | Enumerate saved Mux endpoints (body query) | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/runtimes/mux/endpoints/{name}` | Inspect a saved Mux endpoint |  | Authenticated |
| GET | `/api/v1/scratch-workspaces` | List scratch workspaces |  | Authenticated |
| POST | `/api/v1/scratch-workspaces/enumerate` | Enumerate scratch workspaces | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/scratch-workspaces/{id}` | Get a scratch workspace |  | Authenticated |
| POST | `/api/v1/scratch-workspaces/{id}/clean` | Clean a scratch workspace |  | Authenticated |
| GET | `/api/v1/secret-grants` | List secret grants |  | Authenticated |
| POST | `/api/v1/secret-grants` | Grant a secret | `SecretGrantRequest` | TenantAdmin |
| POST | `/api/v1/secret-grants/enumerate` | Enumerate secret grants | `SecretGrantQuery` | Authenticated |
| POST | `/api/v1/secret-grants/preview` | Preview a secret grant | `SecretGrantRequest` | TenantAdmin |
| DELETE | `/api/v1/secret-grants/{id}` | Revoke a secret grant |  | TenantAdmin |
| GET | `/api/v1/secret-grants/{id}` | Get a secret grant |  | Authenticated |
| GET | `/api/v1/secret-uses` | List secret uses |  | Authenticated |
| POST | `/api/v1/secret-uses/enumerate` | Enumerate secret uses | `SecretUseQuery` | Authenticated |
| GET | `/api/v1/secrets` | List secrets |  | Authenticated |
| POST | `/api/v1/secrets` | Create a secret | `SecretWriteRequest` | TenantAdmin |
| POST | `/api/v1/secrets/enumerate` | Enumerate secrets | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/secrets/{id}` | Delete a secret |  | TenantAdmin |
| GET | `/api/v1/secrets/{id}` | Get a secret |  | Authenticated |
| PUT | `/api/v1/secrets/{id}` | Change a secret | `SecretWriteRequest` | TenantAdmin |
| POST | `/api/v1/secrets/{id}/reveal` | Reveal a secret | `RevealRequest` | Authenticated |
| POST | `/api/v1/server/rebuild` | [Experimental] Rebuild the Admiral server (experimental) | `ServerRebuildRequest` | AdminOnly |
| GET | `/api/v1/server/rebuild/status` | [Experimental] Get the latest rebuild status (experimental) |  | AdminOnly |
| POST | `/api/v1/server/reset` | Factory reset |  | AdminOnly |
| POST | `/api/v1/server/restart` | Restart the Admiral server |  | AdminOnly |
| POST | `/api/v1/server/rollback` | [Experimental] Roll back the last rebuild (experimental) |  | AdminOnly |
| POST | `/api/v1/server/stop` | Stop the Admiral server |  | AdminOnly |
| GET | `/api/v1/settings` | Get server settings |  | AdminOnly |
| PUT | `/api/v1/settings` | Update server settings | `SettingsUpdateRequest` | AdminOnly |
| GET | `/api/v1/skills` | List skills |  | Authenticated |
| POST | `/api/v1/skills` | Create a skill | `Skill` | Authenticated |
| POST | `/api/v1/skills/enumerate` | Enumerate skills | `SkillQuery` | Authenticated |
| DELETE | `/api/v1/skills/{id}` | Delete a skill |  | Authenticated |
| GET | `/api/v1/skills/{id}` | Get a skill |  | Authenticated |
| PUT | `/api/v1/skills/{id}` | Update a skill | `Skill` | Authenticated |
| GET | `/api/v1/stage-outcomes` | List stage outcomes |  | Authenticated |
| POST | `/api/v1/stage-outcomes/enumerate` | Enumerate stage outcomes | `StageOutcomeQuery` | Authenticated |
| POST | `/api/v1/stage-outcomes/reclassify` | Re-apply the failure-cause rules | `StageOutcomeQuery` | TenantAdmin |
| GET | `/api/v1/stage-outcomes/{id}` | Get a stage outcome |  | Authenticated |
| PUT | `/api/v1/stage-outcomes/{id}/cause` | Classify a stage outcome by hand | `StageOutcomeClassifyRequest` | Authenticated |
| POST | `/api/v1/stage-outcomes/{id}/rule` | Draft a failure-cause rule from a stage outcome |  | Authenticated |
| GET | `/api/v1/stage-speed` | Observed stage speed of every captain |  | Authenticated |
| POST | `/api/v1/standing-approvals` | Turn on a standing approval | `StandingApprovalRequest` | TenantAdmin |
| POST | `/api/v1/standing-approvals/enumerate` | Enumerate the standing approvals | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/standing-approvals/{id}` | Revoke a standing approval |  | TenantAdmin |
| POST | `/api/v1/standing-orders` | Create a standing order | `StandingOrderRequest` | Authenticated |
| POST | `/api/v1/standing-orders/enumerate` | Enumerate standing orders | `StandingOrderEnumerateRequest` | Authenticated |
| GET | `/api/v1/standing-orders/{id}` | Get a standing order |  | Authenticated |
| PUT | `/api/v1/standing-orders/{id}` | Update a standing order | `StandingOrderRequest` | Authenticated |
| POST | `/api/v1/standing-orders/{id}/pause` | Pause a standing order | `StandingOrderActRequest` | Authenticated |
| POST | `/api/v1/standing-orders/{id}/resume` | Resume a standing order | `StandingOrderActRequest` | Authenticated |
| POST | `/api/v1/standing-orders/{id}/revisions/enumerate` | Enumerate the revisions of a standing order | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/standing-orders/{id}/wake` | Wake a standing order now | `StandingOrderActRequest` | Authenticated |
| GET | `/api/v1/status` | Get Armada status |  | Authenticated |
| GET | `/api/v1/status/health` | Health check |  | NoAuthRequired |
| GET | `/api/v1/storage` | Read cached storage inventory |  | AdminOnly |
| GET | `/api/v1/storage/hosts` | List cached storage host reports |  | AdminOnly |
| POST | `/api/v1/storage/hosts/enumerate` | Enumerate cached storage host reports | `EnumerationQuery` | AdminOnly |
| POST | `/api/v1/storage/refresh` | Request background storage collection | `StorageRefreshRequest` | AdminOnly |
| POST | `/api/v1/team-connections` | Connect two teams | `TeamConnectionRequest` | Authenticated |
| POST | `/api/v1/team-connections/enumerate` | Enumerate team connections | `TeamConnectionEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/team-connections/{id}` | Disconnect two teams |  | Authenticated |
| GET | `/api/v1/team-connections/{id}` | Get a team connection |  | Authenticated |
| GET | `/api/v1/tenants` | List tenants (admin only) |  | AdminOnly |
| POST | `/api/v1/tenants` | Create tenant (admin only) | `TenantCreateRequest` | AdminOnly |
| POST | `/api/v1/tenants/enumerate` | Enumerate tenants (admin only) | `EnumerationQuery` | AdminOnly |
| POST | `/api/v1/tenants/lookup` | Look up tenants by email | `TenantLookupRequest` | NoAuthRequired |
| DELETE | `/api/v1/tenants/{id}` | Delete tenant (admin only) |  | AdminOnly |
| GET | `/api/v1/tenants/{id}` | Get tenant by ID |  | Authenticated |
| PUT | `/api/v1/tenants/{id}` | Update tenant (admin only) | `TenantMetadata` | AdminOnly |
| GET | `/api/v1/tenants/{id}/entitlements` | Get tenant entitlements |  | TenantAdmin |
| PUT | `/api/v1/tenants/{id}/entitlements` | Replace tenant entitlements (admin only) | `TenantEntitlements` | AdminOnly |
| GET | `/api/v1/tenants/{id}/exports` | List tenant data exports |  | TenantAdmin |
| POST | `/api/v1/tenants/{id}/exports` | Start a tenant data export |  | TenantAdmin |
| POST | `/api/v1/tenants/{id}/exports/enumerate` | Enumerate tenant data exports | `EnumerationQuery` | TenantAdmin |
| GET | `/api/v1/tenants/{id}/exports/{exportId}` | Get a tenant data export |  | TenantAdmin |
| GET | `/api/v1/tenants/{id}/exports/{exportId}/download` | Download a tenant data export |  | TenantAdmin |
| PUT | `/api/v1/tenants/{id}/state` | Set tenant state (admin only) | `TenantStateRequest` | AdminOnly |
| GET | `/api/v1/tenants/{id}/usage` | Get tenant usage |  | TenantAdmin |
| GET | `/api/v1/token-usage` | List token-usage records |  | Authenticated |
| POST | `/api/v1/token-usage/delete/by-filter` | Delete filtered token-usage records | `TokenUsageQuery` | Authenticated |
| POST | `/api/v1/token-usage/enumerate` | Enumerate token-usage records | `TokenUsageQuery` | Authenticated |
| GET | `/api/v1/token-usage/summary` | Summarize token usage |  | Authenticated |
| POST | `/api/v1/token-usage/synthetic` | Import explicitly synthetic usage for screenshots | `TokenUsageSyntheticRequest` | AdminOnly |
| GET | `/api/v1/tool-servers` | List tool servers |  | Authenticated |
| POST | `/api/v1/tool-servers` | Register a tool server | `ToolServerRequest` | TenantAdmin |
| POST | `/api/v1/tool-servers/enumerate` | Enumerate tool servers | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/tool-servers/{id}` | Remove a tool server |  | TenantAdmin |
| GET | `/api/v1/tool-servers/{id}` | Get a tool server |  | Authenticated |
| PUT | `/api/v1/tool-servers/{id}` | Change a tool server | `ToolServerRequest` | TenantAdmin |
| POST | `/api/v1/tool-servers/{id}/probe` | Probe a tool server |  | TenantAdmin |
| GET | `/api/v1/toolchains` | List toolchains |  | Authenticated |
| POST | `/api/v1/toolchains/enumerate` | Enumerate toolchains | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/toolchains/probe` | Probe toolchains |  | TenantAdmin |
| POST | `/api/v1/trials/enumerate` | Enumerate trials | `TrialEnumerateRequest` | Authenticated |
| GET | `/api/v1/trials/{id}` | Get a trial |  | Authenticated |
| POST | `/api/v1/trials/{id}/stop` | Stop a trial | `TrialStopRequest` | Authenticated |
| GET | `/api/v1/triggers` | List triggers |  | Authenticated |
| POST | `/api/v1/triggers` | Create a trigger | `TriggerWriteRequest` | TenantAdmin |
| POST | `/api/v1/triggers/enumerate` | Enumerate triggers | `TriggerEnumerateRequest` | Authenticated |
| DELETE | `/api/v1/triggers/{id}` | Delete a trigger |  | TenantAdmin |
| GET | `/api/v1/triggers/{id}` | Get a trigger |  | Authenticated |
| PUT | `/api/v1/triggers/{id}` | Change a trigger | `TriggerWriteRequest` | TenantAdmin |
| POST | `/api/v1/triggers/{id}/fires/enumerate` | Enumerate the fires of a trigger | `TriggerEnumerateRequest` | Authenticated |
| GET | `/api/v1/triggers/{id}/fires/{fireId}` | Get a fire of a trigger |  | Authenticated |
| POST | `/api/v1/triggers/{id}/test` | Test a trigger | `TriggerTestRequest` | TenantAdmin |
| POST | `/api/v1/triggers/{id}/webhook` | Deliver to a trigger |  | NoAuthRequired |
| GET | `/api/v1/upgrade-report` | Read what the last upgrade changed |  | Authenticated |
| POST | `/api/v1/upgrade-report/seen` | Record that the caller has seen what the upgrade changed | `UpgradeReportSeenRequest` | Authenticated |
| GET | `/api/v1/usage/latest` | Read latest account usage |  | Authenticated |
| POST | `/api/v1/usage/latest/enumerate` | Enumerate usage latest | `UsageQuery` | Authenticated |
| GET | `/api/v1/usage/missions` | Read usage attributed to completed missions |  | Authenticated |
| POST | `/api/v1/usage/missions/enumerate` | Enumerate usage missions | `UsageQuery` | Authenticated |
| GET | `/api/v1/usage/pricing` | Read Weathertop pricing status |  | Authenticated |
| POST | `/api/v1/usage/pricing/refresh` | Refresh Weathertop rate cards now |  | AdminOnly |
| GET | `/api/v1/usage/series` | Read bounded usage series |  | Authenticated |
| GET | `/api/v1/usage/snapshots` | Read sanitized usage snapshots |  | Authenticated |
| POST | `/api/v1/usage/snapshots/enumerate` | Enumerate usage snapshots | `UsageQuery` | Authenticated |
| GET | `/api/v1/users` | List users |  | Authenticated |
| POST | `/api/v1/users` | Create user (admin only) | `UserUpsertRequest` | TenantAdmin |
| POST | `/api/v1/users/enumerate` | Enumerate users | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/users/verify-password` | Check a user's password (admin only) | `PasswordVerifyRequest` | AdminOnly |
| DELETE | `/api/v1/users/{id}` | Delete user (admin only) |  | Authenticated |
| GET | `/api/v1/users/{id}` | Get user by ID |  | Authenticated |
| PUT | `/api/v1/users/{id}` | Update user (admin only) | `UserUpsertRequest` | Authenticated |
| POST | `/api/v1/vault/rotate-key` | Change the master key |  | AdminOnly |
| POST | `/api/v1/vessel-health/enumerate` | Enumerate vessel health | `VesselHealthEnumerateRequest` | Authenticated |
| POST | `/api/v1/vessel-health/evaluate` | Evaluate vessel health | `VesselHealthEvaluateRequest` | TenantAdmin |
| GET | `/api/v1/vessel-health/summary` | Vessel health summary |  | Authenticated |
| GET | `/api/v1/vessels` | List all vessels |  | Authenticated |
| POST | `/api/v1/vessels` | Create a vessel | `Vessel` | TenantAdmin |
| POST | `/api/v1/vessels/delete/multiple` | Batch delete multiple vessels | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/vessels/enumerate` | Enumerate vessels | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/vessels/import` | Import discovered vessels | `VesselImportRequest` | TenantAdmin |
| POST | `/api/v1/vessels/import/batches/enumerate` | Enumerate import batches | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/vessels/import/batches/{id}` | Get an import batch |  | Authenticated |
| POST | `/api/v1/vessels/import/batches/{id}/categorize` | Run or retry fleet categorization | `VesselImportCategorizationRequest` | TenantAdmin |
| POST | `/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` | Apply fleet recommendations | `FleetRecommendationApplyRequest` | TenantAdmin |
| GET | `/api/v1/vessels/import/browse` | Browse directories for import |  | TenantAdmin |
| GET | `/api/v1/vessels/import/categorization/default-prompt` | Get the default fleet categorization prompt |  | TenantAdmin |
| POST | `/api/v1/vessels/import/discover` | Discover vessel import candidates | `VesselDiscoveryRequest` | TenantAdmin |
| POST | `/api/v1/vessels/scaffold` | Scaffold a vessel | `VesselScaffoldRequest` | TenantAdmin |
| POST | `/api/v1/vessels/scaffold/preview` | Preview a vessel scaffold | `VesselScaffoldRequest` | TenantAdmin |
| DELETE | `/api/v1/vessels/{id}` | Delete a vessel |  | TenantAdmin |
| GET | `/api/v1/vessels/{id}` | Get a vessel |  | Authenticated |
| PUT | `/api/v1/vessels/{id}` | Update a vessel | `Vessel` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/blackbox-doctor` | Get the vessel's black box configuration doctor |  | Authenticated |
| POST | `/api/v1/vessels/{id}/blackbox-doctor/enumerate` | Enumerate the vessel's black box configuration doctor | `BlackBoxDoctorRequest` | Authenticated |
| POST | `/api/v1/vessels/{id}/branches/enumerate` | Enumerate vessel branches | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/vessels/{id}/branches/merge` | Merge a vessel branch into another | `BranchMergeRequest` | TenantAdmin |
| POST | `/api/v1/vessels/{id}/branches/push` | Push a vessel branch | `BranchActionRequest` | TenantAdmin |
| POST | `/api/v1/vessels/{id}/build-context` | Build or refine the vessel Model Context | `VesselBuildContextRequest` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/cleanup` | Vessel cleanup inventory |  | Authenticated |
| POST | `/api/v1/vessels/{id}/cleanup` | Clean up vessel resources | `VesselCleanupRequest` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/cleanup/resources` | List vessel cleanup resources |  | Authenticated |
| POST | `/api/v1/vessels/{id}/cleanup/resources/enumerate` | Enumerate vessel cleanup resources | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/vessels/{id}/concurrency` | Get a vessel's concurrency |  | Authenticated |
| PATCH | `/api/v1/vessels/{id}/context` | Update vessel context | `Vessel` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/git-status` | Get vessel git status |  | Authenticated |
| GET | `/api/v1/vessels/{id}/health` | Get vessel health |  | Authenticated |
| GET | `/api/v1/vessels/{id}/health/dependencies` | List vessel dependencies |  | Authenticated |
| POST | `/api/v1/vessels/{id}/health/dependencies/enumerate` | Enumerate vessel dependencies | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/vessels/{id}/health/overrides/{criterion}` | Remove a vessel health override |  | TenantAdmin |
| PUT | `/api/v1/vessels/{id}/health/overrides/{criterion}` | Set a vessel health override | `VesselHealthOverrideRequest` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/history/activity` | Get vessel commit activity |  | Authenticated |
| GET | `/api/v1/vessels/{id}/history/commits` | List vessel commits |  | Authenticated |
| PUT | `/api/v1/vessels/{id}/landing-mode` | Set vessel landing mode | `LandingModeChangeRequest` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/landing-preview` | Preview landing readiness |  | Authenticated |
| POST | `/api/v1/vessels/{id}/overlap-preview` | Preview a mission's overlaps | `MissionOverlapPreviewRequest` | Authenticated |
| GET | `/api/v1/vessels/{id}/readiness` | Get vessel readiness |  | Authenticated |
| GET | `/api/v1/vessels/{id}/release-settings` | Get how a vessel is released |  | Authenticated |
| PUT | `/api/v1/vessels/{id}/release-settings` | Update how a vessel is released | `VesselReleaseSettings` | TenantAdmin |
| GET | `/api/v1/vessels/{id}/remote-protection` | Read a vessel's remote protection |  | Authenticated |
| GET | `/api/v1/vessels/{id}/reservations` | List vessel reservations |  | Authenticated |
| POST | `/api/v1/vessels/{id}/reservations/enumerate` | Enumerate vessel reservations | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/voyages` | List all voyages |  | Authenticated |
| POST | `/api/v1/voyages` | Create a voyage | `VoyageRequest` | TenantAdmin |
| POST | `/api/v1/voyages/delete/multiple` | Batch delete multiple voyages | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/voyages/enumerate` | Enumerate voyages | `EnumerationQuery` | Authenticated |
| POST | `/api/v1/voyages/progress/enumerate` | Enumerate voyage progress | `EnumerationQuery` | Authenticated |
| DELETE | `/api/v1/voyages/{id}` | Cancel a voyage |  | TenantAdmin |
| GET | `/api/v1/voyages/{id}` | Get a voyage |  | Authenticated |
| GET | `/api/v1/voyages/{id}/blackbox` | Get a voyage's current black box entry |  | Authenticated |
| GET | `/api/v1/voyages/{id}/blackbox/brief` | Get the FIX THIS brief of a voyage's current black box entry |  | Authenticated |
| GET | `/api/v1/voyages/{id}/blackbox/cascade` | Get a voyage's black box cascade graph |  | Authenticated |
| GET | `/api/v1/voyages/{id}/blockers` | Why a voyage is not finished |  | Authenticated |
| GET | `/api/v1/voyages/{id}/flow` | Get a voyage's journey |  | Authenticated |
| PUT | `/api/v1/voyages/{id}/landing-mode` | Set voyage landing mode | `LandingModeChangeRequest` | TenantAdmin |
| DELETE | `/api/v1/voyages/{id}/purge` | Permanently delete a voyage |  | TenantAdmin |
| GET | `/api/v1/voyages/{id}/tree` | Get a voyage's mission tree |  | Authenticated |
| POST | `/api/v1/wakes` | Ask for a one-time wake | `ScheduleWakeRequest` | Authenticated |
| POST | `/api/v1/wakes/enumerate` | Enumerate wakes | `WakeEnumerateRequest` | Authenticated |
| GET | `/api/v1/wakes/{id}` | Get a wake |  | Authenticated |
| POST | `/api/v1/wakes/{id}/cancel` | Cancel a one-time wake |  | Authenticated |
| GET | `/api/v1/whoami` | Get current identity |  | Authenticated |
| GET | `/api/v1/workflow-profiles` | List workflow profiles |  | Authenticated |
| POST | `/api/v1/workflow-profiles` | Create a workflow profile | `WorkflowProfile` | TenantAdmin |
| POST | `/api/v1/workflow-profiles/delete/multiple` | Batch delete multiple workflow profiles | `DeleteMultipleRequest` | TenantAdmin |
| POST | `/api/v1/workflow-profiles/enumerate` | Enumerate workflow profiles | `WorkflowProfileQuery` | Authenticated |
| GET | `/api/v1/workflow-profiles/preview/vessels/{vesselId}` | Preview resolved workflow commands for a vessel |  | Authenticated |
| GET | `/api/v1/workflow-profiles/resolve/vessels/{vesselId}` | Resolve the active workflow profile for a vessel |  | Authenticated |
| POST | `/api/v1/workflow-profiles/validate` | Validate a workflow profile | `WorkflowProfile` | TenantAdmin |
| DELETE | `/api/v1/workflow-profiles/{id}` | Delete a workflow profile |  | TenantAdmin |
| GET | `/api/v1/workflow-profiles/{id}` | Get a workflow profile |  | Authenticated |
| PUT | `/api/v1/workflow-profiles/{id}` | Update a workflow profile | `WorkflowProfile` | TenantAdmin |
| GET | `/api/v1/workspace/scratch/{id}/file` | Read one file of a scratch workspace |  | Authenticated |
| PUT | `/api/v1/workspace/scratch/{id}/file` | Save one file of a scratch workspace | `WorkspaceSaveRequest` | Authenticated |
| GET | `/api/v1/workspace/scratch/{id}/search` | Search a scratch workspace |  | Authenticated |
| GET | `/api/v1/workspace/scratch/{id}/tree` | List one directory of a scratch workspace |  | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/active-missions` | List workspace active missions |  | Authenticated |
| POST | `/api/v1/workspace/vessels/{vesselId}/active-missions/enumerate` | Enumerate workspace active missions | `EnumerationQuery` | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/changes` | Get workspace changes |  | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/diff` | Get a working-tree diff |  | Authenticated |
| POST | `/api/v1/workspace/vessels/{vesselId}/directory` | Create one workspace directory | `WorkspaceCreateDirectoryRequest` | Authenticated |
| DELETE | `/api/v1/workspace/vessels/{vesselId}/entry` | Delete one workspace entry |  | Authenticated |
| POST | `/api/v1/workspace/vessels/{vesselId}/exec` | Run a command in the vessel workspace | `WorkspaceExecRequest` | TenantAdmin |
| GET | `/api/v1/workspace/vessels/{vesselId}/file` | Read one workspace file |  | Authenticated |
| PUT | `/api/v1/workspace/vessels/{vesselId}/file` | Save one workspace file | `WorkspaceSaveRequest` | Authenticated |
| POST | `/api/v1/workspace/vessels/{vesselId}/open-terminal` | Open a terminal at the vessel checkout |  | Authenticated |
| POST | `/api/v1/workspace/vessels/{vesselId}/rename` | Rename or move one workspace entry | `WorkspaceRenameRequest` | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/search` | Search one workspace |  | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/status` | Get workspace status |  | Authenticated |
| GET | `/api/v1/workspace/vessels/{vesselId}/tree` | List one workspace directory |  | Authenticated |
| GET | `/openapi.json` | Get this OpenAPI document |  | NoAuthRequired |
| GET | `/swagger` | Read the API in Swagger UI |  | NoAuthRequired |

<!-- END GENERATED: routes -->

---

## Additional Ports

| Service | Default Port | Description |
|---|---|---|
| Admiral REST API | 7890 | This API (WebSocket available at /ws on the same port) |
| MCP Server | 7891 | Model Context Protocol (Voltaic) for AI tool use |

## CORS

All responses include permissive CORS headers:
```
Access-Control-Allow-Origin: *
Access-Control-Allow-Methods: GET, POST, PUT, DELETE, PATCH, OPTIONS
Access-Control-Allow-Headers: Content-Type, X-Token, Authorization, X-Armada-Elevation, Idempotency-Key, X-Armada-Contract
Access-Control-Expose-Headers: Retry-After, Idempotency-Replayed, X-Armada-Contract
```

### .NET SDK employee priorities

`Armada.Client` uses the shared `Armada.Core.Models.Employee` contract. An update sends only the fields to change.

```csharp
Employee employee = (await client.Employees.GetByNameAsync("reviewer"))!;
await client.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest
{
    CaptainPriorities = new List<EmployeeCaptainPriority>
    {
        new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex },
        new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Mux, Endpoint = "local", Model = "gpt-oss:120b" }
    },
    PriorityAvailability = EmployeePriorityAvailabilityEnum.FallThrough,
    PriorityExhaustion = EmployeePriorityExhaustionEnum.Wait
});
```

### Employee prompt improvements

The default employee guidance and additive replication procedure are documented in [Prompt and Handoff Improvements](../archive/PROMPT_AND_HANDOFF_IMPROVEMENTS.md). Live prompt-template edits apply when future mission instructions are generated; they do not rewrite in-flight briefs. No request fields, output signals, plan schema, or endpoints change. Embedded defaults in upgraded builds include the guidance; startup upgrades only recognized untouched previous defaults and retains operator-edited templates.

### POST /api/v1/activity/synthetic

Global admin only. Body: `{ "BatchId": "screenshots-unique", "Days": 42, "Density": 3, "Entropy": 1.3, "Seed": 42, "ToUtc": "2026-10-14T01:00:00Z" }`. Supply a current/past UTC `ToUtc`. Days 1–90, density 0.1–5, entropy 0–2; a 50,000-record planning budget bounds the profile. Invalid profiles return 400, unauthenticated callers 401, and non-global admins 403.

Creates explicitly synthetic terminal missions, API records, events, model tokens, and disabled screenshot Harbor/vessel resources. Ownership comes from authenticated context. The .NET SDK exposes `GenerateSyntheticActivityAsync`. HTTP 200 returns `SyntheticActivityResult`: batch ID, Harbor/vessel IDs, `Created` counts per record type, and `Existing` replay count. Exact profile replays skip existing IDs; changed profiles are separate datasets. No inference or dispatch occurs. Partial failures can be resumed with the preserved profile. See [CLI and chart inventory](SYNTHETIC_ACTIVITY.md).

`GET/PUT /api/v1/settings` also exposes `DataRetentionDays` (completed mission/event history) and `RequestHistoryRetentionDays` (API history). Both accept non-negative days; zero disables expiry. PUT patches only supplied values, applies changes live and persists them; negative retention values return 400 before mutation. Set these beyond the screenshot window to preserve historical samples.

## Storage inventory

Storage endpoints are global system administrator operations. Tenant administrators and regular users receive `403`; anonymous callers receive `401`. Existing bearer/session and administrator API-key authentication apply. Responses never contain connection strings or file contents. Paths and cross-tenant record counts are intentionally administrator-only.

### GET /api/v1/storage

Returns `200` with the latest cached `StorageSnapshot`. There are no path or query parameters and no request body. Reading this endpoint does not start scans or exact counts. Before the initial sample, `MeasuredUtc` is absent, `History` is empty, `HostCount` is 0, and the collection may already be running. Host reports are not embedded: page them with [`GET /api/v1/storage/hosts`](#get-apiv1storagehosts).

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/storage"
```

| Field | Type | Meaning |
| --- | --- | --- |
| `MeasuredUtc` | UTC timestamp, optional | Last completed Admiral inventory |
| `Collecting` | boolean | A scan is running; concurrent refresh requests coalesce |
| `LastError` | string, optional | `CollectionTimedOut` or `CollectionFailed`; previous measurements remain |
| `Database` | object | Provider, measurement time, `AllocatedBytes`, `UnusedBytes`, `Status`, `Warnings`, `Tables` |
| `HostCount`, `FreshHostCount` | integers | Hosts with a report (the Admiral plus one per registered Harbor), and those whose report is current and `Complete` |
| `ObservedFileBytes` | integer | Observed file bytes across every host's measured locations |
| `History` | object array | Process-local samples (at most `HistoryCapacity`, which is at most 1000) with timestamp, observed file bytes, database bytes, and numeric `Categories`, `Hosts`, `Tables` maps. Each map keeps its 24 largest keys and folds the rest into one `(other)` key, so the totals still add up |
| `Retention` | integer map | Current settings: `DataDays`, `RequestHistoryDays`, `ConversationArchiveDays`, `ConversationDeleteDays`, `JobDays`, `ImportDays`, `CliPermissionDays`, `FleetActionDays`, `BuildSlots` |
| `IntervalSeconds`, `HistoryCapacity` | integers | Active collection cadence and recent-history limit |

`Database.Tables` lists at most 1000 tables (`TableLimit` warning when there are more).

Database table entries contain `Schema`, `Name`, optional `Rows`, `CountKind` (`Exact`, `Estimated`, `Unavailable`), optional `DataBytes`, `IndexBytes`, and `LogicalBytes`, and an optional warning code. SQLite uses page allocation and free pages; optional dbstat support supplies table allocation. Bounded background SQLite queries also supply exact row counts and logical visible-column value bytes independently of dbstat. Logical bytes count numeric values as eight bytes, text/blob byte lengths, and NULL as zero; they exclude record/page/index overhead and are not allocation. PostgreSQL uses database/table/index sizes and estimated live rows. Missing metrics remain absent rather than becoming zero.

Location entries contain `Category`, `Path`, optional `EntityId` and `Activity`, optional `Bytes`, `FileCount`, optional oldest/newest UTC write times, `Status`, `Warnings`, and bounded `LargestFiles` entries (`Path`, `Bytes`, `LastWriteUtc`). Counts are examined files, not database records. More specific roots own their subtree; duplicate normalized roots are measured once. Symbolic links and reparse points, including ancestor components, are skipped. Hard links, shared mounts across reporting processes, and copy-on-write extents are not physical-byte accounting. Configured roots outside the data directory are included. Unknown files within the data directory are classified as `Other`.

Volume entries contain `Path`, optional `TotalBytes`, optional `AvailableBytes`, and `Status`. Capacity includes unrelated files and describes the process/container-visible mount. Remote database host capacity is not inferred. Volume capacity, logical file lengths and database allocation must not be summed together.

Statuses distinguish `Pending`, `Complete`, `Partial`, `Missing`, `Unavailable` and `Skipped`. Missing optional directories do not make the whole host incomplete. Warnings are stable codes translated by the dashboard: `BudgetExceeded`, `LinkSkipped`, `AccessDenied`, `FileChangedOrUnreadable`, `Unreadable`, `InvalidPath`, `LocationLimit`, `VolumesUnavailable`, `TableLimit`, `TableAllocationUnavailable`, `DatabaseAllocationUnavailable`, `DatabaseStatisticsUnavailable`, `ExactCountUnavailable`, `CollectionTimedOut`, and `HarborReportUnavailable`.

### GET /api/v1/storage/hosts

Returns `200` with one page (`EnumerationResult<StorageHostReport>`) of the cached host reports: the Admiral first, then
each Harbor by name and id. Each report has `HostId`, `Name`, `MeasuredUtc`, `Stale`, `Status`, `Warnings` (at most 20),
`Locations` (at most `MaxLocations`, 10 to 5000), and `Volumes` (at most 256). Querystring: `maxResults` (1 to 1000,
default 10), `skip` and `continuationToken`. `POST /api/v1/storage/hosts/enumerate` takes the `EnumerationQuery` in the body
(querystring values override it; a malformed body is `400`). Global administrators only; reading does not start scans.

```bash
curl -H "Authorization: Bearer $ARMADA_TOKEN" "$ARMADA_URL/api/v1/storage/hosts?maxResults=25"
```

### POST /api/v1/storage/refresh

Requests background collection and returns `202` with a cached `StorageSnapshot` immediately. Optional JSON body:

```json
{ "ExactCounts": false }
```

`ExactCounts` defaults to false. True explicitly requests table scans, with a five-second per-query timeout and an overall database-stage budget. Exact counts on different tables are measured sequentially and are not a transactionally consistent cross-table snapshot. An already running request is coalesced; a later exact-count request does not upgrade the in-flight scan. Wait until `Collecting` is false and request again if exact counts are needed. Poll GET to observe completion.

Invalid JSON or a non-boolean exact-count value returns `400`. `401` and `403` have the same access rules as GET. No parameters select arbitrary paths, SQL, databases or hosts. The operation does not delete, prune, vacuum, checkpoint, restart services or force a remote Harbor scan.

```bash
curl -X POST -H "Authorization: Bearer $ARMADA_TOKEN" \
  -H 'Content-Type: application/json' -d '{"ExactCounts":true}' \
  "$ARMADA_URL/api/v1/storage/refresh"
```

### Configuration, freshness and retention

`GET/PUT /api/v1/settings` includes a `Storage` group. A PUT replaces the supplied group, with omitted fields taking defaults. Settings also persist in settings.json:

| Setting | Default | Bounds |
| --- | --- | --- |
| `IntervalSeconds` | 300 | 30..86400 |
| `TimeoutSeconds` | 30 | 1..300 per discovery/filesystem/database stage |
| `MaxEntries` | 250000 | 100..2000000 examined filesystem entries per host |
| `LargestFileLimit` | 20 | 1..100 per location |
| `MaxLocations` | 1000 | 10..5000 per host |
| `HistoryCapacity` | 288 | 2..1000 process-local samples (larger values are normalized to 1000) |

Local collection starts in the background. Harbors report asynchronously on their own five-minute cadence through an additive optional heartbeat field. A disconnected Harbor retains its last report and is marked stale; an old Harbor, one with heartbeats disabled, or a freshly restarted Admiral without a report shows unavailable coverage. Reports older than twice the greater of the source cadence and the configured Admiral interval are stale. Host reports include `IntervalSeconds` (300 on the Harbor app). An administrator-triggered local refresh does not force Harbor collection. The page identifies host coverage and timestamps beside observed totals.

Recent history and remote caches reset when the Admiral restarts. Prometheus owns durable telemetry history. `Armada` emits `armada.storage.collections` (outcome), `armada.storage.collection_duration` (seconds), `armada.storage.stage_duration` (discovery/filesystem/database), and `armada.storage.observed_bytes` (bounded category gauge), plus storage collection/stage spans. Category metrics have no file paths, host identifiers or table names as labels.

Retention values provide policy context rather than reclaimable-byte estimates. Zero days means expiry is disabled; `BuildSlots` counts retained builds. Storage inventory offers no cleanup controls.

### Strict captain assignments

Set `captainAssignments[].strictCaptain` to `true` alongside `captainId` to wait for that selected captain instead of falling back when busy/unavailable. The default is `false`; tier fallback remains unchanged. Exact employee overrides take precedence over `*`. Strict selection also prevents automatic rework tier-up to a different captain: an exhausted or stagnant chain reports remediation and preserves its work. Without a selected captain this flag has no effect. C# clients share `CaptainAssignmentOverride.StrictCaptain`. See [PIPELINES.md](PIPELINES.md#validated-slice-contracts) for plan validation and full-pipeline rework.

## v1.3.0 verification capacity

A mission in `Verifying` retains its captain/dock association and exited-process recovery record but occupies no execution slot. Captain `ActiveMissionCount` and `ActiveMissionIds` describe Assigned/InProgress execution, excluding verification; a captain with only verification work may be Idle and accept independent work. Checks keep their branch safety fence. Successful verification completes without reclaiming a captain slot. A failed check remains Verifying while a repair waits for current captain/global/runtime/endpoint/vessel admission. Health ticks replay this work after restart even when the captain is Idle. Disabling/quarantining the captain or filling its capacity prevents a repair launch.

`mission.stage_check` event payloads add an optional `verificationVersion` UTC timestamp matching the mission version checked. Armada reuses persisted results only for that exact verification version; stale results cannot complete/relaunch newer work. No endpoint or mission/captain response fields were added. Existing verification associations remain available through mission reads and event history; recall includes verification even when the captain's active execution count is zero.

## v1.3.0 concurrency overrun events

Existing event reads expose `concurrency.limit_exceeded` from health-tick observation. `Payload` contains `Gate` (`captain`, `vessel_voyages`, `voyage_missions`, `global`, `runtime`, `endpoint`), `Count`, `Limit`, and `Cause` (`limit_lowered`, `unexpected`, `unknown`). Captain/vessel events retain the resource's scope. Global/runtime/endpoint observations have null tenant/user scope and are visible only to global administrators because usage may cross owners. No contributing mission IDs, endpoint URLs or credentials appear in payloads. Endpoint events identify the affected endpoint; the dashboard opens its existing configuration editor.

Global occupancy counts Assigned/InProgress in a single SQL snapshot. Runtime and endpoint accounting match admission, including staged legacy Working-state compatibility and normalized shared endpoint URLs. Different alias limits are ambiguous and stay unknown. Unchanged observations are deduplicated within the process; startup resets the baseline. Observation does not preempt running work.

`mission.admission_stuck` is scoped to its mission and links to that mission. Its payload contains `ReadyObservations` (3), `MissionVersionUtc`, `BlockedSinceUtc` (when the mission first waited for this reason), and `LastResult` (the last dispatch result summary). It is raised when the same Pending version was attempted by three consecutive heartbeat dispatch passes and every admission gate was open each time, yet no captain claim landed (for example a lost claim, a lock timeout, or an assignment error). The monitor reads the typed result each dispatch attempt records and never evaluates admission itself, so it claims, launches and persists nothing. Dependency, capacity, memory, launch-policy, placement and launch-failure waits are typed blockers and do not count. It is an investigation signal, not an automatic retry or cancel. Unchanged episodes are deduplicated; a version change, a blocker, or a pass that skips the mission resets the count. Event endpoints and response fields remain unchanged.

## v1.3.0 mission worktree isolation

Live mission diffs and instruction files resolve only the mission's recorded `DockId`, checked against its tenant/vessel and the caller's dock access. A captain's singular dock pointer and same-branch active docks are never substitutes. Saved diff files/database snapshots and instruction snapshots remain available through the existing paths. When neither the mission's dock nor a saved artifact is available, REST retains its 404 response and MCP `get_mission_diff` returns `Unavailable`; existing Harbor-access failures retain 503/Unavailable. Response fields are unchanged. Dashboard diff viewers show the error separately from a successful empty diff.

## v1.3.0 waiting diagnostics

Pending mission reads include `AssignmentBlocker` (`assignmentBlocker` after camel-case client normalization). REST `GET /api/v1/missions/{id}` and MCP `mission_status` compute the same explanation; non-Pending missions have no blocker. The existing safety, capacity, tenant and user restrictions still apply.

Captain eligibility uses the same selection path as dispatch, including unresolved voyage overrides, strict pins, employee defaults/priorities, tiers, author exclusions, worker envelopes and runtime/endpoint capacity. Diagnostics resolve preferences on a temporary view without changing the mission version, claiming slots, launching work or recording envelope decision events. `CaptainConcurrencyLimit` identifies full eligible captains even when unrelated captains are free. A Working captain with spare slots includes `EligibleForMission` and a `Detail` explanation when its routing rules exclude this mission. Snapshot readiness does not reserve capacity or guarantee launch success.

Dependency readiness is checked before capacity, using the same path as dispatch. Missing or unfinished dependencies report `DependencyNotFinished`; a `WorkProduced` dependency whose handoff is not prepared reports `DependencyHandoffPending`. Integration missions report `WaitingForVoyageWorkers` until sibling pipelines settle. A failed sibling summary predicts `Blocked` when `BlockDependentsOfFailedStages` is enabled, otherwise `Cancelled`; reading diagnostics does not apply that transition or claim slots. Dispatch applies it on the next pass. Existing reason values and response fields are unchanged.

New reasons: `RuntimeMissionLimit`, `EndpointMissionLimit` and `EndpointUnavailable`. A free captain does not imply dispatch readiness when its runtime or shared endpoint is full. Endpoint unavailability has no concurrency-increase recommendation.

`Advice` is an optional/additive list of at most 25 items, each containing `Text`, nullable `Action`, `TargetType`, `TargetId`, `Setting`, nullable `CurrentValue` and nullable `SuggestedValue`. Actions are `EditVessel`, `EditCaptain`, `AddCaptain`, `EditSettings`, `EditEndpoint`, `OpenMission` or `OpenVoyage`. The client maps these known actions to local routes; the server never supplies an executable URL. Non-global-admin callers retain the text with `Action` omitted/null. Configuration writes retain their existing authorization checks. An API client applies `EditVessel` advice with a read-modify-write: `GET /api/v1/vessels/{TargetId}`, set `Setting` to `SuggestedValue`, and `PUT` the whole vessel back (a `PUT` carrying only the setting is refused with `400`).

Suggestions are the smallest supported finite increase that admits another mission now (`running + 1` when full). When a limit is lowered below usage, existing work continues and new admissions wait; suggestions account for the actual running count. Advice never suggests increasing a CLI captain above its normal serial setting. File-only runtime/server-ceiling settings are explained as settings.json changes rather than linking to a nonexistent editor.

Example (admin):

```json
{
  "Reason": "VoyageMissionLimit",
  "Advice": [{
    "Text": "To admit one more mission now, raise maximum parallel missions per voyage from 2 to 3.",
    "Action": "EditVessel", "TargetType": "vessel", "TargetId": "vsl_example",
    "Setting": "MaxParallelMissionsPerVoyage", "CurrentValue": 2, "SuggestedValue": 3
  }]
}
```

## v1.3.0 mission tree, waits and concurrency

| Method | Path | Returns |
|---|---|---|
| GET | `/api/v1/voyages/{id}/tree` | `VoyageTree`: `VoyageId`, `Title`, `TotalMissions`, `MaxDepth`, `Truncated` and `Roots`. Each `MissionTreeNode` holds `Mission` (the logical mission's root, a `MissionSummary`), `Stages` (its later pipeline stages in order, missions reached by `DependsOnMissionId`) and `Children` (child logical missions by `ParentMissionId`). A child whose parent is a stage sits under that stage's root. |
| GET | `/api/v1/missions/{id}/waits` | One page (`maxResults` 1-1000 default 100, `skip`, `continuationToken`, `order`) of the mission's `MissionWaitInterval` rows, oldest first; `POST .../waits/enumerate` takes the same paging as a body. Each row has `Gate`, `StartedUtc`, `EndedUtc` (null while it still waits), `Detail`. Closed intervals are kept for `Concurrency.WaitIntervalRetentionDays`. |
| GET | `/api/v1/vessels/{id}/concurrency` | `VesselConcurrency`: `VesselId`, `Name`, `ComputedUtc`, `MaxParallelVoyages`, `MaxParallelMissionsPerVoyage`, `VoyageSlotsInUse`, `RunningMissions`, `HoldingVoyages` (running and Pending counts each), `Waiting` (longest wait first, at most 100; `WaitingCount` is the total), and `SlotWait24h` / `SlotWait7d` (`Missions`, `P50Seconds`, `P95Seconds`, `MaxSeconds`). Callers who are not tenant administrators see only their own voyages and missions in the lists; counts cover the whole vessel. |
| GET | `/api/v1/metrics/concurrency?from&to&vesselId&captainId` | `ConcurrencyMetrics` for a window (default the last 24 hours, at most 31 days; 400 otherwise): `SlotWait`, `ByGate` (seconds and missions per gate, largest first) and about 48 `Buckets` 5 minutes to 1 day wide (`MissionsWaiting`, `ByGate`). `Truncated` is true past 50000 intervals. `captainId` counts the waits attributed to a captain: those of missions it went on to run (stamped when it takes the mission, for that waiting episode only) and the open waits of missions pinned to it with `RequestedCaptainId`. An unpinned mission that is still waiting belongs to no captain yet. An unknown or invisible vessel or captain is a 404. |

Slot wait for one mission is its time on capacity gates (vessel voyage and voyage mission slots, captain, endpoint, runtime and global slots, branch locks and placement) within the window. Dependency, parent and integration waits are reported per gate but are not slot wait.

Mission enumeration (`GET /api/v1/missions`, `POST /api/v1/missions/enumerate`) accepts `employee` (an employee ID or name, 2.0.0), `parentMissionId` (direct children), `rootsOnly` (no parent and not a later pipeline stage) and `waitingGate` (Pending missions whose open wait is on that gate). Captain enumeration (`GET /api/v1/captains`, `POST /api/v1/captains/enumerate`) accepts `maxConcurrency`, an exact slot count (1 lists serial captains).

`POST /api/v1/voyages` mission entries accept `Key`, `ParentKey` and `BranchStrategy`; an unknown or later `ParentKey` returns 400 and creates nothing. `POST /api/v1/missions/{id}/restart` returns `RestoredMissionIds`, the other missions it returned to Pending (later stages and dependents cancelled because this mission failed, and descendants cancelled with `ParentFailed`).

`PUT /api/v1/settings` accepts a `Concurrency` group. Only the members sent change; each value is clamped to its bounds (captain defaults to `MaxCaptainConcurrency`) and applied live. `ConcurrencyRevision` increases when an effective value changes; send `ExpectedConcurrencyRevision` to get 409 (`Data.Code` `StaleConcurrencyRevision`) instead of overwriting a newer change. `GET /api/v1/settings` returns `Concurrency` and `ConcurrencyRevision`.

```json
{ "Concurrency": { "StarvationWarningMinutes": 45 }, "ExpectedConcurrencyRevision": 3 }
```
