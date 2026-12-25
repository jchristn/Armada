# Tunnel Operations

This guide covers the remote-control tunnel and the `Armada.Proxy` service.

For a step-by-step operator setup path, see [REMOTE_MGMT.md](REMOTE_MGMT.md).

---

## Scope

Armada includes:

- the Armada-side outbound websocket tunnel client
- remote tunnel configuration in Armada settings and the dashboard's Server page
- `Armada.Proxy`, which terminates tunnels at `/tunnel` and keeps an in-memory instance registry
- a proxy portal at `/` with a password login, instance selection, and the shared dashboard
- generic relay of dashboard REST (`/api/v1/*`) and live updates (`/ws`) from the proxy into the selected instance
- from 2.0.0, relay of A2A requests from outside callers to an instance's exposed employees, streamed answers included, and of
  webhooks for [triggers](TRIGGERS.md) and calls from [Microsoft Teams](SETUP_TEAMS.md)

Not included:

- a sign-in per person: everybody shares the proxy's password, and signs in to the Admiral separately
- notification delivery
- persistent proxy storage, apart from active login lockouts (`proxy-lockouts.json` in `dataDirectory`)
- chunked or streamed relay bodies for dashboard traffic (a relayed request or response body is capped at 8 MiB)

Treat the proxy as a service for people you know, not as a hardened public SaaS surface.

---

## Armada Instance Configuration

Armada stores remote tunnel configuration in `settings.json`:

```json
{
  "remoteControl": {
    "enabled": false,
    "tunnelUrl": "http://proxy.armadago.ai:7893/tunnel",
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

### Recommendations

- Leave `enabled` off unless you are actively testing the tunnel.
- An empty or null `tunnelUrl` falls back to the default `http://proxy.armadago.ai:7893/tunnel`; set it to your own
  proxy. `http`/`https` URLs are converted to `ws`/`wss`, and a URL with no path gets `/tunnel`.
- Prefer `wss://` endpoints outside local development.
- Leave `instanceId` empty unless you want an operator-friendly override.
- Set `remoteControl.password` to the password of your proxy (`ArmadaProxy.password`). From 2.0.0 there is no default: without a
  password, or with `armadaadmin`, which 1.x shipped, the tunnel does not start and its status says so (`missing_password`).
- From 2.0.0 the password and the enrollment token are kept in the [vault](VAULT.md). A value in the file moves there at the next start,
  and the file then holds only the name of the secret (`passwordSecret`, `enrollmentTokenSecret`).
- Use `allowInvalidCertificates = true` only for local development with self-signed certificates.

---

## Proxy Configuration

`Armada.Proxy` reads configuration from `ArmadaProxy`:

