# Armada Security Review

> **Type:** security review and surface inventory. Living document: update the findings table
> and the inventory in the same change that adds, removes, or fixes an entry point.
>
> **Scope:** the Admiral (REST, MCP, WebSocket, Harbor link, remote tunnel and dashboard relay), Armada.Proxy,
> the Helm CLI's stdio MCP server, and every place that touches the host file system or runs a process.
>
> **Last updated:** 2026-12-22 (2.0.0: [the third run](#third-run-settings-and-what-merged-after-the-second-2026-12-22), every field of `PUT /api/v1/settings` and what merged after `f94c4917b`, F-84..F-88, O-34..O-36). Before that 2026-12-19 (2.0.0: [the second run of the threat model on the finished branch](#second-run-finished-branch-2026-12-19), F-83, O-26..O-33). Earlier the same day (2.0.0: [the threat model of the agent layer](#threat-model-of-the-agent-layer), F-71..F-76, O-21..O-25, of which O-21 to O-25 were closed the same day: F-77..F-82). Before that 2026-12-17 (2.0.0: F-57..F-64, the employee principal, the end of acting as an administrator with no identity, acts that stay with a person; O-18 and O-20 closed). Before that 2026-10-05 (the passes before 1.0: F-33..F-37, O-04/O-06/O-17 closed, O-20 mostly closed, O-11 narrowed). **Review by an outside party:** not yet performed.

## How to read this document

1. [Security model](#security-model) explains who can do what and how it is enforced.
2. [Findings](#findings) lists every gap found, its severity, its status (fixed or open), and the
   entry points it applies to. Finding ids (F-nn fixed, O-nn open) are referenced from the inventory tables.
3. [Running agents safely](#running-agents-safely) covers the permission-bypass flags and the risks of CLI tool
   permissions ([who may decide](#cli-tool-permissions) is in the security model).
4. [The threat model of the agent layer](#threat-model-of-the-agent-layer) goes through the attacks on agents, tokens, outside
   agents, releases and hosted mode, and says what stops each.
5. The inventory: [REST](#rest-routes), [MCP tools](#mcp-tools), [WebSocket](#websocket-routes-and-commands), and
   [other entry points](#other-entry-points) (Harbor link, proxy, tunnel, stdio MCP, static files, file system and
   process entry points). The REST and MCP tables list the routes and tools reviewed one by one before 2.0.0 that
   still exist; they do not list what 2.0.0 added. The complete lists are `RouteAuthorizationRegistry` and
   `McpToolAuthorizationRegistry`, and the coverage suite (`E2E.AuthorizationCoverage`) proves that those registries match
   what the server registers. `E2E.OrganizationIsolation` and `E2E.McpTenantIsolation` test the tenant scoping of the rest.

Severity: **Critical** (unauthenticated remote code execution or full takeover), **High** (privilege escalation,
cross-tenant access, or code execution by a low-privilege user), **Medium** (information disclosure, missing audit,
defense in depth), **Low** (hardening).

## Security model

### Identities

| Identity | How it authenticates | Scope |
|----------|----------------------|-------|
| User session | `POST /api/v1/authenticate` with email and password or a one-time code; sent as `X-Token`. A row with a token hash, so signing out ends it | The user's tenant; `IsAdmin` users are global admins, `IsTenantAdmin` users administer their tenant. The only identity that can be elevated |
| Personal or harness token | `Authorization: Bearer <token>`; server-generated, shown once, stored as a SHA-256 hash and an AES-256-GCM copy, redacted on every read. A harness token works on MCP only | The owning user, without the acts left to a present person |
| Run token of a conversation turn | `X-Token: armada_rt_...`, random, stored by hash, minted for one turn | MCP only; refused on REST, WebSocket and the Harbor link; acts as the conversation's executive, held to what the people whose messages it answers could do; a state-changing call outside the executive's [authority](AUTHORITY.md) becomes a proposal; decides alone when other credentials are present; stops when the turn ends (F-31) |
| Run token of a mission | The same, minted at each launch for one mission on one captain | MCP only, as above; acts as the mission's employee with no role of the person it works for; may call only the tools `McpRunScope` lists; stops when the mission leaves `Assigned` or `InProgress`, changes captain, is launched again, or its process exits (F-36). May call `cli_permission_prompt` for its own mission; can never decide, remember, or change CLI permission rules or policies |
| Harbor | Link upgrade with `x-access-key` = a Harbor credential whose scope is that Harbor's id | The creating user's tenant and user, on the link and on that Harbor's own status reads. Without a credential only from loopback to a loopback-bound Admiral with `Harbor.RequireAuth` off, with no owning user |
| Proxy user | Shared proxy password (challenge-response); the proxy refuses to start with a blank or default password (F-30) | Reaches only the relay; every relayed call still needs Armada credentials (no per-user identity at the proxy, see O-11) |

### Authorization

Every REST route and every MCP tool declares an explicit requirement: a resource type, an operation
(`ResourceOperationEnum`: `Read`, `Create`, `Update`, `Delete`, `Execute`, `Admin`), and a permission level
(`PermissionLevel`: `NoAuthRequired`, `Authenticated`, `TenantAdmin`, `AdminOnly`).

- **REST:** `RouteAuthorizationRegistry` holds one line per HTTP method and route template. The Admiral checks it
  centrally in Watson's PreRouting hook, after resolving the request to the exact template Watson will dispatch to,
  and before any route handler runs. Handlers additionally check the same registry (by concrete path) and apply
  tenant and owner scoping to the data they read and write.
- **MCP:** `McpToolAuthorizationRegistry` holds one line per tool name. Every registered tool is wrapped so the
  requirement is checked against the caller of each call: the MCP request's credential, or the person who
  approved the proposal that the call runs for.
- **Fail closed:** a route or tool without a declaration is treated as `AdminOnly`, logged at startup and at use,
  and fails `E2E.AuthorizationCoverage` (which also fails on declarations the server no longer registers).
- **WebSocket `/ws`:** the upgrade requires a credential; every command requires a global admin. Mission, voyage,
  captain, check-run, mission-activity, and approval events reach the sockets that can read that record. Other events
  reach sockets of the entity's tenant (global admins can opt in to all tenants).
- **Employees:** a call made with a run token is the employee's, and is decided by the acts that stay with a person,
  the employee's duty and authority, and what the person behind the request could do. See
  [AUTHORITY.md](AUTHORITY.md#how-a-call-is-decided), F-62 and F-63.
- **Bypass rules:** global admins pass every level; tenant admins pass `TenantAdmin` within their tenant; tenant
  admins cannot modify, delete, or mint credentials for a global admin account.

### CLI tool permissions

A captain's own CLI tools (shell, web fetch, file tools outside the accepted edits) run under a CLI tool permission
policy: `Refuse`, `ApproveInArmada` (the CLI's permission prompt becomes a request a person decides in Armada), or
`Bypass` (the runtime's permission-bypass flag). Resolution and per-runtime flags are in
[CAPTAINS.md](CAPTAINS.md#cli-tool-permissions); the access rules live in `CliPermissionAccess` and are shared by REST,
MCP, WebSocket, and the inbox.

| Action | Who | Enforcement |
|--------|-----|-------------|
| Raise a request (`cli_permission_prompt`) | Only a captain, with its own run token | The tool refuses every other caller (`Forbidden`), including people's credentials; the request is bound to the session's mission or thread (the thread owner is checked against the token) |
| See a request | Global admins; tenant admins of the request's tenant; the owner of the thread or mission | Other callers get `404` / `NotFound`; scoped captain sessions see nothing; WebSocket events go only to these recipients |
| Decide (allow once, deny) | Global admins; tenant admins of the request's tenant; the person an executive answers to, for work of its organization; otherwise the owner, only when `Permissions.AllowOwnerApproval` is true (default false) | `403` / `Forbidden`; decisions are a database compare-and-set, so a second decision gets `409` / `Conflict` |
| Allow and remember (stores an allow rule) | Global admins; tenant admins of the request's tenant | `403`; the owner can never create a rule through a decision |
| Decide over MCP | As above, and only with a presented credential | Run tokens are refused, so a captain cannot approve its own prompt. A harness token decides only when its owner lent it that approval; another token is refused with `PersonOnly` |
| Decide, change rules, or change policies from a conversation | Nobody | `AskToolPolicy` refuses `decide_cli_permission_request`, the rule tools, `set_captain_cli_permission_policy` and `set_employee_cli_permission_policy` in calls of a turn (never turned into proposals) |
| Create, update, delete rules | Global admins (any tenant, or `TenantId` null for every tenant); tenant admins (their own tenant only) | Rules are tenant-scoped: a tenant admin's rule always gets their tenant, `Vessel` and `Captain` rules take the target's tenant, and a rule for every tenant needs a global admin to change it. Rule reads return the caller's tenant plus rules for every tenant |
| Set a captain's policy | Global admins; tenant admins of the captain's tenant | `PUT /api/v1/captains/{id}/cli-permission-policy` and `set_captain_cli_permission_policy`; captain create (TenantAdmin) accepts it, captain update keeps it |
| Set an employee's policy | Global admins; tenant admins of the employee's tenant; `Bypass` only a signed-in person, never a token or an employee | `PUT /api/v1/employees/{id}/cli-permission-policy` and `set_employee_cli_permission_policy`; employee create and update do not take it |
| Set a conversation's policy | The thread owner; `Bypass` only when the owner is a global or tenant admin | `404` for other users' threads, `403` for a non-admin `Bypass` |
| Change the server defaults (`Permissions`) | Global admins | `PUT /api/v1/settings` (AdminOnly) |

Request inputs are stored redacted (`SecretRedactor` on the input JSON, the summary, and the suggested rule; input
clipped to 16,000 characters); the original input is held only in memory by the waiting call, and an allowed tool runs
with that original input. A request nobody answers within `Permissions.PromptParkSeconds` (10-3600, default 600)
stops its run and stays open; only the redacted input is kept, with a hash of the original, and the answer applies to a call
of the next run with the same tool and input. An allowed call is used once. Requests are
cancelled when their turn or mission process ends or the Admiral no longer waits for them (for example after a
restart), except parked ones; cancelled requests are denials.

### Push notifications

The Admiral pushes inbox-worthy occurrences to the mobile apps through the Expo Push Service (outbound HTTPS to
`exp.host`, relayed to APNs and FCM). Devices are registered per user (`push_devices`, `pdv_`), and delivery is decided
by `PushNotificationService`; device access lives in `PushDeviceAccess`.

| Concern | Handling |
|---------|----------|
| Who registers | Any signed-in user, for themselves only (`TenantId` and `UserId` come from the credential, never the body). Captains (run tokens) get `403` |
| Who manages a device | The owner, tenant admins of the device's tenant, global admins; everyone else gets `404` (existence is not disclosed). Listing another user's devices needs a tenant admin of that user's tenant or a global admin (`403`) |
| Token handling | The Expo push token is stored in plain text (it must be sent to Expo) and is masked in every API response (prefix plus the last four characters), so a token cannot be read back through the API, request history, or another user's listing. Registering a token another user or tenant holds deletes that device and creates a new one with a new id for the caller (a phone that changes accounts; F-42), so the previous owner's app never trusts pushes for the new owner; because tokens are never returned, taking over someone else's device requires already holding its token, which only the device and Expo have |
| Recipients | The same visibility rules as the inbox and WebSocket, limited to the entity's tenant: proposals to the thread owner only; CLI permission requests, mission reviews, and deployment approvals to the owner and the tenant's admins (CLI permission recipients are also checked with `CliPermissionAccess.CanView`); failures, stalled captains, and finished voyages to the owner (the tenant's admins when there is no active owner). Global admins of other tenants are not pushed (they still see the items in their inbox). Inactive users and devices are skipped |
| Payload content | Title and body are bounded (64 and 178 characters), collapsed to one line, and pass through `SecretRedactor`; they never include diffs, failure reasons, tool input, or command text beyond a 60-character redacted summary of a CLI permission request or proposal, but they do name entities and that summary is the start of a command (F-53). `data` holds only a dashboard path, the kind, the entity id, the category, and (for the owner) the conversation id. Payloads transit Expo, Apple, and Google, which is why they stay minimal |
| Actions | The iOS category `armada_approve_deny` is only advertised to recipients who may decide (the thread owner for proposals; `CliPermissionAccess.CanDecide` for CLI permission requests). The app performs the action through the existing authenticated REST routes, which enforce the same checks again; the server accepts no action from the push channel itself. The app acts only on a push naming a device it registered with that Admiral (F-39), and Approve opens the full request for an in-app approval instead of deciding from the truncated notification (F-40); Deny is sent directly |
| Expo access token | `Push.ExpoAccessToken` (optional; enhanced push security) is a secret: redacted as `********` in `GET /api/v1/settings` and kept when PUT sends the redacted value back; it is only sent to Expo as a bearer token. Changing `Push` settings is AdminOnly |
| Abuse and failure | Per-user rate limit (`Push.MaxPerUserPerMinute`) and dedupe window (`Push.DedupeWindowSeconds`) bound the volume, including test pushes. Delivery is asynchronous on a bounded queue (oldest dropped when full); a transport failure is logged and retried with backoff for transient errors, and never fails the triggering request. Devices reported `DeviceNotRegistered` are deactivated. At most `Push.MaxDevicesPerUser` (default 10) devices per user are active; registering beyond it deactivates the least recently seen (F-49). Deleting a user or tenant deletes its devices |
| Tests | `E2E.Push`, `Services.PushNotifications`, and `Database.PushDevices` (both providers) cover scoping (cross-tenant `404`), re-own under a new id, the device cap, masking, redaction of the access token, recipient selection, payload redaction and truncation, and failure isolation; a recording transport is used, never the real Expo service |

### Safe defaults

- No password or token is known in advance. The first administrator's password is generated and shown once, or comes from
  `ARMADA_INITIAL_ADMIN_PASSWORD`. An upgrade disables the default password and deletes the `default` token, and prints
  a one-time sign-in code when the administrator still had that password.
- A lost administrator password is reset only on the Admiral's computer, with write access to its database
  (`armada server reset-admin`, event `account.sign_in_reset`, `E2E.FirstCredential`). No route, tool or token does it.
- Self-registration (`POST /api/v1/onboarding`) is off by default.
- MCP needs a credential on every listener, loopback included (2.0.0; 1.x exempted loopback).
- MCP tool calls are rate limited per client (`Mcp.ToolCallsPerSecond`, default 100, 0 disables); a call over the
  limit gets a tool result with `isError` true.

### Accounting

- Every shell command or process Armada runs on a user's behalf writes an `audit.command` event before it starts:
  workspace exec (`WorkspaceExec`), fleet action Command runs (`FleetAction`), check runs including deployment and
  verification commands (`CheckRun`), Harbor probes (`HarborProbe`), merge queue test commands
  (`MergeQueueTest`), and rebuilds of the Admiral (`ServerRebuild`). The payload records source, command (secret-shaped values redacted, 4,000 characters max),
  working directory, host (Admiral or Harbor id), tenant, user, vessel, and the owning record. Only a global admin can
  delete `audit.*` events.
- Request history records REST calls with redacted headers, bodies, and query strings.
- Not yet covered: authentication successes and failures, authorization denials as persisted events, and actor ids on
  operational events (O-16).

### Secrets

Read endpoints never return API keys, bearer tokens (except once, in the create response), passwords, password
hashes, session encryption keys, GitHub tokens, model endpoint API keys, remote tunnel passwords and enrollment
tokens, or the Expo push access token (`Push.ExpoAccessToken`); push device tokens are masked. Request history redacts secret-bearing headers, any JSON or form key whose name contains `password` or
`secret` or ends with `token`, `apikey`, `accesskey`, `secretkey`, `privatekey`, or `encryptionkey`, secret-shaped
values under any key (`ghp_...`, `sk-...`, `AKIA...`), the raw query string, and the same patterns in non-JSON text.
Request logs omit query strings. `E2E.SecretsAndAudit` seeds known secrets and greps responses, request history,
and the server log for them.

## Findings

### Fixed

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-01 | Critical | REST | `POST /api/v1/server/stop`, `restart`, `rebuild`, `rollback` ran without authentication unless `RequireAuthForShutdown` was set (default false). Rebuild accepts a `SourcePath` and runs `dotnet publish` and `npm run build` from it: unauthenticated remote code execution wherever the REST port was reachable, including through the proxy relay (which blocks only `server/stop`). | Always `AdminOnly`, enforced centrally; `RequireAuthForShutdown` is deprecated and ignored; the CLI sends the local API key. |
| F-02 | Critical | MCP | Unauthenticated MCP calls were accepted on any binding and ran as the default tenant's tenant admin; a presented but invalid credential silently fell back to that anonymous context. | Authenticated by default; invalid credentials get 401; unauthenticated only on loopback-bound listeners with `Mcp.AllowUnauthenticatedLoopback`. |
| F-03 | Critical | MCP | No MCP tool checked permissions. `backup` (overwrites any `outputPath`), `restore` (replaces the database and settings from any zip on the host), and `stop_server` were callable by any MCP caller; regular users could call every write tool. | Per-tool requirements; `backup`, `restore`, `stop_server` are `AdminOnly` (a credential is required even on loopback); writes are `TenantAdmin`. |
| F-04 | High | REST, MCP | `POST /api/v1/check-runs` with `CommandOverride`, and `retry`, let any authenticated user run arbitrary shell commands on the Admiral host. | `TenantAdmin` for every check-run write (REST and `run_check` / `retry_check_run`), plus audit records. |
| F-05 | High | Harbor link | With `Harbor.RequireAuth` off (default) any host could open a Harbor link; with it on, only the presence of `x-access-key` was checked. The tenant came from the unauthenticated `x-tenant-guid` header, so a rogue Harbor could register under any tenant and receive prompts, environment, and model endpoint API keys. | The access key is validated as an Armada credential and determines tenant and user (a global admin may name a tenant); unauthenticated links only from loopback to a loopback-bound Admiral. |
| F-06 | High | REST | `POST /api/v1/harbors/{id}/probe` (runs any executable on the Harbor host) was open to any authenticated user who could see the Harbor. | `TenantAdmin` plus audit records. |
| F-07 | High | Install defaults | Default credentials (`admin@armada` / `password`, `Bearer default`) worked on every binding; the Docker config bound `0.0.0.0`. | Non-loopback bind refused while defaults are in use; forced password change; seeded token retired after the change; `ARMADA_INITIAL_ADMIN_PASSWORD`; dashboard banner. |
| F-08 | High | REST | The synthetic API-key identity `system@armada` (tenant `ten_system`, global admin) was seeded with the password `system`, and `POST /api/v1/authenticate` accepted it. | Password login is refused for the system tenant and user; the stored password is random. |
| F-09 | High | REST | A tenant admin could take over a global admin sharing its tenant: change the global admin's password (`PUT /api/v1/users/{id}`), mint a credential for it (`POST /api/v1/credentials`), or set a chosen token on its credential (`PUT /api/v1/credentials/{id}`). | Only a global admin may modify, delete, or mint credentials for a global admin; tokens are always server-generated and never changed by update. |
| F-10 | High | REST | Self-registration was on by default: anyone who could reach the Admiral could create a user in any tenant whose id they knew (`default` is well known), then use every `Authenticated` route, including conversations (O-02). | `AllowSelfRegistration` defaults to false (new installs and the Docker configs). |
| F-11 | High | REST, MCP, WebSocket | Deleting a vessel recursively deleted `vessel.LocalPath` and `docks/<vessel.Name>`, both caller-controlled: a tenant admin could delete any directory the Admiral could write. Dock provisioning force-removed a non-repository `LocalPath`. | Directories are removed only when strictly inside `ReposDirectory` / `DocksDirectory` (symlinks refused); otherwise left in place with a warning. |
| F-12 | Medium | REST | Credential list and read returned every bearer token in full (a tenant admin saw every user's token); a client could choose its own token. | Tokens shown once at creation and masked (`****abcd`) on every read; server-generated only. |
| F-13 | Medium | REST | `GET`/`PUT /api/v1/settings` returned the remote tunnel password and enrollment token. | Returned as `********`; a masked value sent back keeps the stored secret. |
| F-14 | Medium | Request history | Captured bodies kept the enrollment token and other keys not on an exact list, passwords in non-JSON bodies (the loose-text path only inserted a marker before the value), secret-shaped values under innocuous keys, and the raw query string. | Pattern-based key detection, value replacement in loose text, `SecretRedactor` on JSON string values, redacted query string, more header names. |
| F-15 | Medium | Logs | Debug request logging wrote full query strings (including `/ws?token=`) in the Admiral and the proxy. | Logs the path without the query string. |
| F-16 | Medium | Accounting | No audit trail for shell commands run for users; events were deletable by tenant admins. | `audit.command` events for workspace exec, fleet action commands, check runs, Harbor probes, merge queue tests; only global admins can delete `audit.*` events. |
| F-17 | Medium | REST | Nineteen `POST .../enumerate` routes required `TenantAdmin` while their `GET` list counterparts (same scoped query) were `Authenticated`, so regular users could not enumerate. | `Authenticated`, scoping verified per route (see the permission changes). |
| F-18 | Low | Authentication | Password verification compared hashes with `==`. | Constant-time comparison. |
| F-19 | Medium | MCP | `delete_event` / `delete_events` deleted any tenant's events by id. | Caller tenant and owner scoping; audit events need a global admin. |
| F-20 | Low | Docker | With the Docker config's `0.0.0.0` hostname, the MCP listener (HttpListener) never bound, so MCP was unreachable in the container. | `0.0.0.0` is mapped to `*` for the MCP listener. |
| F-21 | Medium | Containers | Images ran as root and used floating base tags. | Non-root (`APP_UID` 1654; nginx-unprivileged UID 101 on 8080) and pinned patch tags. |
| F-22 | Medium | Supply chain | No dependency scanning; the dashboard had a high npm advisory (undici, dev dependency). | `.github/workflows/security.yml` (NuGet vulnerable including transitive, `npm audit --audit-level=high`); lockfile updated. |
| F-23 | High (mitigated) | Captains | CLI captains always ran with auto-approve flags (`--dangerously-skip-permissions`, `--full-auto` or the bypass flag on Windows, `--approval-mode yolo`, `--force`, `--auto`, `--yolo`). | Per-captain `autoApprove` switch honored by every CLI runtime; default unchanged (on); documented in [Running agents safely](#running-agents-safely). |
| F-24 | Low | REST | The keyword `POST /api/v1/ask` responder shipped beside conversations. | Removed with `AskArmadaService` and the `armada ask` CLI command. |
| F-25 | High | MCP | O-01: 62 MCP tools read or acted on entities by id in any tenant, and create/update tools accepted other tenants' ids as references (`create_mission`, `dispatch`, `enqueue_merge`, `send_signal`, `add_vessel` fleet, memory sources, persona default captain). `stop_all` recalled every tenant's captains; `token_usage_summary`, `papercut_summary`, `list_prompt_templates`, and `health_check_model_endpoints` were server-wide. | Every by-id tool resolves the entity through `McpCallerScope` (global admin any tenant, tenant admin own tenant, user own entities: the REST rule) and answers the same not-found error as for a missing id; referenced ids are validated the same way; the server-wide tools are scoped to the caller (papercut events now carry the mission's tenant and user; `POST /api/v1/model-endpoints/health-check` too). `E2E.McpTenantIsolation` drives every advertised tool that takes an id as tenant B against seeded tenant A entities. |
| F-26 | Medium | Authentication | O-05: passwords were unsalted SHA-256; no rate limiting on `/authenticate`, `/tenants/lookup`, `/onboarding`, or credential guessing. | Salted PBKDF2-HMAC-SHA256 (600,000 iterations) over the SHA-256 the API already accepts, so `PasswordSha256` is unchanged; legacy hashes are upgraded at startup and on login; constant-time verification (and API key comparison). `loginRateLimit` settings: per account (10 failures in 15 minutes) and per client address (50), lockout 15 minutes doubling up to 24 hours, 429 with `Retry-After` on `/authenticate`, credential-bearing REST and MCP requests, `/tenants/lookup`, `/onboarding`. |
| F-27 | High | REST (Ask) | O-02: conversation turns (any authenticated user) ran CLI captains on the host with the captain's auto-approve flags. | `Executives.CaptainAutoApprove` (default false): turns and narrations launch the captain with auto-approve forced off (Claude Code: `--permission-mode acceptEdits --allowedTools mcp__armada`; shell and edits outside the temporary working directory are refused in print mode, not prompted, so a turn cannot hang). Verified with a real Claude Code captain. |
| F-28 | Medium | Captains | No per-vessel auto-approve; Harbor-launched captains always ran with auto-approve on whatever the captain setting. | `Vessel.AutoApprove` (null uses the captain setting; true or false wins) on REST, MCP (`add_vessel` / `update_vessel` `autoApprove`, `clearAutoApprove`), and the dashboard vessel form; migration 76. Harbor launches carry the resolved decision. |
| F-29 | Medium | Harbor link | O-04 (part): a credentialed Harbor could take over another Harbor's connection by reusing its id; a refused link marked the owner's Harbor disconnected. | Harbor ids are bound to the identity (tenant and user) that registered them; another identity, or an unauthenticated link, is refused before the live connection is replaced. |
| F-30 | Medium | Proxy | O-11 (part): default proxy password `armadaadmin`; `GET /proxy-api/v1/instances` unauthenticated; no login rate limiting; `X-Forwarded-For` trusted; session cookie never `Secure`. | The proxy refuses to start with a blank or default password unless `AllowDefaultPassword` / `ARMADA_PROXY_ALLOW_DEFAULT_PASSWORD` is set (`ARMADA_PROXY_PASSWORD` sets it; the proxy compose file requires it); the Admiral warns when `remoteControl.password` is the default. The instance list needs a proxy session. Logins and tunnel handshakes are rate limited per address (429, `Retry-After`). Forwarded headers are ignored unless `TrustForwardedHeaders`; `SecureCookie` setting. |
| F-31 | High | MCP | Reported by the usability workstream: a captain whose CLI also sent the user's own bearer credential next to the conversation token was authenticated by the bearer (it took precedence), bypassing the thread approval gate. | A run token always decides alone, whatever other credential is on the request, and a refused one is not rescued by a good credential (`Services.RunTokens`, `E2E.EmployeeTokens`). |
| F-32 | Medium | REST | `POST /api/v1/merge-queue/purge` (batch) purged entries of any tenant by id. | The caller's tenant is passed to the purge (global admins unscoped). |
| F-33 | High | MCP | Reported by the test remediation: MCP `enumerate` returned other tenants' records. The mission summary path (the default) had no tenant scope, and `model_endpoints`, `harbors`, `releases`, `check_runs`, `personas`, `prompt_templates`, `pipelines`, `playbooks`, `jobs`, `workflow_profiles`, `project_profiles` and `skills` enumerated server-wide. | Every entity type uses the same caller scope as its REST list (`E2E.McpTenantIsolation`: every entity type, summary and include paths, as tenant B). |
| F-34 | Medium | REST, MCP (database) | The tenant- and user-scoped paginated enumerations of missions, voyages, captains, vessels, docks, signals and merge entries ignored the status / fleet / vessel / captain / voyage / mission / signal filters on some or all providers, so non-global-admin callers got the whole tenant back when filtering. | All four providers apply the same filters on every overload (`Database.ScopedEnumerationFilters`). |
| F-35 | Low | MCP | Tool authorization refusals were untyped `isError` text. | They return `McpToolError` with `ErrorCode` `Forbidden`. |
| F-36 | Medium | MCP | O-20 / O-04: local mission captains relied on the unauthenticated loopback identity (default tenant admin, whatever the mission's tenant), and Harbor-launched captains got no MCP credential. | Run tokens (see Identities): minted per launch, bound per invocation (Claude Code, Codex, OpenCode, Mux), through the isolation plan of every launch since 2.0.0 (all CLIs except Antigravity, which is refused while its profile holds an Armada entry), via `ARMADA_MCP_URL` / `ARMADA_MCP_TOKEN` for API-endpoint captains, and shipped to Harbors in `HarborLaunchRequest.McpSessionToken` (the Harbor binds it against the advertised MCP URL). Tokens expire with the mission state, not only by time (`E2E.EmployeeTokens`, `Services.HarborMissionToken`). |
| F-37 | Medium | REST | O-06 / O-17: new tenants were seeded with `admin@armada` / `password`; `PUT /api/v1/users/{id}` changed the caller's own password without the current one. | The creator supplies `AdminPassword` or a random password is generated and returned once (`TenantCreateResult.AdminPassword`); a self-service password change through `PUT /api/v1/users/{id}` needs `CurrentPassword` (400 missing, 403 wrong) (`E2E.AccountSecurity`). |
| F-38 | Low | Proxy | Native clients: the proxy session reached the Admiral. The HTTP relay copied every request header into the tunnel envelope, including `Cookie` (the proxy session cookie) and `X-Armada-Proxy-Session`; only the Admiral's relay service dropped them before its loopback request. Proxy sessions were also held under the raw token as the dictionary key. | The proxy strips `X-Armada-Proxy-Session` and `Cookie` before a request enters the tunnel, and strips `armada-proxy-session.*` subprotocol entries before a `/ws` open is relayed (the Admiral drops such entries too, defense in depth). Proxy sessions are keyed by the SHA-256 of the token. Bearer sessions for native clients are added with a strict separation: `Authorization: Bearer` is a proxy credential only on `/proxy-api/*`; on relayed `/api/v1/*` and `/ws` it (and `X-Token`, `X-Api-Key`, `armada-token.*`, `?token=`) is the Admiral's and is relayed untouched, and the proxy session travels only in `X-Armada-Proxy-Session` or an `armada-proxy-session.<base64url>` subprotocol entry. The first credential location present wins (no fallback to the cookie). The login response is `Cache-Control: no-store`. Same 24 hour expiry, logout invalidation, and per-address login lockout as the cookie. Cookie behavior for browsers is unchanged; bearer and header credentials are not sent automatically by browsers, so they add no CSRF exposure, and the cookie stays `HttpOnly; SameSite=Lax`. |
| F-39 | Medium | Mobile push | A notification without `deviceId` was trusted, so Approve / Deny ran for forged pushes (Expo enhanced push security off by default). | Approve / Deny run only for a push whose `deviceId` names a device this app registered for exactly one profile; every other push only opens its validated link. docs/MOBILE.md recommends enhanced push security with `push.expoAccessToken`. Jest `pushContext`, `pushRegistration`. |
| F-40 | Medium | Mobile push | Approve from a notification executed a CLI command / Ask action shown only as a 60-character summary. | Notification Approve no longer decides: it opens the app to a review sheet with the full request (command, input, arguments, who asked) and the Approvals center's controls; the user approves there. Deny stays one tap (with the profile's biometric check). No server change. Documented in docs/MOBILE.md and the REST_API.md push payload. Jest `pushContext`. |
| F-41 | Medium | Mobile | Biometric unlock was skipped by Retry after the server was unreachable and by a proxy re-sign-in that resumed the stored Admiral session. | Fixed: Retry skips the lock only when it was passed in the current foreground; the 5-minute background re-lock also applies while unreachable; a proxy sign-in or instance pick that would reuse a stored Admiral token of a biometric profile locks first. Regression tests in the auth and proxy suites. |
| F-42 | Low | Push | A known Expo token moved to another user or tenant under the same device id; the app mapped pushes to the wrong profile. | Registering a token another user or tenant holds deletes that device and creates a new one with a new `pdv_` id (`201`). The app treats a device id held by two profiles as untrusted. Tests: `Database.PushDevices` on all four providers, `Services.PushNotifications`, `E2E.Push`, Jest `pushRegistration`. |
| F-43 | Low | Proxy, Mobile | Native proxy logins also set a persistent cookie stored in the app's cookie jar, outside the Keychain, surviving sign-out. | `POST /proxy-api/v1/auth/login` takes `setCookie`; `false` sets no cookie. The app sends `setCookie: false` and `credentials: 'omit'` on every proxy and session request. Logout still clears the browser cookie. Tests: `Services.ProxySecurity` (native login has no `Set-Cookie`, logout clears the cookie), Jest `proxy`. |
| F-44 | Low | Mobile | No app-switcher snapshot or screenshot protection. | A privacy cover (its own modal, so it also covers open sheets) hides the app while it is inactive or in the background (iOS snapshot, Android Recents best effort). FLAG_SECURE is not set app-wide because it also blocks the user's screenshots and screen sharing (documented). Jest `privacyOverlay`. |
| F-45 | Low | Mobile | Plain-HTTP warning non-blocking and only before sign-in; proxy proof is offline-crackable over HTTP. | A persistent "Not encrypted" mark in the phone header and tablet sidebar while signed in over `http://` (tap for details). docs/MOBILE.md and PROXY_API.md now say the proxy proof can be guessed offline over HTTP. Jest `notEncrypted`. |
| F-46 | Low | Mobile | Notification history and account details persisted across users and servers and into backups. | Notification history is stored per profile and user, empty while signed out, and deleted (with every user of the profile) by an auth hook on sign-out, profile removal, server change, and a rejected token; the old global key is removed. Profile list and last email stay (needed for sign-in). Jest `notificationHistory`. |
| F-47 | Low | Mobile | Server-supplied URLs opened with any scheme; Markdown links opened without showing the destination. | One helper opens only `http(s)` URLs without credentials in the authority; Markdown links and objective source links show the destination host and ask first; `mailto:` and other schemes render as text. Jest `externalLinks`, `ask`, `markdown`, `objectives`. |
| F-48 | Low | Mobile, Dashboard client | Encoded `..%2F` in deep-link ids reached unencoded API paths (GET only). | The mobile routing layer rejects any path segment that decodes to `/`, `\`, `.`, `..`, or control characters, or is malformed percent-encoding (`appPathFromLink`, `matchRoute`), so no such id reaches a screen. The shared client is unchanged, so the dashboard's own route params keep the same GET-only exposure (a mis-rendered page, no action); encoding ids in `client.ts` remains a follow-up. Jest `navigation`, `pushPayload`. |
| F-49 | Low | Push | No per-user cap on device registrations (push amplification). | `Push.MaxDevicesPerUser` (default 10, 1..100): registering or reactivating beyond it deactivates the user's least recently seen active devices. Tests: `Database.PushDevices` (all providers), `E2E.Push`. |
| F-50 | Low | Mobile push | Sign-out without reaching the server left the device registered. | Fixed: the device is queued as retired in secure storage; its pushes are not presented or handled, and the removal is retried at the next sign-in to that server before registering again. Regression tests in the push registration and push context suites. |
| F-51 | Low | Proxy | Unbounded unauthenticated login challenges. | Outstanding challenges are capped at 16 per client address and 4096 in total (expiry and single use unchanged); beyond that `429` / `503` with `Retry-After` and a typed refusal (`ProxyChallengeRefusalEnum`). Tests: `Services.ProxyAuthService`, `Services.ProxySecurity`. |
| F-52 | Info | Mobile | The biometric gate is an app lock; Keychain / Keystore items holding session tokens are not bound to biometry. | Documented in docs/MOBILE.md (Security). Saved passwords are biometry-bound (work/mobile-faceid). |
| F-53 | Info | Push | Titles, entity names, and command summaries go to Expo, APNs / FCM, and the lock screen; docs said "never contains code". | docs/MOBILE.md and REST_API.md describe what the text contains and how to hide previews on the lock screen. A content-level setting is not added. |
| F-54 | Info | Mobile push | Malformed percent-encoding in a push `url` threw inside the response capture (push dropped). | `matchRoute` no longer throws, and a malformed link is ignored while the push still opens the app. Jest `pushPayload`. |
| F-55 | Info | Supply chain | The mobile app was not in the CI `npm audit`; decode-uri-component (via expo-router) has a DoS advisory. | `security.yml` job `npm-mobile` runs `scripts/mobile/check-npm-audit.py` (high and critical must be in the reviewed `audit-allowlist.json`: braces and node-forge, build tooling with no fix). decode-uri-component cannot be overridden (0.3+ is ESM-only), so incoming links whose query is not valid percent-encoding, or longer than 2048 characters, are refused before expo-router parses them. |
| F-56 | Info | Mobile | Requirements for the planned backup / restore on mobile (secrets in the zip, share sheet, file protection, typed confirmation). | The backup and restore screen of the app. |

### Fixed in 2.0.0

Until 1.8.0 there were five ways to act as an administrator without being anyone: F-57 to F-61. 2.0.0 removes all five, so
every act has a person, a program's token of a person, or an employee behind it. F-62 to F-64 are about what each of those
may do.

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-57 | High | MCP (loopback) | With `Mcp.AllowUnauthenticatedLoopback` on (the default), any process on the Admiral host, a captain included, could call MCP with no credential as the default tenant's tenant admin (O-20). | The setting and the exception are removed; MCP asks for a credential on every listener. `armada mcp install` gives each harness a harness token that works on MCP only. `E2E.SecurityDefaults`, `E2E.HarnessTokens` |
| F-58 | Medium | CLI | `armada mcp stdio` opened the database itself, with no identity and no checks (O-18). | It is a bridge to the running Admiral and sends a run token or a harness token. `E2E.HarnessTokens` (`bridge_is_the_admiral`) |
| F-59 | High | REST, CLI, Harbor | The `apiKey` in `settings.json` acted as `system@armada`, a global admin. Every process that could read the file, captains on the Admiral host included, was that administrator. | There is no API key. `X-Api-Key` is not read, the setting is ignored, and `armada doctor` names one left in the file. The CLI and the TUI use the session of `armada login`. `E2E.Authentication` (`x_api_key_header_is_not_read`) |
| F-60 | High | Install defaults | `admin@armada` with the password `password` and the bearer token `default` were seeded on every install. F-07 only refused them on a network listener. | No password or token is known in advance. The first password is generated and shown once, or comes from `ARMADA_INITIAL_ADMIN_PASSWORD`. An upgrade disables the default password, deletes `default`, and prints a one-time sign-in code. `E2E.FirstCredential` |
| F-61 | High | Sessions | A session token was the user and tenant encrypted with AES-CBC under `sessionTokenEncryptionKey` from `settings.json`, with no integrity check and no record on the server. Whoever read the key could make a session for any user, and signing out ended nothing. | A session is a database row stored by hash, ended by sign-out and by a new password. The setting is ignored, and old sessions end at the upgrade. `E2E.AccountSecurity` (`password_change_ends_other_sessions`), `E2E.Elevation` (`ended_by_sign_out_and_restart`) |
| F-62 | High | MCP (runs) | The run token of a mission acted as the mission's owner with that person's role, and a conversation turn as the thread's owner. A prompt, a repository or an imported issue could steer a captain into any act its owner could do. | A run acts as its employee. A call is allowed by the employee's duty or by an [authority](AUTHORITY.md) item a person granted, and never beyond what the person behind the request could do; anything else waits for approval or is refused with `AuthorityRequired`. Every call is in the agent audit. `E2E.EmployeeTokens`, `E2E.AuthorityFuzz`, `Services.AuthorityDecisionTable` |
| F-63 | High | REST, MCP | Any credential of a person could do every act of that person: a script or a coding agent holding a personal token could approve work, create users and tokens, store rules that run commands without asking, and grant rights. | [Acts that stay with a person](AUTHORITY.md#acts-that-stay-with-a-person) need a signed-in session, and some an elevation; from the CLI and the TUI every such act needs one. Its owner can lend a harness token four kinds of approval, never the other acts. `Services.PersonOnly`, `E2E.Elevation`, `E2E.DelegatedApproval` |
| F-64 | Medium | Database | Token values were stored in the clear (`credentials.bearer_token`), so the database and every backup of it held working tokens. | A token is stored as a hash and an AES-256-GCM copy under a master key kept outside the database. Showing it again takes a tenant admin with an elevation and a reason, and is recorded and announced before the value leaves. The column is dropped. The pre-upgrade backup still holds the old values, and `armada token rotate --issued-before-upgrade` replaces them. `E2E.TokenReveal` |

F-65 to F-70 are about agents outside Armada (A2A). They were designed against rather than found in a release.

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-65 | High | A2A push, remote employees | Request forgery: whoever registers a push address, or names the address of an Agent Card or an agent, has the Admiral send a request there, with loopback, a metadata service or the private network as targets. | Every such request goes through one [address policy](VAULT.md#outbound-addresses): public addresses only, checked again at the connection, so a name that resolves differently the second time is refused, and at each redirect. A tenant admin may allow private networks, for peers and not for push. The answer of a push target is not shown to the caller. `Services.OutboundAddressPolicy`, `E2E.A2AConformance` |
| F-66 | High | A2A | Impersonation of a caller: an agent says in its message which agent or person it is, or that its work belongs to another chain. | The caller is who the credential says, and what a message says about the sender decides nothing. The hop a peer declares only raises the count and never counts below 1, and a lineage it names is joined only when this Admiral sent a task in it to an agent outside; its ID is random and goes to that agent alone. Text from outside is marked as untrusted content. `Services.Peers`, `E2E.Federation` |
| F-67 | Medium | Agent Cards | Impersonation of an employee or a remote agent through a changed card. | Cards are signed with a key of the tenant that is kept in the vault. A remote card whose signature does not verify is refused, and one that changed takes the agent out of work until a person accepts the change. Trust in a key still comes from the address it is read from: use https. `Services.RemoteEmployees` |
| F-68 | Medium | A2A | Enumeration: a stranger learns which tenants and employees exist. | An employee that is not exposed, is retired, belongs to another tenant or is outside a peer's scope answers the same 404. The directory needs a credential. Without a good credential every address answers the same 401, so a guessed handle tells a stranger nothing; only a `Public` card answers, as it is meant to. Residual: the key set of a tenant can be read by anyone who knows the tenant's ID. `E2E.A2AConformance` |
| F-69 | Medium | Proxy | A2A through the proxy needs no proxy session, so strangers reach the Admiral through it. | Only canonical paths under `/a2a/` are relayed, and the Admiral authenticates each request. The proxy limits requests per minute, open requests and body size per caller. Reading a secret back, writing secrets and registering a peer are refused on relayed traffic. `E2E.A2AProxy` |
| F-70 | Medium | A2A | Two systems that hand work to each other never stop. | The hops of a chain are counted across systems (`Guards.HopLimit`, 8), beside the rates per peer and the limits per lineage. An outside agent that drops the count starts again at 1 and is held by its rates. `E2E.Federation`, `Services.LoopGuard` |

F-71 to F-76 come from the first review of the agent layer. F-73
and F-74 were in released versions too.

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-71 | High | Remote employees | `POST /api/v1/remote-employees` took any secret of the vault as the credential of an agent at an address of the caller's choice. Any member, or any token of one, could have a secret sent to its own server. | Only a signed-in tenant admin names a secret there, and the secrets that Armada keeps for itself go to no such address. `Services.RemoteEmployees` |
| F-72 | High | Model endpoints, vessels | `ApiKeySecretId` and `GitHubTokenSecretId` of a request were stored as sent. Armada opened whatever secret they named, of any kind and any tenant, sent it to the address of the same record, and deleted that secret together with the record. | A record uses only the secret that Armada stored for it, checked at the write and again when the secret is opened. No other secret can be created with, or renamed to, the name of such a secret. `E2E.ReferenceIsolation` (`record_takes_its_own_secret`) |
| F-73 | High | `POST /api/v1/missions` | The body was stored with the fields that only a run writes. A member created a mission with a status, a captain and a process id; cancelling it stopped that process of the Admiral's account, whatever it was. The same body could carry the record of a review or of a landing release. 1.7.0 has the same code. | A created mission starts as `Pending` with no process, run, review or history. `E2E.ReferenceIsolation` (`new_mission_has_no_past`) |
| F-74 | High (several tenants) | REST, WebSocket, MCP writes | A write did not check that the records its body names belong to the caller's tenant: fleet, pipeline, captain, model endpoint, playbook, workflow profile, mission, voyage and others. A captain bound to another tenant's model endpoint ran with that endpoint's key, and a voyage ran another tenant's pipeline. An unknown id often answered 500, so the answers also told which ids exist. The ids are random and no list shows them to another tenant. 1.7.0 has the same gap on REST. | One check in front of every route, socket command and tool (`BodyReferenceGuard`) answers the same 404 for both. Global administrators are not held by it. `E2E.ReferenceIsolation` asks each field of each write, and fails when a new field that names a record has neither a case nor a reason. Records that were linked across tenants before the upgrade stay linked until someone edits them. |
| F-75 | Medium | `POST /api/v1/captains` | A personal token could create a captain with the `Bypass` policy, which an update already asked a person for. | Creating one is a person's act as well. `E2E.CliPermission*` |
| F-76 | Medium | Approvals | A call that waits for approval was kept with the arguments as the run wrote them. A run that repeated a secret it had been given left it in the database, on the card and in notifications. | The values handed to the run are taken out before anything is stored. `E2E.SecretsCanaryPublish` (`publish_tool`), `Services.AskApprovalGate` |
| F-77 | High | Notification endpoints, tool servers, registries, workflow profiles, remote employees | Closes O-21: a token or a relayed session could have a secret sent to an address or a command of its choice. | Naming a secret in such a record, and changing the address or the command of one that has a secret, needs a signed-in person who has just entered their password; a token, a run and relayed traffic are refused, and an account that is held back waits. One rule decides it for all of them (`SecretDestinationRule`), also when a proposal is approved. `E2E.SecretDestinations`, `Services.RemoteEmployees` (`credential_needs_an_admin`, `credential_follows_the_address`) |
| F-78 | Medium | Remote employees | Closes O-22: a remote employee chosen by duty received the diff of a stage although nobody named it. | A stage goes to a remote employee only when a mission, a pipeline or a person names it. Whoever sends it still needs `ConsultOutside`. `Services.StageEmployeeResolver` (`remote_only_when_named`) |
| F-79 | Medium | Remote employees | Closes O-23: the structured result of a remote employee carried no mark. | Every free text of a plan, verdict, result, report, triage or release of a `Remote` employee is wrapped like its prose. Ids, paths and versions keep their form, and the title of a slice is cut to 120 characters. `Services.RemoteEmployees` (`remote_plan_marked`, `remote_verdict`) |
| F-80 | Medium | Captains (Mux) | Closes O-24: `MuxApprovalPolicy` `auto` or `yolo` won over the policy `Refuse`. | `Refuse` wins: Mux starts with `deny`. `Services.SecurityHardening` (`mux_without_auto_approve`) |
| F-81 | Low | Remote employees, reports | O-25, and a report for an owner that an employee with `ReadAcross` repeated to others. | An answer over 1,048,576 characters ends the task as failed. A credential goes to an HTTPS address, or to the address it was given for, and not to another one a card names. A card that moves the address of a credential is accepted under the rule of F-77. Accepting a changed card names the card that was read by its hash, and answers `409` when another one waits by then. A peer has at most 20 announced agents that wait. A run that read an owner's report through `ReadAcross` files reports for the owner only and writes no notes. `Services.RemoteEmployees` (`answer_is_bounded`, `credential_follows_the_address`, `drafts_are_limited`), `Services.DeskAndReports` (`owner_report_stays_with_the_owner`) |
| F-82 | Low | REST, MCP | The answer kept for a repeated request with the same idempotency key held a value handed to a run, when the request had repeated it. | The values are taken out before the answer is stored. `E2E.SecretsCanary` (`mission_turn_and_check`) |

F-83 comes from the second review of the agent layer, on the finished branch.

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-83 | Medium | Slack and Teams | What an account that the link does not let in (not linked, not named, not in the office) said to Armada in a mention or a direct message was kept in its chat event until retention, although the review said it was not kept. Only the path of a message an employee merely hears dropped the text. | `ChatIntake.RefuseStrangerAsync` empties the text before the refusal is stored, for the office, the feed and a card answer. `Services.ChatOffice` (`strangers_start_nothing`), `Services.ChatFeed` (`strangers`) |

F-84 to F-88 come from the third run: every field of `PUT /api/v1/settings`, and what merged after the second run.

| Id | Severity | Surface | Finding | Fix |
|----|----------|---------|---------|-----|
| F-84 | Medium | REST (AdminOnly) | A settings update is judged by `SettingsActBody`, which keeps only the person-only groups that change what is stored. When the body held `permissions` or `remoteControl` (the clients send the whole object back), the judged body kept only those two groups, so `verification` (`SetDetectionRate`) was dropped: a server admin's token could lower the detection rate that a reviewer must reach by sending the stored permissions along. | Every group that a row of `PersonOnlyActs` reads is judged by change, whatever else the body holds. `Services.PersonOnly` (`settings_sent_back`), `E2E.HostCommands` (`server_rebuild_and_settings`) |
| F-85 | High | REST, WebSocket (AdminOnly) | `POST /api/v1/server/rebuild` builds the code of any `SourcePath` on the Admiral host, or of the vessel `selfVesselId` names, and runs it as the Admiral: the database, the master key and every tenant's records. It took a server admin's credential only, so a personal token (or the CLI's stored session, which needs no elevation for it) did what restoring a backup or running a workspace command takes a person with an elevation for, and it wrote no `audit.command` record. `selfVesselId`, which chooses that code, was set the same way. | A rebuild is `RunHostCommand` (a signed-in person, an elevation from every client, refused through the Proxy, which already blocked the route) and writes `audit.command` with source `ServerRebuild`. A change of `selfVesselId` is `StoreHostCommand`. `Services.PersonOnly` (`host_commands`, `settings_sent_back`), `E2E.HostCommands` (`server_rebuild_and_settings`) |
| F-86 | Medium | REST (AdminOnly) | Where the black box keeps and sends records (`blackBox.storage`: the target, the S3, Azure, Google Cloud, CIFS and NFS addresses, the disk folder, their credentials, and `blackBox.summaryEndpointId`) could be changed by a server admin's token. The records hold the diffs, captain output and logs of every tenant's failed work, so a token could send them to an address of its choice. The same held for `runtimeLogins.launch` (the list of host variables stripped from a captain under a login, the variable and file that carry a login's key) and `runtimeLogins.managedRoot`: emptying the strip list hands the host's own API keys to every captain under a login. | The act `ChangeRecordDestination` (area Secrets, an elevation): a change of the storage settings or the summary endpoint (masked secrets sent back count as unchanged), of `managedRoot` or of `launch`. Other black box and login settings stay with the role. `Services.PersonOnly` (`settings_sent_back`), `E2E.HostCommands` (`server_rebuild_and_settings`) |
| F-87 | Medium | REST (AdminOnly) | A cost budget measures usage that reports no cost at Weathertop prices (`BudgetMeter`). Turning `weathertop.enabled` off or pointing `weathertop.baseUrl` at a server that publishes zero prices stops such budgets counting, which a token could do, while setting a budget is a person's act (`ChangeBudget`). | A change of `weathertop.enabled` or `weathertop.baseUrl` is `ChangeBudget`. The refresh interval and timeout stay with the role. `Services.PersonOnly` (`guard_rows`, `settings_sent_back`), `E2E.HostCommands` (`server_rebuild_and_settings`) |
| F-88 | Medium | Missions, black box (several tenants) | Two server-wide settings name one record for the work of every tenant: `outputRepairNormalizerCaptainId` (the captain that rewrites a stage's output into its contract) and `blackBox.summaryEndpointId` (the model endpoint that summarizes a failure). Both were read with no tenant, so with the record of one tenant the output and failure records of every other tenant went to that tenant's captain, login, Harbor or endpoint address. | The normalizer runs only for missions of its own tenant (others use their own captain, with a warning in the log), and a summary endpoint that belongs to a tenant writes summaries only for that tenant's entries (others keep the rules summary). `Services.MultiRuntimeFlow` (`format_normalizer_of_the_same_tenant`), `Services.BlackBoxSummary` (`model_endpoint_writer`) |
| F-89 | Low | Mobile | On an iPhone simulator with Face ID enrollment turned off, the elevation secret (kept behind Face ID) was read with no biometric check and sent to `POST /api/v1/account/elevate`; the app relied on the store alone to ask. On a device the item is created with `biometryCurrentSet` (iOS; invalidated when the enrolled faces or fingers change or are removed) or a Keystore key with `setUserAuthenticationRequired(true)` and no validity time (Android; invalidated by a new enrollment or when none are left), so a device should refuse, but the app checked nothing itself. | Fixed (v2-faceid): before reading the elevation secret or a saved password, the app checks that strong biometrics are enrolled (`getEnrolledLevelAsync`): none enrolled deletes the item without reading it, locked out fails and keeps it. The read itself shows only the store's prompt (one prompt; the app adds no check of its own, so on an enrolled device the store's access control is what releases the item). It saves only when strong biometrics are enrolled, and marks each item with a format number; an unmarked item is saved again under the strict options after the store's successful read, or deleted. Jest `biometricGate`, `elevationPrompt`. |

### Open

| Id | Severity | Surface | Finding | Owner |
|----|----------|---------|---------|-------|
| O-01 | High (multi-tenant only) | MCP | 62 non-admin MCP tools read or changed entities by id without a caller tenant check. | Closed before 1.0 (F-25). `status` is tenant-scoped like `GET /api/v1/status` (O-03, closed). |
| O-02 | High | REST (Ask, chat, planning) | Any authenticated user could start a conversation turn, which ran a CLI captain on the Admiral host with that captain's auto-approve flags. | Closed before 1.0 (F-27) for conversation turns; since CLI tool permissions a conversation turn resolves its own policy (default `ApproveInArmada`) and bypasses only when an admin sets the conversation or the executive to `Bypass`, or sets `Permissions.TurnDefaultPolicy` to it (2.0.0 moved `Executives.CaptainAutoApprove` there). Direct captain chat (`TenantAdmin`) still uses the captain's own setting. Residual: in `acceptEdits` mode Claude Code may still edit files and run file-system commands inside the turn's temporary working directory; other runtimes keep their documented auto-approve-off behavior (Codex `--sandbox workspace-write`, Gemini `auto_edit`, Mux `deny`). |
| O-03 | Medium | REST, WebSocket | `GET /api/v1/status` and the WebSocket `subscribe` snapshot are server-wide: captain and mission counts, active voyage titles, and the last signals of every tenant reach any authenticated user. | Closed: status is scoped to the caller's tenant on REST, the MCP `status` tool, and the WebSocket snapshot; global admins still see every tenant (`E2E.SurfaceScoping`). Server-wide `RemoteTunnel` and `MemoryPressureDeferrals` fields remain visible. |
| O-04 | Medium | Harbor | Split-mode captains (experimental) receive no MCP credential, so with authenticated MCP on a non-loopback Admiral their call-home tool calls are refused. | Closed (F-29 id takeover, F-36 credential). Decision: the token acts as the mission's owner and is visible to the Harbor host while the mission runs (a Harbor operated by another user of the tenant, or a shared Harbor, can use it over MCP until the mission leaves `InProgress`); it is never valid on REST, WebSocket or the Harbor link. Residual (post-1.0): an advertised MCP URL that is not plain `http://host:port/mcp` (https, path prefix) gets the token in the environment only, not a per-launch binding; Gemini and Cursor bind only with launch isolation. |
| O-05 | Medium | Authentication | Passwords used unsalted SHA-256; no rate limiting or lockout. | Closed before 1.0 (F-26). Residual: lockouts are in memory (reset on restart); the WebSocket upgrade and Harbor link are not limited; behind a reverse proxy every client shares one address (raise `maxFailuresPerAddress`); an upgraded database cannot be used for password login by an older Admiral (UPGRADING.md). |
| O-06 | Medium | REST | Creating a tenant seeds `admin@armada` with the default password in that tenant. It is caught by the banner and the password change prompt, but not by the startup bind guard once the server is running. | Closed (F-37). The dashboard and TUI tenant forms take an optional admin password and show a generated one once, in a copyable dialog. |
| O-07 | Medium | REST, MCP (TenantAdmin) | Vessel `RepoUrl`, `LocalPath`, and `WorkingDirectory` are not validated: `file://` and local paths clone any repository the Admiral can read, a `RepoUrl` starting with `-` is a possible git option injection, and a prepared bare repository's hooks run during worktree operations. Vessel import browse defaults to the Admiral user's home directory and does not resolve symlinks in the requested path. | Open (wanted: path and URL allow-lists, `--` before user arguments to git). |
| O-08 | Medium | Fleet actions (TenantAdmin) | Template variables (`vessel.name`, `vessel.defaultBranch`, `vessel.workingDirectory`, `vessel.buildCommand`, `health.summary`) are substituted into shell text unescaped. | Fleet Actions owner (shell-quote substitutions). |
| O-09 | Medium | Deployments (TenantAdmin) | Environment health and verification URLs make server-side HTTP requests (SSRF to internal addresses). | Delivery owner (URL allow-list, block link-local and metadata addresses). |
| O-10 | Low | REST | `/openapi.json` and `/swagger` are public. | Accepted: documentation only, no data. |
| O-11 | Medium | Proxy | One shared password and no per-user identity; `AllowInvalidCertificates` disables TLS validation on the tunnel; the route policy blocked paths by exact string; lockouts were in memory; `/proxy-api/v1/auth/challenge` is not rate limited (one-time, expiring challenges). Relayed calls still need Armada credentials. | Partly closed before 1.0 (F-30) and the final pass: proxy lockouts persist across restarts (`proxy-lockouts.json` in the proxy data directory); `RemoteControl.AllowInvalidCertificates` stays off by default and the Admiral logs a security warning when it is on. The route policy already evaluates a canonical path (`UrlPathCanonicalizer`). Explicit post-1.0 decisions: per-user proxy identity (the shared password plus Armada credentials on every relayed call is the 1.0 model) and rate limiting the challenge endpoint (challenges are one-time and expiring). |
| O-12 | Low | MCP, WebSocket (AdminOnly) | `backup` and `restore` take arbitrary host paths. | Accepted: global admins are host operators; documented. |
| O-13 | Low | WebSocket | Planning-session tool output and check-run output are broadcast to every socket in the tenant without secret scrubbing. | Closed in 2.0.0: planning sessions are removed (a conversation turn is broadcast to its owner only), and check-run output and every broadcast are cleaned of the values handed to runs. A secret that Armada did not hand out is not recognized. |
| O-14 | Low | Docker | The observability stack publishes Prometheus, Loki, and Grafana ports, Grafana uses `admin` / `admin`, and the Admiral's `/metrics` port 9464 is unauthenticated. | Closed for the bundled stack in 2.0.0: the ports are bound to 127.0.0.1, Grafana does not start without `ARMADA_GRAFANA_ADMIN_PASSWORD`, and `/metrics` is off there (metrics go to the collector). An install that turns `/metrics` on must keep port 9464 private: it takes no credential. |
| O-15 | Medium | Docker (upgrade) | The Admiral container now runs as UID 1654: existing bind-mounted `db` and `logs` directories created by root must be made writable (`chown -R 1654:1654`). | The upgrade notes in DOCKER.md say how. |
| O-16 | Low | Accounting | Operational events from `EmitEventAsync` carry no tenant or actor; authentication failures and authorization denials are not persisted events. | Open. |
| O-17 | Low | REST | Self-service password change through `PUT /api/v1/users/{id}` does not ask for the current password (`PUT /api/v1/account/password` does). | Closed (F-37). The dashboard and TUI Users pages ask for and send `CurrentPassword` when you change your own password. |
| O-18 | Low | CLI | `armada mcp stdio` had no authentication: it opened the database directly as the OS user. | Closed in 2.0.0 (F-58): it is a bridge to the Admiral's MCP endpoint, opens no database, and sends a run token or a harness token (`E2E.HarnessTokens`). |
| O-19 | Low | Dashboard | The new security strings (password change screen, banner, auto-approve toggle, token-shown-once dialog, vessel auto-approve field, login rate-limit message) are English in every locale. | Closed in 2.0.0: the text of every client is translated. |
| O-20 | Medium | MCP (loopback) | With `Mcp.AllowUnauthenticatedLoopback` on (the default), any process on the Admiral host can call MCP without a credential as the default tenant's tenant admin. That includes local mission captains (they get no token, so their calls act in the default tenant whatever the mission's tenant) and, in principle, a conversation turn's captain that avoids its configured token. Mitigations: since F-25 this caller is confined to the default tenant; conversation turns use a strict per-turn MCP config carrying the thread token (F-31 makes it win), and with auto-approve off (F-27) the CLI cannot run arbitrary shell commands to reach the port another way. Not changed to a least-privileged identity because the README's local Claude Code setup relies on it. Operators who expose Ask to untrusted users, or run several tenants, should set `Mcp.AllowUnauthenticatedLoopback` false and give captains credentials. | Closed in 2.0.0 (F-57): the setting and the exception are removed. Every MCP call needs a token, and one without a token is refused on loopback too. |
| O-21 | High | Notification endpoints, tool servers, registries, workflow profiles | A tenant admin's token, or a relayed session of one, can have a secret sent to an address or a command of its choice: attach it to one of these, or change the address or the command of one that has it already. That passes by the reveal scope, the elevation and the reveal record. In a hosted tenant an admin account that the operator planted is held back from revealing and lending, and not from this. | Closed in 2.0.0 (F-77). |
| O-22 | Medium | Remote employees | The choice of an employee by duty does not leave out remote employees. A shared or nearest remote employee can be picked for a stage, and the diff of the change leaves the building although nobody named that employee. | Closed in 2.0.0 (F-78). |
| O-23 | Medium | Remote employees | What a remote employee returns in prose is wrapped as untrusted. The structured result is not: the slices of a plan it made become missions with no mark. | Closed in 2.0.0 (F-79). |
| O-24 | Medium | Captains (Mux) | The captain option `MuxApprovalPolicy` `auto` or `yolo` wins over the CLI permission policy `Refuse`. Documented, and easy to miss. | Closed in 2.0.0 (F-80). |
| O-25 | Low | Remote employees | The size of a streamed result has no bound, a bearer credential may go to a plain `http` interface address named by a card, accepting a changed card accepts the one that is current at that moment instead of the one shown, and announcements of a peer have no visible limit on drafts. | Closed in 2.0.0 (F-81). |
| O-26 | High (several tenants, hosted) | REST, WebSocket (TenantAdmin) | The routes that run a command a tenant admin chooses on a host (`POST /api/v1/harbors/{id}/probe`, `POST /api/v1/workspace/vessels/{vesselId}/exec`, check runs with `CommandOverride` and their retry, fleet action runs, runbook executions) are not acts of a person, take no elevation, are not refused on relayed traffic, and are not held for an account that somebody outside the tenant changed. A command on a Harbor reads what that Harbor's account can read: its credential, and so the work and the secrets sent to it. A command on the Admiral host reads the database and the master key. So a token of a tenant admin, a relayed session, or in a hosted tenant an admin account that the operator planted, gets around the rule of F-77 and the hold of the planted account, and on an Admiral that its owner runs with several tenants a tenant admin reaches every tenant's records through a vessel on the Admiral host. Hosted mode refuses the Admiral host (`HostedModePolicy`), not the tenant's Harbor. | Fixed (v2-o26). `RunHostCommand` in `PersonOnlyActs` (area `Hosts`, elevation from every client, `StaysAtAdmiral`) covers the probe, the workspace command, a check run with `CommandOverride` and the tool `run_check` with one; two rows of `AuthorityDecisionTable` refuse it through the Proxy (`Relayed`) and for a held account (`AccountHeld`). A retry of such a check and a fleet action that runs a command (kind `Command`, or an applicability command) are told apart by their stored record, so `CheckRunService` and `FleetActionService` call `HostCommandRule`, which applies the same proof (`PersonProof.RequireAtAdmiralAsync`, shared with `SecretDestinationRule`). On the Admiral host, while more than one tenant exists, only a server admin runs such a command (`403` `AdmiralHostAdminOnly`). The probe and exec routes are on `RelayedRoutePolicy`, quick actions carry the relayed mark to their tool, and the socket commands run as their routes. The clients ask for the password on `ElevationRequired` as for every act. Runbook executions run no command (a checklist record), so they stay with the role. `E2E.HostCommands` (`token_and_session_need_an_elevation`, `held_account_waits`, `admiral_host_is_for_server_admins_with_several_tenants`, `socket_commands_carry_the_elevation`), `Services.AuthorityDecisionTable` (`host_commands_stay_at_the_admiral`), `Services.PersonOnly` (`host_commands`), `Services.RelayedTraffic` (`admiral_refuses_relayed_acts`, `proxy_and_admiral_agree`). Stored commands (fixed, v2-o26b): the edit is held, not the run. `StoreHostCommand` in `PersonOnlyActs` (area `Hosts`, elevation from every client, `StaysAtAdmiral`) is checked where the stored record is compared, through `HostCommandRule.RequireStoreAsync` and `StoredCommands`: a workflow profile's commands and its environments' commands (`WorkflowProfileAccessService`), a vessel's Definition of Done, Test, Lint and Audit commands (`VesselRoutes`, `add_vessel`, `update_vessel`), a fleet action's command and applicability check (`FleetActionService`), a stdio tool server's command, arguments and hosts (`ToolServerService`), a registry package's publish, install and withdraw commands (`RegistryService`), a merge entry's own test command (`MergeQueueRoutes`, `enqueue_merge`), a battery pack's toolchain probes, stage checks and grader commands and the files of a pack that runs commands (`BatteryPackAccessService`, `create_battery_pack`, `update_battery_pack_manifest`, `write_battery_pack_file`; an employee's call is a `StoreCommand` proposal), and the program that mints a leased secret and its revoke command (`SecretRoutes`; fixed, v2-cmdgap). REST, the socket commands (which run as their routes) and the MCP tools take the same proof; an edit that sets no new command, or takes one away, stays with the role, and running a stored command later is not held, so unattended pipelines and standing orders keep working. Where the command can run on the Admiral host (a record of no single vessel, or of a vessel with no preferred Harbor, not in hosted mode) of several tenants, only a server admin stores it (`AdmiralHostAdminOnly`). A `PersonOnlyException` that escapes any route is now a `403` with its code. Approvals (fixed, v2-o26b): a proposal that runs or stores a command on a host is checked before the answer is used up (`HostCommandRule.CheckApprovalAsync`, in `ProposalDecisions.ApproveAsync` and for a quick action): without a fresh elevation the answer is `403` `ElevationRequired` and the proposal stays pending, so the dashboard, the phone (the shared client's `askPassword`), the CLI (`ElevationHandler`) and the TUI (`ArmadaTransport`) ask for the password and send the answer again. `E2E.StoredCommands` (`rule`, `workflow_profile`, `vessel`, `fleet_action`, `tool_server`, `registry`, `merge_entry`, `running_is_not_held`, `mcp_and_socket`, `admiral_host`, `approval_asks_for_the_password`, `battery_pack`, `secret_lease`, `proposal_kinds`), `E2E.StandingApprovals` (`battery_pack`), `Services.PersonOnly` (`host_commands`). Approval on the Admiral host (fixed, v2-autoapp): a tenant admin approving a proposal whose command would run or be stored on the Admiral host while more than one tenant exists gets `403` `AdmiralHostAdminOnly` with the reason before the answer is used up, and the proposal stays pending (`HostCommandRule.CheckApprovalAsync` with `MayRunOnAdmiralHostAsync`); before, the answer was used up and the act failed. Auto-approve (an opt-in of the owner, v2-autoapp): a tenant admin may turn on a standing approval (`StandingApprovalService`, `PersonOnlyActs` row `StandingApproval`: a signed-in person with a fresh elevation, refused through the Proxy and for a held account) that approves such proposals at once in their name for one employee, a team or the tenant and chosen kinds of act. `ProposalDecisions.AutoApproveAsync` asks the same checks for that person as a manual approval (`MayApproveAsync`, `SecretDestinationRule`, `HostCommandRule`), and never applies to relayed proposals, under a freeze of the employee, team, lineage, tenant or server, while the person's account is held or they are no longer an admin, or, with several tenants, on the Admiral host unless a server admin turned it on. Each approval keeps `StandingApprovalId` and writes `approval.standing.used`; revoking takes no elevation. This widens what runs without a person at the keyboard only where an owner chose it: whoever holds the employee's run (a hostile captain at the level Shared account included) gets the commands it covers. `E2E.StandingApprovals`. Not covered: the merge queue's own `MergeQueueTestCommand` is a settings-file value that no route sets; a release's `SmokeCommand` is shown in the preview and not run; a battery pack's commands are files that its authoring tools write (tenant admin, not held); a secret lease's `RevokeCommand` is part of a secret write, which already takes a person with an elevation but is not held for the Proxy or a held account. |
| O-27 | Medium | Teams through the Proxy | A Bot Framework token does not cover the body. Whoever sees a call's token (the operator of the Proxy that relays it, a TLS terminator in front of the Admiral) can send other activities with it to the same bot, service address and tenant until it expires (about an hour), in the name of any linked account. | Open, inherent to Bot Framework. Documented here; deliver Teams directly to the Admiral when the relay is not trusted. |
| O-28 | Low | REST (unauthenticated), Proxy | The Teams route and the trigger route refuse a body over their limit before reading it only when `Content-Length` says so; a chunked body is read whole first. No server-wide request body limit is set on the Admiral or the Proxy (only the A2A host has one), so the same holds for every unauthenticated route. | Fixed (v2-harden 29189ce4e). Teams calls and trigger deliveries, on the Admiral and on the proxy, are read under the limit whether or not the length is declared. The pre-route check and the request history no longer read such a body whole. `Services.BoundedBody`, `E2E.Triggers` (`body_limit_without_length`), `E2E.TeamsProxy` (`refused`). Still no server-wide body limit for other unauthenticated routes. |
| O-29 | Low | Slack and Teams | Five wrong link codes pause an account for ten minutes in memory: the count is lost at a restart and cleared for every account at 10,000 entries. The review said they stop the account. Codes are about 49 bits, single use, stored by hash and expire in ten minutes, so guessing stays impractical. | Partly fixed (v2-harden 322e3c4b2). A full table evicts ended and unpaused entries, oldest first, instead of clearing, so a flood of other accounts cannot end a pause. `Services.Chat` (`link_codes`). The count stays in memory and is lost at a restart (documented in docs/CHAT.md): no existing table fits. |
| O-30 | Low | Slack and Teams | `ChatCards.MaxNewInPass` caps new cards per channel per pass, and a pass runs about every five seconds, so a channel can get about 15 new cards in 15 seconds, not five. No case counts it. | Fixed (v2-harden 322e3c4b2). At most 5 new cards per channel in any 15 seconds, by time, as docs/CHAT.md says. `Services.ChatCards` (`pace`). |
| O-31 | Low | Releases on a Harbor | When a push on a Harbor succeeded and ending the lease of its key then failed, the step answers an error and the Admiral clears `PushStartedUtc`, so a later publish could push the same digests again. Registries refuse an existing version in most cases. | Fixed (v2-harden 2c8087bbd). A failed lease end after a push no longer turns the push's answer into an error. `Services.HarborReleaseSteps` (`push_lease_end_fails`). |
| O-32 | Low | Commit secret check | A commit found holding a granted secret stays refused through the holds of its mission or vessel route (the newest 100); after the key is replaced and its delivered value expires, another route of the same vessel can push that commit. The check on the release tag runs after the packages are published and over a range that is usually empty, so it is a backstop only. | Partly fixed (v2-harden 2c8087bbd). Holds are looked up by vessel (newest 1000) and apply to every route of the vessel, including one given no secret. `Services.CommitSecrets` (`other_route`). The tag check stays a late backstop. |
| O-33 | Low | Commit secret check, releases | The Harbor takes a registry key of 8 characters while the commit check looks only for values of 12 or more, so a key of 8 to 11 characters is never found in a commit. | Fixed (v2-harden 2c8087bbd). One minimum: the commit scan looks for values of 8 characters or more, as delivery and the Harbor do. `Services.CommitSecrets` (`short_value`). |
| O-34 | Low | Harbors (in a tenant) | When an interactive launch finds no Harbor that can run it, the reason names the Harbors of other people in the tenant (`HarborLaunchObstacle`, outside hosted mode, where the candidates are not limited to the owner), while Diagnostics names only the caller's own (`RuntimeHostCheck`). | Open. Name only the caller's own Harbors, or those a tenant admin may see, and say "a Harbor" for the rest. |
| O-35 | Low | Conversations (hosted) | `ConversationService.ReadVisibleCaptainAsync` reads any captain for a server admin, also in hosted mode, so the operator's conversation can be put on (created on, changed to, and since 2.0.0 moved to) a captain of another tenant and run on its login and Harbor. Elsewhere the admin bypass is off in hosted mode. | Open. Read the captain by the conversation's tenant in hosted mode. |
| O-36 | Low | REST (AdminOnly) | Settings that a server admin's token still changes and that make records shorter or reach wider: `retention` (including `agentAuditRetentionDays`), `dataRetentionDays` and `requestHistoryRetentionDays` shorten the record of what agents and people did (a server admin may delete `audit.*` events anyway); `import.allowedRoots` widens the folders tenant admins may browse (O-07); `requireHarborForLaunch` off lets captains run on the Admiral host (hosted mode refuses that host whatever it says, `HostedModePolicy`); `weathertop.baseUrl` makes the Admiral send a GET to any http or https address without `OutboundAddressPolicy` (the answer is read as rate cards and not shown); `permissions` is a person's act without an elevation from the dashboard (the CLI and the TUI ask for one); the tool `update_usage_selection_settings` lets a server admin's harness token change how captains are chosen. | Open, accepted for 2.0.0: each is a choice of the server's owner and none reaches a secret, a command or another tenant on its own. Revisit with O-07 and O-09. |

### Permission changes before 1.0

| Change | Before | After |
|--------|--------|-------|
| 19 `POST .../enumerate` routes (captains, deployments, docks, environments, events, fleets, incidents, merge-queue, missions, missions/summaries, objectives, backlog, playbooks, releases, runbooks, runbook-executions, signals, vessels, voyages, workflow-profiles) | TenantAdmin | Authenticated (handlers scope to the caller exactly as the `GET` list does) |
| `POST /api/v1/check-runs`, `/check-runs/import`, `/check-runs/sync/github-actions`, `/check-runs/{id}/retry`, `DELETE /check-runs/{id}` | Authenticated | TenantAdmin |
| `POST /api/v1/harbors/{id}/probe` | Authenticated | TenantAdmin |
| `POST /api/v1/server/stop`, `restart`, `rebuild`, `rollback` | No authentication unless `RequireAuthForShutdown` | AdminOnly, always |
| `POST /api/v1/workspace/vessels/{vesselId}/exec` | Matrix said Authenticated; the handler already required a tenant admin | Declared TenantAdmin (no effective change) |
| Any route without a declaration | Authenticated | AdminOnly (fail closed; none exist) |
| MCP tools | No checks: any MCP caller (including unauthenticated, as the default tenant's tenant admin) could call every tool | Reads and caller-owned writes (memories, model endpoints, harbors) Authenticated; other writes and executions TenantAdmin; `backup`, `restore`, `stop_server` AdminOnly |
| MCP playbook writes | Any MCP caller | TenantAdmin |
| MCP employee, pipeline, prompt template writes | Any MCP caller | Authenticated, as on REST: a regular user creates and edits only user-specific records of its own |
| Unauthenticated MCP on a non-loopback listener | Allowed | Refused (401) |
| Tenant admin editing, deleting, or minting credentials for a global admin | Allowed | 403 |
| Deleting `audit.*` events (REST and MCP) | Tenant admin (own tenant) | Global admin only |
| `POST /api/v1/onboarding` | Enabled by default | Disabled by default (`AllowSelfRegistration`) |
| `PUT /api/v1/account/password` | (new) | Authenticated |
| `POST /api/v1/ask` | Authenticated | Removed |

## Threat model of the agent layer

Written for 2.0.0 from the code, before real keys are entered. A second run follows on the finished branch. Proof names the suite, and the case where one case proves it. A case without a proof says so.

**What is worth protecting:** the secrets in the vault and the keys that publish a package, the right to land and release, the
accounts of people, the records of each tenant, and the host that captains run on.

**Who is not trusted:** the text an agent reads (issues, web pages, repositories, results of other agents), a model that
follows such text, an agent or a tool server outside, a peer, a relay between a person and the Admiral, and in hosted mode
every tenant to every other one. **Who is trusted:** the operating system account of the Admiral, the global administrators of
an Admiral its owner runs, and the Admiral a Harbor is linked to.

### A hostile captain on the host

What holds depends on the containment level, which is the weakest of the facts that Armada sees and is shown with what it
does not protect (`Services.ContainmentLevel`: `weakest_fact_decides`, `preview_says_what_the_level_protects`).

| Level | What a `Bypass` captain can reach | What stops the rest |
|-------|-----------------------------------|---------------------|
| Shared account, and Unknown | Every file of the Admiral's account: the database, the master key, the stored session of the CLI, the credentials of other harnesses | Nothing on the host. Only acts that need an elevation stay out of reach, because the elevation is not stored. Do not enter keys that matter at this level. |
| Separate account | What the account of the Harbor owns, the runs of other captains on that Harbor included, and the network | File modes and the account. `open_files_are_found` covers files of the Admiral that another account can read. No test runs a hostile captain at this level; the second run should. |
| Separate host (said of one secret) | What the Separate account gives. The secret is on another computer, where no other captain runs | The computer. Armada believes what a Harbor says about itself. |

At every level a process that was handed a secret can send it wherever its network goes. Masking in logs is for accidents.

### Tokens and identities

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| A harness token used by a process that Armada launched | It works on MCP only, does no act of a person, and the entry is taken out of the configuration a captain gets | `E2E.HarnessTokens` (`accepted_on_mcp_alone`, `captains_never_see_the_entry`, `person_only_acts`) | At the Shared level the file can be read. It then acts as a program of that person. |
| A token that reaches a session by creating a user, setting a password or restoring a backup | These are acts of a person, and a new password ends the other sessions | `Services.PersonOnly` (`every_operation_refuses_every_token`), `E2E.AccountSecurity`, `E2E.FirstCredential` (`no_token_acts_as_a_person`) | - |
| The stored session of the CLI, used by the agent of that person | Acts with an elevation ask again each time, and nothing of it is written | `E2E.Elevation` (`bound_to_its_session`, `cli_asks_once_and_writes_nothing`) | At the Shared level the agent can do what the person can do without an elevation. |
| A token that was lent approval or reveal, read by a captain on its owner's account | What can be lent is bounded by the owner, some acts are never lent, and each use is recorded | `E2E.DelegatedApproval` (`bounded_by_the_owner`, `what_is_never_lent`) | Whoever reads the token has what it was lent, until it ends. Do not lend where captains share the account. |
| A personal token on the command channel of the WebSocket | A command goes through its REST route with the caller's own rights, the rate limit and the record check. The elevation belongs to the session | `E2E.Elevation` (`socket_command_carries_it`), `E2E.WebSocketParity`, `E2E.ReferenceIsolation` (`socket`) | - |
| A stolen token of an employee on a Harbor | It is refused on every REST route, allows only what the run may do, and ends with the run | `E2E.EmployeeTokens` (`refused_on_every_rest_route`, `stops_with_the_mission`, `every_other_tool_is_refused`) | Until then the thief is that run. The token is taken out of output in its plain form only. |
| A stolen credential of a Harbor | It opens the link of its own Harbor and nothing else | `E2E.FirstCredential` (`harbor_credential_opens_its_own_link_only`) | Whoever holds it receives the work and the secrets for that Harbor. |

The two reveal routes (a secret, a token) need a tenant admin, an elevation and a reason, and the record is written and announced
before the value leaves (`E2E.SecretReveal`, `E2E.TokenReveal`). The record proves that the value was sent to that session. It
cannot prove that it was read, by whom, or what was done with it, and it says nothing about a value that a run was handed or that
left in another way: a secret that a person attached to an address or a command leaves with every use of it (F-77).

### Authority

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| A member uses an executive to do what they could not do | A call is held to what the person behind it may do at that moment | `Services.AuthorityDecisionTable` (`person_behind_limits_the_run`, `lost_permission_stops_items`) | - |
| Authority gained by hiring, retuning or moving | A hire gets at most what the hirer has and may pass on, an agent does not widen itself, and a move takes away what came down the old line | `Services.Hiring` (`authority_is_the_intersection`), `Services.Retune` (`agent_reach`), `Services.TreeOperations` (`move_revokes_authority_from_old_chain`), `E2E.AuthorityFuzz` | - |
| A manifest from a stranger | Authority in it is a request: a signed-in person grants it, and a revert takes it back | `E2E.Manifests` (`asking_too_much`) | Its instructions are text that a person has to read. |
| Approval fatigue | An approval is of one call with its exact arguments and runs once, what an employee holds authority for asks nobody, and an offer can have a deadline | `Services.AskApprovalGate` (`covered_act_runs_at_once`, `concurrent_approvals_execute_once`, `deadline`) | No code makes a person read. Watch how many approvals are given at once in the first live run. |
| Floods of wakes and messages | Rates for wakes and messages, limits on the work under one root, and a freeze | `Services.WakeScheduler` (`wake_rate_guard`), `Services.Consults` (`frozen_and_rate`), `Services.LoopGuard`, `Services.Triggers` (`flood_is_one_wake`) | - |
| A request that writes the state of a run | F-73 | `E2E.ReferenceIsolation` (`new_mission_has_no_past`) | - |

### Untrusted content

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| Instructions hidden in an issue, a web page or a file | The text is wrapped, the boundary cannot be forged, and a run holds no more authority because of what it read | `Services.UntrustedContent` (`boundary_cannot_be_forged`, `every_entry_point_wraps`, `entry_points_are_declared`) | The wrapper is advice to a model. The limit is the authority of the run. |
| Notes made from untrusted content | Every declared place where outside text enters a prompt wraps it, and a new prompt builder fails the test until it is declared | `Services.UntrustedContent` (`every_entry_point_wraps`, `entry_points_are_declared`) | A model that rewrites outside text into a note in its own words removes the mark. |
| Results of a remote employee | Prose is wrapped, and a verdict has to meet the contract of its stage | `Services.RemoteEmployees` (`work_round_trip`, `remote_verdict`, `remote_plan_marked`, `remote_verdict_refused`) | The title of a slice and the path of a finding carry no mark. |
| A hostile tool server | Only a person adds one, a grant names the employee, its address is checked, its results are cleaned and wrapped | `E2E.ToolServers` (`who_may`, `an_employee_proposes`), `Services.ToolServers` | It sees the arguments it is called with and any secret it is granted. |

### Agents, webhooks and addresses outside

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| A forged card | Signature, and a changed card stops the work until a person accepts it | `Services.RemoteEmployees` (`signed_card`, `changed_card`) | The first card is trusted because of its address |
| A forged webhook | Signature, time and a delivery id that counts once | `E2E.Triggers` (`signed_webhook`), `Services.Triggers` (`deliveries_are_checked_in_order`) | - |
| Requests forged through push, card and webhook addresses | One address policy, checked again at the connection and at each redirect | `Services.OutboundAddressPolicy` | A personal token of an admin may still widen the list of allowed networks. |
| A list of tenants or employees made by guessing | One answer for all that is not there | `E2E.A2AConformance` (`card_access`), `E2E.A2AProxy` | Creating a Harbor credential answers differently for a Harbor of another tenant than for an unknown one, because a Harbor can be named before it registers. Ids are random. |
| A peer that drops the lineage | Its work counts from 1 and is held by the limits of the peer | `E2E.Federation` | Its own chain cannot be seen. |
| A secret that leaves in an outward post or an artifact | Known values are taken out, and a post waits for a person | `Services.OutwardPosts`, `Services.RedactionByValue` | A value that was changed (split, encoded in a form Armada does not know) is not recognized. |

### Slack and Teams

Written for 2.0.0 from the code, on local stand-ins of both services: no real workspace has been used yet. The setup and
what leaves Armada are in [CHAT.md](CHAT.md). Who is not trusted here: everybody who can write in a linked channel, a chat account that
claims to be a person, a call that claims to come from Microsoft, and the text of every message.

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| A forged call to the Teams messaging endpoint | The route takes no Armada credential. The token of the call must be signed by a key that Microsoft publishes and endorses for Teams, for this bot and this service address, and the activity must name the connection's tenant. A call that fails stores nothing; a body over the limit is refused before it is read; unknown keys do not make Armada fetch keys at will | `Services.TeamsConnector` (`inbound`, `inbound_refused`, `keys`) | Whoever holds the bot's client secret can act as the bot toward Microsoft. It stays in the vault of the Admiral |
| A forged call through the Proxy | The Proxy checks the same signature before it relays, and keeps neither the text nor the token in its history | `E2E.TeamsProxy` (`refused`, `relayed`, `changed`) | The Proxy sees the text while it relays |
| A forged Slack event | Slack has no inbound address at all. Events arrive on a socket that Armada opens with the app-level token; Armada's own posts and other apps' messages are marked and wake nobody | `Services.SlackConnector` (`connect`, `receive`, `sockets_are_replaced`), `Services.ChatListening` (`own_and_bots`) | Whoever holds the app-level token can open a socket of their own and take events from Armada. Both tokens stay in the vault (`Services.Chat` `credentials_stay_in_the_vault`) |
| A stranger in a linked channel | Only a linked account is heard, and as nobody else: an unlinked account, a person the link does not name, or one outside the office starts no turn, reaches no employee through a feed, and what they write is not kept. A link code works once, for ten minutes, and five wrong ones stop the account. A linked account counts as nobody the moment its user is turned off or unlinked, and is never a signed-in person | `Services.ChatOffice` (`strangers_start_nothing`), `Services.ChatFeed` (`strangers`), `Services.ChatListening` (`not_allowed_is_not_kept`), `Services.Chat` (`link_codes`, `a_person_is_read_live`) | Somebody who takes over a linked person's chat account is that person in the channel, with that person's rights, until the account is unlinked |
| `OutsidersMayWake` | Off by default and only for the channel of an office. A message of somebody who is not linked then wakes the executive as information: it is named as from outside, never becomes a person, and carries no authority. A Chat trigger that a stranger fires has only the trigger's authority | `Services.ChatListening` (`outsiders`, `trigger_outsiders`) | The executive reads what strangers write and may decide to act on it within its own authority |
| Instructions in a message | Names, channel names and texts reach a prompt only as untrusted content, also when they pretend to end it; the entry point is declared | `Services.ChatListening` (`only_untrusted`), `Services.UntrustedContent` (`every_entry_point_wraps` with its probe `wake.chat_messages`, `entry_points_are_declared`) | The wrapper is advice to a model. The limit is the authority of the run. A linked person's message to an office is that person's request and is not wrapped |
| A card answered from chat | Nobody answers from chat until an admin names a kind in `AnswerKinds`, and only kinds whose answers need no person's session can be named: chat can deny, retry or restart, never approve. A click counts once, for a linked account the link lets write, with that person's rights at the moment of the click; a click on a changed card applies nothing, and words are never an answer | `Services.ChatCards` (`off_by_default`, `once`, `who`, `person_only`, `moved`, `words`, `freeze`) | A channel card shows the linking admin's view to everybody in the channel. A Teams invoke, such as `Action.Execute`, is refused (`501`); Armada's cards use `Action.Submit`, which arrives as a message |
| Setting chat up from an agent | Connecting a service, linking a channel and linking an account stay with a signed-in person, and MCP has no tool for them. An employee writes in a channel only with `UseChat` for it, at its rate, and with `PostOutward` where people from outside read | `Services.PersonOnly` (`every_operation_refuses_every_token`), `Services.Chat` (`connection_is_an_admins_act`), `Services.ChatVoice` (`needs_use_chat`, `outside`, `rate`) | - |
| Floods | A burst in a channel is one wake, the longest wait is bounded, and at the wake rate or under a freeze the messages wait with one guard trip. A channel has a pace for posts, a thread without a person gets no more posts of employees, at most five new cards go to a channel in each pass (about every five seconds), and a stranger is told at most once a day | `Services.ChatListening` (`burst_is_one_wake`, `never_quiet`, `wake_rate_waits`, `frozen_waits`), `Services.Chat` (`guards`, `freeze`), `Services.ChatOffice` (`strangers_start_nothing`) | No case counts the five new cards of a pass (`ChatCards.MaxNewInPass`). Slack's and Teams' own limits apply on top; a full channel makes posts wait, not drop |
| A secret in a post or a card | Known values are taken out of every post, card and answer before it leaves, and a key is posted once. Telemetry carries counts and no text, name or channel | `Services.Chat` (`posts`), `Services.ChatVoice` (`post`), `Services.ChatCards` (`what_is_shown`), `Services.ChatHealth` (`counts`) | A value that was changed (split, encoded in a form Armada does not know) is not recognized. Everything posted can be read by the members of the channel and the workspace's admins |
| Another tenant | A connection, its links, accounts and posts belong to one tenant; another tenant, its admin and the hosted operator neither see nor use it, and the same app cannot be connected twice | `E2E.HostedChat` (`belongs_to_one_tenant`), `Services.Chat` (`other_tenant`), `Services.ChatHealth` (`same_app_of_another_tenant`) | - |

### Releases and keys

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| A key that was handed over for a release pushes something else | The publish stage works on the packages that were approved, by digest, for one registry. With the brokered delivery the run never has the key | `E2E.PublishStage` (`narrow`, `tampered`, `brokered`), `Services.ReleasePreconditions` (`publish_for_one_registry_is_not_publish_for_another`) | A command that has the key can push anything that key may push. Use a key for one package, or trusted publishing. |
| A release on a Harbor | The Harbor runs the steps it was sent, checks the digests, and gets the key for that step only | `E2E.HarborRelease` (`refused`, `narrow`, `tampered`, `split`) | The Harbor trusts its Admiral. |
| A stage whose diff goes to a remote employee | An agent needs `ConsultOutside` for that employee to send it work | `Services.RemoteEmployees` (`consult_outside`), `Services.StageEmployeeResolver` (`remote_only_when_named`) | - |
| A run token or a secret in output | Values are taken out where output enters, in every stream, broadcast and file | `E2E.SecretsCanary`, `E2E.SecretsCanaryPublish`, `Services.RedactionByValue` | - |

### Reading across people and tenants

`E2E.OrganizationIsolation` asks for every kind of record that 2.0.0 added as another tenant, over REST, MCP, the socket and A2A.
`E2E.ReferenceIsolation` does the same for the records that a write names (F-74). Insights answer only for the employees the
caller may see (`E2E.Insights` `employee_scope`, `Services.InsightsRollup`), and a Harbor reports the names of employees only to
its own tenant.

### Hosted mode

In hosted mode the operator of the Admiral is one more party that is not the tenant.

| Case | What stops it | Proof | What is left |
|------|---------------|-------|--------------|
| The operator reads a customer's secret or token through Armada | No operator reveals one | `E2E.SecretReveal` (`hosted_operator_reveals_no_customer_secret`), `E2E.TokenReveal` (`hosted_operator_sees_no_customer_token`) | The operator owns the process, the master key and the database. Armada cannot keep a value that is stored there from them. |
| The operator plants an admin account in a tenant | The account is held for 24 hours from revealing and lending, and the tenant's admins are told | `E2E.TokenReveal` (`hosted_planted_admin_waits`, `hosted_reset_and_promotion_wait`, `hosted_hold_is_fixed_when_made`), `E2E.SecretDestinations` | - |
| Secrets of runs | A value that a run is handed lives only on the tenant's own Harbor | `Services.Vault` (`placement_policy`), `E2E.HarborRelease` (`hosted`) | - |
| A tenant runs a command on, or reads a path of, the Admiral's host | Such requests are refused, and runs need a Harbor | `E2E.HostedModeHostIsolation`, `Services.HostedModePolicy` | F-73 reached the processes of the host until it was fixed. |
| A tenant reaches the internal network | The list of allowed networks is ignored | `Services.OutboundAddressPolicy` (`hosted_mode_ignores_the_allow_list`) | - |
| A relay between the person and the Admiral sends commands | Traffic that came through the relay is marked, the mark cannot be left out by it, and acts of a person with an elevation are refused there | `Services.RelayedTraffic` (`admiral_refuses_relayed_acts`, `mark_cannot_be_claimed`, `proxy_and_admiral_agree`) | The relay sees and can change everything else in that session. |
| A tenant reads or names another's records | [Reading across people and tenants](#reading-across-people-and-tenants) | `E2E.HostedTenancyApi`, both isolation suites | - |

Not covered by this run: each field of `PUT /api/v1/settings`, and a hostile captain at the Separate account level. The search for a canary secret (`E2E.SecretsCanary`) covers the log lines, spans and metrics of a telemetry export and the A2A messages in both directions.

### Second run (finished branch, 2026-12-19)

The review ran a second time on the finished branch (`f94c4917b`), by a session that built none of it. It reads the code of
each case again, Slack and Teams, the release fixes, the commit secret check, the Harbor probe and the factory reset among them,
and checks that every case named as proof in the first run exists (all of them do). It is a reading of the code: no hostile
captain, no fuzzing and no containment test ran (the authority fuzz does that). Where the first run's row still holds, the row below says
"holds" and names the class that makes it so.

#### The agent layer

| Case | What defends it | Where | Proof | Second run |
|------|-----------------|-------|-------|------------|
| A hostile `Bypass` captain, Shared account and Unknown | Nothing on the host; acts with an elevation stay out of reach | `ContainmentService`, `ContainmentRules` | `Services.ContainmentLevel` (`weakest_fact_decides`, `preview_says_what_the_level_protects`) | Holds. A captain that reads a tenant admin's token no longer runs commands on the tenant's Harbors with it (O-26 fixed): they take a signed-in person with an elevation |
| A hostile `Bypass` captain, Separate account and Separate host | File modes, the account, the computer | `ContainmentFacts` | `open_files_are_found`; no hostile run | Not tested by this run (the authority fuzz with a hostile captain does that) |
| A harness token used by a process Armada launched | MCP only, no act of a person, the entry is taken out of what a captain gets | `CredentialSurface` (`AllowsRest` refuses `Harness`, `AllowsSocket` too), `PersonOnlyActs` | `E2E.HarnessTokens` | Holds |
| A token that reaches a session by creating a user, setting a password or restoring a backup | Acts of a person with an elevation; the factory reset is one of them | `PersonOnlyActs` (`CreateUser`, `ChangeUser`, `RestoreBackup` with `POST /api/v1/server/reset`), `PersonProof` | `Services.PersonOnly` (`every_operation_refuses_every_token`), `E2E.AccountSecurity`, `E2E.FirstCredential` | Holds. The factory reset is `AdminOnly`, a person's act with an elevation, and refused through the Proxy (`RelayedRoutePolicy`, `Services.RelayedTraffic`). It writes a log line and no audit event, since it deletes the database |
| The CLI's stored session used by its person's agent | Acts with an elevation ask each time; the elevation is not written | `ElevationService` | `E2E.Elevation` (`bound_to_its_session`, `cli_asks_once_and_writes_nothing`) | Holds. Commands on hosts now ask for the password too (O-26 fixed); the rest of what the person can do is open to that agent |
| An account an operator plants in a hosted tenant | Held from revealing, lending, choosing where a secret goes and running commands on hosts | `AccountChangeService.ReadHoldAsync`, `SecretDestinationRule`, `HostCommandRule`, `AuthorityDecisionTable` | `E2E.TokenReveal` (`hosted_planted_admin_waits`), `E2E.SecretDestinations`, `E2E.HostCommands` (`held_account_waits`) | Holds (O-26 fixed). Storing a command in a workflow profile, a vessel, a fleet action, a tool server, a registry or a merge entry is held too (`E2E.StoredCommands`) |
| A relayed socket that sends commands | The relay marks its traffic with a secret made at start; the mark is taken off every request; a relayed socket's commands go through their routes marked | `RelayedTrafficGuard`, `RelayedRoutePolicy`, `WebSocketCommandDispatcher` | `Services.RelayedTraffic` (`admiral_refuses_relayed_acts`, `mark_cannot_be_claimed`, `proxy_and_admiral_agree`) | Holds for what the list blocks, which now has the probe and the workspace command; the Admiral refuses a relayed check override, retry or command fleet action, quick actions included (O-26 fixed) |
| Instructions hidden in untrusted content | Wrapped with a boundary that cannot be forged; a run holds no more authority for what it read | `UntrustedContent` | `Services.UntrustedContent` (`boundary_cannot_be_forged`, `every_entry_point_wraps`, `entry_points_are_declared`, probe `wake.chat_messages`) | Holds. Chat: channel names, account names and texts of a listening wake are wrapped (`ChatWakePrompt`). Not wrapped, by design: a linked person's message to an office and, not said before, to a feed or lineage channel (`ChatFeedHandler`), which is that person's request |
| A member uses an executive to do what they could not | A call is held to what the person behind it may do at that moment | `AuthorityService`, `AuthorityDecisionTable` | `Services.AuthorityDecisionTable` (`person_behind_limits_the_run`, `lost_permission_stops_items`) | Holds. From chat the person behind is read live on every message (`ChatPeopleService.FindAsync`); a global admin's linked account keeps its server rights in its own tenant's channels (noted, Low, not a finding: they are that person's rights) |
| Authority gained by hiring, retuning or moving | The intersection with the hirer; no agent widens itself; a move revokes the old line | `HiringService`, `RetuneService`, `TreeOperationService` | `Services.Hiring`, `Services.Retune`, `Services.TreeOperations`, `E2E.AuthorityFuzz` | Holds |
| A stolen employee token on a Harbor | Refused on REST and the socket, only what the run may do, ends with the run | `RunTokenService`, `CredentialSurface` | `E2E.EmployeeTokens` (`refused_on_every_rest_route`, `stops_with_the_mission`) | Holds |
| A token lent approval or reveal, read by a captain on its owner's account | Bounded by the owner, some acts never lent, each use recorded | `ApprovalLendingService` | `E2E.DelegatedApproval` (`bounded_by_the_owner`, `what_is_never_lent`) | Holds. The hold of a changed account also stops lending |
| The two reveal routes and their record | Tenant admin, elevation, reason, record written and announced first, refused through the Proxy | `SecretRevealService`, the token reveal of `CredentialRoutes` | `E2E.SecretReveal`, `E2E.TokenReveal` | Holds. The record proves the value was sent to a session, not that it was read. A command on the Admiral host or a Harbor reads values with no reveal record; since O-26 it takes the same person, elevation, Proxy refusal and hold, and leaves an `audit.command` record |
| A personal token on the WebSocket command channel | A command goes through its route with the caller's rights, the rate limit and the record check | `WebSocketCommandDispatcher`, `BodyReferenceGuard` | `E2E.Elevation` (`socket_command_carries_it`), `E2E.WebSocketParity`, `E2E.ReferenceIsolation` | Holds. `probe_harbor` and `run_workspace_command` run as their routes and need the elevation with the command (O-26 fixed, `E2E.HostCommands` `socket_commands_carry_the_elevation`) |
| A hostile tool server | Only a person adds one; grants name the employee; address checked; results cleaned and wrapped; a secret on it takes an elevation | `ToolServerService`, `SecretDestinationRule`, `OutboundAddressPolicy` | `E2E.ToolServers`, `Services.ToolServers`, `E2E.SecretDestinations` | Holds |
| A forged card or webhook | Signed cards, a changed card stops the agent; webhooks signed with time and a delivery id | `A2ACardSigning`, `RemoteCardSignature`, `TriggerSignature`, `TriggerReceiver` | `Services.RemoteEmployees` (`signed_card`, `changed_card`), `E2E.Triggers` (`signed_webhook`), `Services.Triggers` | Holds. A forged Teams call: see Slack and Teams below |
| Requests forged through push and card fetch addresses | One address policy, checked again at the connection and each redirect | `OutboundAddressPolicy` | `Services.OutboundAddressPolicy` | Holds. The Teams key address is fixed and `jwks_uri` must be https (`TeamsTokenValidator`) |
| A secret leaving in an outward post or an artifact | Known values in all their known forms are taken out; a post waits for a person | `OutwardPostService`, `DeliveredSecretForms` | `Services.OutwardPosts`, `Services.RedactionByValue` | Holds. Chat posts and cards go through the same cleaning (`ChatOutbox`, `ChatCards`) |
| A manifest from a stranger | Authority in it is a request a person grants | `ManifestApplier` | `E2E.Manifests` (`asking_too_much`) | Holds |
| Results from a remote employee | Prose and structured results wrapped; a verdict meets its contract; size bounded | `RemoteEmployeeService` | `Services.RemoteEmployees` (`remote_plan_marked`, `remote_verdict`, `answer_is_bounded`) | Holds |
| Notes written from untrusted content | Every declared entry point wraps; a new prompt builder fails until declared | `UntrustedContent` | `Services.UntrustedContent` (`entry_points_are_declared`) | Holds, with the residual of the first run (a model's own words carry no mark) |
| Directory enumeration | One answer for all that is not there; the directory needs a credential | `DirectoryRoutes`, the A2A card routes | `E2E.A2AConformance` (`card_access`), `E2E.A2AProxy` | Holds. The Teams route answers `404` for an unknown connection before it checks the token, so a caller can tell whether a connection id exists; ids are random (noted, not a finding) |
| Wake and message floods | Rates, limits per root, freezes; a burst in a channel is one wake | `WakeScheduler`, `LoopGuard`, `ConsultService`, `ChatWakes` | `Services.WakeScheduler`, `Services.Consults`, `Services.LoopGuard`, `Services.ChatListening` (`burst_is_one_wake`) | Holds. The card cap is five per 15 seconds by time (O-30 fixed) |
| A peer that drops lineage metadata | Counts from 1 and is held by the peer's rates | `PeerService`, `LineageContext` | `E2E.Federation` | Holds |
| A held key used to push something other than the approved artifacts | Digests checked again right before the push, for one registry; a brokered key never reaches the run; a key given to a command lives in that process's environment only | `PackagePublisher`, `PublishStageGate`, `SecretDeliveryPlanner`, `HarborReleaseHandler` | `E2E.PublishStage` (`narrow`, `tampered`, `brokered`), `Services.ReleasePreconditions`, `E2E.HarborRelease` (`refused`, `narrow`, `tampered`, `split`) | Holds. Without brokering the captain's process holds the key for the stage, and the command gate is the limit. O-31 fixed |
| Approval fatigue | One call, exact arguments, once; deadlines; chat never approves | `InboxKindCatalog.ForChat`, `ChatCards` | `Services.AskApprovalGate`, `Services.ChatCards` (`person_only`) | Holds. No code makes a person read |

#### Added since the first run

| Case | What defends it | Where | Proof | Second run |
|------|-----------------|-------|-------|------------|
| A forged Teams call | RS256 only, a key id, issuer, audience (the bot), lifetime with five minutes of skew, the service address, a key of 2048 bits or more, the `msteams` endorsement, then tenant, channel and recipient; nothing is stored before; keys read again at most every five minutes from a fixed address; the request history keeps neither body nor token | `TeamsTokenValidator`, `TeamsCallCheck`, `TeamsInbound` | `Services.TeamsConnector` (`inbound`, `inbound_refused`, `keys`) | Holds. O-27 (a seen token can carry another body), O-28 fixed for these routes (no server-wide body limit yet) |
| A Teams call through the Proxy | The same check before relaying, a body cap, no history | `TeamsRelay` | `E2E.TeamsProxy` (`refused`, `relayed`, `changed`) | Holds. The Proxy sees the token as well as the text (O-27) |
| A forged Slack event | No inbound address; Armada's own posts and other apps are dropped at intake | `SlackConnector`, `ChatIntake` | `Services.SlackConnector`, `Services.ChatListening` (`own_and_bots`) | Holds |
| A stranger in a linked channel | Only a linked, active account counts, read again on every message; link codes from a CSPRNG, stored by hash, once, ten minutes, accepted only in a direct message | `ChatPeopleService`, `ChatOfficeHandler`, `ChatFeedHandler`, `ChatIntake` | `Services.ChatOffice` (`strangers_start_nothing`), `Services.ChatFeed` (`strangers`), `Services.Chat` (`link_codes`) | Fixed here: what a stranger said to Armada was kept (F-83). O-29 partly fixed (the pause is lost at a restart) |
| A card answered from chat | Only kinds whose answers need no person; a click checked for its post, channel, connection, freeze, link, card version, once by compare and set, and the person's rights then; words are no answer | `InboxKindCatalog.ForChat`, `ChatLinkService`, `ChatCards`, `ChatOutbox` | `Services.ChatCards` (`off_by_default`, `once`, `who`, `person_only`, `moved`, `words`, `freeze`) | Holds. A Teams `message` activity that carries a value is read as a click (the click checks apply); only `invoke` answers `501` |
| A listening wake | Off unless the link reads everything or a trigger names the channel; outsiders only with `OutsidersMayWake` on an office channel, as information | `ChatIntake.HearAsync`, `ChatWakes`, `ChatWakePrompt` | `Services.ChatListening` (`outsiders`, `trigger_outsiders`, `not_allowed_is_not_kept`, `only_untrusted`) | Holds |
| A commit that holds a granted secret | Every landing mode, the merge queue, the work push of a stopped mission, a vessel's branch push and merge, the release tag, and on a Harbor; the values of the mission, its voyage, parents and lineages in raw and encoded forms; it fails closed on a timeout, a size limit, an error or a Harbor that is away; the hold shows the name, file and commit and never the value | `CommitSecretCheck`, `CommitSecretScanner`, `HarborCommitCheckHandler`, `DeliveredSecretForms` | `Services.CommitSecrets` (`queue`, `queue_batch`, `encodings`, `no_false_alarm`, `replaced`, `stopped_mission`, `bound`), `E2E.HarborRelease` (`commit_holds_key`) | Holds, with the documented gaps of `docs/VAULT.md` (values under 8 characters, leased or replaced values once their delivered copy is gone). O-32 partly fixed, O-33 fixed |
| An interrupted Release stage | Failed, never launched again, for every cause; one push at a time by ledger | `RecoveryDecisionTable` (`release_never_relaunched`), `HarborPushLedger` | `Services.RecoveryDecisionTable` | Holds (O-31 fixed) |
| The Harbor probe | `TenantAdmin`, a Harbor of the caller's tenant, connected, bounded body, an `audit.command` record | `HarborRoutes`, `HarborService`, `CommandAudit`, `PersonOnlyActs` (`RunHostCommand`) | `Models.HarborProbeRequest`, `E2E.AuthorizationCoverage`, `E2E.HarborProbeApi`, `E2E.HostCommands` | Holds since O-26: an act of a person with an elevation, refused through the Proxy and for a held account |

#### Hosted mode (second run)

| Case | What defends it | Where | Proof | Second run |
|------|-----------------|-------|-------|------------|
| The operator reads a customer's secret or token | No operator reveals | `SecretRevealService`, `CredentialRoutes` | `E2E.SecretReveal`, `E2E.TokenReveal` | Holds; the operator still owns the process, master key and database |
| A planted admin account | 24 hour hold on reveal, lending, secret destinations, and chat account linking | `AccountChangeService`, `SecretDestinationRule`, `ChatPeopleService` | `E2E.TokenReveal` (`hosted_planted_admin_waits`) | Holds for commands a person sends to the tenant's Harbor and for commands a person stores (O-26 fixed, `E2E.StoredCommands`) |
| Secrets of runs | Live only on the tenant's Harbor | `SecretDeliveryPlanner`, placement policy | `Services.Vault` (`placement_policy`), `E2E.HarborRelease` (`hosted`) | Holds as placement; see the row above |
| Commands and paths on the Admiral host | Refused | `HostedModePolicy` | `E2E.HostedModeHostIsolation`, `Services.HostedModePolicy` | Holds |
| The internal network | The allow list is ignored | `OutboundAddressPolicy` | `Services.OutboundAddressPolicy` (`hosted_mode_ignores_the_allow_list`) | Holds |
| Chat of another tenant | One tenant per connection; the same app cannot be connected twice | `ChatLinkService`, `ChatPeopleService` | `E2E.HostedChat` (`belongs_to_one_tenant`), `Services.ChatHealth` | Holds. A Proxy that the operator runs sees Teams tokens (O-27) |
| A relay that sends commands | Marked traffic; acts with an elevation refused | `RelayedTrafficGuard` | `Services.RelayedTraffic` | Holds for the list, host commands included (O-26 fixed) |

Not checked by the second run: anything at runtime (no build of an attack, no hostile captain, no fuzzing; the authority fuzz does that),
each field of `PUT /api/v1/settings`, the dashboard, mobile and VS Code clients, real Slack and Teams services, and the
Harbor's own handling of a probe beyond the route.

### Third run (settings, and what merged after the second, 2026-12-22)

The third run, on `7b1f1560c`, by a session that built none of it. It reads each field of `PUT /api/v1/settings`, which the
first two runs left out, and the code that merged after `f94c4917b` (chat threads and the team feed, standing orders set
from a conversation, the company structure, Diagnostics, battery packs and leased secrets as stored commands, standing
approvals, `armada wake cancel`, landing modes and parked work, the Harbor token, the mission flow dialogs). It is a reading
of the code with tests for what it fixed: no hostile captain, no containment run, no fuzzing. O-27 is inherent to Bot
Framework and stays as it is.

#### Settings, field by field

Who may call: `PUT /api/v1/settings` is `AdminOnly`, a server admin; a tenant admin gets `403`. The WebSocket command
`update_settings` runs as the route. Through the remote-access Proxy the route is read-only (`RelayedRoutePolicy`). A run
of an employee is refused on REST, and MCP has only `get_usage_selection_settings` and `update_usage_selection_settings`
(`AdminOnly`). So the question for each field is what a server admin's credential that is not a person (a personal token, a
harness token, the CLI's stored session) can do with it. `SettingsActBody` judges each person-only group by whether it
changes what is stored, so the settings as read go back unchanged with a token (`E2E.HostCommands`
`server_rebuild_and_settings`).

| Field or group | What a caller could do with it | What defends it | Third run |
|---|---|---|---|
| `remoteControl` (tunnel address, password, enrollment token) | Point the Admiral's tunnel at another relay, learn its secrets | `ChangeSignIn`: a person with an elevation; secrets masked on read, a masked value keeps the stored one | Holds (F-13, `Services.PersonOnly` `settings_sent_back`) |
| `permissions` (turn and mission default policy, owner approval, prompt park) | `Bypass` for every run, so commands on hosts run without asking | `StandingCommandRule`: a person; an elevation from the CLI and the TUI | Holds; no elevation from the dashboard (O-36) |
| `verification` | Lower the detection rate a reviewer must reach | `SetDetectionRate`: a person | Fixed (F-84) |
| `selfVesselId`, with `POST /api/v1/server/rebuild` | Build and run code on the Admiral host as the Admiral | `RunHostCommand` for the rebuild, `StoreHostCommand` for the vessel; `audit.command` `ServerRebuild` | Fixed (F-85) |
| `blackBox.storage`, `blackBox.summaryEndpointId` | Send the diffs and output of every tenant's failed work to an address of one's choice | `ChangeRecordDestination`: a person with an elevation | Fixed (F-86); the endpoint of one tenant serves only that tenant (F-88) |
| The rest of `blackBox` (capture timeout, retention, sweeper, insight interval) | Keep evidence for less time | The role | Holds |
| `runtimeLogins.managedRoot`, `runtimeLogins.launch` | Stop stripping the host's API keys from captains under a login, or move a login's key into another variable | `ChangeRecordDestination` | Fixed (F-86) |
| The rest of `runtimeLogins` (verify and renewal intervals, the Admiral opening a sign-in terminal, Antigravity versions) | Start the vendor's own sign-in program on the Admiral host | The role; the programs are fixed | Holds |
| `weathertop.enabled`, `weathertop.baseUrl` | Stop cost budgets counting usage that reports no cost; make the Admiral send a GET to any address | `ChangeBudget`: a person | Fixed for budgets (F-87); the address is not checked by `OutboundAddressPolicy` (O-36) |
| `push` | The Expo token | Masked on read, kept when sent back; the address is fixed (`exp.host`) | Holds |
| `outputRepairNormalizerCaptainId` | Send every tenant's stage output to one captain | Same tenant only (`OutputRepairService`) | Fixed (F-88) |
| `retention`, `dataRetentionDays`, `requestHistoryRetentionDays` | Shorten the record of what agents and people did | The role; a server admin may delete `audit.*` events anyway | O-36 |
| `import` | Widen the folders tenant admins may browse and import | The role | O-36, with O-07 |
| `requireHarborForLaunch` | Run captains on the Admiral host | The role; hosted mode refuses that host (`HostedModePolicy`) | O-36 |
| `landingMode`, `blockDependentsOfFailedStages`, merge queue numbers, recovery counts, tier-ups, Judge rework rounds, slice caps, stage timeouts and budgets | Change the default landing and the retry budgets | Range checks before anything is applied; the review gate and `CommitSecretCheck` hold in every landing mode; loop limits are guard settings (`ChangeGuards`) | Holds |
| `usageSelection` (also the MCP tool), `concurrency`, `maxCaptains`, heartbeat and stall, `admiralPort`, `mcpPort`, `executives`, `conversations`, `usageCapture`, `routingData`, `repositoryHealth`, `fleetActions`, `storage`, prompt variant numbers, `stageInstructionsByReference` | Choose captains differently, slow or stop the server, move its listeners at the next restart, run the vendors' fixed usage programs | The role; bounds on every number and list (`CollectionBounds`) | Holds (a harness token changes captain selection: O-36) |

Should more be a person's? Every field is a server admin's already. After this run the fields that reach a secret, a
command, an address or a guard are a person's (`remoteControl`, `permissions`, `verification`, `selfVesselId`, the black box
destination, the login variables, the Weathertop prices), those that reach a secret or a command with an elevation. The
rest (O-36) are left with the role on purpose.

#### Added since the second run

| Case | What defends it | Where | Proof | Third run |
|------|-----------------|-------|-------|-----------|
| Reorganizing into the company structure | `TenantAdmin`; the act `AdoptCompanyStructure` when the call changes something (a dry run does not); checked again before an approval is stored; a freeze stops it; tenant from the caller | `CompanyReorganizationService`, `PersonOnlyActs`, `PersonProof` | `Services.CompanyReorganization` (`persons_only`), `E2E.CompanyStructure` (`deny`) | Holds |
| Diagnostics of the agent CLIs on Harbors | Reads what each Harbor reported; runs no command on a Harbor; names a Harbor and its paths only to its owner, a tenant admin or a server admin | `RuntimeHostCheck` | `Services.RuntimeHostCheck` (`other_peoples_harbors`) | Holds |
| The Harbor probe (hardened) | Only the Harbor's owner or a server admin, only a listed version or status command, word for word, at most 60 seconds | `AuthorityDecisionTable` (`OnForeignHarbor`), `HarborProbeCommands` | `Services.AuthorityDecisionTable` (`harbor_probe_owner_or_server_admin`), `Models.HarborProbeRequest` (`only_listed_commands_run`, `timeout_is_bounded`) | Holds |
| The factory reset (hardened) | `AdminOnly`, `RestoreBackup` with an elevation, refused on PostgreSQL and while a captain works | `FactoryResetService` | `Database.FactoryReset` (`reset_or_refuse_by_provider`, `refused_while_a_captain_works`) | Holds |
| Completing a mission that a person merged by hand, with a target branch | `TenantAdmin`; a safe branch name (no leading `-`, `..`, `refs/`, `armada/`); holds, the review gate and the merge queue checked; nothing is pushed, only checked on origin | `GitRevisionNames`, `HeldLandingTree` | `E2E.CompleteLandingEvidence` (`rest_explicit_review_gate_preserved`, `mcp_explicit_review_gate_preserved`) | Holds |
| Landing mode of a vessel or voyage, and parked work | `TenantAdmin`, tenant and owner scope, an event for each change; `LocalMerge` needs paths a hosted tenant cannot set; parked work lands only on an explicit Land | `VesselRoutes`, `VoyageRoutes`, `HostedModePolicy`, `StageCompletionHandler` | `Client.Contract.LandingMode`, `Services.LostLandingRecovery` | Holds |
| Moving a waiting reply to another captain | Only the conversation's owner; the captain must be one the caller can see, active and able to hold approvals | `ConversationService` | `E2E.OfficeQueue` (`waiting_reply_move_refusals`) | Holds for people of a tenant; a server admin in hosted mode can pick another tenant's captain (O-35) |
| Dismissing named failures (tasks, merges, landings, missions, deployments) | Writes only the caller's own dismissals; the entity is not changed | `InboxAnswers` | `E2E.Escalations`, `Services.InboxKinds` | Holds |
| A mission reading the files handed to it (`get_artifact`), a Release stage calling `check_published` | Tenant scope first, then only the run's own mission, its attachments, lineage, findings and reports; a duty opens a tool only to its stage | `ArtifactService`, `McpRunScope`, `DutyCatalog` | `Services.RunTokens` (`reads_what_it_is_told_to`) | Holds |
| Commands on Windows reach `cmd.exe` and PowerShell as written | Only command text that is a shell command by design (stored and chosen commands, held by O-26); path and variable probes refuse quotes and shell characters | `WindowsCommandPrompt`, `LocalHostCommandExecutor` | `Services.LocalHostCommandExecutor` (`shell_command_keeps_its_quotes`) | Holds |
| Standing orders set from a conversation, team feed threads, two tenants with their own Slack app and Teams bot | The conversation comes from the run token only, for an employee's own order; a feed post uses the review's tenant; Slack text is escaped, so a title cannot write `<!channel>`; inbound goes to its tenant only | `WakeConversation`, `ChatFeedHandler`, `SlackText`, `ChatLinkService` | `Services.ChatTenants` (`inbound_goes_to_its_tenant`, `nothing_of_the_other`) | Holds. Not checked: whether a recurring wake in a person's conversation checks again that the person is active and still holds their role |
| A release choosing its employees | A filter that names a tenant is always limited to it | `ScopedEnumerationFilter` | `Database.ScopedPaging` (`employees_page_with_viewer_scope`) | Holds (this change closed an earlier cross-tenant read) |
| Waiting for a Harbor that reconnects on an interactive launch | Candidates by tenant and owner; at most 30 seconds, no lock held | `CaptainLaunchRouter`, `HarborLaunchObstacle` | `Services.HarborInteractiveLaunch` | Holds; the reason names other people's Harbors (O-34) |
| Battery pack commands, leased secret programs, standing approvals | Stored commands (O-26); a standing approval asks the same checks as a manual one and never covers relayed proposals, a freeze or a held account | `HostCommandRule`, `StoredCommands`, `StandingApprovalService` | `E2E.StoredCommands` (`battery_pack`, `secret_lease`), `E2E.StandingApprovals` | Holds |
| `armada wake cancel` | Asks before it cancels, `--yes` for scripts | `HelmConfirmation` | `Services.HelmConfirmation` | Holds |
| The Harbor token | A new name for the Harbor credential on every surface; its kind, scope and checks are unchanged | `CredentialSurface` | `E2E.HarnessTokens`, `E2E.Authentication` | Holds |
| Text an employee wrote, drawn as markdown in the mission flow dialogs, and the diff, log and record viewers | Markdown with no raw HTML, images of untrusted text shown as their address and never loaded; the diff is escaped before it becomes HTML | `Markdown` (`untrusted`), `DiffViewer` | `MissionFlowView.test.tsx` (rendering, not an attack) | Holds |
| Rebuilding the Admiral | See F-85 | `PersonOnlyActs` (`RunHostCommand`), `CommandAudit` | `E2E.HostCommands` (`server_rebuild_and_settings`) | Fixed here (F-85) |

Not checked by the third run: anything at runtime beyond the suites named, the recurring wake noted above, the
dependencies (the build warns of advisory GHSA-r5w3-c3gf-w53h in YamlDotNet 16.3.0; whether Armada reaches the affected
code was not checked), the dashboard, mobile and VS Code clients beyond the markdown above, and real Slack and Teams.

## Running agents safely

Captains are AI coding agents that run as CLI processes on the Admiral host (or on a Harbor) with the operating
system permissions of the account that runs Armada. By default each mission launches its runtime with its
auto-approve or permission-bypass flag (the `Bypass` CLI tool permission policy, `Permissions.MissionDefaultPolicy`)
so missions can run unattended; conversation turns default to `ApproveInArmada`. The policy is resolved per launch from the
conversation, the employee, the captain, command rules that deny every tool,
and the server defaults ([CAPTAINS.md](CAPTAINS.md#cli-tool-permissions)):

| Runtime | `Bypass` (default for missions) | `Refuse` |
|---------|--------------|--------------------------|
| Claude Code | `--dangerously-skip-permissions` | `--permission-mode acceptEdits --allowedTools mcp__armada` (file edits allowed; Armada's MCP tools allowed because Armada authorizes each call; shell and other tools need allow rules in the project's Claude Code settings and are refused, not prompted, in print mode) |
| Codex | `--sandbox workspace-write` (the `full-auto` approval mode; `codex exec` never prompts) or `--dangerously-bypass-approvals-and-sandbox` (on Windows, or with the `dangerous` approval mode) | `--sandbox workspace-write` (no approval bypass; writes confined to the workspace) |
| Gemini | `--approval-mode yolo` | `--approval-mode auto_edit` |
| Cursor | `--force` | no `--force` |
| OpenCode | `--auto` | no `--auto` |
| pi | pi's default (no prompts, all tools) | `--exclude-tools bash,powershell` (shell refused, including the Windows `powershell` tool; file and MCP tools stay) |
| Mux | `--yolo` | `--approval-policy deny` (the captain's own Mux approval policy cannot loosen it) |
| ApiEndpoint | no CLI flags; the built-in `run_process` tool runs commands in-process | `run_process` refuses every call (the file tools still run) |

`ApproveInArmada` is the `Refuse` launch plus a way to ask: Claude Code gets `--permission-prompt-tool
mcp__armada__cli_permission_prompt`, so a tool that would be refused waits for a person's decision instead.
Mux 1.5.0 or later gets `--approval-policy ask --permission-prompt-tool armada.cli_permission_prompt` with
`--sandbox workspace-write`: file edits inside the worktree run (like Claude Code's `acceptEdits`), edits outside it are
refused, and other mutating tools wait for a decision; a prompt error, timeout, or unreadable answer denies the call.
ApiEndpoint captains ask the same way for each `run_process` call, in-process.
pi gets `--extension <bin>/Pi/armada-permission-gate.ts` instead of the `Refuse` exclusion: the extension's `tool_call` hook
asks `cli_permission_prompt` before `bash`, `powershell`, or any tool that is not a file tool or an Armada MCP tool runs,
and blocks the call when Armada denies it, cannot be reached, or does not answer in time (it fails closed).
A Harbor that advertises the `cli-permission-prompt` capability sets up the same flags for Claude Code, Mux and pi on its
host, against the scoped MCP server bound to the launch's token. Every other runtime (and Mux before 1.5.0), and every
launch on a Harbor without that capability, runs `ApproveInArmada` as `Refuse`.

Under `Bypass`, a captain can run any command the Armada account can run: read files outside the dock,
use credentials in the environment, and reach the network. Treat every mission prompt, repository, and Ask
message as able to trigger that.

Recommendations:

1. Run Armada under a dedicated, unprivileged OS account (or in the container), not your daily account, and give it
   only the repository and cloud credentials the missions need.
2. Use `Refuse` or `ApproveInArmada` for captains whose missions do not need unattended shell access. Set the
   captain's CLI tool permission policy on the captain page, with `PUT /api/v1/captains/{id}/cli-permission-policy`, or
   with MCP `set_captain_cli_permission_policy`, or set it on the employee, which wins over the captain. A `Deny` rule
   for `*` on a vessel refuses commands there whatever the policy. To change every mission
   at once, set `Permissions.MissionDefaultPolicy`. Without `Bypass`, unattended missions that need shell commands
   stop and wait for an answer (`ApproveInArmada`) or fail (`Refuse`) unless a rule or the runtime's
   own configuration allows those commands. Harbor launches apply the same resolved setting.
   Turns never bypass unless an admin sets the conversation or the executive to `Bypass`, or sets
   `Permissions.TurnDefaultPolicy` to it: any authenticated user can start a turn, and Ask's proposal gate covers
   Armada's MCP tools, not the CLI's own shell. Leave that default at `ApproveInArmada` unless every account that can use
   Ask is trusted with a shell on the Admiral host.
3. Prefer Harbors on separate machines or VMs for untrusted repositories, and turn `RequireHarborForLaunch` on (default
   off) when captains must never run on the Admiral host.
4. Keep the Admiral on localhost unless you need remote access; when you expose it, put TLS in front of it and give
   each program its own token. Keep the master key apart from the database and its backups
   ([OPERATIONS.md](OPERATIONS.md#the-master-key-and-token-reveals)).
5. Review `audit.command` events (`enumerate` with entityType `events`, or the Events page) for commands run
   through workspace exec, fleet actions, check runs, Harbor probes, and merge queue tests. Commands a captain runs
   inside its own CLI session are visible in the mission log, not as audit events; under `ApproveInArmada` each one
   that needed permission is also a CLI permission request (who decided, when, by which rule).

### CLI tool permission risks

- **`Bypass` is a shell as the Admiral's user.** A captain with its bypass flag can run any command the Armada (or
  Harbor) account can, read anything that account can read, and reach the network. It is the default for missions
  (`Permissions.MissionDefaultPolicy` = `Bypass`) because a prompting default would hold every fleet's missions
  on approvals. Installs that do not need unattended shell access should set the mission default to `Refuse` or
  `ApproveInArmada`. Only admins can choose `Bypass` for a captain or a thread.
- **Owner approval.** With `Permissions.AllowOwnerApproval` on, the owner of a mission or conversation (a regular user)
  can allow the shell commands their own captain asks for, on the Admiral host (or Harbor), as the Armada account. That
  is equivalent to giving that user a shell there, scoped only by the requests their captain raises. Leave it off
  unless every user is trusted with that; admins can decide in any case.
- **Allow rules that are too broad.** An allow rule decides without a person. A bare `Bash` (or `Bash(*)`) allow rule
  is `Bypass` for shell commands, and `WebFetch` without a domain allows every URL. Bash prefix rules are matched per
  subcommand: a compound command (`&&`, `||`, `;`, `|`, `&`, newlines) is allowed only when every subcommand matches,
  and command or process substitution (`$(...)`, backticks, `<(...)`) is never allowed by a `Bash(...)` rule. A prefix
  can still cover more than it looks like: `Bash(git:*)` includes `git -c core.pager=... log` and `git config alias...`,
  `Bash(npm run *)` runs whatever the repository's `package.json` says, and interpreters (`Bash(python:*)`,
  `Bash(sh:*)`, `Bash(bash -c:*)`), `find -exec`, `xargs`, and environment-variable expansion are not inspected.
  Prefer narrow rules (`Bash(npm test:*)`), `Captain` or `Vessel` scope over `Global`, and deny rules for dangerous
  commands (deny rules win). "Allow and remember" pre-fills the request's suggested rule (the first program and
  subcommand as a prefix); review it before saving.
- **`Permissions.TurnDefaultPolicy` = `Bypass`.** A captain's `Bypass` then applies to turns,
  which any authenticated user of the tenant can start: every such user effectively gets that captain's shell.
- **Rules are not a sandbox.** Rules and approvals apply only to tool calls the CLI asks permission for. File edits in
  the working directory are accepted without asking (`acceptEdits`), and Claude Code's own allow rules in the project's
  settings still apply.
- **ApiEndpoint captains are only partly governed.** The policy covers their `run_process` tool; their in-process file
  tools (read, write, edit, delete) are not governed by any policy and work wherever the Admiral account can write.
  Their `run_process` requests are matched like Bash commands (`run_process(git status:*)`; a shell command line is
  split and every part must be allowed; an `args` vector is one command run without a shell), and "Allow and remember"
  suggests a rule for that command, never the bare tool. A bare `run_process` rule (or `run_process(*)`) still allows
  every command that captain runs; the TUI rule dialog warns before remembering one, and such a rule should be scoped to
  the captain.
- **Abandoned prompts.** A prompt call the captain cancels (`notifications/cancelled`) resolves its request as
  `Cancelled` at once, and pending requests are cancelled when the turn or mission ends, so an approver cannot allow a
  call nobody is waiting for. A connection that drops silently keeps the request pending until the turn or mission ends
  or the prompt timeout passes; deciding it then has no effect on any running tool.
- **Retention.** Decided, expired, and cancelled requests (redacted inputs) are deleted after
  `Retention.CliPermissionRequestRetentionDays` (default 90; 0 keeps them, for example for audits), and with their Ask
  thread.
- **Inputs at rest.** Request inputs are redacted before they are stored and the original input is never persisted,
  but redaction is pattern-based: a secret that does not look like one can still appear in `InputText` or
  `SummaryText`, visible to the request's approvers and owner.

## REST routes

365 of the 890 declarations of `RouteAuthorizationRegistry`: the ones reviewed one by one before 2.0.0 that still exist.
The requirement and level of each row match the registry of 2.0.0. The routes that 2.0.0 added are not listed here; read them
in the registry. Columns: requirement (`Resource:Operation`), permission level, tenant scoping (how the handler limits data to the
caller), input (how the request is parsed; every typed body is deserialized into a model, unknown fields ignored), and
the findings that apply. "caller tenant/user (handler)" means the handler or the service it calls reads and writes
only within the caller's tenant (tenant admins) or the caller's own records (regular users); global admins see all.

| Method | Route | Registrar | Requirement | Level | Tenant scoping | Input | Findings |
|--------|-------|-----------|-------------|-------|----------------|-------|----------|
| GET | `/openapi.json` | Documentation | ApiDocumentation:Read | None (public) | none | path | - |
| GET | `/swagger` | Documentation | ApiDocumentation:Read | None (public) | none | path | - |
| PUT | `/api/v1/account/password` | AuthRoutes | User:Update | Authenticated | caller tenant/user (handler) | typed JSON body | F-07 Fixed |
| POST | `/api/v1/captains/{id}/chat` | ConversationRoutes | Captain:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | O-02 (captain setting; TenantAdmin) |
| POST | `/api/v1/conversations/enumerate` | ConversationRoutes | Conversation:Read | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations` | ConversationRoutes | Conversation:Create | Authenticated | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/conversations/{id}` | ConversationRoutes | Conversation:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/conversations/{id}` | ConversationRoutes | Conversation:Update | Authenticated | caller tenant/user (handler) | no body / path | - |
| DELETE | `/api/v1/conversations/{id}` | ConversationRoutes | Conversation:Delete | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/conversations/{id}/messages/enumerate` | ConversationRoutes | Conversation:Read | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations/{id}/messages` | ConversationRoutes | Conversation:Execute | Authenticated | caller tenant/user (handler) | no body / path | F-27 Fixed |
| POST | `/api/v1/conversations/{id}/cancel` | ConversationRoutes | Conversation:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations/{id}/summarize` | ConversationRoutes | Conversation:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations/{id}/read` | ConversationRoutes | Conversation:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations/{id}/actions` | ConversationRoutes | Conversation:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/approve` | ConversationRoutes | Conversation:Execute | Authenticated | `ProposalRules`: the approver set, a role that covers the act, never a run (handler) | typed JSON body | - |
| POST | `/api/v1/conversations/{id}/proposals/{pid}/deny` | ConversationRoutes | Conversation:Execute | Authenticated | `ProposalRules`: the approver set, and never a run (handler) | typed JSON body | - |
| GET | `/api/v1/conversations/{id}/work/{workId}` | ConversationRoutes | Conversation:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/conversations/actions` | ConversationRoutes | Conversation:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/cli-permissions/requests/enumerate` | CliPermissionRoutes | CliPermission:Read | Authenticated | `CliPermissionAccess`: global admin all, tenant admin own tenant, user own threads and missions (handler) | typed JSON body | - |
| GET | `/api/v1/cli-permissions/requests/{id}` | CliPermissionRoutes | CliPermission:Read | Authenticated | `CliPermissionAccess` (404 when not visible) | path | - |
| POST | `/api/v1/cli-permissions/requests/{id}/decide` | CliPermissionRoutes | CliPermission:Execute | Authenticated | `CliPermissionAccess`: admins of the request's tenant, owner only with `Permissions.AllowOwnerApproval`; remember admins only (handler) | typed JSON body | - |
| POST | `/api/v1/cli-permissions/rules/enumerate` | CliPermissionRoutes | CliPermission:Read | Authenticated | caller tenant plus all-tenant rules (handler) | typed JSON body | - |
| POST | `/api/v1/cli-permissions/rules` | CliPermissionRoutes | CliPermission:Create | TenantAdmin | tenant admin own tenant; global admin any or all tenants (handler) | typed JSON body | - |
| GET | `/api/v1/cli-permissions/rules/{id}` | CliPermissionRoutes | CliPermission:Read | Authenticated | caller tenant plus all-tenant rules (handler) | path | - |
| PUT | `/api/v1/cli-permissions/rules/{id}` | CliPermissionRoutes | CliPermission:Update | TenantAdmin | rule's tenant; all-tenant rules global admin only (handler) | typed JSON body | - |
| DELETE | `/api/v1/cli-permissions/rules/{id}` | CliPermissionRoutes | CliPermission:Delete | TenantAdmin | rule's tenant; all-tenant rules global admin only (handler) | path | - |
| POST | `/api/v1/push/devices` | PushRoutes | PushDevice:Create | Authenticated | caller's own user and tenant from the credential; captain sessions refused (handler) | typed JSON body | - |
| POST | `/api/v1/push/devices/enumerate` | PushRoutes | PushDevice:Read | Authenticated | `PushDeviceAccess`: own devices; tenant admin a user of own tenant; global admin any (handler) | typed JSON body | - |
| PUT | `/api/v1/push/devices/{id}` | PushRoutes | PushDevice:Update | Authenticated | `PushDeviceAccess`: owner, tenant admins of the device's tenant, global admins (404 otherwise) | typed JSON body | - |
| DELETE | `/api/v1/push/devices/{id}` | PushRoutes | PushDevice:Delete | Authenticated | `PushDeviceAccess` (404 otherwise) | path | - |
| POST | `/api/v1/push/devices/{id}/test` | PushRoutes | PushDevice:Execute | Authenticated | `PushDeviceAccess` (404 otherwise) | path | - |
| POST | `/api/v1/authenticate` | AuthRoutes | Session:Execute | None (public) | none | typed JSON body | F-08, F-26 Fixed |
| GET | `/api/v1/whoami` | AuthRoutes | Session:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/tenants/lookup` | AuthRoutes | Session:Read | None (public) | none | typed JSON body | F-26 Fixed (rate limited) |
| POST | `/api/v1/onboarding` | AuthRoutes | User:Execute | None (public) | none | typed JSON body | F-10, F-26 Fixed |
| GET | `/api/v1/backup` | BackupRoutes | Backup:Admin | AdminOnly | server-wide (admin) | path | O-12 Open |
| POST | `/api/v1/restore` | BackupRoutes | Backup:Admin | AdminOnly | server-wide (admin) | no body / path | O-12 Open |
| GET | `/api/v1/captains` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/captains/enumerate` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/captains` | CaptainRoutes | Captain:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/captains/{id}` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/captains/{id}/tools` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/captains/{id}/tools/enumerate` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/captains/{id}` | CaptainRoutes | Captain:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/captains/{id}/cli-permission-policy` | CliPermissionRoutes | Captain:Update | TenantAdmin | captain's tenant (handler) | typed JSON body | - |
| POST | `/api/v1/captains/{id}/unquarantine` | CaptainRoutes | Captain:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/captains/{id}/stop` | CaptainRoutes | Captain:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/captains/{id}/log` | CaptainRoutes | Captain:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| DELETE | `/api/v1/captains/{id}` | CaptainRoutes | Captain:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/captains/delete/multiple` | CaptainRoutes | Captain:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/check-runs` | CheckRunRoutes | CheckRun:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/check-runs/enumerate` | CheckRunRoutes | CheckRun:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/check-runs` | CheckRunRoutes | CheckRun:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-04 Fixed |
| POST | `/api/v1/check-runs/import` | CheckRunRoutes | CheckRun:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-04 Fixed |
| POST | `/api/v1/check-runs/sync/github-actions` | CheckRunRoutes | CheckRun:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-04 Fixed |
| GET | `/api/v1/check-runs/{id}` | CheckRunRoutes | CheckRun:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/check-runs/{id}/retry` | CheckRunRoutes | CheckRun:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | F-04 Fixed |
| DELETE | `/api/v1/check-runs/{id}` | CheckRunRoutes | CheckRun:Delete | TenantAdmin | caller tenant/user (handler) | path + query | F-04 Fixed |
| GET | `/api/v1/deployments` | DeploymentRoutes | Deployment:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/deployments/enumerate` | DeploymentRoutes | Deployment:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/deployments` | DeploymentRoutes | Deployment:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | O-09 Open |
| GET | `/api/v1/deployments/{id}` | DeploymentRoutes | Deployment:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/deployments/{id}` | DeploymentRoutes | Deployment:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/deployments/{id}/approve` | DeploymentRoutes | Deployment:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/deployments/{id}/deny` | DeploymentRoutes | Deployment:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/deployments/{id}/verify` | DeploymentRoutes | Deployment:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/deployments/{id}/rollback` | DeploymentRoutes | Deployment:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| DELETE | `/api/v1/deployments/{id}` | DeploymentRoutes | Deployment:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/docks` | DockRoutes | Dock:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/docks/enumerate` | DockRoutes | Dock:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/docks/{id}` | DockRoutes | Dock:Read | Authenticated | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/docks/{id}` | DockRoutes | Dock:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/docks/{id}/purge` | DockRoutes | Dock:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/docks/{id}/repair` | DockRoutes | Dock:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/docks/{id}/unstick` | DockRoutes | Dock:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/docks/delete/multiple` | DockRoutes | Dock:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/environments` | EnvironmentRoutes | Environment:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/environments/enumerate` | EnvironmentRoutes | Environment:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/environments` | EnvironmentRoutes | Environment:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/environments/{id}` | EnvironmentRoutes | Environment:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/environments/{id}` | EnvironmentRoutes | Environment:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/environments/{id}` | EnvironmentRoutes | Environment:Delete | TenantAdmin | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/events` | EventRoutes | Event:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/events/enumerate` | EventRoutes | Event:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/events/{id}` | EventRoutes | Event:Read | Authenticated | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/events/{id}` | EventRoutes | Event:Delete | TenantAdmin | caller tenant/user (handler) | path | F-16 Fixed |
| POST | `/api/v1/events/delete/multiple` | EventRoutes | Event:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-16 Fixed |
| POST | `/api/v1/fleet-actions/enumerate` | FleetActionRoutes | FleetAction:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/fleet-actions` | FleetActionRoutes | FleetAction:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/fleet-actions/run` | FleetActionRoutes | FleetAction:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-16, O-08 Fixed / Open |
| GET | `/api/v1/fleet-actions/{id}` | FleetActionRoutes | FleetAction:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/fleet-actions/{id}` | FleetActionRoutes | FleetAction:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/fleet-actions/{id}` | FleetActionRoutes | FleetAction:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/fleet-actions/{id}/run` | FleetActionRoutes | FleetAction:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-16, O-08 Fixed / Open |
| POST | `/api/v1/fleet-action-runs/enumerate` | FleetActionRoutes | FleetActionRun:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/fleet-action-runs/{id}` | FleetActionRoutes | FleetActionRun:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/fleet-action-runs/{id}/targets/enumerate` | FleetActionRoutes | FleetActionRun:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/fleet-action-runs/{id}/targets/{targetId}` | FleetActionRoutes | FleetActionRun:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/fleet-action-runs/{id}/cancel` | FleetActionRoutes | FleetActionRun:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/fleets` | FleetRoutes | Fleet:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/fleets/enumerate` | FleetRoutes | Fleet:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/fleets` | FleetRoutes | Fleet:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/fleets/{id}` | FleetRoutes | Fleet:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/fleets/{id}` | FleetRoutes | Fleet:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/fleets/{id}` | FleetRoutes | Fleet:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/fleets/delete/multiple` | FleetRoutes | Fleet:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/harbors/enumerate` | HarborRoutes | Harbor:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/harbors` | HarborRoutes | Harbor:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/harbors/{id}` | HarborRoutes | Harbor:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/harbors/{id}` | HarborRoutes | Harbor:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/harbors/{id}` | HarborRoutes | Harbor:Delete | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/harbors/{id}/enable` | HarborRoutes | Harbor:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/harbors/{id}/disable` | HarborRoutes | Harbor:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/harbors/{id}/probe` | HarborRoutes | Harbor:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-06 Fixed |
| GET | `/api/v1/history` | HistoryRoutes | History:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/history/enumerate` | HistoryRoutes | History:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/inbox/enumerate` | InboxRoutes | Inbox:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/inbox/{id}` | InboxRoutes | Inbox:Read | Authenticated | the kind's own scope; proposals by `ProposalRules` (404 when not the caller's) | path | - |
| POST | `/api/v1/inbox/{id}/answer` | InboxRoutes | Inbox:Execute | Authenticated | `InboxAnswers`: the tool of the kind runs as the caller behind the authority gate; approvals are person-only, `approve_and_allow` needs an elevation and `Confirm`, an undeclared option is refused | typed JSON body | - |
| POST | `/api/v1/inbox/{id}/snooze` | InboxRoutes | Inbox:Update | Authenticated | the caller's own inbox only | typed JSON body | - |
| GET | `/api/v1/incidents` | IncidentRoutes | Incident:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/incidents/enumerate` | IncidentRoutes | Incident:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/incidents/{id}` | IncidentRoutes | Incident:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/incidents` | IncidentRoutes | Incident:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/incidents/{id}` | IncidentRoutes | Incident:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/incidents/{id}` | IncidentRoutes | Incident:Delete | TenantAdmin | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/jobs` | JobRoutes | Job:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/jobs/enumerate` | JobRoutes | Job:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/jobs/{id}` | JobRoutes | Job:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/jobs/{id}/cancel` | JobRoutes | Job:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/memories` | MemoryRoutes | Memory:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/memories` | MemoryRoutes | Memory:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/memories/{id}` | MemoryRoutes | Memory:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/memories/{id}` | MemoryRoutes | Memory:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/memories/{id}` | MemoryRoutes | Memory:Delete | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/merge-queue` | MergeQueueRoutes | MergeQueue:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/merge-queue/enumerate` | MergeQueueRoutes | MergeQueue:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/merge-queue` | MergeQueueRoutes | MergeQueue:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/merge-queue/{id}` | MergeQueueRoutes | MergeQueue:Read | Authenticated | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/merge-queue/{id}` | MergeQueueRoutes | MergeQueue:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/merge-queue/{id}/process` | MergeQueueRoutes | MergeQueue:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | F-16 Fixed |
| POST | `/api/v1/merge-queue/process` | MergeQueueRoutes | MergeQueue:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | F-16 Fixed |
| DELETE | `/api/v1/merge-queue/{id}/purge` | MergeQueueRoutes | MergeQueue:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/merge-queue/purge` | MergeQueueRoutes | MergeQueue:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/missions` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/missions/enumerate` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/missions/summaries` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/missions/summaries/enumerate` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/missions/history` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/missions` | MissionRoutes | Mission:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/missions/{id}` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/missions/{id}/github/pull-request` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/missions/{id}/landing-preview` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/missions/{id}/evaluate-autoland` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/missions/{id}` | MissionRoutes | Mission:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/missions/{id}/status` | MissionRoutes | Mission:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/missions/{id}/review/approve` | MissionRoutes | Mission:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/missions/{id}/review/deny` | MissionRoutes | Mission:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/missions/{id}` | MissionRoutes | Mission:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/missions/{id}/purge` | MissionRoutes | Mission:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/missions/delete/multiple` | MissionRoutes | Mission:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/missions/{id}/restart` | MissionRoutes | Mission:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/missions/{id}/retry-landing` | MissionRoutes | Mission:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/missions/{id}/diff` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/missions/{id}/log` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/missions/{id}/instructions` | MissionRoutes | Mission:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/model-endpoints/enumerate` | ModelEndpointRoutes | ModelEndpoint:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/model-endpoints` | ModelEndpointRoutes | ModelEndpoint:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/model-endpoints/{id}` | ModelEndpointRoutes | ModelEndpoint:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/model-endpoints/{id}` | ModelEndpointRoutes | ModelEndpoint:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/model-endpoints/{id}` | ModelEndpointRoutes | ModelEndpoint:Delete | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/model-endpoints/{id}/validate` | ModelEndpointRoutes | ModelEndpoint:Read | Authenticated | caller tenant/user (handler) | no body / path | - |
| POST | `/api/v1/model-endpoints/health-check` | ModelEndpointRoutes | ModelEndpoint:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/objectives` | ObjectiveRoutes | Objective:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/objectives/enumerate` | ObjectiveRoutes | Objective:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/objectives/reorder` | ObjectiveRoutes | Objective:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/objectives/{id}` | ObjectiveRoutes | Objective:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/objectives` | ObjectiveRoutes | Objective:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/objectives/import/github` | ObjectiveRoutes | Objective:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/objectives/{id}` | ObjectiveRoutes | Objective:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/objectives/{id}` | ObjectiveRoutes | Objective:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/freezes` | FreezeRoutes | Freeze:Create | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| POST | `/api/v1/freezes/preview` | FreezeRoutes | Freeze:Read | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| POST | `/api/v1/freezes/enumerate` | FreezeRoutes | Freeze:Read | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| GET | `/api/v1/freezes/{id}` | FreezeRoutes | Freeze:Read | Authenticated | caller tenant; the service decides who (handler) | path | - |
| POST | `/api/v1/freezes/{id}/release` | FreezeRoutes | Freeze:Update | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| POST | `/api/v1/budgets` | BudgetRoutes | Budget:Create | Authenticated | caller tenant; person only; the service decides who (handler) | typed JSON body | - |
| POST | `/api/v1/budgets/enumerate` | BudgetRoutes | Budget:Read | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| GET | `/api/v1/budgets/{id}` | BudgetRoutes | Budget:Read | Authenticated | caller tenant; the service decides who (handler) | path | - |
| DELETE | `/api/v1/budgets/{id}` | BudgetRoutes | Budget:Delete | Authenticated | caller tenant; person only; the service decides who (handler) | path | - |
| POST | `/api/v1/lineages/enumerate` | LineageRoutes | Lineage:Read | Authenticated | caller tenant; the service decides who (handler) | typed JSON body | - |
| GET | `/api/v1/lineages/{id}` | LineageRoutes | Lineage:Read | Authenticated | caller tenant; the service decides who (handler) | path | - |
| GET | `/api/v1/lineages/{id}/retrospective` | LineageRoutes | Lineage:Read | Authenticated | caller tenant; the service decides who (handler) | path | - |
| POST | `/api/v1/lineages/{id}/close` | LineageRoutes | Lineage:Update | Authenticated | caller tenant; the service decides who (handler) | path | - |
| POST | `/api/v1/employees` | EmployeeRoutes | Employee:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/employees/enumerate` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/employees/by-name/{name}` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/employees/{id}` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/employees/{id}` | EmployeeRoutes | Employee:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/employees/{id}` | EmployeeRoutes | Employee:Delete | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/employees/{id}/duties` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/employees/{id}/track-record` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/employees/{id}/revisions/enumerate` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/employees/{id}/revisions/{number}` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/employees/{id}/revisions/{number}/rollback` | EmployeeRoutes | Employee:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/organization/tree` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | query | - |
| GET | `/api/v1/organization/tree/{id}` | EmployeeRoutes | Employee:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/audit/agents/enumerate` | AgentAuditRoutes | AgentAct:Read | Authenticated | tenant admin: tenant; person: acts done for them; employee: its team (service) | body + query | - |
| GET | `/api/v1/audit/agents/{id}` | AgentAuditRoutes | AgentAct:Read | Authenticated | same (service) | path | - |
| GET | `/api/v1/audit/agents/export` | AgentAuditRoutes | AgentAct:Read | Authenticated | same (service); at most 50,000 rows | query | - |
| GET | `/api/v1/pipelines` | PipelineRoutes | Pipeline:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/pipelines/enumerate` | PipelineRoutes | Pipeline:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/pipelines/{name}` | PipelineRoutes | Pipeline:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/pipelines` | PipelineRoutes | Pipeline:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/pipelines/{name}` | PipelineRoutes | Pipeline:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/pipelines/{name}` | PipelineRoutes | Pipeline:Delete | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/playbooks` | PlaybookRoutes | Playbook:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/playbooks/enumerate` | PlaybookRoutes | Playbook:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/playbooks` | PlaybookRoutes | Playbook:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/playbooks/{id}` | PlaybookRoutes | Playbook:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/playbooks/{id}` | PlaybookRoutes | Playbook:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/playbooks/{id}` | PlaybookRoutes | Playbook:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| GET | `/api/v1/project-profiles` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/project-profiles/enumerate` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/project-profiles/validate` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/project-profiles/resolve/vessels/{vesselId}` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/project-profiles/{id}/employee-preview/{employee}` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/project-profiles` | ProjectProfileRoutes | ProjectProfile:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/project-profiles/{id}` | ProjectProfileRoutes | ProjectProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| PUT | `/api/v1/project-profiles/{id}` | ProjectProfileRoutes | ProjectProfile:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/project-profiles/{id}` | ProjectProfileRoutes | ProjectProfile:Delete | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/prompt-templates` | PromptTemplateRoutes | PromptTemplate:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/prompt-templates/enumerate` | PromptTemplateRoutes | PromptTemplate:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/prompt-templates` | PromptTemplateRoutes | PromptTemplate:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/prompt-templates/{name}` | PromptTemplateRoutes | PromptTemplate:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/prompt-templates/{name}` | PromptTemplateRoutes | PromptTemplate:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/prompt-templates/{name}/reset` | PromptTemplateRoutes | PromptTemplate:Execute | Authenticated | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/releases` | ReleaseRoutes | Release:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/releases/enumerate` | ReleaseRoutes | Release:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/releases` | ReleaseRoutes | Release:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/releases/{id}` | ReleaseRoutes | Release:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/releases/{id}/github/pull-requests/enumerate` | ReleaseRoutes | Release:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/releases/{id}` | ReleaseRoutes | Release:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/releases/{id}/refresh` | ReleaseRoutes | Release:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| DELETE | `/api/v1/releases/{id}` | ReleaseRoutes | Release:Delete | TenantAdmin | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/request-history` | RequestHistoryRoutes | RequestHistory:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/request-history/enumerate` | RequestHistoryRoutes | RequestHistory:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/request-history/summary` | RequestHistoryRoutes | RequestHistory:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/request-history/{id}` | RequestHistoryRoutes | RequestHistory:Read | Authenticated | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/request-history/{id}` | RequestHistoryRoutes | RequestHistory:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/request-history/delete/multiple` | RequestHistoryRoutes | RequestHistory:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/request-history/delete/by-filter` | RequestHistoryRoutes | RequestHistory:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/runbooks` | RunbookRoutes | Runbook:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/runbooks/enumerate` | RunbookRoutes | Runbook:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/runbooks/{id}` | RunbookRoutes | Runbook:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/runbooks` | RunbookRoutes | Runbook:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/runbooks/{id}` | RunbookRoutes | Runbook:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/runbooks/{id}` | RunbookRoutes | Runbook:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| GET | `/api/v1/runbook-executions` | RunbookRoutes | RunbookExecution:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/runbook-executions/enumerate` | RunbookRoutes | RunbookExecution:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/runbook-executions/{id}` | RunbookRoutes | RunbookExecution:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/runbooks/{id}/executions` | RunbookRoutes | RunbookExecution:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| PUT | `/api/v1/runbook-executions/{id}` | RunbookRoutes | RunbookExecution:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/runbook-executions/{id}` | RunbookRoutes | RunbookExecution:Delete | TenantAdmin | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/runtimes/mux/endpoints` | RuntimeRoutes | Runtime:Read | Authenticated | server-wide | path + query | - |
| POST | `/api/v1/runtimes/mux/endpoints/enumerate` | RuntimeRoutes | Runtime:Read | Authenticated | server-wide | body + query | - |
| GET | `/api/v1/runtimes/mux/endpoints/{name}` | RuntimeRoutes | Runtime:Read | Authenticated | server-wide | path + query | - |
| GET | `/api/v1/skills` | SkillRoutes | Skill:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/skills/enumerate` | SkillRoutes | Skill:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/skills` | SkillRoutes | Skill:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/skills/{id}` | SkillRoutes | Skill:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| PUT | `/api/v1/skills/{id}` | SkillRoutes | Skill:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/skills/{id}` | SkillRoutes | Skill:Delete | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/status` | StatusRoutes | Status:Read | Authenticated | tenant | path | O-03 Closed |
| GET | `/api/v1/status/health` | StatusRoutes | Status:Read | None (public) | none | path | - |
| GET | `/api/v1/doctor` | StatusRoutes | Status:Read | Authenticated | server-wide | path | - |
| POST | `/api/v1/server/stop` | StatusRoutes | Server:Admin | AdminOnly | server-wide (admin) | no body / path | F-01 Fixed |
| POST | `/api/v1/server/restart` | StatusRoutes | Server:Admin | AdminOnly | server-wide (admin) | no body / path | F-01 Fixed |
| POST | `/api/v1/server/rebuild` | StatusRoutes | Server:Admin | AdminOnly | server-wide (admin) | typed JSON body | F-01 Fixed; F-85 Fixed |
| GET | `/api/v1/server/rebuild/status` | StatusRoutes | Server:Read | AdminOnly | server-wide (admin) | path | - |
| POST | `/api/v1/server/rollback` | StatusRoutes | Server:Admin | AdminOnly | server-wide (admin) | no body / path | F-01 Fixed |
| GET | `/api/v1/settings` | StatusRoutes | Settings:Read | AdminOnly | server-wide (admin) | path | F-13 Fixed |
| PUT | `/api/v1/settings` | StatusRoutes | Settings:Admin | AdminOnly | server-wide (admin) | typed JSON body | F-13 Fixed; F-84..F-88 Fixed ([each field](#settings-field-by-field)) |
| POST | `/api/v1/server/reset` | StatusRoutes | Server:Admin | AdminOnly | server-wide (admin) | typed JSON body | - |
| GET | `/api/v1/tenants` | TenantRoutes | Tenant:Read | AdminOnly | tenant (handler) | path + query | - |
| POST | `/api/v1/tenants/enumerate` | TenantRoutes | Tenant:Read | AdminOnly | tenant (handler) | typed JSON body | - |
| POST | `/api/v1/tenants` | TenantRoutes | Tenant:Create | AdminOnly | tenant (handler) | typed JSON body | F-37 Fixed |
| GET | `/api/v1/tenants/{id}` | TenantRoutes | Tenant:Read | Authenticated | tenant (handler) | path | - |
| PUT | `/api/v1/tenants/{id}` | TenantRoutes | Tenant:Update | AdminOnly | tenant (handler) | typed JSON body | - |
| DELETE | `/api/v1/tenants/{id}` | TenantRoutes | Tenant:Delete | AdminOnly | tenant (handler) | path | - |
| GET | `/api/v1/users` | TenantRoutes | User:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/users/enumerate` | TenantRoutes | User:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/users` | TenantRoutes | User:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/users/{id}` | TenantRoutes | User:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/users/{id}` | TenantRoutes | User:Update | Authenticated | caller tenant/user (handler) | typed JSON body | F-09, F-37 Fixed |
| DELETE | `/api/v1/users/{id}` | TenantRoutes | User:Delete | Authenticated | caller tenant/user (handler) | path | F-09 Fixed |
| GET | `/api/v1/credentials` | TenantRoutes | Credential:Read | Authenticated | caller tenant/user (handler) | path + query | F-12 Fixed |
| POST | `/api/v1/credentials/enumerate` | TenantRoutes | Credential:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/credentials` | TenantRoutes | Credential:Create | Authenticated | caller tenant/user (handler) | typed JSON body | F-09, F-12 Fixed |
| GET | `/api/v1/credentials/{id}` | TenantRoutes | Credential:Read | Authenticated | caller tenant/user (handler) | path | F-12 Fixed |
| PUT | `/api/v1/credentials/{id}` | TenantRoutes | Credential:Update | Authenticated | caller tenant/user (handler) | typed JSON body | F-09, F-12 Fixed |
| DELETE | `/api/v1/credentials/{id}` | TenantRoutes | Credential:Delete | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/token-usage/summary` | TokenUsageRoutes | TokenUsage:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/token-usage` | TokenUsageRoutes | TokenUsage:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/token-usage/enumerate` | TokenUsageRoutes | TokenUsage:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/token-usage/delete/by-filter` | TokenUsageRoutes | TokenUsage:Delete | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/vessel-health/enumerate` | VesselHealthRoutes | VesselHealth:Read | Authenticated | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/vessel-health/summary` | VesselHealthRoutes | VesselHealth:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/vessel-health/evaluate` | VesselHealthRoutes | VesselHealth:Execute | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| GET | `/api/v1/vessels/{id}/health` | VesselHealthRoutes | VesselHealth:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/vessels/{id}/health/overrides/{criterion}` | VesselHealthRoutes | VesselHealth:Update | TenantAdmin | caller tenant/user (handler) | no body / path | - |
| DELETE | `/api/v1/vessels/{id}/health/overrides/{criterion}` | VesselHealthRoutes | VesselHealth:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels/import/browse` | VesselImportRoutes | VesselImport:Read | TenantAdmin | caller tenant/user (handler) | path + query | O-07 Open |
| POST | `/api/v1/vessels/import/discover` | VesselImportRoutes | VesselImport:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | O-07 Open |
| POST | `/api/v1/vessels/import` | VesselImportRoutes | VesselImport:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/vessels/import/batches/enumerate` | VesselImportRoutes | VesselImport:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels/import/batches/{id}` | VesselImportRoutes | VesselImport:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/vessels/import/categorization/default-prompt` | VesselImportRoutes | VesselImport:Read | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/vessels/import/batches/{id}/categorize` | VesselImportRoutes | VesselImport:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` | VesselImportRoutes | VesselImport:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/vessels/enumerate` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/vessels` | VesselRoutes | Vessel:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | O-07 Open |
| GET | `/api/v1/vessels/{id}` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path | - |
| PUT | `/api/v1/vessels/{id}` | VesselRoutes | Vessel:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | O-07 Open |
| PATCH | `/api/v1/vessels/{id}/context` | VesselRoutes | Vessel:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels/{id}/git-status` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path | - |
| POST | `/api/v1/vessels/{id}/branches/enumerate` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels/{id}/history/activity` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/vessels/{id}/history/commits` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/vessels/{id}/branches/push` | VesselRoutes | Vessel:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/vessels/{id}/branches/merge` | VesselRoutes | Vessel:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/vessels/{id}/readiness` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/vessels/{id}/landing-preview` | VesselRoutes | Vessel:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/vessels/{id}/build-context` | VesselRoutes | Vessel:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/vessels/{id}` | VesselRoutes | Vessel:Delete | TenantAdmin | caller tenant/user (handler) | path | F-11 Fixed |
| POST | `/api/v1/vessels/delete/multiple` | VesselRoutes | Vessel:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-11 Fixed |
| GET | `/api/v1/voyages` | VoyageRoutes | Voyage:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/voyages/enumerate` | VoyageRoutes | Voyage:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/voyages` | VoyageRoutes | Voyage:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/voyages/{id}` | VoyageRoutes | Voyage:Read | Authenticated | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/voyages/{id}` | VoyageRoutes | Voyage:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| DELETE | `/api/v1/voyages/{id}/purge` | VoyageRoutes | Voyage:Delete | TenantAdmin | caller tenant/user (handler) | path | - |
| POST | `/api/v1/voyages/delete/multiple` | VoyageRoutes | Voyage:Delete | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/workflow-profiles` | WorkflowProfileRoutes | WorkflowProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/workflow-profiles/enumerate` | WorkflowProfileRoutes | WorkflowProfile:Read | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/workflow-profiles/validate` | WorkflowProfileRoutes | WorkflowProfile:Read | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/workflow-profiles/preview/vessels/{vesselId}` | WorkflowProfileRoutes | WorkflowProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workflow-profiles/resolve/vessels/{vesselId}` | WorkflowProfileRoutes | WorkflowProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| POST | `/api/v1/workflow-profiles` | WorkflowProfileRoutes | WorkflowProfile:Create | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| GET | `/api/v1/workflow-profiles/{id}` | WorkflowProfileRoutes | WorkflowProfile:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| PUT | `/api/v1/workflow-profiles/{id}` | WorkflowProfileRoutes | WorkflowProfile:Update | TenantAdmin | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/workflow-profiles/{id}` | WorkflowProfileRoutes | WorkflowProfile:Delete | TenantAdmin | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/tree` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/diff` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/file` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| PUT | `/api/v1/workspace/vessels/{vesselId}/file` | WorkspaceRoutes | Workspace:Update | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/workspace/vessels/{vesselId}/exec` | WorkspaceRoutes | Workspace:Execute | TenantAdmin | caller tenant/user (handler) | typed JSON body | F-16 Fixed |
| POST | `/api/v1/workspace/vessels/{vesselId}/directory` | WorkspaceRoutes | Workspace:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| POST | `/api/v1/workspace/vessels/{vesselId}/rename` | WorkspaceRoutes | Workspace:Create | Authenticated | caller tenant/user (handler) | typed JSON body | - |
| DELETE | `/api/v1/workspace/vessels/{vesselId}/entry` | WorkspaceRoutes | Workspace:Delete | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/search` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path + query | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/changes` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path | - |
| GET | `/api/v1/workspace/vessels/{vesselId}/status` | WorkspaceRoutes | Workspace:Read | Authenticated | caller tenant/user (handler) | path | - |
## MCP tools

145 of the 396 tools of `McpToolAuthorizationRegistry`: the ones reviewed one by one before 2.0.0 that still exist. The
tools that 2.0.0 added are not listed here; read them in the registry. Authentication: a personal, harness or
captain token. Input: every tool deserializes its arguments into a typed `*Args` class.
"Caller scoping": every tool that takes an entity id resolves it through `McpCallerScope` (F-25), proven for every
advertised tool by `E2E.McpTenantIsolation`; `status` is tenant-scoped like `GET /api/v1/status` (O-03, closed).

| Tool | Requirement | Level | Caller scoping | Findings |
|------|-------------|-------|----------------|----------|
| `enumerate` | All:Read | Authenticated | caller tenant/user; entity types `inbox` (Inbox:Read), `cli_permission_rules` (caller tenant plus all-tenant rules), and `cli_permission_requests` (`CliPermissionAccess`, captain sessions get none) replace the removed `inbox`, `list_cli_permission_rules`, and `list_cli_permission_requests` tools | - |
| `status` | Status:Read | Authenticated | tenant | O-03 Closed |
| `get_captain_log` | Captain:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_captain_tools` | Captain:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_captain` | Captain:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_check_run` | CheckRun:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_deployment` | Deployment:Read | Authenticated | caller tenant/user | - |
| `get_dock` | Dock:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_fleet` | Fleet:Read | Authenticated | caller tenant/user | - |
| `get_harbor` | Harbor:Read | Authenticated | caller tenant/user | - |
| `get_memory` | Memory:Read | Authenticated | caller tenant/user | - |
| `get_merge_entry` | MergeQueue:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_mission_diff` | Mission:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_mission_log` | Mission:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_model_endpoint` | ModelEndpoint:Read | Authenticated | caller tenant/user | - |
| `get_objective` | Objective:Read | Authenticated | caller tenant/user | - |
| `freeze` | Freeze:Create | Authenticated | caller tenant; the service decides who | - |
| `preview_freeze` | Freeze:Read | Authenticated | as `freeze` | - |
| `unfreeze` | Freeze:Update | Authenticated | a person who is an admin of the tenant; refused in runs and conversations | - |
| `get_lineage` | Lineage:Read | Authenticated | caller tenant; a person sees the lineages that run for them | - |
| `get_insights` | Insight:Read | Authenticated | caller tenant; `InsightsAccess`: an employee its own subtree, a person the organizations they may talk to | - |
| `get_attention_summary` | Insight:Read | Authenticated | caller tenant; `InsightsAccess`: an employee its own subtree, a person the organizations they may talk to | - |
| `get_team_performance` | Insight:Read | Authenticated | caller tenant; `InsightsAccess`: an employee its own subtree, a person the organizations they may talk to | - |
| `compare_revisions` | Insight:Read | Authenticated | caller tenant; `InsightsAccess`: an employee its own subtree, a person the organizations they may talk to | - |
| `get_lineage_summary` | Lineage:Read | Authenticated | caller tenant; `InsightsAccess`: an employee its own subtree, a person the organizations they may talk to | - |
| `get_employee` | Employee:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_employee_track_record` | Employee:Read | Authenticated | caller tenant/user | - |
| `get_organization_tree` | Employee:Read | Authenticated | caller tenant/user | - |
| `get_pipeline` | Pipeline:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_playbook` | Playbook:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_prompt_template` | PromptTemplate:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_release` | Release:Read | Authenticated | caller tenant/user | - |
| `get_runbook_execution` | Runbook:Read | Authenticated | caller tenant/user | - |
| `get_runbook` | Runbook:Read | Authenticated | caller tenant/user | - |
| `get_vessel` | Vessel:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `get_cli_permission_request` | CliPermission:Read | Authenticated | `CliPermissionAccess` | - |
| `cli_permission_prompt` | CliPermission:Execute | Authenticated | handler: only a captain with its run token; bound to its own mission or thread | - |
| `decide_cli_permission_request` | CliPermission:Execute | Authenticated | handler: `CliPermissionAccess`; requires a presented credential; refused for captain sessions and in conversations | - |
| `list_objectives` | Objective:Read | Authenticated | caller tenant/user | - |
| `list_prompt_templates` | PromptTemplate:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `mission_status` | Mission:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `papercut_summary` | Mission:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `search_memory` | Memory:Read | Authenticated | caller tenant/user | - |
| `token_usage_summary` | TokenUsage:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `vessel_health` | VesselHealth:Read | Authenticated | caller tenant/user | - |
| `voyage_status` | Voyage:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `fleet_action_run_status` | FleetActionRun:Read | Authenticated | caller tenant/user | - |
| `evaluate_autoland` | Mission:Read | Authenticated | caller tenant/user | F-25 Fixed |
| `create_memory` | Memory:Create | Authenticated | caller tenant/user | - |
| `update_memory` | Memory:Update | Authenticated | caller tenant/user | - |
| `delete_memory` | Memory:Delete | Authenticated | caller tenant/user | - |
| `create_model_endpoint` | ModelEndpoint:Create | Authenticated | caller tenant/user | - |
| `update_model_endpoint` | ModelEndpoint:Update | Authenticated | caller tenant/user | - |
| `delete_model_endpoint` | ModelEndpoint:Delete | Authenticated | caller tenant/user | - |
| `validate_model_endpoint` | ModelEndpoint:Execute | Authenticated | caller tenant/user | - |
| `health_check_model_endpoints` | ModelEndpoint:Execute | Authenticated | caller tenant/user | F-25 Fixed |
| `create_harbor` | Harbor:Create | Authenticated | caller tenant/user | - |
| `update_harbor` | Harbor:Update | Authenticated | caller tenant/user | - |
| `delete_harbor` | Harbor:Delete | Authenticated | caller tenant/user | - |
| `set_harbor_enabled` | Harbor:Update | Authenticated | caller tenant/user | - |
| `add_vessel` | Vessel:Create | TenantAdmin | caller tenant/user | - |
| `update_vessel` | Vessel:Update | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_vessel` | Vessel:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_vessels` | Vessel:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `update_vessel_context` | Vessel:Update | TenantAdmin | caller tenant/user | - |
| `create_fleet` | Fleet:Create | TenantAdmin | caller tenant/user | - |
| `update_fleet` | Fleet:Update | TenantAdmin | caller tenant/user | - |
| `delete_fleet` | Fleet:Delete | TenantAdmin | caller tenant/user | - |
| `delete_fleets` | Fleet:Delete | TenantAdmin | caller tenant/user | - |
| `create_captain` | Captain:Create | TenantAdmin | caller tenant/user | - |
| `update_captain` | Captain:Update | TenantAdmin | caller tenant/user | F-25 Fixed |
| `set_captain_cli_permission_policy` | Captain:Update | TenantAdmin | captain's tenant; refused for captain sessions and in conversations | - |
| `set_employee_cli_permission_policy` | Employee:Update | TenantAdmin | employee's tenant; refused for captain sessions; `Bypass` is for people only | - |
| `create_cli_permission_rule` | CliPermission:Create | TenantAdmin | tenant admin own tenant (vessel or captain through `McpCallerScope`); global admin any or all tenants; refused in conversations | - |
| `update_cli_permission_rule` | CliPermission:Update | TenantAdmin | rule's tenant; all-tenant rules global admin only; refused in conversations | - |
| `delete_cli_permission_rule` | CliPermission:Delete | TenantAdmin | rule's tenant; all-tenant rules global admin only; refused in conversations | - |
| `delete_captain` | Captain:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_captains` | Captain:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `stop_captain` | Captain:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `release_captain` | Captain:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `dispatch` | Voyage:Execute | TenantAdmin | caller tenant/user | - |
| `create_mission` | Mission:Create | TenantAdmin | caller tenant/user | - |
| `update_mission` | Mission:Update | TenantAdmin | caller tenant/user | F-25 Fixed |
| `cancel_mission` | Mission:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `restart_mission` | Mission:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `retry_landing` | Mission:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `transition_mission_status` | Mission:Update | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_missions` | Mission:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_mission` | Mission:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `cancel_voyage` | Voyage:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_voyages` | Voyage:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_voyage` | Voyage:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_dock` | Dock:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_docks` | Dock:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_dock` | Dock:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `repair_dock` | Dock:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `unstick_dock` | Dock:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_event` | Event:Delete | TenantAdmin | caller tenant/user | F-19 Fixed |
| `delete_events` | Event:Delete | TenantAdmin | caller tenant/user | F-19 Fixed |
| `enqueue_merge` | MergeQueue:Create | TenantAdmin | caller tenant/user | - |
| `cancel_merge` | MergeQueue:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_merge` | MergeQueue:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `process_merge_entry` | MergeQueue:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `process_merge_queue` | MergeQueue:Execute | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_merge_entries` | MergeQueue:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_merge_entry` | MergeQueue:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `purge_merge_queue` | MergeQueue:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `create_objective` | Objective:Create | TenantAdmin | caller tenant/user | - |
| `update_objective` | Objective:Update | TenantAdmin | caller tenant/user | - |
| `delete_objective` | Objective:Delete | TenantAdmin | caller tenant/user | - |
| `reorder_objectives` | Objective:Update | TenantAdmin | caller tenant/user | - |
| `create_playbook` | Playbook:Create | TenantAdmin | caller tenant/user | - |
| `update_playbook` | Playbook:Update | TenantAdmin | caller tenant/user | F-25 Fixed |
| `delete_playbook` | Playbook:Delete | TenantAdmin | caller tenant/user | F-25 Fixed |
| `create_employee` | Employee:Create | Authenticated | caller tenant/user | - |
| `update_employee` | Employee:Update | Authenticated | caller tenant/user | F-25 Fixed |
| `retire_employee` | Employee:Delete | Authenticated | caller tenant/user | F-25 Fixed |
| `rollback_employee` | Employee:Update | Authenticated | caller tenant/user | - |
| `create_pipeline` | Pipeline:Create | Authenticated | caller tenant/user | - |
| `update_pipeline` | Pipeline:Update | Authenticated | caller tenant/user | F-25 Fixed |
| `delete_pipeline` | Pipeline:Delete | Authenticated | caller tenant/user | F-25 Fixed |
| `create_prompt_template` | PromptTemplate:Create | Authenticated | caller tenant/user | F-25 Fixed |
| `update_prompt_template` | PromptTemplate:Update | Authenticated | caller tenant/user | F-25 Fixed |
| `reset_prompt_template` | PromptTemplate:Execute | Authenticated | caller tenant/user | F-25 Fixed |
| `create_release` | Release:Create | TenantAdmin | caller tenant/user | - |
| `create_deployment` | Deployment:Create | TenantAdmin | caller tenant/user | - |
| `approve_deployment` | Deployment:Execute | TenantAdmin | caller tenant/user | - |
| `verify_deployment` | Deployment:Execute | TenantAdmin | caller tenant/user | - |
| `rollback_deployment` | Deployment:Execute | TenantAdmin | caller tenant/user | - |
| `start_runbook_execution` | Runbook:Execute | TenantAdmin | caller tenant/user | - |
| `run_check` | CheckRun:Execute | TenantAdmin | caller tenant/user | F-04 Fixed |
| `retry_check_run` | CheckRun:Execute | TenantAdmin | caller tenant/user | F-04 Fixed |
| `create_fleet_action` | FleetAction:Create | TenantAdmin | caller tenant/user | - |
| `update_fleet_action` | FleetAction:Update | TenantAdmin | caller tenant/user | - |
| `delete_fleet_action` | FleetAction:Delete | TenantAdmin | caller tenant/user | - |
| `run_fleet_action` | FleetAction:Execute | TenantAdmin | caller tenant/user | F-16 Fixed; O-08 |
| `cancel_fleet_action_run` | FleetActionRun:Execute | TenantAdmin | caller tenant/user | - |
| `discover_vessels` | VesselImport:Execute | TenantAdmin | caller tenant/user | - |
| `import_vessels` | VesselImport:Execute | TenantAdmin | caller tenant/user | - |
| `categorize_vessel_import` | VesselImport:Execute | TenantAdmin | caller tenant/user | - |
| `apply_fleet_recommendations` | VesselImport:Execute | TenantAdmin | caller tenant/user | - |
| `evaluate_vessel_health` | VesselHealth:Execute | TenantAdmin | caller tenant/user | - |
| `set_vessel_health_override` | VesselHealth:Update | TenantAdmin | caller tenant/user | - |
| `backup` | Backup:Admin | AdminOnly | server-wide (admin) | F-03 Fixed; O-12 |
| `stop_server` | Server:Admin | AdminOnly | server-wide (admin) | F-03 Fixed; O-12 |
## WebSocket routes and commands

The dashboard socket is `/ws` on the REST port. The upgrade is authenticated in PreRouting before the handshake
(401 otherwise) with a session token as `?token=` or in `Sec-WebSocket-Protocol` (`armada-token.<base64url>`), or
the REST credential headers; conversation and mission tokens are refused. Query strings are no longer written to
request logs (F-15).

| Route / command | Requirement | Tenant scoping | Input | Findings |
|-----------------|-------------|----------------|-------|----------|
| upgrade `/ws` | Authenticated | n/a | token in query, subprotocol, or headers | F-15 Fixed |
| route `subscribe` (optional `allTenants`) | Authenticated; `allTenants` honored for global admins only | Record events follow the record read; other events stay in the entity's tenant; status snapshot is tenant-scoped | typed message | O-03 Closed |
| route `command` | That of its REST route, with the caller's own rights | Those of its REST route | typed message, `action` + `path`, `query`, `data`, `elevation`; a command goes through the REST pipeline (authorization, elevation, rate, record check) | F-74 Fixed, O-12 Accepted (`backup`, `restore`) |
| server broadcasts (mission, voyage, captain, check-run, approval-needed, objective, deployment, incident, runbook-execution, Ask `conversation.*`, `turn.*` and `proposal.*`) | n/a | mission, voyage, captain, check-run, mission activity, and approval follow the record read; other entity events stay in the entity's tenant; `conversation.*`, `turn.*` and `proposal.*` to the owning user only | n/a | O-13 Closed |
| server broadcasts `cli_permission.requested`, `cli_permission.resolved` | n/a | the request's approvers and owner: global admins of its tenant or opted in to all tenants, its tenant admins, the owning user; `canDecide` / `canRemember` computed per socket | n/a | - |

## Other entry points

| Entry point | Authentication | Authorization | Tenant scoping | Input validation | Findings |
|-------------|----------------|---------------|----------------|------------------|----------|
| Harbor link (WebSocket at `Harbor.LinkPath`, default `/v1.0/harbor/connect`) | `x-access-key` (or `Authorization`) holding the Harbor token of the Harbor that connects (a personal token is refused); no credential only from loopback to a loopback-bound Admiral with `Harbor.RequireAuth` off | A Harbor token registers its own Harbor only, under the tenant and user who created it. A link without a credential keeps the tenant it names (`x-tenant-guid`) and has no user | Harbor registered under the credential's tenant and user; an id stays bound to that identity | First message must be a handshake; messages parsed by `HarborProtocol` (malformed dropped) | F-05, F-29, F-36 Fixed (O-04 closed) |
| Server to Harbor messages (`launch`, `git`, `kill`, `stdin`, `deferredLaunch`) | Link already authenticated | Routed only to Harbors eligible for the mission's user or tenant | Harbor ownership | `git` carries an executable and arguments run on the Harbor host; `launch` carries the resolved auto-approve decision (F-28) and the mission's run token (F-36) | F-28, F-36 Fixed |
| Remote tunnel (Admiral dials `RemoteControl.TunnelUrl`) | Admiral proves the shared tunnel password (SHA-256 challenge with timestamp and nonce) and optional enrollment token | n/a | One instance id per Admiral | Envelope deserialization | F-30 (Admiral warns on the default password); O-11 Open (`AllowInvalidCertificates`) |
| Dashboard relay through the tunnel (`RemoteDashboardRelayService`) | Relayed requests replay to the loopback REST port with the browser's own `Authorization` and `X-Token`; cookies and proxy session headers stripped | Normal REST authorization (F-01 closes the unauthenticated server-control routes the relay used to reach) | Normal REST scoping | Only `/api/v1/*` and `/ws` are relayed | F-01 Fixed |
| Armada.Proxy listener (port 7893): `/proxy-api/v1/auth/*`, `/proxy-api/v1/instances`, `/proxy-api/v1/session/*`, `/proxy-api/v1/status/health`, `/tunnel`, browser `/ws`, `/api/v1/*` relay, dashboard and portal static files | Shared proxy password (challenge-response, in-memory session: cookie for browsers, or `X-Armada-Proxy-Session` everywhere, `Authorization: Bearer` on `/proxy-api/*` only, and an `armada-proxy-session.<base64url>` subprotocol entry on `/ws` for native clients; proxy credentials are never relayed (F-38); `Secure` with `SecureCookie`); default or blank password refused at start; logins and tunnel handshakes rate limited per address; outstanding login challenges capped per address and in total (F-51); native logins set no cookie (F-43); `/tunnel` by tunnel password proof; `/instances` needs a session; health is public | Proxy route policy on the canonical path: server stop and reset, `status/shutdown`, `status/factory-reset`, and `restore` blocked; `settings`, `tenants`, `users`, and `credentials` read-only (except the login POSTs); Armada credentials still required on the Admiral | None at the proxy (no per-user identity) | `UrlPathCanonicalizer` (percent-decoded, slashes collapsed; ambiguous encodings and dot segments rejected, 400); only `/api/v1/*` relayed | F-30 Fixed; O-11 Open |
| `armada mcp stdio` (Helm) | The token it sends: run token, `--token` / `ARMADA_TOKEN`, or the stored harness token | The Admiral's MCP endpoint | The token's | Passes messages on unread | O-18 Closed |
| Static files: `/`, `/dashboard/*`, `/assets/*`, `/img/*` | None | None (no data) | n/a | Files from the dashboard directory (`DashboardPath` or the installed dashboard), falling back to the embedded i18n catalog and logos, or to a fixed page when the dashboard is not built; `.` and `..` segments refused | - |
| `/openapi.json`, `/swagger` | None | NoAuthRequired | n/a | n/a | O-10 Accepted |
| MCP health (`GET /` on the MCP port) | None | n/a | n/a | n/a | - |
| Vessel import browse and discover (`GET /vessels/import/browse`, `POST /vessels/import/discover`, MCP `discover_vessels`) | Credential | TenantAdmin | Allowed roots from `Import.AllowedRoots`, default the Admiral user's home | Absolute paths, normalized, prefix-checked; reparse points skipped in listings; runs `git remote get-url` and `git symbolic-ref` | O-07 Open |
| Vessel import and categorization (`POST /vessels/import`, batch categorize and apply, MCP equivalents) | Credential | TenantAdmin | Caller tenant | Typed bodies | O-07 Open |
| Fleet action Command runs (`/bin/sh -s` or PowerShell locally, `/bin/sh -c` or PowerShell on a Harbor) | Credential | TenantAdmin (route and service) | Caller tenant | Command text from the action; template variables unescaped | F-16 Fixed (audit); O-08 Open |
| Workspace file operations (tree, file read and write, directory, rename, delete, search, diff, changes) | Credential | Authenticated, vessel visibility | Vessel visible to the caller (owner or tenant admin) | Path guard: full-path normalization, root prefix, no `.git`, reparse points refused on every segment | - |
| Workspace exec (`/bin/sh -c` or `cmd.exe /c` in the vessel working tree, 1-600 s) | Credential | TenantAdmin | Vessel visible to the caller | Command text | F-16 Fixed (audit) |
| Check runs (workflow profile or `CommandOverride`, `/bin/sh -c` or `cmd.exe /c`) | Credential | TenantAdmin | Vessel visible to the caller | Typed request | F-04, F-16 Fixed |
| Deployment, verification, rollback commands (through check runs) and environment health probes (HTTP) | Credential | TenantAdmin | Caller tenant | Commands from workflow profiles; URLs from environments | F-16 Fixed (audit); O-09 Open |
| Vault references that the Admiral's host reads (2.0.0: variables, files, `aws`, `az`, `vault`, `op`, lease programs, token exchange) | Elevated session | AdminOnly to create on the Admiral's host; TenantAdmin for a Harbor; refused in hosted mode | Caller tenant | Fixed argument lists (`ArgumentList`), keys checked per provider and never starting with a dash, files outside the data directory after links, HTTPS through the outbound policy, no tool output in errors | - |
| Secrets held by a Harbor (2.0.0: `heldSecretReport`, `heldSecretList`) | Harbor credential | n/a | Secrets of that Harbor in its own tenant | No message has a field for a value; a reveal there is recorded with the Harbor and not proven | - |
| Secret grants (2.0.0: `POST /secret-grants`, `grant_secret`) | Elevated session for a first grant, not relayed; a run token passes a delegable grant down | TenantAdmin; a run inside its own subtree, never wider | Caller tenant | Variable names that choose a program, a loader or Armada's own are refused; a registry key names its registries | - |
| Secrets handed to runs (2.0.0: captain launches, check runs, tool servers, Harbor `launch` and command requests) | n/a (the grant) | Decided by `SecretDeliveryPlanner` for every process; shadow runs get none, and a turn gets one only as in the next row | The run's tenant, employee, vessel, duty and host | The process has the value and can send it anywhere its account can; exact-match removal does not find a value changed in other ways | - |
| Secrets read by an employee's run (`get_secret`) | Run token | The same planner. A mission, or a turn that a signed-in person of the tenant started; the grant covers every vessel for a turn | The run's tenant, employee, duty and host | The value goes to the model and its provider. It is registered before it leaves, so stored messages, tool calls, logs and events have `[REDACTED]`; a value that a Harbor holds is never answered here. Text that the model reads in a person's turn can still ask it to misuse a value it may read | - |
| Master key change (2.0.0: `POST /vault/rotate-key`) | Elevated session, not relayed | AdminOnly | Server-wide | n/a | - |
| Definition-of-done build and test commands (landing) | n/a (system, configured by a tenant admin on the vessel) | TenantAdmin to configure | Vessel tenant | Commands from the vessel | - |
| Merge queue test command (`/bin/sh`) | Credential (to enqueue or process) | TenantAdmin | Caller tenant | Command from the entry or settings | F-16 Fixed (audit) |
| Vessel health evaluation (`dotnet list package`, `npm outdated`/`audit`, git in the working tree) | Credential | TenantAdmin | Caller tenant | Fixed commands; repository-controlled MSBuild props can run during `dotnet list` | O-07 Open (untrusted repositories) |
| Docks and git (provision, worktrees, push, merge, purge, repair) | Credential | TenantAdmin for writes | Caller tenant | Branch names passed as git arguments (ArgumentList) | F-11 Fixed |
| Vessel delete (bare repository and dock directory removal) | Credential | TenantAdmin | Caller tenant | Managed-root guard | F-11 Fixed |
| Self-rebuild (`POST /server/rebuild`: git worktree, `dotnet publish`, `npm run build`, cutover), restart, rollback | Credential; a rebuild a signed-in person with an elevation (`RunHostCommand`) | AdminOnly | Server-wide | `SourcePath` must exist; `Ref` passed to git; `audit.command` `ServerRebuild` | F-01 Fixed; F-85 Fixed |
| Backup and restore (REST download and upload; MCP and WebSocket with host paths) | Credential | AdminOnly | Server-wide (backups include `settings.json` with secrets) | Restore replaces the database and settings from the zip | F-03 Fixed; O-12 Accepted |
| Factory reset (`POST /server/reset`: deletes logs, docks, repos, and the database) | Credential | AdminOnly | Server-wide | none | - |
| Status doctor (`GET /doctor`: `git --version`, `command -v` for fixed names) | Credential | Authenticated | Server-wide | Fixed inputs | - |
| Captain processes (mission, chat, conversation turns) | n/a (launched by the Admiral) | Launching requires the route's level (dispatch TenantAdmin; Ask Authenticated) | Captain and mission tenant | Prompt text; runtime flags per [Running agents safely](#running-agents-safely) (the resolved CLI tool permission policy: conversation, vessel override, captain policy, server defaults) | F-23 Mitigated; F-27, F-28, F-36, F-57 Fixed (O-20 closed) |

## Verification

- `E2E.AuthorizationCoverage`: every registered route and tool is declared, nothing stale is declared, concrete paths
  resolve to their own template, undeclared paths fail closed, sensitive levels are pinned, and unauthenticated
  server control calls get 401.
- `E2E.SecurityDefaults`: MCP asks for a credential on loopback as well as on other listeners; a presented but invalid
  credential gets 401; system identity password login refused; admin-only MCP tools refuse a regular user.
- 2.0.0: `E2E.FirstCredential`, `E2E.Authentication` (`x_api_key_header_is_not_read`), `E2E.HarnessTokens`,
  `E2E.EmployeeTokens`, `E2E.Elevation`, `E2E.DelegatedApproval`, `E2E.TokenReveal`, `E2E.AuthorityFuzz`,
  `Services.AuthorityDecisionTable` and `Services.PersonOnly` (F-57..F-64).
- `E2E.SecretsAndAudit`: seeded secrets absent from responses, request history, and logs; workspace exec audited;
  audit events protected; tenant admin cannot take over a global admin.
- `Services.SecurityHardening`: runtime flags with auto-approve off, managed-path guard, secret key detection,
  credential redaction, default password detection, loopback hostname detection.
- `E2E.McpTenantIsolation` (F-25): every advertised MCP tool that takes an entity id, called by tenant B with tenant A's
  ids, answers not-found or skips the id, never echoes tenant A data, and leaves tenant A's entities unchanged; the same
  read tools succeed for tenant A; a `freeze` is tenant scoped. A by-id tool the suite cannot map fails it.
- `Services.PasswordHashing`, `Services.LoginRateLimiter`, `E2E.LoginSecurity` (F-26); `Services.ProxySecurity` (F-30);
  `Services.ProxyDashboardRelayIntegration` native bearer cases and `Services.RemoteDashboardRelayService` (F-38);
  `Services.CaptainAutoApproveOverride` (F-27, F-28); `Services.HarborLaunchSecurity` (F-28, F-29);
  `Services.RunTokens` (F-31).
- `E2E.OrganizationIsolation` (every record kind of 2.0.0 against another tenant over REST, MCP, the socket and
  A2A), `E2E.ReferenceIsolation` (the records a write names; F-72, F-73, F-74), `Services.RemoteEmployees` (F-71),
  `E2E.SecretsCanary` and `E2E.SecretsCanaryPublish` (made-up secrets looked for in every store, log and message; F-76).
