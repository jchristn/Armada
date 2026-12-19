# Chief of staff

One executive that reads what your organizations report and files one brief each working morning: at most three things that need you,
what went well, what is late. It starts nothing.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/chief-of-staff.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Chief of Staff | Converse | Reads and briefs |

## What it may do without asking you

| Who | What |
|---|---|
| Chief of Staff | `ReadAcross` on every organization. It reads the reports, the work and the numbers of the others |

It cannot start, change, approve or answer anything in another organization. It reads a report written for an owner only when you own
both, or when the other organization has no owner.

## Apply it

It expects at least one other organization, for example [watcher](../watcher). The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada org apply examples/organizations/watcher/manifest.yaml --reason "Something to read"
armada org apply examples/organizations/chief-of-staff/manifest.yaml --dry-run
armada org apply examples/organizations/chief-of-staff/manifest.yaml --grant-authority --reason "Try Chief of staff"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Read less, if you want.** `ReadAcross` covers every organization here. To keep one out, name the others instead of `"*"` in the
   manifest before you apply it.
3. **The hour.** The brief is filed at 06:00 UTC, Monday to Friday. Change it under **Standing Orders**, or in the manifest.
4. **A push when it is there.** Turn on the notification for briefs under your delivery preferences.

## The example run

A watcher reports that a page is down. The morning brief names it. Asked to have it fixed, the Chief of Staff says who could, and starts nothing. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
