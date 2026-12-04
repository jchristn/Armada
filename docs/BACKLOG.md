# Armada Backlog Guide

`Backlog` is the user-facing workflow for future work in Armada. Internally the persisted record is `Objective` (IDs use the `obj_` prefix), so objective IDs, event history, and the `/api/v1/objectives` compatibility routes remain intact while the product language is backlog-first.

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
- linked fleets, vessels, refinement sessions, planning sessions, voyages, missions, checks, releases, deployments, and incidents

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
2. Go to **Dispatch** and open the **Backlog** tab (`/dispatch?tab=backlog`; `/backlog` redirects there)
3. Create or open a backlog item (detail page at `/backlog/{id}`)
4. Set the backlog metadata you know now
5. Start refinement if you want model help before repository-aware planning
6. Start planning when you are ready to choose the vessel, captain, pipeline, and playbooks
7. Dispatch implementation or draft a release from the same detail view

Backlog detail keeps the same item linked through:

- refinement transcripts
- planning sessions
- dispatched voyages and missions
- releases
- deployments
- incidents
- `Activity` (All Activity)

The TUI mirrors this workflow: **Dispatch > Backlog** lists items, and the backlog item screen offers Start Refinement, Send, Summarize, Apply To Backlog Item, Stop Session, Start Planning, Open In Dispatch, and Draft Release.

## Refinement Vs Planning

Refinement and planning are intentionally different workflows.

Refinement:

- requires an explicit captain selection
- does not provision a dock or worktree by default
- can run without a vessel
- is meant for shaping the implementation intent
- stores a transcript, summary, and apply-back path
- holds its captain in the `Refining` state while the session is active

Applying a summary (**Apply To Backlog Item**, `POST /api/v1/objective-refinement-sessions/{id}/apply`, or `apply_backlog_refinement_summary`) writes the summary back to the backlog item and, by default, **ends the session** so its captain is released for missions. Pass `EndSession: false` (MCP: `endSession: false`) to keep refining in the same session. The apply request also accepts `MessageId` (which transcript message to apply), `MarkMessageSelected` (default true), and `PromoteBacklogState` (default true).

Planning:

- is repository-aware
- requires a vessel
- uses the selected captain against repository context
- can summarize into a dispatch draft or dispatch directly
- links the resulting planning session and downstream voyage back to the same backlog item

## REST API

Backlog uses the same underlying `Objective` model as the legacy objective routes.

Primary backlog routes:

- `GET /api/v1/backlog`
- `POST /api/v1/backlog`
- `POST /api/v1/backlog/enumerate`
- `GET /api/v1/backlog/{id}`
- `PUT /api/v1/backlog/{id}`
- `DELETE /api/v1/backlog/{id}`
- `POST /api/v1/backlog/reorder`

Compatibility objective routes:

- `GET /api/v1/objectives`
- `POST /api/v1/objectives`
- `POST /api/v1/objectives/enumerate`
- `GET /api/v1/objectives/{id}`
- `PUT /api/v1/objectives/{id}`
- `DELETE /api/v1/objectives/{id}`
- `POST /api/v1/objectives/reorder`
- `POST /api/v1/objectives/import/github`

Refinement routes:

- `POST /api/v1/backlog/{id}/refinement-sessions/enumerate`
- `POST /api/v1/backlog/{id}/refinement-sessions`
- `POST /api/v1/objectives/{id}/refinement-sessions/enumerate`
- `POST /api/v1/objectives/{id}/refinement-sessions`
- `GET /api/v1/objective-refinement-sessions/{id}`
- `POST /api/v1/objective-refinement-sessions/{id}/messages`
- `POST /api/v1/objective-refinement-sessions/{id}/summarize`
- `POST /api/v1/objective-refinement-sessions/{id}/apply`
- `POST /api/v1/objective-refinement-sessions/{id}/stop`
- `DELETE /api/v1/objective-refinement-sessions/{id}`

Route permissions follow the normal Armada rules:

- reads are available to authenticated callers in scope
- backlog/objective mutations require tenant admin or global admin
- refinement-session mutations also require tenant admin or global admin

See [REST_API.md](./REST_API.md) for the full route reference.

## Helm CLI

Helm ships first-class backlog CRUD and reorder coverage.

```bash
armada backlog list
armada backlog show obj_abc123
armada backlog create --title "Stabilize release rollout" --priority P1 --backlog-state Inbox
armada backlog update obj_abc123 --kind Feature --target-version 1.2.0
armada backlog reorder obj_abc123 --rank 10
armada backlog delete obj_abc123
```

