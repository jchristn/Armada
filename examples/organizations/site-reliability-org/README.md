# Site reliability

An alert wakes the On-call Engineer. It has the cause investigated, tells the Reliability Lead at once, and escalates when there is a
choice to make. The lead decides and has a fix and the runbook prepared with a review. You land it.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/site-reliability-org.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Reliability Lead | Manage, Converse | Decides during an incident, reports after it |
| On-call Engineer | Manage | Wakes for alerts |
| Investigator | Research | Finds the cause with the tools you grant, changes nothing |
| Reliability Engineer | Build, Record | Prepares the fix and the runbook |
| Reliability Reviewer | Judge | Reviews every fix |

## What it may do without asking you

| Who | What |
|---|---|
| Reliability Lead | `Dispatch` on the fleet Production, at most 3 unfinished missions |
| Reliability Lead | `ChoosePipeline`: Reviewed |
| On-call Engineer | `Dispatch` of missions with no workspace, at most 3 |

It cannot deploy, land or turn off an alert. The On-call Engineer reaches no repository.

## Apply it

It expects a fleet named Production with the repositories of your services. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Production
armada vessel add payments https://github.com/OWNER/payments.git --fleet Production
armada org apply examples/organizations/site-reliability-org/manifest.yaml --dry-run
armada org apply examples/organizations/site-reliability-org/manifest.yaml --grant-authority --reason "Try Site reliability"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Alerts.** Create a trigger and give its address and secret to your alerting. It must sign each delivery as
   [TRIGGERS.md](../../../docs/TRIGGERS.md#signing-a-delivery) says; when it cannot, put a small relay between them.

   ```bash
   armada order list
   armada trigger create --name alerts --kind Webhook --target StandingOrder --standing-order ORDER_ID --authority Dispatch
   armada trigger test alerts --payload-file alert.json
   ```

   Without `--authority Dispatch` each investigation waits for you.
3. **What the Investigator reads.** Grant it the tools it reads with: your logs, metrics and deployments, read-only. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Investigator"
   ```
4. **Who is told.** Turn on push or a notification endpoint for escalations ([NOTIFICATIONS.md](../../../docs/NOTIFICATIONS.md)). An
   escalation that nobody answers goes up after 30 minutes, at the end to you.
5. **Landing.** Fixes wait in Needs You, also at night. If that is too slow, that is your decision to change, with a grant of `Land`.

## The example run

Payments fail since 02:10. The cause is a setting in the last release; the lead chooses to raise it again, a reviewed fix is landed by a person, and the incident is written up. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