```json
{
  "ArmadaProxy": {
    "dataDirectory": "/app/data",
    "logDirectory": "/app/data/logs",
    "hostname": "localhost",
    "port": 7893,
    "syslogServers": [
      {
        "hostname": "127.0.0.1",
        "port": 514
      }
    ],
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

### Key Fields

- `dataDirectory`
- `logDirectory`
- `hostname`
- `port`
- `syslogServers`
- `requireEnrollmentToken`
- `enrollmentTokens`
- `password` (required; `ARMADA_PROXY_PASSWORD` overrides it; the proxy refuses to start with the default `armadaadmin`)
- `allowDefaultPassword` (default false; local testing with a 1.x Admiral only, because a 2.0 Admiral never uses the default)
- `loginMaxFailures`, `loginFailureWindowSeconds`, `loginLockoutSeconds` (defaults 10 / 900 / 900)
- `trustForwardedHeaders` (default false), `secureCookie` (default false)
- `handshakeTimeoutSeconds`
- `staleAfterSeconds`
- `requestTimeoutSeconds`
- `maxRecentEvents`
- `a2ARelay` (default true), `a2ARequestsPerMinute` (120), `a2AOpenRequestsPerCaller` (16), `a2ATimeoutSeconds` (120)
- `webhookRelay` (default true), `webhooksPerMinute` (120)
- `teamsRelay` (default true), `teamsCallsPerMinute` (600)

A tunnel that fails its handshake repeatedly (wrong password) locks its source address out for `loginLockoutSeconds`;
the Admiral then sees handshake responses with status 429 (`too_many_attempts`). Fix the password, then wait out the
lockout. Active lockouts are saved in `proxy-lockouts.json` in the proxy's `dataDirectory`, so a restart does not lift
them; to clear one early, stop the proxy, delete that file, and start it again.

---

## Starting The Proxy

From the repo root, in PowerShell:

```powershell
$env:ARMADA_PROXY_PASSWORD = "replace-with-a-strong-shared-secret"
dotnet run --project src/Armada.Proxy/Armada.Proxy.csproj --framework net10.0
```

In bash or zsh, set the password with `export ARMADA_PROXY_PASSWORD='...'` instead. Without a configured password the proxy exits with an error naming `ARMADA_PROXY_PASSWORD` and `allowDefaultPassword`.

Default endpoints:

- health: `http://localhost:7893/proxy-api/v1/status/health`
- instance list (requires a proxy session; 401 otherwise): `http://localhost:7893/proxy-api/v1/instances`
- portal: `http://localhost:7893/`
- tunnel websocket: `ws://localhost:7893/tunnel`

Point Armada at the proxy by setting:

```json
{
  "remoteControl": {
    "enabled": true,
    "tunnelUrl": "ws://localhost:7893/tunnel",
    "enrollmentToken": null,
    "password": "replace-with-a-strong-shared-secret"
  }
}
```

---

## Where To Inspect State

### On The Armada Instance

- the dashboard, under **Settings** > **Server**
- `GET /api/v1/status`
- `GET /api/v1/status/health`
- `GET /api/v1/settings`
- `armada status`

Key fields, under `RemoteTunnel` in the status and health answers:

- `State`
- `TunnelUrl`
- `InstanceId`
- `LastConnectAttemptUtc`
- `ConnectedUtc`
- `LastHeartbeatUtc`
- `LastDisconnectUtc`
- `LastError` and `LastErrorCode`
- `ReconnectAttempts`
- `LatencyMs`

### On The Proxy

- `GET /proxy-api/v1/status/health`
- `GET /proxy-api/v1/instances` (requires a proxy session)
- `GET /proxy-api/v1/session/context`
- `POST /proxy-api/v1/session/instance`
- `POST /proxy-api/v1/session/logout-instance`
- `ALL /api/v1/*` and the `/ws` WebSocket: relayed to the selected deployment over the tunnel (`401` without a proxy
  session, `409` without a selected deployment)

The older per-instance routes (`/api/v1/instances/{instanceId}/...`) were removed with the feature-specific tunnel
methods; see [PROXY_API.md](PROXY_API.md) and [TUNNEL_PROTOCOL.md](TUNNEL_PROTOCOL.md).

Proxy instance states:

- `connected`
- `stale`
- `offline`

---

## Common Failure Modes

### Armada pointed at the default proxy

Symptoms:

- Armada tunnel state cycles between `Connecting` and `Error` although you never set a tunnel URL

Fix:

- an empty `remoteControl.tunnelUrl` falls back to `http://proxy.armadago.ai:7893/tunnel`; set it to your proxy's
  `/tunnel` URL, or disable `remoteControl.enabled`

### Invalid tunnel scheme

Symptoms:

- Armada tunnel state becomes `Error`
- `LastError` says the URL must use `ws`, `wss`, `http`, or `https`

Fix:

- correct the URL scheme

### Proxy rejects handshake

Symptoms:

- websocket connects and then closes quickly
- the proxy logs a handshake rejection
- Armada eventually reports a disconnect/error cycle

Fix:

