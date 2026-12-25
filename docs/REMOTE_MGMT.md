# Remote Management

This guide describes how to reach an Admiral from outside through `Armada.Proxy`:

- `Armada.Server` owns the product API, websocket, and dashboard behavior
- `Armada.Proxy` provides browser login, deployment selection, tunnel termination, and relay
- the remote user ultimately uses the same React dashboard served from the proxy at `/dashboard`

The proxy has no product screens of its own. It passes the Admiral's dashboard on.

## What the proxy does

- outbound Armada-to-proxy websocket tunnel at `/tunnel`
- shared-password tunnel handshake with optional enrollment-token validation
- proxy browser login using a challenge/response proof
- deployment selection from currently connected Armada instances
- the shared React dashboard served from the proxy at `/dashboard`
- same-origin dashboard REST relay at `/api/v1/*`
- same-origin dashboard websocket relay at `/ws`
- explicit proxy-side route policy for blocked local-only actions
- relay of calls from outside to one instance under `/instances/<instanceId>/`: A2A for published employees, webhooks for triggers,
  and Microsoft Teams

What it does not do:

- proxy relay for the MCP endpoint
- delegated identity or SSO between proxy auth and Armada auth
- resumable tunnel subscriptions or large-body streaming (relayed bodies are capped at 8 MiB)
- unrestricted remote access to every local-only admin route

## Default URLs

For a local Armada server and a local proxy:

- Armada dashboard: `http://localhost:7890/dashboard`
- Armada websocket: `ws://localhost:7890/ws`
- proxy portal: `http://localhost:7893/`
- proxy-served dashboard: `http://localhost:7893/dashboard`
- proxy health: `http://localhost:7893/proxy-api/v1/status/health`
- proxy tunnel endpoint: `ws://localhost:7893/tunnel`

## Configure The Proxy

Proxy settings live under `ArmadaProxy`:

```json
{
  "ArmadaProxy": {
    "hostname": "localhost",
    "port": 7893,
    "password": "replace-with-a-strong-shared-secret",
    "requireEnrollmentToken": false,
    "enrollmentTokens": [],
    "handshakeTimeoutSeconds": 15,
    "staleAfterSeconds": 90,
    "requestTimeoutSeconds": 20,
    "maxRecentEvents": 50
  }
}
```

Important settings:

