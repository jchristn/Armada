# Peers

Added in 2.0.0. A peer is another agent system, such as another team's Admiral or a vendor's agent, that may send
tasks to this Admiral's exposed employees over A2A. The protocol itself is in [A2A_API.md](A2A_API.md). Agents that this
Admiral sends work to are remote employees ([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)).

## Letting a peer in

1. Expose the employee it may ask: `armada employee expose "Code Reviewer" Tenant`. A `Tenant` employee's card needs a credential,
   which the peer has; a `Public` one's card can be read by anyone, and a task still needs a credential.
2. Register the peer, with the employees or the duties it may ask for:

   ```bash
   armada a2a peer add partner --duty Judge --per-hour 20
   ```

3. Give the other side the credential that was printed, and the address `https://<admiral>/a2a/<tenant>/<handle>`. When the
   Admiral is not reachable from outside, publish it through the proxy ([TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md)).

## What a peer is

A peer has a name, a scope and rates. Its scope names the employees it may address, by ID or name, and the duties it
may ask for. A peer whose scope is empty reaches no one. A peer asks questions; a task that names a vessel is rejected. Its rates default to 60 tasks an hour, 5 at once and 500 a day.
The guard `InboundPeerRate` ([GUARDS.md](GUARDS.md)) bounds every peer, so the stricter of the two holds.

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
  1. Work handed on more than `Guards.HopLimit` (8) times is refused with `GuardTripped`, so two systems that send each
  other work cannot do it forever ([GUARDS.md](GUARDS.md)). A task from a peer that answers a task Armada sent (by its
  context id or a reference task id) joins the lineage of the task Armada sent instead.
- A refusal is `Forbidden` (outside the scope, or the peer is suspended) or `SlowDown` (a rate is used up), with the
  seconds to wait.

Routes: `POST /api/v1/a2a/peers`, `POST /api/v1/a2a/peers/enumerate`, `GET`, `PUT` and `DELETE /api/v1/a2a/peers/{id}`.
WebSocket: `register_peer`, `get_peer`, `update_peer`, `remove_peer`, list type `peers`. Event: `peer.changed`.

## Two Admirals

Two Admirals can work with each other without code. On A, expose an employee and register B as a peer. On B, store the
credential in the vault and add A's employee as a remote employee:

```bash
armada secret add partner-a --kind Token          # asks for the credential without echo
armada remote add https://a.example.com/a2a/default/code-reviewer --duty Judge --credential-secret partner-a
```

The last part of the address is the employee's handle. A rename keeps the handle, so in an older tenant the Code Reviewer
is still `judge`. `armada employee expose` prints it.

Each message B sends names its chain in `metadata["armada.dev"]` (see [A2A_API.md](A2A_API.md#the-chain-a-task-belongs-to)).
When A's employee asks B something back within the same chain, the work joins the lineage B started, so the two sides count
the same hops. The depth of the assignments is counted across the two sides as well, so with the default limits
`DelegationDepth` (4) stops two employees that keep handing work to each other before `HopLimit` (8) does. `E2E.Federation`
and `E2E.AdversarialOrganization` run both Admirals in one test.

## When a credential may have leaked

Suspend the peer (`PUT /api/v1/a2a/peers/{id}` with `{"State":"Suspended"}`); its credential stops working at once and its
history stays. Then set a new value on its secret and make it `Active`, or remove it. `GET /api/v1/a2a/peers/{id}` says when
it last called, the agent audit lists what it asked, and the alert on refused credentials is in
[TELEMETRY.md](TELEMETRY.md#peers-and-remote-employees).

## Hosted mode

A tenant's entitlements have `MaxPeers` (peers that are not removed) and `MaxPeerTasksPerHour` (tasks all its peers may send
in an hour).
