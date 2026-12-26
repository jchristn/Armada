# Armada SaaS Platform Plan

This plan adds a hosted sign-up and account platform in front of a deployed Admiral, so the Armada mobile app can be
published in the App Store and Google Play. A new service, `Armada.Onboarding`, onboards users (tenant, user account,
credential), links them to the Harbor downloads, and hosts their account portal: account management, credentials,
subscriptions, payment methods, billing history, data deletion, and support cases.

- [Goals](#goals)
- [Architecture](#architecture)
- [Admiral changes](#admiral-changes)
- [Armada.Onboarding](#armadaonboarding)
- [Kubernetes deployment](#kubernetes-deployment)
- [Mobile app changes](#mobile-app-changes)
- [Security](#security)
- [Phases](#phases)
- [Open questions](#open-questions)

## Goals

- A person can sign up on the web, get a tenant, an owner account and a credential on a hosted Admiral, and sign in
  to the mobile app with that account.
- Sign-ups can be private: they need a sign-up code unless sign-ups are opened.
- The person is led to download Harbor for the machines that have their harnesses, and to connect it.
- The account portal covers account management, credentials, billing, payment cards, billing history, data export
  and deletion, and support cases.
- Paid subscriptions can be added later without changing the Admiral's view of billing: the Admiral is told a
  tenant's state and entitlements and enforces them, and never sees payment data.

## Architecture

```
 Mobile app ─────────────┐
 Admiral dashboard ──────┤ (sign in with the same Armada account)
                         ▼
                 ┌───────────────┐   sysadmin credential   ┌──────────────────────┐
 Browser ──────► │ Armada.       │ ──────── REST ────────► │ Admiral              │
                 │ Onboarding    │                         │ (tenants, users,     │
                 │ (portal + API)│ ◄── payment webhooks ── │  credentials, state, │
                 └───────┬───────┘     (Stripe or other)   │  entitlements)       │
                         │                                 └──────────▲───────────┘
                 Onboarding database                                  │ Harbor link
                 (accounts map, codes,                       Harbor on the user's machines
                  subscriptions, support)
```

- The Admiral stays the only store of identities, passwords and credentials.
- `Armada.Onboarding` calls the Admiral's REST API with a sysadmin credential (a global admin bearer token). It uses
  its own dedicated sysadmin user and credential, so that access can be revoked or audited without touching anyone
  else's.
- `Armada.Onboarding` owns everything commercial and administrative: sign-up codes, subscriptions, invoices, support
  cases, and the mapping from an account to its tenant and Admiral.

## Admiral changes

All of these are reached with the existing authentication, by a sysadmin credential unless noted. `/api/v1/users` and
`/api/v1/credentials` already exist and are used as they are.

### Tenant creation with a real owner

`POST /api/v1/tenants` today always seeds the tenant admin `admin@armada` with a supplied or generated password.

- Add an optional `Owner` object to the request: email, first name, last name, password. When present, that user is
  created as the tenant admin instead of `admin@armada`, and no `admin@armada` user is seeded.
- Add an optional `CreateCredential` flag that creates the owner's first credential and returns its bearer token once
  in the response.
- Tenant, owner and credential are created as one unit: a failure part way removes what was created.
- Accept an `Idempotency-Key` header: a repeated request with the same key returns the first result instead of
  creating a second tenant. Keys are kept for 24 hours.
- Leave the current behavior unchanged when `Owner` is absent.

### Email uniqueness across tenants

Sign-in finds a tenant by email (`POST /api/v1/tenants/lookup`), so on a shared Admiral one email in two tenants is
ambiguous.

- New setting `UniqueEmailAcrossTenants` (default `false`). When `true`, creating or renaming a user to an email
  already used in any tenant fails with `409`.
- Startup with the setting on logs a warning listing existing duplicates.

### Tenant state

- Add `State` to `TenantMetadata`: `Active`, `Suspended`, `PendingDeletion` (enum `TenantStateEnum`).
- `PUT /api/v1/tenants/{id}/state` with a reason. Sysadmin only.
- `Suspended`: sign-in, REST, MCP and WebSocket calls by the tenant's users return a clear "account suspended"
  error; dispatch skips the tenant's missions; Harbor handshakes for the tenant are refused; data is kept.
- `PendingDeletion`: as `Suspended`, and the tenant is purged when its deletion date passes.
- Emit a `tenant.state_changed` event.
- Migration: a `*Schema.cs` adding the column to the tenants table, for SQLite and PostgreSQL.

### Entitlements

- New table `tenant_entitlements` (one row per tenant; a relational row, not a JSON blob): maximum captains, maximum
  Harbors, maximum concurrent missions, maximum users, maximum vessels, black box and mission retention days. A
  missing value means unlimited.
- `GET` and `PUT /api/v1/tenants/{id}/entitlements`. `PUT` is sysadmin only; tenant admins can read their own.
- Enforcement in the service that owns each action: captain, user and vessel creation; Harbor registration at
  handshake; concurrent missions in the admission pipeline (as a typed pending reason, not a failure); retention in
  the retention sweeper.
- Migration: a `*Schema.cs` creating the table, for both providers.

### Tenant usage summary

- `GET /api/v1/tenants/{id}/usage`: counts of users, captains, Harbors, vessels, missions and voyages (total and in a
  date range), token usage totals by runtime and model, and storage used by the black box. Tenant admins can read
  their own.
- Used by the portal's Subscription page, and later for metered billing if a plan needs it.

### Data export and deletion

- `POST /api/v1/tenants/{id}/export` starts an export of the tenant's data (users without password hashes, fleets,
  vessels, missions, voyages, signals, events, black box records) as an archive; `GET` returns its status and a
  download that expires. Tenant admins can export their own tenant.
- `DELETE /api/v1/tenants/{id}?purge=true` removes every row and stored file of the tenant, including the black box,
  docks and logs that carry the tenant id. Sysadmin only. Returns a deletion receipt (counts per table) for the
  portal's records.
- A tenant in `PendingDeletion` is purged by the maintenance loop at its deletion date.

### Hosted mode setting

An Admiral shared by unrelated tenants needs stricter defaults than one used by a single organization. New setting
`HostedMode` (default `false`). When `true`:

- Tenant work never runs on the Admiral host: `requireHarborForLaunch` is forced on, and Ask turns, model probes,
  fleet actions and server rebuilds that would run on the Admiral host are refused for non-sysadmins.
- `harbor.requireAuth` is forced on.
- Tenant admins cannot change global settings; only sysadmins can.
- `AllowSelfRegistration` (`POST /api/v1/onboarding`) is forced off: users join tenants only through invitations.
- The deprecated `ApiKey` setting is refused.
- `UniqueEmailAcrossTenants` is forced on.
- Per-tenant rate limits on REST and MCP calls (new `TenantRateLimitSettings`).
- The dashboard and `/api/v1/status` show that the Admiral runs in hosted mode.

### Tests

- New suites for tenant creation with an owner (atomicity, idempotency), email uniqueness, tenant state enforcement on
  REST, MCP, WebSocket and Harbor link, entitlement enforcement, export, purge, and each hosted mode rule.
- A tenant isolation suite that signs in as a user of tenant A and checks that every REST route, MCP tool and
  WebSocket subscription refuses or hides tenant B's data.
- Update `Database.SchemaSource` and the REST, MCP and client surface tests for the new routes and tables.
- Add the new routes to `Armada.Client` (`client.Tenants`).

## Armada.Onboarding

A new project, `src/Armada.Onboarding`, deployed separately from the Admiral. C#/.NET with Watson for the REST API,
SyslogLogging, `Armada.Client` for calls to the Admiral, and SQLite or PostgreSQL for its own database. The portal is
a web front end served by the same process (React with Vite, matching `Armada.Dashboard`).

### Sign-in

- The Admiral stays the identity store. The portal signs a person in by checking their email and password against
  the Admiral's sign-in endpoint, then issues its own session cookie (HTTP-only, secure, SameSite strict, short
  lifetime with renewal).
- One account works in the mobile app, the Admiral dashboard and the portal.
- Pages that change the tenant (billing, users, deletion) need the tenant admin role. A regular user sees their own
  profile, credentials and support cases.
- Password reset: the portal sends a reset link by email and sets the new password on the Admiral with the sysadmin
  credential after the link is used.

### Sign-up

1. The person enters email, name, password and, depending on `SignupMode`, a sign-up code.
2. The portal checks the code (see [Sign-up codes](#sign-up-codes)) and holds it, without using it up yet.
3. The portal sends a verification email with a link that expires.
4. When the link is used, the portal redeems the code atomically and calls `POST /api/v1/tenants` with the `Owner`
   and an `Idempotency-Key` derived from the pending sign-up. It sets the tenant's entitlements from the plan the
   code grants (or the default plan).
5. The portal records the account (tenant id, Admiral URL, plan) and opens Getting started.

A failure at step 4 leaves the sign-up pending and is retried; the idempotency key prevents duplicate tenants.

### Sign-up codes

- Stored as a SHA-256 hash of the code, with a label, the plan it grants, `MaxUses`, a use count, an expiry, an
  active flag, who created it and when.
- Redemption is a single conditional update: it succeeds only while the code is active, not expired and under
  `MaxUses`.
- Code attempts are rate-limited per IP address and per email.
- `SignupMode` setting: `Closed` (no sign-ups), `CodeRequired` (default), `Open` (no code needed, the default plan).
- Codes are created, listed and deactivated in the staff admin pages; a new code is shown once.

### Portal pages

| Page | Who | Contents |
|---|---|---|
| **Sign up** | Anyone | Form, sign-up code (per `SignupMode`), email verification |
| **Getting started** | Signed in | The Admiral URL to enter in the app, App Store and Google Play links, Harbor downloads, Harbor setup steps, and a "create a Harbor credential" button |
| **Account** | Signed in | Profile (name), password change, email change with re-verification, sign out of all sessions |
| **Users** | Tenant admin | List, invite (email link that creates the user on accept), deactivate, make or remove tenant admin; limited by the user entitlement |
| **Credentials** | Signed in | Own credentials: list, name, revoke, create (bearer token shown once); tenant admins see all of the tenant's |
| **Subscription** | Tenant admin | Current plan, entitlements, usage against limits, change plan, cancel, resume |
| **Payment methods** | Tenant admin | Add, remove, set default card, through the payment provider's hosted fields |
| **Billing history** | Tenant admin | Invoices and receipts with status, downloadable as PDF; billing address and tax ID |
| **Data** | Tenant admin | Request an export and download it; delete the account (confirmation by typing the tenant name and a fresh password check), a grace period during which it can be cancelled, then purge |
| **Support** | Signed in | Open a case (category, subject, description, attachments), reply, see status and history; optional diagnostics the user agrees to attach (Admiral version, tenant usage summary, recent failed missions' ids) |
| **Staff admin** | Onboarding staff | Sign-up codes, tenants and their state, plan overrides and credits, support queue with assignment and internal notes, audit log |

### Harbor downloads

- The server reads GitHub's latest release for the Armada repository through the releases API, caches it for about
  10 minutes, and picks the installer for each OS and architecture by asset name.
- The page detects the visitor's OS and shows that download first, the others below, and always a link to the
  releases page.
- If the GitHub call fails, the page shows the releases page link only.
- Setup steps after download: create a Harbor credential (shown once), put it in the Harbor's `AccessKey`, and set
  the link URL of the hosted Admiral.

### Billing (later phase, designed now)

- Payment provider: Stripe (or another with hosted card fields, subscriptions, invoices and webhooks). Card numbers
  never reach the onboarding server, which keeps PCI scope to the provider's hosted fields.
- Plans are defined in the onboarding database: name, price id at the provider, and the entitlements the plan grants.
- Provider webhooks (signature checked, processed once each by event id) update the subscription record. The
  onboarding service then pushes the tenant state and entitlements to the Admiral:
  - active or trialing: `Active` with the plan's entitlements;
  - past due: `Active`, with a warning banner and reminder emails, for a grace period;
  - unpaid after the grace period, or cancelled at period end: `Suspended`;
  - resumed: `Active` again.
- A nightly reconciliation compares the provider's subscriptions, the onboarding records and the Admiral's tenant
  state, and fixes or reports differences.
- The Admiral never stores payment data, prices or invoices.
- Until billing ships, the subscription record exists with plan `Free` or the plan a sign-up code grants, so no data
  migration is needed later.

### Onboarding database

| Table | Contents |
|---|---|
| `accounts` | Account id, tenant id, Admiral id, owner email, plan, created, state |
| `admirals` | Admiral id, base URL, region, sysadmin credential reference (the secret itself in a secret store or encrypted setting), accepting sign-ups |
| `pending_signups` | Email, name, code reference, verification token hash, expiry, idempotency key, attempts |
| `signup_codes` | As described above |
| `plans` | Name, provider price id, entitlements |
| `subscriptions` | Account, plan, provider customer and subscription ids, status, current period, cancel at period end |
| `invoices` | Mirror of provider invoices for the history page: number, amount, currency, status, PDF URL, dates |
| `support_cases`, `support_messages`, `support_attachments` | Cases, the conversation, files |
| `deletion_requests` | Account, requested by, requested at, purge date, cancelled, completed, receipt |
| `audit_log` | Who did what to which account, from staff and portal actions |
| `staff_users` | Onboarding staff accounts and roles |

The `admirals` table lets accounts be spread over several Admirals (by region or capacity) later; at first there is
one row.

### Email

- Transactional email through a provider (verification, password reset, invitations, receipts, payment problems,
  suspension notice, deletion confirmation, support replies).
- Templates kept in the project; no em-dashes in generated text.

### Settings

`onboarding.json`: listener and TLS, database, Admiral entries, `SignupMode`, default plan, email provider, payment
provider keys and webhook secret, GitHub repository for releases, app store URLs, session lifetime, rate limits,
deletion grace period, support attachment limits.

### Tests

- A test suite in `Test.Shared` (and run by `Test.Automated`) that runs the onboarding service against an isolated
  Admiral, as `Armada.Gate` does: sign-up with and without codes, code exhaustion under concurrent redemption,
  verification expiry, idempotent provisioning after a simulated failure, suspension and resume, export and purge.
- Webhook handling with recorded provider events, including duplicates and out-of-order delivery.
- Portal front end tests in the same style as `Armada.Dashboard` (`npm run test:run`).

### Deployment

- Dockerfile and compose entries alongside the Admiral's, Kubernetes manifests (see
  [Kubernetes deployment](#kubernetes-deployment)), a deploy script, and a section in `docs/` (new
  `docs/ONBOARDING.md`).
- The onboarding service and the Admiral on separate hosts or containers; the sysadmin credential only on the
  onboarding host.

## Kubernetes deployment

The hosted platform (Admiral, dashboard, proxy, onboarding service, and optionally PostgreSQL) gets Kubernetes
artifacts in three top-level folders. `k8s/` is the base for any cluster; `minikube/` and `k3s/` are Kustomize
overlays that reference `../k8s` and change only what their cluster needs. Each folder has a `README.md` and
`.sh`/`.bat` scripts, as `docker/` does.

### Constraints that shape the manifests

- **One Admiral replica.** Only `AdmiralService` runs a dispatch pass, and SQLite allows one writer, so the Admiral is
  a `StatefulSet` (or `Deployment` with `strategy: Recreate`) with `replicas: 1` and a `PersistentVolumeClaim` for its
  data directory (database, logs, black box, docks). Never an autoscaler on it.
- **Onboarding is stateless** (its state is in its database), so it is a `Deployment` that can run 2 or more
  replicas behind a `Service`, with a `PodDisruptionBudget` and an optional `HorizontalPodAutoscaler`. This needs
  PostgreSQL for the onboarding database; one replica with SQLite on a volume is the minimal option.
- **WebSockets.** The Harbor link, the dashboard's WebSocket and the proxy tunnel need the ingress to pass upgrades
  and to keep idle connections open (timeouts of an hour or more).
- **Two Admiral ports.** REST (7890) and MCP (7891) are both exposed; `harbor.advertisedMcpBaseUrl` must be the
  externally reachable MCP URL, set from the overlay.
- **Secrets stay in Secrets.** The onboarding service's sysadmin credential, payment provider keys and webhook secret,
  email provider key, and database passwords are Kubernetes `Secret`s referenced by the pods, never in a `ConfigMap`
  or in the repository. Each folder ships a `secrets.example.yaml` with placeholders only.

### Action items

- [ ] **K8S-1** `k8s/` base (Kustomize):
  - `kustomization.yaml`, `namespace.yaml` (`armada`).
  - Admiral: `StatefulSet` with `replicas: 1`, a `volumeClaimTemplate` for `/app/data`, a `ConfigMap` holding
    `armada.json` (hosted mode on), readiness and liveness probes on `/api/v1/status/health`, resource requests and
    limits, non-root `securityContext`; `Service` for ports 7890 and 7891.
  - Dashboard: `Deployment` and `Service` (the `armada-dashboard` image).
  - Proxy: `Deployment`, `Service`, `ConfigMap` for its settings.
  - Onboarding: `Deployment` (2 replicas), `Service`, `ConfigMap` for `onboarding.json`, `Secret` references,
    `PodDisruptionBudget`, optional `HorizontalPodAutoscaler`, probes on its health endpoint.
  - PostgreSQL (optional component, `k8s/components/postgres/`): `StatefulSet` with a `PersistentVolumeClaim`,
    `Service`, `Secret`; the Admiral and onboarding overlays can point at it or at a managed database instead.
  - `Ingress` with TLS (`cert-manager` annotations as a commented option) and host rules for the Admiral (REST,
    MCP, WebSocket), dashboard, proxy and onboarding portal; WebSocket and timeout annotations for ingress-nginx.
  - `NetworkPolicy`: only the onboarding pods and the ingress controller reach the Admiral; only the onboarding pods
    reach the onboarding database; the Admiral's database reachable only from the Admiral.
  - `secrets.example.yaml` with placeholders, and image tags pinned to `v1.8.0` like the compose files.
- [ ] **K8S-2** `minikube/` overlay for local development and testing:
  - `kustomization.yaml` that uses `../k8s`, single onboarding replica, SQLite for both services (no PostgreSQL),
    smaller resource requests, `NodePort` services or `minikube tunnel` instructions, `imagePullPolicy: Never` for
    images built locally.
  - Scripts: `minikube/start.sh|.bat` (start minikube with enough memory, enable the `ingress` addon, build or
    `minikube image load` the images, create secrets from a local file, `kubectl apply -k`), `minikube/stop.sh|.bat`,
    `minikube/reset.sh|.bat` (delete the namespace and volumes), and `minikube/urls.sh|.bat` that prints the
    Admiral, dashboard and portal URLs.
  - A `README.md` with the steps, how to connect a Harbor on the host to the Admiral in minikube, and how to point
    the mobile app at it.
- [ ] **K8S-3** `k3s/` overlay for a small self-hosted cluster:
  - `kustomization.yaml` that uses `../k8s` with the `local-path` storage class, a Traefik `IngressRoute` (or
    `Ingress` with Traefik annotations) in place of the ingress-nginx annotations, and a Traefik `Middleware` for
    long-lived WebSocket connections.
  - Optional `cert-manager` `ClusterIssuer` example for Let's Encrypt.
  - Scripts: `k3s/install.sh` (apply, create secrets from a file, wait for rollout), `k3s/upgrade.sh` (change image
    tags, apply, wait; the Admiral's migrations run at startup and SQLite is backed up first), `k3s/backup.sh`
    (copy the Admiral and onboarding data volumes, or `pg_dump` when PostgreSQL is used).
  - A `README.md` with a one-node setup, DNS and TLS, and the Harbor link URL to use.
- [ ] **K8S-4** Validation in tests and CI:
  - A test suite (`Services.KubernetesManifests`) that runs `kubectl kustomize` on `k8s/`, `minikube/` and `k3s/`
    when `kubectl` is installed (skipped otherwise), and checks that the Admiral has exactly one replica and no
    autoscaler, image tags match `Constants.ProductVersion`, no `Secret` in the repository holds a non-placeholder
    value, and every pod runs as non-root.
  - Add the three folders to `Services.ReleaseVersion`, so a version bump updates their image tags.
  - Schema validation with `kubeconform` in the release workflow.
  - A smoke run on minikube: `minikube/start.sh`, sign up through the portal with a code, sign in to the Admiral
    with the new account, connect a Harbor, and run one mission.
- [ ] **K8S-5** Documentation: `docs/KUBERNETES.md` (architecture on a cluster, the one-replica rule, storage,
  ingress and WebSockets, secrets, upgrades, backups, choosing among the three folders), links from `README.md`,
  `docs/ONBOARDING.md` and `docs/RELEASING.md`, and the image tags in the version bump list.

## Mobile app changes

- **Sign up**: on the server screen, a "Create an account" link to the portal's sign-up page (opened in the browser).
- **Hosted Admiral default**: an option to use the hosted Admiral's URL without typing it.
- **Delete account**: an item in More that opens the portal's Data page. Apple requires account deletion to be
  reachable from inside an app that supports account creation.
- **Suspended account**: a clear screen when the Admiral reports the tenant suspended, with a link to the portal's
  Subscription page.
- **No purchases in the app**: the app only signs in; plans and billing live on the portal, which avoids in-app
  purchase requirements. Check each store's current rules for linking to external purchases before billing ships.
- **Store review**: point the review notes at the demo Admiral from `Armada.DemoSeed` (`docs/DEMO_ADMIRAL.md`).

## Security

- The onboarding service's sysadmin credential belongs to a dedicated sysadmin user, is stored encrypted or in a
  secret store, never logged, and can be rotated by creating a new credential, updating the setting, and revoking the
  old one.
- Every call the onboarding service makes to the Admiral is written to its audit log with the account it was for.
- Session cookies are HTTP-only, secure and SameSite strict; state-changing portal requests carry a CSRF token.
- Rate limits on sign-in, sign-up, code attempts, password reset and support case creation.
- Bearer tokens are shown once and never emailed.
- Account deletion needs a fresh password check; the purge receipt is kept, the data is not.
- A security review of the Admiral in hosted mode (tenant isolation across REST, MCP, WebSocket, Harbor link, the
  black box and file storage) before sign-ups open to anyone beyond invited testers.

## Phases

1. **Admiral**: tenant creation with an owner, idempotency, email uniqueness, tenant state, hosted mode, the tenant
   isolation suite.
2. **Onboarding, core**: the project, sign-in through the Admiral, sign-up with codes and email verification,
   Getting started with Harbor downloads, Account, Users, Credentials, staff admin for codes and tenants.
3. **Data and support**: Admiral export and purge, the portal's Data page, support cases.
4. **Mobile app and store submission**: sign-up link, delete account, suspended screen, store review notes.
5. **Entitlements**: Admiral table and enforcement, usage summary, the portal's Subscription page with free plans.
6. **Billing**: payment provider, plans, Payment methods, Billing history, webhooks, dunning, reconciliation.

Kubernetes work runs beside the phases: K8S-1 and K8S-2 with phase 2 (so the onboarding service is developed and
tested on minikube), K8S-3 and K8S-4 before sign-ups open beyond invited testers (phase 4), and K8S-5 with each.

## Open questions

- Where the hosted Admiral and onboarding service run, and in how many regions at first.
- Which payment provider, and which plans and limits to launch with.
- How long the deletion grace period and the past-due grace period should be.
- Whether support cases should also go to an external help desk, or stay only in the portal.
- Whether a tenant should be able to bring its own Admiral and use the portal only for billing.
