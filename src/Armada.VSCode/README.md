# Armada for VS Code

The Armada extension brings Armada into the editor. It connects to your Armada Admiral (the local one with no setup),
shows your missions, voyages, captains, fleet, merge queue and everything that needs you as live VS Code views, and
works the **mission and voyage black box**: when a mission or
voyage fails, the Admiral records where it failed, how, why, which files and missions conflicted, and the ranked
recovery paths. The extension lists those entries for the repository you have open, hands the **FIX THIS** brief to
your coding agent, and runs recovery paths with a dry run and a confirmation.

Everything is native VS Code: trees with live updates, context menus and inline actions, pages drawn with the editor's
own theme, logs and changes as read-only documents, forms for dispatch, create and edit, and the chat with an executive in the
sidebar. What has no view here opens in the dashboard.

## The Armada view container

The Armada icon in the activity bar opens nine views: **Needs You** (what waits for you), **Executives** (the chat),
**Conversations** (its conversation list), **Briefs and Reports**, **Standing Orders**, **Releases**, **Organization** (your employees, each under its manager), **Missions**
and **Manage** (everything else, in one tree laid out like the dashboard's navigation). Briefs and Reports, Standing Orders,
Releases, Organization, Missions and Manage are collapsed at first. They
update live from the Admiral's event stream; Needs You also reads again every 20 seconds, for what comes due by time
alone (a message that has waited five minutes for a captain). A status bar item shows the active mission count (click it
for Missions). A second one counts what needs you, while something does: point at it for how many requests wait for your
answer, the item that has waited the longest and how often people had to act in the last seven days; click it for Needs You.
A third one, on a warning background, appears while work is frozen (click it for the freezes and who can release them).

- **Needs You**: what waits for your answer first, then problems to fix, then what is good to know, each with its count
  and 25 at a time with **Show more**, so a long list of one never hides the others. Click an item to open the page
  where it is acted on. A request from an employee has **Approve** and
  **Deny** buttons inline, and its menu adds **Approve and Allow From Now On...** (shows what the employee may then do
  without asking, how often such requests were approved and denied, and where to take it back, then asks to confirm;
  the Admiral may ask for your password again) and **Snooze...** (one hour, four hours, until tomorrow, a week). Deny
  asks for an optional reason the employee reads. When the connection breaks before the Admiral confirms an answer,
  the extension reads the request again and says whether the answer arrived. A hire request (an employee hiring past
  its limits) and a retune request (an employee changing another's definition without the authority to) are marked as
  such. Opening one, or **Review Request...** in its menu, shows the proposed definition or the diff of each changed
  field with the employee's reason, then asks: **Approve**, **Approve and allow from now on** (when the request
  takes it; it asks first and may ask for your password), **Edit, Then Approve...** (a hire only: change its name,
  title, duties, manager or instructions first), **Deny...** with a reason the employee reads, or open the
  conversation it came from. A request that changed after you opened it is refused and nothing runs; it opens again
  as it reads now.
  Three more kinds ask for a choice instead of a yes or no, and each has its own icon. A **question that went up** lists
  the options of the employee that asks, with the recommended one marked, and takes an answer in words. A chosen
  option is sent after **Send the answer**, because an answer cannot be taken back. A **dispute**
  opens both sides in the editor, then asks which one stands, or whether the plan or the specification changes, and why.
  A **limit that stopped work** says what was reached and offers **Let it go on**, **Go on with a higher limit** and
  **End this work**, which asks first.
- **Executives**: a chat with an executive, as on the dashboard: the header names the executive (with **Frozen** while
  its work is held) and opens a picker of the executives, a page at a time, with **New executive** (the dashboard's
  create page); another executive starts a new conversation. The info button opens the executive's desk. Your
  messages are on the right, its replies on the left, streaming replies with a running timer, tool calls, and cards
  for what it asks: a request says who asks, what it recommends, why it needs you (naming the place a permission does
  not reach, as the server sends it) and why you are asked, with Approve,
  Deny, Approve and allow from now on, and Snooze; a CLI tool request has Allow once and Deny. **Questions** come on one card, up to four of
  them: pick an option (the recommended one is marked, never chosen for you) or write your own words under **Other**, then
  **Send the answer** once each has one, or **Dismiss**. What you filled in stays until the questions close, a message
  you write closes them too, and if somebody else was faster the card shows their answer. The item in Needs You opens the
  chat at the card. A conversation someone
  shared with you opens read-only. Each reply shows its telemetry (time to first token, streaming and total
  time, prompt, completion and cached tokens, tokens per second, cost, tool calls; hover for detail), and the
  conversation's totals show at the end. The header picks the **Captain** that answers (any free captain at first), sets **CLI tools** (inherit, ask in Armada, refuse, or bypass for tenant and global admins, with the policy in
  force), and chooses where the captain runs: **Run on** a Harbor (this computer's Harbor by default, so the captain
  runs on your machine and answers "what files do you see?" from it) or the Armada server, in a **Folder** (the open
  workspace folder by default on this computer; `~` is your home directory). Its buttons open it in an editor tab,
  start a new conversation, reopen or delete an earlier one, and run quick actions (summarize, rename, mark unread,
  show the work the conversation tracks, and the Admiral's own quick actions).
- **Conversations**: your conversations with executives, pinned first and then the most recent, with unread counts and
  age; hover for the summary. Click one to open it in the chat (the open one is marked). The pin button pins or unpins;
  right-click to rename, summarize, mark read or unread, archive or unarchive, or delete (select several to act on
  them together). The title bar starts a new conversation, searches titles, summaries and messages, shows or hides
  archived conversations, and refreshes. **Folders** (Admiral 2.1.0 and later) stand above the conversations, with the
  number of conversations and unread messages in them: New Folder is in the title bar, and a folder's menu starts a
  conversation or a folder in it, renames, moves and deletes it. Drag one or several rows onto a folder to put them in
  it, onto a conversation in a folder to put them in front of it, or onto the empty area to take them out; Move to
  Folder, Move Up, Move Down and Take Out of Folder do the same from the menu. With conversations of several executives,
  each executive has a row of its own.
- **Briefs and Reports**: what your executives and their teams filed, newest first; a row says at once when an area is at
  risk or unhealthy. Click one to read it as a page: what its author says, open problems, decisions, then the figures. A
  figure says whether Armada counted it, and opens the list it was counted from; a brief links the wake that wrote it. The
  title bar shows only briefs or every report. The book button of the Executives view brings you here.
- **Standing Orders**: what employees look after by themselves. A row says when the order wakes next or what it waits for,
  with **Pause** and **Resume** inline (each takes an optional reason) and **Wake Now** in its menu. It opens to its latest
  wakes, where three or more quiet ones in a row are one line; click a wake for why it started and what came of it. A new
  order is written on the dashboard's page, which opens from Manage. A wake that needs you is also in Needs You.
- **Releases**: newest first; each opens to its steps (from the plan to the repositories that use the package) and to its
  packages with what the registry says about each. Click one for its page: why it stopped, its links, the GitHub workflow
  that runs it and the dependents, with **Try Again**, **Go On Anyway**, **Stop** and **Withdraw** where they apply. A
  release that asks for its version is also in Needs You: its page shows the proposed number and the alternatives, what
  changed, where the packages go and what cannot be undone. **Approve** lets you pick or type the number and asks once
  more. Registries and keys are set up on the dashboard's pages in Manage; a secret's value is
  never shown in the editor, only in the browser.
- **Organization**: every employee under the manager it reports to, with its title and its duties. A duty is a kind of
  work an employee may be given, such as Plan, Specify, Build, Test, Judge or Record (the full list is in
  [DUTIES.md](../../docs/DUTIES.md)); hover for what each one means. Hover for who hired it and since when, and for the organization's advice about it (an idle
  employee, a manager at its span limit); a row says its advice first. Click an employee to open its page in an editor
  tab; right-click to talk with it, send it a message, hire under it, move it, retune it, see its trials, edit it, retire it, or pick from
  **Employee Actions...** (its duties and revisions, rolling back to a revision, everyone below it, which captains its
  priorities match now, its prompt for a project profile). The title bar hires, adds an employee, searches the
  directory and refreshes; the view follows changes live. A globe marks a remote employee, whose work an agent outside
  Armada does; hover for who outside its team may reach an employee. Retiring first shows the
  work, reports and permissions it would stop, and takes a reason. It keeps the record, its revisions and its history,
  and its name stays taken; its direct reports move to the employee you name, or to its manager. Built-in employees
  cannot be retired or retuned.
  - **Hire an Employee...**: a form with a name, title, template (a job description to start from), duties, manager,
    instructions and reason. While you fill it in, a line under the fields says what the hire would do: hired now, a
    hire request that waits for approval, or refused, and which authority would be cut down.
  - **Move Employee To...**: pick the new manager, or none for an employee that answers to a person. Before anything
    moves, a confirmation says how many employees move with it and which authority it would lose. A move the Admiral
    refuses (a cycle, for example) says why and changes nothing.
  - **Retune Employee...**: new duties, new or additional instructions, a reason (required), and whether to try it
    first as a trial on a share of real missions or a shadow run that replays finished missions read only. The line
    under the fields says what it would do. Each retune is a new revision with a diff and your reason, and can be
    rolled back.
  - **Employee Trials...**: its trials and shadow runs with their counts; a running one can be stopped, which rolls its
    revision back.
  - **Talk With Employee...**: opens a conversation with any employee, on the vessel whose repository is open in this
    window, so it reads that repository.
  - **Send to Employee...**: pick the employee and write what it should do. From the editor's context menu, or with
    lines selected, the file's path and those lines go with the message. It opens a conversation with the answer in the
    chat, on the vessel open in this window. A remote employee gets a task in place of a
    conversation: the text leaves Armada for the agent behind it, and the agent's answer opens here.
  - **Search the Directory...**: words from a name, title or description, narrowed with `duty:Build`, `skill:name` or
    `tag:name` (quote a value with spaces). The view lists who matches until you clear the search.
  - **Show Retired Employees** (the view's ... menu) and **Bring Back Employee...**: it takes work again with the
    definition it had, under its old manager or one you choose. Permissions that stopped stay stopped, and employees
    that moved stay where they are. Only a signed-in person can do this.
- **Manage**: the dashboard's navigation as a table of contents. Armada Overview and Needs You, then the dashboard's hubs in
  its order (Agents: Organization, Captains; Work: Dispatch, Missions, Fleet Actions, Delivery, Vessels; Insights:
  Insights, Activity; Setup: Configuration, Settings, API Explorer), each listing its tabs as the dashboard does (Activity: All Activity,
  API Requests, Events, Token Usage, Captain Usage, Concurrency, Agent Acts, Tasks, Lineages; Configuration:
  Workflow Profiles through Tool Servers; and so on). Click any entry to open its dashboard page in an editor tab (see **Dashboard pages** below); the
  arrow on a hub lists its tabs. The tree never loads records itself, so it opens instantly, and Needs You shows how
  many items wait for you. The title bar has **Open Page...**, the Overview, Dispatch Mission, Refresh and the
  connection; its **...** menu has backup and restore, the local Harbor (start, stop, restart, show, log, folder, id),
  **Install Armada MCP for Agents...**, copy the MCP URL or diagnostics, change password, documentation,
  changelog, Discord and **About Armada**.

### Dashboard pages

What you open from **Manage** is the dashboard's own page, in an editor tab: the same charts, tables, forms, pickers
and actions as the browser, following the VS Code theme.

- **Armada Overview**: status, mission history, API requests over time and the token usage heatmap; it shows as soon as
  the status arrives and fills in Recent Missions when its rows do.
- **Needs You**: every item waiting for you, each with the button that acts on it (approve or deny a review, answer a
  CLI permission request, act on a model alert, open the failure).
- **Dispatch**, **Create Voyage** and **Plan on a Vessel**: vessel, pipeline, captain and Harbor pickers, each with a link to
  manage what it offers; the backlog form picks its vessel. **Plan on a Vessel** opens a conversation with your
  executive on the vessel (planning sessions are gone in 2.0.0); the vessel whose repository is open in this window is
  chosen first.
- **Activity**: All Activity over the last hour, day, week or month (or all time), API Requests with its chart,
  Events, the Token Usage heatmap, Captain Usage, Concurrency, Agent Acts, Tasks and Lineages.
- **Organization**: the Org Chart, Employees, Directory, Templates, Standing Orders and Peers. An employee's page opens from either, from its `emp_` id, or from the
  Organization view.
- **Captains**: Captains, Logins (`/captains?tab=logins`), Model Profiles (each model as served: tier, recovery policy,
  timeouts, discovered context and capabilities), Reliability, Docks, Battery Packs, Battery Runs and Evaluations. A `mdl_` id opens its model
  profile page and an `rlg_` id its login page.
- **API Explorer**: every route at once from the built-in catalog, upgraded with the server's request schemas when its
  OpenAPI document loads.

Requests go through the extension's connection and the page updates live from its event stream, so there is nothing
to sign in to. Each tab has back, forward and reload, the page's breadcrumbs, live status, **Open in another tab** and
**Open in browser**. Links move within the tab; Cmd/Ctrl+click opens a link in its own tab. One tab per area is reused
(`armada.pages.tabReuse`), and open tabs come back after a reload. **Armada: Open Page...** lists every page.

### Runtime logins

A captain can run as one of several vendor accounts (a runtime login) for its harness
on its host. The extension shows and uses them without ever handling a credential.

By default (`armada.pages.openRecords` is `dashboardPage`), the Logins view and every login and mission page are the
dashboard's own pages inside a VS Code editor tab, so they read and behave exactly as the dashboard does. The
extension's native pages (the Logins record kind, its login page and its compact mission view) appear only when
`armada.pages.openRecords` is set to `details`:

```json
"armada.pages.openRecords": "details"
```

Where logins appear:

- **Captains view and captain pickers**: each captain shows the account it runs as (for example
  `personal@example.com`), or nothing when it uses the host default login. A captain whose login is signed out or
  expired gets a warning icon and a tooltip that says to sign in again and verify.
- **Logins** (the Captains hub's Logins tab; with `armada.pages.openRecords` set to `details`, the native Logins record
  kind): every login with its account, runtime, host, status and how much of its plan limits is left ("62% left",
  read with `includeUsage` in the same list call). Actions: **Verify** (probe it on its host now), **Open Sign-in
  Terminal on Host** (when the host can open one: a connected Harbor, or the Admiral host with
  `RuntimeLogins.AdmiralOpensSignInTerminal` on; otherwise it says why and to copy the command), **Show Sign-in
  Commands** and **Copy Sign-in Command** (the exact command for the host's shell; run it in a terminal on that host,
  then Verify), **Import Current Login**, **Set API Key...** for API-key logins (sent once in a password box; only the
  last four characters come back), **Show Usage**, **Show Captains**, **Drain** (says whether the login is idle or how
  many missions still finish), **Reactivate**, and **Delete and Unbind Captains**. The create form makes a login on the
  Admiral host or a Harbor; the captain create form picks a Login from the Admiral host's logins.
- **Discover Runtime Logins on a Host...** (command palette): pick the Admiral host or a Harbor, choose one of the login
  locations found there that Armada does not track yet, name it, and Armada adopts it in place (never moving or
  copying it) and verifies it.
- **Roles**: a viewer (neither a tenant nor a global admin, from `GET /api/v1/whoami`) sees logins, their usage and
  their captains, but not Verify, sign-in, import, API key, drain, edit or delete, which the Admiral refuses for that
  role anyway; Discover is hidden from the palette.
- **Who runs it**: the native Dispatch Mission and Dispatch Voyage forms (with `armada.pages.openRecords` set to
  `details`) offer default routing plus the four target modes: **This captain**, **Any captain on a login**, **Any
  captain of a runtime** and **Lowest usage of a runtime** (an optional exact model narrows a runtime target).
  **Strict** (wait for a matching captain rather than fall back to other routing) defaults on for login and runtime
  targets and off for a captain. Only the fields the chosen mode needs are shown. While the form is filled, a **Who
  would run it** line (announced to screen readers) says who the Admiral would pick now, the runner-up and how many
  matching captains are free (`POST /api/v1/captain-selection/preview`, 400 ms after the last change), for example
  "Will run on: claude-2, foundation@example.org, 62% left; runner-up claude-1. 2 of 3 matching captains are free
  now", or what the target still needs. The dashboard's own Dispatch and Create Voyage pages carry the same choice.
- **Missions held by a login**: a pending mission waiting on a login reason (signed out, drained, at its concurrency
  limit, cooling down) gets an **Open Logins** action; one waiting because its Harbor does not support runtime logins
  gets **Open Harbors**.

### How records open

Commands, notifications and the status bar open missions, voyages, captains and records as dashboard pages too; set
`armada.pages.openRecords` to `details` for the extension's compact detail views. The compact mission view shows the
mission's mode, why a waiting mission has no captain yet (the typed reason and the advice that clears it), who does the
work and why (the employee, the captain, who chose each, and the captains passed over), the slices of a plan with who does
each and whether it fits, the files it stored, and
its attempts: each attempt's model and captain, disposition, failure kind, repair,
tier-up, Judge verdict and duration, with the tier, tier-up count and recovery counters above them. (A tier-up hands the
work to a stronger model.) It names the employee that does the work and the duty of the stage, and it reloads
on every mission event, including tier-ups, repairs and attempt changes. A mission without a repository
says what it works on, gives its answer and shows no branch or changes. **Open Artifact...** in the menu of a mission, or a link to an artifact in
a dashboard page, opens the file in an editor tab: Markdown as a page, pictures in the image viewer. Logs and changes open as read-only
documents with search and diff highlighting, and **Open Vessel Workspace** adds a vessel's checkout to the Explorer as a
VS Code file system (browse, edit and save, search, run a command, see changes, open a terminal on its host, even on a
remote Admiral or Harbor). Labels, the chat and every page follow VS Code's display language through the Admiral's translation catalog
(`armada.language`). Notifications, prompts, quick picks and the status bar do too. Command, view and setting names come from
VS Code itself, so they follow VS Code's display language and not `armada.language`. Until the catalog is read from an
Admiral, the connection messages use words that ship with the extension.

While the extension is not connected, the views show what to do: connect, or open the output.

## Connecting

The extension connects by itself after VS Code starts; nothing runs while the extension is activating. It finds the
Admirals this machine already knows, so nothing about the connection lives in VS Code settings. It looks, in this
order, at:

1. **Harbor**: `~/.armada-harbor/settings.json` (or `$ARMADA_HARBOR_HOME`). `ServerLinkUrl` names the Admiral Harbor
   links to, whose REST API is the same host and port over http or https. A running Harbor puts its Admiral first.
   The Harbor token is not used: it connects that Harbor and is no person's sign-in.
2. **The TUI's server profiles**: `~/.armada/tui.json`, with the session that the TUI and `armada login` keep for each
   in the credential store (the macOS Keychain or libsecret, else `tui-credentials.json`).
3. **An Admiral on this machine**: `http://127.0.0.1:7890`, when neither of the above names one here. For another port,
   enter the URL. The Admiral's own `settings.json` is not read.

Entries for the same Admiral are merged. When no stored session works, Connect offers to sign in with email and
password, with a one-time code (a new Admiral prints one at its first start, and an Admiral upgraded from 1.x writes
one to `first-sign-in.txt` in its data directory in place of the old default password: when that password is refused,
the message says so and offers the code), or with a personal token. The session or
token is kept in VS Code secret storage for that Admiral; a password never is. At startup the extension connects to the
Admiral last picked with **Armada: Connect**, else to the first one that answers and accepts a sign-in.

Some acts, such as creating a token, ask for your password again. The proof is kept in memory only, also for the
embedded dashboard pages, and ends when you connect again. A personal token cannot do what is left to a signed-in person;
the message then says to sign in.

**Armada: Connect** is the one connect command. It lists the Admirals found on the machine (with where each came from,
whether it responds, and whether a sign-in was found) and **Enter an Admiral URL...** for any other.

Each connection probes `GET /api/v1/status/health`, checks the Admiral's contract version (the major part must match
the extension's; otherwise it says whether the Admiral or the extension is too old; an Admiral from before contract
versions, 1.3.0 and earlier, reports none, is treated as contract 1 and is refused). The message for an Admiral that is
too old names the last version of the extension that works with it, 1.7.0 (Extensions view, **Install Specific
Version...**). The extension then proves the credential with `GET /api/v1/whoami`. The context keys
`armada.connected`, `armada.connectionState`, `armada.role.globalAdmin` and `armada.role.tenantAdmin` follow the result, for menus and `when` clauses.

