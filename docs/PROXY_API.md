# Proxy API

**Version:** 2.0.0

`Armada.Proxy` is a portal and relay for the real Armada dashboard. It has no remote operations UI or feature API of its
own: the browser uses the normal Armada dashboard, and the proxy relays its traffic to a connected Armada instance.

The proxy's responsibilities are:

- browser authentication to the proxy
- connected-instance discovery and selection
- serving the shared React dashboard bundle at `/dashboard`
- relaying Armada REST traffic at `/api/v1/*`
- relaying the dashboard websocket at `/ws`
- terminating the outbound Armada tunnel at `/tunnel`
- enforcing explicit remote-access policy for blocked routes

## Default Bind

By default, the proxy binds to:

- host: `localhost`
- port: `7893`
- portal: `http://localhost:7893/`
- shared dashboard: `http://localhost:7893/dashboard`
- health: `http://localhost:7893/proxy-api/v1/status/health`
- tunnel: `ws://localhost:7893/tunnel`

Configuration is read from the first file found among: the path passed on the command line, `ARMADA_PROXY_SETTINGS_FILE`,
`proxysettings.json` then `appsettings.json` next to the executable and in the current directory, and
`~/.armada/proxysettings.json`. Keys may sit at the root of the file or under an `ArmadaProxy` section:

```json
{
  "ArmadaProxy": {
    "dataDirectory": "/app/data",
    "logDirectory": "/app/data/logs",
    "hostname": "localhost",
    "port": 7893,
    "requireEnrollmentToken": false,
    "enrollmentTokens": [],
    "password": "replace-with-a-strong-shared-secret",
    "handshakeTimeoutSeconds": 15,
    "staleAfterSeconds": 90,
    "requestTimeoutSeconds": 20,
    "maxRecentEvents": 50
  }
}
```

| Setting | Default | Range |
| --- | --- | --- |
| `dataDirectory` | `~/.armada` | |
| `logDirectory` | `<dataDirectory>/logs` | |
| `hostname` | `localhost` | |
| `port` | `7893` | 1-65535 |
| `requireEnrollmentToken` | `false` | When true, a tunnel handshake must present one of `enrollmentTokens` |
| `handshakeTimeoutSeconds` | `15` | 1-300 (browser login challenges live at least 30 seconds) |
| `staleAfterSeconds` | `90` | 5-86400; a connected instance with no traffic for this long is reported `stale` |
| `requestTimeoutSeconds` | `20` | 1-300; relayed request timeout |
| `webhookRelay` | `true` | Relay deliveries to the triggers of the instances (below) |
| `webhooksPerMinute` | `120` | 1-100000; deliveries one client address may send in a minute |
| `teamsRelay` | `true` | Relay calls of Microsoft Teams to the chat connections of the instances (below) |
| `teamsCallsPerMinute` | `600` | 1-100000; Teams calls one client address may send in a minute. Microsoft calls for every team from few addresses |
| `a2ARelay` | `true` | Relay A2A callers to the instances (below) |
| `a2ARequestsPerMinute` | `120` | 1-100000; A2A requests one client address may send in a minute |
| `a2AOpenRequestsPerCaller` | `16` | 1-1000; A2A requests one client address may have open, streams included |
| `a2ATimeoutSeconds` | `120` | 5-3600; how long an A2A answer may take to begin |
| `maxRecentEvents` | `50` | 1-500; recent tunnel events kept per instance |
| `syslogServers` | `127.0.0.1:514` | Syslog targets for proxy logging |

Security settings (security review O-11):

| Setting | Default | Meaning |
| --- | --- | --- |
| `password` (env `ARMADA_PROXY_PASSWORD`, which wins over the file) | none | Shared secret for browser login and the tunnel handshake. The proxy refuses to start while it is blank or the built-in default `armadaadmin`. Use the same value as `remoteControl.password` on each Armada instance. |
| `allowDefaultPassword` (env `ARMADA_PROXY_ALLOW_DEFAULT_PASSWORD`) | `false` | Start anyway with the default password. For a throwaway local test with a 1.x Admiral only: a 2.0 Admiral opens no tunnel with the default. The proxy logs a warning. |
| `loginMaxFailures` | `10` | Failed browser logins or tunnel handshakes from one client address, within the window, that trigger a lockout (1-1000). |
| `loginFailureWindowSeconds` | `900` | Window over which failures are counted (10-86400). |
| `loginLockoutSeconds` | `900` | Lockout length; logins and handshakes from that address get `429` with `Retry-After` until it ends (1-86400). |
| `trustForwardedHeaders` | `false` | Use `X-Forwarded-For` / `Forwarded` for the client address (rate limiting and the requester address relayed to Armada) and `X-Forwarded-Proto` for the cookie `Secure` flag. Enable only behind a reverse proxy that overwrites these headers. |
| `secureCookie` | `false` | Always mark the session cookie `Secure`. Enable when the proxy is served over HTTPS. |

