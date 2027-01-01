# CLI reference

Every command of `armada`, with its arguments and options. `armada <command> --help` prints the same on the command line, and
`armada help` lists the commands by topic.

This page is generated from the command tree of the CLI by `scripts/common/generate-api-surface.sh`. `Docs.ApiReferences` fails when
it is out of date.

## Options of every command

A command that talks to an Admiral takes the first five. The last three page a command that prints a list; a command that
takes them says so. A list without them prints every record.

| Option | What it does |
|---|---|
| `--server <URL>` | Admiral URL, for example https://armada.example.com (default: ARMADA_SERVER_URL, the active profile, or the local Admiral) |
| `--token <TOKEN>` | Bearer token (default: ARMADA_TOKEN or the token stored for the profile) |
| `--profile <NAME>` | Saved server profile (armada profile list); 'local' means this machine's Admiral |
| `--json` | Output in JSON format |
| `--verbose` | Verbose output |
| `--max-results <COUNT>` | Records to return, 1 to 1000 (default: 100) |
| `--skip <COUNT>` | Records to skip. Not with --continuation-token |
| `--continuation-token <TOKEN>` | Token printed by the last list command, to read the records that follow |

`--help` (`-h`) prints the help of a command, and `armada --version` the version.

## Commands

| Command | What it does |
|---|---|
| [`a2a`](#armada-a2a) | A2A: call any A2A agent, read Agent Cards and directories, and list the work asked of employees |
| [`action`](#armada-action) | Run fleet actions (a command or AI prompt across many vessels) |
| [`artifact`](#armada-artifact) | Manage artifacts: files that are not commits |
| [`audit`](#armada-audit) | Records of what was done |
| [`authority`](#armada-authority) | What employees may do without asking |
| [`auto-approve`](#armada-auto-approve) | Whether employees' requests to run or store commands on your hosts are approved at once (off unless you turn it on) |
| [`backlog`](#armada-backlog) | Manage backlog items |
| [`battery`](#armada-battery) | Fixture battery runs |
| [`blackbox`](#armada-blackbox) | Mission and voyage black box: failure records, briefs, evidence, and recovery |
| [`brief`](#armada-brief) | Briefs: what a root executive reports to its owner |
| [`budget`](#armada-budget) | Limit what work uses; nothing is limited until you set one |
| [`captain`](#armada-captain) | Manage captains (agents) |
| [`chat`](#armada-chat) | Slack and Microsoft Teams: talk to executives there, and follow what employees do |
| [`config`](#armada-config) | Manage configuration |
| [`consult`](#armada-consult) | Questions employees ask each other |
| [`deps`](#armada-deps) | Show what the vessels of a fleet use from each other |
| [`diff`](#armada-diff) | Show diff of a mission's changes |
| [`directory`](#armada-directory) | The directory: find employees by duty, skill, tag or words |
| [`dispute`](#armada-dispute) | Findings two employees disagree about |
| [`doctor`](#armada-doctor) | Check system health and report issues |
| [`employee`](#armada-employee) | Employees: who does the work. Their duties, captain priorities, tier-up ladders and revisions |
| [`employee-template`](#armada-employee-template) | Employee templates: the job descriptions employees are hired from, and the library that ships with Armada |
| [`escalation`](#armada-escalation) | Questions employees could not settle |
| [`executive`](#armada-executive) | Executives: the employees people talk to, with authority a person gives them |
| [`finding`](#armada-finding) | What employees found wrong with each other's work |
| [`fleet`](#armada-fleet) | Manage fleets (groups of repos) |
| [`freeze`](#armada-freeze) | Hold work until a person releases it |
| [`go`](#armada-go) | Dispatch a task in natural language |
| [`guard`](#armada-guard) | The limits that stop agents from keeping each other busy |
| [`health`](#armada-health) | Show vessel health (outdated dependencies, tests, branches, divergence) |
| [`inbox`](#armada-inbox) | Show items awaiting your attention, grouped as Needs You groups them, and answer them |
| [`insights`](#armada-insights) | How the organization does, with the interval of every rate |
| [`lineage`](#armada-lineage) | What one piece of work caused |
| [`log`](#armada-log) | Tail a captain's output log |
| [`login`](#armada-login) | Sign in to the Admiral and keep the session for later commands |
| [`logout`](#armada-logout) | Sign out and forget the stored session |
| [`mcp`](#armada-mcp) | Manage MCP integration |
| [`message`](#armada-message) | Messages to employees |
| [`mission`](#armada-mission) | Manage missions (tasks) |
| [`model-profile`](#armada-model-profile) | Model profiles: tier, recovery policy, timeouts |
| [`notify`](#armada-notify) | Notification endpoints: addresses Armada posts signed JSON events to |
| [`order`](#armada-order) | Standing orders: what an employee looks after, and when it wakes |
| [`org`](#armada-org) | The organization: who reports to whom, and the connections between teams |
| [`password`](#armada-password) | Change your password (ends your other sessions) |
| [`pipeline`](#armada-pipeline) | Pipelines: who runs each stage |
| [`plan`](#armada-plan) | Plans: check a draft before it is dispatched |
| [`playbook`](#armada-playbook) | Manage reusable markdown playbooks |
| [`profile`](#armada-profile) | Manage saved Admiral targets (remote servers, shared with armada tui) |
| [`question`](#armada-question) | Answer or dismiss questions in a conversation |
| [`registry`](#armada-registry) | Manage the package registries that vessels publish to |
| [`release`](#armada-release) | Work with releases |
| [`remote`](#armada-remote) | Remote employees: agents outside Armada hired as employees |
| [`report`](#armada-report) | Reports employees file: status, incidents, decisions, handoffs and briefs |
| [`reset`](#armada-reset) | Destructively reset all Armada data back to zero |
| [`runtime-login`](#armada-runtime-login) | Manage runtime logins (the vendor accounts captains run as); every &lt;login> is a name or an ID |
| [`scratch`](#armada-scratch) | Manage scratch workspaces: directories of missions without a repository |
| [`secret`](#armada-secret) | Manage the vault: secrets the Admiral keeps encrypted |
| [`server`](#armada-server) | Manage the Admiral server |
| [`status`](#armada-status) | Show status dashboard (contextual to current repo) |
| [`token`](#armada-token) | Manage tokens for scripts, Harbors and agent harnesses |
| [`toolchain`](#armada-toolchain) | Show the tools publishing relies on |
| [`toolserver`](#armada-toolserver) | Manage tool servers: MCP servers employees may be given |
| [`trial`](#armada-trial) | Trials and shadow runs of retuned employees |
| [`trigger`](#armada-trigger) | Manage triggers: what starts work on a webhook, an Armada event or a GitHub delivery |
| [`tui`](#armada-tui) | Open the Armada terminal UI |
| [`unfreeze`](#armada-unfreeze) | Release a freeze |
| [`usage`](#armada-usage) | Show tokens and their API-equivalent cost |
| [`vessel`](#armada-vessel) | Manage vessels (repositories) |
| [`voyage`](#armada-voyage) | Manage voyages (batches of missions) |
| [`wake`](#armada-wake) | Wakes of standing orders, and one-time wakes |
| [`watch`](#armada-watch) | Live-updating status dashboard |
| [`whoami`](#armada-whoami) | Show who you are signed in as |

## armada a2a

A2A: call any A2A agent, read Agent Cards and directories, and list the work asked of employees

### armada a2a agent-card

Read the Agent Card an A2A agent serves

```
armada a2a agent-card <url> [options]
```

| Argument or option | What it does |
|---|---|
| `url` | Address: an agent's URL (or its card's), a tenant's directory URL, or an employee's ID or name |
| `--agent-token <TOKEN>` | Bearer token for an agent that is not the target Admiral (the target's own credential is never sent elsewhere) |
| `--jwks <URL>` | Key set (JWKS) to verify the card's signature with; by default an Admiral's /a2a/{tenant}/.well-known/jwks.json |
| `--timeout <SECONDS>` | Request timeout in seconds (default 120) |

```bash
armada a2a agent-card https://armada.example.com/a2a/default/code-reviewer
```

### armada a2a directory

List the Agent Cards an Admiral's tenant shows you

```
armada a2a directory <url> [options]
```

| Argument or option | What it does |
|---|---|
| `url` | Address: an agent's URL (or its card's), a tenant's directory URL, or an employee's ID or name |
| `--agent-token <TOKEN>` | Bearer token for an agent that is not the target Admiral (the target's own credential is never sent elsewhere) |
| `--jwks <URL>` | Key set (JWKS) to verify the card's signature with; by default an Admiral's /a2a/{tenant}/.well-known/jwks.json |
| `--timeout <SECONDS>` | Request timeout in seconds (default 120) |

```bash
armada a2a directory https://armada.example.com/a2a/default
```

### armada a2a peer

Peers: other agent systems that may send tasks to exposed employees

#### armada a2a peer add

Register a peer; its credential is shown once

```
armada a2a peer add <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the peer, unique in the tenant |
| `--at-once <N>` | Most tasks open at once (default 5) |
| `--description <TEXT>` | What the peer is |
| `--duty <DUTY>` | A duty it may ask for, such as Judge; repeat for more |
| `--employee <EMPLOYEE>` | An employee it may send tasks to, by ID or name; repeat for more |
| `--per-day <N>` | Most tasks a day (default 500) |
| `--per-hour <N>` | Most tasks an hour (default 60) |

```bash
armada a2a peer add partner --duty Judge --per-hour 20
```

#### armada a2a peer list

List the peers of the tenant

```
armada a2a peer list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--state <STATE>` | Only peers in this state: Active, Suspended or Removed |

#### armada a2a peer remove

Remove a peer; its credential stops working at once

```
armada a2a peer remove <peer> [options]
```

| Argument or option | What it does |
|---|---|
| `peer` | Peer ID (apr_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada a2a send

Send a message to an A2A agent

```
armada a2a send <url-or-employee> <text> [options]
```

| Argument or option | What it does |
|---|---|
| `url-or-employee` | The agent: its URL (any A2A agent), or an employee of the target Admiral by ID or name |
| `text` | The message |
| `--agent-token <TOKEN>` | Bearer token for an agent that is not the target Admiral (the target's own credential is never sent elsewhere) |
| `--context <ID>` | Context of an earlier exchange, to continue the conversation |
| `--stream` | Stream the task's updates as they happen |
| `--task <ID>` | Continue this task (an answer to input-required) |
| `--timeout <SECONDS>` | Request timeout in seconds (default 120) |

```bash
armada a2a send "Code Reviewer" "Is the retry change safe?" --stream
```

### armada a2a tasks

List agent tasks, or show one with its history

```
armada a2a tasks [task] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `task` | Task ID (tsk_...) to show with its history; leave out to list |
| `--employee <ID>` | Employee (name or ID) that assigned or was assigned the tasks |
| `--status <STATE>` | Submitted, Working, InputRequired, AuthRequired, Completed, Failed, Canceled or Rejected (default: all) |

## armada action

Run fleet actions (a command or AI prompt across many vessels)

### armada action cancel

Cancel a fleet action run

```
armada action cancel <run> [options]
```

| Argument or option | What it does |
|---|---|
| `run` | Fleet action run ID (far_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada action list

List fleet actions (or runs with --runs)

```
armada action list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--include-inactive` | Include deleted built-in actions |
| `--runs` | List recent runs instead of actions |

### armada action run

Run a fleet action over vessels (--vessel, --fleet)

```
armada action run <action> [options]
```

| Argument or option | What it does |
|---|---|
| `action` | Fleet action ID or name |
| `--approval-default <ANSWER>` | Default answer on timeout: Deny or Approve (Approve requires admin) |
| `--approval-timeout <SECONDS>` | Approval countdown in seconds (10-3600) |
| `--approve-all` | Approve all tool prompts and mission reviews for this run (admin only) |
| `-c, --concurrency <N>` | Concurrency for this run (1-32) |
| `-f, --fleet <FLEET>` | Target every vessel in this fleet (ID) |
| `--from-run <RUN>` | Follow up on an earlier run (far_ ID): target its vessels whose status matches --from-status |
| `--from-status <STATUS>` | Target status to select from --from-run (repeatable; default Findings and Failed) |
| `-i, --input <NAME=VALUE>` | Input value as name=value (repeatable), for example --input package=Newtonsoft.Json |
| `-v, --vessel <VESSEL>` | Target vessel ID or name (repeatable) |

### armada action status

Show a fleet action run and its targets

```
armada action status <run>
```

| Argument or option | What it does |
|---|---|
| `run` | Fleet action run ID (far_ prefix) |

## armada artifact

Manage artifacts: files that are not commits

### armada artifact get

Download an artifact to a file or to standard output

```
armada artifact get <ID> [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Artifact id (atf_ prefix) |
| `--force` | Replace the file if it exists |
| `-o, --output <FILE>` | File to write to, or - for standard output (default: the artifact's name in this directory) |

### armada artifact list

List artifacts (--mission &lt;id> for one mission's)

```
armada artifact list [options]
```

| Argument or option | What it does |
|---|---|
| `--mission <ID>` | Only artifacts of this mission (msn_ prefix) |

### armada artifact put

Store a file as an artifact

```
armada artifact put <FILE> [options]
```

| Argument or option | What it does |
|---|---|
| `FILE` | File to store, or - for standard input (then give --name) |
| `--media-type <TYPE>` | Media type (default: from the name) |
| `--mission <ID>` | Mission it belongs to (msn_ prefix) |
| `--name <NAME>` | Name of the artifact (default: the file's name) |
| `--retention-days <DAYS>` | Days to keep it (default: until it is deleted) |

## armada audit

Records of what was done

### armada audit agents

List what employees did, with the authority or approval behind each act

```
armada audit agents [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--decision <DECISION>` | Only acts with this decision: Allowed, NeedsApproval or Refused |
| `--employee <EMPLOYEE>` | Only acts of this employee (emp_ prefix, or its name) |
| `--hours <HOURS>` | Only acts of the last so many hours |
| `--lineage <ID>` | Only acts of this lineage (lin_ prefix) |
| `--mission <ID>` | Only acts of this mission (msn_ prefix) |
| `--reads` | List reads too |
| `--tool <NAME>` | Only calls of this tool |

## armada authority

What employees may do without asking

### armada authority grant

Let an employee do something without asking

```
armada authority grant <name> <kind> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `kind` | Kind of authority, for example Dispatch, Land, OpenPullRequest, Hire, ActForTeam or UseChat (write first in a chat channel) |
| `--after-untrusted` | PostOutward only: a run that has read text from strangers may still post, with no person reading the post first. Needs named channels and --rate |
| `--days <DAYS>` | Days until it ends (default: it does not) |
| `--delegable` | The employee may hand it down to those below it |
| `--depth <N>` | Most levels it may have below it |
| `--dry-run` | Say what the employee could do with it, and change nothing |
| `--headcount <N>` | Most employees it may have below it |
| `--parallel <N>` | Most pieces of work at once under it |
| `--rate <VALUE>` | PostOutward and UseChat: most posts an hour on each channel |
| `--reason <TEXT>` | Why. It is recorded |
| `--retune-hours <HOURS>` | For Retune: the period --retunes counts over, in hours (default 24) |
| `--retunes <N>` | For Retune: most retunes it may make in its team per period |
| `--scope <KIND=VALUE>` | Where or over what it holds, as Kind=value: Vessel=my-app, Fleet=core, Captain=c1, Pipeline=Reviewed. Vessel=* means everywhere. For UseChat: "Channel=#builds", or Channel=acme for every linked channel of the connection acme. Repeat it |
| `--trial-required` | For Retune: every retune must be tried on a share of the work first |

```bash
armada authority grant Product dispatch --scope Vessel=my-app --dry-run
```

### armada authority revoke

Take authority back, with everything handed down from it

```
armada authority revoke <name> <id> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `id` | Authority item (aui_ prefix), as armada authority show lists it |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada authority show

Show what an employee may do without asking, and the items behind it

```
armada authority show <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

## armada auto-approve

Whether employees' requests to run or store commands on your hosts are approved at once (off unless you turn it on)

### armada auto-approve list

Show whether it is on, for whom, and what it approved

```
armada auto-approve list
```

### armada auto-approve on

Approve at once, in your name, an employee's requests to run or store commands (asks for your password)

```
armada auto-approve on [options]
```

| Argument or option | What it does |
|---|---|
| `--check-commands` | Run checks with a command of their own |
| `--employee <VALUE>` | Approve the requests of this employee (name or emp_ id) |
| `--everyone` | Approve the requests of every employee of this tenant |
| `--fleet-action-commands` | Run fleet actions that run a command |
| `--reason <VALUE>` | A note on why, kept with it |
| `--store-commands` | Store commands that Armada runs later on your hosts (workflow profiles, vessels, fleet actions, tool servers, registries, merge entries) |
| `--team <VALUE>` | Approve the requests of this employee and everyone below it (name or emp_ id) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada auto-approve on --employee Builder --store-commands --reason "Build scripts change often"
```

### armada auto-approve revoke

Stop approving them at once; they wait for a person again

```
armada auto-approve revoke <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Standing approval (sap_ prefix), as armada auto-approve list shows it |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

## armada backlog

Manage backlog items

### armada backlog create

Create a backlog item

```
armada backlog create [options]
```

| Argument or option | What it does |
|---|---|
| `--acceptance <TEXT>` | Acceptance criterion (repeatable) |
| `--backlog-state <STATE>` | Backlog state: Inbox, Triaged, Refining, ReadyForPlanning, ReadyForDispatch, Dispatched |
| `--blocked-by <ITEM>` | Backlog item ID (obj_) that blocks this one (repeatable) |
| `--category <CATEGORY>` | Free-form category |
| `--constraint <TEXT>` | Rollout constraint (repeatable) |
| `-d, --description <TEXT>` | Backlog item description |
| `--due-utc <DATE>` | Due date, UTC (yyyy-MM-dd or ISO 8601) |
| `--effort <EFFORT>` | Effort estimate: XS, S, M, L, XL |
| `--evidence <TEXT>` | Evidence link (repeatable) |
| `--fleet <FLEET>` | Fleet ID (repeatable) |
| `--kind <KIND>` | Kind: Feature, Bug, Refactor, Research, Chore, Initiative |
| `--non-goal <TEXT>` | Non-goal (repeatable) |
| `--owner <OWNER>` | Owner (person or team) |
| `--parent <ITEM>` | Parent backlog item ID (obj_) |
| `--pipeline <PIPELINE>` | Suggested pipeline ID |
| `--priority <PRIORITY>` | Priority: P0, P1, P2, P3 |
| `--rank <RANK>` | Rank in the backlog (lower sorts first) |
| `--status <STATUS>` | Status: Draft, Scoped, Planned, InProgress, Released, Deployed, Completed, Blocked, Cancelled |
| `--summary <TEXT>` | Refinement summary |
| `--tag <TAG>` | Tag (repeatable) |
| `--target-version <VERSION>` | Target release version |
| `-t, --title <TITLE>` | Backlog item title |
| `--vessel <VESSEL>` | Vessel ID (repeatable) |

```bash
armada backlog create --title "Improve release rollback"
armada backlog create --title "Import customer incidents" --priority P1 --backlog-state ReadyForPlanning
```

### armada backlog delete

Delete a backlog item

```
armada backlog delete <backlog> [options]
```

| Argument or option | What it does |
|---|---|
| `backlog` | Backlog item ID (obj_) or title |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada backlog delete obj_abc123
```

### armada backlog list

List backlog items

```
armada backlog list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--backlog-state <STATE>` | Filter by backlog state: Inbox, Triaged, Refining, ReadyForPlanning, ReadyForDispatch, Dispatched |
| `--effort <EFFORT>` | Filter by effort: XS, S, M, L, XL |
| `--fleet <FLEET>` | Filter by fleet ID |
| `--kind <KIND>` | Filter by kind: Feature, Bug, Refactor, Research, Chore, Initiative |
| `--owner <OWNER>` | Filter by owner |
| `--priority <PRIORITY>` | Filter by priority: P0, P1, P2, P3 |
| `-s, --search <TEXT>` | Search text |
| `--status <STATUS>` | Filter by status: Draft, Scoped, Planned, InProgress, Released, Deployed, Completed, Blocked, Cancelled |
| `--target-version <VERSION>` | Filter by target version |
| `--vessel <VESSEL>` | Filter by vessel ID |

```bash
armada backlog list
armada backlog list --backlog-state ReadyForPlanning
```

### armada backlog reorder

Update the rank of a backlog item

```
armada backlog reorder <backlog> [options]
```

| Argument or option | What it does |
|---|---|
| `backlog` | Backlog item ID (obj_) or title |
| `-r, --rank <RANK>` | New rank (lower sorts first) |

```bash
armada backlog reorder obj_abc123 --rank 10
```

### armada backlog show

Show backlog item details (accepts ID or title)

```
armada backlog show <backlog>
```

| Argument or option | What it does |
|---|---|
| `backlog` | Backlog item ID (obj_) or title |

```bash
armada backlog show obj_abc123
```

### armada backlog update

Update a backlog item

```
armada backlog update <backlog> [options]
```

| Argument or option | What it does |
|---|---|
| `backlog` | Backlog item ID (obj_) or title |
| `--acceptance <TEXT>` | Acceptance criterion (repeatable) |
| `--backlog-state <STATE>` | Backlog state: Inbox, Triaged, Refining, ReadyForPlanning, ReadyForDispatch, Dispatched |
| `--blocked-by <ITEM>` | Backlog item ID (obj_) that blocks this one (repeatable) |
| `--category <CATEGORY>` | Free-form category |
| `--constraint <TEXT>` | Rollout constraint (repeatable) |
| `-d, --description <TEXT>` | Backlog item description |
| `--due-utc <DATE>` | Due date, UTC (yyyy-MM-dd or ISO 8601) |
| `--effort <EFFORT>` | Effort estimate: XS, S, M, L, XL |
| `--evidence <TEXT>` | Evidence link (repeatable) |
| `--fleet <FLEET>` | Fleet ID (repeatable) |
| `--kind <KIND>` | Kind: Feature, Bug, Refactor, Research, Chore, Initiative |
| `--non-goal <TEXT>` | Non-goal (repeatable) |
| `--owner <OWNER>` | Owner (person or team) |
| `--parent <ITEM>` | Parent backlog item ID (obj_) |
| `--pipeline <PIPELINE>` | Suggested pipeline ID |
| `--priority <PRIORITY>` | Priority: P0, P1, P2, P3 |
| `--rank <RANK>` | Rank in the backlog (lower sorts first) |
| `--status <STATUS>` | Status: Draft, Scoped, Planned, InProgress, Released, Deployed, Completed, Blocked, Cancelled |
| `--summary <TEXT>` | Refinement summary |
| `--tag <TAG>` | Tag (repeatable) |
| `--target-version <VERSION>` | Target release version |
| `-t, --title <TITLE>` | Backlog item title |
| `--vessel <VESSEL>` | Vessel ID (repeatable) |

```bash
armada backlog update obj_abc123 --owner "delivery-team" --target-version "0.8.1"
```

## armada battery

Fixture battery runs

### armada battery cancel

Cancel a battery run (cancels its open mission, releases its dock)

```
armada battery cancel <run> [options]
```

| Argument or option | What it does |
|---|---|
| `run` | Battery run ID (bat_ prefix) |
| `--reason <VALUE>` | Reason recorded on the run (at most 500 characters) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada battery cancel bat_example --reason "Wrong pack"
```

### armada battery minimum

Show or set the share of planted defects a reviewer must have found, by tier of the work

```
armada battery minimum [options]
```

| Argument or option | What it does |
|---|---|
| `--economy <VALUE>` | Percent of the planted defects for Economy work, 0 to 100, or off |
| `--premium <VALUE>` | Percent of the planted defects for Premium work, 0 to 100, or off |
| `--standard <VALUE>` | Percent of the planted defects for Standard work, 0 to 100, or off |

```bash
armada battery minimum
armada battery minimum --premium 80 --economy off
```

### armada battery report

Show the latest reliability gate report (or one by ID)

```
armada battery report [report]
```

| Argument or option | What it does |
|---|---|
| `report` | Gate report ID (gate- prefix); omit for the latest |

```bash
armada battery report
armada battery report gate-example
```

### armada battery reviewers

Measure which planted defects the employees that check work catch. Shows what runs, then asks

```
armada battery reviewers [options]
```

| Argument or option | What it does |
|---|---|
| `--captain <VALUE>` | Captain name or ID, repeatable. Without it, the captains they use |
| `--dry-run` | Show what runs and roughly what it uses, and start nothing |
| `--employee <VALUE>` | Employee name or ID, repeatable. Without it, every employee that checks work |
| `--runs <VALUE>` | Runs of each change, 1 to 10 (default 3). More give a surer result and use more |
| `-y, --yes` | Start without asking |

```bash
armada battery reviewers --dry-run
armada battery reviewers --employee "Code Reviewer" --runs 5
```

### armada battery runs

List battery runs (--status, --captain)

```
armada battery runs [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--captain <VALUE>` | Captain filter (cpt_ prefix) |
| `--status <VALUE>` | Status filter: Queued, Running, Completed, Failed or Cancelled |

## armada blackbox

Mission and voyage black box: failure records, briefs, evidence, and recovery

### armada blackbox backfill

Backfill entries for past failures

```
armada blackbox backfill [options]
```

| Argument or option | What it does |
|---|---|
| `--max <COUNT>` | Most subjects to scan |
| `--since <WHEN>` | Backfill failures since: a duration (30d) or a date (default the server's window) |

```bash
armada blackbox backfill --since 30d
```

### armada blackbox bundle

Build the maintainer bundle (up to 50 entries by fingerprint)

```
armada blackbox bundle [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--before <WHEN>` | Captured before: a duration (30d) or a date (2026-09-01) |
| `--captain <ID>` | Captain ID |
| `--fingerprint <FINGERPRINT>` | Failure fingerprint |
| `--format <FORMAT>` | Format: markdown (default) or json |
| `--kind <KIND>` | Failure kind (for example LandingConflict, TestFail, Timeout) |
| `--max <COUNT>` | Most entries (1 to 50, default 50) |
| `--mission <ID>` | Mission ID |
| `-o, --output <FILE>` | Output file (default stdout) |
| `--phase <PHASE>` | Phase (for example Landing, Execution, Dispatch) |
| `--pinned` | Only pinned entries |
| `--redact-hosts` | Strip host paths |
| `--resolution <RESOLUTION>` | Resolution: Open, Resolved, Duplicate, WontFix, ArmadaFixed |
| `--since <WHEN>` | Captured since: a duration (30d, 12h, 2w) or a date (2026-09-01) |
| `--step <STEP>` | Step (for example DirtyCheckout) |
| `--triage <TRIAGE>` | Triage: UserConfig, MissionBrief, Transient, ArmadaDefect, External, Unknown |
| `--vessel <ID>` | Vessel ID |
| `--voyage <ID>` | Voyage ID |

```bash
armada blackbox bundle --triage ArmadaDefect -o bundle.md
```

### armada blackbox cascade

Show a voyage's cascade graph (alias of voyage cascade)

```
armada blackbox cascade <voyageId>
```

| Argument or option | What it does |
|---|---|
| `voyageId` | Voyage ID (vyg_) |

```bash
armada blackbox cascade vyg_abc123
```

### armada blackbox cat

Print an evidence object (or a byte range) to stdout

```
armada blackbox cat <id> <name> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `name` | Object name (see armada blackbox objects) |
| `--length <BYTES>` | Bytes to read (default the rest, at most 1 MB per request) |
| `--offset <BYTES>` | Byte offset (default 0) |

```bash
armada blackbox cat bbx_abc123 evidence/git-status.txt --offset 0 --length 65536
```

### armada blackbox delete

Delete entries and their evidence

```
armada blackbox delete <ids> [options]
```

| Argument or option | What it does |
|---|---|
| `ids` | Black box entry IDs (bbx_) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada blackbox diff

Show what changed between two entries

```
armada blackbox diff <id> <otherId>
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `otherId` | The other black box entry ID (bbx_) to compare with |

```bash
armada blackbox diff bbx_abc123 bbx_def456
```

### armada blackbox download

Download an entry as a .zip

```
armada blackbox download <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `-o, --output <FILE>` | Output file (default the server's file name in the current directory) |

```bash
armada blackbox download bbx_abc123 -o failure.zip
```

### armada blackbox export-fixture

Export an entry as a sanitized regression fixture

```
armada blackbox export-fixture <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--name <NAME>` | Fixture name (default derived from the entry) |
| `-o, --output <DIR>` | Output directory (default src/Test.Shared/Fixtures/BlackBox when run inside the Armada repository) |

```bash
armada blackbox export-fixture bbx_abc123 --name land-003-example
```

### armada blackbox gaps

List Armada resilience gaps (handoff and landing failures triaged ArmadaDefect, by fingerprint)

```
armada blackbox gaps [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--phase <PHASE>` | Phase (Handoff, Landing, MergeQueue, Recovery, Provision, Completion, Review) |
| `--resolution <RESOLUTION>` | Resolution: Open, Resolved, Duplicate, WontFix, ArmadaFixed |
| `--since <WHEN>` | Only failures since a duration (30d, 12h) or a date (2026-09-01) |
| `--vessel <VESSEL>` | Only this vessel (vsl_ ID) |

```bash
armada blackbox gaps --phase Landing --since 30d
```

### armada blackbox gc

Run garbage collection now (--dry-run reports what would go)

```
armada blackbox gc [options]
```

| Argument or option | What it does |
|---|---|
| `--dry-run` | Report what garbage collection would remove without deleting anything |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada blackbox gc --dry-run
```

### armada blackbox list

List black box entries, newest first

```
armada blackbox list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--before <WHEN>` | Captured before: a duration (30d) or a date (2026-09-01) |
| `--captain <ID>` | Captain ID |
| `--fingerprint <FINGERPRINT>` | Failure fingerprint |
| `--kind <KIND>` | Failure kind (for example LandingConflict, TestFail, Timeout) |
| `--mission <ID>` | Mission ID |
| `--phase <PHASE>` | Phase (for example Landing, Execution, Dispatch) |
| `--pinned` | Only pinned entries |
| `--resolution <RESOLUTION>` | Resolution: Open, Resolved, Duplicate, WontFix, ArmadaFixed |
| `--since <WHEN>` | Captured since: a duration (30d, 12h, 2w) or a date (2026-09-01) |
| `--step <STEP>` | Step (for example DirtyCheckout) |
| `--triage <TRIAGE>` | Triage: UserConfig, MissionBrief, Transient, ArmadaDefect, External, Unknown |
| `--vessel <ID>` | Vessel ID |
| `--voyage <ID>` | Voyage ID |

```bash
armada blackbox list --vessel vsl_abc123 --triage ArmadaDefect --since 30d
```

### armada blackbox nearby

List the successful landings near a failure that touched the same files

```
armada blackbox nearby <id>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |

### armada blackbox note

Add a note to an entry

```
armada blackbox note <id> <text>
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `text` | Note text |

```bash
armada blackbox note bbx_abc123 "Checked the dock by hand"
```

### armada blackbox objects

List an entry's evidence objects

```
armada blackbox objects <id>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |

### armada blackbox pin

Pin entries (kept by garbage collection)

```
armada blackbox pin <ids>
```

| Argument or option | What it does |
|---|---|
| `ids` | Black box entry IDs (bbx_) |

### armada blackbox purge

Purge entries by filter (dry run unless --execute)

```
armada blackbox purge [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--before <WHEN>` | Captured before: a duration (30d) or a date (2026-09-01) |
| `--captain <ID>` | Captain ID |
| `--execute` | Delete the matching entries (asks to confirm; --yes skips the question) |
| `--fingerprint <FINGERPRINT>` | Failure fingerprint |
| `--include-pinned` | Include pinned entries |
| `--kind <KIND>` | Failure kind (for example LandingConflict, TestFail, Timeout) |
| `--max <COUNT>` | Most entries to purge in one run (server default 10000) |
| `--mission <ID>` | Mission ID |
| `--phase <PHASE>` | Phase (for example Landing, Execution, Dispatch) |
| `--pinned` | Only pinned entries |
| `--resolution <RESOLUTION>` | Resolution: Open, Resolved, Duplicate, WontFix, ArmadaFixed |
| `--since <WHEN>` | Captured since: a duration (30d, 12h, 2w) or a date (2026-09-01) |
| `--step <STEP>` | Step (for example DirtyCheckout) |
| `--triage <TRIAGE>` | Triage: UserConfig, MissionBrief, Transient, ArmadaDefect, External, Unknown |
| `--vessel <ID>` | Vessel ID |
| `--voyage <ID>` | Voyage ID |
| `-y, --yes` | Confirm without asking (required with --execute when not interactive) |

```bash
armada blackbox purge --vessel vsl_abc123 --before 2026-09-01
armada blackbox purge --vessel vsl_abc123 --before 2026-09-01 --execute
```

### armada blackbox recover

Run a recovery path (dry run unless --execute)

```
armada blackbox recover <id> <pathId> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `pathId` | Recovery path ID (see armada blackbox show) |
| `--acknowledge-data-loss` | Acknowledge that the path can lose work (required for a path marked dataLossRisk) |
| `--execute` | Run the path after the dry run (asks to confirm; --yes skips the question) |
| `-y, --yes` | Confirm without asking (required with --execute when not interactive) |

```bash
armada blackbox recover bbx_abc123 rp1
armada blackbox recover bbx_abc123 rp1 --execute
```

### armada blackbox recovery-stats

Show recovery path success rates

```
armada blackbox recovery-stats [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--rule <RULE>` | Only this rule (for example BBX-LAND-001) |
| `--vessel <VESSEL>` | Only this vessel (vsl_ ID) |

```bash
armada blackbox recovery-stats --rule BBX-LAND-001
```

### armada blackbox resolve

Resolve an entry

```
armada blackbox resolve <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--link <LINK>` | Link (a mission ID, commit, or URL) |
| `--note <TEXT>` | Resolution note |
| `--resolution <RESOLUTION>` | Resolution: Resolved, Duplicate, WontFix, ArmadaFixed, Open |

```bash
armada blackbox resolve bbx_abc123 --resolution Resolved --note "Fixed the checkout"
```

### armada blackbox retention

Show the retention policy, usage, and garbage collection runs

```
armada blackbox retention
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada blackbox show

Show the black box entry of a mission, voyage, or entry ID

```
armada blackbox show <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--brief` | Print only the Markdown FIX THIS brief to stdout (pipe it: \| pbcopy) |
| `--redact-hosts` | Strip host paths from the brief |

```bash
armada blackbox show msn_abc123
armada blackbox show msn_abc123 --brief
armada blackbox show bbx_abc123 --json
```

### armada blackbox storage

Black box storage target

#### armada blackbox storage migrate

Migrate objects to another storage target

```
armada blackbox storage migrate [options]
```

| Argument or option | What it does |
|---|---|
| `--batch-size <COUNT>` | Entries per batch |
| `--delete-source` | Delete each source copy once its copy is verified (default: keep the source) |
| `--from <TARGET>` | Source storage (default every other target) |
| `--to <TARGET>` | Target storage: Database, Disk, S3, AzureBlob, GoogleCloud, Cifs, Nfs |

```bash
armada blackbox storage migrate --to Disk
```

#### armada blackbox storage migration

Show a storage migration job

```
armada blackbox storage migration <id>
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |

#### armada blackbox storage status

Show the storage target, health, and usage

```
armada blackbox storage status
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada blackbox timeline

Show an entry's combined timeline (oldest first)

```
armada blackbox timeline <id> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--newest-first` | Newest first (default oldest first) |

```bash
armada blackbox timeline bbx_abc123 --max-results 50
```

### armada blackbox unpin

Unpin entries

```
armada blackbox unpin <ids>
```

| Argument or option | What it does |
|---|---|
| `ids` | Black box entry IDs (bbx_) |

## armada brief

Briefs: what a root executive reports to its owner

### armada brief show

Show a brief, the newest when no id is given

```
armada brief show [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Brief ID (rpt_ prefix); the newest brief you may read when left out |
| `--executive <VALUE>` | The newest brief of this executive (emp_ prefix) |

## armada budget

Limit what work uses; nothing is limited until you set one

### armada budget clear

Remove a budget

```
armada budget clear <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Budget ID (bdg_...) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada budget list

List the budgets people set, with how much is used

```
armada budget list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada budget set

Set a budget, or change the limit of one that is there

```
armada budget set <scope> [id] [options]
```

| Argument or option | What it does |
|---|---|
| `scope` | What it counts: employee, subtree (an employee with everyone below it), lineage or tenant |
| `id` | Employee (emp_...) or lineage (lin_...) ID; leave it out for the tenant |
| `--action <ACTION>` | When it is used up: warn (one notice) or freeze (the work waits until a person releases it) |
| `--allowance <PERCENT>` | Limit in percent of a login's usage window; needs --login |
| `--cost <DOLLARS>` | Limit in US dollars; an estimate where the vendor reports no cost |
| `--login <ID>` | Runtime login (rlg_...) whose window --allowance follows |
| `--period <PERIOD>` | When it starts again at zero (UTC): day, week, month or total (never); with --allowance, fivehours or week |
| `--reason <TEXT>` | Why, for the people who read it later |
| `--tokens <COUNT>` | Limit in tokens |

```bash
armada budget set tenant --cost 200 --period month --action warn
armada budget set subtree emp_abc123 --tokens 5000000 --period week --action freeze
```

## armada captain

Manage captains (agents)

### armada captain add

Recruit a new captain

```
armada captain add <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the captain |
| `--active` | Whether the captain may accept new work (true or false) |
| `--first-response-timeout <SECONDS>` | Seconds to wait for an attempt's first output (1 to 1800), or inherit to clear |
| `--login <LOGIN>` | Runtime login the captain runs as (ID or name); omit for the host default login |
| `-m, --model <MODEL>` | Optional model override |
| `--model-endpoint <URL>` | Managed inference endpoint ID for an API captain |
| `--mux-adapter-type <TYPE>` | Mux adapter type override |
| `--mux-approval-policy <POLICY>` | Mux approval policy override |
| `--mux-base-url <URL>` | Mux base URL override |
| `--mux-endpoint <URL>` | Named Mux endpoint |
| `--mux-max-tokens <N>` | Mux max tokens override |
| `--mux-system-prompt-path <PATH>` | Mux system prompt file path |
| `--mux-temperature <VALUE>` | Mux temperature override |
| `--overrun-action <ACTION>` | On overrun: reroute, warn or fail, or inherit to clear |
| `-r, --runtime <RUNTIME>` | Agent runtime (claude, codex, gemini, antigravity or agy, cursor, mux, opencode, pi, api, custom; unknown values are rejected) |
| `--stage-budget <MINUTES>` | Minutes a stage may run across relaunches (1 to 1440), or inherit to clear |

### armada captain list

List all captains

```
armada captain list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--login <LOGIN>` | Only captains bound to this runtime login (ID or name) |

### armada captain remove

Remove a captain (accepts name or ID)

```
armada captain remove <captain> [options]
```

| Argument or option | What it does |
|---|---|
| `captain` | Captain name or ID |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada captain stop

Recall a captain (accepts name or ID)

```
armada captain stop <captain> [options]
```

| Argument or option | What it does |
|---|---|
| `captain` | Captain name or ID |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada captain update

Update an existing captain

```
armada captain update <captain> [options]
```

| Argument or option | What it does |
|---|---|
| `captain` | Captain name or ID |
| `--active` | Whether the captain may accept new work (true or false) |
| `--first-response-timeout <SECONDS>` | Seconds to wait for an attempt's first output (1 to 1800), or inherit to clear |
| `--host-default` | Return the captain to the host default login (clears --login) |
| `--login <LOGIN>` | Bind the captain to this runtime login (ID or name) |
| `-m, --model <MODEL>` | Updated model override |
| `--model-endpoint <URL>` | Managed inference endpoint ID for an API captain |
| `--mux-adapter-type <TYPE>` | Mux adapter type override |
| `--mux-approval-policy <POLICY>` | Mux approval policy override |
| `--mux-base-url <URL>` | Mux base URL override |
| `--mux-endpoint <URL>` | Named Mux endpoint |
| `--mux-max-tokens <N>` | Mux max tokens override |
| `--mux-system-prompt-path <PATH>` | Mux system prompt file path |
| `--mux-temperature <VALUE>` | Mux temperature override |
| `-n, --name <NAME>` | Updated captain name |
| `--overrun-action <ACTION>` | On overrun: reroute, warn or fail, or inherit to clear |
| `-r, --runtime <RUNTIME>` | Updated runtime (claude, codex, gemini, antigravity or agy, cursor, mux, opencode, pi, api, custom; unknown values are rejected) |
| `--stage-budget <MINUTES>` | Minutes a stage may run across relaunches (1 to 1440), or inherit to clear |

## armada chat

Slack and Microsoft Teams: talk to executives there, and follow what employees do

### armada chat connection

The Slack workspaces and Teams bots Armada is connected to

#### armada chat connection add

Connect Slack or Teams; its tokens are typed without echo or read from files

```
armada chat connection add <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name of the connection |
| `--app-id <ID>` | Teams: application (client) ID of the app registration |
| `--app-token-file <PATH>` | Slack: read the app-level token (xapp-) from this file. Without it the token is asked for without echo |
| `--bot-token-file <PATH>` | Slack: read the bot token (xoxb-) from this file. Without it the token is asked for without echo |
| `--client-secret-file <PATH>` | Teams: read the client secret from this file. Without it the secret is asked for without echo |
| `--delivery <WAY>` | Teams: Https (recommended) or Socket, a preview of Microsoft for new bots that needs no public address |
| `--provider <SERVICE>` | Slack or Teams |
| `--secret-expires <DATE>` | Teams: the day the client secret ends, as Microsoft Entra shows it. Armada warns before that day |
| `--tenant-id <ID>` | Teams: directory (tenant) ID of the app registration |

```bash
armada chat connection add acme --provider Slack
armada chat connection add contoso --provider Teams --tenant-id <id> --app-id <id> --client-secret-file ./secret.txt
```

#### armada chat connection list

List connections and how they stand

```
armada chat connection list
```

#### armada chat connection remove

Remove a connection, its links and its linked accounts; conversations stay

```
armada chat connection remove <CONNECTION> [options]
```

| Argument or option | What it does |
|---|---|
| `CONNECTION` | Connection: its name or ID (chc_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

#### armada chat connection show

Show a connection: how it stands, and what helps

```
armada chat connection show <CONNECTION>
```

| Argument or option | What it does |
|---|---|
| `CONNECTION` | Connection: its name or ID (chc_ prefix) |

#### armada chat connection update

Change a connection, turn it on or off, or replace its credentials

```
armada chat connection update <CONNECTION> [options]
```

| Argument or option | What it does |
|---|---|
| `CONNECTION` | Connection: its name or ID (chc_ prefix) |
| `--app-id <ID>` | Teams: application (client) ID of the app registration |
| `--app-token-file <PATH>` | Slack: read the app-level token (xapp-) from this file. Without it the token is asked for without echo |
| `--bot-token-file <PATH>` | Slack: read the bot token (xoxb-) from this file. Without it the token is asked for without echo |
| `--client-secret-file <PATH>` | Teams: read the client secret from this file. Without it the secret is asked for without echo |
| `--delivery <WAY>` | Teams: Https (recommended) or Socket, a preview of Microsoft for new bots that needs no public address |
| `--enabled` | Whether Armada reads and posts there (true or false) |
| `--name <NAME>` | New name |
| `--replace-credentials` | Ask for new tokens, or the new client secret, without echo |
| `--secret-expires <DATE>` | Teams: the day the client secret ends, as Microsoft Entra shows it. Armada warns before that day |
| `--tenant-id <ID>` | Teams: directory (tenant) ID of the app registration |

### armada chat link

The channels Armada works in, and what each is for

#### armada chat link add

Link a channel to an executive, a team, a piece of work or Needs You

```
armada chat link add <CONNECTION> <CHANNEL> [options]
```

| Argument or option | What it does |
|---|---|
| `CONNECTION` | Connection: its name or ID (chc_ prefix) |
| `CHANNEL` | The channel's link as the chat copies it, its ID, the name of a Slack channel in quotes ("#builds"), or 'direct' for direct messages to the app |
| `--answer-kind <KIND>` | NeedsYou: a kind of Needs You that can be answered in chat (review, deployment_approval, proposal, cli_permission: Deny; landing_failed: Retry landing, Cancel the work; failed: Restart; wake_attention: Resume, Pause); repeat for more. 'none' lets nobody answer from chat. Every approval stays in Armada |
| `--employee <EMPLOYEE>` | Employee: the executive of an Office, or the head of the team of a TeamFeed |
| `--kind <KIND>` | What it is for: Office (talk to an executive), TeamFeed, Lineage or NeedsYou |
| `--lineage <ID>` | Lineage to follow (lin_ prefix) |
| `--listen <WHICH>` | Mentions (only messages that mention the app, the default) or Everything (what else is written wakes it, a few messages at a time) |
| `--outside-people` | Whether people from outside the organization read the channel (true or false) |
| `--outsiders-may-wake` | Whether messages of people who have not linked an account wake the executive (true or false). It reads them as information, never as an order |
| `--person <PERSON>` | Only this person may write there: an email or user ID; repeat for more. 'everybody' lets everyone who linked an account write |
| `--show <HOW>` | Summaries (the first lines, the default) or Full |

```bash
armada chat link add acme https://acme.slack.com/archives/C0123456789 --kind Office --employee Ava
armada chat link add acme direct --kind NeedsYou
```

#### armada chat link list

List linked channels

```
armada chat link list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--connection <CONNECTION>` | Only the channels of this connection: its name or ID |
| `--employee <EMPLOYEE>` | Only the channels tied to this employee: its name or ID |

#### armada chat link remove

Remove the link of a channel; conversations stay

```
armada chat link remove <LINK> [options]
```

| Argument or option | What it does |
|---|---|
| `LINK` | Link: its ID (chl_ prefix) or the name of its channel |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

#### armada chat link show

Show a linked channel

```
armada chat link show <LINK>
```

| Argument or option | What it does |
|---|---|
| `LINK` | Link: its ID (chl_ prefix) or the name of its channel |

#### armada chat link test

Post a short test and say whether it arrived

```
armada chat link test <LINK>
```

| Argument or option | What it does |
|---|---|
| `LINK` | Link: its ID (chl_ prefix) or the name of its channel |

#### armada chat link update

Change a linked channel, or turn it on or off

```
armada chat link update <LINK> [options]
```

| Argument or option | What it does |
|---|---|
| `LINK` | Link: its ID (chl_ prefix) or the name of its channel |
| `--answer-kind <KIND>` | NeedsYou: a kind of Needs You that can be answered in chat (review, deployment_approval, proposal, cli_permission: Deny; landing_failed: Retry landing, Cancel the work; failed: Restart; wake_attention: Resume, Pause); repeat for more. 'none' lets nobody answer from chat. Every approval stays in Armada |
| `--employee <EMPLOYEE>` | Employee: the executive of an Office, or the head of the team of a TeamFeed |
| `--enabled` | Whether Armada reads and posts there (true or false) |
| `--lineage <ID>` | Lineage to follow (lin_ prefix) |
| `--listen <WHICH>` | Mentions (only messages that mention the app, the default) or Everything (what else is written wakes it, a few messages at a time) |
| `--outside-people` | Whether people from outside the organization read the channel (true or false) |
| `--outsiders-may-wake` | Whether messages of people who have not linked an account wake the executive (true or false). It reads them as information, never as an order |
| `--person <PERSON>` | Only this person may write there: an email or user ID; repeat for more. 'everybody' lets everyone who linked an account write |
| `--show <HOW>` | Summaries (the first lines, the default) or Full |

```bash
armada chat link update direct --answer-kind failed --answer-kind landing_failed
```

### armada chat manifest

Print or save what creates the app at Slack, or the app package of Teams

```
armada chat manifest <SERVICE> [options]
```

| Argument or option | What it does |
|---|---|
| `SERVICE` | Slack or Teams |
| `--address <URL>` | Teams: the public https address of this Admiral, when the server does not know it |
| `--app-id <ID>` | Teams, before there is a connection: application (client) ID of the app registration |
| `--connection <CONNECTION>` | Teams: the connection the app is for, by name or ID. Then the messaging endpoint is complete |
| `-f, --force` | Replace the file when it exists |
| `--name <NAME>` | What the app is called there (default Armada) |
| `-o, --output <PATH>` | Save it: the manifest, or for a path that ends in .zip the app package of Teams |

```bash
armada chat manifest Slack
armada chat manifest Teams --connection contoso --output armada-teams.zip
```

### armada chat person

Which chat account acts as which person

#### armada chat person link

Link your own account: prints a code that you send to the app

```
armada chat person link <CONNECTION>
```

| Argument or option | What it does |
|---|---|
| `CONNECTION` | Connection: its name or ID (chc_ prefix) |

#### armada chat person list

List your linked accounts; an administrator sees all

```
armada chat person list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--connection <CONNECTION>` | Only the accounts of this connection: its name or ID |

#### armada chat person unlink

Unlink an account; it counts as a stranger at once

```
armada chat person unlink <ACCOUNT> [options]
```

| Argument or option | What it does |
|---|---|
| `ACCOUNT` | Linked account: its ID (chp_ prefix) or its name in the chat |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada chat post

What Armada posted

#### armada chat post list

List posts, and why one waits or was not delivered

```
armada chat post list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--connection <CONNECTION>` | Only the posts of this connection: its name or ID |
| `--state <STATE>` | Waiting, Sending, Sent or Undelivered |

## armada config

Manage configuration

### armada config init

Interactive setup (optional; config auto-initializes)

```
armada config init
```

### armada config set

Set a configuration value

```
armada config set <key> <value>
```

| Argument or option | What it does |
|---|---|
| `key` | Configuration key |
| `value` | Value to set |

### armada config show

Display current settings

```
armada config show
```

## armada consult

Questions employees ask each other

### armada consult list

List consults, newest first

```
armada consult list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--employee <ID>` | Employee ID that asked or answered |
| `--status <STATE>` | Queued, Running, Answered, Unanswered, Failed or Cancelled (default: all) |

### armada consult show

Show a consult with its answer

```
armada consult show <consult>
```

| Argument or option | What it does |
|---|---|
| `consult` | Consult ID (cns_...) |

## armada deps

Show what the vessels of a fleet use from each other

### armada deps show

Show which vessels of a fleet use what another vessel publishes

```
armada deps show <fleet> [options]
```

| Argument or option | What it does |
|---|---|
| `fleet` | Fleet name or ID |
| `--scan` | Read the manifests of the fleet's vessels again first |

## armada diff

Show diff of a mission's changes

```
armada diff [mission]
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |

```bash
armada diff msn_abc123
armada diff "Add validation"
```

## armada directory

The directory: find employees by duty, skill, tag or words

### armada directory search

Find employees, with how to reach each

```
armada directory search [text] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `text` | Words that must all appear in the name, handle, title or description |
| `--duty <DUTY>` | A duty, such as Build or Judge |
| `--from <EMPLOYEE>` | Show how this employee (ID or name) reaches each match |
| `--skill <SKILL>` | A skill, by ID or name |
| `--tag <TAG>` | A tag: a duty or a skill category |

```bash
armada directory search --duty Judge
armada directory search payments --from "Software Engineer"
```

## armada dispute

Findings two employees disagree about

### armada dispute decide

Decide a dispute

```
armada dispute decide <id> <decision> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | ID of the disputed finding (fnd_ prefix) |
| `decision` | uphold, overrule, amend-plan or amend-specification |
| `--reason <TEXT>` | Why. Both employees read it |

### armada dispute list

List disputes, or show both positions of one

```
armada dispute list [id] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `id` | ID of the disputed finding (fnd_ prefix): show both positions |
| `--status <STATE>` | Only Open, Decided or Cancelled ones |

## armada doctor

Check system health and report issues

```
armada doctor [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--upgrade-check` | Report what the upgrade to 2.0 would move, drop or be unable to keep on this machine. Changes nothing |

## armada employee

Employees: who does the work. Their duties, captain priorities, tier-up ladders and revisions

### armada employee agent-card

An employee's Agent Card: what it says about the employee to other agents

#### armada employee agent-card lint

Check what an employee's Agent Card lacks

```
armada employee agent-card lint <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

```bash
armada employee agent-card lint "Code Reviewer"
```

#### armada employee agent-card set

Write over an employee's Agent Card

```
armada employee agent-card set <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--description <TEXT>` | Description written over the card's; an empty value removes it |
| `--documentation-url <URL>` | Documentation URL (http or https) |
| `--example <SKILL=TEXT>` | An example for a skill, as SKILL=TEXT where SKILL is a skill Id such as duty-build; repeat for more |
| `--hide <SKILL>` | Leave a skill off the card, by its Id; repeat for more |
| `--icon-url <URL>` | Icon URL (http or https) |
| `--reset` | Remove every override, restoring the generated card, before applying the other options |

```bash
armada employee agent-card set "Code Reviewer" --description "Reviews payment changes" --example "duty-judge="Review the retry change""
```

#### armada employee agent-card show

Show an employee's Agent Card; with --json, the card as an A2A client reads it

```
armada employee agent-card show <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

```bash
armada employee agent-card show "Code Reviewer"
```

### armada employee envelope

An employee's envelopes: the largest task it does reliably, per duty and tier or per captain target

#### armada employee envelope set

Set, replace or clear an envelope, or accept the measured one

```
armada employee envelope set <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name |
| `--accept-measured` | Take the measured limits for the duty and tier |
| `--capability <NAME>` | Capability the captain must offer: tools or mcp; repeat for more |
| `--captain <CAPTAIN>` | Run on this captain (ID or name); not strict unless --strict |
| `--clear` | Clear the envelope of the scope |
| `--context <TOKENS>` | Most context tokens the task needs |
| `--duty <DUTY>` | Duty the envelope is for, for example Build; every duty when absent |
| `--files <COUNT>` | Most files changed |
| `--login <LOGIN>` | Run on any captain bound to this runtime login (ID or name); strict unless --no-strict |
| `--model <MODEL>` | With --runtime: only captains that use this model |
| `--no-strict` | Fall back to other captains when no matching captain is free (default for --captain) |
| `--reason <TEXT>` | Why, kept on the record |
| `--runtime <RUNTIME>` | Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict |
| `--steps <COUNT>` | Most steps |
| `--strategy <STRATEGY>` | How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting) |
| `--strict` | Wait for a matching captain instead of falling back (default for --login and --runtime) |
| `--tier <TIER>` | Tier the envelope is for: Economy, Standard or Premium; every tier when absent |

```bash
armada employee envelope set Engineer --duty Build --tier Economy --files 3 --steps 12 --context 32000
armada employee envelope set Engineer --duty Build --tier Economy --accept-measured
```

#### armada employee envelope show

Show an employee's envelopes, with the measured ones beside them

```
armada employee envelope show <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

```bash
armada employee envelope show Engineer
```

### armada employee expose

Set who outside the tree may reach an employee over A2A

```
armada employee expose <name> <exposure>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `exposure` | Who outside the tree may reach the employee over A2A: None, Tenant or Public |

```bash
armada employee expose "Code Reviewer" Tenant
```

### armada employee hire

Hire an employee from a template or a definition; --dry-run prints the preview

```
armada employee hire <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the new employee, unique in the tenant |
| `--captain <ID>` | Preferred captain ID |
| `--dry-run` | Print what the hire would do, and hire nobody |
| `--duty <DUTY>` | A duty: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Manage, Research, Triage, Release, Operate, SecurityReview or Document; repeat for more |
| `--instructions-file <PATH>` | A file whose text is the role's instructions |
| `--manager <NAME>` | Employee ID or name of the manager; with none the employee is at the top of the tree and answers to you |
| `--reason <TEXT>` | Why, kept on revision 1 |
| `--template <TEMPLATE>` | Employee template ID or name (see: armada employee-template list) |
| `--title <TITLE>` | Title, for example Engineering Director |

```bash
armada employee hire "Data Analyst" --template data-analyst --manager emp_... --dry-run
```

### armada employee inbox

Show what was filed for an employee: notes, assignments, escalations and the rest

```
armada employee inbox <name> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name |
| `--kind <VALUE>` | Only items of this kind, for example Escalation or Assignment |
| `--state <VALUE>` | Only items in this state: Pending, Delivered or Done |

```bash
armada employee inbox Chief --state Pending
```

### armada employee ladder

Show or replace an employee's tier-up ladder

```
armada employee ladder <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--clear` | Remove every rung (tier-up then uses the next tier up) |
| `--rung <SPEC>` | Ladder rung as key=value pairs: captain=, login= (ID or name), runtime=, model=, endpoint=, tier= (Economy, Standard, Premium); repeat in order |

```bash
armada employee ladder "Software Engineer" --rung model=qwen3.8,tier=Standard --rung runtime=ClaudeCode,tier=Premium
armada employee ladder "Software Engineer" --clear
```

### armada employee list

List employees

```
armada employee list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada employee lock

Lock an employee, or fields of it, against retuning

```
armada employee lock <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--field <FIELD>` | Field to lock or unlock, for example Ladder; repeat for more; all when absent |
| `--reason <TEXT>` | Why, kept on the record |

```bash
armada employee lock "Code Reviewer" --field Ladder --reason "Tuned by hand"
```

### armada employee memory

An employee's notes: its own, its team's as a manager and its organization's as the root

#### armada employee memory add

Write a note into an employee's memory

```
armada employee memory add <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory add "Software Engineer" --content "Run the linter before committing" --key lint --pin
armada employee memory add CTO --scope Organization --content "Every change needs a test"
```

#### armada employee memory list

List an employee's notes; with --reads, also what its runs read

```
armada employee memory list <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory list "Software Engineer" --reads --pinned
```

#### armada employee memory pin

Pin a note: every prompt of the employees that read it carries it

```
armada employee memory pin <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory pin "Software Engineer" mem_abc
```

#### armada employee memory remove

Delete a note

```
armada employee memory remove <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory remove "Software Engineer" mem_abc
```

#### armada employee memory show

Show one note, with who wrote it and where it came from

```
armada employee memory show <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory show "Software Engineer" mem_abc
```

#### armada employee memory unpin

Unpin a note

```
armada employee memory unpin <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory unpin "Software Engineer" mem_abc
```

#### armada employee memory update

Change a note; refused if it moved on since --expected-version

```
armada employee memory update <name> [memoryId] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `memoryId` | Note ID (mem_ prefix), for show, update, pin, unpin and remove |
| `--content <TEXT>` | Note text |
| `--expected-version <N>` | For update: the version you read; refused if the note moved on. Default: the version stored now |
| `--key <KEY>` | Stable key; a note with the same key in the same scope is replaced |
| `--pin` | Pin the note: every prompt of the employees that read it carries it |
| `--pinned` | List only pinned notes |
| `--reads` | List also what the employee reads: the notes below it, its managers' team notes and its organization's notes |
| `--scope <SCOPE>` | Employee (default), Team (a manager's note for everyone below it) or Organization (the root's note for everyone) |
| `--summary <TEXT>` | One-line summary |
| `--topic <TOPIC>` | Topic, for example code-style |
| `--type <TYPE>` | Episodic, Semantic (default) or Procedural |
| `--untrusted` | The note came from untrusted content (an issue, a pull request, a file, command output) |
| `-y, --yes` | For remove: do not ask (required without a terminal) |

```bash
armada employee memory update "Software Engineer" mem_abc --content "Run lint and tests"
```

### armada employee move

Move an employee, with everyone below it, under another manager; --dry-run shows what it would do

```
armada employee move <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--dry-run` | Show what it would do, and change nothing |
| `--manager <NAME>` | Employee ID or name of the new manager |
| `--reason <TEXT>` | Why, kept on the record |
| `--root` | Make it a root that answers to you |
| `-y, --yes` | Go ahead without asking first |

```bash
armada employee move "Software Engineer" --manager Lead --dry-run
```

### armada employee priorities

Replace an employee's captain priorities, or set its selection strategy

```
armada employee priorities <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--clear` | Remove every priority (routing then uses the default captain order) |
| `--priority <SPEC>` | Captain priority as key=value pairs: captain=, login= (ID or name), runtime=, model=, endpoint=, tier=; repeat in order |
| `--strategy <STRATEGY>` | Selection strategy for this employee: lowest-usage, first-available, drain, fastest, or server (use the server setting) |

```bash
armada employee priorities "Software Engineer" --priority login=personal --priority runtime=ClaudeCode --strategy lowest-usage
armada employee priorities "Code Reviewer" --strategy server
```

### armada employee restore

Bring a retired employee back

```
armada employee restore <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--manager <NAME>` | Employee ID or name of the manager it returns under; by default its old one |
| `--reason <TEXT>` | Why, kept on the record |

### armada employee retire

Retire an employee; --dry-run shows its open work and the authority that stops

```
armada employee retire <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--dry-run` | Show what it would do, and change nothing |
| `--reason <TEXT>` | Why, kept on the record |
| `--successor <NAME>` | Employee ID or name that takes the direct reports; by default the manager |
| `-y, --yes` | Go ahead without asking first |

```bash
armada employee retire "Software Engineer" --successor Lead --dry-run
```

### armada employee retune

Change an employee's instructions or duties; --trial or --shadow tries it first, --dry-run shows the diff

```
armada employee retune <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--dry-run` | Show what it would do, and change nothing |
| `--duty <DUTY>` | Duty after the change; repeat for more |
| `--evidence <ID>` | ID of a mission, stage outcome or memory that supports it; repeat for more |
| `--fleet <ID>` | Write the instructions as an override on one fleet |
| `--instructions <TEXT>` | The whole text of new instructions |
| `--instructions-file <PATH>` | Read the new instructions from a file |
| `--reason <TEXT>` | Why, kept on the record |
| `--shadow` | Try it first by replaying finished missions read only |
| `--template <NAME>` | Use another prompt template |
| `--trial` | Try it on a share of real missions first |
| `--vessel <ID>` | Write the instructions as an override on one vessel |

```bash
armada employee retune "Software Engineer" --instructions-file worker.md --trial --reason "Run the tests first"
armada employee retune "Software Engineer" --instructions "Use pnpm" --vessel vsl_web --dry-run
```

### armada employee revisions

List an employee's revisions, or read one

```
armada employee revisions <name> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--against <N>` | With --effect: compare with this revision instead |
| `--diff` | Show what a revision (--number, or the newest) changed from the one before it |
| `--effect` | Compare the work under a revision (--number, or the newest) with the work under the one before it |
| `--number <N>` | Read this revision instead of listing them |

```bash
armada employee revisions "Software Engineer"
armada employee revisions "Software Engineer" --number 3
armada employee revisions "Software Engineer" --number 3 --diff
armada employee revisions "Software Engineer" --effect
```

### armada employee rollback

Restore an earlier revision of an employee, as a new revision

```
armada employee rollback <name> <number> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `number` | Number of the revision to restore (see: armada employee revisions) |
| `--evidence <ID>` | ID of a record that supports it, for example a mission; repeat for more |
| `--reason <TEXT>` | Why, kept on the new revision |

```bash
armada employee rollback "Software Engineer" 3 --reason "Revision 4 skips the tests"
```

### armada employee say

Say something to an employee; --vessel gives a new conversation a vessel to read, and a remote employee gets it as a task

```
armada employee say <name> <message> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `message` | The message |
| `--conversation <ID>` | Go on with this conversation (ath_ prefix). Without it a new one starts |
| `--folder <FOLDER>` | Put the new conversation into this folder, by id or path |
| `--follow` | Wait until the executive has answered, and print what it says |
| `--shared` | Share the new conversation with the owner and the members of the office. Only then may the employee keep notes of what you say, for its later wakes |
| `--vessel <VESSEL>` | Give a new conversation this vessel (id or name) to read, in a reading dock that lands nothing |

```bash
armada employee say "Software Engineer" "Why do the payment tests fail?" --vessel my-app --follow
```

### armada employee show

Show an employee's captain priorities, tier-up ladder and track record

```
armada employee show <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

### armada employee stage-time

Show or set an employee's first-response timeout, stage budget and overrun action

```
armada employee stage-time <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee name (for example Software Engineer or Code Reviewer) |
| `--first-response-timeout <SECONDS>` | Seconds to wait for an attempt's first output (1 to 1800), or inherit to clear |
| `--overrun-action <ACTION>` | On overrun: reroute, warn or fail, or inherit to clear |
| `--stage-budget <MINUTES>` | Minutes a stage may run across relaunches (1 to 1440), or inherit to clear |

```bash
armada employee stage-time "Software Engineer" --stage-budget 30 --overrun-action reroute
armada employee stage-time "Software Engineer" --first-response-timeout inherit
```

### armada employee unlock

Remove locks from an employee

```
armada employee unlock <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--field <FIELD>` | Field to lock or unlock, for example Ladder; repeat for more; all when absent |
| `--reason <TEXT>` | Why, kept on the record |

## armada employee-template

Employee templates: the job descriptions employees are hired from, and the library that ships with Armada

### armada employee-template import

Add a template from a role file, or from the library by name

```
armada employee-template import <file-or-library-name> [options]
```

| Argument or option | What it does |
|---|---|
| `file-or-library-name` | A role file (markdown with front matter), or the name of a library role (see: armada employee-template library) |
| `--name <NAME>` | Name for the template, in place of the file's |

```bash
armada employee-template import software-engineer
armada employee-template import ./release-captain.md
```

### armada employee-template library

List the role templates that ship with Armada, in the order a company is hired in

```
armada employee-template library
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada employee-template list

List employee templates: the built-in ones, then the tenant's own

```
armada employee-template list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada employee-template show

Show an employee template with its instructions

```
armada employee-template show <template>
```

| Argument or option | What it does |
|---|---|
| `template` | Template ID or name |

## armada escalation

Questions employees could not settle

### armada escalation answer

Answer an escalation

```
armada escalation answer <id> [answer] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Escalation ID (esc_ prefix) |
| `answer` | Your answer in words. Leave it out when you choose an option |
| `--option <NUMBER>` | Number of the option you choose |

### armada escalation list

List escalations, or show one with its history

```
armada escalation list [id] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `id` | Escalation ID (esc_ prefix): show its question, options and history |
| `--status <STATE>` | Only Open, Answered or Cancelled ones |

## armada executive

Executives: the employees people talk to, with authority a person gives them

### armada executive conversations

List your conversations with an executive

```
armada executive conversations <name> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--archived` | List archived conversations too |
| `--folder <FOLDER>` | List only the conversations directly in this folder, by id or path, in their order |
| `--search <TEXT>` | Text the title must hold |
| `--shared` | List the conversations others shared with the office |
| `--unfiled` | List only the conversations that are in no folder |

### armada executive create

Create an executive. It may do nothing without asking unless --start says otherwise

```
armada executive create <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name of the executive |
| `--anywhere` | Let it work on every fleet and vessel |
| `--captain <CAPTAIN>` | Captain it may use, by id or name (repeatable, default any) |
| `--description <TEXT>` | What the executive is for |
| `--dry-run` | Show what it could do, and create nothing |
| `--fleet <FLEET>` | Fleet it may work on, by id or name (repeatable) |
| `--headcount <COUNT>` | With --start run-a-team or ship: most employees below it (default 5) |
| `--owner <ID>` | Person it answers to (usr_ prefix, default you) |
| `--reason <TEXT>` | Why, kept with the executive |
| `--ship-by <WAY>` | With --start ship: pull-request (default) or merge |
| `--start <NAME>` | Starting point: ask-first (default, no authority), dispatch, run-a-team or ship |
| `--start-order` | Start the standing order of the template at once (default: it is kept as a draft) |
| `--template <ID>` | Template to start from, such as VpOfProduct (default: blank) |
| `--title <TITLE>` | Job title |
| `--vessel <VESSEL>` | Vessel it may work on, by id or name (repeatable) |

```bash
armada executive create "Product" --template VpOfProduct
armada executive create "Product" --start dispatch --vessel my-app --dry-run
```

### armada executive folders

Folders for your conversations with an executive. Nobody else sees them

#### armada executive folders create

Make a folder

```
armada executive folders create <name> <folder-name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `folder-name` | Name of the folder, 1 to 100 characters |
| `--parent <FOLDER>` | Folder it goes into, by id or path. Without it the folder is at the top level |

```bash
armada executive folders create Product "Docs" --parent "Release 2.1"
```

#### armada executive folders delete

Delete a folder with its subfolders and conversations; --keep-conversations moves them up one level

```
armada executive folders delete <name> <folder> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `folder` | Folder id (cfl_ prefix) or path, such as "Release 2.1/Docs" |
| `--keep-conversations` | Delete only this folder. Its conversations and subfolders move up one level |
| `-y, --yes` | Go ahead without asking first |

#### armada executive folders list

List your folders as a tree, with counts and IDs

```
armada executive folders list <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

#### armada executive folders move

Move conversations into a folder, within it, or out of it

```
armada executive folders move <name> <conversation> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `conversation` | One or more conversation ids (ath_ prefix), in the order they get |
| `--before <CONVERSATION>` | Put them in front of this conversation of the folder |
| `--last` | Put them at the end of the folder |
| `--out` | Take them out of their folder |
| `--to <FOLDER>` | Folder they go into, by id or path. They go to its top unless --before or --last is given |

```bash
armada executive folders move Product ath_example --to "Release 2.1/Docs" --last
```

#### armada executive folders update

Rename a folder, move it, or show it open or closed

```
armada executive folders update <name> <folder> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `folder` | Folder id (cfl_ prefix) or path, such as "Release 2.1/Docs" |
| `--before <FOLDER>` | Put it in front of this folder, by id or path. Without --parent or --top it moves to where that folder is |
| `--collapse` | Show it closed in every client |
| `--expand` | Show it open in every client |
| `--last` | Put it behind the other folders of its level |
| `--name <TEXT>` | New name, 1 to 100 characters |
| `--parent <FOLDER>` | Move it into this folder, by id or path, with everything in it |
| `--top` | Move it to the top level |

```bash
armada executive folders update Product "Release 2.1/Docs" --top --last
```

### armada executive list

List the executives you may talk to

```
armada executive list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--all` | List retired executives too |

### armada executive members

The people who may talk to an executive

#### armada executive members add

Let a person talk to an executive; --can-approve lets them answer what it asks

```
armada executive members add <name> <user> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `user` | User ID (usr_ prefix), or an email when you administer the tenant |
| `--can-approve` | The member may also answer what the executive and everyone below it ask |

#### armada executive members list

List the members of an office

```
armada executive members list <name>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

#### armada executive members remove

Take a person out of an office

```
armada executive members remove <name> <user> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `user` | User ID (usr_ prefix), or an email when you administer the tenant |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada executive retire

Retire an executive. Its record and conversations stay

```
armada executive retire <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `--successor <EMPLOYEE>` | Employee ID or name that takes over its direct reports |
| `-y, --yes` | Go ahead without asking first |

### armada executive say

Say something to an executive

```
armada executive say <name> <message> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `message` | The message |
| `--conversation <ID>` | Go on with this conversation (ath_ prefix). Without it a new one starts |
| `--folder <FOLDER>` | Put the new conversation into this folder, by id or path |
| `--follow` | Wait until the executive has answered, and print what it says |
| `--shared` | Share the new conversation with the owner and the members of the office. Only then may the employee keep notes of what you say, for its later wakes |

```bash
armada executive say Product "What is left for the release?" --follow
```

### armada executive show

Show an executive and what it may do without asking

```
armada executive show <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |

## armada finding

What employees found wrong with each other's work

### armada finding dispose

Answer a finding: Fixed, Rejected, Deferred or Duplicate

```
armada finding dispose <finding> <disposition> [options]
```

| Argument or option | What it does |
|---|---|
| `finding` | Finding ID (fnd_...) |
| `disposition` | Fixed, Rejected, Deferred or Duplicate |
| `--commit <HASH>` | The commit that fixes it |
| `--duplicate-of <ID>` | For Duplicate: the finding that says the same (fnd_...) |
| `--objective <ID>` | For Deferred: the objective that holds it (obj_...). Left out, one is created |
| `--reason <TEXT>` | Why. Required unless it is fixed |

### armada finding list

List findings that are not closed; --all lists closed ones too

```
armada finding list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--all` | List closed findings too |
| `--employee <ID>` | Employee ID that raised or must answer the findings |
| `--mission <ID>` | Mission ID (msn_...) that raised, made or answered them |
| `--status <STATE>` | Open, Answered, Reopened, Disputed or Closed (default: all that are not closed) |
| `--voyage <ID>` | Voyage ID (vyg_...) |

### armada finding show

Show a finding with its history

```
armada finding show <finding>
```

| Argument or option | What it does |
|---|---|
| `finding` | Finding ID (fnd_...) |

### armada finding verify

Agree with the answer to a finding, or reopen it with --reopen

```
armada finding verify <finding> [options]
```

| Argument or option | What it does |
|---|---|
| `finding` | Finding ID (fnd_...) |
| `--evidence <TEXT>` | What you checked. Required with --reopen |
| `--reopen` | The answer does not hold: reopen the finding, or dispute a rejection or deferral |

## armada fleet

Manage fleets (groups of repos)

### armada fleet add

Create a new fleet

```
armada fleet add <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the fleet to create |
| `-d, --description <TEXT>` | Description of the fleet |

### armada fleet list

List all fleets

```
armada fleet list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada fleet remove

Remove a fleet (accepts name or ID)

```
armada fleet remove <fleet> [options]
```

| Argument or option | What it does |
|---|---|
| `fleet` | Fleet name or ID |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

## armada freeze

Hold work until a person releases it

### armada freeze employee

Freeze one employee

```
armada freeze employee [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage |
| `--cancel` | Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches |
| `--dry-run` | Show the work it would hold and stop, and change nothing |
| `--reason <TEXT>` | Why; shown to everyone the freeze holds |
| `-y, --yes` | With --cancel: do not ask (required without a terminal, and with --json) |

### armada freeze lineage

Freeze everything one piece of work caused

```
armada freeze lineage [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage |
| `--cancel` | Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches |
| `--dry-run` | Show the work it would hold and stop, and change nothing |
| `--reason <TEXT>` | Why; shown to everyone the freeze holds |
| `-y, --yes` | With --cancel: do not ask (required without a terminal, and with --json) |

### armada freeze list

List freezes with the work they hold

```
armada freeze list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--all` | Also list released freezes |

### armada freeze server

Freeze every tenant (global admin)

```
armada freeze server [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage |
| `--cancel` | Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches |
| `--dry-run` | Show the work it would hold and stop, and change nothing |
| `--reason <TEXT>` | Why; shown to everyone the freeze holds |
| `-y, --yes` | With --cancel: do not ask (required without a terminal, and with --json) |

### armada freeze subtree

Freeze an employee with everyone below it

```
armada freeze subtree [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage |
| `--cancel` | Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches |
| `--dry-run` | Show the work it would hold and stop, and change nothing |
| `--reason <TEXT>` | Why; shown to everyone the freeze holds |
| `-y, --yes` | With --cancel: do not ask (required without a terminal, and with --json) |

### armada freeze tenant

Freeze your tenant; with --cancel all running work stops

```
armada freeze tenant [id] [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Employee name or ID, or lineage ID (lin_...), for the scopes employee, subtree and lineage |
| `--cancel` | Also stop the work that runs now; its missions end Cancelled, with what they did kept on their branches |
| `--dry-run` | Show the work it would hold and stop, and change nothing |
| `--reason <TEXT>` | Why; shown to everyone the freeze holds |
| `-y, --yes` | With --cancel: do not ask (required without a terminal, and with --json) |

```bash
armada freeze tenant --cancel --reason "wrong branch"
```

## armada go

Dispatch a task in natural language

```
armada go <prompt> [options]
```

| Argument or option | What it does |
|---|---|
| `prompt` | What to do |
| `--approval-default <ANSWER>` | Default answer on timeout: Deny or Approve (Approve requires admin) |
| `--approval-timeout <SECONDS>` | Approval countdown in seconds (10-3600) |
| `--approve-all` | Approve all tool prompts and mission reviews for this run (admin only) |
| `--captain <CAPTAIN>` | Run on this captain (ID or name); not strict unless --strict |
| `--landing-mode <MODE>` | Landing mode for this voyage: LocalMerge, MergeAndPush, PullRequest, MergeQueue, or None (default: the vessel's, then the global default) |
| `-l, --log <PATH>` | Write captain output to a log file |
| `--login <LOGIN>` | Run on any captain bound to this runtime login (ID or name); strict unless --no-strict |
| `--model <MODEL>` | With --runtime: only captains that use this model |
| `--no-strict` | Fall back to other captains when no matching captain is free (default for --captain) |
| `-r, --repo <REPO>` | Repository path or URL (default: current directory) |
| `--runtime <RUNTIME>` | Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict |
| `--strategy <STRATEGY>` | How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting) |
| `--strict` | Wait for a matching captain instead of falling back (default for --login and --runtime) |
| `-t, --task <TEXT>` | Add a task as its own mission (repeatable); the prompt becomes the voyage title |
| `-v, --vessel <VESSEL>` | Target vessel (name, ID, or URL) |
| `--workspace <KIND>` | Where the work runs: dock (default), scratch (a plain directory, no repository) or none (no files). With scratch or none nothing lands and no vessel is needed |

```bash
armada go "Add input validation to signup"
armada go "Fix login bug" --repo .
armada go "Update dependencies" --runtime claude --strategy lowest-usage
```

## armada guard

The limits that stop agents from keeping each other busy

### armada guard events

List guard trips, newest first

```
armada guard events [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--employee <EMPLOYEE>` | Only trips about this employee (emp_...) |
| `--guard <GUARD>` | Only this guard, for example PingPong |
| `--lineage <LINEAGE>` | Only trips in this lineage (lin_...) |

### armada guard explain

Which limits apply, how much is used, and what happens at the limit

```
armada guard explain [guard] [options]
```

| Argument or option | What it does |
|---|---|
| `guard` | One guard, for example HopLimit (default: all) |
| `--employee <EMPLOYEE>` | The employee it is about (ID or name) |
| `--lineage <LINEAGE>` | The lineage it is about (lin_...) |

```bash
armada guard explain --lineage lin_abc123
```

### armada guard set

Change a limit for the tenant, or with --employee for an executive's team

```
armada guard set <setting> [limit] [options]
```

| Argument or option | What it does |
|---|---|
| `setting` | Limit to change, for example lineageWork; armada guard show lists them |
| `limit` | The new limit |
| `--default` | Remove this limit, so that the one above it applies |
| `--employee <EMPLOYEE>` | For the team of this executive (ID or name) |
| `--off` | Switch the guard off |
| `--on` | Switch the guard on |

```bash
armada guard set lineageWork 400
armada guard set lineageWork --default
```

### armada guard show

Show every limit and where it comes from

```
armada guard show [options]
```

| Argument or option | What it does |
|---|---|
| `--employee <EMPLOYEE>` | What applies to this employee (ID or name) |

## armada health

Show vessel health (outdated dependencies, tests, branches, divergence)

```
armada health [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-e, --evaluate` | Start a health evaluation (of --fleet, or all active vessels) instead of only listing |
| `-f, --fleet <FLEET>` | Filter by fleet ID |
| `-s, --status <STATUS>` | Filter by overall status: Pass, Warn, Fail, NotApplicable, or Unknown |

```bash
armada health
armada health --status Fail
armada health --fleet flt_abc123 --evaluate
```

## armada inbox

Show items awaiting your attention, grouped as Needs You groups them, and answer them

```
armada inbox [options]
```

| Argument or option | What it does |
|---|---|
| `--critical` | Show only critical items |
| `--snoozed` | Show what you put aside with 'armada inbox snooze' instead. Bring one back with: armada inbox snooze &lt;id> --minutes 0 |

### armada inbox answer

Answer an item of any kind with one of its options

```
armada inbox answer <id> <option> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Item ID, as armada inbox lists it. Several IDs separated by commas take the same answer |
| `option` | One of the options the item lists, for example approve, deny or approve_and_allow |
| `--choice <VALUE>` | What to choose, for an option that needs one (the action of a model alert, or the new limit of a frozen lineage) |
| `--current` | Answer the item as it reads now, even if it changed since armada inbox listed it or was never listed here (for scripts that read it elsewhere) |
| `--days <DAYS>` | With approve_and_allow: days the standing permission holds (default: until it is taken back) |
| `--reason <TEXT>` | Why. The employee that asked reads it |
| `--seen <UTC>` | The waitingSinceUtc of the item as you read it (armada inbox --json). A review asked anew since is refused. Without it, the item must read as armada inbox last listed it on this machine |
| `-y, --yes` | With approve_and_allow: you have read what it grants. Without it armada shows that and asks |

```bash
armada inbox answer aap_abc123 approve
armada inbox answer aap_abc123 deny --reason "not this week"
armada inbox answer msn_abc123,msn_def456 restart
```

### armada inbox snooze

Hide an item from you for a while

```
armada inbox snooze <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Item ID, as armada inbox lists it |
| `--minutes <MINUTES>` | Minutes to hide it from you; 0 shows it again (default: 1440, one day) |

```bash
armada inbox snooze aap_abc123 --minutes 60
```

## armada insights

How the organization does, with the interval of every rate

### armada insights a2a

Tasks to and from other teams

```
armada insights a2a [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights a2a --range 30d
```

### armada insights attention

What the work took from people

```
armada insights attention [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights attention --range 30d
```

### armada insights capacity

Seats, allowance and waiting

```
armada insights capacity [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights capacity --range 30d
```

### armada insights cost

Tokens and their API-equivalent cost

```
armada insights cost [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights cost --range 30d
```

### armada insights escalations

Questions that went up

```
armada insights escalations [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights escalations --range 30d
```

### armada insights feedback

Findings and what became of them

```
armada insights feedback [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights feedback --range 30d
```

### armada insights guards

Guards that stopped work

```
armada insights guards [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights guards --range 30d
```

### armada insights organization

How the organizations do

```
armada insights organization [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights organization --range 30d
```

### armada insights people

A scorecard per employee

```
armada insights people [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights people --range 30d
```

### armada insights publishing

Releases and what followed

```
armada insights publishing [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights publishing --range 30d
```

### armada insights rollup

Count a range of days again

```
armada insights rollup [options]
```

| Argument or option | What it does |
|---|---|
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--to <DAY>` | Last day (default the first) |

```bash
armada insights rollup --from 2026-12-01 --to 2026-12-07
```

### armada insights status

Show how fresh the numbers are, and their time zone

```
armada insights status
```

### armada insights time-zone

Set the time zone in which days are counted

```
armada insights time-zone <time-zone>
```

| Argument or option | What it does |
|---|---|
| `time-zone` | IANA name such as America/Los_Angeles, or UTC |

```bash
armada insights time-zone America/Los_Angeles
```

### armada insights wakes

Wakes of standing orders

```
armada insights wakes [options]
```

| Argument or option | What it does |
|---|---|
| `--bucket <BUCKET>` | How trends are cut: day, week or month |
| `--captain <ID>` | Only this captain (ID) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--duty <DUTY>` | Only this duty |
| `--employee <EMPLOYEE>` | Only this employee (ID or name) |
| `--executive <EXECUTIVE>` | Only this executive (ID or name); direct is the work with none |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows per table, 1 to 500 (default 20; every row with --json) |
| `--login <ID>` | Only this runtime login (ID) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--subtree <EMPLOYEE>` | Only this employee and everyone below it (ID or name) |
| `--table <TABLE>` | Only this table of the view |
| `--to <DAY>` | Last day, included (default today) |
| `--vessel <ID>` | Only this vessel (ID) |

```bash
armada insights wakes --range 30d
```

## armada lineage

What one piece of work caused

### armada lineage list

List lineages

```
armada lineage list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--status <STATE>` | Open, Frozen or Closed (default: all) |

### armada lineage retro

Show what a lineage took, from start to close

```
armada lineage retro <lineage>
```

| Argument or option | What it does |
|---|---|
| `lineage` | Lineage ID (lin_...) |

### armada lineage show

Show a lineage with its missions and the freeze that holds it

```
armada lineage show <lineage>
```

| Argument or option | What it does |
|---|---|
| `lineage` | Lineage ID (lin_...) |

## armada log

Tail a captain's output log

```
armada log <identifier> [options]
```

| Argument or option | What it does |
|---|---|
| `identifier` | Captain name/ID, mission ID, or mission title |
| `-f, --follow` | Follow log for live output |
| `-n, --lines <N>` | Number of lines to show (default: 50) |

```bash
armada log captain-1
armada log captain-1 --follow
```

## armada login

Sign in to the Admiral and keep the session for later commands

```
armada login [options]
```

| Argument or option | What it does |
|---|---|
| `--code` | Sign in with the one-time code the Admiral printed, and set a password |
| `--email <EMAIL>` | Email to sign in with (asked for when left out) |
| `--tenant <ID>` | Tenant id, when the email exists in more than one |

## armada logout

Sign out and forget the stored session

```
armada logout
```

## armada mcp

Manage MCP integration

### armada mcp install

Give your own harnesses (Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, pi, Antigravity) an Armada entry

```
armada mcp install [options]
```

| Argument or option | What it does |
|---|---|
| `--dry-run` | Only display the configuration, don't write it |
| `--mcp-url <URL>` | MCP endpoint of a remote Admiral (default for a remote target: its host on port 7891, path /mcp) |
| `-y, --yes` | Apply changes without confirmation prompts |

### armada mcp remove

Remove the Armada entries of your harnesses and revoke their token

```
armada mcp remove [options]
```

| Argument or option | What it does |
|---|---|
| `--dry-run` | Only display what would be removed, don't write files |
| `-y, --yes` | Apply changes without confirmation prompts |

### armada mcp stdio

Bridge a harness's stdin and stdout to the running Admiral

```
armada mcp stdio [options]
```

| Argument or option | What it does |
|---|---|
| `--mcp-url <URL>` | MCP endpoint of the Admiral (default: the Admiral's host and MCP port, path /mcp) |

## armada message

Messages to employees

### armada message send

Send a message to employees, or answer a thread

```
armada message send <text> [options]
```

| Argument or option | What it does |
|---|---|
| `text` | The message |
| `--subject <TEXT>` | Subject of a new thread (default: the first line of the message) |
| `--thread <ID>` | Thread to answer (mth_...); without --to everybody else in it gets the answer |
| `--to <EMPLOYEE>` | Employee to send it to, by ID, name or handle; repeat for several |
| `--urgent` | Wake the recipients instead of waiting for their next turn |

```bash
armada message send "Hold the release until Friday" --to Director --urgent
```

### armada message thread

List threads, or show one with its messages

```
armada message thread [thread] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `thread` | Thread ID (mth_...) to show; leave out to list threads |
| `--employee <ID>` | Employee ID that takes part in the threads |
| `--status <STATE>` | Open or Closed (default: all) |

## armada mission

Manage missions (tasks)

### armada mission assignment

Explain why this employee runs a mission on this captain

```
armada mission assignment <mission>
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID |

```bash
armada mission assignment msn_example
```

### armada mission attempts

Show a mission's attempts, failure kinds, repairs and tier-ups

```
armada mission attempts <mission>
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID (msn_ prefix) |

```bash
armada mission attempts msn_example
```

### armada mission cancel

Cancel a mission

```
armada mission cancel <mission> [options]
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada mission create

Create a new mission

```
armada mission create <title> [options]
```

| Argument or option | What it does |
|---|---|
| `title` | Mission title |
| `--branch-strategy <STRATEGY>` | Branch relationship to the parent: New (default), ContinueParent or ForkFromParent |
| `--captain <CAPTAIN>` | Run on this captain (ID or name); not strict unless --strict |
| `-d, --description <TEXT>` | Mission description |
| `--duty <DUTY>` | Kind of work the mission is: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Research, Triage, Release, Operate, SecurityReview or Document. Alone, the built-in employee of the duty does it; with --employee, the employee must have the duty |
| `--employee <EMPLOYEE>` | Employee for the mission, by name or ID (for example Software Engineer, Principal Architect, Code Reviewer). With neither this nor --duty, the mission is build work that names no employee |
| `--login <LOGIN>` | Run on any captain bound to this runtime login (ID or name); strict unless --no-strict |
| `--max-files <N>` | Build envelope: most files the mission should change (1-1000; may only tighten the vessel default) |
| `--max-steps <N>` | Build envelope: most steps the mission should take (1-1000; may only tighten the vessel default) |
| `--min-context-tokens <TOKENS>` | Build envelope: smallest served context in tokens the captain's model profile must record |
| `--mode <MODE>` | Mission mode: Implementation (default), Audit or Research |
| `--model <MODEL>` | With --runtime: only captains that use this model |
| `--no-strict` | Fall back to other captains when no matching captain is free (default for --captain) |
| `--parent <MISSION>` | Parent mission ID (msn_): start after the parent finishes; a failed parent cancels this mission |
| `-p, --priority <N>` | Priority (lower is higher) |
| `--require-tool <CAPABILITY>` | Build envelope: required capability (tools or mcp); repeat for more |
| `--runtime <RUNTIME>` | Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict |
| `--strategy <STRATEGY>` | How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting) |
| `--strict` | Wait for a matching captain instead of falling back (default for --login and --runtime) |
| `-v, --vessel <VESSEL>` | Target vessel (name or ID) |
| `--voyage <VOYAGE>` | Voyage ID or title |

```bash
armada mission create "Audit the parser" --vessel my-repo --duty Judge --mode Audit
```

### armada mission failure

Show the mission's black box entry (alias of blackbox show)

```
armada mission failure <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--brief` | Print only the Markdown FIX THIS brief to stdout (pipe it: \| pbcopy) |
| `--redact-hosts` | Strip host paths from the brief |

```bash
armada mission failure msn_abc123 --brief
```

### armada mission lint-brief

Lint a mission brief (warnings only)

```
armada mission lint-brief [options]
```

| Argument or option | What it does |
|---|---|
| `--brief <TEXT>` | The mission brief (description) text |
| `--brief-file <PATH>` | Read the brief from a file (- reads stdin) |
| `--depends-on <MISSION>` | The mission this one would depend on (msn_ ID) |
| `--title <TITLE>` | Mission title |
| `--vessel <VESSEL>` | Vessel name or ID (checks the paths the brief names against it) |
| `--voyage <VOYAGE>` | The voyage the mission would join (vyg_ ID) |

```bash
armada mission lint-brief --brief-file brief.md --vessel my-repo
```

### armada mission list

List missions

```
armada mission list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-c, --captain <CAPTAIN>` | Filter by captain name or ID |
| `-s, --status <STATUS>` | Filter by mission status |
| `-v, --vessel <VESSEL>` | Filter by vessel name or ID |
| `--voyage <VOYAGE>` | Filter by voyage ID or title |

### armada mission restart

Restart a failed mission, or a stage held over its budget (with optional instruction, budget or captain changes)

```
armada mission restart <mission> [options]
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |
| `--captain <CAPTAIN>` | Captain ID to run the stage (a strict pin) |
| `-d, --description <TEXT>` | New mission description/instructions |
| `--stage-budget <MINUTES>` | New stage budget in minutes (1 to 1440) for a stage held over its budget |
| `-t, --title <TITLE>` | New mission title |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada mission retry

Retry a failed mission (starts it again as it was defined)

```
armada mission retry <mission>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |

### armada mission retry-landing

Retry the landing of finished work that has not landed (WorkProduced or LandingFailed)

```
armada mission retry-landing <mission> [options]
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada mission retry-landing msn_abc123
```

### armada mission selection

Inspect captain selection, history or a read-only preview

```
armada mission selection <mission> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID (msn_) |
| `--decision <ID>` | Inspect a retained selection decision and candidate page |
| `--history` | Show paged selection history |
| `--outcome <OUTCOME>` | History outcome: Admitted or Waiting |
| `--preview` | Preview current selection without changing the mission |
| `--tenant <ID>` | Explicit tenant for --decision (global administrator only) |

```bash
armada mission selection msn_example --history --json
```

### armada mission selection-recovery

Set audited captain-selection recovery permissions for a Pending mission

```
armada mission selection-recovery <mission> [options]
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID (msn_) |
| `--allow-fallback` | Allow an eligible fallback when the preferred captain cannot run (strict assignments stay strict) |
| `--expected-revision <N>` | Revision being replaced (default: the current revision, read first) |
| `--reason <TEXT>` | Required reason recorded in the audit history (1-512 characters, no credentials) |
| `--reserve-exception` | Allow the soft-reserve exception (exhausted quota and cooldowns still block) |
| `-y, --yes` | Do not ask for confirmation |

```bash
armada mission selection-recovery msn_example --allow-fallback --reason "Preferred captain offline"
```

### armada mission show

Show mission details (accepts name or ID)

```
armada mission show <mission>
```

| Argument or option | What it does |
|---|---|
| `mission` | Mission ID or title |

## armada model-profile

Model profiles: tier, recovery policy, timeouts

### armada model-profile list

List model profiles

```
armada model-profile list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada model-profile show

Show a model profile's context, tier, recovery policy and timeouts

```
armada model-profile show <id>
```

| Argument or option | What it does |
|---|---|
| `id` | Model profile ID (mdl_ prefix) |

### armada model-profile update

Change a model profile's tier, recovery policy or timeouts (-1 clears an override)

```
armada model-profile update <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Model profile ID (mdl_ prefix) |
| `--first-output-minutes <MINUTES>` | Timeouts: first output wait in minutes (-1 clears) |
| `--judge-rework-rounds <N>` | Recovery: Judge rework rounds (1-5, raises only; -1 clears) |
| `--max-resumes <N>` | Recovery: most resumes (0-10; -1 clears the override) |
| `--max-runtime-minutes <MINUTES>` | Timeouts: maximum runtime in minutes (-1 clears) |
| `--output-repair-attempts <N>` | Recovery: output repair attempts (0-3; -1 clears) |
| `--stall-minutes <MINUTES>` | Timeouts: stall threshold in minutes (-1 clears) |
| `--tier <TIER>` | Tier: Economy, Standard, Premium, or none to clear it |
| `--tier-up-after-resumes <N>` | Recovery: tier up after this many resumes (0-10; -1 clears) |
| `--tool-wait-minutes <MINUTES>` | Timeouts: tool wait hard limit in minutes (-1 clears) |
| `--transient-grace <MINUTES>` | Recovery: transient grace in minutes (0-120; -1 clears) |
| `--unclassified-resumes <N>` | Recovery: most resumes after an Unclassified failure (0-3; -1 clears) |

```bash
armada model-profile update mdl_example --tier Standard --max-resumes 2 --stall-minutes 20
```

## armada notify

Notification endpoints: addresses Armada posts signed JSON events to

### armada notify add

Add an endpoint; prints its signing secret once

```
armada notify add <name> <url> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Endpoint name |
| `url` | http or https address Armada posts to |
| `--cooldown <VALUE>` | Seconds within which the same event about the same subject is not sent again (0 to 86400) |
| `--credential <VALUE>` | A vault secret (name or sec_ id) sent as a bearer token; "" removes it |
| `--event <VALUE>` | An event to send (repeat it), for example proposal.waiting, or * for every event |
| `--min-severity <VALUE>` | Events below this severity are not sent: Info, Warning or Critical |

```bash
armada notify add pager https://hooks.example.com/armada --event escalation.to_person --event freeze.placed
```

### armada notify list

List notification endpoints

```
armada notify list
```

### armada notify remove

Remove an endpoint, its signing secret and its delivery log

```
armada notify remove <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Endpoint ID (nep_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada notify test

Send one signed test event now

```
armada notify test <id>
```

| Argument or option | What it does |
|---|---|
| `id` | Endpoint ID (nep_ prefix) |

### armada notify update

Change an endpoint; an option left out is kept

```
armada notify update <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Endpoint ID (nep_ prefix) |
| `--active` | true to send to it, false to stop |
| `--cooldown <VALUE>` | Seconds within which the same event about the same subject is not sent again (0 to 86400) |
| `--credential <VALUE>` | A vault secret (name or sec_ id) sent as a bearer token; "" removes it |
| `--event <VALUE>` | An event to send (repeat it), for example proposal.waiting, or * for every event |
| `--min-severity <VALUE>` | Events below this severity are not sent: Info, Warning or Critical |
| `--name <VALUE>` | New name |
| `--rotate-secret` | Make a new signing secret and print it once |
| `--url <VALUE>` | New address |

## armada order

Standing orders: what an employee looks after, and when it wakes

### armada order create

Set a standing order on an employee

```
armada order create [order] [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) to update; leave out to create |
| `--catch-up <POLICY>` | After a gap: Skip (default) or RunOnce |
| `--cron <EXPRESSION>` | Cron expression, for example "0 7 * * 1-5"; makes the order a Cron order |
| `--draft` | Create the order as a Draft; resume it to start it |
| `--employee <EMPLOYEE>` | The employee that follows the order (ID or name); required to create |
| `--escalate-to <TEXT>` | Where it escalates |
| `--healthy <TEXT>` | What healthy looks like |
| `--instructions <TEXT>` | What a Dispatch order's mission is told |
| `--max-minutes <MINUTES>` | Longest interval in minutes (10080 or less; default 1440) |
| `--may-do <TEXT>` | What it may do about it without asking |
| `--min-minutes <MINUTES>` | Shortest interval in minutes (5 or more; default 15) |
| `--objective <TEXT>` | What the employee looks after; required to create |
| `--pipeline <PIPELINE>` | Pipeline (ID or name) of a Dispatch order |
| `--reason <TEXT>` | Why, recorded in the revision |
| `--time-zone <ZONE>` | IANA time zone of the cron expression (default UTC) |
| `--title <TEXT>` | Short title (default: the first line of the objective) |
| `--vessel <ID>` | Vessel ID; makes the order a Dispatch order whose work runs there |
| `--work-duty <DUTY>` | The duty of the dispatched work, for example Operate, instead of a pipeline |
| `--work-employee <EMPLOYEE>` | The employee that does the dispatched work (name or emp_ id), instead of a pipeline |

```bash
armada order create --employee Watcher --objective "Keep main green" --min-minutes 30
```

### armada order list

List standing orders

```
armada order list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--employee <ID>` | Only the orders of this employee (ID) |
| `--status <STATE>` | Draft, Active, Paused or Frozen (default: all) |

### armada order pause

Pause a standing order

```
armada order pause <order> [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) |
| `--reason <TEXT>` | Why (pause, resume), or a note the wake turn reads (wake) |

### armada order resume

Resume a paused standing order, or activate a draft

```
armada order resume <order> [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) |
| `--reason <TEXT>` | Why (pause, resume), or a note the wake turn reads (wake) |

### armada order show

Show a standing order with its latest wakes

```
armada order show <order> [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) |
| `--reason <TEXT>` | Why (pause, resume), or a note the wake turn reads (wake) |

### armada order update

Change a standing order; options left out stay as they are

```
armada order update [order] [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) to update; leave out to create |
| `--catch-up <POLICY>` | After a gap: Skip (default) or RunOnce |
| `--cron <EXPRESSION>` | Cron expression, for example "0 7 * * 1-5"; makes the order a Cron order |
| `--draft` | Create the order as a Draft; resume it to start it |
| `--employee <EMPLOYEE>` | The employee that follows the order (ID or name); required to create |
| `--escalate-to <TEXT>` | Where it escalates |
| `--healthy <TEXT>` | What healthy looks like |
| `--instructions <TEXT>` | What a Dispatch order's mission is told |
| `--max-minutes <MINUTES>` | Longest interval in minutes (10080 or less; default 1440) |
| `--may-do <TEXT>` | What it may do about it without asking |
| `--min-minutes <MINUTES>` | Shortest interval in minutes (5 or more; default 15) |
| `--objective <TEXT>` | What the employee looks after; required to create |
| `--pipeline <PIPELINE>` | Pipeline (ID or name) of a Dispatch order |
| `--reason <TEXT>` | Why, recorded in the revision |
| `--time-zone <ZONE>` | IANA time zone of the cron expression (default UTC) |
| `--title <TEXT>` | Short title (default: the first line of the objective) |
| `--vessel <ID>` | Vessel ID; makes the order a Dispatch order whose work runs there |
| `--work-duty <DUTY>` | The duty of the dispatched work, for example Operate, instead of a pipeline |
| `--work-employee <EMPLOYEE>` | The employee that does the dispatched work (name or emp_ id), instead of a pipeline |

### armada order wake

Wake a standing order now

```
armada order wake <order> [options]
```

| Argument or option | What it does |
|---|---|
| `order` | Standing order ID (sor_...) |
| `--reason <TEXT>` | Why (pause, resume), or a note the wake turn reads (wake) |

## armada org

The organization: who reports to whom, and the connections between teams

### armada org adopt-company

Reorganize the built-in employees into the company structure; --dry-run prints what it would change

```
armada org adopt-company [options]
```

| Argument or option | What it does |
|---|---|
| `--dry-run` | Print what would change and change nothing |
| `--reason <TEXT>` | Why; recorded on every revision it writes |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada org adopt-company --dry-run
armada org adopt-company --yes
```

### armada org advice

Show advice about the organization; changes nothing

```
armada org advice [name] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Only the subtree below this employee, by ID or name |
| `--kind <KIND>` | Only this kind: Idle, AtSpanLimit, DuplicateDefinition, NoCaptain or CardLint |

```bash
armada org advice
armada org advice --kind Idle
```

### armada org apply

Apply an organization manifest; --dry-run prints what it would do

```
armada org apply <file> [options]
```

| Argument or option | What it does |
|---|---|
| `file` | Manifest file (YAML), or - to read standard input |
| `--dry-run` | Print what would be created, changed, moved and retired, and change nothing |
| `--grant-authority` | Grant the authority the manifest asks for (asks you to confirm your sign-in); without it the asks go on the checklist |
| `--only <NAME>` | Apply only this employee of the manifest; repeat for more |
| `--reason <TEXT>` | Why; recorded on the apply and on every revision it writes |

```bash
armada org apply org.yaml --dry-run
armada org apply org.yaml --reason "New platform team"
```

### armada org connect

Connect the teams under two employees, so that their employees reach each other

```
armada org connect <first> <second> [options]
```

| Argument or option | What it does |
|---|---|
| `first` | Top of one team, by ID or name |
| `second` | Top of the other team, by ID or name |
| `--reason <TEXT>` | Why the teams are connected |

```bash
armada org connect "Payments lead" "Platform lead" --reason "Shared billing work"
```

### armada org disconnect

Remove a team connection

```
armada org disconnect <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Team connection ID (tcn_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada org disconnect tcn_abc
```

### armada org export

Write the organization, or one subtree, as a manifest (YAML)

```
armada org export [name] [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee at the top, by ID or name; without one everyone you may see is written |
| `--manifest-name <NAME>` | Name written in the manifest |
| `-o, --output <FILE>` | Write the manifest to this file instead of the terminal |

```bash
armada org export --output org.yaml
armada org export "Head of Platform"
```

### armada org revert

Undo a manifest apply

```
armada org revert <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Manifest apply ID (mfa_ prefix), as printed by org apply |
| `--reason <TEXT>` | Why; recorded on the apply and on every revision the revert writes |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

```bash
armada org revert mfa_abc123
```

### armada org tree

Show who reports to whom, for one employee or for everyone

```
armada org tree [name] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `name` | Employee at the top, by ID or name; without one every tree is shown |
| `--include-retired` | Show retired employees too |

```bash
armada org tree
armada org tree CEO --json
```

## armada password

Change your password (ends your other sessions)

```
armada password
```

## armada pipeline

Pipelines: who runs each stage

### armada pipeline compose

Compose a stage list for one voyage, checked against the composition policy

```
armada pipeline compose [options]
```

| Argument or option | What it does |
|---|---|
| `--description <TEXT>` | What the pipeline is for |
| `--preview` | Check the stages without storing them |
| `-s, --stage <STAGE>` | A stage as a duty, or duty:employee; repeat in order |

```bash
armada pipeline compose --stage Build --stage Test --stage Judge
armada pipeline compose --stage "Build:Backend Builder" --stage Judge --preview
```

### armada pipeline parallel-slices

Show or set the most slices of one plan that run at once (server uses the server setting)

```
armada pipeline parallel-slices <pipeline> [limit]
```

| Argument or option | What it does |
|---|---|
| `pipeline` | Pipeline name |
| `limit` | 1 to 20, unlimited (or 0), or server to use the server's MaxParallelSlices; omit to show the current limit |

```bash
armada pipeline parallel-slices FullPipeline
armada pipeline parallel-slices FullPipeline 3
armada pipeline parallel-slices FullPipeline server
```

### armada pipeline slice-cap

Show or set the most slices a pipeline's plan may have (probe lets the size probe decide)

```
armada pipeline slice-cap <pipeline> [cap]
```

| Argument or option | What it does |
|---|---|
| `pipeline` | Pipeline name |
| `cap` | 1 to 50, unlimited (or 0), or probe to let the size probe decide; omit to show the current cap |

```bash
armada pipeline slice-cap FullPipeline
armada pipeline slice-cap FullPipeline 2
armada pipeline slice-cap FullPipeline probe
```

### armada pipeline stage-target

Show a pipeline's stage targets, or set or clear one stage's captain target

```
armada pipeline stage-target <pipeline> [stage-order] [options]
```

| Argument or option | What it does |
|---|---|
| `pipeline` | Pipeline name (for example Reviewed) |
| `stage-order` | Stage order within the pipeline (1 is the first stage); omit to list the stages and their targets |
| `--captain <CAPTAIN>` | Run on this captain (ID or name); not strict unless --strict |
| `--clear` | Remove the stage's target (the stage then uses employee priorities and default routing) |
| `--login <LOGIN>` | Run on any captain bound to this runtime login (ID or name); strict unless --no-strict |
| `--model <MODEL>` | With --runtime: only captains that use this model |
| `--no-strict` | Fall back to other captains when no matching captain is free (default for --captain) |
| `--runtime <RUNTIME>` | Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict |
| `--strategy <STRATEGY>` | How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting) |
| `--strict` | Wait for a matching captain instead of falling back (default for --login and --runtime) |

```bash
armada pipeline stage-target Reviewed
armada pipeline stage-target Reviewed 2 --runtime claude --strategy lowest-usage
armada pipeline stage-target Reviewed 2 --clear
```

### armada pipeline stage-time

Show a pipeline's stage time settings, or set one stage's first-response timeout, budget and overrun action

```
armada pipeline stage-time <pipeline> [stage-order] [options]
```

| Argument or option | What it does |
|---|---|
| `pipeline` | Pipeline name |
| `stage-order` | Stage order (1 is the first stage); omit to list every stage |
| `--first-response-timeout <SECONDS>` | Seconds to wait for an attempt's first output (1 to 1800), or inherit to clear |
| `--overrun-action <ACTION>` | On overrun: reroute, warn or fail, or inherit to clear |
| `--stage-budget <MINUTES>` | Minutes a stage may run across relaunches (1 to 1440), or inherit to clear |

```bash
armada pipeline stage-time Reviewed
armada pipeline stage-time Reviewed 2 --first-response-timeout 300 --stage-budget 20
```

### armada pipeline suggest

Rank pipelines for a piece of work by how earlier voyages did on similar work

```
armada pipeline suggest <title> [options]
```

| Argument or option | What it does |
|---|---|
| `title` | Title of the work |
| `--description <TEXT>` | What the work is |
| `--max <COUNT>` | How many to show, 1 to 50 |

```bash
armada pipeline suggest "Add retry to the parser"
```

## armada plan

Plans: check a draft before it is dispatched

### armada plan fit

Check whether a draft plan fits the employees and captains it names; exits 1 when it does not

```
armada plan fit <file> [options]
```

| Argument or option | What it does |
|---|---|
| `file` | Plan file: JSON, or Markdown holding one armada-plan block |
| `--executive <NAME>` | Executive (ID, name or handle) that would dispatch the plan; its ChooseCaptain scope is checked |
| `--vessel <ID>` | Vessel ID the plan is for; its build envelope is a ceiling on every slice |

```bash
armada plan fit plan.json --vessel vsl_web --executive "VP of Product"
```

## armada playbook

Manage reusable markdown playbooks

### armada playbook add

Create a new playbook

```
armada playbook add <file-name> [options]
```

| Argument or option | What it does |
|---|---|
| `file-name` | Playbook markdown file name |
| `-c, --content <TEXT>` | Inline markdown content |
| `-d, --description <TEXT>` | Optional description |
| `-f, --from-file <PATH>` | Path to a markdown file to upload |
| `--inactive` | Create the playbook inactive |

### armada playbook list

List all playbooks

```
armada playbook list
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada playbook remove

Delete a playbook (accepts ID or file name)

```
armada playbook remove <playbook> [options]
```

| Argument or option | What it does |
|---|---|
| `playbook` | Playbook ID or file name |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada playbook show

Show playbook details (accepts ID or file name)

```
armada playbook show <playbook>
```

| Argument or option | What it does |
|---|---|
| `playbook` | Playbook ID or file name |

## armada profile

Manage saved Admiral targets (remote servers, shared with armada tui)

### armada profile add

Add or update a profile (--server &lt;url>, --token &lt;bearer>, --use)

```
armada profile add <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Profile name |
| `--no-token` | Do not prompt for a token |
| `--use` | Make it the active target for the CLI and the TUI |

### armada profile list

List saved Admiral profiles and the active target

```
armada profile list
```

### armada profile remove

Remove a profile and its stored token

```
armada profile remove <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Profile name ('local' means this machine's Admiral) |
| `-y, --yes` | Do not ask (required without a terminal) |

### armada profile use

Make a profile the active target ('local' for this machine)

```
armada profile use <name>
```

| Argument or option | What it does |
|---|---|
| `name` | Profile name ('local' means this machine's Admiral) |

## armada question

Answer or dismiss questions in a conversation

### armada question answer

Answer a question set by ID

```
armada question answer <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Question set ID (cqs_ prefix) |
| `--conversation <ID>` | Conversation ID; otherwise found in Needs You |
| `--option <CHOICES>` | Repeat question:option,option, such as --option 1:2 --option 2:1,3. A bare number answers question 1 |
| `--text <TEXT>` | Repeat question:text for Other, such as --text '2:Linux first' |

### armada question dismiss

Dismiss a question set by ID

```
armada question dismiss <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Question set ID (cqs_ prefix) |
| `--conversation <ID>` | Conversation ID; otherwise found in Needs You |
| `--option <CHOICES>` | Repeat question:option,option, such as --option 1:2 --option 2:1,3. A bare number answers question 1 |
| `--text <TEXT>` | Repeat question:text for Other, such as --text '2:Linux first' |

## armada registry

Manage the package registries that vessels publish to

### armada registry add

Add a registry; its key stays in the vault

```
armada registry add <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name of the registry |
| `--artifact <PATTERN>` | Which built files it is, such as *.nupkg |
| `--brokered` | Whether Armada pushes itself, so no captain gets the key (true or false) |
| `--expires <DATE>` | When the key ends, as a date. When its secret has a date of its own, that one counts |
| `--key-page <URL>` | Page where the registry issues keys |
| `--key-reach <TEXT>` | What the key can push to at the registry |
| `--kind <KIND>` | NuGet, Npm, PyPi, Oci, GitHubReleases, VsCodeMarketplace or OpenVsx |
| `--package <NAME>` | Name of that package at the registry |
| `--publish-url <URL>` | Address that takes pushes, when it is another one |
| `--secret <ID>` | Vault secret that holds the key, by name or id. Never the key itself |
| `--url <URL>` | Address of the registry, without a user name or password |
| `--vessel <VESSEL>` | Vessel that publishes a package here: its name or ID |

### armada registry list

List registries and how their keys stand

```
armada registry list
```

### armada registry probe

Ask a registry about a version, without pushing anything

```
armada registry probe <REGISTRY> [options]
```

| Argument or option | What it does |
|---|---|
| `REGISTRY` | Registry: its name or ID (reg_ prefix) |
| `--package <NAME>` | Package to ask about. Without one, only whether the registry answers |
| `--version <VERSION>` | Version to ask about |

### armada registry remove

Remove a registry from Armada; what was published stays

```
armada registry remove <REGISTRY> [options]
```

| Argument or option | What it does |
|---|---|
| `REGISTRY` | Registry: its name or ID (reg_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada registry update

Change a registry or add a package to it

```
armada registry update <REGISTRY> [options]
```

| Argument or option | What it does |
|---|---|
| `REGISTRY` | Registry: its name or ID (reg_ prefix) |
| `--artifact <PATTERN>` | Which built files it is, such as *.nupkg |
| `--brokered` | Whether Armada pushes itself, so no captain gets the key (true or false) |
| `--enabled` | Whether releases use it (true or false) |
| `--expires <DATE>` | When the key ends, as a date. When its secret has a date of its own, that one counts |
| `--key-page <URL>` | Page where the registry issues keys |
| `--key-reach <TEXT>` | What the key can push to at the registry |
| `--name <NAME>` | New name |
| `--package <NAME>` | Name of that package at the registry |
| `--publish-url <URL>` | Address that takes pushes, when it is another one |
| `--secret <ID>` | Vault secret that holds the key, by name or id. Never the key itself |
| `--url <URL>` | New address |
| `--vessel <VESSEL>` | Vessel that publishes a package here: its name or ID |

## armada release

Work with releases

### armada release approve

Approve the version or the withdrawal of a release (--deny says no)

```
armada release approve <RELEASE> [options]
```

| Argument or option | What it does |
|---|---|
| `RELEASE` | Release ID (rel_ prefix) or release approval ID (rap_ prefix) |
| `--comment <TEXT>` | Comment |
| `--deny` | Say no instead |
| `--version <VERSION>` | Another version than the proposed one |
| `-y, --yes` | Do not ask again |

### armada release audit

Show or export who approved, built, verified and published a release

```
armada release audit <release> [options]
```

| Argument or option | What it does |
|---|---|
| `release` | Release ID (rel_ prefix) |
| `-o, --output <FILE>` | Write the record to this file as JSON |

### armada release cancel

End a release that is under way; what was published stays

```
armada release cancel <RELEASE> [options]
```

| Argument or option | What it does |
|---|---|
| `RELEASE` | Release ID (rel_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada release list

List releases

```
armada release list
```

### armada release retry

Try the stage again that a release stopped in; nothing is pushed twice

```
armada release retry <RELEASE> [options]
```

| Argument or option | What it does |
|---|---|
| `RELEASE` | Release ID (rel_ prefix) |
| `--accept` | Go on although the registry's answer was unclear or the smoke command failed |

### armada release settle

Say that the repositories a release left for you are updated

```
armada release settle <PROPAGATION>
```

| Argument or option | What it does |
|---|---|
| `PROPAGATION` | Propagation ID (pgn_ prefix) |

### armada release start

Run the release pipeline for a vessel (--dry-run says what it would do and starts nothing)

```
armada release start <VESSEL> [options]
```

| Argument or option | What it does |
|---|---|
| `VESSEL` | Vessel: its name or ID |
| `--dry-run` | Say what the release would do, and start nothing |
| `--employee <ID>` | Employee that publishes: its ID (emp_ prefix) |
| `--title <TEXT>` | Title of the release |

### armada release status

Show the stage of a release and what it waits for

```
armada release status <RELEASE>
```

| Argument or option | What it does |
|---|---|
| `RELEASE` | Release ID (rel_ prefix) |

### armada release withdraw

Propose to withdraw a published release; a person decides

```
armada release withdraw <RELEASE> [options]
```

| Argument or option | What it does |
|---|---|
| `RELEASE` | Release ID (rel_ prefix) |
| `--reason <TEXT>` | What is wrong with it |

## armada remote

Remote employees: agents outside Armada hired as employees

### armada remote accept

Accept a changed Agent Card, or an agent a peer announced into a tree

```
armada remote accept <employee> [options]
```

| Argument or option | What it does |
|---|---|
| `employee` | Remote employee, by ID or name |
| `--card <HASH>` | For accept, the changed card you read, as remote refresh names it. Without it, you are shown the changes and asked |
| `--duty <DUTY>` | For an agent a peer announced: a duty; repeat for more |
| `--manager <EMPLOYEE>` | For an agent a peer announced: the manager to accept it under, by ID or name |

### armada remote add

Hire an agent outside Armada as a remote employee

```
armada remote add <endpoint> [options]
```

| Argument or option | What it does |
|---|---|
| `endpoint` | The agent's base URL (A2A) or MCP endpoint |
| `--credential-secret <SECRET>` | Secret in the vault sent to the agent as its bearer token |
| `--duty <DUTY>` | A duty, such as Judge or Specify; repeat for more |
| `--manager <EMPLOYEE>` | Manager, by ID or name |
| `--mcp-tool <TOOL>` | For MCP: the tool that takes the work |
| `--name <NAME>` | Name; defaults to the name on the agent's card |
| `--protocol <PROTOCOL>` | A2A (default) or Mcp |

```bash
armada remote add https://agent.example.com --duty Judge --manager "Review lead"
```

### armada remote refresh

Fetch a remote employee's Agent Card now, and show its changes

```
armada remote refresh <employee> [options]
```

| Argument or option | What it does |
|---|---|
| `employee` | Remote employee, by ID or name |
| `--card <HASH>` | For accept, the changed card you read, as remote refresh names it. Without it, you are shown the changes and asked |
| `--duty <DUTY>` | For an agent a peer announced: a duty; repeat for more |
| `--manager <EMPLOYEE>` | For an agent a peer announced: the manager to accept it under, by ID or name |

## armada report

Reports employees file: status, incidents, decisions, handoffs and briefs

### armada report list

List the reports you may read, newest first

```
armada report list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--below <VALUE>` | Only reports filed by this employee or anyone below it |
| `--employee <VALUE>` | Only reports this employee (emp_ prefix) filed |
| `--health <VALUE>` | Only this health: Healthy, AtRisk, Unhealthy or Unknown |
| `--kind <VALUE>` | Only this kind: Status, Incident, Decision, Handoff or Brief |

```bash
armada report list --health Unhealthy
```

### armada report show

Show a report

```
armada report show <id>
```

| Argument or option | What it does |
|---|---|
| `id` | Report ID (rpt_ prefix) |

## armada reset

Destructively reset all Armada data back to zero

```
armada reset [options]
```

| Argument or option | What it does |
|---|---|
| `-f, --force` | The same as --yes |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

## armada runtime-login

Manage runtime logins (the vendor accounts captains run as); every &lt;login> is a name or an ID

### armada runtime-login add

Add a runtime login, print its sign-in commands and offer to verify

```
armada runtime-login add <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the login, unique per host and runtime (for example personal or work) |
| `--api-key-stdin` | Read an API key from standard input (implies --mode api-key); never pass a key as an argument |
| `--config-dir <DIR>` | CLI config directory on the host, in the host's form (default: a managed directory under the host's RuntimeLogins.ManagedRoot, ~/.armada/logins unless that setting or ARMADA_DATA_DIR moves it) |
| `--harbor <HARBOR>` | Harbor ID that hosts the login (default: the Admiral host) |
| `--max-concurrent <N>` | Most missions at once across every captain on the login (1-64; default unlimited) |
| `--mode <MODE>` | host-default, config-directory (default) or api-key |
| `--no-verify` | Do not offer to verify after creating |
| `--notes <TEXT>` | Operator notes |
| `-r, --runtime <RUNTIME>` | Harness: claude (default), codex, gemini, agy, cursor, opencode, pi, mux |
| `--verify` | Verify right after creating instead of waiting for Enter |

```bash
armada runtime-login add personal --runtime claude
armada runtime-login add billing --runtime codex --api-key-stdin
```

### armada runtime-login adopt

Track a discovered login and verify it

```
armada runtime-login adopt <name> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name for the adopted login |
| `--config-dir <DIR>` | Config directory discover reported (used in place, never moved) |
| `--harbor <HARBOR>` | Harbor ID that hosts the login (default: the Admiral host) |
| `--mode <MODE>` | host-default (default) or config-directory, as discover reported it |
| `-r, --runtime <RUNTIME>` | Harness: claude (default), codex, gemini, agy, cursor, opencode, pi, mux |

```bash
armada runtime-login adopt work --runtime codex --config-dir ~/.armada/logins/work
```

### armada runtime-login discover

List untracked login locations on the Admiral host or a Harbor

```
armada runtime-login discover [options]
```

| Argument or option | What it does |
|---|---|
| `--harbor <HARBOR>` | Harbor ID to look on (default: the Admiral host) |

### armada runtime-login drain

Stop new missions on a runtime login and report what still runs

```
armada runtime-login drain <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

### armada runtime-login import

Copy the host's current login (or --file) into a runtime login, then verify

```
armada runtime-login import <login> [options]
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |
| `--file <PATH>` | Credential file on the login's host to copy (default: the host's current login) |

### armada runtime-login list

List runtime logins with status and the 5-hour and weekly limits left

```
armada runtime-login list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--admiral-host` | Only logins on the Admiral host |
| `--harbor <HARBOR>` | Only logins on this Harbor (name or ID) |
| `--name <TEXT>` | Only logins whose name contains this text |
| `--runtime <RUNTIME>` | Only logins of this harness (claude, codex, gemini, agy, ...) |
| `--sort <ORDER>` | Order rows by: name (default); usage (most used limit first, every page), five-hour or weekly (least left first); expiry (soonest first); status; checked (oldest check first). Unknown values sort last |
| `--status <STATUS>` | Only logins with this status: signed-in, signed-out, expired, not-verified, host-unreachable, check-failed |

```bash
armada runtime-login list --runtime claude
armada runtime-login list --sort weekly
```

### armada runtime-login open-terminal

Open a sign-in terminal on the login's host with the command ready (when the host allows it)

```
armada runtime-login open-terminal <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

```bash
armada runtime-login open-terminal work
```

### armada runtime-login remove

Remove a runtime login (--replacement &lt;login> or --unbind for bound captains)

```
armada runtime-login remove <login> [options]
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |
| `--replacement <LOGIN>` | Move the bound captains to this login (same runtime and host) |
| `--unbind` | Return the bound captains to the host default login |
| `-y, --yes` | Do not ask for confirmation (required without a terminal) |

```bash
armada runtime-login remove work --unbind
```

### armada runtime-login set-key

Set an API-key login's key from standard input (never an argument)

```
armada runtime-login set-key <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

```bash
armada runtime-login set-key billing < key.txt
```

### armada runtime-login show

Show a runtime login, its usage and its captains

```
armada runtime-login show <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

### armada runtime-login sign-in

Print the commands that sign a runtime login in on its host

```
armada runtime-login sign-in <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

```bash
armada runtime-login sign-in personal
```

### armada runtime-login update

Update a runtime login (omitted options keep their values)

```
armada runtime-login update <login> [options]
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |
| `--active` | Whether the login accepts new missions (true reactivates a drained login) |
| `--config-dir <DIR>` | New config directory on the host; "" clears it (resets the status to not verified) |
| `--max-concurrent <N>` | Most missions at once across the login's captains (1-64); 0 clears the cap |
| `--mode <MODE>` | host-default, config-directory or api-key (resets the status to not verified) |
| `-n, --name <NAME>` | New name |
| `--notes <TEXT>` | Operator notes; "" clears them |

### armada runtime-login verify

Check a runtime login on its host now

```
armada runtime-login verify <login>
```

| Argument or option | What it does |
|---|---|
| `login` | Runtime login ID (rlg_...) or name |

```bash
armada runtime-login verify personal
```

## armada scratch

Manage scratch workspaces: directories of missions without a repository

### armada scratch clean

Delete a scratch workspace's directory now

```
armada scratch clean <ID> [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Scratch workspace id (swk_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada scratch list

List scratch workspaces

```
armada scratch list
```

### armada scratch show

Show a scratch workspace and its files

```
armada scratch show <ID>
```

| Argument or option | What it does |
|---|---|
| `ID` | Scratch workspace id (swk_ prefix) |

## armada secret

Manage the vault: secrets the Admiral keeps encrypted

### armada secret add

Store a secret (value from stdin, --from-file or a prompt), or name one that is on a Harbor or with a provider

```
armada secret add <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name: letters, digits, dot, dash and underscore |
| `--description <TEXT>` | What the secret is for |
| `--expires <WHEN>` | When the value expires: a date such as 2027-03-31, or a number of days such as 90d |
| `--field <FIELD>` | The field of the provider's answer that is the value |
| `--from-file <PATH>` | Read the value from this file. Without it the value is asked for without echo. From another program: --from-file &lt;(command) |
| `--harbor <ID>` | Keep the value only on the computer of this Harbor (hbr_). You enter it there, not here |
| `--key <KEY>` | What the provider looks up: a variable, a path, the name at the secret manager, a program or a token endpoint |
| `--kind <KIND>` | Kind: Token (default), Password, RegistryKey, File, KeyPair, SigningKey, WebhookSecret, PeerCredential or Other |
| `--provider <PROVIDER>` | Where the value comes from: Stored (default), EnvironmentVariable, FilePath, AwsSecretsManager, AzureKeyVaultSecret, HashiCorpVault, OnePassword, LeaseCommand or LeaseTokenExchange |
| `--replace` | Replace the value of the secret of that name instead of creating one. The same as armada secret replace |

### armada secret grant

Let an employee, a tool server or a workflow profile use a secret (--preview says what it would do)

```
armada secret grant <SECRET> [options]
```

| Argument or option | What it does |
|---|---|
| `SECRET` | Secret name or id (sec_ prefix) |
| `--brokered` | Keep the value with Armada, whose tools use it for the run |
| `--days <VALUE>` | Days until it ends (default: it does not) |
| `--delegable` | Let the employee pass it down to employees below it |
| `--duty <VALUE>` | Duty it may be used for, such as Build (repeatable; default every duty) |
| `--employee <VALUE>` | Employee that receives it, by name or id (emp_ prefix) |
| `--file` | Hand the value over as an owner-only file that is removed when the run ends |
| `--file-name <VALUE>` | Name of that file |
| `--harbor <VALUE>` | Harbor (hbr_ prefix) that a value the Admiral keeps may be sent to |
| `--key-reach <VALUE>` | What the key itself can do where it was issued, in your words |
| `--preview` | Say what it would do and grant nothing |
| `--registry <VALUE>` | Registry it may publish to (repeatable; required for a registry key) |
| `--tool-server <VALUE>` | Tool server of that employee that receives it instead, by name or id |
| `--variable <VALUE>` | Variable that holds the value, or the path of its file with --file (default: the name of the secret in capitals) |
| `--vessel <VALUE>` | Vessel it may be used on, by name or id, or * for every vessel and for conversations (repeatable) |
| `--workflow-profile <VALUE>` | Workflow profile (wfp_ prefix) whose checks receive it when a person starts them |

### armada secret grants

List who may use which secret, where and how

```
armada secret grants [options]
```

| Argument or option | What it does |
|---|---|
| `--all` | Show the grants that were taken back too |

### armada secret list

List secrets without their values

```
armada secret list
```

### armada secret remove

Delete a secret

```
armada secret remove <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Secret name or id (sec_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada secret replace

Replace the value of a secret (from stdin, --from-file or a prompt)

```
armada secret replace <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name: letters, digits, dot, dash and underscore |
| `--description <TEXT>` | What the secret is for |
| `--expires <WHEN>` | When the value expires: a date such as 2027-03-31, or a number of days such as 90d |
| `--from-file <PATH>` | Read the value from this file. Without it the value is asked for without echo. From another program: --from-file &lt;(command) |

### armada secret reveal

Print the value of a secret and nothing else

```
armada secret reveal <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Secret name or id (sec_ prefix) |
| `--reason <TEXT>` | Why the value is needed. A person must give one; a personal token scoped to the secret may leave it out |

### armada secret reveals

List who revealed which secret, when and why

```
armada secret reveals
```

### armada secret revoke

Take a secret grant back

```
armada secret revoke <GRANT> [options]
```

| Argument or option | What it does |
|---|---|
| `GRANT` | Grant id (sgr_ prefix), as `armada secret grants` shows it |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada secret rotate-key

Change the master key, and encrypt every stored value again under it

```
armada secret rotate-key [options]
```

| Argument or option | What it does |
|---|---|
| `-y, --yes` | Confirm. Older database backups cannot be read without the key this discards |

### armada secret uses

List which run received which secret, when and where

```
armada secret uses [options]
```

| Argument or option | What it does |
|---|---|
| `--grant <VALUE>` | Only this grant (sgr_ prefix) |
| `--run <VALUE>` | Only this run: a mission or check run id |
| `--secret <VALUE>` | Only this secret (sec_ prefix) |

## armada server

Manage the Admiral server

### armada server reset-admin

Give an administrator who lost the password a one-time sign-in code, on the Admiral's computer

```
armada server reset-admin [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--email <EMAIL>` | The administrator's email (default: the first administrator, or the only one) |

### armada server restart

Restart the Admiral server

```
armada server restart [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada server start

Start the Admiral server

```
armada server start
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada server status

Check Admiral server health

```
armada server status
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

### armada server stop

Stop the Admiral server

```
armada server stop [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

## armada status

Show status dashboard (contextual to current repo)

```
armada status [options]
```

Takes the paging options `--max-results` and `--skip`.

| Argument or option | What it does |
|---|---|
| `-a, --all` | Show status for all vessels |
| `--work` | List the open work: each unfinished mission with its state, place, reason and next step. Only this list takes --max-results and --skip |

```bash
armada status
armada status --all
armada status --work
```

## armada token

Manage tokens for scripts, Harbors and agent harnesses

### armada token create

Create a token (--kind personal, harbor, harness or provisioning)

```
armada token create [options]
```

| Argument or option | What it does |
|---|---|
| `--approve <KINDS>` | Lend a harness token of yours these approvals, comma separated: Proposal, Deployment, MissionReview, CommandRequest. Asks for your password |
| `--days <DAYS>` | Days until the token stops working (default: it does not) |
| `--harbor <ID>` | Harbor ID (hbr_...) the Harbor token belongs to; required with --kind harbor |
| `--kind <KIND>` | Kind: personal (default), harbor (a Harbor token), harness or provisioning |
| `--name <NAME>` | Name of the token |
| `--reveal <SECRETS>` | Let a personal token reveal these secrets, comma separated names or ids. Tenant admins; asks for your password |
| `--user <ID>` | Owner, when an administrator creates it for somebody else (usr_ prefix) |

### armada token enroll

Create an enrollment code for another machine, or exchange one here with --redeem

```
armada token enroll [options]
```

| Argument or option | What it does |
|---|---|
| `--harbor <ID>` | Harbor ID (hbr_...): the code then yields a Harbor token for it |
| `--hours <HOURS>` | Hours the code works (default: 24) |
| `--name <NAME>` | Name of the token |
| `--redeem` | Exchange a code on this machine, read from the terminal or from stdin, and keep the token |
| `--user <ID>` | Owner, when an administrator creates it for somebody else (usr_ prefix) |

### armada token list

List tokens without their values

```
armada token list [options]
```

| Argument or option | What it does |
|---|---|
| `--sessions` | Show sessions too |

### armada token reveal

Print the value of a stored token (administrators)

```
armada token reveal <ID> [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Credential id (crd_ prefix) |
| `--reason <TEXT>` | Why the value is needed. It is recorded, and the owner of the token is told |

### armada token reveals

List who revealed which token, when and why

```
armada token reveals
```

### armada token revoke

Revoke a token

```
armada token revoke <ID> [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Credential id (crd_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada token rotate

Replace the value of a token, or of every token issued before 2.0

```
armada token rotate [ID] [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Credential id (crd_ prefix) |
| `--issued-before-upgrade` | Replace every token a 1.x release issued |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada token update

Change what a token may do (--approve &lt;kinds>, --reveal &lt;secrets>)

```
armada token update <ID> [options]
```

| Argument or option | What it does |
|---|---|
| `ID` | Credential id (crd_ prefix) |
| `--approve <KINDS>` | The approvals this harness token holds, comma separated: Proposal, Deployment, MissionReview, CommandRequest; "" takes them all back. One it keeps keeps its vessel and expiry. Only its owner; asks for your password |
| `--reveal <SECRETS>` | The secrets this personal token may reveal, comma separated names or ids; "" takes the right away. Tenant admins; asks for your password |

## armada toolchain

Show the tools publishing relies on

### armada toolchain list

List the tools publishing relies on and their versions on each host

```
armada toolchain list [options]
```

| Argument or option | What it does |
|---|---|
| `--host <HOST>` | One host: admiral or a Harbor ID |
| `--probe` | Ask the connected hosts again first |

## armada toolserver

Manage tool servers: MCP servers employees may be given

### armada toolserver add

Register a tool server (--command or --url, and --effect)

```
armada toolserver add <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Name of the server: letters, digits, '-' and '_' |
| `--arg <ARGUMENT>` | An argument of the command; repeat for more |
| `--command <COMMAND>` | Command of a stdio server, without arguments |
| `--description <TEXT>` | What the server is for |
| `--effect <CLASS>` | What its tools can do: ReadOnly, Writes or Outward |
| `--env <NAME=SECRET>` | An environment variable from a vault secret, as NAME=SECRET; repeat for more |
| `--header <NAME=SECRET>` | A header from a vault secret, as NAME=SECRET; repeat for more |
| `--host <HOST>` | Where it may run: admiral or a Harbor id; repeat for more |
| `--tool <TOOL>` | A tool runs may use; repeat for more. None allows every tool |
| `--url <URL>` | Address of a streamable HTTP server |

### armada toolserver grant

Give a tool server to an employee

```
armada toolserver grant <SERVER> <EMPLOYEE>
```

| Argument or option | What it does |
|---|---|
| `SERVER` | Tool server name or id (tls_ prefix) |
| `EMPLOYEE` | Employee name or id (emp_ prefix) |

### armada toolserver list

List tool servers and their last probe

```
armada toolserver list
```

### armada toolserver probe

Ask a tool server for its tools and record its health

```
armada toolserver probe <SERVER>
```

| Argument or option | What it does |
|---|---|
| `SERVER` | Tool server name or id (tls_ prefix) |

### armada toolserver remove

Remove a tool server and every grant of it

```
armada toolserver remove <SERVER> [options]
```

| Argument or option | What it does |
|---|---|
| `SERVER` | Tool server name or id (tls_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada toolserver revoke

Take a tool server away from an employee

```
armada toolserver revoke <SERVER> <EMPLOYEE> [options]
```

| Argument or option | What it does |
|---|---|
| `SERVER` | Tool server name or id (tls_ prefix) |
| `EMPLOYEE` | Employee name or id (emp_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada toolserver update

Change a tool server; an option left out keeps its value

```
armada toolserver update <SERVER> [options]
```

| Argument or option | What it does |
|---|---|
| `SERVER` | Tool server name or id (tls_ prefix) |
| `--arg <ARGUMENT>` | An argument of the command; repeat for more |
| `--command <COMMAND>` | Command of a stdio server, without arguments |
| `--description <TEXT>` | What the server is for |
| `--effect <CLASS>` | What its tools can do: ReadOnly, Writes or Outward |
| `--env <NAME=SECRET>` | An environment variable from a vault secret, as NAME=SECRET; repeat for more |
| `--header <NAME=SECRET>` | A header from a vault secret, as NAME=SECRET; repeat for more |
| `--host <HOST>` | Where it may run: admiral or a Harbor id; repeat for more |
| `--name <NAME>` | A new name |
| `--tool <TOOL>` | A tool runs may use; repeat for more. None allows every tool |
| `--url <URL>` | Address of a streamable HTTP server |

## armada trial

Trials and shadow runs of retuned employees

### armada trial list

List running trials; --all lists ended ones too

```
armada trial list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `--all` | Also list trials that ended |
| `--employee <ID>` | Only the trials of this employee (emp_ id) |

### armada trial show

Show a trial with its counts and outcome

```
armada trial show <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Trial ID (trl_ prefix) |
| `--reason <TEXT>` | Why, kept on the record |

### armada trial start

Try a draft revision as a trial, or with --shadow as a read-only replay

```
armada trial start <name> <revision> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Employee ID or name (for example Software Engineer or Code Reviewer) |
| `revision` | Number of the draft revision to try |
| `--missions <COUNT>` | Missions in the window, or replays for a shadow run |
| `--reason <TEXT>` | Why, kept on the record |
| `--shadow` | Replay finished missions read only instead of taking a share of real ones |
| `--share <PERCENT>` | Share of real missions, 1 to 100 (default 20) |

```bash
armada trial start "Software Engineer" 5 --shadow
```

### armada trial stop

Stop a trial early; its revision is rolled back

```
armada trial stop <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Trial ID (trl_ prefix) |
| `--reason <TEXT>` | Why, kept on the record |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

## armada trigger

Manage triggers: what starts work on a webhook, an Armada event or a GitHub delivery

### armada trigger create

Create a trigger and print its signing secret once

```
armada trigger create [options]
```

| Argument or option | What it does |
|---|---|
| `--authority <KINDS>` | Comma-separated authority kinds of the employee's that what it starts may use |
| `--channel <CHANNEL>` | Chat: the linked channel (chl_ id or its name); see armada chat link list |
| `--employee <EMPLOYEE>` | The employee the work runs as (name or emp_ id) |
| `--events <TYPES>` | Comma-separated event types (Event: mission.failed, pool.*; GitHub: issues, pull_request, ...) |
| `--filter <FILTER>` | Event: only this vessel id. GitHub: only this repository (owner/name). Chat: only messages with one of these words, comma-separated |
| `--intake <ACTION>` | What an intake rule does: CreateObjective, FileMessage or WakeEmployee |
| `--kind <KIND>` | Webhook, Event, GitHub or Chat |
| `--labels <MAPPINGS>` | Comma-separated label mappings, label=Kind or label=Priority (for example bug=Bug,urgent=P0) |
| `--name <NAME>` | Name, unique in the tenant |
| `--pipeline <PIPELINE>` | The pipeline a Pipeline target dispatches (name or ppl_ id) |
| `--rate <N>` | Deliveries accepted per minute, 1 to 600 |
| `--sender <SENDER>` | Chat: only messages of this person (usr_ id) or of this account at the chat service |
| `--standing-order <ID>` | The standing order a StandingOrder target wakes |
| `--target <TARGET>` | What it starts: StandingOrder, Employee, Pipeline or IntakeRule |
| `--vessel <ID>` | The vessel of a Pipeline target or of an intake rule's objectives (vsl_ id) |
| `--work-duty <DUTY>` | The duty of the dispatched work, for example Operate, instead of a pipeline |
| `--work-employee <EMPLOYEE>` | The employee that does the dispatched work (name or emp_ id), instead of a pipeline |

### armada trigger delete

Delete a trigger

```
armada trigger delete <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Trigger name or id (trg_ prefix) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada trigger fires

List the deliveries a trigger received and what they started

```
armada trigger fires <NAME>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `NAME` | Trigger name or id (trg_ prefix) |

### armada trigger list

List triggers

```
armada trigger list
```

### armada trigger show

Show a trigger

```
armada trigger show <NAME>
```

| Argument or option | What it does |
|---|---|
| `NAME` | Trigger name or id (trg_ prefix) |

### armada trigger test

Say what a sample payload would start; --fire fires it

```
armada trigger test <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Trigger name or id (trg_ prefix) |
| `--event <NAME>` | The X-GitHub-Event of a GitHub sample, or the event type of an Event sample |
| `--fire` | Fire the sample, skipping the signature, rate and replay checks |
| `--payload-file <PATH>` | File holding the sample body, as a sender would post it |

### armada trigger update

Change a trigger, turn it on or off, or rotate its secret

```
armada trigger update <NAME> [options]
```

| Argument or option | What it does |
|---|---|
| `NAME` | Trigger name or id (trg_ prefix) |
| `--authority <KINDS>` | Comma-separated authority kinds of the employee's that what it starts may use |
| `--channel <CHANNEL>` | Chat: the linked channel (chl_ id or its name); see armada chat link list |
| `--disable` | Turn the trigger off: deliveries are refused with TriggerDisabled |
| `--employee <EMPLOYEE>` | The employee the work runs as (name or emp_ id) |
| `--enable` | Turn the trigger on |
| `--events <TYPES>` | Comma-separated event types (Event: mission.failed, pool.*; GitHub: issues, pull_request, ...) |
| `--filter <FILTER>` | Event: only this vessel id. GitHub: only this repository (owner/name). Chat: only messages with one of these words, comma-separated |
| `--intake <ACTION>` | What an intake rule does: CreateObjective, FileMessage or WakeEmployee |
| `--kind <KIND>` | Webhook, Event, GitHub or Chat |
| `--labels <MAPPINGS>` | Comma-separated label mappings, label=Kind or label=Priority (for example bug=Bug,urgent=P0) |
| `--name <NAME>` | Name, unique in the tenant |
| `--pipeline <PIPELINE>` | The pipeline a Pipeline target dispatches (name or ppl_ id) |
| `--rate <N>` | Deliveries accepted per minute, 1 to 600 |
| `--rotate-secret` | Replace the signing secret and print the new one once |
| `--sender <SENDER>` | Chat: only messages of this person (usr_ id) or of this account at the chat service |
| `--standing-order <ID>` | The standing order a StandingOrder target wakes |
| `--target <TARGET>` | What it starts: StandingOrder, Employee, Pipeline or IntakeRule |
| `--vessel <ID>` | The vessel of a Pipeline target or of an intake rule's objectives (vsl_ id) |
| `--work-duty <DUTY>` | The duty of the dispatched work, for example Operate, instead of a pipeline |
| `--work-employee <EMPLOYEE>` | The employee that does the dispatched work (name or emp_ id), instead of a pipeline |

## armada tui

Open the Armada terminal UI

```
armada tui [options]
```

| Argument or option | What it does |
|---|---|
| `--route <PATH>` | Route to open after sign-in, for example /missions?tab=voyages |

```bash
armada tui
armada tui --server http://127.0.0.1:7890
armada tui --profile work
```

## armada unfreeze

Release a freeze

```
armada unfreeze <freeze> [options]
```

| Argument or option | What it does |
|---|---|
| `freeze` | Freeze ID (frz_...); armada freeze list shows them |
| `--close` | For a lineage a guard froze: cancel what is left of it and close it |
| `--limit <LIMIT>` | For a lineage a guard froze: let this lineage alone go on up to this limit |
| `--reason <TEXT>` | Why it is released |

## armada usage

Show tokens and their API-equivalent cost

```
armada usage [options]
```

| Argument or option | What it does |
|---|---|
| `--by <WHAT>` | What to add up: employee, subtree, executive, lineage or login (default employee) |
| `--csv <FILE>` | Write every row as CSV to this file |
| `--from <DAY>` | First day, yyyy-MM-dd, in the tenant time zone |
| `--limit <N>` | Rows, 1 to 500 (default 20; every row with --json) |
| `--range <RANGE>` | Days or weeks up to today, such as 7d or 12w (default 7d) |
| `--to <DAY>` | Last day, included (default today) |

```bash
armada usage --by subtree --range 30d
```

## armada vessel

Manage vessels (repositories)

### armada vessel add

Register a new vessel

```
armada vessel add <name> <repoUrl> [options]
```

| Argument or option | What it does |
|---|---|
| `name` | Name of the vessel |
| `repoUrl` | Remote repository URL |
| `-b, --branch <BRANCH>` | Default branch name |
| `-f, --fleet <FLEET>` | Fleet name or ID |

### armada vessel concurrency

Show a vessel's voyage slots, waiting missions and slot wait

```
armada vessel concurrency <vessel>
```

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |

```bash
armada vessel concurrency my-repo
```

### armada vessel doctor

List a vessel's recurring black box configuration recommendations

```
armada vessel doctor <vessel> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |
| `--window-days <DAYS>` | How many days back to look (default 30) |

```bash
armada vessel doctor my-repo --window-days 30
```

### armada vessel history

Show a vessel's commit history or activity heatmap (accepts name or ID)

```
armada vessel history <vessel> [options]
```

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |
| `--all` | Page through the whole history |
| `--before <WHEN>` | Only commits before this date (yyyy-MM-dd, the start of that day in UTC) or ISO 8601 instant |
| `-b, --branch <BRANCH>` | Branch to read (default: the vessel's default branch) |
| `--from <DATE>` | Heatmap first day, yyyy-MM-dd (default: 364 days before --to) |
| `--heatmap` | Print the commit activity heatmap (last year, or --from/--to) |
| `-n, --limit <N>` | Commits per page, 1-200 (default 50) |
| `--to <DATE>` | Heatmap last day, yyyy-MM-dd (default: today) |

```bash
armada vessel history my-repo --before 2026-01-01
armada vessel history my-repo --heatmap
```

### armada vessel import

Discover repositories and import them as vessels

```
armada vessel import [paths] [options]
```

| Argument or option | What it does |
|---|---|
| `paths` | Directories to import (a non-repository directory is scanned for repositories) |
| `--apply` | Apply the recommended fleets automatically when categorization completes |
| `--captain <CAPTAIN>` | Captain ID (cpt_) that recommends fleets |
| `--categorize` | After the import, have a captain recommend fleets for the imported repositories (requires --captain) |
| `--depth <N>` | Maximum scan depth below each root (1-16) |
| `--dry-run` | Show the candidates without importing |
| `-f, --fleet <FLEET>` | Fleet name or ID for the imported vessels |
| `--prompt-file <PATH>` | File with categorization instructions (default: the import.fleet_categorization prompt template) |
| `-r, --root <DIR>` | Root to scan for git repositories (repeatable) |
| `-y, --yes` | Import without prompting |

```bash
armada vessel import ~/Code/my-repo --root ~/Code --dry-run
```

### armada vessel list

List all vessels

```
armada vessel list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-f, --fleet <FLEET>` | Filter by fleet name or ID |

### armada vessel overlap-preview

Preview a mission's overlaps and brief lint on a vessel (nothing is dispatched)

```
armada vessel overlap-preview <vessel> [options]
```

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |
| `--brief <TEXT>` | The mission brief (description) text |
| `--brief-file <PATH>` | Read the brief from a file (- reads stdin) |
| `--depends-on <MISSION>` | The mission this one would depend on (msn_ ID) |
| `--duty <DUTY>` | Duty the dispatch would name |
| `--employee <EMPLOYEE>` | Employee the dispatch would name, by name or ID |
| `--exclude-mission <MISSION>` | Leave this mission out of the comparison (msn_ ID, for a mission being edited) |
| `--mode <MODE>` | Mode the mission would have: Implementation (default), Audit or Research |
| `--owned-path <PATH>` | Path the mission may change (repeatable) |
| `--pipeline <PIPELINE>` | Pipeline the dispatch would name, by name or ID |
| `--title <TITLE>` | Mission title |

```bash
armada vessel overlap-preview my-repo --brief-file brief.md
```

### armada vessel remove

Decommission a vessel (accepts name or ID)

```
armada vessel remove <vessel> [options]
```

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada vessel reservations

List a vessel's soft directory reservations

```
armada vessel reservations <vessel>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |

### armada vessel scaffold

Create a new repository from a template or from nothing and register it

```
armada vessel scaffold <account/name> [options]
```

| Argument or option | What it does |
|---|---|
| `account/name` | The new repository, as account/name |
| `-b, --branch <BRANCH>` | Default branch name (default main) |
| `-d, --description <TEXT>` | One line about the repository |
| `--dry-run` | Print what would happen without creating anything |
| `-f, --fleet <FLEET>` | Fleet name or ID the vessel joins |
| `--instructions-file <FILE>` | File with what a mission writes before the first commit |
| `-t, --template <TEMPLATE>` | Template the Admiral offers; omit to start from nothing |
| `--visibility <VISIBILITY>` | Private (default), Internal or Public |

```bash
armada vessel scaffold acme/billing --fleet backend --template service --dry-run
```

### armada vessel update

Update a vessel's settings (accepts name or ID)

```
armada vessel update <vessel> [options]
```

| Argument or option | What it does |
|---|---|
| `vessel` | Vessel name or ID |
| `--serialize-overlapping-missions` | Chain a mission that overlaps an active one after it (true or false) |

```bash
armada vessel update my-repo --serialize-overlapping-missions true
```

## armada voyage

Manage voyages (batches of missions)

### armada voyage cancel

Cancel a voyage

```
armada voyage cancel <voyage> [options]
```

| Argument or option | What it does |
|---|---|
| `voyage` | Voyage ID or title |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada voyage cascade

Show which failure in a voyage took the others down

```
armada voyage cascade <voyageId>
```

| Argument or option | What it does |
|---|---|
| `voyageId` | Voyage ID (vyg_) |

```bash
armada voyage cascade vyg_abc123
```

### armada voyage create

Launch a new voyage with missions

```
armada voyage create <title> [options]
```

| Argument or option | What it does |
|---|---|
| `title` | Voyage title |
| `--captain <CAPTAIN>` | Run on this captain (ID or name); not strict unless --strict |
| `--duty <DUTY>` | Kind of work every mission is: General, Plan, Specify, Build, Test, Lint, ReviewUsability, Judge, Record, Research, Triage, Release, Operate, SecurityReview or Document. Alone, the built-in employee of the duty does it; with --employee, the employee must have the duty |
| `--employee <EMPLOYEE>` | Employee for every mission, by name or ID (for example Code Reviewer). With no pipeline each mission runs as one step with it; a multi-step pipeline picks its own employees |
| `--login <LOGIN>` | Run on any captain bound to this runtime login (ID or name); strict unless --no-strict |
| `-m, --mission <TEXT>` | Mission description (repeatable) |
| `--mode <MODE>` | Mode for every mission: Implementation (default), Audit, or Research (read-only report modes) |
| `--model <MODEL>` | With --runtime: only captains that use this model |
| `--no-strict` | Fall back to other captains when no matching captain is free (default for --captain) |
| `--pipeline <PIPELINE>` | Pipeline the missions go through, by name or ID (default: the vessel's or fleet's). 'armada pipeline compose' makes one |
| `-p, --playbook <PLAYBOOK>` | Playbook selection (repeatable): id-or-file-name[[:InlineFullContent\|InstructionWithReference\|AttachIntoWorktree]] (default InstructionWithReference) |
| `--runtime <RUNTIME>` | Run on any captain of this runtime (claude, codex, gemini, agy, ...); strict unless --no-strict |
| `--strategy <STRATEGY>` | How to pick among matching captains: lowest-usage, first-available, drain or fastest (default: the employee, then the server setting) |
| `--strict` | Wait for a matching captain instead of falling back (default for --login and --runtime) |
| `-v, --vessel <VESSEL>` | Target vessel (name or ID) |

### armada voyage failure

Show the voyage's black box entry (alias of blackbox show)

```
armada voyage failure <id> [options]
```

| Argument or option | What it does |
|---|---|
| `id` | Black box entry ID (bbx_), or a mission (msn_) or voyage (vyg_) ID where the command accepts one |
| `--brief` | Print only the Markdown FIX THIS brief to stdout (pipe it: \| pbcopy) |
| `--redact-hosts` | Strip host paths from the brief |

```bash
armada voyage failure vyg_abc123
```

### armada voyage list

List all voyages

```
armada voyage list [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `-s, --status <STATUS>` | Filter by voyage status |

### armada voyage retry

Retry failed missions in a voyage

```
armada voyage retry <voyage>
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `voyage` | Voyage ID or title |

### armada voyage show

Show voyage details (accepts name or ID)

```
armada voyage show <voyage>
```

| Argument or option | What it does |
|---|---|
| `voyage` | Voyage ID or title |

### armada voyage tree

Show a voyage's missions as a tree of parents, children and stages

```
armada voyage tree <voyage>
```

| Argument or option | What it does |
|---|---|
| `voyage` | Voyage ID or title |

```bash
armada voyage tree vyg_abc123
```

### armada voyage why

Explain why a voyage is not finished: every blocker and what to do about it

```
armada voyage why <voyage>
```

| Argument or option | What it does |
|---|---|
| `voyage` | Voyage ID or title |

```bash
armada voyage why vyg_abc123
```

## armada wake

Wakes of standing orders, and one-time wakes

### armada wake cancel

Cancel a one-time wake that still waits

```
armada wake cancel <wake> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `wake` | The one-time wake (wak_...) |
| `-y, --yes` | Do not ask (required without a terminal, and with --json) |

### armada wake list

List wakes

```
armada wake list [wake] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `wake` | Wake ID (wak_...) to show; leave out to list |
| `--employee <ID>` | Only the wakes of this employee (ID) |
| `--order <ID>` | Only the wakes of this standing order (ID) |
| `--outcome <OUTCOME>` | Quiet, Acted, Attention, Escalated, Failed, Skipped or Unreported |
| `--status <STATE>` | Waiting (one-time wakes), Claimed, Running or Ended (default: all) |

### armada wake schedule

Wake an employee once, at a time or after a delay

```
armada wake schedule <employee> <note> [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `employee` | The employee to wake (ID or name) |
| `note` | What to look at or do then |
| `--after <DURATION>` | How long from now, for example 30m, 2h or 3d |
| `--at <TIME>` | The time, for example "2027-01-04 09:00"; this computer's time unless it has an offset |

```bash
armada wake schedule Watcher "Check that the deploy is healthy" --after 2h
```

### armada wake show

Show a wake

```
armada wake show [wake] [options]
```

Takes the paging options `--max-results`, `--skip` and `--continuation-token`.

| Argument or option | What it does |
|---|---|
| `wake` | Wake ID (wak_...) to show; leave out to list |
| `--employee <ID>` | Only the wakes of this employee (ID) |
| `--order <ID>` | Only the wakes of this standing order (ID) |
| `--outcome <OUTCOME>` | Quiet, Acted, Attention, Escalated, Failed, Skipped or Unreported |
| `--status <STATE>` | Waiting (one-time wakes), Claimed, Running or Ended (default: all) |

## armada watch

Live-updating status dashboard

```
armada watch [options]
```

| Argument or option | What it does |
|---|---|
| `-c, --captain <CAPTAIN>` | Filter to a specific captain |
| `-i, --interval <SECONDS>` | Refresh interval in seconds (default: 5) |

```bash
armada watch
armada watch --interval 2
```

## armada whoami

Show who you are signed in as

```
armada whoami
```
