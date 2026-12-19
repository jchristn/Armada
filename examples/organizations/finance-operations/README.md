# Finance operations

A finance desk that matches invoices, orders and payments every week, explains the differences and asks you for every act. It prepares; you
pay, book and write.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/finance-operations.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Finance Lead | Manage, Converse | Explains and asks |
| Reconciler | Research | Matches the records, reads only |

## What it may do without asking you

| Who | What |
|---|---|
| Finance Lead | `Dispatch` of missions with no workspace, at most 3. It reaches no repository |

It cannot pay, book, change a record or write to a supplier. A question it asks you can only be answered by a person signed in to Armada.

## Apply it

It expects read-only access to your books and your bank records. `--dry-run` shows what would change and changes nothing. `--grant-authority` gives what
the table above lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada org apply examples/organizations/finance-operations/manifest.yaml --dry-run
armada org apply examples/organizations/finance-operations/manifest.yaml --grant-authority --reason "Try Finance operations"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Your books, read-only.** Use accounts that can only read; that, and not its instructions, is what keeps it from paying.
   Grant it the tools it reads with: your accounting system and your bank records. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Reconciler"
   ```
3. **Who decides.** The executive has one owner, and its questions go to them. Add others who may approve under **Members**.
4. **The record.** For the people who check you: the escalations list says what was asked and who answered, and this one what each employee did and who
   allowed it.

   ```bash
   armada audit agents --employee "Finance Lead"
   ```
5. **The hour.** It matches on Mondays at 05:00 UTC.

## The example run

41 of 42 invoices match. One names a new bank account. The desk asks, a person decides to call the supplier first, and the report says so. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
