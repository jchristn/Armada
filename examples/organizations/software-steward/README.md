# Software steward

One executive that starts alone and hires the people it needs to look after repositories you already have: a maintainer, a reviewer and,
if work waits, one or two more. It repairs the smallest thing first and redesigns nothing.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/software-steward.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Steward | Manage, Converse | Looks after the fleet and hires |
| Maintainer, Reviewer | Build, Judge | Hired by the Steward, not in the manifest |

## What it may do without asking you

| Who | What |
|---|---|
| Steward | `Dispatch` on the fleet Maintained, at most 4 unfinished missions |
| Steward | `ChoosePipeline`: Reviewed |
| Steward | `Hire` for Build and Judge, at most 4 people, directly below it |

It cannot land, publish or hire for anything but building and judging. The people it hires get no authority from it.

## Apply it

It expects a fleet named Maintained with the repositories it looks after. `--dry-run` shows what would change and changes nothing. `--grant-authority` gives what
the table above lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Maintained
armada vessel add importer https://github.com/OWNER/importer.git --fleet Maintained
armada org apply examples/organizations/software-steward/manifest.yaml --dry-run
armada org apply examples/organizations/software-steward/manifest.yaml --grant-authority --reason "Try Software steward"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one. Two let it build and review without waiting.
2. **Say what matters.** `--shared` lets it keep a note of it.

   ```bash
   armada executive say "Steward" "Look after the importer. It must keep working on the two newest versions of Python." --shared --follow
   ```
3. **Whom it hired.** Look at the org chart after a day. `armada employee list` shows them, each with who hired them and why.
4. **Landing.** Each change waits in Needs You. When you trust it, you can grant it `Land` for one repository.

## The example run

It hires a maintainer and a reviewer, finds a test that fails on the first day of a month, has it repaired, and a person lands it. The next wake is quiet. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
