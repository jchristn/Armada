# Freezes and guards

A freeze stops agents from starting anything new until a person releases it, and can stop what runs now as well. Use one
when an executive is doing the wrong thing, when a chain of work keeps growing, or when you need the machine quiet for a
while. Guards are the automatic side: limits that place a freeze by themselves when agents keep causing more work.

## Freeze and release

```bash
armada freeze tenant --cancel --dry-run                 # what it would hold and stop
armada freeze tenant --cancel --reason "wrong branch"   # stop everything now and hold the rest
armada freeze subtree emp_abc123 --reason "look first"  # an employee and everyone below it
armada freeze lineage lin_abc123 --reason "runaway"
armada freeze list
armada unfreeze frz_abc123 --reason "fixed"
```

A freeze needs a reason, which everyone it holds sees. `--dry-run` lists the work it would hold and the running work that
`--cancel` would stop, and changes nothing. Placing the same freeze twice returns the one that is there.

The Stop All buttons of the dashboard, the mobile app, VS Code and the TUI place a tenant freeze with cancel, and release it
when pressed again. A freeze is stored, so it holds across a restart of the Admiral.

## What a freeze holds

| Scope | Holds |
|---|---|
| `Employee` | One employee |
| `Subtree` | An employee and everyone below it. On an executive, its whole organization |
| `Lineage` | Everything under the root of one [lineage](LINEAGE.md), so all the work that one request caused |
| `Tenant` | Everything in the tenant |
| `Server` | Everything on the Admiral. Global admins only |

While a scope is frozen it gets no new turns, missions or message deliveries:

| Work | While frozen |
|---|---|
| Queued mission, also one created later | Waits with the reason `Frozen`, and starts after the release |
| Running mission | Finishes, and its landing waits for the release. With cancel it ends `Cancelled`, and what it did stays on its branch. It does not start again by itself: restart it when you want it |
| A message to a frozen executive | Waits in the conversation's queue, and the turn starts after the release |
| Check run, fleet action run, battery run | A new one is refused with `409` `Frozen`. One that runs finishes, or stops with cancel |
| A dispatch by an agent | Refused with `409` `Frozen`. A person's own dispatch is accepted and waits |

A run that was left to finish keeps the calls it needs to end well: it can read, submit its result and ask for a command
permission. Every other call is refused with `Frozen`. A freeze with cancel ends the run's token at once.

A stop that a captain or a Harbor does not confirm is named in the answer, under `Failures`. The mission keeps its captain,
and Armada tries again on every health check while the freeze is active.

## Who may freeze and release

Freezing is meant to be easy:

- A person who belongs to an executive's office, as its owner or as a member, may freeze that executive and any employee,
  subtree or lineage under it. Whether the member may approve does not matter here.
- A person may freeze the lineages of their own direct dispatches.
- A tenant admin may freeze anything in the tenant, the whole tenant included, and a global admin the server or another tenant.
- An employee's run may freeze an employee below it, or a lineage whose root is below it. It may not freeze itself.

Anyone else gets `403` with a message that says whom to ask: "You can freeze only an executive whose office you belong to,
and the employees and lineages under it."

Releasing is narrower. It takes the approver set of what is frozen, the same people who answer the executive's proposals:

- The owner of the executive, and the members of its office who may approve. For an employee with no office of its own, this
  is the nearest executive above it.
- For a lineage of a person's direct dispatch, the people it runs for.
- A tenant admin, for anything in the tenant and for a freeze of the whole tenant. Only a global admin releases a freeze of the
  server.

So a member of an office who may not approve can freeze but cannot release; the refusal names the executive whose approvers
can. No run of an employee releases a freeze (`403` `PersonOnly`). A freeze that a guard placed takes a person signed in to
Armada, so no token releases it, an admin's token included.

## Guards

Agents that can delegate and report to each other can also keep each other busy forever. A guard counts and stops that.
Guards look only at work that an executive runs or that a run handed on. Work a person dispatches directly, and that no
agent handed on, never counts.

