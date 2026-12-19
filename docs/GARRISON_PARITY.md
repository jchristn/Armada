# Coming from Garrison

This page is for people who run agents with Garrison and want to know what Armada 2.0.0 does in its place. The first part
translates the words. The second goes through what Garrison 0.3.0's agent layer does, says how much of it Armada does, and links
to the page that explains it.

**There is no importer.** Armada does not read Garrison's database, manifests or settings, and changes nothing in a Garrison
installation. You build the organization again: write it as an [organization manifest](ORG_MANIFESTS.md), or hire employees from
[templates](HIRING.md). Both products can run side by side, and an agent that Garrison exposes
over A2A can work for Armada as a [remote employee](REMOTE_EMPLOYEES.md). The other way, Garrison cannot read the card of an
Armada employee; [A2A_API.md](A2A_API.md#conformance) has the details.

## The words

| In Garrison | In Armada | What is different |
|---|---|---|
| Agent | [Employee](EMPLOYEES.md) | Has a place in a tree, one or more duties and a manager |
| Deployment | [Captain](CAPTAINS.md) and [routing](CAPTAIN_ROUTING.md) | The employee says which captains it prefers. A captain is the harness, the model and the sign-in, and serves many employees |
| Harness profile | Captain | Same thing, with the runtime as a field |
| Agent revision | [Revision](EMPLOYEES.md#revisions) | Also records who changed it, on whose direction, and why |
| Unit, lead, member | Manager, direct report | An employee with reports is the lead. There is no unit record |
| Peer line | [Team connection](DIRECTORY.md#team-connections) | Joins the teams under two employees |
| Organization | The tree under one executive | A tenant may have several |
| Mandate | [Standing order](STANDING_ORDERS.md) | Any employee that runs turns can hold one |
| Keeper | An employee with a standing order | No separate kind |
| Tick | [Wake](STANDING_ORDERS.md#a-wake) | |
| The board | The executive's owner and the approvers of its office | [EXECUTIVES.md](EXECUTIVES.md#owners-and-members) |
| Change class, change rule | Retune class, limits of a `Retune` authority item | [RETUNING.md](RETUNING.md#limits-on-authority) |
| Canary | [Trial](RETUNING.md#trials) | A share of real missions, judged when its window closes |
| Studio draft | A manifest, previewed and then applied | A file, not a canvas |
| Credential grant | [Secret grant](VAULT.md#giving-a-secret-to-an-employee) | The value goes to the process and never into a prompt |
| Spend cap | [Budget](BUDGETS.md) | None is set until you set one |
| Delegation | An assignment, a consult or a mission | Three tools, because what comes back differs: a task, an answer, or a change in a repository |
| Evaluation set | An approved battery pack | [RETUNING.md](RETUNING.md#evaluation-sets) |

Armada's work also has things Garrison's agents do not: a [pipeline](PIPELINES.md) with stages and checks, and a
[merge queue](MERGING.md) that lands what passed. [GLOSSARY.md](GLOSSARY.md) defines every Armada word.

## What is covered

| Level | Meaning |
|---|---|
| Full | The same capability under Armada's names |
| Extended | The same, and Armada goes further |
| Adapted | The same outcome by another shape. Read the row before you rely on a detail |
| Partial | Some of it is not in this version. The row says what |
| Not planned | 2.0.0 leaves it out. The row says what to use |

### Agents and how they run

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Agents with immutable revisions, one open draft | Employees with revisions. A draft exists only while it is on trial | Full | [EMPLOYEES.md](EMPLOYEES.md#revisions) |
| Agent kinds Hosted and Remote | Local and remote employees | Full | [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md) |
| Exposure over A2A and as an MCP tool | Exposure None, Tenant or Public, and an employee as a tool on the Admiral's MCP server | Full | [A2A_API.md](A2A_API.md#exposure), [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md#employees-as-mcp-tools) |
| Input and output schemas, one repair attempt | `InputSchema` and `ResultSchema` on an employee, beside what its duty asks for. A stage that fails its checks runs once more | Full | [DUTIES.md](DUTIES.md#schemas-and-checks-of-an-employee) |
| Delegation mode, allow list, depth, cycle and fan-out limits | Who reaches whom follows from the tree, so there is no allow list to keep. Guards limit depth, nested consults and fan-out | Adapted | [DIRECTORY.md](DIRECTORY.md#reach), [GUARDS.md](GUARDS.md) |
| Deployments (harness, model, attempts, weight) | Captain priorities, a ladder to stronger models, and targets on the work. No deployment record | Adapted | [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) |
| Weighted deployments and canary rollback | A trial gives a new revision a share of missions and takes it back when it does worse | Adapted | [RETUNING.md](RETUNING.md#trials) |
| Harness profiles for eight harness types | Captains on Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, Pi, Antigravity, or a model endpoint | Full | [CAPTAINS.md](CAPTAINS.md) |
| Workspace templates (Empty, GitRepository, Seeded, PersistentVolume) with retention | A dock (git worktree), a scratch directory that is empty, filled from a template or artifacts, or kept, or no workspace. A Harbor does not copy a template | Full | [WORKSPACES.md](WORKSPACES.md) |
| Process and KubernetesJob executors | Captains run as processes on the Admiral's host or on a [Harbor](HARBOR.md). Nothing starts a job for a run. A Harbor runs without a window (`--headless`) on a machine you give it, and Armada ships no container image of it | Not planned | [HARBOR.md](HARBOR.md) |
| Effect policy (AtMostOnce, AtLeastOnce, Journaled) | Recovery is decided by a table of status, cause and duty. Publishing claims an intent first and checks the registry before it goes on | Adapted | [RECOVERY.md](RECOVERY.md), [PUBLISHING.md](PUBLISHING.md) |

### Working without being asked

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Mandates and keepers | Standing orders on any employee that runs turns | Full | [STANDING_ORDERS.md](STANDING_ORDERS.md) |
| Mandate revisions with a source | Revisions of an order, each with its origin | Full | [STANDING_ORDERS.md](STANDING_ORDERS.md#the-order) |
| Wake modes, intervals, backoff, jitter | The same, but an order that waits for a person is held until somebody answers | Adapted | [STANDING_ORDERS.md](STANDING_ORDERS.md#schedule-and-backoff) |
| Tick outcomes | Quiet, Acted, Attention, Escalated, Failed, Skipped, and Unreported when a turn ends without saying | Full | [STANDING_ORDERS.md](STANDING_ORDERS.md#a-wake) |
| Wake sources Timer, Manual, Message, EscalationAnswer | Those, plus webhooks, Armada events, GitHub events, tasks over A2A and finished work | Extended | [TRIGGERS.md](TRIGGERS.md) |
| Cron and webhook triggers with signature, tolerance, dedupe and size limit | Cron on standing orders, and webhooks with the same checks | Extended | [TRIGGERS.md](TRIGGERS.md#signing-a-delivery) |
| Notification endpoints and sixteen events | Signed webhooks for twenty events. `GET /api/v1/notification-endpoints/events` lists them | Full | [NOTIFICATIONS.md](NOTIFICATIONS.md#notification-endpoints) |

### Talking to each other

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Escalations: options, default answer, severity, blocking, targets, timeout action | Options, a recommendation, severity and blocking. A question goes up the tree on a clock and waits at a person. There is no default answer: Armada never answers for a person | Adapted | [ESCALATIONS.md](ESCALATIONS.md) |
| Messaging along lines, urgency, threads, expiry | Messages with threads and urgency, along the lines of the tree. A message does not expire | Adapted | [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md) |
| Five loop guards (Frozen, NoLine, HopLimit, ThreadBudget, LineRate) | The same five, as two refusals (`Frozen`, `NoLine`) and three guards (`HopLimit`, `ThreadSize`, `SendRate`), and more guards beside them | Extended | [GUARDS.md](GUARDS.md#the-guards) |
| Reports (Status, Incident, Decision, Handoff, Brief) with health and a digest | The same five kinds with health. An executive's brief goes to its owner, and a weekly digest of numbers goes to notification endpoints | Full | [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md) |
| Delegation tools: invoke with a wait, start, get, cancel | `consult_employee` waits for an answer. `assign_work` starts a task, `get_agent_task` reads it and `cancel_agent_task` ends it | Full | [AGENT_TASKS.md](AGENT_TASKS.md) |
| Fan-out with a join policy (All, Any, Quorum) | `assign_work` to several reports, with the same three | Full | [AGENT_TASKS.md](AGENT_TASKS.md#several-reports-at-once) |
| Remote agents over A2A or MCP, registration with a lifetime | Remote employees over either, and agents that announce themselves for a limited time | Full | [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md#registration-with-a-lifetime) |
| A2A gateway with six methods | The same methods, plus push configuration, extended cards and signed cards | Extended | [A2A_API.md](A2A_API.md) |
| Agentic apps: a delegation graph behind one chat | One conversation with an executive, whose team does the work | Adapted | [EXECUTIVES.md](EXECUTIVES.md) |

### The organization

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Organizations of units with leads, members and peer lines | A tree of employees with titles, and connections between teams | Adapted | [EMPLOYEES.md](EMPLOYEES.md#the-organization-tree) |
| Organization revisions, publish and rollback | Revisions are kept per employee. Applying a manifest is one act that can be reverted | Adapted | [ORG_MANIFESTS.md](ORG_MANIFESTS.md#revert) |
| Org context for members (chart, whoami, prompt fragment) | `whoami`, `find_employees`, and a section about colleagues in every prompt | Full | [DIRECTORY.md](DIRECTORY.md) |
| `garrison_subordinate_performance` | `get_insights` and `get_employee_track_record`, for the caller's own team | Full | [INSIGHTS.md](INSIGHTS.md) |
| Executives with subtree access and five hard limits | `Hire`, `Retune` and `Retire` authority with limits of their own, inside the guards on headcount, depth, span and rate | Full | [AUTHORITY.md](AUTHORITY.md), [HIRING.md](HIRING.md) |
| Change classes and change rules with limits and evaluation gates | Retune classes on the authority item, with a limit per period and `TrialRequired` | Adapted | [RETUNING.md](RETUNING.md) |
| Studio drafts, validation, request to apply, approval | A dry run that validates and shows the difference, then an apply. Hires and retunes that need a person wait in Needs You. There is no canvas | Adapted | [ORG_MANIFESTS.md](ORG_MANIFESTS.md) |
| The architect, which drafts for its starter | An executive without `Hire` authority. Each hire it wants reaches you as a request | Adapted | [HIRING.md](HIRING.md) |
| The board: direction, conversation with the CEO | Owners and approvers of an office, conversations, objectives and standing orders | Adapted | [EXECUTIVES.md](EXECUTIVES.md#owners-and-members) |
| Manifests | Organization manifests in YAML, with a JSON Schema | Full | [ORG_MANIFESTS.md](ORG_MANIFESTS.md) |
| Eleven autonomous examples | Fourteen organizations, each with a scripted run, and 31 role templates. Nine of them rebuild an example of Garrison. `product-development` is an example of Armada's own under the same name, and `gerbil` has no counterpart | Partial | [The organizations](../examples/organizations/README.md) |

### Keeping it in hand

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Unit budgets per day and month with an automatic freeze | Budgets on an employee, a subtree, a lineage or the tenant, per five hours, day, week, month or in total. They warn or freeze | Adapted | [BUDGETS.md](BUDGETS.md) |
| Spend caps per tick and per day | A budget per day. For one wake there is no cap of its own: its turn has a time limit, and its lineage has guards | Adapted | [BUDGETS.md](BUDGETS.md), [GUARDS.md](GUARDS.md) |
| Freeze on seven kinds of target | Five: an employee, a subtree, a lineage, the tenant or the server | Adapted | [FREEZES.md](FREEZES.md) |
| Kill switch and cancel-all | A freeze of the tenant, with or without cancelling what runs | Full | [FREEZES.md](FREEZES.md) |

### Secrets and tools

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Secrets bound per deployment and referenced in prompts as `{{secret.alias}}` | Secrets granted to an employee and delivered to its process as a variable or a file. A prompt cannot refer to one | Adapted | [VAULT.md](VAULT.md#what-a-run-receives) |
| Lease broker with a lifetime and revocation | `LeaseCommand` and `LeaseTokenExchange`, at most one hour, revoked when the run ends | Full | [VAULT.md](VAULT.md#where-a-value-lives) |
| Scrubbing secret values from events, results and stderr | Removal by value from output, logs, diffs, messages, traces and more, also in encoded forms | Extended | [VAULT.md](VAULT.md#what-is-taken-out-of-what-a-run-says) |
| `credentialGrants` on an organization | A secret grant to an employee, which a person may mark as one it can pass down | Adapted | [VAULT.md](VAULT.md#giving-a-secret-to-an-employee) |
| Capability catalog with requirements | No catalog. The directory lists duties and skills, tool servers are registered and granted, and a Harbor reports what it can run | Adapted | [DIRECTORY.md](DIRECTORY.md), [TOOL_SERVERS.md](TOOL_SERVERS.md) |

### Learning and measuring

| Garrison | Armada 2.0.0 | Level | Read |
|---|---|---|---|
| Evaluation sets approved by people, scorers, hidden cases | A person approves a battery pack, which has graders and may hold hidden checks. A retune cannot be judged on a pack yet: that request is refused with `ShadowUnsupported`. Judge it with a trial or a shadow run of past missions | Partial | [RETUNING.md](RETUNING.md#evaluation-sets) |
| Evaluation and shadow runs that cannot act | Shadow runs on a captain that can only read, refused by every Armada tool that writes | Full | [RETUNING.md](RETUNING.md#shadow-runs) |
| Memory in four scopes with compare-and-set and recall entries | Notes of an employee, a team, an organization and the tenant, with versions, search and pinned notes | Full | [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md) |
| `garrison_*` metrics and seven analytics views | `armada.*` metrics over OpenTelemetry, and Insights with nine views | Full | [TELEMETRY.md](TELEMETRY.md), [INSIGHTS.md](INSIGHTS.md) |

`Docs.GarrisonParity` keeps this page complete and its links, tools and addresses real. Whether a level is right is for a person
to judge: when you change a feature named here, read its row.
