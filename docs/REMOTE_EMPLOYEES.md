# Peers, remote employees and employees as MCP tools

Added in 2.0.0 (AG-4.12 to AG-4.15, AG-4.20). Armada works with agents outside it in three ways:

- A **peer** is another agent system that may send tasks to this Admiral's exposed employees over A2A.
- A **remote employee** is an agent outside Armada hired as an employee. Armada sends it work over A2A or MCP.
- An **employee tool** offers one of your employees as a tool on the Admiral's MCP server, so your own Claude Code or
  Codex session can ask it a question.

Exposing an employee over A2A (its Agent Card, `/employees/{id}/exposure`) is described with the A2A server.

## Peers

A peer has a name, a scope and rates. Its scope names the employees it may address, by ID or name, and the duties it
may ask for. A peer whose scope is empty reaches no one. Its rates default to 60 tasks an hour, 5 at once and 500 a day.

```
armada a2a peer add partner --duty Judge --per-hour 20
armada a2a peer list
armada a2a peer remove apr_...
```

Registering a peer prints its credential (`armada_peer_` prefix) once. Armada keeps it in the vault as a `PeerCredential`
secret named `a2a-peer.<peer id>` (the peer's `SecretId`), encrypted, with the hash it is found by. The peer sends it as
its bearer token. Setting a new value on that secret rotates the credential; removing the peer deletes the secret.

- **Registering a peer, and changing one (which may widen it), are a person's acts.** A run, a mission, an employee's
  credential and MCP tools cannot do them. Removing a peer is the tool `remove_peer`, for a tenant admin's session.
- A peer is a principal in the audit trail: every task it sends, and every refusal, is an agent act with its `PeerId`.
- A peer's task opens a lineage whose root kind is `Peer`. The hop a peer declares is added to, and never trusted below
  1. A task from a peer that answers a task Armada sent (by its context id or a reference task id) joins the lineage of
  the task Armada sent instead.
- A refusal is `Forbidden` (outside the scope, or the peer is suspended) or `SlowDown` (a rate is used up), with the
  seconds to wait.

Routes: `POST /api/v1/a2a/peers`, `POST /api/v1/a2a/peers/enumerate`, `GET`, `PUT` and `DELETE /api/v1/a2a/peers/{id}`.
WebSocket: `register_peer`, `get_peer`, `update_peer`, `remove_peer`, list type `peers`. Event: `peer.changed`.

## Remote employees

```
armada remote add https://agent.example.com --duty Judge --manager "Review lead" --credential-secret sec_...
armada remote refresh "Outside Reviewer"
armada remote accept "Outside Reviewer"
```

A remote employee is an employee with runtime kind `Remote`, a protocol (`A2A` or `Mcp`), an endpoint, the Agent Card
Armada uses, and a credential: the ID of a secret in the vault that Armada sends to that agent as its bearer token.

- **The card** is fetched from `/.well-known/agent-card.json` under the tenant's outbound address policy (see
  docs/VAULT.md): public addresses, and the private networks a tenant admin allowed with `PUT /api/v1/outbound/allowed-networks`. A signed card is checked; a signature that does not
  verify is refused. The card is fetched again every `RemoteEmployees.CardRefreshMinutes`.
- **A changed card** is not used. It is kept aside, the employee is `CardChanged` and takes no work, and
  `GET /api/v1/remote-employees/{id}` shows the change as a list of lines. Accepting it is a person's act:
  `armada remote accept`, or `POST /api/v1/remote-employees/{id}/accept-card`.
- **Wakes** are not for remote employees: a standing order or a trigger aimed at one is refused with
  `RemoteNotWakeable`. Aim it at the employee the remote one reports to, which can assign it work.
- **Work** is a stage, an assignment (a Question or an Objective) or a consult. Armada sends it as an A2A message,
  follows it by stream when the card says the agent streams and otherwise polls the task, and cancels it at the agent
  when it runs over `RemoteEmployees.TaskTimeoutSeconds` or when the task or its stage is cancelled in Armada. Over MCP, it calls the named tool with `text`, `duty` and
  `taskId`.
