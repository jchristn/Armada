# Software builder

One executive that starts with a sentence from you. It agrees with you on what to build, asks you for a new private repository, hires an
engineer, a tester and a reviewer, and builds in slices that each leave something that runs.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/software-builder.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Builder | Manage, Converse | Agrees, hires, starts each slice |
| Engineer, tester, reviewer | Build, Test, Judge | Hired by the Builder, not in the manifest |

## What it may do without asking you

| Who | What |
|---|---|
| Builder | `Dispatch` on the fleet Projects, at most 6 unfinished missions |
| Builder | `ChoosePipeline`: Tested |
| Builder | `Hire` for Build, Test and Judge, at most 6 people, directly below it |

It cannot create a repository without you: it holds no `CreateVessel`, so each new one is a card that names the account, the name and that it
is private. It cannot land or publish.

## Apply it

It expects a fleet named Projects, and an account where new repositories may be created. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Projects
armada org apply examples/organizations/software-builder/manifest.yaml --dry-run
armada org apply examples/organizations/software-builder/manifest.yaml --grant-authority --reason "Try Software builder"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one. Three let its team work side by side.
2. **Where repositories are made.** Give the Admiral a GitHub token that may create repositories in your account, or a folder for local ones:
   [NEW_REPOSITORIES.md](../../../docs/NEW_REPOSITORIES.md).
3. **Say what you want.**

   ```bash
   armada executive say "Builder" "Build a command that turns a folder of photos into a contact sheet. One page is enough." --follow
   ```
4. **Approve the repository** in Needs You (`armada inbox`). Tell the Builder to go on.
5. **Land each slice** from Needs You.

## The example run

From one sentence to a first slice: a person approves the repository, the Builder hires three people, and the slice is built, tested, judged and landed. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
