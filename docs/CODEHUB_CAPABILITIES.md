# What Armada took over from CodeHub

CodeHub was a separate tool that showed which repositories needed care: old dependencies, no tests, drifted branches. Armada does
the work in those repositories. Since 1.0.0 Armada also does what CodeHub did, so you need only one of them. This page says what
was taken over, what is different and why, and what was left out. The plan it was built from is in the
[archive](../archive/CODEHUB_CAPABILITIES_PLAN.md).

| In CodeHub | In Armada | Read |
|---|---|---|
| Scan folders for repositories | Vessel import | [README](../README.md#working-across-many-repositories) |
| Custom actions | Fleet actions | [FLEET_ACTIONS.md](FLEET_ACTIONS.md) |
| Repository status table | Vessel Health | [VESSEL_HEALTH.md](VESSEL_HEALTH.md) |

The three work together. Import your repositories, look at Vessel Health, select the red rows and run an action such as "Update
outdated dependencies". Each repository gets its own voyage, and the next evaluation shows whether the fix landed.

## What is different

**Import asks first.** CodeHub looked through its folders again at every scan, and new repositories appeared by themselves. Armada
shows what it found and creates vessels only for the ones you keep. It also recognizes worktrees and leaves out its own folders.

**An action leaves a record.** CodeHub opened a terminal window for each repository and kept nothing. A fleet action keeps the
output, has a time limit, can be cancelled, and stays in the history.

**A command runs in your own checkout.** That is what "pull everywhere" needs. A command action skips a checkout with uncommitted
changes unless you allow it. A mission action works in a dock and does not touch your checkout.

**One voyage for each repository.** A run over sixty vessels is one record with sixty voyages, so landing and review work as they
always do.

**An unknown is not a pass.** CodeHub showed a repository as healthy when the check itself had failed. In Armada that check is
Unknown. Dependency checks also run again when they are too old, even if no file changed, because new advisories appear for old
versions.

**The checks fit any repository.** CodeHub looked for its author's own test library. Armada looks for the usual test tools of
each ecosystem and at the result of your last test run.

## What was left out

- Opening Finder, Explorer, terminals or agent CLIs in windows on the server. The Admiral may run on another machine.
- Deleting a repository from disk. Removing a vessel never touches your checkout.
- Moving CodeHub's data. Importing the same folders again takes less time.

## Not built

These were optional in the plan, and nobody has started them:

- Open GitHub issues, pull requests and Dependabot alerts in Vessel Health.
- Outdated packages for Python, Go and Rust in Vessel Health.
- Sets of checks for one team's own conventions.
- Finding repositories on a Harbor's computer, for an Admiral in a container.
- A history of health over time, with charts.
- Import of CodeHub's notes.