- verify `remoteControl.password` matches `ArmadaProxy.password` (a mismatch fails the password proof)
- verify the Admiral clock is close to the proxy clock (the password proof is timestamped)
- verify `ArmadaProxy.requireEnrollmentToken`
- verify the instance `remoteControl.enrollmentToken`
- verify the token exists in `ArmadaProxy.enrollmentTokens`

### TLS validation failure

Symptoms:

- Armada tunnel state becomes `Error`
- connection attempts keep retrying

Fix:

- use a valid server certificate
- for local-only development, temporarily enable `allowInvalidCertificates`

### Unreachable proxy

Symptoms:

- Armada cycles through `Connecting` -> `Error`
- `ReconnectAttempts` increases
- proxy instance list never shows the Armada instance

Fix:

- verify DNS and network reachability
- verify the websocket endpoint path
- inspect firewall and egress rules

### Stale proxy instance

Symptoms:

- proxy instance state becomes `stale`
- the instance list still shows the instance, but live activity has stopped

Fix:

- inspect Armada tunnel heartbeats
- inspect process/network sleep or captive-network interruptions
- verify `staleAfterSeconds` is appropriate for the environment

---

## Publishing Employees Through The Proxy

From 2.0.0 another agent can reach an exposed employee of an Admiral that has no public address. The proxy serves the
instance's A2A addresses under its own:

```
https://<proxy>/instances/<instanceId>/a2a/<tenant>/<handle>
```

1. Connect the Admiral to the proxy, and give it a fixed `remoteControl.instanceId`, since the ID is part of the address.
2. Set the address its cards name in the Admiral's `settings.json`, and restart it:

   ```json
   { "a2a": { "publicBaseUrl": "https://proxy.example.com/instances/home" } }
   ```

3. Expose the employee, as a person: `armada employee expose "Code Reviewer" Public`.
4. Check it: `armada doctor` has the row "A2A Address", which says whether the address is the tunnel's and whether this
   Admiral answers there. The portal shows under each deployment which cards it publishes.

The proxy asks these callers for no proxy session: the Admiral checks their credential, as it does for a direct caller. It
relays A2A paths only, so nothing else of the Admiral can be reached this way. It holds each caller to
`a2ARequestsPerMinute` and `a2AOpenRequestsPerCaller`, and answers 429 with `Retry-After` beyond them. Behind a reverse
proxy, set `trustForwardedHeaders`, or every caller counts as one. Turn the reverse proxy's response buffering off for
`/instances/`, or streamed answers arrive all at once.

To stop publishing, set `a2ARelay` to `false` on the proxy, or `a2a.enabled` to `false` on the Admiral.

| Answer of the proxy | Meaning |
|---|---|
| 404 | No instance with this ID, or it does not relay A2A (an Admiral before 2.0.0, or `a2a.enabled` is off) |
| 405, 413 | A method A2A does not use; a body over 8 MiB |
| 429 | The caller is over its rate |
| 503 | The instance is not connected, or is answering 64 requests already |
| 504 | No answer in `a2ATimeoutSeconds`. Send with `returnImmediately` and read the task, or stream |

## Live Request Notes

The Admiral serves only the generic relay methods over the tunnel:

- `armada.http.request` (dashboard REST traffic for `/api/v1/*`)
- `armada.ws.open`, `armada.ws.message`, `armada.ws.close` (the dashboard `/ws` WebSocket)
- `armada.a2a.request`, `armada.a2a.cancel` and `armada.a2a.published` (A2A callers, from 2.0.0)
- `armada.chat.bots` (which Teams bots a call may be for, from 2.0.0)

The older feature-specific methods (`armada.instance.*`, `armada.fleets.list`, `armada.mission.create`, and the rest)
were removed; any other method returns `404` with error code `unsupported_method`. See
[TUNNEL_PROTOCOL.md](TUNNEL_PROTOCOL.md#unsupported-methods).