`create` and `update` also accept `--description`, `--status`, `--category`, `--rank`, `--effort`, `--owner`, `--due-utc`, `--parent`, `--blocked-by`, `--summary`, `--pipeline`, `--tag`, `--acceptance`, `--non-goal`, `--constraint`, `--evidence`, `--fleet`, and `--vessel`. `list` filters by `--search`, `--status`, `--kind`, `--priority`, `--backlog-state`, `--effort`, `--owner`, `--target-version`, `--fleet`, and `--vessel`.

Helm does not expose interactive refinement chat. Use the dashboard, the TUI, the REST API, or MCP when you need the transcript workflow.

## MCP

MCP exposes backlog management and workflow handoff directly.

Core backlog tools:

- `list_backlog`
- `get_backlog_item`
- `create_backlog_item`
- `update_backlog_item`
- `reorder_backlog_items`
- `delete_backlog_item`

The objective-named tools (`list_objectives`, `get_objective`, `create_objective`, `update_objective`, `reorder_objectives`, `delete_objective`) remain as compatibility aliases.

Refinement tools:

- `list_backlog_refinement_sessions`
- `create_backlog_refinement_session`
- `get_backlog_refinement_session` (session detail with `messageCount`)
- `list_backlog_refinement_session_messages` (one page of the transcript, newest first)
- `send_backlog_refinement_message`
- `summarize_backlog_refinement_session`
- `apply_backlog_refinement_summary`
- `stop_backlog_refinement_session`

Planning handoff tools:

- `create_backlog_planning_session`
- `get_backlog_planning_session` (session detail with `messageCount` and `linkedObjectiveCount`)
- `list_backlog_planning_session_messages` (one page of the transcript, newest first)
- `dispatch_backlog_planning_session` (returns the voyage and `linkedObjectiveCount`)

See [MCP_API.md](./MCP_API.md) for tool details.

## History And Lineage

The same backlog item remains the system-of-record link through:

- refinement
- planning
- dispatch
- release
- deployment
- incident
- history

`Activity` (All Activity) and `GET /api/v1/history` can filter by `objectiveId` to reconstruct the delivery story of one backlog item. Timeline entries for backlog refinement sessions link back to `/backlog/{objectiveId}` so the transcript and downstream delivery context remain discoverable from one place.

## Deferred engineering work

The backlog feature above is for your projects. This section is Armada's own: work the maintainers chose not to do in
a release, each with the reason, so a later release can pick it up without rediscovering why it was left. Release
checks ([RELEASING.md](RELEASING.md)) send anything deferred here.

### From 1.7.0 (reliability, speed, maintainability)