- `password`: shared secret used by both the Armada tunnel handshake and proxy browser login. Required: the proxy
  refuses to start while it is blank or the built-in default `armadaadmin` unless `allowDefaultPassword` is true (local
  testing with a 1.x Admiral only). `ARMADA_PROXY_PASSWORD` overrides the file; the Docker compose file requires it. Give each
  Armada instance the same value ([below](#configure-armada)).
- `loginMaxFailures`, `loginFailureWindowSeconds`, `loginLockoutSeconds`: per-address lockout for failed logins and
  tunnel handshakes (defaults 10 failures in 900 seconds lock out for 900 seconds; locked-out callers get 429 with
  `Retry-After`)
- `trustForwardedHeaders` (default false) and `secureCookie` (default false): see [PROXY_API.md](PROXY_API.md)
- `requireEnrollmentToken` and `enrollmentTokens`: optional extra admission control for instances
- `staleAfterSeconds`: when a connected instance is treated as stale without activity
- `requestTimeoutSeconds`: timeout for live tunnel request/response relay calls

## Configure Armada

In the dashboard of the Admiral, open **Settings** > **Server** > **Remote Control**, fill in **Tunnel URL** and **Proxy Shared Password**,
save, and switch on **Enable Remote Tunnel**. The same settings live under `remoteControl` in the Admiral's `settings.json`:

```json
{
  "remoteControl": {
    "enabled": true,
    "tunnelUrl": "ws://localhost:7893/tunnel",
    "instanceId": null,
    "enrollmentToken": null,
    "password": "replace-with-a-strong-shared-secret",
    "connectTimeoutSeconds": 15,
    "heartbeatIntervalSeconds": 30,
    "reconnectBaseDelaySeconds": 5,
    "reconnectMaxDelaySeconds": 60,
    "allowInvalidCertificates": false
  }
}
```

`PUT /api/v1/settings` changes them too.

Notes:

- from 2.0.0 the password and the enrollment token are kept in the [vault](VAULT.md). A value that you write in the file moves there at the
  next start, and the file then holds only its name (`passwordSecret`, `enrollmentTokenSecret`)
- there is no default password: without one, or with `armadaadmin`, the tunnel does not start (`missing_password`)
- `http://` and `https://` tunnel URLs are normalized to websocket form automatically
- if the path is omitted, Armada normalizes it to `/tunnel`
- outside local development, prefer `wss://.../tunnel`
- the password must match the one of the proxy

## Bring The Tunnel Up

1. Start `Armada.Proxy`.
2. Start `Armada.Server`.
3. Enable the Armada remote tunnel and save settings.
4. Wait for the outbound Armada tunnel to connect to the proxy.

You can verify connection state from the Armada side through:

- `GET /api/v1/status`
- `GET /api/v1/status/health`
- the local Armada dashboard, under **Settings** > **Server**

Healthy indicators include:

- `RemoteTunnel.Enabled` is `true`
- `RemoteTunnel.State` is `Connected`
- `RemoteTunnel.LastError` and `RemoteTunnel.LastErrorCode` are empty
- `RemoteTunnel.TunnelUrl` matches the proxy endpoint

You can verify the proxy side through:

- `GET /proxy-api/v1/status/health`
- `GET /proxy-api/v1/instances` after proxy login
- the portal deployment list at `/`

## Use The Remote Dashboard

In a browser:

1. Open the proxy root URL.
2. Enter the proxy shared password.
3. Select a connected deployment.
4. Open the shared dashboard at `/dashboard`.
5. Sign in to the selected Armada deployment in that dashboard.
6. Use the dashboard normally through proxy-backed `/api/v1/*` and `/ws`.

There are two sign-ins on purpose:

- proxy auth proves access to the relay service
- Armada auth proves access to the selected deployment

## Remote Policy

The proxy relays the real dashboard transport, but it still blocks selected local-only actions.

Always blocked (any method):

- shutdown (`/api/v1/status/shutdown`, `/api/v1/server/stop`)
- restart, rebuild and rollback of the server (`/api/v1/server/restart`, `/api/v1/server/rebuild`, `/api/v1/server/rollback`; from 2.0.0)
- factory reset (`/api/v1/status/factory-reset`, `/api/v1/server/reset`)
- restore (`/api/v1/restore`)
- changing your own password (`/api/v1/account/password`; from 2.0.0)
- running a command on a host (`/api/v1/harbors/{id}/probe`, `/api/v1/workspace/vessels/{id}/exec`; from 2.0.0)
- registering a peer (`POST /api/v1/a2a/peers`) and turning on a standing approval of commands (`/api/v1/standing-approvals`; from
  2.0.0)

Write-blocked administrative families (only `GET`, `HEAD` and lists read with `POST .../enumerate` pass):

- settings writes (`/api/v1/settings...`)
- tenant writes (`/api/v1/tenants...`, except the login-time `POST /api/v1/tenants/lookup`)
- user writes (`/api/v1/users...`)
- credential writes (`/api/v1/credentials...`), showing a token again and lending one included
- vault writes (`/api/v1/secrets...`, `/api/v1/secret-grants...`, `/api/v1/secret-uses...`; from 2.0.0), showing a secret included
- tool server writes (`/api/v1/tool-servers...`) and the allowed networks (`/api/v1/outbound...`; from 2.0.0)

If the dashboard reaches one of those routes through the proxy, the user gets an explicit `403` policy-denied response
instead of a proxy-specific substitute workflow. Only canonical paths under `/api/v1/*` are relayed at all.

## Troubleshooting

### Instance does not appear in the proxy

Check:

- the proxy is running
- the tunnel URL ends in `/tunnel`
- the shared passwords match
- the enrollment token is present if the proxy requires one
- the Admiral reports `RemoteTunnel.State` `Connected`, or a useful `LastError` and `LastErrorCode`

### `/dashboard` keeps returning to `/`

Check:

- the proxy browser session is still valid
- a deployment is selected in the proxy session
- the selected deployment is still connected

The proxy redirects `/dashboard` back to the portal when either the session or the selected deployment is missing.

### Dashboard loads but some actions fail with policy errors

That is expected for local-only administration routes. Use a direct Armada dashboard session for:

- settings writes
- restore
- shutdown, restart, rebuild and rollback of the server
- factory reset
- tenant, user, and credential administration
- the vault, tool servers and allowed networks

### MCP bootstrap details look wrong in remote mode

Also expected. The proxy does not relay the MCP endpoint. Use direct Armada connectivity for MCP client bootstrap or for local server administration.

## Security Notes

Treat the proxy as a service for people you know, not as a hardened public one.

Its limits:

- authentication is shared-password based
- proxy auth and Armada auth are separate
- some dangerous routes are blocked entirely rather than re-authenticated
- TLS should be used for any non-local deployment

Do not expose the proxy to the internet without TLS and a long password.
