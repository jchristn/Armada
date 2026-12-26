# Hosted Platform Contract (v2.0.0)

The interfaces between the Admiral, `Armada.Onboarding` (service and portal), and the Kubernetes artifacts, as
built for 2.0.0 from [SAAS_PLATFORM_PLAN.md](../archive/SAAS_PLATFORM_PLAN.md). JSON property names are PascalCase, like the
rest of the Admiral API. Timestamps are UTC ISO 8601. Errors use the Admiral's `ApiErrorResponse`
(`{ "Error": "BadRequest", "Message": "..." }`) on both services.

- [Admiral additions](#admiral-additions)
- [Onboarding service API](#onboarding-service-api)
- [Runtime layout](#runtime-layout)

## Admiral additions

Authenticated with `Authorization: Bearer <token>` (a credential) or `X-Token: <session token>`. "Sysadmin" is
a user with `IsAdmin = true` (a global admin in the other docs); the onboarding service uses a provisioning credential of a dedicated sysadmin user
(`POST /api/v1/credentials/provisioning`).

### The provisioning credential

It is accepted for these calls, which are the ones the portal makes with it, and `403` for every other:

| Call | For |
|---|---|
| `POST /tenants` | Sign-up |
| `GET /tenants/{id}` | Reconciliation, names in emails |
| `PUT /tenants/{id}/state`, `PUT /tenants/{id}/entitlements` | Billing and staff |
| `GET /tenants/{id}/usage` | Plan limits, staff |
| `GET` and `POST /tenants/{id}/exports`, `GET /tenants/{id}/exports/{exportId}/download` | Data export of a suspended tenant |
| `DELETE /tenants/{id}?purge=true` | Deletion. Without `purge=true` it is `403` |
| `POST /users/verify-password` | Sign-in to a suspended tenant |
| `POST /users` | An accepted invitation |
| `GET /users/{id}`, `PUT /users/{id}` | Password reset, email change, and the changes of a person signed in to the portal |
| `POST /credentials` | A personal token for the person signed in to the portal. A Harbor does not take one: it is paired in its own app |
| `GET /account-notices`, `POST /account-notices/{id}/sent` | Emails about [accounts changed from outside](HOSTED_MODE.md#accounts-changed-from-outside) |

It never creates or changes a global admin, makes nobody one, and does nothing in the tenants `default` and `ten_system`.
The rest of what the portal does uses the person's own session. The portal's session is not elevated, so a change to a user
goes out with this credential, after the portal has checked with `GET /whoami` that the session is good and belongs to that
user or to an administrator of the same tenant.

### Tenant model

`TenantMetadata` gains:

| Field | Type | Notes |
|---|---|---|
| `State` | `Active` \| `Suspended` \| `PendingDeletion` | Default `Active`. Sign-in and every token of a tenant work only while `Active` is true and `State` is `Active`. |
| `StateReason` | string \| null | Free text, up to 1024 characters |
| `StateChangedUtc` | timestamp \| null | |
| `DeletionScheduledUtc` | timestamp \| null | Set with `PendingDeletion`; the maintenance loop purges the tenant after it |

### `POST /api/v1/tenants` (sysadmin)

Existing request (`Name`, optional `AdminPassword`) plus:

```json
{
  "Name": "Acme",
  "Owner": { "Email": "ada@acme.example", "FirstName": "Ada", "LastName": "Lovelace", "Password": "at-least-8" },
  "CreateCredential": true,
  "CredentialName": "Onboarding"
}
```

- With `Owner`, the owner is created as tenant admin and `admin@armada` is not seeded. Without it, behavior is
  unchanged.
- Header `Idempotency-Key` (1 to 128 characters): a repeat with the same key within 24 hours creates nothing. The bearer
  token is never stored, so a repeat of a call with `CreateCredential` is `208` with `Id` and `ValueShownOnce` `true`. A
  service that lost the first answer creates another credential for the owner with `POST /api/v1/credentials`.
- Tenant, owner and credential are created as one unit; a failure removes what was created and returns the error.
- `409` when the owner's email is taken and `UniqueEmailAcrossTenants` is on.

Response (`201`), `TenantCreateResult`: the tenant fields plus `OwnerUserId`, `OwnerEmail`, and `Credential`
(`{ "Id": "crd_...", "Name": "Onboarding", "BearerToken": "..." }` or null).

### `PUT /api/v1/tenants/{id}/state` (sysadmin)

```json
{ "State": "Suspended", "Reason": "Payment overdue", "DeletionScheduledUtc": null }
```

`DeletionScheduledUtc` is required for `PendingDeletion` and ignored otherwise. Returns the `TenantMetadata`. A
protected tenant (`ten_system`, `default`) cannot leave `Active` (`403`). Emits event `tenant.state_changed`.

### Entitlements

`TenantEntitlements`:

```json
{
  "TenantId": "ten_...",
  "PlanName": "Team",
  "MaxUsers": 10, "MaxCaptains": 20, "MaxHarbors": 5, "MaxVessels": 50,
  "MaxEmployees": 25, "MaxExecutives": 3, "MaxPeers": 5, "MaxPeerTasksPerHour": 600,
  "MaxStandingOrders": 40, "MaxWakesPerDay": 500, "MaxTriggers": 20, "MaxShadowReplaysPerDay": 100,
  "MaxConcurrentMissions": 8, "RetentionDays": 90, "FindingRetentionDays": null, "MessageRetentionDays": null,
  "MaxScratchStorageBytes": 10737418240, "MaxArtifactStorageBytes": 5368709120, "MaxToolServers": 10, "MaxSecrets": 100, "MaxRegistries": 10,
  "LastUpdateUtc": "2026-12-15T00:00:00Z"
}
```

A null limit means unlimited. A tenant with no row has every limit null.

- `GET /api/v1/tenants/{id}/entitlements`: sysadmin, or a tenant admin of that tenant.
- `PUT /api/v1/tenants/{id}/entitlements`: sysadmin; replaces the row (omitted limits become null).
- `MaxEmployees` counts executives too. Neither it nor `MaxExecutives` counts the employees Armada creates for every tenant,
  or retired ones.
- `MaxPeers` counts peers that are not removed. `MaxPeerTasksPerHour` caps the tasks all the tenant's peers send in an
  hour, apart from each peer's own rates; a task over it is refused with `SlowDown`.
- Enforcement: creating a user, captain, vessel, employee, executive, peer, tool server, secret, registry or trigger over its limit returns `409`
  with `Error` `Conflict`, `Data.Code` `TenantLimitExceeded` and a message naming the limit; so does setting a standing order over `MaxStandingOrders` (drafts are not counted); a wake over
  `MaxWakesPerDay` (in the last 24 hours) is skipped with that reason; a Harbor handshake over `MaxHarbors` is refused with that reason; missions over
  `MaxConcurrentMissions` stay `Pending` with a typed wait reason; `RetentionDays` caps the tenant's retention.
- Storage: past `MaxArtifactStorageBytes` an upload is `409` with `Data.Code` `StorageLimitExceeded`; past
  `MaxScratchStorageBytes` no new scratch workspace is made. The bytes of a tenant's scratch workspaces lie on its own
  Harbors. Deleting artifacts or cleaning workspaces frees the space at once.

### `GET /api/v1/tenants/{id}/usage?fromUtc=&toUtc=`

Sysadmin, or a tenant admin of that tenant. Range defaults to the last 30 days.

```json
{
  "TenantId": "ten_...", "FromUtc": "...", "ToUtc": "...",
  "Users": 3, "Captains": 4, "Harbors": 1, "HarborsConnected": 1, "Vessels": 6, "Fleets": 2,
  "Employees": 5, "Executives": 1,
  "ArtifactStorageBytes": 1048576, "ScratchStorageBytes": 52428800, "ToolServers": 2, "Secrets": 4, "Registries": 1, "ReleasesInRange": 3,
  "WakesInRange": 25, "A2ATasksInRange": 6,
  "MissionsTotal": 120, "MissionsInRange": 40, "VoyagesTotal": 30, "VoyagesInRange": 9,
  "InputTokensInRange": 123456, "OutputTokensInRange": 23456
}
```

### Export

- `POST /api/v1/tenants/{id}/exports` (sysadmin or tenant admin of the tenant) starts an export; returns `202` with a
  `TenantExport`.
- `GET /api/v1/tenants/{id}/exports` returns one `EnumerationResult<TenantExport>` page, newest first (`maxResults` up to
  1000); `GET /api/v1/tenants/{id}/exports/{exportId}` returns one.
- `GET /api/v1/tenants/{id}/exports/{exportId}/download` returns the zip (`application/zip`) while `Completed` and
  not expired.

`TenantExport`: `Id` (`tex_`), `TenantId`, `Status` (`Pending`, `Running`, `Completed`, `Failed`, `Expired`),
`CreatedUtc`, `CompletedUtc`, `ExpiresUtc` (7 days after completion), `SizeBytes`, `Error`. The archive holds one JSON
file per entity type (the tenant, users without password hashes, credentials without bearer tokens, fleets, vessels,
captains, Harbors, missions, voyages, events, employees, pipelines, entitlements) and a `manifest.json` with counts.

### Purge

`DELETE /api/v1/tenants/{id}?purge=true` (sysadmin) removes every row and stored file of the tenant and returns a
`TenantPurgeReceipt`: `{ "TenantId": "...", "PurgedUtc": "...", "Tables": [ { "Table": "missions", "Rows": 40 } ],
"FilesDeleted": 12 }`. Without `purge=true` the existing delete is unchanged.

### Tenant housekeeping

Every 5 minutes the Admiral purges each `PendingDeletion` tenant whose `DeletionScheduledUtc` has passed (the same
purge as `DELETE ?purge=true`) and deletes expired export archives. The retention pass deletes expired idempotency keys. The onboarding service's own purge job may therefore find the tenant already gone (`404`) and treats that
as done.

### Mission admission

A pending mission of a tenant that is not `Active` waits with the assignment blocker reason `TenantSuspended`; one of
a tenant already running its `MaxConcurrentMissions` waits with `TenantConcurrencyLimit`. Neither fails the mission.

### `POST /api/v1/users/verify-password` (sysadmin)

Body `{ "TenantId": "ten_...", "Email": "...", "Password": "..." }`. Returns `PasswordVerifyResult`:
`{ Valid, UserId, Email, FirstName, LastName, IsTenantAdmin, TenantState, TenantActive }`. It checks the password
without opening a session and works whatever the tenant's state, so the onboarding service can sign in the owner of
a suspended tenant (a restricted session: billing, data and support only). It is rate limited per client address like
sign-in, and records nothing on success.

### Settings

| Setting | Default | Effect |
|---|---|---|
| `UniqueEmailAcrossTenants` | `false` | An email can belong to one user across all tenants (`409` otherwise) |
| `HostedMode` | `false` | Forces `UniqueEmailAcrossTenants`, `requireHarborForLaunch`, `harbor.requireAuth`, `AllowSelfRegistration = false`; tenant work never runs on the Admiral host; only sysadmins change server settings; per-tenant rate limits |
| `TenantRateLimit.RequestsPerMinute` | `600` | Per-tenant REST and MCP budget of people in hosted mode (`429` with `Retry-After` over it) |
| `TenantRateLimit.EmployeeRequestsPerMinute` | `3000` | The same for the calls of employees' runs |
| `Access.OutsideChangeHoldHours` | 24 in hosted mode, else 0 | How long an administrator's account changed from outside its tenant waits before it can reveal or lend |
| `PortalUrl` | null | Public URL of the onboarding portal; reported in health and in a suspended sign-in answer |

`GET /api/v1/status` and `GET /api/v1/status/health` report `HostedMode`; health also reports `PortalUrl`.

### Signing in to a suspended tenant

`POST /api/v1/authenticate` with the right password for a user whose tenant is `Suspended` or `PendingDeletion`
returns `403` with `{ "Success": false, "AccountState": "Suspended", "StateReason": "...", "PortalUrl": "https://..." }`
and no token. A wrong password stays `401` with no state. `POST /api/v1/tenants/lookup` lists suspended tenants, so the
usual lookup then sign-in reaches that answer. The mobile app shows a suspended screen with a link to the portal; the
onboarding service, on this `403`, opens a restricted session with `verify-password`.

## Onboarding service API

Base path `/api/v1`, port `7895`. The portal is served by the same process at `/` (static files built from
`src/Armada.Onboarding/portal`).

### Sessions

- Cookie `armada_portal_session` (HTTP-only, `Secure` when served over HTTPS, `SameSite=Strict`, sliding 12 hours).
- Every state-changing request (POST, PUT, DELETE) except the unauthenticated ones marked *public* and the payment
  webhook carries `X-CSRF-Token` equal to the `CsrfToken` from `GET /api/v1/session`. `POST /session/logout` checks
  the token only when a session exists, and always clears the cookie. Downloads (export zips, attachments) are plain
  GETs and need no token.
- `401` when not signed in; `403` when the role is missing.
- Roles: `User` (any signed-in Armada user), `TenantAdmin` (an Armada tenant admin of the account's tenant), `Staff`
  (an onboarding staff account; staff sign in at `/api/v1/staff/session/login` and sign out with
  `POST /api/v1/session/logout`). Staff sessions cannot use the `User` and `TenantAdmin` routes.
- Passwords (sign-up, reset, change, invitation) are at least 8 characters and not `password`.
- Email links point at the portal: `/verify?token=` (sign-up), `/reset?token=` (password reset), `/invite?token=`
  (invitation), `/email/verify?token=` (email change). Tokens are single use; a used or expired one is `410`.
- Errors are `{ "Error": "BadRequest", "Message": "..." }` with the status code; `429` and `503` carry `Retry-After`.

`SessionInfo`:

```json
{
  "SignedIn": true, "IsStaff": false, "CsrfToken": "...",
  "Email": "ada@acme.example", "FirstName": "Ada", "LastName": "Lovelace",
  "UserId": "usr_...", "TenantId": "ten_...", "TenantName": "Acme", "IsTenantAdmin": true,
  "AccountId": "acc_...", "AccountState": "Active", "AdmiralUrl": "https://admiral.example.com",
  "PlanName": "Free", "SubscriptionStatus": "Active",
  "Restricted": false, "PaymentWarning": false, "StateReason": null
}
```

`Restricted` is true when the Admiral tenant is `Suspended` or `PendingDeletion`: the session was opened with
`verify-password` and holds no Admiral credential, so only account, subscription, billing, data and support pages
work; credential and user management return `403`. `StateReason` is the tenant's `StateReason` when restricted.
Routes a restricted session may use: `GET /session`, `POST /session/logout`, `POST /session/logout-all`, `GET /plans`,
the subscription, payment method, billing details and invoice routes, the `/data/...` routes, and the
`/support/...` routes. Everything else answers `403` with a message that the account is suspended.

### Endpoints

| Method and path | Role | Request | Response |
|---|---|---|---|
| `GET /health` | public | | `{ "Status": "Healthy", "Version": "2.0.0" }` |
| `GET /config` | public | | `PortalConfig`: `SignupMode` (`Closed`, `CodeRequired`, `Open`), `BillingEnabled`, `PaymentPublishableKey`, `AppStoreUrl`, `PlayStoreUrl`, `SupportEmail`, `DefaultAdmiralUrl`, `ReleasesUrl`, `DeletionGraceDays` |
| `POST /codes/check` | public | `{ Code }` | `{ Valid, PlanName }` |
| `POST /signup` | public | `{ Email, FirstName, LastName, Password, TenantName, Code }` | `202 { Message }`; sends a verification email. `Code` may be null or missing in `Open` mode; `403` in `Closed` mode. An email that already owns an account gets a different email and the same answer |
| `POST /signup/resend` | public | `{ Email }` | `202` |
| `POST /signup/verify` | public | `{ Token }` | `SessionInfo`, signed in; provisions the tenant. `410` for a used or expired link, `409` when the code was used up meanwhile, `503` with `Retry-After` when the Admiral failed (retried in the background with the same `Idempotency-Key`) |
| `GET /session` | public | | `SessionInfo` (`SignedIn` false when not signed in, with a `CsrfToken` for the sign-in form) |
| `POST /session/login` | public | `{ Email, Password, TenantId }` | `SessionInfo`; `409 { Tenants: [ { Id, Name } ] }` when the email is in several tenants and `TenantId` is missing |
| `POST /session/logout` | public | | `204`; ends the session if there is one (users and staff) |
| `POST /session/logout-all` | User | | `204`; ends every portal session of the user |
| `POST /password/forgot` | public | `{ Email }` | `202` always |
| `POST /password/reset` | public | `{ Token, NewPassword }` | `204` |
| `PUT /account/profile` | User | `{ FirstName, LastName }` | `SessionInfo` |
| `PUT /account/password` | User | `{ CurrentPassword, NewPassword }` | `204` |
| `POST /account/email` | User | `{ NewEmail, Password }` | `202`; sends a verification email to the new address |
| `POST /account/email/verify` | public | `{ Token }` | `204` |
| `GET /harbor/downloads` | public | | `{ Version, ReleaseUrl, PublishedUtc, Assets: [ { Os, Arch, Kind, Name, Url, SizeBytes } ], ChecksumsUrl, FetchedUtc }`; `Os` is `macOS`, `Windows` or `Linux`. When GitHub fails, `Assets` is empty and `ReleaseUrl` is the releases page |
| `GET /users` | TenantAdmin | | `[ { Id, Email, FirstName, LastName, IsTenantAdmin, Active, CreatedUtc } ]` |
| `PUT /users/{id}` | TenantAdmin | `{ Active, IsTenantAdmin }` | the user |
| `GET /invitations` | TenantAdmin | | `[ { Id, Email, IsTenantAdmin, CreatedUtc, ExpiresUtc, AcceptedUtc } ]` |
| `POST /invitations` | TenantAdmin | `{ Email, FirstName, LastName, IsTenantAdmin }` | the invitation; sends an email |
| `DELETE /invitations/{id}` | TenantAdmin | | `204` |
| `GET /invitations/lookup?token=` | public | | `{ Email, TenantName, ExpiresUtc }` |
| `POST /invitations/accept` | public | `{ Token, FirstName, LastName, Password }` | `SessionInfo`, signed in |
| `GET /executives` | User | | `{ BuiltInName, Others }`: the name of the tenant's built-in executive and how many others the person can talk to, read with the person's session for Getting started. `403` in a restricted session |
| `GET /credentials` | User | | `[ { Id, Name, Active, CreatedUtc, UserId, UserEmail } ]` (tenant admins see the tenant's) |
| `POST /credentials` | User | `{ Name }` | `{ Id, Name, BearerToken }` (the only time the token is returned) |
| `DELETE /credentials/{id}` | User | | `204` |
| `GET /plans` | public | | `[ { Name, DisplayName, Description, MonthlyPriceCents, Currency, Entitlements, Public } ]`; public plans only, except for staff, who also get non-public plans |
| `GET /subscription` | User | | `{ PlanName, Status, CurrentPeriodEndUtc, CancelAtPeriodEnd, Entitlements, Usage, PaymentWarning, GraceEndsUtc }`; `Status` is `Active`, `Trialing`, `PastDue`, `Unpaid`, `Canceled` |
| `POST /subscription/change` | TenantAdmin | `{ PlanName }` | the subscription; `402 { Message }` when a paid plan needs a payment method; `400` for a non-public plan or when billing is off |
| `POST /subscription/cancel` | TenantAdmin | | the subscription (cancels at period end); `400` when billing is off |
| `POST /subscription/resume` | TenantAdmin | | the subscription; `400` when billing is off |
| `GET /payment-methods` | TenantAdmin | | `[ { Id, Brand, Last4, ExpMonth, ExpYear, IsDefault } ]` |
| `POST /payment-methods/setup` | TenantAdmin | | `{ ClientSecret, PublishableKey }` for the provider's hosted card fields |
| `POST /payment-methods/{id}/default` | TenantAdmin | | `204` |
| `DELETE /payment-methods/{id}` | TenantAdmin | | `204` |
| `GET /billing/details` | TenantAdmin | | `{ Name, Email, Line1, Line2, City, State, PostalCode, Country, TaxId }` |
| `PUT /billing/details` | TenantAdmin | same | same |
| `GET /invoices` | TenantAdmin | | `[ { Id, Number, Status, AmountDueCents, AmountPaidCents, Currency, CreatedUtc, PeriodStartUtc, PeriodEndUtc, PdfUrl, HostedUrl } ]` |
| `POST /webhooks/payments` | public, signature checked | provider event | `200` |
| `GET /data/exports` | TenantAdmin | | `[ TenantExport ]` |
| `POST /data/exports` | TenantAdmin | | `TenantExport` |
| `GET /data/exports/{id}/download` | TenantAdmin | | the zip, streamed from the Admiral (a restricted session downloads with the provisioning credential) |
| `GET /data/deletion` | TenantAdmin | | `{ Requested, RequestedUtc, PurgeAfterUtc, Cancelled, Completed }` |
| `POST /data/deletion` | TenantAdmin | `{ ConfirmTenantName, Password }` | the deletion status; the tenant becomes `PendingDeletion` with `DeletionScheduledUtc` after the grace period. `400` when the name does not match exactly, `403` for a wrong password (checked with `verify-password`) |
| `DELETE /data/deletion` | TenantAdmin | | `204`; cancels during the grace period |
| `GET /support/cases` | User | | `[ SupportCase ]` (tenant admins see the tenant's) |
| `POST /support/cases` | User | `{ Category, Subject, Description, IncludeDiagnostics }` | `SupportCase` |
| `GET /support/cases/{id}` | User | | `SupportCase` with `Messages` and `Attachments` |
| `POST /support/cases/{id}/messages` | User | `{ Body }` | the message; the case becomes `WaitingOnSupport` (this reopens a `Closed` case) |
| `POST /support/cases/{id}/attachments` | User | `{ FileName, ContentType, DataBase64 }` (5 MB limit) | `{ Id, FileName, ContentType, SizeBytes }` |
| `GET /support/cases/{id}/attachments/{attachmentId}` | User | | the file |
| `POST /support/cases/{id}/close` | User | | `SupportCase` |
| `POST /staff/session/login` | public | `{ Email, Password }` | `SessionInfo` with `IsStaff` true |
| `GET /staff/codes` | Staff | | `[ { Id, Label, PlanName, MaxUses, Uses, ExpiresUtc, Active, CreatedUtc, CreatedBy } ]` |
| `POST /staff/codes` | Staff | `{ Label, PlanName, MaxUses, ExpiresUtc }` | the code with `Code` (shown once); `MaxUses` null is unlimited; the portal sends `ExpiresUtc` as the end of the chosen day |
| `DELETE /staff/codes/{id}` | Staff | | `204` (deactivates) |
| `GET /staff/accounts?search=&pageNumber=&pageSize=` | Staff | | paged `Account` |
| `GET /staff/accounts/{id}` | Staff | | `AccountDetail`: `Account` with `Subscription`, `Usage` and `AuditEntries` (recent) |
| `PUT /staff/accounts/{id}/state` | Staff | `{ State, Reason }` | `AccountDetail`; `State` is `Active` or `Suspended` (`400` otherwise). A staff suspension is not lifted by a payment |
| `PUT /staff/accounts/{id}/plan` | Staff | `{ PlanName }` | `AccountDetail`; any plan, public or not |
| `GET /staff/support/cases?status=` | Staff | | `[ SupportCase ]` |
| `GET /staff/support/cases/{id}` | Staff | | `SupportCase` with `Messages` (internal notes included) and `Attachments` |
| `GET /staff/support/cases/{id}/attachments/{attachmentId}` | Staff | | the file |
| `PUT /staff/support/cases/{id}` | Staff | `{ Status, AssignedTo }` | `SupportCase` |
| `POST /staff/support/cases/{id}/messages` | Staff | `{ Body, Internal }` | the message |
| `GET /staff/audit?accountId=&pageNumber=&pageSize=` | Staff | | paged `AuditEntry` |

Paged responses are `{ "PageNumber": 1, "PageSize": 25, "TotalPages": 4, "TotalRecords": 80, "Objects": [ ... ] }`.

`AuditEntry`: `{ Id, AccountId, ActorType, ActorId, ActorEmail, Actor, Action, Detail, IpAddress, CreatedUtc }`.

`SupportCase`: `Id` (`sup_`), `AccountId`, `TenantId`, `UserId`, `UserEmail`, `Category` (`Account`, `Billing`,
`Harbor`, `MobileApp`, `Bug`, `Other`), `Subject`, `Description`, `Status` (`Open`, `WaitingOnCustomer`,
`WaitingOnSupport`, `Closed`), `AssignedTo`, `Diagnostics` (when the person asked to include them), `CreatedUtc`,
`LastUpdateUtc`, and in detail `Messages` (`Id`, `Author`, `FromStaff`, `Body`, `CreatedUtc`, and `Internal` only on
internal notes, which only staff receive) and `Attachments`. A user sees their own cases, a tenant admin the tenant's,
staff all; another user's case is `404`. A staff reply sets `WaitingOnCustomer` and emails the customer.

`Account`: `Id` (`acc_`), `TenantId`, `TenantName`, `AdmiralId`, `OwnerUserId`, `OwnerEmail`, `PlanName`, `State` (`Active`,
`Suspended`, `PendingDeletion`, `Deleted`), `StateReason`, `StaffHold`, `SubscriptionStatus`, `CreatedUtc`, `LastUpdateUtc`.

## Runtime layout

| | Admiral | Dashboard | Proxy | Onboarding |
|---|---|---|---|---|
| Image | `jchristn77/armada-server:v2.0.0` | `jchristn77/armada-dashboard:v2.0.0` | `jchristn77/armada-proxy:v2.0.0` | `jchristn77/armada-onboarding:v2.0.0` |
| Ports | 7890 (REST, WebSocket, Harbor link), 7891 (MCP) | 8080 | 7893 | 7895 (API and portal) |
| Health | `GET /api/v1/status/health` | `GET /dashboard/` | `GET /proxy-api/v1/status/health` | `GET /api/v1/health` |
| Settings | `/app/data/settings.json` | env `ARMADA_SERVER_URL` | `/config/proxysettings.json`, named by env `ARMADA_PROXY_SETTINGS_FILE` | `/app/data/onboarding.json`, or env `ARMADA_ONBOARDING_SETTINGS` |
| Data | `/app/data` | none | `/app/data` (scratch: login rate-limit state, logs) | `/app/data` (settings, SQLite database, logs, email outbox); support attachments are in the database |
| User | UID 1654 | nginx-unprivileged | UID 1654 | UID 1654 |
| Replicas | exactly 1 | any | 1, unless the ingress pins each client to a pod (tunnels live in one pod's memory) | any with PostgreSQL; 1 with SQLite |

Onboarding environment variables (override `onboarding.json`): `ARMADA_ONBOARDING_ADMIRAL_URL`,
`ARMADA_ONBOARDING_ADMIRAL_TOKEN` (the provisioning credential's bearer token), `ARMADA_ONBOARDING_DB_TYPE` (`Sqlite` or
`Postgresql`), `ARMADA_ONBOARDING_DB_CONNECTION`, `ARMADA_ONBOARDING_PUBLIC_URL`, `ARMADA_ONBOARDING_SMTP_HOST`,
`ARMADA_ONBOARDING_SMTP_PORT`, `ARMADA_ONBOARDING_SMTP_USERNAME`, `ARMADA_ONBOARDING_SMTP_PASSWORD`,
`ARMADA_ONBOARDING_SMTP_FROM`, `ARMADA_ONBOARDING_PAYMENT_SECRET_KEY`, `ARMADA_ONBOARDING_PAYMENT_PUBLISHABLE_KEY`,
`ARMADA_ONBOARDING_PAYMENT_WEBHOOK_SECRET`, `ARMADA_ONBOARDING_STAFF_EMAIL`, `ARMADA_ONBOARDING_STAFF_PASSWORD` (seeds
the first staff account on an empty database), `ARMADA_ONBOARDING_ENCRYPTION_KEY` (base64 AES-256 key; generated and
kept in the database when unset), `ARMADA_ONBOARDING_HOSTNAME`, `ARMADA_ONBOARDING_PORT`,
`ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL`, `ARMADA_ONBOARDING_SIGNUP_MODE`, `ARMADA_ONBOARDING_DEFAULT_PLAN`,
`ARMADA_ONBOARDING_FREE_PLAN` (JSON), `ARMADA_ONBOARDING_PAID_PLANS` (JSON array), `ARMADA_ONBOARDING_SUPPORT_EMAIL`,
`ARMADA_ONBOARDING_APP_STORE_URL`, `ARMADA_ONBOARDING_PLAY_STORE_URL`, `ARMADA_ONBOARDING_GITHUB_REPOSITORY`,
`ARMADA_ONBOARDING_DELETION_GRACE_DAYS`, `ARMADA_ONBOARDING_PAST_DUE_GRACE_DAYS`, `ARMADA_ONBOARDING_SESSION_HOURS`,
`ARMADA_ONBOARDING_RUN_JOBS`, `ARMADA_ONBOARDING_DEBUG`. See [ONBOARDING.md](ONBOARDING.md#environment-variables).

With several onboarding replicas (PostgreSQL only), sessions, attachments, job leases (`job_leases`), webhook event
ids and the generated encryption key are shared through the database; background jobs run under a lease so one
replica runs each job at a time. Rate limits are per replica.

### Harbor release assets

`GET /harbor/downloads` reads `https://api.github.com/repos/jchristn/Armada/releases/latest` (repository
configurable) and keeps the Harbor assets by name, `armada-harbor-<version>-...`:

| Asset name | `Os` | `Arch` | Kind |
|---|---|---|---|
| `armada-harbor-<v>-osx-arm64.dmg` | macOS | arm64 | dmg |
| `armada-harbor-<v>-osx-x64.dmg` | macOS | x64 | dmg |
| `armada-harbor-<v>-win-x64.exe` | Windows | x64 | installer |
| `armada-harbor-<v>-win-arm64.exe` | Windows | arm64 | installer |
| `armada-harbor_<v>_amd64.deb` | Linux | x64 | deb |
| `armada-harbor_<v>_arm64.deb` | Linux | arm64 | deb |
| `armada-harbor-<v>-1.x86_64.rpm` | Linux | x64 | rpm |
| `armada-harbor-<v>-1.aarch64.rpm` | Linux | arm64 | rpm |

Each asset in the response also carries `Kind`. Other assets (the Admiral, the CLI, the VS Code extension,
`SHA256SUMS`) are not listed; `SHA256SUMS` is linked as `ChecksumsUrl` when present.