| Item | Why it was deferred |
|---|---|
| Recovery gaps left open | [RECOVERY.md](RECOVERY.md#gaps) gaps 3 to 7 and 11 to 15, and the rest of 10, keep their 1.6.0 behavior: WorkProduced with a cancelled or blocked dependent rests without an event, an orphan hold never times out, a PullRequestOpen mission whose PR closed unmerged stays open, most Infra landing failures and pipeline LandingConflicts have no automatic path, terminal side effects differ between failure paths, and a lost exit report can requeue finished work. 1.7.0 moved the decisions into one owner and split the budgets by cause; each of these needs its own rule and a migration test, and none appeared in the 2026-12-02 matrix |
| Performance and scalability sizing guide | From the archived [plan](../archive/V170_RELEASE_PLAN.md) (R17-11.1, report 7.5): how to size concurrent stages, first-response timeouts and stage budgets for a Mac mini, a single GB10 with 128 GB, a cluster of GB10s, and cloud endpoints, measured with the per-stage time and per-captain speed statistics 1.7.0 added. Requested to start after 1.7.0 ships |
| Proving the Judges catch defects | From the archived plan (R17-11.2, report 6.4, deferred 2026-12-02): seeded-defect tasks in the e2e matrix and a pipeline-mode G7 in the reliability gate, with a catch rate per Judge model. The 1.7.0 matrix shows Judges pass correct work; it does not show they fail broken work |
| 1.7.0 steps that need a person | From the archived plan: confirm D13 (a reroute or escalation for time gives the next captain the full stage budget; implemented) and D15 (G5's discounts cell is measured alone), run G1 on three OSes through `full.yml` after the push (R17-8.1), then approve the merge (R17-10.2), deploy to the homedns Admiral with the matrix's local-model settings (R17-10.3) and tag, sign and publish (R17-10.4) |

### From 1.6.0 (runtime logins)

| Item | Why it was deferred |
|---|---|
| Cursor subscription login isolation | Cursor keeps its sign-in in an OS store with fixed names (macOS Keychain `cursor-*`, Secret Service `cursor-credentials`, `%APPDATA%\Cursor` on Windows), so two Cursor logins on one host work only on headless Linux ([known limits](RUNTIME_LOGINS.md#known-limits)). `AGENT_CLI_CREDENTIAL_STORE=file` was observed to keep each login in its own `auth.json` on Linux; Armada does not set it yet. The fix is to set it for every bound Cursor captain, set or strip `XDG_CONFIG_HOME` on Linux and set `APPDATA` inside the login directory on Windows, then verify on macOS and Windows ([CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md#cursor)) |
| 1.6.0 checks that need a person | From the archived [plan](../archive/MULTIPLE_HARNESS_LOGINS_PLAN.md): the live login run with real accounts (ML-13.5, gates A1 to A6, A8, A12, A13, including the A13 `ps` grep and an Antigravity Battery pack), the Windows 11 and Linux live run (ML-13.10, gate A11), a Windows run of the per-OS credential matrix and a real Antigravity desktop-keyring run (ML-0.13), `Services.AntigravityRuntime` against a fake `agy` on Windows (ML-2.27), Harbor native windows on Windows, macOS and Linux and the Maestro phone and tablet captures (ML-15.5), and the mobile store submissions blocked on Expo account, App Store Connect and Play credentials (ML-16.5) |
| Encrypted at-rest storage for `ModelEndpoint` keys | Runtime login API keys never reach the database (they live in an owner-only file on the login's host), but model endpoint keys are still stored in the Admiral database in plain form, write-only on every API. Encrypting them needs a key management story for both database providers and for backups, which is larger than the login work |
| Refreshing logins that no captain is bound to | Usage capture runs per capture group, and groups are built from captains. A login with no bound captain is verified on schedule but its usage is not captured, so it shows no headroom until a captain is bound. Lowest usage never ranks such a login anyway, because only captains are candidates |
| `agy` version from Harbor launches | The Admiral records the `agy` version of Antigravity launches on its own host. A Harbor runs the capability check locally and does not send the version back, so a Harbor launch record has no Antigravity version. Adding it is an additive field on the launch reply |
| Usage percent per login in Grafana | The Runtime logins dashboard has status, verifications, cooldowns and selections, but no usage panel, because no metric carries per-login usage. A gauge labeled by login id per window would grow with every login; the panel waits on a bounded design, for example a histogram of headroom by runtime |
| VS Code command titles in other languages (UX2-T73) | The extension's 136 command titles and 16 setting descriptions have no `package.nls.*.json` files, so the command palette and settings stay English in other VS Code display languages. This is VS Code's own localization mechanism, keyed by VS Code's language rather than the Armada catalog, and needs its own translation pass for eight locales |
| German "du" outside the login screens | The German catalog addresses the reader as "Sie" in 1.6.0 login strings and in most of the product, but about 40 older strings (sign-in, imports, vessel actions, black box, chat) still use "du". Changing them is a product-wide copy pass, not a login fix |
| Usage history of a rebound captain | Account Limits, login usage and the Captains tab chip follow the login a snapshot was captured under. The captain detail page's usage history still lists the captain's earlier snapshots, including those captured under its previous login, without naming that login per row |
| Native translation review | Spanish, German and Japanese were reviewed at a fluent level by the authors; a native review of the 1.6.0 login strings is still recommended |
| MCP loopback tenant (ML-13.6 N-2) | Unauthenticated loopback MCP acts in tenant `default`, while REST with the generated API key acts in `ten_system`, so logins and captains made on one side do not show on the other. Unifying the loopback tenant changes which tenant existing local installs write to and needs its own migration and upgrade note |
| Voyage status after a rescue lands (ML-13.6 N-3) | A voyage halted by a failure stays `Cancelled` after its rescue lands inside it. Re-opening a settled voyage was deliberately avoided in UT-03; showing the rescue's outcome on the voyage needs a decided rule for settled voyages |
| Runtime lists in login errors (ML-13.6 N-4) | MCP error text lists ApiEndpoint and Custom, which logins refuse, and the CLI's list leaves out Antigravity. Wording only; the accepted values are enforced correctly |
| CLI and wizard wording (ML-13.6 N-5) | The CLI tells an API-key login to "verify it after signing in", and the wizard repeats "Already signed in on this host?" as a sentence and then a heading. Copy pass with the translations |
| Exit 2 with a local profile (ML-13.6 N-6) | With the Admiral stopped, `armada runtime-login` starts an embedded Admiral and exits 0, so the documented exit 2 (Admiral unreachable) happens only against a remote Admiral. The exit-code table should say so, or the embedded start should be skipped for these commands |
| New captain on a signed-out login (ML-13.6 N-7) | A captain created on a login that is already signed out is listed Idle, not Quarantined, until the next verification; `armada doctor` still fails it and admission holds it on the login's status |
