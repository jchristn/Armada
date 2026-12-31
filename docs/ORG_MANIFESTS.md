# Organization manifests

An organization manifest is an Armada organization written as one YAML file: its executives, its employees, who reports to
whom, their duties, their instructions, how they pick captains, and the authority they ask for. You can export the
organization you have, keep the file in git, review a change to it like code, and apply it to another Admiral.

A manifest never holds secrets, secret grants, people or ids. Captains, logins, employees, and the fleets, vessels and
pipelines of an authority are named by name, so the same file applies on any Admiral that has them under those names. An
authority over a fleet, vessel or pipeline the Admiral does not have is not granted, and its step says so.

A remote employee is not written either, because its agent's address and credential belong to the Admiral that added it;
the export's notes name each one to add again ([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)).

The JSON Schema is [docs/schemas/organization-manifest.v1.schema.json](schemas/organization-manifest.v1.schema.json).
An exported file starts with a `yaml-language-server` comment that points editors at it. A small example is
[examples/organizations/platform-team.yaml](../examples/organizations/platform-team.yaml), and
[examples/organizations/product-team.yaml](../examples/organizations/product-team.yaml) is a first organization: a VP of Product
with a builder and a reviewer. [examples/organizations](../examples/organizations/README.md) holds whole organizations to apply
or to copy from, each with what it may do and what you do after applying it. [The walkthroughs](walkthroughs/README.md) show
them at work.

## A first manifest

```yaml
apiVersion: armada.organization/v1
kind: Organization
name: Payments
employees:
  - name: Payments Lead
    title: Head of Payments
    duties: [Plan]

  - name: Payments Builder
    manager: Payments Lead
    duties: [Build]
    instructions: |
      You build the payments service. Never log card numbers.
    routing:
      defaultCaptain: builder-1
      captainPriorities:
        - runtime: ClaudeCode
          minimumTier: Standard
    authority:
      - kind: Dispatch
        scopes:
          - kind: Fleet
            value: "*"
        reason: Starts its own follow-up work.
```

Preview it, then apply it:

```
armada org apply payments.yaml --dry-run
armada org apply payments.yaml --reason "Payments team"
```

