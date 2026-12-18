# Armada onboarding portal

The web front end of `Armada.Onboarding`: sign-up, Getting started, account, users, credentials, subscription,
billing, data export and deletion, support, and the staff pages. The onboarding service serves the build from
`portal/dist` at `/`, with SPA fallback to `index.html`. The API it calls is "Onboarding service API" in
[docs/HOSTED_PLATFORM_CONTRACT.md](../../../docs/HOSTED_PLATFORM_CONTRACT.md).

React 19, TypeScript, Vite, react-router-dom 7, and Vitest with Testing Library, the same stack and versions as
`src/Armada.Dashboard`. It uses the dashboard's design tokens (colors, light and dark themes, type) and logo.

## Development

Install once per machine (`node_modules` is not committed):

```bash
cd src/Armada.Onboarding/portal
npm ci
```

Run the onboarding service on port 7895, then:

```bash
npm run dev
```

Vite serves the portal at `http://localhost:3001` and proxies `/api` to `http://localhost:7895`. Set
`VITE_ONBOARDING_URL` to proxy to another address. The session cookie is `SameSite=Strict` and set by the service,
so sign in through the dev server's address, not the service's.

## Build

```bash
npm run build
```

`tsc` type-checks everything under `src` (tests included), then Vite writes `dist/`. `dist/` is build output and is
not committed; the image and release builds run `npm ci && npm run build`.

## Tests

```bash
npm run test:run   # once
npm test           # watch
```

Tests mock `fetch` (`src/test/utils.tsx`, `mockFetch`) and never reach the network.

## Structure

| Path | Contents |
|---|---|
| `src/api/types.ts` | Every request and response type of the onboarding API, in one place |
| `src/api/client.ts` | One function per endpoint; CSRF token, error mapping, 401 handling |
| `src/context/` | `SessionContext` (`GET /session` and `GET /config` at startup), `ThemeContext` |
| `src/lib/` | Pure helpers: navigation per role, account banner, OS detection and download order, Harbor link URL, formatting, attachments |
| `src/components/` | Layouts (public and signed in), route guard, banner, one-time secret, copy field, confirm dialog, meters, Harbor downloads, Stripe card form |
| `src/pages/` | One file per page; `pages/staff/` for staff pages |
| `public/img/` | Logos, copied from `assets/` at the repository root |

### API client behavior

- Every request uses `credentials: 'same-origin'`. The CSRF token comes from `GET /session` (and from every response
  that returns a `SessionInfo`) and goes in `X-CSRF-Token` on POST, PUT and DELETE.
- An `ApiErrorResponse` body becomes an `ApiError` carrying the status, `Error` and the server's `Message`.
- A 401 from a signed-in request sends the person to `/login?next=<page>` (`/staff/login` for staff pages). Sign-in,
  sign-up and other public requests report a 401 to the form instead.
- `login` turns a 409 with `Tenants` into `TenantChoiceRequiredError`, which the sign-in page shows as a picker.

### Routes

Public: `/`, `/signup`, `/verify?token=`, `/login`, `/forgot`, `/reset?token=`, `/invite?token=`,
`/email/verify?token=`, `/downloads`, `/staff/login`. Email links from the service must use these paths.

Signed in: `/getting-started`, `/account`, `/credentials`, `/subscription`, `/support`, `/support/new`,
`/support/:id`; tenant admins also `/users`, `/data`, `/billing/payment-methods`, `/billing/history`,
`/billing/details`. Staff: `/staff/codes`, `/staff/accounts`, `/staff/accounts/:id`, `/staff/support`,
`/staff/support/:id`, `/staff/audit`.

When `SessionInfo.Restricted` is true (suspended or pending deletion), Users and Credentials are hidden and guarded,
Getting started says that a Harbor cannot be paired and links to no executive, and Account is read only.

### Payments

The payment methods page asks `POST /payment-methods/setup` for a SetupIntent client secret and loads Stripe.js
from `https://js.stripe.com/v3` (`@stripe/stripe-js`) only then, in a lazily loaded chunk. Card details go to Stripe's
Card Element and never reach the portal or the service. When `BillingEnabled` is false, the billing pages say so and
show no card form, and billing items leave the navigation.

## Choices where the contract is silent

The backend should match these, or the client types in `src/api/types.ts` should change with it.

- Paged staff lists (`/staff/accounts`, `/staff/audit`) are read as `{ PageNumber, PageSize, TotalPages,
  TotalRecords, Objects }`, the Admiral's enumeration shape in PascalCase.
- Staff read one case, with internal notes, at `GET /staff/support/cases/{id}`, and download its attachments at
  `GET /staff/support/cases/{id}/attachments/{attachmentId}`. Neither is in the contract.
- `SupportMessage.Internal` (boolean) marks staff internal notes.
- `AuditEntry` is `{ Id, AccountId, Actor, Action, Detail, CreatedUtc }`.
- `SessionInfo.StateReason` (optional) is shown in the suspended banner when present.
- `GET /plans` for a staff session should include non-public plans, for the plan override and code plan pickers.
- The support case detail may carry `Description`; otherwise the first message is the description.
- A reply to a closed case reopens it (the page says so).
- Export zips and support attachments are plain links (`GET`, session cookie, no CSRF).
- When the Harbor download list fails, the page shows only the releases link, whether the service returns an error
  or an empty `Assets` list.
- Staff can set an account to `Active` or `Suspended`; `PendingDeletion` comes only from the customer's Data page.
- Staff sign out with `POST /session/logout`.
- While billing is not enabled, the Subscription page shows plans for information only (no change, cancel or resume).
- Sign-up sends `Code: null` in `Open` mode. A staff code's expiry date means the end of that day, UTC; an empty
  maximum uses means unlimited.
- The only client-side password rule is a minimum of 8 characters; the Admiral's rules decide.
