# Research team

Ask a question, get one answer with its sources. The Research Lead gives the question to three researchers who do not see each other's
work, settles what they disagree on, and says what nobody could find out.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/research-team.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Research Lead | Manage, Converse | Asks, compares, answers |
| Researcher One, Two and Three | Research | Each answers the same question alone |

## What it may do without asking you

| Who | What |
|---|---|
| Research Lead | `Dispatch` of missions in empty scratch folders, at most 6. It reaches no repository |

It cannot read or change your repositories, and it publishes nothing.

## Apply it

It expects nothing else. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada org apply examples/organizations/research-team/manifest.yaml --dry-run
armada org apply examples/organizations/research-team/manifest.yaml --grant-authority --reason "Try Research team"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one. Three captains let the researchers work at the same time. Captains of different runtimes disagree more usefully.
2. **Sources behind a sign-in.** Grant it the tools it reads with: the library or index they should search. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Researcher One"
   ```

   Grant it to the other two as well.
3. **Ask.**

   ```bash
   armada executive say "Research Lead" "Which of the two queues keeps order when a worker dies? I need it for a decision on Friday." --follow
   ```

## The example run

A question goes to three researchers on three runtimes. Two agree, one does not; the lead asks about the point and answers with one report. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