The status bar shows the state and the target (`Armada: 127.0.0.1:7890` for an Admiral on this machine,
`Armada: armada.example.com`, `Armada: server too old`, ...), and its tooltip says whether the Admiral is local, where it
was found and which credential is in use. Click it for connection
actions: open the dashboard, connect to another Admiral, reconnect or retry, disconnect, show the output, open the
settings. **Armada: Show Output** opens the **Armada** log, which
records every connection attempt and live-update change (never a token).

**Armada: Disconnect** drops the connection and removes the session or token kept for that Admiral; the extension then stays disconnected,
also after a restart, until you run **Armada: Connect**.

The extension does not start an Admiral; start Armada yourself (for example with `armada server start`).

## Live updates

The extension keeps one WebSocket connection (`/ws`) per Admiral, subscribes once, and passes every event to the
surfaces that listen (the black box, the Organization view, open pages). Every request and the socket carry the contract
version in `X-Armada-Contract`, and the Admiral refuses another major. When the socket drops it reconnects after
up to 5 seconds, doubling to 5 minutes, and then reads everything again. Meanwhile it polls every `armada.liveUpdates.pollIntervalSeconds`. With `armada.liveUpdates.useWebSocket`
off it only polls.

## Black box

- **Black Box** under Missions in the Manage tree (and, with `armada.failures.showInExplorer`, as **Armada Failures** in the
  Explorer): recent black box entries grouped by vessel, with kind, step and age. By default it shows only the vessel
  whose repository is open (matched by git remote URL against the vessel's `RepoUrl`). The view badge counts open
  entries.
- **FIX THIS**: copy the brief, open it as a Markdown document with a preview, or send it to the editor chat.
- **Recovery paths**: a dry run shows what will happen, a modal dialog confirms, and only then does the path run.
  Paths marked `dataLossRisk` are refused unless you tick an explicit acknowledgement.
- **Resolve** entries and **add notes**.
- **Ask an Executive About This Failure**: opens the chat in a new conversation with the canonical prompt in the
  message box; nothing is sent until you press Send.
- **Armada resilience**: right after the Summary the entry view shows whether Armada's own handoff and landing could
  have healed the failure (and what it could have done), the detection gap and invariant, severity with recurrence,
  the recoveries Armada already attempted, code pointers at the Armada build, the proposed Armada changes with
  acceptance tests and the regression test; outside handoff and landing, one line saying why no Armada change is
  suggested. An entry triaged ArmadaDefect carries a "Suspected Armada defect" badge. **Draft Armada Fix Mission**
  copies the top proposed change as a mission brief and opens it in the editor chat; **Show Resilience Gaps** lists the
  Armada resilience gaps (failure modes triaged ArmadaDefect in handoff and landing scope) page by page.
- **Entry view**: Summary, Armada resilience, Where, How, Status, Why, Conflict, What would have prevented it, What Armada could change,
  Recovery (with each path's tracked success rate and, when a runbook is linked, the runbook name linking to the
  dashboard), Attempts, Recurring on this vessel (the vessel's configuration doctor: recommendations that keep
  recurring, with a link to an example entry) and Notes, with buttons for every action, including Timeline and Compare
  Attempts.
- **Black box timeline**: one ordered timeline across the entry and its notes, the mission, the dock, the merge queue
  entry, the captain and the Harbor link, as a Markdown table, page by page.
- **Attempt diff**: what changed between two attempts of a mission (or any two entries) side by side: captain, model,
  base commit, configuration, step, and the files only each attempt changed.
- **Mission overlap preview**: before dispatching, enter a brief for the open repository's vessel and see the overlap
  warnings (active missions, reserved and hotspot directories) and brief lint warnings dispatch would return.
- **File decorations**: files that conflicted in an open entry's landing get a `BX` badge and the hover text
  "conflicted in msn_x landing, 2026-10-28"; the vessel's hotspot directories get an `H` badge.
- **Live updates** from the extension's single Armada WebSocket connection (see [Live updates](#live-updates)).

## Requirements

- VS Code 1.101 or later (or a compatible editor such as Cursor).
- An Armada Admiral with contract version 2.x (Armada 2.0.0 or later), and an account on it: a TUI or
  `armada login` session already on the machine, or a sign-in or a personal token entered in **Armada: Connect**.

## Install

From the VS Code Marketplace: search the Extensions view for **Armada AI**, or run
`code --install-extension LatticeAI.armada-ai`.

From source: `./build-vscode.sh --install` (or `build-vscode.bat --install`) at the repository root builds
`vsix/armada-vscode-<version>.vsix` and installs it. For a `.vsix` from a release, use
`code --install-extension <file>`.

Armada does not run in Restricted Mode: in a folder that VS Code does not trust yet, the Armada icon is missing and no
command of it is offered. Trust the folder (**Manage** in the Restricted Mode bar, then **Trust**), or open a trusted one.

## What reviewers found

A finding of a reviewer about the work on an open folder shows in the **Problems** panel, on its file and line, with
what it waits for: an answer, a check or a decision. A finding that blocks the work is a warning, any other is
information. It leaves the panel once it is settled. The folder has to be the repository of a vessel; a finding that
names no file, or a path outside the folder, is only in the list that **Armada: Show Findings in This Workspace...**
opens. The light bulb on a problem, or a pick from that list, opens the whole finding as a text document (what is wrong,
what would settle it, the answer, who decided a dispute, the history) and offers what may be done now: **Fixed** (with
the commit), **Rejected** or **Put off** with a reason, or **Accept the answer** and **Send it back**. The Admiral
checks that you may. An agent wrote these texts, so they are always shown as plain text, never as links or commands.
Set `armada.findings.showInProblems` to `false` to keep the Problems panel for your own tools.

## Settings

| Setting | Default | Meaning |
|---|---|---|
| `armada.tenant` | empty | Optional tenant id; admin credentials use it to narrow lists to one tenant |
| `armada.dashboardUrl` | empty | Dashboard URL for links; empty means Harbor's `DashboardUrl` for Harbor's Admiral, else the connected Admiral plus `/dashboard` |
| `armada.pages.openRecords` | `dashboardPage` | `dashboardPage` opens hubs, records and Needs You items as the dashboard's pages in editor tabs; `details` uses the compact detail views and only expands hubs |
| `armada.pages.tabReuse` | `area` | `area`: one page tab per area (opening another Activity page navigates the Activity tab); `single`: one tab for all pages; `never`: a new tab each time |
| `armada.fixThis.openPreview` | `true` | Open a Markdown preview beside the FIX THIS editor |
| `armada.failures.showInExplorer` | `false` | Also show the black box tree in the Explorer, as **Armada Failures** |
| `armada.failures.filterToWorkspaceVessel` | `true` | Show only the open repository's vessel (falls back to all vessels when none matches) |
| `armada.failures.includeResolved` | `false` | Also list resolved entries |
| `armada.failures.maxEntries` | `50` | Entries loaded per vessel |
| `armada.liveUpdates.useWebSocket` | `true` | Listen on the Armada WebSocket |
| `armada.liveUpdates.pollIntervalSeconds` | `60` | Polling interval when the socket is off or down (10 to 3600) |
| `armada.decorations.enabled` | `true` | Conflict and hotspot file decorations |
| `armada.decorations.hotspotLimit` | `10` | Hotspot directories to decorate (0 turns them off) |
| `armada.findings.showInProblems` | `true` | Show what reviewers found as problems on their file and line |
| `armada.notifications.onCapture` | `true` | Notify when an entry is captured for the open repository's vessel |
| `armada.notifications.needsYou` | `true` | Notify when something new needs you (a review, a failure, a CLI permission request, an alert) |
| `armada.language` | `auto` | Language of Armada's labels, from the Admiral's translation catalog; `auto` follows VS Code's display language, or choose `en`, `es`, `fr`, `de`, `it`, `ja`, `zh-Hans`, `zh-Hant` or `yue-Hant` |

## Commands

| Command | What it does |
|---|---|
| Armada: Open Page... | Open any dashboard page (Overview, Needs You, Dispatch, Activity tabs, hubs, Settings) in an editor tab |
| Armada: Connect | Pick an Admiral found on this machine or enter a URL, and connect (asks you to sign in only when nothing stored works) |
| Armada: Reconnect | Connect again to the current Admiral |
| Armada: Disconnect | Drop the connection and remove the session or token kept for that Admiral |
| Armada: Connection Actions... | The status bar's quick pick of connection actions |
| Armada: Show Output | Open the Armada log |
| Armada: Open Settings | Open `~/.armada/settings.json`, Harbor's settings, the TUI profiles, or the extension's preferences |
| Armada: Open Dashboard in Browser | Open the connected Admiral's dashboard in the browser |
| Armada: Dispatch Mission... | The dispatch form (vessel, title, brief, priority) |
| Armada: Dispatch Voyage... | The voyage form (one mission per line) |
| Armada: New Employee... | Open the dashboard's employee list to add one, or the native form with `armada.pages.openRecords` set to `details` |
| Armada: Open Employee... | Pick an employee and open its page |
| Armada: Edit Employee... | Pick an employee and edit it |
| Armada: Employee Actions... | Duties, revisions, roll back, everyone below, priority and prompt previews, retire |
| Armada: Retire Employee... | Retire an employee: say who takes over its direct reports and why, and confirm after reading what stops with it |
| Armada: Hire an Employee... | The hire form, with a preview of what the hire would do |
| Armada: Move Employee To... | Move an employee under another manager after showing the authority it would lose |
| Armada: Retune Employee... | Change an employee's duties or instructions as a new revision, optionally tried first |
| Armada: Employee Trials... | An employee's trials and shadow runs; stop a running one |
| Armada: Bring Back Employee... | Give a retired employee work again, under its old manager or another one |
| Armada: Talk With Employee... | A conversation with any employee on the vessel open in this window |
| Armada: Send to Employee... | Send an employee a message with the lines selected in the editor; a remote employee gets a task and its answer opens here |
| Armada: Leave A Message... | Leave an employee a note, which it reads at its next run. To get an answer while you wait, talk with it |
| Armada: Show Findings in This Workspace... | List what reviewers found in the work on the open folders, open one and answer it |
| Armada: Search the Directory..., Clear Directory Search | Show who matches words, a duty, a skill or a tag in the Organization view |
| Armada: Show Retired Employees, Hide Retired Employees | Show or hide retired employees in the Organization view |
| Armada: Show Briefs and Reports | Open the Briefs and Reports view |
| Armada: Open Brief or Report... | Read one as a page |
| Armada: Show Only Briefs, Show All Reports | Filter the Briefs and Reports view |
| Armada: Open Standing Order... | Its schedule, what it is asked to do and its latest wakes |
| Armada: Pause Standing Order..., Resume Standing Order... | Stop an order from waking, or put it back on its schedule |
| Armada: Wake Standing Order Now... | One wake now; the schedule stays |
| Armada: Wake an Employee Once... | Have an employee look at something once, after a delay or at a time you choose |
| Armada: Show Waiting One-Time Wakes... | The one-time wakes that have not run yet. Open one to cancel it |
| Armada: Show When an Employee Wakes... | When an employee wakes next and why, or that nothing wakes it |
| Armada: Open Insights | Five questions about your organization answered in sentences, then a page for each view with its numbers and tables |
| Armada: Show Usage and Cost by Employee | The usage and cost view for the last 30 days, with the employees first |
| Armada: Export Insights... | Save one view as CSV or JSON |
| Armada: Open Lineage... | Everything that one request caused, for a mission of the repository open here |
| Armada: Slack and Microsoft Teams... | How each Slack or Teams connection stands and its linked channels; get a code to link your own chat account, or unlink it. An administrator goes on to the dashboard to set one up |
| Armada: Open Artifact... | A file that a mission or an employee stored, in an editor tab |
| Armada: Refresh Briefs and Reports, Refresh Standing Orders, Refresh Releases | Read the list again |
| Armada: Refresh Organization | Read the organization again |
| Armada: Process Merge Queue | Land everything queued |
| Armada: Refresh | Reload the Armada views |
| Armada: Refresh Failures | Reload vessels and entries |
| Armada: Toggle Workspace Vessel Filter | Switch between the open repository's vessel and every vessel |
| Armada: Open Black Box for Mission... | Quick pick of recent failures, or paste a mission, voyage or entry id |
| Armada: Copy FIX THIS | Copy the brief to the clipboard |
| Armada: Open FIX THIS in Editor | Open the brief as an untitled Markdown document (save it as `.md` if you want to keep it) |
| Armada: Send FIX THIS to Chat | Open the editor chat with the brief attached; copies it when the editor has no chat |
| Armada: Run Recovery Path... | Dry run, show the plan, confirm, then run with the confirm token |
| Armada: Resolve Black Box Entry | Set Resolved, Duplicate, WontFix or ArmadaFixed, with an optional note and link |
| Armada: Add Note | Add a note to the entry |
| Armada: Ask an Executive About This Failure | Open the chat in a new conversation with the canonical prompt in the message box |
| Armada: Show Black Box Timeline | Open the entry's combined timeline as Markdown (100 events per page, with Next Page and Previous Page) |
| Armada: Compare Black Box Attempts | Pick another attempt of the mission (or enter any entry id) and open the side-by-side diff |
| Armada: Draft Armada Fix Mission | Copy the entry's top proposed Armada change as a mission brief and open it in the editor chat (copied only when the editor has no chat) |
| Armada: Show Resilience Gaps | Open the Armada resilience gaps (handoff and landing failure modes triaged ArmadaDefect, most severe first) as Markdown, 25 per page with Next Page and Previous Page; filtered to the open repository's vessel when exactly one matches |
| Armada: Preview Mission Overlap | For the open repository's vessel (or one you pick), enter a title and brief and see the overlap and brief lint warnings; nothing is dispatched |
| Armada: Open Changelog, Join the Discord Server | Open Armada's changelog, or the invitation to its Discord server, in the browser |

Every entry command works from the tree view's context menu, from the entry view, or from the Command Palette (where
it asks which entry).

