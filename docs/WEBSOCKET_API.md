# Armada WebSocket API Reference

## v1.3.0: captain capacity

Captain create/update accepts `MaxConcurrency` (JSON `maxConcurrency`), clamped to 1..`Concurrency.MaxCaptainConcurrency` (hard ceiling 256). Creation defaults to 1 for CLI runtimes and 4 for ApiEndpoint/Mux, or configured server defaults. Routing prefers the eligible captain with the fewest active missions; see [SCHEDULING.md](SCHEDULING.md#capacity). Updates that omit it preserve the current value. Lowering it does not stop running work. REST, MCP and WebSocket return server-owned `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; client writes cannot replace these ownership fields. Analysis is exclusive, and a quarantined captain accepts no new missions while existing work continues. The singular `CurrentMissionId` and `CurrentDockId` fields were removed in migration 121; use active mission IDs to find each mission's dock and process. See [testing](CONCURRENCY_TESTING.md).

**Contract:** 2.0
**Default URL:** `ws://localhost:7890/ws`
**Protocol:** WebSocket (RFC 6455) via Watson7
**Transport:** JSON text frames

## Remote Proxy Note

When the dashboard is opened directly from `Armada.Server`, connect to `/ws` on the Armada origin as usual.

When the dashboard is opened from `Armada.Proxy`, the browser still connects to `/ws` on the current origin, but the proxy relays that websocket session through the outbound tunnel to the selected Armada deployment. The dashboard websocket message format does not change in proxy mode; only the transport path changes.

Proxy prerequisites:

- an authenticated proxy browser session
- a selected connected deployment in the proxy session
- an active tunnel connection for that deployment

If the selected deployment disconnects or the tunnel drops, the proxy closes the browser websocket and the dashboard must reconnect through the proxy origin.

---

## Table of Contents

- [Connection](#connection)
  - [Authentication](#authentication)
  - [Contract version](#contract-version)
  - [How long a credential lasts](#how-long-a-credential-lasts)
  - [When a client falls behind](#when-a-client-falls-behind)
  - [URL Construction](#url-construction)
  - [Port Discovery](#port-discovery)
  - [SSL/TLS](#ssltls)
- [Message Format](#message-format)
- [Routes](#routes)
  - [subscribe](#subscribe)
  - [command](#command)
- [Server-Pushed Events](#server-pushed-events)
  - [status.snapshot](#statussnapshot)
  - [mission.changed](#missionchanged)
  - [mission.tiered_up, mission.repaired and mission.attempt_changed](#missiontiered_up-missionrepaired-and-missionattempt_changed)
  - [mission.activity](#missionactivity)
  - [captain-selection.changed](#captain-selectionchanged)
  - [mission.waiting_gate_changed](#missionwaiting_gate_changed)
  - [mission.starving and concurrency.limit_exceeded](#missionstarving-and-concurrencylimit_exceeded)
  - [mission.status_changed](#missionstatus_changed)
  - [voyage.changed](#voyagechanged)
  - [voyage.blockers_changed](#voyageblockers_changed)
  - [captain.changed](#captainchanged)
  - [employee.changed](#employeechanged)
  - [lineage.changed and freeze.changed](#lineagechanged-and-freezechanged)
  - [employee.retuned and trial.changed](#employeeretuned-and-trialchanged)
  - [employee.hired](#employeehired)
  - [task.changed](#taskchanged)
  - [plan.fit](#planfit)
  - [artifact.created](#artifactcreated)
  - [wake.changed, trigger.fired and report.filed](#wakechanged-triggerfired-and-reportfiled)
  - [chat.changed](#chatchanged)
  - [peer.changed](#peerchanged)
  - [login.changed](#loginchanged)
  - [login.renewal_failed](#loginrenewal_failed)
  - [objective.changed](#objectivechanged)
  - [check-run.changed](#check-runchanged)
  - [deployment.changed](#deploymentchanged)
  - [deployment.progress](#deploymentprogress)
  - [environment.health](#environmenthealth)
  - [incident.changed](#incidentchanged)
  - [runbook-execution.changed](#runbook-executionchanged)
  - [approval-needed](#approval-needed)
  - [Conversation events](#conversation-events)
  - [credential.revealed](#credentialrevealed)
  - [secret.expiring](#secretexpiring)
  - [secret.granted, secret.grant_revoked, secret.withheld](#secretgranted-secretgrant_revoked-secretwithheld)
  - [secret.revealed](#secretrevealed)
  - [account.changed_from_outside](#accountchanged_from_outside)
  - [Colleague events](#colleague-events)
  - [guard.tripped](#guardtripped)
  - [Release and publishing events](#release-and-publishing-events)
  - [usage.snapshot](#usagesnapshot)
  - [CLI permission events](#cli-permission-events)
  - [Planning session events (removed in 2.0.0)](#planning-session-events-removed-in-200)
  - [Black box events](#black-box-events)
    - [blackbox.captured](#blackboxcaptured)
    - [blackbox.capture_failed](#blackboxcapture_failed)
    - [blackbox.analyzed](#blackboxanalyzed)
    - [blackbox.resolved](#blackboxresolved)
    - [blackbox.deleted](#blackboxdeleted)
    - [blackbox.storage_fallback](#blackboxstorage_fallback)
    - [blackbox.gc_completed](#blackboxgc_completed)
    - [blackbox.recovery_run](#blackboxrecovery_run)
  - [Generic Events](#generic-events)
  - [Every event](#every-event)
- [Command Actions](#command-actions)
  - [How a command fills its route](#how-a-command-fills-its-route)
  - [enumerate](#enumerate)
  - [backup and restore](#backup-and-restore)
  - [Command reference](#command-reference)
- [Pagination](#pagination)
- [Mission Status Transitions](#mission-status-transitions)
- [Error Handling](#error-handling)
- [Data Types](#data-types)
  - [Models](#models)
  - [Enumerations](#enumerations)
- [Client Examples](#client-examples)
  - [JavaScript](#javascript)
  - [C# / .NET](#c--net)
  - [Python](#python)

---

## Connection

### Authentication

Every `/ws` upgrade must be authenticated; an upgrade without a valid credential is refused with HTTP `401` before the
handshake completes. The server accepts the same credentials as the REST API, in this order:

1. REST headers on the upgrade request: `Authorization: Bearer <personal token>` or `X-Token: <session>` (non-browser
   clients).
2. The `token` query parameter: `ws://localhost:7890/ws?token=<token>`. The value may be a session (what the
   dashboard holds after login) or a personal token. Percent-encode it (session tokens contain
   `+`, `/`, and `=`). **This is the recommended form for browsers.**
3. The `Sec-WebSocket-Protocol` header: one protocol entry of the form `armada-token.<base64url(token)>` (an `armada`
   marker entry is ignored; any other entry is also tried as a raw token). Note that the Admiral's WebSocket server
   (Watson 7) does not echo a selected subprotocol in its `101` response, and browsers fail a connection that offered
   subprotocols but received none, so browsers should use the query parameter; .NET `ClientWebSocket` and similar
   clients accept the protocol form, and `ArmadaSocket` uses it. The query parameter is never logged and never recorded
   in the request history.

The run tokens of missions and conversation turns
are refused on `/ws` and on REST; they are accepted only by the MCP server. So are harness, Harbor and
provisioning credentials.

The credential is looked up again for every command, so a session that ended or a token that was disabled stops the
socket. A command that needs [elevation](REST_API.md#elevation) carries it in an `elevation` field beside `data`; it
counts for that command only.

Each socket keeps the identity that authenticated it (tenant, user, admin flags) and receives only what that identity is
entitled to:

| Event family | Delivered to |
|---|---|
| Record events (`mission.changed`, `mission.activity`, `captain-selection.changed`, `approval-needed`, `voyage.changed`, `voyage.blockers_changed`, `captain.changed`, `employee.changed`, `login.changed`, `login.renewal_failed`, `check-run.changed`) | The owning user, a tenant administrator of the record's tenant, and a global administrator who already receives that tenant (the socket's own tenant, or every tenant after `{ "Route": "subscribe", "AllTenants": true }`). A record with no user id still reaches that tenant's tenant administrators and those global administrators. A record with no tenant id reaches global administrators only. |
| Other entity changes (`objective.changed`, `lineage.changed`, `freeze.changed`, `wake.changed`, `trigger.fired`, `report.filed`, `chat.changed`, `peer.changed`, `deployment.*`, `incident.changed`, `runbook-execution.changed`, generic events) | Sockets of the entity's tenant. Global admins may opt in to every tenant with `{ "Route": "subscribe", "AllTenants": true }`. Events whose tenant cannot be resolved go to global admins only. |
| Black box events (`blackbox.*`) | Sockets of the entry's tenant, plus global admins opted in to all tenants (not narrowed to the entry's owner). `blackbox.gc_completed` has no tenant and goes to global admins only. |
| Conversation events (`conversation.*`, `turn.*` and `proposal.*`) | The sockets of the person who started the conversation, and of the people who may read it while it is shared. The all-tenants opt-in does not apply. |
| CLI permission events (`cli_permission.*`) | The request's approvers and owner: global admins of the request's tenant or opted in to all tenants, the tenant's tenant admins, and the owner of the conversation or mission. Each copy carries that recipient's own `canDecide` and `canRemember`. |

A command (`Route: "command"`) may do what its caller may do over REST (see [command](#command)).

Through `Armada.Proxy`, the browser's query string and `Sec-WebSocket-Protocol` header are forwarded to the deployment's
local `/ws` upgrade, so the same token authenticates the relayed socket.

### Contract version

A client may name the contract it was built for in the header `X-Armada-Contract` (for example `2.0`). An upgrade that names
another major is refused with HTTP `422` before the handshake, with `Data.Code` `ContractMismatch` and a message that says
which side to update. An upgrade without the header is served. Browsers cannot set headers on an upgrade; a browser client
reads `ContractVersion` from `GET /api/v1/status/health` instead. See
[REST_API.md](REST_API.md#contract-version).

### How long a credential lasts

The Admiral resolves the socket's credential again before each message, and every 30 seconds for sockets that only listen.
It closes the socket with code `1008` (policy violation) and the reason `Credential no longer valid` when the credential was
revoked or expired, when it now belongs to another tenant or user, or when its user lost a role. A message that arrives on
such a credential does not run. A role the user gains applies from the next message. Sign in again and reconnect.

### When a client falls behind

Events wait for a socket that reads slowly. Of the events that tell the whole current state of one record, such as
`mission.changed`, `conversation.changed` and `wake.changed`, only the newest that waits for a record is sent. Events about one record keep
their order. An event that tells what happened, such as `conversation.chunk`, `guard.tripped` or `mission.status_changed`, and the
answer to a command are never left out of an open socket.

A burst does not close a socket. The Admiral closes one whose oldest waiting event is more than 30 seconds old, or for which 8,192
events or 16 million characters wait. Nothing is replayed after a reconnect. A client has to:

- reconnect after pauses that grow and differ between clients. The clients of Armada draw each pause from the upper half of
  2, 4, 8 seconds and so on up to 30 (5 seconds to 5 minutes in VS Code), and start over only after a connection stayed open for
  30 seconds;
- read again over REST what it shows, because it missed the events in between.

### URL Construction

The WebSocket server runs on the same port as the Admiral REST API, at the `/ws` path. The default configuration is:

```
ws://localhost:7890/ws
```

The port is configurable via `ArmadaSettings.AdmiralPort` (default: `7890`). The hostname matches the REST API's `RestSettings.Hostname` (default: `localhost`).

### Port Discovery

The WebSocket endpoint is always available at `/ws` on the Admiral port. Clients can confirm the Admiral port by querying the REST API health endpoint:

```
GET http://localhost:7890/api/v1/status/health
```

The response includes the Admiral port (`Ports.Admiral`). The WebSocket endpoint is at `/ws` on the same port.

### SSL/TLS

When `RestSettings.Ssl` is enabled, use `wss://` instead of `ws://`:

```
wss://localhost:7890/ws
```

SSL applies to both the REST API and the WebSocket server.

---

## Message Format

All messages are JSON text frames.

**Casing rule.** Everything the server sends over the WebSocket (event envelopes, payloads, command replies, and the
entities inside them) uses **camelCase** property names with enum values as strings. Client message field names are
matched **case-insensitively**: `Route`/`route`, `action`, `id`, `data`, and so on are all accepted (the examples use
`Route` for the route and camelCase for everything else). This differs from the REST API, whose bodies are PascalCase
(see [REST_API.md](REST_API.md)). Neither changes its casing within 2.x. A time may have fewer digits after the second than
over REST.

**Contract.** The endpoints, routes, command actions, and event types in this document are frozen for 2.x and listed in
[API_SURFACE_2.0.md](API_SURFACE_2.0.md) (compatibility rules: [COMPATIBILITY.md](COMPATIBILITY.md)). New event types,
payload fields, and command actions may be added in minor releases, so clients must ignore event types and fields they do
not recognize. The Harbor link endpoint (`Harbor.LinkPath`, default `/v1.0/harbor/connect`) is a separate,
**experimental** WebSocket used only by Harbor split mode ([HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)) and is excluded from
the promise.

### Client-to-Server

Messages sent from the client to the server must include a `Route` field to select the handler:

```json
{
  "Route": "subscribe"
}
```

```json
{
  "Route": "command",
  "action": "status"
}
```

### Server-to-Client

Every server message includes a `type` field. Pushed events use the envelope `type`, `message`, `data`, `timestamp`
(UTC), where `message` is present only on events that carry one (generic, conversation, and black box events);
command replies use `type` (`command.result` or `command.error`), `action`, `requestId` (when the command had one),
`statusCode` (the HTTP status of the command's route), and `data` (results) or `error`, `code` and `data` (errors):

```json
{
  "type": "mission.changed",
  "data": {
    "id": "msn_abc123",
    "title": "Implement feature X",
    "status": "Complete",
    "voyageId": "vyg_abc123"
  },
  "timestamp": "2026-03-07T12:34:56.789Z"
}
```

---

## Routes

### subscribe

Request the current state and set the all-tenants opt-in. The server immediately replies with a `status.snapshot`
message containing the current Armada state. Event delivery itself does not depend on this route: every authenticated
socket receives the events it is entitled to from the moment it connects, so send `subscribe` first to get a baseline
before applying events.

**Client sends:**

```json
{
  "Route": "subscribe"
}
```

A global administrator may add `"AllTenants": true` to receive entity events of every tenant (the snapshot echoes
`"allTenants": true`). The flag is ignored for everyone else. Conversation events are not affected.

**Server responds with:** a [`status.snapshot`](#statussnapshot) message.

The client receives all broadcast events it is entitled to ([`mission.changed`](#missionchanged), [`voyage.changed`](#voyagechanged), [`captain.changed`](#captainchanged), [`objective.changed`](#objectivechanged), [`check-run.changed`](#check-runchanged), [`deployment.changed`](#deploymentchanged), [`deployment.progress`](#deploymentprogress), [`environment.health`](#environmenthealth), [`incident.changed`](#incidentchanged), [`runbook-execution.changed`](#runbook-executionchanged), [`approval-needed`](#approval-needed), [black box events](#black-box-events), and [generic events](#generic-events)) as they occur. [Conversation events](#conversation-events) go only to the person who started the conversation and to those who may read it.

---

### command

Run one act of the REST API. `action` names the command; every command and its route are in
[Command Actions](#command-actions).

**Client sends:**

```json
{
  "Route": "command",
  "action": "get_mission_log",
  "requestId": "r-17",
  "id": "msn_abc123",
  "query": { "lines": 200 }
}
```

**Server responds with:** a `command.result` or `command.error` message. `requestId` is yours to choose, up to the life of the
socket; the reply repeats it. The commands of one socket run one after another, in the order they arrive. Events may arrive
between a command and its reply.

The call to the route stays on the Admiral's host. In one short run on a developer Mac (200 rounds of `whoami`) the REST call
took 0.41 ms at p50 and 0.57 ms at p95, and the command 0.48 ms and 0.69 ms. These figures are advisory.

**Authorization:** the Admiral sends the command to its own REST route with the socket's credential. The route decides who
may call it, scopes what it returns to the caller's tenant, counts the call against the same limits and records it in the
request history with the address of the socket's client. A command that the caller may not run answers `command.error` with
`code` `Forbidden`.

Compared with 1.x: commands no longer need a global administrator, and a reply is the reply of the route. Deletes
(`delete_fleet`, `cancel_merge` and others) therefore have `statusCode` `204` and `data` `null` in place of a status object, a
refusal carries the route's category (`BadRequest` where 1.x often said `InvalidArgument`), and a rule that only REST or
only the socket had is now REST's: `delete_vessel` removes the vessel's missions and no longer lists
warnings, a new captain belongs to the caller, and
`transition_mission_status` lets an operator complete a read-only mission at a review gate.

---

## Server-Pushed Events

These events are delivered to the connected clients **entitled to them** (see [Authentication](#authentication)) whenever state changes occur in the Armada system. Clients do not need to request these: they are pushed automatically to every authenticated socket, whether or not it
has sent `subscribe`.

### status.snapshot

Sent in reply to the `subscribe` route. Contains a snapshot of the current Armada state. The snapshot is the same
aggregate that `GET /api/v1/status` returns for the socket's identity: a global administrator sees every tenant (whatever
`allTenants` is set to); any other identity sees only its own tenant.

```json
{
  "type": "status.snapshot",
  "data": {
    "totalCaptains": 4,
    "idleCaptains": 1,
    "workingCaptains": 2,
    "stalledCaptains": 1,
    "activeVoyages": 2,
    "inProgressVoyages": 1,
    "openVoyages": 1,
    "memoryPressureDeferrals": 0,
    "missionsByStatus": {
      "Pending": 3,
      "InProgress": 2,
      "Complete": 10,
      "Failed": 1
    },
    "recentEvents": [],
    "remoteTunnel": {
      "enabled": false,
      "state": "Disabled",
      "tunnelUrl": null,
      "instanceId": "armada-1f2e3d4c5b6a",
      "lastError": null,
      "reconnectAttempts": 0,
      "latencyMs": null
    },
    "timestampUtc": "2026-03-07T12:34:56.789Z"
  },
  "allTenants": false,
  "timestamp": "2026-03-07T12:34:56.789Z"
}
```

**`data` field:** [ArmadaStatus](#armadastatus) object. **`allTenants`** (top level, beside `data`): whether this socket
receives every tenant's entity events (true only for a global administrator that subscribed with `"AllTenants": true`).

---

### mission.changed

Broadcast when a mission's status changes (e.g., assigned, started, completed, failed).

```json
{
  "type": "mission.changed",
  "data": {
    "id": "msn_abc123def456ghi789jk",
    "title": "Add input validation to signup form",
    "status": "InProgress",
    "voyageId": "vyg_abc123def456ghi789jk"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"mission.changed"` |
| `data.id` | string | Mission ID (prefix `msn_`) |
| `data.title` | string \| null | Mission title |
| `data.status` | string | New [MissionStatusEnum](#missionstatusenum) value |
| `data.voyageId` | string \| null | Parent voyage ID, or null for a standalone mission |
| `data.activity` | object \| null | The captain's current activity while it runs (see [mission.activity](#missionactivity)), or null |
| `data.employee` | string \| null | Employee the mission runs as (1.5.0) |
| `data.mode` | string | Mission mode (1.5.0) |
| `data.captainId` | string \| null | Current captain (1.5.0) |
| `data.tier` | string \| null | Effective tier the mission was last routed at (1.5.0) |
| `data.tierUpCount` | integer | Tier-up hops taken (1.5.0) |
| `data.redispatchAttempts` | integer | Resumes and reruns so far (1.5.0) |
| `data.outputRepairAttempts` | integer | Output repair reruns so far (1.5.0) |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### mission.tiered_up, mission.repaired and mission.attempt_changed

Broadcast with `mission.changed`, to the same sockets, when a change raises one of the mission's recovery counters
(1.5.0): `mission.tiered_up` when `tierUpCount` goes up, `mission.repaired` when `outputRepairAttempts` goes up,
and `mission.attempt_changed` when a redispatch, no-op redispatch or stall recovery starts a new attempt. One change
can send more than one, in that order. The Admiral derives them from successive mission changes, so the first change
it sees for a mission after a restart sends none. Not recorded as events; the attempt detail is
`GET /api/v1/missions/{id}/attempts`.

```json
{
  "type": "mission.tiered_up",
  "data": {
    "missionId": "msn_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "status": "Assigned",
    "captainId": "cpt_frontier",
    "employee": "Software Engineer",
    "tier": "Premium",
    "tierUpCount": 1,
    "tieredUpFromCaptainId": "cpt_open",
    "tieredUpFromModel": "qwen3.8",
    "redispatchAttempts": 2,
    "outputRepairAttempts": 1,
    "noOpRedispatchAttempts": 0,
    "stallRecoveryAttempts": 0,
    "modelTimeoutRecoveries": 1,
    "processExitRecoveries": 0,
    "admiralRestartRecoveries": 1,
    "hostLostRecoveries": 0
  },
  "timestamp": "2026-11-26T12:35:00.000Z"
}
```

The payload is `MissionAttemptChange` (`Armada.Core.Models`); the fields mean the same as on
[mission.changed](#missionchanged) and in `MissionAttemptHistory`. The four `*Recoveries` fields (1.7.0) count
recoveries per cause; a client written for 1.6 can ignore them.

---

### mission.activity

Broadcast while a mission's captain runs and its runtime streams structured output (Claude Code, Codex; see
[Mission progress streaming](CAPTAINS.md#mission-progress-streaming)): the captain's latest activity, at most about once
a second per mission (the newest wins). Not recorded as an event.

```json
{
  "type": "mission.activity",
  "data": {
    "id": "msn_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "activity": {
      "kind": "ToolCall",
      "toolName": "Bash",
      "description": "Running tests",
      "detail": "dotnet test src/App.sln",
      "summary": "Running tests: dotnet test src/App.sln",
      "timestampUtc": "2026-03-07T12:35:00.000Z"
    }
  },
  "timestamp": "2026-03-07T12:35:00.100Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.id` | string | Mission ID |
| `data.voyageId` | string \| null | Parent voyage ID |
| `data.activity.kind` | string | `ToolCall`, `Text`, or `Thinking` |
| `data.activity.toolName` | string \| null | Tool name of a tool call (for example `Bash`, `mcp__armada__armada_submit_result`) |
| `data.activity.description` | string \| null | The description the tool call gave (Claude Code's Bash description) |
| `data.activity.detail` | string \| null | Short input of a tool call (the command, the path) or the first line of text or reasoning, at most 200 characters |
| `data.activity.summary` | string | One line describing the activity |
| `data.activity.timestampUtc` | string | When it was observed |

---


### captain-selection.changed

Broadcast to the sockets that can read the mission, the same recipients as `mission.changed`, after a captain-selection
change commits: an admitted dispatch or repair attempt, a new materially different waiting decision, or an administrator
recovery authorization. Repeated waiting evaluations with unchanged evidence do not broadcast. The event is an invalidation
signal only. It never carries candidates, usage percentages or account identity; clients re-fetch
`GET /api/v1/missions/{id}/captain-selection` (or the MCP `get_captain_selection` tool), which applies the caller's
authorization. Not recorded as an event.

```json
{
  "type": "captain-selection.changed",
  "data": {
    "missionId": "msn_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "decisionId": "csd_abc123def456ghi789jk",
    "outcome": "Admitted"
  },
  "timestamp": "2026-03-07T12:35:00.100Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.missionId` | string | Mission ID |
| `data.voyageId` | string \| null | Parent voyage ID |
| `data.decisionId` | string \| null | Recorded decision ID, or null for `RecoveryAuthorized` |
| `data.outcome` | string | `Admitted`, `Waiting` or `RecoveryAuthorized` |

### mission.waiting_gate_changed

Broadcast to the mission's tenant when a Pending mission starts waiting on a different scheduling gate (for example
from `Parent` to `CaptainSlot`). It is sent once per gate change, never per scheduler tick, so a mission that keeps
waiting on the same gate sends nothing more. Not recorded as an event; the full history is
`GET /api/v1/missions/{id}/waits`.

```json
{
  "type": "mission.waiting_gate_changed",
  "data": {
    "tenantId": "ten_default",
    "missionId": "msn_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "vesselId": "vsl_abc123def456ghi789jk",
    "gate": "CaptainSlot",
    "previousGate": "Parent",
    "detail": "CaptainSlotsFull",
    "sinceUtc": "2026-03-07T12:35:00.100Z"
  },
  "timestamp": "2026-03-07T12:35:00.100Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.missionId` | string | Mission ID |
| `data.voyageId` | string \| null | Voyage ID |
| `data.vesselId` | string \| null | Vessel ID |
| `data.gate` | string | Gate the mission now waits on: `Dependency`, `Parent`, `IntegrationBarrier`, `BroadScope`, `BranchLock`, `VesselVoyageSlot`, `VoyageMissionSlot`, `CaptainSlot`, `EndpointSlot`, `RuntimeSlot`, `GlobalSlot`, `Placement`, `LaunchBackoff` or `Other` |
| `data.previousGate` | string \| null | Gate it waited on before, or null when the wait just began |
| `data.detail` | string \| null | Selection reason code or blocker reason recorded with the wait |
| `data.sinceUtc` | string | When the wait on `gate` began |

### mission.starving and concurrency.limit_exceeded

Both are recorded as events (`GET /api/v1/events`) and pushed live with the recorded `ArmadaEvent` as `data`.

- `mission.starving`: a Pending mission has waited longer than `Concurrency.StarvationWarningMinutes`. Sent once per
  waiting episode. `data.payload` is a JSON string with `MissionId`, `Gate` and `WaitedMinutes`. Delivered to the
  mission's tenant.
- `concurrency.limit_exceeded`: the invariant monitor observed more work than a captain, vessel, runtime, endpoint or
  global limit allows. `data.payload` is a JSON string with `Gate`, `Count`, `Limit` and `Cause` (`limit_lowered`,
  `unknown` or `unexpected`). Captain and vessel overruns go to the owning tenant; runtime, endpoint and global
  overruns have no tenant and reach only global admins.

### mission.status_changed

Broadcast (and recorded as an event) every time a mission's status changes, whoever changed it: dispatch, launch,
completion, landing, recovery, review, or an operator. Every change goes through one transition, so each one produces
exactly one event, and an update that keeps the status produces none. It carries the generic event fields plus the new
and previous status as typed fields, so clients never need to read them from the `message` text (which is not stable).
The recorded event's `Payload` (REST and MCP events) holds the same two values as `{"Status": ..., "PreviousStatus": ...}`.

```json
{
  "type": "mission.status_changed",
  "message": "Mission msn_abc123def456ghi789jk status changed",
  "data": {
    "entityType": "mission",
    "entityId": "msn_abc123def456ghi789jk",
    "captainId": "cpt_abc123def456ghi789jk",
    "missionId": "msn_abc123def456ghi789jk",
    "vesselId": "vsl_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "status": "WorkProduced",
    "previousStatus": "InProgress"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"mission.status_changed"` |
| `message` | string | Human-readable description (not stable; do not parse) |
| `data.entityType` | string | `"mission"` |
| `data.entityId` / `data.missionId` | string | Mission ID (prefix `msn_`) |
| `data.captainId` | string \| null | Assigned captain |
| `data.vesselId` | string \| null | Mission's vessel |
| `data.voyageId` | string \| null | Mission's voyage |
| `data.status` | string | New [MissionStatusEnum](#missionstatusenum) value |
| `data.previousStatus` | string \| null | Previous [MissionStatusEnum](#missionstatusenum) value, or null when unknown |
| `timestamp` | string | ISO 8601 UTC timestamp |

The .NET client reads this payload as `Armada.Client.Socket.MissionStatusChangedEvent` (`MissionStatus` and
`PreviousMissionStatus` are the typed values).

---

### voyage.changed

Broadcast when a voyage state changes.

```json
{
  "type": "voyage.changed",
  "data": {
    "id": "vyg_abc123def456ghi789jk",
    "status": "Complete",
    "title": "API Hardening"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"voyage.changed"` |
| `data.id` | string | Voyage ID (prefix `vyg_`) |
| `data.status` | string | New [VoyageStatusEnum](#voyagestatusenum) value |
| `data.title` | string \| null | Voyage title |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### voyage.blockers_changed

Broadcast (1.7.0) when a voyage's set of blockers changes: a blocker appeared, cleared, or changed reason. After a
voyage's missions or captain selection change, the Admiral recomputes its blockers once the burst settles (one second)
and sends this only when the set differs from the last one sent. Read the full report with
`GET /api/v1/voyages/{id}/blockers` (REST) or `get_voyage_blockers` (MCP). Scoped like `voyage.changed`.

```json
{
  "type": "voyage.blockers_changed",
  "data": {
    "voyageId": "vyg_abc123def456ghi789jk",
    "finished": false,
    "mainReason": "HeldForReview",
    "mainMissionId": "msn_abc123",
    "blockerCount": 2,
    "summary": "Stage \"Write tests\" is held for review and waits for a person to approve or deny it.",
    "computedUtc": "2026-12-03T10:15:00Z"
  },
  "timestamp": "2026-12-03T10:15:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"voyage.blockers_changed"` |
| `data.voyageId` | string | Voyage ID |
| `data.finished` | bool | True when the voyage finished; it then has no blockers |
| `data.mainReason` | string \| null | The main blocker's reason, or null when nothing blocks the voyage |
| `data.mainMissionId` | string \| null | The main blocker's stage |
| `data.blockerCount` | int | Total blockers |
| `data.summary` | string | The report's sentence (English) |
| `data.computedUtc` | string | When the report was computed |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### captain.changed

Broadcast when a captain's state changes (e.g., idle to working, working to stalled). Captain payloads (this event and
the captain commands) carry the read-only 1.6.0 fields `LaunchHarborId` (the Harbor the captain launches on for runtime
login purposes, null for the Admiral host) and `LaunchesOnAdmiral`.

```json
{
  "type": "captain.changed",
  "data": {
    "id": "cpt_abc123def456ghi789jk",
    "state": "Working",
    "name": "captain-1",
    "loginId": "rlg_abc123def456ghi789jk"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"captain.changed"` |
| `data.id` | string | Captain ID (prefix `cpt_`) |
| `data.state` | string | New [CaptainStateEnum](#captainstateenum) value |
| `data.name` | string \| null | Captain display name |
| `data.loginId` | string \| null | Runtime login (`rlg_`) the captain runs as (1.6.0); null for the host default login |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### employee.changed

Broadcast (2.0.0) after an employee was created, updated, rolled back, moved, retired or restored. A tenant-wide employee goes to every
socket of its tenant, and a user-specific one only to its owner and the admins. The payload carries no part of the
definition: read the employee again for it. A retirement is one event, and the reports it moves raise none of their own, so
a client that shows the tree reads it again.

```json
{
  "type": "employee.changed",
  "data": {
    "employeeId": "emp_abc123",
    "name": "Payments Builder",
    "kind": "Updated",
    "status": "Active",
    "parentEmployeeId": "emp_def456",
    "revisionId": "erv_abc123",
    "changedUtc": "2026-12-16T09:00:00Z"
  },
  "timestamp": "2026-12-16T09:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.employeeId`, `data.name` | string | The employee |
| `data.kind` | string | `Created`, `Updated`, `RolledBack`, `Moved` (a new manager, from a move or an update), `Retired` or `Restored` |
| `data.status` | string | `Active`, `Frozen` or `Retired`, after the change |
| `data.parentEmployeeId` | string? | Manager after the change, or null for a root |
| `data.revisionId` | string? | Active revision after the change |
| `data.changedUtc` | string | When it changed |

---

### employee.retuned and trial.changed

Broadcast (2.0.0) to those who may read the employee: `employee.retuned` when a retune activates a revision, starts a
trial or shadow run, or writes a project override; `trial.changed` when a trial starts, counts a run or ends. See
[RETUNING.md](RETUNING.md).

```json
{ "type": "employee.retuned", "data": { "employeeId": "emp_abc123", "revisionId": "erv_abc123", "origin": "Person", "classes": ["Instructions"], "effect": "StartsTrial", "trialId": "trl_abc123", "changedUtc": "2026-12-17T09:00:00Z" }, "timestamp": "2026-12-17T09:00:00Z" }
{ "type": "trial.changed", "data": { "trialId": "trl_abc123", "employeeId": "emp_abc123", "revisionId": "erv_abc123", "state": "Finished", "outcome": "Better", "changedUtc": "2026-12-18T09:00:00Z" }, "timestamp": "2026-12-18T09:00:00Z" }
```

A retune is also stored as an `employee.retuned` record in the events list, with the employee that retuned (or none for a
person), the revision, the executive above the employee and the lineage ([TELEMETRY.md](TELEMETRY.md)).

### employee.hired

Broadcast (2.0.0) to the sockets of the tenant when an employee is hired, by a person or by an employee with `Hire` authority.
`data` is the stored event: `message` says who hired whom, `entityId` is the new employee, `employeeId` the employee that
hired (null for a person), and `payload` holds `EmployeeId`, `HirerEmployeeId`, `ManagerEmployeeId`, `TemplateId`, `Origin`
and `AuthorityItemIds`. A hire that becomes a hire request has hired nobody yet, so it raises no event. See
[HIRING.md](HIRING.md).

### task.changed

Broadcast (2.0.0) to the sockets of the tenant when a manager assigns work with `assign_work` and when the task changes state.
The payload carries ids and the state only: read `GET /api/v1/agent-tasks/{id}` for the rest. See
[AGENT_TASKS.md](AGENT_TASKS.md).

```json
{ "type": "task.changed", "data": { "id": "tsk_abc123", "kind": "Mission", "state": "Working", "employeeId": "emp_abc123", "callerEmployeeId": "emp_def456", "lineageId": "lin_abc123" }, "timestamp": "2026-12-18T09:00:00Z" }
```

### plan.fit

Broadcast (2.0.0) to the tenant when the slices of a plan pass or fail the fit check at dispatch. `data` is the recorded
`ArmadaEvent`; its `Payload` holds the plan id, the outcome (`Dispatched`, `SentBack` or `Escalated`), the result and the
number of slices and findings. A preview broadcasts nothing. See [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

### wake.changed, trigger.fired and report.filed

Broadcast (2.0.0) to the sockets of the tenant: `wake.changed` when a wake is claimed, starts or ends, when a one-time
wake is set or cancelled, and when its order changes state with it; `trigger.fired` when a trigger receives a delivery and when what it started is known;
`report.filed` when an employee files a report or a brief. The payloads carry ids and states only, never the text of a report or
the payload of a delivery. See [STANDING_ORDERS.md](STANDING_ORDERS.md), [TRIGGERS.md](TRIGGERS.md) and
[REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

```json
{ "type": "wake.changed", "data": { "id": "wak_abc123", "standingOrderId": "sor_abc123", "employeeId": "emp_abc123", "state": "Ended", "outcome": "Quiet", "orderState": "Active" }, "timestamp": "2026-12-18T09:00:00Z" }
{ "type": "trigger.fired", "data": { "id": "tfr_abc123", "triggerId": "trg_abc123", "kind": "Webhook", "outcome": "Accepted", "result": "Started", "startedKind": "Wake", "startedId": "wak_abc123", "lineageId": "lin_abc123" }, "timestamp": "2026-12-18T09:00:00Z" }
{ "type": "report.filed", "data": { "id": "rpt_abc123", "employeeId": "emp_abc123", "kind": "Status", "health": "AtRisk", "audience": "Manager" }, "timestamp": "2026-12-18T09:00:00Z" }
```

### chat.changed

Broadcast (2.0.0) to the sockets of the tenant when a chat connection, a link or a linked account changes, and when a post is queued,
sent or could not be delivered. `kind` is `Connection`, `Link`, `Person` or `Post`; `state` is the state of a connection or a post, else null.
See [CHAT.md](CHAT.md).

```json
{ "type": "chat.changed", "data": { "id": "chc_abc123", "kind": "Connection", "connectionId": "chc_abc123", "state": "Connected" }, "timestamp": "2026-12-19T09:00:00Z" }
```

### peer.changed

Broadcast (2.0.0) to the sockets of the tenant when a peer or its remote agent changes, with `id`, `change`, `peerState` and
`agentState`. See [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md).

### lineage.changed and freeze.changed

Broadcast (2.0.0) to the sockets of the tenant when a lineage opens, is frozen, is released or closes, and when a freeze is
placed or released. A freeze of the server belongs to no tenant, so only global admins receive it. The payloads carry ids and
the state only: read the record again for the rest.

```json
{ "type": "lineage.changed", "data": { "id": "lin_abc123", "rootLineageId": "lin_abc123", "state": "Frozen" }, "timestamp": "2026-12-17T09:00:00Z" }
{ "type": "freeze.changed", "data": { "id": "frz_abc123", "scope": "Lineage", "scopeId": "lin_abc123", "state": "Active" }, "timestamp": "2026-12-17T09:00:00Z" }
```

| Field | Type | Description |
|---|---|---|
| `data.id` | string | The lineage or freeze |
| `data.rootLineageId` | string | First lineage of the chain (`lineage.changed`) |
| `data.scope`, `data.scopeId` | string, string? | What the freeze holds (`freeze.changed`) |
| `data.state` | string | `Open`, `Frozen` or `Closed` for a lineage; `Active` or `Released` for a freeze |

The `freeze` and `unfreeze` commands run as their routes, so the rules of
[FREEZES.md](FREEZES.md#who-may-freeze-and-release) decide who may place and release a freeze, and a refusal carries the same
status and message as on REST. A member of an executive's office may freeze it; releasing takes an approver of the office, a
tenant admin, or for a freeze of the server a global admin.

---

### credential.revealed

Broadcast (2.0.0) when somebody showed the value of a token again ([OPERATIONS.md](OPERATIONS.md#who-can-show-a-token-again)).
It goes to the admins of the token's tenant, the token's owner and the global admins. The value is never in it.

```json
{
  "type": "credential.revealed",
  "data": {
    "revealId": "rvl_abc123",
    "credentialId": "crd_abc123",
    "ownerUserId": "usr_abc123",
    "revealedByUserId": "usr_def456",
    "reason": "CI lost its token after the runner was rebuilt",
    "createdUtc": "2026-12-17T09:00:00Z"
  },
  "timestamp": "2026-12-17T09:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.revealId` | string | The stored reveal, listed by `GET /api/v1/reveals` |
| `data.credentialId`, `data.ownerUserId` | string | The token and its owner |
| `data.revealedByUserId`, `data.reason` | string | Who showed it and why |
| `data.createdUtc` | string | When |

---

### secret.expiring

Broadcast (2.0.0) to the admins of the tenant and the global admins when a secret of the vault enters a stage on the way to its
expiry: `Notice` from a quarter of its life, `Urgent` in its last three days, `Expired` after it. Each stage is sent once for a
value, also across a restart.

| Field | Type | What it is |
|---|---|---|
| `data.secretId` | string | The secret |
| `data.stage` | string | `Notice`, `Urgent` or `Expired` |
| `data.message` | string | Its name and the date. Never its value |
| `data.createdUtc` | string | When, in UTC |

### secret.granted, secret.grant_revoked, secret.withheld

Broadcast (2.0.0) to the tenant when a secret is [granted](VAULT.md#giving-a-secret-to-an-employee), when a grant is taken back, and
when a mission started without a secret that was granted to its employee. None of them holds a value.

| Field | Type | What it is |
|---|---|---|
| `data.grantId`, `data.secretId` | string | The grant and its secret |
| `data.employeeId`, `data.workflowProfileId`, `data.toolServerId` | string \| null | Who holds the grant. Not in `secret.withheld` |
| `data.missionId`, `data.reason` | string | Only in `secret.withheld`: the mission, and why, for example `WrongHost` or `WrongRegistry` |
| `data.message` | string | The same in words |
| `data.createdUtc` | string | When, in UTC |

### secret.revealed

Broadcast (2.0.0) when somebody read the value of a secret in the vault ([VAULT.md](VAULT.md#who-reveals-a-secret)). It goes
to the admins of the secret's tenant and the global admins. The value is never in it. When a personal token asked through its
reveal scope, `tokenId` names the token and `scopedByUserId` the admin who scoped it; both are null when a person asked.

```json
{
  "type": "secret.revealed",
  "data": {
    "revealId": "rvl_abc123",
    "secretId": "sec_abc123",
    "revealedByUserId": "usr_def456",
    "tokenId": "crd_abc123",
    "scopedByUserId": "usr_abc123",
    "reason": "",
    "createdUtc": "2026-12-17T09:00:00Z"
  },
  "timestamp": "2026-12-17T09:00:00Z"
}
```

| Field | Type | Description |
|---|---|---|
| `data.revealId` | string | The stored reveal, listed by `GET /api/v1/reveals` |
| `data.secretId` | string | The secret |
| `data.revealedByUserId`, `data.reason` | string | Who read it and why; a scoped token gives no reason |
| `data.tokenId`, `data.scopedByUserId` | string? | The token that asked and the admin who scoped it, or null |
| `data.createdUtc` | string | When |

---

### artifact.created

Broadcast (2.0.0) when an [artifact](ARTIFACTS.md) was stored. It goes to the artifact's tenant, as a
[generic event](#generic-events) with `entityType` `artifact`, `entityId` the artifact's id, and `missionId`, `employeeId`
and `lineageId` when a run stored it. The content is never in it: read it with `get_artifact` and the content route.

---

### account.changed_from_outside

Broadcast (2.0.0) when somebody outside a tenant, such as a global admin or the sign-up service, added an administrator to
the tenant, made someone an administrator, set an administrator's password, turned an administrator's account on again or
changed its address. It goes to the admins of the tenant, the person whose account it is and the global admins. `data` is
the recorded event (`eventType` `account.changed_from_outside`, `entityType` `user`, `entityId` the account, a readable
`message`). While `access.outsideChangeHoldHours` runs, that account can neither reveal a token nor lend an approval.

---

### login.changed

Broadcast (1.6.0) when a runtime login is created, updated, verified, renewed, bound to or unbound from a captain, or
deleted. Delivered with the same rules as `captain.changed`. The payload never carries a directory, an API key or a
token; re-fetch the login for detail.

```json
{
  "type": "login.changed",
  "data": {
    "loginId": "rlg_abc123def456ghi789jk",
    "name": "personal@example.com",
    "runtime": "ClaudeCode",
    "harborId": null,
    "kind": "StatusChanged",
    "status": "SignedIn",
    "captainId": null,
    "changedUtc": "2026-11-28T12:35:00.000Z"
  },
  "timestamp": "2026-11-28T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"login.changed"` |
| `data.loginId` | string | Runtime login ID (prefix `rlg_`) |
| `data.name` | string | Login name |
| `data.runtime` | string | The login's runtime |
| `data.harborId` | string \| null | The login's Harbor, or null for the Admiral host |
| `data.kind` | string | `Created`, `Updated`, `StatusChanged`, `CaptainBound`, `CaptainUnbound` or `Deleted` |
| `data.status` | string | The login's status after the change |
| `data.captainId` | string \| null | The captain a bind or unbind concerns |
| `data.changedUtc` | string | When the change happened |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### login.renewal_failed

Broadcast (1.6.0) once when a runtime login's idle sign-in renewal fails twice in a row (the count is
`RuntimeLoginRenewalApplier.NotifyAfterFailures`). `data` is the recorded event (`eventType` `login.renewal_failed`,
`entityType` `runtime_login`, `entityId` the login, a readable `message`). Delivered with the same rules as
`login.changed`.

---

### check-run.changed

Broadcast when a structured check run is created, imported, updated, or retried.

```json
{
  "type": "check-run.changed",
  "data": {
    "id": "chk_abc123def456ghi789jk",
    "status": "Passed",
    "type": "UnitTest",
    "vesselId": "vsl_abc123def456ghi789jk",
    "label": "Unit tests"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"check-run.changed"` |
| `data` | object | Full serialized `CheckRun` payload with enum values emitted as strings |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### objective.changed

Broadcast when an objective or backlog record is created or updated.

```json
{
  "type": "objective.changed",
  "data": {
    "id": "obj_abc123def456ghi789jk",
    "status": "Scoped",
    "title": "Stabilize May rollout"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"objective.changed"` |
| `data` | object | Full serialized `Objective` payload with enum values emitted as strings, including backlog metadata and linkage fields |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### deployment.changed

Broadcast when a deployment record changes, including approval, execution, verification, and rollback state.

```json
{
  "type": "deployment.changed",
  "data": {
    "id": "dpl_abc123def456ghi789jk",
    "title": "Release 1.4.0 to staging",
    "status": "Running",
    "environmentId": "env_abc123def456ghi789jk",
    "environmentName": "Staging",
    "verificationStatus": "NotRun",
    "...": "..."
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"deployment.changed"` |
| `data` | object | Full serialized `Deployment` payload with enum values emitted as strings (`status`: `PendingApproval`, `Running`, `Succeeded`, `VerificationFailed`, `Failed`, `Denied`, `RollingBack`, `RolledBack`; `verificationStatus`: `NotRun`, `Running`, `Passed`, `Failed`, `Partial`, `Skipped`). `environmentName` is the display name of the target environment (clients that name a deployment the way the inbox does use `environmentName`, else the deployment `id`) |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### deployment.progress

Broadcast together with every `deployment.changed`, carrying a compact progress view of the same deployment.

```json
{
  "type": "deployment.progress",
  "data": {
    "id": "dpl_abc123def456ghi789jk",
    "title": "Release 1.4.0 to staging",
    "status": "Running",
    "verificationStatus": "NotRun",
    "environmentId": "env_abc123def456ghi789jk",
    "environmentName": "Staging",
    "startedUtc": "2026-03-07T12:34:00.000Z",
    "completedUtc": null,
    "lastUpdateUtc": "2026-03-07T12:35:00.000Z"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"deployment.progress"` |
| `data.id` | string | Deployment ID (prefix `dpl_`) |
| `data.title` | string | Deployment title |
| `data.status` | string | Current deployment status |
| `data.verificationStatus` | string | Current verification status |
| `data.environmentId` | string \| null | Target environment ID (prefix `env_`) |
| `data.environmentName` | string \| null | Target environment name |
| `data.startedUtc` | string \| null | Execution start timestamp |
| `data.completedUtc` | string \| null | Completion timestamp |
| `data.lastUpdateUtc` | string | Last update timestamp |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### environment.health

Broadcast together with `deployment.changed` whenever the deployment names an environment (by `environmentId` or
`environmentName`), carrying the rollout-monitoring and verification evidence for that environment.

```json
{
  "type": "environment.health",
  "data": {
    "environmentId": "env_abc123def456ghi789jk",
    "environmentName": "Staging",
    "id": "dpl_abc123def456ghi789jk",
    "title": "Release 1.4.0 to staging",
    "status": "Succeeded",
    "verificationStatus": "Passed",
    "lastMonitoredUtc": "2026-03-07T12:40:00.000Z",
    "lastRegressionAlertUtc": null,
    "latestMonitoringSummary": "Health endpoint returned 200 OK",
    "monitoringFailureCount": 0
  },
  "timestamp": "2026-03-07T12:40:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"environment.health"` |
| `data.environmentId` | string \| null | Environment ID (prefix `env_`) |
| `data.environmentName` | string \| null | Environment name |
| `data.id` | string | Deployment ID (prefix `dpl_`) the update comes from |
| `data.title` | string | Deployment title |
| `data.status` | string | Deployment status |
| `data.verificationStatus` | string | Deployment verification status |
| `data.lastMonitoredUtc` | string \| null | Last rollout-monitoring check |
| `data.lastRegressionAlertUtc` | string \| null | Last regression alert |
| `data.latestMonitoringSummary` | string \| null | Latest monitoring summary text |
| `data.monitoringFailureCount` | int | Consecutive monitoring failures |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### incident.changed

Broadcast when an incident record is created or updated.

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"incident.changed"` |
| `data` | object | Full serialized `Incident` payload (prefix `inc_`; `status`: `Open`, `Monitoring`, `Mitigated`, `RolledBack`, `Closed`; `severity`: `Critical`, `High`, `Medium`, `Low`; includes `environmentId` and `environmentName`) |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### runbook-execution.changed

Broadcast when a runbook execution is started, updated, or finished.

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"runbook-execution.changed"` |
| `data` | object | Full serialized `RunbookExecution` payload (prefix `rbx_`; `status`: `Running`, `Completed`, `Cancelled`; includes `environmentId` and `environmentName`) |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### approval-needed

Broadcast when a mission enters review and awaits an explicit approve or deny decision.

```json
{
  "type": "approval-needed",
  "data": {
    "entityType": "mission",
    "entityId": "msn_abc123def456ghi789jk",
    "missionId": "msn_abc123def456ghi789jk",
    "title": "Review login rate limiting",
    "status": "Review",
    "vesselId": "vsl_abc123def456ghi789jk",
    "voyageId": "vyg_abc123def456ghi789jk",
    "reviewRequestedUtc": "2026-03-07T12:35:00.000Z"
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"approval-needed"` |
| `data.entityType` | string | Currently `"mission"` |
| `data.entityId` | string | Entity identifier requiring approval |
| `data.missionId` | string | Mission identifier |
| `data.title` | string \| null | Mission title |
| `data.status` | string | Current mission status, normally `Review` |
| `data.vesselId` | string \| null | Linked vessel ID |
| `data.voyageId` | string \| null | Linked voyage ID |
| `data.reviewRequestedUtc` | string \| null | Review request timestamp |
| `timestamp` | string | ISO 8601 UTC timestamp |

---

### Conversation events

Sent to the sockets of the person who started the conversation, and of the people who may read it while it is shared. Every payload except `conversation.folders.changed` carries `conversationId`. Field names are camelCase.

| Type | Payload | When |
|---|---|---|
| `turn.changed` | `{ conversationId, turnId, state, messageId, error? }` | `state` is `started`, then `completed`, `failed`, or `cancelled` (`messageId` is the persisted reply or error message, null when cancelled) |
| `employee.inbox.changed` | `{ employeeId, conversationId, queuedMessageIds, waitReason, waitDetail }` | What waits for an executive in a conversation changed, or the reason its turn cannot start did. `queuedMessageIds` is the whole queue, oldest first; the last two are null once the turn runs |
| `conversation.chunk` | `{ conversationId, turnId, delta }` | Streamed reply text of a running turn |
| `conversation.thinking` | `{ conversationId, turnId, delta }` | Streamed reasoning (when `ShowThinking`) |
| `conversation.tool` | `{ conversationId, turnId, phase, id, name, arguments, ok, elapsedMs, result, permissionDenied }` | A tool call started (`phase: "started"`) or completed (`"completed"`). `permissionDenied` is `true` when the CLI refused the call because the turn's CLI tool permission policy did not grant it (Claude Code reports this in its result event, so a second `completed` event for an already completed call can arrive at the end of the turn); null otherwise |
| `conversation.message` | `{ conversationId, message }` | Any persisted message (user, reply, proposal card, action result, work update, summary, error, CLI permission card) with `toolCallCount` (read the calls with `POST /api/v1/conversations/{id}/tool-calls/enumerate`), and `proposal`, `trackedWork`, and `cliPermissionRequest` embedded, and a captain reply's turn telemetry in `metrics` (see `ConversationMessage` in REST_API.md); also re-sent for a confirm card when its proposal is decided and for a CLI permission card when its request is decided, expires, or is cancelled. The captain's reply is sent twice: empty when the turn starts, and whole when it ends, with the same `id` |
| `proposal.changed` | `{ conversationId, proposal }` | A proposal was created or changed status (`expiresUtc` set while pending) |
| `conversation.work` | `{ conversationId, trackedWorkId, snapshot, trackedWork }` | The snapshot of tracked work changed: counts with `missionCount` and `targetCount`, no rows (see `TrackedWorkSnapshot` in REST_API.md; rows are paged with `.../work/{workId}/missions/enumerate` and `.../targets/enumerate`) |
| `conversation.changed` | `{ conversationId, conversation }` | Title, counters (`messageCount`, `unreadCount`), `activeWorkCount`, or `activeTurnId` changed. `folderId` and `folderPosition` are filled only for the person who started it |
| `conversation.folders.changed` | `{ employeeId }` | A [conversation folder](REST_API.md#conversation-folders) with this executive was created, changed or deleted, or conversations were moved. Sent only to the folders' owner. Read the folders again, because one move shifts others |

The direct captain chat endpoint (`POST /api/v1/captains/{id}/chat` with a `TurnId`) also streams `conversation.chunk`,
`conversation.thinking`, and `conversation.tool` (without `conversationId`) to the caller's own sockets only.

```json
{
  "type": "proposal.changed",
  "data": {
    "conversationId": "ath_muu5...",
    "proposal": { "id": "aap_muu5...", "toolName": "dispatch", "status": "Pending", "summaryText": "Dispatch voyage \"Fix flaky test\" to vessel vsl_... with 1 mission(s)", "expiresUtc": "2026-10-04T19:00:00Z" }
  },
  "timestamp": "2026-10-04T18:00:00.000Z"
}
```

### Colleague events

Broadcast (2.0.0) to the sockets of the tenant when employees work with each other. The payloads carry ids and states only, never
the text: read the record again for it.

| Type | Payload | When |
|---|---|---|
| `consult.changed` | `{ id, state, askerEmployeeId, employeeId, lineageId }` | A question to a colleague is asked, runs or ends |
| `message.sent` | `{ id, messageThreadId, senderEmployeeId, urgency, lineageId }` | A message is sent |
| `finding.changed` | `{ id, state, subjectKind, severity, disposition, authorEmployeeId, addresseeEmployeeId, lineageId, voyageId, missionId }` | A finding is filed, answered, reopened, disputed or closed |
| `escalation.changed` | `{ id, state, level, holderEmployeeId, lineageId, missionId }` | An escalation opens, moves to another level or is answered |
| `dispute.changed` | `{ id, state, level, holderEmployeeId, lineageId, missionId }` | A dispute opens, moves to another level or is decided |
| `authority.changed`, `budget.changed` | `{ id, employeeId }` | What an employee may do without asking, or a budget, changed |

See [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md), [AUTHORITY.md](AUTHORITY.md) and [GUARDS.md](GUARDS.md).

### guard.tripped

Broadcast (2.0.0) to the sockets of the tenant when a [guard](GUARDS.md) stops a chain of work: `id`, `guard`, `action` (what it did, such as
`FreezeLineage`), `lineageId`, `employeeId`, `freezeId`, `limit` and `used`.

### Release and publishing events

Broadcast (2.0.0) to the sockets of the tenant. `release.progress` tells how far a release is, `release.approval` that a person has to
approve a version or a withdrawal, or did, and `release.intent` what became of the claim to publish a package. All three carry
`id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId` and `lineageId`. `propagation.changed` (the update of the repositories
that use a release), `outward.changed` (a post where strangers read) and `registry.changed` (a package registry) carry `id` and
`employeeId`. See [PUBLISHING.md](PUBLISHING.md) and [REGISTRIES.md](REGISTRIES.md).

### usage.snapshot

Broadcast to the sockets of the tenant when the usage of an account was captured: `tenantId`, `snapshotId`, `hostId`, `runtime`, `provider`,
`captainIds`, `capturedUtc` and `status`.

### CLI permission events

Sent when a CLI captain's permission prompt (for example a shell command under the `ApproveInArmada` policy) starts
waiting for an approver, and when it is allowed, denied, expires, or is cancelled. Requests that a rule decides at once
are recorded but not announced. Recipients are the request's approvers and owner (see
[Authentication](#authentication)); the all-tenants opt-in admits a global admin to other tenants' requests. Field names
are camelCase.

| Type | Payload | When |
|---|---|---|
| `cli_permission.requested` | `{ requestId, status, request }` | A request is `Pending` |
| `cli_permission.resolved` | `{ requestId, status, request }` | The request became `Allowed`, `Denied`, `Expired`, or `Cancelled` |

`request` is the [CliPermissionRequest](REST_API.md#clipermissionrequest) (tool, redacted input and summary, suggested
rule, captain, mission, vessel or conversation, `expiresUtc`, decision fields) with `canDecide` and `canRemember` computed for
the receiving socket's identity (`canDecide` is false once the request is no longer pending).

```json
{
  "type": "cli_permission.requested",
  "data": {
    "requestId": "cpr_muu5...",
    "status": "Pending",
    "request": { "id": "cpr_muu5...", "toolName": "Bash", "summaryText": "npm test", "suggestedRule": "Bash(npm test:*)", "captainId": "cpt_...", "conversationId": "ath_...", "status": "Pending", "expiresUtc": "2026-10-05T12:10:00Z", "canDecide": true, "canRemember": true }
  },
  "timestamp": "2026-10-05T12:00:00.000Z"
}
```

### Question events

Sent when an executive asks [questions in a conversation](REST_API.md#questions-in-a-conversation), and when they are answered,
dismissed or superseded by a typed message. Recipients are those of the [conversation events](#conversation-events). Field names
are camelCase.

| Type | Payload | When |
|---|---|---|
| `question.asked` | `{ questionSetId, conversationId, messageId, state, questionSet }` | A set is `Open` |
| `question.closed` | `{ questionSetId, conversationId, messageId, state, questionSet }` | The set became `Answered`, `Dismissed` or `Superseded` |

`questionSet` is the whole `ConversationQuestionSet`, with the answers once it is answered. When the conversation is deleted, no
`question.closed` is sent. A signed-in person answers with the command `answer_conversation_questions` and closes with
`dismiss_conversation_questions`.

```json
{
  "type": "question.asked",
  "data": {
    "questionSetId": "cqs_muu5...",
    "conversationId": "ath_...",
    "messageId": "amg_...",
    "state": "Open",
    "questionSet": { "id": "cqs_muu5...", "conversationId": "ath_...", "messageId": "amg_...", "employeeId": "emp_...", "state": "Open", "questions": [{ "question": "Which database?", "kind": "SingleChoice", "options": [{ "label": "SQLite" }, { "label": "PostgreSQL", "detail": "For several Admirals" }], "recommendation": 1 }], "answers": [] }
  },
  "timestamp": "2026-12-29T12:00:00.000Z"
}
```

### Planning session events (removed in 2.0.0)

The `planning-session.*` and `objective-refinement-session.*` events are no longer sent: planning happens in a
conversation, whose turns send the [conversation events](#conversation-events).

### Black box events

Sent when the [black box](REST_API.md#black-box) captures, analyzes, resolves or deletes an entry, falls back to the
database store, finishes a garbage collection pass, or runs a recovery path. Each is also recorded as an event
(`EntityType` `blackbox`, `EntityId` the entry id, `Payload` the same values) readable through REST and MCP events.
The envelope carries a `message` (not stable; do not parse it). Delivery follows the entry's tenant: every socket of
that tenant (and global admins opted in to all tenants) receives the event, even though REST and MCP reads of a regular
user's entries are narrowed to their owner. `blackbox.gc_completed` has no tenant and reaches global admins only.
Field names are camelCase; enum values are strings.

| Type | Payload | When |
|---|---|---|
| [`blackbox.captured`](#blackboxcaptured) | `{ entryId, missionId, voyageId, vesselId, phase, step, kind, attempt, captureMode }` | An entry was captured (inline at the failure site, by the sweeper, or by a backfill) |
| [`blackbox.capture_failed`](#blackboxcapture_failed) | `{ missionId, voyageId, step, error }` | A capture threw; the failure itself is unaffected |
| [`blackbox.analyzed`](#blackboxanalyzed) | `{ entryId, missionId, voyageId, state, triage, rulesVersion }` | Enrichment and analysis finished (also after a re-analysis) |
| [`blackbox.resolved`](#blackboxresolved) | `{ entryId, missionId, voyageId, resolution }` | The resolution was set or reopened |
| [`blackbox.deleted`](#blackboxdeleted) | `{ entryId, missionId, voyageId, reason }` | An entry was deleted (`reason` `Manual`, `Purge`, `Expired`, `Evicted`, `Cascade`, `Retry` or `TenantDeleted`) |
| [`blackbox.storage_fallback`](#blackboxstorage_fallback) | `{ entryId, from, to, error }` | The configured store failed and the entry was written to the database instead |
| [`blackbox.gc_completed`](#blackboxgc_completed) | The `BlackBoxGcReport` (`dryRun`, `startedUtc`, `finishedUtc`, `durationMs`, `expired`, `evicted`, `cascaded`, `retriedDeletes`, `orphansRemoved`, `objectsMissing`, `bytesFreed`, `failures`, `candidateEntryIds`, `errors`) | A garbage collection pass finished |
| [`blackbox.recovery_run`](#blackboxrecovery_run) | `{ entryId, pathId, recommendationId, dryRun, succeeded, stepsRun, stepsFailed, userId }` | Every recovery dry run and run, and every recommendation dry run and apply |

#### blackbox.captured

```json
{
  "type": "blackbox.captured",
  "message": "Black box captured for msn_mvu1fjp0_9Wd6Uuyp262: External/OperatorTransition",
  "data": {
    "entryId": "bbx_mvu1ieiz_WMTEXGqlAJ5",
    "missionId": "msn_mvu1fjp0_9Wd6Uuyp262",
    "voyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
    "vesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv",
    "phase": "External",
    "step": "OperatorTransition",
    "kind": null,
    "attempt": 2,
    "captureMode": "Inline"
  },
  "timestamp": "2026-10-29T21:13:06.061924Z"
}
```

This entry was captured inline when an operator moved the mission to `Cancelled` (`PUT /api/v1/missions/{id}/status`).

#### blackbox.capture_failed

```json
{
  "type": "blackbox.capture_failed",
  "message": "Black box capture failed for msn_mvu1fjp0_9Wd6Uuyp262: The database is locked.",
  "data": {
    "missionId": "msn_mvu1fjp0_9Wd6Uuyp262",
    "voyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
    "step": "ProcessCrash",
    "error": "The database is locked."
  },
  "timestamp": "2026-10-29T21:13:06.061924Z"
}
```

`error` is redacted. The sweeper captures a missed failure later (`captureMode` `Sweeper`).

#### blackbox.analyzed

```json
{
  "type": "blackbox.analyzed",
  "message": "Black box analyzed: bbx_mvu1ieiz_WMTEXGqlAJ5",
  "data": {
    "entryId": "bbx_mvu1ieiz_WMTEXGqlAJ5",
    "missionId": "msn_mvu1fjp0_9Wd6Uuyp262",
    "voyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
    "state": "Analyzed",
    "triage": "External",
    "rulesVersion": 1
  },
  "timestamp": "2026-10-29T21:13:06.070652Z"
}
```

After `POST /api/v1/blackbox/{id}/reanalyze` the message reads `Black box re-analyzed: ...`.

#### blackbox.resolved

```json
{
  "type": "blackbox.resolved",
  "message": "Black box entry bbx_mvu1ftcv_zcdofOBmjhY set to Resolved",
  "data": {
    "entryId": "bbx_mvu1ftcv_zcdofOBmjhY",
    "missionId": "msn_mvu1fjp0_9Wd6Uuyp262",
    "voyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
    "resolution": "Resolved"
  },
  "timestamp": "2026-10-29T21:11:39.835678Z"
}
```

#### blackbox.deleted

```json
{
  "type": "blackbox.deleted",
  "message": "Black box entry deleted (Manual): bbx_mvu1ftep_b5OtDr4leub",
  "data": {
    "entryId": "bbx_mvu1ftep_b5OtDr4leub",
    "missionId": "msn_mvu1fjpe_wAvcJzyllyF",
    "voyageId": "vyg_mvu1fjoz_xO6urNkcaHp",
    "reason": "Manual"
  },
  "timestamp": "2026-10-29T21:15:02.118204Z"
}
```

#### blackbox.storage_fallback

```json
{
  "type": "blackbox.storage_fallback",
  "message": "Black box storage fell back to the database for bbx_mvu1ieiz_WMTEXGqlAJ5",
  "data": {
    "entryId": "bbx_mvu1ieiz_WMTEXGqlAJ5",
    "from": "S3",
    "to": "Database",
    "error": "The remote name could not be resolved: 's3.devbox.internal'"
  },
  "timestamp": "2026-10-29T21:13:06.064310Z"
}
```

#### blackbox.gc_completed

```json
{
  "type": "blackbox.gc_completed",
  "message": "Black box garbage collection: 2 expired, 0 evicted, 0 cascaded, 0 orphans removed, 0 objects missing, 0 failures",
  "data": {
    "dryRun": false,
    "startedUtc": "2026-10-29T22:10:34.416490Z",
    "finishedUtc": "2026-10-29T22:10:34.431002Z",
    "durationMs": 14,
    "expired": 2,
    "evicted": 0,
    "cascaded": 0,
    "retriedDeletes": 0,
    "orphansRemoved": 0,
    "objectsMissing": 0,
    "bytesFreed": 18734,
    "failures": 0,
    "candidateEntryIds": [],
    "errors": []
  },
  "timestamp": "2026-10-29T22:10:34.431500Z"
}
```

#### blackbox.recovery_run

```json
{
  "type": "blackbox.recovery_run",
  "message": "Recovery path bbx-exec-006.restart ran on black box entry bbx_mvu1ftcv_zcdofOBmjhY",
  "data": {
    "entryId": "bbx_mvu1ftcv_zcdofOBmjhY",
    "pathId": "bbx-exec-006.restart",
    "recommendationId": null,
    "dryRun": false,
    "succeeded": true,
    "stepsRun": 1,
    "stepsFailed": 0,
    "userId": "default"
  },
  "timestamp": "2026-10-29T21:11:39.804858Z"
}
```

A dry run reads `Recovery path ... dry run on black box entry ...`, a failed run `... failed on ...`, and a
recommendation `Recommendation <id> ...` (with `recommendationId` set).

---

### Generic Events

Broadcast when the Admiral records an entity event that has no dedicated payload (deletions, purges, review
decisions, landing outcomes, captain launches). Every generic event has the
same payload. The generic event types (also listed in [API_SURFACE_2.0.md](API_SURFACE_2.0.md#events)) are:

| Entity | Generic event types |
|---|---|
| Captain | `captain.launched`, `captain.batch_deleted` |
| Dock | `dock.deleted`, `dock.purged`, `dock.repaired`, `dock.unstuck`, `dock.batch_deleted` |
| Event | `event.deleted`, `event.batch_deleted` |
| Fleet | `fleet.batch_deleted` |
| Merge queue | `merge.purged`, `merge.batch_purged` |
| Mission | `mission.completed`, `mission.deleted`, `mission.landing_failed`, `mission.manual_complete_no_dock`, `mission.pull_request_open`, `mission.restarted`, `mission.review_approved`, `mission.review_denied`, `mission.work_produced`, `mission.batch_deleted`, the 1.7.0 stage time events `mission.stage_over_budget`, `mission.stage_rerouted` and `mission.stage_tiered_up_for_time` (see below), the waits of a run that needs an answer (`mission.waiting_for_approval`, `mission.awaiting_answer`, `mission.awaiting_amendment`, their ends `mission.approval_answered`, `mission.answer_received`, `mission.amendment_received`, and `mission.waiting_long` when its manager is told of a long wait), and [`mission.status_changed`](#missionstatus_changed) (which adds `status` and `previousStatus`) |
| Vessel | `vessel.batch_deleted` |
| Voyage | `voyage.deleted`, `voyage.batch_deleted` |

New types may be added in minor releases; clients must ignore types they do not recognize.

```json
{
  "type": "mission.deleted",
  "message": "Mission msn_abc123def456ghi789jk deleted",
  "data": {
    "entityType": "mission",
    "entityId": "msn_abc123def456ghi789jk",
    "captainId": null,
    "missionId": "msn_abc123def456ghi789jk",
    "vesselId": "vsl_abc123def456ghi789jk",
    "voyageId": null
  },
  "timestamp": "2026-03-07T12:35:00.000Z"
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Event type string (for example `"mission.deleted"`, `"mission.landing_failed"`, `"dock.purged"`) |
| `message` | string | Human-readable event description (not stable) |
| `data.entityType` | string \| null | Entity type (`mission`, `voyage`, `captain`, `dock`, ...) |
| `data.entityId` | string \| null | Entity identifier |
| `data.captainId` | string \| null | Related captain |
| `data.missionId` | string \| null | Related mission |
| `data.vesselId` | string \| null | Related vessel |
| `data.voyageId` | string \| null | Related voyage |
| `timestamp` | string | ISO 8601 UTC timestamp |

The 1.7.0 stage time events are raised when a stage runs over its budget or keeps missing its first-response timeout:
`mission.stage_over_budget` (the stage ran over; with `WarnOnly` it continues, once per running segment),
`mission.stage_rerouted` (the stage moved to another eligible captain and kept its dock and work; the slow captain is
excluded from the stage) and `mission.stage_tiered_up_for_time` (no other captain could take it, so it tiered up one
tier). A stage that can do neither is held `Blocked` for a person, which sends `mission.status_changed`. The socket
message carries the generic fields; the stored event's payload (`GET /api/v1/events/{id}`) is a `StageTimeEventPayload`:
`Trigger` (`Budget` or `FirstResponse`), `Action`, `Reason`, the effective `FirstResponseTimeoutMs`, `StageBudgetMinutes`
and `OverrunAction` each with its `*Source` (`Stage`, `Employee`, `Captain`, `Endpoint`, `Server`), `ElapsedMinutes`,
`FirstResponseTimeouts`, `FromCaptainId`, `FromCaptainName` and `ToCaptainName`.

---

### Every event

The complete list for this version, [generic events](#generic-events) included. All of them go to sockets that may read what the
event is about.

<!-- BEGIN GENERATED: events (scripts/common/generate-api-surface.sh) -->

119 events.

| Event | Fields of `data` |
|---|---|
| `account.changed_from_outside` | `ArmadaEvent` |
| `approval-needed` | `entityType`, `entityId`, `missionId`, `title`, `status`, `vesselId`, `voyageId`, `reviewRequestedUtc` |
| `artifact.created` | `ArmadaEvent` |
| `authority.changed` | `id`, `employeeId` |
| `blackbox.analyzed` | `BlackBoxAnalyzedPayload` |
| `blackbox.capture_failed` | `BlackBoxCaptureFailedPayload` |
| `blackbox.captured` | `BlackBoxCapturedPayload` |
| `blackbox.deleted` | `BlackBoxDeletedPayload` |
| `blackbox.gc_completed` | `BlackBoxGcReport` |
| `blackbox.recovery_run` | `BlackBoxRecoveryRunPayload` |
| `blackbox.resolved` | `BlackBoxResolvedPayload` |
| `blackbox.storage_fallback` | `BlackBoxStorageFallbackPayload` |
| `budget.changed` | `id`, `employeeId` |
| `captain-selection.changed` | `missionId`, `voyageId`, `decisionId`, `outcome` |
| `captain.batch_deleted` | [Generic](#generic-events) |
| `captain.changed` | `id`, `name`, `state`, `loginId` |
| `captain.launched` | [Generic](#generic-events) |
| `chat.changed` | `id`, `kind`, `connectionId`, `state` |
| `check-run.changed` | `CheckRun` |
| `cli_permission.requested` | `requestId`, `status`, `request` |
| `cli_permission.resolved` | `requestId`, `status`, `request` |
| `concurrency.limit_exceeded` | `ArmadaEvent` |
| `consult.changed` | `id`, `state`, `askerEmployeeId`, `employeeId`, `lineageId` |
| `conversation.changed` | `conversationId`, `conversation` |
| `conversation.chunk` | `conversationId`, `turnId`, `delta` |
| `conversation.folders.changed` | `employeeId` |
| `conversation.message` | `conversationId`, `message` |
| `conversation.thinking` | `conversationId`, `turnId`, `delta` |
| `conversation.tool` | `conversationId`, `turnId`, `phase`, `id`, `name`, `arguments`, `ok`, `elapsedMs`, `result`, `permissionDenied` |
| `conversation.work` | `conversationId`, `trackedWorkId`, `snapshot`, `trackedWork` |
| `credential.revealed` | `revealId`, `credentialId`, `ownerUserId`, `revealedByUserId`, `reason`, `createdUtc` |
| `deployment.changed` | `Deployment` |
| `deployment.progress` | `id`, `title`, `status`, `verificationStatus`, `environmentId`, `environmentName`, `startedUtc`, `completedUtc`, `lastUpdateUtc` |
| `dispute.changed` | `id`, `state`, `level`, `holderEmployeeId`, `lineageId`, `missionId` |
| `dock.batch_deleted` | [Generic](#generic-events) |
| `dock.deleted` | [Generic](#generic-events) |
| `dock.purged` | [Generic](#generic-events) |
| `dock.repaired` | [Generic](#generic-events) |
| `dock.unstuck` | [Generic](#generic-events) |
| `employee.changed` | `employeeId`, `name`, `kind`, `status`, `parentEmployeeId`, `revisionId`, `changedUtc` |
| `employee.hired` | `ArmadaEvent` |
| `employee.inbox.changed` | `employeeId`, `conversationId`, `queuedMessageIds`, `waitReason`, `waitDetail` |
| `employee.retuned` | `employeeId`, `revisionId`, `origin`, `classes`, `effect`, `trialId`, `changedUtc` |
| `environment.health` | `environmentId`, `environmentName`, `id`, `title`, `status`, `verificationStatus`, `lastMonitoredUtc`, `lastRegressionAlertUtc`, `latestMonitoringSummary`, `monitoringFailureCount` |
| `escalation.changed` | `id`, `state`, `level`, `holderEmployeeId`, `lineageId`, `missionId` |
| `event.batch_deleted` | [Generic](#generic-events) |
| `event.deleted` | [Generic](#generic-events) |
| `finding.changed` | `id`, `state`, `subjectKind`, `severity`, `disposition`, `authorEmployeeId`, `addresseeEmployeeId`, `lineageId`, `voyageId`, `missionId` |
| `fleet.batch_deleted` | [Generic](#generic-events) |
| `freeze.changed` | `id`, `scope`, `scopeId`, `state` |
| `guard.tripped` | `id`, `guard`, `action`, `lineageId`, `employeeId`, `freezeId`, `limit`, `used` |
| `incident.changed` | `Incident` |
| `lineage.changed` | `id`, `rootLineageId`, `state` |
| `login.changed` | `loginId`, `name`, `runtime`, `harborId`, `kind`, `status`, `captainId`, `changedUtc` |
| `login.renewal_failed` | `ArmadaEvent` |
| `merge.batch_purged` | [Generic](#generic-events) |
| `merge.purged` | [Generic](#generic-events) |
| `message.sent` | `id`, `messageThreadId`, `senderEmployeeId`, `urgency`, `lineageId` |
| `mission.activity` | `id`, `voyageId`, `activity` |
| `mission.amendment_received` | [Generic](#generic-events) |
| `mission.answer_received` | [Generic](#generic-events) |
| `mission.approval_answered` | [Generic](#generic-events) |
| `mission.attempt_changed` | `MissionAttemptChange` |
| `mission.awaiting_amendment` | [Generic](#generic-events) |
| `mission.awaiting_answer` | [Generic](#generic-events) |
| `mission.batch_deleted` | [Generic](#generic-events) |
| `mission.changed` | `id`, `title`, `status`, `voyageId`, `activity`, `employee`, `mode`, `captainId`, `tier`, `tierUpCount`, `redispatchAttempts`, `outputRepairAttempts` |
| `mission.completed` | [Generic](#generic-events) |
| `mission.deleted` | [Generic](#generic-events) |
| `mission.landing_failed` | [Generic](#generic-events) |
| `mission.manual_complete_no_dock` | [Generic](#generic-events) |
| `mission.pull_request_open` | [Generic](#generic-events) |
| `mission.repaired` | `MissionAttemptChange` |
| `mission.restarted` | [Generic](#generic-events) |
| `mission.review_approved` | [Generic](#generic-events) |
| `mission.review_denied` | [Generic](#generic-events) |
| `mission.stage_over_budget` | [Generic](#generic-events) |
| `mission.stage_rerouted` | [Generic](#generic-events) |
| `mission.stage_tiered_up_for_time` | [Generic](#generic-events) |
| `mission.starving` | `ArmadaEvent` |
| `mission.status_changed` | [Generic](#generic-events) |
| `mission.tiered_up` | `MissionAttemptChange` |
| `mission.waiting_for_approval` | [Generic](#generic-events) |
| `mission.waiting_gate_changed` | `MissionWaitGateChange` |
| `mission.waiting_long` | [Generic](#generic-events) |
| `mission.work_produced` | [Generic](#generic-events) |
| `objective.changed` | `Objective` |
| `outward.changed` | `id`, `employeeId` |
| `peer.changed` | `id`, `change`, `peerState`, `agentState` |
| `plan.fit` | `ArmadaEvent` |
| `propagation.changed` | `id`, `employeeId` |
| `proposal.changed` | `conversationId`, `proposal` |
| `question.asked` | `questionSetId`, `conversationId`, `messageId`, `state`, `questionSet` |
| `question.closed` | `questionSetId`, `conversationId`, `messageId`, `state`, `questionSet` |
| `registry.changed` | `id`, `employeeId` |
| `release.approval` | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `release.intent` | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `release.progress` | `id`, `entityType`, `message`, `vesselId`, `employeeId`, `missionId`, `lineageId` |
| `report.filed` | `id`, `employeeId`, `kind`, `health`, `audience` |
| `runbook-execution.changed` | `RunbookExecution` |
| `secret.expiring` | `secretId`, `stage`, `message`, `createdUtc` |
| `secret.grant_revoked` | `grantId`, `secretId`, `employeeId`, `workflowProfileId`, `toolServerId`, `message`, `createdUtc` |
| `secret.granted` | `grantId`, `secretId`, `employeeId`, `workflowProfileId`, `toolServerId`, `message`, `createdUtc` |
| `secret.revealed` | `revealId`, `secretId`, `revealedByUserId`, `tokenId`, `scopedByUserId`, `reason`, `createdUtc` |
| `secret.withheld` | `grantId`, `secretId`, `missionId`, `reason`, `message`, `createdUtc` |
| `status.snapshot` | `ArmadaStatus` |
| `task.changed` | `id`, `kind`, `state`, `employeeId`, `callerEmployeeId`, `lineageId` |
| `trial.changed` | `trialId`, `employeeId`, `revisionId`, `state`, `outcome`, `changedUtc` |
| `trigger.fired` | `id`, `triggerId`, `kind`, `outcome`, `result`, `startedKind`, `startedId`, `lineageId` |
| `turn.changed` | `conversationId`, `turnId`, `state`, `messageId`, `error` |
| `usage.snapshot` | `tenantId`, `snapshotId`, `hostId`, `runtime`, `provider`, `captainIds`, `capturedUtc`, `status` |
| `vessel.batch_deleted` | [Generic](#generic-events) |
| `vessel.landing_mode_changed` | [Generic](#generic-events) |
| `voyage.batch_deleted` | [Generic](#generic-events) |
| `voyage.blockers_changed` | `VoyageBlockersChange` |
| `voyage.changed` | `id`, `title`, `status` |
| `voyage.deleted` | [Generic](#generic-events) |
| `voyage.landing_mode_changed` | [Generic](#generic-events) |
| `wake.changed` | `id`, `standingOrderId`, `employeeId`, `state`, `outcome`, `orderState` |

<!-- END GENERATED: events -->

---

## Command Actions

Every REST route has a command, except the routes listed under [Routes with no command](#routes-with-no-command). A command
has the name of the MCP tool for the same act where there is one. [REST_API.md](REST_API.md) describes each route: its body,
its reply and its errors are those of the command.

### How a command fills its route

| Message field | Fills |
|---|---|
| `id` | The first parameter of the route's path: an id, or a name where the route takes a name |
| `path` | Parameters of the path by name, for a route with more than one: `"path": { "jobId": "job_1" }` |
| `query` | The query string. For a command that lists (its route ends in `/enumerate`), the body |
| `data` | The body. For a `GET` route its members join the query string |
| `requestId` | Nothing; the reply repeats it |

Use the names [REST_API.md](REST_API.md) gives. Names in a body are read without regard to case; names in a query string are
as written there. A list value in a query string is sent joined by commas. A path value is escaped, so a name may hold a
slash. A missing or unusable path value answers `InvalidArgument` and calls nothing. A `POST`, `PUT` or `PATCH` without
`data` sends `{}`.

These fields of 1.x still work where the reference names them: `status`, `captainId`, `lines` and `offset`.

`data` in a reply is the route's reply with camelCase names. The keys of maps are left as they are. A route that answers text,
such as `blackbox.brief`, gives a string; a route that answers nothing gives `null`.

### enumerate

Reads one page of any collection. `entityType` names it, `query` filters and pages it, and `id` fills the route for a type
that belongs to something. The types are those of MCP's `enumerate`; a hyphen reads as an underscore.

```json
{
  "Route": "command",
  "action": "enumerate",
  "entityType": "missions",
  "query": { "maxResults": 25, "status": "InProgress" }
}
```

### backup and restore

`backup` writes a backup of the database and settings to `outputPath` on the Admiral's host (default: the backups folder of the
data directory), and `restore` reads one from `filePath`. They have no route, because REST sends and takes the archive itself.
They need a global administrator signed in with a session. A token is refused.

```json
{ "Route": "command", "action": "backup", "outputPath": "/backups/armada.zip" }
```

### Command reference

Generated from `WebSocketSurface`. Do not edit between the markers.

<!-- BEGIN GENERATED: commands (scripts/common/generate-api-surface.sh) -->

748 commands. **Fields** names what fills the path; **Body** is the type of `data`, or of `query` for a command that lists. **Who** is the lowest role the route accepts.

### Collections

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `enumerate` | None. Calls the list route of the entity type it names | `entityType`, `query`, and `id` where the type's route has one | | As the type's route |

### Backup and restore

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `backup` | None. Writes the backup to a path on the Admiral's host; the REST route returns the archive | `outputPath` (optional) | | AdminOnly, with a session |
| `restore` | None. Reads the backup from a path on the Admiral's host; the REST route takes the archive | `filePath` | | AdminOnly, with a session |

### Status and server

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `status` | `GET /api/v1/status` |  |  | Authenticated |
| `get_doctor` | `GET /api/v1/doctor` |  |  | Authenticated |
| `get_upgrade_report` | `GET /api/v1/upgrade-report` |  |  | Authenticated |
| `mark_upgrade_report_seen` | `POST /api/v1/upgrade-report/seen` |  | `UpgradeReportSeenRequest` | Authenticated |
| `stop_server` | `POST /api/v1/server/stop` |  |  | AdminOnly |
| `restart_server` | `POST /api/v1/server/restart` |  |  | AdminOnly |
| `rebuild_server` | `POST /api/v1/server/rebuild` |  | `ServerRebuildRequest` | AdminOnly |
| `get_server_rebuild_status` | `GET /api/v1/server/rebuild/status` |  |  | AdminOnly |
| `rollback_server` | `POST /api/v1/server/rollback` |  |  | AdminOnly |
| `reset_server` | `POST /api/v1/server/reset` |  |  | AdminOnly |
| `get_settings` | `GET /api/v1/settings` |  |  | AdminOnly |
| `update_settings` | `PUT /api/v1/settings` |  | `SettingsUpdateRequest` | AdminOnly |
| `get_storage` | `GET /api/v1/storage` |  |  | AdminOnly |
| `refresh_storage` | `POST /api/v1/storage/refresh` |  | `StorageRefreshRequest` | AdminOnly |
| `list_storage_hosts` | `POST /api/v1/storage/hosts/enumerate` |  | `EnumerationQuery` | AdminOnly |
| `whoami` | `GET /api/v1/whoami` |  |  | Authenticated |
| `generate_synthetic_activity` | `POST /api/v1/activity/synthetic` |  | `SyntheticActivityRequest` | AdminOnly |

### Tenants, users and credentials

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_tenants` | `POST /api/v1/tenants/enumerate` |  | `EnumerationQuery` | AdminOnly |
| `get_tenant` | `GET /api/v1/tenants/{id}` | `id` |  | Authenticated |
| `create_tenant` | `POST /api/v1/tenants` |  | `TenantCreateRequest` | AdminOnly |
| `update_tenant` | `PUT /api/v1/tenants/{id}` | `id` | `TenantMetadata` | AdminOnly |
| `delete_tenant` | `DELETE /api/v1/tenants/{id}` | `id` |  | AdminOnly |
| `set_tenant_state` | `PUT /api/v1/tenants/{id}/state` | `id` | `TenantStateRequest` | AdminOnly |
| `get_tenant_entitlements` | `GET /api/v1/tenants/{id}/entitlements` | `id` |  | TenantAdmin |
| `update_tenant_entitlements` | `PUT /api/v1/tenants/{id}/entitlements` | `id` | `TenantEntitlements` | AdminOnly |
| `get_tenant_usage` | `GET /api/v1/tenants/{id}/usage` | `id` |  | TenantAdmin |
| `list_tenant_exports` | `POST /api/v1/tenants/{id}/exports/enumerate` | `id` | `EnumerationQuery` | TenantAdmin |
| `create_tenant_export` | `POST /api/v1/tenants/{id}/exports` | `id` |  | TenantAdmin |
| `get_tenant_export` | `GET /api/v1/tenants/{id}/exports/{exportId}` | `id`, `path.exportId` |  | TenantAdmin |
| `list_users` | `POST /api/v1/users/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_user` | `GET /api/v1/users/{id}` | `id` |  | Authenticated |
| `create_user` | `POST /api/v1/users` |  | `UserUpsertRequest` | TenantAdmin |
| `update_user` | `PUT /api/v1/users/{id}` | `id` | `UserUpsertRequest` | Authenticated |
| `delete_user` | `DELETE /api/v1/users/{id}` | `id` |  | Authenticated |
| `list_credentials` | `POST /api/v1/credentials/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_credential` | `GET /api/v1/credentials/{id}` | `id` |  | Authenticated |
| `create_credential` | `POST /api/v1/credentials` |  | `CredentialIssueRequest` | Authenticated |
| `update_credential` | `PUT /api/v1/credentials/{id}` | `id` | `Credential` | Authenticated |
| `delete_credential` | `DELETE /api/v1/credentials/{id}` | `id` |  | Authenticated |
| `get_credential_approvals` | `GET /api/v1/credentials/{id}/approvals` | `id` |  | Authenticated |
| `update_credential_approvals` | `PUT /api/v1/credentials/{id}/approvals` | `id` | `LentApprovals` | Authenticated |
| `create_harbor_credential` | `POST /api/v1/credentials/harbor` |  | `CredentialIssueRequest` | Authenticated |
| `create_harness_credential` | `POST /api/v1/credentials/harness` |  | `CredentialIssueRequest` | Authenticated |
| `create_provisioning_credential` | `POST /api/v1/credentials/provisioning` |  | `CredentialIssueRequest` | AdminOnly |
| `create_enrollment_code` | `POST /api/v1/credentials/enrollment-codes` |  | `CredentialIssueRequest` | Authenticated |
| `rotate_credential` | `POST /api/v1/credentials/{id}/rotate` | `id` |  | Authenticated |
| `rotate_credentials_issued_before_upgrade` | `POST /api/v1/credentials/rotate-issued-before-upgrade` |  |  | TenantAdmin |
| `reveal_credential` | `POST /api/v1/credentials/{id}/reveal` | `id` | `RevealRequest` | TenantAdmin |
| `list_reveals` | `POST /api/v1/reveals/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_credential_reveal_scope` | `GET /api/v1/credentials/{id}/reveal-scope` | `id` |  | Authenticated |
| `update_credential_reveal_scope` | `PUT /api/v1/credentials/{id}/reveal-scope` | `id` | `RevealScopeRequest` | TenantAdmin |
| `list_account_notices` | `POST /api/v1/account-notices/enumerate` |  | `EnumerationQuery` | Authenticated |
| `mark_account_notice_sent` | `POST /api/v1/account-notices/{id}/sent` | `id` |  | AdminOnly |

### Vault

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_secret_grants` | `POST /api/v1/secret-grants/enumerate` |  | `SecretGrantQuery` | Authenticated |
| `grant_secret` | `POST /api/v1/secret-grants` |  | `SecretGrantRequest` | TenantAdmin |
| `preview_secret_grant` | `POST /api/v1/secret-grants/preview` |  | `SecretGrantRequest` | TenantAdmin |
| `get_secret_grant` | `GET /api/v1/secret-grants/{id}` | `id` |  | Authenticated |
| `revoke_secret_grant` | `DELETE /api/v1/secret-grants/{id}` | `id` |  | TenantAdmin |
| `list_secret_uses` | `POST /api/v1/secret-uses/enumerate` |  | `SecretUseQuery` | Authenticated |
| `list_secrets` | `POST /api/v1/secrets/enumerate` |  | `EnumerationQuery` | Authenticated |
| `create_secret` | `POST /api/v1/secrets` |  | `SecretWriteRequest` | TenantAdmin |
| `get_secret` | `GET /api/v1/secrets/{id}` | `id` |  | Authenticated |
| `update_secret` | `PUT /api/v1/secrets/{id}` | `id` | `SecretWriteRequest` | TenantAdmin |
| `delete_secret` | `DELETE /api/v1/secrets/{id}` | `id` |  | TenantAdmin |
| `reveal_secret` | `POST /api/v1/secrets/{id}/reveal` | `id` | `RevealRequest` | Authenticated |
| `rotate_master_key` | `POST /api/v1/vault/rotate-key` |  |  | AdminOnly |
| `get_outbound_allowed_networks` | `GET /api/v1/outbound/allowed-networks` |  |  | TenantAdmin |
| `update_outbound_allowed_networks` | `PUT /api/v1/outbound/allowed-networks` |  | `OutboundAllowedNetworksRequest` | TenantAdmin |

### Tool servers

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_tool_servers` | `POST /api/v1/tool-servers/enumerate` |  | `EnumerationQuery` | Authenticated |
| `register_tool_server` | `POST /api/v1/tool-servers` |  | `ToolServerRequest` | TenantAdmin |
| `get_tool_server` | `GET /api/v1/tool-servers/{id}` | `id` |  | Authenticated |
| `update_tool_server` | `PUT /api/v1/tool-servers/{id}` | `id` | `ToolServerRequest` | TenantAdmin |
| `remove_tool_server` | `DELETE /api/v1/tool-servers/{id}` | `id` |  | TenantAdmin |
| `probe_tool_server` | `POST /api/v1/tool-servers/{id}/probe` | `id` |  | TenantAdmin |
| `list_employee_tool_grants` | `GET /api/v1/employees/{id}/tool-grants` | `id` |  | Authenticated |
| `grant_tool_server` | `POST /api/v1/employees/{id}/tool-grants` | `id` | `ToolGrantRequest` | TenantAdmin |
| `revoke_tool_server_grant` | `DELETE /api/v1/employees/{id}/tool-grants/{serverId}` | `id`, `path.serverId` |  | TenantAdmin |

### Chat

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_chat_connections` | `POST /api/v1/chat/connections/enumerate` |  | `ChatConnectionEnumerateRequest` | Authenticated |
| `create_chat_connection` | `POST /api/v1/chat/connections` |  | `ChatConnectionRequest` | TenantAdmin |
| `get_chat_connection` | `GET /api/v1/chat/connections/{id}` | `id` |  | Authenticated |
| `update_chat_connection` | `PUT /api/v1/chat/connections/{id}` | `id` | `ChatConnectionRequest` | TenantAdmin |
| `delete_chat_connection` | `DELETE /api/v1/chat/connections/{id}` | `id` |  | TenantAdmin |
| `check_chat_channel` | `POST /api/v1/chat/connections/{id}/check-channel` | `id` | `ChatChannelCheckRequest` | TenantAdmin |
| `get_chat_manifest` | `GET /api/v1/chat/manifests/{provider}` | `id` |  | Authenticated |
| `create_chat_link_code` | `POST /api/v1/chat/connections/{id}/link-code` | `id` |  | Authenticated |
| `list_chat_links` | `POST /api/v1/chat/links/enumerate` |  | `ChatLinkEnumerateRequest` | Authenticated |
| `create_chat_link` | `POST /api/v1/chat/links` |  | `ChatLinkRequest` | TenantAdmin |
| `get_chat_link` | `GET /api/v1/chat/links/{id}` | `id` |  | Authenticated |
| `update_chat_link` | `PUT /api/v1/chat/links/{id}` | `id` | `ChatLinkRequest` | TenantAdmin |
| `delete_chat_link` | `DELETE /api/v1/chat/links/{id}` | `id` |  | TenantAdmin |
| `test_chat_link` | `POST /api/v1/chat/links/{id}/test` | `id` |  | TenantAdmin |
| `list_chat_people` | `POST /api/v1/chat/people/enumerate` |  | `ChatPersonEnumerateRequest` | Authenticated |
| `delete_chat_person` | `DELETE /api/v1/chat/people/{id}` | `id` |  | Authenticated |
| `list_chat_posts` | `POST /api/v1/chat/posts/enumerate` |  | `ChatPostEnumerateRequest` | TenantAdmin |

### Triggers

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_triggers` | `POST /api/v1/triggers/enumerate` |  | `TriggerEnumerateRequest` | Authenticated |
| `create_trigger` | `POST /api/v1/triggers` |  | `TriggerWriteRequest` | TenantAdmin |
| `get_trigger` | `GET /api/v1/triggers/{id}` | `id` |  | Authenticated |
| `update_trigger` | `PUT /api/v1/triggers/{id}` | `id` | `TriggerWriteRequest` | TenantAdmin |
| `delete_trigger` | `DELETE /api/v1/triggers/{id}` | `id` |  | TenantAdmin |
| `test_trigger` | `POST /api/v1/triggers/{id}/test` | `id` | `TriggerTestRequest` | TenantAdmin |
| `list_trigger_fires` | `POST /api/v1/triggers/{id}/fires/enumerate` | `id` | `TriggerEnumerateRequest` | Authenticated |
| `get_trigger_fire` | `GET /api/v1/triggers/{id}/fires/{fireId}` | `id`, `path.fireId` |  | Authenticated |

### Fleets

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_fleets` | `POST /api/v1/fleets/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_fleet` | `GET /api/v1/fleets/{id}` | `id` |  | Authenticated |
| `create_fleet` | `POST /api/v1/fleets` |  | `Fleet` | TenantAdmin |
| `update_fleet` | `PUT /api/v1/fleets/{id}` | `id` | `Fleet` | TenantAdmin |
| `delete_fleet` | `DELETE /api/v1/fleets/{id}` | `id` |  | TenantAdmin |
| `delete_fleets` | `POST /api/v1/fleets/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |

### Publishing

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_fleet_dependencies` | `POST /api/v1/fleets/{id}/dependencies/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `scan_fleet_dependencies` | `POST /api/v1/fleets/{id}/dependencies/scan` | `id` |  | Authenticated |
| `list_propagations` | `POST /api/v1/propagations/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_propagation` | `GET /api/v1/propagations/{id}` | `id` |  | Authenticated |
| `settle_propagation` | `POST /api/v1/propagations/{id}/settle` | `id` |  | Authenticated |
| `open_dependent_updates` | `POST /api/v1/propagations` |  | `PropagationOpenRequest` | TenantAdmin |
| `list_outward_posts` | `POST /api/v1/outward-posts/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_outward_post` | `GET /api/v1/outward-posts/{id}` | `id` |  | Authenticated |
| `post_outward` | `POST /api/v1/outward-posts` |  | `OutwardPostRequest` | TenantAdmin |
| `list_toolchains` | `POST /api/v1/toolchains/enumerate` |  | `EnumerationQuery` | Authenticated |
| `probe_toolchains` | `POST /api/v1/toolchains/probe` |  |  | TenantAdmin |
| `get_vessel_remote_protection` | `GET /api/v1/vessels/{id}/remote-protection` | `id` |  | Authenticated |
| `get_release_workflow` | `GET /api/v1/releases/{id}/workflow` | `id` |  | Authenticated |
| `start_release_workflow` | `POST /api/v1/releases/{id}/workflow` | `id` |  | TenantAdmin |
| `get_release_audit` | `GET /api/v1/releases/{id}/audit` | `id` |  | Authenticated |
| `list_registries` | `POST /api/v1/registries/enumerate` |  | `EnumerationQuery` | Authenticated |
| `add_registry` | `POST /api/v1/registries` |  | `PackageRegistry` | TenantAdmin |
| `get_registry` | `GET /api/v1/registries/{id}` | `id` |  | Authenticated |
| `update_registry` | `PUT /api/v1/registries/{id}` | `id` | `PackageRegistry` | TenantAdmin |
| `remove_registry` | `DELETE /api/v1/registries/{id}` | `id` |  | TenantAdmin |
| `probe_registry` | `POST /api/v1/registries/{id}/probe` | `id` | `RegistryProbeRequest` | Authenticated |
| `list_publish_intents` | `POST /api/v1/publish-intents/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_publish_intent` | `GET /api/v1/publish-intents/{id}` | `id` |  | Authenticated |
| `abandon_publish_intent` | `POST /api/v1/publish-intents/{id}/abandon` | `id` | `PublishIntentAbandonRequest` | Authenticated |
| `preview_release` | `POST /api/v1/releases/preview` |  | `ReleaseStartRequest` | Authenticated |
| `start_release` | `POST /api/v1/releases/start` |  | `ReleaseStartRequest` | Authenticated |
| `get_release_run` | `GET /api/v1/releases/{id}/run` | `id` |  | Authenticated |
| `propose_version` | `POST /api/v1/releases/{id}/version` | `id` | `ReleaseVersionProposalRequest` | Authenticated |
| `retry_release` | `POST /api/v1/releases/{id}/retry` | `id` | `ReleaseResumeRequest` | Authenticated |
| `cancel_release` | `POST /api/v1/releases/{id}/cancel` | `id` |  | Authenticated |
| `propose_withdrawal` | `POST /api/v1/releases/{id}/withdraw` | `id` | `ReleaseWithdrawRequest` | Authenticated |
| `list_release_approvals` | `POST /api/v1/release-approvals/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_release_approval` | `GET /api/v1/release-approvals/{id}` | `id` |  | Authenticated |
| `approve_release` | `POST /api/v1/release-approvals/{id}/approve` | `id` | `ReleaseAnswerRequest` | Authenticated |
| `deny_release` | `POST /api/v1/release-approvals/{id}/deny` | `id` | `ReleaseAnswerRequest` | Authenticated |
| `get_vessel_release_settings` | `GET /api/v1/vessels/{id}/release-settings` | `id` |  | Authenticated |
| `update_vessel_release_settings` | `PUT /api/v1/vessels/{id}/release-settings` | `id` | `VesselReleaseSettings` | TenantAdmin |
| `list_objective_versions` | `GET /api/v1/objectives/{id}/versions` | `id` |  | Authenticated |
| `approve_objective_version` | `POST /api/v1/objectives/{id}/versions` | `id` | `ObjectiveVersionRequest` | Authenticated |
| `revoke_objective_version` | `DELETE /api/v1/objectives/{id}/versions/{version}` | `id`, `path.version` |  | Authenticated |

### Vessels

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_vessels` | `POST /api/v1/vessels/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_vessel` | `GET /api/v1/vessels/{id}` | `id` |  | Authenticated |
| `create_vessel` | `POST /api/v1/vessels` |  | `Vessel` | TenantAdmin |
| `scaffold_vessel` | `POST /api/v1/vessels/scaffold` |  | `VesselScaffoldRequest` | TenantAdmin |
| `preview_vessel_scaffold` | `POST /api/v1/vessels/scaffold/preview` |  | `VesselScaffoldRequest` | TenantAdmin |
| `update_vessel` | `PUT /api/v1/vessels/{id}` | `id` | `Vessel` | TenantAdmin |
| `update_vessel_context` | `PATCH /api/v1/vessels/{id}/context` | `id` | `Vessel` | TenantAdmin |
| `set_vessel_landing_mode` | `PUT /api/v1/vessels/{id}/landing-mode` | `id` | `LandingModeChangeRequest` | TenantAdmin |
| `build_vessel_context` | `POST /api/v1/vessels/{id}/build-context` | `id` | `VesselBuildContextRequest` | TenantAdmin |
| `delete_vessel` | `DELETE /api/v1/vessels/{id}` | `id` |  | TenantAdmin |
| `delete_vessels` | `POST /api/v1/vessels/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `get_vessel_git_status` | `GET /api/v1/vessels/{id}/git-status` | `id` |  | Authenticated |
| `get_vessel_readiness` | `GET /api/v1/vessels/{id}/readiness` | `id` |  | Authenticated |
| `get_vessel_landing_preview` | `GET /api/v1/vessels/{id}/landing-preview` | `id` |  | Authenticated |
| `get_vessel_activity_history` | `GET /api/v1/vessels/{id}/history/activity` | `id` |  | Authenticated |
| `get_vessel_commit_history` | `GET /api/v1/vessels/{id}/history/commits` | `id` |  | Authenticated |
| `list_vessel_branches` | `POST /api/v1/vessels/{id}/branches/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `merge_vessel_branches` | `POST /api/v1/vessels/{id}/branches/merge` | `id` | `BranchMergeRequest` | TenantAdmin |
| `push_vessel_branches` | `POST /api/v1/vessels/{id}/branches/push` | `id` | `BranchActionRequest` | TenantAdmin |
| `vessel_concurrency` | `GET /api/v1/vessels/{id}/concurrency` | `id` |  | Authenticated |
| `list_vessel_reservations` | `POST /api/v1/vessels/{id}/reservations/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `preview_mission_overlap` | `POST /api/v1/vessels/{id}/overlap-preview` | `id` | `MissionOverlapPreviewRequest` | Authenticated |
| `get_vessel_cleanup` | `GET /api/v1/vessels/{id}/cleanup` | `id` |  | Authenticated |
| `list_vessel_cleanup_resources` | `POST /api/v1/vessels/{id}/cleanup/resources/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `clean_up_vessel` | `POST /api/v1/vessels/{id}/cleanup` | `id` | `VesselCleanupRequest` | TenantAdmin |
| `get_vessel_blackbox_doctor` | `POST /api/v1/vessels/{id}/blackbox-doctor/enumerate` | `id` | `BlackBoxDoctorRequest` | Authenticated |

### Vessel import

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `discover_vessels` | `POST /api/v1/vessels/import/discover` |  | `VesselDiscoveryRequest` | TenantAdmin |
| `browse_vessel_import_directories` | `GET /api/v1/vessels/import/browse` |  |  | TenantAdmin |
| `import_vessels` | `POST /api/v1/vessels/import` |  | `VesselImportRequest` | TenantAdmin |
| `get_vessel_import_batch` | `GET /api/v1/vessels/import/batches/{id}` | `id` |  | Authenticated |
| `categorize_vessel_import` | `POST /api/v1/vessels/import/batches/{id}/categorize` | `id` | `VesselImportCategorizationRequest` | TenantAdmin |
| `get_vessel_import_default_prompt` | `GET /api/v1/vessels/import/categorization/default-prompt` |  |  | TenantAdmin |
| `apply_fleet_recommendations` | `POST /api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` | `id` | `FleetRecommendationApplyRequest` | TenantAdmin |

### Vessel health

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_vessel_health_summary` | `GET /api/v1/vessel-health/summary` |  |  | Authenticated |
| `vessel_health` | `GET /api/v1/vessels/{id}/health` | `id` |  | Authenticated |
| `evaluate_vessel_health` | `POST /api/v1/vessel-health/evaluate` |  | `VesselHealthEvaluateRequest` | TenantAdmin |
| `list_vessel_dependencies` | `POST /api/v1/vessels/{id}/health/dependencies/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `set_vessel_health_override` | `PUT /api/v1/vessels/{id}/health/overrides/{criterion}` | `id`, `path.criterion` | `VesselHealthOverrideRequest` | TenantAdmin |
| `delete_vessel_health_override` | `DELETE /api/v1/vessels/{id}/health/overrides/{criterion}` | `id`, `path.criterion` |  | TenantAdmin |

### Workspace

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_workspace_status` | `GET /api/v1/workspace/vessels/{vesselId}/status` | `id` |  | Authenticated |
| `get_workspace_tree` | `GET /api/v1/workspace/vessels/{vesselId}/tree` | `id` |  | Authenticated |
| `get_workspace_file` | `GET /api/v1/workspace/vessels/{vesselId}/file` | `id` |  | Authenticated |
| `save_workspace_file` | `PUT /api/v1/workspace/vessels/{vesselId}/file` | `id` | `WorkspaceSaveRequest` | Authenticated |
| `create_workspace_directory` | `POST /api/v1/workspace/vessels/{vesselId}/directory` | `id` | `WorkspaceCreateDirectoryRequest` | Authenticated |
| `rename_workspace_entry` | `POST /api/v1/workspace/vessels/{vesselId}/rename` | `id` | `WorkspaceRenameRequest` | Authenticated |
| `delete_workspace_entry` | `DELETE /api/v1/workspace/vessels/{vesselId}/entry` | `id` |  | Authenticated |
| `get_workspace_changes` | `GET /api/v1/workspace/vessels/{vesselId}/changes` | `id` |  | Authenticated |
| `get_workspace_diff` | `GET /api/v1/workspace/vessels/{vesselId}/diff` | `id` |  | Authenticated |
| `search_workspace` | `GET /api/v1/workspace/vessels/{vesselId}/search` | `id` |  | Authenticated |
| `list_workspace_active_missions` | `POST /api/v1/workspace/vessels/{vesselId}/active-missions/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `run_workspace_command` | `POST /api/v1/workspace/vessels/{vesselId}/exec` | `id` | `WorkspaceExecRequest` | TenantAdmin |
| `open_workspace_terminal` | `POST /api/v1/workspace/vessels/{vesselId}/open-terminal` | `id` |  | Authenticated |

### Voyages

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_voyages` | `POST /api/v1/voyages/enumerate` |  | `EnumerationQuery` | Authenticated |
| `list_voyage_progress` | `POST /api/v1/voyages/progress/enumerate` | `status` | `EnumerationQuery` | Authenticated |
| `get_voyage` | `GET /api/v1/voyages/{id}` | `id` |  | Authenticated |
| `create_voyage` | `POST /api/v1/voyages` |  | `VoyageRequest` | TenantAdmin |
| `set_voyage_landing_mode` | `PUT /api/v1/voyages/{id}/landing-mode` | `id` | `LandingModeChangeRequest` | TenantAdmin |
| `cancel_voyage` | `DELETE /api/v1/voyages/{id}` | `id` |  | TenantAdmin |
| `purge_voyage` | `DELETE /api/v1/voyages/{id}/purge` | `id` |  | TenantAdmin |
| `delete_voyages` | `POST /api/v1/voyages/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `get_voyage_blockers` | `GET /api/v1/voyages/{id}/blockers` | `id` |  | Authenticated |
| `voyage_tree` | `GET /api/v1/voyages/{id}/tree` | `id` |  | Authenticated |
| `get_voyage_flow` | `GET /api/v1/voyages/{id}/flow` | `id` |  | Authenticated |

### Missions

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_missions` | `POST /api/v1/missions/enumerate` |  | `EnumerationQuery` | Authenticated |
| `list_missions_summary` | `POST /api/v1/missions/summaries/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_mission` | `GET /api/v1/missions/{id}` | `id` |  | Authenticated |
| `explain_assignment` | `GET /api/v1/missions/{id}/assignment` | `id` |  | Authenticated |
| `create_mission` | `POST /api/v1/missions` |  | `Mission` | TenantAdmin |
| `update_mission` | `PUT /api/v1/missions/{id}` | `id` | `Mission` | TenantAdmin |
| `transition_mission_status` | `PUT /api/v1/missions/{id}/status` | `id`, `status` | `StatusTransitionRequest` | TenantAdmin |
| `cancel_mission` | `DELETE /api/v1/missions/{id}` | `id` |  | TenantAdmin |
| `purge_mission` | `DELETE /api/v1/missions/{id}/purge` | `id` |  | TenantAdmin |
| `delete_missions` | `POST /api/v1/missions/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `restart_mission` | `POST /api/v1/missions/{id}/restart` | `id` | `MissionRestartRequest` | TenantAdmin |
| `retry_landing` | `POST /api/v1/missions/{id}/retry-landing` | `id` |  | TenantAdmin |
| `approve_mission_review` | `POST /api/v1/missions/{id}/review/approve` | `id` | `MissionReviewDecisionRequest` | TenantAdmin |
| `deny_mission_review` | `POST /api/v1/missions/{id}/review/deny` | `id` | `MissionReviewDecisionRequest` | TenantAdmin |
| `get_mission_diff` | `GET /api/v1/missions/{id}/diff` | `id` |  | Authenticated |
| `get_mission_log` | `GET /api/v1/missions/{id}/log` | `id`, `lines`, `offset` |  | Authenticated |
| `get_mission_instructions` | `GET /api/v1/missions/{id}/instructions` | `id` |  | Authenticated |
| `get_mission_landing_preview` | `GET /api/v1/missions/{id}/landing-preview` | `id` |  | Authenticated |
| `evaluate_autoland` | `GET /api/v1/missions/{id}/evaluate-autoland` | `id` |  | Authenticated |
| `get_mission_flow` | `GET /api/v1/missions/{id}/flow` | `id` |  | Authenticated |
| `get_mission_attempts` | `GET /api/v1/missions/{id}/attempts` | `id` |  | Authenticated |
| `get_mission_submissions` | `GET /api/v1/missions/{id}/submissions` | `id` |  | Authenticated |
| `list_mission_waits` | `POST /api/v1/missions/{id}/waits/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `list_handoff_artifacts` | `POST /api/v1/missions/{id}/handoff-artifacts/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_handoff_artifact` | `GET /api/v1/handoff-artifacts/{id}` | `id` |  | Authenticated |
| `get_mission_history` | `GET /api/v1/missions/history` |  |  | Authenticated |
| `lint_mission_brief` | `POST /api/v1/missions/lint-brief` |  | `BriefLintRequest` | Authenticated |
| `get_mission_pull_request` | `GET /api/v1/missions/{id}/github/pull-request` | `id` |  | Authenticated |
| `list_mission_pull_request_checks` | `POST /api/v1/missions/{id}/github/pull-request/checks/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `list_mission_pull_request_comments` | `POST /api/v1/missions/{id}/github/pull-request/comments/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `list_mission_pull_request_reviews` | `POST /api/v1/missions/{id}/github/pull-request/reviews/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_concurrency_metrics` | `GET /api/v1/metrics/concurrency` |  |  | Authenticated |

### Captains

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_captains` | `POST /api/v1/captains/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_captain` | `GET /api/v1/captains/{id}` | `id` |  | Authenticated |
| `create_captain` | `POST /api/v1/captains` |  | `Captain` | TenantAdmin |
| `update_captain` | `PUT /api/v1/captains/{id}` | `id` | `Captain` | TenantAdmin |
| `delete_captain` | `DELETE /api/v1/captains/{id}` | `id` |  | TenantAdmin |
| `delete_captains` | `POST /api/v1/captains/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `stop_captain` | `POST /api/v1/captains/{id}/stop` | `id` or `captainId` |  | TenantAdmin |
| `release_captain` | `POST /api/v1/captains/{id}/unquarantine` | `id` |  | TenantAdmin |
| `chat_with_captain` | `POST /api/v1/captains/{id}/chat` | `id` | `CaptainChatRequest` | TenantAdmin |
| `get_captain_log` | `GET /api/v1/captains/{id}/log` | `id`, `lines`, `offset` |  | Authenticated |
| `get_captain_tools` | `POST /api/v1/captains/{id}/tools/enumerate` | `id` | `CaptainToolsQuery` | Authenticated |
| `evaluate_captain` | `POST /api/v1/captains/{id}/evaluate` | `id` | `EvaluateCaptainRequest` | TenantAdmin |
| `get_captain_first_response` | `GET /api/v1/captains/{id}/first-response` | `id` |  | Authenticated |
| `get_captain_stage_speed` | `GET /api/v1/captains/{id}/stage-speed` | `id` |  | Authenticated |
| `get_stage_speed` | `GET /api/v1/stage-speed` |  |  | Authenticated |
| `capture_captain_usage` | `POST /api/v1/captains/{id}/usage/capture` | `id` | `UsageCaptureArgs` | TenantAdmin |
| `set_captain_cli_permission_policy` | `PUT /api/v1/captains/{id}/cli-permission-policy` | `id` | `CliPermissionPolicyUpdateRequest` | TenantAdmin |
| `list_installed_runtimes` | `GET /api/v1/runtimes/installed` |  |  | Authenticated |
| `list_mux_endpoints` | `POST /api/v1/runtimes/mux/endpoints/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_mux_endpoint` | `GET /api/v1/runtimes/mux/endpoints/{name}` | `id` |  | Authenticated |

### Audit

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_agent_acts` | `POST /api/v1/audit/agents/enumerate` |  | `AgentActQuery` | Authenticated |
| `get_agent_act` | `GET /api/v1/audit/agents/{id}` | `id` |  | Authenticated |

### Captain selection

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `preview_captain_selection` | `POST /api/v1/captain-selection/preview` |  | `CaptainTargetPreviewRequest` | Authenticated |
| `preview_mission_captain_selection` | `POST /api/v1/missions/{id}/captain-selection/preview` | `id` |  | Authenticated |
| `get_captain_selection` | `GET /api/v1/missions/{id}/captain-selection` | `id` |  | Authenticated |
| `get_captain_selection_history` | `POST /api/v1/missions/{id}/captain-selection/history/enumerate` | `id` | `CaptainSelectionHistoryQuery` | Authenticated |
| `authorize_captain_selection_recovery` | `POST /api/v1/missions/{id}/captain-selection/recovery` | `id` | `UsageSelectionRecoveryRequest` | TenantAdmin |
| `get_captain_selection_decision` | `GET /api/v1/captain-selection-decisions/{id}` | `id` |  | Authenticated |
| `list_captain_selection_candidates` | `POST /api/v1/captain-selection-decisions/{id}/candidates/enumerate` | `id` | `CaptainSelectionHistoryQuery` | Authenticated |

### Runtime logins

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_runtime_logins` | `POST /api/v1/runtime-logins/enumerate` |  | `RuntimeLoginEnumerateRequest` | Authenticated |
| `get_runtime_login` | `GET /api/v1/runtime-logins/{id}` | `id` |  | Authenticated |
| `create_runtime_login` | `POST /api/v1/runtime-logins` |  | `RuntimeLoginRequest` | TenantAdmin |
| `update_runtime_login` | `PUT /api/v1/runtime-logins/{id}` | `id` | `RuntimeLoginRequest` | TenantAdmin |
| `delete_runtime_login` | `DELETE /api/v1/runtime-logins/{id}` | `id` | `RuntimeLoginDeleteOptions` | TenantAdmin |
| `verify_runtime_login` | `POST /api/v1/runtime-logins/{id}/verify` | `id` |  | TenantAdmin |
| `drain_runtime_login` | `POST /api/v1/runtime-logins/{id}/drain` | `id` |  | TenantAdmin |
| `get_runtime_logins_summary` | `GET /api/v1/runtime-logins/summary` |  |  | Authenticated |
| `discover_runtime_logins` | `GET /api/v1/runtime-logins/discover` |  |  | TenantAdmin |
| `adopt_runtime_login` | `POST /api/v1/runtime-logins/adopt` |  | `RuntimeLoginAdoptRequest` | TenantAdmin |
| `import_runtime_login` | `POST /api/v1/runtime-logins/{id}/import` | `id` | `RuntimeLoginImportRequest` | TenantAdmin |
| `get_runtime_login_sign_in` | `GET /api/v1/runtime-logins/{id}/sign-in` | `id` |  | TenantAdmin |
| `open_runtime_login_terminal` | `POST /api/v1/runtime-logins/{id}/open-terminal` | `id` |  | TenantAdmin |
| `set_runtime_login_api_key` | `PUT /api/v1/runtime-logins/{id}/api-key` | `id` | `RuntimeLoginApiKeyRequest` | TenantAdmin |
| `get_runtime_login_usage` | `GET /api/v1/runtime-logins/{id}/usage` | `id` |  | Authenticated |
| `list_runtime_login_captains` | `POST /api/v1/runtime-logins/{id}/captains/enumerate` | `id` | `EnumerationQuery` | Authenticated |

### CLI permissions

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_cli_permission_requests` | `POST /api/v1/cli-permissions/requests/enumerate` | `status`, `captainId` | `CliPermissionRequestEnumerateRequest` | Authenticated |
| `get_cli_permission_request` | `GET /api/v1/cli-permissions/requests/{id}` | `id` |  | Authenticated |
| `decide_cli_permission_request` | `POST /api/v1/cli-permissions/requests/{id}/decide` | `id` | `CliPermissionDecisionRequest` | Authenticated |
| `get_cli_permission_rule` | `GET /api/v1/cli-permissions/rules/{id}` | `id` |  | Authenticated |
| `create_cli_permission_rule` | `POST /api/v1/cli-permissions/rules` |  | `CliPermissionRule` | TenantAdmin |
| `update_cli_permission_rule` | `PUT /api/v1/cli-permissions/rules/{id}` | `id` | `CliPermissionRule` | TenantAdmin |
| `delete_cli_permission_rule` | `DELETE /api/v1/cli-permissions/rules/{id}` | `id` |  | TenantAdmin |

### Events and history

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_events` | `POST /api/v1/events/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_event` | `GET /api/v1/events/{id}` | `id` |  | Authenticated |
| `delete_event` | `DELETE /api/v1/events/{id}` | `id` |  | TenantAdmin |
| `delete_events` | `POST /api/v1/events/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `list_history` | `POST /api/v1/history/enumerate` |  | `HistoricalTimelineQuery` | Authenticated |

### Scratch workspaces and artifacts

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_scratch_workspaces` | `POST /api/v1/scratch-workspaces/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_scratch_workspace` | `GET /api/v1/scratch-workspaces/{id}` | `id` |  | Authenticated |
| `clean_scratch_workspace` | `POST /api/v1/scratch-workspaces/{id}/clean` | `id` |  | Authenticated |
| `get_scratch_tree` | `GET /api/v1/workspace/scratch/{id}/tree` | `id` |  | Authenticated |
| `get_scratch_file` | `GET /api/v1/workspace/scratch/{id}/file` | `id` |  | Authenticated |
| `save_scratch_file` | `PUT /api/v1/workspace/scratch/{id}/file` | `id` | `WorkspaceSaveRequest` | Authenticated |
| `search_scratch_workspace` | `GET /api/v1/workspace/scratch/{id}/search` | `id` |  | Authenticated |
| `list_artifacts` | `POST /api/v1/artifacts/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_artifact` | `GET /api/v1/artifacts/{id}` | `id` |  | Authenticated |
| `attach_artifact` | `POST /api/v1/artifacts/{id}/attachments` | `id` | `ArtifactAttachRequest` | Authenticated |
| `delete_artifact` | `DELETE /api/v1/artifacts/{id}` | `id` |  | Authenticated |

### Docks

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_docks` | `POST /api/v1/docks/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_dock` | `GET /api/v1/docks/{id}` | `id` |  | Authenticated |
| `delete_dock` | `DELETE /api/v1/docks/{id}` | `id` |  | TenantAdmin |
| `purge_dock` | `DELETE /api/v1/docks/{id}/purge` | `id` |  | TenantAdmin |
| `delete_docks` | `POST /api/v1/docks/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `repair_dock` | `POST /api/v1/docks/{id}/repair` | `id` |  | TenantAdmin |
| `unstick_dock` | `POST /api/v1/docks/{id}/unstick` | `id` |  | TenantAdmin |

### Merge queue

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_merge_queue` | `POST /api/v1/merge-queue/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_merge_entry` | `GET /api/v1/merge-queue/{id}` | `id` |  | Authenticated |
| `enqueue_merge` | `POST /api/v1/merge-queue` |  | `MergeEntry` | TenantAdmin |
| `cancel_merge` | `DELETE /api/v1/merge-queue/{id}` | `id` |  | TenantAdmin |
| `process_merge_queue` | `POST /api/v1/merge-queue/process` |  |  | TenantAdmin |
| `process_merge_entry` | `POST /api/v1/merge-queue/{id}/process` | `id` |  | TenantAdmin |
| `purge_merge_entry` | `DELETE /api/v1/merge-queue/{id}/purge` | `id` |  | TenantAdmin |
| `purge_merge_entries` | `POST /api/v1/merge-queue/purge` |  | `PurgeMergeEntriesRequest` | TenantAdmin |

### Executives and conversations

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_executives` | `POST /api/v1/executives/enumerate` |  | `EmployeeEnumerateRequest` | Authenticated |
| `get_executive` | `GET /api/v1/executives/{id}` | `id` |  | Authenticated |
| `get_executive_readiness` | `GET /api/v1/executives/{id}/readiness` | `id` |  | Authenticated |
| `list_executive_templates` | `GET /api/v1/executives/templates` |  |  | Authenticated |
| `preview_executive` | `POST /api/v1/executives/preview` |  | `ExecutiveCreateRequest` | Authenticated |
| `create_executive` | `POST /api/v1/executives` |  | `ExecutiveCreateRequest` | Authenticated |
| `update_executive` | `PUT /api/v1/executives/{id}` | `id` | `EmployeeUpdateRequest` | Authenticated |
| `retire_executive` | `DELETE /api/v1/executives/{id}` | `id` |  | Authenticated |
| `list_office_members` | `POST /api/v1/executives/{id}/members/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `set_office_member` | `PUT /api/v1/executives/{id}/members/{userId}` | `id`, `path.userId` | `OfficeMemberRequest` | Authenticated |
| `remove_office_member` | `DELETE /api/v1/executives/{id}/members/{userId}` | `id`, `path.userId` |  | Authenticated |
| `list_conversations` | `POST /api/v1/conversations/enumerate` |  | `ConversationEnumerateRequest` | Authenticated |
| `get_conversation` | `GET /api/v1/conversations/{id}` | `id` |  | Authenticated |
| `create_conversation` | `POST /api/v1/conversations` |  | `ConversationCreateRequest` | Authenticated |
| `update_conversation` | `PUT /api/v1/conversations/{id}` | `id` | `ConversationUpdateRequest` | Authenticated |
| `delete_conversation` | `DELETE /api/v1/conversations/{id}` | `id` |  | Authenticated |
| `delete_conversations` | `POST /api/v1/conversations/delete/multiple` |  | `DeleteMultipleRequest` | Authenticated |
| `move_conversations` | `POST /api/v1/conversations/move` |  | `ConversationMoveRequest` | Authenticated |
| `list_conversation_folders` | `POST /api/v1/conversation-folders/enumerate` |  | `ConversationFolderEnumerateRequest` | Authenticated |
| `get_conversation_folder` | `GET /api/v1/conversation-folders/{id}` | `id` |  | Authenticated |
| `create_conversation_folder` | `POST /api/v1/conversation-folders` |  | `ConversationFolderCreateRequest` | Authenticated |
| `update_conversation_folder` | `PUT /api/v1/conversation-folders/{id}` | `id` | `ConversationFolderUpdateRequest` | Authenticated |
| `delete_conversation_folder` | `DELETE /api/v1/conversation-folders/{id}` | `id` |  | Authenticated |
| `list_conversation_messages` | `POST /api/v1/conversations/{id}/messages/enumerate` | `id` | `ConversationMessageEnumerateRequest` | Authenticated |
| `send_conversation_message` | `POST /api/v1/conversations/{id}/messages` | `id` | `ConversationMessageSendRequest` | Authenticated |
| `list_conversation_tool_calls` | `POST /api/v1/conversations/{id}/tool-calls/enumerate` | `id` | `ConversationToolCallQuery` | Authenticated |
| `answer_conversation_questions` | `POST /api/v1/conversations/{id}/questions/{questionSetId}/answer` | `id`, `path.questionSetId` | `ConversationQuestionAnswerRequest` | Authenticated |
| `dismiss_conversation_questions` | `POST /api/v1/conversations/{id}/questions/{questionSetId}/dismiss` | `id`, `path.questionSetId` |  | Authenticated |
| `cancel_turn` | `POST /api/v1/conversations/{id}/cancel` | `id` |  | Authenticated |
| `reassign_conversation_captain` | `POST /api/v1/conversations/{id}/captain-reassign` | `id` | `ConversationCaptainReassignRequest` | Authenticated |
| `summarize_conversation` | `POST /api/v1/conversations/{id}/summarize` | `id` |  | Authenticated |
| `mark_conversation_read` | `POST /api/v1/conversations/{id}/read` | `id` |  | Authenticated |
| `mark_conversation_unread` | `POST /api/v1/conversations/{id}/unread` | `id` |  | Authenticated |
| `list_conversation_actions` | `GET /api/v1/conversations/actions` |  |  | Authenticated |
| `run_conversation_action` | `POST /api/v1/conversations/{id}/actions` | `id` | `ConversationActionRequest` | Authenticated |
| `list_proposals` | `POST /api/v1/conversations/{id}/proposals/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `approve_proposal` | `POST /api/v1/conversations/{id}/proposals/{pid}/approve` | `id`, `path.pid` | `ProposalAnswerRequest` | Authenticated |
| `deny_proposal` | `POST /api/v1/conversations/{id}/proposals/{pid}/deny` | `id`, `path.pid` | `ProposalAnswerRequest` | Authenticated |
| `list_conversation_work` | `POST /api/v1/conversations/{id}/work/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_conversation_work` | `GET /api/v1/conversations/{id}/work/{workId}` | `id`, `path.workId` |  | Authenticated |
| `list_conversation_work_missions` | `POST /api/v1/conversations/{id}/work/{workId}/missions/enumerate` | `id`, `path.workId` | `EnumerationQuery` | Authenticated |
| `list_conversation_work_targets` | `POST /api/v1/conversations/{id}/work/{workId}/targets/enumerate` | `id`, `path.workId` | `EnumerationQuery` | Authenticated |

### Inbox

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_inbox_item` | `GET /api/v1/inbox/{id}` | `id` |  | Authenticated |
| `answer_inbox_item` | `POST /api/v1/inbox/{id}/answer` | `id` | `InboxAnswerRequest` | Authenticated |
| `snooze_inbox_item` | `POST /api/v1/inbox/{id}/snooze` | `id` | `InboxSnoozeRequest` | Authenticated |
| `dismiss_inbox_notices` | `POST /api/v1/inbox/dismiss` |  | `InboxDismissRequest` | Authenticated |
| `get_delivery_preferences` | `GET /api/v1/inbox/preferences` |  |  | Authenticated |
| `set_delivery_preferences` | `PUT /api/v1/inbox/preferences` |  | `DeliveryPreferences` | Authenticated |

### Employees and the organization

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_employee` | `GET /api/v1/employees/{id}` | `id` |  | Authenticated |
| `set_employee_cli_permission_policy` | `PUT /api/v1/employees/{id}/cli-permission-policy` | `id` | `CliPermissionPolicyUpdateRequest` | TenantAdmin |
| `get_employee_by_name` | `GET /api/v1/employees/by-name/{name}` | `id` |  | Authenticated |
| `create_employee` | `POST /api/v1/employees` |  | `EmployeeCreateRequest` | Authenticated |
| `update_employee` | `PUT /api/v1/employees/{id}` | `id` | `EmployeeUpdateRequest` | Authenticated |
| `retire_employee` | `DELETE /api/v1/employees/{id}` | `id` |  | Authenticated |
| `get_employee_duties` | `GET /api/v1/employees/{id}/duties` | `id` |  | Authenticated |
| `get_employee_track_record` | `GET /api/v1/employees/{id}/track-record` | `id` |  | Authenticated |
| `get_employee_revision` | `GET /api/v1/employees/{id}/revisions/{number}` | `id`, `path.number` |  | Authenticated |
| `rollback_employee` | `POST /api/v1/employees/{id}/revisions/{number}/rollback` | `id`, `path.number` | `EmployeeChangeNote` | Authenticated |
| `list_authority` | `POST /api/v1/employees/{id}/authority/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `grant_authority` | `POST /api/v1/employees/{id}/authority` | `id` | `AuthorityGrantRequest` | Authenticated |
| `revoke_authority` | `DELETE /api/v1/employees/{id}/authority/{itemId}` | `id`, `path.itemId` |  | Authenticated |
| `preview_authority` | `POST /api/v1/employees/{id}/authority/preview` | `id` | `AuthorityPreviewRequest` | Authenticated |
| `list_standing_approvals` | `POST /api/v1/standing-approvals/enumerate` |  | `EnumerationQuery` | Authenticated |
| `create_standing_approval` | `POST /api/v1/standing-approvals` |  | `StandingApprovalRequest` | TenantAdmin |
| `revoke_standing_approval` | `DELETE /api/v1/standing-approvals/{id}` | `id` |  | TenantAdmin |
| `preview_move` | `POST /api/v1/employees/{id}/move/preview` | `id` | `MoveRequest` | Authenticated |
| `move_employee` | `POST /api/v1/employees/{id}/move` | `id` | `MoveRequest` | Authenticated |
| `preview_retire` | `POST /api/v1/employees/{id}/retire/preview` | `id` | `RetireRequest` | Authenticated |
| `restore_employee` | `POST /api/v1/employees/{id}/restore` | `id` | `RestoreRequest` | Authenticated |
| `preview_retune` | `POST /api/v1/employees/{id}/retune/preview` | `id` | `RetuneRequest` | Authenticated |
| `retune_employee` | `POST /api/v1/employees/{id}/retune` | `id` | `RetuneRequest` | Authenticated |
| `get_employee_locks` | `GET /api/v1/employees/{id}/locks` | `id` |  | Authenticated |
| `lock_employee` | `PUT /api/v1/employees/{id}/locks` | `id` | `EmployeeLockRequest` | Authenticated |
| `unlock_employee` | `DELETE /api/v1/employees/{id}/locks` | `id` |  | Authenticated |
| `get_employee_envelopes` | `GET /api/v1/employees/{id}/envelopes` | `id` |  | Authenticated |
| `set_employee_envelope` | `PUT /api/v1/employees/{id}/envelopes` | `id` | `EmployeeEnvelopeRequest` | Authenticated |
| `preview_fit` | `POST /api/v1/plans/fit/preview` |  | `PlanFitPreviewRequest` | Authenticated |
| `get_plan_fit` | `GET /api/v1/plans/{id}/fit` | `id` |  | Authenticated |
| `set_slice_target` | `PUT /api/v1/plans/{id}/slices/{n}/target` | `id`, `path.n` | `SliceTargetRequest` | TenantAdmin |
| `start_trial` | `POST /api/v1/employees/{id}/trials` | `id` | `TrialStartRequest` | Authenticated |
| `get_trial` | `GET /api/v1/trials/{id}` | `id` |  | Authenticated |
| `stop_trial` | `POST /api/v1/trials/{id}/stop` | `id` | `TrialStopRequest` | Authenticated |
| `list_evaluation_sets` | `GET /api/v1/evaluation-sets` |  |  | Authenticated |
| `approve_evaluation_set` | `PUT /api/v1/evaluation-sets/{packId}` | `id` | `EvaluationSetApprovalRequest` | Authenticated |
| `withdraw_evaluation_set` | `DELETE /api/v1/evaluation-sets/{packId}` | `id` |  | Authenticated |
| `get_organization_tree` | `GET /api/v1/organization/tree`; `GET /api/v1/organization/tree/{id}` for an id that starts with `emp_` | `id` (optional) or `data.employeeId` |  | Authenticated |
| `preview_employee_priorities` | `POST /api/v1/captain-selection/employee-priorities/preview` |  | `EmployeePriorityPreviewRequest` | Authenticated |
| `get_organization_advice` | `GET /api/v1/organization/advice` |  |  | Authenticated |
| `list_organization_advice` | `POST /api/v1/organization/advice/enumerate` |  | `OrganizationAdviceQuery` | Authenticated |
| `export_manifest` | `GET /api/v1/organization/manifest` |  |  | Authenticated |
| `preview_manifest` | `POST /api/v1/organization/manifest/apply/preview` |  | `ManifestApplyRequest` | Authenticated |
| `apply_manifest` | `POST /api/v1/organization/manifest/apply` |  | `ManifestApplyRequest` | Authenticated |
| `list_manifest_applies` | `POST /api/v1/organization/manifest/applies/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_manifest_apply` | `GET /api/v1/organization/manifest/applies/{id}` | `id` |  | Authenticated |
| `preview_company_structure` | `GET /api/v1/organization/company-structure` |  |  | Authenticated |
| `adopt_company_structure` | `POST /api/v1/organization/company-structure/adopt` |  | `CompanyReorganizationRequest` | TenantAdmin |
| `revert_manifest` | `POST /api/v1/organization/manifest/applies/{id}/revert` | `id` | `ManifestRevertRequest` | Authenticated |

### Hiring and templates

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `hire_employee` | `POST /api/v1/employees/hire` |  | `HireRequest` | Authenticated |
| `preview_hire` | `POST /api/v1/employees/hire/preview` |  | `HireRequest` | Authenticated |
| `get_hire_request` | `GET /api/v1/hire-requests/{id}` | `id` |  | Authenticated |
| `approve_hire_request` | `POST /api/v1/hire-requests/{id}/approve` | `id` | `HireRequestAnswer` | Authenticated |
| `deny_hire_request` | `POST /api/v1/hire-requests/{id}/deny` | `id` | `HireRequestAnswer` | Authenticated |
| `create_employee_template` | `POST /api/v1/employee-templates` |  | `EmployeeTemplateRequest` | TenantAdmin |
| `import_employee_template` | `POST /api/v1/employee-templates/import` |  | `EmployeeTemplateImportRequest` | TenantAdmin |
| `get_employee_template` | `GET /api/v1/employee-templates/{id}` | `id` |  | Authenticated |
| `update_employee_template` | `PUT /api/v1/employee-templates/{id}` | `id` | `EmployeeTemplateRequest` | TenantAdmin |
| `delete_employee_template` | `DELETE /api/v1/employee-templates/{id}` | `id` |  | TenantAdmin |
| `list_employee_template_library` | `GET /api/v1/employee-templates/library` |  |  | Authenticated |
| `get_employee_template_library_entry` | `GET /api/v1/employee-templates/library/{name}` | `id` |  | Authenticated |

### Lineages and freezes

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_lineage` | `GET /api/v1/lineages/{id}` | `id` |  | Authenticated |
| `get_lineage_retrospective` | `GET /api/v1/lineages/{id}/retrospective` | `id` |  | Authenticated |
| `close_lineage` | `POST /api/v1/lineages/{id}/close` | `id` |  | Authenticated |
| `get_lineage_summary` | `GET /api/v1/lineages/{id}/summary` | `id` |  | Authenticated |
| `list_lineage_timeline` | `POST /api/v1/lineages/{id}/timeline/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `freeze` | `POST /api/v1/freezes` |  | `FreezeRequest` | Authenticated |
| `preview_freeze` | `POST /api/v1/freezes/preview` |  | `FreezeRequest` | Authenticated |
| `get_freeze` | `GET /api/v1/freezes/{id}` | `id` |  | Authenticated |
| `unfreeze` | `POST /api/v1/freezes/{id}/release` | `id` | `FreezeReleaseRequest` | Authenticated |

### Insights

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_insights_attention` | `GET /api/v1/insights/attention` |  |  | Authenticated |
| `get_insights_organization` | `GET /api/v1/insights/organization` |  |  | Authenticated |
| `get_insights_people` | `GET /api/v1/insights/people` |  |  | Authenticated |
| `get_insights_feedback` | `GET /api/v1/insights/feedback` |  |  | Authenticated |
| `get_insights_escalations` | `GET /api/v1/insights/escalations` |  |  | Authenticated |
| `get_insights_guards` | `GET /api/v1/insights/guards` |  |  | Authenticated |
| `get_insights_wakes` | `GET /api/v1/insights/wakes` |  |  | Authenticated |
| `get_insights_a2a` | `GET /api/v1/insights/a2a` |  |  | Authenticated |
| `get_insights_publishing` | `GET /api/v1/insights/publishing` |  |  | Authenticated |
| `get_insights_capacity` | `GET /api/v1/insights/capacity` |  |  | Authenticated |
| `get_insights_cost` | `GET /api/v1/insights/cost` |  |  | Authenticated |
| `get_insights_definitions` | `GET /api/v1/insights/definitions` |  |  | Authenticated |
| `get_insights_status` | `GET /api/v1/insights/status` |  |  | Authenticated |
| `roll_up_insights` | `POST /api/v1/insights/rollup` |  | `InsightsRollupRequest` | TenantAdmin |
| `set_insights_time_zone` | `PUT /api/v1/insights/time-zone` |  | `InsightsTimeZoneRequest` | TenantAdmin |
| `get_employee_revision_effect` | `GET /api/v1/employees/{id}/revisions/{number}/effect` | `id`, `path.number` |  | Authenticated |

### Consults and messages

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_consult` | `GET /api/v1/consults/{id}` | `id` |  | Authenticated |
| `send_message` | `POST /api/v1/messages` |  | `MessageSendRequest` | Authenticated |
| `get_message_thread` | `GET /api/v1/message-threads/{id}` | `id` |  | Authenticated |

### Guards

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_guards` | `GET /api/v1/guards` |  |  | Authenticated |
| `set_guard` | `PUT /api/v1/guards` |  | `GuardSetRequest` | Authenticated |
| `clear_guard` | `DELETE /api/v1/guards/{setting}` | `id` |  | Authenticated |
| `explain_guard` | `GET /api/v1/guards/effective` |  |  | Authenticated |

### Agent tasks

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `create_agent_task` | `POST /api/v1/agent-tasks` |  | `AgentTaskCreateRequest` | Authenticated |
| `get_agent_task` | `GET /api/v1/agent-tasks/{id}` | `id` |  | Authenticated |
| `cancel_agent_task` | `POST /api/v1/agent-tasks/{id}/cancel` | `id` |  | Authenticated |

### Escalations

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_escalation` | `GET /api/v1/escalations/{id}` | `id` |  | Authenticated |
| `answer_escalation` | `POST /api/v1/escalations/{id}/answer` | `id` | `EscalationAnswerRequest` | Authenticated |
| `pass_up_escalation` | `POST /api/v1/escalations/{id}/pass-up` | `id` | `EscalationPassUpRequest` | Authenticated |

### Disputes

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_dispute` | `GET /api/v1/disputes/{id}` | `id` |  | Authenticated |
| `decide_dispute` | `POST /api/v1/disputes/{id}/decide` | `id` | `DisputeDecisionRequest` | Authenticated |

### Findings

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_finding` | `GET /api/v1/findings/{id}` | `id` |  | Authenticated |
| `dispose_finding` | `POST /api/v1/findings/{id}/dispose` | `id` | `FindingDisposeRequest` | Authenticated |
| `verify_finding` | `POST /api/v1/findings/{id}/verify` | `id` | `FindingVerifyRequest` | Authenticated |
| `reopen_finding` | `POST /api/v1/findings/{id}/reopen` | `id` | `FindingVerifyRequest` | Authenticated |

### A2A

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `set_employee_exposure` | `PUT /api/v1/employees/{id}/exposure` | `id` | `EmployeeExposureRequest` | Authenticated |
| `list_a2a_signing_keys` | `GET /api/v1/a2a/signing-keys` |  |  | TenantAdmin |
| `rotate_a2a_signing_key` | `POST /api/v1/a2a/signing-keys/rotate` |  |  | TenantAdmin |

### Desks and reports

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_employee_desk` | `GET /api/v1/employees/{id}/desk` | `id` |  | Authenticated |
| `list_employee_inbox` | `POST /api/v1/employees/{id}/inbox/enumerate` | `id` | `EmployeeInboxEnumerateRequest` | Authenticated |
| `get_report` | `GET /api/v1/reports/{id}` | `id` |  | Authenticated |

### Notification endpoints

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_notification_events` | `GET /api/v1/notification-endpoints/events` |  |  | Authenticated |
| `create_notification_endpoint` | `POST /api/v1/notification-endpoints` |  | `NotificationEndpointRequest` | TenantAdmin |
| `get_notification_endpoint` | `GET /api/v1/notification-endpoints/{id}` | `id` |  | TenantAdmin |
| `update_notification_endpoint` | `PUT /api/v1/notification-endpoints/{id}` | `id` | `NotificationEndpointRequest` | TenantAdmin |
| `delete_notification_endpoint` | `DELETE /api/v1/notification-endpoints/{id}` | `id` |  | TenantAdmin |
| `test_notification_endpoint` | `POST /api/v1/notification-endpoints/{id}/test` | `id` |  | TenantAdmin |
| `list_notification_deliveries` | `POST /api/v1/notification-endpoints/{id}/deliveries/enumerate` | `id` | `NotificationDeliveryQuery` | TenantAdmin |

### Standing orders

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `create_standing_order` | `POST /api/v1/standing-orders` |  | `StandingOrderRequest` | Authenticated |
| `get_standing_order` | `GET /api/v1/standing-orders/{id}` | `id` |  | Authenticated |
| `update_standing_order` | `PUT /api/v1/standing-orders/{id}` | `id` | `StandingOrderRequest` | Authenticated |
| `pause_standing_order` | `POST /api/v1/standing-orders/{id}/pause` | `id` | `StandingOrderActRequest` | Authenticated |
| `resume_standing_order` | `POST /api/v1/standing-orders/{id}/resume` | `id` | `StandingOrderActRequest` | Authenticated |
| `wake_standing_order` | `POST /api/v1/standing-orders/{id}/wake` | `id` | `StandingOrderActRequest` | Authenticated |
| `enumerate_standing_order_revisions` | `POST /api/v1/standing-orders/{id}/revisions/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_wake` | `GET /api/v1/wakes/{id}` | `id` |  | Authenticated |
| `get_next_wake` | `GET /api/v1/employees/{id}/next-wake` | `id` |  | Authenticated |
| `schedule_wake` | `POST /api/v1/wakes` |  | `ScheduleWakeRequest` | Authenticated |
| `cancel_wake` | `POST /api/v1/wakes/{id}/cancel` | `id` |  | Authenticated |

### Budgets

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `set_budget` | `POST /api/v1/budgets` |  | `BudgetRequest` | Authenticated |
| `get_budget` | `GET /api/v1/budgets/{id}` | `id` |  | Authenticated |
| `clear_budget` | `DELETE /api/v1/budgets/{id}` | `id` |  | Authenticated |

### Directory and cards

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `find_employees` | `GET /api/v1/directory` |  |  | Authenticated |
| `get_agent_card` | `GET /api/v1/employees/{id}/agent-card` | `id` |  | Authenticated |
| `update_agent_card` | `PUT /api/v1/employees/{id}/agent-card` | `id` | `AgentCardOverrides` | Authenticated |
| `lint_agent_card` | `GET /api/v1/employees/{id}/agent-card/lint` | `id` |  | Authenticated |
| `connect_teams` | `POST /api/v1/team-connections` |  | `TeamConnectionRequest` | Authenticated |
| `get_team_connection` | `GET /api/v1/team-connections/{id}` | `id` |  | Authenticated |
| `disconnect_teams` | `DELETE /api/v1/team-connections/{id}` | `id` |  | Authenticated |

### Peers and remote employees

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `register_peer` | `POST /api/v1/a2a/peers` |  | `A2APeerRequest` | TenantAdmin |
| `get_peer` | `GET /api/v1/a2a/peers/{id}` | `id` |  | Authenticated |
| `update_peer` | `PUT /api/v1/a2a/peers/{id}` | `id` | `A2APeerRequest` | TenantAdmin |
| `remove_peer` | `DELETE /api/v1/a2a/peers/{id}` | `id` |  | TenantAdmin |
| `add_remote_employee` | `POST /api/v1/remote-employees` |  | `RemoteEmployeeRequest` | Authenticated |
| `get_remote_employee` | `GET /api/v1/remote-employees/{id}` | `id` |  | Authenticated |
| `refresh_remote_agent_card` | `POST /api/v1/remote-employees/{id}/refresh` | `id` |  | Authenticated |
| `accept_agent_card` | `POST /api/v1/remote-employees/{id}/accept-card` | `id` | `RemoteCardAcceptRequest` | Authenticated |
| `hire_remote_employee` | `POST /api/v1/remote-employees/{id}/hire` | `id` | `RemoteHireRequest` | Authenticated |
| `get_employee_mcp_tool` | `GET /api/v1/employees/{id}/mcp-tool` | `id` |  | Authenticated |
| `offer_employee_mcp_tool` | `PUT /api/v1/employees/{id}/mcp-tool` | `id` | `EmployeeToolRequest` | Authenticated |
| `withdraw_employee_mcp_tool` | `DELETE /api/v1/employees/{id}/mcp-tool` | `id` |  | Authenticated |

### Prompt templates and pipelines

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_prompt_templates` | `POST /api/v1/prompt-templates/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_prompt_template` | `GET /api/v1/prompt-templates/{name}` | `id` |  | Authenticated |
| `create_prompt_template` | `POST /api/v1/prompt-templates` |  | `PromptTemplate` | Authenticated |
| `update_prompt_template` | `PUT /api/v1/prompt-templates/{name}` | `id` | `PromptTemplate` | Authenticated |
| `reset_prompt_template` | `POST /api/v1/prompt-templates/{name}/reset` | `id` |  | Authenticated |
| `get_pipeline` | `GET /api/v1/pipelines/{name}` | `id` |  | Authenticated |
| `create_pipeline` | `POST /api/v1/pipelines` |  | `Pipeline` | Authenticated |
| `update_pipeline` | `PUT /api/v1/pipelines/{name}` | `id` | `Pipeline` | Authenticated |
| `delete_pipeline` | `DELETE /api/v1/pipelines/{name}` | `id` |  | Authenticated |
| `preview_stage_resolution` | `POST /api/v1/pipelines/{name}/resolution/preview` | `id` | `StageResolutionPreviewRequest` | Authenticated |
| `compose_pipeline` | `POST /api/v1/pipelines/compose` |  | `PipelineComposeRequest` | Authenticated |
| `suggest_pipeline` | `POST /api/v1/pipelines/suggest` |  | `PipelineSuggestRequest` | Authenticated |

### Objectives

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_objectives` | `POST /api/v1/objectives/enumerate` |  | `ObjectiveQuery` | Authenticated |
| `get_objective` | `GET /api/v1/objectives/{id}` | `id` |  | Authenticated |
| `create_objective` | `POST /api/v1/objectives` |  | `ObjectiveUpsertRequest` | TenantAdmin |
| `update_objective` | `PUT /api/v1/objectives/{id}` | `id` | `ObjectiveUpsertRequest` | TenantAdmin |
| `delete_objective` | `DELETE /api/v1/objectives/{id}` | `id` |  | TenantAdmin |
| `reorder_objectives` | `POST /api/v1/objectives/reorder` |  | `ObjectiveReorderRequest` | TenantAdmin |
| `import_github_objectives` | `POST /api/v1/objectives/import/github` |  | `GitHubObjectiveImportRequest` | TenantAdmin |

### Playbooks, profiles, skills and memories

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_playbook` | `GET /api/v1/playbooks/{id}` | `id` |  | Authenticated |
| `create_playbook` | `POST /api/v1/playbooks` |  | `Playbook` | TenantAdmin |
| `update_playbook` | `PUT /api/v1/playbooks/{id}` | `id` | `Playbook` | TenantAdmin |
| `delete_playbook` | `DELETE /api/v1/playbooks/{id}` | `id` |  | TenantAdmin |
| `get_workflow_profile` | `GET /api/v1/workflow-profiles/{id}` | `id` |  | Authenticated |
| `create_workflow_profile` | `POST /api/v1/workflow-profiles` |  | `WorkflowProfile` | TenantAdmin |
| `update_workflow_profile` | `PUT /api/v1/workflow-profiles/{id}` | `id` | `WorkflowProfile` | TenantAdmin |
| `delete_workflow_profile` | `DELETE /api/v1/workflow-profiles/{id}` | `id` |  | TenantAdmin |
| `delete_workflow_profiles` | `POST /api/v1/workflow-profiles/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `validate_workflow_profile` | `POST /api/v1/workflow-profiles/validate` |  | `WorkflowProfile` | TenantAdmin |
| `resolve_workflow_profile` | `GET /api/v1/workflow-profiles/resolve/vessels/{vesselId}` | `id` |  | Authenticated |
| `preview_workflow_profile` | `GET /api/v1/workflow-profiles/preview/vessels/{vesselId}` | `id` |  | Authenticated |
| `get_project_profile` | `GET /api/v1/project-profiles/{id}` | `id` |  | Authenticated |
| `create_project_profile` | `POST /api/v1/project-profiles` |  | `ProjectProfile` | Authenticated |
| `update_project_profile` | `PUT /api/v1/project-profiles/{id}` | `id` | `ProjectProfile` | Authenticated |
| `delete_project_profile` | `DELETE /api/v1/project-profiles/{id}` | `id` |  | Authenticated |
| `validate_project_profile` | `POST /api/v1/project-profiles/validate` |  | `ProjectProfile` | Authenticated |
| `resolve_project_profile` | `GET /api/v1/project-profiles/resolve/vessels/{vesselId}` | `id` |  | Authenticated |
| `preview_employee_prompt` | `GET /api/v1/project-profiles/{id}/employee-preview/{employee}` | `id`, `path.employee` |  | Authenticated |
| `get_skill` | `GET /api/v1/skills/{id}` | `id` |  | Authenticated |
| `create_skill` | `POST /api/v1/skills` |  | `Skill` | Authenticated |
| `update_skill` | `PUT /api/v1/skills/{id}` | `id` | `Skill` | Authenticated |
| `delete_skill` | `DELETE /api/v1/skills/{id}` | `id` |  | Authenticated |
| `get_employee_skills` | `GET /api/v1/employees/{id}/skills` | `id` |  | Authenticated |
| `set_employee_skills` | `PUT /api/v1/employees/{id}/skills` | `id` | `EmployeeSkillsRequest` | Authenticated |
| `get_memory` | `GET /api/v1/memories/{id}` | `id` |  | Authenticated |
| `create_memory` | `POST /api/v1/memories` |  | `Memory` | Authenticated |
| `update_memory` | `PUT /api/v1/memories/{id}` | `id` | `Memory` | Authenticated |
| `delete_memory` | `DELETE /api/v1/memories/{id}` | `id` |  | Authenticated |
| `list_employee_memory` | `POST /api/v1/employees/{id}/memory/enumerate` | `id` | `EmployeeMemoryEnumerateRequest` | Authenticated |
| `create_employee_note` | `POST /api/v1/employees/{id}/memory` | `id` | `MemoryNoteRequest` | Authenticated |
| `get_employee_note` | `GET /api/v1/employees/{id}/memory/{memoryId}` | `id`, `path.memoryId` |  | Authenticated |
| `update_employee_note` | `PUT /api/v1/employees/{id}/memory/{memoryId}` | `id`, `path.memoryId` | `MemoryNoteRequest` | Authenticated |
| `delete_employee_note` | `DELETE /api/v1/employees/{id}/memory/{memoryId}` | `id`, `path.memoryId` |  | Authenticated |

### Check runs and failure causes

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `run_check` | `POST /api/v1/check-runs` |  | `CheckRunRequest` | TenantAdmin |
| `import_check_run` | `POST /api/v1/check-runs/import` |  | `CheckRunImportRequest` | TenantAdmin |
| `sync_github_actions` | `POST /api/v1/check-runs/sync/github-actions` |  | `GitHubActionsSyncRequest` | TenantAdmin |
| `get_check_run` | `GET /api/v1/check-runs/{id}` | `id` |  | Authenticated |
| `retry_check_run` | `POST /api/v1/check-runs/{id}/retry` | `id` |  | TenantAdmin |
| `delete_check_run` | `DELETE /api/v1/check-runs/{id}` | `id` |  | TenantAdmin |
| `list_stage_outcomes` | `POST /api/v1/stage-outcomes/enumerate` |  | `StageOutcomeQuery` | Authenticated |
| `get_stage_outcome` | `GET /api/v1/stage-outcomes/{id}` | `id` |  | Authenticated |
| `classify_stage_outcome` | `PUT /api/v1/stage-outcomes/{id}/cause` | `id` | `StageOutcomeClassifyRequest` | Authenticated |
| `reclassify_stage_outcomes` | `POST /api/v1/stage-outcomes/reclassify` |  | `StageOutcomeQuery` | TenantAdmin |
| `draft_failure_cause_rule` | `POST /api/v1/stage-outcomes/{id}/rule` | `id` |  | Authenticated |
| `list_failure_cause_rules` | `POST /api/v1/failure-cause-rules/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_failure_cause_rule` | `GET /api/v1/failure-cause-rules/{id}` | `id` |  | Authenticated |
| `create_failure_cause_rule` | `POST /api/v1/failure-cause-rules` |  | `FailureCauseRule` | Authenticated |
| `update_failure_cause_rule` | `PUT /api/v1/failure-cause-rules/{id}` | `id` | `FailureCauseRule` | Authenticated |
| `delete_failure_cause_rule` | `DELETE /api/v1/failure-cause-rules/{id}` | `id` |  | Authenticated |

### Releases, deployments and environments

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_release` | `GET /api/v1/releases/{id}` | `id` |  | Authenticated |
| `create_release` | `POST /api/v1/releases` |  | `ReleaseUpsertRequest` | TenantAdmin |
| `update_release` | `PUT /api/v1/releases/{id}` | `id` | `ReleaseUpsertRequest` | TenantAdmin |
| `delete_release` | `DELETE /api/v1/releases/{id}` | `id` |  | TenantAdmin |
| `refresh_release` | `POST /api/v1/releases/{id}/refresh` | `id` |  | TenantAdmin |
| `list_release_pull_requests` | `POST /api/v1/releases/{id}/github/pull-requests/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_deployment` | `GET /api/v1/deployments/{id}` | `id` |  | Authenticated |
| `create_deployment` | `POST /api/v1/deployments` |  | `DeploymentUpsertRequest` | TenantAdmin |
| `update_deployment` | `PUT /api/v1/deployments/{id}` | `id` | `DeploymentUpsertRequest` | TenantAdmin |
| `delete_deployment` | `DELETE /api/v1/deployments/{id}` | `id` |  | TenantAdmin |
| `approve_deployment` | `POST /api/v1/deployments/{id}/approve` | `id` | `DeploymentApprovalBody` | TenantAdmin |
| `deny_deployment` | `POST /api/v1/deployments/{id}/deny` | `id` | `DeploymentApprovalBody` | TenantAdmin |
| `verify_deployment` | `POST /api/v1/deployments/{id}/verify` | `id` |  | TenantAdmin |
| `rollback_deployment` | `POST /api/v1/deployments/{id}/rollback` | `id` |  | TenantAdmin |
| `list_environments` | `POST /api/v1/environments/enumerate` |  | `DeploymentEnvironmentQuery` | Authenticated |
| `get_environment` | `GET /api/v1/environments/{id}` | `id` |  | Authenticated |
| `create_environment` | `POST /api/v1/environments` |  | `DeploymentEnvironmentUpsertRequest` | TenantAdmin |
| `update_environment` | `PUT /api/v1/environments/{id}` | `id` | `DeploymentEnvironmentUpsertRequest` | TenantAdmin |
| `delete_environment` | `DELETE /api/v1/environments/{id}` | `id` |  | TenantAdmin |

### Incidents and runbooks

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_incident` | `GET /api/v1/incidents/{id}` | `id` |  | Authenticated |
| `create_incident` | `POST /api/v1/incidents` |  | `IncidentUpsertRequest` | TenantAdmin |
| `update_incident` | `PUT /api/v1/incidents/{id}` | `id` | `IncidentUpsertRequest` | TenantAdmin |
| `delete_incident` | `DELETE /api/v1/incidents/{id}` | `id` |  | TenantAdmin |
| `get_runbook` | `GET /api/v1/runbooks/{id}` | `id` |  | Authenticated |
| `create_runbook` | `POST /api/v1/runbooks` |  | `RunbookUpsertRequest` | TenantAdmin |
| `update_runbook` | `PUT /api/v1/runbooks/{id}` | `id` | `RunbookUpsertRequest` | TenantAdmin |
| `delete_runbook` | `DELETE /api/v1/runbooks/{id}` | `id` |  | TenantAdmin |
| `start_runbook_execution` | `POST /api/v1/runbooks/{id}/executions` | `id` | `RunbookExecutionStartRequest` | TenantAdmin |
| `get_runbook_execution` | `GET /api/v1/runbook-executions/{id}` | `id` |  | Authenticated |
| `update_runbook_execution` | `PUT /api/v1/runbook-executions/{id}` | `id` | `RunbookExecutionUpdateRequest` | TenantAdmin |
| `delete_runbook_execution` | `DELETE /api/v1/runbook-executions/{id}` | `id` |  | TenantAdmin |

### Jobs and fleet actions

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_job` | `GET /api/v1/jobs/{id}` | `id` |  | Authenticated |
| `cancel_job` | `POST /api/v1/jobs/{id}/cancel` | `id` |  | Authenticated |
| `get_fleet_action` | `GET /api/v1/fleet-actions/{id}` | `id` |  | Authenticated |
| `create_fleet_action` | `POST /api/v1/fleet-actions` |  | `FleetActionUpsertRequest` | TenantAdmin |
| `update_fleet_action` | `PUT /api/v1/fleet-actions/{id}` | `id` | `FleetActionUpsertRequest` | TenantAdmin |
| `delete_fleet_action` | `DELETE /api/v1/fleet-actions/{id}` | `id` |  | TenantAdmin |
| `run_fleet_action` | `POST /api/v1/fleet-actions/run` |  | `FleetActionRunRequest` | TenantAdmin |
| `run_saved_fleet_action` | `POST /api/v1/fleet-actions/{id}/run` | `id` | `FleetActionRunRequest` | TenantAdmin |
| `fleet_action_run_status` | `GET /api/v1/fleet-action-runs/{id}` | `id` |  | Authenticated |
| `cancel_fleet_action_run` | `POST /api/v1/fleet-action-runs/{id}/cancel` | `id` |  | TenantAdmin |
| `get_fleet_action_run_target` | `GET /api/v1/fleet-action-runs/{id}/targets/{targetId}` | `id`, `path.targetId` |  | Authenticated |

### Harbors

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_harbor` | `GET /api/v1/harbors/{id}` | `id` |  | Authenticated |
| `create_harbor` | `POST /api/v1/harbors` |  | `Harbor` | Authenticated |
| `update_harbor` | `PUT /api/v1/harbors/{id}` | `id` | `Harbor` | Authenticated |
| `delete_harbor` | `DELETE /api/v1/harbors/{id}` | `id` |  | Authenticated |
| `enable_harbor` | `POST /api/v1/harbors/{id}/enable` | `id` |  | Authenticated |
| `disable_harbor` | `POST /api/v1/harbors/{id}/disable` | `id` |  | Authenticated |
| `probe_harbor` | `POST /api/v1/harbors/{id}/probe` | `id` | `HarborProbeRequest` | TenantAdmin |
| `get_harbor_metrics` | `GET /api/v1/harbors/{id}/metrics` | `id` |  | Authenticated |
| `list_harbor_jobs` | `POST /api/v1/harbors/{id}/jobs/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `stop_harbor_job` | `POST /api/v1/harbors/{id}/jobs/{jobId}/stop` | `id`, `path.jobId` |  | TenantAdmin |

### Models

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `get_model_endpoint` | `GET /api/v1/model-endpoints/{id}` | `id` |  | Authenticated |
| `create_model_endpoint` | `POST /api/v1/model-endpoints` |  | `ModelEndpoint` | Authenticated |
| `update_model_endpoint` | `PUT /api/v1/model-endpoints/{id}` | `id` | `ModelEndpoint` | Authenticated |
| `delete_model_endpoint` | `DELETE /api/v1/model-endpoints/{id}` | `id` |  | Authenticated |
| `duplicate_model_endpoint` | `POST /api/v1/model-endpoints/{id}/duplicate` | `id` | `ModelEndpoint` | Authenticated |
| `validate_model_endpoint` | `POST /api/v1/model-endpoints/{id}/validate` | `id` |  | Authenticated |
| `evaluate_model_endpoint` | `POST /api/v1/model-endpoints/{id}/evaluate` | `id` | `EvaluateCaptainRequest` | Authenticated |
| `get_model_endpoint_first_response` | `GET /api/v1/model-endpoints/{id}/first-response` | `id` |  | Authenticated |
| `health_check_model_endpoints` | `POST /api/v1/model-endpoints/health-check` |  |  | Authenticated |
| `list_model_probe_runs` | `POST /api/v1/model-probe-runs/enumerate` |  | `ModelProbeRunQuery` | Authenticated |
| `get_model_probe_run` | `GET /api/v1/model-probe-runs/{id}` | `id` |  | Authenticated |
| `cancel_model_probe_run` | `POST /api/v1/model-probe-runs/{id}/cancel` | `id` |  | TenantAdmin |
| `list_model_profiles` | `POST /api/v1/model-profiles/enumerate` |  | `ModelProfileQuery` | Authenticated |
| `get_model_profile` | `GET /api/v1/model-profiles/{id}` | `id` |  | Authenticated |
| `update_model_profile` | `PUT /api/v1/model-profiles/{id}` | `id` | `ModelProfileUpdateRequest` | TenantAdmin |
| `set_model_profile_revision_compatibility` | `PUT /api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with` | `id`, `path.revisionId` | `ModelProfileCompatibilityRequest` | TenantAdmin |
| `get_model_scorecard` | `GET /api/v1/model-profiles/{id}/scorecard` | `id` |  | Authenticated |
| `list_model_alerts` | `POST /api/v1/model-alerts/enumerate` |  | `ModelAlertQuery` | Authenticated |
| `get_model_alert` | `GET /api/v1/model-alerts/{id}` | `id` |  | Authenticated |
| `evaluate_model_alerts` | `POST /api/v1/model-alerts/evaluate` |  |  | Authenticated |
| `apply_model_alert_action` | `POST /api/v1/model-alerts/{id}/apply` | `id` | `ModelAlertApplyRequest` | Authenticated |
| `ignore_model_alert` | `POST /api/v1/model-alerts/{id}/ignore` | `id` | `ModelAlertIgnoreRequest` | Authenticated |
| `get_model_alert_thresholds` | `GET /api/v1/model-alerts/thresholds` |  |  | Authenticated |
| `update_model_alert_thresholds` | `PUT /api/v1/model-alerts/thresholds` |  | `ModelAlertThresholds` | Authenticated |

### Batteries and reliability

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_battery_packs` | `POST /api/v1/battery/packs/enumerate` |  | `EnumerationQuery` | Authenticated |
| `get_battery_pack` | `GET /api/v1/battery/packs/{packId}` | `id` |  | Authenticated |
| `create_battery_pack` | `POST /api/v1/battery/packs` |  | `BatteryPackEditRequest` | AdminOnly |
| `delete_battery_pack` | `DELETE /api/v1/battery/packs/{packId}` | `id` |  | AdminOnly |
| `update_battery_pack_manifest` | `PUT /api/v1/battery/packs/{packId}/manifest` | `id` | `BatteryPackEditRequest` | AdminOnly |
| `validate_battery_pack` | `POST /api/v1/battery/packs/{packId}/validate` | `id` |  | Authenticated |
| `read_battery_pack_file` | `GET /api/v1/battery/packs/{packId}/files` | `id` |  | Authenticated |
| `write_battery_pack_file` | `PUT /api/v1/battery/packs/{packId}/files` | `id` | `BatteryPackTextFile` | AdminOnly |
| `delete_battery_pack_file` | `DELETE /api/v1/battery/packs/{packId}/files` | `id` |  | AdminOnly |
| `list_battery_runs` | `POST /api/v1/battery/runs/enumerate` |  | `BatteryRunQuery` | Authenticated |
| `get_battery_run` | `GET /api/v1/battery/runs/{id}` | `id` |  | Authenticated |
| `run_battery` | `POST /api/v1/battery/runs` |  | `BatteryRunRequest` | TenantAdmin |
| `run_reviewer_battery` | `POST /api/v1/battery/reviewer-runs` |  | `ReviewerBatteryRequest` | TenantAdmin |
| `cancel_battery_run` | `POST /api/v1/battery/runs/{id}/cancel` | `id` | `BatteryRunCancelRequest` | TenantAdmin |
| `list_battery_results` | `POST /api/v1/battery/runs/{id}/results/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_reliability_summary` | `GET /api/v1/reliability/summary` |  |  | Authenticated |
| `list_gate_reports` | `POST /api/v1/reliability/gate-reports/enumerate` |  | `GateReportQuery` | TenantAdmin |
| `get_gate_report` | `GET /api/v1/reliability/gate-reports/{id}` | `id` |  | TenantAdmin |
| `create_gate_report` | `POST /api/v1/reliability/gate-reports` |  | `GateReport` | AdminOnly |

### Usage

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `usage_status` | `POST /api/v1/usage/latest/enumerate` |  | `UsageQuery` | Authenticated |
| `list_usage_snapshots` | `POST /api/v1/usage/snapshots/enumerate` |  | `UsageQuery` | Authenticated |
| `list_usage_missions` | `POST /api/v1/usage/missions/enumerate` |  | `UsageQuery` | Authenticated |
| `get_usage_series` | `GET /api/v1/usage/series` |  |  | Authenticated |
| `get_usage_pricing_status` | `GET /api/v1/usage/pricing` |  |  | Authenticated |
| `refresh_usage_pricing` | `POST /api/v1/usage/pricing/refresh` |  |  | AdminOnly |
| `token_usage_summary` | `GET /api/v1/token-usage/summary` |  |  | Authenticated |
| `list_token_usage` | `POST /api/v1/token-usage/enumerate` |  | `TokenUsageQuery` | Authenticated |
| `delete_token_usage_by_filter` | `POST /api/v1/token-usage/delete/by-filter` |  | `TokenUsageQuery` | Authenticated |
| `generate_synthetic_token_usage` | `POST /api/v1/token-usage/synthetic` |  | `TokenUsageSyntheticRequest` | AdminOnly |

### Request history

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_request_history` | `POST /api/v1/request-history/enumerate` |  | `RequestHistoryQuery` | Authenticated |
| `get_request_history` | `GET /api/v1/request-history/{id}` | `id` |  | Authenticated |
| `get_request_history_summary` | `GET /api/v1/request-history/summary` |  |  | Authenticated |
| `delete_request_history` | `DELETE /api/v1/request-history/{id}` | `id` |  | TenantAdmin |
| `delete_request_histories` | `POST /api/v1/request-history/delete/multiple` |  | `DeleteMultipleRequest` | TenantAdmin |
| `delete_request_history_by_filter` | `POST /api/v1/request-history/delete/by-filter` |  | `RequestHistoryQuery` | TenantAdmin |

### Push devices

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `list_push_devices` | `POST /api/v1/push/devices/enumerate` |  | `EnumerationQuery` | Authenticated |
| `register_push_device` | `POST /api/v1/push/devices` |  | `PushDeviceRegisterRequest` | Authenticated |
| `update_push_device` | `PUT /api/v1/push/devices/{id}` | `id` | `PushDeviceUpdateRequest` | Authenticated |
| `delete_push_device` | `DELETE /api/v1/push/devices/{id}` | `id` |  | Authenticated |
| `test_push_device` | `POST /api/v1/push/devices/{id}/test` | `id` |  | Authenticated |

### Black box

| Command | Route | Fields | Body | Who |
|---|---|---|---|---|
| `blackbox.get` | `GET /api/v1/blackbox/{id}`; `GET /api/v1/missions/{id}/blackbox` for an id that starts with `msn_`; `GET /api/v1/voyages/{id}/blackbox` for an id that starts with `vyg_` | `id` or `data.entryId` or `data.missionId` or `data.voyageId` |  | Authenticated |
| `blackbox.brief` | `GET /api/v1/blackbox/{id}/brief`; `GET /api/v1/missions/{id}/blackbox/brief` for an id that starts with `msn_`; `GET /api/v1/voyages/{id}/blackbox/brief` for an id that starts with `vyg_` | `id` or `data.entryId` or `data.missionId` or `data.voyageId` |  | Authenticated |
| `blackbox.list` | `POST /api/v1/blackbox/enumerate` |  | `BlackBoxEnumerateRequest` | Authenticated |
| `list_mission_blackbox_entries` | `POST /api/v1/missions/{id}/blackbox/entries/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `get_voyage_blackbox_cascade` | `GET /api/v1/voyages/{id}/blackbox/cascade` | `id` |  | Authenticated |
| `search_blackbox` | `POST /api/v1/blackbox/search` |  | `BlackBoxSearchRequest` | Authenticated |
| `get_blackbox_bundle` | `POST /api/v1/blackbox/bundle` |  | `BlackBoxBundleRequest` | Authenticated |
| `read_blackbox_section` | `GET /api/v1/blackbox/{id}/sections/{section}` | `id`, `path.section` |  | Authenticated |
| `get_blackbox_timeline` | `POST /api/v1/blackbox/{id}/timeline/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `list_blackbox_objects` | `POST /api/v1/blackbox/{id}/objects/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `list_blackbox_notes` | `POST /api/v1/blackbox/{id}/notes/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `annotate_blackbox` | `POST /api/v1/blackbox/{id}/notes` | `id` | `BlackBoxNoteAddRequest` | Authenticated |
| `list_blackbox_nearby_successes` | `POST /api/v1/blackbox/{id}/nearby-successes/enumerate` | `id` | `EnumerationQuery` | Authenticated |
| `diff_blackbox_entries` | `GET /api/v1/blackbox/{id}/diff/{otherId}` | `id`, `path.otherId` |  | Authenticated |
| `reanalyze_blackbox` | `POST /api/v1/blackbox/{id}/reanalyze` | `id` |  | TenantAdmin |
| `run_blackbox_recovery` | `POST /api/v1/blackbox/{id}/recovery/{pathId}` | `id`, `path.pathId` | `BlackBoxRecoveryRunRequest` | Authenticated |
| `apply_blackbox_recommendation` | `POST /api/v1/blackbox/{id}/recommendations/{recommendationId}/apply` | `id`, `path.recommendationId` | `BlackBoxRecommendationApplyRequest` | Authenticated |
| `resolve_blackbox` | `POST /api/v1/blackbox/{id}/resolve` | `id` | `BlackBoxResolveRequest` | Authenticated |
| `pin_blackbox` | `POST /api/v1/blackbox/{id}/pin` | `id` |  | Authenticated |
| `unpin_blackbox` | `POST /api/v1/blackbox/{id}/unpin` | `id` |  | Authenticated |
| `delete_blackbox_entry` | `DELETE /api/v1/blackbox/{id}` | `id` |  | TenantAdmin |
| `delete_blackbox_entries` | `POST /api/v1/blackbox/delete` |  | `BlackBoxDeleteManyRequest` | TenantAdmin |
| `purge_blackbox` | `POST /api/v1/blackbox/purge` |  | `BlackBoxPurgeRequest` | AdminOnly |
| `run_blackbox_gc` | `POST /api/v1/blackbox/gc` |  | `BlackBoxGcRunRequest` | AdminOnly |
| `backfill_blackbox` | `POST /api/v1/blackbox/backfill` |  | `BlackBoxBackfillRequest` | AdminOnly |
| `export_blackbox_fixture` | `POST /api/v1/blackbox/{id}/export-fixture` | `id` | `BlackBoxFixtureExportRequest` | AdminOnly |
| `get_blackbox_retention` | `GET /api/v1/blackbox/retention` |  |  | TenantAdmin |
| `get_blackbox_storage` | `GET /api/v1/blackbox/storage` |  |  | AdminOnly |
| `migrate_blackbox_storage` | `POST /api/v1/blackbox/storage/migrate` |  | `BlackBoxStorageMigrationRequest` | AdminOnly |
| `get_blackbox_storage_migration` | `GET /api/v1/blackbox/storage/migrations/{id}` | `id` |  | AdminOnly |
| `get_blackbox_recovery_stats` | `POST /api/v1/blackbox/recovery-stats/enumerate` |  | `BlackBoxRecoveryStatsRequest` | Authenticated |
| `list_blackbox_fingerprints` | `POST /api/v1/blackbox/fingerprints/enumerate` |  | `BlackBoxFingerprintEnumerateRequest` | Authenticated |
| `get_blackbox_fingerprint_trend` | `GET /api/v1/blackbox/fingerprints/{fingerprint}/trend` | `id` |  | Authenticated |
| `list_blackbox_hotspots` | `POST /api/v1/blackbox/hotspots/enumerate` |  | `BlackBoxHotspotEnumerateRequest` | Authenticated |
| `list_blackbox_resilience_gaps` | `POST /api/v1/blackbox/resilience-gaps/enumerate` |  | `BlackBoxResilienceGapRequest` | Authenticated |

### Entity types of enumerate

| entityType | Also accepted | Route | Fields |
|---|---|---|---|
| `fleets` | `fleet` | `POST /api/v1/fleets/enumerate` |  |
| `vessels` | `vessel` | `POST /api/v1/vessels/enumerate` |  |
| `captains` | `captain` | `POST /api/v1/captains/enumerate` |  |
| `missions` | `mission` | `POST /api/v1/missions/enumerate` |  |
| `voyages` | `voyage` | `POST /api/v1/voyages/enumerate` |  |
| `docks` | `dock` | `POST /api/v1/docks/enumerate` |  |
| `events` | `event` | `POST /api/v1/events/enumerate` |  |
| `merge_queue` | `mergequeue`, `merge_entries` | `POST /api/v1/merge-queue/enumerate` |  |
| `objectives` | `objective` | `POST /api/v1/objectives/enumerate` |  |
| `jobs` | `job` | `POST /api/v1/jobs/enumerate` |  |
| `inbox` |  | `POST /api/v1/inbox/enumerate` |  |
| `model_endpoints` | `model_endpoint`, `endpoints` | `POST /api/v1/model-endpoints/enumerate` |  |
| `cli_permission_rules` |  | `POST /api/v1/cli-permissions/rules/enumerate` |  |
| `cli_permission_requests` |  | `POST /api/v1/cli-permissions/requests/enumerate` |  |
| `harbors` | `harbor` | `POST /api/v1/harbors/enumerate` |  |
| `vessel_health` | `health` | `POST /api/v1/vessel-health/enumerate` |  |
| `runtime_logins` | `runtime_login`, `logins` | `POST /api/v1/runtime-logins/enumerate` |  |
| `releases` | `release` | `POST /api/v1/releases/enumerate` |  |
| `deployments` | `deployment` | `POST /api/v1/deployments/enumerate` |  |
| `incidents` | `incident` | `POST /api/v1/incidents/enumerate` |  |
| `runbooks` | `runbook` | `POST /api/v1/runbooks/enumerate` |  |
| `runbook_executions` | `runbook_execution`, `runbookexecution` | `POST /api/v1/runbook-executions/enumerate` |  |
| `memories` | `memory` | `POST /api/v1/memories/enumerate` |  |
| `employees` | `employee` | `POST /api/v1/employees/enumerate` |  |
| `employee_revisions` | `employee_revision` | `POST /api/v1/employees/{id}/revisions/enumerate` | `id` |
| `executives` | `executive` | `POST /api/v1/executives/enumerate` |  |
| `conversations` | `conversation` | `POST /api/v1/conversations/enumerate` |  |
| `conversation_folders` | `conversation_folder` | `POST /api/v1/conversation-folders/enumerate` |  |
| `conversation_messages` | `conversation_message` | `POST /api/v1/conversations/{id}/messages/enumerate` | `id` |
| `conversation_tool_calls` | `conversation_tool_call` | `POST /api/v1/conversations/{id}/tool-calls/enumerate` | `id` |
| `proposals` | `proposal` | `POST /api/v1/conversations/{id}/proposals/enumerate` | `id` |
| `lineages` | `lineage` | `POST /api/v1/lineages/enumerate` |  |
| `consults` | `consult` | `POST /api/v1/consults/enumerate` |  |
| `messages` | `message` | `POST /api/v1/messages/enumerate` |  |
| `message_threads` | `message_thread` | `POST /api/v1/message-threads/enumerate` |  |
| `agent_tasks` | `agent_task` | `POST /api/v1/agent-tasks/enumerate` |  |
| `reports` | `report` | `POST /api/v1/reports/enumerate` |  |
| `notification_endpoints` | `notification_endpoint` | `POST /api/v1/notification-endpoints/enumerate` |  |
| `standing_orders` | `standing_order` | `POST /api/v1/standing-orders/enumerate` |  |
| `wakes` | `wake` | `POST /api/v1/wakes/enumerate` |  |
| `escalations` | `escalation` | `POST /api/v1/escalations/enumerate` |  |
| `disputes` | `dispute` | `POST /api/v1/disputes/enumerate` |  |
| `findings` | `finding` | `POST /api/v1/findings/enumerate` |  |
| `freezes` | `freeze` | `POST /api/v1/freezes/enumerate` |  |
| `guard_events` | `guard_event` | `POST /api/v1/guards/events/enumerate` |  |
| `budgets` | `budget` | `POST /api/v1/budgets/enumerate` |  |
| `team_connections` | `team_connection`, `connections` | `POST /api/v1/team-connections/enumerate` |  |
| `trials` | `trial` | `POST /api/v1/trials/enumerate` |  |
| `employee_templates` | `employee_template` | `POST /api/v1/employee-templates/enumerate` |  |
| `hire_requests` | `hire_request` | `POST /api/v1/hire-requests/enumerate` |  |
| `employee_template_library` |  | `POST /api/v1/employee-templates/library/enumerate` |  |
| `peers` | `peer` | `POST /api/v1/a2a/peers/enumerate` |  |
| `agent_audit` |  | `POST /api/v1/audit/agents/enumerate` |  |
| `prompt_templates` | `prompt_template`, `templates`, `template` | `POST /api/v1/prompt-templates/enumerate` |  |
| `pipelines` | `pipeline` | `POST /api/v1/pipelines/enumerate` |  |
| `playbooks` | `playbook` | `POST /api/v1/playbooks/enumerate` |  |
| `workflow_profiles` | `workflow_profile`, `workflowprofiles` | `POST /api/v1/workflow-profiles/enumerate` |  |
| `project_profiles` | `project_profile`, `projectprofiles` | `POST /api/v1/project-profiles/enumerate` |  |
| `skills` | `skill` | `POST /api/v1/skills/enumerate` |  |
| `check_runs` | `check_run`, `checkruns` | `POST /api/v1/check-runs/enumerate` |  |
| `vessel_import_batch` | `vessel_import_batches`, `import_batches` | `POST /api/v1/vessels/import/batches/enumerate` |  |
| `fleet_action` | `fleet_actions` | `POST /api/v1/fleet-actions/enumerate` |  |
| `fleet_action_run` | `fleet_action_runs` | `POST /api/v1/fleet-action-runs/enumerate` |  |
| `fleet_action_run_target` | `fleet_action_run_targets` | `POST /api/v1/fleet-action-runs/{id}/targets/enumerate` | `id` |
| `captain_selection_decision` | `captain_selection_decisions` | `POST /api/v1/missions/{id}/captain-selection/history/enumerate` | `id` |
| `captain_selection_candidate` | `captain_selection_candidates` | `POST /api/v1/captain-selection-decisions/{id}/candidates/enumerate` | `id` |
| `reveals` | `reveal` | `POST /api/v1/reveals/enumerate` |  |
| `secrets` | `secret` | `POST /api/v1/secrets/enumerate` |  |
| `secret_grants` | `secret_grant` | `POST /api/v1/secret-grants/enumerate` |  |
| `secret_uses` | `secret_use` | `POST /api/v1/secret-uses/enumerate` |  |
| `artifacts` | `artifact` | `POST /api/v1/artifacts/enumerate` |  |
| `scratch_workspaces` | `scratch_workspace` | `POST /api/v1/scratch-workspaces/enumerate` |  |
| `propagations` | `propagation` | `POST /api/v1/propagations/enumerate` |  |
| `outward_posts` | `outward_post` | `POST /api/v1/outward-posts/enumerate` |  |
| `registries` | `registry` | `POST /api/v1/registries/enumerate` |  |
| `publish_intents` | `publish_intent` | `POST /api/v1/publish-intents/enumerate` |  |
| `tool_servers` | `tool_server` | `POST /api/v1/tool-servers/enumerate` |  |
| `chat_connections` | `chat_connection` | `POST /api/v1/chat/connections/enumerate` |  |
| `chat_links` | `chat_link` | `POST /api/v1/chat/links/enumerate` |  |
| `chat_people` | `chat_person` | `POST /api/v1/chat/people/enumerate` |  |
| `chat_posts` | `chat_post` | `POST /api/v1/chat/posts/enumerate` |  |
| `triggers` | `trigger` | `POST /api/v1/triggers/enumerate` |  |
| `trigger_fires` | `trigger_fire` | `POST /api/v1/triggers/{id}/fires/enumerate` | `id` |
| `blackbox` | `black_box`, `blackbox_entries` | `POST /api/v1/blackbox/enumerate` |  |

### Routes with no command

| Route | Why |
|---|---|
| `POST /api/v1/employees/{id}/retire` | Same act as DELETE /api/v1/employees/{id}, which the command retire_employee sends |
| `POST /api/v1/authenticate` | Sign-in: a password stays off the socket, and a socket needs a credential to open |
| `POST /api/v1/onboarding` | Sign-in: it creates the first credential of a person and takes a password |
| `POST /api/v1/remote-employees/announcements` | A peer calls it with its peer credential, which opens no socket |
| `POST /api/v1/tenants/lookup` | Sign-in: it is asked before there is a credential |
| `PUT /api/v1/account/password` | Sign-in: a password stays off the socket |
| `POST /api/v1/account/elevate` | Sign-in: a password stays off the socket. A command carries the elevation |
| `DELETE /api/v1/account/session` | Sign-in: signing out ends the credential the socket is open with |
| `POST /api/v1/credentials/enroll` | Sign-in: it is asked before there is a credential |
| `POST /api/v1/users/verify-password` | Sign-in: a password stays off the socket |
| `POST /api/v1/artifacts` | Upload: it takes the bytes of a file |
| `GET /api/v1/artifacts/{id}/content` | Download: it returns the bytes of an artifact |
| `GET /api/v1/backup` | Download: it returns an archive. The command backup writes one on the Admiral's host |
| `POST /api/v1/restore` | Upload: it takes an archive. The command restore reads one on the Admiral's host |
| `GET /api/v1/blackbox/{id}/download` | Download: it returns an archive |
| `GET /api/v1/blackbox/{id}/objects/{name}` | Download: it returns the bytes of a stored object |
| `GET /api/v1/tenants/{id}/exports/{exportId}/download` | Download: it returns an archive |
| `GET /api/v1/insights/{view}/export` | Download: it returns a CSV file. The commands get_insights_attention to get_insights_cost read the same tables |
| `GET /api/v1/audit/agents/export` | Download: it returns a CSV file. The command list_agent_acts pages through the same rows |
| `POST /api/v1/chat/connections/{id}/teams` | Microsoft's delivery to a Teams bot: it takes no Armada credential, and the signed token of the call is the proof |
| `POST /api/v1/triggers/{id}/webhook` | A sender's delivery: it takes no credential, and its signature over the exact body is the proof |
| `GET /api/v1/status/health` | Health probe, for a caller with no credential |
| `GET /openapi.json` | The OpenAPI document |
| `GET /swagger` | The viewer of the OpenAPI document |
| `GET /a2a/{tenant}` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/.well-known/jwks.json` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/.well-known/agent-card.json` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}/message:send` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}/message:stream` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/tasks` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/tasks/{id}` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}/tasks/{id}:cancel` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}/tasks/{id}:subscribe` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `POST /a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs/{configId}` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `DELETE /a2a/{tenant}/{handle}/tasks/{id}/pushNotificationConfigs/{configId}` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |
| `GET /a2a/{tenant}/{handle}/extendedAgentCard` | A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON) |

<!-- END GENERATED: commands -->

---

## Pagination

All `list_*` actions and the `enumerate` action support an optional `query` object (field names case-insensitive) for pagination and filtering. The fields below are common to most; the route of the command lists its own in [REST_API.md](REST_API.md).

### EnumerationQuery

| Field | Type | Default | Description |
|---|---|---|---|
| `maxResults` | int | 10 | Most results in the page (min 1, max 1000; out-of-range values are clamped) |
| `skip` | int | 0 | Records to pass over from the start. Not with `continuationToken` |
| `continuationToken` | string | null | `continuationToken` of the last reply, to read the next page with the same filter and order |
| `order` | string | `"CreatedDescending"` | Sort order: `"CreatedAscending"` or `"CreatedDescending"` |
| `createdAfter` | string | null | Filter: only records created after this ISO 8601 datetime |
| `createdBefore` | string | null | Filter: only records created before this ISO 8601 datetime |
| `status` | string | null | Filter by status string (e.g., `"InProgress"`, `"Pending"`) |
| `fleetId` | string | null | Filter by fleet ID |
| `vesselId` | string | null | Filter by vessel ID |
| `captainId` | string | null | Filter by captain ID |
| `voyageId` | string | null | Filter by voyage ID |
| `missionId` | string | null | Filter by mission ID |
| `eventType` | string | null | Filter events by type |

### Enumeration Response Format

All `list_*` actions return a paginated response:

```json
{
  "type": "command.result",
  "action": "list_missions",
  "data": {
    "success": true,
    "maxResults": 100,
    "skip": 0,
    "continuationToken": "eyJ2IjoxLCJsIjoi...",
    "totalRecords": 245,
    "objects": [ "..." ],
    "totalMs": 2.45
  }
}
```

| Field | Type | Description |
|---|---|---|
| `success` | bool | Whether the query succeeded |
| `maxResults` | int | Most results in a page, as used |
| `skip` | int | Records passed over, or null when a token was followed |
| `continuationToken` | string | Reads the next page, or null on the last one |
| `totalRecords` | int | Total matching records |
| `objects` | array | Array of result objects |
| `totalMs` | float | Query execution time in milliseconds |

---

## Mission Status Transitions

`transition_mission_status` accepts only the transitions below (the same `MissionStateMachine` rules as
`PUT /api/v1/missions/{id}/status` and the MCP `transition_mission_status` tool); any other target, including any
transition out of `Complete`, `Failed`, or `Cancelled`, is rejected.

| From | Allowed To |
|---|---|
| `Pending` | `Assigned`, `Blocked`, `Cancelled` |
| `Blocked` | `Pending`, `Cancelled` |
| `Assigned` | `InProgress`, `Cancelled` |
| `InProgress` | `WorkProduced`, `Testing`, `Review`, `Complete`, `Failed`, `Cancelled` |
| `Verifying` | `InProgress`, `WorkProduced`, `Complete`, `Failed`, `Cancelled` |
| `WaitingForApproval`, `AwaitingAnswer`, `AwaitingAmendment` | `Cancelled` |
| `WorkProduced` | `PullRequestOpen`, `Complete`, `LandingFailed`, `Cancelled` |
| `PullRequestOpen` | `Complete`, `LandingFailed`, `Cancelled` |
| `Testing` | `Review`, `InProgress`, `Complete`, `Failed` |
| `Review` | `Complete`, `InProgress`, `Failed` |
| `LandingFailed` | `WorkProduced`, `Complete`, `Failed`, `Cancelled` |

An invalid transition or an unknown status name returns `command.error` with `code` `BadRequest`, as the route does.

---

## Error Handling

A command error carries the same codes as REST; [ERRORS.md](ERRORS.md) lists them.

### Command Errors

When a command fails, the server returns a `command.error` message. `code` is the category, the same words REST uses in
`Error`; `data.code` names the refusal where there is one, as in REST's `Data.Code`. Branch on these, never on the English
`error` text (which is not stable).

```json
{
  "type": "command.error",
  "action": "create_fleet",
  "requestId": "r-18",
  "statusCode": 409,
  "error": "A fleet named 'core' already exists.",
  "code": "Conflict",
  "data": { "code": "DuplicateEntity", "entityType": "fleet", "field": "name" }
}
```

| Field | Type | Description |
|---|---|---|
| `type` | string | Always `"command.error"` |
| `action` | string \| null | The command that failed, or null when it could not be read |
| `requestId` | string | The command's request id, when it had one |
| `statusCode` | int | HTTP status of the route; absent when no route was called |
| `error` | string | Human-readable message (not stable; do not parse) |
| `code` | string | One of the codes below |
| `data` | object | The route's `Data`; for a removed action `code`, `kind`, `name`, `replacement`, `removedIn` and `link` |

| `code` | Meaning |
|---|---|
| `UnknownAction` | There is no such command |
| `Removed` | The command or its route left in a major release; `data.replacement` names what to use instead |
| `InvalidArgument` | The message does not fill the route: a path value is missing, or a field has the wrong type. No route was called |
| `BadRequest` | The route refused a value |
| `NotAuthorized` | The socket's credential is no longer valid |
| `Forbidden` | The caller may not do this |
| `NotFound` | The entity does not exist, or the caller cannot see it |
| `Conflict` | The entity's state does not allow the act, or a unique value is taken |
| `UnprocessableEntity` | The request is well formed and cannot be carried out |
| `SlowDown` | Too many requests |
| `RequestTimeout`, `GatewayTimeout` | It took too long |
| `NotImplemented`, `ServiceUnavailable` | The operation, or a service it needs, is not available here |
| `Unavailable` | The command channel cannot run the command, for example `backup` on PostgreSQL |
| `InternalError` | The command failed unexpectedly |

New codes may be added in minor releases; treat an unrecognized code like `InternalError`. The .NET client reads this
reply with `Armada.Client.Socket.CommandErrorMessage.From(message)` (`ErrorCode` is the typed value), and
`ArmadaSocket.CommandAsync` raises it as an `ArmadaApiException`.

### Unknown Actions

Sending an unrecognized `action` value returns:

```json
{
  "type": "command.error",
  "action": "bad_action",
  "error": "Unknown action: bad_action",
  "code": "UnknownAction"
}
```

### Unknown Routes

Sending a message to a route other than `subscribe` or `command` returns:

```json
{
  "type": "error",
  "message": "Unknown route: bad_route. Send a message with route 'subscribe' or 'command'"
}
```

### No Route Specified

If a message is sent without a route, or is not valid JSON:

```json
{
  "type": "error",
  "message": "Unknown route: null. Send a message with route 'subscribe' or 'command'"
}
```

---

## Data Types

### Models

The tables below list the commonly used fields. Entity payloads carry every public property of the model, camelCased
(the same models as the REST API; see [REST_API.md](REST_API.md#data-types)), and clients must ignore fields they do not
recognize.

#### ArmadaStatus

| Field | Type | Description |
|---|---|---|
| `totalCaptains` | int | Total registered captains |
| `idleCaptains` | int | Captains in Idle state |
| `workingCaptains` | int | Captains in Working state |
| `stalledCaptains` | int | Captains in Stalled state |
| `activeVoyages` | int | Number of active (Open or InProgress) voyages; page them with `list_voyage_progress` |
| `inProgressVoyages` | int | Number of InProgress voyages |
| `openVoyages` | int | Number of Open voyages |
| `memoryPressureDeferrals` | int | Cumulative dispatch attempts deferred because the host was under memory pressure |
| `missionsByStatus` | object | Map of status string to count (e.g., `{"Pending": 3, "InProgress": 2}`) |
| `recentEvents` | array | The last 10 events, newest first ([ArmadaEvent](#armadaevent)) |
| `remoteTunnel` | [RemoteTunnelStatus](#remotetunnelstatus) | Current outbound remote tunnel status |
| `timestampUtc` | string | ISO 8601 UTC timestamp of the snapshot |

#### RemoteTunnelStatus

| Field | Type | Description |
|---|---|---|
| `enabled` | bool | Whether the remote tunnel feature is enabled |
| `state` | string | Tunnel state (`Disabled`, `Disconnected`, `Connecting`, `Connected`, `Error`, `Stopping`) |
| `tunnelUrl` | string \| null | Configured or normalized websocket endpoint |
| `instanceId` | string \| null | Stable instance identifier advertised during handshake |
| `lastConnectAttemptUtc` | string \| null | Last connection attempt timestamp |
| `connectedUtc` | string \| null | Last successful connection timestamp |
| `lastHeartbeatUtc` | string \| null | Last heartbeat or inbound tunnel activity timestamp |
| `lastDisconnectUtc` | string \| null | Last disconnect timestamp |
| `lastError` | string \| null | Last recorded tunnel error (not stable; do not parse) |
| `lastErrorCode` | string \| null | Machine-readable code for `lastError`, or null when there is no error |
| `reconnectAttempts` | int | Consecutive reconnect attempts since the last successful connection |
| `latencyMs` | int \| null | Last successful ping/pong latency in milliseconds |
| `capabilityManifest` | object | Current handshake capability manifest |

#### VoyageProgress

| Field | Type | Description |
|---|---|---|
| `voyage` | object | [Voyage](#voyage) object |
| `totalMissions` | int | Total missions in this voyage |
| `completedMissions` | int | Missions with status Complete |
| `failedMissions` | int | Missions with status Failed |
| `inProgressMissions` | int | Missions currently in progress |
| `missionCountsByStatus` | object | Count per mission status (only statuses with missions) |
| `vesselId` | string | Vessel of the earliest mission, or null |
| `vesselCount` | int | Distinct vessels the missions target |

#### Voyage

| Field | Type | Description |
|---|---|---|
| `id` | string | Voyage ID (prefix `vyg_`) |
| `title` | string | Voyage title |
| `description` | string \| null | Voyage description |
| `status` | string | [VoyageStatusEnum](#voyagestatusenum) value |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `completedUtc` | string \| null | ISO 8601 completion timestamp |
| `lastUpdateUtc` | string | ISO 8601 last update timestamp |
| `autoMergePullRequests` | bool \| null | Override the global auto-merge setting for pull requests opened by the `PullRequest` landing mode |
| `landingMode` | string \| null | [LandingModeEnum](#landingmodeenum) - per-voyage landing policy override |
| `sourceConversationId` | string \| null | Conversation that dispatched the voyage |
| `sourceMessageId` | string \| null | Conversation message the voyage was dispatched from |

#### Vessel

| Field | Type | Description |
|---|---|---|
| `id` | string | Vessel ID (prefix `vsl_`) |
| `fleetId` | string \| null | Parent fleet ID |
| `name` | string | Vessel name |
| `repoUrl` | string \| null | Remote repository URL |
| `localPath` | string \| null | Local path to the bare repository clone |
| `workingDirectory` | string \| null | Local working directory for merge on completion |
| `defaultBranch` | string | Default branch name (default `"main"`) |
| `projectContext` | string \| null | Project context describing architecture, key files, and dependencies |
| `styleGuide` | string \| null | Style guide describing naming conventions, patterns, and library preferences |
| `landingMode` | string \| null | [LandingModeEnum](#landingmodeenum) - per-vessel landing policy override |
| `branchCleanupPolicy` | string \| null | [BranchCleanupPolicyEnum](#branchcleanuppolicyenum) - per-vessel branch cleanup override |
| `active` | bool | Whether the vessel is active |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `lastUpdateUtc` | string | ISO 8601 last update timestamp |

#### Mission

| Field | Type | Description |
|---|---|---|
| `id` | string | Mission ID (prefix `msn_`) |
| `voyageId` | string \| null | Parent voyage ID |
| `vesselId` | string \| null | Target vessel ID |
| `captainId` | string \| null | Assigned captain ID |
| `title` | string | Mission title |
| `description` | string \| null | Mission description |
| `status` | string | [MissionStatusEnum](#missionstatusenum) value |
| `priority` | int | Priority (lower = higher priority, default 100) |
| `parentMissionId` | string \| null | Parent mission ID for sub-tasks |
| `branchName` | string \| null | Git branch created for this mission |
| `dockId` | string \| null | Assigned dock ID for this mission's worktree |
| `processId` | int \| null | OS process ID for the agent working this mission |
| `prUrl` | string \| null | Pull request URL |
| `commitHash` | string \| null | Git commit hash (HEAD) captured at mission completion |
| `diffSnapshot` | string \| null | Saved git diff snapshot captured at mission completion |
| `employeeName`, `employeeId` | string \| null | Employee that does this mission (for example `Software Engineer`), and its id (`emp_`) |
| `duty` | string \| null | Duty of the work; null for the duty the employee name stands for |
| `lineageId` | string \| null | Lineage the mission belongs to (`lin_`) |
| `failureReason` | string \| null | Human-readable failure detail (not stable; do not parse) |
| `requiresReview` | bool | Whether the mission stops at a review gate |
| `failureKind` | string \| null | Structured failure classification (`MissionFailureKindEnum`: `Compile`, `TestFail`, `Timeout`, `LandingConflict`, `Crash`, `NoOp`, `Boundary`, `ScopeViolation`, `JudgeRejected`, `Infra`, `Unknown`, `ReviewDenied`, `DependencyFailed`, `MaxRuntimeExceeded`, `StallRecoveryExhausted`, `OperatorAction`, `InvalidOutput`, `Blocked`, `ParentFailed`). Branch on this, not on `failureReason` |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `startedUtc` | string \| null | ISO 8601 start timestamp |
| `completedUtc` | string \| null | ISO 8601 completion timestamp |
| `lastUpdateUtc` | string | ISO 8601 last update timestamp |

The REST API adds a computed `AssignmentBlocker` (why a `Pending` mission is still waiting for a captain) when one
mission or a voyage's missions are read; WebSocket commands and events do not compute it, so the field is absent here.

#### Captain

| Field | Type | Description |
|---|---|---|
| `id` | string | Captain ID (prefix `cpt_`) |
| `name` | string | Display name |
| `runtime` | string | [AgentRuntimeEnum](#agentruntimeenum) value |
| `model` | string \| null | Model override |
| `state` | string | [CaptainStateEnum](#captainstateenum) value |
| `activeMissionCount` | int | Missions it runs now |
| `activeMissionIds` | array | Their ids |
| `currentSessionId` | string \| null | Session that holds the captain alone, such as an analysis |
| `maxConcurrency` | int | Most missions at once |
| `loginId` | string \| null | Runtime login (`rlg_`) it runs as; null is the login of the host |
| `processId` | int \| null | OS process ID |
| `recoveryAttempts` | int | Number of recovery attempts |
| `lastHeartbeatUtc` | string \| null | ISO 8601 last heartbeat timestamp |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `lastUpdateUtc` | string | ISO 8601 last update timestamp |

#### ArmadaEvent

| Field | Type | Description |
|---|---|---|
| `id` | string | Event ID (prefix `evt_`) |
| `eventType` | string | Event type string (for example `mission.status_changed`) |
| `entityType` | string \| null | Related entity type |
| `entityId` | string \| null | Related entity ID |
| `captainId` | string \| null | Related captain |
| `missionId` | string \| null | Related mission |
| `vesselId` | string \| null | Related vessel |
| `voyageId` | string \| null | Related voyage |
| `message` | string | Human-readable description (not stable; do not parse) |
| `payload` | string \| null | JSON payload string (for `mission.status_changed`: `{"Status": ..., "PreviousStatus": ...}`) |
| `createdUtc` | string | ISO 8601 creation timestamp |

#### Dock

| Field | Type | Description |
|---|---|---|
| `id` | string | Dock ID (prefix `dck_`) |
| `vesselId` | string | Parent vessel ID |
| `captainId` | string \| null | Assigned captain ID |
| `worktreePath` | string \| null | Filesystem path to the worktree |
| `branchName` | string \| null | Current branch name |
| `active` | bool | Whether the dock is active and usable |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `lastUpdateUtc` | string | ISO 8601 last update timestamp |

#### MergeEntry

| Field | Type | Description |
|---|---|---|
| `id` | string | Merge entry ID (prefix `mrg_`) |
| `vesselId` | string | Target vessel ID |
| `missionId` | string \| null | Associated mission ID |
| `branchName` | string | Branch to merge |
| `targetBranch` | string | Branch to merge into (default `main`) |
| `status` | string | [MergeStatusEnum](#mergestatusenum) value |
| `priority` | int | Queue priority (default 0) |
| `testCommand` | string \| null | Test command run before landing |
| `testExitCode` | int \| null | Exit code of the test command |
| `createdUtc` | string | ISO 8601 creation timestamp |
| `completedUtc` | string \| null | ISO 8601 completion timestamp |

---

### Enumerations

#### MissionStatusEnum

| Value | Description |
|---|---|
| `Pending` | Not yet assigned to a captain |
| `Assigned` | Assigned to a captain, not yet started |
| `InProgress` | Captain actively working |
| `WorkProduced` | Agent exited successfully; work ready for landing |
| `PullRequestOpen` | Pull request created, awaiting merge confirmation |
| `Testing` | Work complete, under automated testing |
| `Verifying` | The agent exited; the stage checks are queued or running |
| `Review` | Awaiting human review |
| `Blocked` | Held because a stage it depends on failed, or after its time budget; it waits until that is resolved |
| `WaitingForApproval` | Stopped on an unanswered command prompt or proposal with its work kept; the answer returns it to `Pending` |
| `AwaitingAnswer` | The run ended and waits for the answer to an escalation, which starts it again |
| `AwaitingAmendment` | The run ended and waits for an amended plan, or its refusal, which starts it again |
| `Complete` | Successfully completed (code landed) |
| `Failed` | Mission failed |
| `LandingFailed` | Landing (merge/PR) failed; may be retried |
| `Cancelled` | Mission was cancelled |

#### LandingModeEnum

| Value | Description |
|---|---|
| `LocalMerge` | Merge the branch into the default branch in the vessel's working directory; nothing is pushed |
| `MergeAndPush` | Integrate and verify in the mission dock, then push the exact verified commit to the remote target branch (the default); a dirty developer checkout is left untouched |
| `PullRequest` | Create a pull request and poll for merge confirmation |
| `MergeQueue` | Enqueue the branch into Armada's merge queue |
| `None` | No automated landing: the mission stops at `WorkProduced` with its work on the branch |

#### BranchCleanupPolicyEnum

| Value | Description |
|---|---|
| `LocalOnly` | Delete the local branch after landing |
| `LocalAndRemote` | Delete both local and remote branches after landing |
| `None` | Do not delete branches after landing |

#### VoyageStatusEnum

| Value | Description |
|---|---|
| `Building` | Being created; none of its missions starts until it is `Open` |
| `Open` | Created, no mission has started |
| `InProgress` | Has active missions in progress |
| `Complete` | All missions completed |
| `Failed` | Reached a terminal state with one or more failed missions |
| `Cancelled` | Voyage was cancelled |

#### CaptainStateEnum

| Value | Description |
|---|---|
| `Idle` | Available for assignment |
| `Working` | Actively working on a mission |
| `Stalled` | Process appears stalled (no heartbeat) |
| `Stopping` | In process of stopping |
| `Quarantined` | Excluded from dispatch until its quarantine expires (usage-limit or auth failure, or crash loop) |
| `Analyzing` | Reserved for a one-off analysis job (for example fleet categorization of imported repositories) |

#### AgentRuntimeEnum

| Value | Description |
|---|---|
| `ClaudeCode` | Anthropic Claude Code CLI |
| `Codex` | OpenAI Codex CLI |
| `Gemini` | Google Gemini CLI |
| `Antigravity` | Google Antigravity CLI |
| `Cursor` | Cursor agent CLI |
| `Mux` | Mux CLI |
| `OpenCode` | OpenCode CLI |
| `Pi` | pi coding agent CLI |
| `ApiEndpoint` | In-process tool-calling loop driven by a configured model endpoint |
| `Custom` | Custom agent runtime |

#### MergeStatusEnum

| Value | Description |
|---|---|
| `Queued` | Waiting in the queue |
| `Testing` | Merged into the integration branch; tests running |
| `Passed` | Tests passed; ready to land |
| `Failed` | Tests or merge failed |
| `Landed` | Merged into the target branch |
| `Cancelled` | Removed from the queue (manually or due to a conflict) |

#### EnumerationOrderEnum

| Value | Description |
|---|---|
| `CreatedAscending` | Sort by creation time, oldest first |
| `CreatedDescending` | Sort by creation time, newest first |

---

## Client Examples

Every example authenticates with a token (see [Authentication](#authentication)); `ARMADA_TOKEN` stands for a bearer
credential token or a session token from `POST /api/v1/authenticate`. A command may do what its caller
may do over REST.

### JavaScript

```javascript
const token = process.env.ARMADA_TOKEN; // in a browser, the session token from login
const ws = new WebSocket("ws://localhost:7890/ws?token=" + encodeURIComponent(token));

ws.onopen = () => {
  // Get a baseline snapshot, then send commands
  ws.send(JSON.stringify({ Route: "subscribe" }));
  sendCommands();
};

ws.onmessage = (event) => {
  const msg = JSON.parse(event.data);

  switch (msg.type) {
    case "status.snapshot":
      console.log("Initial status:", msg.data);
      break;
    case "mission.changed":
      console.log(`Mission ${msg.data.id}: ${msg.data.status}`);
      break;
    case "captain.changed":
      console.log(`Captain ${msg.data.id}: ${msg.data.state}`);
      break;
    case "command.result":
      console.log(`Command '${msg.action}' result:`, msg.data);
      break;
    case "command.error":
      console.error(`Command '${msg.action}' error:`, msg.error);
      break;
  }
};

function sendCommands() {
  // List fleets with pagination
  ws.send(JSON.stringify({
    Route: "command",
    action: "list_fleets",
    query: { maxResults: 25 }
  }));

  // Get a specific fleet
  ws.send(JSON.stringify({
    Route: "command",
    action: "get_fleet",
    id: "flt_abc123def456ghi789jk"
  }));

  // Create a new voyage with missions
  ws.send(JSON.stringify({
    Route: "command",
    action: "create_voyage",
    data: {
      Title: "Feature batch 1",
      VesselId: "vsl_abc123def456ghi789jk",
      Missions: [
        { Title: "Add login page", Description: "Create the login form" },
        { Title: "Add signup page", Description: "Create the signup form" }
      ]
    }
  }));

  // Transition a mission status
  ws.send(JSON.stringify({
    Route: "command",
    action: "transition_mission_status",
    id: "msn_abc123def456ghi789jk",
    status: "Complete"
  }));

  // Update a captain
  ws.send(JSON.stringify({
    Route: "command",
    action: "update_captain",
    id: "cpt_abc123def456ghi789jk",
    data: { Name: "captain-primary" }
  }));

  // Delete a vessel
  ws.send(JSON.stringify({
    Route: "command",
    action: "delete_vessel",
    id: "vsl_abc123def456ghi789jk"
  }));

  // Stop a specific captain
  ws.send(JSON.stringify({
    Route: "command",
    action: "stop_captain",
    captainId: "cpt_abc123def456ghi789jk"
  }));
}
```

### C# / .NET

With the `Armada.Client` package:

```csharp
ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions("http://localhost:7890", () => token));
socket.ContractMismatch += (sender, mismatch) => Console.Error.WriteLine(mismatch.Message);
socket.Start();

// Once socket.IsConnected (ConnectionChanged tells when):
Mission? mission = await socket.CommandAsync<Mission>("get_mission", new ArmadaSocketCommand("msn_abc123"));
EnumerationResult<Fleet>? fleets = await socket.CommandAsync<EnumerationResult<Fleet>>(
    "list_fleets", new ArmadaSocketCommand { Query = new { MaxResults = 25 } });
```

Without it:

```csharp
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

string token = Environment.GetEnvironmentVariable("ARMADA_TOKEN") ?? "";
ClientWebSocket ws = new ClientWebSocket();
ws.Options.SetRequestHeader("Authorization", "Bearer " + token);
await ws.ConnectAsync(new Uri("ws://localhost:7890/ws"), CancellationToken.None);

// Subscribe to broadcasts
string subscribe = JsonSerializer.Serialize(new { Route = "subscribe" });
byte[] subscribeBytes = Encoding.UTF8.GetBytes(subscribe);
await ws.SendAsync(subscribeBytes, WebSocketMessageType.Text, true, CancellationToken.None);

// Send a command: list missions filtered by voyage
string listMissions = JsonSerializer.Serialize(new
{
    Route = "command",
    action = "list_missions",
    query = new
    {
        maxResults = 50,
        voyageId = "vyg_abc123def456ghi789jk",
        status = "InProgress"
    }
});
byte[] listBytes = Encoding.UTF8.GetBytes(listMissions);
await ws.SendAsync(listBytes, WebSocketMessageType.Text, true, CancellationToken.None);

// Send a command: create a fleet
string createFleet = JsonSerializer.Serialize(new
{
    Route = "command",
    action = "create_fleet",
    data = new { Name = "my-fleet" }
});
byte[] createBytes = Encoding.UTF8.GetBytes(createFleet);
await ws.SendAsync(createBytes, WebSocketMessageType.Text, true, CancellationToken.None);

// Send a command: transition mission status
string transitionMission = JsonSerializer.Serialize(new
{
    Route = "command",
    action = "transition_mission_status",
    id = "msn_abc123def456ghi789jk",
    status = "Complete"
});
byte[] transitionBytes = Encoding.UTF8.GetBytes(transitionMission);
await ws.SendAsync(transitionBytes, WebSocketMessageType.Text, true, CancellationToken.None);

// Receive messages
byte[] buffer = new byte[8192];
while (ws.State == WebSocketState.Open)
{
    // A message is often longer than the buffer: read until its end.
    using MemoryStream message = new MemoryStream();
    WebSocketReceiveResult result;
    do
    {
        result = await ws.ReceiveAsync(buffer, CancellationToken.None);
        message.Write(buffer, 0, result.Count);
    }
    while (!result.EndOfMessage);
    if (result.MessageType == WebSocketMessageType.Close) break;

    string json = Encoding.UTF8.GetString(message.ToArray());
    JsonDocument doc = JsonDocument.Parse(json);
    string type = doc.RootElement.GetProperty("type").GetString() ?? "";

    switch (type)
    {
        case "status.snapshot":
            Console.WriteLine($"Status snapshot received");
            break;
        case "mission.changed":
            string missionId = doc.RootElement.GetProperty("data").GetProperty("id").GetString() ?? "";
            string missionStatus = doc.RootElement.GetProperty("data").GetProperty("status").GetString() ?? "";
            Console.WriteLine($"Mission {missionId}: {missionStatus}");
            break;
        case "captain.changed":
            string captainId = doc.RootElement.GetProperty("data").GetProperty("id").GetString() ?? "";
            string state = doc.RootElement.GetProperty("data").GetProperty("state").GetString() ?? "";
            Console.WriteLine($"Captain {captainId}: {state}");
            break;
        case "command.result":
            string action = doc.RootElement.GetProperty("action").GetString() ?? "";
            Console.WriteLine($"Command '{action}' succeeded");
            break;
        case "command.error":
            string error = doc.RootElement.GetProperty("error").GetString() ?? "";
            Console.WriteLine($"Command error: {error}");
            break;
    }
}
```

### Python

```python
import asyncio
import json
import os
import urllib.parse
import websockets

async def main():
    token = urllib.parse.quote(os.environ["ARMADA_TOKEN"], safe="")
    async with websockets.connect("ws://localhost:7890/ws?token=" + token) as ws:
        # Subscribe to broadcasts
        await ws.send(json.dumps({"Route": "subscribe"}))

        # List fleets with pagination
        await ws.send(json.dumps({
            "Route": "command",
            "action": "list_fleets",
            "query": {"maxResults": 25}
        }))

        # Get a specific voyage
        await ws.send(json.dumps({
            "Route": "command",
            "action": "get_voyage",
            "id": "vyg_abc123def456ghi789jk"
        }))

        # Create a mission
        await ws.send(json.dumps({
            "Route": "command",
            "action": "create_mission",
            "data": {
                "Title": "Implement feature X",
                "Description": "Add feature X to the system",
                "VesselId": "vsl_abc123def456ghi789jk",
                "VoyageId": "vyg_abc123def456ghi789jk"
            }
        }))

        # Transition mission status
        await ws.send(json.dumps({
            "Route": "command",
            "action": "transition_mission_status",
            "id": "msn_abc123def456ghi789jk",
            "status": "Review"
        }))

        # Update a captain
        await ws.send(json.dumps({
            "Route": "command",
            "action": "update_captain",
            "id": "cpt_abc123def456ghi789jk",
            "data": {"Name": "captain-primary"}
        }))

        # Delete a fleet
        await ws.send(json.dumps({
            "Route": "command",
            "action": "delete_fleet",
            "id": "flt_abc123def456ghi789jk"
        }))

        # Receive events
        async for message in ws:
            event = json.loads(message)
            event_type = event.get("type")

            if event_type == "status.snapshot":
                print(f"Status: {event['data']}")
            elif event_type == "mission.changed":
                print(f"Mission {event['data']['id']}: {event['data']['status']}")
            elif event_type == "captain.changed":
                print(f"Captain {event['data']['id']}: {event['data']['state']}")
            elif event_type == "command.result":
                print(f"Command '{event['action']}' result: {event['data']}")
            elif event_type == "command.error":
                print(f"Command error: {event.get('error')}")

asyncio.run(main())
```

### usage.snapshot

A committed account observation emits `usage.snapshot` with `tenantId`,
`snapshotId`, `hostId`, `runtime`, `provider`, `captainIds`, `capturedUtc` and
`status`. The hub routes it only to authorized subscribers in the owning tenant.
Account credentials, raw excerpts and full provider responses are excluded.
Clients should invalidate and refetch usage queries, coalesce bursts, and refetch
after reconnect; events are notifications rather than an append-only data feed.
Historical observations remain available from the paged REST queries.


Usage snapshot events are invalidations, not quota deltas. A representative payload
inside the existing event envelope is:

```json
{"tenantId":"ten_example","snapshotId":"usg_example","hostId":"hbr_example","runtime":"ClaudeCode","provider":"anthropic","captainIds":["cpt_example"],"capturedUtc":"2026-11-01T13:00:00Z","status":"Ok"}
```

No AccountKey, windows, RawExcerpt, credential material or provider body is sent.
An event can represent Failed, AuthMissing or Unsupported; refetch the sanitized
REST view to distinguish these from a fresh successful observation. Repeated or
out-of-order notifications do not create duplicate chart points. On reconnect,
refetch current filters because the event channel does not replay every missed
observation. Tenant filtering happens on the server before delivery, including
for administrator and captain-session connections. No usage WebSocket command is
added; capture uses the authorized REST/MCP operation.