- **What comes back** is wrapped as untrusted content (source `remote employee`). For a duty with an output contract
  (Plan, Specify, Judge and the others), the agent's data part must meet the contract and is stored as the stage's
  submission. A duty with no contract takes the agent's report as the stage's output.
- **Sending work needs ConsultOutside** for that remote employee, granted to the employee that sends it. A person may
  send it work without it.
- **Hiring** goes through the hiring service, like any hire: its manager must keep within the Span guard and the
  remote employee within the TreeDepth guard (`Guards.Span`, `Guards.TreeDepth`), both when it is added and when an
  announced draft is accepted. A refusal is `409` with the guard's reason.
- A remote employee **manages no one**, takes no duty that changes a repository (Build, Test) and runs no turns
  (Manage, Converse). It **receives no Armada secret**: only its own credential.

When the agent cannot be reached, a stage is put back in the queue while the `RemoteUnavailable` allowance lasts
(`RemoteEmployees.MaxRecoveries`, default 3) and fails after it; see [RECOVERY.md](RECOVERY.md). A stage whose remote
employee is not available waits with the blocker `RemoteUnavailable`.

MCP tools: `add_remote_employee` (Hire) and `refresh_remote_agent_card` (ConsultOutside for it). Routes:
`POST /api/v1/remote-employees`, `GET /api/v1/remote-employees/{id}`, `POST .../refresh`, `POST .../accept-card`,
`POST .../hire`.

## Registration with a lifetime

A peer can announce one of its agents:

```
POST /api/v1/remote-employees/announcements
Authorization: Bearer armada_peer_...
{ "CardUrl": "https://agent.example.com", "LifetimeSeconds": 3600, "Duties": ["Judge"] }
```

The first announcement makes a **draft** remote employee, in no tree and taking no work. A person who owns the manager
(or an admin), or an executive with Hire through `add_remote_employee` with its `employeeId`, accepts it into a tree:
`armada remote accept <employee> --manager <manager>` or `POST /api/v1/remote-employees/{id}/hire`. Announcing the same
card URL again renews it. An announcement that is not renewed within its lifetime (60 seconds to 7 days) expires, and
the employee is `Unavailable` until the peer announces it again.

## Employees as MCP tools

```
PUT /api/v1/employees/{id}/mcp-tool   { "ToolName": "ask_reviewer", "Description": "..." }
```

The owner of an employee, or an admin, offers it on the Admiral's MCP server. Its tool is named `employee_` and its
handle unless renamed, never begins `armada_`, and never takes the name of one of the Admiral's tools. A person's own
session sees the employees it may see that are offered, at most 20; a run sees none. Calling one takes `text` and
creates the same task as any other question: an employee that runs turns answers it in its next turn, and a remote
employee's agent answers it. The call waits up to `RemoteEmployees.ToolCallWaitSeconds` for the answer and otherwise
returns the task, to follow with `get_agent_task`.

## Hosted mode

A tenant's entitlements gain `MaxPeers` (peers that are not removed) and `MaxPeerTasksPerHour` (tasks all its peers
may send in an hour). A remote employee's credential stays in the vault, on the Admiral.

## Settings

| Setting | Default | Range | Meaning |
|---|---|---|---|
| `RemoteEmployees.CardRefreshMinutes` | 60 | 1 to 10080 | How often a remote employee's card is fetched again |
| `RemoteEmployees.TaskTimeoutSeconds` | 600 | 5 to 86400 | How long an agent may take before its task is cancelled |
| `RemoteEmployees.PollIntervalMs` | 2000 | 100 to 60000 | How often a task of an agent that does not stream is read |
| `RemoteEmployees.MaxRecoveries` | 3 | 0 to 10 | How often a stage is requeued when its agent cannot be reached |
| `RemoteEmployees.SweepIntervalSeconds` | 60 | 5 to 3600 | How often cards that are due are fetched and lapsed announcements expire |
| `RemoteEmployees.ToolCallWaitSeconds` | 20 | 0 to 120 | How long a call of an employee tool waits for the answer |
