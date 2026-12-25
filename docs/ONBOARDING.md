# Armada.Onboarding

`Armada.Onboarding` is the hosted sign-up and account service. It runs in front of one or more Armada Admirals and
serves the onboarding portal (`src/Armada.Onboarding/portal`) and its REST API on one port. People sign up, verify
their email, and get a tenant on an Admiral with themselves as tenant admin; from then on they manage users,
credentials, their plan and payment, data exports, account deletion and support cases in the portal. Staff manage
sign-up codes, accounts, the support queue and the audit log.

The REST API is specified in [HOSTED_PLATFORM_CONTRACT.md](HOSTED_PLATFORM_CONTRACT.md#onboarding-service-api). For
running it on Kubernetes next to the Admiral, see [KUBERNETES.md](KUBERNETES.md).

- [How it works](#how-it-works)
- [Running it](#running-it)
- [Settings](#settings)
- [Environment variables](#environment-variables)
- [Admiral setup](#admiral-setup)
- [Staff accounts](#staff-accounts)
- [Payments (Stripe)](#payments-stripe)
- [Email](#email)
- [Background jobs](#background-jobs)
- [Running more than one replica](#running-more-than-one-replica)
- [Security](#security)
- [Limitations](#limitations)

## How it works

- **Sign-up.** `POST /api/v1/signup` checks the sign-up mode and code and emails a verification link
  (`/verify?token=...`, valid 24 hours). Nothing is created on the Admiral yet, and a code is not used up yet. When
  the link is opened, the service claims the pending sign-up, uses the code once (a conditional update, so a code
  with `MaxUses` 3 admits exactly three sign-ups however many arrive at once), and creates the tenant, its owner and
  entitlements on the Admiral with an `Idempotency-Key` of `onboarding-<pending sign-up id>`. If the Admiral fails,
  the sign-up stays pending, the browser gets `503` with `Retry-After`, and the provisioning job retries it with the
  same key, so a retry never makes a second tenant.
- **Sign-in.** The portal signs people in with their Armada email and password. When the email belongs to users in
  several tenants, sign-in answers `409` with the tenants to pick from. The Admiral session token is kept on the
  server (encrypted in the sessions table) and never sent to the browser; the browser holds only the session cookie.
- **Suspended tenants.** When the Admiral answers `403` for a suspended or pending-deletion tenant, the service checks
  the password with `POST /api/v1/users/verify-password` and opens a *restricted* session: subscription, plans,
  payment methods, billing details, invoices, data export and deletion, and support work; profile changes, users,
  invitations and credentials answer `403`. `GET /api/v1/session` reports `Restricted` and `StateReason`.
- **Accounts.** Each tenant has one account row (`acc_`) with its plan, state and owner. Account state follows the
  Admiral tenant state: `Active`, `Suspended`, `PendingDeletion`, and `Deleted` after the purge.
- **Address for other agents.** The account page shows where other agents reach the tenant's exposed employees over A2A:
  the Admiral's `PublicUrl` from the settings below, then `/a2a/<tenant>` ([A2A_API.md](A2A_API.md)).

## Running it

### Docker

```bash
docker build -f src/Armada.Onboarding/Dockerfile -t armada-onboarding .
docker run -d --name armada-onboarding -p 7895:7895 -v onboarding-data:/app/data \
  -e ARMADA_ONBOARDING_ADMIRAL_URL=http://armada-server:7890 \
  -e ARMADA_ONBOARDING_ADMIRAL_TOKEN=<provisioning credential> \
  -e ARMADA_ONBOARDING_PUBLIC_URL=https://portal.example.com \
  -e ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL=https://admiral.example.com \
  -e ARMADA_ONBOARDING_STAFF_EMAIL=ops@example.com \
  -e ARMADA_ONBOARDING_STAFF_PASSWORD=<12 or more characters> \
  armada-onboarding
```

The image builds the portal (`npm ci && npm run build` in `src/Armada.Onboarding/portal`) and serves it from
`/app/portal`. It runs as UID 1654, listens on 7895, keeps its settings, SQLite database, logs and email outbox in
`/app/data` (mount a volume there), and has a healthcheck on `GET /api/v1/health`. `ARMADA_ONBOARDING_SETTINGS`
is set to `/app/data/onboarding.json`.

The published image is `jchristn77/armada-onboarding`. `build-onboarding.sh <tag>` (or `.bat`) at the repository root
builds it for `linux/amd64` and `linux/arm64/v8`, pushes `<tag>` and `latest`, and pulls them back; `build-all` runs
it after the proxy image.

### From source

```bash
cd src/Armada.Onboarding/portal && npm ci && npm run build && cd ../../..
dotnet run --project src/Armada.Onboarding
```

Without a portal build the service still runs and answers the API; `/` shows a "Portal not built" page.

## Settings

Settings are read from `onboarding.json`: the path in `ARMADA_ONBOARDING_SETTINGS`, else `data/onboarding.json` next
to the binary (`/app/data/onboarding.json` in the container). On first run the file is written with defaults
and **without secrets** (tokens, passwords and keys that came from the environment are not written). Environment
variables always override the file. Relative paths (the SQLite file, `outbox`, `logs`) are under the settings file's
folder; `PortalDirectory` is relative to the binary.

| Setting | Default | Meaning |
|---|---|---|
| `Hostname`, `Port` | `*`, `7895` | Listener |
| `PublicUrl` | `http://localhost:7895` | The portal's public URL; used in email links. `https` turns on `Secure` cookies and HSTS |
| `Database.Type` | `Sqlite` | `Sqlite` or `Postgresql` |
| `Database.ConnectionString` | `Data Source=onboarding.db` | Connection string |
| `Admirals` | one `adm_default` at `http://localhost:7890` | Admirals that take sign-ups: `BaseUrl` (internal), `PublicUrl` (shown to users), `SysadminToken`, `AcceptingSignups` |
| `SignupMode` | `CodeRequired` | `Closed`, `CodeRequired` or `Open` |
| `DefaultPlan` | `Free` | Plan for sign-ups whose code names none |
| `FreePlan` | Free: 3 users, 4 captains, 1 Harbor, 10 vessels, 2 concurrent missions, 30 days of retention | Seeded at start |
| `Payments.SecretKey`, `PublishableKey`, `WebhookSecret` | null | Stripe keys; billing is on when `SecretKey` is set |
| `Payments.PaidPlans` | `[]` | Paid plans (`Name`, `DisplayName`, `MonthlyPriceCents`, `ProviderPriceId`, `Public`, `Entitlements`), seeded when billing is on |
| `Email.SmtpHost`, `SmtpPort`, `SmtpUsername`, `SmtpPassword`, `SmtpUseTls`, `From`, `FromName` | no host, 587 | SMTP; with no host, mail goes to the outbox folder |
| `Email.OutboxDirectory` | `outbox` | Where `.eml` files go when SMTP is not set |
| `SupportEmail` | null | Gets new-case notifications; shown in the portal |
| `AppStoreUrl`, `PlayStoreUrl` | null | Mobile app links on Getting started |
| `GitHubRepository`, `GitHubApiUrl`, `ReleasesCacheMinutes` | `jchristn/Armada`, GitHub, 10 | Harbor downloads |
| `SessionLifetimeHours` | 12 | Sliding session lifetime |
| `VerificationTokenHours`, `OneTimeTokenMinutes`, `InvitationDays` | 24, 60, 7 | Link lifetimes (sign-up; reset and email change; invitations) |
| `DeletionGraceDays` | 14 | Days between a deletion request and the purge |
| `PastDueGraceDays` | 7 | Days a past-due account stays active before it is suspended |
| `AttachmentMaxBytes` | 5242880 | Support attachment limit |
| `RateLimits` | sign-in 10/15 min, sign-up 5/h, code check 10/15 min, password forgot 5/h, support case 10/h | Per client address |
| `JobIntervalSeconds`, `ReconciliationHourUtc`, `RunJobs` | 60, 3, true | Background jobs |
| `EncryptionKey` | null | Base64 AES-256 key for secrets at rest; generated and kept in the database when empty |
| `PortalDirectory`, `LogDirectory`, `DebugLogging` | `portal`, `logs`, false | Files and logging |

## Environment variables

Every production setting can come from the environment, so a Kubernetes deployment needs no settings file.
Invalid values (a port that is not a number, an unknown mode, bad JSON) stop the service at start with a message
naming the variable.

| Variable | Setting |
|---|---|
| `ARMADA_ONBOARDING_SETTINGS` | Path of `onboarding.json` |
| `ARMADA_ONBOARDING_HOSTNAME`, `ARMADA_ONBOARDING_PORT` | `Hostname`, `Port` |
| `ARMADA_ONBOARDING_PUBLIC_URL` | `PublicUrl` |
| `ARMADA_ONBOARDING_ADMIRAL_URL` | First Admiral's `BaseUrl` |
| `ARMADA_ONBOARDING_ADMIRAL_TOKEN` | First Admiral's `SysadminToken` (secret) |
| `ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL` | First Admiral's `PublicUrl` |
| `ARMADA_ONBOARDING_DB_TYPE`, `ARMADA_ONBOARDING_DB_CONNECTION` | `Database.Type` (`Sqlite`, `Postgresql`), `Database.ConnectionString` (secret) |
| `ARMADA_ONBOARDING_SMTP_HOST`, `_SMTP_PORT`, `_SMTP_USERNAME`, `_SMTP_PASSWORD`, `_SMTP_FROM` | `Email.*` (password is secret) |
| `ARMADA_ONBOARDING_PAYMENT_SECRET_KEY`, `_PAYMENT_PUBLISHABLE_KEY`, `_PAYMENT_WEBHOOK_SECRET` | `Payments.*` (secret and webhook secret are secrets) |
| `ARMADA_ONBOARDING_PAID_PLANS` | `Payments.PaidPlans` as a JSON array |
| `ARMADA_ONBOARDING_FREE_PLAN` | `FreePlan` as a JSON object |
| `ARMADA_ONBOARDING_SIGNUP_MODE`, `ARMADA_ONBOARDING_DEFAULT_PLAN` | `SignupMode`, `DefaultPlan` |
| `ARMADA_ONBOARDING_SUPPORT_EMAIL` | `SupportEmail` |
| `ARMADA_ONBOARDING_APP_STORE_URL`, `ARMADA_ONBOARDING_PLAY_STORE_URL` | Store links |
| `ARMADA_ONBOARDING_GITHUB_REPOSITORY` | `GitHubRepository` |
| `ARMADA_ONBOARDING_DELETION_GRACE_DAYS`, `ARMADA_ONBOARDING_PAST_DUE_GRACE_DAYS` | Grace periods |
| `ARMADA_ONBOARDING_SESSION_HOURS` | `SessionLifetimeHours` |
| `ARMADA_ONBOARDING_RUN_JOBS` | `RunJobs` (`true`/`false`) |
| `ARMADA_ONBOARDING_DEBUG` | `DebugLogging` |
| `ARMADA_ONBOARDING_ENCRYPTION_KEY` | `EncryptionKey` (secret) |
| `ARMADA_ONBOARDING_STAFF_EMAIL`, `ARMADA_ONBOARDING_STAFF_PASSWORD` | Seed the first staff account (see below) |

Keep the secrets in a secret store (a Kubernetes `Secret`, Docker secrets) rather than in `onboarding.json`.

## Admiral setup

- Create the service's credential on the hosted Admiral with `armada token create --kind provisioning`
  (`ARMADA_ONBOARDING_ADMIRAL_TOKEN`). The service uses
  it for tenant creation, state, entitlements, usage, exports, purge, `verify-password` and user administration on a
  tenant's behalf.
- Turn on `hostedMode` on the Admiral (see [HOSTED_MODE.md](HOSTED_MODE.md)).
- Set the Admiral's `portalUrl` to the onboarding service's public URL (`ARMADA_ONBOARDING_PUBLIC_URL`). The Admiral
  returns it when a suspended tenant tries to sign in, so the mobile app and the dashboard can send the person to the
  portal to fix billing or export data.
- Set `ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL` to the URL users reach the Admiral at (shown on Getting started), when it
  differs from the internal `ARMADA_ONBOARDING_ADMIRAL_URL`.

## Staff accounts

Staff accounts are separate from Armada users and live in the onboarding database. On start, when the `staff_users`
table is empty and both `ARMADA_ONBOARDING_STAFF_EMAIL` and `ARMADA_ONBOARDING_STAFF_PASSWORD` are set, the service
creates that staff account (the password must be at least 12 characters; it is stored as a PBKDF2 hash). Later starts
do nothing, so the variables can stay set; remove the password from the environment once the account exists if you
prefer. Staff sign in at `/staff` in the portal (`POST /api/v1/staff/session/login`) and sign out with
`POST /api/v1/session/logout`.

Staff can create sign-up codes (the code is shown once; only its hash is stored), list and search accounts, suspend
or reactivate an account (only `Active` and `Suspended`; a staff suspension is not lifted by a later payment), move
an account to any plan including non-public ones, work the support queue with internal notes, and read the audit log.

## Payments (Stripe)

Billing is off until `Payments.SecretKey` is set. With billing off, only the free plan exists and plan changes,
cancel and resume answer `400`.

1. In the Stripe dashboard, create a product and a monthly price for each paid plan, and list them in
   `Payments.PaidPlans` (or `ARMADA_ONBOARDING_PAID_PLANS`) with the price id in `ProviderPriceId`.
2. Set the secret key and the publishable key (the portal uses Stripe's card field; card numbers never reach the
   service).
3. Add a webhook endpoint at `https://<portal host>/api/v1/webhooks/payments` for these events:
   `customer.subscription.created`, `customer.subscription.updated`, `customer.subscription.deleted`,
   `invoice.paid`, `invoice.payment_failed`, `invoice.finalized`, `invoice.updated`. Put its signing secret in
   `Payments.WebhookSecret`.

The webhook checks the `Stripe-Signature` header (a wrong or missing signature is `400`), records each event id so a
redelivered event is ignored, and ignores an event older than the state already applied, so events that arrive out of
order cannot undo a newer change. A failure while handling an event removes its record so Stripe's retry handles it.

**Dunning.** A `past_due` or `unpaid` subscription keeps the account active with a payment warning in the portal and
a reminder email once a day; after `PastDueGraceDays` the account and its Admiral tenant are suspended. A canceled
subscription suspends the account. A payment that brings the subscription back to `active` reactivates it (unless
staff suspended it). Every night after `ReconciliationHourUtc` the service compares each subscription with Stripe and
applies any change a missed webhook left behind.

## Email

With `Email.SmtpHost` set, mail goes over SMTP (`SmtpUseTls` for STARTTLS). Without it, each message is written as an
`.eml` file to `Email.OutboxDirectory`, which suits development and tests. Mail failures are logged and never fail the
request that sent them.

Messages: sign-up verification, "already registered" (sent instead of a second account, so sign-up does not reveal
which emails exist), account ready, password reset, password changed, email change verification (to the new address)
and notice (to the old), invitation, payment failed, account suspended and resumed, receipt, deletion requested,
cancelled and completed, and support notifications. Links point at the portal: `/verify?token=`, `/reset?token=`,
`/invite?token=`, `/email/verify?token=`. Bearer tokens are never emailed.

## Background jobs

With `RunJobs` on, a loop runs every `JobIntervalSeconds`:

| Job | What it does |
|---|---|
| `provisioning` | Retries verified sign-ups whose provisioning failed (up to 10 attempts; tries that an unavailable Admiral ended do not count for 7 days), then emails "account ready" |
| `purge` | Purges tenants whose deletion grace period has passed, stores the Admiral's receipt, cancels the Stripe subscription, removes sessions, marks the account `Deleted` and emails the owner. A `404` from the Admiral (its own housekeeping purged the tenant first) counts as done |
| `account-notices` | Emails the account and the tenant's other administrators when an administrator's account was changed from outside the tenant. An address that fails is tried again for 24 hours |
| `dunning` | Payment reminders and suspension after the grace period |
| `sessions` | Deletes expired sessions |
| `reconcile-<yyyyMMdd>` | Once a day after `ReconciliationHourUtc`: compares subscriptions with Stripe |

Each job runs under a lease row in the `job_leases` table, so with several replicas only one runs a job at a time; a
replica that dies loses its lease when it expires (three job intervals, at least 30 seconds).

## Running more than one replica

Run two or more replicas only on PostgreSQL. Everything shared lives in the database: sessions (only a hash of the
cookie token is stored), support attachments, pending sign-ups and their claims, job leases, webhook event ids, and
the generated encryption key (`service_keys`), so `/app/data` can be a per-pod volume or an `emptyDir` holding only
logs and the outbox. Set `ARMADA_ONBOARDING_ENCRYPTION_KEY` explicitly if you want the key outside the database.

Rate limits are kept in memory per replica, so with N replicas a client can make up to N times the configured rate.

## Security

- Session cookie `armada_portal_session`: HttpOnly, `SameSite=Strict`, `Secure` when `PublicUrl` is `https`. Every
  POST, PUT and DELETE from a signed-in session must carry `X-CSRF-Token` with the session's CSRF token.
- Responses carry a Content-Security-Policy (self plus `js.stripe.com` for the card field, `frame-ancestors 'none'`),
  `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, and HSTS on https. No CORS headers are
  sent; the portal is same-origin.
- Passwords are at least 8 characters and not `password`. Tokens in links are random, stored only as SHA-256 hashes,
  single use and short-lived. A password reset ends the user's portal sessions.
- The pending sign-up password and the Admiral session tokens are encrypted at rest with AES-GCM.
- The provisioning token (`SysadminToken`), SMTP password, Stripe keys and encryption key are never logged and never written to the
  default settings file.
- Every account change is written to the audit log with the actor.
- Support attachments are stored in the database, limited in size, and served with `Content-Disposition:
  attachment` and `nosniff`.

## Limitations

- Rate limits are per replica (see above).
- `POST /password/forgot` resets passwords of users who signed up or accepted an invitation through the portal, or
  who own an account; other Admiral users reset their password on the Admiral.
- One plan per account; no proration, coupons or taxes beyond Stripe's own configuration.
