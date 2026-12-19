# Data quality

Two teams that keep your data right. Data Quality runs your checks every morning through the tool servers you grant it. When something is wrong it writes to the Data
Platform Lead, whose engineer repairs the job that produces the data. You land the repair.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/data-quality.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Data Quality Lead | Manage, Converse | Knows what healthy data looks like |
| Data Checker | Research | Runs the checks, reads only |
| Data Platform Lead | Manage | Owns the jobs that make the data |
| Data Engineer | Build | Repairs them |

## What it may do without asking you

| Who | What |
|---|---|
| Data Quality Lead | `Dispatch` of missions with no workspace, at most 4. It reaches no repository |
| Data Platform Lead | `Dispatch` on the fleet Data, at most 2 unfinished missions |

Nobody here writes to your data. A repair that would rewrite stored data is described, and you run it. The two teams may write to each
other, which the team connection allows; neither gives the other orders.

## Apply it

It expects a fleet named Data with the repositories of your jobs and models. `--dry-run` shows what would change and changes nothing. `--grant-authority` gives what
the table above lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Data
armada vessel add warehouse https://github.com/OWNER/warehouse.git --fleet Data
armada org apply examples/organizations/data-quality/manifest.yaml --dry-run
armada org apply examples/organizations/data-quality/manifest.yaml --grant-authority --reason "Try Data quality"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Your data, read-only.** Use an account of the database that can only read. Grant it the tools it reads with: your warehouse. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Data Checker"
   ```
3. **Your checks.** Tell the Data Quality Lead what to check and what is usual. It keeps them in its note "checks", which
   it may do only in a shared conversation.

   ```bash
   armada executive say "Data Quality Lead" "Check that orders are complete: 300 to 400 a day for each store. Check that they are from last night." --shared --follow
   ```
4. **The hour.** The checks run at 05:30 UTC. Change it to after your nightly load.
5. **Landing.** Repairs wait in Needs You.

## The example run

One store has no orders since the 12th. The finding goes to the other team, the job is repaired and landed, and the next check is quiet. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
