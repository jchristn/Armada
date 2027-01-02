# Changelog

All notable changes to Armada are documented in this file.

---

## Unreleased

### A dock is released only when its worktree is gone

- **A failed or unanswered release no longer counts as done.** When a Harbor is offline, refuses, fails or does not answer, or a local
  worktree cannot be removed, the dock stays active in state `Reclaiming`, and no `dock.reclaimed` event is written. Before, it was shown
  as reclaimed while its worktree still held the branch, and git refused the next stage.
- **The release is tried again** as soon as the Harbor links, and otherwise after 10 and 30 seconds, 1, 2 and then every 5 minutes. It
  also survives a restart of the Admiral.
- A dock shows when its release was first asked for, why, how often it was tried and the last error: `ReclaimRequestedUtc`,
  `ReclaimReason`, `ReclaimAttempts` and `ReclaimLastError`. The database gets the columns at the first start (migration 326).
- **Deleting or purging a dock whose worktree cannot be removed now answers `409`** and keeps the record. The batch delete lists such docks
  under `Skipped`. A dock whose Harbor is no longer registered can still be purged.
- **Unsticking a dock answers `reclaiming`** instead of `unstuck` while its worktree is not confirmed removed.
- A landing takes its dock back from a pending release, so the worktree is not removed while the landing runs.
- A Harbor no longer reports a worktree as removed while git still has it registered, for example because it is locked.

### A Harbor job is recorded before it starts and before its end is confirmed

- **No agent is launched on a Harbor when the database cannot store its job.** The mission waits and is tried again. Before, the launch was
  sent anyway, and after a restart of the Admiral the Harbor stopped the healthy agent.
- **The end of an agent is confirmed to its Harbor only when it is stored.** If the database refuses it, the Harbor sends it again, so a
  finished run is not repeated after a restart of the Admiral.
- A Harbor with heartbeats off, or of an older version, does not send it again. The Admiral then keeps the result in memory and writes it
  until it is stored, and its log warns about such a link. **A restart of the Admiral before that still loses the result.**
- After a restart a mission is matched with the job of its current run, never with that of an earlier one.
- A stop is sent also when the database cannot record it, and a stop at the same moment no longer erases the recorded end of a job.

### A mission waits for its branch instead of failing

- **A mission that continues a branch waits visibly while another worktree on the same host and repository has it**, and starts when the
  branch is free. It shows the reason `BranchHeld` and names the dock or the path. Before, git refused the worktree, and after 8 equal
  failures (`MaxIdenticalProvisionFailures`) the mission failed.
- A worktree whose folder was deleted holds nothing, unless it is locked. Uncommitted work is never removed to free a branch: the mission
  waits and says where it is. See [SCHEDULING.md](docs/SCHEDULING.md#waiting-for-a-held-branch).
- With a new Harbor build, a dock folder that cannot be deleted no longer keeps its branch.
- **The black box has its own rule for a held branch, BBX-PROV-005.** It names the branch and the worktree when git does, and says how to free
  the branch. Before, it called this a stale worktree and proposed a dock repair that cannot help. Stored entries are analyzed again. See
  [BLACKBOX.md](docs/BLACKBOX.md).

### Equal provisioning failures are counted across restarts

- **`MaxIdenticalProvisionFailures` is now reached also when the Admiral restarts in between.** The count is stored with the mission's launch
  backoff. Messages that differ only in paths or ids count as the same failure. Before, a mission that could never get its dock could be
  tried for hours.
- A Harbor that is away, a wait for a held branch and an attempt that a shutdown stopped do not count, and do not end the count. A dock that
  is made ends it, and another cause starts a new one.
- When Armada cannot prune or remove an old worktree before it makes a dock on its own host, its log now says so.

### A finished stage says what it waits for

- **When every stage after a finished one is Cancelled, Blocked or Failed, one `mission.resting` event names them**, with title, id and
  status. Nothing lands and the status does not change. See [RECOVERY.md](docs/RECOVERY.md).

### A review waits until its dispute is decided

- **A review that waits for the decision of a dispute is no longer started again before that decision.** Before, the next sweep started it
  while a person still had to decide.
- A decision made while that review still completes is no longer lost when the Admiral stops. It is carried out after the restart.

### A stop that is taken back leaves no marks

- **An agent whose stop was cancelled, or could not be sent, goes on as if nothing had happened.** It keeps its run token, can submit its
  result, and its exit completes the mission once. Before, its result was refused and its finished run was repeated.

### A safety setting that cannot be read is an error

- **A vessel or mission whose safety setting cannot be read now fails to load, with an error that names the column.** Before, it loaded with
  the protection off. This covers the secret scan, required checks, protected branches and paths, private identifiers, pull request and
  merge queue rules, and the required review of a mission.

### The Admiral's log reaches redirected output

- **The Admiral prints its log lines to standard output also when that is not a terminal**, so `docker logs`, journald and launchd
  receive them. On macOS `launchd-stdout.log` grows with every log line and is not rotated.

### Questions are asked one at a time in every client

- **When an executive has several questions, you see one at a time**, with its position ("Question 2 of 4"), in the dashboard, the mobile
  app, VS Code, the terminal UI and the CLI. Next goes on once the question has an answer, Back keeps every answer, and Dismiss is there on
  each question. All answers are sent together at the end. In the CLI, `/back` returns to the question before.
- The dashboard and VS Code keep your answers and your place through a reload. The mobile app and the terminal UI keep them until the app is
  closed. The CLI starts again at the first question. With redirected input or `--json` it prints the whole set, as before.
- **In Slack and Teams each reply answers one question and brings the next.** `back` and `dismiss`, alone in a reply, do what they say.
  The answers survive a restart of the Admiral. Before, all questions came in one post and the first reply closed them. When the questions
  are answered or closed elsewhere, the thread says so.
- The REST API and the limit of four questions do not change. See [EXECUTIVES.md](docs/EXECUTIVES.md#questions-from-an-executive) and
  [CHAT.md](docs/CHAT.md#answering-questions).

### An executive without the question tool asks one question at a time

- A captain that cannot use the tool `ask_user` is told to ask one question in plain text, with its options as a numbered list, and to wait
  for the answer. This is an instruction to the model, which can still ask two.
- The built-in `executive.system` template says so too. A template you edited stays as it is; the instruction comes with every turn anyway.

### The Harbor app opens a question at its card

- A click on a question in the tray menu or on its notification opens the conversation at the card of that question, not just the
  conversation. See [HARBOR.md](docs/HARBOR.md).

### Black box entries of recovered work are closed

- **An open entry is closed when its mission completes later, whichever way it completed.** Entries of pipeline stages, read-only missions
  and work that lands nothing stayed open for ever before. Each closed entry gets a note with the time and the commit.
- **The first passes after the upgrade close the old entries of completed missions in bulk.** Closed entries can be read until their
  retention ends. An entry you reopened stays open. See [BLACKBOX.md](docs/BLACKBOX.md).
- A stage that had failed or waited for a review, and completed later, now shows the time it completed as its completion time.

### Open work and landings in the CLI

- **New command `armada status --work`** lists each unfinished mission with its state, vessel, Harbor and dock, since when, the reason the
  Admiral recorded and the next step. Without a recorded reason it says so. Inside a repository it lists that vessel, with `--all`
  everything. `--max-results` and `--skip` page the list, and `--json` prints it for scripts. `armada status` without `--work` is as before.
- **New command `armada mission retry-landing <mission>`** lands finished work that has not landed. It asks first (`--yes` skips the
  question), says whether the work landed, was queued or opened a pull request, and fails with the Admiral's message on a refusal.

### Work sent to the wrong employee is found at dispatch

- **A dispatch that names nobody goes to the right employee.** When its text clearly asks for work of another duty, such as
  `Run build-all.sh v2.1.0 and verify the pushed images`, the whole mission runs as one stage with the employee that has the duty,
  instead of the default pipeline. Changes of only Dockerfiles, CI or Kubernetes files also get a review.
- A named employee, duty or pipeline is always kept, with a warning that names the better employee and the reason. Mixed work, plans,
  code reviews and versioned releases also stay, and the warning says how to start them. No dispatch is refused because of this check.
- The answer to the dispatch carries `RoutingAdvice`. The dashboard, terminal UI, CLI, VS Code and mobile app show it, both previews
  return it, and the event `mission.routing_advice` records it.
- **New setting `DispatchRouting`:** `RerouteAndWarn` (default), `WarnOnly` or `Off`. See
  [DUTIES.md](docs/DUTIES.md#dispatch-routing).
- **A mission that names an employee with only the duties `Manage` or `Converse` is now refused**, with the advice to use `assign_work` or
  to name one of its reports. Before, the employee was dropped without notice and the default did the work. Stored pipelines and
  missions keep working.
- The preview of who does each stage shows nobody when nobody has the duty. Before, it also named the Software Engineer.

### Every place that starts work can name who does it

- **Triggers and standing orders that dispatch work can name an employee or a duty instead of a pipeline**: `WorkEmployee` and `WorkDuty`
  over REST, MCP and the client packages, `--work-employee` and `--work-duty` in the CLI, `workEmployee` and `workDuty` in an organization
  file, and one field, Who does the work, in the dashboard and the terminal UI. It is checked when you save and again when it fires.
  Existing records work as before. See [TRIGGERS.md](docs/TRIGGERS.md#who-does-the-work) and
  [STANDING_ORDERS.md](docs/STANDING_ORDERS.md#who-does-the-work).
- The dispatch form of a conversation offers employees and duties next to pipelines, in the dashboard, the terminal UI and the mobile app.
- **The built-in fleet actions name the duty of their work.** Tests go to the QA Engineer, lint and cleanliness to the Code Quality
  Engineer, documents to the Technical Writer and security reviews to the Security Engineer. The review of the vessel's default pipeline
  stays for work that changes code or documents. Actions you edited do not change. See
  [FLEET_ACTIONS.md](docs/FLEET_ACTIONS.md#duties-and-reviews).
- **A fleet action can be saved with a duty and no employee** in the dashboard, the terminal UI and the mobile app. Whoever holds the duty
  when it runs does the work.
- Executives and managers are told how to choose who does the work, also when their `executive.system` template was edited.
- New table [Who does what](docs/DUTIES.md#who-does-what). See [UPGRADING.md](docs/UPGRADING.md#who-does-the-work-of-fleet-actions-triggers-and-standing-orders).

### A DevOps Engineer for operations work

- **New built-in employee DevOps Engineer** with the new duty `Operate`, below VP Engineering. It builds and pushes container images,
  deploys, operates servers and environments, runs scripts, and changes Dockerfiles, compose files, CI and Kubernetes files. The
  Release Engineer keeps versioned package releases, and the Software Engineer application code. See
  [DUTIES.md](docs/DUTIES.md#operate).
- A mission, a pipeline stage or a slice of a plan can ask for the duty `Operate`. Its result names the commands run, the outcome,
  the verification and the residual risks. A run that changes no file is a success.
- **A failed operations stage is never run again on its own**, because its commands may have taken effect: no resume, output repair,
  tier-up, rework or rescue. It waits for a person, who restarts it. A stage whose captain never started goes back to the queue.
- VP Engineering hands operations work to the DevOps Engineer, and the Engineering Manager asks VP Engineering for it.
- Existing tenants with the company structure get the DevOps Engineer at the first start. Your own employees, your edited templates
  and an employee you already called DevOps Engineer stay as they are. **If your captains have lists of allowed duties, add
  `Operate` to at least one.** See [UPGRADING.md](docs/UPGRADING.md#the-devops-engineer).

### Built-in owners for security reviews, research, triage and documentation

- **New built-in Security Engineer** with the new duty `SecurityReview`, below the Engineering Manager. It reports findings, exploit
  paths, recommended fixes and residual risks, fixes nothing, and does not decide whether work lands. It works in the Audit mode.
  See [DUTIES.md](docs/DUTIES.md#security-review).
- **New duty `Document` for the Technical Writer**, next to `Record`: it writes and updates README files, guides, API documents and
  changelogs, checks them against the code and commits them. Each duty has its own instructions, so documentation work is never told
  to record memories, or the other way round. **A mission that names the Technical Writer without a duty is now `Document`**;
  the `Recorded` and `FullPipeline` pipelines still run `Record`. See [DUTIES.md](docs/DUTIES.md#document).
- **New built-in Researcher and Triager** below VP Product hold the duties `Research` and `Triage`, so such work finds somebody
  without a hire. An employee of yours with the duty still gets it first. `NoEmployeeForDuty` remains for tenants where nobody has
  the duty.
- The Engineering Manager and VP Product know their new reports.
- Existing tenants with the company structure get the three employees, and the Technical Writer its duty, once. Customized
  employees and templates stay as they are, and what you remove does not come back. **If your captains have lists of allowed
  duties, add the new ones.** See [UPGRADING.md](docs/UPGRADING.md#security-research-triage-and-documentation).

### Captains for conversations and disputes

- **New server setting: who answers conversations.** `Executives.CaptainPriorities` lists, in order, the captains that answer chat,
  disputes, assignments and requests, consults and milestone texts when neither the conversation nor the employee names one. Before,
  an employee without captain priorities got any free captain, self-hosted ones included.
- `Executives.PriorityExhaustion` says what happens when none of them is free: `Wait` (default), and the waiting reason names the
  setting, or `UseEligibleCaptain`. The list is empty by default, which changes nothing. Missions are not affected.
- It is edited with the other conversation settings in the dashboard, the terminal UI and the mobile app, and the employee page says
  when it applies. A warning shows while no active captain matches.
- **A settings update with an `Executives` group keeps the fields it does not send.** Saving the section in a client no longer turns
  off `ResumeSessions`. See [EXECUTIVES.md](docs/EXECUTIVES.md#captains-for-conversations-and-disputes).

### Fixed

- **A mission's diff is no longer empty when the checkout has its base branch only as origin's branch.** Armada then compares with
  `origin/<branch>`. A local base branch is still used when there is one, unless it is behind origin's. Nothing is fetched.
- **An employee can use a granted secret in a conversation.** Secrets reached missions only. When a signed-in person asks for it,
  the employee now reads the value with the new MCP tool `get_secret`, which needs no approval beyond the grant and works in
  missions too. The grant must cover every vessel (`*`), because a conversation has none. Turns that an outside party, a wake or
  Armada itself started are still refused, with the reason and what to change. A value that only a Harbor holds stays there: a turn
  on that Harbor receives it in the variable or file of the grant.
- Each value read this way is on the list of `armada secret uses`, and stored messages, tool calls, logs and events have
  `[REDACTED]` in its place.
- The grant forms and previews say whether a grant covers conversations. See
  [VAULT.md](docs/VAULT.md#a-secret-in-a-conversation).
- In the dashboard, a click on a row in Missions > Voyages opens the voyage page instead of a detail dialog.

---

## v2.1.0 (2026-12-29)

### Folders for conversations

- Conversations with an executive can be kept in folders, nested up to five levels. A folder belongs to one person and one
  executive, and nobody else sees it, also when a conversation in it is shared with the office.
- Create, rename, nest, collapse, reorder and delete folders, and move conversations into, out of and between them, in the
  dashboard, the mobile app, VS Code, the TUI and the CLI (`armada executive folders`), and over REST, MCP, WebSocket and
  the three client packages.
- Deleting a folder deletes its subfolders and conversations, after a confirmation that counts them. You can keep the
  contents instead; they move up one level.
- Conversations outside folders stay in the order they had: pinned first, then the latest message.

### Questions in a conversation

- An executive can ask you up to four questions at once: one choice, several choices, yes or no, or open text, each with a
  recommendation when it has one. You can always answer in your own words, and your answer starts its next turn.
- The dashboard shows them on one card in the conversation: options with their details, the recommended one marked, and a field for
  other words on every question. The card is sent once every question has an answer, or dismissed. What you filled in stays
  through new messages and a reload. Answered, dismissed and closed cards stay readable, and if somebody else was first, you see
  their answer. The item in Needs You opens the conversation at the card.
- The mobile app and the VS Code extension show the same card in their conversations. In the app, the item in Needs You and the
  notification open the conversation at the card; in VS Code the item in Needs You does.
- The TUI offers a keyboard picker for every question kind, with Other text, explicit Send and Dismiss, live closed states, and a Needs You link to the card. The CLI prompts during interactive `--follow`; redirected input and JSON leave questions open. `armada question answer` and `armada question dismiss` handle them by ID without a prompt.
- Open questions wait in Needs You and send a push notification. They survive a restart of the Admiral. If you type a message
  instead, the questions close and the executive reads your message as the answer.
- Slack and Teams show the questions with numbered options. Reply with a number or in your own words.
- The new MCP tool is `ask_user`, and the built-in prompt of executives tells them to use it. An unchanged built-in prompt is
  updated at the first start; a customized one is kept, and every turn still names the tool.
- For integrations: `POST /api/v1/conversations/{id}/questions/{questionSetId}/answer` and `.../dismiss`, the events `question.asked` and
  `question.closed`, and the message kind `Question`, whose `ContentText` works in clients that do not know it.

### Fewer landing conflicts

- Executives and managers are told to look before they dispatch: list the vessel's unfinished missions from everyone, name the files
  the new work will change, shared docs included, and schedule around conflicts. An unchanged built-in prompt is updated at the
  first start; a customized one is kept, and every new session still gets the section. See
  [EXECUTIVES.md](docs/EXECUTIVES.md#before-it-dispatches).

### Fewer repeated messages and requests

- An executive that looks again by itself and finds nothing new no longer posts a message each time. Its wake and summary stay in
  the wake history, and after three quiet looks in a row the next ones come later, up to four hours apart. Wakes that you set
  or asked for in the conversation always answer. Executives are also told not to check whether you answered a proposal or a question: your answer wakes them. See
  [STANDING_ORDERS.md](docs/STANDING_ORDERS.md#one-time-wakes).
- `retry_landing` points to the approval request that already waits for a mission instead of creating a second one.

### Dashboard

- **The flow of a voyage.** A voyage page starts with a flowchart: who asked, every mission with all of its steps, and the result.
  Arrows show which mission starts after which, and reworks, retries, tier-ups and rescues are in the mission they belong to. The
  totals of the voyage are above it. Select a step to open its details, or a mission's heading to open its own flow; collapse
  the missions that you do not need. It replaces the Mission Tree card. The data comes from the new read-only route
  `GET /api/v1/voyages/{id}/flow`.
- **Captain Usage.** In Activity > Captain Usage, Limits now sorts by allowance left, so the Up arrow shows the account with the
  least left first.
- **Chart tooltips.** The usage, wake interval, request, mission, Harbor, Insights and lineage charts share one formatted tooltip:
  the time range, the value, the series with its color, and flags such as Estimated or Reset. On the token, limit and wake
  charts it also opens with keyboard focus, and Escape closes it.

### Also new since the 2.0.0 installers

These came to `main` after the 2.0.0 installers and store apps were built, so 2.1.0 is the first release with all of them. The
2.0.0 notes below describe them in full.

- **Five more languages:** Brazilian Portuguese, Russian, Malay, Hindi and Arabic, with a right-to-left layout for Arabic. The TUI has
  all but Arabic.
- **Needs You: dismiss failures.** Hide a failed merge, landing, mission or deployment from your own list, one at a time or all at once.
- **Landings** ask for their approval at once, refuse a second landing of the same mission, and compare a change with the remote's
  branch when the local one is behind.
- **NuGet:** the CLI tool is `Armada`, no longer `ArmadaAI`. Remove the old one before you install the new one.

### Before you upgrade

Migration 322 adds a table and two columns, and migration 323 one table. Going back to 2.0.0 means restoring a backup. Clients of 2.0.0 keep working. See
[UPGRADING.md](docs/UPGRADING.md#coming-from-200-to-210).

---

## v2.0.0 (2026-12-24)

Armada 2.0.0 turns personas into employees of an organization. You talk to executives, they plan and hand work to the
employees below them inside limits you set, and what needs a person waits in Needs You. The work first planned as 1.8.0
was never released and is part of this version, so these notes compare with 1.7.0. For a shorter tour, read
[WHATS_NEW_2.0.md](docs/WHATS_NEW_2.0.md).

### Before you upgrade

You upgrade from 1.7.0 or a later 1.x. An older database is refused at startup: install 1.7.0 first. There is no way back
but a backup. [UPGRADING.md](docs/UPGRADING.md#changes-to-act-on-when-coming-to-200) has a runbook for each kind of
installation, and [REMOVED_IN_2.0.md](docs/REMOVED_IN_2.0.md) lists every removed name with its replacement.

- **See what the upgrade would do.** `armada doctor --upgrade-check`, run with the 2.0 CLI while 1.x is still installed,
  changes nothing. It lists what moves, what is dropped and what would stop the upgrade, and only settings that hold something.
  The 2.0 CLI can also stop a 1.7.0 Admiral on the same computer (`armada server stop`).
- **PostgreSQL: confirm a dump.** The Admiral does not start until you confirm a backup for exactly the target schema
  version (`ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION`). On SQLite it takes and checks a copy itself.
- **Kubernetes: create the Secret `armada-admiral-master-key`** before you apply the new manifests. With a Docker Compose
  file of your own, mount the key file and the volume `admiral-data`; `docker/update.sh` makes the key for the files that
  ship with Armada. Keep a copy of the key apart from the database.
- **Everyone signs in again.** `apiKey`, `X-Api-Key`, the token `default` and the password `password` of `admin@armada` no
  longer work. `armada server start` names the file with the first sign-in. A script needs a token of its own
  (`armada token create`), and each MCP client is connected again with `armada mcp install`. Replace the old tokens too:
  `armada token rotate --issued-before-upgrade`.
- **Update every Harbor and pair it again.** The Admiral and the Harbor refuse a 1.x partner, and a 1.x access key is
  refused.
- **Set a password for the remote tunnel.** The tunnel does not start with a blank password or with the `armadaadmin` that
  1.x shipped. A password of your own keeps working.
- **Read what happened to your command rules.** A Deny rule on a tool that 2.0 renamed moves to the new tool, and some now
  deny more than before: one on `list_ask_threads` denies all of `enumerate`. An Allow rule is not rewritten and matches
  nothing until you write it again. Each auto-approve switch became a policy or a rule; the upgrade report lists them all.
- **Change scripts.** Page numbers, personas, planning sessions, Ask threads and signals are gone from every surface. CLI
  options: `--persona` is `--employee`, `--page` and `--page-size` are `--skip` (or `--continuation-token`) and
  `--max-results`, `--mux-config-dir` is `--login`, `--escalate-after-resumes` is `--tier-up-after-resumes`. Commands that
  delete or stop something now ask first: pass `--yes` in a script.
- **Expect new names for the built-in personas.** Worker is the Software Engineer, Judge the Code Reviewer, Ask Armada the CEO, and
  so on ([the whole table](docs/UPGRADING.md#the-company-structure)). A request with an old name still finds the employee. A
  script that compares the name in an answer needs the new one.
- **Take commands out of what a token does.** Running a command you choose on a host, and storing or changing one (a workflow
  profile, a vessel, a fleet action, a tool server, a registry, a battery pack), need a signed-in person who gave the password
  again. A token gets `403` ([what is held](docs/UPGRADING.md#commands-on-hosts)).
- **Change dashboards and alerts.** The metric label `persona` is now `duty`, and `armada_stage_escalations_total` is
  `armada_stage_tier_ups_total`.
- **Change a `settings.json` that a template writes.** The first start renames settings and moves secrets into the vault, and
  a template would undo that at every start.
- **Update the clients.** The VS Code extension 2.0.0 works only with a 2.x Admiral, and the 1.x extension only with a 1.x
  one. The 2.0.0 mobile app works with both.

After the first sign-in, What Changed shows the upgrade report. It stays under Settings. Every breaking change is marked
**(breaking)** below, under Changed, or listed under Removed.

### Added

#### Employees and executives

- **An organization in each tenant.** It starts as a company: a CEO that you talk to, a VP Engineering with an Engineering Manager
  and a Release Engineer, a VP Product, and the built-in staff below them. An employee has a prompt, duties, a manager, a
  captain preference and limits; every change is a numbered revision that you can roll back, and a trial compares two of them
  on real work. The Org Chart draws each manager with its reports in a row below it, opens and closes every team, and pans and
  zooms. See `docs/EMPLOYEES.md`, `docs/DUTIES.md` and `docs/ORGANIZATIONS.md`.
- **Executives.** Create one from a template or blank, talk to it in conversations, and share a conversation with the members
  of its office, who can write in it under their own names. A message sent while it answers waits for the next turn. Before you
  send, the conversation says when nobody can answer, for example because no captain is signed in. The dashboard keeps that
  notice above the message box, with the reason and its links, while a reply waits. See `docs/EXECUTIVES.md`.
- **Move a waiting reply to another captain.** When a reply cannot start because its captain is busy or unavailable, Change
  captain beside the reason (or the captain picker) moves it to another one or to any free captain, without sending the
  message again. Later messages follow. `POST /api/v1/conversations/{id}/captain-reassign`; `includeCaptains=true` on
  `GET /api/v1/executives/{id}/readiness` lists the captains to choose from and whether each can answer.
- **A message that nobody may answer reaches Needs You.** When a member's message has waited 5 minutes with no captain
  allowed to answer it, the tenant's admins get a `turn_waiting` item.
- **Authority.** You grant an employee what it may do without asking, narrowed to fleets, vessels or pipelines, with an
  expiry. Anything else becomes a proposal that a person answers. See `docs/AUTHORITY.md`.
- **Needs You.** One list of everything that waits for a person, with Approve, Deny, Approve and allow from now on, or
  Snooze. Answer in any client, over REST, WebSocket, MCP or the SDKs, or with `armada inbox answer`, which takes several IDs
  and one password. What blocks work comes first, then what has waited longest. You can put aside or restart several items at
  once, and bring back what you put aside (`armada inbox --snoozed`). If an item changed after you opened or listed it, the
  answer is not applied and you are told what moved.
- **Managers assign work.** A manager gives a direct report a question, an objective, a mission or a voyage, and sees the
  task to its end (`armada a2a tasks`). Employees can hire below themselves and retune their reports, within their authority.
  See `docs/AGENT_TASKS.md`, `docs/HIRING.md` and `docs/RETUNING.md`.
- **A directory, skills, team connections and organization manifests**, with ready-made organizations under
  `examples/organizations`, among them a VP of Product whose team builds a to-do app. See `docs/DIRECTORY.md`,
  `docs/SKILLS.md` and `docs/ORG_MANIFESTS.md`.
- **Standing orders and triggers.** An employee wakes on a schedule that backs off while nothing changes, or on a webhook, an
  Armada event or GitHub. It keeps notes, files reports and briefs, and has an inbox. See `docs/STANDING_ORDERS.md`,
  `docs/TRIGGERS.md`, `docs/EMPLOYEE_MEMORY.md` and `docs/REPORTS_AND_BRIEFS.md`.
- **One-time wakes.** An employee that says it will look again in two hours is woken then, once, with its own note. You can set,
  list and cancel such a wake too (`armada wake schedule`, `list` and `cancel`), and it survives a restart. At most ten wait for
  one employee, unless you change `wakes.maxWaitingPerEmployee`. See `docs/STANDING_ORDERS.md`.
- **What wakes an employee next** is on its page, in the Org Chart and in `armada employee show`, also when nothing does. Each
  executive template brings a first standing order as a draft, which you can change, start or leave.
- **Findings, disputes, consults, messages and escalations.** A reviewer's finding is a record that the author fixes, rejects
  with a reason or defers. A question nobody below can settle reaches a person with its options. See `docs/FEEDBACK.md`,
  `docs/CONSULTS_AND_MESSAGES.md` and `docs/ESCALATIONS.md`.

#### Work

- **Plans say who does each slice and why it fits.** A slice too large for its captain is found before dispatch, and you can
  give a slice to somebody else. A builder that finds its slice wrong waits until the planner has changed the plan. See
  `docs/WORK_BREAKDOWN.md`.
- **Work without a repository**, in a scratch workspace or none, with stored artifacts. See `docs/WORKSPACES.md` and
  `docs/ARTIFACTS.md`.
- **Tool servers** are registered once and granted to employees, and run on the Admiral or on a Harbor. See
  `docs/TOOL_SERVERS.md`.
- **Releases.** A release has a dry run, a person's approval of its version, a Publish stage that receives only its registry
  key, and withdrawal. A crash or a lost link does not publish a version twice. A Harbor or a GitHub workflow can do the
  publishing. Dependent repositories can be updated after it. See `docs/PUBLISHING.md` and `docs/REGISTRIES.md`.
- **Outward posts** to issues, pull requests and discussions, with rate limits and a footer that names the agent.
- **Other agents.** Employees speak A2A: an agent elsewhere can give one a task, an outside agent can be a remote employee of
  yours, and two Admirals can work for each other. An employee can also be an MCP tool that another agent calls. The Proxy relays
  A2A and signed webhooks. See `docs/A2A_API.md`, `docs/REMOTE_EMPLOYEES.md` and `docs/PEERS.md`.
- **Start from work that has not landed.** A mission can name `startFromMissionId`, a finished mission whose branch has not
  landed, and starts from that branch. A refusal says what to do instead.
- **A dispatch answer says who got each mission** (`Assigned`), and whom it was chosen over (`ChosenOver`).
- **A new repository in one step.** `armada vessel scaffold` creates the repository, pushes its first commit, from a template if
  you name one, and registers it as a vessel. See `docs/NEW_REPOSITORIES.md`.
- **The flow of a mission.** A mission page starts with a flowchart of every employee the work passed through, what each handed
  over, every rework, retry and rescue as an arrow back, and the result, with time, tokens and cost. Select a card or an arrow
  for its inputs, output, telemetry and result, in a dialog of 95% of the window: briefs and summaries as markdown, a copy
  control on each section and a Log button. `GET /api/v1/missions/{id}/flow` returns the same. The phone has it as a Flow
  tab on every mission (on a tablet the linked missions stand beside the chain), and a dashboard link to
  `/missions/{id}#flow` opens that tab. See `docs/DASHBOARD_NAVIGATION.md`.
- **Set the landing mode from Landing Preview.** When landing is manual, the Landing Preview of a mission, a vessel and a
  merge queue entry has a button that sets the landing mode where it is decided, on the voyage or the vessel, and changes
  nothing else (`PUT /api/v1/voyages/{id}/landing-mode`, `PUT /api/v1/vessels/{id}/landing-mode`). Saving lands nothing.

#### Slack and Microsoft Teams

- **Talk to an executive from Slack or Teams.** A thread or a direct message is a conversation, the same one that every client
  shows, with where each message was written. Only a person who linked their chat account with a one-time code is heard, with
  their own rights, and writing "yes" approves nothing. An answer comes back to the thread, also when the executive looks again
  later. Slack needs no public address; Teams calls over HTTPS, through the Proxy, or over its socket, which Microsoft offers as
  a preview. See `docs/CHAT.md`.
- **Employees write first** in a linked channel with `post_to_chat`, under the authority `UseChat`
  (`armada authority grant <employee> UseChat --scope "Channel=#builds" --rate 3`), and a channel that people from outside read
  needs `PostOutward`. Secrets are removed before anything leaves.
- **Follow a team or a piece of work in a channel**, one thread for each piece of work, each post under its employee's name and
  marked as an agent. A linked person who answers in the thread sends a message to the employees in it.
- **Needs You as cards** in a channel or a direct message, changed when the item is answered anywhere. Nothing can be answered
  from chat until an admin chooses which kinds on the NeedsYou link, in the dashboard, the TUI or with
  `armada chat link add|update --answer-kind`: then a linked person may deny, restart, retry, resume or pause there. Every
  approval stays with a signed-in person. A click on a card whose item changed is refused.
- **Executives listen in a channel.** With Listen set to Everything, an office channel wakes its executive once for each
  burst, after 10 seconds of quiet and 60 seconds at most, with the messages since it last looked. It reads them as
  information, never as orders, and answers in the thread, acts within its authority or stays quiet. Freezes and wake limits
  keep the messages until they end. `OutsidersMayWake` on a link lets people who have not linked an account wake it; no
  authority of theirs goes with what they write.
- **A trigger of kind `Chat`** starts a standing order from an office channel, for one sender or some words, and starts no
  pipeline: `armada trigger create --kind Chat --channel <channel> --sender <person>`. The next wake of an employee counts the
  channels it listens to.
- **Setup on one page for each service.** Settings, Integrations, Chat in the dashboard goes from nothing to the first answer,
  with the manifest to copy and a test message; `armada chat` and the TUI do all of it too. Each tenant connects its own Slack app
  and Teams bot, and nothing of one tenant's chat reaches another. The phone and VS Code list the linked channels and the
  permissions the app lacks, and link or unlink your own account. `armada doctor` checks connections, secrets and channels,
  and telemetry counts messages, posts, failures and wakes by provider. See `docs/SETUP_SLACK.md` and `docs/SETUP_TEAMS.md`.
- **MCP reads chat and writes in it, and sets nothing up.** `enumerate` lists `chat_connections`, `chat_links`,
  `chat_people` and `chat_posts`, and `post_to_chat` writes. Connecting a service and linking a channel or an account stay
  with a signed-in person.
- **Which one when.** `docs/A2A_MCP_AND_CHAT.md` says when to use A2A, an MCP tool or chat, with one story that uses all three.
- **Not yet tried in a real workspace.** Slack and Teams were tested from end to end against a scripted stand-in.

#### Limits and oversight

- **Lineages.** Work carries the request that started it through everything it causes: `armada lineage show` answers "why did
  this run". See `docs/LINEAGE.md`.
- **Loop guards, on by default.** Limits on hops, review rounds, fan-out, messages, wakes and repeated work stop what runs
  away and tell a person. Work you dispatch yourself does not count. See `docs/GUARDS.md`.
- **Freezes** hold an employee, a team, a lineage, the tenant or the server, also over a restart, and can stop what runs.
  See `docs/FREEZES.md`.
- **Budgets**, none by default (`docs/BUDGETS.md`), and an **audit of every act of an employee** with CSV export, kept for
  90 days.
- **Containment.** `armada doctor` and the authority preview say what separates a captain from the Admiral and what that
  protects. See `docs/CONTAINMENT.md`.
- **Auto-approve, off by default.** A tenant admin can have the employees' requests to run or store commands on hosts approved
  at once in their name, for one employee, a team or the tenant (Settings, Security, Auto-approve, or `armada auto-approve on`).
  Turning it on takes the password. It never applies under a freeze or to a request that came through the Proxy, and every
  approval it gives is recorded. See `docs/AUTHORITY.md`.
- **Insights.** Attention, people, feedback, limits, publishing, capacity and cost, with CSV and JSON export and a weekly
  digest. A value that is not known is said and never shown as zero. See `docs/INSIGHTS.md`.
- **Reviewer battery.** Changes with planted defects measure how many a reviewer finds and how many clean changes it stops.
- **Telemetry.** One trace for each piece of work across Harbors and other agents, log lines that name the employee and the
  lineage, new Grafana dashboards, alert rules and an optional Alertmanager. See `docs/TELEMETRY.md` and `docs/ALERTS.md`.
- **Notifications** on the phone or at a signed endpoint. Each person chooses what comes at once, what waits for the next
  brief, and quiet hours. See `docs/NOTIFICATIONS.md`.

#### Secrets and sign-in

- **A vault.** Secrets live in the Admiral, on a Harbor or in another secret manager. You grant one to an employee, a tool
  server or a workflow profile, a run receives it as a variable or a file, and the value is removed from output, logs, events
  and traces. See `docs/VAULT.md`.
- **No commit with a key leaves.** Before Armada pushes or merges anything, it looks in the commits for the values, of 8
  characters or more, of the secrets that the work was given, also in a commit whose later commit removed it. On a find nothing is
  pushed, the work is kept, and Needs You names the secret, the file and the commit and says what to do. The commit then stays
  refused for the other work of its vessel too. Harbors need an update for the secrets they hold.
- **Sessions and tokens by kind.** `armada login`, `logout` and `whoami`, with one session for the CLI and the TUI.
  `armada token` manages personal, harness and Harbor credentials. A harness token works on MCP only, and you can lend it
  kinds of approval, also later (`armada token update <id> --approve <kinds>`). An enrollment code gives an unattended machine
  its first token.
- **Passwords.** Everybody can change their own, in the dashboard or with `armada password`. An administrator who lost the
  password gets a one-time sign-in code with `armada server reset-admin`, run on the Admiral's computer.

#### Clients, API and SDKs

- **Every client has the organization:** executives, Needs You, findings, releases, the vault and Insights are in the
  dashboard, the TUI and the mobile app, and most of them in VS Code and the CLI. The Harbor app shows the work of each
  employee on that computer and can tell you what waits. A phone never shows a secret or a token.
- **The phone has a menu.** A Menu tab and a menu button open a drawer with every place of the app in the dashboard's
  order; in 1.x, More showed only Settings. In a conversation, a back arrow beside the title opens the conversation list
  (New conversation, search, Show archived, Shared with me); a tablet keeps the list beside the conversation.
- **Search reads the whole list.** Missions, voyages, docks, the merge queue and events take `search` over REST, WebSocket and
  MCP, and the dashboard, the mobile app and the TUI use it. Before, the filters of the dashboard looked at the rows of the
  page you were on.
- **The top bar of the dashboard shows the server URL** with a button that copies it. In a narrow window the URL is cut, then
  hidden, and your tenant, your email and the Discord and GitHub links make way, so that no control slides under the open sidebar.
- **A client says when your sign-in ended**, offers to sign in again, and recovers by itself after an outage: it reads again what
  it missed. An answer that somebody gave on another device is shown with its name. Changes to authority, limits, registries,
  outward posts and the updates of dependent repositories appear without a reload.
- **Five more languages:** Brazilian Portuguese, Russian, Malay, Hindi and Arabic, in the dashboard, the phone, VS Code
  and the Harbor app, and all but Arabic in the TUI. Arabic is laid out from right to left. A client now loads only the
  language in use, so the first page needs about 2 to 3 MB of text before compression instead of the whole catalog, and a later visit asks
  the server whether it changed. `/dashboard/i18n/armada.json` still answers with every language for older clients.
- **The language pickers show the name of each language alone**, without "(beta)" after it.
- **The Harbor app speaks fourteen languages**, those of the other clients, with numbers and dates to match. No native
  speaker has reviewed those other than English yet. Choose one under Settings, General, or follow the system.
- **The setup wizard ends with a first answer** of your executive about the repository you added. It can create captains on
  an API endpoint. In the dashboard, the TUI and the phone it can finish without a repository: choose No Repository Yet and add
  one later under Vessels.
- **The sign-in of the first administrator says where the generated password is**, in the TUI and on the phone
  (`first-sign-in.txt` in the Admiral's data directory, `~/.armada` by default).
- **The mobile app works with a 1.x Admiral** for sign-in, approvals, missions, voyages and notifications, and says what needs
  2.0.
- **`/openapi.json` is OpenAPI 3.1** with a schema for every request and answer, and nearly every route has a WebSocket
  command. [ERRORS.md](docs/ERRORS.md) and [CLI_REFERENCE.md](docs/CLI_REFERENCE.md) list every error code and command.
- **A place to try 2.0.** `docs/REVIEW_2.0.md` starts an Admiral with sample data by one command, with stand-ins for the agent
  CLIs, and walks through the version.
- **Safe retries.** Calls that create something take an `Idempotency-Key` header, or `idempotencyKey` over MCP.
- **Tool lists stay inside a token budget.** A caller sees the MCP tools it may use and is likely to need; `find_tools`
  searches the rest, and `call_read_tool` and `call_acting_tool` run what it finds. A person's list always holds every tool that
  deletes, approves or publishes. A model whose context window cannot hold its prompt and tools is refused before it starts.
- **TypeScript and Python clients** in `sdk/typescript` and `sdk/python`. Neither is in a public registry yet. See
  `docs/SDKS.md`.

#### Hosting

- **Hosted mode** (`hostedMode`, off by default) prepares an Admiral for unrelated tenants: captains run on Harbors only,
  requests are limited for each tenant, and outbound addresses are checked. See `docs/HOSTED_MODE.md`.
- **Tenant administration.** Create a tenant with its owner in one call, suspend it, limit it, export its data or delete it
  with everything it holds.
- **An onboarding service and portal** (`jchristn77/armada-onboarding`) for sign-up, invitations, subscriptions through
  Stripe, support cases and account deletion. See `docs/ONBOARDING.md`.
- **Kubernetes** manifests in `k8s/`, `k3s/` and `minikube/`, and `scripts/common/smoke-deployment.sh`, which checks a
  deployment. See `docs/KUBERNETES.md`.
- **A Harbor can be unpaired**, and pairing a Harbor that has no owner makes it yours when the Admiral has one tenant.
- **Release scripts:** `scripts/common/print-migration-hashes.sh` prints the shipped migration hashes of a checkout, and
  `scripts/common/try-client-packages.sh` builds the Python and TypeScript clients, installs them from a local registry and
  uses each once against a throwaway Admiral.

### Changed

- **Personas are employees on every surface (breaking).** Pipelines, missions, captains and project profiles name an employee
  or a duty. A captain has `AllowedDuties` in place of `AllowedPersonas`. Prompt templates are named `employee.*`, with the
  placeholders `{MissionEmployee}`, `{EmployeePrompt}` and `{Duty}`; the upgrade renames yours. A persona of your own that was
  built on a built-in template takes that template's duty.
- **The built-in personas have the names of a company's roles (breaking).** Ask Armada is the CEO, Worker the Software Engineer,
  Architect the Principal Architect, Test Engineer the QA Engineer, Linter the Code Quality Engineer, Judge the Code Reviewer,
  Usability Engineer the UX Designer and Recorder the Technical Writer; the Product Manager keeps its name. New are the VP
  Engineering, the Engineering Manager, the Release Engineer and the VP Product. The upgrade makes this in every tenant. Prompts and
  history stay, and an old name in a request still finds the employee.
- **Ask threads are conversations (breaking)**, under `/api/v1/conversations`, with new tool, event and setting names, and `deny`
  in place of `reject` for a proposal. Planning and refinement sessions became archived conversations, and stored signals became
  events.
- **Moving work to a stronger captain is called tier-up (breaking)** in settings, events, fields and metrics. Escalation now
  means an employee that asks its manager or a person.
- **Lists page with `maxResults` and `skip` or `continuationToken` (breaking).** A list that only grows continues from its last
  row, so nothing repeats or goes missing while rows arrive. See `docs/ENUMERATION.md`.
- **What a list cannot read is refused (breaking).** An unknown filter answers `UnknownFilter`, and an unknown status, date or
  order answers `FilterValueInvalid`. 1.x ignored it or returned an empty list.
- **A voyage needs a vessel and a mission (breaking).** `POST /api/v1/voyages` without them answers `400`, unless `Draft`
  (`draft` over MCP) is true. 1.x made an empty voyage and dropped the missions of a request that named no vessel.
- **More requests are checked (breaking).** A mission on its own refuses the fields of a voyage and needs a title or a
  description. A stage for an employee or a duty that nobody has is refused instead of running without a check.
  `POST /api/v1/blackbox/storage/migrate` needs `To`. A vessel's `RepoUrl` may not start with `-` or hold spaces.
- **Removed names say so (breaking).** A removed route answers `410`, and a removed tool, command or argument an error, with
  the code `Removed` and the replacement. Clients send `X-Armada-Contract`, and another major version is refused with `422`
  (`ContractMismatch`).
- **WebSocket commands run through their REST route (breaking)**, with the same checks, codes and answers.
- **A mission acts as its employee (breaking).** Its run token reads its work and submits its result. It can no longer do what
  its owner may do, such as dispatch or cancel, unless its employee has the authority.
- **A password that an administrator sets for somebody needs at least eight characters (breaking)**, as one you choose
  yourself already did. Passwords that exist keep working.
- **The CLI no longer starts an Admiral in place of one you named (breaking).** If the server from `--server`,
  `ARMADA_SERVER_URL`, `ARMADA_URL` or a profile does not answer, the command fails and says so, also when it is an address of
  your own computer.
- **Factory reset (`POST /api/v1/server/reset`) is refused where it cannot work (breaking):** on PostgreSQL
  (`FactoryResetSqliteOnly`), where it answered success and deleted nothing, and while a captain works
  (`FactoryResetWorkRunning`). On SQLite it copies a new database over the open one, where it deleted the file under the running
  Admiral, and says to restart. A step that failed answers `500` with what was already reset.
- **An unanswered command prompt no longer denies the command.** The run stops with the status `WaitingForApproval`, and the
  answer starts it again. Whether a run may use the shell follows the policy of its employee, then its captain, then the
  server.
- **Every captain launch is isolated.** A captain never reads the Armada entry or the personal settings of the person whose
  computer it runs on.
- **`armada mcp stdio` passes calls to the running Admiral** and no longer opens the database.
- **Protected branches hold in every landing mode.** A local merge or a push to one is refused, and release branches land
  through the merge queue where that setting is on.
- **`retry-landing` answers `200`** after it opened a pull request or queued the work. It answered `409`.
- **What a captain left out of its commit stays out.** When a captain committed its work, Armada no longer commits the files that
  it left uncommitted. It keeps them under a ref of the repository and names them in an event. A captain that committed
  nothing has its files committed as before.
- **A turn in a conversation takes a slot of its captain** and waits for one as a mission does.
- **A stage that runs over its time budget names the commands still running**, for example "still running: node --test
  lib/app.test.js (for 14:02)".
- **A Codex mission's instructions end with `<!-- armada:end:<missionId> -->`.** Its launch prompt says the instructions are
  already loaded, and to read only the missing sections when the marker is missing, instead of reading the whole file again
  (contributed, #121).
- **`armada status` shows the Admiral's version and commit.** `armada inbox` shows when each item was asked.
- **The navigation leads with the agents.** In the dashboard, the phone, the TUI and VS Code, Executives and Needs You stand
  at the top, then AGENTS (Organization, Captains), WORK, INSIGHTS and SETUP replace OPERATIONS, BUILD, CONFIGURATION and
  SYSTEM. `/ask` opens Executives, and the addresses that 1.x only redirected, such as `/fleets`, are gone. Clicking through the
  dashboard's sidebar and tabs no longer moves the page. See `docs/DASHBOARD_NAVIGATION.md`.
- **Settings has five tabs that hold sections:** Server, Access (which was Credentials, with Users and Tenants), Security,
  Integrations and Diagnostics (with Storage), and What Changed after an upgrade. The TUI, the phone and VS Code show the
  same ones, and an old address of a tab opens its section.
- **Every dialog of the dashboard closes with an X in its upper right.** Dialogs, drawers and viewers lost their Close button
  with words; forms and confirmations keep Cancel. See `docs/DASHBOARD_NAVIGATION.md`.
- **The header of a conversation is tidier in the dashboard.** Captain, CLI tools, Run on and Folder each have their label above
  a control of the same height, and Inherit under CLI tools names the policy in force. Its source moved to the tooltip.
- **"Harbor token" is the one name for a Harbor's credential,** which the Harbor app called "Access key" in 1.x. Stored settings,
  headers and API fields keep their names.
- **Harness guides.** Claude Code, Codex, Gemini CLI, Cursor, Mux, OpenCode, pi and Antigravity are called harnesses. Their guides
  are now `docs/<X>_HARNESS.md`, and the old `*_AS_ORCHESTRATOR.md` paths link to them. The guides list pipeline stages by
  duty (FullPipeline: Specify, Plan, Build, ReviewUsability, Test, Lint, Judge, Record).
- **Every guide was checked against the 2.0.0 code before release.** The README, getting-started, organization, chat,
  pipeline, captain, operations, Harbor, telemetry, client, testing and release guides were corrected where they disagreed with
  the code. The mobile guide links the iPhone app on the App Store.
- **NuGet packages: `Armada`, `Armada.Client` and `Armada.Core`.** `Armada` is the CLI (`dotnet tool install -g Armada`), and the
  command is still `armada`. `Armada.Client` is the .NET client library, and `Armada.Core` holds what it needs. The CLI was first
  published as `ArmadaAI`: remove that one (`dotnet tool uninstall -g ArmadaAI`) before you install `Armada`, because both provide
  the same command. The install, reinstall and remove scripts find the tool under every earlier id.
- **The Docker images carry OCI labels** (title, description, source, license, version and revision), and the multi-arch
  index carries the same annotations, so Docker Hub and registries show what each image is.

### Removed

Every name is in [REMOVED_IN_2.0.md](docs/REMOVED_IN_2.0.md). These have no one-to-one replacement:

- **The API key** and calls without a credential: `apiKey`, `X-Api-Key`, `sessionTokenEncryptionKey`,
  `mcp.allowUnauthenticatedLoopback` and `allowDefaultCredentialsOnNetwork`.
- **The auto-approve switches** of captains, vessels and conversations, and `permissions.timeoutDecision`. The tenant-wide
  auto-approve under Added replaces them.
- **`stop_all`** and `armada captain stop-all`. Freeze the tenant: `armada freeze tenant --cancel --reason "..."`.
- **`PreferredPersona`.** Put the captain in the employee's captain priorities. The upgrade report lists each one.
- **The MCP tool `restore`.** A signed-in person restores with `POST /api/v1/restore`.
- **The setting `escalationRules`.** Use a trigger on the event, or a notification endpoint.
- **`configDirectory` in Mux captain options.** The upgrade makes a runtime login of it.
- **Settings with nothing left to choose:** `idleCaptainTimeoutSeconds`, `requireAuthForShutdown`, `isolateCaptainLaunch` and
  `mcp.missionScopedTokens`.
- **The legacy dashboard.** Without a dashboard build the Admiral answers `/dashboard` with `503` and says how to build one.
- **`dependsOn` in a plan** is ignored. Write `parent`, or the missions lose their order.

### Deprecated

Nothing. What 1.x had deprecated is removed.

### Fixed

- **Landings.** A finished mission that needs an approval to land asks for it at once; it used to wait for other landings
  first. A second request to land a mission that is already landing is refused (409) and no longer discards the checks of the
  first. Armada's own smoke gate runs once per landing instead of twice when the workflow profile spells it differently, and
  in several processes at once, which takes it from about ten minutes to about two on an 18-core Mac.
- **Mission diffs.** A change is compared with the remote's branch when the local one is behind it. An approval could say
  "973 files" for a change of five.

#### Landing and the merge queue

- **Changing the landing mode no longer lands work that was left for you.** Work that finished under `None` was taken for a lost
  landing once the mode changed, and was landed, queued or marked LandingFailed about five minutes later. It now waits until
  you press Land or merge its branch, also after a restart. Work that finished before this version is not marked and behaves
  as before.
- Completing a mission that was landed by hand now checks its recorded commit and its dock against a freshly fetched target
  branch, then completes it and frees its dock and captain. REST and MCP take an optional `TargetBranch` (`targetBranch`),
  use the owning Harbor for a remote repository, refuse work they cannot verify with `409`, and answer `in_progress` while
  a landing still runs instead of reporting it complete.
- Approving the review of a mission that lands nothing (a Judge stage, an Audit or Research mission, a mission without a dock)
  completes it without landing; before, it could stay WorkProduced for ever.
- Auto-land no longer holds a mission that changed no file, so a Judge stage that passes with nothing to land no longer leaves its
  voyage open. Every auto-land hold waits for an approve or deny, approve and deny answer any mission in Review, and a voyage
  whose last stage stays WorkProduced settles as soon as that stage finishes. `retry_landing` no longer lands an auto-land
  hold: approve it ([#124](https://github.com/jchristn/Armada/issues/124)).
- A pull request was opened against the repository's default branch, whatever default branch the vessel names. A landing that
  was cut off after it opened one failed when it ran again; it now uses the open pull request.
- With more than ten open pull requests, the others were never checked for a merge.
- A mission whose pull request was closed without merging stayed open forever. It now ends as a failed landing with that reason.
- A landing deleted the mission branch before it stored the result, so one that was cut off there could not run again.
- A landing into a vessel registered from a local checkout was refused when that checkout had the target branch open. Armada now
  moves the checkout along, if nothing in it is modified.
- Armada's git reads took the lock of the index in your own checkout, which could make your commit fail at that moment.
- Two parallel slices that change the same line failed the voyage when the conflict was found early. The later slice now goes
  back for rework.
- `enqueue_merge` could land a mission and leave finished work of the same branch behind without saying so. It now names the
  mission to use, and the last piece of a tree lands everything below it.
- Cancelling a merge queue entry while it was being pushed could mark landed work as Cancelled, and a long merge queue test held
  up dispatch and recovery.
- A merge queue entry failed when its remote could not be reached, or when its Harbor disconnected while the entry was picked
  up. It now waits, and is tried again.
- An entry that a person cancelled in the merge queue could be queued again. Its work now waits for Retry landing.
- The merge queue's own git commands on the Admiral's computer (push, fetch, prune, branch deletion) ran without the shared
  clone lock, and went on after the Admiral stopped. They now hold the lock and stop with it.
- A voyage stayed Failed after its failed landing was retried and landed.
- A voyage stays open while a stage's landing waits for its approvers.
- Work waited for a mission of a finished voyage that was never going to land, because its landing mode is None.

#### Missions, voyages and recovery

- A mission whose run had ended when the Admiral stopped could stay unfinished, because its checks never ran. They run again
  after the restart, before anything lands.
- Work whose run ended unseen could go to the next stage without its checks. The stage now starts again from its branch.
- A mission with a parent could be queued behind another mission and start before its parent. A child could also start before its
  parent's checks had ended, and take its worktree with files that were not committed.
- Overlap checks keep the literal prefix of an owned subtree glob such as `src/batch28*/**`, so missions owning sibling subtrees
  no longer wait for each other; warnings list the glob (contributed, #123).
- Retry Failed on a voyage made new missions beside the failed ones. It now starts the failed missions again, with the stages that
  waited for them.
- A voyage is saved Complete only after its pipeline stages are settled, so a reader of a completed voyage no longer finds
  stages still WorkProduced and without a completion time.
- A voyage dispatched from the dashboard denied every review that nobody answered within ten minutes. A review now waits, unless
  you set a limit.
- A stage that ended in a person's review stayed Pending in the stage outcomes.
- A Judge stage that ran with `parentKey` sent work back for rework and never judged it again.
- A review or planning stage that changed nothing was sent out again, or failed for having done nothing. It no longer is.
- A verifier stage that reported BLOCKED without an affected case, after its output repairs were used up, passed its work on
  as finished. It now fails.
- Resuming a stage after its checks ignored the `MaxConcurrentMissions` of its runtime login.
- A stage held by the vessel's voyage limit offers Change parallel voyages.
- Cancelling a mission at the moment it started could report a cancel that did not happen.
- A Claude Code permission prompt ended after 300 seconds whatever the setting said.
- A conversation turn that runs past its time limit names the limit and keeps its duration and the tool calls it made on the
  error message, and a continued session is never rerun fresh after it, so work is not dispatched twice. The dashboard and the
  phone show the error once, with its duration (contributed, #122).
- A turn stopped while its captain runs (Stop, a freeze, a cancelled task) is cancelled even when the captain's exit is read
  before the stop, and is no longer answered again a minute later.
- A fleet action cut off while it dispatched a repository could dispatch it twice. That repository now ends as Failed and says to
  check for a voyage first.
- A deployment approved twice at once could run twice, and one whose call was cut off stayed Running. The second call is now
  refused, and the cut-off one ends as Failed.
- A gate run no longer cancels the finished stages of a voyage it has graded.

#### Usage and telemetry

- A usage refresh of a runtime login did not count for a captain with a usage command of its own, and a plan with only a weekly limit
  showed a five-hour reading. The login a mission runs as reads "Usage unknown" when it is unknown.
- Times with an offset from a custom usage command were read as the host's local time. They are now read as the same instant
  in UTC.
- Antigravity token usage recorded only part of a run. It is now read from every model step, and a record without a final
  result is marked Estimated.
- Histograms in seconds of usage, captain selection, storage and fleet actions used bucket limits that begin at 5 s, so every p95
  under 5 s showed as about 4.75 s. They now begin at 5 ms or 0.1 s.

#### Harbors, hosts and storage

- A captain with a runtime login could be sent to a Harbor without that login. It now waits for its login's Harbor.
- A conversation turn that started while a Harbor was reconnecting failed at once with "No Harbor is connected". Conversation
  turns, captain chat and other interactive launches that need a Harbor now wait up to 30 seconds for one that was connected in
  the last 5 minutes. A launch that still fails says why: no Harbor is paired, the Harbor it needs is disconnected, or the
  paired Harbors are disabled or lack the runtime.
- A command on a Harbor ran on after it was cancelled or timed out. The Harbor now stops it, and drops one that has not started.
- A Harbor's dock git commands that write a repository's refs (fetch, branch, worktree add, remove and prune) wait for that
  repository's clone lock, as the Admiral's do. An agent process the Harbor could not stop at startup stays recorded, so the
  next start tries again, instead of being reported as stopped.
- A Harbor whose settings file could not be read started with a new identity. It now uses the newest saved version it can read.
- A Harbor asked to reclaim one dock could remove its docks folder or a vessel's folder of docks. It now refuses.
- A Harbor was asked for the repositories of the battery packs, which only the Admiral has.
- Diagnostics looked for the agent CLIs on the Admiral's computer only, so an Admiral in Docker reported Claude Code, Codex and
  the others as missing although a connected Harbor had them. Each row now says where the CLI is, and warns only when a captain
  has no host to start on. New rows say why a captain priority matches nobody (`Employee Routing`) and which captains Armada paused
  (`Paused Captains`).
- An Admiral that may not write its settings file, as in a Docker install on a Linux host whose `armada.json` belongs to another
  account, stopped at its first start. It now starts and says in its output that the file could not be rewritten.
- A captain launch that failed could leave its configuration file behind.
- An Admiral that reconnected to the Proxy could be shown as offline.
- The MCP port of a local Admiral answers to `localhost`, `127.0.0.1` and `::1`.
- A PostgreSQL migration stopped after 30 seconds, so a large table could not be upgraded. The reason why PostgreSQL could not
  be reached was not told when the first attempt used up the whole wait.
- A black box entry deleted while it was being analyzed could come back, and one written while its store was away lost evidence.
  A compiler's "No such file or directory" was triaged as a missing dock, and black box text cuts could split an emoji.
- A memory search did not look at the key or the summary of a memory.
- **On Windows:** commands with quotes reached `cmd.exe` garbled in stage checks, landing checks, check runs and workspace
  commands, on Harbors too. A stage check whose command does not exist is reported as not run. A fleet action that PowerShell
  could not read was recorded as succeeded, and now fails. Folders with a git repository are deleted completely. A captain
  process that crashes counts as a crash and not as an interruption. The checks whether a path or a variable exists on a Harbor
  always answered no. Test loggers no longer open a syslog UDP socket each, so a long test run no longer runs out of sockets.

#### Clients

- **Needs You:** a failed background task can be taken off the list for good with Dismiss, one at a time or all together; the
  task stays in Activity, and a later failure appears again. A failed usage capture also goes by itself once no captain is
  captured under its old name. The dashboard, `armada inbox` and the TUI count by the server's tiers, so the TUI no longer says
  7 approvals beside 16 decisions. A failed mission's card names its vessel and employee and opens the mission. A question or
  dispute answered elsewhere leaves its card, and the CLI says so before asking for a password. A late review answer is a
  note, not an error. A page of 25 cards no longer makes about 50 reads.
- **Needs You: dismiss failures.** A failed merge, landing, mission or deployment now has Dismiss beside Snooze, and Needs
  intervention has one Dismiss all failures button, after a confirmation. Dismiss only hides the item from your own list:
  nothing is deleted, cancelled or retried, and others still see it. It covers the failure you saw, so an item that is retried
  and fails again comes back, and an unrelated update does not bring it back. Decisions, a merge that waits for an unreachable
  remote, a held release tag and other live conditions can still only be snoozed. A failed merge entry whose mission is
  Complete, for example after a rescue landed, no longer appears in Needs You or its counts; it stays in the merge queue
  history. A dismissal goes when its merge entry, mission or deployment is deleted.
- **VS Code:** Needs You shows every tier with its count, pages each tier on its own, and reloads every 20 seconds, so an item
  that comes due by time alone shows up. Moving the black box storage ignored the target you named, moved the records into
  the database and deleted the source. Purges, fleet action runs, vessel health, import batches, battery packs and Mux
  endpoints read or sent the wrong fields. A change of `armada.language` applies at once to open views and to dashboard pages
  in editor tabs. A local Admiral is named by its address.
- **TUI:** it shows the reason the server gave for a failed call, and commands, lists and refusals say what to do next. Confirm
  footers name `y`, Needs You says how long each decision has waited, and members are no longer sent to the setup wizard.
- **Dashboard:** it offered Verify and Rollback for deployments where the server refuses them. It asks for the remote-access
  proxy session only on a page the Proxy served, so an Admiral no longer answers 404 for it. Two default workflow profiles for
  the same scope went unnoticed; the profiles page names them and lets you keep one.
- **Phone:** the web build loads again; every sheet threw on react-native-web. A sign-in no longer spins forever on
  "Signing in...": each step on the device (secure storage, the profile list, a saved-password read waiting on Face ID) has a
  deadline, and a token that cannot be stored ends with a clear message. On iOS, sign-in and sign-out are fast again: a loop in
  push-token handling made hundreds of thousands of Keychain calls and Expo token requests a minute. The voyage page names the
  employee and the captain of each mission; before, its two lines showed the ID and the vessel.
- **Harbor app:** Tab and Shift+Tab stayed inside a tab of the Status and Settings windows, so a keyboard could not reach the tabs
  again. They now return to the tab strip, and Ctrl+Tab and Ctrl+Shift+Tab change tabs. Tab moves through buttons and fields
  only; read-only values are skipped but still read with their label by a screen reader.
- **CLI:** "Not found" names the kind and the id you asked for, and `armada doctor` says why it skipped a check.
  `armada voyage list` broke voyage IDs across lines at 80 columns; each ID now stays whole.
- **Languages:** text that was English only in the dashboard, the TUI, the mobile app and VS Code is translated, and numbers
  follow the language. The dashboard no longer translates a name on its page ("Judge" read "Beurteilen" in German). A
  dashboard test now fails on any text of the dashboard or the phone that a language lacks.
- Searches with a space found nothing in the dashboard, the mobile app and VS Code.
- The .NET client's socket ignored a path in the server address, so it did not connect behind a proxy that adds one. Stopping or
  disposing it inside one of its own event handlers hung for ever.
- `benchmarks/config/gate-endpoints.example.json` matches what Armada.Gate reads.
- Built-in pipeline descriptions name their stages by duty. An upgraded server replaces a description only while it still has
  the exact text 1.x seeded, so an edited description stays.
- The demo Admiral uses the 2.0 employee names, and its documentation counts the employees it really seeds.
- The black box note author kind `AskArmada` is documented as an executive, such as the CEO.
- Runtime help and errors name `antigravity` (`agy`) among the accepted runtimes.
- Examples name the real tool `armada_submit_result` instead of `armada_status`, which does not exist.
- The end-to-end benchmark names stages by duty and runs on a fresh 2.0 Admiral as well as an upgraded one.

### Security

The details of each are in [SECURITY_REVIEW.md](docs/SECURITY_REVIEW.md).

- **No known password or token.** A new installation makes its first password. An upgrade retires the default ones and prints
  a one-time sign-in code.
- **Every caller needs a credential**, MCP on the same computer included. Tokens are stored as hashes with a copy encrypted
  under a key that is not in the database, and a session ends when you sign out or set a new password. A Harbor on the
  Admiral's own computer may still link without one, until you turn on `harbor.requireAuth`.
- **Some acts need a signed-in person** and are refused to every token: creating users and credentials, changing another
  person's password or role, granting authority, restoring a backup, choosing where a secret is sent, and approvals that were
  not lent. Creating or showing a token, and the like, also asks for your password again.
- **Commands on hosts are a person's act.** Running a command you choose (a workspace command, a check with a command of its own or
  its retry, a fleet action that runs one) and storing or changing one need a signed-in person who gave the password again. That
  covers the commands of workflow profiles, vessels, fleet actions, stdio tool servers, registry packages, merge entries, battery packs
  and the programs that mint a leased secret. Both are refused through the Proxy and for an account changed from
  outside the tenant, and on the own host of an Admiral with several tenants they are for server admins only
  (`AdmiralHostAdminOnly`). In 1.x the token of a tenant admin was enough. A stored command then runs without a question. See
  `docs/AUTHORITY.md`.
- **Rebuilding the Admiral, and naming the vessel it rebuilds from, take a signed-in person with a fresh elevation,** and a
  rebuild writes an `audit.command` event. Before, a server admin's token could rebuild from any folder.
- **The Harbor probe** (`POST /api/v1/harbors/{id}/probe`) runs only for the Harbor's owner or a server admin (403
  `HarborOwnerOnly`), as a person's act like the commands above, only `git --version`, `gh --version`, `gh auth status` or a
  runtime CLI's `--version`, with `TimeoutMs` from 1 to 60000. Before, a tenant admin could run any command on a colleague's
  Harbor with no time limit.
- **Settings a token can no longer change:** reviewers' detection rates, when the stored permissions are sent back; where the
  black box keeps and sends records, and which host variables and key files reach a login's captain; Weathertop prices and
  their address, now a person's act like changing a budget.
- **A run is refused what its employee may not do**, and what the person behind it may not do, whoever owns the mission. A run
  is not shown the tools it may never use. A run that calls a server-wide tool (`backup`, `stop_server`, `purge_blackbox`,
  `run_blackbox_gc` and the other AdminOnly tools, apart from those that store a command a host runs) is refused at once with
  `ServerAdminOnly`, which says a server administrator must do it.
- **An approval runs only the proposal its device showed.** A changed proposal is refused with `ProposalChanged` and still
  waits, on every client, the CLI and MCP.
- **A record of another tenant cannot be named** in a request. It answers the same `404` as one that does not exist. Records
  that were already linked across tenants stay linked until someone edits them.
- **Deleting a Harbor of another tenant by id** was refused but removed that Harbor's stored capabilities. It no longer does.
- **The server-wide format repair captain and black box summary endpoint serve only their own tenant's work.**
- **A created mission starts empty.** Fields that only a run writes are not taken from the request.
- **Secrets leave `settings.json`,** model endpoints and vessels, and are kept encrypted in the vault. Copies of the old file and
  the backup of the upgrade still hold them: `armada doctor` lists the ones it finds.
- **A mission's live diff is redacted.** Read before its diff was saved, `GET /api/v1/missions/{id}/diff` and
  `get_mission_diff` showed values handed to its run; they are now hidden as in the saved diff.
- **The black box redacts more:** the notes of its truncation section, longer registered secrets first, the body of a private key
  whose BEGIN line was cut off, and registered secrets and rule matches in JSON evidence. A text whose redaction rule runs out
  of time is not kept, and raw failure text that rules quote in a brief is marked as untrusted.
- **Text from outside is marked as data** before an agent reads it: issues, pull requests, logs, tool output and the answers of
  other agents. See `docs/UNTRUSTED_CONTENT.md`.
- **Requests to addresses that callers choose are checked.** Loopback, metadata and private addresses are refused unless an
  administrator allows a private network, and the check is repeated when the connection is made.
- **Traffic through the Proxy is refused more.** It cannot restart or rebuild the server, restore a backup, set a password, show
  or write a secret, or register a peer. The Admiral enforces this itself.
- **Every call from Teams is checked** before anything of it is used: signature, issuer, bot, time, service address, tenant and
  recipient, by the Admiral and also by the Proxy that relays it. Teams calls and trigger deliveries are held to 256 KiB. Chat
  credentials stay in the vault, no captain or Harbor receives one, and what a person writes whom a chat link does not let in is
  not kept.
- **The policy `Refuse` holds for Mux captains too**, whatever approval policy the captain sets.
- **On Windows the MCP listener refuses a request whose `Host` is not the one it is bound to** (403), as it already did on macOS
  and Linux. This stops a web page that points its own name at your computer.
- **A new data directory is readable by its owner only.** `armada doctor` checks an older one.
- **Harbor tokens.** Pairing a Harbor again revokes its earlier Harbor tokens once the new one is saved, including one kept in a
  settings backup, and a new token that could not be saved is revoked at once. A revoked Harbor credential ends its live link
  within 30 seconds.
- **VS Code no longer reads the Admiral's `settings.json`.**
- **Phone app:** the elevation secret and saved passwords are no longer read while no face or fingerprint is enrolled; they are
  deleted unread. They are saved only when strong biometrics are set up, and reading them shows just the phone's own Face ID,
  Touch ID or fingerprint prompt.
- **Dependencies:** YamlDotNet 18.1.2, because deeply nested YAML in a manifest could exhaust the stack (GHSA-r5w3-c3gf-w53h).
  npm: `parse5` 8.1.1 on the dashboard (GHSA-wp8c-jm64-5g84); `parse5` 8.1.1 and `plist` 5 on the phone (GHSA-rwwr-mcmf-whxp).

## v1.7.0 (2026-12-03)

### Added

- **Recovery allowance per cause.** `MaxModelTimeoutRecoveries` (default 3), `MaxProcessExitRecoveries` (3),
  `MaxAdmiralRestartRecoveries` (5) and `MaxHostLostRecoveries` (3) sit beside `MaxNoOpRedispatchAttempts`, and each
  mission counts its recoveries per cause (migration 151). `PUT /api/v1/settings` refuses an out-of-range value with
  `400`. See docs/RECOVERY.md. The counts appear in mission detail on the dashboard, in the TUI, in
  `armada mission show` and `armada mission attempts`, in `GET /api/v1/missions/{id}/attempts`, MCP
  `get_mission_attempts`, the WebSocket attempt events and black box records.
- **Stage time: first-response timeout, stage budget and overrun action.** A pipeline stage, persona, captain, model
  endpoint (first response only) or the server can set `FirstResponseTimeoutMs`, `StageBudgetMinutes` and
  `OverrunAction`; the first level that sets one wins (migration 152). The budget counts run time across relaunches on
  one captain but not waits, and a reroute or escalation for time gives the next captain the full budget. On overrun the default `RerouteThenEscalate` moves the stage to another eligible captain in the same dock,
  else escalates one tier, else holds it `Blocked` for a person; `WarnOnly` and `Fail` are the alternatives. Unset
  settings behave as 1.6.0. New events `mission.stage_over_budget`, `mission.stage_rerouted` and
  `mission.stage_escalated_for_time`, new settings `FirstResponseTimeoutsPerOverrun` and
  `FirstResponseObservationWindow`, and the observed first response per captain and endpoint
  (`GET /api/v1/captains/{id}/first-response`, `GET /api/v1/model-endpoints/{id}/first-response`, MCP
  `get_captain_first_response` and `get_model_endpoint_first_response`), shown as a p50 and p95 hint on the captain
  form. Editable in the dashboard, TUI, MCP, REST, WebSocket and with `armada pipeline stage-time`,
  `armada persona stage-time` and the `captain add|update` flags. See docs/OPERATIONS.md#stage-time.
- **Size the plan.** Before an Architect plans, a size probe measures what the request names in its dock (files and
  lines its paths, modules and symbols resolve to, new paths, repository size, recent diff sizes on the vessel; no model
  call) and classes it Small, Medium or Large. The Architect gets a *Sizing* block with the numbers and a slice cap
  (server settings `ArchitectSliceCapSmall`, `ArchitectSliceCapMedium`, `ArchitectSliceCapLarge`, defaults 1, 2 and 4;
  a pipeline's `MaxArchitectSlices` overrides it, and 0 is unlimited, the 1.6.0 behavior; migration 153). A plan over
  the cap goes back once through output repair; a second is accepted with a `voyage.plan_over_cap` event. Editable in
  the dashboard and TUI pipeline forms, MCP, REST, WebSocket and with `armada pipeline slice-cap`. See
  docs/OPERATIONS.md#sizing-the-plan.
- **Why isn't this voyage finished?** One call answers it. `GET /api/v1/voyages/{id}/blockers` (MCP
  `get_voyage_blockers`, `client.Voyages.GetBlockersAsync`, `armada voyage why <id>`) lists one blocker per unfinished
  stage with a typed reason (`WaitingForCapacity`, `WaitingOnDependency`, `HeldForReview`, `AwaitingLanding`,
  `LandingInProgress`, `LandingFailed`, `BackingOff`, `OverBudget`, `PausedForPerson`, `RecoveryPending`,
  `NoEligibleCaptain`, `Unknown`), since when, an estimate when one is computable, a sentence, and suggested actions; the
  stage holding the voyage longest comes first. Voyage get and progress enumerate take `includeBlockers`, and the
  WebSocket event `voyage.blockers_changed` announces a change. The dashboard voyage view shows the main blocker in a
  banner with action buttons (retry landing, release hold, extend budget, choose captain) and a chip on each blocked
  stage; the TUI voyage overview and the VS Code voyage tooltip show it too. A stage held over its time budget can now be
  restarted, optionally with `StageBudgetMinutes` or `RequestedCaptainId` (REST, MCP `restart_mission`, WebSocket,
  `armada mission restart --stage-budget --captain`).
- **Route by speed.** Armada records each captain's stage duration per persona (p50 and p95 over its last 50 completed
  stages, `StageDurationObservationWindow`). Among otherwise equal captains the faster one goes first; a fleet without
  statistics routes as in 1.6.0. The new strategy `Fastest` (targets, voyage assignments, stages, personas, the server)
  ranks by speed first. Strict pins and explicit captains are never overridden. A `mission.routing_speed` event says
  when speed decided ("chosen over gate-qwen: p50 1.2 min vs. 38 min for TestEngineer"), and the selection comparison
  shows each candidate's stage p50 and the loss reason `SlowerStageDuration`. The captain list shows a *slow* chip and
  the captain page the speed per persona when a captain's p50 is more than 5 times the fleet median
  (`GET /api/v1/stage-speed`, `GET /api/v1/captains/{id}/stage-speed`, MCP `get_stage_speed` and
  `get_captain_stage_speed`, `client.Captains.GetStageSpeedAsync`). See docs/CAPTAIN_ROUTING.md#speed.
- **Parallel slices.** Disjoint slices of one Architect plan run at the same time, each in its own dock: neither depends
  on the other, both name owned paths, the owned paths do not overlap and neither owns what the other reads (glob-aware,
  case-insensitive on Windows, macOS and Harbors). A slice waits with the new blockers `SliceOverlap` (naming the shared
  path) or `SliceParallelLimit`. How many run at once is the pipeline's `MaxParallelSlices`, else the server's
  (default 2; 0 is no limit, 1 runs them one at a time; migration 154). A v4 plan with more than one implementation slice
  must give each `ownedPaths`, and declared paths must stay inside the repository and outside `.armada/`. Slices that
  name no owned paths (any plan before contract version 4) now run one at a time instead of together. The
  integration slice merges in plan order, and a slice whose branch conflicts in the merge queue gets a rework round
  naming the conflicted files (`mission.landing_conflict_rework`) instead of `LandingFailed`. Editable in the dashboard
  and TUI pipeline forms, MCP, REST, WebSocket and with `armada pipeline parallel-slices`. See
  docs/PIPELINES.md#parallel-slices.
- **Stage artifacts instead of a packed prompt.** Worker, Test Engineer and Judge stages whose captain can read files
  get the prior stage, its diff, the earlier stages and the repository context as files under `.armada/` in the dock,
  named in the instructions with the diff stat, the changed files and the relevant tests, instead of pasted. Captains
  without file tools keep the packed prompt; the server setting `StageInstructionsByReference` (default `true`) turns it
  off. Every launch records its prompt size on the mission (`PromptChars`, `PromptTokens`) and in a
  `mission.prompt_sized` event with each section's size. See docs/OPERATIONS.md#stage-artifacts-instead-of-a-packed-prompt.

### Removed

- **MySQL and SQL Server.** Armada now runs on SQLite or PostgreSQL only. The two removed providers were about 64k lines,
  and every schema change had to be written, migrated and parity-tested four ways. An Admiral on MySQL or SQL Server must
  move to SQLite or PostgreSQL (export and re-import) or stay on 1.6.x; see `docs/UPGRADING.md`. The frozen 0.x scripts
  in `migrations/` are kept as history.

### Changed

- **Harbor tray menu: a Help submenu with the community Discord server.** The tray now groups its items as the other
  trays of the product family do: windows (Open Armada Harbor, Status, Logs); link control (Connect, Disconnect, and
  now Reconnect); Open Dashboard and Copy MCP URL; Settings...; a Help submenu (Armada Documentation, Changelog,
  Report an Issue..., Join the Discord Server, Open Harbor Folder, Copy Diagnostics); About Armada Harbor; and Quit
  last. The menu bar's Help menu gains Changelog and Join the Discord Server. The links live in `HarborLinks`.
- **Harbor About window: more room, and links.** The window is wider with more padding, has a row of links (GitHub,
  Changelog, Report an Issue, Join the Discord Server), and groups its details in a card with two sections, This
  Harbor and Environment (settings file and data folder; .NET and OS are left to Copy Diagnostics), with labels aligned to the top of wrapped paths.
- **Captain Usage limits table: a sortable Resets column; Interval hidden by default.** The table now has a Resets
  column showing when the soonest of each account's limit windows resets, with the exact time and window on hover.
  Sorting it uses the new `sortBy=resets` on `GET /api/v1/usage/latest`; accounts that report no reset time sort last
  in either direction. Interval is hidden by default, including for column choices saved earlier, and can be turned
  back on from the Columns menu.
- **`AdmiralService` takes its host services through the constructor (for code that embeds Armada.Core).** The 17
  public `Func<>`/`Action<>` hook properties are gone. Process tracking, landing, notifications, login verification and
  tunnel status are five small interfaces in `Armada.Core.Services.Hosting` (`IAgentProcessMonitor`, `ILandingHost`,
  `IAdmiralNotifications`, `ICaptainLoginVerifier`, `IRemoteTunnelStatusSource`), passed in one optional `AdmiralHosts`
  argument; a missing one behaves as an unset hook did. Agent launch and stop, diff capture and completion stay hooks of
  the captain and mission services, reached through the new read-only `IAdmiralService.Captains` and `Missions`.
- **Schema migrations from one source (for contributors).** A 1.7.0 migration is one `SchemaMigrationDefinition`, from
  which `SchemaSqlGenerator` writes the SQLite and PostgreSQL SQL. `Database.SchemaSource` fails if a shipped migration
  changes (SHA-256 against the v1.6.0 build) or if upgrading drops a table, column or index the v1.6.0 schema had.
- **`IGitService` is the union of four interfaces by job (for code that embeds Armada.Core).** `IDockGitOperations`,
  `ILandingGitOperations`, `IRemoteGitOperations` and `IRepositoryInspector`, at most 16 members each. Code that calls
  `IGitService` is unchanged; an implementation must now implement the 12 members that had default bodies.
- **Shorter built-in mission sections.** The rules, context conservation, merge conflict, runtime signal, model context
  update and papercut sections, the blocked line, the handoff note and the validation trailer say the same things in
  about 3,300 fewer characters, about 1,000 fewer tokens on every stage prompt. A stored built-in template that still
  holds the earlier text upgrades on startup; an edited one is kept.

### Fixed

- **A push the remote fails is retried.** `MergeAndPush` publishing made one attempt, so a push GitHub refused with a
  bare `(failed)` held the work as LandingFailed. A failed push now reads the remote target: if it already holds the
  commit the landing succeeded; if the target can still fast-forward to it the push is tried again (3 attempts, 5
  seconds apart); only a target that moved to other history fails at once.
- **`.armada/` never reaches a commit or a landing.** Everything Armada writes into a dock (handoff files, stage
  artifacts, repository context, playbooks) is git-excluded as one directory and counts as scratch, so it cannot be
  committed as work or block a landing.

- **An Admiral restart could fail work that had done nothing wrong.** Stall recoveries, process-exit requeues and
  restart relaunches shared one counter, so after a few stalls a single restart failed the stage with "Restart recovery
  limit reached after Admiral interruption". Each cause now has its own allowance; a restart spends only
  `MaxAdmiralRestartRecoveries`, and failure reasons name the cause that ran out.
- **A mission could flap between Assigned and Pending forever when its dock could not be created.** Found by running the
  battery on an Admiral with a connected Harbor: every fixture vessel's repository is a folder on the Admiral
  (`/app/data/battery/...`), the Harbor offered to clone it, every clone failed, and the mission retried every dispatch
  cycle with a blocker that said "a captain is free". Now:
  - placement skips a Harbor that would only clone a repository that is a path on the Admiral host (one with a mapped or
    discovered checkout is still used), and a Harbor refuses a path URL that does not exist on its machine (needs a new
    Harbor build);
  - a provisioning failure backs off like a failed launch (30s, 60s, 2m, 4m, then every 5 minutes) with a
    `LaunchFailing` blocker that names the cause;
  - once the same cause repeats `MaxIdenticalProvisionFailures` times (default 8; 0 retries forever) the mission fails
    as `Infra` with that reason, so its voyage ends instead of staying open.
- **A mission's heartbeat no longer counts as a change to it.** Every agent heartbeat moved the mission's
  `LastUpdateUtc`, which is also its optimistic version, so a claim or checked transition taken while the agent was
  producing output could be refused as a concurrent change. Heartbeats now move only `LastHeartbeatUtc` (and the
  voyage). Stall detection already read the heartbeat.
- **A full captain was explained as "Existing routing or safety rules exclude this captain."** The captain selection
  comparison now shows `AtCapacity` with the captain's slot counts (for example "4 of 4 mission slots in use") and an
  expected free slot estimated from the median duration of its recent stages. A captain that routing really excludes
  still shows the routing reason. Candidates gain optional `ActiveMissionCount` and `MaxConcurrency`.
- **Battery runs that started together on a new Admiral failed with "remote origin already exists".** Fixture repository
  and fixture vessel creation are serialized per pack and idempotent.
- **An Admiral restart left battery missions running for runs it had marked Failed.** At startup the open missions of
  battery voyages are now cancelled, so no stage keeps spending tokens on work nothing will grade.
- **Battery runs froze on their second task.** The overlap advisor chained a task's first stage after the previous
  task's Judge, which never leaves WorkProduced on a fixture vessel. Evaluation work is no longer chained.
- **A battery task held for review waited out its whole time limit.** A Judge's SPEC_CONFLICT sends the stage to a
  person, and an evaluation run has none. Once nothing can move without a person for two minutes, the task is graded
  as it stands.
- **A Judge's scratch file failed a correct landing.** A review stage that tried the code by hand could leave an
  untracked file in its dock, and landing verification refused to publish from a dock with uncommitted changes. Landing
  now removes untracked files a review stage (Judge, Architect, Product Manager, Recorder) left, records them in a
  `mission.review_scratch_removed` event, and verifies the commit; a changed tracked file still refuses landing.
- **A landing cut off by an Admiral restart never finished.** A MergeAndPush, LocalMerge or PullRequest mission
  whose landing was in progress when the Admiral stopped stayed WorkProduced after the restart, holding its voyage
  open; only merge-queue landings were recovered. The health loop now runs such a landing again after five minutes, up
  to `mergeQueueRequeueLimit` times (counted across restarts), and then flags it LandingFailed.
- **Two vessels on one repository could fail each other's landing.** Two causes. Landings were serialized per vessel,
  so vessels that share a clone and a target branch landed at the same moment and the second MergeAndPush was rejected
  as non-fast-forward (LandingFailed, later retried); landings now wait on a lock per host, clone and target branch,
  found by the new real-git suite `Services.SharedCloneLanding` (R17-3.6). And their docks share one clone, and landing
  fetched every branch before merging, so a vessel landing at the same moment as another failed with "cannot lock ref"
  on the other vessel's branch. Landing now fetches only its own target branch, retrying briefly. Found by the GitHub
  end-to-end matrix, where 2 of the first 8 cells failed this way. Every git command that writes the shared clone's refs
  (fetch, push, pull, prune, ref updates, branch and worktree changes) now also waits for a per-clone lock, so vessel
  health checks, the landing reconciler and post-merge pull request sync can no longer collide with a landing either;
  the reconciler and pull request sync fetch only the branch they read. A command that waits longer than
  `SharedCloneLock.WaitTimeout` (10 minutes) fails with the clone and the command it waited for.
- **One stuck battery task failed the next task on the same pack.** A graded task's stages left in Review or
  WorkProduced kept the voyage open, so it held the fixture vessel's only voyage slot and the next task waited until it
  timed out too. The runner now cancels whatever still holds the slot once a task is graded, and the startup sweep of
  orphaned battery voyages does the same.
- **A child slice that continues its parent's branch could never start under landing mode None.** Landing mode None
  keeps the parent's last stage's worktree, git lets a branch be checked out in only one worktree, and the child's
  dock provisioning failed the same way until the mission failed. The child now releases the finished parent's
  retained worktree first (its commits are on the branch the child continues). With any other landing mode, work
  that has not landed keeps its worktree as before.
- **Every Architect plan paid for an integration slice, even for a one-line change.** A plan with one slice no longer
  needs one, and fan-out drops an integration slice that follows a single slice and owns no files. Before, a task that
  fit one change ran a second Worker, Test Engineer and Judge round that changed nothing.

- **A requeued merge queue entry could fail every retry within the same second.** Integration branches are named to
  the second, and on the Admiral host cleanup removed the worktree but kept the branch, so a requeue in the same second
  reused a branch built on the old target and each push was refused until the requeue limit. Cleanup now deletes the
  branch on the Admiral as it already did on a Harbor.
- **`createdAfter` could return the boundary memory on Linux and Windows.** The API reports times in whole
  microseconds while SQLite there keeps 100ns ticks, so a memory created just after a reported time compared as later
  than itself. Memories are now stamped in whole microseconds.
- **Redirected Helm stderr carried ANSI codes under GitHub Actions.** Spectre's default enrichers switch ANSI back on
  for CI hosts, so bold and dim markup reached a redirected stderr as escape codes. When stderr is not a terminal the
  default enrichers are off.
- **Secret scanning flagged code as a hardcoded credential (#119).** The `generic-secret-assignment` rule matched any
  16 or more identifier characters after a secret-named key, so `token: mint_session_token(),`,
  `token: correlation_label,` and the C# named argument `token: cancellationToken` failed a mission's dock boundary
  check. A quoted value is flagged as before. An unquoted value is flagged only when it holds both a digit and a letter
  and is not followed by a call, member access, path, generic, index or macro. A quoted key such as JSON's
  `"password": "..."`, which the rule missed, is now flagged.

### Benchmarks and tooling

- **Doctor: Persona Routing.** Warns when a persona captain priority matches no active captain, for example a Mux
  endpoint name no Mux captain uses or a runtime with no captain. Dispatch skips such a priority without a word.
- **Gate (`src/Armada.Gate`).** A preset role can name an existing captain (`"captain": "<id or name>"`), so the gate
  measures the captains an Admiral already runs, including Claude Code on a Harbor login. `--email` with
  `--password-env` signs in when the default bearer token is off. SIGTERM cancels the run on the Admiral, and polling
  survives an Admiral restart.
- **End-to-end matrix (`benchmarks/e2e/`).** Runs staffings (which model serves each pipeline stage) against tasks on a
  temporary GitHub repository, lands every cell for real and grades it with hidden acceptance tests. Resumable, with a
  `report` command; `--defer` runs cells that queue on one slow captain last, and a stage waiting for a busy captain is
  no longer counted as held for review. The 2026-12-02 run (45 cells) is written up in
  `benchmarks/e2e/reports/20261202-armada-stability-report.md` and is the basis of the 1.7.0 work below.
  `matrix.release.json` is the release gate: 5 staffings by 5 tasks under 20-minute stage budgets, with reliability,
  prompt-size and speed sections in the report (`docs/RELEASING.md`).
- **Restart chaos (`benchmarks/chaos/run-chaos.py`).** Kills an isolated Admiral mid-landing in each landing mode, during
  first-response timeouts and while parallel slices run, restarts it on the same data and checks every stage finishes.
  A stub Claude Code (`benchmarks/stub/chaos-agent`) does real git work without a model.

---

## Unreleased

Everything below is in the `v1.6.0` and `latest` Docker Hub images (server, dashboard, proxy), rebuilt from `7adb4a6ee`
on 2026-11-30. The 1.6.0 installers on the GitHub release page were rebuilt on 2026-12-01 from the commit the `v1.6.0`
tag now points to (moved from `f541a857e`), so they have all of it. No `Armada.Helm` package has been published on nuget.org (checked on 2026-12-23), although an
earlier version of this note said a 1.6.0 package was.

### Fixed

- **A failed Ask turn said only "The captain exited with code 1 before producing a response."** The turn now carries the
  harness's own error: a Mux `error` event (for example `No endpoint named 'lab-qwen3-8-27b' was found in
  ~/.mux/endpoints.json. (endpoint_not_found)`), a Codex `error` event, or else the captain's last few readable output
  lines. The Ask page, the REST turn result and the Admiral log show it. On a Harbor, the job's exit line ("Ask turn
  exited with code 1 in 166ms: ...") and a failed command's result line (for example `mux probe` -> `failed (exit 1):
  ...`) carry the same reason. Usage probe output stays out of the Harbor log because it holds account details. A
  reason never carries terminal color or escape codes, and a job that exits after a stop request (Stop in Ask, or the
  turn's time limit) reads "(stopped)" instead of its last output line. The Harbor part needs a new Harbor build.
- **Harbor looked as though it had not started.** Started while the Mac was locked with its display asleep (the login
  item, or a restart), Harbor's window and menu-bar icon could not start (Avalonia render timer error -6661), so it ran
  headless: linked and running work, with nothing to click, until someone restarted it. It now checks for a display
  every 30 seconds and, once one has been active for two checks and no job is running, restarts itself with its window
  and menu-bar icon. Opening Harbor again while it runs (Finder, Spotlight, `open -a`, or its Dock icon) now shows its
  window; before, a Harbor started minimized or with its window closed did nothing. Needs a new Harbor build.
- **"Sign-in expires soon" on every renewed Claude Code login, with nothing to do about it.** After each usage pass (every
  15 minutes for a login with a bound captain) the host reported the access token's expiry, a few hours away, as the
  login's expiry, so every renewed Claude login sat inside the 7-day warning. The usage probe and idle renewal now
  report when the sign-in itself ends (the refresh chain, `refreshTokenExpiresAt`, which Claude Code reports as
  `loginExpiresAt` and renewal does not move), and a signed-in check now replaces a stored expiry even when it reports
  none, so Verify clears the stale value. When a sign-in really does end soon, the dashboard Logins list offers "Sign in
  again" on the row, the login page on the dashboard and mobile opens the sign-in command, and the TUI login page gives
  the next step, each saying that renewal cannot extend it. Tests: Services.ClaudeLoginRenewer
  `report_carries_sign_in_end_not_token_expiry`, Services.RuntimeLoginService `signed_in_check_replaces_stale_expiry`,
  Tui.RuntimeLogins `expiring_sign_in_next_step`, and the dashboard and mobile login page tests.

### Dashboard

- **Missions and Voyages tables show when.** Missions gains Created, Started and Completed columns and Voyages gains
  Created and Completed, each sortable, with the exact time on hover and - until a mission starts or finishes. Last
  Updated is in each table's column chooser, hidden by default.
- **Captain Usage names accounts and captains** (`cdbc43ad0`). The Limit utilization legend used to read
  "anthropic #1, #2, #3", and the Account filter listed pseudonymous keys. Each usage series now carries the runtime
  login of the account's latest observation (`LoginId`, plus `LoginName` and `AccountEmail` from the API, masked per
  `RuntimeLogins.IdentityDisplay`), and the chart names each series by that login. One "Captain or account" picker
  replaces the Provider, Account and Host dropdowns, shaped like Token Usage's "Captain or model": captains by name,
  and accounts by login email or "Host default login (<runtime>) on <host>". Picking a captain filters both panels
  and the Account Limits table by `captainId`. Strings in all eight locales. This landed after the `v1.6.0` tag, so
  the 1.6.0 installers and release page do not have it, but the `v1.6.0` and `latest` Docker Hub images (server and
  dashboard) were built after it and do.

---

## v1.6.0 (2026-11-28)

This release lets one Armada run several vendor accounts per harness. Three Claude subscriptions on one machine used to
be three Claude Code captains that all ran as whichever account the host was signed into, and a five-hour limit on one
blocked the other two. A runtime login now names one account for one harness on one host, each captain can be bound
to one, and dispatch can ask for any captain of a runtime or for the login with the most remaining allowance. The work
is tracked item by item in `archive/MULTIPLE_HARNESS_LOGINS_PLAN.md` (the `ML-` ids below). A captain with no login, a dispatch
with no target and a persona with no new matchers behave exactly as in 1.5.0. Setup is in
[RUNTIME_LOGINS.md](docs/RUNTIME_LOGINS.md); targets and precedence are in
[CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md).

### Breaking changes

- **.NET 8 is no longer supported.** .NET 8 support ended on 2026-11-10, so Armada 1.6.0 drops the `net8.0` target
  everywhere: the Admiral (`Armada.Server`), the Helm CLI tool (`Armada.Helm`), Harbor, the TUI and the SDK package
  (`Armada.Client`) target `net10.0` only. Install the .NET 10 SDK to build from source and the .NET 10 runtime to run
  the tools; applications that consume `Armada.Client` on `net8.0` must move to `net10.0`. The install, update,
  publish and run scripts on every OS still accept a framework argument (`net10.0`, `-f`, `--framework` or
  `ARMADA_TARGET_FRAMEWORK`), but `net10.0` is the only accepted value: `net8.0` stops the script with an error that
  says .NET 8 is no longer supported. CI (`ci.yml`, `full.yml`, `db-parity.yml`, `install-verify.yml`,
  `security.yml`) installs and tests .NET 10 only. Armada still analyzes and works on user repositories that target
  `net8.0`.

### Runtime logins

- **`RuntimeLogin` (`rlg_` ids) is one vendor account on one host.** A login has a name (unique per tenant, host and
  runtime), a runtime, a host (the Admiral or a Harbor), a mode (`HostDefault` for the CLI's default location,
  `ConfigDirectory` for a subscription sign-in in its own directory, `ApiKey`), a config directory written in the
  host's own form, an optional `MaxConcurrentMissions` (1 to 64) shared by every captain on it, and what Armada last
  observed: account email, organization, plan, status (`Unverified`, `SignedIn`, `SignedOut`, `Expired`,
  `Unreachable`, `Error`), expiry and last renewal. Logins exist for Claude Code, Codex, Gemini, Antigravity, Cursor,
  OpenCode, pi and Mux; `ApiEndpoint` accounts stay on model endpoints (ML-1.1, ML-1.3).
- **Captains have a `LoginId`.** The login's runtime and host must match the captain's, or the request is refused with
  `RuntimeLoginMismatch` on every surface. Several captains may share one login and then share its quota. A login with
  bound captains cannot be deleted unless the request names a replacement or unbinds them (`409`); deleting a Harbor
  marks its logins `Unreachable` instead of deleting them (ML-1.2, ML-1.6).
- **Every launch runs as the captain's login.** One planner holds each harness's contract: Claude Code
  `CLAUDE_CONFIG_DIR`, `CLAUDE_SECURESTORAGE_CONFIG_DIR` and `ANTHROPIC_CONFIG_DIR`; Codex `CODEX_HOME` with
  `-c cli_auth_credentials_store="file"`; Gemini `GEMINI_CLI_HOME` with the file store forced and the shared keychain
  switch removed; Antigravity `--gemini_dir` with the file token store; Cursor `HOME`; OpenCode the `XDG_*` directories
  with `--standalone`; pi `PI_CODING_AGENT_DIR`; Mux `MUX_CONFIG_DIR`. Missions, chat, planning, refinement, prompt
  runs, vessel context and model probes all bind the login, and a source guard fails the tests if a new launch site
  skips it. A missing login directory fails the launch as `RuntimeLoginUnavailable`; Armada never falls back to the
  host default account (ML-2.1 to ML-2.5).
- **Bound captains get a clean environment.** Inherited credential and selector variables (`ANTHROPIC_*`,
  `CLAUDE_CODE_OAUTH_TOKEN*`, `OPENAI_API_KEY`, `CODEX_*`, `GEMINI_*`, `GOOGLE_*`, `AGY_*`, `ANTIGRAVITY_*`,
  `MUX_CONFIG_DIR` and others, configurable) are removed before the login's own are set, and captain arguments that
  would replace the login directory or credential store are refused (ML-2.14).
- **API-key logins.** The key is accepted once, on create or `PUT /api/v1/runtime-logins/{id}/api-key`, written on the
  login's host into an owner-only `armada-api-key` file (and for Codex an API-key `auth.json`), and passed to the child
  only in the harness's key variable. The Admiral keeps `HasApiKey` and a four-character preview; the key never
  appears in arguments, logs, events, request history or the black box. A new key applies at the next launch, and
  changing it is refused while a mission runs on the login (ML-2.17 to ML-2.19).
- **macOS Claude Code Keychain bridge.** Claude Code keeps a relocated login in a Keychain item named after a hash of
  the directory. At launch and exit Armada keeps that item and the login's `.credentials.json` in step by expiry,
  under a per-login lock, and passes secrets to `security` on stdin only. Deleting a login removes its scoped item and
  leaves the default login alone (ML-2.16).
- **One platform layer per OS.** `~`, `$HOME` and `%USERPROFILE%` are expanded on the login's host, comparisons follow
  the host's case rules, Windows long paths work, UNC paths and links are rejected, and new directories are `0700`
  (macOS and Linux) or carry a current-user-only ACL (Windows). A directory other users can read is a warning on the
  login, not a silent fix (ML-2.11 to ML-2.13).
- **Verify, discover, sign in, adopt and import.** Verification runs the harness's own status check on the login's host
  (`claude auth status`, `codex login status`, the Gemini account file, `agy models`, `cursor-agent status`, Mux's
  endpoints file) and never reads a token; API-key logins verify without spending a request. Discovery lists each
  installed harness's host default and untracked directories under `RuntimeLogins.ManagedRoot`. Sign-in guidance
  returns the exact command for sh, PowerShell and cmd, quoted for paths with spaces and non-ASCII characters, with
  notes per harness (`--email` as a browser hint for Claude, `--device-auth` over SSH for Codex, the pasted code for
  Antigravity); Armada runs none of it. Import copies only the authentication artifact into the login and never moves
  or edits the original. Verify warns when the account differs from an email-shaped login name, and when two logins on
  one host are the same account ("quotas are shared") (ML-3.1 to ML-3.13).
- **Scheduled verification.** Every active login is verified after an Admiral start and then every
  `RuntimeLogins.VerifyIntervalMinutes`. A login that turns `SignedOut` or `Expired` quarantines its idle captains
  until it verifies again and writes `runtime_login.signed_out` to the event log; a sign-in close to expiry writes
  `runtime_login.expiring` (ML-3.3).
- **Launch records name the login.** A bound captain's launch record and black box entry carry the login id, its
  account as observed at launch (masked per `IdentityDisplay`) and the harness version (ML-2.8).
- **Per-login concurrency.** Admission counts active missions across every captain on a login and holds new work with
  the blocker `LoginConcurrencyLimit` when `MaxConcurrentMissions` is reached (ML-2.9).
- **The login limit is re-checked when the captain is claimed.** The claim transaction that assigns a mission to a
  captain locks a capped login's row and counts the missions across its captains again, so two dispatches that passed
  admission on the same counts cannot exceed `MaxConcurrentMissions`. The refused mission stays `Pending` with the
  `LoginConcurrencyLimit` blocker naming the missions that hold the login's slots (ML-2.9 follow-up).
- **Split mode.** A 1.6.0 Harbor advertises `runtime-logins`, resolves and validates login directories locally, and
  answers additive probe, discover, sign-in, import, set-secret and cleanup messages (the protocol stays 1.0). The
  Admiral never sends a bound captain to a Harbor without the capability, and an offline Harbor's logins are
  unavailable rather than replaced by another account (ML-2.7, ML-3.2).
- **Terminal and desktop.** `armada runtime-login` (list with usage, show, add, update, remove, verify, sign-in,
  open-terminal, discover, adopt, import, set-key, drain) and `armada pipeline stage-target` for a stage's captain
  target; the TUI Logins tab and login page (discover and adopt, open sign-in terminal), the target selector on
  Dispatch, Create Voyage, Ask and Planning, and a Runtime Logins section in Server settings; the Harbor app's Logins
  tab; and the VS Code Logins tab, commands and live dispatch preview. Login status reads the same everywhere: Signed
  in, Not verified, Signed out, Expired, Host unreachable, Check failed (ML-8, ML-10, UX pass 1).
- **Terminal and desktop polish (UX pass 2).** The TUI mission page's Captain Selection tab comes right after
  Description, so it shows in the tab strip at 120x40 (UX2-T16). An inactive login reads "Signed out, inactive" (its
  sign-in status and the Inactive word) in the Logins grid when the Status column has room and on its page, and
  "Inactive" when the column is narrow (UX2-T23). A login page with nothing to show says the dashboard's "No usage yet"
  or "API key: no plan limits"; the grid keeps "-" (UX2-T24). The Target hint of the captain target selector and the
  captain form's Credential Harbor hint wrap instead of ending in "..." at 80 columns (UX2-T22). `armada persona
  priorities`, `persona ladder` and `persona show` print the login's account, dim, after each copyable `login=rlg_...`
  spec (UX2-T21). The VS Code README says that by default the Logins view and login and mission pages are the
  dashboard's pages inside VS Code, and that `armada.pages.openRecords: "details"` shows the extension's native pages
  (UX2-T71); those native pages translate their generic field labels, form titles ("New Runtime Login"), Open in
  Browser and Yes/No in every locale (UX2-T72).
- **Login directories stay in the data directory and appear only when a sign-in runs.** With the default
  `RuntimeLogins.ManagedRoot`, an Admiral assigns new login directories under its data directory
  (`<DataDirectory>/logins`, so `ARMADA_DATA_DIR` moves them; `~/.armada/logins` otherwise) and a Harbor under
  `ARMADA_HARBOR_HOME` when that is set. Adding a login or showing its sign-in commands no longer creates
  `~/.armada/logins/<id>`: the sign-in command creates the directory owner-only when it runs, and the terminal opener
  creates it before it starts (UX2-T20).
- **`armada runtime-login` scripts cleanly (UT-13).** `remove` without a terminal and without `--yes` removes
  nothing, says to pass `--yes` (`-y`) and exits 1, instead of failing at the prompt with exit 255. Every subcommand
  exits 0 when done, 1 when it did not act (a bad option, a login not found, a declined confirmation or a request the
  Admiral refused, whose message and code go to standard error), 2 when the Admiral cannot be reached or rejects the
  credential, and 3 when `verify` finds the login not signed in (it was 2, the same as an unreachable Admiral). The codes
  are in [RUNTIME_LOGINS.md](docs/RUNTIME_LOGINS.md#scripting-the-cli).
- **The three-account walkthrough runs as written (UT-07).** Step 4 of "Three Claude accounts on one machine" in
  RUNTIME_LOGINS.md now creates each captain with its login (`POST /api/v1/captains` with `Name`, `Runtime` and
  `LoginId`, or `armada captain add <name> --runtime claude --login <login>`) before showing how to bind an existing one.
- **Captain and login mismatch carries its code on every REST route (UT-09).** `POST` and `PUT /api/v1/captains`
  with a `LoginId` of another runtime or host answer `400` with `Data.Code` `RuntimeLoginMismatch`, `LoginId` and
  `Reason`, the same shape as the login routes, instead of a message alone.
- **Creating a login requires `Runtime` (UT-14).** `POST /api/v1/runtime-logins` and MCP `create_runtime_login`
  without a runtime answer `400` ("Runtime is required") instead of silently making a Claude Code login. Every
  first-party client (dashboard, mobile, VS Code, Helm, TUI, SDK, Postman) already sends it.
- **API-key logins can be created in one step on every surface (UT-02).** Creating an `ApiKey` login with a key and
  no `ConfigDirectory` (REST, MCP, `armada runtime-login add --api-key-stdin`, the dashboard Add login wizard, the TUI),
  or setting the key later with `PUT .../api-key` (also the mobile key sheet), now asks the login's host for its managed
  directory `<ManagedRoot>/<login id>` and writes the key there owner-only, instead of answering 400 "has no config
  directory on its host". The key still goes only to the login's host; the Admiral keeps the preview.
- **Login directories that can never work are refused when they are set (UT-08).** On create and update, a
  `ConfigDirectory` for a login on the Admiral host is checked on that host: a relative path, or a missing directory
  outside the host user's home and `ManagedRoot`, is `400` naming the problem (field `ConfigDirectory`) instead of
  failing later at sign-in and verify. Nothing is created by the check. A Harbor login's directory is still checked on
  the Harbor when it is used.
- **A failed launch on a signed-out login re-routes the mission instead of halting the voyage.** A login that signed
  out between scheduled checks (60 minutes by default) kept receiving missions: each failed with "Please run /login",
  was resumed on the same captain, failed again, and halted the voyage, which cancelled its queued missions. Now an
  authentication failure or unclassified exit of a captain bound to a login verifies that login at once; when it is
  `SignedOut` or `Expired` its captains are quarantined, the signed-out event and notification go out, and the mission
  returns to `Pending` to be routed under its target (another login for a runtime target, a `LoginSignedOut` wait for
  a strict login target). The voyage keeps running. Re-routes count against `MaxNoOpRedispatchAttempts` (UT-01).
- **A check that finds a login signed out records when it ran.** `LastVerifiedUtc` is now the time of the last check
  that answered (`SignedIn`, `SignedOut` or `Expired`), so surfaces no longer show "never checked" or an older
  sign-in's time after a verify finds the login signed out; `Unreachable` and `Error` leave it. A `SignedOut` result
  also clears the stale sign-in expiry (UT-10).

### Antigravity runtime

- **`AgentRuntimeEnum.Antigravity` drives the `agy` CLI** in print mode with `stream-json` output, its model and effort
  flags, `--dangerously-skip-permissions` for autonomous levels, and MCP configuration in the profile directory. Final
  messages and quota, auth and model errors are read from structured output or whole lines only. `--runtime agy` (or
  `antigravity`) works wherever a runtime is accepted, and `armada mcp install` configures `agy` when it is on `PATH`
  (ML-2.20, ML-2.23, ML-2.24, ML-2.26).
- **Google-account and API-key logins.** Google-account logins set `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true` (needed on
  1.5.18) and `SSH_CONNECTION` (for 1.5.7) so the token stays in the profile instead of the shared OS keyring, and turn
  the updater off. API-key logins pass `GEMINI_API_KEY` with the `gemini` model provider (ML-2.22).
- **Version handling checks capabilities, not exact versions.** Before a Google-account session Armada runs a free
  isolation probe, cached per executable and version, and refuses a launch only when a required capability is missing
  or the version is below `RuntimeLogins.AntigravityMinimumVersion` (default 1.5.7). A version outside
  `AntigravityKnownGoodVersions` (default 1.5.7 and 1.5.18) launches with a one-time "not yet verified with Armada"
  warning (ML-2.21).
- **No plan windows.** `agy` exposes no quota command, so Antigravity logins report token totals only.

### Usage and selection per login

- **Usage is captured per login.** The usage probe runs with the login's environment: Claude reads the fresher of the
  scoped Keychain item and the login's `.credentials.json`; Codex starts `codex app-server` from the login directory
  with the file store and falls back to the login's session logs; Gemini reads the login's files. Three logins produce
  three account keys, captured once per login however many captains share it. Captains with no login keep their 1.5.0
  account keys, so their history stays joined (ML-4.1 to ML-4.3).
- **Usage stays with the login it was captured under.** Each usage snapshot records the login it was captured under
  (`usage_snapshots.login_id`, migration 150; `LoginId` on usage views). A login's usage summary, its `/usage` read
  and lowest-usage ranking read only those snapshots, so a captain bound to a new login no longer shows, or ranks by,
  the previous account's windows, and a never-verified login shows unknown usage (UX2-T19).
  The dashboard and TUI Account Limits views group by that login, and the dashboard and mobile Captains tab usage
  chip leaves out snapshots captured under a captain's previous login.
- **Harbor activity log: usage checks fold into the heartbeat line.** In the summary view, successful usage checks no
  longer print a request and a result line each; the heartbeat line counts them by runtime ("Heartbeat (3 since
  05:39), 3 usage checks (Codex 2, ClaudeCode 1)"). A failed check keeps its own line. The detail view lists every
  check.
- **Translations.** Every locale names the strategies Lowest usage and Drain one login first the same way in the
  server settings panel as elsewhere; German login strings say "Runtime-Anmeldung" and address the reader as "Sie";
  Spanish says "runtime" instead of "Entorno".
- **A limit cools down only its login.** A usage limit on a bound captain records the cooldown under that login's
  account and holds the login's idle captains with the same reset time; the other logins keep working (ML-4.4).
- **Idle Claude sign-ins are renewed.** Claude access tokens last about eight hours. Within
  `RuntimeLogins.RenewalLeadMinutes` of expiry, or after a `401` on a usage check, an idle login is renewed on its host
  under an exclusive lease, never while a mission runs on it, writing the file and then the Keychain item.
  `invalid_grant` moves the login to `SignedOut`. Every subscription login's usage is refreshed at least every
  `RuntimeLogins.UsageRefreshMinutes`, whether or not it has missions. The outcome is on the login, in
  `armada_runtime_login_renewals_total`, and in a `login.renewal_failed` event after two failures in a row (ML-4.7 to
  ML-4.9).
- **Captain targets.** A mission, a voyage assignment, a persona priority or a pipeline stage can ask for one captain
  (`Kind=Captain`), any captain on a login (`Login`), or any captain of a runtime, optionally one model (`Runtime`),
  with a strategy and `Strict` (wait for a match instead of falling back). `RequestedCaptainId` and `Tier` keep working
  as before; when both they and a target are sent, the target wins. One resolver applies the precedence: mission
  target, voyage assignment, stage target, persona priorities, persona default captain, general buckets (ML-5.1 to
  ML-5.6).
- **Lowest usage is measured per login.** `MostRemainingAllowance` ranks candidates by their login's binding window
  (the highest percent used across five-hour, weekly and model windows), counts captains that share a login once,
  breaks ties by active missions and then outcome score, and places logins with unknown usage last. API-key logins
  rank after subscription logins with known headroom, or by token spend over the last five hours when the target names
  only API-key logins. `MostUsedAllowance` (drain one login first) works the same way. An explicit strategy now ranks
  in `Observe` mode too; reserve and cooldown gates still apply only in `Enforce` (ML-5.7).
- **Personas gain captain and login matchers and a `SelectionStrategy`,** on priorities and escalation rungs alike
  (ML-5.4).
- **Decisions explain the target.** Each captain selection decision records the target, the strategy and where each
  came from (mission, voyage, stage, persona or server), the chosen login with its band and remaining percent, and why
  each rejected login lost. New eligibility reasons: `LoginMismatch`, `LoginSignedOut`, `LoginConcurrencyLimit` and
  `LoginCooldown`. Escalation and Judge rules still apply on top of a target, and escalations record the login they
  came from (ML-5.8, ML-5.10).
- **Lowest usage works with usage capture off.** With `UsageCapture.Enabled` false every candidate used to be
  `UsageIdentityUnknown`, so lowest usage silently picked by tie break (an 80%-used login over a 38%-used one). Bound
  captains now rank by their login refresh readings, which keep running with the switch off; a captain with no login
  is `Unknown` with the new operator-actionable reason `UsageCaptureDisabled` ("Usage capture is off ..."), shown in
  decisions, previews, the dashboard and the TUI (UT-04).

### API, SDK and telemetry

- **REST.** New `/api/v1/runtime-logins` routes: list and enumerate, create, get, update, delete, verify, sign-in,
  usage, captains, discover, adopt, import, api-key and drain. `POST /api/v1/captain-selection/preview` shows who would
  run a target now and the runner-up, without a mission. Captains carry `LoginId` and a `Login` summary and enumerate
  takes `loginId`; mission, voyage and dispatch requests take `CaptainTarget` and the extended assignments; persona and
  pipeline requests take the new matcher, strategy and stage target fields (ML-6.1, ML-6.2).
- **MCP.** New tools `get_runtime_login`, `create_runtime_login`, `update_runtime_login`, `delete_runtime_login`,
  `verify_runtime_login`, `get_runtime_login_sign_in`, `discover_runtime_logins` and `preview_captain_selection`, and
  `runtime_logins` in `enumerate`. `dispatch` and `create_mission` take `captainTarget`; `dispatch` assignments now
  carry `strictCaptain`, `loginId`, `runtime`, `model` and `strategy`; captain, persona and pipeline tools take the new
  fields (ML-6.3).
- **WebSocket.** `login.changed` and `login.renewal_failed` events with the same visibility as captains, `loginId` on
  `captain.changed`, and login commands (ML-6.4).
- **Settings.** One `RuntimeLogins` tree in `settings.json` and the settings API, with its `Launch` subtree and the
  Antigravity values; defaults and ranges are in [OPERATIONS.md](docs/OPERATIONS.md#runtime-logins) (ML-6.5).
- **Health and doctor.** `/api/v1/status/health` reports signed-out, expired, expiring and unreachable logins as a
  warning, never a failure. `armada doctor` lists logins per host and harness and fails for captains on signed-out
  logins (ML-6.7, ML-3.7).
- **Telemetry.** `armada_runtime_logins`, `armada_runtime_login_verifications_total`, `armada_login_cooldowns_total`
  and `armada_runtime_login_renewals_total`; selection decisions gain `target_kind` and `strategy` labels; a Grafana
  "Armada Runtime Logins" dashboard. No label carries an account email (ML-6.6).
- **SDK.** `client.RuntimeLogins`, `client.CaptainSelection.PreviewAsync`, `CaptainTarget` on dispatch and voyage
  requests, and `RequestedCaptainId` and `Tier` on `DispatchRequest`, which 1.5.0 lacked. Nothing is removed; see
  `docs/SDK_MIGRATION_1.6.md` (ML-7.1 to ML-7.3).
- **UX pass 2 backend.** The runtime login list, enumerate and MCP `enumerate` (new `sortBy` argument) sort by
  `LoginExpiresUtc` and by `Usage` (the binding window's percent used), both directions, unknown values last and pages
  stable (UX1-23). `POST /api/v1/captain-selection/persona-priorities/preview` (MCP `preview_persona_priorities`, SDK
  `client.CaptainSelection.PreviewPersonaPrioritiesAsync`) returns, per persona priority row of a saved or unsaved
  list, `MatchCount`, `EligibleCount` and `FreeCount` from the router's own rules (UX1-24, UX1-M17). Every runtime login
  response carries `HostName` (the Harbor name, or `Admiral`) (UX1-T24), and the write-only `apiKey` property is left
  out of responses instead of written as null (UX1-T25). Sign-in guidance adds `NoteDetails`, each note with a stable
  key, an English template that the i18n catalog translates in every locale, and its parameters (UX1-27). The
  strategies read Lowest usage (`MostRemainingAllowance`) and Drain one login first (`MostUsedAllowance`) on every
  surface, including the shared English catalog and the strict-target reason text; the enum names are unchanged.
- **Runtime login summary.** `GET /api/v1/runtime-logins/summary` (MCP `get_runtime_logins_summary`, SDK
  `client.RuntimeLogins.GetSummaryAsync`) aggregates every matching login in one small read: `Total`, `Active`,
  `SignedIn`, counts by status, runtime and host, the logins that need attention most urgent first (at most 25 named,
  `AttentionCount` counts them all) and the active login closest to its weekly and to its 5-hour limit. It takes the
  list's filters and stays tenant scoped. The dashboard's Logins summary strip and the mobile Logins summary now use it
  instead of reading every login in pages of 1000 (UX2-21).
- **UX pass 2 polish.** The Captains tab usage chip says "% left" like the Logins tab (UX2-26); the Drain confirm
  button uses the danger tone (UX2-20); the bind button and the bind and delete messages say "Bind 1 captain" and
  "3 captains" instead of "captain(s)" (UX2-23); and a login save, drain, delete, verify or discovery failure without
  a server reason says what to do next (the status and the Admiral log, or the connection) instead of "Save failed."
  (UX2-18). Dashboard and mobile.
- **UX pass 3 fixes.** The Logins tab has a Sort picker on phones, where the cards hide the sortable headers (UX3-5); a
  failed drain says "Drain failed." (UX3-2); Bind captains names the Harbor a captain launches on instead of its id
  (UX3-3); persona "Matches now" says "1 captain" (UX3-6); and a persona priority preview without rows no longer
  blanks the persona page (UX3-4). Dashboard and mobile. Record: `docs/runtime-logins/UX_PASS_3_CONFIRMATION.md`.
- **Postman.** A "Runtime Logins" folder with example accounts, plus "Dispatch to lowest usage Claude Code" and "Any
  Codex" examples (ML-7.4).
- **Demo and performance seeds.** The demo Admiral seeds three Claude Code logins, two Codex logins (one on an API
  key), two Antigravity accounts and a signed-out Gemini login on an offline Demo workstation Harbor, with bound
  captains, usage per login, a persona with login priorities, a pipeline whose Judge stage targets the lowest-usage
  Codex login, and selection history for every strategy (`docs/DEMO_ADMIRAL.md`). `Armada.PerfSeed --logins` binds the
  captains to logins at scale, and the baseline script measures the login routes (`docs/PERFORMANCE.md`) (ML-11.1, ML-11.2).

### Usage cost (Weathertop)

- **API-equivalent cost of token usage.** With the new `Weathertop` setting on (the default, against the public
  `https://weathertop.info`; set `Weathertop.Enabled` false for an Admiral that must make no outbound request), the Admiral
  downloads AI provider rate cards from [Weathertop](https://weathertop.info) (GET requests only; usage is never sent)
  and prices every token-usage record locally, in decimal, at the rate in effect on its day. `Weathertop.Enabled`,
  `BaseUrl` (default `https://weathertop.info`), `RefreshIntervalMinutes` (60, 5..10080) and `RequestTimeoutSeconds`
  (15, 1..120) apply live: enabling fetches, disabling clears the cache, a new URL refetches. A failed refresh keeps the
  last good rates. Model ids are matched exactly, then normalized (date suffix, `[1m]`, provider prefix), then by Claude
  alias, then by a safe prefix; anything else stays unpriced and is never counted as zero (`docs/USAGE_COST.md`).
- **Cost fields on the usage reads.** `GET /api/v1/token-usage/summary` (and `token_usage_summary`), each bucket and
  model breakdown, `GET /api/v1/usage/series` (series and points) and `GET /api/v1/usage/missions` rows carry
  `EstimatedCost` and `Cost` (`UsageCost`: displayed USD amount with basis Reported, Estimated or Mixed, coverage and a
  `Partial` flag); the summary adds `CostByProvider`, and every priced response adds `Pricing` (source, URL, state,
  refresh time). A harness-reported USD cost wins for display and `ReportedCost` is never overwritten. Models are priced
  before they are folded into `(other)`. While the setting is off the fields are null and nothing else changes.
- **Status route, MCP tool and SDK.** `GET /api/v1/usage/pricing`, `POST /api/v1/usage/pricing/refresh` (administrators;
  the dashboard's Test connection), the `get_usage_pricing_status` MCP tool, and `ArmadaClient.Usage.GetPricingStatusAsync`
  / `RefreshPricingAsync`.
- **Dashboard.** Activity, Token Usage shows an API-equivalent cost tile, cost by provider and by model, a partial note
  and the Weathertop attribution; the Captain Usage mission drilldown shows the displayed cost per mission; Server
  settings has a Usage Cost (Weathertop) section with a status readout. Translated in every locale.
- **TUI, mobile and VS Code.** The TUI (`armada tui`) Token Usage screen shows the API-equivalent cost card, cost by
  provider and by model, the partial note and the Weathertop attribution, and its Server settings screen has the Usage
  Cost (Weathertop) section with status and Test connection; the SDK's `SettingsData` carries `Weathertop`. The mobile
  app shows the same on Token Usage and in Server settings. The VS Code extension renders the dashboard's cost views in
  its embedded pages, and its native Activity Charts and Token Usage pages show the cost, with Usage Cost (Weathertop),
  Weathertop status and Test connection actions on its Server Settings page. While pricing is off each client shows
  only a one-line hint for administrators.
- **Docker.** `docker/armada/compose.yaml` and `compose.split.yaml` gain an opt-in `weathertop` compose profile for a
  local Weathertop; the bundled `armada.json` files carry the `weathertop` block, disabled (`docs/DOCKER.md`).

### Upgrade notes and behavior changes

- **A captain takes its Harbor login's host.** Creating a captain with a login that lives on a Harbor (or binding one
  to a captain on the Admiral host) used to fail with `RuntimeLoginMismatch` because a captain with no launch Harbor
  launches on the Admiral host. A captain that is not pinned to a Harbor now moves to its login's Harbor
  (`UsageCaptureHarborId`); a captain pinned to another Harbor is still refused. The dashboard's Login picker shows logins
  on other hosts disabled, with their host, instead of hiding them.
- **Harbor activity log names logins.** Runtime login requests carry the login's name and (masked per
  `RuntimeLogins.IdentityDisplay`) account email, so the Harbor logs `RuntimeLoginProbe for Personal
  (personal@example.com) [rlg_...] done` instead of the id alone.

- **Migrations 144 to 150** add the login table and `captains.login_id` (144), fold Mux config directories into
  logins (145), store mission targets and explained decisions as typed columns (146), add persona login matchers and
  strategy (147) and pipeline stage targets (148), and move voyage assignments into `voyage_captain_assignments` with a
  backfill from `CaptainOverridesJson` (149), and record the login each usage snapshot was captured under (150). Routing reads the new rows first and new voyages write only the rows. The
  JSON column is deprecated (D-029, below). See
  [UPGRADING.md](docs/UPGRADING.md#changes-to-act-on-when-coming-to-160).
- **Usage quota holds are applied.** `ApplyUsageQuotaAsync` had no live caller in 1.5.0. An account observed at 100%
  of a window now holds its idle captains until the window resets; working captains are not interrupted (ML-4.4).
- **Launch isolation no longer moves credential locations.** `IsolateCaptainLaunch` isolates only MCP configuration:
  Codex gets `-c` overrides, Gemini a scoped system settings file, and Cursor a git-excluded project
  `.cursor/mcp.json` in the dock, removed or restored on exit. In 1.5.0 it pointed `CODEX_HOME`, and `HOME` for Gemini
  and Cursor, at an empty directory, which hid the sign-in (ML-2.4, ML-2.13).
- **Windows CLI resolution.** Harness CLIs are found through the process, user and machine `PATH` and the npm global
  folder. An npm `.cmd` shim runs as `node` plus its entry script, so arguments never pass through `cmd.exe`, and other
  batch files are refused (ML-2.15).
- **Update Harbors with the Admiral.** A 1.5.0 Harbor keeps running unbound captains but cannot host logins. A 1.6.0
  Harbor behind a 1.5.0 Admiral runs every launch on its default sign-in.
- **Surfaces.** Logins are managed on every surface (dashboard, mobile, TUI, Helm, Harbor, VS Code) as well as REST,
  MCP and WebSocket.
- **Login directory and key rules (security review).** A missing login directory is created only under the host user's
  home or `RuntimeLogins.ManagedRoot`; a directory elsewhere must already exist. On the Admiral host a login directory
  may not be, contain or sit inside another tenant's login directory, and discovery no longer offers another tenant's
  tracked directories. An API-key login that changes mode, moves its directory or host, or is deleted has its key file
  (and Codex's API-key `auth.json`) removed from the host. Shown cmd sign-in commands escape characters a quote in a
  login name would otherwise expose, and a symlinked Claude `.credentials.json` is not read (ML-13.7).
- **A rescue keeps its original's target and voyage (UT-03).** An autonomous rescue copies the failed mission's
  `CaptainTarget` (strict included) and `VoyageId`, so strict work waits for a matching captain instead of running on
  another runtime, and a second rescue does not escalate outside a strict target. A rescue in a voyage that has
  already settled runs there without re-opening it and holds no voyage slot, so an unlanded rescue no longer blocks
  the vessel's other work with `VesselVoyageLimit`.
- **Parallel `MergeAndPush` landings no longer reject each other (UT-06).** On a vessel with no working directory,
  `MergeAndPush` pushed the mission's commit without first integrating the current target, so when several missions
  of one voyage finished together every landing after the first failed with a non-fast-forward push. Landing now
  integrates the current target (under the vessel's landing lock) in every mode that publishes.
- **A partial vessel update answers 400, not 500 (UT-15).** `PUT /api/v1/vessels/{id}` and WebSocket `update_vessel`
  replace the whole vessel; a body without `Name` or `RepoUrl` (or with `DefaultBranch` null), such as
  `{"MaxParallelVoyages":10}` sent after `EditVessel` blocker advice, used to fail with a raw database constraint
  error. It is now refused with `400` (`InvalidArgument` on WebSocket) naming the missing fields and the
  read-modify-write to use, before any provider is touched. `REST_API.md` and `WEBSOCKET_API.md` describe the
  read-modify-write.
- **MCP tool errors are flagged and readable (UT-12).** Every typed tool error (`ErrorCode` NotFound, InvalidArgument,
  Conflict and the rest) is now a tool result with `isError: true`; the JSON body is unchanged. An argument value that
  does not bind names the argument and the values it accepts instead of a .NET type name, error messages drop the
  `(Parameter 'x')` suffix (REST messages too), and an argument no tool declares is refused with `Code`
  `UnknownArgument` instead of being ignored (one only another tool declares is accepted and logged). See
  [MCP_API.md](docs/MCP_API.md#unknown-arguments).
- **Login discovery runs only when asked (UT-11).** The dashboard Add login wizard no longer searches the host for
  existing sign-ins on its harness step (that showed the host user's own accounts, emails included); it offers "Find
  existing sign-ins" instead, and "Discover existing logins" still searches at once. Request history stores
  `[OMITTED: host account discovery]` instead of the `GET /api/v1/runtime-logins/discover` response body. Mobile has
  no discovery, and VS Code discovers only from its explicit command.
- **CAPTAIN_ROUTING.md describes the target pickers (UT-16).** The Strict section no longer says the pickers are still
  being built; it lists the picker on the dashboard, mobile, TUI, VS Code and Helm and their Strict defaults.
- **Internal names stay out of messages (UT-17).** Sign-in notes say "macOS" instead of "MacOs", REST, MCP, WebSocket
  and login status messages drop the .NET `(Parameter 'x')` suffix, and login blockers, routing reasons and the
  `captain.launched` message name a login as "name (id)" instead of by id alone.
- **TUI login page (UT-18).** `t` (Open sign-in terminal) is offered for every login that signs in; when the host
  cannot open a terminal it says so and points at the sign-in command instead of doing nothing. The add form's
  directory hint no longer claims `~/.armada/logins` (the managed root follows `ARMADA_DATA_DIR`).
- **`armada doctor` summary reflects warnings (UT-19).** A run with WARN rows and no failures ends with "No failures,
  N warning(s)" instead of "All checks passed."; failures still set exit code 1 and warnings still exit 0.
- **A settings file without `UsageCapture.DefaultsRevision` keeps its explicit capture choices.** Loading such a file
  used to reset `Enabled` and `AllowPtyFallback` to inherit (on), so a hand-written `"usageCapture": { "enabled":
  false }` turned capture back on. The loader now only stamps revision 2; an explicit `false` stays off (UT-05).

### Deprecated

- **`configDirectory` in Mux captain runtime options (D-028).** The Mux config directory folds into runtime logins: migration 145 creates one Mux
  runtime login per distinct captain config directory (per tenant and launch host) and binds those captains. The
  option is still read for one release when it names the bound login's own directory; a different directory on a
  bound captain is refused. Removed in 2.0.
- **`Voyage.CaptainOverridesJson` (`captain_overrides_json`) (D-029).** Use `captainAssignments` on the voyage, stored
  as rows in `voyage_captain_assignments` since migration 149, which backfills them from the JSON. The dashboard, mobile
  app and TUI read `captainAssignments` first, and routing reads the JSON only for a voyage with no rows. Scripts that
  read `captain_overrides_json` or the `captainOverridesJson` field should move to `captainAssignments`. Removed in 2.0.

### Removed

- **`[ARMADA:MISSION]` plan markers and the `AcceptLegacyMissionMarkers` setting (D-027).** An Architect plan is read
  only from `armada_submit_plan` or one `armada-plan` block. Output that still uses markers has no plan: it gets the
  output repair turn, and the failure reason names the markers. The setting is gone from the settings API, the
  dashboard, the TUI and the mobile app; a `settings.json` that still contains it loads and the value is ignored.
  Custom Architect templates that print markers must emit an `armada-plan` block.
- **`dependsOn` in `armada-plan` missions (D-026).** A plan of any contract version that sets `dependsOn` is rejected
  with an error asking for `parent` (it was read as `parent` with a warning before). Replace `dependsOn` with `parent`
  in custom templates and stored example plans.
- **The `VesselConcurrencyLimit` wait reason (D-025).** It was never produced after 1.3.0 and is no longer a value of
  `MissionAssignmentBlockerReasonEnum` or the dashboard's reason labels. Stored event payloads that name it are still
  returned unchanged.

## v1.5.0 (2026-11-27)

Armada 1.5.0 makes pipelines that mix open models (Qwen3.8 and others served by Ollama, vLLM, or a proxy such as
Conductor) with Opus and GPT-6.1 reliable. The work is tracked item by item in `archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md`.

### Security

- **REST voyage and mission creation check that the vessel and voyage belong to the caller.** `POST /api/v1/voyages`
  and `POST /api/v1/missions` accepted another tenant's `VesselId` (and a mission another tenant's `VoyageId`), so a user
  who knew the id could create work that a captain then ran in that tenant's repository. Both now return `404`, as MCP
  already did (RS-2.9).

### Reliability

- **Mission state lives in typed columns, not in description text.** Migration 133 adds escalation, fan-out, Architect
  slice, launch and note columns to missions and fills them from the old description markers, so an upgraded database
  keeps its state. A brief that happens to contain "## Escalated to " no longer pins a mission's captain or blocks its
  escalation, and renaming an Architect slice no longer breaks recovery of an interrupted fan-out (RS-3.1 to RS-3.3).
- **A mission's description is never rewritten after it is created.** Handoffs, review feedback, reviewer guidance,
  repair, resume, escalation and integration notes are kept as the mission's `Notes` (one per kind) and rendered after
  the description when a captain launches. Missions expose the new `Notes`, `EscalationCount`,
  `EscalatedFromCaptainId`, `EscalatedFromModel`, `FanOutCompletedUtc`, `ArchitectSourceMissionId`,
  `ArchitectPlanIndex`, `LaunchIntentUtc` and `LaunchJobId` fields (RS-3.4).
- **Every mission status change goes through one checked transition.** It refuses an edge the state machine does not
  have, writes only while the mission still has the status the caller read, emits `mission.status_changed` exactly
  once, and settles the voyage when the mission finishes. Before, 34 of the 66 places that changed a status wrote
  the whole row unconditionally, so a late handler could overwrite a newer state. A source scan now fails the build's
  tests if a direct status write returns. A stage approved in review whose handoff then fails is now marked Failed and
  its later stages are cancelled; before, that write was silently refused and the later stages waited forever
  (RS-3.5, RS-3.6).
- **One path creates every voyage.** REST, MCP, WebSocket, planning sessions, fleet actions and battery runs now
  create voyages through `VoyageCreationService`, replacing four `DispatchVoyageAsync` overloads and two copies of the
  creation loop (a standard voyage is a pipeline with one stage). What used to differ by surface is now the same: the
  voyage belongs to the caller (it used to belong to the vessel's owner), an MCP bare
  voyage keeps its landing mode, an MCP objective link also records the voyage's missions, an unknown objective
  creates nothing (REST created the voyage and then failed), and a planning session's link is written with the voyage.
  The .NET client's `VoyageDispatchRequest` gains `ObjectiveId`, `CaptainAssignments` and `LandingMode` to match REST
  (RS-4.1).
- **Missions in a voyage request take a persona and a mode.** `POST /api/v1/voyages` missions accept `Persona` and
  `Mode` (`Implementation`, `Audit`, `Research`), as the MCP `dispatch` tool does. MCP advertised `persona` before but
  dropped it, so every MCP mission ran as the pipeline decided; it is now applied. When every mission names a persona
  and no pipeline is given, each runs as one stage with its persona; a multi-stage pipeline still picks its own. The
  dashboard and mobile voyage forms and the TUI Create Voyage screen have a Persona and a Mode per mission,
  `armada voyage create` has `--persona` and `--mode`, the .NET client's `DispatchRequest` has both fields, and Postman
  has a "Dispatch Persona and Mode Voyage" example (RS-4.2).
- **No captain starts before its whole voyage exists.** A voyage is now created with the new status `Building`; every
  mission of every stage is written in one transaction, playbook snapshots follow, and only then does the voyage move
  to `Open` and get one assignment pass. Before, each mission was written and assigned in turn, so the first could be
  running while the rest were still being created, and a crash part-way left a half-built open voyage. A mission of a
  `Building` voyage is never admitted. A creation that fails or is cut short by a restart is moved to `Failed` by the
  next health check, its missions cancelled with a black box entry. The dispatch advisor still sees the voyage's
  earlier missions, so overlap warnings and chaining inside one voyage are unchanged (RS-4.3).
- **An Architect's plan becomes missions in one write.** The fan-out (the first slice written into the waiting Worker,
  every further slice with its Judge and other stages, ownership, Worker envelopes, the plan's parent links and the
  Architect's completion mark) is computed first and written in one transaction with its playbook snapshots. Before,
  each row was written in turn, so a slice could start while its siblings did not exist yet, and a restart part-way
  left a partial fan-out for recovery to patch. If a slice moved on meanwhile, nothing is written and recovery
  computes the fan-out again (RS-4.3).
- **A stage handoff prepares every next stage at once.** When a stage finishes, all the stages waiting on it get its
  branch and handoff note in one transaction. Before, a restart between them could leave a Judge prepared and a Test
  Engineer not until recovery ran (RS-4.3).
- **One check for mission trees, whatever the plan's format.** REST and MCP voyages and Architect plans in every
  format (v2 to v4, unversioned JSON, `[ARMADA:MISSION]` markers) go through one validator with typed findings. An
  older-format plan whose parent is itself, a later mission, a dropped entry, or deeper than `MaxHierarchyDepth` is
  no longer quietly flattened: the Architect gets a repair turn naming each mission, and the plan fails as invalid
  output if it is still wrong. A voyage request with a `BranchStrategy` but no `ParentKey` is rejected. Ownership
  overlaps between missions that can run at once are reported for every dispatch; only contract v4 rejects them (RS-4.4).
- **One dispatcher, woken by events.** The Admiral has a single dispatch pass. Completion, review, cancel, a new
  voyage with waiting missions, a Harbor linking, and an endpoint breaker reopening wake it at once instead of
  waiting for the 10 s heartbeat, which stays as a safety net. Wakes raised together collapse into one pass, and a
  completing mission never waits for dispatch. The separate head-of-queue dispatch that ran inside completion, and
  assigned only one mission, is gone: one pass now fills every free captain. Background launches stop with the
  server instead of running on after shutdown (RS-4.5).
- **One admission result per mission.** Every dispatch attempt records one typed `MissionAssignmentBlocker` for a
  mission it leaves Pending, including the gates only dispatch can check (launch policy, dock placement, usage
  selection, lock timeouts, lost claims). The dispatch log, the assignment blocker shown in the dashboard, TUI and
  API, and the stuck-admission monitor all read that result, so they can no longer disagree. The monitor stops
  re-running admission on 64 sampled missions every heartbeat; it flags a mission that three passes left unclaimed
  with every gate open, and reports how long it has waited (RS-4.6).
- **One read per dispatch pass.** A dispatch pass reads captains, running missions per vessel, admission rows,
  voyages, vessels, personas, endpoints and model profiles once and evaluates every pending mission against them,
  instead of reading them again for each mission. A claim drops the state it can change, so the next mission in the
  pass never admits against counts from before it. Running missions on a vessel come from one indexed query
  (`EnumerateRunningOnVesselAsync`) instead of a scan of every active status on every vessel (RS-4.7).
- **One capacity model.** The Admiral's dispatch check, mission admission and the verification repair path now read
  one model of the global mission limit, runtime caps and endpoint caps, built from the same captain snapshot and
  execution-slot count. The Admiral used to count Working captains while admission counted Assigned and InProgress
  missions, so the two could disagree; and a dispatch pass now stops as soon as no captain has room under any cap,
  instead of trying every pending mission against a full runtime or endpoint. A mission is skipped before the shared
  admission lock when the global limit is already full. A claim made outside a dispatch pass (voyage creation, a
  repair) is now counted when the pass takes the lock, so the pass cannot admit against counts from before it (RS-4.8).
- **A narrower admission lock.** Captain selection, usage evidence, the Harbor policy gate and dock placement now run
  before the shared admission lock, so a slow dock placement on one vessel no longer holds up admission on every other
  vessel. The lock covers only a final re-check of the global, runtime and endpoint caps for the chosen captain and the
  claim itself, so parallel dispatch passes still cannot admit past any cap (RS-4.9).
- **No second agent after a crash at launch.** If the Admiral stopped after an agent process started but before its id
  was saved, the restarted Admiral treated the mission as never launched and dispatched it again while the first agent
  kept working in the dock. Armada now records the launch intent before starting the agent. On startup it stops a
  leftover local agent whose process id and exact start time match the launch record (a reused id is never touched),
  then resumes the mission in its dock. Agents on a Harbor were already covered: a reconnecting Harbor stops every job
  the restarted Admiral does not own (RS-4.10).
- **One failure taxonomy.** Every source of a mission failure (runtime exit, Definition of Done, landing, merge queue,
  a lost landing handoff, a failure with no recorded kind) now maps to the mission failure kind in one place,
  `FailureKindMapper`, which replaces three separate classifiers and inline mappings in the Admiral. Behavior is
  unchanged. The mapping table is in docs/MODEL_HETEROGENEITY.md Part 4 (RS-5.1).
- **Unexplained exits are Unclassified, not Crash.** A captain that exits non-zero without a provider error Armada
  recognizes is now `Unclassified`. It gets one resume in place, then escalation to the voyage planner, instead of
  being treated as a crash. `Crash` now means the process died abnormally (killed by a signal, a Windows crash status,
  or cancelled). Repeated `Unclassified` exits still count toward crash-loop quarantine, and the acceptance gate's G6
  counts them per runtime and model (RS-5.2).
- **Open-model server errors are recognized.** Ollama, vLLM, LM Studio, llama.cpp and LiteLLM report most failures
  only as a message. Armada now gives those messages a machine type. A crashed runner or a model still loading is
  transient. Out of memory and no tool support make the captain unavailable. A context overflow, a tool call the server
  could not parse, or a 400 on the tool or schema shape is a task failure. A tool-call parse error no longer counts
  against the endpoint's circuit breaker or its outage grace. Remediation text names the fix. The table tests run on
  responses captured from live servers plus the servers' own source text (RS-5.3).
- **A 429 is backpressure, not a usage limit.** A rate-limited captain used to be quarantined. Now it is quarantined
  only when the provider says the quota is gone: `insufficient_quota` or a usage-limit error, a stated reset time, or a
  `Retry-After` over 10 minutes. Otherwise the captain resumes after the endpoint's `Retry-After`. API captains now
  read `Retry-After` from the response and wait out up to 30 seconds inside the run. HTTP 402 stays a usage limit
  (RS-5.4).
- **Recovery policy per model.** A model profile has a `Recovery` section that overrides, for the missions of its
  captains, the in-place resumes, the resumes after an `Unclassified` exit, the transient outage grace, the Judge rework
  rounds and the output-contract repairs. Each value is null unless set, and null uses the global setting. Judge rework
  rounds take the larger of the two, so a profile never shortens the rework chain. A profile read returns
  `EffectiveRecovery`, the policy in effect. Two new settings replace hard-coded values: `UnclassifiedResumeLimit`
  (default 1) and `JudgeReworkRounds` (default 2). Migration 135 adds the columns (RS-5.5).
- **Escalation ladder.** A persona has an `EscalationLadder` of captain classes, lowest rung first (for example
  Qwen3.8, GPT-6.1, Opus), stored as relational rows like `CaptainPriorities`. A work stage whose captain cannot finish
  moves on the same branch to the next rung with an eligible captain; with no ladder it moves only to a captain with a
  strictly higher tier, so no escalation goes sideways. Escalation now takes up to `MaxEscalations` hops (default 2)
  instead of one, works for standalone missions, and is triggered by spent resumes, an `Unclassified` exit past its
  resume, two unparsable tool calls in a row, repeated no-op completions and Judge rejections past the rework budget.
  A model profile's `EscalateAfterResumes` escalates before the resumes are spent, and `EscalateOnOpenEndpointBreaker`
  (off by default) escalates a transient failure at once when the endpoint's breaker is open. Strict captain
  assignments still never escalate. Migration 136 adds the ladder table and the profile column (RS-5.6).
- **Escalation carries memory.** The escalated captain's note now says how the previous attempt failed (failure kind,
  runtime classification, exit code), the black box rule hint for that failure, which files it changed, and the end of
  its output (redacted, at most 2000 characters), so the stronger model starts from the evidence instead of only the
  branch (RS-5.7).
- **Rescues stop retrying the same captain.** From the second rescue of a failed mission on, the rescue goes to a
  captain the escalation selector picks with the failed captain excluded (the Worker escalation ladder, or a strictly
  higher tier), and every rescue brief includes the last failed attempt's failure kind, black box hint and redacted
  output tail (RS-5.8).
- **RecoveryExhausted means the rescue budget ran out.** The `RecoveryExhausted` escalation trigger now fires once per
  recovery incident, keyed by the original mission, when every allowed rescue has failed. Every terminal mission failure
  fires `MissionFailed`, keyed by the mission, instead of `RecoveryExhausted` keyed by captain. Move rules that relied on
  the old behavior to `MissionFailed`. A mitigated recovery incident closes only after the next pass confirms the landed
  rescue is still Complete; otherwise it reopens and recovery continues (RS-5.9).
- **One engine decides recovery.** Resume in place, output repair, Judge rework, escalation, no-op and interruption
  re-dispatch, and incident rescues are now chosen by one `RecoveryPolicyEngine` from the failure's site and kind, the
  attempts spent and the captain's recovery policy, instead of separate checks in each path. Behavior is unchanged,
  except that a successful escalation now resets the malformed tool call count for the mission. The order of actions is
  in [Captain routing](docs/CAPTAIN_ROUTING.md#how-recovery-is-chosen) (RS-5.10).
- **Recovery no longer depends on error message text.** A landing handoff that records no merge queue entry raises
  `MergeQueueEntryNotFoundException`; the merge queue on a Harbor merges the pushed copy of a branch when the local
  branch is gone, decided from the git refs rather than git's message; and a process that could not start is detected
  from the exception type alone.
- **Two iteration-limit stops in a row escalate.** A captain that stops at its iteration (model-turn) limit is
  resumed once as before; if the resumed attempt stops at the limit again, the mission moves up the escalation ladder
  instead of spending more resumes, the same rule as two unparsable tool calls in a row. The stop is recognized from the
  runtime's `max_iterations_reached` error type.
- **Legacy mission markers are deprecated.** An Architect plan written as `[ARMADA:MISSION]` markers still works while
  `AcceptLegacyMissionMarkers` is on (the default), logs a warning each time it is used, and is removed in 2.0 (D-027).
  Turn the setting off to require an `armada-plan` block; marker output then gets the output repair turn like a missing
  plan. The setting is in the dashboard, TUI and mobile Agent settings.
- **Plan and verdict parsing is more forgiving, without guessing.** An Architect plan in a `~~~` fence, written as bare
  JSON, or inside a fence with prose is accepted when there is exactly one; two plans are still refused, and plan errors
  name the JSON path, line and position. A FAIL or NEEDS_REVISION verdict written in prose under a Verdict heading is
  recovered; a prose PASS still goes to format repair. A verdict after a fence cut open by output truncation is read.
- **API endpoint captains on Judge and Architect stages are no longer asked for a completion line.** The Admiral now
  says which missions need `[ARMADA:RESULT] COMPLETE` (`ARMADA_REQUIRES_COMPLETION_LINE`) instead of the runtime
  searching the prompt for it, and a bold, backticked or bulleted completion line is accepted.
- **Handoffs are stored once and cover the whole chain.** Each stage's handoff is written when the stage completes, in
  the same database write that prepares the next stage, and keyed by attempt (migration 137, `attempt_id`), so two
  attempts are never merged because their outputs had the same length. A later stage also sees the earlier stages of its
  chain, newest first, within its budget, so the Judge sees the Worker's report and not only the Test Engineer's.
- **Every output contract comes from one place and is stated once.** The Worker result, the verifier sections, the Judge
  verdicts (now including SPEC_CONFLICT everywhere) and the Architect v4 plan with a complete JSON example are generated
  from the models by `StageOutputContract` and appended once under `## Output Contract`. Before, the Judge prompt stated
  its contract three times and the brief omitted SPEC_CONFLICT. Markers are no longer shown in backticks, and the .NET
  restore advice comes from the .NET workflow profile. Built-in templates you have not edited are upgraded; edited ones
  are kept, with the generated contract appended after them.
- **API captains see the Armada tools their stage uses.** A mission launch names the few Armada MCP tools its persona
  needs (`ARMADA_MCP_TOOL_SCOPE`): a Judge gets 5 tools, about 835 schema tokens, instead of discovering them in a
  catalog of about 270 tools (about 62,000 tokens). The rest stays reachable through `armada_discover_mcp_tools`, and
  permissions are unchanged. The context-window check now counts the tool schemas sent on every turn, and a reply
  without tools uses the same explicit completion requirement as the tool loop.
- **A broken report is reformatted before the stage is rerun.** When a Judge, verifier or Architect finishes its work
  but its report breaks the output contract, one tool-less call restates the stage's own output in the contract's format,
  given the parser's errors. The original output and diff are kept. The restatement is accepted only when it parses and
  adds no verdict, evidence, finding or mission the original lacked; otherwise the stage reruns as before. Review-gated
  stages are never repaired. `OutputRepairNormalizerCaptainId` (dashboard, TUI and mobile Agent settings) picks the
  captain that does it; empty uses the stage's own captain.
- **A Judge PASS must cite evidence.** A PASS that names no check it ran and no file it inspected is a format failure.
  Citing one inspected file is enough.
- **Captains can submit their result as typed JSON.** `armada_submit_plan`, `armada_submit_verdict` and
  `armada_submit_result` check a submission at once with the same rules as the text contract and return any errors in
  the same call, so a format slip is fixed in the loop instead of by a rerun. The latest submission of an attempt is
  stored (migration 138, `stage_submissions`), decides the plan, verdict or result over any marker line, and can be read
  at `GET /api/v1/missions/{id}/submissions` or with `get_mission_submissions`. Only the mission's own captain, in the
  matching persona, may submit. Marker text stays the fallback.
- **API endpoint captains get the submit tool natively.** A run that stops without submitting and without a valid text
  result gets up to two turns that offer only the submit tool with a required tool call.
- **Structured findings.** The Judge and verifiers submit findings as file, line, severity, scenario and required fix,
  and these become the handoff findings. Text output is asked for a `## Findings` section; the heading scraper is the
  fallback.
- **One prompt composer, one contract, one budget.** Every launch (first run, rework, repair rerun, rescue) builds its
  instructions the same way. The persona template's declared slots decide where the handoff goes, so it is delivered
  once, also for edited templates. The output contract is stated once, at the end of the file; rework sections, repair
  notes and rescue briefs no longer repeat it. When the captain's context length is known, the whole file plus the API
  runtime's tool schemas is held to a quarter of it: papercuts, skills and similar sections are replaced by a one-line
  note first, and the description, acceptance criteria, handoff, rules and contract are never trimmed.
- **Cold loads and proxy timeouts are retried; a token repeat loop is not.** Errors such as "waiting for llama runner
  to start" now count as a model still loading, and a 504 or upstream timeout from a proxy (new error type
  `proxy_timeout`) is Transient. Ollama's "token repeat limit reached" 500 was retried unchanged as a server error; it
  is now a degenerate-output task failure. A keep_alive warm-up for Ollama endpoints loads the model without
  generating (RS-7.16, RS-7.17).
- **OpenCode captains work again, and CLI replies no longer carry reasoning.** OpenCode runs with `--format json`, but
  its output was read as plain text, so every final message held raw JSON event lines; the reply is now rebuilt from
  its text events, and its error events reach the provider error parser (exit 0 after an unrecovered error is a
  failure). The `--dir` flag, which OpenCode 2 rejects, is no longer passed. Think blocks, a bare closing think tag and
  an unclosed think block are stripped from the final message of Mux, OpenCode, pi, Gemini and Cursor captains
  (RS-7.12).
- **File edits keep the file's encoding and line endings.** `edit_file`, `multi_edit` and `write_file` rewrote files
  without the UTF-8 byte order mark and with the platform line ending; they now keep the byte order mark, encoding and
  CRLF or LF endings of the existing file (RS-7.14).
- **Edits that paste `read_file` line numbers are rejected.** An edit or write whose every line carries the line-number
  prefix `read_file` shows fails with `line_number_prefix` and a message saying to drop the numbers, instead of writing
  them into the code (RS-7.15).
- **Tool output maximums scale to the context window.** With a known context length, the hard maximums for `read_file`
  and process output are the new inference option `toolOutputWindowPercent` (default 12, 1 to 50) of the window;
  explicit reads page at that maximum, and files up to 16 MB are paged instead of refused. The default page of 200
  lines and 24,000 characters is unchanged, and an unknown window keeps the 1 MB and 100 KB caps (RS-7.9).
- **Context length is discovered when it is not configured.** An endpoint with no `ContextLength` reads the served
  window from Ollama (`/api/ps`, then the Modelfile `num_ctx`) or vLLM (`/v1/models` `max_model_len`) at validation and
  before an API captain's first turn, and stores it as `DiscoveredContextLength` with its source and time (migration
  139). A configured value always wins; the trained maximum is never used. Compaction and the context-limit stop now
  apply whenever a window is known. A Harbor that advertises `api-context-discovery-v1` discovers on its own host
  (RS-7.8).
- **PolyPrompt 5.0.1.** Upgraded from 3.5.0. OpenAI and OpenAI-compatible endpoints stay on Chat Completions; Azure
  OpenAI uses the v1 Chat Completions route with the `api-key` header, so `ApiVersion` is now ignored (RS-7.1).
- **The API runtime's turn loop is split into tested parts.** `ApiAgentRuntime.RunLoopAsync` became a turn loop, a
  terminal policy and a context policy, each with its own suite; behavior is unchanged (RS-7.11).
- **Streaming is on by default for OpenAI-compatible and Ollama endpoints.** The new inference option `streamingMode`
  (`Automatic`, `On`, `Off`; default `Automatic`) streams OpenAI-compatible, Ollama and Ollama Cloud endpoints, so
  progress reaches the stall detector; hosted providers stay off. A stored 1.4.0 `streaming: false` reads as
  `Automatic`, so turning streaming off now means choosing `Off`. On a Harbor, `Automatic` streams only when the Harbor
  advertises `api-inference-streaming-v1` (RS-7.7).
- **Harbor update recommended.** Each 1.5.0 runtime behavior that runs on a Harbor has a capability flag
  (`HarborCapabilityFlags`; table in `docs/HARBOR_PROTOCOL.md`). A Harbor that lacks one keeps its 1.4.0 behavior and
  is marked `updateRecommended`, with the missing flags in `missingCapabilities`; a captain whose session or active
  mission is on such a Harbor carries `harborUpdateRecommended`. The dashboard, TUI, mobile app and Harbor app show
  "Harbor update recommended" (RS-7.13).
- **Compaction also shrinks old file bodies and reasoning.** Old `write_file`, `edit_file` and `multi_edit` calls in
  an API captain's history keep their path and a size note instead of the full text, and old reasoning is stripped;
  the turns behind the last 6 tool outputs stay whole. Token estimates use 3.2 characters per token (was 4 in the
  instructions budget), so that budget trims slightly sooner (RS-7.10).
- **A malformed tool call or a repeat loop gets a correction, not the same request again.** When the provider fails a
  turn on a broken tool call or Ollama's token repeat limit, the API runtime adds a correcting turn (the valid tool
  names and an argument example, or "do not repeat yourself") and raises the temperature by 0.2, at most twice in a
  row; then the run fails as before. A streamed 429 now keeps its Retry-After wait (RS-7.3).
- **Reasoning stays out of replies and history.** A lone closing think tag or an unclosed leading think block is
  stripped from an API captain's visible text and final message, and leaked reasoning is removed from the history
  sent back; provider state that must be replayed is kept (RS-7.6).
- **Ollama models are loaded before the first turn.** API captains on Ollama endpoints send the keep_alive warm-up
  first, so a cold load no longer eats into the first turn; a failed warm-up only logs a warning (RS-7.16).
- **Tool calls written as text are run.** When an API captain's model writes a tool call as text (`<tool_call>` JSON,
  `<function=name>` tags, or a fenced JSON call) instead of a native call, Armada runs it as a real call if the tool is
  permitted; never from a failed or length-cut reply. Each recovery is logged as a `[recovery]` diagnostic with a
  per-model total (RS-7.2).
- **An unknown tool name gets a useful error.** A call to a tool that does not exist returns `unknown_tool` with
  "unknown tool <name>; available: ..." instead of saying the endpoint's policy disabled it (RS-7.4).
- **Repeated identical tool calls are stopped.** From the `repeatedToolCallLimit`-th identical consecutive call (new
  inference option, default 3, 2 to 20) each result carries a corrective note; at twice the limit the run ends as
  degenerate output, a task failure that escalation sees (RS-7.5).
- **Recovery state survives a restart.** Endpoint circuit breakers, launch backoff (with the captains that failed to
  start the mission), the start of a transient outage, and escalation rule cooldowns were kept only in memory, so a
  restart sent missions straight back to a failing endpoint, relaunched a broken captain at once, granted an outage a
  new grace period, and re-fired every escalation. They are now kept in a new `recovery_state` table (migration 134)
  and reloaded at startup (RS-3.7).
- **A mission whose merge entry already landed is completed after a restart.** If the Admiral stopped between
  marking a merge queue entry Landed and completing its mission, the mission stayed `WorkProduced` for good. Each
  queue pass now completes such missions first (RS-2.3).
- **The merge queue renews its processing lease before every entry.** A pass longer than the lease (several builds and
  test runs) could be taken over by another instance and processed twice. The lease length is the new setting
  `MergeQueueLeaseSeconds` (default 900, 5 to 14400) (RS-2.5).
- **Autonomous recovery is crash-consistent.** A recovery incident is created with its failure kind in one write, so a
  restart can no longer open a second incident for the same failure; a rescue that was created but not yet recorded on
  its incident is adopted rather than left uncounted against the rescue budget (RS-2.6).
- **A restart no longer charges queued missions a retry.** A mission that was Assigned but had not started its agent
  when the Admiral stopped returns to Pending without spending one of its redispatch attempts (RS-2.7).
- **Every Architect slice keeps the voyage's playbooks.** Slices after the first, and the stages cloned for them,
  were created without the playbook snapshots the voyage selected, so they ran without those playbooks (RS-2.8).
- **Planning dispatch keeps the drafted objective.** A voyage dispatched from a planning session now carries the
  drafted description instead of "Created from planning session ...", which Architect slices passed to every Worker
  as the overall objective. The session stays linked through `SourcePlanningSessionId` (RS-2.4).

- **A push refused because the target moved is retried.** The merge queue requeues the entry and integrates it again
  from a fresh fetch, up to `MergeQueueRequeueLimit` times (default 3, 0 to 10, 0 keeps the 1.4.0 behavior), instead
  of failing it as Infra. Detection uses git exit codes only (`merge-base --is-ancestor` after a fresh fetch), and hook
  or permission refusals still fail at once. A lost landing handoff is enqueued again under the same limit before it
  is flagged LandingFailed. New events `merge_queue.requeued` and `mission.landing_handoff_requeued` (RS-9.1).
- **One landing reconciler.** The landed-entry promotion, merged-by-hand, landing-integrity and LandingFailed sweeps
  are one `LandingReconciler` that scans unlanded missions once per health tick and runs explicit cases (RS-9.2).
- **The merge queue fetches once per repository and target branch per pass** instead of about twice per entry
  (RS-9.3).
- **Optional batched landing.** `MergeQueueBatchSize` (default 1, off; up to 20) merges several entries, verifies once,
  pushes once, and splits the batch in half when verification fails. On a six-entry simulation it takes 3.8 s against
  10.1 s serially; `benchmarks/run-landing-batch.sh` runs the comparison (RS-9.4).
### Routing and contracts

- **GPT 6 and later classify as Premium.** The tier pattern stopped at GPT 5, so `gpt-6.1` ranked as Standard beside
  Sonnet and open models. `o3` and `o4` now match only as model names, and a Gemini model is Premium only with
  `-pro`. Mini, nano, and flash variants stay Economy (RS-2.2).
- **Finding severity is read by whole words.** "High - follows from ...", "Blocking: allows ...", and "Critical, no
  information ..." were read as non-blocking because "low" and "info" matched inside other words, so a real blocker
  could reach the Worker as optional (RS-2.1).
- **A near-miss SPEC_CONFLICT verdict is recovered when it quotes the criterion.** `**ARMADA VERDICT: SPEC
  CONFLICT**` with a non-empty `## Spec Conflict` section is repaired like the other verdicts; without the section it
  is still refused (RS-2.12).

- **Slow models get longer timeouts.** Model profiles take overrides for the stall threshold, tool-wait hard limit,
  maximum runtime and a new first-output time, and record their measured speed from probe runs (migration 141). An
  unset value on a model measured slower than `TimeoutScaleReferenceTokensPerSecond` (default 30, 0 turns it off) is
  the global value scaled up, at most four times: a Qwen at 10 tokens/s gets a 30 minute stall threshold instead of 10.
  The first-output time applies until a mission's first output. Profile reads return `effectiveTimeouts` (RS-8.8).
- **Endpoint concurrency caps count real servers.** The key is scope, normalized URL and model instead of the raw base
  URL: `localhost`, `127.0.0.1` and `::1`, with or without a trailing slash or `/v1`, are one server; a loopback
  endpoint has its own budget on each Harbor and on the Admiral; two models on one server count separately, and a
  circuit breaker opened by one model no longer blocks the other (RS-8.9).

- **Probes fill a model's capabilities.** A tool-calling probe records on the profile whether the model's tool calls
  and MCP tools work, so the envelope's `requiredTools` works without hand edits; values set by hand still win. A
  served window the probe reads becomes the endpoint's discovered context when none is configured (migration 142)
  (RS-8.1).
- **Model profile rendering settings apply.** `Template` picks the prompt variant (Current, Lean or Compact; anything
  else is rejected), `RepeatContractAtEnd` repeats the output contract at the end of the launch prompt, and
  `MaxFilesPerMission` adds a file limit to the instructions of personas that write changes (RS-8.2).
- **Small context windows get a smaller prompt automatically.** The prompt variant comes from the voyage override,
  then the captain option, then the profile template, then the served context: Compact at or below
  `PromptVariantCompactMaxContextTokens` (default 32768), Lean at or below `PromptVariantLeanMaxContextTokens` (default
  65536), 0 turns either off. A Qwen served at 32768 tokens now gets Compact instead of Current. Handoff budgets also
  use the discovered context (RS-8.3).
- **Each runtime gets the instructions file it reads.** Codex now gets `AGENTS.override.md` (was `CODEX.md`, which
  Codex never loads), OpenCode `AGENTS.md` (was `CLAUDE.md`), and the API endpoint, Custom and unknown runtimes
  `ARMADA.md` (was `CLAUDE.md`). The repository's own AGENTS.md or CLAUDE.md is carried into the generated file
  (RS-8.10).

- **A captain whose context cannot hold the prompt is not picked.** The estimated prompt (description, output
  contract, a 2,048-token allowance and the handoff share for dependent stages) must fit in 75% of the served context;
  otherwise the mission waits as `NoEligibleCaptain` with `selectionReasonCode` `context_too_small`, and each captain's
  status says how many tokens it needs (RS-8.4).
- **Model profiles carry a tier.** Routing uses an explicit captain tier, then the administrator-set profile tier
  (`tiering.tier`), then the model name. With `RoutingData.SuggestTiers` on (off by default), outcome data suggests a
  tier as a `TierSuggestion` alert in Needs You with an "Apply tier" action; suggestions are never applied on their
  own. Migration 140 (RS-8.5).
- **Captains can be ranked by results.** With `RoutingData.RankByOutcomes` (off by default), captains within a tier
  whose model has at least 20 results for the persona (14-day half-life; both settings) come first by score; the rest
  keep the load and last-update order. Each ranked choice is a `mission.routing_ranked` event (RS-8.6) Ranking slows dispatch: in the
  100-captain admission benchmark p50 rose from 1.47 s to 1.90 s and p95 from 1.76 s to 3.07 s, so it is off by
  default and the dashboard's Reliability settings say so; turn it on when routing by recorded results is worth it.
- **The Judge must be as strong as the work it reviews.** New pipeline field `judgeStrength` (`Off`, `Wait`,
  `ProceedAndFlag`): a Judge below the highest tier of the reviewed stages waits with code `judge_strength`, or runs
  and records `mission.judge_strength_exception`; a Judge from a different model family is preferred. New pipelines
  default to `Wait`; existing pipelines and voyages stay Off. `ExcludeReviewAuthorsFromJudge` now excludes every
  captain on an author's model, not only the author's captain (RS-8.7).

### Measurement

- **Battery runs can run under a mixed pipeline.** `BatteryRunRequest` and MCP `run_battery` take `Pipeline` and
  `CaptainOverrides` (a captain per persona). Each Worker task then runs as a voyage through every stage of that
  pipeline and is graded on the final branch (RS-1.6).
- **`armada_stage_outcomes_total`** counts stage attempts by persona, runtime, model, disposition, failure kinds, and
  contract repair (RS-1.4).
- **The 1.5.0 acceptance gate** (`src/Armada.Gate`, `benchmarks/config/reference-pipelines.json`) runs the reference
  pipelines against an isolated Admiral and scores the gate measures; `benchmarks/start-bench-server.sh` gained
  `--real-agents` (RS-1.5).

### Performance

- **Orphaned dock reclaim reads mission statuses once per sweep** instead of once per dock (RS-10.1).
- **The recovery coordinator reads only recently updated missions.** Failed and LandingFailed missions come from a new
  time-bounded status query on all four providers instead of a full scan filtered in memory; migration 143 adds a
  (status, last_update_utc) index on missions (RS-10.2).
- **Escalation and Judge routing batch their reads.** Model profiles and parent missions are read in single queries
  instead of one per captain or parent (RS-10.3).
- **The dispatch advisor reads a vessel's context once per voyage creation**, and overlap checks prefer a mission's
  declared owned paths over paths guessed from its brief (RS-10.4).
- **Live output buffers are ring buffers.** Mission, planning and refinement output no longer copies the whole buffer
  on each append past the cap (6,000 lines into 256 KiB: 192 ms before, 8 ms after) (RS-10.5).

### Product surfaces

- **Harbor menu bar icon matches the system icons.** On macOS the tray icon is a template image, so it takes the same
  color as Wi-Fi, Focus and Spotlight in light and dark menu bars. Monochrome logo variants (`logo-mono-*`,
  `logo-tray-*`, each dark, medium and light) are generated by `scripts/common/generate-logo-variants.py`.
- **Pipeline reliability metrics and Grafana dashboard.** New `armada_stage_attempts_duration_seconds`,
  `armada_stage_repairs_total`, and `armada_stage_escalations_total` (labels persona, runtime, model, and repair kind
  or failure kind; no mission ids), plus the `armada-pipeline-reliability` dashboard: completion rate by model and
  persona, failure kinds, repairs, escalations, dispatch latency, and attempt duration (RS-12.5).
- **The Harbor app shows its capability flags**, a banner with update steps when the Admiral needs flags this Harbor
  lacks, and the context windows it discovered for local endpoints (RS-12.19).

### Code health

- **Breaking: the .NET SDK uses sub-clients.** `ArmadaClient` exposes one sub-client per area over a shared transport
  (`client.Missions.GetAsync(id)`, `client.Battery.ListRunsAsync(...)`); the 1.4 flat methods are removed.
  `docs/SDK_MIGRATION_1.5.md` maps every 1.4 method to its 1.5 call. `ArmadaClient` and Core's `ArmadaApiClient` are no
  longer partial classes (RS-11.1).
- **No partial classes.** `MissionService` is a single facade over 23 services with one responsibility each
  (`MissionLauncher`, `StageCompletionHandler`, `MissionCaptainRouter`, `ArchitectFanOutService`,
  `MissionHandoffService`, `MissionReworkService`, `OutputRepairService`, and others) sharing one
  `MissionServiceContext`; `AdmiralService` moves Harbor link episodes to `CaptainLinkMonitor`; battery pack authoring
  moves to `BatteryPackAccessService`; the mission, captain, and captain selection database methods split into focused
  classes on all four providers. Only the Avalonia windows the XAML compiler completes stay partial, and a source scan
  keeps it that way. Black box records now name the owning service as their component (RS-11.1, RS-11.2).
- **`SlotManager` is now `RebuildSlotManager`** (and `IRebuildSlotManager`), naming the binary rebuild slots it
  manages (RS-11.3).
- **Unique-violation and git identity handling no longer match exception text.** Captain selection and captain slot
  writes use provider error codes; a failed commit retries as Armada only when `git var` reports no author or committer
  identity (RS-11.4).
- The Release build of `Armada.sln` is warning-free on net8.0 and net10.0 (RS-11.5). The verification resume stamp and tool lifecycle lines are deserialized into typed classes instead of read through `JsonDocument`, and em-dashes are gone from product C# code.

- **Battery runs can be listed and cancelled.** `GET /api/v1/battery/runs` (paged; tenant, captain, status filters)
  and `POST /api/v1/battery/runs/{id}/cancel` (stops open missions and releases docks), with MCP `list_battery_runs`
  and `cancel_battery_run`, SDK methods, Postman requests, and `armada battery runs` / `armada battery cancel`. The
  gate runner cancels its run on Ctrl+C and uploads its report unless run with `--no-upload` (RS-12.1a).
- **Mission attempt history.** `GET /api/v1/missions/{id}/attempts`, MCP `get_mission_attempts`, and
  `armada mission attempts <id>` list each attempt's captain, model, disposition, failure kind, repair, escalation,
  Judge verdict, and duration (RS-12.1, RS-12.8).
- **Reliability summary and gate reports.** `GET /api/v1/reliability/summary` (per model and persona completion,
  failure kinds, repairs, escalations, `Unclassified` rate; server-side filtering, sorting, paging) and
  `/api/v1/reliability/gate-reports` (list, upload, get by id or `latest`; stored under `<data>/gate-reports/`, newest
  200 kept), with MCP tools and SDK methods (RS-12.1).
- **MCP `update_model_profile`** sets a profile's tier, timeouts, and recovery policy. `docs/MCP_API.md` marks which
  tools a captain calls and which are operator tools (RS-12.2).
- **WebSocket attempt events.** `mission.escalated`, `mission.repaired`, and `mission.attempt_changed`;
  `mission.changed` also carries persona, mode, captain, tier, escalation count, and redispatch and repair attempts
  (RS-12.3).
- **The settings API carries every 1.5.0 setting**, including `TimeoutScaleReferenceTokensPerSecond`, the prompt
  variant thresholds, `MergeQueueRequeueLimit`, `MergeQueueBatchSize`, and `RoutingData` (RS-12.4).
- **Dashboard: Model Profiles** under Captains, with served context and its source, configured or probed tools,
  tier and outcome suggestion, recovery policy and timeouts (override, value in effect, and source), and an admin
  editor. Pipelines gain the Judge strength rule and "Create from template"; endpoints show discovered context; the
  mission create form has Persona and Dispatch has Mode. Localized in all eight locales (RS-12.11, RS-12.12,
  RS-12.14).

- **VS Code extension:** mission views show the typed reason a mission is waiting with the advice that clears it,
  a recovery block (tier, escalations, redispatch and repair counts), and an attempts list; Model Profiles pages open
  in editor tabs (RS-12.18).

- **Mobile app:** mission detail shows attempts (captain, model, disposition, failure kind, repair, escalation, Judge
  verdict, duration) and submitted results with findings by severity; a Model Profiles tab under Captains shows
  served context, tools, tier and suggestion, recovery policy and timeouts read-only. The app accepts `escalated` and
  `recovery_exhausted` pushes (RS-12.16).

- **Dashboard reliability views.** Mission detail shows an attempts card (captain, model, outcome, failure kind, next
  step, duration; live on attempt events) and submitted results with findings by severity. A Reliability tab under
  Captains lists completion, failures, repairs, escalations, `Unclassified` rate, and failure kinds per model and
  persona with server-side filtering, sorting, and paging, plus the latest gate report. A Battery Runs tab lists runs
  with Cancel. Settings has a Reliability and Routing section for every 1.5.0 setting (RS-12.10, RS-12.13, RS-12.4).

- **CLI:** `armada mission create --persona --mode`, `armada persona list|show|ladder` (`--rung`, `--clear`),
  `armada model-profile list|show|update` (tier, recovery, and timeout flags; `-1` clears an override), and
  `armada battery report [id]` (RS-12.8).
- **TUI:** Captains gains Model Profiles, Reliability (with the latest gate report), and Battery Runs (cancel) tabs;
  the model profile page shows and edits tier, recovery, and timeouts with their source; mission detail has an
  Attempts panel and names the typed blocker reason; pipelines edit the Judge strength rule (RS-12.9).

### Documentation

- New `docs/OPEN_MODELS.md`: running Qwen3.8 and other open models in pipelines with Opus and GPT-6.1 (endpoint setup, served context and prompt variants, streaming and timeouts, concurrency caps, escalation ladder, Judge strength, tiers and outcome ranking, reference pipelines, known limits).
- `docs/MODEL_GUIDANCE.md`, `docs/MODEL_HETEROGENEITY.md`, `docs/CAPTAIN_ROUTING.md`, `docs/PERSONAS.md`, `docs/PERSONAS_GUIDE.md` and `docs/PIPELINES.md` describe the 1.5.0 behavior: what the ApiEndpoint runtime absorbs, admission order and typed blockers, escalation ladders, Judge strength, and source pointers to the services that replaced the MissionService partial files.
- `CLAUDE.md` and `AGENTS.md` describe the MissionService facade and its services, the SourceGuards scans, SDK sub-clients, and the no-partial-classes rule.
- `docs/REST_API.md`, `docs/MCP_API.md`, `docs/OPERATIONS.md` (every 1.5.0 reliability setting with default, range and effect), `docs/UPGRADING.md` (migrations 133 to 143, behavior changes and how to reverse each), `DEPRECATION.md`, `docs/MERGING.md`, `docs/BLACKBOX.md`, `docs/CONCURRENCY_TESTING.md`, `docs/PERFORMANCE.md`, `docs/TESTING.md`, `docs/RELEASING.md` (reliability gate step; the stale dist drift check text removed), `docs/DASHBOARD_NAVIGATION.md`, the orchestrator and instructions guides, `README.md`, `DOCKERHUB_README.md`, `GETTING_STARTED.md` and `FAST_TRACK_SETUP.md` cover 1.5.0 and link `docs/OPEN_MODELS.md`.

- `POST /api/v1/battery/runs/enumerate` and `POST /api/v1/reliability/gate-reports/enumerate` (new `GateReportQuery`) are the POST forms of the two GET lists, with SDK methods `Battery.EnumerateRunsAsync` and `Reliability.EnumerateGateReportsAsync` and Postman requests. `GET /api/v1/missions/{id}/submissions` returns at most the newest 200 submissions.
- Push notifications gain the `MissionEscalated` (one per escalation, to the owner or the tenant admins) and `RecoveryExhausted` (one per incident whose rescue budget is spent) categories, honoring device category switches, tenant scope, dedupe and the rate limit. Devices registered earlier opt in from Preferences; the per-device category limit is now 16.
- Fix: on PostgreSQL the dispatcher picked the newest Pending mission instead of the oldest (`EnumerateByStatusAsync` now orders by priority, then oldest first, on every provider). On SQL Server the write that records a launch retries transient deadlocks, so a running mission no longer stays `Assigned`.
- Mobile: the iOS bundle ID and Android package are `ai.latticetech.armada`; `eas.json` has `development`, `development-device`, `preview` and `production` profiles with EAS remote build numbers; the app version is 1.5.0 with `extra.releaseVersion` shown in Preferences; the AD_ID permission is blocked; store graphics, listing copy and screenshot scripts are under `src/Armada.Mobile/store/`, and `APP_STORE_SUBMISSION.md` records the review answers.
- Mobile: the Captains hub gains Reliability (outcomes per model and persona, with the latest gate report) and Battery Runs (status filter, cancel for admins) tabs, and the Activity hub gains a Concurrency tab; the mobile parity manifest has no planned entries.
- Every collection a REST route or MCP tool returns now declares a size limit (`[CollectionBound]`), including attempt
  history, reliability summaries, gate reports and stage submissions. A captain submission over its findings (200),
  sections (50), checks (100) or inspected-file (500) limit is rejected with the field named; escalation memory keeps
  at most 200 changed files.

### Tests

- Cases that set a skip reason now also set Touchstone's skip flag; five suites ran cases that were meant to skip,
  including the real pi smoke cases on hosts without pi. Real pi runs are opt-in with `ARMADA_TEST_REAL_PI=1`.
- New: the open-model simulator (`Runtimes.OpenModelSimulator`), crash consistency (`Services.CrashConsistency`),
  canned model outputs (`Services.ModelOutputContract`), and gate scoring (`Models.GateScoring`).
- Fixed: the TUI focus sweep at 80x24 and 120x40 (stale placements under nested focus scopes), the passive usage
  capture contract's timestamp precision, and the compose validation's missing Grafana password.
- The upgrade test runs from a 1.4.0 baseline: it seeds missions in every text-marker state and checks the migration 133 backfill, and seeds vessels with the numeric concurrency limits 1.3.0 and later require. Results for the upgrade test and the crash-point matrix on all four providers are in `benchmarks/VERIFICATION_1.5.0.md`.

## v1.4.0 (2026-11-21)

### Security

- Exported Admiral logs redact secret-shaped text from the message and the exception, send that text as one structured message without the exception object, and count forwarding failures.
- **Runtime logs and captured requests redact three more token shapes.** `SecretRedactor` removes a fine-grained GitHub personal access token (82 or more token characters), a Slack token whose prefix letter is a, b, p, r, or s, and a GitLab personal access token (20 or more token characters). Classic GitHub tokens and the other existing rules are unchanged.
- **Mission, voyage, captain, and check-run events reach the sockets that can read the record.** `mission.changed`, `mission.activity`, `approval-needed`, `voyage.changed`, `captain.changed`, and `check-run.changed` go to the owning user, a tenant administrator of that tenant, and a global administrator who already receives that tenant. A record with no user id still reaches that tenant's tenant administrators and those global administrators. A record with no tenant id reaches global administrators only. Objective, incident, deployment, runbook, and environment events stay on the tenant broadcast. Ask events stay with that user. CLI permission events stay with the viewers `CliPermissionAccess.CanView` admits.
- Captain processes and `run_process` commands do not inherit `ARMADA_INITIAL_ADMIN_PASSWORD`. Armada still reads this
  variable during server startup to set the initial admin password.

### Ask Armada

- An Ask Armada conversation can run on your own machine. A thread's new `HarborId` pins every turn to that Harbor, and its `WorkingDirectory` is the folder the captain runs in on the machine that runs the turn (the Harbor's host, or the Admiral host without a Harbor). A leading `~` means that machine's home directory. Both fields are accepted by `POST` and `PUT /api/v1/ask/threads` and by the `create_ask_thread` and `update_ask_thread` MCP tools. On update a null value leaves the field unchanged and an empty value clears it. A Harbor outside the caller's tenant returns 400. While the pinned Harbor is not connected the turn fails with a message naming it instead of running on the Admiral host, and a folder that does not exist fails the turn instead of falling back to a scratch folder. The prompt now tells the captain which machine and folder it is in, so a question such as "what files do you see?" is answered by inspecting that machine. Migration 132 adds `ask_threads.harbor_id` and `ask_threads.working_directory` on SQLite, PostgreSQL, MySQL and SQL Server.

### Performance

- **Mission summaries no longer read every mission in full on SQLite.** A page of `GET /api/v1/missions/summaries` (the Overview's Recent Missions, the Missions list) picks its rows by id first and reads the summary columns of those rows only, and the description, diff and agent output length hints are byte lengths (`octet_length`), read from the record header instead of the whole value. Large diffs and agent outputs stored before later columns made a 10-row page read every mission's text: on one Admiral with 194 missions it took 15 seconds, and the same query on a copy of the schema with 3 MB per mission went from 114 ms to 8 ms. The length hints are bytes on SQLite (characters before).
- **All Activity reads what its time range needs.** `POST /api/v1/history/enumerate` reads mission summaries (not whole missions with their diffs and agent output) for the range's last updates, and leaves out read requests (GET, HEAD, OPTIONS) in the request-history query instead of loading every request and dropping them; `RequestHistoryQuery.ExcludeReadMethods` and `EnumerationQuery.UpdatedAfter` and `UpdatedBefore` (mission summaries) carry those filters on all four database providers. A mission's timeline row describes it by its failure reason rather than its brief. On one Admiral with 551,888 timeline rows the all-time query took 40 seconds.

### Planning

- **A planning session can run on a chosen Harbor.** `POST /api/v1/planning-sessions` (and the backlog's `create_backlog_planning_session` MCP tool) accept `HarborId`: the session's dock is created on that Harbor and every turn runs there. When that Harbor is not connected, or cannot serve the vessel, the session is not created and the error names the Harbor; it never falls back to another host. Without `HarborId`, routing is unchanged (the vessel's preferred Harbor, then any connected Harbor that can serve the vessel, then the Admiral host). The dashboard's planning start form has a **Run on** picker (Automatic names the vessel's preferred Harbor; offline Harbors are listed but cannot be picked) and a **Manage Harbors** link.

### Dashboard

- **Loading shows as loading, never as a default value.** Counts and totals on cards, record counts, table cells, charts, heatmaps, sparklines and empty-state text show a spinner until their first data arrives, instead of `0`, `-`, `0 records` or "No ..." (a value that is 0 after loading still shows 0). Refreshes keep the values already on screen. Shared pieces: `LoadingValue` (an inline spinner for a value), `LoadingIndicator compact`, and a `loading` prop on `DataTable` that shows a loading row and holds back the record count, paged or not. The session check, the health dot and the backlog group counts follow the same rule.
- **All Activity has time ranges**: Last Hour, Last Day (the default), Last Week, Last Month and All Time, as on API Requests; `?range=` picks one.
- **The Overview shows before Recent Missions arrive**: status, runs, voyages and the charts render at once, and the Recent Missions table fills in when its rows load.
- **The API Explorer works without `/openapi.json`**: it lists every route at once from a built-in catalog (`src/lib/apiCatalog.generated.json`, generated from `docs/api-surface-1.0.json` by `scripts/dashboard/generate-api-catalog.py`, which `generate-api-surface.sh` now runs), with path parameters and a JSON body editor, and switches to the server's OpenAPI document for request schemas when it loads. When that document cannot be loaded the explorer says so and keeps working.
- **Usage and activity over time on the Overview**: the API request chart (requests per bucket with successes and failures, last hour, day, week or month) and the token usage heatmap appear under the mission history chart, each linking to its Activity tab. The request chart is hidden for users who cannot read request history.
- **Manage links in the dispatch forms**: Dispatch has **Manage vessels** and **Manage captains** beside its Vessel and Captain Assignments fields; Create Voyage has **Manage vessels**, **Manage pipelines** and a new **Captain** picker that runs every step of every mission on the chosen captain (Automatic keeps normal routing); the planning form has **Manage vessels**.
- The dashboard's routes moved from `App.tsx` to `AppRoutes.tsx`, so the VS Code extension renders the same pages in its editor tabs.

### Fixes

- **Git launches fail without opening a credential prompt.** Shared Git launch settings disable terminal and Git Credential Manager interaction, so unattended commands return an authentication error when credentials are missing.
- Cascade cleanup treats `NotSupportedException` from planning-session enumeration as an empty list, so captain deletion can finish on providers that do not store planning sessions. Other enumeration failures still propagate.
- Resume merge entries left in `Testing` after the processing lease expires. Entries without a start time are also
  resumed; entries with a recent start time remain untouched.
- **Name, instruction, persona, and tier edits skip live model validation when the binding is unchanged.** `PUT /api/v1/captains/{id}` and MCP `update_captain` validate the model only when the merged update changes `Model`, `Runtime`, or `ModelEndpointId`. Create still validates. A binding change that fails validation is not stored. WebSocket `update_captain` does not validate.
- An OpenCode `type=error` event fails Ask, planning, and refinement even when earlier assistant text arrived and the process exits 0. The operator sees a short provider message and the HTTP status when one is present. The response body, headers, URL, and session id stay out of that text. The planning or refinement session stays active. A text event with no error is unchanged. Stderr provider parsing is unchanged.
- **A complete think block in assistant text is removed before the reply is emitted or stored.** The tool loop and plain chat both keep the remaining text for the reply event, the final text, and the final message file. The opening tag must be `think` with a tag boundary, so a longer name such as `thinking` stays. An unmatched tag stays. Text with no complete block is unchanged. The Judge parser is unchanged: one distinct standalone verdict line is a verdict, and two different lines are not.
- `run_process` captures stdout and stderr as UTF-8 byte streams with a separate 100 KB budget for each stream. Long output keeps its beginning and end, and the truncation note reports the number of omitted bytes. The reader keeps a bounded buffer while the process runs; the JSON result envelope is outside the per-stream budgets.
- Command-dependency probes treat shell syntax as syntax. A requested check recognizes `exit`, `return`, `:`, `source`, `unset`, `shift`, `eval`, `exec`, `trap`, `wait`, `local`, `readonly`, `declare`, `ulimit`, `umask`, `shopt`, `esac`, conditional and loop keywords, and `for`/`select`/`case` headers. A command name that is a shell variable is not probed. A program later in the same segment, and a program in a later `&&`, `||`, or `;` segment, is still probed. A missing program remains a blocking `command_dependency_missing` error.
- **A failed voyage is announced as failed.** When the health check settles a voyage, `voyage.changed` and the push title use the status already stored on the voyage. A voyage with a Failed or LandingFailed mission is stored as Failed and announced as Failed. A voyage whose missions finished without a failure is announced as Complete. Cancelling a voyage still announces Cancelled.
- Clear an old failure reason and kind when completion, review approval, or merge reconciliation moves a mission to a success state. Keep new reasons written by later failures.
- Capture the cancellation token before starting the liveness task, and let an old loop remove only its own entry.
  This prevents a stop race from faulting the task on a disposed source or removing a replacement loop.
- Cancelling a merge entry that is already Landed, Failed or Cancelled keeps its stored status. Queued and other active entries still
  become Cancelled.
- Readiness checks split command chains only on separators outside double-quoted arguments. Escaped double quotes keep their quoted span open.
- A workflow command that starts with `NAME=value` was reported as `command_dependency_missing` for that assignment when the value contained `/` or `\`. Readiness now skips the assignment and checks the next command. A name that starts with a digit stays a command name.
- A landed merge-queue entry keeps its mission branch when the policy is `None`, deletes only the local ref when the policy is `LocalOnly`, and deletes the local and origin refs when the policy is `LocalAndRemote`. The vessel policy overrides the global setting. A landed branch that git does not show as contained in the target stays. A cancelled entry loses both refs when git shows that the branch is merged. The queue removes the temporary integration worktree when it finishes an entry.
- A landing preview counts only check runs with status `Passed` as passing evidence. A completed failed or canceled run with exit code zero no longer hides the required-check blocker. Imported check status remains authoritative, while a passed run still counts when its exit code is absent.
- REST and MCP resolve selected playbooks before they store a bare voyage. REST returns the mapped not-found or bad-request response for a missing or inactive playbook. A valid selection is stored after the voyage is created.
- **A `dotnet test` run with several projects reports the combined counts.** Each project prints its own Passed or Failed summary line, and the command prints no combined line. The check summary adds failed, passed, skipped, and total across those lines. Duration is the longest project duration. A TRX, JUnit, NUnit, or Jest artifact still replaces the console summary.
- Additional Architect workers keep the template Worker mode, and cloned pipeline stages keep their matching template stage mode.
- **Ordinary playbooks are not runbooks.** List, read, update, delete, and start-execution apply only when the playbook content starts with the runbook metadata marker `<!-- armada:runbook`. A plain playbook is absent from the runbook list. Read returns no runbook. Update, delete, and start-execution report `Runbook not found.` and leave the playbook row and its content in place. Leading whitespace before the marker does not qualify. A record that starts with the marker remains a runbook.
- **A quoted completion marker does not finish a stage.** `IsUnfinishedWork` treats `[ARMADA:RESULT] COMPLETE` as present only when that text is its own line outside a fenced block, the same rule `ModelProbeScorer.HasWorkerResultLine` already uses. A marker inside a sentence, inside a fence, or with more words on the same line leaves an empty diff on the start commit unfinished. A standalone completion line still counts as finished. The fast no-op length and time limits are unchanged.
- Preserve existing incident links when an objective update, voyage link, or reorder cannot resolve the linked incident. New incident links remain validated.
- GitHub objective re-import keeps `Completed` and `Cancelled` when a merged pull request maps to `Released`. An explicit `StatusOverride` still applies.
- When a process exits with a failure, Armada stores captured output on the failed mission if the mission has no output yet. Existing output stays in place, and an empty capture stays empty.
- Startup cancels each Armada check that is still Running from before this process started. The command died with that process, so the record has no verdict. The summary says so, and an empty output is set to that summary. A check started at or after this process start stays Running. An imported check stays Running. The stored duration is left unchanged.
- **A container stop reaches `ArmadaServer.Stop`.** SIGTERM cancels the runtime's default
  termination and sets the same stop handle as Ctrl+C. The main thread calls `Stop` after
  the wait, then disposes the registration. A platform without SIGTERM still starts. A
  repeated signal does not run `Stop` again.
- MCP `delete_dock` and `delete_event` record `dock.deleted` and `event.deleted` after a successful delete, with the same event name, entity, and message as the REST delete routes. A refused delete records nothing.
- **A full pipe no longer blocks Helm.** MCP client install and remove read standard output and standard error while the client runs. On Unix, `armada server start` sends the Admiral's standard streams to `/dev/null` and releases the process handle without stopping a healthy server. The server build, TypeScript, and Vite steps read both streams while the child runs, then report the child's exit status and standard error.
- REST query values are decoded once before a route parses or filters them. A literal plus sign stays a plus sign. A malformed percent escape is kept, and the route still answers.
- Deleting a custom pipeline clears that pipeline from objective suggestions and from snapshot restore. The next objective read does not write the deleted pipeline id.
- Mission prompts instruct captains to push their branch only for PullRequest landing and for a landing mode the product does not define. Audit and Research prompts do not ask for commits or pushes. Other known landing modes ask for commits without a captain push. Seeding updates an untouched built-in mission rules template that still matches a previously shipped default, and leaves operator edits in place.
- MCP voyage cancellation now broadcasts the updated voyage and cancelled missions to WebSocket subscribers.
- `armada reset` and the wipe path in `armada config init` now keep existing data when they cannot prove the local Admiral has stopped. They poll the local health endpoint for up to 30 seconds and treat every HTTP response, including an error response, as a live process. They delete data only after the endpoint refuses a connection.
- WebSocket `get_mission_diff` reads a Harbor mission worktree through that Harbor's git service when no saved diff file or snapshot exists. A missing worktree or an unavailable Harbor still returns Unavailable. Saved diffs and snapshots keep their existing precedence. REST and MCP results are unchanged.
- A tunnel request applies its deadline to the send and to the response wait. A sender that does not return times out. Caller cancellation stays a cancellation, and the pending response entry is removed when the call ends.
- A voyage whose every mission is cancelled finishes as Cancelled. A settled voyage with a cancelled mission and no completed mission finishes as Failed. A voyage with a completed mission and no failed or landing-failed mission still finishes as Complete, and a voyage whose missions are only WorkProduced still finishes as Complete.
- The dashboard websocket relay removes a receive-loop session by instance before it publishes an error or a close, and the loop's final removal matches that same instance. A frame sent from the error event finds no session. A new session that reuses the proxy socket id during close stays registered.
- Check runs keep captured command output when a local or Harbor command times out.
- A slow WebSocket client no longer blocks event delivery to other clients. Each authenticated connection has a bounded outbound queue and one sender. Broadcasts, CLI permission events, subscribe snapshots, command replies, and errors are queued without waiting for the network. A full queue or a failed send aborts only that connection, so the client must reconnect and refresh its state. Tenant and user filters are unchanged.
- The no-op completion check judges a dock's work from the files changed since the dock start commit (committed, tracked and untracked; scratch files such as backups do not count), so earlier commits on a reused branch no longer count as this dock's work. The diff stored for landing is still taken against the vessel default branch. When the start commit is unknown or Git cannot answer, the check falls back to the stored diff as before; it is never skipped. Audit and Research missions are still exempt.
- Landing previews make every decision from the effective landing mode (the voyage mode for a mission, then the vessel mode, then the server setting, then MergeAndPush), so the expected action, the manual-landing warning and the protected, release and hotfix branch checks match what the landing handler will do. `LandingMode` still reports the mode stored on the vessel, so the dashboard and TUI keep showing Inherited; vessel previews now also return `EffectiveLandingMode`. The inherited-mode warning appears only when neither the vessel nor, for a mission, the voyage sets a mode.
- A merge queue entry whose branch was deleted after its mission's recorded commit already reached the target is recorded as Landed and its mission is completed, the same way a normal landing reconciles them, instead of failing as a merge error and leaving the mission in LandingFailed. Entries without a recorded commit, with a commit that is not on the target, or whose branch still exists keep the normal merge.
- Preparing a dock or merge worktree no longer force-resets an existing local branch to origin, which discarded local-only commits. The branch is fast-forwarded only when it is strictly behind origin; when it is ahead, has diverged or cannot be compared, it is kept as it is and a warning names the local and remote commits. An existing mission branch is now also fast-forwarded when origin has moved ahead of it. Branches checked out in another worktree are still left alone.
- Vessel branch listings read each name from its `refs/heads` path and measure ahead and behind against exact `refs/heads` refs, so a tag with the same name as a branch no longer changes the listed name or the counts. Output that is not two counts leaves them at zero, as a failed comparison already did.
- **Completed voyages record `voyage.completed`.** The shared settlement path (the background voyage check and mission completion) stores one event, in the voyage owner's tenant and user scope, when it changes a voyage to Complete. Failed and cancelled voyages do not emit it, and settling an already-complete voyage does not duplicate it. If the event cannot be stored, the voyage status stays saved and the failure is logged.
- **WebSocket `delete_vessel` stops active captains.** It now cancels the vessel's Pending, Blocked, Assigned, InProgress, Review and Testing missions through the same cancel path as REST and MCP, which stops each running agent first and records one `VesselDeleted` black box entry, instead of only writing the Cancelled status while the agent kept running. A mission whose agent did not confirm it stopped is left unchanged and reported in the result's new `warnings` and `warningCount` fields (the `VesselDeleteResult` shape MCP returns); the vessel is still deleted. Database errors while reading the vessel's missions now return a command error instead of being ignored.
- **Landing-retry events stay in the mission owner's scope.** `LandingService` stamps `mission.landing_retry` with the mission's tenant and user, so the owner's scoped event list shows it and other tenants and users do not. A cancelled write of that event now stops the retry; any other write failure is logged (it was silently ignored) and the retry continues.
- **New captains start idle on REST and WebSocket create.** `POST /api/v1/captains` and WebSocket `create_captain` now reset every server-owned operational field a client sends (`State`, `ProcessId`, `RecoveryAttempts`, quarantine, heartbeat and process-alive times, `ModelProfileId`, and the creation timestamps), as they already did for the active mission slots and session. A captain created with `"State": "Working"` or a stale `ProcessId` no longer looks busy or gets its process signalled. Configuration fields are kept, including `MaxConcurrency`, the usage capture settings and `Active`. MCP `create_captain` already built a fresh captain and is unchanged.
- **Cancelled local check and Definition-of-Done commands stop their process.** When the caller cancels, a local check run and a local Definition-of-Done phase now kill the command's process tree and rethrow the cancellation, instead of leaving the command running (a cancelled gate phase was also misreported as an Infra failure). Runtime detection reports a runtime as unavailable, and kills the probe, when its `--version` probe does not exit within five seconds; before, a hung probe counted as available.
- **Cancelling a mission stops its Definition-of-Done command.** The gate's build and test commands ran with no link to their mission, so a mission cancelled while its gate ran left the command running and could then be marked Failed by the gate or landed. `CancelMissionAsync` now stops the mission's running gate through the new `IMissionService.StopCompletionCommands`; the completion then neither fails nor lands the mission, and it stays Cancelled. A gate on a Harbor-hosted dock stops being awaited, but its command keeps running on the Harbor until the gate timeout, because Harbor commands have no remote cancel yet.
- Rescue briefs keep an appended prior-stage handoff. Both the re-implementation brief and the integration brief (for a failed mission that left a commit) keep the first 3000 characters of the task text and the complete prior-stage handoff block. A description without that block keeps the existing 3000-character trim. (#50)
- `armada mcp install` and `armada mcp remove` back up a config file that has comments or trailing commas before rewriting it, to `<file>.armada-backup-<yyyyMMddHHmmss>` (UTC) next to the original, and say in the output that the comments were not preserved and where the backup is. An install whose Armada entry already matches leaves such a file untouched. A file whose top-level value is not a JSON object is refused and left unchanged instead of being replaced with a new object. (#57)
- A deleted objective stays deleted when another user wrote a snapshot of it. Deleting an objective now removes every snapshot of it in the tenant, including snapshots the caller cannot see and tenant-less snapshots a system admin wrote, so the startup backfill and later reads no longer restore it. Who may delete is unchanged: the caller must still see the objective or one of its own snapshots. (#66)
- Judge lens, Affected Case and Spec Conflict headings are recognized when Markdown emphasis wraps the heading marks or the whole name on its own line (`**## Correctness**`, `*Correctness*`, `**1. Correctness**`), and as a bold label with the colon inside (`**Correctness:** looks fine`). Every heading form accepted before is still accepted. A heading whose marks are wrapped in emphasis also ends the preceding section body. (#68)
- The doctor Database check reports a PostgreSQL, MySQL or SQL Server database instead of "Database not found" for the unused SQLite path. It runs a query through the Admiral's database driver with a 5-second timeout and reports Pass or Fail with the provider, host, port and database name. `DatabaseSettings.EffectivePort` (the configured port or the provider default) is not written to settings.json. (#106)
- A check run parses test and coverage results only from artifacts the run wrote. The expected artifact files are stat'ed on the host that runs the command (the Admiral or the Harbor) before it starts, and afterward only files that are new or whose size or write time changed supply results, so a result file left by an earlier run no longer replaces the current output's summary. The comparison uses only that host's own file times, so clock skew between a Harbor and the Admiral cannot drop current results. A Harbor artifact without a reported write time keeps a null `LastWriteUtc` instead of the Admiral's current time. (#109)
- Fix a timestamp with no kind being shifted by the server's local UTC offset when it was written or filtered. Armada stores every timestamp in UTC, so such a value is now marked UTC; a local value still converts to UTC and a UTC value is unchanged. This covers SQLite and SQL Server text timestamps, MySQL's text binding for fleets, vessels, voyages, missions, docks, captains, events, signals, merge entries and the other tables it writes as text, PostgreSQL's event, signal and merge-entry helpers, deployment and objective timestamps and query filters on every provider, mission wait intervals, captain selection history, usage probe times, and request history on PostgreSQL and MySQL (which bound a local time without converting it). Stored text with no offset now reads back as UTC. One shared `UtcClock` helper replaces the per-file conversions.
- Report a gap in the migration ledger instead of ignoring it. Startup read only the highest applied version, so a declared migration below it with no `schema_migrations` row went unnoticed and was never run. Startup now logs a warning that names the provider and every missing version, and keeps running; a version this build does not declare (a retired number, or a row above every declared migration) is not a gap. `GET /api/v1/doctor` gains a thirteenth check, "Migration Ledger", which warns with the same list (scripts that assert the check count need the new number).
- Apply data expiry (`dataRetentionDays`) on PostgreSQL, MySQL and SQL Server as well as SQLite; it ran on SQLite only. Expiry now respects every v1.3.0 link and never deletes an active or recent mission or anything a remaining record points at: mission hierarchy (a live child keeps its parent), rescue originals, captain slots and exclusive sessions, open wait intervals, unfinished merge entries, deployments, incidents, and black box entries and successes that have not expired or are pinned. A voyage is kept with any mission that remains, and a dock with any mission, slot or unexpired black box entry that uses it. Rows are removed links and children first, so SQL Server (no ON DELETE action on `parent_mission_id` or deployments) expires the same graph; check runs keep their row with the link cleared. Two behavior changes: an old original is now kept while its rescue is live (it was deleted and the rescue link cleared), and a failure with black box evidence stays until that evidence expires (180 days by default).
- Keep the newest `objective.snapshot` event of each objective when data expiry runs, even when it is older than the cutoff, so the objective can still be rebuilt; older snapshots of the same objective are deleted.
- Verify a local agent process before stopping it. A local launch now records the exact operating-system start time of the agent process with the mission (migration 131 adds `missions.process_started_pid` and `missions.process_started_utc` on SQLite, PostgreSQL, MySQL and SQL Server). A local stop leaves running, and logs, a process whose id matches but whose start time does not (the agent exited and the id was reused), and the stall, health-check and restart liveness checks treat such a process as exited. Missions launched before the upgrade, and Harbor and in-process launches, keep the existing five-minute launch-time check, so their processes stay stoppable. The match tolerance is `ProcessSupervisor.StartTimeMatchTolerance` (2 seconds).

### Database providers

- **Scoped deletes.** Each SQL Server captain delete clears `signals.from_captain_id` and `signals.to_captain_id` only for captains that match that delete, then deletes those captains, in one transaction. The id delete matches `id`. The tenant delete matches `tenant_id` and `id`. The user delete matches `tenant_id`, `user_id`, and `id`. A delete that matches no captain leaves the captain and both signal references unchanged. A delete that fails because another row still references the captain rolls the signal updates back. SQL Server still cannot declare two `ON DELETE SET NULL` keys from `signals` to `captains`, so this delete nulls the references.
- **A pipeline and its stages are stored in one transaction.** Create, update, and delete write the parent row and every stage row on the connection those methods already open. This is the same on SQLite, PostgreSQL, MySQL, and SQL Server. A failure rolls the transaction back. A failed update keeps the previous stages. A failed create leaves no pipeline row. A failed delete keeps the parent row and its stages.
- Full mission lists and mission summaries apply the `MissionId` filter in global, tenant, and user scopes. Row
  results and totals use the same filter on all four database providers.
- Tenant and user dock lists order by `created_utc` descending. Tenant deletion can now enumerate its docks before it removes them.
- **A damaged objective field is no longer read as an empty list or a default enum.** Non-empty list or playbook JSON that cannot be decoded, and a non-empty objective enum name that is not a defined member, throw `StoredObjectiveDataException` with the objective id and the field name. A single-row read and an enumeration both fail. The stored text stays as it was, so a later update of another field cannot replace it. Empty or null text still reads as an empty list or the existing enum fallback. A numeric enum string that `Enum.TryParse` accepts is unchanged. Refinement-session enum reads keep their own fallback.
- PostgreSQL `TIMESTAMP` parameters bind through `PostgresqlCommandHelper.AddDate` as `timestamp without time zone`. A UTC `DateTime` keeps its clock digits when the session time zone is not UTC, and range filters compare that column. Objective and model-endpoint reads label those clocks `DateTimeKind.Utc`. Text timestamp columns stay text.
- Database reads now fail with the row ID and column name when stored JSON is invalid, so later updates
  cannot replace it with an empty value.
- A model endpoint health probe writes health columns only when the stored update time still matches the row it read. A configuration save during the probe stays as saved. Health history stays capped at 500 entries.

### Dashboard

- Mission delete confirmations and success messages now explain that the action cancels the mission and keeps its record.
- Merge queue delete confirmations predict whether the entry will be deleted or cancelled from its current status. Bulk results report expected outcomes and failed requests separately.
- The Server page keeps a field you have edited when its timer reloads settings or when you save another section. A field you have not edited takes the new server value. The reload button still replaces unsaved edits.
- The token usage page shows an error and a retry control when the summary request fails. A successful response with no usage still says the time range is empty. A failed load for a new filter does not keep the previous filter's chart.
- A dashboard detail page keeps the record for the route that was requested last. Mission, captain, vessel, fleet, voyage, dock, and event pages clear the previous record when the route changes and show the loading state until that route's request returns. A refresh of the same record does not apply an older response. Mission and voyage refreshes keep the current record on screen.
- **Filter signals by signal type.** The Signals page sends its selected type as `signalType`, which matches the server's signal filter.
- The backlog item editor keeps unsaved edits when a live update arrives. A reload action applies the newer server copy. A form with no unsaved edits still takes the update.
- Dashboard planning and refinement transcripts keep the reader's position when new streamed text arrives.
- An open check run reloads when that run changes, without replacing the page with a loading message. When the comparison page contains fewer runs than the total, the page says how many runs it searched.
- Home reload follows the selected auto-refresh interval, so None stops the extra 30 second home reload. A refresh that arrives during a load runs once after that load, and the mission history chart reloads with it while keeping the history already on screen.
- Events, Memories, Merge Queue, Missions, Request History, Signals, and Voyages ask the server for one page. When rows expire, are deleted, or a filter leaves the requested page past the end, the list moves to the last page that still exists and loads that page. The empty page is discarded. Rows from the previous successful page stay until the valid page returns. A response for an older page leaves the newer page in place. An empty list stays on page 1.
- Workspace context editors save project context, style guide, and model context through PATCH /api/v1/vessels/{id}/context. This keeps the vessel name, repository URL, landing settings, auto-land settings, and Definition-of-Done values. Full vessel form saves use PUT.
- A dashboard notification for a deployment, an objective, or an incident opens that record. The notification stores the event time when the event time is usable. It stores the browser time when the event has no usable time.
- The check run page clears the previous run when you open a different run, and shows the error when that run cannot be loaded. A reload of the same run keeps the run on screen.
- The Needs You badge runs one inbox read at a time. The throttle starts when the read starts, so a slow or failed read does not start another read for socket activity inside that window. A failed read keeps the last count.
- The Server page copies Codex MCP configuration as a TOML table for `~/.codex/config.toml`. The HTTP url ends in `/mcp`. The stdio block sets `command` and `args` for `armada mcp stdio`.

## v1.3.0 (2026-11-06)

v1.3.0 has two marquee features: **parallelization and concurrency**, and **out-of-the-box fleet actions for common repository tasks**. Concurrency improvements keep more independent work in flight with bounded capacity: vessels limit parallel voyages and missions per voyage, captains run several missions in slots, architects split work into a hierarchy of small missions with owned files, every wait is recorded with its reason, and usage-based captain selection routes work by account headroom. The release removes the single-mission captain and vessel fields with no deprecation period; read **Breaking changes** below and back up before upgrading. The default fleet action catalog provides ready-to-run performance reviews and fixes, code cleanliness and cleanup, security and vulnerability checks, and license compliance checks, alongside build, test, lint, dependency, and documentation tasks.

### Breaking changes

- Remove `Captain.CurrentMissionId`, `Captain.CurrentDockId`, `Vessel.AllowConcurrentMissions` and Helm `--allow-concurrent`, as explicitly approved for v1.3.0. Use `ActiveMissionIds` and mission-owned dock/process fields, and the numeric vessel limits. Old vessel inputs and the CLI flag return migration guidance. Captain process IDs are reserved for exclusive sessions. Keep agent Testing hints informational so live execution never disappears from slot accounting; migrate existing live Testing jobs safely. Halt voyage siblings through their individual owned processes, preserving unrelated work on the same captain.
- Migrations 119–121 preserve active execution/session ownership and separate rescue provenance from hierarchy. MySQL resumes partially applied final migrations. Restoring the pre-upgrade backup is required before downgrading. See [upgrade guidance](docs/UPGRADING.md#v120-to-v130).
- Deprecate the `VesselConcurrencyLimit` blocker reason (kept only so stored events read) and architect plan `dependsOn` (read as `parent`); see [DEPRECATION.md](archive/DEPRECATION.md#active-deprecations). Both are removed in 2.0.
- Helm rejects unknown options and stray arguments (strict parsing) instead of ignoring them; such commands now exit non-zero before contacting the Admiral.

### Fleet actions: built-in catalog, follow-up runs, and report-only actions

- 25 built-in fleet actions (20 new) seed into every tenant at startup: Repository status report, Update a specific dependency, Upgrade runtime or framework, Standardize repository files, Sync docs with code, Run tests, Fix failing tests, Improve test coverage, Lint, Fix lint findings, Code cleanliness review, Remove dead code and unused dependencies, Performance review, Apply performance fixes, Vulnerability audit, Fix vulnerable dependencies, Outdated dependencies report, Secrets scan, Security review and License compliance, alongside the existing five. Build, Add a test project and Update outdated dependencies changed; a tenant's copy is upgraded only when nobody edited it (it still matches the earlier shipped definition), and deleted built-ins stay deleted. See [docs/FLEET_ACTIONS.md](docs/FLEET_ACTIONS.md#built-in-actions).
- Applicability checks: `ApplicabilityCommand` / `ApplicabilityCommandWindows` run in each working directory before a target executes or dispatches; a non-zero exit skips the vessel with the new reason `NotApplicable`. "Update a specific dependency" uses one so only vessels whose manifests mention the package get a captain. Actions with a check require tenant admin.
- Report-only Mission actions: `MissionMode` `Audit` or `Research` dispatches each mission read-only on the Worker-only pipeline with landing mode `None`. Every Mission target now records the captain's final message (the report, for report-only actions) on `OutputText`; the dashboard and TUI show and download a run's reports together.
- Follow-up runs: `FromRunId` and `FromTargetStatuses` (default `Findings` and `Failed`) on the run request target an earlier run's vessels instead of `VesselIds`, so a fix action runs only where its scan found something. Available over REST, MCP `run_fleet_action` (`fromRunId`, `fromTargetStatuses`), the dashboard and TUI **Follow up**, and `armada action run --from-run` / `--from-status`. `armada action run` also gains `--input name=value`.
- `package` input type: a shell-safe package identifier, so a package name can go into a command. `{{vessel.buildCommand}}` falls back to the repository's build script or the ecosystem default; new `{{vessel.outdatedCommand}}` and `{{vessel.licensesCommand}}`. A Command that references an ecosystem command that resolves to nothing is skipped with `NoMatchingEcosystem`. `OutputParser` `auto` picks the parser matching the vessel's audit command. A Command without a parser stores its exit code and output tail as `ScanSummary` for `{{scan.summary}}`.
- Fix fleet actions with inputs failing on .NET 8: the package-identifier pattern exceeded .NET 8's regular-expression automaton limit, so the validator failed to initialize.
- Migration 122 adds `applicability_command`, `applicability_command_windows` and `mission_mode` to `fleet_actions` and `fleet_action_runs` on SQLite, PostgreSQL, MySQL and SQL Server.

### Concurrency limits and mission hierarchy

- Enable Serialize overlapping missions by default for new vessels across the model, REST/MCP, Dashboard and TUI creation paths. Explicit opt-outs and existing stored values are preserved.
- Add shared numeric bounds and runtime-specific captain default helpers (CLI runtimes, including pi: 1; ApiEndpoint and Mux: 4). Add the `Concurrency` settings-file group, normalize cross-field defaults after JSON binding, and report adjusted values when loading or saving configuration.
- Clamp the existing global `MaxConcurrentMissions` setting to 0..10000. Zero remains unlimited; negative values become 1 instead of preventing startup.
- Align .NET projects, product version, Dashboard, Mobile, VS Code extension, and development compose tags to 1.3.0.
- Add persisted `MaxParallelVoyages` and `MaxParallelMissionsPerVoyage` vessel limits, migration 117 for all four providers, and conservative 1/1 or unlimited backfills from the previous flag. New vessels default to 1/4; zero means unlimited.
- Serialize admission check/claim across dispatch entry points, enforce the global mission cap at assignment, retain voyage slots through review/landing, and report the holding missions with `VesselVoyageLimit` and `VoyageMissionLimit` explanations.
- Expose numeric limits in Dashboard, Mobile and TUI vessel forms, setup wizards and detail views, plus REST and MCP. Add a model-free HTTP/git/process end-to-end scenario and a 50-request dispatch race test.
- Add multi-mission captains: runtime defaults (CLI 1, ApiEndpoint/Mux 4), atomic durable mission slots in migration 118, per-mission heartbeat/recovery, independent completion/cancellation and restart/Harbor reconnection. Read-only active mission IDs/counts accompany capacity editors in Dashboard, Mobile and TUI and REST/MCP/WebSocket fields. Lowering capacity preserves running missions; planning/refinement remain exclusive.
- Complete migrations 119–121 across SQLite, PostgreSQL, MySQL and SQL Server: add mission metadata and indexed wait storage, separate rescue linkage in storage, mission navigation and black-box evidence, preserve running processes and exclusive sessions during upgrade, and remove the legacy captain pointers and vessel boolean from storage and all clients. Reject removed vessel/Helm inputs with migration guidance. See [testing instructions](docs/CONCURRENCY_TESTING.md).
- Add mission hierarchy execution: a child waits for its parent with `ParentNotFinished`, the first child continues the parent's branch and later children fork from its head, a failed parent cancels its Pending descendants (`ParentFailed`) and restarting it restores them, and the merge queue lands a child only after its parent. Voyage dispatch accepts `Key`/`ParentKey` to build a tree in one call; REST and MCP validate parents (same voyage, no cycles, depth limit) and purge refuses a parent with unfinished descendants unless `cascade=true`.
- Add mission wait telemetry: every admission attempt records the gate a Pending mission waits on in `mission_wait_intervals`, and assignment stamps `ReadyUtc`/`AssignedUtc`. New metrics cover slot wait, queue time, wait per gate, admission lock wait, starving missions and captain/vessel slot usage, with a provisioned **Armada Concurrency** Grafana dashboard. See [TELEMETRY.md](docs/TELEMETRY.md#mission-wait-time).
- Architect plan contract v4: missions name a `parent` (only when they need its code), `ownedPaths`, `readsPaths` and an optional `branchStrategy`. Plans whose parallel missions own the same files are rejected with a repair message naming both missions; v3 plans only warn, and `dependsOn` is read as `parent`. Slices become children of their parent slice instead of depending on its last stage, so a parent now lands before its child continues its branch. Prompts favor small missions with disjoint files: new Architect and Worker briefs, a merge-conflict section that names the mission's owned paths and those of missions running alongside it, Ask Armada splitting guidance, multi-mission planning drafts and suggested slices from objective refinement. Untouched built-in templates upgrade at startup; edited ones are kept. After each stage Armada checks the changed files against ownership and records `OwnershipViolation` as a warning. See [PERSONAS_GUIDE.md](docs/EMPLOYEES_GUIDE.md#principal-architect-architect).
- Add mission tree, wait and concurrency reads: `GET /api/v1/voyages/{id}/tree`, `GET /api/v1/missions/{id}/waits`, `GET /api/v1/vessels/{id}/concurrency` and `GET /api/v1/metrics/concurrency`, with MCP `voyage_tree`, `vessel_concurrency` and `mission_status includeWaits`, Helm `voyage tree` and `vessel concurrency`, and `Armada.Client` methods. Mission enumeration filters by `parentMissionId`, `rootsOnly` and `waitingGate`, captain enumeration by `maxConcurrency`, and concurrency metrics by `vesselId` or `captainId` (waits are attributed to the captain that takes the mission). REST voyage dispatch now honors `Key`, `ParentKey` and `BranchStrategy`, MCP `create_mission` and Helm `mission create --parent` set a parent, and restarts list the missions they re-pended in `RestoredMissionIds`. The `Concurrency` settings group is editable through `PUT /api/v1/settings` (only sent members change, values clamp, `ExpectedConcurrencyRevision` guards stale writes). WebSocket clients receive `mission.waiting_gate_changed`, `mission.starving` and `concurrency.limit_exceeded`. See [REST_API.md](docs/REST_API.md#v130-mission-tree-waits-and-concurrency).
- Dashboard, TUI and Mobile views: a voyage Mission Tree (logical missions indented under their parent with pipeline stages, branch markers and the running count against the per-voyage limit), mission Wait Time and Children, vessel Concurrency (voyage slots, slot wait over 24 hours and 7 days, waiting missions), an Activity > Concurrency tab with slot-wait charts in the dashboard, the Voyage Create parent picker, branch choice and owned paths, and a setup wizard question "How many missions should run at once?" that creates that many CLI captains or one endpoint captain with that many slots. Wait detail codes read as words, and launch backoff is labeled "Automatic retry".
- Mission create does less git work per request: fetches of one repository run one at a time and a caller that waited while a newer fetch ran reuses it, and the dispatch advisor reuses each active mission's branch paths for 30 seconds, so a burst of creates on one vessel reads each branch once.

### Usage-based captain selection

- Usage-based captain selection ([plan](archive/USAGE_BASED_CAPTAIN_SELECTION_PLAN.md), [operator guide](docs/usage-selection/OPERATIONS.md)): shared-account headroom, deterministic routing strategies, atomic reservations and durable decision history, with Observe/FirstAvailable as the default and Enforce opt-in. The executable headroom policy, typed settings and evidence fixtures are described in the [baseline and contract review](docs/usage-selection/BASELINE_AND_CONTRACT.md).
- Add usage-selection storage foundations (migrations 123/124): structured tenant-scoped decision history, captured policy/strategy evidence, guarded reservation lifecycle and atomic Observe-mode slot/history writes. Add configurable FirstAvailable, MostRemainingAllowance and MostUsedAllowance policy strategies; settings-file contracts default to Observe/FirstAvailable.
- Preserve mission ownership in PostgreSQL/MySQL mission reads, preventing read/update and verification repair from dropping the owning user. Add shared-provider regression coverage.
- Add opt-in usage-policy enforcement with atomic mission/slot/decision/account reservation writes on all four database providers, fresh evidence and revision rechecks, six-decimal conservative accounting, and credential-host placement pinning. Track unresolved usage from Disabled and pre-upgrade executions without fabricating selection history; settle only against a verified post-execution active capture. Migration 126 adds this operational uncertainty ledger and internal execution correlation. Algorithm `usage-bands-v2` puts known eligible captains before explicitly permitted unknown usage within routing tiers.
- Preserve selection evidence across raw capture pruning/restart and test authenticated retained reads. Make preview honor placement policy and retry backoff without writes; label preview choices Proposed, and keep translated status cells visible on phone layouts.
- Add mobile mission selection inspection with shared native controls: recorded/runtime model provenance, paged captain comparisons, filtered history, retained JSON, read-only preview reasons and permission-loss clearing. Pause polling off-screen/background; synchronize native/TUI API parity inventories.
- Add a shared-control mission selection card with recorded versus runtime-reported models, a three-column captain comparison, paginated/filterable history, safe retained-captain links, polling and read-only preview. Add `armada mission selection`, typed Core-client reads, and scoped MCP `enumerate` decision/candidate types. Share semantic English messages across web/native and translate the new dashboard strings in all eight supported non-English locales.
- Add live configurable captain-selection strategies with optimistic revision checks, environment-override metadata and recoverable settings-file persistence. Record Observe decisions atomically with actual slot claims; add tenant/owner-scoped REST/MCP history and preview, SDK reads, intended/reported model separation and bounded conservative shadow-estimate reconciliation. Add migration 125 for historical display evidence/current attempt correlation and translated Dashboard Server settings controls. Enforce is now opt-in; see the admission and mission-inspection additions below.
- Complete the captain-selection client surfaces (U4): `captain-selection.changed` WebSocket invalidation, the TUI mission Captain Selection tab, Mobile recovery permissions and live reload, `armada mission selection-recovery`, `mission.selection_waiting` events and the `selection_blocked` Needs You kind, native TUI/Mobile selection settings, and Armada reservation estimates shown beside observed usage. Postman covers every selection route and the settings revision flow.
- Add captain-selection telemetry (U5): bounded decision, wait, Observe divergence, stage latency, admission outcome, reservation state, reconciliation, cooldown, persistence-failure and retention instruments with `selection.<stage>` spans, plus a provisioned **Armada Captain Selection** Grafana dashboard linked from External services. See [TELEMETRY.md](docs/TELEMETRY.md#captain-selection).
- Apply `UsageSelection.DecisionRetentionDays` on every database provider. The ledger supported pruning but nothing scheduled it, so history grew without bound; it now runs with data expiry in bounded batches and keeps decisions with open reservations or running missions.
- Track fixed-window reset generations. Claude, Codex and Gemini windows with an absolute reset are declared `Fixed`; their reservations carry a `fixed:<reset minute>` generation, and ended old-generation debt closes once a fresh post-reset capture shows the next generation. Rate-limit headers are `Rolling`; everything else stays on conservative continuous accounting. The reservation reconciler now reads each policy, account and captain once per batch.
- Seed 2,000 captain-selection decisions in `perf-baseline.sh` and measure the selection summary, history, detail, candidates and preview routes and latest usage.
- Add a black-box admission benchmark (`src/Armada.Benchmark`, `benchmarks/`) that compares Disabled, Observe and Enforce over REST with a 20% p95 budget and a capture-aware accounting check.
- Fix captain-selection issues found in a simulated-user session ([report](docs/usage-selection/SIMULATED_USER_SESSION.md)): malformed JSON on selection routes returns 400 instead of an HTML 500; a partial `UsageSelection` group on `PUT /api/v1/settings` changes only the members sent instead of resetting the rest; history filters reject unknown values; captures with whole-second timestamps now settle ended work (reservations could stay unsettled indefinitely); admitted decisions record `SelectedByRouting`, `AuthorizedFallback` or `AuthorizedReserveException` when those chose the captain.
- Act on the owner's decisions for the simulated-user findings: decisions store the candidates that explain them and count the rest by reason (migration 129), so admission over 1000 captains no longer writes thousands of rows; selection routes use PascalCase and the standard error envelope; mission create always returns the Mission with an `X-Armada-Warning` header when it waits; JSON binding errors name the field and accepted values; Helm writes errors to stderr with the server's message; viewers see a permission notice on Server settings; automatic retries are recorded as `Redispatch` and take over their earlier no-work attempt's reservation; a deleted captain's reservations settle from a fresh capture of the same account; pinned waits suggest the recovery permissions that would help; the SQLite default tenant's timestamps are stored and read as UTC (migration 130); Dashboard times name their zone and usage tables show captain names. See [UPGRADING.md](docs/UPGRADING.md).
- Mission create returns once the mission is admitted and provisions the dock and launches the agent in the background. Creates no longer queue behind other missions' per-repository git work (about 15.6 s each at 16 concurrent clients before).
- Add an enforced 200-mission stress test and a fleet-action fan-out test where the protected reserve is the binding limit: concurrent admission fills each account exactly to its reserve and never past it.

### Scheduling admission

- Bind mission instructions, live REST/MCP diffs and completion capture to the recorded mission dock. Remove captain/branch worktree guesses, enforce dock scope, preserve saved snapshots, and keep sibling assignments intact. Dashboard mission diff viewers now show read failures instead of reporting “No modified files.”

- Atomically reserve captains for exclusive planning/refinement sessions before provisioning. Guard runtime updates, recovery and release by session ownership, preserve newer work during losing creation or late stop/cleanup, and resolve waiting-card links from the recorded owner. Ordinary captain edits cannot acquire or erase a session reservation.

- Unify captain selection for dispatch, read-only waiting diagnostics, stuck-admission preflight and launch retry checks; reuse the eligibility predicate for verification repairs. Resolve voyage preferences without writes during diagnostics, preserve persona/default/strict routing, report full eligible captains even when unrelated captains are free, and explain ineligible spare slots on working captains. Add parity and retry-backoff regressions.

- Extend capacity observation to global, runtime and shared endpoint usage, reusing admission accounting and an artifact-free atomic global count. Aggregate observations are global-admin-only; mixed alias limits stay unknown rather than being called admission bugs. Add bounded three-opportunity stuck-admission observations with full preflight, deferral/version guards, scoped events and metrics; monitor routing never persists preferences or claims work. Endpoint events link to the existing configuration editor. Fix event payload contrast in dark mode using the dashboard theme colors.
- Release captain execution capacity while stage checks queue/run, retaining durable verification ownership for restart recovery. Verification missions no longer appear in active execution IDs/counts; successful checks complete without reclaiming capacity, while repairs re-enter current admission gates and reuse versioned persisted evidence when waiting. Preserve sibling assignments, recall/cancellation and exclusive sessions. Add a translated Dashboard explanation and verification lifecycle regressions.
- Add health-tick captain/vessel capacity monitoring after durable slot reconciliation. Share sticky voyage grouping with admission; log and persist scoped `concurrency.limit_exceeded` events with bounded `gate`/`cause` metrics. Observed limit reductions drain without preemption; uncertain startup/edit ordering stays unknown. Unchanged observations are deduplicated and deleted entities lose their baselines. 
- Serialize vessel gates per vessel, then shared global/runtime/endpoint/captain claims with a fixed lock order. Both waits are bounded; timed-out requests retry on the next cycle and increment `armada.admission.lock_timeouts` by gate. Idle registry entries are removed, and neither lock is held while provisioning docks or launching processes.
- Spread equivalent work across eligible captains with fewer occupied slots while preserving explicit captain selection, persona preferences, priority classes and tier routing. Add lock isolation/cleanup and 200-mission mixed-limit regression coverage.

### Waiting diagnostics and remedies

- Share dependency/handoff and integration readiness checks between dispatch and waiting diagnostics before any slot is claimed. Failed integration summaries now correctly name the configured Blocked or Cancelled transition. Add dependency-state, handoff and single-slot integration progress regressions.
- Share running branch/broad-scope safety decisions between dispatch and waiting diagnostics, and reuse the exact runtime/endpoint admission filter. A free captain behind a saturated runtime or endpoint now reports `RuntimeMissionLimit` or `EndpointMissionLimit`; disabled, unhealthy and circuit-broken endpoints report `EndpointUnavailable`.
- Add bounded `Advice` next steps to REST mission reads and MCP `mission_status`. Suggestions use occupied capacity, preserve running work after a limit reduction, never suggest unlimited or exceed hard ceilings, and suggest adding CLI captains instead of raising their parallelism. Readers without global-admin privileges receive explanation text without configuration actions.
- Show compact next steps in the Dashboard's waiting card, with direct links into existing vessel/captain/endpoint edit forms. Mobile and TUI display the same explanations. Existing breadcrumbs and card spacing are retained. Advice links match the action buttons’ height, and the captain detail editor now uses the same modal sizing as the Captains list editor.

### Background task feedback

- Remove the Dashboard’s Jobs tab/page and command shortcut. Preserve old Jobs bookmarks by redirecting to Events; route ongoing imports and health work to their existing views, and keep routine usage probes out of the header indicator.
- Record terminal job outcomes in Events and actual failures as Error signals. Add scoped, paged `background_job_failed` interventions to Needs You; retries supersede old failures, and routine captures, cancellations and expected configuration discards do not become action items. Keep job APIs for workflow polling/cancellation.
- Keep Captain Usage’s account-scope guidance in an accessible About usage control beside the filters, with a compact Coverage indicator when applicable. Remove the legacy membership/correlation notice and visible chart-interaction instructions from this page. Preserve other coverage messages and chart keyboard/screen-reader instructions.

### Usage chart clarity

- Consolidate Usage Overview and Account Limits into **Captain Usage**: charts first, current account limits at the bottom, shared identity filters and page refresh. Preserve old account-limit bookmarks and provider-history links, and update the shared breadcrumb/tab labels.

- Label Activity’s account usage views to explain that captain-reported usage may include direct Claude Code, Codex or other harness activity outside Armada on the same provider account. Keep the note on Captain Usage, with translations for every supported locale.

- Remove the unlabeled 75% and 90% horizontal threshold guides from Limit utilization. Use compact provider/window legend names, with stable source numbers when accounts or hosts would otherwise be ambiguous. Account/host details remain available on hover, in point tooltips and in the data table.

### Activity refresh controls

- Add the shared rotating-arrow/success-check refresh button to Activity > Captain Usage and Token Usage; standardize the token heatmap's local refresh control too. The remaining Activity tabs already expose the same control through their tables.
- Refresh overview charts, filter choices and the selected mission bucket while preserving URL filters, draft filters and selection. Token Usage refreshes totals, both charts, the heatmap and captain choices without resetting its range or filters. Loading feedback follows the requests, failures remain retryable, and stale responses cannot replace newer data.

### Dashboard navigation

- Move breadcrumb placement into the shared layout for every page, with one renderer, consistent Dashboard/hub ancestry, canonical collection links, loaded entity labels, and cleanup on navigation. Keep the trail visible during lazy loading and use the actual visible hub tab for role-gated views.
- Audit every dashboard page and route. Remove unused router page loaders and the orphan legacy Settings page; expose its account usage-capture controls on the active Settings page. Retired list URLs retain filters and navigation state, and unknown URLs show a recovery page.
- Add route/module/link inventory and rendered breadcrumb regression checks. See [dashboard navigation](docs/DASHBOARD_NAVIGATION.md).

### Installers

- Windows and macOS now get a CLI installer, so `armada` (with `armada tui` and the embedded Admiral, `armada server start`) installs without the .NET SDK: `armada-<version>-win-<arch>.msi` (channel `wix-cli`) installs `armada.exe` under Program Files and adds it to the system PATH, and `armada-<version>-osx-<arch>.pkg` (channel `pkg-cli`) installs it under `/usr/local/lib/armada` with `/usr/local/bin/armada`. With Harbor and the server installers, every platform now has native installers for everything that runs on a developer machine.
- The Linux Harbor `.deb` and `.rpm` now depend on the X11 client libraries and fontconfig the Harbor window loads (`libx11-6`, `libice6`, `libsm6`, `libxext6`, `libxrandr2`, `libxi6`, `libxcursor1`, `libxfixes3`, `libfontconfig1`, or the Fedora equivalents), so installing the package installs them instead of Harbor starting without a window.
- Fix the release workflow failing on Windows before packaging anything: the Publisher preflight reported `signtool` as missing when no Windows certificate was configured. `signtool` is now required only when the certificate secret is set, and is reported as skipped otherwise.

### Fixes

- Fix captain evaluation battery results listing in a different order on MySQL and SQL Server than on SQLite and PostgreSQL when several results share a timestamp. The id tie-break now compares ordinally on every provider, so pages are stable and identical across providers.

---

## v1.2.0 (2026-10-29)

### Anchor features

- **Captain usage checks and monitoring.** Check a captain's account usage on demand, configure recurring capture, and monitor reported account limits, utilization, and reset windows over time. The captain detail page exposes **Capture now** and capture settings; the Account Limits view brings the reported usage together for monitoring.
- **Model fit-for-purpose evaluation by persona.** Evaluate how well a captain's model suits given personas and workloads before assigning it work. Quick probes check runtime behavior; Full evaluations run selected battery packs for selected personas and produce per-persona outcomes and a report. Start runs from Captains or a captain's Evaluations page, then open in-progress or completed results to inspect the evidence.

### Release overview

v1.2.0 adds the mission and voyage black box: every failure writes an entry that says where, how and why it
failed, which missions and files it collided with, and how to recover, with a FIX THIS brief for any coding agent (see
the black box sections below). It also adds pi (pi.dev) as a first-class captain runtime, with Armada MCP, Approve in Armada and Refuse support (see
its section below). Model evaluation records how well each model does the work
it is given. Every stage attempt is recorded as a stage outcome with its provenance (runtime version, model
digest, escalation record) and a suspected cause; Quick probes give a captain or model endpoint a probe-only
**Evaluate**; the fixture battery runs data-defined task packs (starting with C#) through real dispatch; and handoffs
are delivered with their reader in mind. The release also improves captain usage visibility and management, and adds
mobile interfaces for the new surfaces. Since v1.1.0 was cut it also includes the `ExcludeReviewAuthorsFromJudge`
setting, Quick probes, and the fixture battery with its C# pack. Schema migrations 96 to 116 apply automatically at
startup; see [UPGRADING.md](docs/UPGRADING.md#v110-to-v120).

### Captain usage history and operations

- Commit observations, latest account state and durable captain links atomically on
  all four database providers. Persist capture intervals/context, recover missing
  projections during migration 116, and retain original observations after restart
  without an implicit 24-hour cutoff on latest reads.
- Match Account Limits to API Requests: collapsible Filters card, immediate dropdown
  filters, Reset, shared refresh/auto-refresh controls, persisted page size, column
  selection, backend sorting and query timing.

- Complete account usage contract documentation and variable-driven Postman read,
  enumerate, capture and error examples; declare host/account filters in MCP.
- Preserve hourly quota history before raw pruning in atomic provider transactions.
  Retain numeric weights, failure gaps and original observation times; expire
  ninety-day rollups and inactive metadata, and clean usage history on tenant deletion.
- Add bounded usage metrics/spans and the Usage Grafana dashboard. Bundled compose
  now exports through an OpenTelemetry collector to Prometheus, Tempo and Loki.
  Set ARMADA_GRAFANA_ADMIN_PASSWORD before starting the bundled stack; observability
  browser ports bind to loopback. Existing standalone telemetry settings remain valid.
- Align native Account Limits links and provide dashboard-home observability links.


### Readable usage labels

- Captain state cells separate the state badge from the eligibility label with explicit spacing and show Active or Inactive. Shorten the weekly usage label to Weekly.

- Captain usage cells show clearly separated text such as "96% used · Weekly" with consistent severity colors in both themes. Fix shared table-link CSS overriding their layout.
- Humanize provider window identifiers across the captain card, account limits, charts and mobile views. Codex windows use their reported duration; missing durations remain primary/secondary limits rather than assumed periods. Preserve model-specific scope and raw API filter values.

### Idle captain usage capture

- Save a credential Harbor on the captain, independently of mission placement. Capture requests with an explicit HarborId save that choice for subsequent scheduled reads; dashboard, TUI and mobile editors expose it. Null keeps automatic dock/standalone resolution.
- Validate host ownership within the captain's tenant, retain the selected host while disconnected and reject disabled hosts. Unresolved host selection is now a distinct conflict with recovery guidance rather than a misleading offline error.
- Manual first capture bypasses scheduler startup jitter, while observed cooldowns, provider backoff, single-flight and persisted leases remain enforced.

### Dashboard styling

- Style captain evaluation navigation and downloads as shared action buttons. Align evaluation metadata, history, battery results, filters and pagination with dashboard spacing, status colors and responsive tables.
- Reuse shared badges, cards and responsive form layouts on pipeline, dock, event, inbox, skill and project-profile pages; style check output with aligned line numbers and bounded scrolling.

### Captain account usage (phase 6)

- Account usage capture and the Claude/Gemini PTY fallback now default on. Missing/null values inherit on; explicit false and Disabled mode opt out. Native TUI/mobile views show account/host limits, capture state, settings and expiring cooldowns.
- **Upgrade action:** migration 113 resets existing captain capture flags to unset. Settings files without `UsageCapture.DefaultsRevision: 2` reset `Enabled` and `AllowPtyFallback` once. This also resets opt-outs saved by earlier v1.2.0 builds; turn capture or PTY fallback off again after upgrading if required.
- Add host-local Claude OAuth and Gemini Code Assist quota readers, bounded enumerate forms, collection declarations and seven-day raw snapshot pruning. Unsupported and missing-auth sources never fabricate utilization. Hourly rollups retain quota history before raw snapshots are pruned.


### Captain usage dashboard prerequisites

- Add an authenticated latest-usage `captainIds` batch filter for 1..100 distinct
  tenant-visible captains. Filter before account paging, preserve shared accounts,
  and reject invalid batches or foreign IDs. This supports batched captain usage reads in the dashboard.

### Account usage query and public surfaces (Phase 4)

- MCP `capture_captain_usage` called without its required `captainId` (empty
  or absent `arguments`) now answers a JSON-RPC invalid-params protocol error
  (`error.code` -32602, `error.data` `{ tool, argument }`) instead of an
  `isError` tool result. `McpRequiredArgumentGuard` wraps the MCP library's
  `tools/call` dispatcher only for the usage tools listed in
  `McpUsageTools.ProtocolRequiredArguments`; every other call, wrong-type
  arguments and every other tool keep the previous behavior. The schema still
  declares `captainId` required.
- `armada mcp stdio` installs the same guard, so an initialized stdio session
  also answers `capture_captain_usage` without `captainId` with JSON-RPC
  -32602 (it previously returned `result.isError`) and keeps serving later
  calls. Live regressions: `E2E.UsageMcpTransportParity` drives the real Helm
  stdio process and an HTTP session through the error and a recovery call.
- Tests: `E2E.McpTool` `ToolsList_ContainsAllExpectedToolNames` follows the
  paginated `tools/list` cursor; the new `capture_captain_usage` tool had moved
  `get_release` onto the second page.

- Add tenant-scoped account snapshot/latest queries, bounded limit/token series,
  completion-time mission drill-down, and capture receipts across REST, MCP and
  Armada.Client. Preserve shared-account ownership and nullable attribution.
- Declare authorization for the new routes/tools, allow read-only usage status in
  Ask, and publish committed usage notifications only within the owning tenant.
- Extend the local REST/MCP/WebSocket documentation and reusable Usage Postman
  requests without changing collection authentication or publishing a workspace.

### Captain Active setting

- Add persisted captain `Active` eligibility (default true, including migration of existing rows) across REST, MCP, Dashboard, mobile, TUI, Helm and the legacy web UI. Disabled captains cannot accept new work; runtime State and in-flight work are preserved. Operational snapshots cannot overwrite an Active configuration edit.
- Align Dashboard captain auto-approve and Active checkboxes with the inline form convention, preserving keyboard focus and wrapping labels on narrow screens.


### Recovery validation

- Restarting a verifier stage that failed on a blocking product defect (for
  example a Test Engineer whose block exhausted the automatic rework budget)
  now sends the work back to its Worker as an operator-approved rework round,
  followed by a fresh verifier, instead of re-running verification against the
  unchanged product code. The failure's remediation text names that restart.
  Previously the black box recovery `bbx-rev-002.restart` restarted only the
  verifier, which could never correct the product and blocked again.

- Recover preserved AC2 and model collection bounds together. Harbor launches clear inherited MCP
  credentials unless the request supplies a scoped binding. Alert evaluation reports complete counts
  beyond its response caps; scorecards report revision truncation and retain compatibility pooling
  through omitted historical bridges. Add boundary regressions and document the limits.

### Captain usage capture phase 3: runtime probes and routing (AC3)

- **Runtime probes (D4).** New `Armada.Runtimes.Usage` probes plug into the host runner through `UsageProbeRegistry`, which the Admiral (`ArmadaServer`) and every Harbor (`HarborLinkHost`) now compose. Only verified read-only sources are active: `CodexUsageProbe` opens a local `codex app-server` stdio session, sends `initialize`, `initialized` and `account/rateLimits/read` (never a thread or turn, so no model is invoked), HMACs the reported account id on the host, caps every line and the session, refuses truncated or oversized answers, and terminates the helper's process tree in `finally` on timeout and cancellation. `ClaudeUsageProbe` stays Unsupported because the OAuth usage endpoint is undocumented and unverified; Gemini, OpenCode, Cursor, Mux, Pi, ApiEndpoint (passive only) and the Custom runtime without a command answer Unsupported with stable codes. PTY is never an automatic fallback and no PTY adapter ships. The Custom contract moved to `CustomUsageProbe` unchanged, plus refusal of unnamed windows and a percentage that disagrees with its used and limit counts.
- **Typed versioned parsers.** Core `Protocol` gains the Codex app-server DTOs (`CodexRateLimitsReadResponse`, snapshot, window, credits, `account/rateLimits/updated` params and JSON-RPC envelopes). `CodexRateLimitUsage` and `ClaudeRateLimitUsage` normalize them (durations are data, null windows are skipped, an empty answer is Unsupported, impossible values reject the observation) and `UsageResetConverter` converts absolute (epoch, RFC 3339, HTTP date) and relative (seconds, Go durations) resets from the observation time with an 8-day bound, leaving `ProviderResetParser`'s 24-hour error policy untouched. `UsageCaptureSourceEnum` gains `AppServer` and `HarnessEvent`.
- **Passive capture.** `ClaudeMissionStreamDecoder` now reports each `rate_limit_event` as a typed entry in the new `MissionStreamDecodeResult.UsageObservations` list, still never as output or transcript text. `UsageRateLimitHandler` (Core) is an outermost `DelegatingHandler` that hands allowlisted `anthropic-ratelimit-*`, `x-ratelimit-*` and `retry-after` response headers to a sink as soon as the headers arrive, before any body is read, so error statuses and streamed responses that end early still report them; `ModelEndpointAuth.CreateHttpClient(endpoint, sink)` and `ModelEndpointClientFactory.CreateCompletion(endpoint, logging, sink)` attach it on every authentication path, including the provider-default path that previously let the provider build its own transport. `ApiAgentRuntime.UsageHeaders` (`HeaderUsageCapture`) is attached by the production client factory and parses the latest observation (absent headers Unsupported, 401/403 AuthMissing, 429 keeps Retry-After, 5xx Failed, malformed numbers rejected). Without a sink the factory behaves exactly as before.
- **Quota routing (D6).** `UsageQuotaPolicy` decides Hold, Release or NoChange: only fresh (within max(2 x interval, 120 s)) Ok, non-Derived observations for the captain's own account route; per-model windows only affect captains on that model; a passed reset expires. `CaptainService.ApplyUsageQuotaAsync` holds only idle captains, never interrupts a working one, extends or clears only quota-owned holds (`UsageQuotaHold` reason prefix `usage quota: `), leaves manual, health, crash-loop, configuration and provider-error quarantines untouched, and refuses samples no newer than the one that set the current hold (compare-and-set on the recorded capture time). Rejected observations keep the account's last-good data.
- **Tests.** New shared suites `Services.UsageParsers` (13 cases, including a local HTTP provider fixture that verifies URL, credential, payload and response handling with capture attached), `Services.UsageQuarantine` (5) and `Services.UsageSecrets` (5). Details and evidence: `docs/captain-usage-plan/PHASE3_RUNTIME_PROBES.md`.

### Captain usage capture phase 2: host execution and scheduler (AC2)

- **Host probe framework.** New Core services define the account usage capture contract: `IUsageProbe` (the host-side usage helper invoked through the host-command seam), `UsageProbeHost` (the safe probe context that travels the link: tenant, stable credential host identity, runtime, mode and Custom command, never credential contents), and `UsageProbeResult` (the sanitized answer: allowlisted status and source, host-derived account key, windows, redacted diagnostics, a stable error code and an optional provider Retry-After). `AgentRuntimeCapabilities` reports per-runtime usage capture support beside planning sessions (`SupportsUsageCapture` plus a richer capability descriptor naming the source kind and the reason a runtime has none).
- **Host execution through the seam.** `HostCommandKindEnum` gains `UsageProbe`: `LocalHostCommandExecutor` runs the registered host helper in-process on the Admiral's host, and `RemoteHostCommandExecutor` sends the probe to a Harbor as a typed payload on the git-request path with the bounded round-trip deadline (execution deadline plus the 15-second reply grace). A Harbor advertises the new `usage-probe` capability when its link client carries the helper (`HarborLinkClient`, `HarborConnectionManager.HostsUsageProbes`); an older Harbor answers Unsupported with `HostUpgradeRequired` and a disconnected host answers Failed with `HostUnavailable`, never a fallback to the Admiral's credentials. `UsageProbeHostRunner` (Runtimes) is the host-side helper: it runs the administrator-chosen Custom executable contract (executable plus argument list, no shell interpolation, bounded output readers, the documented single JSON object output validated against schema version, status, window and timestamp bounds) with a host execution deadline, process-tree termination on expiry or cancellation, cleanup in finally, the host-owned account HMAC and redacted, byte-capped diagnostics. Auto mode runs only registered read-only runtime probes; none ship yet (phase 3), so Auto answers Unsupported with a stable reason rather than guessing.
- **Scheduler and capture service.** `UsageCaptureScheduler` rebuilds capture groups from the enabled captains (tenant, resolved credential host, runtime and Custom command fingerprint) with randomized initial due times; `UsageCaptureService` owns the single-flight gate and the persisted lease per group (a dedicated `UsageProbe` background job, also visible on the Jobs page), the per-host and overall concurrency gates (separate from mission launch slots), one sanitized snapshot with member links, effective-dated account memberships and per-account latest state per attempt, and the retry policy: success reschedules the effective interval (shortest requested among members, floored by the server-wide minimum) with 0.9-1.1 jitter, failures back off at 2x per consecutive failure up to the configured bound and honor a longer Retry-After, AuthMissing retries hourly, Unsupported waits for a configuration change, and a result is never applied after its lease expired or its settings generation changed. Manual captures join an in-flight attempt and return its job id, respect the cooldown and the server switch, and cancelling the job from Jobs stops the probe process tree. Captains' states, missions and launch slots are untouched by capture work.
- **Server composition.** `ArmadaServer` composes the account resolver (a persisted host identity and protected HMAC key under the data directory), the host runner, the capture service and the scheduler; the scheduler rebuilds at startup and ticks with the health loop while `UsageCapture.Enabled` is on (still disabled by default). No new REST, MCP or WebSocket surface.
- **Jobs view.** The Jobs kind tooltip names the new `UsageProbe` job kind in every shipped locale.
- **Rework: production Harbor helper wiring.** `HarborLinkHost` (the production Harbor) now composes the host-side usage helper once for the host's lifetime, from a `UsageAccountResolver` persisted under the Harbor's settings directory and named by its Harbor id, and supplies it to its link client: an upgraded Harbor advertises the `usage-probe` capability and executes usage probes on its own host, where before it constructed the link client without the helper and could neither advertise nor run it.
- **Rework: configuration changes invalidate running work.** `UsageCaptureScheduler` invalidates the capture service when a tick observes capture newly disabled and when a rebuild observes a configuration change (a captain stopped capturing, a group disappeared, a group's configuration revision changed or it lost a member). `Invalidate` now also cancels the attempts the change orphaned, and the commit path rejects their stale writes: a result is never applied after its settings generation changed, after capture was disabled, or once its group has no member left to attribute (a captain that opted out mid-flight is never attributed the result). The failure path is guarded the same way.
- **Rework: lease safety.** The persisted-lease lookup traverses every page of the active usage-probe jobs, so newer unrelated jobs can no longer hide an unexpired lease behind the first page and let a second attempt start. An attempt's lease clock starts at dispatch, before the concurrency gates, and is validated both before the probe runs and before its result commits, so waiting for a free slot consumes the lease.
- **Rework: Custom contract validation.** The host helper refuses a reported observation time outside the accepted bounds instead of replacing it with a fresh one, and measures the whole answer rather than its stored prefix, so output past the 64 KiB cap is refused instead of trimmed into an accepted document.
- **Rework: host resolution is not connection state.** `UsageAccountResolver` decides a split deployment by whether a Harbor has ever registered, not by the number of live connections, so a dockless captain stays unresolved while every Harbor is disconnected instead of being captured on the Admiral's credentials.
- **Rework: dashboard state styling.** The Jobs `Running` and `Succeeded` status chips now use the in-progress and complete color pairs like the same states elsewhere, and the shared form fields (the settings and captain forms) keep the app-wide keyboard focus ring that their own `outline: none` was outranking. Rendered verification of the present usage surfaces at 1280, 768 and 390 pixels in light and dark is recorded in `docs/captain-usage-plan/DASHBOARD_SURFACE_INVENTORY.md`.
- **Rework round 2: a cancelled host waiter gives back its permits.** An attempt that had taken a server-wide concurrency slot and then waited for its credential host's slot leaked the global permit when the configuration changed: the host-gate wait sat before the release block, so a cancelled waiter never returned the slot, and repeated cancellations could stall capture on every host until the process restarted. Each acquired permit (the overall gate and the per-host gate) is now protected by its own `finally`, so a cancellation raised anywhere in the gate sequence returns what the attempt holds.
- **Rework round 2: disabling capture stops the work it still has in flight.** The server's health loop skipped the usage scheduler tick while `UsageCapture.Enabled` was false, so the scheduler's disabled-switch branch, which invalidates the generation and cancels the queued and running probes, was unreachable from production. The tick is now unconditional: the scheduler decides what a disabled switch means, invalidating once on the enabled-to-disabled transition and starting nothing, so turning capture off stops the probes within one heartbeat instead of at the next restart.
- **Rework round 2: scheduling settings changes invalidate the schedule.** The scheduler's rebuild compared only the probe configuration (host, runtime, command fingerprint) and the member list, so raising the global minimum interval, or changing the opt-in PTY switch, the host execution deadline, the concurrency bounds, the backoff cap or a member's own requested interval, moved the effective interval without cancelling the work that had been queued under the old bounds. Groups now carry a scheduling revision of the bounds they were scheduled under, and a rebuild that observes a different revision invalidates the capture service, cancels the probes it orphaned and reschedules the group from scratch with the new bounds.
- **Rework round 3: changed concurrency limits govern later probes.** The server-wide gate kept the capacity it was constructed with and each per-host gate kept the capacity of its first use, so lowering `MaximumConcurrentProbes` or `MaximumConcurrentProbesPerHost` still let the old number of probes reach a host, and raising them left capture constrained until a restart. Both gates are now `UsageConcurrencyGate`s whose capacity is re-read from the current settings before every wait and on every invalidation: a lowered limit queues later attempts until enough holders release, a raised limit admits queued attempts at once, and every permit is still returned to the gate that granted it.
- **Rework round 4: cancelling a remote probe stops it on the Harbor.** Cancelling a capture whose probe ran on a Harbor (cancelling its job, an invalidation, or disabling capture) only stopped the Admiral waiting for the reply: the Harbor kept running the Custom process until its execution deadline, the attempt reported `ProbeTimeout`, and the released slots could admit replacement work while the old process was still active. The Admiral now sends a request-specific cancel (`HarborGitRequest.CancelsRequestId`) for that probe only; the Harbor cancels just that probe, its helper terminates the probe's process tree and reaps it, and the Admiral waits (bounded, 15 seconds by default) for that confirmation before reporting `ProbeCancelled` and releasing the attempt's slots. Concurrent probes and commands on the same Harbor keep running.

### Battery packs in the server image and the Evaluate dialog link

- **The server image ships the fixture battery packs.** `src/Armada.Server/Dockerfile` copied only source projects into the build, so `Armada.Server.csproj` published no `battery/` and Evaluate had no packs. The image now carries them at `/app/battery` and sets `ARMADA_BATTERY_DIR=/app/data/battery-packs`, a writable directory the Admiral seeds with missing bundled packs on every start without overwriting edited or custom packs or recreating deleted ones (`BatteryPackSeeder`, marker `.armada-seeded-packs`). The compose files mount the named volume `battery-packs` there. `Evaluation.BatteryDirectory` is seeded the same way and still takes precedence.
- **Manage packs link.** The Evaluate dialog's Manage packs link was a raw `href="/battery"` that skipped the router's `/dashboard` basename, so the standalone dashboard proxied it to the Admiral and showed a JSON 404. It is now a router link to `/dashboard/battery`.

- Captain evaluation panels resume existing runs, show live probe and battery progress, expose failures inline, and provide the last ten runs with reports and profile revision links.
### Captains list Evaluate action

- **Evaluate... in the captain row menu.** The Captains list Actions menu has an Evaluate... item (after View Tools, shown to global and tenant admins) that opens the same Evaluate dialog as the captain page. Submitting starts the run through `POST /api/v1/captains/{id}/evaluate` and opens `/captains/{id}?evaluationRun=<run id>` with a toast naming the run. No server change.

### Full Evaluate follow-up (model heterogeneity Phase 5, item 4)

- **Incomplete reports on the profile.** A cancelled or timed-out Full Evaluate (or one whose battery could not run) is now also recorded as an advisory model profile revision, marked `EvaluationIncomplete`. It never changes an earlier revision, never fills `measured`, is never preferred over a complete report, and observations never pool into it. Nothing reads it for routing. No migration.
- **`measured` block.** `GET /api/v1/model-profiles/{id}` and MCP `get_model_profile` return `Measured`: the counts from the latest complete Full report (run, revision and battery run ids, report time, packs, one count per probe kind, and per persona one count per pack with passed, failed, could not run, pending evaluation and attempted). Counts only, no derived scores; null until a complete report exists.
- **Dashboard Evaluate dialog.** The captain page's Full Evaluate control opens a dialog with depth (Full by default), the evaluator captain (idle captains, with a note when one shares the evaluated captain's model family), battery packs, personas and run count, and submits to `POST /api/v1/captains/{id}/evaluate`. The report view is unchanged. New client helper `listBatteryPacks`.
- **TUI Evaluate view.** The TUI captain page has an Evaluate action (`v`) with the same options, then a viewer that polls the run, shows its probe results and report, and cancels it with `c`.

### Worker eligibility envelope (model heterogeneity Phase 6, item 1)

- **Vessel default.** A vessel may carry a default `WorkerEnvelope` (`maxFiles`, `maxSteps`, `minServedContextTokens`, `requiredTools` of `tools`/`mcp`), set through REST vessel create/update, WebSocket `create_vessel`/`update_vessel`, MCP `add_vessel`/`update_vessel` (`workerEnvelope`; `{}` clears it, omitted keeps it) and the dashboard and TUI vessel forms; `get_vessel` returns it. Out-of-range values or unknown tools are rejected (`400`, MCP `InvalidArgument`). No envelope is the default, so routing is unchanged until a vessel sets one. Stored in a new column (migration 110 on SQLite, PostgreSQL, SQL Server and MySQL).
- **Missions may only tighten it.** A mission may carry a tighter envelope (fewer files or steps, a larger context minimum, more required tools). REST dispatch rejects a loosened envelope with `400`; a `workerEnvelope` on a mission in the Architect's plan is clamped to the vessel default and an event `mission.worker_envelope_clamped` is recorded.
- **Dispatch enforces it for the Worker stage.** Only captains whose model profile records at least the minimum served context and the required tools are eligible; a captain with no profile, or a profile missing a needed field, is excluded. When no idle eligible captain exists, the mission escalates to a stronger compatible captain within the Worker persona's allowed captains; when none exists it stays Pending with a visible reason. Each decision (which captains were excluded and why) is recorded as event `mission.worker_envelope`, shown in the mission timeline and the black box.
- **Prompts.** New prompt template placeholder `{WorkerEnvelope}`, used in the Architect and Judge templates, renders a short description of the envelope (empty when none). Listed in the dashboard and TUI placeholder panels.
- **Mission update and creation.** REST `PUT /api/v1/missions/{id}` and MCP/WebSocket `update_mission` set or clear a mission's envelope (`{}` clears, omitted keeps) with the dispatch validation (`400` / `InvalidArgument` when invalid or looser than the vessel default); a change is only accepted while the mission is Pending, or Assigned and not started (`409` / `Conflict` otherwise). MCP `create_mission` takes an optional `workerEnvelope` and `armada mission create` takes `--max-files`, `--max-steps`, `--min-context-tokens` and `--require-tool`.
- **Customized templates.** An Architect or Judge template customized before `{WorkerEnvelope}` existed is not rewritten; when it lacks the placeholder and an envelope applies, the rendered envelope section is appended after it and a warning is logged once per template.

### Landing verification

- Landing verification for the Armada repository now runs the smoke tests (`dotnet test "src/Test.Smoke/Test.Smoke.csproj" -c Release -f net10.0`) instead of the long `src/Test.Automated` suite list, which was being killed (exit 143) and blocking landings.

### Full Evaluate (model heterogeneity Phase 5, item 4)

- **`evaluate_captain` and `POST /api/v1/captains/{id}/evaluate` (and `/model-endpoints/{id}/evaluate`) accept depth `Full`.** Full runs the Quick probes, then a fixture battery run for the candidate (packs default to those matching the languages of the tenant's repositories; personas default to every persona the captain is allowed), then an evaluator captain grades the battery attempts that need a subjective grade and writes strengths and weaknesses from the mechanical counts. Parameters: `evaluatorCaptainId`, `packs`, `personas`, `runCount`. Quick stays the default. A Full Evaluate of a model endpoint needs an admin (`403` otherwise).
- **Evaluator selection.** By default the highest-tier idle captain of a different model family from the candidate; a same-family evaluator only when no other is idle, with a warning in the report; with none, the mechanical report is still produced and the narrative is `Skipped` with the reason.
- **Counts are the source of truth.** The report (`ModelProbeRun.Report`) holds per-persona counts (total and per task) and probe counts. Every count the evaluator's narrative cites must match them; a reply that does not parse or cites a wrong count is `Rejected` with the reason and the mechanical report is kept. The run does not fail.
- **Advisory profile update.** A complete Full report is recorded as a new immutable model profile revision (`EvaluationRunId`, `EvaluationReport`, migration 109), marked compatible with the revision it was recorded on so the scorecard pools them. Nothing changes routing, persona captain lists or prompts.
- **Isolation, budget and limits.** Battery missions are flagged `IsEvaluation`, so they never count in scorecards or alerts. New settings `evaluation.fullRunTokenBudget` (default 3,000,000 estimated battery tokens, within the daily evaluation budgets) and `evaluation.fullRunTimeoutMinutes` (default 720). A Full run holds the evaluation slot of its inference host for its whole run, so models sharing one machine are evaluated one at a time.
- **Cancel.** `POST /api/v1/model-probe-runs/{id}/cancel` and MCP `cancel_model_probe_run` (admins) stop a Quick or Full run; a cancelled or timed-out Full run ends `Cancelled` with a partial report marked incomplete, and its open battery mission is cancelled, releasing its dock and captain. New run status `Cancelled` (also on battery runs).
- **Dashboard.** The captain page and the endpoint health dialog have a Full Evaluate button next to Evaluate, a Cancel button while a run is going, and show the Full report (completeness, evaluator, warnings, per-persona counts, strengths, weaknesses, observed problems, how to work with the model, or why the narrative was skipped or rejected). Full uses the server defaults there; the parameters are REST and MCP only.

### Model alerts (model heterogeneity Phase 5, item 3)

- Scorecard alerts as inbox items (kind `model_alert`, admins only) with suggested actions; advisory, no automatic changes. A periodic pass (`ModelAlerts.IntervalMinutes`, default 60; `ModelAlerts.Enabled`) and on-demand evaluation check every (model profile, persona) with recent production attempts against Decision 13's thresholds (first pass below 50% over 8+ missions, 3 escalations away in a row, protocol repairs above 30% over 8+ attempts, tokens per accepted result above 2x the persona median across other profiles with 5+ accepted results on each side), with per-persona overrides in `ModelAlerts.Thresholds`. Unavailable metrics make a rule inactive and are reported.
- One alert per (profile, revision group, persona, vessel or all, rule), stored in `model_alerts` (migration 108 on SQLite, PostgreSQL, SQL Server and MySQL), kept while the condition holds, resolved when it clears and reopened when it returns.
- Suggested actions, applied only on request and recorded on the alert: move down in the persona's priorities, remove from the persona, re-evaluate (Quick Evaluate), ignore for N days (default 7). The compact template is listed as unavailable (no prompt variant per profile and persona).
- REST `/api/v1/model-alerts` (list, enumerate, get, evaluate, thresholds get/put, apply, ignore), MCP `list_model_alerts`, `get_model_alert`, `evaluate_model_alerts`, `get_model_alert_thresholds`, `update_model_alert_thresholds`, `apply_model_alert_action`, `ignore_model_alert`, and `Armada.Client` methods. The scorecard adds `escalations.inARow`.
- Optional push (`ModelAlerts.PushEnabled`, default false) under the new push category `ModelAlert`.

### Model profiles (model heterogeneity Phase 5, item 1)

- New advisory **model profile** entity (`mdl_` prefix): the model as served, identified by runtime, provider, model and
  served context, shared by every captain and Harbor that runs it, with editable capabilities (`ToolsAvailable`,
  `McpAvailable`), explicit rendering overrides (`Template`, `RepeatContractAtEnd`, `MaxFilesPerMission`) and notes.
  Profiles do not set `Captain.Tier` and do not change routing or dispatch.
- Immutable **revisions** (`mdv_` prefix) record the runtime version, model digest, sampling, tool configuration and first
  seen time. A new runtime major version, a new model digest or a change in sampling starts a new revision; a runtime
  minor or patch release pools into the current one; a change in served context is a new profile. Administrators can
  mark revisions compatible; revisions are never edited.
- Armada finds or creates the profile and revision whenever it records a captain's runtime and model (every stage
  outcome and every Quick Evaluate run), best effort, and sets the new server-owned `Captain.ModelProfileId`. Vendor CLI
  captains are profiled too.
- REST: `GET /api/v1/model-profiles`, `POST /api/v1/model-profiles/enumerate`, `GET /api/v1/model-profiles/{id}`,
  `PUT /api/v1/model-profiles/{id}` and `PUT /api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with`. MCP:
  `get_model_profile` and `list_model_profiles`. .NET client: `ListModelProfilesAsync`, `EnumerateModelProfilesAsync`,
  `GetModelProfileAsync`, `UpdateModelProfileAsync`, `SetModelProfileRevisionCompatibilityAsync`.
- Schema migration 107 adds `model_profiles`, `model_profile_revisions`, `model_profile_revision_compat` and
  `captains.model_profile_id` on SQLite, PostgreSQL, SQL Server and MySQL (additive).

### Model scorecard (model heterogeneity Phase 5, item 2)

- New read-only scorecard per (model profile, persona), optionally per vessel, computed from existing stage outcomes,
  token usage and timing over the last 30 days or 50 missions, whichever is smaller (both configurable): first-pass
  success, accepted results, stage-check status counts (skipped by reason), Judge verdicts on the profile's work,
  protocol repairs and repairs that ran out, tool failures, resumes in place and stalls, escalations away and what
  followed, suspected causes (Unknown and Mixed as their own buckets), and tokens and wall time per accepted result
  summed over every attempt that led to it. Every rate is a count of a denominator with a 95% Wilson interval; metrics
  Armada does not record (finding categories, tool failure kinds, recovered stalls) are returned as unavailable with the
  reason. Revisions are shown separately unless marked compatible. The attribution rules applied (evaluation and battery
  missions, NotTheModel, Infra, OperatorAction, runtime environment, unsettled, other stages, Judge verdicts on other
  captains' work) are listed with how many items each removed. No routing or captain change and no schema migration.
- REST `GET /api/v1/model-profiles/{id}/scorecard` (query `persona`, `vesselId`, `windowDays`, `windowMissions`), MCP
  `get_model_scorecard` (Ask read-only), .NET client `GetModelScorecardAsync`.

### Dashboard

- Needs You failure cards (Failed and Landing failed) gain **Copy JSON** next to **Copy Markdown**: it copies the
  mission's black box entry and its versioned record, like the black box panel. The Copy Markdown tooltip and toast no
  longer say "FIX THIS".

### Mission and voyage black box

Every mission or voyage failure, of any kind and including landing failures, now writes a black box entry at the
moment of failure: where it failed (phase, step, host, code site), how (exception, exit code, failing command, git
error), status before and after, why (classified cause with rule ids and confidence), conflicting missions with the
files and directories they collided on, the configuration in effect and what would have prevented the failure, Armada
behavior changes that could address it, and ranked recovery paths with exact commands. Each entry renders a FIX THIS
brief to paste into any coding agent. Entries are stored in the database by default (BLOBs indexed by mission,
voyage, vessel, captain and other ids), or on disk, S3 and S3-compatible stores, Azure Blob, Google Cloud Storage,
CIFS or NFS, with configurable retention and garbage collection. Available in the dashboard, the VS Code extension,
the mobile app, REST, MCP, WebSocket and Ask Armada (read tools); the TUI Failure tab and Helm `armada blackbox`
commands arrive with their own changes. Schema migrations 103 and 104 apply at startup. See
[docs/BLACKBOX.md](docs/BLACKBOX.md) and [docs/BLACKBOX_SCHEMA.md](docs/BLACKBOX_SCHEMA.md).

- Capture: every failure write (dispatch, provision, execution, completion, review, handoff, landing, merge queue, recovery, voyage settlement, operator transitions and vessel deletion) records an entry after the row update, within `blackBox.captureTimeoutMs` (2000), and never breaks failure handling. Each attempt keeps its own entry; `Mission.LastBlackBoxEntryId` and `Voyage.LastBlackBoxEntryId` point at the current one, and clearing a mission's failure reason no longer loses the evidence. A sweeper captures any failure without an entry (`CaptureMode` Sweeper), and `POST /api/v1/blackbox/backfill` captures failures from before the upgrade (Backfill). Every capture emits `mission.status_changed` with `PreviousStatus`, and missions record their start commit (`Mission.StartCommit`) at every provision.
- Enrichment runs git on the host that owns the dock (the Admiral, or a Harbor over the Harbor link): worktree and branch state, `git status` of the worktree and target, target commits since the start commit, conflict attribution by `Armada-Mission-Id` trailer, concurrent missions on the same files, directory roll-ups, earlier attempts and rescues, evidence objects (agent output, mission log tail, diff and diff stat, check and verification output, merge entry, events) and the effective configuration with the source of every value.
- Every black box entry is analyzed by a versioned rule catalog (66 rules, `BBX-LAND-001` to `BBX-UNKNOWN-001`, every failure phase covered): why findings with confidence and evidence, configuration recommendations, Armada improvement hypotheses with source pointers, ranked recovery paths with MCP, REST and CLI commands, a weighted triage verdict (a tie reports Unknown and both candidates) and a plain-language summary. Entries analyzed with older rules are re-analyzed in the background.
- Recovery paths and configuration recommendations run only the action recorded in the entry: a dry run returns the plan and a 10-minute, single-use confirm token bound to the entry, the path and the mission version; the confirmed run re-checks the mission, refuses data-loss paths without `acknowledgeDataLoss`, authorizes every step as if the caller called the tool directly, annotates the entry and emits `blackbox.recovery_run`.
- The effective configuration in an entry names the source of every value (mission, voyage, vessel, workflow profile, captain, persona, global or default), with the landing handler's precedence.
- With `blackBox.summaryEndpointId` set, a model endpoint writes the entry summary (labeled model-written); any failure keeps the rules summary.
- Every entry has one FIX THIS brief (`brief.md`), written for a coding agent: it asks the reader to triage the failure (UserConfig, MissionBrief, Transient, ArmadaDefect or External) and then fix it with evidence, and every surface serves it. The maintainer bundle groups up to 50 entries by fingerprint and asks for ranked Armada mission briefs; fingerprint trends count a failure mode per Armada version; entries export as sanitized regression fixtures.
- `update_vessel` accepts `landingMode` (or `Default` to clear the vessel's override).
- Resilience bias: the black box has a strong bias toward finding problems within Armada's own handoff and landing. In the handoff and landing scope (phases Handoff, Landing, MergeQueue, Recovery and Provision, output contract parsing, check harness errors, a false scope check, and dock, worktree, branch and target-sync facts of any phase) the advisor adds the `BBX-PRIOR-ARMADA` vote for ArmadaDefect, so ArmadaDefect wins unless a rule has strong, specific evidence for another verdict; a verdict that rests on the prior alone is a suspected Armada defect with Low confidence. Outside the scope triage is unchanged.
- Every analyzed entry has an Armada resilience section (`analysis.resilience`): whether Armada could have healed the failure by itself and how, the detection gap and the invariant that should hold, code pointers into the handoff and landing services at the build commit, proposed Armada changes as mission briefs ranked by impact (severity escalates with recurrence: once Medium, 3 or more High, 5 or more or across 2 Armada versions Critical), the regression test, and the recoveries Armada already attempted. Rules version 2 adds resilience content to every handoff and landing rule and 24 new rules (moved targets, rejected pushes, credentials, pull requests, missing branches, exhausted retries and deferrals, unpublished ancestry, stale merge entries, queue repository and push failures, check harness errors and flakes, stale worktrees, branch and start commit provisioning, vanished docks, plan parsing, stage hardening, integration barriers, unconfirmed stops, orphaned exits, missing merge handoffs, exhausted redispatches). Existing entries are re-analyzed in the background.
- In scope the enrichment records the handoff and landing trail (`record.handoff`, `evidence/handoff-timeline.json`): the ordered completion, stage check, handoff, landing, retry, deferral and reconcile steps, the automatic recoveries and their outcomes, dock and lease transitions and target movement.
- The brief puts `## Armada resilience` right after the Summary and, in scope, asks the reader to look for the Armada fix (with a test) first; the summary leads with "Armada's landing could not ...; Armada could have ..."; the model-written summary and the Ask Armada guidance carry the same bias, and Ask offers Draft an Armada fix mission from the top proposed change.
- Armada resilience gaps: `POST /api/v1/blackbox/resilience-gaps/enumerate`, MCP `list_blackbox_resilience_gaps`, `ArmadaClient.EnumerateBlackBoxResilienceGapsAsync` and `armada blackbox gaps` list the handoff and landing failure modes triaged ArmadaDefect, grouped by fingerprint with occurrences, Armada versions and severity; `list_blackbox_entries` and the enumerate route take `resilienceScope`; `get_blackbox`'s summary carries the self-healable verdict, detection gap and top proposed change; `read_blackbox_section` reads `Resilience` and `Handoff`. The maintainer bundle defaults to the resilience gaps (`allFailures` for every failure), ranks groups by severity and recurrence, carries each group's proposed Armada changes and regression tests and asks for Armada missions.
- The dashboard panel, TUI, mobile app, VS Code extension and `armada blackbox show` show the Armada resilience section with a Suspected Armada defect marker and a Draft Armada fix mission action; the dashboard Black Box tab and the TUI have an Armada resilience gaps view.
- Objects: `record.json` (versioned, JSON Schema in `docs/blackbox-record.schema.json`), `brief.md` (the FIX THIS brief) and `evidence/*`, all redacted (registered secrets, private keys, authorization headers, credentials in URLs, GitHub, Anthropic, OpenAI, AWS, Azure, Google and Slack tokens, JWTs, secret pairs) and bounded (record 256 KB, briefs 40 KB, evidence `maxEvidenceObjectBytes`).
- REST (tag `BlackBox`, 40 routes): mission and voyage entries and briefs (`redactHosts`), entries per mission, entry reads, sections, objects with ranged reads (1 MB per read, `X-BlackBox-Next-Offset`, `ETag` the SHA-256), `.zip` download with `manifest.json`, notes, resolve, pin and unpin, recovery and recommendation dry runs and confirmed runs, reanalyze, export-fixture, list, enumerate and search, maintainer bundle, hotspots, fingerprints and fingerprint trends, resilience gaps, delete and bulk delete (1000 ids), purge, garbage collection, retention, storage status, storage migration and backfill. Errors carry `Data.Code`: `BlackBoxNotFound` (404, also for another tenant's entry), `BlackBoxDeleting`, `BlackBoxObjectCorrupt` and `BlackBoxConfirmationRequired` (409), `BlackBoxObjectMissing` (410), `BlackBoxStoreUnavailable` (503).
- MCP: 24 tools (`get_blackbox`, `read_blackbox_section`, `list_blackbox_objects`, `read_blackbox_object` in 64 KB chunks, `list_blackbox_entries`, `search_blackbox`, `list_blackbox_notes`, `get_blackbox_bundle`, `list_blackbox_hotspots`, `list_blackbox_fingerprints`, `get_blackbox_fingerprint_trend`, `get_blackbox_retention`, `get_blackbox_storage`, `list_blackbox_resilience_gaps`, `annotate_blackbox`, `resolve_blackbox`, `run_blackbox_recovery`, `apply_blackbox_recommendation`, `pin_blackbox`, `delete_blackbox_entries`, `purge_blackbox`, `run_blackbox_gc`, `export_blackbox_fixture`, `reanalyze_blackbox`), entity type `blackbox` in `enumerate`, `LastBlackBoxEntryId` on `mission_status` and `voyage_status`, resources `armada://blackbox/{entryId}/brief.md`, `.../record.json`, `.../objects/{name}` and `armada://missions/{missionId}/blackbox`, and prompts `review_blackbox` and `explain_blackbox`. The read tools are on the Ask Armada read-only allowlist; the write tools become Ask proposals.
- WebSocket: commands `blackbox.get`, `blackbox.brief` and `blackbox.list`, and events `blackbox.captured`, `blackbox.capture_failed`, `blackbox.analyzed`, `blackbox.resolved`, `blackbox.deleted`, `blackbox.storage_fallback`, `blackbox.gc_completed` and `blackbox.recovery_run`.
- Clients: `Armada.Client` has a method per route (`GetMissionBlackBoxAsync`, `GetBlackBoxBriefAsync`, `ReadBlackBoxObjectAsync`, `RunBlackBoxRecoveryAsync`, `MigrateBlackBoxStorageAsync`, ...), the legacy core client (`ArmadaApiClient`) covers the read, brief, section, resolve and recovery calls, and the dashboard TypeScript client (shared with the mobile app) covers every route.
- New `blackBox` settings: `enabled` (true), `captureTimeoutMs` (2000), `storage` (`target` Database, `keyPrefix`, `compress`, `maxEvidenceObjectBytes` 1 MB, `maxEntryBytes` 8 MB, `fallbackToDatabase` true, and `disk`, `s3`, `azureBlob`, `googleCloud`, `cifs` and `nfs` blocks whose secrets are masked on read and never logged), `retention` (`retentionDays` 180, `resolvedRetentionDays` 30, `keepLatestPerMission`, `maxEntriesPerVessel` 1000, `maxTotalBytes` 1 GB, `deleteWithMission` false, `deleteWithVessel` true, `gcIntervalMinutes` 60, `gcBatchSize` 200, `orphanGraceHours` 24), `sweeper` (`intervalSeconds` 60, `pageSize` 100, `maxEnrichmentAttempts` 5) and `summaryEndpointId`. Vessels gain `BlackBoxRetentionDays`.
- Storage targets: Database (default, included in backups), Disk, S3 and S3-compatible (Less3, MinIO), Azure Blob, Google Cloud Storage, CIFS and NFS through Blobject 6.1.2; the target is recorded per entry, failed external writes fall back to the database (`blackbox.storage_fallback`), a resumable, SHA-256-verified migration job moves entries between targets, `GET /api/v1/doctor` gains a Black Box Storage check, the storage inventory reports black box bytes per target, and the backup manifest lists entries stored outside the database.
- Retention and garbage collection: expiry, per-vessel and global quotas, cascades on vessel, mission and tenant deletion, two-phase deletes, an orphan sweep for external targets and a missing-object check, every `gcIntervalMinutes` and on demand (dry run available); pinning keeps an entry; purge by filter is a dry run by default. Prometheus metrics `armada_blackbox_entries_total`, `armada_blackbox_bytes`, `armada_blackbox_gc_deleted_total` and `armada_blackbox_capture_failures_total`.
- Dashboard: a black box panel on mission and voyage pages (sections following the brief, Copy Markdown (the FIX THIS brief), Copy JSON, a .zip download, recovery and recommendation dry runs with confirmation, Resolve, Pin, Reanalyze, notes, attempts, Ask Armada about this failure, live updates), a Black Box tab on the Missions page (`/missions?tab=blackbox`, with its own sections Entries with saved filters, Fingerprints, Hotspots, Recovery stats, and Retention with a GC preview and purge by filter; `/blackbox` redirects there and the command palette lists it), a `/blackbox/{id}` entry page, Black Box storage and retention settings with a health check and migration, Inbox failure actions and a storage usage category, in every locale.
- VS Code extension (`src/Armada.VSCode`): an Armada Failures view, Copy, Open and Send FIX THIS, recovery with a dry run and confirmation, resolve, notes, Ask Armada, conflict and hotspot file decorations, and live updates.
- Mobile app: the black box on mission and voyage detail (summary, recovery with confirmation, resolve, notes, copy, share sheet, Ask Armada), and a Black Box tab on the Missions hub with an entry screen.
- Postman: a Black Box folder with a request, tests and saved examples per route, and a mock in `postman/mocks/blackbox`.
- Breaking changes: none. New fields and routes are additive.

### Black box prevention, forensics and operations

- Dispatch warns about overlapping work: a mission's likely files (its scoped-files directive and the repository paths its brief names that exist in the vessel) are compared with the vessel's active missions, black box conflict hotspots and reserved directories, and the warnings come back as `OverlapWarnings` on REST `POST /api/v1/missions` and `POST /api/v1/voyages` and MCP `create_mission` and `dispatch`. `POST /api/v1/vessels/{id}/overlap-preview` (MCP `preview_mission_overlap`) shows the same before dispatching.
- `Vessel.SerializeOverlappingMissions` (default false; REST, `add_vessel`, `update_vessel`) chains a dispatched mission after the overlapping active mission with `DependsOnMissionId`; an explicit dependency is never replaced.
- Soft directory reservations: an active mission's scoped files in a directory the black box marks hot (`blackBox.hotspotReservationThreshold`, default 3, 0 off) reserve it; a second mission there is warned or chained. `GET /api/v1/vessels/{id}/reservations`, MCP `list_vessel_reservations`.
- The brief linter flags dependency language without `dependsOnMissionId`, verification-only briefs likely to fail as NoOp, host and parent-relative paths, and paths outside the vessel; dispatch returns the findings as `BriefLintWarnings` and never blocks. `POST /api/v1/missions/lint-brief`, MCP `lint_mission_brief`.
- The configuration doctor lists the recommendations that recur across a vessel's black box entries (count, first and last seen, an example entry): `GET /api/v1/vessels/{id}/blackbox-doctor`, MCP `get_vessel_blackbox_doctor`.
- Attempt diff (`GET /api/v1/blackbox/{id}/diff/{otherId}`, MCP `diff_blackbox_entries`), combined timeline across the entry, mission, dock, merge entry, captain and Harbor link (`GET /api/v1/blackbox/{id}/timeline`, MCP `get_blackbox_timeline`) and the voyage cascade graph (`GET /api/v1/voyages/{id}/blackbox/cascade`, MCP `get_voyage_blackbox_cascade`).
- The success flight recorder keeps a minimal record of each successful landing for `blackBox.successRetentionDays` (default 7, 0 off); a failure's record lists nearby successes on the same vessel that touched the same files (`Related.NearbySuccesses`, `GET /api/v1/blackbox/{id}/nearby-successes`, MCP `list_blackbox_nearby_successes`).
- Recovery paths link to runbooks tagged `blackbox: <path, rule, step or kind>` and a confirmed run starts the runbook instead of the tool steps. Every confirmed recovery run is tracked until the mission's next terminal status; per-path success rates (`GET /api/v1/blackbox/recovery-stats`, MCP `get_blackbox_recovery_stats`) break ties between equally weighted paths.
- New tables `blackbox_successes` and `blackbox_recovery_outcomes` and the column `vessels.serialize_overlapping_missions` (migrations 105 and 106, every provider); `Armada.Client` gains the matching methods.

### Black box evidence fixes

- A verified fast-forward into a dirty target checkout reports the checkout's real `git status --porcelain` paths (tracked and untracked) in `GitDirtyCheckoutException.ModifiedPaths`, instead of parsing a sentence into a garbage path.
- `retry_landing` lists conflicted files from the worktree where the merge ran (the dock worktree, then the target checkout), and from the conflicted files a merge read before it aborted, instead of from the owning repository, where the list was nearly always empty.
- The merge queue reads the conflicted files of a failed merge before aborting it and names them in the entry's output and the mission's failure reason.
- The merge queue classifies a failed entry by the step that failed: a real merge conflict is `LandingConflict`, a landing check that ran and failed is `TestFail` (`Timeout` when it ran out of time), and an unresolvable repository, a failed fetch or worktree, a check that could not run or rewrote the commit, and a refused push are `Infra`. Every merge queue failure was `LandingConflict` before, so non-conflict failures were auto-rescued. The structured facts (`MergeQueueFailure`: step, kind, conflicted files, target commit) are the Payload of the `mission.landing_failed` event the queue records; landing checks that do not pass raise `LandingVerificationException` with the command, exit code and commit.
- `mission.landing_target_advanced` carries a payload (`LandingTargetAdvancedPayload`): the dock head `Before` and `After` integrating the target, the target branch, and the remote and local target tips it integrated against.
- Every mission failure write records a `FailureKind`: a stranded landing handoff (`LandingConflict` for a real conflict, otherwise `Infra`), a lost merge queue handoff, an unverified orphan exit, a stop or recall the owning host never confirmed, a landing that was not attempted, and an unresolvable retry repository are `Infra`; missions cancelled because their vessel was deleted are `OperatorAction`. A kindless `LandingFailed` mission was classified as a landing conflict and auto-rescued.
- `maxLandingRetries` (default 3) now limits automatic retries of a landing deferred on a dirty checkout: each deferral is retried at most that many times (recorded as `mission.landing_auto_retry`), then `mission.landing_retries_exhausted` is recorded once and the landing waits for a manual retry; 0 disables automatic retries. The setting was never read before.

### Harbor and Helm packaging

- macOS Harbor bundles store the pi permission-gate extension in `Contents/Resources/Pi`, and pi resolves it there as well as beside portable binaries. This prevents ARM64 code signing from treating TypeScript resources as unsigned nested code. The DMG verifier checks the resource layout.
- After building and verifying both Harbor DMGs, `build-harbor-app.sh` installs the native app into `~/Applications`, staging and signature-checking a fresh bundle before replacement. `--no-install` opts out, and `--no-build` remains verification-only.
- Helm's NuGet tool package preserves battery fixture `.gitignore` and `.gitattributes` files instead of excluding them with NU5119 warnings. Installer verification checks every packaged framework for those files.

### Landing failure prevention

- Every dashboard and TUI delete, bulk delete and purge now shows a progress modal (for example "Deleting vessel" or "Deleting 12 missions": "This may take some time while related records are cleaned up.") that stays up until the server answers, cannot be dismissed while pending, and offers Retry and Dismiss if the delete fails. Duplicate submissions are ignored. Ask Armada uses the same shared dialog.
- Infra landing failures show Retry Landing next to the full failure reason on the mission page, and Needs You shows landing-failure reasons preformatted with a one-click Retry Landing.
- Docks with unlanded work (WorkProduced, Testing, Review, Verifying, PullRequestOpen, LandingFailed, or a queued merge entry) are no longer reclaimed unless the caller gives an explicit force reason. Every reclaim and refusal is recorded as `dock.reclaimed` / `dock.reclaim_refused` with the caller and mission status.
- Landing recreates a missing mission dock from its branch before running git. If it cannot, the mission fails as `Infra` naming the missing path and branch instead of a misleading `LandingConflict`. `retry_landing` also recreates a missing dock.
- Only a real git merge conflict (`GitMergeConflictException`) is classified `LandingConflict`. Git failing to start, refused pushes and other landing errors are `Infra`, so they no longer trigger autonomous rescues.
- A landing-integrity health phase repairs missing docks of unlanded missions (`dock.repaired`) and retries LocalMerge landings deferred on a dirty checkout once it is clean, until the new `landingDeferralDeadlineHours` setting (default 24, 0 disables).
- MergeAndPush records `mission.checkout_sync_skipped` when the developer checkout cannot be fast-forwarded after a landing; the landing still succeeds. Completion checks that the mission branch holds the produced commit (`mission.branch_verified` / `mission.branch_unverified`).
- Rescues for a mission that left a commit integrate that commit instead of re-implementing it, and no rescue is created while another active mission already names the failed mission or its commit.
- LandingFailed missions whose work already reached `origin/<default branch>` are completed automatically on each health check when proven: the mission's commit is an ancestor, or a commit on that branch carries its `Armada-Mission-Id` trailer. Each check is bounded, fetches each vessel at most once, works with Harbor-hosted vessels, and skips repositories it cannot reach. A `mission.landing_reconciled` event records the evidence. `LandingFailed -> Complete` is now a legal transition.
- A captain of any persona can end with `[ARMADA:STAGE-OUTCOME] BLOCKED` (or report `[ARMADA:MESSAGE] BLOCKED: ...`) plus a reason. Outside verifier stages, a blocked run with no work fails immediately with the new failure kind `Blocked` and the reason "Captain reported BLOCKED: ...", instead of being re-dispatched and failed as NoOp. A `mission.blocked_by_captain` event is recorded, and a new built-in failure-cause rule "Captain reported blocked" classifies it as not the model's failure. The unfinished-completion reason says "the model is stopping mid-task" only when the output had no result line and no blocking message.
- Fixed false "modified files outside its scoped file list" failures: host commands return git output unchanged (no extra trailing newline after the last NUL), the -z parsers ignore newline-only fields, and a bare file name in a "Touch only" directive matches that file in any directory. A scope failure never lists an empty path.
- Stage-check failures sent back to a captain keep the head and tail of the output plus a "Failing tests" section listing failing tests and compiler errors, so the failing test name is no longer cut off.
- Stopping a captain (stop_captain, stop_all, REST, WebSocket, dashboard) now cancels its mission instead of failing it. The reason records who stopped it, how and when, a `mission.stopped_by_operator` event is emitted, and uncommitted work is committed as a WIP commit on the mission branch and pushed before the dock is reclaimed. Operator stops recorded as Failed by earlier versions no longer appear in the inbox failure feed or count toward vessel mission-failure health.
### Bounded enumeration: shared contract (breaking)

- No REST route or MCP tool returns, embeds, or echoes an unbounded collection any more (docs/ENUMERATION.md). Stored collections are read one page at a time (`EnumerationQuery` to `EnumerationResult<T>`: default page size 10, 1 to 1000, exact `TotalRecords`, id tie-break), cut in the data source in all four database providers. Growing children that used to be embedded in a parent read (voyage missions, fleet vessels, status voyages, transcripts, tracked work, dependencies, cleanup resources, battery results, fleet action run targets) are counts on the parent plus their own paged enumeration.
- Lists that are not stored rows have limits in `CollectionLimits`: 1000 ids or keys per request, 256 entries per configuration list or dictionary stored on an entity, 1000 linked ids, 1000 summary buckets. Every collection property of a response model declares its limit with `[CollectionBound]`, and write paths call `CollectionBounds.Validate`. Exceeding a limit is a REST 400 with `Data.Code` `CollectionLimitExceeded` (`Field`, `Limit`, `Actual`), MCP and WebSocket `InvalidArgument` with `Code` `CollectionLimitExceeded`; nothing is truncated silently.
- The `E2E.ResponseShape` guard fails for an undeclared collection property reachable from a response, and for any array in a live REST or MCP response that is neither a page's `Objects` nor a declared bounded property within its limit.

### Bounded reads: missions, voyages, status, inbox, history (breaking)

- `GET /api/v1/status`, MCP `status`, and WebSocket `status` no longer embed `Voyages` (every Open and InProgress voyage). The snapshot keeps `ActiveVoyages`, counted in the database, and adds `InProgressVoyages` and `OpenVoyages`. The active voyages with progress are paged by the new `POST /api/v1/voyages/progress/enumerate` (InProgress first, then Open, newest first; a `status` filter selects one status), MCP `list_voyage_progress`, and WebSocket `list_voyage_progress`. `VoyageProgress.VesselIds` is replaced by `VesselId` and `VesselCount`, and `VoyageProgress` gains `MissionCountsByStatus`.
- `GET /api/v1/voyages/{id}` and WebSocket `get_voyage` return `VoyageProgress` (the voyage with mission counts) instead of `{ Voyage, Missions }`; page the missions with `GET /api/v1/missions?voyageId=`. MCP `voyage_status` always returns counts and rejects `includeMissions: true`; `includeDescription`, `includeDiffs` and `includeLogs` are gone.
- `DELETE /api/v1/voyages/{id}`, MCP `cancel_voyage`, and WebSocket `cancel_voyage` return `VoyageCancelResult` (`Voyage`, `CancelledMissions`, `NotCancelledMissions`, `FirstNotCancelledReason`) instead of a `NotCancelled` list; the three surfaces share `VoyageCancellation`.
- `GET /api/v1/missions/{id}/github/pull-request` no longer embeds `Reviews`, `Comments`, or `Checks` (each was one unpaged GitHub page, silently cut at GitHub's default of 30). It carries `ReviewCount`, `CommentCount`, `CheckCount`, `RequestedReviewerCount`, `LabelCount` (with the first 100 reviewers and labels) and `ReviewStatusComplete`; the review status is computed over every review up to 1000. New `POST /api/v1/missions/{id}/github/pull-request/reviews/enumerate`, `.../comments/enumerate`, and `.../checks/enumerate` page GitHub (page size 1 to 100, exact `TotalRecords`, `Order` CreatedAscending is GitHub's order). The release pull-request enumeration uses the same detail model.
- `GET /api/v1/missions/{id}` assignment blockers list at most 25 `BlockingMissionIds` and 25 `Captains`, with the full `BlockingMissionCount` and `CaptainCount`.
- `GET /api/v1/missions/history` counts missions per bucket and status in the database on every provider (the `fleetId` filter included) instead of loading one row per mission, and rejects a window that would produce more than 1000 buckets with 400 and `Data.Code` `CollectionLimitExceeded`.
- `POST /api/v1/inbox/enumerate` and MCP `enumerate` inbox page each source in the database (missions, merge entries, deployments) instead of building the whole inbox and slicing it. Items are listed by kind in a fixed urgency order (review, landing_failed, merge_failed, deployment_failed, deployment_approval, ask_proposal, cli_permission, failed, stalled_captain), newest first within a kind; push badge counts use `InboxService.CountAsync`.
- Bulk deletes of missions, voyages, signals and events (REST `.../delete/multiple`, MCP `delete_missions`, `delete_voyages`, `delete_signals`, `delete_events`) reject more than 1000 ids with 400 / InvalidArgument and `Code` `CollectionLimitExceeded`, bounding `Skipped`. `DeleteMultipleRequest.RequireWithinLimit()` is the shared check.
- Dispatch (REST `POST /api/v1/voyages`, MCP `dispatch`, WebSocket `create_voyage`, and `IAdmiralService` dispatch) rejects more than 1000 missions in one request and more than 256 `SelectedPlaybooks` (also `POST /api/v1/missions`, MCP `create_mission`, planning-session dispatch through `PlaybookService`). Architect plans over the limits are rejected instead of dispatched.
- Voyage, mission, mission summary, signal, and event enumerations order by `created_utc` with the id as a tie-break on every provider, so equal timestamps never overlap or skip rows across pages.
- Clients: `Armada.Client` `GetVoyageDetailAsync` returns `VoyageProgress` (the `VoyageDetail` model is removed), `CancelVoyageAsync` returns `VoyageCancelResult`, new `EnumerateVoyageProgressAsync` and `EnumerateMissionPullRequestReviewsAsync` / `CommentsAsync` / `ChecksAsync`; Core `ArmadaApiClient` gains `GetVoyageProgressAsync` and `EnumerateVoyageProgressAsync`. The dashboard, mobile app, TUI and `armada status`/`watch`/`voyage show`/`voyage retry`/`go` read voyage missions one page at a time and active voyages from the progress enumeration; retrying failed missions reads every failed mission through bounded pages.

### Bounded vessel, fleet, dock, Workspace, import, and storage collections (breaking)

Part of the bounded enumeration contract ([docs/ENUMERATION.md](docs/ENUMERATION.md)): no response in this area embeds an unbounded list.

- `GET /api/v1/fleets/{id}`, MCP `get_fleet`, and WebSocket `get_fleet` return `{ Fleet, VesselCount }` instead of `{ Fleet, Vessels }`. Page a fleet's vessels with `POST /api/v1/vessels/enumerate` (or `GET /api/v1/vessels`, MCP `enumerate` `vessels`) and `fleetId`.
- `GET /api/v1/vessels/{id}/health` (and the override `PUT`/`DELETE`) return `DependencyCount` instead of `Dependencies`. New `GET /api/v1/vessels/{id}/health/dependencies` (POST `.../enumerate`) and MCP `list_vessel_dependencies` page dependency rows in the database (all four providers). MCP `vessel_health` no longer takes `includeDependencies`.
- `GET /api/v1/vessels/{id}/cleanup` returns the inventory summary with `ResourceCount` (no `Resources`); new `GET /api/v1/vessels/{id}/cleanup/resources` (POST `.../enumerate`, optional `status` filter) pages the resources. `POST /api/v1/vessels/{id}/cleanup` rejects more than 1000 `Keys` and its `Inventory` is the summary. Docks are read in bounded pages.
- Workspace: `GET .../tree` and `GET .../changes` return one page (`pageNumber`, `pageSize` 1 to 1000, default 10) with `TotalRecords`; the Harbor cuts tree pages on its side (`HarborFileRequest.PageNumber`/`PageSize`; an older Harbor's full listing is cut on the Admiral). `GET .../status` drops `ActiveMissions` (keeps `ActiveMissionCount`); new `GET /api/v1/workspace/vessels/{vesselId}/active-missions` (POST `.../enumerate`) pages them from the database. `ScopedFiles` holds at most 256 entries (`ScopedFileCount` is the full count).
- `GET /api/v1/storage` and `POST /storage/refresh` drop `Hosts` and add `HostCount`, `FreshHostCount`, `ObservedFileBytes`; new `GET /api/v1/storage/hosts` (POST `.../enumerate`) pages host reports. History breakdowns keep their 24 largest keys plus one `(other)` total; `Storage.HistoryCapacity` is now 2 to 1000 (was 2016) and database tables stop at 1000 (`TableLimit`).
- `GET /api/v1/vessels/import/browse` returns one page with `TotalRecords` and `Truncated`. Discovery stops at 1000 candidates (was 5000; `Truncated` and a `CandidateLimitReached` hint), and discovery, import, and fleet-recommendation apply requests reject more than 1000 paths, fleets, or vessel ids (`CollectionLimitExceeded`).
- Bulk deletes (`POST /api/v1/vessels|fleets|docks/delete/multiple`, MCP `delete_vessels`, `delete_fleets`, `delete_docks`) reject more than 1000 `Ids` with `400` / `InvalidArgument` and `Code` `CollectionLimitExceeded`, deleting nothing.
- Vessel configuration lists (`ProtectedBranchPatterns`, `ProtectedPathPatterns`, `PrivateIdentifierDenylist`, `AutoLandPathAllowGlobs`, `AutoLandPathDenyGlobs`) hold at most 256 entries; every write path (REST, MCP, WebSocket, import, internal) rejects more in the database layer.
- Vessel commits list at most 64 `ParentShas` with a new `ParentCount`; readiness lists at most 200 `Issues` (most severe first) with a new `IssueCount`; MCP `delete_vessel` returns `WarningCount` and at most 50 `Warnings`; `HarborReasons` on checkout errors holds at most 50 with `HarborReasonCount`; fleet categorization warnings stop at 50 with a summary line.
- Docks, vessels, and fleets enumerate with an id tie-break, so pages never overlap or skip rows with equal timestamps (all four providers).
- Clients: `Armada.Client` `GetFleetAsync` returns `VesselCount`; new `ListVesselDependenciesAsync`, `ListVesselCleanupResourcesAsync`, `ListWorkspaceActiveMissionsAsync`, `ListWorkspaceDirectoryAsync`, `ListStorageHostsAsync`/`ListAllStorageHostsAsync`; `GetWorkspaceTreeAsync` and `GetWorkspaceChangesAsync` take a page. `ArmadaApiClient.GetFleetAsync` now unwraps the fleet. The TUI pages health dependencies on the server and walks bounded pages for fleet vessels, workspace folders, active missions, and storage hosts.

### Bounded Ask Armada, planning, refinement, objective, and memory collections

Reads in these areas no longer embed child collections whose size has no limit. The parent returns counts, and the
children are read one page at a time (`PageNumber`, `PageSize` 1 to 1000, `TotalRecords`), paged in the database.
Request lists over their limit are a typed `CollectionLimitExceeded` error (REST `400` with `Data.Code`, MCP
`InvalidArgument` with `code`), and nothing is stored.

#### Changed (breaking)

- `GET /api/v1/ask/threads/{id}` and MCP `get_ask_thread` return `TrackedWorkCount`, `PendingProposalCount`, and
  `PendingCliPermissionCount` in place of `TrackedWork`, `PendingProposals`, and `PendingCliPermissions`.
  `ActiveTurn.ToolCalls` is replaced by `ActiveTurn.ToolCallCount`.
- `AskMessage.ToolCalls` is removed (messages pages, `ask.message` events, and send results). Each message carries
  `ToolCallCount`.
- `AskWorkSnapshot` (`GET .../work/{workId}`, `get_ask_work`, `ask.work` events, embedded tracked-work snapshots) returns
  `MissionCount` and `TargetCount` in place of `Missions` and `Targets`.
- `GET /api/v1/planning-sessions/{id}` (and the create, message, stop, and stop-turn responses) and
  `get_backlog_planning_session` return `PlanningSessionDetail { Session, MessageCount, Captain, Vessel, LinkedObjectiveCount }`
  with no `Messages`. MCP `get_backlog_planning_session` no longer embeds the linked backlog items; list them with
  `list_backlog` filtered by `planningSessionId`.
- `ObjectiveRefinementSessionDetail` (`GET /api/v1/objective-refinement-sessions/{id}`, the create, message, and stop
  responses, `get_backlog_refinement_session`) returns `MessageCount` in place of `Messages`.
- MCP `dispatch_backlog_planning_session` returns `PlanningSessionDispatchResult { voyage, linkedObjectiveCount }`.
- `POST /api/v1/objectives/reorder`, `POST /api/v1/backlog/reorder`, `reorder_objectives`, and `reorder_backlog_items`
  return `ObjectiveReorderResult { Updated, Items: [{ ObjectiveId, Rank }] }` instead of the reordered objectives.
- `list_backlog_refinement_sessions` accepts `pageSize` up to 1000 (it was 100).
- .NET clients: `ArmadaClient.ListPlanningSessionsAsync`, `ListObjectiveRefinementSessionsAsync`, and
  `ListBacklogRefinementSessionsAsync` keep their names (the dashboard parity manifest) but take an `EnumerationQuery`
  and return one page (`EnumerationResult<T>`) instead of a whole list. In `ArmadaApiClient` the refinement
  readers are `EnumerateObjectiveRefinementSessionsAsync`, `EnumerateBacklogRefinementSessionsAsync`, and
  `EnumerateObjectiveRefinementMessagesAsync`. New: `ListPlanningSessionMessagesAsync`, `ListObjectiveRefinementMessagesAsync`,
  `EnumerateAskWorkAsync`, `EnumerateAskWorkMissionsAsync`, `EnumerateAskWorkTargetsAsync`,
  `EnumerateAskProposalsAsync`, `EnumerateAskToolCallsAsync`, and `EnumerateAskTurnToolCallsAsync`. The reorder methods
  return `ObjectiveReorderResult`. `Armada.Client.Models.PlanningSessionDetail` moved to `Armada.Core.Models`.

#### Limits

- Objectives and backlog items (create, update, refinement apply, and the voyage and session links Armada adds):
  `Tags`, `AcceptanceCriteria`, `NonGoals`, `RolloutConstraints`, `EvidenceLinks`, and `SuggestedPlaybooks` at 256;
  every id list at 1000. A refinement summary with a longer list is refused before it is broadcast or applied.
- Reorder requests: at most 1000 items. `POST /api/v1/ask/threads/delete/multiple` and `delete_ask_threads`: at most
  1000 IDs.
- Memory `Tags` at 256 on create and update. Planning `SelectedPlaybooks` at 256. Quick action `Arguments` at 256.
- Planning dispatch fails with `CollectionLimitExceeded` naming the dispatched voyage when linking it would push an
  objective's id lists over 1000.

#### Added

- Complete usage-selection enforcement/recovery: persist classified shared-account provider cooldowns against actual execution attribution; retain retry hints in history; distinguish proven-unstarted cleanup from ambiguous launches. Add audited, revision-checked administrator permissions for eligible fallback and soft-reserve exceptions through Dashboard, REST, MCP and .NET clients. Preserve strict assignments and all hard gates. Migration 127 and four-provider contention/lifecycle tests accompany the change.

- REST: `POST /api/v1/ask/threads/{id}/work/enumerate`, `.../work/{workId}/missions/enumerate`,
  `.../work/{workId}/targets/enumerate`, `.../proposals/enumerate`, `.../messages/{messageId}/tool-calls/enumerate`,
  `.../turn/tool-calls/enumerate`, `POST /api/v1/planning-sessions/{id}/messages/enumerate`, and
  `POST /api/v1/objective-refinement-sessions/{id}/messages/enumerate`. All are owner-scoped like the parent read.
- MCP: `list_ask_work`, `list_ask_work_missions`, `list_ask_work_targets`, `list_ask_proposals`, `list_ask_tool_calls`,
  `list_backlog_planning_session_messages`, and `list_backlog_refinement_session_messages` (read-only, so captains in a
  conversation may call them).
- Planning, objective, and refinement session enumeration now page and filter in the database. Planning sessions remain
  SQLite only.
- Dashboard, mobile, and TUI load transcripts newest page first, with older pages on request. Work cards show
  "Showing N of total rows" when a voyage has more missions than the first page.

### Bounded enumeration: captains, Harbors, runtimes, model endpoints, personas, skills, CLI permissions

- **Breaking:** `GET /api/v1/runtimes/mux/endpoints` returns one page (`MuxEndpointPage`: `Objects`, `TotalRecords`, `TotalPages`, plus `HarborId`, `ConfigDirectory`, `ErrorCode`, `ErrorMessage`) instead of `MuxEndpointListResult.Endpoints`, ordered by name; `pageNumber` and `pageSize` (1 to 1000, default 10) page it, and `POST /api/v1/runtimes/mux/endpoints/enumerate` is its POST twin. An endpoint reporting more than 256 headers is a 400 `CollectionLimitExceeded`.
- **Breaking:** `GET /api/v1/captains/{id}/tools` and MCP `get_captain_tools` return `Tools` as one page (`EnumerationResult<CaptainToolSummary>`, ordered by source kind, source, and name) with `ToolCount`, `McpToolCount`, `RuntimeBuiltInToolCount`, and `SnapshotUtc`; `pageNumber`, `pageSize`, `sourceKind`, and `refresh` select the page (a probe snapshot is reused for 60 seconds unless `refresh=true`). `POST /api/v1/captains/{id}/tools/enumerate` is the POST twin. `Servers` is bounded at 256 (more is a CollectionLimitExceeded error, never a silent cut).
- `POST /api/v1/harbors/enumerate`, `POST /api/v1/model-endpoints/enumerate`, `POST /api/v1/cli-permissions/rules/enumerate`, `GET /api/v1/harbors/{id}/jobs` (+ `POST .../jobs/enumerate`, MCP `list_harbor_jobs`), `GET /api/v1/personas` (+ `POST .../enumerate`), and MCP `enumerate` harbors, model_endpoints, cli_permission_rules and personas now count and cut the page in the database (all four providers) with the caller's visibility applied before counting, so `TotalRecords` is exact; ordering breaks ties by id. Personas and skills no longer drop invisible rows after paging (pages were short and totals counted rows the caller could not see).
- Writes reject collections over their limits (400 / MCP InvalidArgument / WebSocket InvalidArgument, `Code` `CollectionLimitExceeded`): Harbor `Capabilities` (256, on create and on the Harbor link handshake, which is refused with the reason), model endpoint `Headers` and `InferenceOptions.AllowedTools` (256), persona `CaptainPriorities` (256), Harbor probe `Arguments` (256), and captain bulk delete `Ids` (1000; REST `POST /api/v1/captains/delete/multiple`, MCP `delete_captains`).
- A model endpoint create (and duplicate) ignores a caller-supplied `HealthHistory`; the history is server-owned and keeps at most 500 records.
- Harbor metrics (`GET /api/v1/harbors/{id}/metrics`, MCP `get_harbor_metrics`) bound every list: `LaunchSpeed` lists the 15 busiest runtimes and aggregates the rest into one `IsOther` entry (16 at most), token `Series` (overall and per bucket) list the top 19 runtime and model pairs plus one `IsOther` aggregate (20 at most), and `Link.Segments` is coalesced to bucket resolution (`SegmentsCoalesced`, `RawSegmentCount`) above 1000 stretches. No data is dropped: aggregates carry the totals.

### Bounded enumeration: settings, accounts, summaries, and delivery

- `GET /api/v1/token-usage/summary` and MCP `token_usage_summary` reject a window and `bucketMinutes` that would produce more than 1000 buckets (REST 400 / MCP `InvalidArgument`, Code `CollectionLimitExceeded`) and a `bucketMinutes` above 527040. **Shape change:** `ByModel` and each bucket's `Models` list only the `modelLimit` most-used models (new parameter, default 10, 1 to 100); the rest are summed into the new `OtherModels` aggregate (model `(other)`) with `OtherModelCount`, and `ModelCount` gives the distinct count. The dashboard and TUI draw the `(other)` series.
- `GET /api/v1/request-history/summary` has the same 1000-bucket and 527040-minute bounds. `POST /api/v1/request-history/delete/multiple` rejects more than 1000 ids and deletes nothing.
- **Shape change:** `POST /api/v1/tenants/lookup` returns one page (`PageNumber`, `PageSize` 1 to 1000, default 10, from the body or querystring) of the active tenants for the email, ordered by name, with `PageNumber`, `PageSize`, `TotalPages`, and `TotalRecords`; it is paged and counted in the database. The dashboard, mobile, and TUI login pickers read the pages explicitly. `ArmadaClient.LookupTenantsAsync` takes `pageNumber` and `pageSize`.
- `PUT /api/v1/settings` rejects `Import.AllowedRoots`, `Import.ExcludedDirectoryNames`, or `FleetActions.OfflineHarborIds` over 256 entries before applying anything; `RepositoryHealth.ScoredCriteria` and push categories keep one entry per defined value.
- `POST /api/v1/push/devices/enumerate`, `POST /api/v1/incidents/enumerate`, `POST /api/v1/runbooks/enumerate`, and `POST /api/v1/runbook-executions/enumerate` (and their GET twins and the MCP `enumerate` entity types) page and count in the database in every provider instead of loading every row. Incidents and runbook executions are stored in new `incidents` and `runbook_executions` tables (schema migration 102); their snapshot events stay as history, and existing snapshots are imported once at startup. Incidents order by last update then id (a regular user sees the incidents they own); runbooks order by file name then id.
- **Shape change:** `POST /api/v1/releases/{id}/github/pull-requests/enumerate` orders pull requests by number (newest first) then repository and reads only the requested page from GitHub. `ArmadaClient.GetReleaseGitHubPullRequestsAsync` (and `ArmadaApiClient`'s) now takes an `EnumerationQuery` and returns one page (`EnumerationResult<GitHubPullRequestDetail>`) instead of reading every page; the dashboard and mobile release pages load more on demand and the TUI grid pages on the server.
- Stored delivery lists are bounded on every write: deployment `CheckRunIds`, release `VoyageIds`/`MissionIds` (including the missions the linked voyages expand to)/`CheckRunIds`/`Artifacts`, incident `RescueMissionIds`, and upsert `ObjectiveIds` at 1000; environment `VerificationDefinitions` and their `Headers`, runbook `Parameters`/`Steps`, and execution `ParameterValues`/`CompletedStepIds`/`StepNotes` at 256. Operational appends (deployment verification and monitoring, mission recovery) past a limit are rejected explicitly. A runbook derived from a playbook with more steps or parameters than 256 reports the rest in `OmittedStepCount`/`OmittedParameterCount`. Delivery lists (environments, deployments, releases) get an id tie-break in their order.

### Bounded collections: merge queue, fleet actions, check runs, battery, stage outcomes, handoff artifacts

Part of the bounded enumeration contract ([docs/ENUMERATION.md](docs/ENUMERATION.md)). Breaking shape changes:

- `GET /api/v1/fleet-action-runs/{id}` and MCP `fleet_action_run_status` return `{ Run }` only; `Targets` is removed.
  Page targets with `POST /api/v1/fleet-action-runs/{id}/targets/enumerate` or MCP `enumerate` (`fleet_action_run_target`).
  The Helm `action status` command, the TUI re-run action and the dashboard page every target page explicitly.
- `GET /api/v1/battery/runs/{id}` and MCP `get_battery_run` no longer embed `Results`. New: `GET /api/v1/battery/runs/{id}/results`,
  `POST /api/v1/battery/runs/{id}/results/enumerate` and MCP `list_battery_results` (paged in the database in all four
  providers; `Status` filters by outcome). Armada.Client adds `ListBatteryRunResultsAsync` and `EnumerateBatteryRunResultsAsync`.
- `POST /api/v1/check-runs/sync/github-actions` returns `CheckRunIds` instead of embedded `CheckRuns`, reads one GitHub
  page (`RunCount` 1-100, new `PageNumber`) and reports `SourceTotalCount`, `SourceTotalPages`, `FetchedCount` and `FilteredOutCount`.
- Limits (REST 400 / MCP `InvalidArgument`, `Code` `CollectionLimitExceeded`): merge purge `EntryIds` (1000); fleet action
  `RequiredTools`, `Inputs`, each input's `AllowedValues` and run `InputValues` (256), run `VesselIds` (1000; the per-run
  target maximum is now at most 1000, was 5000); check-run import `Artifacts` and workflow `ExpectedArtifacts` used by a
  check run (256); battery run `Packs` (256); failure-cause rule `Match` lists (256).
- Battery packs are paged from disk (only the page's manifests are read), ordered by pack directory name. A manifest list
  over 256 entries makes the pack malformed; `BatteryPackInfo` adds `TaskCount` and `ToolchainCount`, and `Errors` holds at
  most 256. Seeded-set grading stores the first 256 false positives and adds `FalsePositiveCount`.
- Failure-cause rules are paged in the database (all four providers) instead of loaded whole.
- Handoff artifacts bound `Findings`, `AcceptanceCriteria` and `CompletionLines` to 256 entries at build time, ending a
  longer list with a marker entry that names the omitted count.

### Bounded enumeration: configuration catalogs and MCP enumerate

- Pipelines, playbooks, prompt templates, workflow profiles, project profiles and skills (REST list and enumerate routes, MCP `enumerate`) apply the caller's visibility in the database before counting. A regular user's pages are now full and `TotalRecords` counts only rows the caller can see; previously the page was cut first and invisible rows were dropped afterwards. Ordering breaks ties by id.
- Breaking: the default page size of the workflow-profile, project-profile and skill queries is 10 (was 25), and their querystring `pageSize` is normalized into 1..1000 (was 1..500), matching the shared contract.
- Breaking: MCP `list_prompt_templates` pages in the database with the standard contract: `pageSize` defaults to 10 (was 25) and is normalized into 1..1000 (was capped at 100).
- Breaking: configuration lists are limited to 256 entries (`CollectionLimits.MaxConfigItems`) on every write path: workflow-profile `LanguageHints`, `RequiredInputs`, `ExpectedArtifacts`, `Environments` (REST create/update/validate, MCP create/update/validate); pipeline `Stages` (REST, MCP, WebSocket create/update); project-profile `PersonaOverrides` and `Skills` (create/update/validate). More is REST `400` / MCP `InvalidArgument` with `Code` `CollectionLimitExceeded`, and nothing is stored.
- Breaking: `POST /api/v1/workflow-profiles/delete/multiple` and MCP `delete_workflow_profiles` reject more than 1000 ids with `CollectionLimitExceeded`.
- Breaking: MCP `enumerate` rows for `missions` and `voyages` with `includeDescription=true` are scalar rows (the summary fields plus `Description`) instead of full Mission / Voyage models, so a page never embeds playbook snapshots, selected playbooks or assignment blockers. `harbors` and `model_endpoints` pages now carry `TotalPages` like every other entity type.
- Helm `playbook show`, `playbook remove` and `voyage create --playbook` resolve playbooks across every page instead of the first page; TUI pipeline, playbook and workflow-profile pickers read every page.

### Handoff and landing integrity

- Final landing verifies the integrated commit on the owning host and publishes that exact SHA. Failed, timed-out, unavailable or mutating checks refuse publication; merge-queue passes and explicit skips now have durable receipts with commit, command, exit code and timestamps. Armada additionally runs focused integration suites even with a smoke-only workflow profile.
- MergeAndPush publishes from the isolated dock and leaves dirty or divergent developer checkouts untouched. LocalMerge only fast-forwards to the verified commit. Harbor-only landing retries no longer require an Admiral-side clone, and disconnected Harbors cannot fall back to local execution.
- Conditional landing and merge-queue status writes preserve concurrent cancellation/newer attempts. Queue reconciliation records the verified integration SHA before publication for restart recovery.
- Cancellation and deletion preserve tenant-scoped mission archives with failure, branch, commit, dock, stage attempts and recent diagnostics. Cascade cleanup retains archives; the receipt explicitly distinguishes stopping recovery from verified resolution.
- Health reports include the running binary's embedded build version and source commit. Updated landing-mode guidance and translations describe isolated publication.
- A captain whose Harbor lost its link to the Admiral is unreachable, not stalled. It records one `captain.unreachable` event (typed payload: `harborId`, `since`, `lastActivityUtc`), starts no recovery, counts no recovery attempt, and keeps its mission `InProgress` for up to the new `HarborDisconnectGraceMinutes` setting (default 60, 0 turns the grace off, 0 to 1440); after the grace it is handed to normal stall recovery. Previously a DNS outage of the Admiral's host name made every health check record `captain.stalled` and `captain.stop_unconfirmed` (317 of each in 56 minutes) without the attempt counter advancing.
- When the Harbor reconnects (after its first heartbeat, or 30 seconds), the captain is reconciled against the job's real state and `captain.reconciled` records the outcome: a captain still working resumes with its stall clock restarted at the reconnect; a pending stop of a job that is still running and silent is re-sent (`captain.stop_redelivered`) and recovery continues once it is confirmed; a stop is cancelled, and the waiting attempts given back, when the job reported activity after it; a job that already exited is left to the normal exit path.
- A stop the owning host cannot confirm no longer re-enters recovery on every health check: one `captain.stop_unconfirmed` per episode (typed payload with the attempt, purpose and next retry), each attempt counts ("Automatic recovery N of M" advances), and retries back off 1, 2, 4, 8, then 15 minutes, with one `captain.stalled` per real attempt that says it follows an unconfirmed stop. The episode is rebuilt from its events after an Admiral restart, so a restart does not restart the retries.
- The black box resolves the Open entries of a mission that later completes (`mission.completed`, or `mission.landing_reconciled` when its work is proven landed): resolution `Resolved`, note "Mission completed after this failure at <utc>; commit <sha>" (plus the landed commit when known), a System note, and recomputed expiry. Operator-resolved entries are left alone; pinned entries stay pinned. Recovery paths that no longer apply to the mission carry `notApplicableReason` ("Not applicable: the mission is Complete."), which the brief, summary and dashboard show instead of recommending them. New rule BBX-RECOV-006 describes an unconfirmed stop while the Harbor was disconnected as "Harbor link lost; the captain may still be working" (rules version 3).

### Added

- Vessel **Cleanup** (Vessels and vessel page action menus) opens a read-only inventory of the vessel's docks, orphaned worktrees, and Armada-managed local branches (`armada/` prefix), grouped as Safe to clean up, Still in use, or Unknown disposition, each with its owning voyage/mission/dock, reason, and measured size (none is shown when it cannot be measured). Resources are inspected on the owning Admiral or Harbor host; a disconnected Harbor makes them Unknown. Active, queued, review, LandingFailed, captain-held, voyage-active, and merge-queue (including failed entries) references keep resources in use; dirty worktrees, unmerged work, shared paths, and paths outside Armada's docks stay Unknown. Only Safe resources can be selected; after confirmation each one is revalidated immediately before removal through the existing dock purge and git worktree/branch primitives, with per-item Deleted/Skipped/Failed results and a refreshed inventory. Remote branches, default branches, and the primary checkout are never removed. New routes: `GET` and `POST /api/v1/vessels/{id}/cleanup`; .NET client `GetVesselCleanupInventoryAsync` / `RunVesselCleanupAsync`.
- Workflow profiles carry two unit-test commands: `UnitTestCommand` (full suite) and the new `AbbreviatedUnitTestCommand` (a fast subset). The abbreviated one runs for the new `AbbreviatedUnitTest` check type (the operator choosing directly) and in post-stage checks when `[ARMADA:UNIT-TESTS] abbreviated` appears in the mission description or, failing that, the stage persona's prompt (for example a customized Test Engineer prompt template); `[ARMADA:UNIT-TESTS] full` forces the full suite, and with no directive the full command runs. An unset abbreviated command falls back to the full one. Migration 100 adds `abbreviated_unit_test_command` on every database. The dashboard, TUI and mobile workflow-profile forms show both fields with tooltips explaining how each is chosen, and `StageCheckResult` records the `UnitTestScope` used.
- `POST /api/v1/memories/enumerate` enumerates memories with a `MemoryEnumerateRequest` (every `EnumerationQuery` field plus `Search`, `Type`, `Topic`, `TopicContains`, `VesselName`, `SummaryContains`, `Scope`, `MinSalience`, and `SortBy`), returning `EnumerationResult<Memory>` like the other enumerate routes. `GET /api/v1/memories` accepts the same fields as query parameters (it previously dropped `order`, `createdAfter`, `createdBefore`, `voyageId`, and `missionId`). Visibility, filtering, sorting (including by vessel name) and paging now run in the database on SQLite, PostgreSQL, SQL Server and MySQL instead of loading every visible memory. Without `SortBy` or `Order` the historical order (salience, then newest) is kept. New `EnumerateMemoriesAsync` on `Armada.Client` and the Core `ArmadaApiClient`, and `enumerateMemories` in the dashboard client; the MCP `enumerate` tool honors `order` for memories.
- The dashboard Memories page sorts, filters (vessel name, type, topic, summary, salience, visibility, search) and pages on the server through the enumerate route; its strings are translated in every locale.

### Workflow profiles over MCP

- New MCP tools `get_workflow_profile`, `create_workflow_profile`, `update_workflow_profile` (partial update: only the fields passed change; an empty string clears a command, fleetId or vesselId), `delete_workflow_profile`, `delete_workflow_profiles`, `validate_workflow_profile`, `resolve_workflow_profile` and `preview_workflow_profile`. Every settable field (name, description, scope, fleetId, vesselId, isDefault, active, ownershipScope, language hints, every command, required inputs, expected artifacts and environments) is in the schemas. Reads are Authenticated; writes and validate need a tenant admin, as over REST. Ask Armada treats get/validate/resolve/preview as read-only and the writes as proposals that need approval.
- REST and MCP share `WorkflowProfileAccessService` (visibility, ownership, validation, unique default). A non-admin can no longer reference another tenant's fleet or vessel in a profile (refused as "not found", 400).
- New `POST /api/v1/workflow-profiles/delete/multiple` (TenantAdmin) returns `DeleteMultipleResult`, skipping missing, foreign or non-editable ids.
- .NET client: `EnumerateWorkflowProfilesAsync` and `DeleteWorkflowProfilesBatchAsync`; dashboard client: `enumerateWorkflowProfiles` and `deleteWorkflowProfilesBatch`.

### Fixed

- WebSocket `transition_mission_status` now applies the same gates as REST and MCP: it refuses to move a mission out of `Review` (other than to `Cancelled`), returns the manual-handoff refusal while the agent or its exit/stage check still owns the mission, and lands a write mission's branch for `WorkProduced`/`Complete` instead of writing the status (`Conflict` when no active dock or landing is unavailable). Previously it could mark a mission Complete without landing its branch.
- Landing conflicts on Harbor docks: CHANGELOG conflict resolution and `git merge --abort` now run through the dock's own host executor (with the dock host's shell), conflicts report their file list and always abort, and merge failures are preserved when resolution or cleanup also fails. LandingFailed and terminal WorkProduced missions keep their dock (completion and orphan reclamation no longer remove it; intermediate pipeline stages still clean up), and retry_landing on a missing dock folder fails with a "Dock missing" reason. Unsuccessful retry_landing responses always carry a reason.

- Ask Armada: tool-call cards (and the streamed reply text and thinking) no longer disappear when you leave a conversation while the captain is still answering and come back, reload, or reconnect. The reply and its tool calls are persisted only when the turn ends, so `GET /api/v1/ask/threads/{id}` now returns `ActiveTurn` (`AskTurnProgress`: turn id, reserved reply id, text, thinking, and tool calls so far) while a turn runs, and the dashboard and mobile app restore the live reply from it, merged with socket events by call id so no card is shown twice. A turn that is stopped or crashes now keeps the tool calls it already made on its error message, and error messages show those tool calls (expandable, with arguments and results) instead of dropping them.
- Allow bounded quiet tool waits for Claude Code, Codex, Mux and API captains using `ToolWaitHardLimitMinutes` (default 60). Retain docks after failed stall recovery so uncommitted work survives, and remind personas to announce long commands and defer full suites to post-stage checks.

### Fleet action scan and test runs

- Add Findings outcomes counted separately from successful and failed targets, fourteen audit/test output parsers, redacted secret scan output, persisted scan summaries, and mission templates using a named source action through `{{scan.summary}}`.
- Add executable preflight with `ToolMissing:<tool>` skips, offline network skips, optional Windows commands, and typed runtime inputs with defaults and validation before dispatch. REST, MCP, SDK models, Postman examples, and the dashboard run dialog carry the new fields. Migration 101 preserves action options and run snapshots across all database providers.

### Handoff and landing resilience

- Record failed landing callbacks as LandingFailed; periodically flag verified merge-queue missions missing a queue entry after five minutes for manual recovery.

- Manual handoff (REST and MCP `transition_mission_status` to Complete) no longer requires an active dock when there is nothing to land: a WorkProduced or LandingFailed mission whose recorded commit and branch are already contained in the vessel's target branch (proved with `git merge-base --is-ancestor` on the Admiral-side repository) moves straight to Complete, clears its stale failure reason, records `mission.completed`, and lets its voyage complete. Missions that may still hold unlanded commits, or whose repository cannot be checked, keep the active-dock error unchanged.

- Show queued/running stage verification, ignore stale exit results, land manual handoffs through the normal pipeline, treat infrastructure checks as unverified, share and limit check execution, preserve concurrent CHANGELOG entries, integrate current landing targets, and deduplicate rescues while resolving their originals.

### Rework prompts built from the handoff artifact

- The rework Worker's prompt replaces the former one-paragraph instruction (about 150 words, eight demands) with a structured section: the reviewer's numbered findings (severity, file, line and required fix) taken from its handoff artifact as rendered within the reader's handoff budget, findings that did not fit named in the did-not-fit list, the rework demands as a numbered list with one demand per line, and the output contract (`[ARMADA:RESULT] COMPLETE`) repeated at the end. A review without structured findings, or a launch without an artifact, falls back to the rendered handoff block. The findings are delivered once (not again in the evidence block); every former demand is kept. It applies to all prompt variants; non-rework prompts are unchanged. No migration. The effect on the battery has not been measured.

### Persona prompt variants for battery comparison

- Persona prompts render as one of three variants through the existing template path: Current (today's default, unchanged), Lean (one demand per line, the output contract stated first and repeated as the last line) and Compact (a shorter tier for small-context readers). Built-in `persona.<name>.lean` and `persona.<name>.compact` templates ship for the Worker, Test Engineer, Judge and Architect and appear in `list_prompt_templates`; completion and signal lines are identical in every variant, and acceptance criteria and project rules are untouched. The variant is chosen by a voyage captain override's `PromptVariant`, then the captain's `promptVariant` runtime option, then Current. A fixture battery run takes `promptVariant` (REST body and `run_battery`) and records a non-Current variant in its configuration.

### Stage outcomes record contract repairs

- `StageOutcome.ContractRepairKind` (nullable; `CompletionLineMissing`, `CompletionLineMalformed`, `CommitMissingRecoveredFromRepo`, `VerdictNonCanonical` or `PlanBlockNonCanonical`) records the contract repair Armada applied to the attempt, read from the latest `mission.contract_repaired` event written since the attempt started. Migration 98 adds the `contract_repair_kind` column to `stage_outcomes` on SQLite, PostgreSQL, SQL Server and MySQL; existing rows read as null. The field is returned by the stage outcome REST routes and the `get_stage_outcome` / `list_stage_outcomes` MCP tools. The `mission.contract_repaired` event is still emitted for every repair.

### Ecosystem detection, command catalog and vessel command overrides

- `VesselEcosystemDetector` detects a vessel's ecosystems (.NET, Maven, Gradle, Node, Python, Ruby, Go, Rust, PHP, C/C++, Swift, Dart, Elixir, Container) from marker files at the top level and one level down, with the package manager the lockfile selects (npm/pnpm/yarn/bun, uv/poetry/pip, Gradle or Maven wrapper) and the relative root.
- `EcosystemCommandCatalog` gives a default command per ecosystem and intent (Build, Test, Lint, Audit, Outdated, Licenses, Secrets) with POSIX and Windows variants, required tools, network need and an audit parser id, or an explicit NotSupported; osv-scanner is the universal audit fallback and gitleaks the secrets scan.
- `EcosystemCommandResolver` resolves an intent to the vessel override, then a repo script (package.json scripts, Makefile/justfile target, composer scripts, Gradle wrapper), then the catalog default, and reports the source.
- Vessels gain nullable `TestCommand`, `LintCommand` and `AuditCommand` overrides (schema migration 99 on all four providers), exposed through REST, MCP `add_vessel`/`update_vessel`, the .NET client, the dashboard vessel form and the Postman collection.
- Fleet action templates accept `{{vessel.ecosystems}}`, `{{vessel.testCommand}}`, `{{vessel.lintCommand}}` and `{{vessel.auditCommand}}`; existing variables are unchanged.

### pi runtime

- **pi as a captain runtime.** New captain runtime `Pi` for the pi coding agent (pi.dev, verified with pi 1.4.0 on macOS): `armada captain add pi-1 --runtime pi`. Captains launch `pi -p --mode json --no-session` with the prompt on stdin, `--model provider/id`, and reasoning effort mapped 1:1 to `--thinking off|minimal|low|medium|high`. `AgentRuntimeEnum.Pi` is appended last (runtimes are stored by name; no migration). The CLI, settings and MCP accept `pi`, `Pi` and `pi-coding-agent`.
- pi exits 0 in JSON mode even when the provider fails, so Armada reads the stream: a run fails unless it reached `agent_end` with a normal stop (`error`, `aborted`, `length`, or no `agent_end` give a nonzero exit code). Provider errors are classified from the terminal records by their leading HTTP status (a retry that recovers is not reported). Token usage and cost come from each assistant `message_end`; mission output, Ask turns and planning sessions show readable text, thinking and tool calls, never raw JSON.
- pi missions write their instructions to `AGENTS.override.md` (pi reads it before `AGENTS.md` and `CLAUDE.md`), carrying the repository's `AGENTS.md` into it.
- **Armada MCP for pi.** `armada mcp install` configures `~/.pi/agent/mcp.json` (or `$PI_CODING_AGENT_DIR/mcp.json`) when pi is installed. A captain launch with a scoped session token writes a git-excluded `.pi/mcp.json` into the working directory (the token only as `${ARMADA_MCP_TOKEN}` from the environment, Armada tools exposed through pi's tool search) and passes `--approve` so pi loads it; the file is removed, or a repository's own file restored, before the exit is reported. `--approve` also loads the repository's `.pi/extensions` and `.pi/settings.json`, the same trust as running its code with bash.
- **Approve in Armada for pi.** Armada ships a pi extension, `Pi/armada-permission-gate.ts`, in the Admiral and Harbor build output and loads it with `--extension` under the ApproveInArmada policy. Its `tool_call` hook sends `bash`, `powershell` and any other tool that is not a file tool or an Armada MCP tool to `cli_permission_prompt`, so the request shows up under Approvals and in Ask; approving runs the command, denying returns the approver's reason to the model as the tool result and the mission continues, and an unreachable Admiral or a timeout blocks the command (fail closed). pi's `bash` is reported as `Bash`, so existing Bash permission rules apply. The resolver no longer records a `RuntimeUnsupported` fallback for pi (a launch without a scoped token still runs as Refuse).
- **Refuse covers every pi shell tool.** Refuse and `AutoApprove=false` add `--exclude-tools bash,powershell`, so pi's optional Windows `powershell` tool is refused as well as `bash`. Bypass keeps pi's default (pi never prompts).
- On Windows the prompt is passed as an `@file` argument (a temporary file removed after the run) instead of stdin through pi's npm `.cmd` wrapper. Windows behavior is still unverified on a real Windows host.
- Orphan recovery of a crashed pi mission removes both the generated `.pi/mcp.json` and the generated `AGENTS.override.md` from the dock, so the dock stays clean and the next mission there carries the repository's `AGENTS.md` again.
- Harbors detect pi on PATH and confirm it with the first line of `pi --help`. The TUI, dashboard and docs (`docs/INSTRUCTIONS_FOR_PI.md`, `docs/PI_AS_ORCHESTRATOR.md`) list pi.

### Ask Armada conversation refresh

- Ask Armada conversations now have a refresh control that preserves the open conversation and filters, shows loading progress, and retains the previous list on failure.

### Memory enumeration: server-side paging, sorting and filtering

- `POST /api/v1/memories/enumerate` enumerates memories with a `MemoryEnumerateRequest` (every `EnumerationQuery` field plus `Search`, `Type`, `Topic`, `TopicContains`, `VesselName`, `SummaryContains`, `Scope`, `MinSalience`, and `SortBy`), returning `EnumerationResult<Memory>` like the other enumerate routes. `GET /api/v1/memories` accepts the same fields as query parameters (it previously dropped `order`, `createdAfter`, `createdBefore`, `voyageId`, and `missionId`). Visibility, filtering, sorting (including by vessel name) and paging now run in the database on SQLite, PostgreSQL, SQL Server and MySQL instead of loading every visible memory. Without `SortBy` or `Order` the historical order (salience, then newest) is kept. New `EnumerateMemoriesAsync` on `Armada.Client` and the Core `ArmadaApiClient`, and `enumerateMemories` in the dashboard client; the MCP `enumerate` tool honors `order` for memories.
- The dashboard Memories page sorts, filters (vessel name, type, topic, summary, salience, visibility, search) and pages on the server through the enumerate route; its strings are translated in every locale.

### Dashboard: consolidated navigation

- **Fewer sidebar sections.** The sidebar is now Dashboard, Ask Armada, then OPERATIONS (Needs You, Dispatch, Fleet
  Actions, Missions, Activity), BUILD (Vessels, Captains, Delivery), CONFIGURATION (Configuration), and SYSTEM (API
  Explorer, Settings). The ACTIVITY and DELIVERY sections are gone: Activity sits under Missions, and Delivery moved
  into BUILD. The Activity, Dispatch, and Settings tooltips name their new tabs.
- **Pages that became tabs.** Jobs is the Jobs tab of Activity (`/activity?source=jobs`). Planning is the Planning tab
  of Dispatch (`/dispatch?tab=planning`, a session at `/dispatch?tab=planning&session=<id>`); Dispatch's tabs are now
  Dispatch, Planning, and Backlog. Storage (still global-admin only) and CLI Tool Permissions are tabs of Settings
  (`/server?tab=storage`, `/server?tab=cli-permissions`).
- **CLI Tool Permissions fits in a tab.** The page header is gone; pending requests and allow/deny rules are
  sub-sections (`section=requests|rules`), and `request=<id>` still highlights one request. Approving and denying
  requests, creating and deleting rules, and captain policies work as before, and rules gain an **Edit** action
  (pattern, action, and description; scope and target stay fixed). The server settings section links to the tab, and
  the tab links back to the default policies for global admins.
- **Old URLs redirect, nothing 404s.** `/jobs`, `/storage`, `/cli-permissions` (with its `tab` and `request` query, for
  example `/cli-permissions?tab=rules&request=X` opens `/server?tab=cli-permissions&section=rules&request=X`),
  `/planning`, and `/planning/<id>` (keeping the session id) redirect to the new tabs. In-app links, Needs You inbox
  items, and push notifications for CLI permission requests point at the new locations.
- **The command palette (Ctrl/Cmd+K) still finds Planning, Jobs, Storage, and CLI Tool Permissions** by name and opens
  their tabs. The TUI (`armada tui`) and the mobile app mirror the same consolidation. No REST or MCP API changed.

### Restart starts a Pending mission when a captain is free

- `POST /api/v1/missions/{id}/restart`, MCP `restart_mission`, the WebSocket `restart_mission` command, and
  `armada mission restart` now accept a `Pending` mission. It keeps its state, takes the optional new title and
  description, and is dispatched at once when a captain can take it; otherwise it stays `Pending` and the response is
  still `200`. Any other status than Pending, Failed, LandingFailed, or Cancelled still returns `409`, and the message
  lists Pending.
- A restarted Failed, LandingFailed, or Cancelled mission is reset as before and then also dispatched immediately
  instead of waiting for the next dispatch cycle. Normal dispatch rules apply (voyage status, pipeline dependencies,
  vessel concurrency, requested captain).
- The dashboard's Home and Missions row menus offer **Start** on Pending missions; the Missions menu shows **Restart**
  only for Failed, LandingFailed, and Cancelled missions.

### Vessel form sizing

- Create/Edit Vessel now uses 95% of the viewport width and height, with scrolling inside the modal.

### Fixture battery: data-defined packs and the C# pack

- **Packs as data.** A pack lives in `battery/<pack>/` and has a `battery-pack.json` manifest, documented in
  `battery/README.md`. The manifest names the fixture, the tasks, the persona each task tests, how each task is graded
  and the toolchain the Harbor needs. There are five graders: `command`, `byteComparison`, `mutation`, `seededSet` and
  `rubric`. Adding a language or a non-code domain means adding a pack.
- **The C# pack** (`battery/csharp`) holds a small inventory solution with a dependency-free test runner and the ten
  template tasks: add a member, a coordinated two-place edit, fix a bug from a failing test, a BOM and CRLF edit
  (checked byte for byte), write tests (checked with mutation), the Judge negative and positive controls, an
  `armada-plan` request, a seeded lint and a voyage summary. `battery/** -text` in `.gitattributes` keeps the fixture
  byte-exact.
- **Runner.** Before each task the fixture is reset. The task is then dispatched as a real mission on the pack's
  fixture vessel, which is created on request, under the new built-in `ModelEvaluation` pipeline with no landing. It is
  graded in its worktree on the host that ran it. A missing toolchain makes a task could-not-run, never failed. Runs
  record their seed, sampling settings, run count (default 3), battery version and configuration revision. They share
  Evaluate's concurrency limits. Stage outcomes of battery missions are tagged `IsEvaluation`.
- **REST, MCP and client.** The REST routes are `GET /api/v1/battery/packs`, `POST /api/v1/battery/runs` (global
  admin or tenant admin) and `GET /api/v1/battery/runs/{id}`. The matching MCP tools are `list_battery_packs`,
  `run_battery` and `get_battery_run`. The .NET client methods are `ListBatteryPacksAsync`, `RunBatteryAsync` and
  `GetBatteryRunAsync`. Runs persist on all four database providers (migration 95: `battery_runs`,
  `battery_task_results`).
- **Settings.** `Evaluation.BatteryDirectory` overrides where packs are read from. `Evaluation.BatteryTaskTimeoutMinutes`
  (default 60) bounds each task's mission.

### Missions and voyages carry an IsEvaluation flag

- **Stored on all four databases.** `Mission.IsEvaluation` and `Voyage.IsEvaluation` (default false) are persisted by
  migration 96, which adds `is_evaluation` to `missions` and `voyages` on SQLite, PostgreSQL, MySQL and SQL Server.
- **Set at dispatch.** REST `VoyageRequest.IsEvaluation`, MCP `dispatch` and `create_mission` `isEvaluation`, and the
  .NET client `VoyageCreateRequest`/`DispatchRequest.IsEvaluation` set the flag. Missions inherit it from their voyage
  and from the mission they are derived from (rework, judge, architect, rescue). Fixture battery runs dispatch with it
  set.
- **Stage outcomes are tagged from it.** A stage outcome's `IsEvaluation` now comes from its mission's flag instead of
  being inferred from the vessel's `ModelEvaluation` pipeline.
- **Dashboard.** Missions and voyages that carry the flag show an `Evaluation` badge on list rows and detail headers.

### Evaluate: probe-only Quick model probes over REST, MCP and the .NET client

- **Evaluate a captain or a model endpoint.** `POST /api/v1/captains/{id}/evaluate` (global admin or tenant admin of the captain's tenant) and `POST /api/v1/model-endpoints/{id}/evaluate` (anyone who can read the endpoint) start a Quick Evaluate and answer `201` with the queued `ModelProbeRun` (`mpr_` ids); depth `Full` is `400` ("not implemented until Phase 5"). The probes run in the background through the captain's own runtime as Harbor jobs of kind `ModelProbe` (an endpoint runs through the API endpoint runtime as a transient captain that is never saved), each in a fresh temporary directory; a runtime that cannot launch gives `CouldNotRun` results with the reason, never `Failed`.
- **Read runs.** `GET /api/v1/model-probe-runs/{id}` returns the run with its six per-probe results; `GET /api/v1/model-probe-runs` pages runs (`captainId`, `modelEndpointId`, `status`). Global admins see every tenant, everyone else their own (another tenant's run is `404`); captain sessions are refused.
- **MCP and client.** MCP tools `evaluate_captain` (exactly one of `captainId` or `modelEndpointId`), `get_model_probe_run` and `list_model_probe_runs` enforce the same rules; the two readers are on the Ask read-only list. `ArmadaClient` adds `EvaluateCaptainAsync`, `EvaluateModelEndpointAsync`, `GetModelProbeRunAsync` and `ListModelProbeRunsAsync`. Evaluate runs never create stage outcomes and change no routing or captain settings. Runs left queued or running by an earlier Admiral process are marked `Failed` at startup. See [REST_API.md](docs/REST_API.md#evaluate-model-probe-runs) and [MCP_API.md](docs/MCP_API.md#evaluate). Phase 2, step 1 of [MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md).

### Judges may review their own captain's work

- **Self-review exclusion is configurable and off by default.** A Judge was never assigned to a captain that ran an earlier stage of the chain it reviews, so a voyage whose only eligible captains had authored the work left its Judges Pending forever. The new server setting `ExcludeReviewAuthorsFromJudge` (default false) controls this. Off: an idle non-author captain is still preferred, an author captain reviews the work when no other eligible captain is idle, and a requested author captain is honored. On: the previous exclusion, and the assignment blocker now says that the authors were excluded. See [CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md).

### Stage checks say whether a stage was verified

- **A skipped check no longer looks like a passed one.** Every stage check is now recorded on its mission as a `mission.stage_check` event whose payload is a `StageCheckResult`: `status` `Passed`, `Failed`, `Skipped`, or `CouldNotRun`, a `reason` (`RuntimeNotChecked`, `ReviewPersona`, `VerifierReportedBlocker`, `NoDock`, `NoWorkflowProfile`, `NoCommands`, `NoNewCommit`, `HarborDisconnected`, `TimedOut`, `Error`), the commands, the failed command and its exit code, pre-existing failures (commands that fail on the base commit too), and the duration. Before, the check returned nothing both when it passed and for every skip, so nobody could tell which stages were checked. Behavior is unchanged: the same results block the stage as before. `IMissionService.CheckStageWorkAsync` returns the result; `VerifyStageWorkAsync` still returns only the failure note. See [CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md). Phase 1, step 3 of [MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md).

### Every stage attempt is recorded with a suspected cause

- **One stage outcome per attempt.** When Armada handles a captain's exit it now stores a `StageOutcome` (`sto_` ids, table `stage_outcomes`, migration 92 on all four databases): the mission, voyage, vessel, captain, persona, attempt number and rework round; the runtime, model, provider, endpoint, Harbor, context size, sampling, tool settings, reasoning effort, prompt version and Armada version; the exit code, runtime failure kind, stage-check status and reason, failure kind and reason; what Armada did next (`Completed`, `Relaunched`, `OutputRepair`, `Escalated` with the next captain, `Failed`, `Interrupted`, `Cancelled`); and for a Judge, its verdict and the mission it reviewed. Recording never disturbs exit handling: a storage error is logged and skipped.
- **Suspected cause from editable rules.** Each attempt that fell short gets a suspected cause (`Protocol`, `InstructionFollowing`, `ToolUse`, `Context`, `Capability`, `NotTheModel`, `Unknown`, `Mixed`) from the first matching enabled `FailureCauseRule` (`fcr_` ids, table `failure_cause_rules`), ordered by priority then name. Rules match on persona, runtime, failure kind, runtime failure kind, stage-check status and reason, disposition and a failure-reason pattern (bounded by a 250 ms timeout). Thirteen built-in rules are seeded at startup; a rule you edit or disable is never overwritten, and a deleted one is restored. Unmatched shortfalls are `Unknown`, and each outcome records the rule that classified it. A Judge's own FAIL or NEEDS_REVISION is not counted as the Judge's shortfall.
- **Correctable.** `StageOutcomeService` can classify an outcome by hand (kept through later re-application) and re-apply the rules to past outcomes. There is no REST, MCP or dashboard surface yet; that follows in the rest of Phase 1. Phase 1, steps 4 and 5 of [MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md).

### Stage outcomes record the runtime version, the model digest and the escalation record

- **Runtime version.** Each stage outcome now records the agent runtime's version: the first line of `<cli> --version` (`claude`, `codex`, `gemini`, `cursor-agent`, `mux`, `opencode`) run on the host that ran the attempt (the Admiral's host or the attempt's Harbor), or for an API-endpoint captain on an Ollama endpoint, `Ollama <version>` from `GET /api/version`. Values are cached per captain and Harbor for 30 minutes (a probe that answers nothing for 5 minutes). Exit handling waits at most 3 seconds for a value that is not cached; a probe that fails, times out or is still running leaves the value null and never fails the exit.
- **Model digest.** For an Ollama endpoint, the outcome records the model's digest from `GET /api/tags` (a model name without a tag matches `:latest`), with the endpoint's credential, cached per endpoint, Harbor and model. Other providers, unknown models, error responses and a loopback endpoint used by a Harbor attempt (which the Admiral cannot reach on the Harbor's behalf) leave it null.
- **Escalation record.** An escalation is now recorded as `Escalated`, with the new captain, even when the mission is still `Pending` for that captain (before, such an exit could be recorded as `Relaunched`), and the outcome records the commit the attempt left on the branch (`CommitHash`). When the mission later completes, each escalated outcome is linked to the attempt that finished it (`FinishedByOutcomeId`, `FinishedByCaptainId`), and `PriorWorkKept` says whether the finishing captain kept the escalated work (its commit is an ancestor of the finished commit) or replaced it; null when either commit or the repository is unavailable. Migration 93 adds the four columns on all four databases.
- **Purge removes outcomes.** Deleting or purging a mission (every `IMissionMethods.DeleteAsync` overload on all four databases, which every REST, MCP and WebSocket delete and purge path uses) and the SQLite retention sweep now delete the mission's stage outcomes. Phase 1, step 4 of [MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md).

### Stage outcomes and failure-cause rules over REST, MCP and the clients

- **Read and correct suspected causes.** `GET /api/v1/stage-outcomes` (paged; filters by tenant for global admins, mission, voyage, vessel, captain, persona, model, cause, cause source, disposition, evaluation and end time), `GET /api/v1/stage-outcomes/{id}`, and `PUT /api/v1/stage-outcomes/{id}/cause` to classify an outcome by hand (recording who did it) or, with a null cause, hand it back to the rules. Global admins see every tenant; everyone else sees their own tenant, and another tenant's outcome is `404`.
- **Re-apply the rules.** `POST /api/v1/stage-outcomes/reclassify` takes a `StageOutcomeQuery` and returns `StageOutcomeReclassifyResult` (examined, changed, skipped because classified by hand). Global admins and tenant admins (their own tenant) only.
- **Manage the rules.** `GET`/`POST /api/v1/failure-cause-rules` and `GET`/`PUT`/`DELETE /api/v1/failure-cause-rules/{id}`. Invalid rules (no name, a name over 200 characters, no criterion, cause `None`, a bad regular expression) are `400` with the reason; names are unique per tenant (`409`). Users see their tenant's rules plus the rules for every tenant and may write their tenant's rules; rules for every tenant and built-in rules need a global admin (`403`). An edited built-in is never overwritten by seeding; a deleted built-in is restored at the next start, so disable it to turn it off for good.
- **Rule from a classification.** `POST /api/v1/stage-outcomes/{id}/rule` returns an unsaved rule drafted from the outcome's cause and signals (failure kind, runtime failure kind, stage-check status and reason, disposition, persona) at priority 5, for you to edit and create.
- **Everywhere.** MCP tools `list_stage_outcomes`, `get_stage_outcome`, `classify_stage_outcome`, `reclassify_stage_outcomes`, `draft_failure_cause_rule`, `list_failure_cause_rules`, `get_failure_cause_rule`, `create_failure_cause_rule`, `update_failure_cause_rule`, `delete_failure_cause_rule`; the matching `ArmadaClient` methods and dashboard `api/client.ts` calls (no dashboard page yet); Postman requests with examples. See [REST_API.md](docs/REST_API.md#stage-outcomes-and-failure-cause-rules) and [MCP_API.md](docs/MCP_API.md#stage-outcomes).

### Leftover-work commits skip scratch files

- **Armada's commit of work a captain left uncommitted no longer picks up scratch files.** Untracked editor backups and merge leftovers (`*.backup`, `*.bak`, `*.orig`, `*.rej`, `*.tmp`, `*.swp`, `*.swo`, `*~`, `.DS_Store`, `Thumbs.db`) stay in the worktree, uncommitted, so a `README.md.backup` no longer lands on the branch and draws a Judge rejection. A tracked file with such a name is still committed. When only scratch files are left, no commit is made. Part of Phase 1 of [MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md).

### Show live card in Ask Armada

- **"Show live card" on a progress update now goes to the card.** When the message that started the work was not among the loaded messages, the card sat on the oldest loaded progress update. Clicking the link scrolled to the top of the conversation, which loaded older messages and moved the card back up to the starting message, so the reader landed on a message that no longer had a card. A card now stays on the message that first showed it while that message is loaded, and the link briefly highlights the card.

### Vessel form sizing

- Create/Edit Vessel now uses 95% of the viewport width and height, with scrolling inside the modal.

### Paged APIs replace whole-list APIs

- **Armada exposes no API that returns a whole stored collection in one response.** Every list is read through a paged route or tool (`pageNumber`, `pageSize` 1 to 1000 or a lower route cap, `TotalRecords`), and Armada's own clients (dashboard, mobile, TUI, CLI, both .NET clients) use the paged forms. [DEPRECATION.md](archive/DEPRECATION.md) is the managed list (Removed, IDs D-001 to D-018, and the bounded exceptions); tests keep it in step with `RetiredSurface.cs` and fail if a first-party client calls a removed route.

#### Removed (breaking)

These were deprecated earlier in this release cycle and are now gone. A removed REST route answers `410 Gone` with a message naming the replacement; a removed MCP tool is no longer listed by `tools/list`.

- `GET /api/v1/harbors`: use `POST /api/v1/harbors/enumerate`.
- `GET /api/v1/model-endpoints`: use `POST /api/v1/model-endpoints/enumerate`.
- `GET /api/v1/planning-sessions`: use `POST /api/v1/planning-sessions/enumerate`.
- `GET /api/v1/objectives/{id}/refinement-sessions`: use `POST /api/v1/objectives/{id}/refinement-sessions/enumerate`.
- `GET /api/v1/backlog/{id}/refinement-sessions`: use `POST /api/v1/backlog/{id}/refinement-sessions/enumerate`.
- `GET /api/v1/inbox`: use `POST /api/v1/inbox/enumerate`.
- `GET /api/v1/cli-permissions/rules`: use `POST /api/v1/cli-permissions/rules/enumerate`.
- `GET /api/v1/cli-permissions/requests`: use `POST /api/v1/cli-permissions/requests/enumerate` (its `limit` stopped at 1000).
- `GET /api/v1/push/devices`: use `POST /api/v1/push/devices/enumerate`.
- `GET /api/v1/releases/{id}/github/pull-requests`: use `POST /api/v1/releases/{id}/github/pull-requests/enumerate`.
- `GET /api/v1/vessels/{id}/branches`: use `POST /api/v1/vessels/{id}/branches/enumerate`.
- `GET /api/v1/signals/recipient/{captainId}`: use `POST /api/v1/signals/enumerate` with `toCaptainId` (and `unreadOnly`).
- `GET /api/v1/signals/recent`: use `POST /api/v1/signals/enumerate` (newest first).
- MCP `inbox`: use `enumerate` with `entityType` `inbox`.
- MCP `list_cli_permission_rules`: use `enumerate` with `entityType` `cli_permission_rules`.
- MCP `list_cli_permission_requests`: use `enumerate` with `entityType` `cli_permission_requests`.
- `GET /api/v1/jobs` without paging or filter parameters no longer returns every job: it returns the first page of 100 (`EnumerationResult<Job>`). Send `pageNumber` and `pageSize`, or use `POST /api/v1/jobs/enumerate`.
- WebSocket command `list_cli_permission_requests` returns one page (`query.pageNumber`, `query.pageSize`, default 10) as an enumeration result instead of a bare list of up to 100.

#### Added

- `POST /api/v1/harbors/enumerate`, `/model-endpoints/enumerate`, `/planning-sessions/enumerate`, `/objectives/{id}/refinement-sessions/enumerate`, `/backlog/{id}/refinement-sessions/enumerate`, `/inbox/enumerate`, `/cli-permissions/rules/enumerate`, `/push/devices/enumerate`, `/releases/{id}/github/pull-requests/enumerate`, and `/vessels/{id}/branches/enumerate` (the replacements above).
- Paged `POST .../enumerate` forms beside the existing paged `GET` lists, each taking a JSON body with the same auth as its `GET` (querystring `pageNumber` and `pageSize` override the body): `POST /api/v1/tenants/enumerate` (AdminOnly), `/users/enumerate`, `/credentials/enumerate` (`EnumerationQuery`), `/jobs/enumerate` (`JobQuery`: `Statuses`, `Kind`, `PageSize` 1 to 1000, default 100), `/token-usage/enumerate` (`TokenUsageQuery`, `PageSize` 1 to 500, default 25), `/request-history/enumerate` (`RequestHistoryQuery`, 1 to 500, default 25), `/stage-outcomes/enumerate` (`StageOutcomeQuery`), `/failure-cause-rules/enumerate`, `/model-probe-runs/enumerate` (`ModelProbeRunQuery`), `/battery/packs/enumerate`, `/harbors/{id}/jobs/enumerate` (`?open=true`), `/missions/{id}/handoff-artifacts/enumerate`, and `/cli-permissions/requests/enumerate` (`CliPermissionRequestEnumerateRequest`: `EnumerationQuery` plus `ThreadId`; `Status` is `Pending`, `Allowed`, `Denied`, `Expired`, or `Cancelled`, anything else is `400`).
- The MCP `enumerate` tool gains the `inbox`, `cli_permission_rules`, and `cli_permission_requests` entity types (`cli_permission_requests` filters by `status`, `missionId`, `threadId`, `captainId`, and `vesselId`) and a `threadId` argument.
- **History pages on the server with the standard contract.** `GET /api/v1/history` and `POST /api/v1/history/enumerate` take `HistoricalTimelineQuery`, now an `EnumerationQuery`: `PageNumber`, `PageSize` (1 to 1000, default 50; the `GET` cap was 500) and `Order` (`CreatedDescending`, newest occurrence first, the default; or `CreatedAscending`; `GET` accepts `?order=`). Entries with the same time get a stable tie-break, so consecutive pages never overlap or skip. Dashboard Activity > History pages, filters, and orders on the server, shows the true total, and returns to page 1 when a filter changes.
- **Guard suite `E2E.CollectionSurface`.** It fails when a REST route or MCP tool returns an unpaged list without an entry in its allowlist (the fixed `GET /api/v1/ask/quick-actions` / `list_ask_quick_actions` catalog and `GET /api/v1/runtimes/mux/endpoints`), and checks that every removed route answers `410 Gone`.
- **Bounded:** a body `PageSize` on the check-run, deployment, release, environment, skill, workflow-profile, project-profile, and history enumerate routes is clamped to 1 to 1000 (it was passed to the database as sent); log reads return at most 5000 lines per request (REST, MCP, WebSocket).

### Cancelling a mission stops its agent

- **Cancel stops the agent before the mission is marked cancelled.** Cancelling a mission or a voyage on any surface (REST `DELETE /api/v1/missions/{id}` and `DELETE /api/v1/voyages/{id}`, MCP `cancel_mission` and `cancel_voyage`, WebSocket `cancel_mission` and `cancel_voyage`), and deleting a vessel with active missions, now goes through one shared cancel: the captain's process is stopped through the lifecycle that owns it (on its Harbor when it runs there) and the exit confirmed, then the captain is released, then the mission is set to `Cancelled`. Before, every path only changed the status and forgot the process, so an agent could keep running, and committing, on a Harbor after its mission was cancelled. REST mission cancel also never released the captain. When the stop is not confirmed, the cancel is refused (REST `409`, MCP and WebSocket `Conflict`) and nothing changes; voyage cancel lists such missions in `NotCancelled`.
- **Find and stop a Harbor job directly.** `GET /api/v1/harbors/{id}/jobs` (paged; `open=true` for jobs that have not ended) and `POST /api/v1/harbors/{id}/jobs/{jobId}/stop`, with the MCP tools `list_harbor_jobs` and `stop_harbor_job`, stop an agent no mission or captain still points at.

### Persona priorities: choosing a runtime adds it

- **No more unsaved priority choices.** The persona priority editor on the dashboard and mobile had a "Runtime for new priority" picker and a separate **Add priority** button; choosing a runtime without pressing the button and then saving stored an empty priority list without a word (this is how the Worker persona lost its Claude priority). The picker is now **Add priority** itself: choosing a runtime or API endpoint adds it to the bottom of the list at once. The TUI already added priorities through its own dialog.

### Stage-check time limit is a setting

- **`StageCheckTimeoutMinutes`** (default 15, 1 to 240) replaces the fixed 15-minute limit on each stage-check command (a vessel's build and unit-test commands, run in the dock after an API-endpoint or Mux stage). A vessel whose test command takes longer, such as a whole-solution `dotnet test`, always timed out and sent the captain back to "investigate". It is editable in `settings.json`, `PUT /api/v1/settings`, the dashboard and Harbor app server settings, the TUI, mobile, and `armada config set stageCheckTimeoutMinutes`. The timeout note now names the limit and how to raise it or narrow the check. A value outside the range answers `400` and changes nothing.

### One agent per dock after a long stage check

- **A stage check longer than five minutes no longer launches a second agent.** While a mission's exit handler ran its stage check, the health check's record that the exit was being handled expired after five minutes; it then probed the Harbor job's handle as a local process, read it as vanished, and resumed the mission as "interrupted by a server/Harbor restart". When the stage check finished it resumed the mission too, so two agents worked in the same dock and broke each other's builds. The health check now skips a process whose exit handler is still running, for as long as it runs; only one resume in place runs per mission at a time; and a resume that finds a newer agent already attached stands down.
- The interruption note no longer claims a server or Harbor restart when it cannot know one happened.

### Persona and captain writes behave the same on REST, MCP, and WebSocket

- **One persona write path.** REST, MCP, and WebSocket persona create, update, and delete now share one service, so they apply the same validation and semantics. WebSocket `update_persona` used to apply only `Description` and `PromptTemplateName`, silently dropping the routing fields; `create_persona` skipped validation and ownership. An omitted `DefaultCaptainId` is kept everywhere and an empty string clears it (REST and WebSocket also accept an explicit null). A default captain must be visible to the caller (REST checked it without tenant scope). A built-in persona refusal is `400` / `InvalidArgument` on every surface, and a missing default captain is `InvalidArgument` rather than MCP's `NotFound`.
- **REST create ignores a client-sent `IsBuiltIn`**, so a caller can no longer create a persona that cannot be deleted, and a missing `Name` or `PromptTemplateName` answers `400` instead of `500`.
- **MCP permissions match REST.** `create_persona`, `update_persona`, `delete_persona`, `create_pipeline`, `update_pipeline`, `delete_pipeline`, `create_prompt_template`, `update_prompt_template`, and `reset_prompt_template` now need only an authenticated caller, as on REST: a regular user creates `UserSpecific` objects and edits only their own. `create_persona`, `create_pipeline`, `create_prompt_template`, and `create_playbook` accept `scope`, resolved the way REST resolves it (playbook writes still need a tenant admin on both surfaces).
- **MCP captains can use managed model endpoints.** `create_captain` and `update_captain` accept `modelEndpointId`; before, MCP could not create an `ApiEndpoint` captain at all, and none it made could match a persona priority that names an endpoint.
- **Docs corrected:** REST `PUT /api/v1/personas/{name}` keeps an omitted `DefaultCaptainId` (the reference said it cleared it), a built-in persona delete is `400` (it said `403`), and WebSocket `update_persona` takes a `PersonaUpdateRequest`.

### Dashboard, mobile, and CLI calls that had no server route

- **Four dashboard and mobile actions answered 404.** Recall captain, Voyage status, Process all (merge queue), and Cancel merge entry called routes the server never had. They now call `POST /api/v1/captains/{id}/stop`, `GET /api/v1/voyages/{id}`, `POST /api/v1/merge-queue/process`, and `DELETE /api/v1/merge-queue/{id}`, the routes the TUI's client already used.
- **`armada reset` now stops the Admiral.** It called `DELETE /api/v1/server/shutdown`, which does not exist, and hid the error; it now calls `POST /api/v1/server/stop` and reports a failure.
- **New checks keep it that way.** `Client.RouteSurface` now parses every request in the dashboard's `api/client.ts` (shared with mobile) and every REST call in the Helm CLI and `ArmadaApiClient`, and fails when one has no route in `docs/api-surface-1.0.json`.

### Ask Armada: select several conversations and delete them at once

- **Multi-select in the conversation list.** Every row in Ask Armada's recent-conversations list now carries a checkbox to its left, with a select-all checkbox for the visible rows and a clear-selection control. The header shows the selected count and a `Delete (N)` button once at least one conversation is ticked, and the selection is pruned when a search, filter, refresh, or delete removes a row.
- **Bulk delete over REST.** `POST /api/v1/ask/threads/delete/multiple` takes the usual `DeleteMultipleRequest` (`Ids`) and returns `AskThreadDeleteMultipleResult`: the deleted IDs plus the skipped IDs with a reason. It is owner-scoped like the single delete, so another user's thread is skipped as not found, and a running turn is cancelled first. The dashboard confirms the count, warns when pinned conversations are included, refreshes the list afterwards, and leaves a deleted open conversation the same way the single delete does.
- **The New conversation button is now `+ New`** (its accessible name is still "New conversation"), so the list header fits the bulk controls.

### Harbor stays responsive under load

A busy Harbor (several captains plus an open Vessels list) showed the macOS spinning beach ball. Two things fed it:
the activity log redrew its whole 500-line box once per log entry, and the Vessels list asked every vessel's Harbor
for sync status and branch counts on every 15-second refresh, about 45 git processes a second for 65 vessels. While a
process starts, .NET on macOS holds the allocator lock that the UI thread's text layout also needs.

- **Harbor: the activity log is redrawn in batches.** Entries from any thread are queued and added to the log at most
  four times a second, in one redraw, and not at all while the window is hidden or minimized (it catches up when it
  shows). Copy copies the full current view.
- **Admiral: git status is reused.** `GET /api/v1/vessels/{id}/git-status` (git fetch plus two `rev-list` commands)
  reuses a result for up to two minutes, or 15 seconds when it is an error, and requests that arrive while a read
  runs share it.
- **Admiral: branch divergence only for the page.** `POST /api/v1/vessels/{id}/branches/enumerate` lists branches
  with one `git for-each-ref` and measures ahead/behind (one `git rev-list` each) only for the branches on the page
  returned. `IGitService` gains `ListBranchTipsAsync` and `MeasureBranchDivergenceAsync`; `ListBranchesAsync` is
  unchanged.
- **Dashboard and mobile Vessels lists read only the rows on screen.** Sync status and branch counts are read for the
  visible rows, four at a time, and a vessel is read again only after two minutes (Refresh, or closing its branches
  dialog, reads it now). Branch counts use the new `getVesselBranchCount` (a one-branch page of the paged route)
  instead of reading every branch. The shared hook is `lib/useVesselSyncStatus`; mobile's list reports its visible
  rows through a new `ListPane` `onVisibleItemsChange`.
- **TUI and .NET client.** The TUI Vessels screen reads statuses four at a time with the same two-minute reuse, using
  the new `ArmadaClient.GetVesselBranchCountAsync`. `ArmadaClient.MarkAskThreadUnreadAsync` is added, matching the
  dashboard's `markAskThreadUnread`.

### Idle captains say whether they may take a waiting mission

- **"Why This Mission Is Waiting" explains idle captains.** When no idle captain may take a Pending mission
  (`NoEligibleCaptain`), each idle captain is listed as `idle (assigned)` or `idle (not assigned: <reason>)`, for
  example `persona not allowed`, `tier below Premium`, `not in persona Worker's captain priorities` or `authored an
  earlier stage`. The check is the same one that decides the blocker, so the two cannot disagree.
- **`MissionAssignmentCaptainStatus.EligibleForMission`** (true or false for idle captains, null otherwise) carries
  the same answer; the dashboard dims idle captains that may not take the mission. Working, planning, refining and
  quarantined text is unchanged.

---

## v1.1.0 (2026-10-15)

### Delivery and handoff hardening for mixed runtimes

Mixed fleets (Claude Code, Codex, Mux, API endpoints, local and cloud models) now fail narrowly and recover by themselves instead of cascading. The audit and its status are in `archive/HANDOFF_EXAMINATION_RESULTS.md`.

- **Assignment is claim-first.** A mission is assigned only after its captain is claimed; a provisioning or launch exception rolls back the claim instead of releasing a captain that another mission now holds. A mission can no longer run twice, and a captain is no longer left Working with no process. Captain lifecycle writes (release, dock, process) are compare-and-swap.
- **One failing mission no longer stops the health loop.** Each phase (dispatch, merge queue, recovery, watchdogs) runs and fails on its own.
- **Failures are classified by kind, not by runtime.** Stream errors, inference errors, timeouts, 408 and 529/overloaded are transient rather than crashes. When a run reports several errors, the most significant one is kept. A Mux exit 0 with a failed or missing `run_completed` counts as a failure.
- **Output repair turn.** A Judge or Architect whose output breaks its contract (no verdict, conflicting verdicts, a missing lens or affected case, an invalid plan block) runs once more with the exact errors quoted before the mission fails (`MaxOutputRepairAttempts`, default 1, 0 to 3). Numbered narration is no longer turned into a Worker-to-Judge chain.
- **New Judge verdict `SPEC_CONFLICT`.** It reports a criterion that cannot be satisfied as written, with a `## Spec Conflict` section, so a person decides instead of rework repeating until the budget is spent.
- **Every runtime's stage is checked before handoff.** The workflow-profile build and test commands now run after Claude Code and Codex work stages too, not only Mux and API (`VerifyAllStageRuntimes`, default true). A check that also fails on the stage's base commit is not blamed on the captain. Build output from the check is reverted rather than committed.
- **Handoff keeps the branch.** Every stage records its exact commit, and the next stage starts from it even when the two stages run on different hosts. Leftover changes are not committed over a captain's own commit.
- **Captains that keep failing are taken out of rotation.** A launch failure backs off per captain and excludes it from the retry. A deterministic configuration failure quarantines the captain. A failed captain moves straight to Stalled or Quarantined, without an Idle gap in which it could be picked again.
- **Endpoint load and outages.** A transient resume waits with jittered exponential backoff (`TransientResumeDelaySeconds`, default 5, up to 60 seconds). `AgentSettings.MaxConcurrent` is enforced, and an endpoint can cap missions per base URL (`inferenceOptions.maxConcurrentMissions`). After three consecutive endpoint-level failures across captains, missions stop going to that base URL for two minutes; a clean run reopens it. API captains retry a failed inference call in the loop instead of ending the run.
- **Ollama context window.** `inferenceOptions.contextLength` is sent as `num_ctx` on Ollama and Ollama Cloud endpoints. An API captain whose prompt reaches 95% of the window stops with `context_limit_exceeded` instead of continuing on silently truncated history. Endpoints that set it run only on Harbors that advertise `api-inference-context-v1`; otherwise they run on the Admiral. Both settings are in the dashboard and TUI endpoint forms. The TUI form no longer drops `maxConcurrentMissions` when an endpoint is edited.
- **Streaming and first-response deadline for API captains.** `inferenceOptions.streaming` streams model responses, so the request timeout becomes an idle deadline (no data for that long) and long generations survive an idle-based proxy. `inferenceOptions.firstResponseTimeoutMs` gives a cold model load or a long prompt evaluation its own deadline. A stalled call fails as a transient `llm_timeout` whose reason names the phase, and partial tool calls from an unfinished stream never run. Endpoints that set either run only on Harbors that advertise `api-inference-streaming-v1`. Both are in the dashboard and TUI endpoint forms. A 502 or 504 that arrives only after a long wait (10 s or more) now says a proxy is cutting the request before the model replies, and what to change, instead of reporting a bare status. The .NET client no longer drops a nondefault `contextLength` or `maxConcurrentMissions` set through the options getter.
- **Gemini, Cursor and OpenCode failures are classified.** These text-mode CLIs had no provider-error parsing, so every non-zero exit was a crash. Their stderr is now read for explicit signals only: an HTTP error status written as a status, a Google RPC status (`RESOURCE_EXHAUSTED`, `UNAUTHENTICATED`, `PERMISSION_DENIED`, `UNAVAILABLE`, `DEADLINE_EXCEEDED`) or a network error code. A rate limit, an auth failure or an outage then gets the same handling as on Claude Code and Codex. Stdout narration is never parsed. The same applies on a Harbor.
- **A persona's default captain is a preference again, not a pin.** It used to be written onto each mission together with its tier, so a busy Premium default left a Premium floor that kept the mission Pending while Standard captains sat idle. The default is now consulted on every dispatch tick and never stored on the mission. Operator overrides and escalation targets keep their behavior.
- **The final integration slice integrates landed, finished work, and stops when a slice fails.** It used to start once every sibling was WorkProduced, Failed or Cancelled: before a sibling's work had finished landing, without a failed slice's work, and, with parallel slices and no automatic landing, without any sibling commits on its branch. It now waits while a sibling's merge-queue entry or completion is unsettled, then starts with the other slices' commits merged into its branch; a conflicting merge is aborted and left to the integration Worker with its files named, and a commit the dock cannot reach refuses the stage with the reason. A failed or landing-failed slice cancels the integration as `DependencyFailed`, and restarting that mission restores it. A slice an operator cancelled is left out and named as dropped. Manual landing and landing mode `None` cannot hold it forever. See docs/PIPELINES.md.
- **An integration slice lists only real slices.** Its merge list no longer names the Product Manager's (or Architect's) commit, which is the base every slice starts from.
- **Maintenance.** `MissionService` is split into partial-class files by concern with no behavior change, and the test harness rejects an unknown `ARMADA_TEST_DB_TYPE` instead of running on SQLite; the database suites were run against PostgreSQL 16, MySQL 8.4 and SQL Server 2022.
- **Mobile:** the app shows the Blocked status, has the Block Stages After a Failure switch in Server > Agent Settings, and its endpoint form carries streaming, first-response timeout, context window and the concurrency cap, so editing an endpoint on a phone no longer resets them.
- **Dispatch no longer reads each vessel's whole mission history per pending mission.** The vessel lock, broad-scope and shared-branch checks only need the vessel's Assigned and InProgress missions, but every pending mission loaded the vessel's complete history (with stored outputs and diffs) on every dispatch pass. They now read only the active missions.
- **Harbor jobs never share a process id with local work.** The Admiral keyed running work by one integer across its own processes, API captains' in-process ids and Harbor jobs, and a Harbor job kept the Harbor's own process id, which can equal a process on the Admiral (a Linux container and a Mac number their processes the same way, and both sides number API captains from 2,000,000,000). A Harbor job now gets an Admiral handle from its own range (from 1,000,000,000), restored jobs keep theirs, and API in-process ids start at a different point on each Admiral run.
- **A cancelled mission stays cancelled.** A completion can run for minutes (its stage check alone up to 15) after reading the mission; if an operator cancelled the mission meanwhile, the completion's later full write put it back to WorkProduced and the pipeline carried on. Every plain mission update now refuses to move a Cancelled mission anywhere but Pending (a restart), on all four databases, and the late writer sees Cancelled. Armada's internal status transitions are now documented in docs/PIPELINES.md.
- **Stopping a stage's captain no longer strands the stages after it.** Found live: a Worker failed by stopping its captain left its Judge Pending forever ("waiting for the Failed Worker to finish") and the voyage open, because that path did not cascade. A health-check phase now settles the waiting stages of any mission that ended Failed, LandingFailed or Cancelled without settling them: cancelled by default, Blocked with `BlockDependentsOfFailedStages` on.
- **A rework chain is written in one transaction.** A Judge's (or verifier's) rework creates several missions and re-points the stages after the reviewer; these were separate writes, so an interruption part-way could leave the later stages waiting on the rejected review, where recovery could pass them on. They are now written together (`CreateChainAsync` on all four databases) or not at all.
- **Verifier stages can block on a product defect.** A Test Engineer, Linter, or Usability Engineer that finds a defect its role may not fix used to report COMPLETE with the defect in its prose, so the work went on through the chain until the Judge found the same thing. It now ends with `[ARMADA:STAGE-OUTCOME] BLOCKED` and an `## Affected Case`, and the work goes straight back to the Worker, with a new verifier checking the rework and the Judge waiting for it. A block without a concrete affected case gets an output repair turn. API captains accept the blocked line as a finished reply.
- **Blocked status for stages held by a failed stage (opt-in).** With `BlockDependentsOfFailedStages` on, the stages waiting on a stage that failed, and a final integration slice whose sibling failed, show the new mission status `Blocked` (naming the failed mission) instead of being cancelled. The voyage stays open; restarting the failed stage returns them to Pending, and cancelling the voyage cancels them. Off by default, which keeps today's behavior. The dashboard and TUI show and filter the new status.
- **A killed Harbor no longer leaves an agent editing a dock behind it.** Found live by killing the Harbor mid-mission: the Mux captain it had started kept running, and the Admiral relaunched the mission into the same dock, so two agents edited one worktree. Harbor now records the agent processes it starts (`running-agents.json` in its settings folder) and, on its next start, stops any that are still running before it connects; a process that merely reused a recorded id is left alone. Update Harbor to get this.
- **Harbor missions ride out an Admiral restart.** Found live by restarting the Admiral mid-voyage: a Harbor mission that finished just before the restart had its completion replayed before its Harbor reconnected, so the stage check could not reach the Harbor, the captain was sent back to "fix" it, and the relaunch, refused while the Harbor was away, waited 10 minutes for the stall check. Now a recorded exit is replayed once its Harbor is back (up to 10 minutes), a stage check waits up to 3 minutes for a briefly disconnected Harbor, and a relaunch refused because its Harbor was offline runs on the first health check after that Harbor reconnects.
- **Rework state is stored, not read from titles.** A rework Worker's round and whether it was the escalated attempt are now mission fields (`ReworkRound`, `ReworkEscalated`; migration 91 on all four databases), so renaming a mission no longer resets its rework budget or hides an escalation. Missions stored before this are still recognized by their titles.
- **Gemini, Cursor and OpenCode hand off their reply, not their transcript.** These CLIs run in plain-text mode, where stdout is the agent's reply and stderr its progress. On a clean exit the reply is now written as the launch's final-message file (as Claude Code, Codex and Mux already do), so the next stage, the Judge verdict and the Architect plan are read from the reply. A file the CLI wrote itself is kept, and a failed run writes none.
- **An Architect fan-out interrupted by an Admiral restart is finished on recovery.** Recovery used to skip Architects, so a restart after the plan was produced but before every slice was written left the voyage waiting forever, or running with slices (possibly the integration slice) silently missing. The fan-out now marks the Architect complete only after its last write, and recovery reconciles an unmarked Architect in a running voyage against its own plan: it runs a fan-out that never started, creates a missing slice or stage chain once, and applies the plan's dependencies only to slices that have not started.
- **API captains compact their history instead of running out of context.** With `inferenceOptions.contextLength` set, a conversation that reaches 80% of the window (by the provider's count or a local estimate, since Ollama does not count cached prompt tokens) has its oldest large tool outputs replaced by one-line notes; the six most recent outputs, the mission brief and every assistant turn stay whole, and the captain can rerun a tool it still needs. A prompt that reaches the 95% tripwire while still below the window is compacted and the run continues; it stops with `context_limit_exceeded` only when there is nothing left to compact. Logged as `[context]` lines. Update Harbor too.
- **Slow open models are no longer mistaken for stalled captains.** Stall detection watches captain output, and an API captain wrote a line only between model turns, so one long generation on a slow model (more than the 10-minute stall threshold) looked like a hung captain. A model call still in flight now writes a progress line every minute (`[inference] waiting for the model`); the call stays bounded by its own request, first-response and idle deadlines. Update Harbor too: Harbor-hosted API captains run this code there.
- **Validating a local model address says what it could not check.** Validation runs on the Admiral host, so for `localhost` or a loopback address the result now carries a note: an API captain whose missions run on a Harbor calls that address on the Harbor's computer, which the check never reached. Shown in the dashboard and TUI validation results (`note` in the API).
- **TUI:** Server Settings > CLI Tool Permissions gains "Default answer on timeout" (Deny or Approve), matching the dashboard.
- **Tier routing reads model sizes and vendor defaults.** A model with 8B parameters or fewer (`qwen2.5-coder:7b`, `llama3.2:3b`) now counts as Economy, so explicitly tiered Standard or Premium work no longer goes to it. A Claude Code, Codex or Gemini captain with no model set runs its vendor's default flagship model, so it can now take Premium work instead of leaving Premium missions Pending; it still ranks as Standard, so untiered and Standard routing order is unchanged. Nothing needs configuring: an explicit captain `tier` is still taken as declared, and an unknown model is still Standard.
- **Unhealthy endpoints are skipped at dispatch.** A captain whose model endpoint failed a health check in the last 15 minutes is not picked for new work; an older result does not block.
- **A Worker that stops mid-task is re-dispatched, not handed off.** Found live: a local model ended its run after three minutes while still reading files, with no commit and no completion line, and Armada recorded it as finished work. A Worker that ends on the commit it started from, with no diff and no `[ARMADA:RESULT] COMPLETE` line, now goes through the bounded no-op re-dispatch; once that is spent it fails with a reason that points at context and output limits.
- **Strict captain assignments are never escalated to another captain.** Found live: a strictly assigned Mux Worker that kept hitting endpoint errors was finished by a different model. It now fails instead, so a test's model identity holds.
- **Missions that continue one branch take turns.** Two slices that both build on an earlier slice were handed the same branch, so the second launch failed when git refused a second worktree. A mission now waits while another active mission holds its branch (assignment blocker `BranchInUse`, naming the holder), then stacks on it.
- **Endpoint outages are ridden out.** Found live: a proxy restart failed a Mux Worker 38 seconds into the outage, after its three resumes, losing eight minutes of work in progress. Transient model and endpoint failures now keep resuming in place with the capped backoff for `TransientOutageGraceMinutes` (default 10, 0 to turn off) before the mission fails, and the repeated failure is noted once in the mission instead of once per resume. A mission that still fails from a transient cause is classified `Infra`, not `Crash`, so it goes to a person instead of an automatic rescue against the same endpoint.
- **Stopping an API captain waits for its loop.** `StopAsync` now returns only once the run has left its current model call or tool (up to 15 seconds), so a relaunch into the same dock never overlaps a loop that is still editing files.
- **Rework that does not reach the reported defect switches captain early.** When a Judge rejects a rework round with the same concrete affected case as the previous round (the same file, ignoring line moves, or the same scenario), the rework is treated as stagnant and escalates now, the same way an unchanged commit already did, instead of spending another full round.
- **Harbor runs headless when its UI cannot start.** Found live: restarting the Mac Harbor while the display slept failed in Avalonia's render timer (-6661), and the computer stayed offline until someone woke it. Harbor now falls back to running its link without a window (logged as `running headless`), and `--headless` starts that mode on purpose. The link loop moved out of the main window into `HarborLinkHost`, which both modes share.
- **Harbor capacity waits.** When every capable Harbor is at capacity, the mission waits for a slot instead of starting on the Admiral, where the runtime may be missing. A mission whose dock cannot be placed now says so in its assignment blocker (`PlacementWaiting`, with the reason) instead of reporting that it will be assigned on the next cycle. The no-eligible-Harbor reason names the capability that is actually missing. Dock affinity no longer pins a launch to a Harbor that cannot run the captain's runtime.
- **Harbor link.** A job message is acknowledged only after the Admiral has handled it. Large frames are decoded once. The vanished-job grace period restarts on reconnect. Requests on a replaced link fail at once. Job stops run off the receive loop.
- **Runtime lifecycle.** Stop sends SIGTERM before killing; the exit handler no longer blocks thread-pool threads. Captain heartbeat writes are throttled, and Mux output buffers are bounded.
- **Pipelines settle correctly.** Halting a voyage of independent missions stops their running processes, not just their records. A completion still in flight no longer lets a voyage settle early. Restart recovery keeps the Judge gate, and crash rescue opens only for standalone work. No-op re-dispatches have their own counter (migration 89), separate from resumes and interruptions. The no-op and missing-dock paths release the captain and settle the voyage.
- **Autonomous recovery stays bounded.** A rescue mission is flagged as one (`missions.is_rescue`, migration 90) and is never rescued itself, even after its original mission and incident are purged. Before this, purging the original orphaned its failed rescues, and each one opened a new rescue chain. A landing refused by a dirty checkout or by unpushed commits on the target branch is recorded as `Infra`, an environment problem a rescue cannot fix, so it is left for a person; the reason says to commit or stash and retry landing.
- **Claude Code final message.** Claude Code missions now write the final assistant message as the handoff artifact, as Codex, Mux and API captains already did, instead of handing off a trimmed transcript.
- Update Harbor alongside the Admiral: the Harbor-side link, stop and context-window changes apply only to an updated Harbor.

### API mission configuration failures

- Reject API mission launches with disabled tool calls or an empty allowlist before creating a runtime. Preserve plain Ask chat and nonempty/read-only tool policies.
- Persist actionable configuration failures in mission details, release resources, cancel dependent stages and stop automatic launch loops. Existing failureReason/Infra API fields remain compatible.

### Architect decision coverage

- Require explicit decision-to-check references in built-in version 3 Architect plans; reject orphaned or out-of-scope decisions before Worker dispatch and carry the links into downstream instructions. Legacy and version 2 plans remain compatible.
- Upgrade untouched persona defaults to require decision evidence while preserving operator-edited prompts.

### Bounded Claude mission lifetime

- Exclude native future wakeups/cron creation from one-shot Claude missions, keep delegated research joinable, and exit idle print-mode queries promptly. This prevents queued no-op timers from turning a finished report into inactivity recovery. Chat/model-validation lifecycle settings retain their previous behavior.
- Persist caller-scoped heartbeat-stall events with threshold, recovery status and remediation; retain useful details in terminal failure reasons.

### API captain tool context

- Load large default MCP tool catalogs on demand instead of including every schema in each initial request. The runtime discovery tool loads four matching schemas per query, keeps original authorization/routing and supports direct calls to permitted names. Explicit allowlists, small catalogs and discovery-name collisions retain eager behavior.

### Local model validation

- Give Mux inference probes a bounded two-minute deadline, separate from ten-second endpoint metadata reads, so local model loading and generation are not prematurely terminated as metadata timeouts.

### Named captain model validation

- Validate named CLI models on the same tenant/user-scoped Harbor used for captain execution, instead of requiring the CLI on the Admiral host. Use a Harbor scratch directory, distinguish unavailable runtimes from rejected models, allow 30 seconds for validation, and clean up cancelled/timed-out jobs.

### Bounded agent file reads

- Default `read_file` responses page ordinary files at 200 lines and 24,000 characters, including continuation instructions. Whole instruction-file reads (`CLAUDE.md`/`AGENTS.md`), small-file output, and explicit ranges/full reads retain their behavior. Very long lines require an explicit read rather than silently consuming the agent context.

### PolyPrompt 3.5.0

- Upgrade the Core and Server dependency to PolyPrompt 3.5.0. Its native Ollama and Ollama Cloud streams now expose final completion/failure state, reject malformed/incomplete streams, and preserve in-stream provider errors. Armada currently uses nonstreaming completion/tool-chat methods; callers of SDK streaming methods must check the final streaming state rather than open-success alone.

### Concise pipeline prompts

- Replace the eight built-in persona briefs with concise requirements, evidence, and role-specific output contracts. Untouched legacy defaults upgrade automatically; customized templates remain unchanged.
- Bound stage handoffs, identify the source mission/branch/commit, and retain access to complete output and diffs without embedding cumulative diffs. Rework and review retain original acceptance criteria and prior findings.

### Voyage deletion

- Voyage deletion consistently uses Delete in the dashboard. Selecting multiple voyages exposes Delete Multiple with confirmation, in-progress feedback and partial-failure reporting; failed voyages remain selected.

### Worker completion and recovery
- Final Architect stages wait for sibling reviews and checks as well as Workers. Their own downstream stages and the Architect are excluded to avoid circular waits, and reworks retain the sequencing barrier.
- Restarting a rejected Judge retains its prior findings as historical evidence to recheck against the current branch and requirements, preventing a new review from silently omitting an earlier defect.
- Architect slices have independent Judge rework budgets. A passing earlier slice no longer exhausts a later slice's correction attempts or triggers escalation because it shares a commit. Same-slice rework and escalation remain bounded.
- Admiral rollouts preserve Harbor-owned mission agents and restore their durable ownership, output, final-result and exit callbacks before accepting reconnects. Startup uses a bounded reconnect grace instead of treating remote/synthetic PIDs as dead local processes. Actual recovery launches increment the mission retry counter and retain the existing worktree; reattachment preserves the original start time and attempt count.
- Required persona contracts are included in generated mission files even when a captain has no custom system instructions. Previously the contract was built but omitted from the file for default captains.
- Worker guidance calls for behavior-level API fixtures and configuration-transition coverage. Judge re-review covers cumulative mission changes against the original requirements, and rework preserves those requirements instead of treating the reported findings as the whole task. Source review and unverified publication/delivery must be reported separately.
- Cancelling or deleting an original mission or its latest rescue now closes that recovery chain instead of dispatching a replacement rescue. Closure notes distinguish an operator stop from a successfully landed fix.
- API captains continue after incomplete terminal replies within a bounded budget, reject missing required completion markers, clear stale final artifacts, and log per-turn finish reason, token usage, text length and tool counts.
- Worker > Judge pipelines can escalate without an Architect or Product Manager. Unchanged rejected reworks switch captain early; recovery stays pinned to its alternative and the implementation captain cannot review its own work.
- Failed or unavailable stage checks no longer advance as successful work. Judge instructions cover dependency restore in fresh worktrees. Unix built-in process tools use Bash with pipeline failure propagation when available and explain portable timeouts.


### Persona endpoint priorities and validation progress
- Persona create/edit priority pickers in dashboard, mobile, and TUI list individual inference endpoints alongside CLI harnesses. REST, MCP, and SDK priorities accept `Runtime: ApiEndpoint` with the exact inference endpoint ID in `Endpoint`; dispatch matches `Captain.ModelEndpointId`, preserving order and fallback policies. Existing broad API runtime priorities and Mux endpoint names remain supported.
- Endpoint Validate opens its modal immediately with progress, then shows the result or request error in place. The action menu label stays Validate.

- Mission failure details link directly to captain, endpoint, and vessel configuration. Rejected inference requests include configuration and SDK compatibility guidance; tests verify dashboard inbox retention of provider errors and remediation.

- Live REST and MCP mission diff requests use the dock's owning Harbor for filesystem and Git operations. Offline Harbors return actionable 503 guidance instead of a false reclaimed-worktree error, while saved diffs remain readable.

- Judge-rejected missions explain when automatic rework stopped because its bounded rounds were exhausted or no eligible alternate Worker captain was available, with configuration checks and follow-up guidance in the persisted failure reason.

### Model providers and dependencies
- Updated PolyPrompt to 3.4.1, preserving native provider continuation state through tool loops. Added a real Harbor/SDK HTTP regression that checks unchanged Ollama thinking across sequential and parallel tool results.
- Upgrade PolyPrompt to 3.4.0 and SyslogLogging to 2.4.1.
- Add OllamaCloud and XAI inference/embedding providers across REST, MCP, the .NET client, dashboard, mobile, and TUI. Ollama Cloud uses its fixed hosted URL; xAI uses native Responses. Both require bearer credentials; cloud embedding availability depends on the provider's model catalog.
- Let CLI API captains select an inference endpoint with `--model-endpoint`, and preserve that binding on updates.
- Update every NuGet reference to the latest stable release, including Avalonia 12.1.4, Voltaic 2.4.0, Watson 7.3.1, Radiant 0.1.3, Microsoft.Data.Sqlite 10.0.13, PrettyId 2.0.2, Touchstone 0.2.1, and the test SDK/adapters. Use the patched PKCS 10.0.13 package on both .NET targets.
- Migrate Harbor to Avalonia 12: import the clipboard extension methods and use the shared menu toggle enum for native radio items.

### Ask Armada: CLI permission cards
- **Allow for this conversation.** A permission card now offers a fourth choice next to Allow once, Allow and remember, and Deny: allow this call and every later CLI tool call in the conversation without asking. After the Bypass warning, the call runs, the conversation's CLI tool policy becomes Bypass (change it back in the conversation header), other waiting requests from the conversation are allowed, and later prompts from the turn already running are allowed at once (`DecisionSource` `ConversationBypass`). Only the conversation's owner, when an admin, can choose it, the same rule as setting Bypass on a conversation. Available in the dashboard, the TUI (`b` on the card, in the Approvals center, and on CLI Tool Permissions > Requests), the mobile app, REST, WebSocket, and MCP (`decision: AllowForConversation`).
- **Decided cards collapse.** Once allowed, denied, expired, or cancelled, a permission card in an Ask conversation collapses to its title row and command; click the title (Enter in the TUI, tap on mobile) to expand or collapse it.

### Workspace (dashboard)
- **Open in Terminal and Ask Armada replace the in-page terminal.** The in-page terminal ran one non-interactive command at a time (so `cd` did nothing) and is gone from the dashboard Workspace. **Open in Terminal** opens a real terminal window at the vessel's checkout on the machine that holds it: the Harbor (update the Harbor too), or the Admiral host when the browser is on that machine. Where that is not possible, it copies a `cd` command for the checkout instead. **Ask Armada** starts a conversation about the vessel with its checkout and the selected files filled in for you to finish and send.
- **One-line readiness.** Readiness is a single line (status, profile, check types, and where the checkout is, with a copy button); its details open below it on demand, start open only when the vessel is blocked, and no longer repeat what the line already says.
- **Collapsible notes and diff.** Readiness notes (such as "Checkout on Harbor ...") collapse to their title on every page. Review Diff is one collapsible line that shows what the last load found ("No tracked changes against HEAD.", or how many files changed) and opens when there is a diff to show.

### Activity > Token Usage
- **One timeframe.** The token heatmap follows the page's timeframe tabs instead of its own selector (minute grid for the last hour, hour grid for a day or week, calendar for a month and longer); the tabs gain Last 3 months and Last 12 months.
- **Captain or model filter.** A "Captain or model" picker next to the tabs (or All) filters the totals, the heatmap, and both charts, and is kept in the URL.
- **Bigger heatmap.** The heatmap fills the card's width, so a month is a full-width calendar comparable to the charts below it.
- **Copy image works on HTTP and HTTPS, localhost or not.** On HTTPS or localhost the PNG goes on the clipboard, with the write started straight from the click (Safari requires it). Over plain HTTP on a LAN address, where browsers offer no image clipboard, the chart is copied the way the text copy buttons work (`execCommand`), as an HTML image that pastes into documents, mail, and wikis. Only if the browser refuses that too is the chart saved as a PNG ("Saved as PNG"). It used to say "Copy failed".
- **Usage by model by token type.** Each model's bar is split into uncached input, cached input, and output, with a legend. The "By token type" view of the usage-over-time chart no longer counts cached tokens twice.

### Approve in Armada works for Mux captains
- A Mux captain (Mux 1.5.0 or later) under the Approve in Armada policy now sends its tool calls to Armada's approvers the way Claude Code does, instead of falling back to Refuse. Mux runs with `--approval-policy ask --permission-prompt-tool armada.cli_permission_prompt` on the scoped `armada` MCP server. Read-only tools run; Armada's own MCP tools and file edits run without asking, with `--sandbox workspace-write` refusing edits outside the worktree; shell commands (`run_process`, matched by the existing `run_process(...)` rules), background processes, deletes, and other mutating tools wait for a decision. A prompt error, timeout, or unreadable answer denies the call, and Mux waits two minutes longer than `Permissions.PromptTimeoutSeconds`, so Armada expires a request first.
- Armada reads the installed Mux version (`mux --version`, cached for five minutes). An older or missing Mux still runs Approve in Armada as Refuse, and the policy note says Mux 1.5.0 is needed.
- **Approve from the Ask conversation.** A permission card that arrived while the conversation was open said "Waiting for an admin to decide" even to an admin, until the page was reloaded; the live card now carries the owner's decide and remember rights, so the buttons appear at once.
- **Ask turns on a Harbor know where the code is.** A turn on a Harbor runs in a scratch folder, and a vessel's LocalPath and WorkingDirectory describe the Admiral's machine (empty for a containerized Admiral), so a captain asked about a repository's files had to guess where they were. The turn's prompt now lists the owner's vessels that Harbor has checked out (mapped or found under its root folders) with their paths. The Admiral learns a Harbor's checkouts when it links and keeps them for 10 minutes, so turns do not wait on the Harbor searching its folders.
- **Approve in Armada on a Harbor.** Missions and Ask turns that run on a Harbor (Claude Code, and Mux 1.5.0 or later on that Harbor) now send their permission prompts to Armada instead of running as Refuse. The Harbor advertises a `cli-permission-prompt` capability listing the runtimes it can do this for, and the launch request carries the policy and prompt timeout. An older Harbor keeps running Approve in Armada as Refuse, so update the Harbor along with the Admiral. An Ask conversation's header now counts a connected Harbor that can prompt, so a Mux captain no longer shows "fell back to Refuse" when the Admiral host has no Mux.
- A Mux captain's explicit approval policy of `ask` or `auto` no longer applies under Approve in Armada; an explicit `deny` still wins.

### Administrator storage inventory
- SQLite storage now reports bounded background exact counts and logical data bytes even when the native runtime lacks dbstat; physical allocation remains separately labeled.
- Kept terminal and mobile route parity with a read-only administrator storage view using the same typed inventory API.
- Added System > Storage and a Storage tab in Settings for global administrators, with exclusive managed-root accounting, log categories, database allocation and opt-in exact counts, host capacity and coverage, largest-file samples, retention context and bounded recent growth.
- Added cached GET /api/v1/storage and asynchronous POST /api/v1/storage/refresh with explicit global-administrator authorization. Statistics support SQLite, PostgreSQL, MySQL and SQL Server. Scans are bounded and cancellable, skip links, and preserve previous measurements on failures.
- Updated Harbors report cached local storage measurements through optional protocol 1.0 heartbeat fields. Offline hosts retain stale reports within the running Admiral; older Harbors remain compatible and show unavailable coverage. Recent history resets on restart; collection telemetry is exported through the existing Armada meter.

### Frontier models plan and review, local models do the work
Armada can now run one job across Claude Code, Codex, and a local model through mux (for example GPT-OSS 20b on your own GPU) on one Harbor, with planning and review on the frontier captains and the implementation on the local one, and land the result on GitHub without anyone stepping in.
- **Defaults land automatically.** The built-in pipelines (Reviewed, Tested, Recorded, FullPipeline) no longer stop for a human after each stage. Finished work lands with the server's landing mode, MergeAndPush by default, as soon as the last stage completes. The Judge is still the automatic gate: a Judge that does not PASS stops the pipeline. Existing installations keep their pipelines as they are.
- **Routing.** A mission dispatched without a persona (a plain dispatch, `create_mission`, a fleet action) is routed as a Worker, so the Worker persona's captain priorities apply; before, it went to whichever idle captain sorted first by name. MCP `dispatch` applies per-step captain assignments before the first stage is assigned (it used to save them afterwards), and accepts `landingMode` and per-mission `requestedCaptainId`, `tier`, and `persona`. A pipeline dispatch keeps each mission's requested captain and tier.
- **A Mux captain's settings reach the Harbor.** The endpoint, config directory, temperature, max tokens, approval policy, and system prompt were dropped when a mission launched on a Harbor, so mux ran its default endpoint. Reasoning effort was dropped for every runtime on a Harbor. Both now travel with the launch.
- **Work a model forgot to commit is kept.** When a captain finishes with uncommitted edits, Armada commits them before taking the diff. Before, the diff was empty, the mission showed Complete, and the edits were deleted with the dock.
- **mux runs are read correctly.** A run that completes after a denied or invented tool call (mux exits 1 or 2 with `completed_with_errors`) is a success, and its final reply is rebuilt from the stream when mux did not write it. Real failures say why: "mux stopped: reached the 50-iteration limit (max_iterations_reached)". Iteration, budget, repetition, and context-window stops fail the mission without counting toward the captain's crash-loop quarantine. Live activity, `[ARMADA:...]` markers, and readable log lines now work for mux, and Codex and Mux provider errors are classified on Harbor runs.
- **Token usage is real.** Usage is read from the runtime's raw output as it streams, so mux (contract 2), Claude Code, and Codex missions record reported tokens instead of estimates, and mux records carry the endpoint's model (for example gpt-oss:20b) instead of "Mux".
- **Project rules reach every runtime.** A runtime whose instructions file is not the repository's own (MUX.md, CODEX.md, GEMINI.md, CURSOR.md) now gets the repository's AGENTS.md, else CLAUDE.md, merged in; mux used to load only Armada's MUX.md and skip the project's rules.
- **Review gates over MCP.** New `approve_mission_review` and `deny_mission_review` tools (a person's credential is required; captain sessions are refused). `transition_mission_status` no longer moves a mission out of Review, which skipped the stage handoff.
- **Pipelines recover.** A gated Judge that does not PASS goes to Review with its reason instead of failing the voyage, so a person can override it. Approving an Architect whose plan cannot be parsed cancels the following stages instead of leaving them Pending forever. The Architect's plan is read only from its own output or committed plan, never from its description (which holds the user's request), and each Worker it creates gets the overall objective and the plan outline. Restart (MCP, REST, WebSocket, one implementation) keeps a later stage's branch, reopens the voyage, and restores the stages cancelled because of the failure; REST restart of a mission in the wrong state now returns 409. A crash in one pipeline stage cancels only that chain; sibling chains and missions in Review are kept.
- **Local-model work is checked before it moves on.** When a Mux (or API endpoint) captain finishes a work stage (Worker, Usability Engineer, Test Engineer, Linter), Armada runs the vessel's workflow-profile build and unit-test commands in the dock. If they fail, the captain is resumed with the compiler or test output; frontier captains are trusted and not checked. Found when gpt-oss reported a Timestamps change as done with a missing brace.
- **A local Worker that cannot finish is escalated.** When a Mux stage keeps failing after its resumes (model endpoint errors, iteration limits, a failing stage check), its work is committed on the branch and one last attempt goes to the captain that planned the voyage (its Architect, else Product Manager), instead of failing the voyage. The resume note now also tells the model that every line in its own `git diff` is its to fix, and to write files without the line numbers `read_file` shows.
- **Finished voyages look finished.** When a voyage completes, its intermediate pipeline stages (the ones a later stage built on) are marked Complete instead of staying WorkProduced. A WorkProduced result nothing builds on (landing mode None) keeps its status.
- **A Judge's revision request is acted on.** When the Judge (for example on Codex) asks for concrete changes, the work goes back to a Worker on the same branch (for example on mux) with the review as its instructions, and a new Judge checks the result; up to two rounds; then one escalated round goes to the captain that planned the voyage (for example Claude Code), and only after that does the chain fail. Found when a Codex Judge rejected a gpt-oss change for a stray file and leaky tests, which used to end the chain with nothing landed.
- **Local-model hiccups do not end a mission.** When the model endpoint fails in a way that clears on the next request (an HTTP 5xx, for example Ollama answering "error parsing tool call" when gpt-oss emits a malformed tool call; a dropped connection; a timeout), or a mux run stops at its iteration or token budget, the captain is relaunched in the same dock with its edits intact and a note telling it to check `git status` and continue, up to `maxRecoveryAttempts` (default 3) times. Only then does the mission fail.
- **Interruptions are retried more.** A mission interrupted by an Admiral redeploy or a Harbor that dropped (exit -1) is re-dispatched at least 3 times (more when `maxNoOpRedispatchAttempts` is higher) before an interruption fails it; it used to be once, so two redeploys during one long mission failed it.
- **Two Harbors on one computer.** `ARMADA_HARBOR_HOME` points a Harbor at its own settings, docks, and logs folder, for example to run a test Harbor against a second Admiral without touching your main one. Require Harbor for launch is also in the TUI's Server settings.
- **No more silent retry loops.** A captain that cannot start (its CLI missing where the mission landed) backs off from 30 seconds to 5 minutes and the mission shows why (`LaunchFailing`); after six missing-CLI failures it fails with a reason. A captain marked Stalled by a provider condition returns to Idle after 15 minutes.
- **Harbor link survives blips.** Job output and exits produced while the link is down (Wi-Fi drop, closed lid, Admiral redeploy) are kept on the Harbor and replayed after the reconnect. A job the Harbor no longer has is reported within about 20 seconds and its mission redispatched, a job the Admiral no longer owns is stopped, and a silent link is closed after max(45 s, 3x the heartbeat interval).
- **Harbor finds your CLIs.** A Harbor started from Finder or a login item imports your login shell's PATH (plus ~/.local/bin, ~/.dotnet/tools, /opt/homebrew/bin, /usr/local/bin) and advertises a runtime only when its CLI is found; the window lists available and missing runtimes.
- **Landing is safe in your own checkout.** MergeAndPush and LocalMerge restore the branch your checkout was on, fetch and fast-forward the target first, and refuse before merging when your local target has unpushed commits. The merge-commit template is honored on fast-forwards. The PR reconciler only pulls when the checkout is on the target, clean, and behind.
- **Merge queue.** An entry whose Harbor is offline waits in the queue instead of failing; genuine failures also mark the mission LandingFailed. Deleting a Failed entry no longer deletes the only copy of its branch. Entries resolve their Harbor from the most recent dock on the branch, leftover integration worktrees are pruned, landed missions raise the usual events, an already-landed mission cannot be enqueued, and Needs You shows the mission title and the failure output.
- **Configuration fixes.** Personas with spaces in their names (Test Engineer, Usability Engineer, Product Manager) could not be read, edited, or deleted through REST or the dashboard; every name-valued route now decodes its parameter. Editing a captain from the Captains list kept wiping AllowedPersonas and PreferredPersona, and editing a persona from the Personas list cleared its default captain; updates now change only what they send. Require Harbor for launch is in Server settings and the settings API. The Mux captain form validates temperature and max tokens, drops the "ask" approval policy that mux print rejects, and names the Harbor it read endpoints from. Mission detail shows the Harbor that ran the mission and the captain's runtime. The Dispatch page says that choosing a captain for a step overrides the persona's priorities.

### Merge queue works for missions that ran on a Harbor
- A merge queue entry from a mission that ran on a Harbor failed with "An error occurred trying to start process '/usr/bin/git' with working directory '/app/data/repos/<vessel>.git'", because the queue always worked in the Admiral's own clone, which a central server does not have when the work happens on your computer. The entry is now processed on that Harbor, in the repository that holds the branch. The queue builds a temporary integration worktree from `origin/<target>` (your checkout's branches are left alone), merges, runs the test command there, and pushes to the origin.
- If that Harbor is not connected, the entry fails with a reason naming the Harbor and saying to reconnect and retry. An entry for a vessel the Admiral has no clone of now says so, instead of the raw process error.

### Playbooks are delivered by reference by default
- A playbook added in Dispatch, voyage creation, planning, backlog, or objectives now defaults to "Instruction With Reference" instead of "Inline Full Content": the captain is told to read the playbook file rather than having its full text pasted into every mission's instructions. You can still pick inline per playbook. This applies to the dashboard, the TUI, the mobile app, `armada voyage create`, and REST/MCP selections that leave `DeliveryMode` out. On a Harbor the playbook is attached into the dock, as before.

### Ask Armada over MCP
- Ask Armada conversations can now be managed entirely over MCP, the same as from the dashboard, TUI, and mobile app. Sixteen new tools: `list_ask_threads`, `get_ask_thread`, `create_ask_thread`, `update_ask_thread` (rename, pin, archive, captain, auto-approve), `delete_ask_thread`, `delete_ask_threads`, `list_ask_messages`, `send_ask_message` (optionally waits up to 600 seconds for the reply), `cancel_ask_turn`, `summarize_ask_thread`, `mark_ask_thread_read`, `list_ask_quick_actions`, `run_ask_quick_action`, `approve_ask_proposal`, `reject_ask_proposal`, and `get_ask_work`.
- Each tool acts as the caller on the caller's own conversations. Another user's conversation answers `NotFound`, and bulk deletion reports it under `notFound` without touching it.
- A captain answering inside a conversation may use the five readers. The state-changing Ask tools are refused there outright, so a captain can never approve or reject its own proposals, start turns, or change or delete conversations.
- See [MCP_API.md](docs/MCP_API.md).

### Default workflow profiles out of the box
- Every vessel now gets a workflow profile without anyone writing one. When a vessel is created, and on every server start, a vessel that no profile applies to gets a vessel-scoped default profile with lint, build, test, and package commands for its toolchain: .NET, Node.js, Go, Rust, Maven, Gradle, or Python. Armada recognizes the toolchain from the repository's files (the working directory, the bare clone, or a file-list-only shallow clone).
- A repository Armada cannot recognize gets a "basic checks" profile whose only command is `git diff --check`, which is replaced once its toolchain can be recognized. Profiles people created are never touched, and editing a default profile makes it yours: Armada leaves it alone from then on.
- New `WorkflowProfile.SourceTemplate` field (schema migration 85 on every database) records which template made a profile; it is cleared when the profile is edited.
- See [REST_API.md](docs/REST_API.md#workflow-profiles).

### Page size is remembered
- The mobile app shares the dashboard's table modules. They no longer touch browser storage directly: the dashboard registers localStorage for page sizes at startup, and other hosts keep the choice in memory. (The first version broke the mobile Vessels tab.)
- The "n / page" choice is saved for each table and reused on every later visit. A table you have not sized yet starts with the size you last chose anywhere.
- Before, Missions, Voyages, Captains, Docks, Signals, Events, Merge Queue, Request History, Prompt Templates, Memories, Tenants, Users, Credentials, the vessel import screens, and every list built on the shared table hook went back to the default on each visit.

### Complete lists and true counts everywhere
- The Needs You inbox listed at most 100 items per category, and its badge and totals counted only those. With 181 failed missions it showed 100. Every item is now listed. The REST `GET /api/v1/inbox` and the MCP `inbox` tool return everything, and `count` is the real number. Only pending CLI permission requests stop at 1000, since they expire within minutes.
- The dashboard no longer treats one capped page as the whole list. A shared helper reads every page wherever a page needs the complete set. Fixed:
  - Tenants, Users, and Credentials showed at most 10, and so did the user scope picker and several fleet and vessel pickers.
  - Vessel and Fleet detail said "not found" past the first 1000. A fleet's vessel list missed members.
  - Jobs stopped at 100 with no pager. The header job badge stopped at 100 and could announce jobs past it as finished.
  - Headline totals and status counts were computed from a capped page on Vessels, Fleets, Captains, Pipelines, Personas, Prompt Templates, Playbooks, Deployments, Incidents, Backlog, Check Runs, Releases, Skills, Workflow Profiles, Environments, Project Profiles, and Runbooks.
  - History, a release's deployments, a runbook's executions, and the dashboard's Recent Missions filters (now sent to the server) were capped.
  - Every picker and name map that stopped at 200, 500, or 1000 entries.
- Where a list is still deliberately limited, it says so: History shows "Showing X of N", CLI Permissions says when it stopped at 1000, and Recent alerts reads "8 of 23". The MCP `list_cli_permission_requests` tool now returns `limit` and `truncated` with its `count`.
- Backlog snapshot history for regular users came from their newest events of every kind, so busy users lost older snapshots. It now reads the snapshot events themselves.

### "No workflow profile" says what it means and how to fix it
- The vessel readiness item that read "Workflow profile not resolved: No active workflow profile is currently resolved for this vessel" (shown on Dispatch for a new vessel) is now an informational "No workflow profile". It says that missions dispatch without one, and that a profile holds the vessel's lint, build, test, package, and deploy commands, which checks and deployments need.
- Its "Create a workflow profile" link opens the create form already scoped to the vessel.
- A check that needs a profile still fails with an error that explains the same.
- Readiness issues can carry an action link (`ActionLabel`, `ActionHref`).

### CI is a quick smoke test; nothing is scheduled
- Pushes and pull requests run only `ci.yml`: a warning-free build on Linux, the fast suites (about a minute), and the dashboard `dist/` check.
- The full matrix (`full.yml`), database parity (`db-parity.yml`, formerly nightly), install verification, and security scanning are manual and no longer run on a schedule. See docs/RELEASING.md.
- Fixed the flaky Token Usage test, which took whichever of two Harbor-filtered requests arrived first, and a dashboard Harbor metrics test with the same kind of race.

### Mux contract version 2 and its token usage
- Saving a Mux captain against a mux that speaks structured output contract version 2 no longer fails with "Mux returned structured output contract version 2, but Armada currently supports version 1". Armada reads versions 1 and 2; version 2 only adds fields.
- The fields version 2 adds are now used. The `usage` block on `run_completed` (input, output, cached, and reasoning tokens, plus cost) becomes the reported usage:
  - for Ask and captain chat turns and planning turns with Mux captains;
  - for missions, which before were always estimated from text length. A mission run by Claude Code, Codex, OpenCode, or Mux now records the usage its runtime reports wherever the output carries one.
- Token usage records from these runs are no longer flagged as estimated, and chat metrics show mux's cost.
- Mux commands Armada runs on a Harbor (endpoint list, endpoint show, and the validation probe) are labeled, so the Harbor's log lists them at summary level, for example "Mux endpoint list: mux endpoint list ... -> exit 0", instead of only at detail level.

### Model endpoints: authentication types and extra headers
- Model endpoints now choose how they authenticate instead of offering a single "API key" box:
  - **Provider default:** what the box did before, and what existing endpoints keep. Ollama, OpenAI-compatible, and Voyage AI send it as `Authorization: Bearer`; Anthropic sends `x-api-key`; Gemini sends `x-goog-api-key`.
  - **None:** no credential is sent.
  - **Bearer token:** `Authorization: Bearer <token>`.
  - **Basic:** a username and password.
  - **Custom header:** a header name and its value, for example `X-API-Key`.
  - **Query parameter:** a parameter name and its value.
- Any endpoint can also send extra headers on every request, for example the two Cloudflare Access headers in front of a self-hosted Ollama. Header values are write-only like the secret: reads show only the names. On edit, leaving a value blank keeps the stored one.
- Vertex AI and Bedrock sign their own requests, so they keep the provider default.
- The dashboard, TUI, and mobile endpoint forms show the fields for the chosen type, with the secret labeled by what it is, a note of exactly what is sent, and an editable extra-headers list. The endpoint lists show the authentication type.
- The REST API and the MCP `create_model_endpoint` and `update_model_endpoint` tools take `authType`, `authUsername`, `authHeaderName`, `authQueryParameter`, and `headers` (schema migration 84 on all four databases).
- API-endpoint captains running on a Harbor receive the full endpoint: authentication, extra headers, and the Azure, Vertex AI, and Bedrock fields, which were left out before.
- Fixed: `update_model_endpoint` over MCP ignored a new `apiKey`; it now replaces the stored secret.

### Mux captains run discovery and validation on your Harbor
- Picking a Mux captain's endpoint and saving the captain no longer run `mux` on the Admiral. In a container the Admiral has no mux, so these failed with "An error occurred trying to start process 'mux' with working directory '/app'".
- Both now ask the mux on your own connected Harbor, or another Harbor your tenant may use unless launches are restricted to your own. Only a standalone Admiral with no eligible Harbor runs mux itself.
- The dashboard says which Harbor answered, and `GET /api/v1/runtimes/mux/endpoints` takes an optional `harborId`.
- Saving a Mux captain while your Harbor is offline no longer fails; the launch checks the endpoint again.
- A mux that cannot be started now says that it must be installed and on the PATH of the Harbor's machine, instead of showing the raw process error.

### Tooltips everywhere
- Every dashboard control now has a hover tooltip:
  - Fields describe what they set.
  - Buttons and links describe what they do.
  - Table cells and badges show their full text.
  - Labels describe their field.
  - Select boxes and switches state their current value.
- Hand-written tooltips explain the consequences of destructive and costly actions, such as bulk delete, transition, lift quarantine, and endpoint validation.
- Generated tooltips follow the selected language.
- Harbor's windows do the same for every label, field, button, and list that had no tooltip.
- The captain Model field explains, per runtime, that for Mux it is a `--model` override and not the mux endpoint name (that goes in Mux Endpoint).
- Every tooltip was then rewritten by hand to say what the control is for, what it does, what format it takes, and what follows from it. Generated text such as "Local Path: type a value" is gone. About 2,800 new strings cover every dashboard page, form, table header, menu item, tab, and chart, translated into all eight languages. For example:
  - Local Path now reads: "Folder on the Admiral host where Armada keeps its bare clone of the repo; mission worktrees are made from it. Leave blank and Armada clones into its repos directory on first dispatch."
  - Working Directory now reads: "Your own checkout of this repo on the Admiral host, e.g. /home/me/code/my-service. Local Merge lands here, and Workspace, checks, health and fleet actions run in it. Armada never deletes it."
- The fallback for controls without an authored tooltip uses the field's description, its help text, and its placeholder as an example; it never writes "type a value" or "click to activate".
- Harbor's settings, log browser, repository folders, and dialogs have authored tooltips that explain each setting's units, limits, and effect (for example that an idle captain is removed after the timeout, and what each landing mode does). A text field without one reads "Label (for example: ...)" instead of echoing its placeholder.

### Build
- Pinned patched `System.Security.Cryptography.Pkcs` releases (8.0.2 and 10.0.13) to clear the NU1902/NU1903 vulnerability warnings from `Microsoft.Data.SqlClient`, and fixed the nullable warnings in the test project, so the solution builds with no warnings.

### Harbor: a full macOS menu bar
- Harbor's macOS menu bar now follows the standard Mac layout: Harbor (with Close Window), a new Edit menu (Undo, Redo,
  Cut, Copy, Paste, Select All on the focused text field), View (Status, Activity, Logs, an Appearance submenu for
  System, Light, or Dark, Open Dashboard), Window (Minimize, Zoom, Armada Harbor, Bring All to Front), and Help
  (Documentation, Report an Issue, Copy Diagnostics).
- Every Harbor window carries the menu bar, so the About window and dialogs no longer leave only the bare app menu.
- Harbor now becomes the active app when its window opens (including from `scripts/macos/run-harbor.sh` and the tray),
  so the menu bar shows Harbor's menus right away instead of only after switching away and back.
- The header and About logo use a 256-pixel copy with high-quality scaling instead of shrinking the full-size image.

### Terminal UI: width-aware Markdown (TUIKit 1.6.0)
- Upgraded TUIKit to 1.6.0 (from 1.5.0). Every place the TUI shows Markdown now uses TUIKit's width-aware renderer
  through one helper (`ArmadaMarkdown`), colored from the Armada theme and ASCII when ASCII glyphs are on: Ask replies,
  Planning replies, mission descriptions and instructions, playbook previews, skill content, and other Markdown
  viewers. GFM tables are drawn with borders and content-sized columns, nested lists and quotes keep their indent,
  and the layout follows the panel width and reflows on resize instead of hard-wrapping each source line.
- Mission logs render as Markdown, as on the dashboard; `r` shows the raw log and `y` still copies it raw.
- The runbook Overview panel renders the overview Markdown instead of showing the raw text.
- While Ask and Planning replies stream, a half-received table row is held back until its line is complete, so table
  columns do not jump on every chunk.

### Terminal UI: TUIKit 1.7.0
- Upgraded TUIKit to 1.7.0 (from 1.6.0).
- While Ask and Planning replies stream, a table header is now also held back until its delimiter row arrives, so a
  table appears in one step instead of flashing as a line of text first. The streaming rule is TUIKit's
  `MarkdownRenderer.StreamingPrefix` rather than Armada's own copy.
- Ask and Planning transcripts cache laid-out replies with TUIKit's `MarkdownLayoutCache` (through
  `ArmadaMarkdownCache`): least-recently-used eviction instead of clearing everything at a size limit, keys compared
  by full text instead of a hash, and a theme switch or ASCII toggle lays replies out again.
- Markdown colors and ASCII glyphs come from TUIKit's `MarkdownRenderOptions.WithTheme` over the Armada palette
  (`ThemeService.BuildTuiKitTheme`) instead of Armada's own copy of the mapping; links keep the Armada link color.
- TUIKit widgets inside Armada screens (text fields, editors, checkboxes, panes, and others that follow the TUIKit
  theme) now receive the Armada palette through TUIKit's theme hook before Armada's own role overrides, so their
  placeholder, disabled, and focus colors match the palette instead of TUIKit's defaults.
- Log viewers follow the tail with TUIKit's `TailFollow`: while a followed log is scrolled up or paused with `f`, new
  lines are counted as "N new below" instead of moving the view, and `End` or scrolling back to the last line follows
  again (as the Ask transcript already does).

### Terminal UI: TUIKit 1.10.0
- Upgraded TUIKit to 1.10.0 (from 1.7.0), which adds text entry, paging tables, pickers, forms, a wizard, unified
  diffs, and calendars.
- Text fields are TUIKit's `TextField` in the Armada palette. New: `Ctrl+Left` and `Ctrl+Right` move by word, and a
  masked field lists `Ctrl+R` Show or Hide in the status bar. Changed: `Ctrl+U` deletes to the start of the line, as
  in a shell, instead of clearing the whole field (at the end of the text it still clears it). `Ctrl+K` stays the
  command palette. Prefill selection, masking, validation, and Enter to submit behave as before.
- Dialogs with one text field (confirmations, review feedback, the vessel picker search, health notes, the workspace
  terminal, and form dialogs) hand pastes to it through TUIKit's `DialogModal.PasteTarget` instead of their own
  paste handlers. Armada's paste interface is replaced by TUIKit's `IPasteTarget`.
- Removed Armada's unused `Wizard` widget, now that TUIKit ships one.
- The lists, pickers, forms, diff viewer, and calendars keep Armada's widgets, because TUIKit's versions do not yet
  cover what they rely on. Lists need the narrow-terminal column layout, which keeps the main column wide, shortens ids
  in the middle, and drops columns by priority. Pickers need the palette's ranking. Forms depend on Armada's nested
  focus. The diff viewer wraps long lines. The calendars need a styled footer and no selection mark while unfocused.
  Each widget's doc comment says what it is waiting for.

### Synthetic activity load generator
- Add a .NET 8/10 CLI with database/API targets and configurable density, entropy, seed and fixed history window.
- Generate terminal missions, API history, events, read signals, Harbor jobs/link metrics and scoped tokens for all activity charts, with replayable profiles and recent-hour coverage.
- Expose historical retention through settings and a CLI minimum-retention option so 42-day screenshot data survives cleanup.
- Add global-admin-only `POST /api/v1/activity/synthetic`; decode encoded historical filters for mission and API charts.


### Token activity calendars
- Add UTC daily token heatmaps to dashboard, mobile, and TUI utilization views, preserving existing monitoring charts and Harbor filters.
- Add keyboard/day selection, token-type filters, accessible labels, and translated controls.
- Add admin-only idempotent synthetic-history import, typed SDK support, synthetic summary counts, and source-ID filtering.
- Decode encoded token-usage time filters correctly, preventing historical requests from falling back to 24 hours.


### Ask Armada: slash commands that run, and New starts empty
- Typing a command and pressing Return (or Send) now runs it in the dashboard, the mobile app, and the TUI. Before, commands ran only when tapped in the `/` menu and Send stayed disabled for anything starting with `/`. Return runs the highlighted menu entry (the first match; arrow keys move it on the dashboard and in the TUI) or the exact command typed, case-insensitive, with its arguments. An unknown command shows "Unknown command /foo. Type / to see commands" under the composer and keeps the text.
- New local commands, listed in the same menu: `/new` (alias `/clear`) starts a new conversation with a fresh context and the same captain, `/help` opens the menu with every command, `/summarize`, `/rename <title>`, and `/archive` act on the open conversation (on a new, unsaved one they say there is nothing to act on yet), `/captain <name>` switches the captain by fuzzy name match or opens the picker when the name is ambiguous, and `/thinking on|off` sets Show thinking.
- One catalog for every client: `src/Armada.Dashboard/src/lib/askCommands.ts` (used by the dashboard and the mobile app; the TUI mirrors it in `Ask/AskCommands.cs`). A server quick action cannot take a local command's name.
- Starting a new conversation by any path (New conversation, `/new`, `/clear`, `n` in the TUI, a link to `/ask`) clears the composer, the menu, and any hint, and focuses the message box. Each conversation keeps its own unsent draft, so switching back restores it and a new conversation never shows another conversation's text (the mobile app used to keep the old draft).
- The menu and placeholders say "Commands" and "type / for commands"; every new string is translated in all locales. See "Slash commands" in `docs/ASK_ARMADA_HOME_BASE.md`.
- A leading `//` sends a message that starts with a slash (a file path, for example) as text with a single `/`, in every client.

### Readiness shows where the checkout lives; health and check-run parsing fixes
- Every readiness panel (dashboard, mobile app, TUI) now says where the vessel's checkout is: "Checkout: on Harbor macbook at /Users/dev/Code/DocConverter" with the Harbor ID (dashboard copy button, selectable text in the app, `Y` Copy Harbor ID on the TUI vessel page), "on the Admiral at <path>", or the reason from `CheckoutErrorCode` when there is none. Readiness `HarborName` is now the Harbor's name alone; the ID is `HarborId`.
- Vessel health on a Harbor checkout decided `RestoreRequired` by looking for `obj/project.assets.json` on the Admiral's disk. It now asks the Harbor (a `Stat` file request in its checkout), so a restored checkout on a Harbor is no longer reported as needing a restore, and an unrestored one is.
- Check-run console parsing: Jest's `Tests:       7 passed, 7 total` line (with the colon) now parses, and the `Tests` line is used instead of Jest's `Test Suites:` or Vitest's `Test Files` line. Vitest's indented ` Tests  7 passed (7)` takes its total from the parentheses. Failed, skipped, and todo counts (todo counts as skipped) and CRLF output are handled, and the duration comes from Jest's `Time:` or the first value on Vitest's `Duration` line rather than the sum of Vitest's phase timings.

### Live mission progress and a richer Harbor Running now
- Missions now stream their progress. Before, a captain in mission mode printed nothing until it finished (one log showed the first output of a 36.7 s run at 36.4 s), so neither Harbor nor the dashboard could show what it was doing. Claude Code missions run with `--output-format stream-json` (no partial messages) and Codex missions with `exec --json`; the runtime decodes the stream into the readable output text mode printed (Claude Code's final reply, Codex's last agent message, which is still also written to `--output-last-message`), so the final message, `AgentOutput`, `[ARMADA:...]` lines, diff capture, and landing are unchanged. Gemini, Cursor, Mux, and OpenCode keep their output as before. Mission logs get one `> ` line per activity instead of raw JSON.
- The captain's latest activity is typed (`RuntimeActivity`: a tool call with its name and short input such as the Bash command or the edited path, text, or reasoning, plus a one-line summary), parsed in Core from the same stream models Ask turns use. It counts as output for stall detection and for the time to first output, which is now meaningful again for missions. It is the mission's `Activity` on `GET /api/v1/missions/{id}` and on `mission.changed`, and a new `mission.activity` WebSocket event carries it at most about once a second.
- Harbor's Running now list (main window and Status > Overview) shows each job as the approved mockup: the mission's title or the Ask turn's question, the runtime, the vessel and voyage with the mission's position ("2 of 3"), the elapsed time, the captain with its model and the pipeline stage (or the Ask conversation), the branch and mission ID (copyable), and the live `>` activity line, refreshed every second. A click shows the last five output lines; **Open in Dashboard** opens the mission or the Ask conversation under the dashboard address in Settings; **View output** opens Status > Logs on the job's log. Ask turns show their activity too, read from the events they already stream.
- Harbor protocol (additive, still 1.0): `launch` gains `structuredProgress` and an optional `display` object (`missionTitle`, `vesselName`, `voyageId`, `voyageTitle`, `voyagePosition`, `voyageMissionCount`, `captainName`, `captainModel`, `stage`, `branchName`, `askThreadId`, `askQuestion`), and a Harbor sends the new `activity` message only for a launch that set `structuredProgress`. Older Harbors ignore both and run plain text; older Admirals never ask for activity. See [HARBOR_PROTOCOL.md](docs/HARBOR_PROTOCOL.md) and [CAPTAINS.md](docs/CAPTAINS.md#mission-progress-streaming).

### Ask Armada: results come back on their own
- When work started from an Ask conversation finishes, the thread now says how it went without being asked. The final progress update of a voyage, mission, or fleet action run that succeeded or failed carries an **Outcome** block built from typed data Armada already records: elapsed time; per mission its vessel, status, landing and pull request, failure reason, and runtime, each finished check run with its exit code, duration, and test counts (or its summary), and a short excerpt of the captain's final message; per fleet action target its status, exit code, and reason. It works without a captain and is never reworded by narration.
- When the thread has a captain, a short follow-up turn then reports the outcome in a few sentences, with a next step only if something failed, for example "Done: all 412 tests passed in DocConverter (3m 12s)". The captain gets the results as context (final messages, check and test results, diff size, failure reasons). The reply is a new message kind, `WorkReport`, which the dashboard, mobile app, and TUI show like any captain reply with a "Report" tag; older clients show it as plain captain text. It runs once per tracked item, waits for a running turn to end, is skipped when the user posted after the work finished or the thread was archived or deleted, follows the thread's CLI permission policy, and records its telemetry like any turn.
- New setting `Ask.ReportResultsOnCompletion` (default true); when false only the enriched final progress update is posted. The Ask settings (`HistoryTurns`, `ProposalExpiryMinutes`, `TrackerIntervalSeconds`, `NarrateMilestones`, `ReportResultsOnCompletion`, `NarrationTimeoutSeconds`, `TurnTimeoutMinutes`) are now in `GET`/`PUT /api/v1/settings` as the `ask` group (a `PUT` replaces it whole; clients send `CaptainAutoApprove` back unchanged) and editable in a new **Ask Armada** section of the Server settings in the dashboard, mobile app, and TUI.

### Harbor: checks, Workspace, readiness, and health run in a Harbor's checkout
- In split mode, every operation that needs a vessel's code outside a mission now runs where the code is. Before, check runs, Workspace, readiness, vessel health, and the vessel git views read the vessel's working directory on the Admiral, which does not exist for an Admiral in Docker, so for example Ask Armada's "Run the Test.Automated suite for DocConverter" failed with "no usable working directory".
- One resolver (`VesselHostResolver`) finds the checkout: the working directory on the Admiral host when it exists, as before; otherwise a connected Harbor that has a checkout of the vessel (a folder named for it in Harbor > Settings > Repositories, or one discovered under a root folder), preferring the Harbor that owns the vessel's most recent docks, then its preferred Harbor, and scoped by tenant and, with `requireHarborForLaunch`, by owner as launch routing is.
- Check runs (REST, `run_check`, retries, deployments) run on the Harbor through its login shell in the checkout and record the output and exit code as before; expected artifacts are read from the Harbor for test and coverage results. Workspace browse, read, save, create, rename, delete, search, exec, changes, status, and diff run there too, with the Workspace rules applied on the Harbor and `audit.command` events naming the Harbor. Readiness names the Harbor and its path (`HarborId`, `HarborName`, `CheckoutPath`) and probes git state, toolchains, and command dependencies there. Vessel health evaluates a Harbor checkout with the Harbor's git and dependency tools. Vessel git status, branches, history, push, and merge, the manual-landing check, and fleet categorization use the Harbor checkout when the Admiral has no repository.
- With no checkout anywhere, the error says what to do, for example "No connected Harbor has a checkout of DocConverter; in Harbor > Settings > Repositories set its folder or add a root folder that contains it". REST returns 409 with `VesselCheckoutErrorDetail` (`Code` `VesselCheckoutUnavailable`, `Reason` `NoHarborConnected` or `NoHarborCheckout`); MCP tools, and so Ask Armada, return an `Unavailable` error with `code` `VesselCheckoutUnavailable.<reason>` and the same message; readiness reports it with `CheckoutErrorCode`.
- Planning sessions and Model Context builds place their docks like mission docks: on a connected Harbor that can serve the vessel, where the captain then runs in the dock, or on the Admiral host; with `requireHarborForLaunch` and no Harbor able to serve the vessel they fail at once with the reason.
- Protocol (additive, still 1.0): `file` requests may carry a `root` (with the vessel's identity) and the new operations `List`, `ReadFile`, `SaveFile`, `CreateDirectory`, `Rename`, `Delete`, and `Search`, plus root-relative `Stat` (now with size and time) and `Read`; results carry a typed `errorCode` and the Workspace result. The Harbor accepts a root only when it is its own checkout of that vessel or inside its docks folder, and refuses absolute paths, traversal, symbolic links, and `.git`. Harbors advertise the new `harbor-checkouts` capability; older Harbors are never sent these requests.

### Ask Armada: per-turn telemetry
- Every captain reply in Ask Armada now records the turn's telemetry, as the Planning chat shows it: time to first token (the first output of any kind) and to the first visible text, streaming time, total time, tool call count and tool time, input, output, and cached tokens, cost, and tokens per second. It is recorded for every runtime, whether the turn runs on the Admiral or on a Harbor. Token counts and cost come from the runtime's own report where it has one: Claude Code (stream-json result: input, output, cache, cost), Codex (usage: input, cached, output), and OpenCode (tokens and cost). Other runtimes get timing, tool time, and an estimated output count.
- One recorder in Core (`ChatTurnTelemetryRecorder`) now measures Ask, captain chat, and Planning turns, on the monotonic clock. Planning replies gain the reported input tokens and cost too.
- Codex chat and Ask turns run `codex exec --json`, so their command and MCP tool calls show as tool chips. A Harbor that predates this runs Codex in plain text as before, and the reply still works.
- Dashboard: each Ask reply has the Planning chat's (i) turn statistics popover. Mobile: the reply's (i) panel shows the full set, and older replies keep the total and tool rows. TUI: `i` on a selected reply shows its statistics, and the status bar offers `i Statistics`.
- API: `AskMessage.Metrics` (`CaptainChatMetrics`, which gains `TimeToFirstTextMs`, `CachedTokens`, `CostUsd`, `TokensEstimated`, `ToolCallCount`, and `ToolTimeMs`) on REST responses and `ask.message` events.
- Database: migration 82 adds nullable telemetry columns to `ask_messages` on all four providers.

### Harbor metrics and charts
- New `GET /api/v1/harbors/{id}/metrics?range=1h|24h|7d` (MCP `get_harbor_metrics`, `ArmadaClient.GetHarborMetricsAsync`) returns, over one set of buckets (1h in 1-minute buckets, 24h in 30-minute buckets, the default, 7d in 3-hour buckets): jobs finished and failed per bucket with missions apart from Ask turns and other interactive launches; slot usage (peak and time-weighted average concurrent jobs against the Harbor's capacity); launch speed per runtime (median and p95 time to first output and total runtime, with a per-bucket sparkline); link health (a connected, reconnecting, and down timeline, link drops, heartbeat round trips, and the Harbor's reconnect count); and token usage by runtime and model. The Admiral computes every number, so every surface shows the same data. Readable by anyone who can read the Harbor; token usage follows the token-usage scope (admins, tenant admins, and the Harbor's owner see every record on the Harbor).
- The dashboard shows the charts on the Harbors page and in a Harbor's detail view, with a 1h/24h/7d selector, and links to the Token Usage page filtered to the Harbor (`?harborId=`). The mobile app shows them on the Harbor detail screen.
- Protocol (additive, still 1.0): heartbeats carry `sequence`, `lastRoundTripMs` (the round trip of the last acknowledged heartbeat, timed on the Harbor's monotonic clock from the socket write to the matching `heartbeatAck`), `reconnectCount`, and `lastReconnectUtc`; the Admiral answers a sequenced heartbeat with the new `heartbeatAck`. Older Harbors send no sequence and get no ack.
- The Admiral records every launch it sends to a Harbor (kind, runtime, model, launch, start, first output, exit, and outcome Succeeded, Failed, Stopped, or Lost), per-minute heartbeat samples, and link transitions; a closed link counts as reconnecting for `harbor.heartbeatTimeoutSeconds` (45) and as down after that. Token-usage records now carry the Harbor a mission, chat or Ask turn, or planning turn ran on, and the token-usage REST routes and `token_usage_summary` accept `harborId`.
- Harbor metrics follow `retention.jobRetentionDays` and are removed with their Harbor.
- Database: migration 81 adds `harbor_jobs`, `harbor_link_samples`, and `harbor_link_events`, and `harbor_id` on `token_usage`.
- Harbor's Status window has a new **Activity** tab with this Harbor's charts over the last hour, 24 hours, or 7 days: totals, jobs over time (stacked bars), slot usage against a dashed capacity line, link health (a strip of connected, reconnecting, and down stretches, disconnects, reconnects, and the heartbeat round trip), tokens by type (uncached input, cached input, and output stacked in each bar, with a legend, per-part values on hover, and a table of totals per runtime and model), and launch speed per runtime (median and p95, with a trend sparkline). Recorded input already includes cache reads, so uncached input is input minus cached and each token bar adds up to input plus output without counting cached tokens twice. The slot usage axis tops out at the Harbor's capacity (`MaxConcurrentJobs`) with whole-number ticks rather than a rounded number above it. The Overview tab gains a **Last 24 hours** card with small jobs, slot usage, and link health charts. The charts are drawn by Harbor itself in the app's light and dark theme colors, show the bucket time and values on hover, and have accessible names that summarize each series.
- Harbor reads the charts from `GET /api/v1/harbors/{id}/metrics` with its own credential and refreshes them while they are shown. It says what to do on 401 or 403, says when the Admiral does not know the Harbor yet, says "the Admiral needs updating" when an older Admiral has no metrics endpoint, says when the Admiral cannot be reached, and keeps the last charts it had.
- `Armada.Client.Metrics` adds `HarborMetricsFeed` (the fetch and its error classification) and `HarborMetricsRefresher` (refresh on an interval, range switches that drop stale answers, cancellable). `Armada.Core.Metrics.Charts` holds the chart models, series mapping, geometry, tooltips, and summaries shared by Harbor and the TUI.
- TUI: the Harbors screen shows an **Activity** panel for the selected Harbor: jobs over time as stacked bars, slot usage as a sparkline, link health as a one-line strip with distinct glyphs per state (ASCII in ASCII icon mode), launch speed per runtime, and token totals. `r` cycles the range and `u` opens Token Usage filtered to the Harbor; Token Usage takes `?harborId=` and `x` clears it. The panel scrolls when it is taller than its box, and the status bar says so while it has focus.
- TUI: Tab no longer sticks on the last stop of a screen when the shell has a single pane (at 80 columns, with the sidebar and the Ask dock hidden); it cycles back to the screen's first stop.

### Harbor: mission docks on the Harbor's machine
- In split mode a mission routed to a Harbor gets its dock on that Harbor's machine, and the whole mission runs there: dock creation, instruction files, the captain, the Definition-of-Done gate, diff capture, landing, and dock removal. Before, every dock was created on the Admiral (for an Admiral in Docker, under `/app/data/docks`), so a Harbor on another machine could not run missions.
- The Admiral chooses the Harbor before it creates the dock and asks it whether it can serve the vessel. The Harbor uses the checkout named for the vessel in Harbor's Settings > Repositories, else a checkout under a root folder whose remote matches the vessel's repository URL (https and ssh forms match; `.git` and case do not matter), else its own bare clone under `~/.armada-harbor/repos`. A Harbor that cannot serve the vessel is skipped; if none can, the mission waits with `requireHarborForLaunch` on (the reason names the Harbor and the setting to change) and otherwise runs on the Admiral as before.
- Docks are worktrees under `~/.armada-harbor/docks/<vessel>/<mission>` (configurable). Creating one never changes your checkout's files, index, or current branch; the mission branch is created in your repository. LocalMerge and MergeAndPush land into that checkout (refused while it has uncommitted changes), and PullRequest pushes and runs `gh` on the Harbor.
- Harbor has a new **Repositories** tab for vessel checkouts, root folders, and the docks and clones folders, validated on save and applied without reconnecting.
- Protocol (additive, still 1.0): `dock`/`dockResult` and `file`/`fileResult` messages and a `harbor-docks` capability; `git` requests carry `timeoutMs` and results `timedOut`; a git request whose command cannot start no longer ends the link. Harbors without the capability keep the earlier behavior.
- Database: migration 80 adds `repository_path` and `checkout_path` to `docks`.

### Settings files
- The Admiral rewrites `settings.json` at startup with every current setting, so settings added by an upgrade appear in the file with their default values. Settings whose default is empty are written as `null` instead of being left out. Nothing is written when the file is already complete; otherwise the previous file is kept as `settings.json.bak-<timestamp>` (newest 5). The file is written in place, so a single-file Docker bind mount works; if it cannot be written (a read-only mount), the Admiral logs a warning and starts.
- `harbor.advertisedMcpBaseUrl` now has a visible default: when empty, it is derived from `mcpPort` and `rest.hostname` (for example `http://localhost:7891/mcp`) and written to the file, so a split-mode Admiral shows the value to change instead of a missing key.
- Harbor already rewrote its own `settings.json` at startup with every setting; unchanged.

### Mobile app for iOS and Android
- New `src/Armada.Mobile` (Expo / React Native): Armada for iPhone, iPad, and Android phones and tablets, with every dashboard screen (Ask Armada, Approvals, Home, Missions, Voyages, Dispatch, Merge Queue, and the Build, Delivery, Configuration, Activity, and Server sections). It shares the dashboard's API client, types, helpers, and translations, so the two stay in step. See [docs/MOBILE.md](docs/MOBILE.md).
- Connect directly (LAN or a public URL) or through Armada.Proxy (portal sign-in and instance picker); several server profiles.
- Push notifications for approvals, CLI permission requests, failed missions and landings, and stalled captains, with approve and deny from the notification after an unlock; badge counts and a notification center.
- Face ID, Touch ID, or fingerprint unlock, and an optional saved password in the device keychain.
- Tablet and landscape layouts: tabs on phones, an icon rail or a sidebar on wider windows, and list and detail side by side.
- Accessibility: VoiceOver and TalkBack labels, actions, focus, and announcements; large text layouts; WCAG contrast in light, dark, and high-contrast themes; Reduce Motion.
- Parity gate: `src/Armada.Mobile/parity.json` maps every dashboard route, tab, API call, event, and setting to the app, and CI fails on a new dashboard surface without an entry or on any entry still planned.
- Tests: Jest (with an accessibility audit after every test and a sweep of every screen), Maestro end-to-end flows on iOS and Android (`scripts/mobile/run-e2e.sh`), and `npm audit` in the security workflow.
- Shared client: a request that cannot reach the server now raises `NetworkError` on every platform (React Native's fetch rejects with a different error class than browsers), so sign-in and screens show a connection error instead of a generic failure.

### Harbor: manage and monitor Harbor and Armada from the app
- The macOS menu bar names the app **Armada Harbor** (it showed "Avalonia Application") and has real menus instead of Avalonia's default "About Avalonia" menu: Harbor, Armada, Logs, Window, and Help. Windows and Linux get the same menus in a menu bar inside the Harbor window, and the tray icon offers them too, with the link status at the top. Quit (including Command-Q) now quits instead of being cancelled by the window's close-to-tray behavior.
- A **Manage** window with Status, Harbor, Armada, TUI, Logs, and Backups tabs: Admiral health and workload and data directory disk usage; a form for Harbor's own settings (validated, saved atomically with a backup, reconnecting when needed); the Admiral's settings live through the API or as the whole `settings.json` (validated as the Admiral loads it, with backups and an offer to restart the Admiral); the TUI's `tui.json`; a log browser and viewer that follows, filters by level, and opens a mission's log by id; and read-only lists of database and settings backups. File editors, logs, and backups are offered only when the linked Admiral runs on the same machine. See [Managing Harbor and Armada from the app](docs/HARBOR.md#managing-harbor-and-armada-from-the-app).
- Harbor writes its own log to `~/.armada-harbor/logs/harbor.log.<date>`, and Help > Copy Diagnostics copies versions, paths, link state, and recent activity for a bug report.
- About Armada Harbor shows Harbor's version, id, link URL, and paths.
- The CLI's `armada log`, `armada mission show`, and `armada go` find mission and captain logs through the same shared code (`ArmadaLogPaths`) Harbor uses.
- **Look and layout reworked** to match the Armada dashboard (its colors, surfaces, borders, and radius in light and dark, an accented primary button, cards for sections, and a monospace log) and to read in plain language. The main window's header is the connection state (Connected, Connecting, Disconnected, or Error) with the Admiral's address, one accented **Connect**/**Disconnect** button replaces the two buttons, **Running now** lists each job on this machine (a mission or an Ask turn, its runtime, and how long it has run), and the activity log keeps Copy and Clear. Dashboard, Status, and Settings moved to quiet header actions; the Appearance picker moved to Settings > General.
- The **Manage** window above is replaced by two windows that the menu bar, the tray, and the buttons all open: **Armada Harbor - Status** (Overview, and Logs) and **Armada Harbor - Settings** (General, Repositories, and Admiral server, which explains that these are the Admiral's settings, live through the API or its `settings.json` when the Admiral is local). The menus are now Harbor, View (Status, Logs, Open Dashboard), Window (macOS), and Help; the Armada and Logs menus are gone.
- **Logs** now always shows Harbor's own log and the logs of jobs run on this machine, so it is useful with an Admiral on another host (it showed nothing before); the Admiral's logs are added when the Admiral is local. Harbor writes each job's output to `~/.armada-harbor/logs/jobs/` (a mission's runs append to `<missionId>.log`; newest 200 kept). The Admiral now tells the Harbor what each launch is: optional `jobKind`, `missionId`, and `captainId` fields on the `launch` message (additive; protocol still 1.0).
- The TUI tab is removed: Harbor no longer edits `tui.json` (the TUI's own settings are unchanged; see [docs/TUI.md](docs/TUI.md)). The Backups tab is removed; instead General and the Admiral's settings file each have **Restore Previous Version...**, which lists that file's backups with their times and restores the chosen one after confirmation, keeping the current version as a backup.
- Every ID Harbor shows (Harbor, mission, captain, job, tenant, and user IDs, in the main window, Status, Settings, Logs, and About) is in a fixed-width font with a copy button that turns into a green check for about 1.5 seconds after copying.
- Every URL field (the Admiral and dashboard addresses, the MCP URL, the REST address, the link URL in About) has a **Validate** button that tests the URL from this computer: DNS, TCP, TLS for https and wss, then an HTTP GET or a WebSocket upgrade, with each stage's time and a success or failure reason. It never sends credentials, times out after 10 seconds, and can be cancelled. The probe is `Armada.Core.Connectivity.UrlProbe`.
- The Settings tab **Admiral server** is now **Admiral**. The number boxes on that tab (and General's) no longer look cut off at their upper-right and lower-right corners: the spinner's right-hand button filled a square over the box's rounded corners; its fill is now rounded to match.
- **Restart Admiral** requires administrator privileges: Harbor asks the Admiral (`GET /api/v1/whoami`) whether its credential is a global administrator, disables the button with the reason when it is not, says "This operation requires administrator privileges" in the confirmation, and checks again before sending. The Admiral already refused `POST /api/v1/server/restart` to anyone but a global administrator; that is now covered by tests (403 for a tenant administrator and an ordinary user, success for the API key and an administrator's credential, with the restart stubbed through `ArmadaServer.RestartOverride`).
- Tests: the URL probe against scripted loopback servers (success, connection refused, timeout, cancellation, bad URLs, DNS failure, HTTP statuses, non-HTTP answers, an untrusted TLS certificate, and WebSocket upgrades accepted, refused, and asking for credentials, each checked to send no credentials), restart authorization, the up-front admin check, and the IDs carried by log entries.
- **The Activity log reads at a glance.** By default it shows a summary: a request and its result on one line without request IDs, a launch and its start on one line (`Mission msn_mv092791 started in DocConverter (ClaudeCode)`, `Ask turn started (ClaudeCode)`, `exited ok in 36.7s (first output 36.4s)`), short paths (a dock as `DocConverter/msn_mv092791...`, a scratch directory as `scratch`), and routine git and file work collapsed into one line per dock that counts in place (`DocConverter msn_mv092791: prepared dock (14 git commands, 2 file writes)`, then `landed and cleaned up (6 git commands)`). Failures always get their own line with the command and exit code. A non-zero exit the Admiral declares an expected answer (1 from `git grep`, `git show-ref --verify --quiet`, `git merge-base --is-ancestor`, or `git ls-files --error-unmatch`; 128 from `git rev-parse --git-dir` outside a repository) is not a failure. **Show details** in the Activity header shows every entry as before, with request IDs and full paths, and is remembered (`ShowActivityDetails`); Copy copies what is shown, Copy Diagnostics always has the detail, and `harbor.log` always has full detail. Entries carry typed fields set where they are logged (level, category, outcome, request ID, and the vessel, mission, job, and directory they are about), so nothing reads the message to classify it. The `git` link message gains optional `expectedExitCodes`, `kind` (`Routine`, `CheckRun`, `Command`), and `label` fields, carried from new `HostCommandRequest.ExpectedExitCodes`, `Kind`, and `Label` (additive; protocol still 1.0). See [The Activity log](docs/HARBOR.md#managing-harbor-and-armada-from-the-app).
- Tests: the Activity log (a dock's preparation and landing collapsing into runs, a failure breaking out of a run, expected non-zero exits not counted as failures, request and result merging, path shortening, the detail view, heartbeat collapsing, and the bounded line count), the link client classifying declared and undeclared exits, and GitService declaring its probes' expected exit codes.
- Tests: the menu layout (the same windows from the menu bar and tray, shortcuts, per-platform items), log sources (Harbor and job logs always, the Admiral's only when local), job log names, pruning, and contents from a real launch, the live job list, the launch message's job fields, and listing and restoring settings backups. Also: desktop shell commands per platform, local-Admiral detection and the REST URL and API key taken from the link URL and settings file, log layout and mission and captain log resolution, tailing and following a growing or truncated log, level filtering, atomic settings saves with backups, settings validation, and disk usage.

### Fixes
- A CLI permission prompt whose request cannot be shown to anyone who could decide it is now denied at once instead of blocking the captain until the prompt timeout (about 600 s). Before, when posting the Ask card failed (the thread was missing, or SQLite reported "database is locked" after its busy timeout), the error was swallowed and the request stayed Pending with no card. Now a transient database failure is retried once after a short backoff, and then the captain gets "Armada could not show this permission request in the conversation (reason); denied." (mission prompts whose request cannot be stored get the same answer, naming the approvers). The request is recorded as `Denied` with the new decision source `DeliveryFailed` and the reason, a warning is logged, and `cli_permission.resolved` is sent so the inbox and Approvals centers show nothing pending.
- Captains no longer stop to ask about low-stakes choices with a sensible default (for example which framework to run a multi-targeted .NET project with). The built-in `ask.system` prompt gains a "Making decisions" section and `mission.rules` says a mission cannot wait on answers: choose the default, say what was chosen, and ask only when a choice is risky, hard to undo, changes shared state, or the request is genuinely ambiguous. Untouched built-in templates are upgraded on startup; edited templates are left as they are (Prompt Templates > Reset to default picks up the new text).
- SQLite writes can no longer starve each other. One CLI permission insert waited 17 s on a Windows runner (the E2E CliPermissions flake) because Microsoft.Data.Sqlite retries a locked write by sleeping 150 ms and trying again, and most writers (request-history inserts on every REST call, entity creates, updates and deletes, data expiry, restore) wrote without the provider's in-process lock, so they kept winning while the queued insert lost every retry. Every write the process makes to a SQLite database now goes through one first-in, first-out write gate per database file (`SqliteWriteGate`, shared by all drivers and services on that file): a write is granted after the writes that asked before it and never after one that asked later. Request-history inserts are group-committed (one transaction and one turn at the gate per burst), request-history retention deletes run in chunks, and data expiry takes the gate per statement. Provider connections set `busy_timeout` and `synchronous=NORMAL` (the WAL-mode recommendation; commits no longer flush the WAL). Each committed write transaction is checked against the gate, and the test runners refuse any write that bypasses it.

### Persona priorities
- Added ordered captain classes to personas, matching runtime, model, Mux endpoint, and minimum tier without assigning fixed providers to roles.
- Added configurable busy-class policies (fall through or wait for the first class) and explicit exhausted-list behavior (wait or use eligible captains).
- Added relational migration 83 for all four database providers and atomic parent/priority writes. Empty hierarchies preserve legacy routing; explicit dispatch overrides keep precedence.
- Updated REST/MCP contracts, dashboard/mobile/terminal editors, duplication, assignment diagnostics, and localized controls.
- Added matching, availability, eligibility, persistence, API round-trip, and client interaction regression coverage.

### Persona evidence and downstream execution
- Default personas report unavailable tools and unperformed checks. Architect descriptions carry decisions/evidence, verified paths and interfaces, ordered steps, and executable acceptance checks; Product Manager requires measurable criteria and evidence-backed research when needed.
- Worker, Test Engineer, Judge, and Linter report concrete validation and handoff evidence. Test Engineer reports production defects without weakening assertions or editing production code.
- Untouched previous built-ins upgrade idempotently; operator customizations remain intact. Added a preview/apply/rollback replication script and paired prompt/handoff evaluation fixtures and runner.


### Persona editor usability
- Dashboard persona forms use a wider, responsive two-column dialog with Save and Cancel always visible.
- Captain priority cards support drag and drop, arrow buttons, direct position selection, and Alt+Up/Down keyboard reordering. Choose the runtime before adding a priority; model and endpoint fields remain grouped with their class.

## v1.0.1 (2026-10-07)

Focus: a landing-mode fix that was missed in 1.0.0. **Check your landing modes when upgrading**; see [Upgrading from 1.0.0](docs/MERGING.md#upgrading-from-100-landing-modes-fixed-in-101).

### Landing modes
- **Changed, action may be needed:** `LocalMerge` now merges the mission branch into the vessel's working directory **without pushing**. In 1.0.0 it also pushed to the remote, which its name did not say. Nothing is migrated: a vessel, voyage, or global setting left at `LocalMerge` stops pushing after the upgrade. To keep pushing, switch it to `MergeAndPush` (steps for the dashboard, TUI, CLI, and REST are in [docs/MERGING.md](docs/MERGING.md#upgrading-from-100-landing-modes-fixed-in-101)).
- New landing mode `MergeAndPush`: merge into the working directory, then push the working directory's branch to its remote, which is exactly what `LocalMerge` did in 1.0.0. A failed push marks the mission `LandingFailed` and keeps the mission branch for a retry.
- The global landing mode (`ArmadaSettings.LandingMode`, `landingMode` in `settings.json`) defaults to `MergeAndPush` and is used whenever no voyage, vessel, or global mode is set. A 1.0.0 `settings.json` without `landingMode` keeps its behavior: `autoCreatePullRequests: true` loads as `PullRequest`, `autoPush: false` as `LocalMerge`, anything else as `MergeAndPush`.
- Removed options that no longer applied: the `autoPush` and `autoCreatePullRequests` settings (and the `armada config` key `autoCreatePullRequests`, replaced by `landingMode`), `AutoCreatePr` in `GET`/`PUT /api/v1/settings` (replaced by `LandingMode`), the dashboard and TUI "Auto-Create Pull Requests" toggle (replaced by **Default Landing Mode**), the voyage create "Auto-Push", "Auto-Create PRs", and "Auto-Merge PRs" checkboxes (never sent to the server; replaced by a **Landing Mode** select), and `armada go --push`, `--no-push`, `--pr`, `--no-pr`, `--merge`, `--no-merge` (never applied by the server; replaced by `--landing-mode`). A voyage's stored `AutoPush` and `AutoCreatePullRequests` fields are kept in the API but ignored; `AutoMergePullRequests` still applies to the `PullRequest` mode.
- `POST /api/v1/voyages` accepts `LandingMode` for the voyage's missions, stored before any mission is dispatched; `armada go --landing-mode` sends it.
- Dashboard, TUI, setup wizards, vessel import, and the MCP `import_vessels` description offer Merge and Push; Local Merge's label and help say nothing is pushed. The landing preview describes both modes, and the hotfix-into-a-protected-branch warning covers both.
- Tests: every landing path for both modes (merge, push, merge and push failures, no working directory, no diff, voyage and global overrides, the MergeAndPush default, ignored legacy voyage flags), settings load of 1.0.0 files, persistence and JSON of every mode, the landing preview, the settings and voyage create API, the dashboard and TUI forms, and live runs against a real bare origin showing that `LocalMerge` leaves the origin untouched while `MergeAndPush` updates it.

### Dashboard tables
- Every dashboard table uses one shared table component. A **Columns** menu in each table's toolbar shows or hides columns; the choice is remembered per table in the browser, identity columns (Name, ID, or the table's equivalent) are always shown, and **Reset to default** restores the original set. In Events, the raw Mission and Voyage ID columns are hidden by default (Entity ID links to the same record).
- Auto-refresh and refresh moved into the table toolbar row with the record count and pager, instead of a separate line.
- Denser rows: Vessels shows Repository on one truncated line (full URL on hover) with the branch in its own column, and Landing Mode on one line ("Default (global)"); names, statuses, badges, and dates no longer wrap, and stacked two-line cells across the Delivery, Configuration, Activity, and detail tables were split into one-line cells with tooltips or optional columns.

### Fixes
- Agent prompts sent on stdin no longer start with a UTF-8 byte order mark. The stdin encoding emitted one, and because .NET writes it while starting the process, an agent CLI that exited before reading its prompt made the launch throw `Broken pipe` instead of reporting the exit (seen as an intermittent Harbor launch failure on macOS). Regression tests check the exact prompt bytes and an agent that exits without reading a 1 MiB prompt.

---

## v1.0.0 (2026-10-05)

Focus: the first stable release -- security hardening, a frozen and documented API surface, upgrade safety, Ask Armada as the home base, the terminal UI, Harbors, vessel import and fleet operations, and install packages for every platform.

### Ask Armada home base
- **Breaking for custom WebSocket clients:** `/ws` now requires authentication (see the security fix below). The dashboard sends its session token automatically; any other client must pass `?token=<token>` (browsers cannot set headers), and WebSocket commands are global-admin only.
- **Dashboard:** `/ask` is now a two-pane home base: a conversation list (search, pin, unread badges, a live "working" dot, rename, summarize, archive, delete) and the conversation itself, deep-linkable at `/ask/:threadId`. Messages render by kind: Markdown replies with tool-call chips, confirm cards (exact arguments, Approve / Reject, outcome), live work cards that follow every mission (status, captain, pipeline stage, checks, merge queue, landing, failure reason) and update from `ask.work` events, progress updates, summaries, and errors. A "Work in this conversation" strip lists everything the thread started. Typing `/` opens quick actions with inline forms (`/dispatch`, `/fleet-action`, `/status`, `/health`, `/import`). The header has the captain picker, an Auto-approve toggle, and Summarize. The dashboard's socket client sends its token, reconnects with backoff, and refetches the open thread on reconnect.
- Fixed during the end-to-end run: the "not connected to Armada over MCP" banner is no longer shown for Claude Code and ApiEndpoint captains (the server connects them per turn); the captain's reply now reserves its place in the thread when the turn starts, so a confirm card approved while the captain is still writing, and the progress updates that follow, sort after the reply instead of above it.
- **Security fix, WebSocket `/ws`:** upgrades now require authentication (REST headers, the `token` query parameter, or a `Sec-WebSocket-Protocol` entry `armada-token.<base64url(token)>`) and are refused with `401` otherwise. Each socket keeps its identity: entity events (`mission.changed`, `voyage.changed`, `captain.changed`, check runs, objectives, deployments, incidents, runbooks, planning and refinement sessions, generic events) are delivered only to sockets of the entity's tenant (global admins can opt in to every tenant with `{ "Route": "subscribe", "AllTenants": true }`), and `ask.*` events only to the owning user. WebSocket commands now require a global administrator (the command handler is not tenant-scoped; tenant users use REST). The hub exposes `BroadcastToTenant` and `SendToUser`; the proxy relay forwards the browser's token to the deployment's `/ws`. Previously any unauthenticated client could connect, run mutating commands, and receive every tenant's events.
- **Ask Armada threads:** private, persisted conversations under `/api/v1/ask/threads` (enumerate, create, read with tracked work and pending proposals, update, delete, messages with paging, send message (202, background captain turn), cancel, summarize, mark read, quick actions, approve/reject proposals, work snapshots, quick-action catalog). Another user's thread returns 404. Streaming and updates arrive as owner-only `ask.turn`, `ask.chunk`, `ask.thinking`, `ask.tool`, `ask.message`, `ask.proposal`, `ask.work`, and `ask.thread` events.
- **Approvals:** a thread's captain reaches Armada's MCP server with a thread-scoped session token (ApiEndpoint captains via environment, Claude Code via a per-launch strict MCP config with an `X-Token` header). Read-only tools (the `AskToolPolicy` allowlist) run; any other tool becomes a `Pending` proposal with a confirm card unless the thread auto-approves. Approve executes the stored call in-process through the same MCP tool handler as the approving user, posts the result, tracks the created work, and runs a short follow-up turn. Proposals expire after `Ask.ProposalExpiryMinutes`. Quick actions (`/dispatch`, `/fleet-action`, `/status`, `/health`, `/import`) run through the same path as already-approved proposals. Thread-scoped tokens are refused by REST and `/ws`.
- **Live monitoring:** an `AskWorkTracker` follows voyages, missions, fleet action runs, jobs, and import batches started from a thread (change notifications plus a sweep every `Ask.TrackerIntervalSeconds`), pushes work-card snapshots (`ask.work`), and posts `WorkUpdate` milestone messages (started, mission failed, landed, pull request opened, landing failed, finished, failed, cancelled), worded by the thread's captain when it is idle and otherwise deterministic. Unread counts track captain and Armada messages.
- New `Ask` settings: `HistoryTurns` (20), `ProposalExpiryMinutes` (60), `TrackerIntervalSeconds` (5), `NarrateMilestones` (true), `NarrationTimeoutSeconds` (60), `TurnTimeoutMinutes` (15).
- Schema migration v75 on SQLite, PostgreSQL, MySQL, and SQL Server: `ask_threads`, `ask_messages` (unique per-thread sequence), `ask_message_tool_calls`, `ask_action_proposals`, and `ask_tracked_work` (unique per thread and entity), ID prefixes `ath_`, `amg_`, `atc_`, `aap_`, `atw_`. Threads are kept until deleted.
- Claude Code chat turns now surface tool calls (`tool_use` / `tool_result` stream events) as `ask.tool` events. The Postman collection has a new "Ask Threads" folder.

### Ask Armada tool access (ApiEndpoint captains)
- Ask Armada chats backed by an inference endpoint (an `ApiEndpoint` captain, which runs an in-process tool-calling loop instead of a CLI harness) can now use Armada's own MCP tools -- so the assistant can actually create a vessel, dispatch, enumerate, and otherwise act on fleet state instead of describing tools it cannot reach.
- Added a streamable-HTTP MCP client (`Armada.Runtimes/Mcp/McpToolClient`): `initialize` + `Mcp-Session-Id` handshake, `tools/list` discovery, `tools/call` execution, and JSON-or-SSE envelope parsing. The in-process runtime discovers the endpoint's tools and merges them into its tool-calling loop alongside the built-in file/process tools (built-in names win on any collision).
- Per-caller scoping: for each chat turn the server mints a short-lived session token for the asking user and hands the runtime the local `/mcp` URL plus that token, so every tool call authenticates and is scoped to that user exactly as a real per-user MCP client would be. Tool activity surfaces as chat tool cards.
- The default `ask.system` prompt was rewritten to be honest about capability: use only tools actually provided, never claim MCP access it cannot verify, and, when it lacks a tool for a request, say so and point to a MCP-connected captain, the dashboard, or the CLI. Existing installs upgrade the built-in prompt in place without overwriting operator edits.
- Tool activity renders as compact, collapsible cards (status, tool name, runtime, a one-line result preview, and elapsed time) that expand to the formatted arguments and result; the per-turn statistics popover now also reports the tool-call count and total time spent in tools.
- The in-runtime MCP client targets the advertised MCP URL (the same URL captain configs use) so the request's Host header matches the listener's bound hostname. ApiEndpoint diagnostic chatter (`[mcp]`/`[tool]`/`[tool:result]`) no longer leaks into the reply text, the chat window reliably auto-scrolls as tool cards and text stream in, the composer is spaced from the transcript, and a random greeting is shown on the blank Ask Armada screen.

### CLI tool permissions
- New policy for a CLI captain's own tools (shell commands, web fetches, file tools outside the accepted edits), `CliPermissionPolicyEnum`: `Refuse` (tools that need approval are refused; the turn or mission continues without them), `ApproveInArmada` (the CLI's permission prompts become CLI permission requests that an approver allows or denies in Armada), and `Bypass` (the runtime's own permission-bypass flag). Armada's own MCP tools are governed as before (Ask proposals and per-tool authorization).
- Resolution, most specific first (`CliPermissionPolicyResolver`). Ask turns: the thread's `CliPermissionPolicy`; the captain's `CliPermissionPolicy` (a captain-level `Bypass` only when `Ask.CaptainAutoApprove` is on); when `Ask.CaptainAutoApprove` is on, the captain's legacy `autoApprove` runtime option (absent or true is `Bypass`, false is `Refuse`); `Permissions.AskDefaultPolicy`. Missions: a vessel `AutoApprove` of true is `Bypass`; the captain's `CliPermissionPolicy`; the captain's explicit legacy `autoApprove` (true is `Bypass`, false is `Refuse`); `Permissions.MissionDefaultPolicy`. A vessel `AutoApprove` of false turns a mission's `Bypass` into `Refuse`. `ApproveInArmada` falls back to `Refuse` when the runtime has no permission prompt hook (`RuntimeUnsupported`; only Claude Code and ApiEndpoint have one), a Claude Code launch has no scoped MCP token (`NoSessionToken`), or the captain runs on a Harbor (`RemoteHarbor`). Each resolution carries `Requested`, `Effective`, `Source`, `FallbackReason`, and a one-line `Note` that says where to change it.
- Defaults: `Permissions.AskDefaultPolicy` is `ApproveInArmada`, so a shell command in an Ask turn waits for an approver instead of being silently refused (Ask turns can be started by any user of the tenant, so they never bypass by default). `Permissions.MissionDefaultPolicy` is `Bypass`, which is the previous behavior (captains ran with their bypass flag unless `autoApprove` was false): missions run unattended, and a prompting default would hold every mission on approvals. Milestone narrations and conversation summaries never prompt (nobody is waiting for them), so `ApproveInArmada` runs them as `Refuse`.
- Claude Code integration: an `ApproveInArmada` launch adds `--permission-prompt-tool mcp__armada__cli_permission_prompt` to `--permission-mode acceptEdits --allowedTools mcp__armada` and raises `MCP_TOOL_TIMEOUT` to the prompt timeout plus two minutes. The new `cli_permission_prompt` MCP tool (callable only by the captain's own mission- or thread-scoped session) applies rules, records the request, and holds the call until an approver decides, the request expires, or the session ends, then answers `{"behavior":"allow","updatedInput":{...}}` (the original input) or `{"behavior":"deny","message":"..."}`.
- Requests (`CliPermissionRequest`, `cpr_`): tool name, redacted input, a one-line summary (command, URL, or path), a suggested rule, captain, mission, voyage, vessel, or Ask thread, status (`Pending`, `Allowed`, `Denied`, `Expired`, `Cancelled`), decision source (`Approver`, `AllowRule`, `DenyRule`, `Timeout`, `Cancelled`), expiry, and the caller's `CanDecide` and `CanRemember`. Every prompt is recorded, including rule decisions. Pending requests are cancelled when the Ask turn ends or the mission's captain process exits; the periodic Ask tracker sweep resolves requests no call is waiting for (for example after a restart).
- Rules (`CliPermissionRule`, `cpl_`) use Claude Code permission rule syntax: `Bash`, `Bash(git status:*)` (prefix), `Bash(npm run *)` (glob), `Bash(exact command)`, `WebFetch(domain:example.com)`, `WebFetch(domain:*.example.com)`, `Read(...)` and `Edit(...)` with gitignore-style paths (`//abs/path/**`, `~/path`, or relative to the mission dock), `mcp__server`, `mcp__server__*`, and `mcp__server__tool`. Scope `Global` (the tenant; a global admin's rule without a tenant applies to every tenant), `Vessel`, or `Captain`. A matching deny rule denies without asking, otherwise a matching allow rule allows; deny wins. Bash command lines are split at `&&`, `||`, `;`, `|`, `|&`, `&`, and newlines outside quotes: every subcommand must match an allow rule, any subcommand matching a deny rule denies, and a command with substitution or unbalanced quotes is never allowed by a `Bash(...)` rule (it goes to an approver).
- Who may act (`CliPermissionAccess`, shared by REST, MCP, WebSocket, and the inbox): global admins, the tenant's tenant admins, and the owner see a request; global admins and the tenant's tenant admins decide it (`AllowOnce`, `Deny`), and the owner too only when `Permissions.AllowOwnerApproval` is on (default false); `AllowAndRemember` (also stores an allow rule, default scope `Captain`, pattern defaulting to the suggested rule) is for admins only. Captain sessions never decide, MCP decisions need a presented credential (not the unauthenticated loopback identity), and an Ask thread's captain cannot call the decide, rule, or policy tools (refused, never proposed). Rules are created, changed, and deleted by global admins or by tenant admins within their tenant. A captain's policy is set by global admins or tenant admins of its tenant; a thread's policy by the thread owner, and `Bypass` only when the owner is an admin.
- `Permissions.PromptTimeoutSeconds` (default 600, clamped to 10..3600): an undecided request becomes `Expired` and the captain is told no approver decided in time. All `Permissions` settings apply to the next launch.
- Ask transcript: a request raised in a thread posts a `CliPermission` card (tool, command or input, captain, expiry countdown, status; Allow once, Allow and remember, Deny when the viewer may decide, otherwise "Waiting for an admin to decide"), refreshed through `ask.message` when it is decided. Tool calls the CLI refused for lack of permission (Claude Code's typed `permission_denials` on the result event) are stored as `AskMessageToolCall.PermissionDenied` and render as `[x!]` with an explanation of the effective policy, its source, and where to change it. The conversation header has a CLI tools control (Inherit, Refuse, ApproveInArmada, Bypass for admins with a confirmation) and shows the effective policy, its source, and any fallback.
- Mission logs start with an Armada line holding the resolution note (policy, source, fallback, and where to change it), so a refused tool in the log has its explanation above it.
- Per runtime: Claude Code supports all three policies. Codex (`--sandbox workspace-write` versus its approval mode; `full-auto` stays sandboxed on macOS and Linux, only `dangerous` and Windows `full-auto` bypass), Gemini (`auto_edit` versus `yolo`), Cursor (without or with `--force`), OpenCode (without or with `--auto`), and Mux (`--approval-policy deny` versus `--yolo`; an explicit Mux approval policy on the captain wins) support `Refuse` and `Bypass`, and run `ApproveInArmada` as `Refuse`. Harbor launches apply `Refuse` and `Bypass` through the captain's auto-approve option and run `ApproveInArmada` as `Refuse`. ApiEndpoint captains apply the policy in-process to their built-in shell tool `run_process` (and to nothing else: their file read, write, edit, and delete tools are not governed): `Refuse` refuses it, `ApproveInArmada` turns each call into a CLI permission request without needing an MCP token, `Bypass` runs it. Direct captain chat and planning sessions keep their previous behavior.
- Inbox: new kind `cli_permission` (severity Warning) with `InboxItem.CliPermission` (the request) and `InboxItem.ExpiresUtc`; it links to the owner's own Ask thread or to `/cli-permissions?request=<id>`. WebSocket: `cli_permission.requested` and `cli_permission.resolved` (`requestId`, `status`, `request`) go to the request's approvers and owner, each copy with that recipient's `canDecide` and `canRemember`; `ask.tool` gains `permissionDenied`; new commands `list_cli_permission_requests` and `decide_cli_permission_request`.
- REST: `GET /api/v1/cli-permissions/requests`, `GET /api/v1/cli-permissions/requests/{id}`, `POST /api/v1/cli-permissions/requests/{id}/decide` (403 when the caller may not decide, 409 when no longer pending), `GET`/`POST /api/v1/cli-permissions/rules`, `GET`/`PUT`/`DELETE /api/v1/cli-permissions/rules/{id}`, `PUT /api/v1/captains/{id}/cli-permission-policy`, `PUT /api/v1/ask/threads/{id}/cli-permission-policy`, and the `Permissions` object on `GET`/`PUT /api/v1/settings`. New fields: `Captain.CliPermissionPolicy` (accepted on create, kept by captain updates), `AskThread.CliPermissionPolicy` and `AskThread.CliPermission`, `AskMessage.CliPermissionRequest`, `AskMessageToolCall.PermissionDenied`, and `AskThreadDetail.PendingCliPermissions`.
- MCP: `cli_permission_prompt`, `list_cli_permission_requests`, `get_cli_permission_request`, `decide_cli_permission_request`, `list_cli_permission_rules`, `create_cli_permission_rule`, `update_cli_permission_rule`, `delete_cli_permission_rule`, and `set_captain_cli_permission_policy`.
- Dashboard: a CLI Tool Permissions page (`/cli-permissions`: pending and past requests, rules), Settings > CLI Tool Permissions, the captain policy on captain pages, and the permission card and header control in Ask. TUI: CLI permission requests in Approvals (decide, remember with an editable rule) and the permission card in Ask (see below for the rest).
- Schema migration v78 on SQLite, PostgreSQL, MySQL, and SQL Server: `cli_permission_requests` and `cli_permission_rules` tables, `cli_permission_policy` on `captains` and `ask_threads`, and `permission_denied` on `ask_message_tool_calls`.
- Retention: `Retention.CliPermissionRequestRetentionDays` (default 90, 0 never, clamped to 0..3650) deletes allowed, denied, expired, and cancelled requests decided longer ago than that; pending requests are never deleted. Deleting an Ask thread (by the user or by `Retention.AskThreadDeleteAfterDays`) deletes its requests. The dashboard and TUI Data Retention sections show the new field.
- A prompt call the captain cancels (`notifications/cancelled`, which Claude Code sends when a tool call is interrupted) now resolves its request as `Cancelled` at once instead of holding it until the prompt timeout: the MCP adapter hands each tool call's cancellation token to the handler. A connection that drops without a cancel is resolved when the captain process exits or the Ask turn ends (as before), or by the timeout.
- `run_process` (the ApiEndpoint built-in shell tool) rules take Bash specifiers on the command line: `run_process(git status:*)`, `run_process(npm run *)`, or an exact command. A shell command line is split like Bash (every part must be allowed; substitution is never allowed); a call with an `args` vector is one command (the command followed by its arguments, no shell). The suggested rule, and so the default of Allow and remember, names the command (`run_process(git status:*)`, or the exact command when the program is not a plain word) instead of the bare tool, which allowed every shell command. The rule dialogs (TUI) warn when a pattern allows every shell command for its scope (`CliPermissionRuleMatcher.IsUnrestrictedShellRule`).
- TUI: the CLI Tool Permissions hub (`/cli-permissions`, sidebar SYSTEM, `g k`, palette) with Requests (status filter, decide with `a` / `A` / `d` or the header buttons, the inbox's `?request=` link) and Rules (scope filter; create with the dashboard's validation and vessel or captain pickers; edit pattern, action, and description; delete with confirmation; read-only for non-admins). Settings > Server has the CLI Tool Permissions section (read-only for non-global-admins; Bypass only after the strong warning). The captain form and page show the captain's policy (admins only; Bypass after the warning; saved through its own endpoint). The Ask header has a CLI tools line with the effective policy and any fallback (`p` or a click to change it). Ask CLI permission cards have clickable [Allow once], [Allow and remember], and [Deny] buttons; the pending strip above the composer counts permission requests too; `cli_permission.*` events update cards live; new requests toast (with Open), ring, and raise an OS notification unless the conversation is on screen. The mission page shows the policy note from the top of the mission log. A tool call the CLI refused is always `[x!]`, even when its ok flag was not false.
- TUI decisions from wherever the user highlights: `a` / `r` act on the pending decision the highlighted block belongs to (its card, the captain reply of the turn that proposed it, a CLI permission card, or a work card row whose mission waits on a permission request or a review), `A` and `d` allow-and-remember or deny a CLI permission request, a chooser opens when there are several, and on a block with nothing to decide a hint says so (and that Alt+Down jumps to the pending one) instead of the key doing nothing. Every pending card is its own Up/Down stop and, when selected, spells out its keys under its buttons.

### Terminal UI
- Alt+Left and Alt+Right always go Back and Forward: a focused select, tri-state toggle, button row, or action bar no longer treats them as plain arrows (a Vessel select stepped to the previous vessel instead of going back).
- Added `Armada.Client`, a typed .NET client covering every dashboard API function, with typed errors (status, code, request id), paging helpers, and a WebSocket client with typed events and automatic reconnect.
- Added `armada tui`, the Armada terminal UI hosted in Helm, with server profiles and tokens stored in the OS keychain (0600 file fallback): email/tenant/password and API key login, a responsive shell with every dashboard route, a command palette that runs commands and jumps to entity IDs, help overlay, menu bar, notification center with actionable toasts, Dark/Light/High contrast/Auto themes, and the dashboard's languages. See `docs/TUI.md`.
- Added a TUI parity manifest (`src/Armada.Tui/parity.json`) and a test that fails when a dashboard route, tab, API function, WebSocket event, or Server setting has no entry.
- Ask Armada in the TUI: conversation list, conversation header, streaming transcript with confirm cards (approve with `a`, reject with `r`) and live work cards, a composer with `/` quick actions and inline Dispatch and Fleet action forms, the Ask dock (Ctrl+J) on every screen, and "Ask about this" (Alt+A).
- Approvals center (Ctrl+A): Ask proposals, mission reviews, deployment approvals, failed landings, and stalled captains with single-key decisions using the dashboard's calls and confirmations, a header count, and actionable toasts.
- TUI login is prefilled for a localhost Admiral (seeded admin, default password until first sign-in, local API key, settings port) and the Server picker is 50% wider; `e` in the Server picker edits a server's name and URL.
- Fixed: the TUI's auto-created default server follows the local Admiral's port from settings.json, so a profile saved while settings held other values no longer stays on a stale URL; a hand-edited URL is kept.
- Fixed: TUI login Tab order now follows the layout instead of jumping between the field, the buttons, and the pickers.
- The default admin password is flagged, not enforced: the server no longer blocks API calls from a session on the default password, the TUI signs in and shows a header warning, and the dashboard still prompts for a change, which can be skipped (Skip for now, after a confirmation that explains the risk; the default credentials banner stays).
- Fixed: `Armada.Client` serialized raw JSON request values as an object, so quick-action arguments sent from the TUI did not reach the server correctly.
- TUI parity is a release gate: `scripts/tui/generate-parity-manifest.py --check` (new `tui-parity` CI job) and the Tui.Parity suite fail when `parity.json` is out of date, has a `planned` entry, or has a `not-applicable` or `extension` entry without notes.
- Help, Save screen snapshot... writes the screen as plain text to a file for bug reports. `docs/TUI.md` has a Troubleshooting section (connection and ports, MCP host mismatch, login, terminal size, glyphs and ASCII mode, colors, SSH and tmux, credential store, files, reset, performance, bug reports).
- Fixed: Esc in the import wizard's last text field did nothing; pickers cut off their key hints; the Ask header said `[c]` for the captain while typing in the message box, where `c` types the letter (now `[Esc c]`); Alt+Left in the Workspace file tree did not go back.
- Tests: keyboard flows for every Build screen (Tui.KeyboardFlows.Build), end-to-end import and vessel health flows against a live server with stub runtimes (Tui.EndToEnd.Build), and `scripts/tui/terminal-check.sh` for scripted pseudo-terminal, tmux, and Linux console checks.
- Display: the focused pane has a visible border. The sidebar, main screen, and Ask dock each sit in a reserved one-cell border; the pane with keyboard focus draws it in the theme's new focus color with heavy lines (ASCII `+ - |` in ASCII mode, reverse video in High contrast), the others a dim light line, and a focused part of a screen (grid, filter row, tab strip, Ask composer or transcript, workspace tree or editor) lights the stretch of the main border beside it. Nothing moves when focus does; works at 80x24. The README text captures are written as ASCII.
- Tables: the footer spells out the page size keys (`z/Z Page size: 25 (10/25/50/100/250)  < > Page  c Columns`); `Z` opens a picker to choose a page size directly; `z` still cycles. Sizes are remembered per table.
- Fixed: with a hub's tab strip focused, Left/Right switched tabs only once (the rebuilt hub moved focus into the new tab's content); focus now stays on the tab strip.
- Login shows the ASCII Armada logo on terminals with at least 32 rows.
- Fixed: `Armada.Client` dispatch and create-mission calls lost the server's warning and the mission id when no captain could take the mission; five client calls used routes the server does not have (merge queue process-all and cancel, captain recall, voyage status, event detail); voyage get and unquarantine misread the server's replies.
- Added: `GET /api/v1/events/{id}`; the dashboard and TUI event detail pages now load. Fixed: vessel landing preview with a branch name containing `/`.
- Tests: the client is checked against the REST route surface and exercised live; end-to-end TUI flows (Ask dispatch through approval and landing, approvals, notifications, fleet action run, settings save) run through a scripted stub captain; one keyboard-flow test per built list screen.
- Display: Icons setting (Auto, Unicode, ASCII); ASCII mode writes only ASCII and is picked automatically on non-UTF-8 terminals. High contrast is readable without color and is chosen automatically under `NO_COLOR`; no state is shown by color alone. Works at 80x24 with a clear "terminal too small" screen; tables give titles room and shorten or hide ID columns first.
- Performance: an idle TUI uses about 1 percent of a core (was up to 10); long Ask conversations stay responsive while a reply streams (51 ms to 4 ms per chunk at 5,000 messages).
- Build: Vessels with branches, build context and bulk fleet actions; the import wizard with background discovery, fleet recommendations and history; Vessel Health with server filters and the health inspector; the vessel page and onboarding; Fleets; the Workspace (file tree, editor, terminal, diff, context, search); Captains with Mux settings, the tools viewer and readable logs; and Docks. Every dashboard route now opens a real TUI screen.
- Fixed: `Armada.Client` treated a 409 from vessel health evaluation (already running) as an error; TUI go-to sequences such as `g s` did not work from a list screen.
- Operations: Home, Needs You, Planning (live streaming transcript, dispatch from a session), Dispatch (pre-fill from Planning, Backlog, Incident, Workspace), Backlog and Backlog item (GitHub import, refinement sessions), Fleet Actions (runs, live run detail, target drawer), Missions and Mission detail (diff, log, review, transition, landing preview, PR panel), Voyages, Voyage detail, Create Voyage, Merge Queue and entry detail, and Jobs.
- Delivery (Deployments, Environments, Releases, Incidents, Checks, Runbooks) and Configuration (Workflow Profiles, Project Profiles, Skills, Playbooks, Endpoints, Harbors, Memory, Personas, Pipelines, Prompts) with list, detail, and form screens.
- Activity (All Activity with saved views and JSON/CSV/Markdown export, API Requests with replay, Events, Signals, Token Usage), API Explorer, Settings for every Server section (backup and restore to files, restart, stop, factory reset, rebuild with live log and rollback), Diagnostics, Tenants, Users, Credentials, and the setup wizard.
- Shared list and detail screens: filters, sorting, paging, bulk actions, typed confirmations, View JSON, `$EDITOR` for long text, live WebSocket updates. Alt+Left/Right history works while a list has focus; the key after a programmatically closed dialog is no longer lost.
- Client: `GetVoyageDetailAsync` and the Data Retention settings group.
- TUI telemetry, off by default: a `Telemetry` section in `tui.json` (the server's fields; defaults `armada-tui`, no scrape endpoint) exports the TUI's `armada_tui_*` metrics (sessions, screen views by route pattern, commands by id/source/outcome, approval decisions and latency, Ask messages), `armada.tui.command` spans, and TUIKit's meter and activity source through the Admiral's telemetry host. See `docs/TUI.md`.
- Verified `armada tui` ships in every channel that ships Helm: the `Armada.Helm` .NET tool (also used by the install scripts) and the Linux `.deb`/`.rpm` CLI packages carry `Armada.Tui`, `TUIKit`, and `Armada.Client`. The macOS `.pkg`, Windows `.msi`, Harbor installers, and Docker image do not include the CLI.

### Harbors (host runners)
- Added the `Harbor` entity (`hbr_`): a registered host-side runner with advertised capabilities, connection status, capacity, and handshake-reported platform/architecture/protocol metadata. Persisted across SQLite, PostgreSQL, MySQL, and SQL Server (schema migration 62 adds the `harbors` and `harbor_capabilities` tables; schema migration 63 adds the `harbor_id`, `assigned_harbor_id`, `preferred_harbor_id`, and `required_capabilities` routing/affinity columns to docks, missions, and vessels).
- Harbor management REST API under `/api/v1/harbors`: list (plain array), register, read, update (`name`, `maxConcurrentJobs`, `enabled` only), delete, and enable/disable. Runtime state reported by the link is preserved server-side and is not operator-editable.
- Harbor management MCP tools: `get_harbor`, `create_harbor`, `update_harbor`, `delete_harbor`, and `set_harbor_enabled`, plus a new `harbors` entityType on the `enumerate` tool.
- Multi-Harbor router (`HarborRouter`) with dock affinity: the routing decision is made once when a dock is provisioned and pinned afterward, so a mission's later host operations stay on the Harbor that owns its dock. Selection precedence is affinity, then an eligible preferred Harbor (`vessel.preferredHarborId`), then capability (`vessel.requiredCapabilities` and the requested runtime), then least load under `maxConcurrentJobs`.
- Documented the Harbor link wire protocol in `docs/HARBOR_PROTOCOL.md`: an authenticated, client-to-server WebSocket the Harbor dials out to the Admiral, versioned by `HarborProtocol.Version` (1.0), carrying polymorphic `HarborMessage` frames for launch/stdin/kill/git and handshake/started/output/exited/gitResult/heartbeat/error.
- Added the `Armada.Harbor` host-runner app (Avalonia), configured from `~/.armada-harbor/settings.json` (PascalCase keys: `ServerLinkUrl`, `DashboardUrl`, `HarborId`, `Name`, `Capabilities`, `MaxConcurrentJobs`, `HeartbeatIntervalMs`, `AccessKey`/`Secret`, `Appearance`).
- New guide `docs/HARBOR.md` covering Local vs Split mode, the link, installing and running the app, the management surfaces, and dock-affinity routing.
- The Admiral serves the Harbor link on its REST port (`Harbor.LinkPath`, default `/v1.0/harbor/connect`, `HarborLinkEndpoint`), authenticates the upgrade with an Armada credential (unless both ends are on localhost), and delegates captain processes, git, and worktrees to the routed Harbor. Split mode is experimental in 1.0 (see API freeze).
- Harbor on macOS is a menu bar app: the `.app` sets `LSUIElement` and `LSMultipleInstancesProhibited`, a login-item start (`--minimized`) shows only the menu bar icon, and the Dock icon and app menu appear only while the window is open. The runtime Dock icon is applied only outside a bundle (`dotnet run`).
- Armada Harbor: values (Harbor, Server, MCP URL), the Activity Log, and the subtitle now use a secondary grey that adapts to the color scheme, with labels kept in the primary text color. A new Appearance picker (System, Light, Dark) in the window switches the scheme and is saved as `Appearance` in Harbor's `settings.json`; System follows the operating system as before. The window is 15% wider by default (713 px), the subtitle reads "Host runner for captains, git, and worktrees", a separator line now divides the Harbor/Server/MCP URL details from the connection status, and "Open Dashboard" is now "Dashboard".
- Armada Harbor shows the Armada icon in the macOS Dock when it runs outside an `.app` bundle (`dotnet run` or the bare executable): Avalonia does not apply the window icon to the Dock, so Harbor sets `NSApplication.applicationIconImage` at startup from a macOS-style asset (`Assets/logo-macos.png`: 1024px canvas, rounded tile on the standard icon grid). The packaged `.app` uses its bundle icon.

### Self-rebuild ("Rebuild Armada")
- Added a dashboard **Rebuild Armada** button (Server page) that rebuilds the Admiral from its own source and cuts over to the new build with near-zero downtime -- so changes landed by captains can be picked up without leaving the dashboard. Designed for the native single-box deployment where Armada's source is itself a vessel.
- A/B slot layout: each rebuild publishes into a fresh versioned slot (`~/.armada/bin/slots/<yyyy-MM-dd_HHmmss_sha>/`) from a detached `git worktree` at an operator-chosen ref while the running server keeps serving, then flips a `current` pointer file and hands over via the existing detached-child restart baton. Publishing to a new slot sidesteps the Windows file lock on the running executable, so the build runs with no downtime and only a successful publish triggers a cutover -- a failed build never disturbs the running server.
- The database is backed up before every cutover. Operator **rollback** reverts to the previous slot; when the rebuild migrated the schema it first restores the pre-rebuild backup (discarding data written since cutover), otherwise it relaunches the previous slot with no restore.
- REST API: `POST /api/v1/server/rebuild`, `GET /api/v1/server/rebuild/status` (live build log), and `POST /api/v1/server/rollback`. New settings: `SelfVesselId` (which vessel holds Armada's source), `RebuildSlotRetentionCount`, and `RebuildSupervisorHarborId`.
- Optional Harbor-supervised cutover: when `RebuildSupervisorHarborId` names a connected on-box Harbor, the Admiral arms it with a one-shot `deferredLaunch` instruction before exiting; the Harbor launches the new slot, health-checks it, and rolls back to the previous slot if it does not come up. Otherwise the in-process baton is used (no automatic rollback). Two new Harbor protocol messages (`deferredLaunch`/`deferredLaunchAck`) documented in `docs/HARBOR_PROTOCOL.md`.
- Dashboard: a build-ref branch picker (from the source vessel's branches) plus a free-text tag/commit box, a live build-log viewer, a Roll Back action, and a Rebuild settings card to designate the self vessel and slot retention.
- Local-clone self vessels are buildable: `add_vessel` records a vessel's `WorkingDirectory` when its `repoUrl` is a local clone (a `file://` URL or an existing local git path), so a vessel pointing at an on-disk checkout can be designated `SelfVesselId` and built from its working tree. The Server page's branch picker also resolves branches from `WorkingDirectory`, so it now populates for such vessels instead of showing only a confirm dialog.
- Cross-platform cutover fix: the replacement-process launcher now uses `UseShellExecute=false` on every platform (Windows, Linux, macOS). It previously used shell-execute on Windows, which is incompatible with passing the predecessor-PID handoff environment variable and made the in-process cutover fail with "the replacement process could not be launched"; a `UseShellExecute=false` child still outlives the parent on all three platforms.
- Pre-rebuild database backups are pruned after each rebuild to the newest `RebuildSlotRetentionCount` (the most recent remains as the rollback safety net) so they no longer accumulate without bound.
- On Windows the dashboard build step during a rebuild runs through `cmd.exe` so `npm` resolves from PATH the same way an interactive shell does.
- Full design, task tracking, and safety rails documented in `docs/SERVER_REBUILD.md`. Self-rebuild is experimental in 1.0: it targets the native single-box deployment and is unit-tested (slot management and the deferred-launch protocol); the Harbor-supervised cutover path has not been verified end to end.

### Agent memory (Recorder persona)
- Added durable agent memory: the new built-in **Recorder** persona reviews a voyage's conversation, classifies what is worth keeping into **episodic** / **semantic** / **procedural** memory (working memory is never stored), reconciles it against what already exists, and persists it to three targets -- the vessel model context, a native Armada memory store, and any external memory MCP tools/skills it discovers at runtime.
- New `Memory` entity (`mem_`) with type, topic, a stable idempotency `key`, one-line `summary`, content, `salience` (used to order recall), monotonic `version`, provenance (source kind + voyage/mission/vessel ids + detail), a vessel association, and tags. Tenant/user ownership scope like other configuration entities. Persisted across SQLite, PostgreSQL, MySQL, and SQL Server (schema migration 70 adds the `memories` and `memory_tags` tables).
- Memory REST API under `/api/v1/memories`: list/search (filter by `type`, `topic`, `vesselId`, `search`; paged; ordered by salience then recency), create/upsert, read, update, and delete.
- Memory MCP tools: `search_memory`, `get_memory`, `create_memory` (idempotent upsert by `key`), `update_memory`, and `delete_memory`, plus a new `memories` entityType on the `enumerate` tool. All are scoped to the authenticated caller.
- Pipelines: the Recorder is appended as a final **non-gating** stage of the built-in `FullPipeline` (existing installs upgrade in place), and a new built-in `Recorded` pipeline (Worker -> Recorder) is seeded.
- Every other built-in persona template (Worker, Architect, Product Manager, Usability Engineer, Test Engineer, Judge) now carries a "Recall Existing Memory" note telling the agent to read the vessel model context and use `search_memory` before acting. Existing deployments pick this up on the next startup via an idempotent template upgrade that never overwrites operator edits.
- Dashboard: a Memory tab under the Configuration hub (list/filter/view/delete memories), and the Pipelines table now renders the Built-in and Active columns as compact checkmark icons.
- The `persona.recorder` prompt (and all persona prompts) remain editable under Configuration > Prompts. Design informed by the Isis agent-memory platform: a stable upsert key to fight duplicate sprawl, salience actually used in recall ordering, and a summary recall hook.

### Linter persona
- Added a built-in **Linter** persona that evaluates a mission's changed **code and documentation** for style and correctness -- code style (naming, formatting, import ordering, adherence to the project's style guide and idioms), code correctness (typos, obvious defects, unhandled edge paths, mismatched signatures), documentation style (Markdown formatting, headings, spelling/grammar, code-fence tags), and documentation correctness (broken/stale links, examples or commands that no longer match the code). It fixes clear, safe, in-scope violations and reports the rest, staying strictly within the files the mission changed.
- New editable prompt template `persona.linter` (Configuration > Prompts). Like every other working persona it also carries the "Recall Existing Memory" note and reports through `## Code Style`, `## Code Correctness`, `## Documentation`, `## Fixes Applied`, and `## Residual Issues` sections, ending with a standalone `[ARMADA:RESULT] COMPLETE` line.
- Injected into the built-in **FullPipeline** as a gating stage after Test Engineer and before Judge: Product Manager -> Architect -> Worker -> Usability Engineer -> Test Engineer -> **Linter** -> Judge -> Recorder. Existing installs pick up the new stage on the next startup via the in-place FullPipeline upgrade, and the new persona + prompt template are seeded idempotently.

### Vessel import, fleet actions, and vessel health
- Added Vessel Import: discover git repositories under directories or roots on the Admiral host and onboard them as vessels in bulk (`GET /api/v1/vessels/import/browse`, `POST /api/v1/vessels/import/discover`, `POST /api/v1/vessels/import`, import history under `/api/v1/vessels/import/batches`), plus MCP `discover_vessels`/`import_vessels`, the `vessel_import_batch` enumerate type, `armada vessel import`, and `Import` settings (AllowedRoots, MaxDepth, ExcludedDirectoryNames, InlineBatchLimit). Imported vessels set `WorkingDirectory` and never `LocalPath`; worktrees and Armada-managed directories are reported but not preselected; large imports run as background jobs. Vessel creation from REST and MCP now goes through a shared `VesselService` (MCP `add_vessel` now rejects a missing `repoUrl`).
- Added Fleet Actions: apply a shell command (Command) or an AI prompt (Mission, one voyage per vessel) across many vessels as a persisted, cancellable, concurrency-limited run with per-vessel results; five seeded built-ins; template variables including `{{health.summary}}`; REST under `/api/v1/fleet-actions` and `/api/v1/fleet-action-runs`; MCP tools `create_fleet_action`, `update_fleet_action`, `delete_fleet_action`, `run_fleet_action`, `fleet_action_run_status`, `cancel_fleet_action_run`; enumerate types `fleet_action`, `fleet_action_run`, `fleet_action_run_target`; `armada action list|run|status|cancel`; `FleetActions` settings. See `docs/FLEET_ACTIONS.md`.
- Added Vessel Health: scheduled and on-demand grading of every vessel across ten criteria (git divergence, working tree, branches, commit recency, NuGet/npm outdated and vulnerable dependencies, test infrastructure, CI, Armada readiness, mission outcomes), with manual overrides applied everywhere and failed tool runs reported as Unknown, never Pass. REST under `/api/v1/vessel-health` and `/api/v1/vessels/{id}/health`; MCP `vessel_health`, `evaluate_vessel_health`, `set_vessel_health_override`; the `vessel_health` enumerate type; `armada health`; `RepositoryHealth` settings; `armada.health.*` metrics and spans. See `docs/VESSEL_HEALTH.md`.
- Schema migrations v71 (vessel import batches and items), v72 (fleet actions, runs, targets), and v73 (vessel health, findings, dependencies, overrides) on SQLite, PostgreSQL, MySQL, and SQL Server. Deleting a vessel cascades to its health rows; import items and run targets keep their history.
- `IGitService` gains divergence, working-tree, and branch-detail methods used by the health criteria. The Postman collection has new Vessel Import, Fleet Actions, and Vessel Health folders.
- Discovery can run in the background: `POST /api/v1/vessels/import/discover` with `RunInBackground: true` validates the request, returns `202` with a `VesselDiscovery` job and a batch in the new `Discovering` status, and moves the batch to `Discovered` (or `Failed` with `ErrorMessage`) when the scan ends. The synchronous path is unchanged; MCP `discover_vessels` gains `runInBackground`.
- Imports can ask a captain to recommend fleets (`Categorization: { Enabled, CaptainId, Prompt, ApplyAutomatically }` on `POST /api/v1/vessels/import`, MCP `import_vessels` `categorize`/`captainId`/`prompt`/`applyFleetsAutomatically`, Helm `armada vessel import --categorize --captain <id> [--prompt-file <path>] [--apply]`). After the vessels exist, a `FleetCategorization` job reserves the idle captain (new `Analyzing` captain state), writes a `REPOSITORIES.md` manifest (paths, remotes, branches, detected languages and manifests, README excerpts) into a scratch directory under the data directory, runs the captain once on the Admiral host with the editable `import.fleet_categorization` prompt plus an Admiral-owned output contract, and validates `fleet-recommendations.json` into structured recommendations (unknown vessel IDs dropped with a warning, unassigned vessels collected in `Uncategorized`). Runs are capped by the new `Import.CategorizationTimeoutMinutes` setting (default 20) and stop on job cancellation.
- New endpoints `GET /api/v1/vessels/import/categorization/default-prompt`, `POST /api/v1/vessels/import/batches/{id}/categorize` (run or retry), and `POST /api/v1/vessels/import/batches/{id}/fleet-recommendations/apply` (create or reuse fleets by name, assign vessels), plus MCP `categorize_vessel_import` and `apply_fleet_recommendations`. `GET /api/v1/vessels/import/batches/{id}` now returns the categorization state, recommendations, and rebuilt discovery hints. Job kinds `VesselDiscovery`, `VesselImport`, and `FleetCategorization` were added (background imports now use `VesselImport` instead of `Generic`).
- Dashboard: discovery and import run in the background from the import wizard, which says so and shows live progress; the Review step adds "Recommend fleets with a captain" with a captain picker (idle captains only), the editable prompt with "Reset to default", and "Apply recommendations automatically"; results show the recommended fleets as editable cards (rename, move repositories, add or remove fleets, apply with confirmation) with the captain's rationale, and a failed run offers "Retry categorization". The header shows a background-activity indicator with a count and a list of running jobs (5-second polling while busy, 30-second otherwise) and toasts when fleet categorization finishes or fails. Batches resume from the import history or `/vessels/import?batch=<id>`.
- Schema migration v74 on SQLite, PostgreSQL, MySQL, and SQL Server: discovery and categorization columns on `vessel_import_batches`, a `selected` flag on `vessel_import_items`, and the `vessel_import_fleet_recommendations` and `vessel_import_fleet_recommendation_vessels` tables (ID prefix `vfr_`). At startup, discovery and categorization interrupted by a restart are marked failed and `Analyzing` captains return to `Idle`.

### Security
- **Breaking:** every REST route and MCP tool declares an explicit authorization requirement in a central registry, checked before the handler runs; undeclared routes and tools fail closed, and a test fails when one is missing. 19 enumerate routes now need only authentication; check-run writes and Harbor probes need a tenant admin.
- **Breaking:** MCP is authenticated by default; unauthenticated calls are accepted only on a localhost-bound listener from localhost (`Mcp.AllowUnauthenticatedLoopback`, default true); `backup`, `restore`, and `stop_server` require an admin credential.
- **Breaking:** `POST /api/v1/server/stop`, `restart`, `rebuild`, and `rollback` always require an admin (`RequireAuthForShutdown` is deprecated and ignored). Previously they needed no login by default, and rebuild could run a build from a caller-chosen path.
- The dashboard prompts for a new password at the first sign-in as `admin@armada` with the default password (`PUT /api/v1/account/password`; Skip for now keeps it after a risk confirmation), and changing it disables the `default` bearer token; administrators see a warning while defaults are in use; the Admiral refuses non-localhost hostnames with default credentials unless `AllowDefaultCredentialsOnNetwork` is set; new `ARMADA_INITIAL_ADMIN_PASSWORD` for headless and Docker installs.
- `AllowSelfRegistration` now defaults to false; the system API-key identity can no longer log in with a password; tenant admins can no longer modify or mint credentials for global admins; Harbor links must present a valid credential unless both ends are on localhost.
- New per-captain `autoApprove` switch runs CLI captains without their auto-approve flags; `audit.command` events are recorded for workspace exec, fleet action commands, check runs, Harbor probes, and merge-queue tests (only global admins can delete audit events).
- Bearer tokens are shown once at creation and masked on reads; remote-tunnel secrets are masked in settings; request history redacts secret-bearing keys, secret-shaped values, and query strings; deleting a vessel only removes directories inside the managed repos and docks directories.
- Containers run as non-root on pinned base images (the dashboard container listens on 8080); new `security.yml` workflow scans NuGet and npm dependencies; new `docs/SECURITY_REVIEW.md` and `SECURITY.md`.
- Removed: the keyword `POST /api/v1/ask` responder and the `armada ask` CLI command (use Ask Armada threads).
- Fixed: the MCP listener now binds when the hostname is `0.0.0.0`.
- **Security (tenant isolation):** MCP `enumerate` no longer returns other tenants' records. The mission summary path (the default) and `model_endpoints`, `harbors`, `releases`, `check_runs`, `personas`, `prompt_templates`, `pipelines`, `playbooks`, `jobs`, `workflow_profiles`, `project_profiles` and `skills` now use the caller scope of their REST lists. The tenant- and user-scoped enumerations of missions, voyages, captains, vessels, docks, signals and merge entries apply the status / fleet / vessel / captain / voyage / mission / signal filters on all four database providers (REST and MCP filters were ignored for non-global-admin callers).
- Mission-scoped MCP tokens (`Mcp.MissionScopedTokens`, default true): every mission launch mints a token bound to the mission, its owner and its captain (MCP only; refused on REST, `/ws` and the Harbor link; stops working once the mission leaves Assigned / InProgress) and binds the captain's Armada MCP connection to it, so mission captains act as the mission's owner instead of the unauthenticated loopback identity. Claude Code, Codex, OpenCode and Mux are bound per invocation (Claude Code missions now launch with `--strict-mcp-config --setting-sources project,local`), every CLI through the isolation plan with `IsolateCaptainLaunch`, API-endpoint captains through `ARMADA_MCP_URL` / `ARMADA_MCP_TOKEN`; Harbor launches ship the token (`HarborLaunchRequest.McpSessionToken`) and the Harbor binds it. A mission-scoped caller may update the context of its own mission's vessel.
- New tenants no longer get `admin@armada` / `password`: `POST /api/v1/tenants` takes an optional `AdminPassword` or generates a random one returned once (`TenantCreateResult.AdminEmail` / `AdminPassword`). A user changing their own password through `PUT /api/v1/users/{id}` must send `CurrentPassword` (400 missing, 403 wrong).
- Dashboard and TUI follow the new contracts: editing your own user with a new password asks for and sends `CurrentPassword` (a 403 reads "Current password is incorrect."; other users' edits are unchanged); tenant creation takes an optional admin password (at least 8 characters) and shows a server-generated one once in a copyable dialog without storing it; the fleet categorization error codes (`CategorizationCaptainRequired`, `CategorizationCaptainNotFound`) have labels and translations. Armada.Client: `CreateTenantAsync` returns `TenantCreateResult` (pass the new `TenantCreateRequest` to supply `AdminPassword`), `UserUpsertRequest.CurrentPassword`, and typed WebSocket readers `MissionStatusChangedEvent` (`mission.status_changed` `status` / `previousStatus`) and `CommandErrorMessage` (`command.error` `code`); docs/WEBSOCKET_API.md documents both.
- Armada.Proxy persists login lockouts (`proxy-lockouts.json` in its data directory) across restarts; the Admiral logs a security warning when `RemoteControl.AllowInvalidCertificates` (still default false) turns off tunnel TLS validation.
- Typed errors instead of message text: MCP authorization refusals return `McpToolError` `Forbidden`; `POST /api/v1/restore` with a file that is not an Armada backup is 400 (`BackupValidationException`, was 500); WebSocket `command.error` replies carry a `code` (`WebSocketCommandErrorCodeEnum`, additive); `mission.status_changed` events carry `Status` / `PreviousStatus` in `Payload` (WebSocket `status` / `previousStatus`); vessel import codes `CategorizationCaptainRequired` / `CategorizationCaptainNotFound` (`VesselImportCategorizationCodes`); fleet action `Data: {Code: UnknownTemplateVariable, VariableName}`; captain model validation `Data: {Reason, Message}` (MCP `Code` = reason); new exceptions `ListenerBindException` (MCP bind), `GitDirtyCheckoutException`, `CaptainNotIdleException`, `DockProvisioningException`; `RemoteTunnelStatus.LastErrorCode`.
- MCP tools that read or act on an entity by id are scoped to the caller's tenant and user like REST and answer not-found for other tenants' ids; ids referenced on create and update are checked the same way; `stop_all`, token usage, papercuts, the prompt template list, the model endpoint health sweep, and batch merge purge are scoped. `McpToolClient` now reads every page of `tools/list`.
- **Upgrade note:** passwords are stored as salted PBKDF2-SHA256 (600,000 iterations) and older hashes are upgraded automatically; an upgraded database cannot be used for password login by an older Admiral.
- Login rate limiting (`loginRateLimit` settings; 429 with `Retry-After`); the API key is compared in constant time.
- Ask thread turns run captains without auto-approve unless `Ask.CaptainAutoApprove` (default false) is on; Claude Code still allows Armada's own MCP tools in that mode. An Ask thread token always wins over other credentials, and a request pairing it with a different identity is refused.
- Vessels have an `AutoApprove` override (REST, MCP `autoApprove` / `clearAutoApprove`, dashboard) that wins over the captain setting for that vessel's missions; Harbor launches apply the resolved setting; Harbor ids stay bound to the identity that registered them.
- **Breaking for proxy deployments:** Armada.Proxy refuses to start with a blank or default password unless `AllowDefaultPassword` is set (the proxy compose file requires `ARMADA_PROXY_PASSWORD`); the instance list requires a session; logins are rate limited; forwarded headers are opt-in (`TrustForwardedHeaders`); new `SecureCookie` setting.

### API freeze
- New `docs/API_SURFACE_1.0.md` and `docs/api-surface-1.0.json`: the frozen 1.0 surface (REST, MCP, WebSocket, CLI, settings), regenerated by `scripts/common/generate-api-surface.sh`; new `E2E.ApiContract` test fails on removed or incompatible changes and allows additions; new `docs/COMPATIBILITY.md` (compatibility promise, deprecation policy, experimental surfaces).
- Harbor split mode and self-rebuild are marked experimental (`[Experimental]` prefix and tag in OpenAPI and MCP descriptions) and excluded from the 1.0 promise.
- **Breaking:** REST errors always use `ApiErrorResponse` with an `Error` code matching the HTTP status (401 `NotAuthorized`, 403 `Forbidden`, 409 `Conflict`); several validation errors that returned 200 now return 400 or 404; cross-tenant access to users, prompt templates, memories, model endpoints, and harbors returns 404 instead of 403; WebSocket commands not in the declared surface are rejected with `Unknown action`.
- Ask work linking no longer lists `create_voyage` or `retry_mission` (no such MCP tools); `armada help` lists `health`, `action`, and `tui`.

### Structured MCP tool errors
- Every MCP tool error now carries a machine-readable `ErrorCode` (`NotFound`, `InvalidArgument`, `Conflict`, `Forbidden`, `Unavailable`, `Failed`) next to the English `Error`; existing `Code` and `StatusCode` fields are kept. Exceptions map to codes by type, never by message.
- `Mcp.ToolCallsPerSecond` setting (default 100, 0 disables) for the per-client MCP tool call limit.
- `McpToolClient.CallToolResultAsync` returns the deserialized tool result with its `isError` flag.
- Tests: the MCP tenant isolation suite decides from `ErrorCode`, `isError`, and typed counts instead of matching reply text, no longer converts exceptions into sentinel strings, and lifts the rate limit instead of retrying on the words "rate limit". The API surface generator documents data-directory defaults as `~/.armada` wherever it runs.

### Upgrades and data safety
- Startup backs up a SQLite database before applying migrations (`{DataDirectory}/backups/pre-migration-*`, newest 5 kept); server providers log the dump command and can be configured to refuse to migrate until a backup is confirmed (`Database.RequireBackupConfirmationForMigrations`).
- New Data Retention settings: Ask threads archive after 90 idle days (deletion optional), finished jobs delete after 30 days, finished import batches after 90 days; editable on the Server settings page.
- Backup and restore now use the configured data directory and settings file, and restore uses SQLite's online backup API instead of overwriting the open database; built-in backup/restore return 400 on server providers.
- Every migration is now safe to re-run on all four providers (fixed: SQLite v15 table rebuild, PostgreSQL column and foreign-key additions, SQL Server initial schema).
- Upgrading no longer appends the memory-recall section to persona templates operators edited.
- On PostgreSQL, MySQL, and SQL Server, data expiry no longer breaks the hourly cleanup, so request-history and fleet-action pruning run again on those providers.
- New `docs/UPGRADING.md` and an upgrade test (`scripts/common/run-upgrade-test.sh`) that upgrades a seeded v0.9.0 database on all four providers.

### Usability, accessibility, and dashboard
- Vessel history: View History (Vessels row menu and vessel page in the dashboard; `H` in the TUI; `armada vessel history <vessel>` in the CLI) shows a GitHub-style commit heatmap for a branch and an endlessly scrolling commit timeline grouped by day, with each commit's message, author, local timestamps, lines added and removed, and changed files. Click a heatmap day or pick a date to jump there, page back a year at a time to the first commit, and switch branches. The CLI adds `--heatmap`, `--before`, `--all`, and `--json`. New routes `GET /api/v1/vessels/{id}/history/activity` (per-day counts in the caller's UTC offset) and `GET /api/v1/vessels/{id}/history/commits` (cursor-paged, stable while new commits land); both read the same repository as the branches route and report repository problems in `Error`.
- Dispatch from a vessel: the Vessels row menu and the vessel page have Dispatch (the TUI binds `d` on both), which opens Dispatch with that vessel pre-selected.
- Ask Armada approval gating now covers Codex, Gemini, Cursor, Mux, and OpenCode captains as well as Claude Code and API endpoints, without changing where each CLI keeps its login; `GET /api/v1/captains/{id}/tools` reports `askApprovalGated`, and the dashboard shows a persistent note for any captain whose actions are not gated.
- Fixed: Codex captains failed to start with codex 0.159+ (which removed `--full-auto`); Armada now passes `--sandbox workspace-write`, plus `--skip-git-repo-check` for chat and planning turns.
- **Behavior change:** a vessel with Landing Mode None or Merge Queue no longer merges finished work into its working directory; None stops at WorkProduced and Merge Queue enqueues (both were ignored for vessels with a working directory), and merge-queue conflicts and test failures mark the mission LandingFailed.
- Accessibility: every dashboard modal is a labelled dialog that traps focus, closes on Escape, and returns focus (the shared confirm dialog is an alert dialog); row action menus work from the keyboard; skip link and visible focus ring; about 250 unlabelled controls now have names; theme colors meet WCAG AA contrast in light and dark (light-theme accent, status colors, and filled buttons are darker). axe reports no critical or serious issues on any page or modal in either theme.
- Fixed: on phones and tablets the menu button was pushed off screen and the sidebar could not be opened; Vessel Health fits all columns at 1280 px; pipeline stage rows and the workspace toolbar wrap on phones.
- The eight non-English locales are labelled "beta" in the login and top-bar language pickers.
- Setup wizard: the highlighted sidebar no longer covers the wizard or takes its clicks; it defaults to Claude Code, explains each Landing Mode, accepts a local repository path, and refreshes the dispatched mission's status. GETTING_STARTED documents the path to a first landed mission (about 18 seconds after sign-in in testing).
- Fleet Actions moved from DELIVERY to OPERATIONS in the sidebar, right after Dispatch (it dispatches commands and missions across vessels); run detail pages highlight OPERATIONS.
- At 768 px and narrower, every page was squeezed into a 220 px column because the shell's inline desktop grid overrode the mobile rule; the mobile layout now applies.
- Deployment approvals read "Deploy to <environment>: <title>" on every surface (dashboard confirm dialogs, Needs You, notifications, the TUI Approvals center, Inbox, and deployment confirms, and the MCP inbox), with fallbacks when either part is missing and translations in every locale. Inbox deployment items gain `EnvironmentName` and `DeploymentTitle`.

### Captain prompts
- **Commit messages:** the instruction that every commit message must have a summary line plus a per-file description of what changed and why is now sent with every mission, not only when Armada commit trailers are enabled. The trailers are appended only when `MessageTemplates.EnableCommitMetadata` is on, introduced by the new `commit.trailers_preamble` template. Both `commit.instructions_preamble` and `commit.trailers_preamble` now honor edits saved under Configuration > Prompts (previously the built-in text was always used). An untouched built-in `commit.instructions_preamble` is upgraded in place on startup; edited templates are kept.
- **Ask Armada scope:** follow-up questions such as "what's running?" or "any failures?" are now answered for the vessels and voyages the conversation is about, not the whole fleet. The `ask.system` prompt gains a "Conversation scope" section (scope follow-ups to the conversation's focus, answer fleet-wide when asked or when there is no focus, name the scope used, and treat Failed, LandingFailed, and failed merge-queue entries as failures), and each thread turn now includes a "Conversation focus" block listing the work the thread started and the vessels it touched. An untouched built-in `ask.system` prompt is upgraded in place; edited prompts are kept.

### Install verification
- Install verification (`scripts/common/install-verify/`, `.github/workflows/install-verify.yml`): Docker compose, the Linux `.deb` (Ubuntu 24.04) and `.rpm` (Fedora 42), the NuGet global tool (Linux, macOS, Windows), and the macOS server `.pkg` are installed on a clean runner or container, log in, load the dashboard, and dispatch one mission on an API-endpoint captain backed by a stub inference server; Windows also runs `--install-service --dry-run`. See "Install verification" in `docs/RELEASING.md`.
- Fixed: `armada server start` from the NuGet global tool reported "Admiral server executable not found" (it looked next to the tool shim, not in the tool store); it now runs `Armada.Server.dll` through the dotnet host, and also finds `armada-server` from the server packages on the PATH.
- Fixed: the `.pkg`, `.deb`/`.rpm`, `.msi`, and NuGet tool installs served the legacy embedded pages at `/dashboard` instead of the React dashboard. The server publish now carries the React build in `dashboard/`, and the single-file server finds it (it looked beside an empty assembly location).
- Fixed: the Linux `.deb`/`.rpm` packages declared no dependencies, so the server aborted on a clean machine ("Couldn't find a valid ICU package") and had no git. They now depend on ICU, OpenSSL, ca-certificates, tzdata, and git; the `.deb` stages subdirectories of the publish.
- Fixed: the Docker server image had no git, so every mission it ran stayed Pending (dock provisioning failed on each retry); it now includes git and serves the React dashboard at `/dashboard`.
- Fixed: the standalone dashboard container was always unhealthy (its healthcheck probed port 80; nginx listens on 8080) and could not work: the build's `/dashboard/` asset paths were served at the root, and API and WebSocket calls went to nginx. It now serves the build under `/dashboard/` and proxies everything else to `ARMADA_SERVER_URL`.
- Fixed: a captain that finished before its launch was recorded (an API-endpoint captain against a fast or failing endpoint) left the mission stuck InProgress. The exit handler now waits for the launch to be recorded, and the launch no longer overwrites a state the exit already reached.

### Quality, performance, and service registration
- Added `--install-service`, `--uninstall-service`, and `--run-service` to the Admiral (Windows Service, systemd unit, launchd agent) and `--install-startup`/`--uninstall-startup` to Harbor (Run key, LaunchAgent, XDG autostart; Harbor starts minimized). All support `--dry-run`, are idempotent, and return documented exit codes; installers call them.
- `GET /api/v1/jobs` accepts `status`, `kind`, `pageNumber`, and `pageSize`; the dashboard header polls active jobs only.
- Performance harness (`scripts/common/perf-baseline.sh`, `Armada.PerfSeed`) and `docs/PERFORMANCE.md`.
- Fixed: the Admiral fails startup when the MCP port is taken instead of running without MCP.
- Fixed: agent output lines at process exit could be dropped.
- Fixed: an import interrupted by a restart no longer stays Importing; Harbor reconnect races and requests hanging on a disconnected Harbor; the rollback slot deleted at retention 1; a fleet action cancel leaving targets Running; a dashboard relay WebSocket close race; the Deb/Rpm systemd unit and `/usr/bin` link.
- Tests: E2E fixture reserves ports from 20000-31999 and retries startup; waits use a sleep-proof clock.

### CI, packaging, and operations
- CI: new `ci.yml` runs the full test suite on Windows, macOS, and Linux (net8.0 and net10.0) on every push and PR, with a warning-free build, the dashboard build and tests, and a check that the committed dashboard `dist/` is current; new nightly provider-parity workflow (SQLite, PostgreSQL, MySQL, SQL Server).
- Packaging: Harbor ships on macOS as `Armada Harbor.app` (with icon) in a `.dmg`; the server ships as a `.pkg` with a LaunchAgent and uninstall script; new WiX `.msi` channel for the server; Developer ID signing and notarization when Apple credentials are present, ad-hoc signing otherwise; every release includes `SHA256SUMS` (new `Armada.Publisher checksums --dir`). Homebrew, Scoop, Chocolatey, winget, and AppImage channels are disabled until implemented. Fixed: the publisher could not find published binaries with dotted names on macOS/Linux, and Windows signing passed the certificate password in the wrong place.
- Docker: healthchecks on every HTTP service, startup ordered on dependency health, `curl` in the proxy image, new `docker/update.sh` / `update.bat`, and `DOCKERHUB_README.md`.
- New `scripts/macos/build-harbor-app.sh` builds and verifies the Harbor `.app`/`.dmg` (layout, `Info.plist`, icon, signature, notarization with `--require-notarized`, `--install-startup --dry-run`); the release workflow runs it. New `scripts/common/install-verify/verify-onboarding.sh` times the first-run path (install, start, login, fleet, vessel from a local checkout, one mission landed) against the ten-minute goal, also run by install-verify.yml on Linux and macOS.
- Added repository-root `build-admiral.sh`, `build-proxy.sh`, and `build-all.sh`, the Linux/macOS counterparts of the existing `.bat` release scripts.

### Fragility remediation
- Dock boundary scan and auto-land read diffs structurally: a new `UnifiedDiffParser` consumes hunks by their `@@` line ranges, so an added line whose text starts with "++ " (shown as "+++ ...") is no longer skipped by the secret scan, and content that looks like a file header no longer changes the reported file. Deleted files, both sides of a rename (including pure renames), and C-quoted (non-ASCII) paths now reach protected-path and auto-land path rules, and auto-land line counts include such lines. When the dock worktree still exists, paths and counts are also taken from `git diff --name-status -z --no-renames` and `--numstat -z` (new `IGitService.GetBranchChangesAsync`) and combined with the snapshot.
- `GitService` no longer branches on git's wording: failures throw `GitCommandException` (exit code, stderr); unrelated histories and missing merge bases are decided by `git merge-base` exit codes, an in-progress merge by `rev-parse -q --verify MERGE_HEAD`, and a refused fetch falls back to fetching origin into remote-tracking refs. Branch existence uses `show-ref --verify` (branch names are no longer glob patterns); worktrees are read with `worktree list --porcelain -z` (newline form on git older than 2.36); changed, conflicted, tracked and untracked paths use `-z`; branch dates use `iso-strict` with invariant parsing; `gh pr create` reads the URL from `gh pr view --json url`, and merged state from `--json state`.
- `GitInference.GetDefaultBranch` keeps slashes in the origin/HEAD target (`release/v2`, was `v2`) and its fallback checks exact refs instead of searching `branch -r` text. Workspace changes use `git status --porcelain=v2 -z --branch` (a file named `a -> b.txt` was read as a rename; "No commits yet" was read as a branch name).
- Every git and gh launch in Core and Server (and host commands for git/gh) runs with `LC_ALL=C` / `LANG=C` and UTF-8 output decoding.
- Check runs prefer structured result artifacts (TRX, JUnit, NUnit XML, and now Jest/Vitest JSON) over console summary text; Istanbul coverage JSON is read through typed classes and tolerates the `"Unknown"` percentage.
- Typed not-found (R2): services signal a missing or invisible entity with `KeyNotFoundException` instead of `InvalidOperationException("... not found")` (about 114 sites in Core and Server: objectives, deployments, environments, releases, incidents, runbooks, check runs, docks, captains, playbooks, GitHub integration, planning and refinement coordinators, vessel context). State conflicts keep `InvalidOperationException`.
- REST routes choose the status by exception type through one shared `RouteErrorMapper` (404 missing, 400 bad input, 403 forbidden, 400 or 409 for state errors as each route documents) instead of searching `ex.Message` for "not found" (13 routes) or answering 404 for every state error on delete. Status changes: a missing entity referenced in a create or update body (for example `VesselId` or `ObjectiveIds` on a deployment) is now 404 instead of 400; planning and refinement session routes answer 404 for a missing captain, vessel, or dock (was 409) and 400 for invalid input (was 500); deletes answer 409 for a blocking state (was 404).
- MCP: `McpToolRegistrar.MapToolExceptions` maps handler exceptions by type to `McpToolError` (`NotFound`, `InvalidArgument`, `Conflict`, `Forbidden`, `Unavailable`), so 21 tools that used to answer an untyped `isError` for a missing entity (backlog, objective, planning and refinement session, check run, deployment, release, memory, `stop_captain`) now return `ErrorCode` `NotFound`. Other exceptions still surface as `isError`. `approve_deployment` and `start_runbook_execution` read typed argument classes instead of `JsonElement` property access.
- Tests: the MCP tenant isolation suite no longer allows an untyped `isError` as a denial (`_UntypedNotFoundTools` removed) and its owner control also fails on `InvalidArgument`; McpToolSuite asserts `ErrorCode` `NotFound` instead of "not found" text (19 checks); new `E2E.TypedNotFound` suite covers the route mapper, the MCP wrapper, 22 REST routes (24 requests), and 13 MCP tools.
- Deferred: `ArgumentException("... not found")` in `FleetCategorizationService.ValidateRequestAsync`, `VesselImportService.ImportAsync` (fleet), and `AskThreadService` (captain) stay `ArgumentException`: they are already typed (400 / `InvalidArgument`), and the vessel import routes and tools map `KeyNotFoundException` to the `BatchNotFound` code, so converting them would mislabel the error.
- R3 typed protocol parsing: `McpToolClient` reads JSON-RPC into typed envelopes (`JsonRpcResponse<T>`, `McpListToolsResult`), picks the SSE frame whose id matches the request (a progress or log notification sent first is no longer read as the result), joins multi-line SSE data per the spec, and raises `McpClientException` with `HttpStatusCode` and `JsonRpcCode`.
- The ApiEndpoint runtime reports MCP tool failures from the server's `isError` flag (every MCP call used to show as ok), fails a run on any unsuccessful inference response, and delivers tool activity and diagnostics on typed `OnToolEvent` / `OnDiagnostic` channels. Stdout carries only model text, so reply text can no longer fake a tool card, and Ask Armada no longer drops reply lines that start with `[tool]` or `[error]`.
- Shared typed stream events in `Armada.Core.Protocol` for Claude Code stream-json (including result and usage), Codex exec --json, Mux, and OpenCode replace the hand-walked parsers in chat, planning, the runtime log formatter, and the mission log view. A JSON line is a protocol event only when its `type`/`eventType` is a known event type; JSON a model prints passes through as text. Claude tool_result and message content accept the string and the array form.
- Captain tool discovery (`claude mcp list`, `codex mcp`, host MCP config files, server probes) goes through `IRuntimeToolDiscoverySource`; tests use a recording fake and no longer touch the host user's CLIs, configs, or MCP servers. Its JSON-RPC probing is typed and SSE replies are selected by id; the Claude and Gemini built-in tool lists are isolated, display-only readers.
- Planning and objective-refinement summaries, fleet recommendations, and dependency tool output use a shared string-aware JSON extractor (fenced block first) and typed documents instead of first-brace/last-brace slicing. Mux CLI stdout must be a single JSON object.
- Ask Armada decides action success from the typed `McpToolError` result before serialization (a successful result with an `Error` field, or a long error that was truncated, was misclassified).
- Vessel health: npm "restore required" comes from `error.code` (`ENOLOCK`), dotnet "restore required" from a missing `obj/project.assets.json`, and dotnet runs with `DOTNET_CLI_UI_LANGUAGE=en`; message wording is no longer read.
- Built-in API-runtime tools parse arguments into typed classes and reject wrong types or missing values with `invalid_parameter`; `run_process` with `args` starts the command directly with an argument list instead of joining them into a `sh -c` string.
- R1c edge and security gates. Proxy route policy evaluates a canonical path (`UrlPathCanonicalizer`: percent-decoded, slashes collapsed, trailing slash dropped) and matches route templates on segments; encoded slashes, backslashes, dots and percent signs, dot segments, backslashes and semicolons are rejected with 400, and the relayed path is the canonical path the policy approved. Fixes bypasses of the remote deny list such as `/api/v1/server/stop/`, `/api/v1/./status/factory-reset` and `/api/v1/%73ettings`. The Admiral's relay allowlist and dashboard routing use the same canonical form.
- R1c: `PathContainment.IsInside` (via `Path.GetRelativePath`) replaces string prefix checks for proxy and Admiral dashboard files, CheckRun artifacts and parsing, repository inventory reads, Workspace, managed paths and vessel import paths; a sibling directory that shares the root's prefix is no longer treated as inside. The anonymous dashboard exemption matches whole segments (`/dashboardx` is not exempt).
- R1c: Proxy login and session bodies deserialize into typed DTOs; malformed JSON is 400 and counts toward the login lockout. `proxysettings.json` is read into typed settings and a property of the wrong type stops startup with an error instead of being ignored. Instance state and tunnel envelope types are enums (`RemoteInstanceStateEnum`, `RemoteTunnelEnvelopeTypeEnum`); the wire format is unchanged.
- R1c: `UnsafeListenerConfigurationException` replaces the "Refusing to listen" message check in the Admiral's entry point. SQLite migrations check `pragma_table_info` before ADD COLUMN instead of matching "duplicate column name"; MySQL migrations are written in MySQL dialect instead of being regex-rewritten at run time.
- R1c Helm: `--runtime` values parse to `AgentRuntimeEnum` (aliases `claude`, `opencode`, `api`, ...) and unknown values are errors; before, `--runtime opencode` created a Claude Code captain and ApiEndpoint was unreachable. `config set defaultruntime` validates the same way. HTTP failures carry `StatusCode` (health `--evaluate` no longer looks for "HTTP 409" in the message). `armada go` takes a repeatable `--task` option for multiple missions and never splits a prompt on "1." or ";". MCP instruction files with a begin marker but no end marker are reported instead of getting a second block. Windows service uninstall waits on `sc.exe` exit codes; the startup Run value is compared exactly.
- Runtime failures are classified once, as a typed `RuntimeExitInfo`, from the exit code and a structured `RuntimeProviderError` (HTTP status, provider error type, Retry-After, reset time) raised through the new `IAgentRuntime.OnProviderError`: API-endpoint captains report the inference response status; Claude Code reports only its own whole-line `API Error: STATUS {json}` (body deserialized) and `Claude AI usage limit reached|EPOCH` lines or the stream-json error result. Output text is no longer searched for "429", "401", "403", "billing", "capacity", or "permission denied", so a build error `CS0403` or a file named `BillingService.cs` can no longer quarantine a captain. A non-zero exit without a structured error is a crash (crash-loop quarantine still applies). New `RuntimeFailureKindEnum.ModelUnavailable` stalls the captain; usage-limit and auth failures quarantine it.
- The mission failure reason after a runtime exit is `RuntimeExitInfo.Describe()` instead of the first log line containing "error" or "exception"; the quarantine window comes from the structured reset time or Retry-After only (`ProviderResetParser.TryGetResetUtc`), never from message text.
- Missions carry a persisted `FailureKind` (`MissionFailureKindEnum`, migration 77 on SQLite, PostgreSQL, MySQL, and SQL Server), set where the failure happens and exposed on `Mission` and `MissionSummary`. Auto-rescue switches on it; `FailureReason` is human text only and no longer has `definition_of_done_*`, `no_op_completion_detected`, or `dock_boundary_violation` prefixes. New kinds: `ReviewDenied`, `DependencyFailed`, `MaxRuntimeExceeded`, `StallRecoveryExhausted`, `OperatorAction`, `InvalidOutput`. Failures recorded before the upgrade have no kind and are not auto-rescued (a `LandingFailed` mission still classifies as a landing conflict).
- Judge verdicts are read only from a standalone `[ARMADA:VERDICT] PASS|FAIL|NEEDS_REVISION` line outside code blocks (`JudgeVerdictParser`); "Verdict: PASS" prose, markdown headings, and bare PASS/FAIL lines (a trailing test-runner "PASS" could flip a FAIL) are no longer verdicts, and conflicting verdict lines are no verdict. A blocking verdict's affected case is read from labeled `File: <path>[:line]` or `Scenario: ...` lines in the `## Affected Case` section instead of keyword matching.
- `[ARMADA:STATUS]` can only toggle a mission between InProgress and Testing, and only from the captain's stdout; a status line in printed output can no longer complete, fail, cancel, or queue a mission for review. Prompts no longer advertise `[ARMADA:STATUS] Review`.
- Architects emit their plan as a fenced `armada-plan` JSON block (`ArchitectPlanParser`): `dependsOn` and `waitForOtherMissions` drive sequencing, persisted as `DependsOnMissionId` and the new `Mission.WaitForVoyageWorkers` (migration 77). Dispatch no longer defers a worker because its description contains one of six English phrases; for the legacy `[ARMADA:MISSION]` format (kept as a fallback) that wording is converted once into the flag at parse time. A malformed `AllowedPersonas` value is no longer substring-searched.
- Timeline event severity uses the event type's action segment (`*.failed`, `*_failed`) instead of a "fail" substring; GitHub check-run types are inferred from whole words of the workflow name ("Upload artifacts" is no longer a load test); `[ARMADA:TOKENS]` reports count only as a whole line, so the echoed prompt legend is not recorded as real usage.
- R5 tests: `StubHttpHandler` records method, path, query, and body together in one log (`StubRequest`); tests select requests by exact route (`RequestsFor`, `Last`, `Saw`, `CountFor`), read bodies as typed request models (`BodyAs<T>`), and compare parsed query values (`QueryString`, `QueryValue`) instead of pairing two queues by position, picking requests by a body token, or matching "lines=500" inside "lines=5000". The prefix `Count`, `Bodies`, and prefix `WaitForRequest`/`LastBody` helpers are gone. `JsonShape` (a `Utf8JsonReader` walk) covers wire-shape checks only: absent vs explicit null, property kind, and case-insensitive absence (the camelCase `gitHubTokenOverride` checks never matched the PascalCase wire name).
- R5 always-pass checks fixed: MCP `includeDescription`/`includeContext` checks that matched `DescriptionLength`/`ProjectContextLength`; priority "50", "Assigned", "Cancelled" (matched `CancelledMissions`), and `diff||error||no`; mission log cases that passed on any JSON-RPC error; `FleetExistsAsync` in the WebSocket security suite (ignored the status); "log line 1" matching lines 10-19; "Mission 1" matching "Mission 10"; status-or-text OR chains and asserts that only ran when a field was non-null now assert exact status and `ApiResultEnum`/`McpToolErrorCodeEnum`; an MCP admin refusal check that passed on any other wording; a TUI restart check whose prefix count also matched `/captains/{id}/stop`.
- R5 TUI suites assert typed request bodies (about 140 sites), parsed query values (about 60), exact-route counts (about 140), and toast severity where the toast is the signal (30); stubs choose responses from deserialized bodies.
- R5 host independence: the git merge-conflict test uses `GitCommandException` exit codes and `git ls-files -u` instead of "CONFLICT" wording; host command tests check exact output of a deterministic git config read; external validators run with `LC_ALL=C`; the Cursor shim test no longer writes `%APPDATA%\npm` or changes `PATH`.
- R5 serialized JSON (job `ResultJson`, MCP config files, Ask event payloads, request history captures, WebSocket frames) is deserialized and compared field by field. The API surface comparer compares enum settings by `EnumName`/`EnumValues` lists (added additively to `docs/api-surface-1.0.json`) instead of parsing the type label.
- R5 dashboard tests: `mock.calls[N]` picks replaced by matched calls (`onlyCallArgs`, `callsMatching`), socket frames and saved views parsed as JSON, URLs read through `URL`/`searchParams`; the fleet action and health code lists come from a committed fixture (`src/test/fixtures/backendCodes.json`) that the `Models.DashboardCodeList` suite checks against the C# constants and enums by reflection (`ARMADA_WRITE_CODE_FIXTURES=1` regenerates it) instead of regex over C# source.
- R4 clients, TUI, dashboard: status severity comes from typed values. The TUI `StatusBadge` has a per-enum map and matches plain status names exactly (no substrings); notifications compute severity from the event's typed status, so a deployment that `Succeeded` with verification `Failed` is an error (the glued "Succeeded / Failed" text showed as success). The dashboard does the same in `lib/notificationSeverity.ts`. Localized status text no longer drives the marker.
- R4: `EntityChangedEvent` gains typed accessors (`MissionStatus`, `CaptainState`, `DeploymentStatus`, ...) that accept defined enum names only (new `EnumNames` helper rejects numeric text and flag lists); approvals, planning, and backlog screens use them. `InboxItem` gains `EntityName` (additive) and kinds are `InboxItemKinds` constants, so approval names are no longer stripped from titles.
- R4: `GET /api/v1/server/rebuild/status` returns `Status: null` when no rebuild has run (was the string "none"); the client reads `RebuildStatus.Status` as `ServerRebuildStatusEnum?` and still accepts "none" from older servers. `IsTerminal()` helper added.
- R4: additive fields: `VesselReadinessIssue.InputProvider` (no more "env:"/"file:"/"dir:" prefix parsing), `Objective.SourceNumber` (GitHub issue or PR number; no client regex over `SourceId`), `AskTurnEvent.ErrorText`, `UnifiedDiffFile.StartLineIndex` and `UnifiedDiffParser.Parse(text, out lineKinds)`. `CaptainToolSummary`/`CaptainToolServerSummary.SourceKind` are `CaptainToolSourceKindEnum`, `CaptainToolAccessResult.Runtime` is `AgentRuntimeEnum?`, and doctor check `Status` is `DoctorCheckStatusEnum`; wire values are unchanged.
- R4 TUI and Helm: `ArmadaApiException.IsTimeout` (code `timeout`) replaces the "Request timed out" message compare; event links route by `EntityType` and timeline rows are deletable by `SourceType` (no id prefixes); optimistic Ask messages use `AskMessage.IsLocal` (not serialized) instead of a "local-" id prefix; ask turn state and tool phase are enums; `FormDialog.StatusIsError` replaces the "! " prefix; Home alerts are `HomeAlert` objects with a severity and keyed message arguments; action menu items are found by `ActionMenuItem.Key`; request-history blocks by kind; quick actions and OpenAPI values are read by JSON token type instead of text sniffing; captain forms, the setup wizard, planning, and Ask use `AgentRuntimeEnum` instead of runtime name strings; Helm MCP install/remove use a client kind instead of the display name; fleet action reason codes, persona, and readiness severity compare against constants and enums.
- R4: TUI and Helm diff views color lines by the structural line kinds from `UnifiedDiffParser` (a "+++ ..." line inside a hunk is an added line); the dashboard diff viewers use a TypeScript port of the same parser for the file list, counts, and per-file view.
- R4 dashboard: `ApiError` status and a new `TimeoutError` replace `Error('proxy:404')`, `Error('Unauthorized')`, and "Request timed out" message compares (Workspace "path not found" is decided by HTTP 404); event links route by `entityType`; the i18n runtime no longer rewrites user data (the generic "Label: value" rule translated a vessel named "Fix: login"), and titles that embed user data are built from a translated label plus the raw value.
- R4 localization: the TUI no longer re-parses rendered English with count and relative-time regexes; relative times and Home captain counts are keyed templates with arguments. Remaining: `T(text)` still looks up whole strings as catalog phrases, so callers must pass fixed labels; the dashboard DOM translator can still translate a text node whose entire content equals a catalog phrase.
- R4 runtimes and tools: Harbor launch runtime names are read through `HarborLaunchRequest.RuntimeType` (defined names only; "1" was accepted as Codex) and the remote executor parses strictly; the runtime log locates the prompt by its argument position instead of searching for "Mission:"; Helm `watch` colors events by whole action words; the macOS publisher parses `security find-identity` lines and signs by SHA-1, using a configured identity only when it is present in the keychain (no "(TEAMID)" sentinel); the TUI macOS keychain store confirms a save by reading the item back instead of scanning stderr for "error".

### Fixes
- TUI: focus was not discoverable on many screens. Only the sidebar drew a whole focused rectangle; inside a screen, a focused region lit just the stretch of the main border beside it, so the Ask conversation list, transcript, and message box, Planning, Dispatch, tab bars, filter rows, detail panels, and forms showed a partial edge or nothing. Every focus region of every screen (each Tab stop of a screen, a hub, or a split panel) now sits in its own one-cell box that shares edges with its neighbours, and exactly one box, the one containing keyboard focus, is drawn whole in the theme's focus style with heavy lines (`#` and `=` in ASCII, reverse video in High contrast), the same treatment as the sidebar and the Ask dock. A focused tab bar marks its tab `>Missions<` instead of `[Missions]`, an open drawer or dialog takes the focused box and every pane behind it goes plain, and focus never rests on a hidden control (an empty button row or filter bar is not a Tab stop, a hidden sidebar at 80 columns is not either, and a control hidden by layout hands focus on). It is shared infrastructure (`RegionFrames`, `RegionStack`, `FocusFrame.DrawNested`), so new screens get it without code of their own; the new Tui.FocusSweep suite checks it cell by cell at every Tab stop of every route at 80x24, 120x40, and 160x50, with and without data.
- TUI: in Ask Armada nothing said that approving a proposal needed `Esc` first (to leave the message box) before `a` or `r`, and in general it was not clear when focus had to move before a single-key shortcut worked. The status bar hints now follow the focused control instead of the screen: in a text field (the Ask message box, a filter row, a form field, the dock, the workspace editor, a search prompt) the first hint says how to leave it and what that unlocks (`Esc Leave the message box (then a approve, r reject)`, `Esc Back to the list`), single-letter keys that would only type are not listed, and help reads `F1` (a `?` would be typed); on a list, grid, or card the hints are that item's keys (`a Approve  r Reject  x Arguments` on a confirm card). Typed mechanism: `ITextEntry`, `IFocusHintSource`/`FocusHints`, `ScreenBase.ResolveHints` and `TypingHints`; the Help hint is still never pushed off.
- TUI: Ask shows a pending-approval strip directly above the composer while a proposal in the open conversation awaits approval ("1 action waiting for approval: Esc, then a to approve or r to reject (Ctrl+A for all)"), pluralized and localized in every catalog locale, worded for where focus is, and gone after the decision. New `Alt+Down` on the Ask screen (also from the composer) focuses the oldest pending card.
- TUI: Ask confirm cards and Approvals center rows have clickable `[Approve]` / `[Reject]` (and `[Deny]`, and the other decisions of each kind) buttons that work wherever keyboard focus is, through the same confirmation and calls as the keys.
- TUI: the Ask message box and the dock show a `[typing]` marker (bold reverse video) while they have focus, and a focused Operations filter label is bold and underlined, so focus does not rely on color.
- TUI: the Ask transcript stopped following new messages once a message or card was selected, so after approving a proposal the reply and work card arrived off screen. It now follows whenever it is scrolled to the bottom (selection or not), only scrolling up detaches (with the "N new below" count), and `End`, a decision, or a send returns to the live tail. The dock always shows its tail.
- TUI: a fast captain reply in backlog refinement that arrived live before the send call returned was dropped from the transcript (the send response replaced it). The response is now merged with live messages by `LastUpdateUtc`, as the dashboard does (F16).
- TUI: approving or rejecting an Ask proposal no longer drops a decision on a different proposal while the first call is still in flight (the Approvals center silently ignored `r` until the earlier approve returned). Busy state is per proposal, and an unexpected error also clears it.
- A mission on an ApiEndpoint (in-process) captain could stay InProgress forever (seen in the Docker install verification). The health check probed the loop's synthetic process id with the OS, read the running captain as vanished (exit -1, an interruption) and re-dispatched the mission, while the loop's own exit callback completed the same run; the completion of the re-dispatched attempt was then dropped as "already in flight" because that guard was keyed by mission id and held for 30 seconds. Fixes: a process the Admiral launched and still tracks is owned by its runtime's exit callback, and the health check and orphan sweep treat it as alive instead of probing the OS; every exit handler first claims the exit with a conditional write on the mission's recorded process (`IMissionMethods.TryClaimProcessExitAsync`), so exactly one handler acts on a given process and an earlier attempt's exit cannot act on a later one; the completion, interruption, failure, and dock-reclaim writes are compare-and-set on the status they read (`IMissionMethods.TryUpdateIfStatusAsync`, all four providers); the mission-id completion gate is gone. The ApiEndpoint runtime reports -1 only for a real stop: an `OperationCanceledException` without one (an inference HTTP timeout) is now a failed run (exit 1) instead of an interruption.
- Docker: a vessel whose repository is a host directory mounted into the Admiral container could not be cloned (missions stayed Pending with `git failed (exit 128)`): the files belong to the host user, not the container's UID 1654, and git refuses such a repository. Trusting the path with `GIT_CONFIG_COUNT` / `git -c safe.directory` does not work, because git removes command-scope configuration from the `upload-pack` process a local clone runs. docs/DOCKER.md now documents a mounted gitconfig named by `GIT_CONFIG_GLOBAL` (with a commented example in `docker/armada/compose.yaml`), and the Docker install verification uses that setup with a test repository owned by a different UID on every host (Docker Desktop's ownership mapping had hidden the failure on macOS).
- `GitCommandException` messages keep every line of git's stderr on one line (joined with ` | `), so a log line shows the cause (`fatal: ...`) instead of only git's first progress line. `StandardError` still holds the raw text.
- Simulated user testing (V1_READINESS W6.1, TUI_APP_PLAN W8.7): new `archive/SIMULATED_USER_TESTING.md` procedure (personas, task scripts, what to record, S1-S4 severities, release-candidate exit criterion) and the first unattended run's results in `docs/SIMULATED_USER_TESTING_RESULTS_1.0.md`. Fixes from that run:
- TUI: on a backlog item, a captain reply that arrived over the WebSocket while the refinement transcript was reloading (after Apply, a session list refresh, or Stop) disappeared, because the reload response replaced the transcript with the server's older copy. Reload and Stop responses now merge with live messages the same way the send response does (the later `LastUpdateUtc` wins per message). Seen as a Windows CI failure of the refinement flow.
  - Dashboard: switching to German, French, Italian, Japanese, Traditional Chinese, or Cantonese blanked the whole dashboard on the Settings page ("Maximum call stack size exceeded"), and the blank page persisted across reloads. The document translator looked message templates up through the same patterns that matched them (for example "Copy {{title}} HTTP config to clipboard"), recursing forever when a locale had no entry for the template; templates are now catalog lookups only.
  - Dashboard: tooltips and screen-reader labels went stale when React reused an element for different content (the setup wizard's Captain Name field announced "Display name for this repository inside Armada."). The translator now adopts attribute and button values that changed since it last wrote them, as it already did for text.
  - Dashboard: Draft Release from a voyage, backlog item, or check opened `/releases/new`, which stayed on "Loading..." forever; the static route is now create mode.
  - Dashboard: Summarize in a backlog item's refinement session crashed the page (blank screen); the `objective-refinement-session.summary.created` event carries the draft under `summary`, which the page now reads.
  - Dashboard: the voyage and mission detail pages did not update while work ran (a voyage that had landed still showed InProgress and Pending missions until a reload); they now refresh on mission and voyage events and after a reconnect.
  - Dashboard: the header's background-activity indicator never worked: `GET /api/v1/jobs?status=Queued%2CRunning` returned 400 because query values reach the parser percent-encoded. `JobQuery` now decodes them.
  - Local Merge landing left an `armada-landing/<branch>` branch in the user's checkout for every landed mission (and for a materialized target branch); the scratch refs are deleted after the merge, whether it succeeds or fails.
  - Dashboard: the vessel page's More > Edit had no landing settings (Landing Mode, Branch Cleanup, Agent Auto-Approve, concurrency, auto-land) and the Vessels list form had no branch-policy fields; because the vessel PUT replaces the whole record, saving either form reset the other's fields (editing on the vessel page cleared Landing Mode). Both now use one form, and an edit starts from the stored vessel so fields the form does not show are kept.
  - Needs You lists pending Ask Armada proposals: the inbox (`GET /api/v1/inbox`, MCP `inbox`) has a new kind `ask_proposal` (the caller's own pending, unexpired proposals, linking to the conversation), and the dashboard groups mission reviews, deployment approvals, and Ask proposals under "Waiting for your approval".
  - Dashboard: a fast captain reply in Planning or backlog refinement stayed hidden behind the thinking placeholder until a reload, because the send response (turn started) was applied after the WebSocket events that completed the turn; the response is now merged by `lastUpdateUtc`.
  - All Activity hides GET, HEAD, and OPTIONS request entries (the dashboard's own polling) by default, with a "Show GET requests" toggle; new additive `HistoricalTimelineQuery.ExcludeReadRequests` (`excludeReadRequests` on `GET /api/v1/history`).
  - Dashboard: mission logs keep their line breaks in the log viewer.
  - Dashboard: Create Deployment's Environment picker labels environments "vessel / environment" until a vessel is chosen, then lists only that vessel's environments.
  - Setup wizard handoff (dashboard and TUI): a failed first mission shows its failure reason, a View Mission Log action, and the rescue missions Armada started for it; the full mission id is shown instead of a shortened one.
  - Ask proposal summaries name the target vessel ("to vessel gateway") instead of its id.
  - Dashboard: vessel pickers on Create Voyage, Dispatch, Planning, Backlog, and Deployments are sorted by name.
- Simulated user testing follow-ups (open findings from `docs/SIMULATED_USER_TESTING_RESULTS_1.0.md`):
  - F8: every Admiral restart signed everyone out. `settings.json` never received `sessionTokenEncryptionKey`: the generated API key was saved before the session key existed, and nothing saved afterwards, so each start used a new key. Both local secrets are now generated together before the first save (an existing install that lacks the key gets it written on its next start; sessions issued before that start still end once).
  - F9: TUI login prefilled the masked password with the default, so typing `password` produced `passwordpassword`. A prefilled password or API key now starts selected: typing or pasting replaces it, Backspace clears it, and an arrow key, Home, or End keeps it for editing (`TextInput.Prefill`, `PrefillSelected`).
  - F10: the default-password policy is unchanged and now documented consistently: the TUI warns and does not force a change; the dashboard forces it. `docs/TUI.md` and the TUI plan say so (the plan's earlier progress-log claim of a forced TUI change step is corrected by a note, not rewritten).
  - F11: Pending missions say why they wait. `GET /api/v1/missions/{id}` and the missions in `GET /api/v1/voyages/{id}` carry a server-computed `AssignmentBlocker` (typed `MissionAssignmentBlockerReasonEnum`, an English summary, when it clears on its own, the blocking missions, and what each captain in the tenant is doing: working on a mission, in a planning session, refining a named backlog item, quarantined until a time, and so on), using the same gates as assignment without changing anything. The dashboard and TUI mission pages show it for Pending missions. A Pending mission's landing preview is no longer Ready To Land (the pill reads Not Ready Yet; Landed for Complete). Apply To Backlog Item now ends the refinement session and releases its captain by default, so it no longer holds the only captain while new missions wait (`EndSession: false` on the apply request, or `endSession` on the MCP tool, keeps the session).
  - F12: Landing Mode None showed a primary Land button and Ready To Land, and Land could only answer 409. The mission landing preview reports `EffectiveLandingMode` and `ManualLandingOnly`; for manual-only missions the dashboard and TUI show Merge in Manage Branches (the vessel's branch dialog with the mission branch and target preselected) and a Merge By Hand pill instead. New `ManualLandingReconciler` moves a WorkProduced manual-landing mission to Complete once its commit is contained in the target branch (`git merge-base --is-ancestor` exit codes, new `IGitService.IsAncestorAsync`), right after a Manage Branches merge and on every health check.
  - F14: a voyage was reported Complete while its merge-queue mission was still Queued (the Ask card read "Complete, 0 of 1 finished"). A voyage now stays InProgress while any WorkProduced mission has a merge-queue entry that is Queued, Testing, or Passed.
  - MCP: the `update_vessel` schema now declares the auto-land and Definition-of-Done arguments its handler already accepted, and `create_mission` declares `tier` (additive); the `get_mission_diff` unavailable message is ASCII.
- MCP client URLs use the host the Admiral's MCP listener is bound with. The listener only answers requests whose Host matches `rest.hostname`, but every generated URL hard-coded `localhost`, so an Admiral configured with `127.0.0.1` handed captains (isolated and Ask launches, the ApiEndpoint `ARMADA_MCP_URL`), the Harbor advertised MCP URL, and `armada mcp install` / `remove` a URL that returned HTTP 404 (Ask then reported the captain as not connected to Armada MCP). New `ArmadaMcpConfigBuilder.ClientHostFor` maps wildcards (empty, `*`, `+`, `0.0.0.0`, `::`) to `localhost`, brackets IPv6 literals, and keeps any other hostname; the host is passed explicitly through the builder overloads, `CaptainLaunchIsolationPlanner`, `CaptainThreadMcpPlanRequest.McpHost`, and `BaseAgentRuntime.McpHost` (default `localhost`, so existing output is unchanged). Captain tool discovery and the Ask host-config scan treat `localhost`, `127.0.0.1`, and `::1` on the MCP port as the same Armada server (parsed URLs instead of a `:port/mcp` substring), so a client entry written with `localhost` is still recognized and probed at the bound host. Startup logs one warning when `rest.hostname` is a loopback IP literal, naming the URL clients must use.
- Fixed: cancelling a background job could be silently undone. Worker heartbeats and progress updates (fleet categorization, vessel discovery, vessel import, vessel health evaluation), worker start and finish writes, the stale-job reaper, and `JobService.CancelAsync` all read the job and rewrote the whole row, so a cancel that landed between a heartbeat's read and write was put back to Running; the worker never saw it, the captain kept running, and the batch stayed in categorization Running (CI: `cancel_via_job` timed out). Job status changes are now conditional single-statement updates (`IJobMethods.TryUpdateIfStatusAsync`) and heartbeats touch only the update time and progress of a Running job (`IJobMethods.TryHeartbeatAsync`), on SQLite, PostgreSQL, MySQL, and SQL Server. `JobService` gains `TryStartAsync`, `HeartbeatAsync`, and `TryFinishAsync`; a cancel stays Cancelled, the first terminal status wins (cancel, finish, and the reaper no longer overwrite each other), a job cancelled while Queued never runs, and a worker stops as soon as its heartbeat reports the job is no longer Running. No schema change.
- Objective refinement: a finished turn reported the session Active before it settled the captain and released its in-memory turn reservation, so a client that saw Active and immediately summarized or applied got HTTP 409 "already generating a response" (intermittent `BacklogRefinementRoutes_CreateSendSummarizeApplyAndDelete` failures on slow runners). The turn now settles the captain, releases its reservation, and only then writes Active; a stop that arrives in between keeps the session Stopping, a failed turn no longer re-reserves a captain a stop released, a finishing turn can no longer drop a newer turn's reservation, and a send that fails before its turn starts releases the reservation. New regression test (`Services.ObjectiveRefinementCoordinator`) summarizes at the instant the Active write is durable.
- TUI Approvals center: a deployment approval added from a `deployment.changed` event was named by the deployment title, while the same deployment from the inbox poll was named by its environment, so the row and the approve/deny confirmation changed under the user depending on which source reported last (intermittent `Tui.EndToEnd.Flows` approvals failure). The event path now uses the inbox rule (environment name, else the deployment id); `EntityChangedEvent` gains `EnvironmentName`. Test-only: the Fleet Actions end-to-end flow waited for "Preview for <vessel>", which can appear before the action list loads, and pressed Ctrl+S too early (refused with "A selection is required."); it now waits for the selected action and preview vessel on the run flow, with a stub test that forces that order.
- Generated mission instructions (`CLAUDE.md`, `CODEX.md`, `MUX.md`) can no longer leak into captain commits. In a dock (a linked worktree) the exclude entry was written to the per-worktree git directory, which git never reads, so it is now written to the shared `info/exclude`; and when the repository already tracks its own instruction file, the dock marks it `--skip-worktree` because git ignores exclude rules for tracked files. Two leaked mission briefs were removed from this repository's `CLAUDE.md`.
- `run-local.sh` (macOS/Linux) and `run-local.bat` now build and deploy the dashboard before starting the server, so local runs serve the current dashboard source instead of whatever was last deployed to `~/.armada/dashboard`. Set `ARMADA_SKIP_DASHBOARD=1` to skip it. `deploy-dashboard.sh` also gains the reinstall-and-retry that `deploy-dashboard.bat` already had when a build fails on a stale or foreign `node_modules`.
- `src/Armada.Dashboard/node_modules` is no longer committed (it was a Windows install, so `deploy-dashboard.sh` skipped `npm install` and could not build on Linux/macOS); it is now git-ignored and installed per machine. The committed `dist/` fallback was rebuilt from current source.
- Deployment health checks and HTTP verification definitions no longer treat a rooted path such as `/api/v1/status/health` as an absolute URL. On Linux and macOS `Uri.TryCreate(..., UriKind.Absolute)` accepts it as `file:///api/...`, so the probe ignored the environment's `BaseUrl` and failed with "The 'file' scheme is not supported", leaving deployments and incident-linked deployments in `VerificationFailed` (this affected the Docker images). Only absolute `http`/`https` URLs now bypass `BaseUrl`.
- Worktree registration checks (`GitService.IsWorktreeRegisteredAsync`) and the workspace diff's repository-root guard now compare symlink-resolved paths via the new `PathCanonicalizer`. git reports resolved paths (`/private/var/...` on macOS, where `/var` is a link), so worktrees under the temp directory were reported as unregistered and diffs failed with "Not a git repository rooted at this path".
- `IsRunningAsync` on the CLI agent runtimes returns false for non-positive process ids; on Linux/macOS `Process.GetProcessById(-1)` can succeed because `kill(-1, 0)` addresses every signalable process.
- The dirty-worktree `GitService` test marks its `post-checkout` hook executable on Linux/macOS (git skips non-executable hooks). New `Services.PathCanonicalizer` cases cover separator/dot-segment normalization, symlinked directories, missing segments, and distinct paths.

- Fixed: WebSocket `update_fleet`, `update_mission`, and `update_captain`, and REST `PUT /api/v1/fleets/{id}`, replaced the stored record, so tenant and owner (and a captain's quarantine fields) were cleared unless the client resent them, and a fleet body could move a fleet to another tenant. REST and WebSocket now share one merge that keeps server-owned fields.
- Fixed (O-03): `GET /api/v1/status`, the MCP `status` tool, and the WebSocket status snapshot showed every tenant's counts, voyage titles, and signals to any authenticated user. They are now scoped to the caller's tenant; global admins still see all (`E2E.SurfaceScoping`).
- Fixed: the MCP `inbox` tool listed expired Ask proposals; it now applies `Ask.ProposalExpiryMinutes` like REST.
- Fixed: MCP, WebSocket, and REST mission status changes each kept their own transition table and had drifted (MCP refused `WorkProduced -> PullRequestOpen` and every move out of `PullRequestOpen`). All three use `MissionStateMachine`, and the MCP description is generated from it.
- Fixed: `armada mcp stdio` registered only part of the tool set (no `inbox`, playbook, memory, fleet action, or captain tool tools). It now registers the same tools as the HTTP server; tools that need the running Admiral (`stop_server`, fleet action runs) answer a typed `Unavailable` error.
- Fixed: the generated Claude Code `armada` agent used `allowedTools`, which subagents do not read, so it inherited every tool. It now uses `tools: mcp__armada`.
- Fixed: REST 422, 501, 503, and 504 responses carried a mismatched `Error` code (501 said `BadRequest`, 503 said `NotFound`). They now carry `UnprocessableEntity`, `NotImplemented`, `ServiceUnavailable`, or `GatewayTimeout`. WebSocket commands with malformed JSON return `InvalidArgument` instead of `InternalError`.
- Fixed: OpenAPI metadata declares every path parameter and the status codes handlers return, including the 200 that 37 routes dropped from `openapi.json`, and `excludeReadRequests` on history; a contract test checks parameters.
- Every Armada enum serializes as its name (42 enums lacked the string converter, so MCP results showed numbers); stored values and earlier numeric JSON still read back. MCP tool descriptions that list enum values (runtimes, statuses, providers) are generated from the enums, and stale defaults in descriptions are corrected.
- MCP `create_pipeline` and `update_pipeline` stages accept `requiresReview` and `reviewDenyAction`.
- Fixed: API-endpoint captains were offered planning sessions they cannot run. Planning support now comes from one per-runtime capability, and the unsupported message lists OpenCode.
- Fixed: the built-in judge, test engineer, and linter templates used `{Diff}` and `{PreviousStageOutput}`, which nothing filled. The prompt builder now supplies them from the prior stage, and the dashboard and TUI placeholder panels list exactly what the builder supplies (the nonexistent `{PreviousStageDiff}` is gone).
- Fixed: mission prompts ignored a persona's `PromptTemplateName`; they now use it, falling back to `persona.<name>` with a warning.
- Fixed: an unknown `pipelineId` or `pipeline` on dispatch silently used the default pipeline. It is now rejected (REST 404, MCP `PipelineNotFound`).
- Fixed: with `IsolateCaptainLaunch` on, Mux and OpenCode missions launched without the mission-scoped MCP token.
- Fixed: a Mission fleet action's `Persona` was stored but not applied at dispatch.
- `PipelineStage.IsOptional`, `MergeStatusEnum.Passed`, the Harbor heartbeat settings, and `DeploymentMode` are documented as reserved (stored, not acted on in 1.0).
- Fixed: a mission's dock could be relaunched on a different Harbor, and with `requireHarborForLaunch` on a launch could still fall back to the Admiral host or land on another user's Harbor. A dock now stays on its Harbor (falling back to the Admiral host only when the policy is off); with the policy on, a refused stall-recovery relaunch spends one attempt and retries at the next stall check, ending in `StallRecoveryExhausted`.
- `harbor.defaultMaxJobsPerHarbor` applies to a Harbor that registers without advertising a capacity. The remote tunnel capability manifest defaults to the current protocol version.
- Scripts: `build-server.sh` and `build-dashboard.sh` stop on a failed build or pull, so `build-all.sh` no longer reports success after a failed image; the Linux and macOS `factory-reset.sh` stop the Admiral by PID instead of `pkill -f`; `run-db-parity-tests.sh` fails fast when a container cannot start; `update.sh` works on macOS bash 3.2 and matches `update.bat`'s fallback order; `publish-server.sh` fails like `publish-server.bat` when the dashboard deploy fails and no dashboard is deployed; `factory-reset.bat`, `generate-api-surface.bat`, and `resolve-framework.bat` reject unknown arguments; `e2e-split-mode` mounts the config where the server reads it; `factory/reset.bat` no longer starts the stack after a reset; the service install and update scripts forward their arguments.

- Docker: the compose files (`docker/armada/compose.yaml`, `compose.split.yaml`, `docker/proxy/compose.yaml`) run the published release images (`jchristn77/armada-server:v1.0.0`, `jchristn77/armada-dashboard:v1.0.0`, `jchristn77/armada-proxy:v1.0.0`) instead of building from the checkout; `docker/update.sh` and `update.bat` pull them. `verify-docker.sh` builds the checkout into throwaway per-run tags (or runs the published images with `--no-build`). The repository-root `build-all` now also builds and pushes the dashboard image (new `build-dashboard.sh` / `.bat`). A release test pins the compose tags to `ProductVersion`.

- Fixed: an import batch showed the fleet categorization's recommendations while the run was still Running (they are stored just before the run records Completed), and applying them in that window was refused. Batch detail now shows recommendations only once the run has finished.

- Fixed: a CLI permission card in an Ask conversation said "Waiting for an admin to decide" and `a` reported "Nothing to approve here" even for an admin, because thread detail and message pages returned pending requests without the caller's decision flags. They are now set there as on the request routes, the inbox, and WebSocket events, and the TUI keeps the flags when a flagless copy of the same pending request arrives.
- TUI: a toast raised again while it is still showing refreshes the existing toast with a count ("(x3)") instead of stacking copies, and toasts no longer leave a blank line between them.

- Harbor: log lines never end with a period. The Harbor app's own messages were reworded, and `HarborLogEntry` drops a trailing period from every message (keeping an ellipsis), including lines that end with an exception's text.

- TUI: the notification center keeps its highlight on the same entry when new notifications arrive while it is open, so Enter opens the highlighted entry instead of whatever moved into its position. Found by an intermittent live test that assumed the newest entry was its own.

- CLI: `armada mission create` printed a different mission ("New Mission", a random id, Pending) than the one it created whenever the Admiral replied with `{ Mission, Warning }` (no captain could take the mission yet): it read the wrapped reply as a bare mission. It now prints the server's created mission (id, title, status, captain) and the warning, locally and with `--server`. `mission retry` and `voyage retry` had the same bug and printed a random new id; `ArmadaApiClient.CreateMissionAsync` now reads both reply shapes too.

- `armada server restart` (and the dashboard's restart) against an Admiral started as `dotnet Armada.Server.dll` relaunched a bare `dotnet`, which printed its usage and exited, so the Admiral never came back. The replacement now runs on the same host with the same arguments: `<same dotnet> <Armada.Server.dll> <original args>` for a dotnet-hosted Admiral, the executable directly for a native one, and a slot's `Armada.Server.dll` through the running dotnet host when the slot has no apphost. `--run-service` is not passed to the detached replacement.
- Timing across sleep and clock steps: waits, timeouts, and in-process intervals measured on the wall clock ended early or misfired when the clock jumped (the host sleeping and waking, an NTP step). They now run on the monotonic clock: the Harbor's deferred-launch health poll (a sleep during the cutover could roll back a healthy new slot), the Admiral's wait for a fast-exiting captain's launch to be recorded (a jump handled the exit against the still-Assigned mission and lost it), the Windows service stop wait on uninstall, `armada server restart` waiting for a remote Admiral, the captain crash-loop window, escalation rule cooldowns, the mission-heartbeat write throttle and the handled-process-exit memory in the agent lifecycle handler, and the TUI status poller's schedule. In-process durations (Harbor job runtime and time to first output, Ask and planning-session turn metrics, tool-call elapsed times, remote tunnel ping latency, client request durations, proxy request logging) are measured monotonically too. Stored timestamps and checks against them (heartbeat staleness, expiries, review deadlines, retention) stay on UTC wall time.
- Harbor probe (`POST /api/v1/harbors/{id}/probe`): a body with `"arguments": null` passed a null argument list on to the Harbor (the CS8601 warning at that assignment), and the audit record described any blank executable as `git --version` whatever its arguments. JSON null fields now mean their defaults (`git`, `--version`, the Harbor's default directory) and the audit records the command that actually runs.

### CI and test fixes
- Fixed: `Services.FleetActionRunner` "A command exceeding the timeout is killed and marked TimedOut" failed now and then in the full suite with a NullReferenceException. `FleetActionRunner.WaitForRunAsync` measured its timeout on the wall clock, so when the Mac slept during the 5 s command (the failing run's log spans 34 minutes of wall time for 384 s of test time, across several Maintenance Sleep cycles), the clock jumped past the deadline and the wait returned null for a run that was still finishing; the test then dereferenced it. The wait now uses a monotonic clock, the runner's timestamps come from an injectable `UtcNow` clock, and the test asserts the run is non-null before using it. A regression case jumps the runner's wall clock 10 minutes on every reading and still gets the finished, TimedOut run.
- Fixed: fleet categorization finished its job before it released the captain and the re-run guard, and its heartbeat could write a finished job back to Running. A caller acting on the finished job saw the captain still Analyzing, got "Fleet categorization ... is already running" on a re-run, or waited for a job that never left Running. The captain is now released as soon as its process returns, the heartbeat is stopped first, and the job's terminal state is written last.
- Fixed: background vessel discovery had the same heartbeat race, so a discovery job could stay Running after the batch reached Discovered.
- Fixed: on Windows, generated systemd units and launchd plists used the host's path rules for Linux and macOS paths (`WorkingDirectory=\opt\My Apps`). Registration now splits paths with the target platform's rules (`Armada.Core.Hosting.TargetPath`).
- `AgentRuntimeFactory.Override` and `ClearOverride` replace the adapter for a runtime type, and `ArmadaServer.RuntimeFactory` exposes the factory after start.
- Tests: the in-process test servers launch a stub agent process for every CLI runtime, so dispatch tests no longer depend on (or start) a locally installed Claude Code or Codex. `VoyageWorkflow_CreateAndCancel` failed on every CI runner because no agent CLI was installed and the voyage stayed Open; it now asserts the voyage is Cancelled.
- Tests: the in-process test servers pick random loopback ports (`TestPorts`) instead of scanning from a fixed start, so test processes running side by side no longer race for the same port or talk to each other's server.
- Tests: git processes started by the test run pin `core.autocrlf=false` and `core.eol=lf`, so the Windows runner's `core.autocrlf=true` no longer checks test files out with CRLF (three `MergeBranchLocalAsync` cases failed on Windows only).
- Tests: the secrets leak case waits until the server has recorded every request (request history is written after the response is sent); the vessel health cancel case cancels once the first vessel is evaluating instead of when the job reads Running; new regression cases cover categorization completion order, target-platform paths, and git line endings.
- CI: compose validation supplies placeholder secrets to `docker compose config` and checks that each compose file still refuses to render without its required secret.
- `NotificationService` (used by `armada watch`) runs its platform command through `INotificationCommandRunner`; the test suite records the command instead of running it. Before, every full test run sent four real "Test Title" notifications through `osascript`, which macOS shows as coming from Script Editor. The tests now check the exact command and escaping for macOS, Linux, and Windows.

- Tests: the TUI focus audit waits until a screen has no stub requests in flight and none new (`TuiTestHost.SettleRequests`, `StubHttpHandler.InFlight`) before walking focus stops. On a slow runner, Dispatch's pipelines, captains, and personas arrived mid-audit and rebuilt the form, so Tab could not return to the stop the audit started from. `StubHttpHandler.Delay` reproduces it.
- Tests: the Approvals center flows (stalled captain stop, recall, restart; mission review and deployment decisions) wait until each decision has resolved (its item left the queue) before re-seeding the queue for the next step. They waited only for the request to reach the stub, so a slow response removed the re-seeded item and the next key landed on another row (macOS CI: no restart confirmation). The queue reload no longer hides a 5 s unasserted wait, and a slow-server variant delays the captain routes and fails without the fix.
- Dashboard: `source-map-js` 1.2.2 (GHSA-68fv-2mgg-jv7q, high), through `npm audit fix`.
- Fixed: `E2E.CliPermissions` "A denial returns deny with the reason; the thread shows the CliPermission card and pending list" failed under load (three test loops at once) with "Sequence contains no matching element". Its wait returned as soon as the request was listed as Pending, but `CliPermissionService.PromptAsync` stores the request before it posts the Ask card, so reading the thread's messages could land in between. The E2E and Services waits now share `CliPermissionPendingWait.FirstWithCard` (Pending with MessageId set; the MessageId is stored after the card message), and `Services.CliPermissionService` "pending_wait_waits_for_the_card" holds that window open deterministically.
- Test waits in `BaselineArmadaProcess`, `SecurityTestServer`, `InProcessArmadaServer`, and two `Services.AgentLifecycleHandler` cases used wall-clock deadlines; they use `MonotonicDeadline`. The clock-jump regression cases for the timing fixes use a new `JumpingTimeProvider` whose wall clock leaps 10 minutes on every reading.

- Tests: the TUI event pump coalescing case waited a fixed 300 ms for a 100 ms `Task.Delay` window and failed on a loaded Windows runner; it now drains until the refresh arrives (bounded at 10 s) and asserts the counts.

### Dependencies
- Terminal UI: upgraded TUIKit to 1.4.0 (from 1.2.1) and moved Armada's private copies onto TUIKit where it now covers them: `ITextEntry` and `ValueChangedEventArgs` are TUIKit's; Armada's focus tree is a TUIKit `FocusPath` (`IFocusPathNode`) and widgets report `IHideable.IsVisible`, so hidden or emptied controls are not Tab stops by TUIKit's rule; status bar hints come from `IKeyHintSource` sources resolved by `KeyHintResolver` (the shell's keys stay pinned after them); focus boxes are drawn by TUIKit's `FocusFrame` and `DrawJoinedBox` (dialogs use `DialogModal.FrameBounds` and `Modal.IsTopmost`); toasts are kept by a `NotificationCenter` that coalesces repeats; Approvals and Ask card buttons are `ClickRegionMap` regions (Approvals rows draw them with `InlineButton`, so a click on the key after a button acts too); the Ask transcript follows the tail with `TailFollow`; and test clicks go through TUIKit's real mouse path (`HeadlessBackend.FeedClick`). What the TUI shows is unchanged. Removed: `FocusHints`, `IFocusHintSource`, `ObservedWidget`, the box-junction table, and the dialog box geometry copy.
- Terminal UI: upgraded TUIKit to 1.5.0 (from 1.4.0) and replaced more of Armada's own code with TUIKit's: focus box geometry and the narrow-pane gutter (`FocusFrame.ContentRect`, `OuterRect`, `UsesGutter`; `FocusFrameKindEnum` removed), the topmost dialog's focus box (`DialogModal.FocusedBorder`, `FocusedBorderStyle`, `FocusedTitleStyle`), toast coalescing by action key and `Ctrl+O` (`NotificationAction.Key`, `NotificationCenter.InvokeLatestAction`, `SeverityLabels`; the action-reuse workaround is gone), the Ask transcript's shrinking new-below count (`TailFollow.OnContentRemoved`), and test hosts that share the process (`ISharedTerminalBackend`), which lets `FocusAudit` check every route. The focused box keeps its plain heavy corners over shared lines (`JoinMode.None`). Fixed: `Tab` into a nested form or list after one full cycle landed on the field focus last left instead of the first, and `Shift+Tab` did not retrace `Tab`; containers are now entered through TUIKit's `IFocusContainer.FocusEdge`. Fixed: two toasts with the same text that open different items (two missions with the same title) merged into one; each now keeps its own Open target, and a true repeat still counts up.
- Upgraded to Voltaic 2.2.1 (from 0.7.1), PolyPrompt 3.1.0, Watson 7.2.2, SyslogLogging 2.3.1, Spectre.Console.Cli 0.57.2, Microsoft.Data.SqlClient 7.1.1, Microsoft.Data.Sqlite 10.0.12, and Avalonia 11.3.22 (still on 11.x; 12.x is a separate major migration); test packages Touchstone 0.2.0, NUnit 5.0.0, NUnit3TestAdapter 6.3.0, Microsoft.NET.Test.Sdk 18.10.1, and coverlet.collector 10.1.0.
- Voltaic 1.x/2.x behavior changes picked up by Armada.Server and Armada.Helm: the MCP servers (HTTP `/mcp` + `/rpc`, and `armada mcp stdio`) now publish only Armada's own tools -- Voltaic's `ping`/`echo`/`getTime`/`getSessions` demo tools are gone (`getSessions` disclosed every client's session id); the protocol `ping` returns `{}` instead of `"pong"`; tools are callable only through `tools/call` (a bare JSON-RPC call to a tool name returns `-32601`); and tool input schemas now enforce `additionalProperties`, so `start_runbook_execution.parameterValues` rejects non-string values. Stateless `2026-07-28` clients (Claude Code 2.1.x) are now served correctly on both `/mcp` and `/rpc`.
- New MCP E2E cases cover the upgrade in both directions: demo tools absent from `tools/list`, `ping` returns an empty object, bare tool-name calls and `getSessions` are rejected, and `parameterValues` schema enforcement.
- Voltaic 2.2.1 behavior changes picked up by the MCP servers: sessions are server-assigned only -- a handshake-era client must `initialize`, then send the returned `Mcp-Session-Id` (and `notifications/initialized`) before `tools/list` or `tools/call`; a request without an initialized session is rejected, and client-chosen session ids are never adopted. Tool input-schema violations and handler exceptions are now tool results with `isError: true` instead of JSON-RPC errors (`-32602` and friends). Armada enables `IncludeToolExceptionMessages` on both the HTTP and stdio MCP servers so handler error messages (for example "captain not found") still reach the agent instead of Voltaic's generic "internal error" text. A missing `Accept` header on `/mcp` now counts as `*/*`. Armada's own MCP clients (the API-endpoint runtime's `McpToolClient` and the captain tool-catalog probe) already performed the full handshake and are unaffected.
- PolyPrompt 3.x splits each provider client into one client per capability. `ModelEndpointClientFactory` now exposes `CreateCompletion` (chat/tool-chat, used by the API-endpoint runtime and Inference validation), `CreateEmbedding` (used by Embedding validation), and `Create`, which returns the client matching the endpoint's kind as a `ClientBase` (used by health checks). Per-call tool-chat model overrides move to `ToolChatRequest.Options.Model`.
- Spectre.Console.Cli 0.57 made `AsyncCommand<T>.ExecuteAsync` public; every Helm command override was updated to match.
- Test updates: MCP E2E suites now perform the real `initialize` / `Mcp-Session-Id` / `notifications/initialized` handshake on `/rpc`, assert `isError` tool results for schema violations and handler failures, and probe the `/mcp` Accept check with an explicit non-matching `Accept`. The E2E fixture now waits for the MCP listener (GET `/` health check) as well as REST before running suites, fixing a startup race that surfaced as "connection refused". New factory cases cover kind-based dispatch, the Voyage AI embedding client, and rejection of Anthropic embedding / Voyage AI completion clients. The API-endpoint runtime's fake clients implement the PolyPrompt 3 `*CoreAsync` extension points.

### Documentation
- Docs: the Docker settings file is mounted at `/app/data/settings.json` (OPERATIONS, DOCKER, DOCKERHUB_README said `armada.json`), current compose excerpts and ports, retention settings, Harbor install and settings keys, 1.0.0 examples, and the macOS signing and notarization checklist in BUILDING_INSTALLERS.md.
- Docs audit (W7.1): user docs checked against the frozen 1.0 surface and code. TESTING.md describes the real runner (`--suites`, `--db-*`, `--results`, reflection-discovered suites, `ARMADA_TEST_SUITES`, suite id naming, the `TestTemp` sandbox, stub runtimes, host independence); SCHEDULING.md gives the 10 s heartbeat default and cleanup cadence, uses `armada mission create --priority` (`armada go` has no `--priority`), and states that `AllowedPersonas` is a hard filter; TUNNEL_PROTOCOL.md, TUNNEL_OPERATIONS.md, and PROXY_API.md say the Admiral serves only `armada.http.request` and `armada.ws.*` (others return `404 unsupported_method`) and list the proxy's real routes; README lists the eight FullPipeline stages and the 60-minute planning inactivity default; the orchestrator guides use `dotnet tool install -g Armada.Helm`, each runtime's real default flags and the per-captain `autoApprove` switch, Codex's `config.toml`, and the clients `armada mcp install` configures; GETTING_STARTED has the full CLI list, 146 MCP tools, the Docker compose path, and admin-only shutdown; MCP_API.md shows `ErrorCode` on every tool error and camelCase settings keys; REST_API.md's authorization matrix and endpoint summary match the surface (all 351 routes); WEBSOCKET_API.md documents planning-session events. Em dashes and other non-ASCII typography removed from the root and docs/ Markdown (except docs/DOCKER.md); every relative link and anchor resolves.
- README: a Terminal UI section with 120x40 text captures (login, Ask Armada, Home, Missions, Approvals) in `docs/tui-screens`, rendered by the `Tui.ReadmeFrames` suite.
- Docs: `docs/CAPTAINS.md` (captain support matrix), `docs/OPERATIONS.md` (operations guide), `docs/RELEASING.md` (release checklist).
- Pre-release documentation pass: the README, GETTING_STARTED, FAST_TRACK_SETUP, DOCKERHUB_README, BUILDING_INSTALLERS, SECURITY, contributor docs (CLAUDE.md, AGENTS.md), and docs/ were checked against the 1.0.0 code: commands and flags, settings and defaults, routes, image names and ports, links and anchors.
- API references re-verified for 1.0.0: REST_API.md documents all 351 routes with a permission line each and about 75 missing model fields; WEBSOCKET_API.md matches all 59 commands and 65 events; MCP_API.md matches all 146 tools by name and arguments; PROXY_API.md gains settings, login proof, and relay errors. The Postman collection covers all 351 routes in folders that mirror REST_API.md.
- Orchestrator guides and INSTRUCTIONS_FOR_* match what `armada mcp install` writes per client, the registered MCP tools, the mission status set, loopback-only unauthenticated MCP, and mission-scoped tokens; the six INSTRUCTIONS files share identical common text. Feature guides (personas, pipelines, scheduling, merging, backlog, Ask Armada, delivery) are corrected against the code.
- Ops docs: Harbor disconnect recovery and dock affinity, Harbor link authentication, a 0.9.x to 1.0.0 upgrade checklist, Docker split mode, `docker/update.sh`, release steps that match `build-all.sh` and `publish-server`, and 1.0.0 test totals.

---

## v0.9.0

Focus: stickiness and reliability -- making Armada a daily driver through per-project customization, while eliminating the stuck-dock and dangling-handoff failure modes and hardening the orchestrator for multi-instance operation.

### Inbox MCP tool + broader "needs you" coverage
- Added an `inbox` MCP tool so agent harnesses can answer "is there anything waiting on me / that needs my attention / any action items from Armada?". It returns the same consolidated attention list as the dashboard's Needs You and the `armada inbox` CLI (REST: `GET /api/v1/inbox`), with counts and per-item kind/severity/title/detail/entity/href.
- Broadened the inbox definitions beyond missions + stalled captains to cover the full human-in-the-loop / human-out-of-the-loop set: missions in Review, landing-failed and failed missions, **failed merges**, **deployments pending approval**, **failed/verification-failed deployments**, and stalled captains. Purely informational events (completions, normal progress) are excluded.
- Documented in MCP_API.md (with the kind/severity table) and added the tool to every `INSTRUCTIONS_FOR_*` orchestrator reference.

### Scheduling admission

- Serialize vessel gates per vessel, then shared global/runtime/endpoint/captain claims with a fixed lock order. Both waits are bounded; timed-out requests retry on the next cycle and increment `armada.admission.lock_timeouts` by gate. Idle registry entries are removed, and neither lock is held while provisioning docks or launching processes.
- Spread equivalent work across eligible captains with fewer occupied slots while preserving explicit captain selection, persona preferences, priority classes and tier routing. Add lock isolation/cleanup and 200-mission mixed-limit regression coverage.

### Waiting diagnostics and remedies

- Share running branch/broad-scope safety decisions between dispatch and waiting diagnostics, and reuse the exact runtime/endpoint admission filter. A free captain behind a saturated runtime or endpoint now reports `RuntimeMissionLimit` or `EndpointMissionLimit`; disabled, unhealthy and circuit-broken endpoints report `EndpointUnavailable`.
- Add bounded `Advice` next steps to REST mission reads and MCP `mission_status`. Suggestions use occupied capacity, preserve running work after a limit reduction, never suggest unlimited or exceed hard ceilings, and suggest adding CLI captains instead of raising their parallelism. Readers without global-admin privileges receive explanation text without configuration actions.
- Show compact next steps in the Dashboard's waiting card, with direct links into existing vessel/captain/endpoint edit forms. Mobile and TUI display the same explanations. Existing breadcrumbs and card spacing are retained. Advice links match the action buttons’ height, and the captain detail editor now uses the same modal sizing as the Captains list editor.

### Dashboard navigation consolidation
- Regrouped the dashboard from ~35 nav destinations across 6 sections to ~13 workflow-grouped destinations, without removing any capability: every folded page is reachable as a tab, a filter, the notification bell, or the command palette, and every old route redirects.
- Ask Armada is now a standalone top-level nav item directly under Dashboard (the primary workflow interface), also reachable via a new Cmd/Ctrl+K command palette.
- New shared primitives: a URL-synced `Tabs` component, a top-bar `NotificationBell` (replacing the standalone Notifications page, which now redirects to Needs You), and the command palette.
- Consolidated surfaces: `Configuration` (Workflow Profiles, Project Profiles, Skills, Personas, Pipelines, Prompts, Playbooks), `Activity` (History, Requests, Events, Signals via a source filter, preserving the request inspector), `Delivery` (Deployments, Environments, Releases, Incidents, Checks, Runbooks), `Vessels` (Fleets and Workspace folded in), `Captains` (Docks tab), `Missions` (Voyages and Merge Queue tabs), and `Dispatch` (Backlog intake tab). Doctor moved to a Server > Diagnostics tab. Sidebar widened to 220px.

### Project profiles (foundation)
- Added the `ProjectProfile` entity (`ppf_`): a scoped aggregate (Global -> Fleet -> Vessel) that binds a project's pipeline, workflow profile, per-persona prompt overrides (`PersonaOverride`), and skills in one place, resolved with the same vessel/fleet/global precedence as workflow profiles
- `ProjectProfileService` validation and layered resolution; full REST CRUD under `/api/v1/project-profiles` (plus `/enumerate`, `/validate`, `/resolve/vessels/{vesselId}`) and MCP `enumerate` support for `project_profiles`
- Persisted across SQLite, PostgreSQL, MySQL, and SQL Server (schema migration 45)

### Layered persona resolution + diff preview
- Per-project persona overrides now take effect at dispatch: `MissionService` resolves the vessel's project profile and applies the matching `PersonaOverride` (swap the persona's prompt template and/or append per-project instructions) when building mission instructions -- best-effort, so a profile lookup never blocks dispatch
- Added `GET /api/v1/project-profiles/{id}/persona-preview/{persona}` returning the base and effective (override-applied) persona prompt, so the dashboard can render a live before/after diff (`PersonaPromptPreview`)
- Dashboard: Project Profiles list + detail pages, including the persona-override editor and the live base-vs-effective persona prompt diff

### Skills directory
- Added the `Skill` entity (`skl_`): a tenant-scoped directory of reusable, categorized, editable capability snippets, persisted across all four database providers (schema migration 46)
- Project profiles attach skills by id or name; `MissionService` injects the resolved skill content into mission prompts as a Skills section (best-effort)
- REST CRUD under `/api/v1/skills` (+ `/enumerate`) and MCP `enumerate` support for `skills`; dashboard Skills list + detail pages
- Editable expectations: persona output contracts remain editable via prompt templates, and per-project expectations are expressible through `PersonaOverride` additional instructions

### Visual pipeline builder + live run-mode
- Pipeline detail now shows a visual left-to-right stage flow (persona cards with review-gate and optional badges) alongside the existing low-code stage editor
- Live run-mode: dispatch a voyage that runs a pipeline against a chosen vessel directly from the pipeline page, then jump to the voyage to watch it

### Ask Armada (captain-backed conversational control)
- Ask Armada is now a real captain-backed chat, not a fixed intent layer: it dispatches each turn to a live captain over that captain's CLI runtime (Claude Code, Codex, Gemini, Cursor, Mux, or OpenCode), so the assistant can actually reason about and act on fleet state through the captain's Armada MCP tools rather than pattern-matching a fixed question set
- Per-turn telemetry in an `(i)` popover: time-to-first-token, streaming duration, tokens/sec, and completion/total token counts, sourced from real captain output via a shared `ChatTurnMetricsBuilder` (replacing the earlier wildly-inflated whole-context token estimates)
- Real streaming: Claude Code turns stream token-by-token via `stream-json` output; Mux protocol events are parsed and stripped from the transcript; Codex (which cannot token-stream from `exec`) shows an explicit non-streaming notice instead of appearing hung
- Replies stream to the browser over the Watson WebSocket, render Markdown, surface live tool-call activity, and show rotating waiting messages instead of a static "Thinking..."; optional show-thinking, an editable Ask Armada system prompt, and a Stop button to abort a turn
- Reliability: correctly detects a missing Armada MCP connection, and loads MCP servers for headless Mux so Ask Armada can call tools; a Clear-conversation control (trash icon beside Send) with a confirmation modal
- REST `POST /api/v1/ask`; Ask Armada is a standalone top-level nav destination

### Planning sessions unified with Ask Armada
- The planning Current Session chat now mirrors the full Ask Armada experience: the same reusable chat component, per-turn `(i)` metrics, Markdown rendering, tool-call activity, Stop button, and streaming (Claude Code planning turns stream token-by-token; Mux protocol events are stripped from the transcript)
- Recent Sessions is collapsible with a per-row action menu and a Delete All control (confirmation modal); Clear conversation moved to a trash icon beside Send with its own confirmation; the whole Current Session card is pinned so the transcript no longer scrolls the page
- Mission execution is explicitly non-streaming again: token streaming is used only in Ask Armada and Planning when the user opts in, never during mission runs

### Agent runtimes
- Added the OpenCode runtime (`opencode`) as a first-class captain, wired through `AgentRuntimeFactory`, with its failure-handling, admission, and auto-land cores brought to parity with the other runtimes
- Per-captain reasoning effort: an effort level stored on the captain is translated per runtime (Claude thinking tokens, Codex `model_reasoning_effort`, Mux `--effort`, OpenCode `--variant`)
- Model-tier routing for dispatch: missions can be routed to captains by model tier
- Prompt delivery hardened on Windows: the five CLI runtimes (Claude Code, Codex, Gemini, Cursor, OpenCode) now deliver the prompt on stdin instead of as a command-line argument, fixing multi-line prompts being truncated at the first newline by the npm `.cmd` wrappers
- `armada mcp install` now detects and configures Mux alongside Claude Code, Codex, Gemini, and Cursor

### Vessel context building
- Vessels gained a Build Context / Refine Context action: launch a chosen captain to write (or refine) the vessel's Model Context from a seeded, editable `vessel.build_context` prompt template plus optional operator notes, provisioning and reclaiming a dock for the run; the result is saved to the vessel's Model Context field
- Vessel row-click now opens the full Edit Vessel modal (the previous read-only detail modal was removed for that path)

### Background jobs
- Added the background-jobs feature end to end (fork-parity): a durable job entity with its own state machine, persisted across all four database providers, surfaced through a dashboard Jobs page

### Fork-parity reliability and delivery edges
- Vessel auto-land predicate + UI and captain quarantine types (backend + four-driver persistence), including MCP auto-land arguments and an un-quarantine path
- Resource-admission wiring and cross-runtime node reuse for launch scheduling
- Readable runtime logs and git anchors surfaced in the mission brief
- Objective-link parity for MCP dispatch so dispatched work stays tied to its objective
- Captured merge-conflict file lists on landing retry so the operator sees exactly what to fix

### Readable mission logs
- Mux writes per-token JSONL during a run; the mission log endpoint now renders that stream into a readable transcript instead of returning raw one-token-per-line JSON

### Operator experience
- Cross-platform `factory-reset` scripts for Windows, Linux, and macOS that stop the running server (escalating to a forced kill and verifying it exited) before wiping state, so a reset can no longer delete the database out from under a live server
- Setup wizard: Vessel and Captain steps sized to the viewport with pinned step actions (no scrolling to reach the register button), the wizard now reappears on an empty deployment even after a prior setup completed, and finishing the wizard lands on the Missions page
- A shared loading indicator is shown while lazy-loaded pages resolve, replacing the transient blank screen
- Mission History chart renders finished captain-work bars (work produced, PR open, testing, review, complete) in green

### Merge-queue cleanup tools
- Added `delete_merge` (delete a single terminal merge-queue entry) and `purge_merge_queue` / `purge_merge_entry` / `purge_merge_entries` (bulk-purge terminal entries, optionally filtered by vessel and status), leveraging the existing branch-cleanup path -- closing the gap with the mission and voyage purge tools

### In-browser dock terminal
- `WorkspaceService.ExecAsync` runs a shell command in a vessel's working tree (cross-platform: cmd.exe on Windows, /bin/sh elsewhere), bounded by a timeout that kills the whole process tree, with captured stdout/stderr and output caps
- REST `POST /api/v1/workspace/vessels/{vesselId}/exec` (tenant administrators only); dashboard Terminal panel on the Workspace page with command history; one-click open into a vessel workspace via the existing picker

### In-app review + diff
- `WorkspaceService.GetDiffAsync` returns a unified git diff of the working tree against HEAD (optionally scoped to one path); REST `GET /api/v1/workspace/vessels/{vesselId}/diff`
- Dashboard: a Review Diff panel on the Workspace page (line-colored unified diff) that, together with the existing file browser and changes list, completes in-app review
- Hardening: every workspace git invocation is now bounded by a 30s timeout that kills the process tree, and disables the pager and credential prompts, so a wedged git can no longer hang the diff/changes/status endpoints

### Needs-you inbox
- Added `InboxService`, a consolidated "needs you" inbox aggregating everything awaiting a human decision -- missions in review (overdue ones flagged critical), failed landings, failed missions, and stalled captains -- ordered most-urgent first with deep links
- REST `GET /api/v1/inbox`; dashboard "Needs You" page under Operations with severity counts and one-click navigation
- Monitoring and the flight recorder are served by the existing mission-history chart and event feed plus the Prometheus/Grafana telemetry stack added earlier in this release

### SDK and CLI propagation
- `ArmadaApiClient` (C# SDK) gained typed methods for project profiles, skills, the Ask assistant, the needs-you inbox, and the workspace terminal/diff endpoints
- Helm CLI gained `armada inbox` (with `--critical`) and `armada ask "<question>"` commands

### Landing retry conflict capture
- Added `IGitService.GetConflictedFilesAsync` (git diff --name-only --diff-filter=U) to list unmerged paths
- When `RetryLandingAsync` fails, the mission's failure reason now records the exact conflicting file list so the operator knows what to fix

### Maintainability
- Centralized four scattered inline mission-status checks in AdmiralService/CaptainService onto `MissionStateMachine.IsTerminalOrPostWork`, fixing a divergence where a recovery failure could fail a mission whose work already existed

### Per-step captain selection
- A persona now carries a default (preferred) captain (`Persona.DefaultCaptainId`). At dispatch, each pipeline step is pre-filled with that captain and an optional fallback tier; the choice applies to every mission of the persona in the voyage, fan-out included, via a per-voyage override (`Voyage.CaptainOverridesJson`) plus per-mission resolution (`Mission.RequestedCaptainId`)
- Assignment honors the preferred captain when it is idle (bypassing the `AllowedPersonas` fence), falls back to an idle captain at or above the fallback tier when it is busy (lowest eligible tier wins), routes normally when the preferred captain was deleted, and leaves the mission Pending when nothing satisfies the tier -- reusing the existing capability-tier routing
- Startup migration 55 adds `personas.default_captain_id`, `missions.requested_captain_id`, and `voyages.captain_overrides_json` across SQLite, PostgreSQL, MySQL, and SQL Server
- REST persona create/update and dispatch, and the MCP `create_persona` / `update_persona` / `dispatch` tools, accept `defaultCaptainId` and per-persona `captainAssignments` (with invalid-captain validation); mission reads expose both `requestedCaptainId` and the actual `captainId`
- Dashboard: a Default Captain picker on persona detail, per-step preferred-captain and fallback-tier pickers on Dispatch, a Preferred vs. Actual captain (with a "fell back to tier" indicator) on mission detail, capability-tier badges on the Captains table, and a capability-tier step in the setup wizard for out-of-the-box routing. See [docs/CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md)

### Reliability
- Fixed stall detection: the process-liveness loop now refreshes a separate liveness timestamp instead of the output heartbeat, so a live-but-silent agent is still detected as stalled; added a configurable max-mission-runtime backstop for runaways
- Cross-platform process supervision: agent subprocesses are killed on Admiral shutdown, and PID-identity verification (via process start time) prevents a recycled PID from leaving a captain stuck Working
- Dangling pipeline handoffs (WorkProduced with an unprepared downstream stage) are re-driven automatically each health cycle
- Review-timeout watchdog releases the captain a forgotten review was pinning (mission and dock preserved for the reviewer); enforced global MaxConcurrentMissions ceiling
- Non-destructive dock repair and unstick operator tools (REST + MCP)
- Merge queue: background driver so entries land without a manual trigger, hard timeouts on git/test subprocesses (no more queue freeze), and multi-instance-safe processing via a durable coordination lease
- Centralized, tested mission state machine (single authoritative transition table + classifiers)

### Data
- Schema migration 44 across SQLite, PostgreSQL, MySQL, and SQL Server: dock state/lease, captain process-liveness, mission review deadline, merge-entry retry/lease, and a durable coordination-lease table; deterministic SQLite foreign-key enforcement

### Testing
- Migrated the entire test suite (~2,100 cases) to the runner-agnostic Touchstone framework: a shared descriptor library run by a console/CLI runner, an xUnit adapter, and an NUnit adapter, with reflection-based discovery and per-suite server isolation for end-to-end tests

### Cross-provider database parity
- The database test suite now runs against every supported provider from one configurable harness (`--db-type/--db-host/--db-port/--db-user/--db-pass/--db-name`, or the matching `ARMADA_TEST_DB_*` variables): SQLite in-process, and PostgreSQL/MySQL/SQL Server against a throwaway database. To keep the identical suite fast on the servers, the migrate-and-seed is paid once per run and each case resets a shared database (truncate + re-seed) instead of re-migrating. Added `scripts/{common,linux,macos,windows}/run-db-parity-tests` to run the whole matrix with one command
- Running the full suite against the server providers for the first time surfaced and fixed three real driver bugs the SQLite-only tests never exercised: UTC timestamps were read back shifted by the host's timezone offset on PostgreSQL and MySQL (interpreted as local instead of UTC); MySQL additionally lost sub-second precision on every timestamp read (round-tripped through a fractional-second-less string); and deleting a captain referenced by a signal threw a foreign-key error on SQL Server (the null-on-delete that PostgreSQL does at the DB level was missing). The full Database suite now passes on SQLite, PostgreSQL, MySQL, and SQL Server

### Observability
- OpenTelemetry telemetry export (opt-in via `telemetry` settings): the Admiral hosts an OTel pipeline that exports reliability metrics to an OTLP collector, an in-process Prometheus scrape endpoint, and/or Loki; the core libraries emit through the base class library and take no telemetry-framework dependency
- Reliability counters under the `Armada` meter (stalls, recoveries, mission failures, runaway force-fails, overdue reviews, handoff re-drives, dock provision/reclaim, merge-queue processing)
- Docker stack ships Prometheus, Loki, and Grafana services with pre-provisioned datasources and an "Armada Reliability" dashboard; see [docs/TELEMETRY.md](docs/TELEMETRY.md)

### Dependencies
- Updated all dependencies, including the breaking Voltaic 0.6.0 MCP API (RpcParameters-based tool registration) and Watson 7.1.0

## v0.8.0

Focus: backlog-first delivery management.

### Backlog and Objectives
- Added normalized first-class objective storage with ranked backlog metadata, lifecycle fields, source lineage, and continued `objective.snapshot` event emission
- Added backlog alias REST routes, ranked reorder support, dashboard/.NET client request models, and MCP backlog CRUD plus reorder aliases
- Added objective refinement sessions and transcript messages with explicit captain selection, captain availability checks, summary generation, apply-to-objective support, and server startup wiring

### Delivery Lineage
- Added automatic objective linkage through deployment and incident create/update flows, including inference from linked release, mission, voyage, and deployment context
- Added deployment and incident objective-link helpers so the same objective remains the record of truth as work moves from release into rollout and response

### Release and Migration
- Bumped shared product/package metadata to `0.8.0` across .NET, Helm, dashboard, Postman, and current-version API/documentation surfaces
- Added versioned `v0.7.0 -> v0.8.0` migration handoff scripts with backlog/objective and refinement table guidance for all supported backends
- Updated schema/version verification coverage for the new backlog schema baseline

---

## v0.7.0

Focus: remote access.

### Remote Access
- Added an experimental outbound remote-control tunnel foundation in `Armada.Server`
- New `RemoteControl` settings are persisted in `settings.json` and exposed through `GET/PUT /api/v1/settings`
- Health and status responses now expose `RemoteTunnel` telemetry including state, instance ID, latency, and last error
- React dashboard, legacy dashboard, and `armada status` now surface remote tunnel configuration and live state
- Added request/response handling and server event forwarding on the tunnel contract
- Added `Armada.Proxy` with websocket tunnel termination, instance summaries, recent-event inspection, and live `armada.status.snapshot` / `armada.status.health` forwarding
- Added focused tunnel-backed remote inspection routes for recent activity, missions, voyages, captains, logs, and diffs
- Added bounded tunnel-backed management routes for fleets, vessels, voyages, missions, and captain stop
- Added a proxy-hosted remote operations shell at `/` for mobile-first remote triage, fleet and vessel management, voyage dispatch, mission editing, and captain control
- Added `docs/TUNNEL_PROTOCOL.md`, `docs/PROXY_API.md`, and `docs/TUNNEL_OPERATIONS.md` for the shipped tunnel and proxy contract

### Runtime and Hosting
- Updated the embedded server stack to Watson Webserver 7 for both HTTP and WebSocket handling
- Removed the standalone `WatsonWebsocket` dependency in favor of Watson 7's built-in WebSocket capability
- Fixed interactive server startup so `update.bat` and normal foreground launches no longer hang on startup handoff

### Dashboard and UX
- Reworked the setup wizard into a contained first-run workflow that uses dispatch directly instead of sending users into separate dashboard pages
- Expanded server settings with remote tunnel controls, MCP client references, system path inspection, database backup actions, and clearer hover guidance
- Added press-and-hold reveal controls for remote-control secrets and other protected login/setup inputs
- Added a full playbook management surface in the dashboard with list, detail, editing, delete, and ordered selection UX on voyage dispatch flows
- Added explicit success and warning toast feedback across dashboard mutation flows so save, delete, cancel, stop, and update actions acknowledge completion visibly
- Added a first-class `Workspace` experience with vessel-aware file browsing, editing, search, git status, context curation, and direct planning/dispatch handoff
- Added `System > Requests` and `System > API Explorer` so captured REST traffic, OpenAPI-backed live execution, and replay all live inside the Armada dashboard
- Added a first-class `Delivery` section in the dashboard for workflow-profile management, structured check-run inspection, and release drafting/detail flows
- Added first-class `Operations > Objectives`, `Delivery > Environments`, `Delivery > Deployments`, `Activity > Incidents`, and `System > Runbooks` dashboard surfaces for scoping, rollout, incident response, and guided operational execution
- Added `Activity > History` with saved views and export so cross-entity delivery memory spans objectives, planning, dispatch, checks, releases, deployments, incidents, events, merge activity, and request history

### Playbooks
- Added tenant-scoped markdown playbooks with CRUD across REST, MCP, proxy remote management, dashboard, CLI, SDK, and Postman
- Voyages and standalone missions can now carry ordered playbook selections with per-selection delivery mode: `InlineFullContent`, `InstructionWithReference`, or `AttachIntoWorktree`
- Mission dispatch now snapshots selected playbooks and injects them into mission instructions with resolved path metadata when file-based delivery is requested
- Added playbook persistence tables and schema migration support for SQLite, PostgreSQL, SQL Server, and MySQL
- Added reproducible mission-time storage of playbook filename, markdown content, selection order, and resolved delivery mode so later playbook edits do not rewrite historical execution context
- Added dashboard selection tooling that scales to larger playbook libraries through filtering, batch add/remove, and explicit ordering controls instead of one-card-per-playbook dispatch UI

### Internationalization
- Added a dashboard locale runtime, translation catalog, and persistent language selection available from login and the authenticated shell
- Added initial translations for English, Spanish, Simplified Chinese, Traditional Chinese, Cantonese, Japanese, German, French, and Italian
- Localized shared shell surfaces including login, pagination, notifications, setup wizard flows, and server/settings management views
- Expanded route-level coverage across list, detail, admin, and setup flows so Spanish no longer falls back to English on common table headers, filters, actions, and confirmations
- Routed legacy dashboard confirms, alerts, toasts, pagination affordances, and key static view copy through the shared i18n runtime so non-React surfaces honor the selected locale
- Added locale-aware date, time, and number formatting for dashboard runtime data
- Extended localization coverage to newer operational pages and shared controls so the playbook, dispatch, and administrative flows follow the same runtime and persistence model as the rest of the dashboard

### Planning, Runtimes, and API Tooling
- Added planning-session REST endpoints for list, create, transcript detail, message turns, summarize-to-dispatch, direct dispatch, stop, and delete flows
- Added persistent request-history capture, summaries, scoped delete flows, and replay metadata across SQLite, PostgreSQL, SQL Server, and MySQL
- Added Mux captain runtime integration, Mux endpoint/config support on captains, and runtime helper APIs for saved endpoint discovery
- Added live OpenAPI publishing at `/openapi.json` and `/swagger` to back the dashboard API Explorer and external tooling

### Delivery Workflows
- Added workflow profiles as first-class vessel/fleet delivery recipes for lint, build, unit test, integration test, e2e test, package, publish artifact, release versioning, changelog, deploy, rollback, smoke-test, and health-check flows
- Added workflow-profile validation, scope-aware default resolution, and required secret/config reference declarations across SQLite, PostgreSQL, SQL Server, and MySQL
- Added workflow-profile CRUD, validation, resolve, and enumerate APIs plus `ArmadaApiClient` support and dashboard list/detail/edit flows
- Added vessel readiness, setup-checklist onboarding, and typed workflow-input preflight across Workspace, vessel detail, Planning, Dispatch, and Checks
- Added structured check runs with durable status, timings, logs, artifacts, parsed test/coverage summaries, compare-to-previous-run analysis, retry, branch/commit metadata, and mission/voyage/release linkage
- Added check-run execute/import/read/retry/delete/enumerate APIs, dashboard list/detail flows, and launch hooks from Workspace, vessel detail, mission detail, voyage detail, and release detail
- Added first-class release records with version inference, draft/candidate/shipped state, artifact aggregation, linked work, and refreshable derived notes
- Added first-class objective records with linked vessels, planning sessions, voyages, checks, releases, deployments, incidents, and acceptance criteria
- Added first-class environments and deployments with approval, verification, rollback, request-history evidence, and default-environment seeding on startup
- Added first-class incidents, hotfix handoff, and playbook-backed runbooks with execution history
- Added optional server-global `GitHubToken` configuration plus per-vessel `GitHubTokenOverride` fallback with write-only update semantics, request-history redaction, and `hasGitHubTokenOverride` read models across REST, MCP, WebSocket, and dashboard surfaces
- Added pull-based GitHub delivery integration for objective import from issues or PR scope, GitHub Actions sync into structured checks, and GitHub PR review/check evidence on mission and release detail surfaces
- Added MCP enumeration support for `workflow_profiles`, `check_runs`, `releases`, `objectives`, `deployments`, `incidents`, `runbooks`, and `runbook_executions`
- Added MCP delivery and operations tools for `run_check`, `get_check_run`, `retry_check_run`, `create_release`, `get_release`, `create_objective`, `get_objective`, `create_deployment`, `get_deployment`, `approve_deployment`, `verify_deployment`, `rollback_deployment`, `get_runbook`, `get_runbook_execution`, and `start_runbook_execution`
- Added WebSocket delivery and operations events for `check-run.changed`, `objective.changed`, `deployment.changed`, `deployment.progress`, `environment.health`, and `approval-needed`

### Release and Docs
- Updated shared release metadata, docker tags, Postman examples, REST docs, MCP docs, and WebSocket docs to reflect the shipped objective, environment, deployment, incident, runbook, and history surfaces
- Promoted the shipped remote-management guide into `docs/REMOTE_MGMT.md` and archived the earlier planning doc
- Added no-op `v0.6.0 -> v0.7.0` migration scripts to reflect the release even though no database schema change is required
- Updated README and operator docs for the new playbook lifecycle, delivery modes, workflow profiles, readiness/onboarding, structured checks, releases, history, remote playbook management flows, workspace, request-history, planning-session, Mux, and internationalized dashboard behavior
- Expanded database, automated, MCP, WebSocket, request-history, and dashboard Vitest coverage around workflow profiles, checks, releases, and history

---

## v0.5.0

Focus: dispatch and pipeline stability.

### Dispatch and Pipeline Stability
- Hardened architect-to-worker handoff behavior, mission status freshness, branch cleanup, worktree cleanup, and landing paths
- Improved mission and voyage telemetry so active work reports current state more reliably
- Tightened dock/worktree safety to prevent dirty fresh docks and stale branch leakage

### Captains and Runtime Selection
- Added optional `Model` on captains across SQLite, MySQL, PostgreSQL, and SQL Server
- Captain model selection is exposed through dashboard, REST, MCP, and Postman examples
- Runtime launches now pass the configured model where supported, otherwise the runtime chooses its default
- Captain create/update now validates configured models before saving and returns a user-facing error when the model is invalid or unavailable

### Missions and Pipeline Reliability
- Added `TotalRuntimeMs` on missions, surfaced in API responses and the mission detail dashboard
- Mission create/update now touch parent voyage `LastUpdateUtc` so active voyages report fresh status
- Architect handoff text now strips trailing `[ARMADA:*]` control markers before passing instructions downstream
- Worktree creation now fails fast if a fresh dock is dirty, preventing unrelated tracked-file contamination
- Dock and mission branch cleanup was hardened across no-op landing and published-server worktree reclamation paths

### Git and Landing
- Worktree branch creation now creates the branch ref before attaching the worktree and keeps existing-branch docks on the named branch
- Merge handling now retries with `--allow-unrelated-histories` when needed
- Diff capture now falls back cleanly when there is no merge base instead of producing an empty snapshot
- Architect-only branches are cleaned up after successful fan-out instead of lingering indefinitely

### Dashboard and Docs
- Captain detail now supports editing and displaying the configured model
- Mission detail now uses a four-column layout and shows total runtime
- Login secret inputs now support a press-and-hold reveal control
- Dispatch page no longer shows the redundant detected-task UI or stale task-splitting guidance
- README, REST API, MCP API, compose.yaml, and release metadata are updated for `v0.5.0`

---

## v0.4.0

### Personas and Pipelines
- Added personas: named agent roles (Worker, Architect, Judge, TestEngineer) with custom persona support
- Added pipelines: ordered sequences of persona stages (WorkerOnly, Reviewed, Tested, FullPipeline) with custom pipeline support
- Pipeline resolution: dispatch param > vessel default > fleet default > WorkerOnly
- Architect stage special handling: parses [ARMADA:MISSION] markers to create multiple Worker missions
- Stage handoff: injects prior stage output (agent stdout + diff) into next stage description
- Persona-aware captain routing: AllowedPersonas and PreferredPersona on captains
- Mission dependency chain: DependsOnMissionId gates assignment until predecessor completes

### Prompt Templates
- Every prompt is now template-driven and user-editable (18 built-in templates)
- Categories: mission, persona, structure, commit, landing, agent
- Dashboard two-column editor with parameter reference panel
- MCP tools: get/update/reset_prompt_template
- REST endpoints: /api/v1/prompt-templates CRUD

### Dashboard
- Personas, Pipelines, Prompt Templates pages
- Pipeline dropdown on Dispatch, Voyage Create, Vessel, Fleet
- Mission detail: persona badge, depends-on link, failure reason display
- Captain detail: AllowedPersonas, PreferredPersona fields
- Vessel edit: 95% width, 3-column layout
- Log viewer: LIVE/DONE indicators, follow mode
- Toast notifications instead of layout-shifting banners
- Consistent CopyButton component across all pages
- Version display on login and sidebar

### Infrastructure
- Schema migrations 19-23 across SQLite, MySQL, PostgreSQL, SQL Server
- FailureReason field on missions (surfaced in dashboard)
- Vessel deletion cleanup: cancels missions, deletes docks, bare repo
- Empty repo auto-seed: creates README.md on first dispatch to empty GitHub repo
- Process.Dispose on agent exit to release Windows directory handles
- Crash logging: AppDomain.UnhandledException + TaskScheduler.UnobservedTaskException
- Case-insensitive email login
- CLAUDE.md auto-gitignored in worktrees

### API
- 11 new MCP tools (persona, pipeline, prompt template CRUD)
- 17 new REST endpoints
- 12 new WebSocket commands
- enumerate supports personas, prompt_templates, pipelines
- dispatch accepts pipelineId and pipeline (name) parameters
- Voyage status considers LandingFailed, WorkProduced, PullRequestOpen as terminal

### Documentation
- PIPELINES.md: complete implementation reference
- PERSONAS_GUIDE.md: user-facing guide
- TESTING_PIPELINES.md: 6 end-to-end test examples
- OLLAMA_AS_CAPTAIN.md: implementation plan for Ollama runtime
- VLLM_AS_CAPTAIN.md: implementation plan for vLLM runtime

---

## v0.3.0

### Added

- **Multi-tenant support** -- all operational data (fleets, vessels, captains, missions, voyages, docks, signals, events, merge entries) is scoped by tenant
- **Tenant, user, and credential models** -- `TenantMetadata` (`ten_` prefix), `UserMaster` (`usr_` prefix), `Credential` (`crd_` prefix)
- **Bearer token authentication** -- 64-character random alphanumeric tokens linked to a specific tenant and user, sent via `Authorization: Bearer <token>` header
- **Encrypted session tokens** -- AES-256-CBC self-contained tokens with 24-hour lifetime, sent via `X-Token` header. No server-side session storage required
- **Authentication endpoints** -- `POST /api/v1/authenticate`, `GET /api/v1/whoami`, `POST /api/v1/tenants/lookup`
- **Onboarding endpoint** -- `POST /api/v1/onboarding` for self-registration (gated by `AllowSelfRegistration` setting)
- **Tenant CRUD endpoints** -- `GET/POST/PUT/DELETE /api/v1/tenants` (admin only, with self-read for non-admins)
- **User CRUD endpoints** -- `GET/POST/PUT/DELETE /api/v1/users` (admin only, with self-read for non-admins)
- **Credential CRUD endpoints** -- `GET/POST/PUT/DELETE /api/v1/credentials` (admins: all; non-admins: own credentials)
- **Admin vs non-admin access patterns** -- three-tier authorization: `NoAuthRequired`, `Authenticated`, `AdminOnly`
- **Default data seeding** -- on first boot, creates default tenant, user (`admin@armada` / `password`), and credential (bearer token `default`)
- **React dashboard** -- standalone React dashboard (`Armada.Dashboard`) as a separate deployment option for Docker/production
- **Docker Compose with dashboard** -- `compose.yaml` runs `armada-server` and `armada-dashboard` containers together
- **SQL Server support** -- added SQL Server as a database backend option alongside SQLite, PostgreSQL, and MySQL
- **`AllowSelfRegistration` setting** -- controls whether `POST /api/v1/onboarding` is enabled (default: `true`)
- **`SessionTokenEncryptionKey` setting** -- AES-256 key for session token encryption (auto-generated if not provided)

### Changed

- All REST API endpoints now require authentication (except health check, authenticate, tenant lookup, onboarding, and dashboard routes)
- All operational database queries are tenant-scoped for non-admin users
- Admin users see all data across all tenants
- CORS headers now include `Authorization` and `X-Token` in `Access-Control-Allow-Headers`

### Deprecated

- **`X-Api-Key` header** -- retained for backward compatibility but deprecated. When configured, the server creates a synthetic admin tenant (`ten_system`) and user (`usr_system`). Migrate to bearer tokens for new integrations

---

## v0.2.0

### Added

- Multi-database support (SQLite, PostgreSQL, MySQL) with connection pooling
- Structured `database` object in `settings.json` replacing flat `databasePath`
- Migration scripts for v0.1.0 to v0.2.0 settings conversion
- Merge queue system for automated branch merging
- WebSocket hub for real-time event streaming
- Embedded dashboard at `/dashboard`
- MCP server with full API parity (18 tools)
- Batch delete operations for all entity types
- Enumeration (POST) endpoints with JSON body filtering
- Mission diff and log retrieval endpoints
- Captain log streaming
- Dock (worktree) management endpoints
- Signal system for Admiral-captain communication
- Event audit trail

### Changed

- Settings format: `databasePath` string replaced with `database` object (breaking change)

---

## v0.1.0

### Added

- Initial release
- Core orchestration: fleets, vessels, captains, missions, voyages
- Git worktree isolation for parallel agent work
- Multi-runtime support: Claude Code, Codex, Gemini, Cursor
- Auto-recovery for crashed agents
- REST API on port 7890
- CLI (`armada`) with Spectre.Console
- SQLite database backend
- Zero-config startup with auto-detection