Timed on 2026-12-19 on a Mac, the preview and the apply of a first organization took 4 seconds together, and the whole quickstart in
[GETTING_STARTED.md](../GETTING_STARTED.md#your-first-organization-from-a-file), with the first question to the executive and a grant,
10 seconds with a scripted agent. Writing the file is your own time. One thing to know: when the captain `builder-1` does not
exist yet, the apply leaves it out of the routing and the checklist asks you to add it. Adding it does not route to it by
itself; apply the file again after you add it.

The preview prints each step with the line it comes from (hire, change, move, retire, template, skills, card, team
connection, grant) and the setup checklist. Nothing changes until you apply.

## The file

The file starts with `apiVersion: armada.organization/v1` and `kind: Organization`. Every other field is optional
except `employees` and each employee's `name`.

| Field | Meaning |
|---|---|
| `apiVersion` | Always `armada.organization/v1`. A file from another release is refused with the version it needs. |
| `kind` | Always `Organization`. |
| `name`, `description` | What the file describes. `name` is recorded on the apply. |
| `employees` | The employees, at most 1,000. |
| `teamConnections` | Pairs of subtrees that may consult each other: `between: [A, B]` and `reason`. |

Each employee:

| Field | Meaning |
|---|---|
| `name` | Unique. The key a manifest matches employees by. |
| `template` | An employee template, by name or id ([HIRING.md](HIRING.md)). Its title, description, duties and instructions fill whatever the entry leaves out, as they do for a hire. |
| `title`, `description` | As on the employee's page. |
| `executive` | `true` for an executive with an office. Only a signed-in person creates one, and an executive has no manager. The CLI and the TUI ask for your password before they apply a file that creates one. |
| `manager` | The manager's name, in this file or already in the organization. An earlier name of a built-in employee (`Ask Armada`, `Worker`) finds it too. |
| `shared` | `true` when every manager may give it work. |
| `retired` | `true` retires the employee. |
| `duties` | `General`, `Plan`, `Specify`, `Build`, `Test`, `Lint`, `ReviewUsability`, `Judge`, `Record`, `Manage`, `Converse`, `Research`, `Triage`, `Release`, `Operate`, `SecurityReview`, `Document`. |
| `promptTemplate` | The prompt template it uses. Without one a new employee uses the template of its first duty, or the one for Build when that duty has none. |
| `instructions` | The text of its own prompt template. With no `promptTemplate` the template is `custom.<name>`. The templates that ship with Armada are never changed from a manifest. |
| `routing` | `defaultCaptain`, `selectionStrategy`, `priorityAvailability`, `priorityExhaustion`, `captainPriorities`, `ladder`, `firstResponseTimeoutMs`, `stageBudgetMinutes`, `overrunAction`, as in [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md). A matcher has `captain`, `login`, `runtime`, `model`, `endpoint` and `minimumTier`. |
| `authority` | What it asks to do without asking: `kind`, `scopes` (`kind` and `value`), `delegable`, `parallelLimit`, `headcountLimit`, `depthLimit`, `retuneLimit`, `retunePeriodHours`, `trialRequired`, `afterUntrusted`, `ratePerHour`, `reason`. See [AUTHORITY.md](AUTHORITY.md). |
| `skills` | The skills attached to it, by name or id. The list replaces what is attached. See [SKILLS.md](SKILLS.md). |
| `card` | What is written over its Agent Card: `description`, `documentationUrl`, `iconUrl`, `providerOrganization`, `providerUrl`, and `defaultInputModes` and `defaultOutputModes` comma-separated. The fields replace those written before; what is written over the card's skills stays. See [AGENT_CARDS.md](AGENT_CARDS.md). |
| `handle` | The handle on its Agent Card. Set when the employee is hired; a handle does not change, so for an employee that exists it must be the one it has. |
| `standingOrders` | The standing orders it follows, matched by `title`: `objective`, `healthy`, `mayDo`, `escalateTo`, `schedule`, `minIntervalMinutes`, `maxIntervalMinutes`, `cronExpression`, `timeZone`, `action`, `vessel`, `pipeline` or `workEmployee` and `workDuty`, `instructions`, `catchUp` and, for an order the apply creates, `state` (`Active` or `Draft`). See [STANDING_ORDERS.md](STANDING_ORDERS.md). |
| `envelope` | The largest task it does reliably, one entry per `duty` and `tier`: `maxFiles`, `maxSteps`, `maxContextTokens`, `capabilities`, `reason`. An envelope for a captain target is not written to a file. |

## What an apply does

- **Names are the keys.** An employee in the file that the organization does not have is hired; one it has is changed
  to match. An employee the file leaves out is not touched.
- **A field left out keeps its value.** Only the fields you write are compared. To clear a title, write `title: ""`.
- **Order.** Templates first, then hires (managers before their reports), changes, moves, skills and cards, standing orders and
  envelopes, retirements, team connections, and grants last.
- **Through the same checks.** Skills, cards and team connections are written by the services the directory uses, and a
  retirement is the same as `armada employee retire`: the inbox closes, the card is withdrawn, the direct reports move up
  and the employee's authority is revoked.
- **Standing orders and envelopes.** An order or envelope the file leaves out is not touched. An order that exists keeps
  its state. A paused order is exported as a `Draft`, so it does not start by itself where the file is applied.
- **Revisions.** Every change to an employee writes a revision with origin `Manifest`, the reason you gave, and the apply
  id as evidence, so the employee's history says where it came from.
- **Authority is a request.** The file says what each employee asks for. An apply grants it only when a signed-in person
  asks with `--grant-authority` (REST `GrantAuthority: true`), and only what that person may grant. Without it each ask
  goes on the checklist with the `armada authority grant` command that grants it.
- **Executives and runs.** A run of an employee (an executive in a conversation, or a mission's employee) applies what
  its own authority covers and files the rest as one request in Needs You. Approving the request applies the same file,
  limited to those employees, as the person who approves. A hire by a run is the hire `hire_employee` makes: it needs Hire
  and, for named captains, ChooseCaptain authority, counts against the guards, and records the hirer. A run never creates
  an executive, never grants authority, and never changes a definition from a file, because a file carries no evidence
  and no diff a person accepted: it uses `retune_employee`.
- **Missing captains and logins.** A captain or login the Admiral does not have is left out of the routing, and the
  checklist says to add it. The employee runs on any captain its duties allow until then. Add it, then apply the file again to
  route to it.
- **Missing skills.** A skill the Admiral does not have goes on the checklist. Create it, then apply the file again to attach it.

Every apply is recorded (`mfa_` id) with each step, what became of it and how to undo it, and ends with a setup
checklist in the order to do it: captains, logins, skills, executives, authority, and answers in Needs You.

## Revert

```
armada org revert mfa_...
```

A revert undoes the steps that ran, last first: it retires the employees the apply hired, rolls back the definitions it
changed, moves employees back, restores the employees it retired (under their old manager when that one is still there),
puts back the skills, card overrides, standing orders and envelopes they had, pauses the standing orders it made,
removes the team connections it made, revokes what it granted and restores template text. A restored employee does not
get back the reports that moved up or the authority that was revoked when it retired. A step whose employee or template
changed again since the apply is left as it is, with the reason, so a revert never throws away a later change. A revert
takes a signed-in person, and an apply is reverted once.

## Errors

A file that does not validate is refused as a whole, with every error and its line:

```
$ armada org apply team.yaml --dry-run
team.yaml does not validate:
  line 7: Unknown field naem. Did you mean name?
  line 12: Manager Platfrom Lead is neither in the manifest nor in this organization. Add it to the file, or name another manager.
```

Over REST the answer is 400 with `Data.Code` `ManifestInvalid` and `Data.Errors` (`Line`, `Column`, `Path`, `Message`).
The preview answers 200 with `Valid: false` and the same errors.

## Surfaces

| Surface | Export | Preview | Apply | Revert |
|---|---|---|---|---|
| CLI | `armada org export [name] [--output FILE]` | `armada org apply FILE --dry-run` | `armada org apply FILE` | `armada org revert ID` |
| REST | `GET /api/v1/organization/manifest` | `POST /api/v1/organization/manifest/apply/preview` | `POST /api/v1/organization/manifest/apply` | `POST /api/v1/organization/manifest/applies/{id}/revert` |
| MCP and WebSocket | `export_manifest` | `preview_manifest` | `apply_manifest` | `revert_manifest` |
| .NET client | `client.Manifest.ExportAsync` | `PreviewAsync` | `ApplyAsync` | `RevertAsync` |

Applies are listed with `POST /api/v1/organization/manifest/applies/enumerate` (`list_manifest_applies` on the
WebSocket) and read with `GET /api/v1/organization/manifest/applies/{id}` (`get_manifest_apply`).
