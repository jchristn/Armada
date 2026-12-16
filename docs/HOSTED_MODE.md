# Hosted Mode

Hosted mode (1.8.0) prepares an Admiral to be shared by unrelated tenants who do not trust each other: the accounts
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
  "tenantRateLimit": { "enabled": true, "requestsPerMinute": 600 }
}
```

Restart the Admiral. `GET /api/v1/status/health` then reports `"HostedMode": true`, and the dashboard shows a
**Hosted** badge in the sidebar.

Before you do:

- **Create a global admin user with a strong password** and sign in with it (or with a bearer credential). Hosted mode
  turns off the `apiKey`, so the local `armada` CLI's API key stops working.
- **Create a dedicated global admin user for the onboarding service** and give the service a bearer credential of
  that user (`ARMADA_ONBOARDING_ADMIRAL_TOKEN`). Revoke and replace it like any credential.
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
| `apiKey` | cleared, never generated, never accepted | One shared secret would bypass tenant identity |

Only global admins read or change server settings, in any mode.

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

## Per-tenant request limit

Each tenant's REST and MCP requests share `tenantRateLimit.requestsPerMinute` (default 600, a fixed one-minute
window). Over it, requests answer `429` with `Retry-After`. Global admins and captains' mission-scoped MCP calls are
not counted. The window is kept in memory, per Admiral.

## Tenant lifecycle

These work in any mode and are what the onboarding service uses. See [REST_API.md](REST_API.md#tenant-management).

- `POST /api/v1/tenants` with `Owner`, `CreateCredential` and an `Idempotency-Key`.
- `PUT /api/v1/tenants/{id}/state`: `Suspended` or `PendingDeletion` stops sign-in, credentials and Harbor links
  (live links are closed), and holds the tenant's missions as `TenantSuspended`. A right password on such a tenant
  answers `403` with `AccountState` and `PortalUrl`, so apps can explain it.
- Entitlements limit users, captains, Harbors, vessels, concurrent missions and retention days.
- Usage, data export (7 days), and purge with a receipt. The Admiral purges a `PendingDeletion` tenant when its date
  passes, checking every 5 minutes.

## Limits

- The request limit and the login lockouts are per Admiral process.
- Hosted mode does not isolate tenants' Harbors from each other; each Harbor belongs to one tenant and runs only that
  tenant's work.
- Settings edited through `PUT /api/v1/settings` with `hostedMode` on are forced again on save.
- Battery fixture vessels (`POST /api/v1/battery/runs` with `CreateFixtureVessel`) still create a vessel on the
  Admiral from built-in fixture data; restrict battery runs to global admins if that matters to you.