The Docker compose file (`docker/proxy/compose.yaml`) requires `ARMADA_PROXY_PASSWORD` to be set before it starts.

## Browser Model

The remote browser flow is:

1. Open `/`.
2. Request a login challenge from `/proxy-api/v1/auth/challenge`.
3. Submit a SHA-256 proof to `/proxy-api/v1/auth/login`.
4. Receive an authenticated proxy session.
5. List connected deployments from `/proxy-api/v1/instances`.
6. Store the selected deployment with `/proxy-api/v1/session/instance`.
7. Open `/dashboard`.
8. Use the normal Armada dashboard against same-origin `/api/v1/*` and `/ws`.

The proxy session is separate from the Armada application session. After opening `/dashboard`, the user may still need to sign into the selected Armada deployment.

## Authentication And Session Handling

The proxy browser session is primarily cookie-backed:

- cookie name: `armada_proxy_session`
- attributes: `Path=/; HttpOnly; SameSite=Lax; Max-Age=<session lifetime>`, plus `Secure` when `secureCookie` is on or when `trustForwardedHeaders`
  is on and the request arrived with `X-Forwarded-Proto: https`

Native clients (the mobile app, scripts, `Armada.Client` with `ProxySessionToken`) do not use the cookie. They log in
with `"setCookie": false`, take the `token` from the login response body, and present it explicitly (see
[Native Clients](#native-clients-bearer-sessions)).

### Native Clients (Bearer Sessions)

A proxy session token is the same server-side session whether it arrived as a cookie or explicitly: same 24 hour
expiry, same logout invalidation, same selected deployment. The proxy session and the Armada (Admiral) session are two
separate credentials, and each request location belongs to exactly one of them:

| Route | Proxy session is read from (first present wins) | Belongs to the Admiral and is relayed untouched |
| --- | --- | --- |
| `/proxy-api/*` | `X-Armada-Proxy-Session`, then `Authorization: Bearer <proxy token>`, then the `armada_proxy_session` cookie | nothing (proxy-local routes are never relayed) |
| `/api/v1/*` (relayed) | `X-Armada-Proxy-Session`, then the cookie | `Authorization`, `X-Token` |
| `/ws` (relayed) | `X-Armada-Proxy-Session` on the upgrade, then a `Sec-WebSocket-Protocol` entry `armada-proxy-session.<base64url(token)>`, then the cookie | the query string (`?token=`), `armada-token.<base64url>` and `armada` subprotocol entries |
| `/dashboard*` | `X-Armada-Proxy-Session`, then the cookie | n/a |

Rules:

- `Authorization: Bearer` is a proxy credential only on `/proxy-api/*`. On relayed routes it is always the Admiral's,
  so an Admiral token is never treated as a proxy session and a proxy token sent there authenticates nothing (`401`).
- The first location present is authoritative: an invalid `X-Armada-Proxy-Session` is `401` even if a valid cookie or
  bearer is also sent.
- The proxy never relays its own credential: `X-Armada-Proxy-Session` and `Cookie` are removed before a request enters
  the tunnel, and `armada-proxy-session.*` entries are removed from the subprotocols relayed with a `/ws` open (the
  Admiral also drops them).
- base64url is RFC 4648 section 5 without padding (`+` to `-`, `/` to `_`, `=` removed).
- Neither the proxy nor the Admiral echoes a selected subprotocol in the `101` response. Browsers fail such a connection,
  so browsers use the cookie; .NET `ClientWebSocket`, OkHttp, and the React Native `WebSocket` accept it. React Native
  can also set `X-Armada-Proxy-Session` on the upgrade through its `WebSocket(url, protocols, { headers })` option.
- The selected deployment is bound to the proxy session server-side (as for the cookie), so one token selects one
  deployment at a time; a client that needs two deployments at once signs in twice.
- Bearer and header credentials are never attached by a browser automatically, so they add no CSRF exposure; the cookie
  keeps `HttpOnly; SameSite=Lax`.

The exact native request sequence (with the Admiral sign-in through the relay) is in
[REMOTE_SERVER.md](REMOTE_SERVER.md#native-clients-through-armadaproxy).

The browser never sends the raw shared password. It first requests a nonce and then submits a derived proof, the
lowercase hex SHA-256 of `proxy-browser-login:proxy:<nonce>:<sha256hex(password)>` (the password is trimmed and
`sha256hex` is lowercase hex). A challenge can be used once. Proxy browser sessions last 24 hours.

The proof protects the password from casual disclosure, not from an eavesdropper: it is a fast, unsalted hash, so
anyone who can read a challenge and its proof (plain `http://`, or a TLS-terminating middlebox) can guess the
password offline at hash speed. Serve the proxy over HTTPS whenever it is reachable from an untrusted network, and
use a long random password.

### `GET /proxy-api/v1/auth/challenge`

Returns a one-time login challenge:

```json
{
  "nonce": "4f3a0c7a8f6c49d9b6711d2c1a7b5e90",
  "expiresUtc": "2026-05-16T18:30:00Z"
}
```

The route is unauthenticated, so the proxy bounds what it holds: a challenge expires after at least 30 seconds
(`handshakeTimeoutSeconds` when longer) and is consumed by the login that uses it; one client address may hold at
most 16 unused challenges, and the proxy at most 4096 in total. Beyond either limit the request is refused with
`Retry-After` (seconds until an outstanding challenge expires) and `{ "error": "...", "refusal": "AddressLimit" }`
(`429`) or `{ "error": "...", "refusal": "GlobalLimit" }` (`503`). A client that signs in normally never reaches
either limit.

### `POST /proxy-api/v1/auth/login`

Request:

```json
{
  "nonce": "4f3a0c7a8f6c49d9b6711d2c1a7b5e90",
  "proofSha256": "8f5c4e1e1d7b5d8b2f6c6c987bfb76f5d55a75b8b940f882c817d39de42d83cc",
  "setCookie": false
}
```

`setCookie` is optional. Omitted or `true` (browsers), the response sets the `armada_proxy_session` cookie. `false`
(native clients, which keep the returned `token` and send it as a header) sets no cookie, so the session never lands
in a platform cookie jar (on iOS and Android that jar is outside the Keychain / Keystore and is included in device
backups) and is never sent automatically.

Response:

```json
{
  "token": "0f34455311b54e719f50927df5ecdfd798f8f27ed4ae45e2a73c0c3b2d194f73",
  "expiresUtc": "2026-05-17T18:30:00Z",
  "selectedInstanceId": null
}
```

The response is sent with `Cache-Control: no-store`. Browser callers rely on the `Set-Cookie` header; native clients
send `"setCookie": false`, keep the body's `token` (in secure storage), and send it as described in
[Native Clients](#native-clients-bearer-sessions).

A wrong proof returns `401`. After `loginMaxFailures` failures from one client address within
`loginFailureWindowSeconds`, every login from that address (even a correct one) returns `429 Too Many Requests` with a
`Retry-After` header (seconds) until `loginLockoutSeconds` pass. Failed tunnel handshakes count against the same limit;
a locked-out tunnel client receives a handshake response with status `429` and error code `too_many_attempts`.

A missing nonce or proof, an unknown, used, or expired challenge, or a wrong proof returns `401` with `{ "error": "..." }`;
a body that is not a JSON object returns `400`.

### `POST /proxy-api/v1/auth/logout`

Invalidates the current proxy session, if any (cookie, `X-Armada-Proxy-Session`, or `Authorization: Bearer`), and
clears the session cookie. Returns `{ "success": true }`. The token is rejected everywhere afterwards.

### `GET /proxy-api/v1/status/health`

```json
{
  "product": "Armada.Proxy",
  "version": "2.0.0",
  "status": "ok",
  "startUtc": "2026-05-16T18:00:00Z",
  "uptimeSeconds": 1800,
  "connectedInstances": 1,
  "staleInstances": 0,
  "instanceCount": 1
}
```

### `GET /proxy-api/v1/instances`

Requires a proxy session (`401` otherwise). Returns `{ "count": 1, "instances": [ ... ] }`, where each instance is:

```json
{
  "instanceId": "armada-1f2e3d4c5b6a",
  "state": "connected",
  "armadaVersion": "2.0.0",
  "protocolVersion": "2026-04-04",
  "capabilities": ["dashboard.http.relay", "dashboard.websocket.relay"],
  "remoteAddress": "203.0.113.10",
  "firstSeenUtc": "2026-05-16T18:00:00Z",
  "connectedUtc": "2026-05-16T18:00:00Z",
  "lastSeenUtc": "2026-05-16T18:29:50Z",
  "lastEventUtc": "2026-05-16T18:29:50Z",
  "lastDisconnectUtc": null,
  "lastError": null,
  "recentEventCount": 12,
  "pendingRequestCount": 0,
  "a2ARequestsRelayed": 12,
  "webhooksRelayed": 3,
  "teamsCallsRelayed": 41,
  "teamsCallsRefused": 0
}
```

`state` is `connected`, `stale`, or `offline`. `a2ARequestsRelayed`, `webhooksRelayed`, `teamsCallsRelayed` and `teamsCallsRefused` count what the proxy passed on to the
instance since the proxy started, also when the instance then refused it; what the proxy refused itself is not counted. The
portal shows them in the column Relayed requests.

### `GET /proxy-api/v1/instances/{instanceId}/a2a`

Requires a proxy session. Which Agent Cards the instance publishes, for the portal. `published` is null when the instance
does not answer or does not relay A2A. `tenantCount` counts the cards that need a credential, without naming them;
`addressMismatch` is true when the instance's `a2a.publicBaseUrl` is another address than this proxy gives it.

```json
{
  "instanceId": "home",
  "relayed": 12,
  "published": {
    "enabled": true,
    "publicBaseUrl": "https://proxy.example.com/instances/home",
    "addressMismatch": false,
    "cards": [{ "name": "Code Reviewer", "path": "/a2a/default/code-reviewer" }],
    "publicCount": 1,
    "tenantCount": 3
  }
}
```

### `POST /proxy-api/v1/session/instance`

Request: `{ "instanceId": "armada-1f2e3d4c5b6a" }`. Returns the session context (below). Errors: `400` when the body is
not a JSON object or `instanceId` is missing, `404` for an unknown instance, `409` when the instance cannot be selected
(not connected, or it does not advertise the dashboard relay capabilities), `401` without a proxy session.

### `POST /proxy-api/v1/session/logout-instance`

Clears the selected deployment and returns the session context. `401` without a proxy session.

## Proxy-Local Routes

These routes belong to the proxy itself and are never relayed to Armada:

| Route | Auth | Purpose |
| --- | --- | --- |
| `GET /` | no | Minimal login-and-selection portal |
| `GET /app.css`, `GET /app.js`, `GET /img/logo-dark-grey.png`, `GET /img/logo-light-grey.png`, `GET /img/logo.ico` | no | Portal assets |
| `GET /proxy-api/v1/status/health` | no | Proxy process health and instance counts |
| `GET /proxy-api/v1/auth/challenge` | no | Browser login challenge |
| `POST /proxy-api/v1/auth/login` | no | Browser login |
| `POST /proxy-api/v1/auth/logout` | no (clears the session when present) | Proxy logout |
| `GET /proxy-api/v1/instances` | yes (`401` without a proxy session) | Connected deployment summaries |
| `GET /proxy-api/v1/instances/{instanceId}/a2a` | yes | The Agent Cards a deployment publishes |
| `GET /proxy-api/v1/session/context` | yes | Current proxy session and selected deployment metadata |
| `POST /proxy-api/v1/session/instance` | yes | Set selected deployment |
| `POST /proxy-api/v1/session/logout-instance` | yes | Clear selected deployment |
| `GET /dashboard` and `GET /dashboard/*` | yes + selected instance | Shared React dashboard bundle; its index carries `<meta name="armada-proxy">`, and the dashboard asks for the session context only where it finds that mark |
| `WS /tunnel` | instance auth | Armada outbound tunnel |

`GET /proxy-api/v1/session/context` (`401` without a proxy session) returns the selected deployment summary (the same
shape as an `instances` entry, abbreviated below) plus relay capability flags. `relay.dashboard` and `relay.api` are true
when the instance advertises `dashboard.http.relay`, and `relay.websocket` when it advertises `dashboard.websocket.relay`:

```json
{
  "isAuthenticated": true,
  "expiresUtc": "2026-05-17T18:30:00Z",
  "selectedInstanceId": "armada-1f2e3d4c5b6a",
  "selectedInstance": {
    "instanceId": "armada-1f2e3d4c5b6a",
    "state": "connected"
  },
  "relay": {
    "dashboard": true,
    "api": true,
    "websocket": true
  }
}
```

## Relayed Dashboard Routes

Once a deployment is selected, the proxy exposes the same origin shape expected by `Armada.Dashboard`:

| Route | Purpose |
| --- | --- |
| `ALL /api/v1/*` | Relay to the selected Armada deployment over the tunnel |
| `WS /ws` | Relay the dashboard websocket to the selected Armada deployment |

Behavior when session state is missing:

- `/dashboard*` without a proxy session or selected deployment redirects to `/`
- `/api/v1/*` without a proxy session returns `401`
- `/api/v1/*` without a selected deployment returns `409`
- `/api/v1/*` when the selected deployment is no longer connected, or does not advertise `dashboard.http.relay`,
  returns `409`
- `/ws` requires both an authenticated proxy session and a selected deployment (the socket is closed with a policy
  violation otherwise)
- a request path that is not in canonical form returns `400`
- a relayed request body larger than 8 MiB returns `413` with its size and the limit; upload a larger
  [artifact](ARTIFACTS.md) to the Admiral directly
- a relay that times out (`requestTimeoutSeconds`) returns `504`; an instance that disconnected returns `503`
- any other path returns `404` with `{ "error": "Not found" }`

The dashboard bundle served from `/dashboard` is the same built output from `src/Armada.Dashboard/dist`, plus the shared `i18n/armada.json` catalog.

## Relayed A2A Routes

`GET`, `POST` and `DELETE` under `/instances/{instanceId}/a2a/...` go to that instance's `/a2a/...` ([A2A_API.md](A2A_API.md)),
for an instance that advertises `a2a.http.relay`. No proxy session is asked for or read; `Authorization` is the Admiral's,
and the Admiral answers 401 itself. Server-Sent Events are passed on as they come, with a comment line every 15 seconds.
Errors of the proxy are `{ "code": ..., "message": ... }` with status 404, 405, 413, 429 (with `Retry-After`), 503 or 504. Setup
is in [TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md#publishing-employees-through-the-proxy).

## Relayed Webhooks

`POST /instances/{instanceId}/api/v1/triggers/{id}/webhook` goes to that instance's
`/api/v1/triggers/{id}/webhook` ([TRIGGERS.md](TRIGGERS.md#through-the-proxy)), which is how GitHub reaches an Admiral at home.
No proxy session is asked for: the Admiral checks the signature of the body. Only the signature, `X-GitHub-*` and `traceparent` headers
and the content type are passed on, and no other route of the REST API has an address there. The proxy refuses another method (405),
a body over 256 KiB (413), an address over `webhooksPerMinute` (429 with `Retry-After`) and an instance it does not know (404); an
instance that is not connected answers 503. `webhookRelay` set to `false` turns it off.

## Relayed Teams Calls

`POST /instances/{instanceId}/api/v1/chat/connections/{id}/teams` goes to that instance's
`/api/v1/chat/connections/{id}/teams`, which is how Microsoft Teams reaches an Admiral at home
([CHAT.md](CHAT.md#teams-through-the-proxy)). No proxy session is asked for. The proxy checks each call itself and relays only one
that passed; the Admiral checks it again.

| Status | The call was refused here because |
|---|---|
| 401 | Microsoft did not sign it for this bot: no token, a forged signature, another algorithm, issuer, bot or service address, run out, or not valid yet |
| 403 | It is signed, and is for another tenant, recipient or channel, or the key is not endorsed for Teams |
| 404 | `teamsRelay` is `false`, or there is no such instance or no enabled connection of that id that uses HTTPS |
| 405, 413, 429 | It is not a POST, holds more than 256 KiB, or the address sent more than `teamsCallsPerMinute` (with `Retry-After`) |
| 503 | Microsoft's keys could not be read, or the instance is not connected |

To know which bot and tenant a connection is, the proxy asks the Admiral over the tunnel (`armada.chat.bots`). The question holds
nothing of a call. The answer (connection id, app id, tenant id) is kept in memory for five minutes and asked again at most every
30 seconds. The proxy holds no client secret and no token of a bot. It writes neither the token nor the body of a call to its log or
its disk. Only `Authorization` and the content type are passed on.

## Relay Policy

The relay transport is generic, but remote policy is still explicit.

### Always blocked

These paths are blocked for every method:

- `/api/v1/server/stop`
- `/api/v1/server/restart`, `/api/v1/server/rebuild` and `/api/v1/server/rollback` (from 2.0.0; the status of a rebuild,
  `GET /api/v1/server/rebuild/status`, can still be read)
- `/api/v1/server/reset`
- `/api/v1/restore`
- `/api/v1/account/password` (from 2.0.0)
- `/api/v1/harbors/{id}/probe`, `/api/v1/workspace/vessels/{vesselId}/exec` and `/api/v1/standing-approvals` (from 2.0.0):
  commands that a person chooses for a host stay at the Admiral. Listing and revoking standing approvals is allowed
- `/api/v1/status/shutdown` and `/api/v1/status/factory-reset` (legacy paths the Admiral no longer serves; still
  blocked defensively)

### Write-blocked administrative families

Requests that are not reads are blocked for the families below. `GET`, `HEAD` and a list read with
`POST .../enumerate` are reads.

- `/api/v1/settings*`
- `/api/v1/tenants*`
- `/api/v1/users*`
- `/api/v1/credentials*`
- `/api/v1/secrets*`, `/api/v1/secret-grants*`, `/api/v1/secret-uses*`, `/api/v1/tool-servers*` and `/api/v1/outbound*` (from
  2.0.0)

From 2.0.0 registering an A2A peer (`POST /api/v1/a2a/peers`) is refused too, since its answer is a credential. Enumerating
peers stays allowed.

Blocking `credentials` writes also blocks showing a token again (`POST /api/v1/credentials/{id}/reveal`) and lending one
(`PUT /api/v1/credentials/{id}/approvals`): do these on the Admiral directly.

`POST /api/v1/tenants/lookup` (and `POST /api/v1/authenticate`) stay allowed so users can sign in to the selected
deployment through the proxy.

Blocked requests return `403` with an explicit policy message. The transport does not silently fall back to a proxy-specific workaround.

### Still allowed

- normal dashboard reads across `/api/v1/*`
- normal dashboard writes outside the blocked families
- file downloads such as `GET /api/v1/backup`
- websocket traffic at `/ws`
- every route that is not listed above, so routes that a newer Admiral adds pass unchanged

### The Admiral refuses the same routes

The proxy passes websocket frames unread, so its path policy does not see the commands a dashboard sends over `/ws`. The
Admiral therefore applies the same list (`RelayedRoutePolicy` in `Armada.Core`, which the proxy uses too) to everything
that arrives through its tunnel:

- A relayed request to a blocked route gets `403` with `Error` `Forbidden`, whatever the caller's role.
- A command on a relayed socket that does what a blocked route does (`stop_server`,
  `restart_server`, `rebuild_server`, `rollback_server`, `restore`, `reveal_credential`) gets `command.error` with
  code `Forbidden`.

The Admiral recognizes relayed traffic by a header, `X-Armada-Relay-Mark`, that its own relay adds with a secret made at
each start. The Admiral removes the header from every request before anything else reads it, and one without the secret
has no effect. A client never needs to send it. The same caller may do these acts on a direct connection to the Admiral.

## Tunnel Compatibility Notes

The proxy relays dashboard traffic with the generic methods:

- `armada.http.request`
- `armada.ws.open`
- `armada.ws.message`
- `armada.ws.close`

A2A callers are relayed with `armada.a2a.request`, `armada.a2a.cancel` and the event `armada.a2a.stream`, and the portal reads
`armada.a2a.published`. Calls of Teams use `armada.http.request`, after `armada.chat.bots` said whose they are.

The Admiral serves only these methods; the older feature-specific tunnel methods were removed and now return `404 unsupported_method` (see [TUNNEL_PROTOCOL.md](TUNNEL_PROTOCOL.md#unsupported-methods)).
