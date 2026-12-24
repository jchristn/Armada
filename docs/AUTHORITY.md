# Authority

Authority is what an employee may do through Armada without asking a person. An employee holds none until a person
grants it, so out of the box every executive asks before it starts work. With this page you can grant an employee what it
needs and no more, read why it asked or was refused, decide who answers when it asks, lend an approval to an agent harness,
and know which acts stay with a person whatever anyone grants.

Authority governs calls to Armada's tools. A shell command or a file write that a captain makes with its own tools follows
the command policy instead ([CAPTAINS.md](CAPTAINS.md#cli-tool-permissions)). Neither is an operating system boundary:
[CONTAINMENT.md](CONTAINMENT.md) says what holds against a captain that sets out to go around them.

## How a call is decided

Every call an employee's run makes is checked by the Admiral against the employee, in this order:

1. An act that only a person may do is refused (`PersonOnly`). So is a tool that has no declaration.
   So is an act that concerns the whole server, such as `backup`, `stop_server`, `purge_blackbox` or `run_blackbox_gc`
   (every `AdminOnly` tool but those that store a command a host runs, such as `create_battery_pack`, which keep their own
   path to a server administrator's approval): only a server administrator does it, so the run is refused at once with `ServerAdminOnly`
   ("Only a server administrator can do this: backup. Ask one to run it."), whoever the work is for. Nothing is proposed
   and nothing appears in Needs You, because no tenant admin could approve it. A run is not shown these tools.
2. An employee may never change itself or anyone above it, nor anyone outside its own subtree.
3. The tools of the employee's duty run. A Software Engineer submits its result, a Code Reviewer its verdict.
4. When a person's request started the chain of work, the act must be one that person could do. Otherwise it waits for
   approval.
5. An employee may freeze an employee below it. Otherwise an authority item that covers the act lets it run, and the record
   names the item.
6. An employee that directs others may read. One that only does stage work may not read beyond its duty.
7. Everything else waits for approval: the employee holds no such authority, the item does not reach that vessel, a limit
   is reached, the item expired, or the person who granted it lost the right.

"Waits for approval" means different things for different runs. In a conversation the call becomes a proposal. A mission of
an employee that directs others is parked as `WaitingForApproval` with a proposal. A stage worker's call is refused with
`AuthorityRequired`, and the error names what is missing and who could approve it.

People's own calls skip all of this. A person, or a token of a person, may do what their role allows, except the acts that
need a signed-in person (below), and a command on a Harbor's host (`POST /api/v1/harbors/{id}/probe`), which only the
Harbor's owner or a server administrator may run (`HarborOwnerOnly`).

## Kinds

| Kind | Lets the employee | Scopes |
|---|---|---|
| `Dispatch` | Start, change, restart and cancel voyages and missions. `ParallelLimit` caps its unfinished work | `Fleet` or `Vessel` (required), `WorkspaceKind` |
| `ChoosePipeline` | Pick the pipeline of a voyage | `Pipeline` (required) |
| `ChooseCaptain` | Pick the captain, login, runtime, model or tier of a mission, and of an employee it hires or retunes | `Captain`, `Login`, `Runtime`, `Model`, `Tier` (one required) |
| `Hire` | Create direct reports. `HeadcountLimit` and `DepthLimit` bound them | `Duty` (required), `Captain` |
| `Retune` | Change the definition of an employee below it | `Subtree`, `RetuneClass` |
| `Retire` | Retire an employee below it | `Subtree` |
| `Land` | Merge finished work | `Fleet` or `Vessel` (required), `LandingMode` |
| `OpenPullRequest` | Open and update pull requests | `Fleet` or `Vessel` (required) |
| `CreateVessel` | Register a repository as a vessel, or create a new one ([NEW_REPOSITORIES.md](NEW_REPOSITORIES.md)); a public one needs an item that names its `Visibility` | `Account` (required), `Visibility` |
| `ActForTeam` | Take on a request from an employee below it and do it under its own authority | `Subtree` |
| `ReadAcross` | Read about employees outside its own team, and the reports they file. A report for an owner needs the same owner, and in a person's turn that person must be able to read the report. A run that read one for an owner files reports for the owner only, and writes no note, until its turn ends | `Subtree` (required) |
| `Publish` | Publish a release with a key it was granted ([PUBLISHING.md](PUBLISHING.md)) | `Registry` (required), `Vessel` |
| `ConsultOutside` | Send work and questions to a remote employee ([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)) | `RemoteEmployee` (required) |
| `UseChat` | Write first in a linked channel of Slack or Teams ([CHAT.md](CHAT.md#employees-write-first)). `RatePerHour` bounds the posts to a channel. A channel that people from outside read needs `PostOutward` instead | `Channel` (required): a link (`chl_`) or a whole connection (`chc_`) |
| `SetStandingOrders` | Create and change its own standing orders ([STANDING_ORDERS.md](STANDING_ORDERS.md)) | None |
| `PostOutward` | Post where outsiders read ([PUBLISHING.md](PUBLISHING.md#outward-posts)). `RatePerHour` bounds the posts to a channel. Without `AfterUntrusted`, a run that read text from outside asks a person first | `Channel` (required) |

`UseToolServer` is held through the [tool servers](TOOL_SERVERS.md) an employee is granted, and is shown with its other
authority. A grant of it is refused.

A scope is a kind and a value. The value `*` means any, so a wide grant is written out: a kind with a required scope is
refused without one. Each item may also be **delegable** (its holder may pass it down), and may expire.

Landing is checked when work is dispatched, because a voyage lands by the landing mode of its vessel. An employee whose
dispatch is not covered by `Land` for that mode, or by `OpenPullRequest` when the mode opens a pull request, still gets its
voyage, with landing held: the missions stop at finished work, and a proposal to land goes to the approvers.

When one mission builds on another (`parentKey`) and both wait for that answer, each lands with its own change, the parent
first. Approving the child before the parent has landed is refused (409) with the name of the parent, and its proposal stays
open. Denying the parent cancels everything that builds on it and closes those proposals.

## Granting and taking back

```bash
armada authority grant Product dispatch --scope Vessel=my-app --reason "Runs the payments work" --dry-run
armada authority grant Product dispatch --scope Vessel=my-app --reason "Runs the payments work"
armada authority show Product
armada authority revoke Product <item id>
```

`--dry-run` shows what the item would allow and changes nothing. The same request over REST:

```bash
curl -X POST http://localhost:7890/api/v1/employees/emp_abc123/authority -H "X-Token: $SESSION" -H "X-Armada-Elevation: $ELEVATION" \
  -H "Content-Type: application/json" \
  -d '{ "Kind": "Dispatch", "Scopes": [ { "Kind": "Vessel", "Value": "vsl_abc123" } ], "Reason": "Runs the payments work" }'
```

Rules for a grant:

- Only a signed-in person grants, with a fresh [elevation](#elevation), from every client. No token can.
- You may grant only what you could do yourself. `Hire`, `Retune`, `Retire` and `ActForTeam` need someone who may manage the
  employee; every other kind needs a tenant admin.
- A tenant-wide employee needs a tenant admin. Your own employees you manage yourself.

An item is `Active`, `Expired`, `Revoked` or `Stopped`. It never outlives the right of the person who granted it: when that
person leaves, is deactivated or could no longer do the act, the item is `Stopped`, the owner of the organization is told
once, and the employee asks again. Revoking an item takes down everything that was passed down from it. Granting and
revoking are recorded as `authority.granted` and `authority.revoked` events.

A new executive gets its authority in the same step that creates it, from a starting point
([EXECUTIVES.md](EXECUTIVES.md#creating-an-executive)). Approving a proposal with **approve and allow from now on** grants
the narrowest item that would have covered it.

## Passing authority down

An executive passes a delegable item to an employee below it with the `grant_authority` tool of its own run. The new item
has to fit inside the one it comes from, in scopes, limits and expiry, and a person behind the work must be able to grant
it. It stops when its source stops. A hire's authority is computed the same way, so an organization never holds more than
its root was given.

`ActForTeam` lets a manager take a request from below off the approvers' list: the act is checked again under the
manager's own authority, the item must be one the manager may pass down, and the record names both employees. A request
that no manager takes on reaches the people who approve for the executive at the top.

## Who answers a request

A proposal goes to the executive's owner, the members of its office who may approve, the tenant admins, and the person
whose request raised it. Each may approve only an act their own role covers. With no owner, as for the CEO until
you give it one, the tenant admins and the person who asked are left. See
[EXECUTIVES.md](EXECUTIVES.md#what-the-executive-does-with-your-request) for the choices on the card.

## Acts that stay with a person

Some acts are never authority. No employee can be given them, and no token can do them either, so a script, an agent's
harness token and a run all get `403` with `Code` `PersonOnly`. They take a session that a person signed in to: the
dashboard, the mobile app, the TUI, the Harbor app, or the CLI after `armada login`. MCP accepts no session, so an act
that is only ever a person's has no MCP tool.

| Area | Only a person may |
|---|---|
| Approvals | Approve a proposal, a deployment, a mission review or one call of a command permission request, unless they lent that kind to a harness token of their own (below). Let a whole conversation act or run commands without asking. Answer an escalation or decide a dispute that reached a person. Turn on a standing approval. Say that the repositories a release left for a person are taken care of. Give an inbox item an answer its kind does not declare |
| Versions | Approve the version of a release, declare its push lost, or withdraw it. Let the work of an objective write a version number. Change the version number of a release |
| Authority | Grant authority. Create an executive or change who belongs to its office. Change the person an employee or executive answers to. Lock or unlock a definition. Restore a retired employee. Apply an organization manifest that grants authority, or revert one. [Reorganize into the company structure](EMPLOYEES.md#the-company-structure). Set how many seeded defects a reviewer must catch (the `verification` settings). Store a rule or a policy that lets commands run without asking, including `Bypass` on a captain or an employee and the `permissions` settings |
| Identity | Create a user or a tenant. Set a user's password, email or role. Create, replace or reactivate a token, a Harbor or harness credential or an enrollment code. Change the remote access settings (`remoteControl`). Restore a backup or reset the server |
| Secrets and tokens | Create, replace or delete a secret or a grant of one. Change the master key. Reveal a token. Lend a token an approval, or the right to reveal. Change where the black box keeps and sends the records of every tenant (`blackBox.storage`, `blackBox.summaryEndpointId`), or which host variables and key files reach a captain that runs under a login (`runtimeLogins.managedRoot`, `runtimeLogins.launch`) |
| Evaluation | Approve the evaluation set that gates a retune, or withdraw it ([RETUNING.md](RETUNING.md)) |
| Outside | Connect Slack or Teams, or change a connection. Link a chat channel, or change, test or remove a link. Link one's own chat account. Register or widen an A2A peer, accept the changed Agent Card of a remote employee, and raise an employee's exposure. MCP has no tool for the chat acts ([CHAT.md](CHAT.md#over-mcp)) |
| Triggers | Create, change, test or delete a trigger. The MCP tools for them exist so that an employee's call becomes a proposal; a person's token is refused ([TRIGGERS.md](TRIGGERS.md)) |
| Hosts | Run a command one chooses on a host: probe a Harbor, run a workspace command (the dashboard terminal), run a check with a command override or run such a check again, run a fleet action that runs a command (a `Command` action, or one with an applicability command), or rebuild the Admiral (`POST /api/v1/server/rebuild`, which builds and runs code on its host as the Admiral). Name the vessel the Admiral rebuilds itself from (`selfVesselId`). Create or change a command that a record stores and Armada runs later: a workflow profile's commands, a vessel's commands, a fleet action's command, a stdio tool server's command, a registry package's commands, a merge entry's test command. Also refused through the remote-access Proxy, and while somebody outside the tenant changed the account ([below](#commands-on-hosts)) |
| Guards | Release a freeze that a guard placed, even for an admin. No run of an employee releases any freeze. Changing guard or budget settings and extending a lineage past a limit are a person's too, on the routes and commands in [GUARDS.md](GUARDS.md) and [BUDGETS.md](BUDGETS.md); no tool changes them. So is turning Weathertop prices off or reading them from another address (`weathertop.enabled`, `weathertop.baseUrl`), since a cost budget measures usage at those prices |

Turning something down is not on the list. A token that may see a request may deny it, and needs no loan to do so.

### Elevation

A stored session only shows that its person signed in once. A session the CLI or the TUI keeps on disk can be read by any
process of that account, a coding agent included. So some acts also need an **elevation**: proof, minutes old, that the
person is present.

`POST /api/v1/account/elevate` with the password answers an elevation. Send it as `X-Armada-Elevation` next to the
session. It belongs to that session, lives in the client's memory only, and ends `access.elevationMinutes` (15, 1 to 60)
after its last use, at sign-out, and when the Admiral restarts. The clients ask for the password when the Admiral answers
`403` with `ElevationRequired`, and send the request again once.

| Session from | Needs an elevation for |
|---|---|
| The CLI or the TUI | Every act in the table above, except changing one's own password, which takes the old one |
| Any client | Granting authority (and approve and allow from now on), and applying a manifest that grants it. Turning on a standing approval. The acts on versions, except changing the number of a release. Creating a user or a tenant, changing a user. Creating, replacing or revealing a token. Lending an approval or the right to reveal. Writing a secret, changing the master key. Changing the remote access settings, the black box storage and summary endpoint, or the login variables. Restoring a backup, resetting the server. Running or storing a command on a host, rebuilding the Admiral or naming the vessel it rebuilds from |

A command with no terminal cannot ask for a password, so a script that runs `armada` cannot do these acts.

### Commands on hosts

A command reads what the account of its host can read. On a Harbor that is the Harbor's credential, and so the work and the
secrets sent to it; on the Admiral's own host it is the database and the master key. So a command a person chooses (the
`Hosts` row above) is held like a reveal (O-26 in [SECURITY_REVIEW.md](SECURITY_REVIEW.md)):

- Only a signed-in person, with an elevation from every client. A token, a harness token and a run get `403` `PersonOnly`,
  a session without a fresh elevation `403` `ElevationRequired`. The WebSocket commands `probe_harbor` and
  `run_workspace_command` run as their routes, so they carry the elevation with the command.
- Not through the remote-access Proxy: `POST /api/v1/harbors/{id}/probe` and `POST /api/v1/workspace/vessels/{vesselId}/exec`
  are on the Proxy's block list, and the Admiral refuses the others on relayed traffic, quick actions included.
- Not while somebody outside the tenant changed the person's account and its hold has not ended (`403` `AccountHeld`,
  see [HOSTED_MODE.md](HOSTED_MODE.md#accounts-changed-from-outside)).
- On the Admiral's own host, while the Admiral holds more than one tenant, only a server administrator (`403`
  `AdmiralHostAdminOnly`). Set the vessel's preferred Harbor to run the command on a Harbor. A hosted Admiral never runs
  one on its own host.

A check that runs its workflow profile's own command, and a `Mission` fleet action without an applicability command, run
no command the caller chose and stay with the role. The rule is `RunHostCommand` in `PersonOnlyActs` with two rows of
`AuthorityDecisionTable`. A retry and a fleet action are told apart by their stored record, so `CheckRunService` and
`FleetActionService` call `HostCommandRule`. `E2E.HostCommands` tests it.

### Stored commands

A command that a record stores runs later, often with nobody at the keyboard: a check of a workflow profile, a deploy step of
one of its environments, a vessel's Definition of Done, a fleet action, a tool server a captain starts, a registry package's
publish command, a merge entry's test command, a battery pack's toolchain probes, stage checks and grader commands, the
program that mints a leased secret and the one that revokes it. So the edit is held, not the run (`StoreHostCommand` in
`PersonOnlyActs`):

- Creating a record with a command, or changing one so that it sets a command it did not have or another text, takes the
  same person, elevation, Proxy refusal and hold as running a command now. The rule holds alike on REST, the WebSocket
  commands (which run as their routes) and the MCP tools.
- A change that sets no new command (another name, a description, the same commands sent again) or takes a command away
  stays with the role.
- Where the command can run on the Admiral's own host while it holds more than one tenant, only a server administrator
  stores it (`AdmiralHostAdminOnly`): a record of no single vessel (a fleet or tenant profile, a fleet action, a registry, a
  tool server that may start on the Admiral), or one of a vessel with no preferred Harbor. A hosted Admiral runs none there.
- A file written into a battery pack whose manifest names a command is held the same way, since that command may run it.
  Deleting a file or a pack is not held.
- An employee asks through a proposal. Approving one asks the person for the password, and a standing approval of
  `StoreCommand` covers it (a battery pack is a server admin's, so only a server admin's standing approval answers one).
- Running a stored command later is not held, so pipelines and standing orders keep working unattended.

`HostCommandRule.RequireStoreAsync` compares the record before and after the change (`StoredCommands`). `E2E.StoredCommands`
tests it.

### Approving a command in Needs You

When an employee proposes an act that runs or stores a command on a host, approving it in Needs You (or in the
conversation) is that act. Without a fresh elevation the answer is `403` `ElevationRequired` and the proposal stays
pending. The dashboard, the phone, the CLI and the TUI ask for the password and send the answer again. A form in a
conversation that runs such an act is asked the same way before anything is recorded (`HostCommandRule.CheckApprovalAsync`).

On an Admiral that holds more than one tenant, a tenant admin cannot approve a proposal whose command would run or be
stored on the Admiral's own host: the answer is `403` `AdmiralHostAdminOnly` with the reason, and the proposal stays pending
for a server admin. Before, the approval was used up and the act then failed.

### Standing approval of commands on hosts (auto-approve)

Off by default. A tenant admin can turn on a standing approval, so that the employees' requests to run or store commands on
hosts are approved without asking each time. It is in Settings, Security, Auto-approve (also `armada auto-approve on`, the
TUI's Settings, Security, Auto-approve, and `POST /api/v1/standing-approvals`). It names:

- whose requests: every employee of the tenant, one employee and everyone below it, or one employee;
- which kinds of act: storing a command (`StoreCommand`), a check with a command of its own or its retry (`CheckCommand`),
  a fleet action that runs a command (`FleetActionCommand`).

Turning one on is an act of a person (`StandingApproval` in `PersonOnlyActs`): a signed-in tenant admin with a fresh
elevation, refused through the Proxy and for a held account, like running a command. Revoking one takes no elevation and
works from any client, the phone included. The tenant admins, the server admins and the person who turned it on may revoke.

When an employee proposes such an act, `ProposalDecisions.AutoApproveAsync` looks for an active standing approval that
reaches it (the employee, its managers' teams, then the tenant) and approves it at once in the name of the person who
turned it on: `MayApproveAsync`, the secret destination check and `HostCommandRule.CheckApprovalAsync` are asked for that
person, so nothing is approved that the person could not approve. It never applies:

- to a proposal that came through the Proxy (relayed);
- while a freeze holds the employee, its team, the lineage, the tenant or the server (`FreezeGate`);
- while the account of the person who turned it on is held, or once that person is no longer a tenant admin;
- on an Admiral with more than one tenant, to a command that would run or be stored on the Admiral's own host, unless the
  person who turned it on is a server admin.

Otherwise the proposal waits in Needs You as before. Every approval it gives is recorded: the proposal keeps the
`StandingApprovalId`, its decision reason names it, `DecidedByUserId` is the person who turned it on, and an
`approval.standing.used` event is written next to `approval.standing.granted` and `approval.standing.revoked`. Needs You and
the conversation show "Approved at once by auto-approve". The list (`POST /api/v1/standing-approvals/enumerate`, the MCP
read tool `list_standing_approvals`) shows who turned each on, when, how often it was used and when it was revoked. There
is no MCP tool that turns one on. `E2E.StandingApprovals` tests it.

## Lending an approval to a harness token

A harness token is what `armada mcp install` writes for Claude Code, Codex and the other agent harnesses on your machine.
It acts as you over MCP and nowhere else. By default it cannot approve anything. You can lend it four kinds of approval,
so that the agent you are working with can answer for you:

| Kind | Lets the token | MCP tools |
|---|---|---|
| `Proposal` | Approve a proposal for one act | `approve_proposal`, or `answer_inbox_item` with `approve` |
| `Deployment` | Approve a deployment | `approve_deployment`, or `answer_inbox_item` with `approve` |
| `MissionReview` | Approve the review of a mission | `approve_mission_review`, or `answer_inbox_item` with `approve` |
| `CommandRequest` | Allow one call of a command permission request | `decide_cli_permission_request` with `AllowOnce`, or `answer_inbox_item` with `allow_once` |

```bash
armada token create --kind harness --name "claude on laptop" --approve Proposal,MissionReview
```

To change what an existing token holds, name everything it is to hold. What stays keeps its vessel and expiry:

```bash
armada token update crd_abc123 --approve Proposal,Deployment   # replace the list
armada token update crd_abc123 --approve ""                    # take everything back
```

Over REST, `PUT /api/v1/credentials/{id}/approvals` with the full list; an empty list takes everything back. Each kind may name
one vessel and an expiry.

```bash
curl -X PUT http://localhost:7890/api/v1/credentials/crd_abc123/approvals -H "X-Token: $SESSION" -H "X-Armada-Elevation: $ELEVATION" \
  -H "Content-Type: application/json" \
  -d '{ "Approvals": [ { "Kind": "Deployment", "VesselId": "vsl_abc123", "ExpiresUtc": "2027-01-31T00:00:00Z" } ] }'
```

The limits:

- Only a harness token of a person can be lent anything, and only by its owner, signed in and elevated.
- A lent approval is checked against what the owner could approve. It is recorded as the owner's, given through that
  token, with an `approval.delegated` event.
- It never covers what stays standing afterwards: a proposal that hires or retunes an employee, changes how Armada is set
  up or grants authority; approve and allow from now on; a remembered command rule; an allow for a whole conversation.
- A run token is never a harness token, so no employee approves its own work through Armada.

A lent approval is only as safe as the place the token is kept. When captains run under the same account as the token's
file, they can approve with it too. `armada doctor` lists every token that may approve under **Tokens That Approve**, and
warns while captains share that account.

## How a decision is explained

Before you grant anything, ask what it would allow:

```bash
curl -X POST http://localhost:7890/api/v1/employees/emp_abc123/authority/preview -H "X-Token: $SESSION" -H "Content-Type: application/json" \
  -d '{ "Tool": "dispatch", "Arguments": "{\"vesselId\":\"vsl_abc123\",\"title\":\"Fix the login\"}" }'
```

The preview has one line for each kind with what the employee holds, the decision on that call (`Allowed`,
`NeedsApproval` or `Refused`, with a reason and a sentence), what is missing (`MissingKind`, `MissingScopes`), the
people who could approve it, nearest first, and what the [containment level](CONTAINMENT.md) in use protects. A line says
when an active captain runs every command without asking, because such a captain can do the act on its own host whatever
Armada decides. Add `Drafts` to judge items as if they were granted.

A refused or held call carries the same fields: `Code` `AuthorityRequired`, `MissingKind`, `MissingScopes` and `Approvers`.

Afterwards, every call an employee made is in the agent audit with the decision, the item or the approval behind it, and
the person it acted for:

```bash
armada audit agents --employee Product --hours 24
armada audit agents --decision NeedsApproval
```

## For developers

The routes are under [Employee authority](REST_API.md#employee-authority), [Credential Management](REST_API.md#credential-management)
and [Agent audit](REST_API.md#agent-audit) in the REST reference, and the tools under
[Authority tools](MCP_API.md#authority-tools) and [Harness Tokens](MCP_API.md#harness-tokens) in the MCP reference. The
decision order above is `AuthorityDecisionTable` in `src/Armada.Core/Authorization`, the person-only acts are
`PersonOnlyActs` beside it, and `Services.AuthorityDecisionTable` and `Services.PersonOnly` test both.
