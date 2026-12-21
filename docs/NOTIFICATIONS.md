# Notifications

Added in 2.0.0. Armada tells people about work in three ways:

- **Needs You** (`/api/v1/inbox`): the items that wait for a person. Every client shows them.
- **Push** to the mobile app and other registered devices, shaped by each person's [delivery preferences](#delivery-preferences).
- **Notification endpoints**: addresses Armada posts signed JSON events to, such as a pager, a chat webhook or a script.

On a phone, [MOBILE.md](MOBILE.md#push-notifications) has the same delivery preferences next to the switches of that phone.

The Harbor app counts what waits in its tray and shows new decisions as [desktop notifications](HARBOR.md#desktop-notifications),
under the same delivery preferences.

This page covers the last two. Reports and briefs, which a push can announce, are in [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

In the dashboard both are under Settings > Integrations > Notifications.

## Notification endpoints

A tenant admin creates an endpoint with a name, an address, the events it wants and, optionally, a credential:

```bash
armada notify add pager https://hooks.example.com/armada --event escalation.to_person --event freeze.placed --min-severity Warning
armada notify test nep_...
armada notify list
armada notify update nep_... --rotate-secret
armada notify remove nep_...
```

The same is `POST /api/v1/notification-endpoints`, `PUT` and `DELETE /api/v1/notification-endpoints/{id}`,
`POST /api/v1/notification-endpoints/{id}/test`, and the MCP tools `create_notification_endpoint`,
`update_notification_endpoint`, `delete_notification_endpoint` and `test_notification_endpoint`. An executive's call of one of
those tools becomes a proposal: no authority covers them.

| Field | Meaning |
|---|---|
| `Name` | Unique in the tenant, at most 100 characters |
| `Url` | `http` or `https`, without a user name or password in it. It passes the outbound address policy: a loopback, private or link-local address is refused unless a tenant admin allowed its network with `PUT /api/v1/outbound/allowed-networks` (see [VAULT.md](VAULT.md#outbound-addresses)). The address is checked again at every attempt |
| `Events` | Event names from the table below, or `*` for all of them |
| `MinSeverity` | `Info` (default), `Warning` or `Critical`. Events below it are not sent |
| `CooldownSeconds` | 0 to 86,400, default 300. The same event about the same subject within it is logged as `Suppressed` and not sent |
| `CredentialSecret` | A secret of the [vault](VAULT.md), by id or name, sent as `Authorization: Bearer <value>`. An empty string removes it. Deleting the endpoint leaves the secret in the vault |
| `Active` | false stops sending without deleting the endpoint |

Armada makes a signing secret for each endpoint, stores it in the vault as a `WebhookSecret` named
`notify.<endpoint id>.signing`, and returns it once, when the endpoint is made and when `RotateSecret` is set. No read
returns it again.

### Events

| Event | Severity | When |
|---|---|---|
| `proposal.waiting` | Warning | A proposal waits for a person's answer |
| `escalation.raised` | Warning | An employee filed an escalation in its manager's inbox |
| `escalation.to_person` | Critical | An escalation reached a person: nobody above could settle it |
| `freeze.placed` | Critical | A person, a manager or a guard placed a freeze |
| `guard.tripped` | Warning | A guard stopped work: a loop, a depth, a rate or a budget |
| `wake.attention` | Warning | A standing order's wake ended in Attention or Escalated |
| `report.unhealthy` | Warning | An employee filed a report whose health is Unhealthy |
| `brief.filed` | Info | A root executive filed a brief for its owner |
| `insights.digest` | Info | The weekly digest of Insights, on Monday from 08:00 in the tenant's time zone ([INSIGHTS.md](INSIGHTS.md#the-weekly-digest)) |
| `hire.applied`, `retune.applied` | Info | A hire or a retune was applied. A retune on trial is told when its trial ends better |
| `trial.rolled_back` | Warning | A retune's trial did worse and was rolled back |
| `release.published` | Info | A release of a vessel shipped for the first time |
| `key.near_expiry` | Warning | A token (of a person, a service or a Harbor) expires within 7 days, told once per key and expiry |
| `run.failed` | Warning | An employee's run (a turn) failed |
| `captain.stalled` | Warning | A captain stopped sending heartbeats while it held work |
| `mission.failed` | Warning | A mission failed |
| `recovery.exhausted` | Critical | Armada gave up recovering a mission and opened an incident |
| `mission.overdue` | Warning | A mission has run longer than `notificationEndpoints.missionOverdueMinutes` |
| `pool.exhausted` | Critical | Missions have waited longer than `notificationEndpoints.poolExhaustedMinutes` and no captain is free |

`GET /api/v1/notification-endpoints/events` lists them. The test of an endpoint sends the event `test`.

### What a request looks like

Each delivery is a `POST` with a JSON body:

```json
{
  "id": "ndl_...",
  "event": "freeze.placed",
  "severity": "Critical",
  "tenantId": "default",
  "subjectType": "freeze",
  "subjectId": "frz_...",
  "title": "Freeze placed on Tenant default: Stop everything until the outage is over",
  "detail": null,
  "link": "/organization?tab=chart",
  "occurredUtc": "2026-12-18T10:15:00Z",
  "test": false
}
```

and these headers:

| Header | Value |
|---|---|
| `X-Armada-Event` | The event name |
| `X-Armada-Delivery` | The delivery id (`ndl_`), the same on every retry. Use it to drop duplicates |
| `X-Armada-Signature` | `t=<unix seconds>,v1=<hex HMAC-SHA256 of "<t>.<body>" with the signing secret>` |

To check a request, take `t` and `v1` from the header, compute the HMAC-SHA256 of `t`, a full stop and the raw body with
the signing secret, compare it with `v1` in constant time, and refuse a `t` more than five minutes from your clock.

### Retries and the delivery log

An answer of 2xx is delivered. 408, 429, 5xx, a timeout or a connection that fails is tried again after 30 seconds, 2
minutes, 10 minutes, 30 minutes and then every hour, up to `notificationEndpoints.maxAttempts` attempts. Any other answer,
or an address the policy refuses, fails at once. A test is tried once.

Every event is logged before it is sent, so an Admiral that restarts sends what it had queued. The log is
`POST /api/v1/notification-endpoints/{id}/deliveries/enumerate`, newest first; `status` filters the state (`Pending`,
`Delivered`, `Failed`, `Suppressed`). An event is logged at most once per endpoint for the same subject and occurrence.

### Settings

| Setting | Default | Meaning |
|---|---|---|
| `notificationEndpoints.missionOverdueMinutes` | 120 (5 to 10,080) | When a running mission counts as overdue |
| `notificationEndpoints.poolExhaustedMinutes` | 10 (1 to 1,440) | How long a mission waits with no free captain before `pool.exhausted` |
| `notificationEndpoints.maxAttempts` | 5 (1 to 10) | Attempts before a delivery fails |
| `notificationEndpoints.requestTimeoutSeconds` | 10 (1 to 60) | How long one attempt waits for an answer |

## Delivery preferences

Each person chooses how each Needs You tier, and any single kind, reaches them:

| Mode | Meaning |
|---|---|
| `PushNow` | A push now, and the item in every client |
| `HeldForBrief` | No push; the item waits in the clients and the next brief counts it |
| `InAppOnly` | No push; the item waits in the clients |

The defaults are `PushNow` for the Decision and Problem tiers and `HeldForBrief` for Notice. A kind (`proposal`,
`cli_permission`, `failed`, `model_alert` and the other Needs You kinds) overrides its tier. Quiet hours, in a time zone,
hold every push; with `FirstTierBreaks` a Decision item still pushes. Delivery preferences never hide an item from the
clients.

```
GET /api/v1/inbox/preferences
PUT /api/v1/inbox/preferences
{
  "Tiers": [{ "Tier": "Notice", "Mode": "InAppOnly" }],
  "Kinds": [{ "Kind": "failed", "Mode": "PushNow" }],
  "QuietHours": { "TimeZone": "Europe/Berlin", "Start": "22:00", "End": "07:00", "FirstTierBreaks": true }
}
```

When a person answers an item on one device, Armada sends the other devices that got its push a data-only message that
withdraws it. Armada remembers the devices of the last 5,000 pushed items in memory, so a withdrawal after a restart of
the Admiral does not reach them.

## Telemetry

`armada.notifications.attempts.total` counts attempts by `event` and resulting `state`. See [TELEMETRY.md](TELEMETRY.md).
