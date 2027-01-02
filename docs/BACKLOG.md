# Armada Backlog Guide

`Backlog` is the user-facing workflow for future work in Armada. The persisted record is `Objective` (IDs use the `obj_` prefix), and its routes are `/api/v1/objectives`. 2.0.0 removed the `/api/v1/backlog` aliases, the backlog-named MCP tools and the refinement and planning sessions; refinement and planning are conversations now (see [Refining and planning in a conversation](#refining-and-planning-in-a-conversation)).

## What A Backlog Item Is

A backlog item can represent:

- a feature
- a bug
- a refactor
- a research task
- a chore
- an initiative

(`Kind`: `Feature`, `Bug`, `Refactor`, `Research`, `Chore`, `Initiative`.)

Each backlog item can carry:

- title and description
- kind, category, priority, rank, backlog state, and effort
- owner, target version, and due date
- parent and blocking backlog links
- acceptance criteria, non-goals, rollout constraints, and evidence links
- a refinement summary
- linked fleets, vessels, conversations, voyages, missions, checks, releases, deployments, and incidents

`ConversationIds` lists the conversations about the item. The upgrade to 2.0.0 joined the item's planning session and
refinement session ids into it; each carried session is an archived conversation with the same id.

Field values:

| Field | Values |
|---|---|
| `Priority` | `P0`, `P1`, `P2`, `P3` |
| `BacklogState` | `Inbox`, `Triaged`, `Refining`, `ReadyForPlanning`, `ReadyForDispatch`, `Dispatched` |
| `Effort` | `XS`, `S`, `M`, `L`, `XL` |
| `Status` | `Draft`, `Scoped`, `Planned`, `InProgress`, `Released`, `Deployed`, `Completed`, `Blocked`, `Cancelled` |

Armada keeps that current state in normalized database tables and still emits `objective.snapshot` events for audit and timeline continuity.

## Dashboard Workflow

The React dashboard is the primary user-facing backlog surface.

1. Open `http://localhost:7890/dashboard`
2. Go to **Dispatch** and open the **Backlog** tab (`/dispatch?tab=backlog`)
3. Create or open a backlog item (detail page at `/backlog/{id}`)
4. Set the backlog metadata you know now
5. **Plan This** when you want help shaping or planning it: it opens a conversation on the item's vessel with the
   planning prompt as a draft
6. Dispatch implementation or draft a release from the same detail view

Backlog detail keeps the same item linked through:

- conversations
- dispatched voyages and missions
- releases
- deployments
- incidents
- `Activity` (All Activity)

The TUI mirrors this workflow: **Dispatch > Backlog** lists items, and the backlog item screen offers Plan This, Open In Dispatch, and Draft Release. The mobile app and the VS Code extension offer the same Plan This.

## Refining and planning in a conversation

A conversation about a backlog item is a conversation with `ObjectiveId` set, usually on the item's vessel
(`VesselId`). Talk to the built-in executive, another executive, or any employee you can see. A conversation on a vessel
reads the code in a reading dock, a checkout made at its first turn and reclaimed when the conversation is archived,
deleted, or idle for `conversations.readingDockIdleMinutes`. Nothing lands from a reading dock. When the plan is
ready, dispatch from the conversation; the voyage records `SourceConversationId` and `SourceMessageId`. Write what
refinement settled into the item's fields (for example `RefinementSummary` and `AcceptanceCriteria`) with an update.

From the CLI, `armada employee say <employee> "<message>" --vessel <vessel> --follow` starts a conversation on the vessel
with any employee you can see and prints what it answers; `--conversation <id>` goes on with one. `armada executive say`
does the same for an executive.

What replaced each removed piece:

| Removed in 2.0.0 | Use instead |
|---|---|
| Refinement session (`ors_`), Start Refinement | A conversation with `ObjectiveId` set; Plan This opens one |
| Planning session (`psn_`), Start Planning | A conversation on the vessel with `ObjectiveId` set; Plan This opens one |
| Apply a refinement summary | `PUT /api/v1/objectives/{id}` (or `update_objective`) with the fields the conversation settled |
| Dispatch from a planning session | Dispatch from the conversation |
| `RefinementSessionIds`, `PlanningSessionIds` | `ConversationIds` |

## REST API

- `GET /api/v1/objectives`
- `POST /api/v1/objectives`
- `POST /api/v1/objectives/enumerate`
- `GET /api/v1/objectives/{id}`
- `PUT /api/v1/objectives/{id}`
- `DELETE /api/v1/objectives/{id}`
- `POST /api/v1/objectives/reorder`
- `POST /api/v1/objectives/import/github`
- `GET`, `POST /api/v1/objectives/{id}/versions` and `DELETE /api/v1/objectives/{id}/versions/{version}`: the versions the work of an item may write outside a release (a person changes them; see [PUBLISHING.md](PUBLISHING.md))

The `/api/v1/backlog` routes, the `/api/v1/objectives/{id}/refinement-sessions` routes, and the
`/api/v1/objective-refinement-sessions` and `/api/v1/planning-sessions` routes answer `410 Gone` with the route that
replaces them. Conversations are `/api/v1/conversations`.

Route permissions follow the normal Armada rules:

- reads are available to authenticated callers in scope
- backlog/objective mutations require tenant admin or global admin

See [REST_API.md](./REST_API.md) for the full route reference.

## Helm CLI

Helm ships first-class backlog CRUD and reorder coverage. The commands keep their names and call the objective routes.

```bash
armada backlog list
armada backlog show obj_abc123
armada backlog create --title "Stabilize release rollout" --priority P1 --backlog-state Inbox
armada backlog update obj_abc123 --kind Feature --target-version 1.2.0
armada backlog reorder obj_abc123 --rank 10
armada backlog delete obj_abc123
```

`create` and `update` also accept `--description`, `--status`, `--category`, `--rank`, `--effort`, `--owner`, `--due-utc`, `--parent`, `--blocked-by`, `--summary`, `--pipeline`, `--tag`, `--acceptance`, `--non-goal`, `--constraint`, `--evidence`, `--fleet`, and `--vessel`. `list` filters by `--search`, `--status`, `--kind`, `--priority`, `--backlog-state`, `--effort`, `--owner`, `--target-version`, `--fleet`, and `--vessel`.

## MCP

- `list_objectives`
- `get_objective`
- `create_objective`
- `update_objective`
- `reorder_objectives`
- `delete_objective`

The backlog-named tools (`list_backlog`, `get_backlog_item`, `create_backlog_item`, `update_backlog_item`,
`reorder_backlog_items`, `delete_backlog_item`) and the refinement and planning handoff tools were removed in 2.0.0; a
call answers the `Removed` error naming the replacement. Use `create_conversation` with `objectiveId` and `vesselId`
to plan an item.

See [MCP_API.md](./MCP_API.md) for tool details.

## History And Lineage

The same backlog item remains the system-of-record link through:

- conversations
- dispatch
- release
- deployment
- incident
- history

`Activity` (All Activity) and `GET /api/v1/history` can filter by `objectiveId` to reconstruct the delivery story of one backlog item.

## Deferred engineering work

The backlog feature above is for your projects. This section is Armada's own: work the maintainers chose not to do in
a release, each with the reason, so a later release can pick it up without rediscovering why it was left. Release
checks ([RELEASING.md](RELEASING.md)) send anything deferred here.

### From 1.7.0 (reliability, speed, maintainability)

| Item | Why it was deferred |
|---|---|
| Recovery gaps left open | [RECOVERY.md](RECOVERY.md#gaps) gaps 3, 6, 7 and 11 to 15, the rest of 10, and the part of 5 about a Harbor that never returns, keep their 1.6.0 behavior: WorkProduced whose dependents are all cancelled, blocked or failed still rests (since 2.2.0 one `mission.resting` event names them; the clients do not show the reason yet), most Infra landing failures and pipeline LandingConflicts have no automatic path, terminal side effects differ between failure paths, and a lost exit report can requeue finished work. 1.7.0 moved the decisions into one owner and split the budgets by cause; each of these needs its own rule and a migration test, and none appeared in the 2026-12-02 matrix |
| Performance and scalability sizing guide | From the archived [plan](../archive/V170_RELEASE_PLAN.md): how to size concurrent stages, first-response timeouts and stage budgets for a Mac mini, a single GB10 with 128 GB, a cluster of GB10s, and cloud endpoints, measured with the per-stage time and per-captain speed statistics 1.7.0 added. Requested to start after 1.7.0 ships |
| Proving the Judges catch defects | Deferred on 2026-12-02: tasks with planted defects in the end-to-end matrix and in the pipeline mode of the reliability gate, with a catch rate per Judge model. The 1.7.0 matrix shows that Judges pass correct work, not that they fail broken work. The [reviewer battery](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects) of 2.0.0 measures this for the reviewers you choose; the gate still does not |
| 1.7.0 steps that need a person | From the archived plan: approve the merge, deploy to the owner's Admiral with the matrix's local-model settings and tag, sign and publish |

### From 1.6.0 (runtime logins)

| Item | Why it was deferred |
|---|---|
| Cursor subscription login isolation | Cursor keeps its sign-in in an OS store with fixed names (macOS Keychain `cursor-*`, Secret Service `cursor-credentials`, `%APPDATA%\Cursor` on Windows), so two Cursor logins on one host work only on headless Linux ([known limits](RUNTIME_LOGINS.md#known-limits)). `AGENT_CLI_CREDENTIAL_STORE=file` was observed to keep each login in its own `auth.json` on Linux; Armada does not set it yet. The fix is to set it for every bound Cursor captain, set or strip `XDG_CONFIG_HOME` on Linux and set `APPDATA` inside the login directory on Windows, then verify on macOS and Windows ([CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md#cursor-20261122-e9042b2-ml-012)) |
| 1.6.0 checks that need a person | From the archived [plan](../archive/MULTIPLE_HARNESS_LOGINS_PLAN.md): the login run with real accounts (including a check that no key shows in `ps`, and an Antigravity Battery pack), the same run on Windows 11 and Linux, the credential matrix on Windows, a real Antigravity desktop keyring, `Services.AntigravityRuntime` against a fake `agy` on Windows, Harbor's own windows on Windows, macOS and Linux, the Maestro phone and tablet captures, and the store submissions, which need an Expo account, App Store Connect and Play credentials (for 2.0.0 the iPhone and iPad app is on the App Store and the Android app is in Play review) |
| Refreshing logins that no captain is bound to | Usage capture runs per capture group, and groups are built from captains. A login with no bound captain is verified on schedule but its usage is not captured, so it shows no headroom until a captain is bound. Lowest usage never ranks such a login anyway, because only captains are candidates |
| `agy` version from Harbor launches | The Admiral records the `agy` version of Antigravity launches on its own host. A Harbor runs the capability check locally and does not send the version back, so a Harbor launch record has no Antigravity version. Adding it is an additive field on the launch reply |
| Usage percent per login in Grafana | The Runtime logins dashboard has status, verifications, cooldowns and selections, but no usage panel, because no metric carries per-login usage. A gauge labeled by login id per window would grow with every login; the panel waits on a bounded design, for example a histogram of headroom by runtime |
| Usage history of a rebound captain | Account Limits, login usage and the Captains tab chip follow the login a snapshot was captured under. The captain detail page's usage history still lists the captain's earlier snapshots, including those captured under its previous login, without naming that login per row |
| Native translation review | Spanish, German and Japanese were reviewed at a fluent level by the authors; a native review of the 1.6.0 login strings is still recommended |
| Voyage status after a rescue lands | A voyage halted by a failure stays `Cancelled` after its rescue lands inside it. Armada does not open a cancelled voyage again on purpose; showing the rescue's outcome on the voyage needs a decided rule for settled voyages |
| Runtime lists in login errors | MCP error text lists ApiEndpoint and Custom, which logins refuse, and the CLI's list leaves out Antigravity. Wording only; the accepted values are enforced correctly |
| CLI and wizard wording | The CLI tells an API-key login to "verify it after signing in", and the wizard repeats "Already signed in on this host?" as a sentence and then a heading. Copy pass with the translations |
| Exit 2 with a local profile | With the Admiral stopped, `armada runtime-login` starts an embedded Admiral and exits 0, so the documented exit 2 (Admiral unreachable) happens only against a remote Admiral. The exit-code table should say so, or the embedded start should be skipped for these commands |
| New captain on a signed-out login | A captain created on a login that is already signed out is listed Idle, not Quarantined, until the next verification; `armada doctor` still fails it and admission holds it on the login's status |
