# Freezes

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
| Running mission | Finishes, and its landing waits for the release. With cancel it ends `Cancelled`, and what it did stays on its branch. It does not start again by itself: restart it when you want it. A Harbor that runs it marks it as held |
| A message to a frozen executive | Waits in the conversation's queue, and the turn starts after the release |
| Check run, fleet action run, battery run | A new one is refused with `409` `Frozen`. One that runs finishes, or stops with cancel |
| A dispatch by an agent | Refused with `409` `Frozen`. A person's own dispatch is accepted and waits |
| A question or a dispute that waits for a frozen manager | The manager cannot answer, pass up or decide it: `Frozen`. The same holds when the lineage of the question is frozen. A person can still answer, and the [service time](ESCALATIONS.md) passes it up |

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

## Freezes that a guard placed

A [guard](GUARDS.md) counts what agents cause and freezes work that passes a limit: a lineage that grew too large or too old,
or an organization with too many runs in a day. It freezes only what tripped it, and the freeze waits in Needs You until a
person settles it.

```bash
armada unfreeze frz_abc123                   # go on; the guard allows as much again
armada unfreeze frz_abc123 --limit 500       # go on up to 500, for this lineage only
armada unfreeze frz_abc123 --close           # cancel what is left and close the lineage
```

The last two are for a lineage. The limit you give must be higher than what is already used, and the refusal says the lowest one
that works. Closing cancels running and waiting work; what was committed stays on its branches. A freeze that a person placed takes a plain
release only. [Guards](GUARDS.md) lists every limit, what applies to a piece of work, and how to change one.

A budget works the same way: a person can set a limit of their own on tokens, cost or a login's allowance, which warns or
freezes. There is none by default. See [BUDGETS.md](BUDGETS.md).

## Seeing freezes

`armada freeze list` shows the active freezes with the work each holds; `--all` adds released ones. In the dashboard,
freezes are under Settings > Security > Guards (`/server?tab=security&part=guards`), and an executive's Desk lists the ones that hold its
organization. A tenant sees its own freezes and those of the server.

A freeze answered again after it was released (in Needs You, on another device) says who released it and when
(`AlreadyAnswered`, answer `Released`). When no person is recorded, because the server or a credential that names no person
released it, `AnsweredByKind` is `Server` and every client says "Armada answered this, with no person recorded: Released"
instead of only that it no longer waits.

Changes arrive over the WebSocket as `freeze.changed` and `lineage.changed`, and are recorded as `freeze.placed` and
`freeze.released` events. The metrics `armada_freezes_total` and `armada_guards_trips_total`, and the alert for a lineage
frozen for more than an hour, are in [TELEMETRY.md](TELEMETRY.md).

## For developers

The routes are under [Freezes](REST_API.md#freezes) in the REST reference, and the tools `freeze`, `preview_freeze`,
`unfreeze` and `get_lineage` under [Freezes and Lineages](MCP_API.md#freezes-and-lineages) in the MCP reference. A
refusal puts `Code` (`Frozen`, `GuardTripped` or `PersonOnly`) in `Data`, with `FreezeId`, or the guard with its `Limit`
and `Used`.
