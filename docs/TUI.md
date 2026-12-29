# Armada TUI

The Armada TUI is the web dashboard in a terminal. It talks to the same Admiral over the same REST API and WebSocket, enforces nothing the server does not, and is meant for people who live in a shell, work over SSH, or are on a machine without a browser. It ships inside the `armada` CLI, so one install gives you both.

This page covers installing and starting it, server profiles, signing in, getting around, the executives, Needs You, freezes, notifications, the Operations screens (Home, Needs You, Dispatch with its Backlog tab, Fleet Actions, Missions, Voyages, Merge Queue, the Black Box tab, and Activity's Jobs tab), the Build screens (Vessels, the import wizard, Vessel Health, the vessel page, onboarding, and history, Fleets, the Workspace, Captains, and Docks), the Organization, Delivery, Configuration, Activity, and System screens, standing orders with their wakes, triggers and reports, the keys, and troubleshooting. The executives are the screen the TUI opens into the first time.

## Install and start

Install Helm the way you normally do, then run the commands below. `armada tui` is in every Helm package: the .NET tool (`dotnet tool install -g Armada`, which the `scripts/*/install` scripts also use) and the Linux `.deb` and `.rpm` CLI packages. The macOS `.pkg`, Windows `.msi`, Harbor installers, and the Docker image carry the server or Harbor, not the CLI.

```
armada tui
armada tui --server http://127.0.0.1:7890
armada tui --profile work
armada tui --server https://armada.example.com --profile prod --route "/missions?tab=voyages"
```

With no options the TUI connects to the last profile you used, or to the local Admiral from your Armada settings. `--server` connects to a URL and remembers it as a profile named after the host. `--profile NAME` picks a saved profile (and, combined with `--server`, creates or updates it). `--route` chooses the first screen after sign-in; otherwise you land on the screen you left (Home when that screen no longer exists), and on a first run you land on the Executives screen.

From a source checkout, `scripts/macos/run-tui.sh` or `scripts/linux/run-tui.sh` (or `scripts\windows\run-tui.bat`) builds the CLI and runs `armada tui`, passing on any options, for example `scripts/macos/run-tui.sh --profile work`.

For scripted starts, `ARMADA_SERVER_URL` (or `ARMADA_URL`) supplies the server and `--token` or `ARMADA_TOKEN` a bearer token, session token, or API key, which skips the login screen when the server accepts it.

The `armada` CLI uses the same profiles and stored tokens: `armada profile add NAME --server URL --token TOKEN` saves a server the TUI can open with `--profile NAME`, `armada profile use NAME` makes it the default for both, and a profile you sign in to here is available to CLI commands with `--profile NAME`. For running the Admiral on another machine, see [REMOTE_SERVER.md](REMOTE_SERVER.md).

The terminal needs to be at least 80 columns by 24 rows. Below that the TUI shows a "terminal too small" screen with the size it needs and the size it has (Ctrl+Q still quits) and comes back when you resize. It works in Windows Terminal, iTerm2, kitty, WezTerm, Ghostty, Alacritty, GNOME Terminal, and inside tmux and SSH sessions. Terminal.app and legacy conhost run with fewer mouse and key features.

## Profiles, preferences, and credentials

Preferences live in `~/.armada/tui.json`: server profiles (name, URL, last user, last tenant, last login method), theme, language, sidebar and dock state, the last route, per-table column and page-size choices, auto-refresh intervals, notification settings, and key rebindings. The file never holds a secret. Set `ARMADA_TUI_PREFERENCES` to use another file, which is how the tests keep away from your home directory.

Sessions and personal tokens are stored per profile in the operating system's credential store: the macOS Keychain (through `/usr/bin/security`), Windows Credential Manager, or libsecret on Linux (through `secret-tool`). When none of those is available, or a keychain write fails (a locked keychain over SSH, for example), the token goes to `~/.armada/tui-credentials.json`, created with mode 0600. `ARMADA_TUI_CREDENTIAL_STORE` forces a store (`file`, `keychain`, `wincred`, or `secret-tool`) and `ARMADA_TUI_CREDENTIALS` moves the file.

You can switch servers from the login screen's Server picker (which also has "Add server...") or from File, Switch server profile. The profile created on first start follows the local Admiral's port from `settings.json` until you edit its URL. In the Server picker, `e` (or `E`) edits the highlighted server's name and URL; saving an edit to the server you are on reconnects the login screen to the new URL. While editing is available, `e` edits instead of filtering.

## Signing in

The login screen mirrors the dashboard. Email Login asks for your email, looks up your tenants, shows a tenant picker when more than one matches, and then asks for the password. Token Login takes a session or a personal token and validates it with `whoami`. `F2` switches between the two modes, and `Ctrl+R` shows or hides a masked password or token. `Tab` and `Shift+Tab` move through the card top to bottom (Server, login mode, the current field, the buttons, Language, Theme) and wrap; the current field has focus when the screen opens. The language and theme pickers work before you sign in.

A stored token is reused on the next start. If the server later answers 401, the TUI returns to the login screen with "Your session expired. Sign in again." File, Sign out forgets the stored token.

When the server is on this machine (localhost, any 127.x address, or ::1), the login screen is prefilled for a local install: the email is `admin@armada` (or the last account used with that profile), nothing else is. The password of a new install is the one the Admiral printed at its first start. A new install's default profile uses the `admiralPort` from that `settings.json`. A remote server gets no prefill. The Server picker opens wider than the other pickers so long URLs fit.

The TUI and `armada login` share one session per profile, kept in the OS keychain (or a file only you can read). Creating a token asks for your password again; the proof stays in memory.

## Getting around

The screen is a header, a menu bar, the sidebar, the main area, an optional conversation dock, and a status bar. The header shows the tenant, your email, your role (Global Admin or Tenant Admin), server health, whether the WebSocket is live, running background jobs, how many items wait in Needs You (the same number as the sidebar's badge), and the notification bell with its unread count. Every state is written out in text, so nothing depends on color. When you are connected through Armada.Proxy, a second header line shows the proxy instance, and File has Switch Deployment and Proxy Logout.

The sidebar has the same sections, labels, and order as the dashboard, with the Needs You count beside Needs You (marked `!` when something is critical). Below 110 columns it collapses to one-letter icons, and below 90 it hides; `Ctrl+B` brings it back. Sections fold with Left and Right. Dashboard, Executives and Needs You come first; AGENTS is Organization and Captains; WORK is Dispatch, Missions, Fleet Actions, Delivery, and Vessels; INSIGHTS is Insights and Activity; SETUP is Configuration, Settings, and API Explorer. Jobs is a tab of Activity. Storage is a section of Settings > Diagnostics, and CLI Tool Permissions a section of Settings > Security. The old `/jobs`, `/storage`, and `/cli-permissions` routes open them, and the palette finds Black Box, Storage and CLI Tool Permissions by name.

There are three ways to reach anything, and they work everywhere:

- the menu bar (`F10`), where the Actions menu always lists the current screen's actions;
- the command palette (`Ctrl+K`), which fuzzy-matches every destination, every hub tab, and every command, and opens an entity directly when you type its id (`msn_...`, `vsl_...`, `vyg_...`, `cpt_...`, and so on);
- the go-to keys: `g` followed by a letter.

The palette runs commands, not just navigation, so "theme light" or "toggle sidebar" work from it. Hubs (Organization, Captains, Dispatch, Missions, Fleet Actions, Delivery, Vessels, Insights, Activity, Configuration, Settings) show their tabs across the top, and the active tab is part of the route, which is why deep links such as `/vessels/health?overall=Fail` and Back and Forward behave.

Toasts appear at the top right for mission, voyage, captain, deployment, backlog item, and incident changes, with the dashboard's wording and severity (for example `Mission "Fix tables" - Landed` as a success, `Captain "claude-1" - Stalled` as a warning). A step on the way, such as a mission that starts, raises no toast. Each change is also kept in the notification history with a link to the item. `Ctrl+O` runs the newest toast's action (usually Open). A toast raised again while it shows refreshes with a count (`(x2)`) instead of stacking; toasts with the same text that open different items stay apart. `Ctrl+N` opens the notification center: the latest 100 notifications, kept between runs, with `m` to mark all read and `x` (twice) to clear. The terminal bell rings for failures and approvals, and setting `OsNotifications` in `tui.json` (`Osc9`, `Osc777`, or `Native`) raises an OS notification while the terminal is not focused.

Lists use a shared grid: sized columns, server-side sorting with `^` and `v` indicators, multi-select for bulk actions, a column chooser, and a paging bar that reads "Showing 1-25 of 248. Page 1 of 10." Background refreshes never move your cursor.

The status bar hints follow the control that has keyboard focus, not just the screen. Single-letter shortcuts only work when focus is not in a text field (a letter typed into a text field is just a letter), so whenever a text field has focus (the message box, a filter row's search box, a form field, the conversation dock, the workspace editor, a search prompt) the first hint says how to leave it and what that unlocks, for example `Esc Leave the message box (then a approve, r reject)` in a conversation or `Esc Back to the list` in a list's filter row, and the single-letter keys of the screen behind it are not listed. While typing, help is `F1` (a `?` would be typed) and `F6` moves to the next pane. When a list, a grid, or a card has focus, the hints are that item's keys, for example `a Approve  r Reject  x Arguments` on a confirm card. The Help hint is always shown.

## Executives

An executive is an agent you talk to: the CEO is the built-in one, and you can create more. The Executives screen (`/executives`, `g a`) is where the TUI starts and where most of the work happens. It is the dashboard's conversation page laid out for a terminal: the conversation list on the left, the open conversation on the right, and the composer at the bottom. Everything lives in one session object, so you can jump to another screen and come back to the same conversation, its draft (each conversation keeps its own), and a reply that kept streaming while you were away.

![A conversation with an executive, at 120x40 with the sidebar hidden](../assets/screenshot-tui-1.png)

`Alt+E` switches executive: the picker lists All executives, each executive, and New executive. The choice is remembered, the conversation list then shows only that executive's conversations, a new conversation goes to it, and the dock's title is its name. `/executives/{id}` opens one executive and `/conversations/{id}` one conversation; the old `/ask` addresses open the same screens. New executive (`/executives/new`, also in the palette) asks who it is (start from a template or blank, name, job title, description, and for administrators the person it answers to), what it may do without asking (a starting point, Ask First, Dispatch, Run A Team or Ship, or each permission yourself, with the number of employees it may have when it may add them), where (chosen vessels and fleets, or everywhere), and which captains it may use. What the choices mean is shown under the form when the terminal has 36 rows or more, and with `F3` otherwise. Creating asks for a confirmation that names what it may do without asking, and for your password when it may act without asking; then its Permissions tab opens.

The conversation list searches on the server as you type (after a short pause), keeps pinned conversations on top and the rest by their latest message, and marks each row with its unread count, `* Working` while work it started is still running, `Replying...` while the captain is answering, and an `[Archived]` tag when archived ones are shown (`A` toggles them). `Enter` opens a conversation, `n` starts a new one, `/` searches, `e` renames in place, `p` pins, `s` asks for a summary, `Del` deletes after the dashboard's confirmation, `R` reloads the list, and `.` opens the row menu with all of those. The list pages 50 at a time and loads the next page when the cursor reaches "Load more". Below 100 columns the list folds away and `Ctrl+T` brings it back as an overlay. Opening a conversation marks it read, and so does returning focus to the terminal while it is open; nothing is marked read while the terminal is in the background.

[Folders](EXECUTIVES.md#folders) stand above the other conversations as a tree: `+` marks a closed folder, `-` an open one, and each shows its number of conversations and unread messages. `Right` opens a folder and `Left` closes it or goes to its parent. `N` creates a folder in the one at the cursor, `n` starts a conversation in it, `m` moves the row to a folder you pick, `Alt+Up` and `Alt+Down` change its place, and `e` and `Del` rename and delete. Everything is also in the row menu: `.`, the right mouse button, or `[.]` on the cursor row. With the mouse, drag a row onto a folder to put it in, onto a conversation in a folder to put it in front of that one, or onto the conversations outside folders to take it out. The status bar shows these keys while the list has focus. A search shows one flat list with the folder of each result. Some terminals keep `Alt` with an arrow for themselves; Move up and Move down in the row menu do the same.

The header shows the title (`e` to rename), the captain (`c`, see "Choosing a captain" below), Summarize (`s`), and More (`.`). Under it, the CLI tools line shows the conversation's CLI tool permission policy (Inherit, Refuse, Approve in Armada, or Bypass) and the effective policy with where it comes from, for example `CLI tools: Inherit [p]   Effective: Approve in Armada (from the server default).`; a note under it explains a fallback to Refuse. `p` (or a click on the line) changes it. Bypass is offered only to admins and asks first with the dashboard's warning. When the captain cannot reach Armada over MCP (its runtime is neither Claude Code nor an API endpoint and it reports no Armada tools) a note says so and links the setup instructions for that runtime. A strip under the header lists the work the conversation is tracking with "N active of M"; `w` jumps to the next item's live card.

The transcript renders every message kind the server writes: your messages, captain replies in Markdown with tool chips (`[ok]`, `[..]` while running, `[x!]` on failure), a collapsed thinking section, the turn's duration, and a metrics line the TUI measures itself (time to first token, approximate tokens and tokens per second, total time). A tool call the CLI refused for lack of permission is always `[x!]`, with a line under it that explains the policy, where it comes from, and where to change it (the conversation header, the captain, or Settings > Security > CLI Tool Permissions). A CLI permission card shows the tool and command, the captain, the expiry countdown, and, when you may decide it, `[Allow once] (a)`, `[Allow and remember] (A)` (admins), and `[Deny] (d)`; it updates in place when the request is decided anywhere. Confirm cards show the tool, who proposed it, the one-line summary, the exact arguments, the expiry, and the outcome once decided. Action results carry the live work card for what they started, progress updates link back to that card, and summaries, errors, and system notes have their own styles. While a reply streams, the Markdown is re-rendered on every chunk, so lists, headings, and code blocks read correctly before the turn ends instead of collapsing onto one line. Markdown everywhere in the TUI (replies, mission descriptions and logs, instructions, playbooks, skills, and runbook overviews) is laid out at the width of the panel it is in and reflows when the terminal is resized: tables are drawn with borders and columns sized from their content, wrapping the widest prose column first and falling back to `Header: value` records when even that does not fit, and nested lists and quotes keep their indent. With ASCII glyphs on, tables and bullets use ASCII. A streamed table appears once its separator row (`|---|`) arrives, header and all, and grows a row at a time: the header line and each row are held back until they are complete, so the table never flashes as text and columns do not resize on every chunk.

`Up` and `Down` move between messages and into the rows of a work card; every card waiting for a decision is its own stop, and the selected one spells out its keys under its buttons (`> a Approve   r Deny   x Arguments`). `a` and `r` approve or deny the pending decision the highlighted block belongs to: a confirm card, the captain reply of the turn that proposed the action (so you can land on the reply and decide from there), a CLI permission card (`a` allows once, `A` allows and remembers through the rule dialog, `d` or `r` denies with an optional message), or a work card row whose mission waits on a permission request or a review. When the highlighted reply proposed several actions, a small chooser asks which one. On anything with nothing to decide, `a` shows a hint ("Nothing to approve here. Pending: Alt+Down jumps to it") and leaves the selection where it was. `x` shows a card's arguments (and the result once it ran), and `y` copies them. Cards also have buttons (`[Approve]`, `[Deny]`, `[Arguments]`; `[Allow once]`, `[Allow and remember]`, `[Deny]`) you can click with the mouse wherever keyboard focus is; a click makes the same call as the key. On a work card row, `Enter` opens the mission, `o` opens its pull request, `l` shows its log, and `d` its diff. `Enter` on a captain reply expands its tool calls and `t` its thinking, and `i` opens or closes its turn statistics under the header (the dashboard's (i) popover: time to first token, time to first text when it differs, streaming, tokens per second, output tokens, input and cached tokens and cost when the runtime reported them, total, tool calls, and tool time; a reply from before the Admiral recorded them shows its total and tool calls). The status bar offers `i Statistics` (or `i Hide statistics`) whenever the selected reply has statistics. `y` copies a message as Markdown and `Y` the whole conversation. `PgUp` and `PgDn` scroll, `Home` goes to the top and loads earlier messages (30 at a time), `End` returns to the live tail, and `Ctrl+F` or `/` searches with `n` and `N`. The transcript follows new messages whenever it is scrolled to the bottom, even with a message or card selected. Only scrolling up (`PgUp`, `Home`, the mouse wheel, a search, or selecting something far enough up that the view moves) stops it following; then it counts the new lines below instead of moving under you (lines that go away below, such as a message that was dropped, come off the count). `End`, approving or denying a card, and sending a message return it to the live tail.

The composer sends with `Enter` and adds a line with `Shift+Enter` or `Ctrl+J`. `Ctrl+E` opens the draft in `$EDITOR`, `Up` on an empty composer recalls what you sent earlier, and `Esc` moves to the transcript and focuses the newest card waiting for a decision. While the message box has focus it shows `[typing]` at the start of its footer.

While an action in the open conversation waits for your approval, a strip just above the message box says so, for example `! 1 action waiting for approval: Esc, then a to approve or r to deny (Ctrl+A for all)`. Once focus is on a card (or a reply) waiting for a decision it drops the `Esc, then` part, elsewhere on the screen it points to `Alt+Down`, and it disappears when nothing is left to decide. CLI permission requests get their own line, for example `! 1 CLI tool request waiting for permission: Esc, then a to allow once, A to allow and remember, or d to deny (Ctrl+A for all)`; while both kinds wait, the message box wording points at `Alt+Down`, which reaches the oldest of either. `Alt+Down` works from anywhere on the Executives screen, the message box included: it moves focus to the transcript and selects the oldest card waiting for a decision, so `Alt+Down` then `a` approves it. `Ctrl+A` opens Needs You with every decision that waits for you. Your message appears at once and is confirmed or removed when the server answers. Typing `/` opens the command menu: the quick actions and the local commands `/new` (alias `/clear`), `/help`, `/summarize`, `/rename <title>`, `/archive`, `/captain <name>`, and `/thinking on|off` (the full table is in [EXECUTIVES.md](EXECUTIVES.md#commands-in-the-message-box)). `Up`/`Down` move the highlight and `Enter` or `Tab` runs it; with the menu closed, `Enter` runs the exact command typed, arguments included (`/rename Billing retry fix`), and an unknown command shows `! Unknown command /foo. Type / to see commands` above the message box and keeps the text. Dispatch and Fleet action open inline forms with the dashboard's fields and checks (submitting the form is the confirmation), Status and Health run immediately, and Import opens the import screen. `/captain` with several matches opens the captain picker with just those captains. A new conversation (`n`, New conversation, `/new`, `/clear`) always starts with an empty message box, and every conversation keeps its own unsent draft, so switching back to one restores what you had typed there. While a turn runs, `Ctrl+C` or `Esc` twice stops it; the TUI shows "Stopping..." and settles the turn itself if the server has not confirmed within 8 seconds.

Two shortcuts reach the conversation from anywhere. `Ctrl+J` toggles the conversation dock at the bottom of any screen, which shows the tail of the open conversation (streaming included, always following the newest lines), the pending approval count, and a one-line composer that sends to that conversation. While the dock has focus its heading shows `[typing]`, and `Tab` (or `F6`) leaves it. `Alt+A` (Ask about this) opens a new conversation with the current screen's subject already typed, for example `On vessel DemoRepo (vsl_...): `.

### Choosing a captain

The `c` key only works while the conversation has focus, not while you are typing in the message box. When a conversation opens, the cursor is in the message box at the bottom, so there `c` just types the letter; the header shows the captain with `[Esc c]` while you are typing and `[c]` once the conversation has focus. To change the captain:

1. With the cursor in the message box, press `Esc`. Focus moves up to the conversation (the transcript above the message box).
2. Press `c`. The captain picker opens; it also lists "Any free captain".
3. Pick a captain with the arrow keys (or type to filter) and press `Enter`.
4. Press `Esc` to go back to the message box.

Or, from anywhere: press `Ctrl+K`, type `captain`, and run "Choose captain...". Neither way works while a captain reply is in progress; stop it first (`Ctrl+C`, or `Esc` twice).

## Needs You and decisions

Needs You (`/inbox`, `g i`) is one list of everything waiting on you, in three groups: Waiting for your approval, Needs intervention, and Good to know. `Ctrl+A` (and the old `/approvals` address) opens it showing only the decisions; `f` switches between the decisions and everything. Each item takes two lines: what it is and its title, then its detail and its decisions as buttons that a click runs on that row. The pane below shows the item in full; for a proposal that is who asks, for what, why it asks, which permission is missing, why you are asked and who else may answer, and `x` shows the exact arguments. `d` denies with an optional reason, `A` approves and lets the employee do the same without asking from now on (with how long, and a confirmation that names the permission, where it applies, and how often you approved and denied it before), and `z` puts any item off until tomorrow. A failed mission restarts with `t`, and a model alert's suggested actions open with `a` or `Enter`. Any other option an item declares is a button with its own key. When the list cannot be read it says so and `F5` reads it again, so a failed read never looks like nothing waiting. The header, the status bar and the sidebar show the same number on every screen, everything that waits in Needs You, and a new item rings the terminal bell (and raises an OS notification while the terminal is in the background, when `OsNotifications` is set), and a proposal or CLI permission request from a conversation you are not looking at (or from a mission) also raises a toast whose `Ctrl+O` action opens its conversation, mission, or captain.

![Needs You at 120x40](../assets/screenshot-tui-2.png)

![A proposal waiting in a conversation](../assets/screenshot-tui-8.png)

| Item | Where it comes from | Keys |
|---|---|---|
| Proposal | `proposal.changed` events and open conversations; Missing permission names the place a permission does not reach, by the name the server sends | `a` approve, `A` approve and allow from now on, `e` change a hire request and then approve it, `d` deny, `x` details |
| Mission review | the Needs You inbox and `mission.changed` | `a` approve, `c` conditionally approve, `m` more work required, `d` deny |
| Deployment approval | the inbox and `deployment.changed` | `a` approve, `d` deny |
| Failed landing | the inbox and `mission.changed` | `l` retry landing, `x` cancel the mission (confirmed) |
| Stalled captain | the inbox and `captain.changed` | `s` stop, `R` recall, `t` restart |
| CLI permission request | the inbox and `cli_permission.requested` / `cli_permission.resolved` | `a` allow once, `A` allow and remember (admins; rule dialog with an editable pattern and scope), `b` allow for this conversation, `d` deny (optional message) |
| Failed mission | the inbox | `t` restart |
| Model alert | the inbox | `a` suggested actions |
| Standing order that stopped and needs you | the inbox | `u` resume the order, `p` pause it |

Questions, disputes and work that a limit stopped are answered here too. `a` answers a question, decides a dispute or lets frozen work go on; `l` raises the limit for that work only, and `c` ends it after a confirmation. The pane below explains a limit in plain words and shows a question's options or both sides of a dispute. `Enter` opens the question, the finding or the lineage.

### CLI Tool Permissions

CLI Tool Permissions is a section of Settings > Security (`/server?tab=security&part=cli-permissions`, `g k`; the old `/server?tab=cli-permissions` and `/cli-permissions` addresses redirect there). It matches the dashboard's section of the same name, with Requests and Rules sub-sections (`section=requests|rules`). Requests lists the CLI tool calls captains asked Armada to approve, Pending by default (the status filter also shows Allowed, Denied, Expired, Cancelled, or All), with the tool and command, where the captain runs, age, and the countdown. On a pending request you may decide, `a`, `A`, `b`, and `d` (or the header buttons) decide it as in Needs You; `Enter` shows the whole request and `o` opens its mission, conversation, or captain. The inbox's link (`/server?tab=security&part=cli-permissions&request=<id>`) selects that request even when the filter would hide it. Rules lists the allow and deny rules (pattern, action, what it applies to, description, age) with a scope filter. Admins and tenant admins create rules with `n` (pattern in Claude Code rule syntax, Allow or Deny, scope Global, Vessel with a vessel picker, or Captain with a captain picker, optional description), edit a rule's pattern, action, and description with `Enter`, and delete with `Del` after the dashboard's confirmation; everyone else sees the list read-only. The rule dialog warns when a pattern allows every shell command for its scope (a bare `Bash` or `run_process`).

Each row also shows its decisions as buttons, for example `[Approve] a  [Deny] d  [Details] x` or `[Approve] a  [Deny] d`. Clicking a button (its label or the key after it) acts on that row, whatever has keyboard focus, through the same confirmation and call as the key. Every decision makes the same call with the same confirmation as the dashboard screen the item belongs to. Review decisions go through the Resolve Review dialog, where feedback is required for Conditionally Approve and More Work Required. Deployments and captain actions ask first. A confirmation starts on its way out (Cancel, so `Enter` alone does nothing); its footer names the keys, for example `y Restart all  Esc Cancel` when several marked failures restart together (`Enter Select` too when the box is wide enough): `y` confirms, `n` or `Esc` cancels, and `Tab` moves to the other button. A confirmation that asks you to type a word takes `Enter` once the word is typed. `Enter` opens the item's own screen and `F5` re-reads the inbox. The queue follows the inbox poll and also reacts to entity events immediately, so a review appears the moment its mission enters Review and disappears as soon as it leaves.

## Lists, forms, and detail pages

The routes, tabs, and deep links of the dashboard open the same screens here. The screens of the Delivery and Configuration hubs share one set of conventions, so learning one screen teaches all of them.

A list screen shows the dashboard's overview figures on one line ("Total Deployments 12 | Pending Approval 1 | ..."), then the filter row, then the grid. Filters run on the server wherever the API supports them, and every filter can be deep linked by its key, so `/delivery?tab=deployments&status=PendingApproval` opens the Deployments tab already filtered. `/` jumps into the filter row, `Tab` moves between filters, and `Enter` or `Esc` returns to the grid. Paging asks the server for one page at a time. Sorting by a column (`s` on the focused column, `S` to reverse) uses the server's order where it has one; otherwise the screen reads every matching record and sorts them locally, so the order is right across pages. `Enter` opens the record, `.` opens the row menu, `n` creates, `e` edits, `j` shows the record as JSON (`y` copies it), `y` in the grid copies the record's id, and `Del` deletes after the dashboard's confirmation (a typed word where the dashboard asks for one). When rows are marked with `Space`, `Del` deletes all of them. Screens whose dashboard page updates live (Deployments and Incidents) refresh when the server sends `deployment.changed` or `incident.changed`, without moving the cursor. People without the role to change a list see the dashboard's read-only hint and no create, edit, or delete actions; Configuration items follow the dashboard's scoping rules, so a regular user can edit only their own personal items.

Create and edit forms open as dialogs with the dashboard's fields and labels. `Tab` and `Shift+Tab` move between fields, `Enter` or `Space` opens a picker or toggles a checkbox, and `Ctrl+S` saves. Required fields are checked before anything is sent, and a server error stays in the dialog under the form so nothing typed is lost. `Esc` cancels; when the form has unsaved changes the first `Esc` warns and the second discards. Long text fields (summaries, notes, Markdown content, prompt bodies) edit in place with word wrap, undo (`Ctrl+Z`, `Ctrl+Y`), and a character count, and `Ctrl+E` opens the text in `$VISUAL` or `$EDITOR`; the TUI suspends while the editor runs and takes the saved text back. List fields such as verification definitions, runbook steps, and pipeline stages use `a` to add, `Enter` to edit, `Del` to remove, and `Alt+Up` / `Alt+Down` to reorder.

A detail page shows the record's name and status badges, a row of action buttons, and the dashboard's panels as tabs: `[` and `]` switch panels (inside a text field, where those keys type, use `Ctrl+PgUp` / `Ctrl+PgDn` or `Alt+1` to `Alt+9`), `Tab` moves between the buttons and the panel (on panels that are editors, focus starts on the buttons so single-key actions work; `Tab` into the fields to type, and `Ctrl+S` saves from anywhere on the page), and every action is also in the Actions menu (`F10`) and the palette, some with a key of their own (`e` Edit, `j` View JSON, `Del` Delete). Rows drawn as links open the related record with `Enter`. Actions that hand work to another screen carry their context the way the dashboard does: Run Check opens the Checks tab with the Run Check form filled in, Create Incident opens a prefilled new incident, Deploy opens a prefilled new deployment, and Runbook carries the execution context to the runbook you open.

## Operations

The work screens are the dashboard's Home, Needs You, Dispatch (with its Backlog tab), Fleet Actions, Missions, Voyages, Merge Queue, and Activity's Jobs tab. They share one shape, so what you learn on one list works on all of them.

Every list has a heading and subtitle, a toolbar, the filter row, and the shared grid. `/` jumps into the filters, `Tab` moves between them, and `Esc` or `Enter` returns to the list. Selects filter on the server (status, user scope); text filters narrow the loaded page as you type, exactly like the dashboard's column filters. `Enter` opens the selected row, `.` opens its action menu with the same items as the dashboard's row menu, and the common actions also have single keys, shown in the menu and the help overlay: `n` new, `j` View JSON, `y` copy the id, `d` diff, `l` log, `r` restart, `t` transition, `x` cancel, and `Del` for the permanent delete or purge. `Space` marks rows; bulk actions such as Delete Selected appear in the toolbar with the count once something is marked. Every action is also in the Actions menu (`F10`) and the palette (`Ctrl+K`), where row actions read "Selected row: ...". Lists refresh on the auto-refresh interval (15 seconds unless you pick another in View), on `F5`, and when a related socket event arrives, and a refresh never moves your cursor or clears your marks.

Detail screens show the record's title and status, a subtitle, the header buttons the dashboard shows, and the record's panels as tabs (`[` and `]`, or `Alt+1` to `Alt+9`). `.` opens the full action menu, the dashboard's More menu included. Forms open as dialogs: `Tab` moves between fields, `Enter` or `Space` opens a select, multi-line fields take `Enter` for a new line and `Ctrl+E` for `$EDITOR`, `Ctrl+S` submits, and `Esc` cancels. Validation messages appear under the field, and server errors appear above the buttons or in the error dialog with the request id.

Logs open in the log viewer: `+` and `-` step through 100, 200, 500, and 1000 lines, `f` follows (refreshing every second until the mission finishes, then one last refresh), `r` toggles readable formatting, `/` searches, and `y` copies. While a log you are following is scrolled up (or paused with `f`), new lines are counted as "N new below" instead of moving the view; `End` or scrolling back to the last line follows again. Diffs open in the diff viewer, where `]` and `[` jump between files.

### Home

Home (`g h`) is the dashboard's System Status page as one scrolling page. `Tab` moves from section to section and the page scrolls to keep the focused one in view; `PgUp`, `PgDn`, and the mouse wheel scroll freely. The header has Setup Wizard (`w`), Dispatch (`D`), and New Voyage (`V`), and the executive band below it has Executives (`a`), Needs You (`i`), Dispatch, and Diagnostics (`G`). Alert banners appear for stalled captains, failed missions, failed landings, pending work while captains sit idle, and pending work with no captains, each with the dashboard's wording and a View link where the dashboard has one. The KPI tiles (captains idle, working, and stalled; active voyages with memory-pressure deferrals; missions by status; active fleet action runs, running and pending) open their screens with `Enter`. Tenant admins also get Import repositories (`I`) and Run fleet action (`F`), and the vessel health tiles open the Health tab with the dashboard's filters. Mission History is a stacked bar chart drawn in text, `#` for complete, `x` for failed, and `.` for other, with the fleet, vessel, and range (last hour, day, week, month) filters and the totals above it. Voyage Progress lists active voyages with a progress bar (`j` shows the JSON). Recent Missions filters by status, vessel, and captain and offers View Detail, View JSON, Restart (for failed, cancelled, and failed-landing missions), and Delete; `M` goes to the full list. Recent Events closes the page, and `Enter` opens one. Home reloads when any socket message arrives (at most every two seconds), polls every 30 seconds as the dashboard does, and also follows the auto-refresh interval.

### Needs You

Needs You (`g i`) is described under [Needs You and decisions](#needs-you-and-decisions). When unread alerts exist, a line above the list shows the newest with their number; `M` marks them all read and `Ctrl+N` opens the notification center. When nothing is waiting it says "You are all caught up."

### Jobs

Jobs, the Jobs tab of Activity (`/activity?source=jobs`; the old `/jobs` route redirects there), lists background jobs with their name (and error reason), kind, status, progress, and created and updated times, newest first. `x` cancels a job that has not finished, `j` shows its JSON, and the list refreshes on the auto-refresh interval.

### Planning

2.0.0 removed planning sessions: planning is a conversation on the vessel. Plan on the Workspace (`P`), Plan This on a
backlog item (`P`) and Plan Hotfix on an incident create one, focused on the item when there is one, and open
`/conversations/{id}` with the planning prompt as the composer's draft. Dispatch from that conversation. The old
addresses redirect: `/planning` and `/dispatch?tab=planning` to `/executives`, `/planning/{id}` and
`/dispatch?tab=planning&session={id}` to `/conversations/{id}` (a carried session keeps its id).

### Dispatch and the Backlog

Dispatch sends a described task to a vessel as a voyage. Choose the vessel, a pipeline or inherit, a priority (default 100), an optional voyage title, the description (`Ctrl+E` for `$EDITOR`), and playbooks; `Enter` on the playbooks field manages them (`a` adds, `m` changes the delivery mode, `Del` removes). Captain Assignments lists each step of the chosen pipeline with a preferred captain (seeded from the employee default) and a fallback tier (Auto, Economy, Standard, Premium); an inherited pipeline gets one "All steps" row. Arriving from the Workspace, an incident, or a backlog item pre-fills the form and the dashboard's banner says where it came from; `Alt+B` opens the backlog item. Vessel Readiness appears once a vessel is chosen (`Alt+R` for details). `Ctrl+S` dispatches, shows the dashboard's toast, clears the title and description, and opens the voyage.

The Backlog tab of Dispatch (also at `/objectives`) shows four counts (backlog items, ready for planning, ready for dispatch, blocked) and the group pills, which `1` to `5` select. The filter row covers search, kind, priority, backlog state, effort, status, fleet, vessel, owner, target version, title, and the user for admins; the sort select orders by rank, priority, last updated, or due date, and `X` clears everything. Rows show rank, the item with owner, category, and version, its shape, its state with blockers, its scope, and due and updated times. Tenant administrators move an item with `Alt+Up` and `Alt+Down`, duplicate it (`u`), delete it after the dashboard's confirmation (`Del`), import a GitHub issue or pull request (`i`), and create an item (`n`).

A backlog item opens on its edit form with every field the dashboard edits; tags are one `key:value` per line, long fields open in `$EDITOR` with `Ctrl+E`, `Ctrl+S` saves, and Back (`b` or `Esc`) asks before throwing away changes. Overview shows the summary cards and the GitHub source, and Links lists every linked fleet, vessel, conversation, voyage, mission, check, release, deployment, and incident (`Enter` opens one). The actions are View JSON, History (`H`), Refresh GitHub (`F`), Plan This (`P`), Open In Dispatch (`D`), Draft Release (`R`), Duplicate, and Delete; Plan This opens a conversation on the item's vessel with the dashboard's planning prompt as its draft, and Open In Dispatch carries the dashboard's prompt. A socket update refills the form only when it has no unsaved changes.

### Target selector

Dispatch, Create Voyage and the `/dispatch` form of a conversation have a Captain Target section that says who runs the work. Target
offers five choices:

| Target | Sends | Fields |
|---|---|---|
| Default routing | nothing (the employee's priorities, then any idle captain) | none |
| This captain | `Kind: Captain` | Captain |
| Any on login | `Kind: Login` | Login, Strategy |
| Any of runtime | `Kind: Runtime` | Runtime, Model (optional), Strategy |
| Lowest usage of runtime | `Kind: Runtime`, `Strategy: MostRemainingAllowance` | Runtime, Model (optional) |

Strategy overrides the employee or server setting for the login and runtime modes: First available, Lowest usage (the
login with the most allowance left, measured per login) or Drain one login first. Strict turns on whenever the target
becomes a login or runtime mode, so "any Claude Code" waits for a Claude Code captain instead of running elsewhere;
turn it off to allow a fallback. It stays off for This captain unless you turn it on.

Directly under Target, the Preview asks the Admiral who would run the work right now (`POST
/api/v1/captain-selection/preview`, with the chosen vessel and the first step's employee) shortly after the last change,
for example "Will run on: claude-2, foundation - foundation@example.org (62% left). Runner-up: claude-1. 2 of 3
matching captains can run it now", or "Would wait:" and the reason, such as a signed-out login. The preview is three
rows tall, so the whole sentence fits at 80 columns, the form does not move as it updates, and it stays on screen at
80x24 while you change the fields below it. A preview is not a promise: admission checks again when the work is
dispatched.

On Dispatch the target applies to every mission of the voyage and wins over the per-step Captain Assignments below it;
choose Default routing to use the assignments. On Create Voyage it applies to every mission.

### Fleet Actions

The Actions tab lists saved actions with kind, source (built-in or custom), timeout, concurrency, and created and updated times. Tenant admins press `n` for a new action, `e` to edit, `u` to duplicate, `r` to run the selected action, `R` to run any action, and `Del` to delete; deleting a built-in hides it, and the confirmation says so. The form follows the dashboard: Command actions take command text, a timeout of 5 to 7200 seconds, and the clean-tree check; Mission actions take a prompt template, pipeline, and employee; concurrency is 1 to 32; unknown template variables are rejected; Template variables inserts one at the cursor; and `Ctrl+E` edits the body in `$EDITOR`.

Running an action opens a vessel picker that filters by name or path and by fleet; `Space` toggles a vessel, `Ctrl+A` selects every visible one, and `Ctrl+S` continues (at most 500 vessels). The run dialog offers the saved action (with the skip-dirty override) or an ad hoc definition, sets concurrency, and previews the rendered text for the first vessel; `Ctrl+S` moves to the review step, `Esc` goes back, and Run on N vessels starts the run and opens its page.

The Runs tab lists runs with a status filter, a progress bar and summary, created (sortable), started, completed, and duration; `Enter` opens a run and `x` cancels an active one after the confirmation. A run's page shows the progress bar (`#` succeeded, `x` failed, `-` skipped, `/` cancelled, `.` remaining) and counts, timing, the timeout and clean-tree check, the command or prompt snapshot, and the targets table with its status filter (`F`). While the run is active the page refreshes every five seconds, pausing while a drawer or dialog is open. `R` re-runs failed targets and `x` cancels the run. `Enter` on a Command target opens a drawer with status, reason, exit code, timing, the rendered command (`y` copies it), and the tail of stdout and stderr (`o` and `e` open the full streams); Mission targets open their voyage.

### Missions, Voyages, the Merge Queue, and the Black Box

The Missions tab pages on the server and filters by status and, for admins, by user; the title, status, and branch filters narrow the page. Title, status, and priority sort. `n` opens Create Mission (title, description, vessel, mode, priority), `Space` marks rows for Delete Selected (`D`, a purge per mission), and the row menu has View Detail, Edit, Restart (`r`), Retry Landing (`L`, for missions that produced work or failed to land), View Diff (`d`), View Log (`l`), Transition Status (`t`), View JSON (`j`), the vessel, captain, and voyage links, Cancel (`x`), and Purge (`Del`).

The Mission screen shows the header buttons that apply: Resolve Review (`R`) while a review gate waits (the same dialog as Needs You, with feedback required for Conditionally Approve and More Work Required), Mark Complete (`M`) for a mission in Review without a gate, Diff (`d`), Log (`l`), Instructions (`i`), Run Check (`k`), and Land or Retry Landing (`L`). When the mission's landing mode is None, Land is replaced by Merge in Manage Branches (`b`), which opens the vessel's Manage Branches with the mission branch and target preselected; Armada completes the mission once its branch is merged. `.` adds Edit (`e`), Transition Status (`t`), View JSON (`j`), Restart (`r`), Open GitHub (`o`), Refresh pull request (`p`), the links, Purge (`P`), and Delete (`Del`). For a Pending mission, Overview starts with Why This Mission Is Waiting: the server's reason (for example the only captain is quarantined until a given time, or the vessel runs one mission at a time) and what each captain is doing. Why This Mission Is Waiting also names the typed reason (for example Endpoint mission limit). Overview has the Landing Preview (its pill follows the mission: Not Ready Yet before work is produced, Merge By Hand for landing mode None, Landed once Complete), the GitHub pull request with reviews and checks, every field, the CLI tool permissions the captain launched with (the note the Admiral writes at the top of the mission log: the effective policy, where it comes from, any fallback, and where to change it), the failure reason, and the review comment; Description renders the Markdown (`Y` copies the raw text), and the mission log (`l`) renders as Markdown like the dashboard's (`r` shows the raw log); Linked lists checks and deployments; Playbooks shows each snapshot. When the mission waited for a slot or a parent, Overview has a Wait Time section: a summary line such as "Waited 29m before starting (Parent mission 20m, Captain slot 9m)", the slot wait, and the last 10 waits with their gate and reason (the launch-backoff gate reads Automatic retry). A mission with child missions has a Children section listing each child's status, title and branch marker (continues parent or forks from parent). The Attempts panel shows the tier, tier-ups (and the model tiered up from), redispatch, output repair, no-op and stall recovery counts, then one row per attempt: captain, model, disposition, failure kind, repair, tiered up, Judge verdict, and duration, with the runtime exit, failure reason and next captain as the row's details. The screen reloads on `mission.changed`, and the Attempts panel on `mission.attempt_changed`, `mission.tiered_up` and `mission.repaired`.

The Voyages tab pages on the server with the title and status filters and the user filter for admins; Cancel Selected (`X`) cancels the marked voyages, and the row menu has View Detail, View Status (`u`), View JSON, Copy ID, Cancel (`x`), and Purge (`Del`). A voyage's page has Run Check (`k`), Draft Release (`R`), Cancel Voyage (`x`), Retry Failed (`F`), View JSON, and Delete once it has finished; it shows the fields, captain assignments with fallback tiers, a progress bar, playbook snapshots, and the missions, where `d`, `l`, and `Enter` open a mission's diff, log, and page. The Tree tab lists the voyage's logical missions indented under their parents, each with its title, status, pipeline (for example `Software Engineer: Complete > Code Reviewer: Complete`) and a continues parent, forks from parent or integration marker; the integration mission comes last, `Enter` opens a mission, and the tab reloads on mission and voyage events. Create Voyage (`/voyages/create`, or `V` on Home) takes the title, description, vessel, pipeline, the three auto flags, playbooks, and the missions (`Ctrl+N` adds one, `Ctrl+D` removes the focused one).

The Merge Queue tab filters by branch, target, status, vessel, and user, and sorts by branch, target, status, and priority. Process All (`P`) confirms first, Enqueue (`n`) takes branch, target, mission id, vessel, test command, and priority, and Delete Selected (`D`) removes the marked entries. The row menu has View Detail, Process (`p`), Cancel (`x`), Mission Diff (`d`) and Mission Log (`l`) when the entry has a mission, links, copy actions, View JSON, and Delete. An entry's page shows the Landing Preview for its branch, every field, and the test output in the log viewer.

The Black Box tab (`/missions?tab=blackbox`, `g b`; the old `/blackbox` route redirects there) lists the failure entries the black box recorded, the dashboard's tab of the same name; see [BLACKBOX.md](BLACKBOX.md#tui) for its keys. The Failure tab of the mission and voyage screens, and an entry's Brief tab, show the entry's single FIX THIS brief, the same one `c` copies and `x` exports. Right after the entry's summary fields they show the **Armada resilience** section: for a failure in Armada's own handoff and landing, whether Armada could have healed it and how, the detection gap, the severity with its recurrence, the code pointers at the Armada build commit, the proposed Armada changes with their acceptance tests and the regression test (outside that scope, one line saying why no Armada change is suggested); a suspected Armada defect is marked on the triage. `A` (listed in the status bar while the tab has focus, and as **Draft Armada fix mission** in the `.` menu and the palette) opens Dispatch prefilled with the top proposed change's mission brief, on the Armada vessel when one is known. On the Black Box tab, `G` opens **Armada Resilience Gaps** (`/blackbox/gaps`): handoff and landing failure modes triaged ArmadaDefect, by fingerprint, server paged, filtered by vessel, resolution and phase; Enter opens the newest entry, `i` shows a gap's details, `y` copies its top proposed change and `f` lists its entries.

The Captain Selection tab of a mission shows, with each decision and preview, the target and where it came from
(mission, voyage assignment, pipeline stage or employee), the effective strategy and its source, and the chosen login
with its band and remaining percent ("Host default login" when the captain has none). Login reasons read as actions:
a signed-out, cooling down or busy login, a captain not bound to the target's login, and a Harbor too old for logins.

### Feedback

The Feedback tab of Missions (`/missions?tab=feedback`) has five lists: Findings, Disputes, Escalations, Consults and Messages (`&view=disputes`, `escalations`, `consults`, `messages`). The first three open with what still waits; the filters above the list choose by state, severity, outcome, level, employee and lineage. A finding starts with `#`, a dispute with `<>` and a question that went up with `^`, here, on the lineage page and in Needs You, so that they can be told apart without color.

`Enter` opens a record. A finding (`/findings/ID`) says what is wrong, what fixes it, the evidence, what was done about it, and, when two employees do not agree, what each of them says, who decides and the decision. `a` answers it (fixed, with the commit; rejected; put off; or a repeat of another one), `v` accepts an answer, `o` sends it back and `d` decides a dispute; only what you may do now is offered. A question (`/escalations/ID`) shows its options, what waits for it and the levels it passed; `a` answers with an option or in your own words, and `u` passes it up when its manager does not answer. A consult (`/consults/ID`) is read only. In a thread (`/message-threads/ID`) `w` writes; your message opens a frozen thread again, and a closed one takes none.

An employee's page has the two ways to reach it: `k` (Talk) opens a conversation and waits for an answer, `m` (Leave A Message) leaves something that is read before the next work and needs no answer.

### Handoffs between screens

The dashboard passes pre-fill data between pages in router state; the TUI carries the same fields in the route query, so Back and Forward behave the same way and the handoff can be typed as a deep link. Dispatch reads `/dispatch?from=workspace|incident|objective` with `vesselId`, `pipelineName`, `prompt`, `voyageTitle`, `objectiveId`, and `playbooks` (JSON). Plan, Plan This and Plan Hotfix create a conversation on the vessel and open `/conversations/{id}` with the planning prompt as its draft; `/planning` opens `/executives`, and `/planning/{id}` and `/dispatch?tab=planning&session={id}` open `/conversations/{id}`. Run Check from a mission opens `/delivery?tab=checks&prefill=1` with `vesselId`, `missionId`, `voyageId`, `branchName`, `commitHash`, and `label`; Draft Release from a voyage opens `/releases/new?prefill=1` with `vesselId`, `voyageIds`, `missionIds`, and `title`, and from a backlog item with `objectiveIds`, `vesselId`, `title`, `summary`, `notes`, and `status`. History from a backlog item opens `/history?objectiveId=`.

## Build

The Build screens are the dashboard's Vessels hub (Vessels, Health, Fleets, and Workspace tabs, `g v`), the import wizard, the vessel page, onboarding, and history, and the Captains hub (Captains, Logins, Model Profiles, Reliability, Docks, and Battery Runs tabs, `g c`). They use the same list and detail conventions as the Operations screens: `/` for the filters, `.` for the row menu, `Space` to mark rows, `j` for View JSON, `y` to copy the id, and `Del` to delete after the dashboard's confirmation.

### Vessels

The Vessels tab lists every repository with its fleet, repository URL, default branch, landing mode with its short explanation (for example `PullRequest (opens a PR)`), sync state against the remote (`in sync`, `2 ahead`, `1 behind`), and branch count; the sync and branch columns fill in from the server in the background. Administrators get a user filter; everyone filters by name, fleet, repository, and landing mode, and sorts by name, fleet, repository, default branch, and created. `n` opens the vessel form, `I` the import wizard (tenant admins), and marking rows shows a bar with Run action (`A`, the fleet action run dialog with the marked vessels), Delete Selected (`D`), and Clear selection. The row menu has Dispatch (`d`, Dispatch with the vessel pre-selected), Manage Branches (`b`), Manage Objectives (`O`, the Backlog filtered to the vessel), Manage Fleet (`f`), Open Workspace (`w`), View Detail (`o` or `Enter`), View History (`H`, the vessel's commit history), Build Context or Refine Context (`B`), Edit (`e`), Duplicate (`u`, which opens the copy's edit form), View JSON, Copy ID, Copy URL (`Y`), and Delete.

The vessel form holds every field of both dashboard vessel forms in one dialog: name, fleet, repository URL, default branch, local path, working directory, the GitHub token override (masked; leave it blank to keep a stored token, or tick Clear to remove it), landing mode with its full explanation, branch cleanup, default pipeline, Parallel Voyages and Parallel Missions Per Voyage (0 means unlimited), model context, the release and hotfix prefixes, protected branch patterns, the three branch policy switches, the dock boundary (secret scan, protected paths, identifier denylist), the auto-land gate (maximum files and lines, allowed and denied paths), the in-dock Definition-of-Done gate (build and test commands, per-phase timeout of 30 to 7200 seconds), and the project context, style guide, and model context. List fields take one entry per line, and the long fields open in `$EDITOR` with `Ctrl+E`. Edits send the whole record, so nothing the form leaves out is cleared.

Manage Branches lists each branch with its default and current tags, commits ahead and behind, and last commit. `p` pushes the selected branch, `y` copies its name, `r` refreshes, and the Merge a branch row below takes a source, a target, and Push after merge (`m` or the Merge button merges; the dashboard's warnings appear when either branch is missing or they are the same). Build Context asks for a captain (the first is preselected) and optional focus notes, then waits while the captain writes or refines the vessel's Model Context.

### Importing repositories

`/vessels/import` (or `I` on the Vessels tab) onboards existing local repositories in bulk. On the Source step, pick Paste paths (one folder per line; quotes are stripped and duplicates dropped) or Browse, which walks the Admiral host's allowed import roots: `Enter` or `Right` expands a folder, `Space` selects it, git repositories and worktrees are tagged, and worktrees can be selected only after Allow selecting worktrees. Max depth takes 1 to 16 or stays empty for the server default. `Ctrl+S` starts discovery, which runs as a background job; the wizard says so, polls every two seconds, and can be left at any time (`h` opens the import history, `s` starts over). The Review step shows the discovery hints, the status chips (`f` cycles the filter), a text filter (`/`), and the candidates: new repositories are selected, `Space` toggles an importable one, `Ctrl+A` toggles every importable candidate in view, `a` selects all new ones, and `C` clears. `]` switches to the defaults (fleet, default pipeline, landing mode) and the fleet recommendations: tick Recommend fleets with a captain, choose an idle captain (busy ones are listed but cannot be chosen), edit the instructions (Reset to default restores them), and decide whether the recommendations apply automatically. `Ctrl+S` imports the selection. Results shows the progress while the import runs in the background, the created, skipped, failed, and candidate counts, and each item's outcome and reason (`f` filters by outcome, `Enter` opens the vessel). When fleet recommendations were requested, `]` shows them: while the captain works you can stop it (`x`); when it failed you can retry (`R`); when it finished you can rename a fleet (`r`), edit its description (`e`), move a repository to another fleet (`m`), add a fleet (`a`), remove an empty one (`Del`), and apply them all (`A`, after the confirmation). Applied fleets can be edited and applied again (`E`). The import history lists every batch with its counts and a status filter; `Enter` continues a review or opens the results, and `?batch=ID` opens a batch directly. Leaving a review with `Esc` asks first, because the discovered batch is kept for later. If fleet recommendations are ticked without a captain, or the chosen captain no longer exists, the import is refused with a message that says which.

### Vessel Health

The Health tab (`/vessels/health`) grades every vessel. The summary chips count Fail, Warn, Pass, Unknown, Not applicable, and Not evaluated vessels; `1` to `6` filter to one of them and again to clear it. Beside them are the vessel count and the evaluation progress (or when the last one finished). Tenant administrators run Evaluate all (`E`), Re-evaluate selected (`R`), and Run action (`A`) for marked rows. The filters cover the name, fleet, the overall, dependency, and test statuses (each a multi-select), dirty, CI, divergence, the branch count range, and the last commit range; `X` clears them. Sorting and paging run on the server across all 17 sortable columns, and the filters, sort, and page are written back into the route query just as the dashboard writes them into its URL, so Back, Forward, and links such as `/vessels/health?overall=Fail&sort=VulnerableCount&dir=desc` restore the exact view. The column chooser (`c`) keeps Vessel and Overall pinned; Last commit and Evaluated start hidden.

`Enter` (or View details) opens the health inspector. Its sections switch with `[` and `]` or `1` to `5`: Summary (every measured value, including divergence against the default branch and upstream), Findings (one sentence per criterion, such as "Behind by 5 commits (ahead 2)."), Dependencies (ecosystem, project, package, version drift, vulnerability, and advisory, which `Enter` opens), Overrides, and Raw JSON. Tenant administrators override a criterion or Overall from Findings (`Enter`) or Overrides (`e` edits, `Del` removes after the confirmation, `Ctrl+S` saves the form with an optional note), and re-evaluate the vessel with `e`. `o` opens the vessel and `b` its branches.

### The vessel page and onboarding

A vessel's page (`/vessels/ID`) has Dispatch (`d`, Dispatch with the vessel pre-selected), Manage Objectives (`O`), Manage Fleet (`f`), Onboarding (`g`), Run Check (`k`, which opens the Checks tab's Run Check form for the default branch), Open Workspace (`w`), Health (`h`, the same inspector), and History (`H`) as buttons, and Edit (`e`), Duplicate, View JSON (`j`), and Delete in the action menu (`.`). The Overview panel shows the readiness report, the landing preview for the default branch, every field, and a Concurrency section: voyage slots in use against the limit (warning style when full), running missions, slot wait p50, p95 and max over 24 hours and 7 days, the voyages holding slots, and the missions waiting with their gate and wait (see [SCHEDULING.md](SCHEDULING.md#capacity)); Context shows the project context, style guide, protected branches, dock boundary, and model context; Missions lists the vessel's missions. Onboarding (`/vessels/ID/onboarding`) counts completed steps, blocking issues, warnings, and environments, names the next recommended step (`n` follows its action), and lists the readiness report, the setup checklist grouped into Repository Basics, Workflow Profile, and Delivery Readiness, and the open issues. Its Steps panel lists every unfinished step that has an action; `Enter` follows it.

### Vessel history

View History (`H` on a Vessels row or on the vessel page, or the row and action menus) opens `/vessels/ID/history`: a contribution heatmap of the branch's commits and the commits themselves, newest first. The branch is the vessel's default branch until you pick another with `b` (the branch list comes from the repository).

The heatmap has one column per week and one row per weekday (Sunday at the top), month labels above, and five intensity levels scaled by the busiest day; the dark and light themes shade one square through a green ramp, while the high contrast theme (and `NO_COLOR`) uses a different glyph per level (a dot, then light, medium, dark, and full shade blocks; `.-+*#` with ASCII icons). Days are your local calendar days. The line below the grid shows the total ("42 commits in the last year", or the range when you moved it), the selected day with its count, and the legend. With the heatmap focused, the arrows move the selected day (Up and Down a day, Left and Right a week, Home and End to the ends of the range) and `Enter` lists the commits on or before that day; a mouse click selects a day and a double click lists it. `[` and `]` move the heatmap a year back or forward, no further back than the first commit and no further forward than today. As many recent weeks as fit are shown, and the grid scrolls to keep the selected day in view.

The commit list (`Tab` from the heatmap) shows the local day on the first commit of each day, then the time, how long ago, the short SHA, the subject (`[merge]` for merge commits), the author, lines added and deleted, and the number of files. Older commits load as the cursor gets within five rows of the end, until the "End of history" row. `Enter` opens a commit: the full message, the author and committer with both dates, the parents, and every changed file with its kind, its old path when renamed, the lines added and deleted (or `binary`), and a note when the server listed only the first 200 files. `y` copies the SHA, on the row or in the commit. `t` asks for a date (`yyyy-MM-dd`; anything else is refused in place) and lists the commits on or before it, moving the heatmap when the day is outside it; `l` returns to the latest commits and the last year. Loading, empty ("No commits on this branch."), and repository errors (for example a vessel without a local clone) show in place; `F5` reloads. `.` lists every action with its key, and the status bar shows the keys for the part that has focus.

### Fleets

The Fleets tab lists fleets with their description, vessel count, active state, and created time, filters by name and description, and sorts by name, description, vessels, and created. `n` creates a fleet (name, description, default pipeline), `e` edits, `u` duplicates, and Delete Selected (`D`) removes the marked ones. A fleet's page (`/fleets/ID`) shows its fields and, on the Vessels panel, its vessels with their repository URL and branch (`Enter` opens one, `y` copies the URL).

### Workspace

The Workspace tab of the Vessels hub lists vessels, recent ones first, with their workspace state, branch, active missions, and sync; `Enter` opens a vessel's Workspace (`/workspace/ID`). The Workspace shows the branch, whether the working tree is dirty, the active missions, and the commits ahead and behind, a one-line readiness summary (`r` for the full report), the file tree on the left, and the editor on the right. `Tab` moves between them. In the tree, `Enter` opens a file or expands a folder (folders load as you open them), `Left` collapses or moves to the parent, and `Space` marks files for Plan, Dispatch, and context curation; marked files and any active mission that already touches them are listed under the tree. `n` creates a file (it opens as an unsaved tab and is written on the first save), `N` creates a folder, `R` renames or moves, `Del` deletes after the confirmation, and `i` shows the entry's metadata. Open files get tabs (an unsaved one is marked `*`; `Ctrl+PgUp` and `Ctrl+PgDn` switch, `Ctrl+W` closes), `Ctrl+S` saves with the content hash so a change made elsewhere since you opened the file is refused instead of overwritten, and `Ctrl+E` edits the file in `$EDITOR`. Binary, too-large, and read-only files show a highlighted, line-numbered preview instead of the editor. `k` runs a check, `P` opens a planning conversation on the vessel and `D` opens Dispatch with the marked files (or the open file) as a "Touch only ..." draft (Dispatch carries it in the route query), `C` opens Vessel Context, where Append Selection adds the marked files to the project context, style guide, or model context before you save, `d` reviews the working tree's diff against HEAD in the diff viewer, `t` opens the terminal (one command at a time in the working tree; `Up` recalls earlier commands, `Ctrl+L` clears, and the output stays for the next time), `F` searches the files and opens a match, and `V` switches to another vessel. Expanded folders, recent files, and recent vessels are remembered in `tui.json`.

### Captains and Docks

The Captains tab (`g c`) lists captains with their tier, runtime, state (quarantined captains say until when), current missions, the runtime login they run as (its account, or its name until it is verified, tagged when it is not signed in; "Host default login" for a captain without one), heartbeat, and created time, filtered by name, runtime, and state (and by user for administrators). `n` opens the captain form: name, runtime, the runtime login (see [Runtime logins](#runtime-logins)), model, the inference endpoint for API Endpoint captains, reasoning effort, capability tier, Maximum Concurrent Missions (1 for CLI runtimes and 4 for ApiEndpoint and Mux by default; lowering it leaves running missions alone), the CLI tool permissions policy (Inherit, Refuse, Approve in Armada, or Bypass; only admins and tenant admins can change it, Bypass first shows the strong warning, and on an existing captain it is saved through its own endpoint after the rest of the form), system instructions, and, for Mux captains, the endpoint (the endpoints discovered for the selected login are listed and can be chosen, and Refresh Mux Endpoints reloads them), base URL, adapter type, temperature, maximum tokens, system prompt path, and approval policy. The row menu has View Detail, Open Login (`L`, for a bound captain), Edit, Duplicate, View Tools (`t`, the MCP servers, runtime sources, internal tools, and MCP tools with their reachability), View JSON, View Notifications, Stop (`x`), Recall (`R`), Restart (`r`), and Delete, each with the dashboard's confirmation; Stop All (`X`) freezes the tenant and cancels the running work after asking, and releases the freeze when pressed again. A captain's page shows every field (including its CLI tool permissions policy, or "Inherit (server default)"), the Mux endpoint settings, the quarantine with Lift Quarantine (`q`), and the current mission (Active Missions when it runs several), with Recent Missions on the second panel. View Log (`l`) opens the captain log at 500 lines with the server's readable formatting (tool calls named, secrets redacted, noise dropped); `r` switches between readable and raw, and the usual log keys apply. The page's Edit form adds the allowed duties.

The Model Profiles tab (`/captains?tab=profiles`; `/model-profiles` redirects there) lists the models as served with their runtime, provider, served context, tier and outcome-data tier suggestion, filtered by model on the server. A profile's page (`/model-profiles/ID`) shows the served context and its source, tools and MCP as set by an admin or as probed, the tier and suggestion with its reason and samples, and the recovery policy and timeouts as override / value in effect (timeouts also show their source and the speed scale). Admins edit the tier, recovery policy and timeouts with `e`; a blank number clears that override, and the limits match the server's.

The Reliability tab (`/captains?tab=reliability`) shows each model and employee over the last 14 days: attempts, completion, failures, repairs, tier-ups, the Unclassified rate and the top failure kinds, filtered by model and employee and sorted on the server. The line above the table summarizes the latest acceptance gate report, and `g` shows it as JSON.

The Battery Runs tab (`/captains?tab=battery-runs`) lists Full captain evaluations, acceptance gate runs and measurements of reviewers, newest first, filtered by status. Measure the reviewers (`M`, administrators) lets every employee that checks work review changes with planted defects: it asks for a captain and the runs, shows what will run and roughly how many tokens it uses, and starts only after a yes. Cancel Run (`x`, queued or running runs only) asks first, then cancels the run's open mission and releases its dock.

The Docks tab lists the git worktrees provisioned for captains with their vessel, captain, branch, worktree path, active state, and created time, filtered by branch and worktree path. Deleting a dock also cleans up its worktree. A dock's page (`/docks/ID`) shows every field and, when the dock recorded them, its starting point: the start commit, target and working branches, recent commits on the relevant paths, and the subject terms already in the tree.

### Runtime logins

A runtime login is one vendor account for one harness (Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, Pi,
or Mux) on one host, the Admiral or a Harbor. A captain bound to a login runs as that account; a captain without one
uses whatever the host is signed into. Several captains can share a login, and then share its quota.

The Logins tab (`/captains?tab=logins`; `/captains/logins` redirects there) lists every login with its account (the
login name when no account was reported, as on the dashboard), harness, status, what is left of the 5-hour and weekly
limits, bound captain count, host (the Admiral's host name for the login), and the login name when it differs from
the account, filtered by name, account or ID, harness, and status. The account is shown exactly as the server returns
it, so it is masked when the server's identity display setting says so. Status always carries a text marker (`+`
Signed in, `!` Signed out, Expired, or Inactive for a drained login, `x` Host unreachable or Check failed, `-` Not
verified) as well as its color; the words match the dashboard, Helm and Harbor. The usage columns come from the list
itself (`includeUsage`) and the captain count from one captain list, so the tab makes no request per row. Usage bars
fill one `#` per 20 percent used and end with the percent left, as the dashboard's bars do (`####-  19%` under "5h
left"), so they read in a monochrome terminal; `-` alone means no usage has been observed yet. The 5h, week and
captain columns sort as numbers (`s` on the focused column; ascending puts the login with the least left first, and
unknown usage last). The account never drops off. At 120x40 with the sidebar shown the table keeps account, harness,
status, both bars, captains and host. When the table is too narrow for that (80x24), Name and Host drop first and then
the usage columns switch to percents only ("5h left", "Wk left") and the captain count to "Capt", so account, harness,
status, both limits and the captain count all stay on screen. Hidden columns come back with `c` (Columns) or a wider
terminal.

A text capture of the tab at 120x40 with example accounts is in [tui-screens/logins-120x40.txt](tui-screens/logins-120x40.txt);
the UX pass 1 captures of every login surface at 80x24 and 120x40 are in
[runtime-logins/ux-pass-1/tui](runtime-logins/ux-pass-1/tui) (regenerate them with `ARMADA_TUI_UX_DIR` set and the
`Tui.UxCaptures` suite).

Keys on the list: `Enter` opens the login, `v` verifies the login under the cursor on its host, `i` shows its sign-in
commands, `d` discovers logins already on a host (the Admiral or a Harbor) that Armada does not track and adopts the
one you pick under a name (adopting verifies it), `n` adds a login, `e` edits it, `.` opens the row menu (Verify, Sign-in commands, Edit, Set API key for
API-key logins, Drain, View JSON, Copy ID, Copy account, Delete), and `Del` deletes it after asking; deleting a login
returns its captains to the host default login and does not sign the account out. Adding, verifying, and changing
logins needs a tenant administrator; everyone else sees the list read-only. The list refreshes on `login.changed`
and `usage.snapshot`.

The Add Login form takes a name, the harness, the host (the Admiral host or a Harbor), the mode (sign in to an account
in its own directory, use the host default login, or API key), the config directory (blank picks a managed directory
under `~/.armada/logins/`), a concurrency cap, notes, and whether it accepts new missions. The API key field is masked,
appears only for API-key logins, is sent once, and is never shown again; the login keeps only the last four characters.
After you add a login that needs a sign-in, its sign-in commands open: run one on the login's host, sign in in the
browser, then verify. Armada never runs the command for you.

A login's page (`/captains/logins/ID`) has four panels. Overview shows the account, status and its detail, the next
step when the login is signed out, expired, or unverified, the harness, host and platform, mode, directory, API key
preview, organization, plan, expiry, last verification and renewal, cap, and notes. Usage repeats the two bars and
lists every window of the newest snapshots with their reset times. Captains lists the bound captains; `Enter` opens
one. Sign-in lists one command per shell the host supports, the host's preferred shell first; `y` copies the command
under the cursor. Actions: Verify (`v`), Sign-in commands (`i`), Open sign-in terminal (`t`, for every login that signs
in; when the login's host cannot open a terminal, which for an Admiral login needs
`RuntimeLogins.AdmiralOpensSignInTerminal`, it says so and points at the sign-in command),
Edit (`e`), Set API key (`k`), Drain (`D`, which then says whether the login is idle or how many missions still run),
View JSON (`j`), and Delete.

In the captain form, Credential Harbor sits directly above Runtime login, because it picks the host whose logins the
list offers. Runtime login offers "Host default login" first, then the logins of the chosen runtime on the
captain's host (`LaunchHarborId`): its Credential Harbor, or the Admiral when that is Automatic. Changing the runtime or the Credential
Harbor refilters the list, and the hint under the field shows the chosen login's status and account. A login on
another host or harness is shown as such and the server refuses it. Choosing Host default login on a bound captain
unbinds it. The field is hidden for API Endpoint and Custom captains, which have no harness login.

Activity > Account Limits groups the usage snapshots by login (`Login: name (account), host`), logins by name, with
snapshots from captains on the host default login last.

## Delivery

Deployments. The Deployments tab (`g d`, or `/delivery?tab=deployments`) shows total, pending approval, running, succeeded, and failed or verification failed deployments, filters by search, status, verification state, and vessel on the server, and refreshes live on `deployment.changed`. `n` opens Create Deployment: choosing an environment fills in its name and vessel, choosing a release fills in an empty vessel, and the vessel narrows both pickers. A deployment's page (`/deployments/ID`, or `/deployments/new` to create one) has Approve (`a`) and Deny (`r`) while it waits for approval and Verify and Rollback afterwards, each confirmed with the dashboard's wording, plus Open Workspace, Run Check, Sync GitHub Actions, Runbook, Create Incident, Open Release, Edit (`e`), View JSON (`j`), and Delete. Its panels are Overview (status, verification, approval, monitoring window, regression alerts, the deployment's fields, the monitoring summary, and identifiers with links), Linked Checks, Runbook Executions, and Request Summary with a bar chart of the request buckets.

Environments. Delivery, Environments (`g d`, then `]` to the Environments tab, or `/delivery?tab=environments`) lists deployment targets with an overview line (total, active, default targets, require approval) and filters for search, kind, vessel, and active state. The filters run on the server and can be deep linked, for example `/delivery?tab=environments&kind=Production`. Press `n` to create an environment, `e` to edit, `.` for the row menu (Open, Edit, Duplicate, View JSON, Copy ID, Delete), and `Enter` to open it. The detail screen has Deploy, Run Check, Create Incident, and Runbook actions, which open those screens already filled in from this environment, along with Open Workspace, View JSON, Duplicate, and Delete. The Overview panel shows every field. Tenant administrators also get an Environment panel that edits every field, including the rollout monitoring window and interval, regression alerts, and the reusable verification definitions: `a` adds a definition, `Enter` edits it in a dialog, `Space` toggles it active, `Del` removes it, and `Alt+Up`/`Alt+Down` reorder. `Ctrl+S` saves. `/environments/new` opens the same editor for a new environment.

Releases. The Releases tab (`/delivery?tab=releases`) shows total, shipped, candidate, and failed or rolled back counts, filters by search, status, and vessel, and lists each release's linked work and publish time. `n` and `e` open the release form, where voyage, mission, and check run IDs are entered one per line or comma separated. A release's detail screen has Deploy and Run Check actions (prefilled), View JSON, Refresh Derived Fields, and Delete. Its panels are Overview, Release (the editor, saved with `Ctrl+S`), Linked Work (each voyage, mission, and check opens with `Enter`), Linked Backlog Items (`.` offers View History), Deployment Evidence, Artifacts, and GitHub Pull Requests (`Enter` opens the pull request in your browser). `/releases/new` creates a release; when a backlog item or check run hands one off, the form arrives prefilled and the new release is linked back to those backlog items.

Incidents. Open Delivery and switch to the Incidents tab (`g d`, then `]` or `Alt+5`), or deep link `/delivery?tab=incidents&status=Open&severity=Critical`. The overview line counts total, open, monitoring, mitigated, and closed or rolled back incidents. The search, status, and severity filters are applied by the server, and the list refreshes on its own whenever an incident changes. `Enter` opens an incident, `.` shows Open, View JSON, Copy ID, and Delete, and tenant admins press `n` for Create Incident. Other screens hand off a prefilled incident by opening `/incidents/new`, which shows the full form. The incident page lists every field, the linked deployment, environment, and release (press `Enter` on a link row to follow it), and the runbook executions. Its actions are Plan Hotfix, Dispatch Hotfix, Runbook (starts a runbook execution with the hotfix prompt filled in), Rollback Deployment (asks first, then records the rollback on the incident), Open Deployment, Open Environment, View JSON (`j`), Edit (`e`), and Delete (`Del`).

Checks. The Checks tab (`/delivery?tab=checks`) counts total, passed, failed, and running check runs. It filters by vessel, status, source (Armada or External), and check type on the server. Each row shows how the run compares with the previous comparable run (same vessel and type, preferring the same branch, profile, or environment), marked when it regressed or improved. `n` opens Run Check: pick a vessel and the dialog shows the resolved workflow profile, its commands, and a preflight readiness report. The check types narrow to what the profile can run, and preflight errors block the run. When a deployment, environment, runbook, or release screen asks you to run a check, the dialog opens on this tab already filled in. A check run page (`/checks/:id`) has panels for the overview, the comparison with every delta, test results and coverage, artifacts, and the output log (follow with `f`, search with `/`, copy with `y`). Its actions are Retry (`r`), Draft Release (opens a new release prefilled with the run, its mission, and its voyage), View JSON (`j`), and Delete (`Del`, confirmed).

The Runbooks tab (Delivery, `g d` then `]` until Runbooks, or `/delivery?tab=runbooks`) lists runbooks with their binding to a workflow profile, environment and default check, their step and parameter counts, and their executions. The overview line counts runbooks, active runbooks, executions and running executions. Type `/` to search, or pick All states, Active or Inactive; both filters run on the server. `n` creates a runbook, and `.` opens the row menu with Open, Duplicate, View JSON, a "Running: N" shortcut when executions are running, and Delete for runbooks you may edit. When a deployment or incident hands off a runbook execution, the tab says so, and the runbook you open next starts its execution with those defaults.

A runbook (`/runbooks/ID`, or `/runbooks/ID?executionId=EXEC` to open one execution) has four panels: Overview, Runbook, Executions and Execution Progress. The Runbook panel edits the definition in place: overview Markdown in the field or in your editor with `Ctrl+E`, and parameters and steps with `a` to add, `Enter` to edit, `Del` to remove and `Alt+Up`/`Alt+Down` to reorder. `Ctrl+S` saves. `x` starts an execution. On Execution Progress, `Space` ticks a step, `Enter` edits its note, and `Ctrl+S` saves progress. Mark Completed and Cancel Execution ask for confirmation, and Run Check opens the Checks tab's Run Check form prefilled for the runbook's environment.

## Configuration

Workflow Profiles. Configuration, Workflow Profiles (`g o`, then `]` to the tab, or `/configuration?tab=workflow-profiles`) lists the command profiles that tell Armada how a project builds, tests, packages, releases, deploys, and verifies itself. The overview line counts profiles, active profiles, defaults, and environment targets. The search, scope (Global, Fleet, Vessel), and status filters are applied on the server and can be deep linked, for example `?scope=Fleet&status=active`. `n` opens the quick form for the core details, `Enter` opens a profile, and `.` offers Open, Edit, Duplicate, View JSON, Copy ID, and Delete. Anyone can create a profile; profiles made by non-administrators are personal, and only a profile's owner or a tenant administrator can edit or delete it.

The profile screen (`/workflow-profiles/ID`, or `/workflow-profiles/new` to create one) is a full editor. The Profile panel holds the name, scope, fleet or vessel, defaults, language hints, expected artifacts, the required inputs (provider, environment scope, key or path, note), every command from lint through changelog generation, and the per-environment deploy, rollback, smoke test, health check, and verification commands. Long commands open in `$EDITOR` with `Ctrl+E`, and `Ctrl+S` saves. `v` validates the current values on the server and switches to the Validation panel, which lists errors, warnings, available check types, and the resolved commands. Preview for Vessel shows how the profile resolves for a vessel you pick. The panels are Profile, Validation, Vessel Preview, and Details.

Project Profiles. Configuration, Project Profiles (`/configuration?tab=project-profiles`) lists per-project customizations that bind a default pipeline, a workflow profile, employee prompt overrides, and skills, resolved global to fleet to vessel. The overview counts profiles, active profiles, defaults, and employee overrides, and the search, scope, and status filters work the same way as on Workflow Profiles. `n` creates a profile and `.` offers Open, Edit, View JSON, Copy ID, and Delete, subject to the same ownership rules. The project profile screen (`/project-profiles/ID`) edits the profile in place. Employee overrides are a list: `a` adds one (employee, prompt template, enabled, additional instructions), `Space` turns one on or off, and `Enter` edits it. Skills are one per line. On the Employee Prompt Diff panel, pick an employee and choose Preview (or press `p`) to compare the base prompt with the effective prompt as a diff, with removed lines marked `-` and added lines marked `+`.

Skills and Playbooks. Configuration, Skills (`g o`, then `]` to the Skills tab, or `/configuration?tab=skills`) lists reusable capability snippets with totals for active, inactive, and categories. The search box and category picker filter on the server. `n` creates a skill and `e` edits the selected one, in a form whose Content field edits inline or opens in `$EDITOR` with `Ctrl+E`. Anyone can create a personal skill, while editing and deleting follow the dashboard's scope rules: tenant-wide items belong to administrators, personal items to their owner. `Enter` opens `/skills/ID`, with Overview and Content panels. Playbooks (`/configuration?tab=playbooks`) work the same way for Markdown playbooks, add Duplicate to the row menu, and the detail page `/playbooks/ID` shows character, line, and heading counts beside a rendered preview.

Endpoints, Harbors, and Memory. Endpoints (`/configuration?tab=endpoints`) manages embedding and inference model endpoints. The Health column shows the latest status and a short history strip (`+` ok, `x` failed, `~` mixed). `h` opens the health detail with uptime, history span, consecutive results, the last error, and a chart, and `v` validates the endpoint against its model, there or from the list. Administrators run a health sweep with `H`. The endpoint form checks the provider rules before saving and never shows a stored secret; leave the key blank to keep it. Harbors (`/configuration?tab=harbors`) lists connected host runners; `Enter` shows details and capabilities, `t` enables or disables routing, and administrators register, edit, and delete harbors. Under the table, the **Activity** panel charts the selected Harbor (the same numbers as the dashboard's Harbor charts): totals, jobs over time as stacked bars (missions and interactive, finished and failed, each with its own glyph), slot usage as a sparkline against the capacity, link health as a one-line strip (a full block for connected, a shaded block for reconnecting, `X` for down, and a dot for no data; `#`, `~`, `X`, and `.` in ASCII icon mode) with a legend and the disconnect count, launch speed per runtime (median and p95 time to first output and total runtime), and token totals. `r` cycles the range (last 24 hours, 7 days, hour), and `u` opens Token Usage filtered to that Harbor. Moving the cursor loads the next Harbor's activity. The panel is a Tab stop; when it is taller than its box (at 80x24), `Up`/`Down`, `PgUp`/`PgDn`, `Home`/`End`, and the wheel scroll it, and the status bar says so while it has focus. Memory (`/configuration?tab=memory`) pages through durable memories on the server with type and search filters; `Enter` shows the JSON and `Del` deletes after confirmation, and as a TUI extension `n` and `e` create and edit memories.

Org Chart. Organization (`g r`, or `/organization?tab=chart`) shows who reports to whom as a tree, and is where you change it. An employee is a role in the organization, with its own instructions and routing; its duties say what kind of work it takes, such as Build or Judge. Each line gives the name, title, duties, and number of direct reports, and marks frozen and retired employees. `Right` opens a manager's reports and `Left` closes them, or moves to the manager when there is nothing to close; `Space` does either, and `+` and `-` do it for everyone. `x` shows or hides retired employees, `Enter` opens the employee, `j` shows its team as JSON, and `.` lists the actions. The tree follows changes made elsewhere and keeps what you closed closed.

![The org chart at 120x40](../assets/screenshot-tui-3.png)

Changing the tree. Each change asks what it needs, asks the server what it would do, and sends nothing until you confirm; a change the server would refuse shows why and stops there. `m` (Move To) moves the selected employee, with everyone below it, under another manager or to the top of the tree. You choose from the employees that are not below it, and the confirmation names the permissions that are taken back because the new manager cannot pass them on. `Del` retires the selected employee: choose who takes its direct reports (its manager unless you say otherwise) and, if you like, a reason; the confirmation lists the reports that move, its work that is not finished, and the permissions that stop with it. Built-in employees cannot be retired. `u` (Bring back) gives a retired employee work again: show the retired ones with `x`, select one, and confirm. It returns with the definition it had, under its old manager if that one still works here; permissions that stopped stay stopped, and the employees that moved stay where they are. `f` freezes the selected employee, either with everyone below it (filled in) or alone, with the same count and confirmation as `F4`. `n` opens the hire form under the selected employee: a name, an optional title, a template from the library or the duties you choose, the manager, and a reason. The confirmation says whether the hire happens now or, because it is outside the limits, goes to Needs You as a hire request for a person to approve.

Directory. Organization, Directory (`/organization?tab=directory`) finds employees by words in their name, title or card, by duty, by skill, or by tag, and says how each one is reached (directly, through its manager, or through a team connection). Words, skill and tag apply on `Enter`; a duty applies as soon as you choose it. `Enter` on a row opens the employee. `?text=`, `?duty=`, `?skill=` and `?tag=` fill the filters from a link. Open to says who outside the organization can reach each employee: Nobody, Tenant (people and agents of this tenant, and the peers you let in) or Anybody (its Agent Card is public too). Employees that run somewhere else are marked `(remote)`.

Opening an employee to the outside. `o`, in the Directory or on an employee's page, asks who can reach it. The confirmation says what that setting means, the address callers use, what its Agent Card shows, and which peers can then send it tasks; nothing is sent before you confirm. Closing one names the peers that lose it. Only the employee's owner and administrators are offered this, and opening an employee further is something only a person can do. The employee's Overview shows the setting and the address.

Remote employees. `n` in the Directory adds an agent that runs somewhere else: A2A (its Agent Card says what it does) or MCP (one tool of a tool server), its address, its duties, its manager, and the secret from the Vault that is sent to it, if it needs one. The confirmation says which address Armada connects to, what text and which secret leave the Admiral, and who can give it work. Its page then shows its state, its address, whether its card's signature is verified, and the last error. `f` reads its card again. When the card changed, the agent gets no work until `a` accepts the new card, after a confirmation that lists what changed. An agent that a peer announced waits the same way: `a` accepts it with a manager and duties.

Peers. Organization, Peers (`/organization?tab=peers`) lists the agent systems of others that may send tasks, with what each may ask for; the State filter also shows the removed ones. Administrators register one with `n`: its name, the employees it may ask, or every employee with a duty, and how many tasks it may send. The confirmation names the employees it reaches now and the ones in its scope that are still closed. Its credential is shown once and stays until you close it; `y` copies it. `Enter` opens `/peers/ID`; `e` changes a peer, `p` pauses it or lets it call again, and `Del` removes it for good, each after a confirmation.

Employees. Organization, Employees (`g r`, then `]` to the Employees tab, or `/employees`) lists every employee with its prompt template, visibility, built-in and active flags, sorted by name. Type `/` to filter by name, description, or template; `s`/`S` sorts the focused column. `n` creates an employee (name, description, prompt template, and, for administrators, tenant-wide or personal scope), and `.` opens the row menu: View Detail, Edit, Duplicate, Edit Backing Prompt, View JSON, Copy ID, and Retire, which asks and shows the same as `Del` on the Org Chart. A retired employee has Bring back (`u`, here and on its own page) in its place, and cannot be edited until it is back. Built-in employees cannot be retired, and you can edit only what your role and the item's scope allow. `Enter` opens `/employees/ID` (a name works too), and `?tab=overview`, `definition`, or `history` opens a panel. Its Overview panel shows the title, the default captain, and links to the manager and the prompt template. Its Definition panel edits the template's description and content in place; press `Ctrl+E` to edit the content in `$EDITOR`. Save Prompt, Reset to Default (with confirmation), and Open Full Template are in the action bar and the Actions menu. Edit (`e`) changes the description, template, and default captain. Its History panel lists the revisions of the definition, newest first, each with who changed it (and the person who asked, if one did), with `*` on the one in use: `Enter` reads one, `d` compares it with the definition in use, `p` compares it with the revision before it, and `b` rolls back to it after a confirmation. Rolling back makes a new revision with the old definition; the text of the prompt template stays as it is now, so edit the template to change it. Below the revisions, Trials lists each trial and shadow run of a draft revision, with its state, its outcome (better, worse, or inconclusive) and how many missions passed with the new revision and before it; `Enter` reads one. On a draft revision, `T` (Try This Revision) asks how to try it: a trial, in which a share of the employee's real missions use it until a number of them have finished, or a shadow run, which replays its finished missions and writes nothing. The confirmation says what will happen before the trial starts. `X` stops a running trial after asking for an optional reason; its revision is rolled back and the one before it is used again. The old `/personas` addresses open these screens.

![Employees at 120x40 with the sidebar hidden](../assets/screenshot-tui-5.png)

Pipelines. Configuration, Pipelines (`/pipelines`) shows each pipeline's stage chain, for example `Software Engineer -> Code Reviewer [review]`. The create and edit form keeps the stages in a list: `a` adds a stage, `Enter` edits one (employee, optional, review gate, and whether a denied review retries the stage or fails the pipeline), `Del` removes it, and `Alt+Up`/`Alt+Down` reorders. The stage editor also has a Captain Target section (the target selector without the preview) that pins the stage to a captain, a login or a runtime, with a strategy and Strict; a mission target and a voyage assignment win over it, and Default routing leaves the stage to its employee. The stage table shows each stage's target. The form also sets the Judge strength rule: Off, Wait (the default for a new pipeline; review waits until a captain stronger than the one that built the work is available), or Proceed and flag; a pipeline stored without a rule shows as Off. The detail screen, `/pipelines/NAME`, shows an Overview and a Flow panel with the chain and a stage table. `r` runs the pipeline: choose a vessel, a title, and an objective, and Launch Voyage opens the new voyage. Built-in pipelines cannot be deleted; deleting any other pipeline asks for confirmation.

Prompts. Configuration, Prompts (`/prompt-templates`) filters by category (mission, employee, structure, commit, landing, agent, import), name, and description; a link such as `/configuration?tab=prompts&category=employee` opens with the category set. `.` offers Edit or Open, Duplicate, View JSON, and Reset to Default for built-in templates. `n` opens `/prompt-templates/create`, which requires a name, category, and content. On a template page, the Template panel edits the description and content with a character count and an unsaved marker; `Ctrl+E` opens `$EDITOR` and `Ctrl+S` saves. `Ctrl+P`, or the Parameters panel, inserts a placeholder such as `{MissionId}` at the cursor, grouped by Mission, Vessel, Captain, Pipeline Context, and System. Reset to Default restores a built-in template after confirmation.

### Plan review

When a Plan stage has handed in its plan, its mission page has Review Plan (`s`), which opens `/plans/ID` (the id is that of
the Plan mission). The line on top says how many slices do not fit. The list shows each slice with a mark in words (Fits,
Too large, No captain can take it, or Size not checked), who does it, the captain, the tier and the estimate. Below the
list, the selected slice is explained in sentences: the size expected, the limit it is compared with, and what to do about
it. `w` or `Enter` gives the slice to another employee, tier or captain. Only what you choose is changed, and a message says
what the mark was and what it is now. Only administrators change a slice, and only until the plan is dispatched.

An employee's page has a Size and Tools panel (`?tab=limits`). Largest task it does reliably shows the size somebody set
beside the one Armada measured, and how often such work passed the first time: `n` sets a size, `w` changes it, `a` takes
over the measured one after a confirmation, and `x` removes it.

Its Track record panel (`?tab=track-record`) shows how many planted defects the employee found, how many clean changes it
stopped by mistake and how many of its findings held up, each with its counts and likely range. With few samples the range is
shown instead of one number, and without any it says that nobody has measured it. `M` measures it, for administrators. The
smallest share of planted defects a reviewer must have found, per tier, is under Minimum for Reviewers on the Server page;
it is not set until a person sets it.

### Put a pipeline together

`o` on Configuration > Pipelines opens `/pipelines/compose`, for a pipeline made for one piece of work. `n` adds a step
(employee, duty, and whether a person approves it), `Enter` changes one, `Del` removes it and `Alt+Up` or `Alt+Down` moves
it. What speaks against a step stands beside it and is read again after every change; the selected step's objection is below
the list in full. `g` suggests pipelines by how similar work went with them and starts from the one you pick, `w` changes the
description of the work, and `t` sets the Judge strength. `u` takes the pipeline to Dispatch for this work only, and `k`
keeps it under a name.

### Work without a repository

A question, a report or a comparison needs no repository. Press `N` on Missions, or `Alt+N` on Dispatch, to send one: say
what should be done, who does it, and whether it needs files. It can start with artifacts, with a folder template, or with
the directory its employee keeps. The form asks for nothing about repositories. The mission's page names the files it handed
in first (`a` opens them), says where it works, and leaves out the branch, the commit and the landing fields. `W` says who
has the mission, which captain runs it, why, and which captains were passed over.

`/artifacts` lists the files that work was given or handed in; a mission, a lineage and a conversation each open their own.
`Enter` previews one: Markdown and text as text, a CSV or TSV file as a table, JSON indented. Another kind of file, or one
over the preview limit, is not read; `s` on its page (`d` in the list) saves it to a file. Control characters in a file are
never sent to the terminal.

Vessels, Workspace has a second view, Scratch Workspaces (`/vessels?tab=workspace&section=scratch`): the directories of work
that has no repository. `/workspace/scratch/ID` shows the files; `Enter` reads one or opens a folder, `e` changes a text
file, `/` searches, and `Del` cleans the directory up after a confirmation.

### Tool servers

Configuration, Tool Servers (`/configuration?tab=tool-servers`) lists the programs that give employees more tools, what their
tools can do, and whether they answered last. `n` adds one; the confirmation shows the command or address that runs will use.
`k` checks one now, and `g` gives it to an employee. The employee's Size and Tools panel does the same from the other side:
`g` gives a tool server and `t` takes one back. Before you give a tool server that changes something or reaches outside, the
confirmation says that Armada does not see its calls and that shadow runs of the employee are refused it.

### Standing orders and wakes

A standing order is something an employee looks after by itself. Organization, Standing Orders (`/organization?tab=orders`)
lists them with who follows each, when it looks next and what it found last; the State and Employee filters narrow the
list. `n` writes one: what it should keep an eye on, in your own words, what good looks like, what it may do about it, and
when it should come to you. It then looks between two intervals, less often while nothing happens, or at fixed times with a
cron expression. An interval below the five minute floor is refused, and the message says why and what to do instead. Each
look is a run that costs tokens, which the form says too. `e` changes an order, `k` wakes it now, `p` pauses it or lets it
go on, and `Enter` opens `/standing-orders/ID`.

![A standing order at 120x40](../assets/screenshot-tui-7.png)

An order's page has three panels. Overview says when it looks next and why an order that stopped is waiting. Wakes
(`?tab=wakes`) draws the interval over time, one column for each wake: the taller the column, the longer it had waited, with
a mark below it for what it found. Looks that found nothing are drawn muted. Below the drawing is the list of wakes.
Revisions (`?tab=revisions`) lists what changed; `d` compares a revision with the one before it.

The Wakes view of the same tab (`/organization?tab=orders&view=wakes`) lists the wakes of every order, filtered by what they found, why they woke
and the employee. `Enter` opens `/wakes/ID`: what it found and what that means for the next look, what it said, why it woke,
how long it had waited, and the conversation, work or lineage it belongs to. `Answer in Needs You` is there when the order
waits for a person.

A one-time wake has an employee look at something once, later. `W` on an employee (`/employees/NAME`) asks what it should look
at and after how long (`30m`, `2h`, `1d`, at most `30d`). It is in the Wakes view until its time, with the state Waiting; on
its page `x` cancels it and `c` opens the conversation it answers in. An employee's page also says when it wakes next and why,
or that nothing wakes it, and so does the Org Chart.

### Triggers

A trigger starts work when something happens outside a person's request. The Triggers view of
Standing Orders (`/organization?tab=orders&view=triggers`, the address the dashboard uses too) lists them for administrators; `n` sets one up for a webhook, GitHub or an Armada event. The
signing secret is shown once and stays until you close it; `y` copies it. `t` tries a trigger with a sample: it shows what
would start, for whom, and the text the employee would read, and starts nothing unless you say so. `/triggers/ID` says how
the sender is set up, and its Deliveries panel (`?tab=fires`) is the log of what arrived, the answer, and what came of it.
`Enter` reads a delivery; for a refused one it also says what to do. `o` opens what it started, `N` makes a new signing
secret.

### Reports, the desk, incoming items and notes

Organization, Reports (`/organization?tab=reports`) lists what employees report to those above them and the briefs written
for you; `b` opens the newest brief. A report reads as text. Its Figures and sources panel (`f`, or `?tab=figures`) lists each
number: `Enter` on one Armada counted opens the records behind it, and one the writer gave is marked as such.

An employee's page has three panels for its own work. Desk (`?tab=desk`) is what a manager sees: how things are, its team,
what waits from below, and its last wakes. Incoming (`?tab=incoming`) is the employee's inbox: messages, escalations and
wakes, with who sent each and what became of it. Memory (`?tab=memory`) lists its notes with who wrote each and where it
comes from, such as a person, a mission or outside text; `n` writes one, `w` changes it, `p` pins it and `x` removes it.

### Notifications

Settings > Integrations > Notifications (`/server?tab=integrations&part=notifications`) has three parts. What reaches you says, for each kind of item, whether
it goes to your phone at once, waits for the brief, or stays in Needs You, and sets quiet hours with their time zone; a
refresh never replaces what you have typed and not saved. Administrators also see Webhooks, the addresses Armada posts
events to, and Deliveries, what was posted and what came back.

## Activity and System screens

These are the Activity hub (`g y`), the API Explorer (`g x`), and the Settings hub (`g s`). Every screen uses the dashboard's wording, so the language picker translates them like the rest of the shell. Lists share the grid keys from the key map; screen actions also appear under Actions in the menu bar (`F10`) and in the command palette, so `Ctrl+K` then "Export CSV" or "Backup Now" runs the action on the current screen. Anything that writes a file (exports, backups, saved responses) asks for a path first, suggests a file name in the current directory, expands `~`, and asks before overwriting an existing file. Restores ask for a file and then for confirmation.

### Viewing activity

The All Activity tab is the unified timeline: backlog, conversations, dispatch, releases, deployments, incidents, API requests, and events in one list, newest first. The cards at the top count the visible entries, errors, warnings, and distinct source types, and a line under the filters breaks the entries down by source. Filter by free text, backlog item, actor, vessel, source type, or postmortem context, then press `Enter` in a text field or `a` (Apply) to reload; Reset clears every filter. `Enter` on an entry opens the record it points to, and the row menu (`.`) also offers View JSON for the entry's metadata, Open Workspace for its vessel, and Delete for entries that come from the API request log. Deep links such as `/activity?source=history&actor=alice&postmortemOnly=true` open with those filters applied.

Saved views remember a set of filters under a name. Press `w` to save the current filters and `v` to open the list, where you can apply or delete a view. Views are kept in `tui-activity-views.json` next to `tui.json`, so they follow your preferences file rather than a browser. Export JSON, Export CSV, and Export Markdown write up to 5,000 entries that match the current filters, with the same content as the dashboard's downloads, to a file named `armada-history-<timestamp>` by default.

The Token Usage tab charts model tokens over the last hour, day, week, or month (`h`, `d`, `w`, `m`). The cards show total, input, output, and cached tokens, and a note says how many records were estimated rather than reported. "Usage over time" stacks each model's tokens per time bucket, or with `t` splits them into input, output, and cached tokens. `b` switches between stacked bars and lines, and every series has its own glyph as well as its own color. "Usage by model" ranks models by total tokens. Where the dashboard copies a chart as an image, the TUI copies it as a tab-separated table (`y`), and `e` exports the time buckets with a column per model as CSV. Opened from a Harbor (`?harborId=`, the Harbors screen's `u`), the page shows only captains run on that Harbor and says so above the totals; `x` shows every Harbor again.

### API request history

The API Requests tab lists the API traffic the server has captured. Four cards show the total requests, success rate, failures, and average duration for the current window, and the Activity chart stacks successful and failed requests per time bucket; move to its range tabs with `Tab` and use `Left` and `Right` to choose Last Hour, Last Day, Last Week, or Last Month. Press `f` to show the filters: method, status code, route, principal, credential, result, from, and to. A global admin also gets a tenant filter, and global and tenant admins get a user filter. Text filters apply on `Enter`, pickers as soon as you choose, and Reset returns to the last 24 hours. Failed requests show a `!` before the status code.

`Enter` on a row opens the request detail drawer: entry ID, principal, auth method, status, duration, capture time, path and query parameters, request and response headers, and both bodies, noting when a stored body was truncated. In the drawer, `r` replays the request in the API Explorer, `Del` deletes the entry, `y` copies one block or everything, and `Esc` closes it. A link to `/requests/<id>` opens the drawer directly. To delete in bulk, mark rows with `Space` and press `Del`, or use Delete Visible Range, which reads Delete Filtered once other filters are set. Every delete asks for confirmation.

### Events and jobs

The Events tab is the system event log. It pages on the server, and the filter row narrows the current page by event type, entity type, and message as you type; admins also get a User picker. The row menu offers View Detail, View JSON, Delete, and links to the entity, captain, mission, vessel, and voyage. `Enter` opens the event's detail page, which pretty-prints a JSON payload; `Enter` on a linked field opens that record and `y` copies the field.

Jobs lists background jobs with their kind, status, progress, and the error reason of failed jobs. `x` cancels the selected job while it is still queued or running. The list refreshes on the screen's auto-refresh interval and with `F5`.

### Using the API Explorer

The API Explorer reads the server's live OpenAPI document. Pick a category, type part of a path or summary into the filter, and choose an operation. The builder fills in path, query, and header parameters with their example or default values and, for operations that take a body, an example JSON body built from the schema; `Ctrl+E` edits the body in `$EDITOR`. The Request Preview line shows the exact URL that will be called. `F9` sends the request with your session's credentials and `F8` aborts it. The response pane shows the status, content type, duration, and size, with Preview, Body, Headers, and Code views; the Code view shows the request as curl, JavaScript fetch, or C#, and works before you send anything. `y` copies the current view, Save Response writes the body to a file, and OpenAPI JSON and Swagger open in your browser. Replay in API Explorer, from the request history, opens the matching operation with the captured path values, query values, headers, and body filled in, minus your stored session token.

### Changing settings

The Server tab of Settings shows the Admiral's health, uptime, connection (Live over the WebSocket or HTTP), and remote tunnel, then the server details and every settings section the dashboard has: Server Configuration, Rebuild Armada, Agent Settings, Conversation Settings, Repository Health, Vessel Import, Fleet Actions, CLI Tool Permissions, Usage capture, Captain selection, Runtime Logins, Data Retention, Black Box Retention, Executives, Minimum for Reviewers, Usage Cost (Weathertop), Remote Control, MCP Configuration, and System Paths. Move through the page with `Tab` and `Shift+Tab`; it scrolls to follow you. Each section saves on its own: press `Ctrl+S` anywhere in a section or use its Save button. Values are checked with the dashboard's messages and a section with an invalid value will not save. Vessel Import, Fleet Actions, Data Retention, and Executives save only after a change and offer Discard changes. The header says "Unsaved changes" while any section has edits, and a refresh never overwrites them. Lists such as allowed roots take one entry per line, and `Ctrl+E` opens them in your editor. Masked secrets in Remote Control are revealed with `Ctrl+R`, and turning on the tunnel asks for confirmation. Repository Health and CLI Tool Permissions are editable only by a global admin; others see them read-only. CLI Tool Permissions holds the default policies of turns and of missions, the seconds after which a waiting run is stopped (10 to 3600), and whether owners may approve their own requests; choosing Bypass for a default first shows the strong warning, and cancelling keeps the previous value. Data Retention includes how long decided CLI permission requests are kept. Executives holds whether the captain reports the results of finished work, milestone narration, the conversation history length, proposal expiry, the tracking interval, and the narration and turn timeouts, each with the dashboard's range; saving sends the whole group. MCP snippets and system paths copy with `Enter` or `y`. The Server page has no login rate limit or command policy, so the TUI has none either; they stay in `settings.json`. Runtime Logins (global admins edit, others read) holds every `RuntimeLogins` setting with the server's ranges: whether the Admiral verifies logins on its own and how often (5 to 1440 minutes), the check timeout (5 to 120 seconds), the expiry warning (1 to 90 days), the usage refresh (5 to 120 minutes), whether idle sign-ins are renewed and how early (5 to 240 minutes), full or masked account emails, whether the Admiral may open a sign-in terminal on its own desktop, the managed login directory, the API key file name and largest size (64 to 1048576 bytes), the per-harness key variables (`Harness=VARIABLE`, one per line), the credential variables removed at launch, Gemini file storage, and the Antigravity minimum version, check timeout and verified versions. Captain selection also holds the API key spend window (1 to 168 hours).

Settings > Diagnostics runs the server's health checks when you open it and again with `r`. The header shows the verdict (Healthy, Warnings, or Unhealthy), the cards count passed, warning, and failed checks, and `Enter` on a check shows its full message.

### Backing up and restoring

Global admins see Database Backup on the Server tab. Backup Now downloads a backup ZIP and asks where to save it, suggesting the server's file name. Restore from Backup asks for a ZIP on this machine, asks you to confirm, uploads it, and reloads the page; restart the server afterward. Through Armada.Proxy, backup still works but restore is blocked.

### Restarting, stopping, and rebuilding

Server Actions, also for global admins, has Setup Wizard, Health Check, Restart Server, Stop Server, Factory Reset, Rebuild Armada, and Roll Back. Each server-changing action asks for confirmation with the dashboard's wording, and nothing is sent until you confirm. Factory reset deletes all data, including the database, logs, docks, and repositories, but keeps settings. Through Armada.Proxy these local-only actions are disabled and a banner says why.

To rebuild the Admiral from source, choose the vessel that holds Armada's source under Rebuild Armada and save. Rebuild Armada then offers the vessel's branches and a field for any branch, tag, or commit, with the default branch filled in. After you confirm, the build log opens and updates every second and a half until the build succeeds, fails, or the server begins cutting over to the new build. Close the log with `Esc`, reopen it with Build Log, and copy it with `y`. After a successful rebuild, Roll Back returns to the previous build.

### Managing tenants, users, and credentials

The Settings hub has the dashboard's five tabs: Server, Access, Security, Integrations and Diagnostics (What Changed is a sixth after an upgrade). A tab that holds more than one thing shows its sections in a second strip (`part=` in the address, as in the dashboard): Access holds Access, Users and Tenants; Security holds Vault, CLI Tool Permissions, Auto-approve and Guards; Integrations holds Chat, Notifications and Outside Agents; Diagnostics holds the checks and Storage. The addresses of the tabs Settings had before 2.0, such as `/server?tab=vault`, open their section. Global admins see every tenant and can create one with `n`, edit one with `Enter`, and delete with `Del`; other users see their own tenant read-only. A new tenant gets an `admin@armada` account. Type its password in Admin Password (optional), at least 8 characters, or leave it blank and the server generates one. A generated password is shown once in a dialog with the admin email: press `y` to copy it before closing, because it cannot be retrieved later and the TUI does not keep it. Users is for tenant admins and global admins, with search fields and a tenant filter above the grid.

Access (`/server?tab=access`, the old Credentials tab) lists every token you may see with its kind, owner, when it was last used, and when it expires. `v` shows a stored token again: you give a reason, which the Admiral records, and the value stays on the screen for 30 seconds (`y` copies it) and is kept nowhere. For an agent token of your own, the row menu lends it approvals (proposals, deployments, mission reviews or single commands, on every vessel or one, until a date or until you take them back) and shows when each was last used. Administrators see Reveals, who looked at which token, when and why, a page at a time.

Guards is a section of Settings > Security with four views. Freezes is the first; Limits (`/server?tab=security&part=guards&view=limits`) lists every limit in force with how much is used and where it was set. `Enter` explains one in plain words, `e` changes it and `x` takes back a limit that was set for the tenant or a team; Limits for, above the list, chooses whose limits you see. Limits reached (`&view=trips`) lists what a limit stopped, and `Enter` shows what led to it. Budgets (`&view=budgets`) is empty until somebody sets one: `n` sets a budget, `e` changes the amount, `x` clears it. Clearing a budget does not release what it froze.

Freezes (`/server?tab=security&part=guards`) lists what is frozen, why, who froze it and since when; `r` releases one with an optional reason. `F4` on any screen freezes: it offers what fits where you are (an employee, or an employee and everyone below it, on an employee or executive page; one lineage on a lineage page; all work; for a server administrator the whole server), asks why and whether to stop running work too, shows how much waiting and running work it holds, and freezes after a confirmation. While anything is frozen the status line says `[Frozen: All work]` or `[Frozen: 2]`, and the dock title says `[Frozen]`.

Vault (`/server?tab=security&part=vault`) lists the secrets the Admiral keeps, by name and kind, with where each value is kept, when it ends, who may use it and when it was last used; the list never shows a value. `Enter` shows the details, and administrators also see which tokens may show the secret and who saw it. For administrators, `v` shows the value after a reason, for 30 seconds, with who saw it before; `n` stores a secret, `e` replaces a value, and `Del` deletes one after a confirmation. Outside Agents (`/server?tab=integrations&part=a2a`, administrators) lists the keys that sign Agent Cards; `r` makes a new one after a confirmation, and the key before it still verifies older cards for a while. The other A2A settings are in `settings.json` ([A2A_API.md](A2A_API.md)).

The Vault has three sections (`[` and `]` switch). Who uses them lists the grants: `n` lets an employee or a workflow profile use a secret, after a page that says who receives the value and what does not protect it, and `Del` takes a grant back. Uses lists which run received which secret. An employee's Secrets tab shows the same for one employee (`k` gives, `x` takes back). `/vault` opens this tab.

Registries (`/delivery?tab=registries`, or `/registries`) says where releases publish packages and when each key ends. `Enter` opens one, and `k` there asks the registry whether it has a package and a version; nothing is pushed.

Publishing a release. On the list of releases, `P` shows what a release would publish and what is still missing, and `s` there starts it; `o` lists what was posted outside. A release that Armada publishes opens at its Publishing tab, where the stages move as the Admiral reports them. `a` answers the version approval: the dialog says what cannot be undone, and nothing is published until the version is typed into it. `d` rejects, `x` reads all of it, `X` stops the release. The approval, an expiring registry key and repositories left to update by hand also stand in Needs You. A fleet's Dependencies tab shows which vessel uses what another one publishes, `S` on a vessel opens its release settings, and `T` on Harbors shows the tools each host has.

Insights. `g n` (`/insights`) shows how your organization does, what it takes from you, and where the allowance goes. Overview answers five questions in sentences; `Up`/`Down` choose an answer and `Enter` opens what it is about. The other tabs are Attention, Organization, People, Feedback, Guards, Wakes, A2A, Publishing and Capacity; a tab about a feature you do not use is hidden. Each tab has a summary (now, before, and what the difference comes to), charts and tables. Every chart is drawn from the table below it. `n` and `p` go to the next and previous table, `v` lists every value of the row, `i` says what the measures count, `h` shows or hides the chart, `t` limits the screen to the team of the employee in the row and `x` shows everyone again, and `e` exports CSV. The filter row sets the range: 7 or 30 days, or 12, 26 or 52 weeks. An interval is drawn as `[--O--]`: the rate, and the range it may really be in. A value that Armada does not know says `unavailable`, and a rate of too few cases shows only its counts. What each measure means is in [INSIGHTS.md](INSIGHTS.md).

![Insights at 120x40](../assets/screenshot-tui-4.png)

Concurrency. Activity, Concurrency (`/activity?source=concurrency`) shows how long missions waited before they started, by what they waited for, over time; causes without a wait are left out.

The Org Chart marks an employee that needs a look and says why, in the same words as its reports. The employee page has Scorecard (`i`), which opens People for that employee, and its History panel has Did It Help? (`w`), which compares a revision with the one before it. The Timeline of a lineage draws its missions, waits and people's answers over one track, each kind with its own character, and the selected entry says the rest below.

Activity has three more tabs. Tasks (`/activity?source=tasks`, `?employee=` and `?lineage=` filter it) lists what employees were asked to do by their manager, a person or a peer, and where each task stands. `Enter` opens one (`/agent-tasks/ID`) with the instructions, the answer, its artifacts, and links to its employee, voyage, mission and lineage; its History panel lists the steps, and `Enter` reads one in full. `X` cancels a task that has not ended after a confirmation, and a task that waits for approval links to Needs You. Lineages (`/activity?source=lineages`) lists each request with all the work that came from it; `Enter` opens one (`/lineages/{id}`) with the counters of its limits ("Hop 5 of 8"), why it is frozen and what to do about that, what reviewers found and what was done about each finding, what the work took, its missions, the lineages it caused and the limits it reached, and actions to freeze or close it; `b` lists its findings and `l` the limits it reached. Agent Acts (`/activity?source=agent-acts`, `?employee=` and `?lineage=` filter it) lists what each agent did, the answer it got (allowed, had to ask, refused) and the permission it used; `t` takes that permission back after a confirmation.

![A lineage at 120x40](../assets/screenshot-tui-6.png)

An employee's Permissions tab (`/employees/{id}?tab=authority`) lists the permissions somebody gave it and what they mean together: what it may do without asking, what it asks for first, and what protects your computer. `g` gives a permission (what, where, for how many employees, until when, whether it may pass it on, and why), with a confirmation that names its limits; `t` takes the selected one back. The Members tab of an executive is in the dashboard only.

To add a user, press `n` and fill in the email, the optional first and last name, and the password twice. The tenant is chosen for you unless you are a global admin. Global admins can also grant Global Admin, and tenant admins can grant Tenant Admin. `Ctrl+S` saves. When you edit a user, leave the password fields blank to keep the current password. When you change your own password here, the form also asks for your Current Password and refuses to save without it; a wrong one shows "Current password is incorrect." Setting another user's password does not ask for it. The form refuses to save without an email, without a password on a new user, or when the two passwords differ.

A credential is an API bearer token for a user. Press `n`, pick the user (global admins also pick the tenant), give it an optional name, and save. The new token is shown once: press `y` to copy it before closing, because the list shows it masked afterward. Edit a credential to rename it or turn it off.

Every list supports `Space` to select rows, `Ctrl+A` to select the page, and `Del` to delete the selection. Deleting tenants, users, or credentials asks you to type `delete` to confirm, as the dashboard does. Through Armada.Proxy, create, edit, and delete are hidden and a banner explains why.

### Running the setup wizard

The setup wizard takes a new Armada to its first answer about your repository. It opens on its own after an administrator signs in when the server has no fleets, vessels, or captains, or when one of them is still missing and you have not finished or skipped setup before. A member sees only their own fleets and captains, so it does not open for a member, as on the dashboard. A start route given with `--route` wins for that sign-in. You can open it at any time from Server Actions on the Settings Server tab or with `--route /setup`.

The wizard has five steps, shown across the top with the current one in brackets and finished ones marked `[x]`. Start explains what will happen; `Tab` to the buttons and choose Start Setup. Fleet, Vessel, and Captain each let you reuse an existing record (Use Existing) or create a new one (Create New); only idle captains are offered, and one that cannot answer you (Antigravity, Custom) is marked Missions only, with the reason when you pick it. Fill in the form with `Tab` and `Shift+Tab`, open pickers with `Enter`, and press `Ctrl+S` to save the step and move on. Long text fields open in your editor with `Ctrl+E`. For a Mux captain the wizard lists your saved Mux endpoints. A new captain has Missions At Once (1 to 16): a CLI runtime creates that many single-slot captains, and a Mux runtime creates one captain with that many slots; the hint also names the vessel's per-voyage limit.

First Answer suggests a question about the vessel you chose. Edit it if you like and press `Ctrl+S` or choose Ask. The built-in executive reads the repository and its answer appears as it is written. After a minute the wizard says that you need not wait; the answer stays in the conversation. When there is no answer it shows the reason, with Try Again and Choose Another Captain. Keep Talking opens the conversation, and Prepare Repository opens Vessel Onboarding. Skip Setup and Finish both mark setup as done in your TUI preferences (`SetupCompleted` in `tui.json`) and open the Dashboard. Back returns to an earlier step and keeps what you typed.

### What Changed after an upgrade

The first time you sign in after the server was upgraded from an older major version, the TUI opens What Changed: what moved, how to sign in again, which Harbors to update, and what the upgrade could not settle by itself. It opens once for each person in each client. Afterward it is a tab of Settings (`/server?tab=what-changed`). A server that was never upgraded has no such tab. A start route given with `--route` wins for that sign-in. The page is one text: `PgUp`, `PgDn`, `Home` and `End` scroll it, also while one of its buttons has the focus. When the upgrade disabled the default password, Please check says where the one-time sign-in code is: in `first-sign-in.txt` in the Admiral's data directory, for `armada login --code`.

## Key map

| Scope | Keys |
|---|---|
| Global | `Ctrl+K` palette; `F10` menu bar; `?` or `F1` help (`F1` while typing in a text field); `Ctrl+A` decisions in Needs You; `F4` freeze; `Alt+E` switch executive; `Ctrl+N` notifications; `Ctrl+O` run the latest toast's action; `Ctrl+J` executive dock; `Alt+A` ask about this; `Ctrl+B` sidebar; `Tab` / `Shift+Tab` / `F6` next pane; `Alt+Left` / `Alt+Right` back and forward (`Backspace` also goes back outside text fields); `F5` refresh; `F12` hand the mouse back to the terminal for text selection; `Ctrl+Q` quit |
| Go to | `g h` Dashboard, `g a` Executives, `g i` Needs You, `g f` Fleet Actions, `g m` Missions, `g b` Black Box, `g d` Delivery, `g r` Organization, `g v` Vessels, `g c` Captains, `g o` Configuration, `g y` Activity, `g n` Insights, `g k` Settings > Security > CLI Tool Permissions, `g x` API Explorer, `g s` Settings |
| Hubs | `[` / `]` previous and next tab, `Alt+1` to `Alt+9` jump to a tab |
| Lists | arrows, `PgUp`/`PgDn`, `Home`/`End`; `Enter` open; `.` or `Shift+F10` row actions; `Space` select, `Shift+Up/Down` extend, `Ctrl+A` select the page, `Esc` clear; `Left`/`Right` focus a column, `s` sort it, `S` reverse; `c` columns; `<` / `>` pages; `z` next page size, `Z` choose a page size (10, 25, 50, 100, or 250 rows; the footer shows the current size and the keys, and each table remembers its size) |
| Forms | `Tab` / `Shift+Tab` fields; `Enter` or `Space` opens a select; `Ctrl+S` save; `Esc` cancel |
| Text fields | `Home`/`End` (`Ctrl+A`/`Ctrl+E`), `Ctrl+Left`/`Ctrl+Right` move by word, `Ctrl+U` delete to the start, `Ctrl+W` delete a word, `Ctrl+R` reveal a masked value |
| Executives | `Enter` send; `Shift+Enter` or `Ctrl+J` newline; `Ctrl+E` `$EDITOR`; `/` commands (quick actions, `/new`, `/clear`, `/help`, `/summarize`, `/rename`, `/archive`, `/captain`, `/thinking`); `Esc` to the messages (twice to stop a turn); `Alt+Down` the oldest card waiting for approval; `Ctrl+C` stop; `Up`/`Down` messages and card rows (every pending card is a stop); `a`/`r` approve or deny what the highlighted block waits on (a chooser for several, a hint when nothing does); `A`/`d` allow and remember or deny a CLI permission request; `p` CLI tools policy; `x` arguments; `t` thinking; `i` a reply's turn statistics; `y`/`Y` copy; `o`/`l`/`d` pull request, log, diff; `n` new conversation; `e` rename; `c` captain; `s` summarize; `.` more; `w` next tracked work; `Ctrl+T` conversation list; `Alt+T` show thinking |
| Conversation list | `Enter` open; `n` new; `/` search; `A` show archived; `e` rename; `p` pin; `s` summarize; `Del` delete; `Left`/`Right` close and open a folder; `N` new folder; `m` move to folder; `Alt+Up`/`Alt+Down` move the row; `.` row menu; `R` reload |
| Needs You | `a` approve (allow once); `d` deny (with a reason for a proposal); `r` deny a proposal at once, without a reason; `x` details and arguments; `A` approve and allow from now on (for a CLI request: allow and remember); `z` snooze; `Z` list what was put aside and bring it back; `Space` select several, then `z` or `t` for all of them; `f` decisions only or everything; `M` mark alerts read; `c` conditionally approve; `m` more work; `l` retry landing; `s` stop; `R` recall; `t` restart; `Enter` open; `F5` refresh |
| Detail pages | `[` / `]` or `Ctrl+PgUp` / `Ctrl+PgDn` previous and next panel, `Alt+1` to `Alt+9` jump to a panel; `PgUp` / `PgDn` a screen up or down, and the arrows scroll a value taller than the screen; `Tab` between the action buttons and the panel; `Enter` on a link row opens it; `e` edit, `j` View JSON, `Del` delete |
| Standing orders | `n` new, `e` edit, `k` wake now, `p` pause or let it go on, `w` wakes; on an order `a` all its wakes, `d` what a revision changed; on Wakes `o` standing orders; on a one-time wake `x` cancel, `c` its conversation; on an employee `W` wake it once |
| Triggers | `n` new, `e` edit, `t` try it, `p` turn on or off, `N` new signing secret, `o` open what a delivery started |
| Reports | `b` newest brief; on a report `f` figures and sources, `r` the text, `n` Needs You, `c` copy |
| Long text and list fields | `Ctrl+E` edit in `$EDITOR`; `Ctrl+Z` / `Ctrl+Y` undo and redo; in lists `a` add, `Enter` edit, `Del` remove, `Alt+Up` / `Alt+Down` move, `Space` toggle |
| Workspace | `Tab` tree and editor; `Ctrl+S` save; `Ctrl+W` close tab; `Ctrl+PgUp` / `Ctrl+PgDn` switch tabs; in the tree `Space` mark, `n` new file, `N` new folder, `R` rename, `Del` delete, `i` metadata, `P` plan, `D` dispatch, `C` context, `d` diff, `t` terminal, `F` search, `V` switch vessel |
| Vessel history | `H` from a Vessels row or the vessel page; heatmap: arrows a day or week, `Home`/`End`, `Enter` list that day, `[` / `]` a year back or forward; list: `Enter` the commit, `y` copy the SHA; `t` jump to a date, `l` latest, `b` branch, `Tab` heatmap and list, `.` actions |
| Logs and viewers | `f` follow; `/` or `Ctrl+F` search, `n`/`N` next and previous; `y` copy; `]`/`[` next and previous file in a diff |

The help overlay (`?`) lists the bindings for the screen you are on. Any command can be rebound in the `KeyBindings` section of `~/.armada/tui.json`, keyed by command id (for example `"help.palette": "ctrl+p"`).

Copying uses OSC 52, so it works over SSH. Terminals that do not support OSC 52 get a dialog with the text to select by hand.

## Themes, icons, and display

View offers Dark, Light, High contrast, and Auto. Auto reads the terminal background from `COLORFGBG` and picks Dark when it cannot tell; when `NO_COLOR` is set it picks High contrast. High contrast uses black and white with bright accents, ASCII borders, and reverse video or underline for every selected or focused item, so it also reads on a terminal without color.

View also offers Icons: Auto, Unicode, and ASCII (saved as `Glyphs` in `tui.json`). ASCII draws borders with `+`, `-`, and `|` and writes an ASCII equivalent for every box-drawing, block, Braille, arrow, and bullet character a widget uses (charts switch to `#`, `=`, `+`, and similar), so nothing depends on the terminal's Unicode font. Text you or the server wrote (names, CJK, accented letters) is never changed. Auto picks ASCII when the terminal is not UTF-8: `TERM=dumb`, a `LC_ALL`, `LC_CTYPE`, or `LANG` value that does not name UTF-8 (such as `C` or `POSIX`), or legacy conhost on Windows (Windows Terminal, ConEmu, and terminals that set `TERM_PROGRAM` count as UTF-8). If borders look broken over SSH or in an old console, choose Icons: ASCII.

The sidebar, the main screen, and the conversation dock each sit inside a one-cell box, and so does every focus region inside a screen: each place `Tab` stops (a hub's tab bar and its content, a list's toolbar, filter row, and grid, a detail page's buttons, panel tabs, and panel, a form, the conversation list, transcript, quick action form, and message box, the workspace tree, editor, and preview, a wizard's panel and buttons). Boxes share their edges, so two regions are separated by a single line and the outer edges are the pane's border. Exactly one box is drawn in the theme's focus color with heavy lines (`#` and `=` in ASCII icon mode): the one around the pane or region that has keyboard focus. Every other box is a dim, light line. `Tab`, `Shift+Tab`, `F6`, `Ctrl+J`, and `Esc` in a conversation all move the focused box with the focus, and the per-widget highlight (the grid cursor, the focused field, the active tab) is unchanged. `Tab` into a pane, a list, or a form lands on its first stop and `Shift+Tab` on its last, so `Shift+Tab` always retraces `Tab`. When the tab bar itself has focus, the selected tab shows as `>Missions<` instead of `[Missions]`. An open dialog (or a detail drawer) has the focused box; the panes behind it all go plain. Text fields also say so without color: the message box and the dock show `[typing]` while they have focus, a focused text field shows its cursor, and a focused filter row label is bold and underlined. The box cells are reserved whether or not a region has focus, so nothing moves when focus does. In High contrast the focused box is reverse video, so it does not depend on color. At the 80x24 minimum every box is still drawn; a list screen gives up its chart or KPI rows before its grid. A box under three rows or columns (not possible in the built-in layout) falls back to a one-column bar on its left edge while it has focus (`#` in ASCII icon mode).

No state is shown by color alone. Statuses carry a symbol and their name (`+ Complete`, `x Failed`, `! Stalled`, `~ InProgress`, `- other`), the active tab is in brackets, the current sidebar item has `>`, completed wizard steps have `+`, and the header spells out `Live`, `Offline`, `Healthy`, and `Unreachable`.

At the 80x24 minimum the sidebar is hidden (`Ctrl+B` shows it over the screen), between 90 and 109 columns it shows icons, and from 110 columns it is full. The status bar always keeps the Help hint visible (`? Help`, or `F1 Help` while a text field has focus), and the header gives Needs You and the bell priority over your user and tenant name. Tables give their title or name column room first; ID columns shrink with the middle cut out (`msn_0...WXYZ4`) and are the first columns dropped when a table is narrow, so open a row or press `y` to copy a full ID.

The language picker uses the dashboard's catalog (served under `/dashboard/i18n/`) and the same languages except Arabic, which terminals do not lay out reliably, including Simplified and Traditional Chinese, Cantonese, and Japanese; widths are measured in terminal cells, so CJK text lines up.

The screenshots on this page and in the README are rendered by `scripts/tui/capture-screenshots.sh`: it seeds the demo Admiral ([DEMO_ADMIRAL.md](DEMO_ADMIRAL.md)) into a temporary folder, starts it on port 39410 (`--port` chooses another), runs `armada tui` at 120x40 in a pseudo-terminal for each screen, and draws each frame to `assets/screenshot-tui-N.png` with one font and one dark palette. The shots, their routes and keys are listed in `scripts/tui/capture-screenshots.py` (`--list`); `--only screenshot-tui-2` retakes one.

## Performance

The TUI composes a frame only when something changed (a key, mouse, or paste; data arriving; a resize) and otherwise a few times a second for clocks and relative times, so an idle TUI uses about 1 percent of one core. Tables draw only the rows on screen and page on the server where the API pages; a 10,000-row table renders a frame in about 1 ms. Conversations reuse the layout of messages that did not change, so a 5,000-message conversation stays responsive while a reply streams, and at most 10,000 messages are kept in memory (older ones come back with "Load earlier messages"). Logs keep the last 20,000 lines. See [TUI_PERFORMANCE.md](TUI_PERFORMANCE.md) for the measurements and how to reproduce them.

## Telemetry

The TUI can export its own metrics and traces with the same pipeline and the same fields as the Admiral's telemetry (see [TELEMETRY.md](TELEMETRY.md)). It is off by default: with telemetry off, no exporter starts, no port opens, and the TUI and TUIKit instruments are switched off. Armada sends nothing to its authors; telemetry here means exporting to your own collector.

Turn it on in the `Telemetry` section of `~/.armada/tui.json` (or the file named by `ARMADA_TUI_PREFERENCES`):

```json
{
  "Telemetry": {
    "Enabled": true,
    "ServiceName": "armada-tui",
    "OtlpEndpoint": "http://127.0.0.1:4317",
    "PrometheusEnabled": false,
    "PrometheusPort": 9465,
    "LokiEndpoint": null
  }
}
```

| Field | Default | Description |
| --- | --- | --- |
| `Enabled` | `false` | Master switch. |
| `ServiceName` | `armada-tui` | Service name reported to the backend. Blank falls back to `armada-tui`. |
| `OtlpEndpoint` | `null` | OTLP collector endpoint. The usual choice, since a TUI session is short-lived. |
| `PrometheusEnabled` | `false` | Serve a Prometheus scrape endpoint while the TUI runs (`http://localhost:9465/metrics` by default). |
| `PrometheusPort` | `9465` | Scrape port, clamped to 1-65535. The default stays clear of the Admiral's 9464. |
| `LokiEndpoint` | `null` | Loki push endpoint. |

Settings are read when `armada tui` starts. The exporter subscribes to two meters and activity sources: `Armada.Tui` (below) and `TUIKit` (frame timing, input, commands, modals, and toasts; see TUIKit's `TELEMETRY.md`). In Prometheus the TUI's series are:

| Prometheus series | Labels | Meaning |
| --- | --- | --- |
| `armada_tui_sessions_total` | none | TUI sessions started |
| `armada_tui_screen_views_total` | `route`, `screen` | Screens shown. `route` is the route pattern (for example `/missions/:id`), never a concrete id. |
| `armada_tui_commands_total` | `command`, `source`, `outcome` | Commands run. `source` is `key`, `palette`, `menu`, or `direct`; `outcome` is `ok` or `error`. |
| `armada_tui_approval_decisions_total` | `kind`, `decision` | Approval decisions (`approve`, `deny`, `conditional`, `more_work`, `retry`, `stop`, `recall`, `restart`). |
| `armada_tui_approval_latency_seconds` | `kind`, `decision` | Histogram of the time from an approval reaching the TUI to your decision. |
| `armada_tui_ask_messages_total` | none | Messages sent to executives. |

Every command also opens an `armada.tui.command` span with the same labels. Labels never carry entity ids, titles, message text, or server URLs.

## Troubleshooting

Most problems are a wrong server address, a terminal setting, or a stale stored credential. Help, About Armada shows the TUI version, the server URL, the profile, the theme, the language, and which credential store is in use; start there.

### Cannot connect, or the wrong port

The header says `x Unreachable` or `o Offline`, or the login screen says "Failed to look up tenants." right after you enter your email.

- Check the Admiral answers: `curl http://127.0.0.1:7890/api/v1/status/health` (use your server's URL). If that fails, the server is not running or not reachable from this machine.
- Point the TUI at the REST port (`admiralPort`, 7890 by default), not the MCP port (`mcpPort`, 7891 by default). The MCP port answers MCP clients only, so the TUI fails there.
- Check the scheme: a server behind TLS needs `https://`. `--server URL` connects and saves a profile; in the login screen's Server picker, `e` edits the highlighted server's name and URL. `ARMADA_SERVER_URL` (or `ARMADA_URL`) overrides the server for one run.
- `Live` in the header means the WebSocket is connected. `Healthy` with `Offline` means REST works but the WebSocket does not (a proxy that does not pass WebSocket upgrades, for example); lists still load and refresh on their timers, but live updates and toasts wait until it reconnects (the TUI retries with backoff from 1 to 30 seconds).
- Through Armada.Proxy, use the proxy's URL; File has Switch Deployment and Proxy Logout.

### The conversation says the captain is not connected over MCP

The conversation shows "This captain is not connected to Armada over MCP, so it can answer but cannot propose actions." The captain can chat, but dispatches and other actions need it to reach the Admiral's MCP endpoint. Common causes:

- The captain's MCP configuration points at a different host or port than the Admiral listens on. When `rest.hostname` names one host or address, the MCP listener only answers requests whose Host matches it (HTTP 404 otherwise); bound to `localhost` or `127.0.0.1`, it answers to both. Bound to `0.0.0.0`, `*`, or `+`, it accepts any Host; behind a reverse proxy, the proxy must send the bound Host upstream (see [REMOTE_SERVER.md](REMOTE_SERVER.md#3-tls-with-a-reverse-proxy)). Run `armada mcp install` again after changing the hostname or ports, so the client entries match (the Settings Server tab shows the MCP port).
- The captain runs on another machine (a Harbor, a container) that cannot reach the Admiral's MCP port.
- The connection goes through Armada.Proxy, which does not relay MCP.

The note links to the setup instructions for the captain's runtime. Quick actions (`/dispatch`, `/status`, and the rest) work without MCP.

### Login problems

- "No tenants found for this email.": the email has no account on this server; check the server in the Server picker.
- "Authentication failed.": wrong password, or the account is inactive. A fresh install uses `admin@armada` and the password the Admiral printed at its first start (`first-sign-in.txt` in its data directory). After an upgrade from 1.x that file holds a one-time code instead, which the TUI does not take: run `armada login --code` (it asks for a new password), and the TUI then opens signed in. The password step of `admin@armada` says so.
- "Token sign-in failed.": press `F2` and paste a personal token (`armada token create`).
- "Your session expired. Sign in again.": the stored token is no longer valid (expired, revoked, or the server's data was reset). Sign in again; File, Sign out forgets a stored token without signing in.
- `ARMADA_TOKEN` skips the login screen only when the server accepts the token; otherwise the login screen opens.

### Terminal too small

The TUI needs at least 80 columns by 24 rows. Below that it shows "Terminal too small" with the size it needs and the size it has, and continues as soon as the window is large enough (`Ctrl+Q` still quits). At 80x24 the sidebar is hidden (`Ctrl+B` shows it over the screen); from 110 columns it is shown in full. Enlarge the window or reduce the font size; in tmux, a small pane or a smaller client attached to the same session limits the size.

### Broken borders, question marks, or boxes instead of lines

The terminal is not drawing the Unicode line and symbol characters. Choose View, Icons: ASCII (saved in `tui.json`), which writes only ASCII for borders, icons, and charts. Auto picks ASCII when the terminal does not look like UTF-8: `TERM=dumb`, a `LC_ALL`, `LC_CTYPE`, or `LANG` value without UTF-8 (such as `C` or `POSIX`), or legacy conhost on Windows. If the terminal does support UTF-8 but your locale says otherwise, set a UTF-8 locale (for example `LANG=en_US.UTF-8`) instead. Over SSH, make sure the locale reaches the server side (`SendEnv LANG LC_*` in the client config and `AcceptEnv` on the server, or export `LANG` in the remote shell); with no locale variables at all the TUI assumes UTF-8.

### Colors

When `NO_COLOR` is set, Theme: Auto picks High contrast, which uses reverse video and underline for selection and focus and ASCII borders, so it reads without color. Pick a theme in View to override Auto; the choice is saved. Auto reads the terminal background from `COLORFGBG` and otherwise assumes a dark background, so on a light terminal that does not set `COLORFGBG`, choose Theme: Light. No state depends on color alone.

### SSH and tmux

- Run the TUI on either side of SSH: locally with `--server` pointing at the remote Admiral (through an SSH tunnel such as `ssh -L 7890:127.0.0.1:7890 host` when the port is not exposed), or on the remote host inside your SSH session. The CLI works the same way (`armada mission list --server http://127.0.0.1:7890 --token TOKEN` through the tunnel).
- tmux: use a 256-color terminal type (`set -g default-terminal "tmux-256color"` or `"screen-256color"`). tmux waits after Esc to see whether a key sequence follows; set `set -sg escape-time 10` so Esc and Alt+arrow keys respond at once.
- Copying uses OSC 52. In tmux, `set -g set-clipboard on` lets it reach your local clipboard; terminals without OSC 52 get a dialog with the text to select by hand.
- `F12` hands the mouse back to the terminal so you can select text with it; press `F12` again to give it back to the TUI.
- Over SSH the macOS Keychain is often locked; the TUI then falls back to the file credential store (below).

### Keychain and credential store

Tokens are kept in the macOS Keychain, Windows Credential Manager, or libsecret (`secret-tool`), and in `~/.armada/tui-credentials.json` (mode 0600) when none of those works. If the keychain prompts on every start, is locked (SSH, headless sessions), or `secret-tool` is not installed, use the file store: `ARMADA_TUI_CREDENTIAL_STORE=file`. `ARMADA_TUI_CREDENTIALS` moves that file. To forget a stored token, use File, Sign out, or delete the entry for the profile (or the file).

### Where the TUI keeps its files

| File | Contents |
|---|---|
| `~/.armada/tui.json` | Preferences: profiles, theme, icons, language, layout, last route, table columns and page sizes, refresh intervals, notification settings, key bindings, telemetry. Never a secret. `ARMADA_TUI_PREFERENCES` moves it. |
| `~/.armada/tui-credentials.json` | Tokens, only when the file credential store is in use. `ARMADA_TUI_CREDENTIALS` moves it. |
| `~/.armada/tui-notifications.json` | The last 100 notifications. |
| `~/.armada/tui-activity-views.json` | Saved views on the All Activity screen. |

`~/.armada` is the Armada data directory; `ARMADA_DATA_DIR` moves it. The TUI writes no log file of its own (it owns the terminal while it runs); the server's logs are in the server's data directory, under `logs`. Exports, backups, and snapshots go to the folder you start the TUI from unless you type another path, or to `ARMADA_TUI_SAVE_DIR` when it is set.

### Resetting preferences

Quit the TUI and delete or rename `tui.json` (or point `ARMADA_TUI_PREFERENCES` at a new file); the next start uses the defaults and recreates the default profile for the local Admiral. Stored tokens are kept separately (per profile name and URL), so you usually stay signed in. A `tui.json` that cannot be read is moved aside to `tui.json.bak` and the defaults are used. To undo only a key rebinding, remove its entry from `KeyBindings`.

### Performance and CPU

An idle TUI uses about 1 percent of one core. If it uses more, check for screens with a short auto-refresh interval (the interval is in the screen's top right; View, Auto-refresh interval... changes it, and Off makes it `manual`), a very long conversation that is streaming, or a slow server (every refresh waits on it). [TUI_PERFORMANCE.md](TUI_PERFORMANCE.md) has the measurements and how to reproduce them.

### Ctrl+Q does not quit

`Ctrl+Q` quits from any screen, but an open dialog or picker takes every key first; press `Esc` to close it, then `Ctrl+Q`. File, Quit does the same from the menu.

### Reporting a bug

Help, Save screen snapshot... writes what the screen shows, as plain text at the terminal's size, to a file you choose (the text is taken before the save prompt opens). Attach it to the report together with Help, About Armada (TUI version, server, theme, credential store), `armada --version`, your terminal and operating system, `TERM`, `LANG`, and the terminal size, and the keys you pressed. A snapshot contains whatever was on screen, such as entity names, emails, and paths, so read it before you share it.

## Employee routing configuration

Employee detail exposes Captain priorities with ordered captain, login, runtime, model, Mux endpoint, and minimum-tier matching fields (every field set on a row must match). The employee form also sets the Selection strategy: Server setting (the default), First available, Lowest usage, or Drain one login first. The ladder uses the same matcher, and the employee page lists both with captain and login names. Add, remove, and reorder classes independently of the employee's role. Configure whether busy classes allow lower priorities and whether an exhausted hierarchy waits or permits any eligible captain. Each captain priority row says what it matches now ("3 captain(s), 1 can run now"), from the Admiral's employee priority preview of the unsaved list, refreshed whenever the list or the availability policy changes. A first-priority wait always waits. Saving an empty list restores legacy routing, and duplication preserves the hierarchy. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

Token Usage also includes a UTC daily token calendar. Press `u` to open the full inspector, arrows/Home/End to choose a day, `t` to cycle total/input/output/cached, and Escape to return. On smaller terminals, the inspector keeps the calendar accessible while existing charts remain available. Harbor filters apply to its independent yearly query.

Employee priority create/edit pickers list CLI harnesses and each visible managed inference endpoint individually. Choosing an API endpoint saves `Runtime: ApiEndpoint` and its exact ID in `Endpoint`; embedding endpoints are excluded. See [Captain Routing](CAPTAIN_ROUTING.md#select-a-specific-api-endpoint).