The prompt is: "Show me the pertinent details from the black box for mission {id} and give me your opinion
on why it failed and what could have been done differently". The extension puts it in the chat; without the chat it
opens `/dashboard/ask?prompt=<prompt>` (the dashboard sends that retired address on to `/executives`), and if the
browser cannot be opened, the prompt is copied to the clipboard instead.

### Executive addresses

Links to talking with an executive open the chat, not a page: `/executives` (the executive last talked to, or
`?executive=<id>`), `/executives/<id>` without a tab or with `?tab=conversations`, `/conversations/<id>`, and the
retired `/ask` and `/ask/<id>`. A `?prompt=` only fills the message box. An executive's desk and members
(`?tab=desk`, `?tab=members`) and `/executives/new` open as dashboard pages.

## Errors

The extension never crashes on server errors. It explains each one: no connection, an unreachable Admiral, an Admiral
or extension that is too old, a rejected sign-in (401), a forbidden action (403), a missing entry (404), a changed mission
or expired confirm token (409), a missing black box object (410), and an unavailable black box store or action host
(503). The black box list shows the current error with a click-to-retry row.

## How it is built

- **Thin client.** The extension depends on `armada-ai-client` (`sdk/typescript`), the API client, types and socket the
  dashboard and the mobile app use, and bundles its source (the `armada-source` export condition), so the VSIX carries it
  and the client needs no build first. The dashboard's helpers (`@dashboard/lib/*`) come through the `@dashboard/*` alias
  the mobile app uses (`tsconfig.json` paths and the esbuild alias in `esbuild.mjs`). There is no second copy of any
  route or DTO. `npm run lint:shared` lints those shared modules against the same sharing contract as the mobile app
  (`src/Armada.Mobile/sharing.config.js` and `eslint.shared.js`) plus the Node host's rules, so a dashboard change
  that breaks a non-browser host fails here and in the mobile app.
