# Hosted Mode

Hosted mode (2.0.0) prepares an Admiral to be shared by unrelated tenants who do not trust each other: the accounts
created through the onboarding service ([ONBOARDING.md](ONBOARDING.md)), where any person who signs up becomes the
tenant admin of their own tenant. An Admiral used by one organization does not need it.

The rule it enforces: **tenant work never runs on the Admiral's computer, never reads or writes its files, and never
reaches its internal network.** Captains, checks, commands and git run on the tenants' own Harbors
([HARBOR.md](HARBOR.md)); the Admiral coordinates.

## Turning it on

In `settings.json`:

```json
{
  "hostedMode": true,
  "portalUrl": "https://accounts.example.com",
  "tenantRateLimit": { "enabled": true, "requestsPerMinute": 600, "employeeRequestsPerMinute": 3000 }
}
```

Restart the Admiral. `GET /api/v1/status/health` then reports `"HostedMode": true`, and the dashboard shows a
**Hosted** badge in the sidebar.

Before you do:

- **Create a global admin user with a strong password** and sign in with it (`armada login`).
- **Create a dedicated global admin user for the onboarding service** and, as that user, its credential:
  `armada token create --kind provisioning --name onboarding` (`ARMADA_ONBOARDING_ADMIRAL_TOKEN`). It makes the calls
  the portal makes ([the list](HOSTED_PLATFORM_CONTRACT.md#the-provisioning-credential)) and nothing else. A personal token
  cannot give a customer a token.
- **Serve the Admiral over HTTPS** behind a reverse proxy or the Kubernetes ingress ([KUBERNETES.md](KUBERNETES.md)).
  Behind a proxy every client shares the proxy's address, so raise `loginRateLimit.maxFailuresPerAddress`.

## What it forces

Loading or saving settings with `hostedMode` on sets these and logs each change:

| Setting | Forced to | Why |
|---|---|---|
| `requireHarborForLaunch` | `true` | Captains run only on Harbors |
| `harbor.requireAuth` | `true` | A Harbor links only with a tenant's credential |
| `allowSelfRegistration` | `false` | Accounts are created by the onboarding service, which applies sign-up codes and plans |
| `uniqueEmailAcrossTenants` | `true` | Sign-in finds the tenant by email |

The shared `apiKey` setting of 1.x was removed in 2.0.0 in every mode; people sign in with `armada login` or use a
token from `armada token create`. Only global admins read or change server settings, in any mode.

## What it refuses

Most refusals answer `409` with `Data.Code` `HostedModeRefused` (MCP: a Conflict tool error with the same code).
Input that is refused before anything runs answers `400`.

**The Admiral's computer**

- A vessel never resolves to a checkout on the Admiral. Workspace (exec, files, tree, search, terminal), check runs,
  deployment commands, readiness, vessel health, branch and history views and git status need the vessel on a
  connected Harbor of the tenant; without one they answer `409` (`VesselCheckoutUnavailable`). A global admin's vessel
  is no exception.
- Setting a vessel's `LocalPath` or `WorkingDirectory` is `400` for everyone but global admins, on REST, MCP and the
  WebSocket.
- Vessel import, discovery and folder browsing are refused (`409`), global admins included.
- Fleet action command targets on a vessel without a Harbor are skipped (`HarborUnavailable`).
- The merge queue ignores a `TestCommand` sent with an entry by anyone but a global admin, and fails an entry that
  would be processed on the Admiral (`HostedModeRefused`).
- Runtime logins need a `HarborId` for create, update, API key, verify, sign-in, terminal, discover, adopt and import.
  Delete is allowed and skips local cleanup.
- Captain usage capture in `Custom` mode needs a `UsageCaptureHarborId`; captain tool inventories and MCP server probes
  are not run on the Admiral.
- Deleting a vessel removes nothing on disk.
- Background work (landing reconciliation, pull request checks, branch durability) skips anything that would touch a
  local checkout.

**Repository URLs** (always, not only in hosted mode): a `RepoUrl` that starts with `-` or contains whitespace or
control characters is `400`, and every git command passes `--` before URLs and branches. In hosted mode only
`https://`, `ssh://` and `user@host:path` URLs are accepted (`file://`, local paths, `http://`, `git://` and `ext::`
are `400`), and the Admiral does not clone a new vessel to inspect its layout.

**Secrets**

- A secret that runs receive (a registry key, a file or a key pair) lives on the tenant's Harbor. The Admiral
  stores its name, expiry and history, never the value: creating one with a value is `403`, and the person enters it in
  the Harbor app (Status, **Secrets**) or with `armada-harbor --set-secret NAME`. See
  [VAULT.md](VAULT.md#where-a-value-lives).
- A release runs on the tenant's Harbor, from the build to the push. The Admiral builds and publishes nothing, and no shared
  Harbor and no other tenant's is used. See [PUBLISHING.md](PUBLISHING.md#a-release-on-a-harbor).
- The Admiral keeps only what it uses itself: model endpoint keys, GitHub tokens, webhook secrets, credentials of
  peers and of chat connections.
- References to the Admiral's own environment, files, command line tools or identity are refused, global admins
  included; a tenant makes them for its Harbor.

**The internal network**

- A model endpoint whose `BaseUrl` resolves to a loopback, private (RFC 1918, `fc00::/7`), link-local (including cloud
  metadata at `169.254.169.254`), CGNAT, multicast or unspecified address is `400` (`OutboundUrlRefused`), in every
  IPv4 and IPv6 form. An endpoint with `InferenceOptions.RequireHarbor` may name such an address, because only the
  Harbor calls it.
- Validation, health checks, context discovery, probes and black box summaries never call a refused endpoint; it is
  marked unhealthy. Requests that are made re-check the address when connecting (so DNS cannot switch it afterwards)
  and do not follow redirects.
- Deployment health and verification requests go through the same check; a refused URL fails the check run.
- GitHub calls go only to `api.github.com`, and the server's `gitHubToken` is used only for the default tenant.
  Tenants set their own token.

**Chat**

- A connection to [Slack or Teams](CHAT.md) belongs to the tenant that made it. Another tenant gets `404` for it, for its links, for its
  linked accounts and for its posts, and none of them is in its lists, its live events or its doctor. That holds for the operator
  too, who sees only the connections of the operator's own tenant. Only the state of all of them together is in the
  [telemetry](TELEMETRY.md), by provider and without a tenant.
- An app of a workspace is connected once in an installation. A second tenant that has the credentials of the same app is told that the
  app is in use (`app_in_use`), and not by whom.
- A client secret or a token of a chat connection is one of those the Admiral uses itself, so it is stored in the tenant's vault on the
  Admiral.

## Per-tenant request limit

A tenant has two budgets, each a fixed one-minute window. Over a budget, requests answer `429` with `Retry-After`.

| Setting | Default | Counts |
|---|---|---|
| `tenantRateLimit.requestsPerMinute` | 600 | REST and MCP requests of the tenant's people and their tokens. Global admins are not counted |
| `tenantRateLimit.employeeRequestsPerMinute` | 3000 | Calls made with the tokens of employees' runs: missions and executives' turns |

So a busy team of agents cannot keep people out, and people cannot stop the agents. The windows are kept in memory, per
Admiral.

## Executives

A turn of an executive runs on a Harbor of the tenant, like every captain. That includes executives on an API endpoint,
which a self-hosted Admiral runs in its own process. While no Harbor can take it, the turn is refused with the reason or
waits; it never falls back to the Admiral.

## Accounts changed from outside

A global admin of a hosted Admiral cannot reveal a customer's tokens. To keep that rule from being walked around with a
planted account, an administrator's account waits `access.outsideChangeHoldHours` (default 24, 0 to 168) after somebody
outside its tenant created it, promoted it, set its password or turned it on again. While it waits it can neither reveal
a token, lend an approval, choose where a secret is sent, nor run a command on a host such as the tenant's Harbor
(`AccountHeld`, [AUTHORITY.md](AUTHORITY.md#commands-on-hosts)). An administrator the account creates or resets meanwhile waits too.

The tenant is told at once: an `account.changed_from_outside` event reaches its administrators and the account. The
account's address and the tenant's other administrators also get an email. The Admiral has no mailer, so the account
portal sends it within a minute or so. Without a portal no email goes out; the notices stay readable at
`GET /api/v1/account-notices`.

What to expect:

- A password reset by email, an accepted invitation of an administrator, and a promotion made in the portal arrive with the
  portal's credential, so they count as outside. The administrator who resets a password waits a day before revealing a
  token. An administrator who makes the same change in the dashboard causes no wait.
- The first administrator of a new tenant does not wait.
- With `access.outsideChangeHoldHours` at 0 nothing waits and the notices still go out.

**This is a warning to the tenant, not a wall.** An operator who can read the database and the master key, or change the
Admiral's code, is not stopped by it.

## Tenant lifecycle

These work in any mode and are what the onboarding service uses. See [REST_API.md](REST_API.md#tenant-management).

- `POST /api/v1/tenants` with `Owner`, `CreateCredential` and an `Idempotency-Key`.
- `PUT /api/v1/tenants/{id}/state`: `Suspended` or `PendingDeletion` stops sign-in, credentials and Harbor links
  (live links are closed), and holds the tenant's missions as `TenantSuspended`. A right password on such a tenant
  answers `403` with `AccountState` and `PortalUrl`, so apps can explain it.
- [Entitlements](HOSTED_PLATFORM_CONTRACT.md#entitlements) limit users, captains, Harbors, vessels, employees, executives, peers, tool servers,
  secrets, registries, triggers, standing orders, wakes, storage, concurrent missions and retention days.
  The server keeps findings, messages and consults for good. `FindingRetentionDays` deletes findings that many days after they
  closed, with their history and their disputes. `MessageRetentionDays` deletes message threads that have been quiet for that
  many days, and consults finished that long ago. Open findings, frozen threads and unread messages stay.
- Usage, data export (the archive is kept 7 days), and purge with a receipt. The Admiral purges a `PendingDeletion`
  tenant when its date passes, checking every 5 minutes. The onboarding portal reads `GET /api/v1/tenants/{id}/usage`
  and shows employees, executives, wakes, A2A tasks and storage beside their limits, to the customer on the
  Subscription page and to staff on the account page.

## Shadow runs and restores

A [shadow run](RETUNING.md#shadow-runs) runs only on the tenant's own Harbor, never on the Admiral; without a Harbor
captain that can run read only it is refused with `ShadowUnsupported`. The plan's `MaxShadowReplaysPerDay` counts the
replays of the last 24 hours (`TenantLimitExceeded`, limit kind `ShadowReplays`). Restoring a retired employee counts
against `MaxEmployees` like a hire.

## Employees, guards and budgets

- Calls with an employee run's token, messages and consults included, count in the employee budget of the
  [per-tenant request limit](#per-tenant-request-limit), never in its people's budget.
- A tenant has no budget until one of its people sets one. The host sets none for it. See [BUDGETS.md](BUDGETS.md).

## Limits

- The request limit and the login lockouts are per Admiral process.
- Hosted mode does not isolate tenants' Harbors from each other; each Harbor belongs to one tenant and runs only that
  tenant's work.
- Settings edited through `PUT /api/v1/settings` with `hostedMode` on are forced again on save.
- Battery fixture vessels (`POST /api/v1/battery/runs` with `CreateFixtureVessel`) still create a vessel on the
  Admiral from built-in fixture data; restrict battery runs to global admins if that matters to you.