| Setting (`guards.*`) | Default | Counts | When passed |
|---|---|---|---|
| `lineageWork` | 200 | Turns and missions under one root | Freezes the lineage, with everything under the same root |
| `lineageAge` | 7 days | Age of a root that still has work | Freezes the lineage |
| `objectiveAge` | 30 days | The same, for the lineage of an objective. On when `lineageAge` is on | Freezes the lineage |
| `runsPerDay` | 2000 | Turns and missions of one organization in a day (UTC) | Freezes the executive with everyone below it |
| `rootsOpened` | 200 | Lineages an organization opens by itself in a day (UTC) | Refuses the next with `GuardTripped` until the day ends |
| `delegationDepth` | 4 | Assignments nested inside assignments (`assign_work`) | Refuses the assignment with `GuardTripped`; the manager does the work or tells whoever assigned it |
| `hopLimit` | 8 | Steps from employee to employee since a person or a trigger started the work | Refuses the message or the consult with `GuardTripped` |
| `consultStack` | 2 | Consults nested inside consults. An employee already in the chain counts as past it | Refuses the consult with `GuardTripped` |
| `consultTime` | 10 minutes | How long a consult may take | Closes the consult as `Unanswered` and stops its turn |
| `threadSize` | 200 | Messages in one thread | Refuses the message with `GuardTripped` and closes the thread |
| `sendRate` | 30 | Messages and consults of one employee in a minute | Refuses the next with `GuardTripped` until the minute is over |
| `treeDepth` | 5 | Levels below the root executive that an employee hires into | Refuses the hire with `GuardTripped` |
| `span` | 12 | Direct reports of the manager of a hire | Refuses the hire with `GuardTripped` |
| `headcount` | 50 | Employees in an organization, retired ones aside | Turns an employee's hire into a hire request |
| `hireRate` | 10 | Hires by one employee in a day (UTC) | Turns an employee's hire into a hire request |

Each is an object with `enabled` and `limit` (at least 1) in `settings.json`, for example:

```json
"guards": {
  "lineageWork": { "enabled": true, "limit": 400 },
  "runsPerDay": { "enabled": false, "limit": 2000 }
}
```

The four hire guards are described in [HIRING.md](HIRING.md), and the guards of consults and messages in
[CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md). A guard freezes only what tripped it, records a guard event with the limit and the count, and waits for a person.
Releasing a guard's freeze allows as much again: a lineage frozen at 200 runs to 400 before the guard stops it a second
time. To end the work instead, close the lineage after cancelling what is left, or keep it frozen.

`rootsOpened` counts lineages that an organization starts with no person behind them, such as a wake of a standing order.
Nothing in this version opens one that way yet, so the guard does not trip today.

`armada lineage show <id>` shows what a lineage caused and the guard events of its root. A refusal names the guard in
`Data`: `Code` `GuardTripped`, `Guard`, `Limit` and `Used`.

## Seeing freezes

`armada freeze list` shows the active freezes with the work each holds; `--all` adds released ones. In the dashboard,
freezes are under Settings > Guards (`/server?tab=guards`), and an executive's Desk lists the ones that hold its
organization. A tenant sees its own freezes and those of the server.

Changes arrive over the WebSocket as `freeze.changed` and `lineage.changed`, and are recorded as `freeze.placed` and
`freeze.released` events. The metrics `armada_freezes_total` and `armada_guards_trips_total`, and the alert for a lineage
frozen for more than an hour, are in [TELEMETRY.md](TELEMETRY.md).

## For developers

The routes are under [Freezes](REST_API.md#freezes) in the REST reference, and the tools `freeze`, `preview_freeze`,
`unfreeze` and `get_lineage` under [Freezes and Lineages](MCP_API.md#freezes-and-lineages) in the MCP reference. A
refusal puts `Code` (`Frozen`, `GuardTripped` or `PersonOnly`) in `Data`, with `FreezeId`, or the guard with its `Limit`
and `Used`.
