# Security operations

An advisory, or the weekly scan, wakes the Security Lead. The analyst says which repositories use the affected version and whether the
code is reached. The same fix then goes to each of them, reviewed, and you land each one.

Files: [manifest.yaml](manifest.yaml) is the organization, [scenario.json](scenario.json) is the example run Armada tests it with. [The walkthrough](../../../docs/walkthroughs/security-operations.md) shows the screens.

## Who is in it

| Employee | Duties | Work |
|---|---|---|
| Security Lead | Manage, Converse | Follows each advisory to its end |
| Advisory Analyst | Research | Says whether it touches you |
| Patch Engineer | Build | Brings one repository to the fixed version |
| Security Reviewer | Judge | Reviews every fix |

## What it may do without asking you

| Who | What |
|---|---|
| Security Lead | `Dispatch` on the fleet Product, at most 6 unfinished missions |
| Security Lead | `ChoosePipeline`: Reviewed |

It cannot land, publish or write where outsiders read. It does not open a pull request without you either, because that would show a
problem before it is fixed.

## Apply it

It expects a fleet named Product with the repositories it watches over. The first command below shows what would change and changes nothing. `--grant-authority` gives what the table above
lists and asks for your password; leave it out, and each item waits on the checklist with its own command.

```bash
armada fleet add Product
armada vessel add api https://github.com/OWNER/api.git --fleet Product
armada vessel add web https://github.com/OWNER/web.git --fleet Product
armada org apply examples/organizations/security-operations/manifest.yaml --dry-run
armada org apply examples/organizations/security-operations/manifest.yaml --grant-authority --reason "Try Security operations"
```

## What you do after applying it, in order

1. Have a captain. `armada captain list` shows the ones you have; `armada captain add claude-1 --runtime ClaudeCode` adds one.
2. **Advisories.** Give the address and the secret to the service that tells you about advisories. It must sign each delivery as
   [TRIGGERS.md](../../../docs/TRIGGERS.md#signing-a-delivery) says. Without a trigger, the weekly scan still runs.

   ```bash
   armada order list
   armada trigger create --name advisories --kind Webhook --target StandingOrder --standing-order ORDER_ID --authority Dispatch
   ```
3. **A scanner, if you have one.** Grant it the tools it reads with: your dependency scanner, read-only. The command and its arguments are those of the server you use. Probe it
   before you grant it.

   ```bash
   armada toolserver add NAME --command COMMAND --effect ReadOnly
   armada toolserver probe NAME
   armada toolserver grant NAME "Advisory Analyst"
   ```
4. **Landing.** Each fix waits in Needs You. The card says which repository and which version.

## The example run

An advisory names a parser that two of three repositories use. Both get the same fix, and the third gets none. A scripted captain plays it in the test suite `E2E.ReferenceOrganizations`, which also checks that no guard trips.

To take it all back: `armada org revert` with the id the apply printed.