- **Shared client gaps.** `src/transport/hostClient.ts` holds the few things the shared client does not: pointing it at
  an Admiral with the extension's credential, a typed reading of the health response (the shared `getHealth` returns a
  plain record), the mission/voyage/entry id dispatch for black box lookups, the runtime login routes
  (`/api/v1/runtime-logins*`, including `open-terminal` and `includeUsage`) and the mission-less selection preview
  (`POST /api/v1/captain-selection/preview`, with `CandidateCount` and `EligibleCount`), and dashboard URL builders. `src/surfaces/ops/captainTargets.ts` builds the
  `CaptainTarget` each dispatch mode sends.
  `src/transport/errors.ts` turns the shared client's errors into messages.
- **Dashboard page tabs.** `webview/dashboard/` renders the dashboard's routes (`Armada.Dashboard/src/AppRoutes.tsx`)
  under a MemoryRouter and a slim shell in a webview, bundled by `esbuild.mjs` into `dist/webview/` from the dashboard's
  sources and its `node_modules` (run `npm ci` in `src/Armada.Dashboard` first; the build scripts and CI do). The page's
  `fetch` and `WebSocket` are bridged to the extension host (`src/surfaces/dashboard/`), which sends each request to
  the connected Admiral with the extension's credential and forwards its event stream. The theme variables map to VS
  Code's (`embed.css`).
