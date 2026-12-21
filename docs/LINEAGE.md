# Lineage

A lineage is everything that one request caused. You ask an executive to fix the flaky login test; it dispatches a voyage
of three missions, one of them fails and is reworked, and the executive reports back. All of that carries one lineage id.
When you want to know why something took four hours and nineteen missions, you open that one lineage.

With this page you can find the lineage of a piece of work, read what it caused, freeze or close it, and understand the
hop and depth numbers on missions. Lineages are also what the [guards](GUARDS.md) count and what a lineage
[freeze](FREEZES.md) holds.

## Where a lineage starts

| Start | Opens |
|---|---|
| A person's message to an executive | A lineage for that turn. The turns that follow it in the conversation without a new message, such as the report when work finishes, continue it while it is open |
| A person's dispatch, outside a conversation | A lineage of its own, or the lineage of the voyage it adds missions to |
| Work for an objective | The objective's open lineage, so all work on one objective shares it |

Work that a run starts joins the run's lineage. A mission the executive dispatches, and anything Armada derives from that
mission (a slice, the next stage, a rework round, a rescue), carry the same lineage id. Armada sets the lineage fields
itself; a value a client sends is ignored.

Every lineage records the people behind it: the person whose message or dispatch opened it, and, for an objective that an
executive created because somebody asked, that person too. Everything done in the lineage is checked against what those
people could do themselves ([AUTHORITY.md](AUTHORITY.md#how-a-call-is-decided)), whichever employee does it.

## Hop and depth

Each mission and voyage carries `LineageId`, `Hop` and `LineageDepth`.

- **Hop** counts how many times agents handed the work on. A person's own dispatch is hop 0. A mission that an
  executive's turn dispatched is hop 1, and work handed on from there is hop 2.
- **Depth** counts how many delegations deep the work sits.

A run that cannot say where it stands counts from the furthest point of its lineage, so it never starts over at 0. A run
may add missions only to voyages of its own lineage, and it cannot move a mission to another voyage or vessel.

A lineage that an agent caused, rather than a person, records the lineage that caused it (`CausedByLineageId`) and the
root of the chain (`RootLineageId`). Guards count on the root, so a chain stays one chain however many lineages it opens.
A task from a peer opens a lineage whose root kind is `Peer` ([PEERS.md](PEERS.md)). A [standing order](STANDING_ORDERS.md)
opens one whose root kind is `Schedule`, and a [trigger](TRIGGERS.md) one whose kind is `Trigger`. A release that opens update
work in another repository opens a lineage of the kind `Release`, which always has a cause. Every other root is `Person` or
`Objective`.

## Reading a lineage

```bash
armada lineage list --status Open
armada lineage show lin_abc123
```

`show` prints the lineage with the totals of its root (turns, missions, highest hop), its missions, the lineages it caused,
the freeze that holds it and the guard events of its root. In the dashboard, lineages are under Activity
(`/activity?source=lineages`), and each has its own page at `/lineages/{id}`. With an ID from a log line, paste it into the field
above that list, into the palette of the terminal UI (`Ctrl+K`), or give it to `armada lineage show`.

| State | Meaning |
|---|---|
| `Open` | Work may still come |
| `Frozen` | A freeze holds it, so nothing in it starts |
| `Closed` | Its work finished and nothing new came for five minutes, or a person closed it. More work opens it again |

You see the lineages that run for you. A tenant admin sees every lineage of the tenant. Anyone else gets `404`.

## Freezing and closing

`armada freeze lineage lin_abc123 --reason "runaway"` holds everything under the same root. With `--cancel` it also stops
what runs now. See [FREEZES.md](FREEZES.md).

Closing says the work is done. `POST /api/v1/lineages/{id}/close` answers `409` while a mission or a turn in it is
unfinished: cancel that first. Only a person closes a lineage; a run gets `PersonOnly`. To stop a lineage that a guard froze
for good, cancel its work and close it, rather than releasing the freeze.

## Retrospectives

When a lineage closes, Armada stores what it took. Nobody writes it; it is counted from the records.

```bash
armada lineage retro lin_abc123
```

It has the missions and how many failed, turns, rework rounds, findings and what became of them, disputes, escalations, guard
trips, decisions by people and how long they waited, tokens, the time from opening to close, and the employees who took part.
The retrospective of a root counts every lineage under it. While a lineage is open you get the counts so far, and nothing is
stored. A lineage that opens again gets new counts when it closes.

The executive that the lineage ran under gets a short notice, unless the lineage only talked. A settled finding also becomes a
lesson in an employee's memory: one that was upheld goes to the employee it was about, and one that stayed rejected to the
employee who raised it. A manager may cite a retrospective (`rtp_`) as evidence when it [retunes](RETUNING.md) an employee who
took part.

## Summary and timeline

`Title` on a lineage is what was asked, in the words of its first mission without the stage in front (`[Software Engineer] ...`). It is null
when no mission came of it, is read with the page in one query, and is never stored.

`GET /api/v1/lineages/{id}/summary` is one lineage in numbers: its outcome, missions, turns, changes landed, findings, guard trips,
acts of people, tokens and API-equivalent cost. It is stored in `lineage_summaries` when the lineage closes, and it outlives the
missions that retention removes. While the lineage is open it is counted now. A summary of a root covers everything under it.

`GET /api/v1/lineages/{id}/timeline` is what happened, oldest first and paged: turns, missions, findings, escalations, guard trips,
acts of people and releases. [Insights](INSIGHTS.md) counts its autonomy rate from the summaries of the roots.

## Following a lineage elsewhere

The lineage id is on every turn and mission record, and in the agent audit (`armada audit agents --lineage lin_abc123`).

When the Admiral exports [traces and logs](TELEMETRY.md#traces), you can also follow the work as one trace and as one list of
log lines. On the page of a lineage, an administrator has the links "Trace" and "Log lines", which open both in Grafana. Without
the dashboard:

- **The trace.** `TraceParent` on the lineage (`GET /api/v1/lineages/{id}`) is its trace context. The second part, 32
  characters, is the trace id to look up in Tempo or in your own tracing tool. It is empty when nothing collected traces while
  the lineage ran.
- **The log lines.** Every line written inside a run of the lineage has the field `armada.lineage.id`, with the employee, the
  mission or turn and the duty beside it. In Loki: `{service_name="armada"} | armada_lineage_id="lin_abc123"`.

One trace id runs from the first message to the published package. It covers the turns, the authority decisions, the tools the
employees called, each stage of each mission with its checks, consults, messages, the time an escalation waited, landings and
publishes, also when a Harbor ran them. Lineages that this one caused share its trace. A release
stays in the trace of the changes it ships when one lineage made them all, and otherwise has a trace of its own with a link to
each. A standing order or trigger starts a trace of its own that links back. A task from a [peer](PEERS.md) that sends trace context continues the trace of the peer, so
two Armadas show one trace.

The trace and the log lines say what ran, when and how it ended. They never hold a prompt, a message or a secret. Metrics of
closed lineages (hops, work items, duration) are in [TELEMETRY.md](TELEMETRY.md).

## For developers

The routes are under [Lineages](REST_API.md#lineages) in the REST reference, `get_lineage` and `enumerate` with
`entityType` `lineages` in the [MCP reference](MCP_API.md#freezes-and-lineages), and `lineage.changed` in the
[WebSocket reference](WEBSOCKET_API.md#lineagechanged-and-freezechanged). `LineageContext` in `src/Armada.Core/Services`
is the only code that opens, places and closes lineages; `Services.Lineage` tests it.
