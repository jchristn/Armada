# Budgets

A budget is a limit that a person sets on what work uses. Armada sets none: without a budget nothing is limited, and
Armada suggests no figure. You need one only if you want to be told, or want work to wait, when use passes a number you
chose.

## Set one

```bash
armada budget set tenant --cost 200 --period month --action warn
armada budget set subtree emp_abc123 --tokens 5000000 --period week --action freeze --reason "pilot team"
armada budget list
armada budget clear bdg_abc123
```

Every budget has five parts:

| Part | Values |
|---|---|
| Scope | `employee`, `subtree` (an employee with everyone below it), `lineage` (all the work one request caused) or `tenant` |
| Limit | `--tokens`, `--cost` in US dollars, or `--allowance` in percent of a runtime login's usage window (with `--login`) |
| Period | `day`, `week` (from Monday), `month` or `total`, in UTC. With `--allowance`: `fivehours` or `week` |
| Action | `warn` or `freeze` |
| Reason | Optional. Shown to people who read the budget later |

Setting the same scope, measure, login, period and action again changes the limit. Another action is a second budget, so you
can warn at one figure and freeze at a higher one.

## What happens when it is used up

Armada checks budgets once a minute.

- **Warn** puts one notice in Needs You in that period. Work goes on. The notice goes when the period ends, or when you
  change or clear the budget.
- **Freeze** places a [freeze](FREEZES.md) on the scope. Work that runs finishes, and the rest waits. Release the freeze
  with `armada unfreeze <id>` and the same amount is allowed again in that period: a budget of 100 becomes 200. If the work had
  already passed that, it freezes again; raise the budget instead. In a new period the limit is the one you set.

Clearing a budget leaves its freeze in place, and the command prints how to release it.

## How it is measured

**Tokens** are those Armada records for missions and conversation turns.

**Cost** is what the vendor reports when the work runs on an API key. Any other cost is an estimate and is marked `about`:
a subscription bills no tokens, so its figure is what the same tokens cost at published prices. Those prices come from
[Weathertop](USAGE_COST.md), which is on by default; with `Weathertop.Enabled` false only vendor-reported cost counts. Use with no known price is not counted, and the budget's note says how many records that is.

**Allowance** follows what the vendor reports for a login's window, so usage capture must be on for a captain of that login.
For the tenant it is the whole reading. For an employee, a subtree or a lineage it is an estimate: its share of the tokens
that Armada recorded under the login in that window. Until there is a reading, the budget trips nothing and its note says so.

## Who may

Setting and clearing a budget takes a person signed in to Armada (`armada login`). A token gets `403` `PersonOnly`, and
there is no MCP tool for it. The person must be one who may release a freeze of that scope:

| Scope | Who sets and clears |
|---|---|
| Tenant | Tenant admins |
| Employee, subtree | The owner of its executive, the members of that office who may approve, and tenant admins |
| Lineage | The same people for its executive. For work a person dispatched, the people it runs for |

Members of the office and the runs that a budget counts can read it. Everyone in the tenant can read a budget of the tenant.
Others get `404`.

## Where you see them

`armada budget list`, `armada doctor` (one row while a budget is in force, none otherwise), Needs You for warnings, and the
guard events of a lineage. The routes are under [Budgets](REST_API.md#budgets) in the REST reference. MCP clients list them
with `enumerate` and `entityType` `budgets`.