- **Layout.** `src/connection/` (discovery, contract check, connection manager, status bar), `src/transport/`
  (shared client host side, the `/ws` event bus), `src/surfaces/nav/`, `src/surfaces/organization/` and
  `src/surfaces/blackbox/`.
- **Parity.** `parity.json` tracks every dashboard route, tab, client call, event and settings field, the TUI-only
  surfaces, Harbor's menu and windows, and the CLI commands in scope, with the status of each; it is generated by
  `scripts/vscode/generate-parity-manifest.py` and checked by the `VsCode.Parity` test suite.

## Development

```bash
cd src/Armada.VSCode
npm ci
npm run build              # type check (src and tests) and bundle to dist/extension.js
npm run lint               # ESLint, then the shared-module contract (lint:shared)
npm test                   # unit tests (Node test runner, fake vscode module, no VS Code needed)
npm run test:integration   # @vscode/test-electron; skipped when offline or without a display
npm run package            # ../../vsix/armada-vscode-<version>.vsix
```

Words live in `src/Armada.Core/Resources/i18n`, with the English text as the key. Pass every shown string to
`t()` or `tf()` (`src/i18n.ts`). A new command, view or setting gets a `%key%` in `package.json` and its English text in
`package.nls.json`. Add the translations to the catalog, then run `npm run words`, which writes `package.nls.<locale>.json`
and `src/offlineWords.json`. `test/unit/i18nSurface.test.ts` fails on a string that skips this or lacks a translation.

The integration tests never read your `~/.armada`: they point `ARMADA_DATA_DIR` at an empty temporary directory. To
run them against a throwaway Admiral, start one with its own data directory and set `ARMADA_VSCODE_TEST_DATA_DIR` to
it and `ARMADA_VSCODE_EXPECT_ADMIRAL=1`; the suite then checks the connection, whoami, the role keys, the navigation
tree, the black box store and the WebSocket subscription.

From the repository root, `build-vscode.sh` (or `build-vscode.bat`) runs install, build, lint, tests and packaging into
`vsix/`, and the `vscode-extension` GitHub workflow does the same in CI, plus the integration tests and the parity
check.

## License

MIT. See [LICENSE.md](LICENSE.md).
