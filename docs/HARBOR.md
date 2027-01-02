# Harbors

A Harbor is a detached host-side runner. It lets the Admiral, Armada's coordinator process, live in
one place while the agent CLIs, git, and worktrees that actually touch your code live somewhere else. The
two halves stay joined by a single authenticated link that the Harbor opens outward to the Admiral.

## Why Harbors exist

Armada wants to run as a durable server. The natural home for a durable server is a container or a box that
stays up: Docker, a VM, a spare host on your network. Agent work has the opposite gravity. Claude Code and
its peers expect to run where the developer already is: where the repositories are checked out, where the
git credentials and `gh` login already work, where the tool config and the model API keys already live.
Containerizing the Admiral and then trying to reach back into the developer's machine to run those tools is
awkward and, from behind NAT or a published container port, often impossible.

Harbors resolve that tension by splitting the process. The Admiral keeps the database, the REST and MCP
surfaces, the dashboard, and the orchestration logic. A Harbor runs on the developer's machine and does the
host-bound work: it launches captain processes, feeds them stdin, kills them, and runs git and `gh`
commands in the right working directory. Because the Harbor dials out to the Admiral rather than the other
way around, the link works from behind NAT and from a container-published port without the Admiral ever
reaching into the host.

A2A needs nothing from a Harbor. An exposed employee's work runs as any other job does, on a Harbor or not, and a remote
employee's work is sent by the Admiral and runs on no Harbor ([REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md)).

Chat needs nothing from a Harbor either. The Admiral holds the connections to Slack and Teams, and their credentials are in its
vault. No captain holds a chat credential: an employee asks the Admiral to post, and the Admiral posts. So no setting, no port and no
message of the link has to do with chat ([CHAT.md](CHAT.md#harbors)).

## Local mode vs Split mode

Today Armada runs in Local mode by default, and Local mode is fully functional. The Admiral and the agent
processes share one machine; there is no Harbor and no link, and nothing about your setup changes. This is
the right mode for a single developer running Armada on the same box they code on.

Split mode is **experimental** (see [Status](#status)). The Admiral runs detached, in Docker or on another host, and one or
more Harbors run on the machines where the code and tool logins live. The Admiral routes each unit of host
work to a Harbor over the link, the Harbor executes it locally, and results stream back. Split mode is what
lets a single containerized Admiral drive agents across several developer machines at once.

The vendor sign-ins stay on the Harbor too. Since 1.6.0 a Harbor hosts its own runtime logins: a Harbor on a laptop
signed in to two Claude Code accounts offers both, and a captain bound to one of them runs only on that Harbor, as
that account. Tokens, keychain items and API keys never cross the link; the Admiral keeps the login's name, directory
path and what the Harbor last observed (account email, plan, status). [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md) covers
split-mode logins in full.

## How the link works

The Harbor is the client. It dials the Admiral at a configured WebSocket path (default
`/v1.0/harbor/connect`) over WSS and keeps that connection open. Every frame is a single JSON message; the
Admiral pushes host work down the link and the Harbor streams output, exit codes, and git results back up.
The Harbor token is checked when the Harbor's handshake arrives. A refused Harbor gets a `handshakeAck` with
`accepted: false` and a reason, and the link closes. The Admiral checks the token again every 30 seconds
and ends the link when it was revoked, expired or disabled. If the link drops, the Harbor app retries every 3 seconds
and the captain processes keep running on the host. See [Harbor disconnects](#harbor-disconnects) for what happens to
their missions.

Both ends also compare the version of the link's protocol. An Admiral and a Harbor of 2.0.0 or later speak version 2.0
and link only with each other. A 2.0.0 Admiral refuses a 1.x Harbor, and a 2.0.0 Harbor refuses a 1.x Admiral. See
[Refused links](#refused-links).

The full contract (message types, framing, authentication, and the connect/run/delegate sequences) is
specified in [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md). Read that document if you are implementing either
side of the link or debugging a connection.

## Installing and running the Harbor app

For a Harbor on another machine than the Admiral (TLS, the `wss://` link URL, credentials, and the advertised MCP URL), see [REMOTE_SERVER.md](REMOTE_SERVER.md#harbors-on-other-machines).

The host runner is `src/Armada.Harbor`, an Avalonia tray (menu bar) app. Install it on the machine where your
repositories and agent logins live:

| Platform | Package | Start at login |
|---|---|---|
| macOS | `armada-harbor-<version>-osx-arm64.dmg` (or `-osx-x64`): drag **Armada Harbor** to Applications | `"/Applications/Armada Harbor.app/Contents/MacOS/Armada.Harbor" --install-startup` (once) |
| Windows | `armada-harbor-<version>-win-x64.exe` (Inno Setup) | Registered by the installer |
| Linux | `armada-harbor` `.deb` / `.rpm` | `armada-harbor --install-startup` (as yourself) |
| Any, from source | `scripts/<os>/run-harbor.sh` (or `scripts\windows\run-harbor.bat`), which builds and runs `src/Armada.Harbor`; or `dotnet run --project src/Armada.Harbor` | -- |

`./scripts/macos/build-harbor-app.sh` builds and verifies both macOS DMGs, then copies the app matching this Mac's
architecture into `~/Applications/Armada Harbor.app`. It stages and verifies a fresh bundle before replacing an older
copy. Use `--no-install` to build without installing; `--no-build` only verifies existing images.
To load updated Harbor code on macOS, quit **Armada Harbor** from its menu-bar menu and open the new app with
`open "$HOME/Applications/Armada Harbor.app"`. A manual DMG install can use `/Applications` instead.
For a source run, quit the old instance and run `./scripts/macos/run-harbor.sh` from the repository root instead.
Closing the window or choosing **Reconnect** does not reload the executable. `update.sh` updates the Admiral and CLI;
it does not replace or restart the Harbor app. Harbor's saved settings remain in `~/.armada-harbor/settings.json`.

On macOS, Harbor is a menu bar app (`LSUIElement`): started from the login item it shows only its menu bar icon;
opening its window (click the icon, or launch it from Applications) adds a Dock icon and app menu, and closing the
window removes them again while the runner keeps working. Quit it from the menu bar icon. Until the release is signed
with a Developer ID and notarized, Gatekeeper blocks the first open; see "Signing" in
[BUILDING_INSTALLERS.md](../BUILDING_INSTALLERS.md). `--install-startup`, `--uninstall-startup`, and `--dry-run` are
described in [OPERATIONS.md](OPERATIONS.md#harbor---install-startup---uninstall-startup).

If the desktop UI cannot start, Harbor keeps the link without it. On a Mac whose display is asleep, Avalonia fails to
start its render timer (`Native error code is: -6661`); Harbor then runs headless, with no window or menu bar icon, and
logs `running headless: the desktop UI could not start` in `harbor.log`. Work keeps flowing to the computer; quit and
start Harbor again once the display is awake to get the window back. `--headless` starts this mode on purpose, for a
machine that only runs jobs. A headless Harbor stops on SIGTERM or Ctrl-C. To run it under a second account, so that captains
cannot read the Admiral's data, follow [CONTAINMENT.md](CONTAINMENT.md).

On first run the app writes a settings file to `~/.armada-harbor/settings.json` (on Windows,
`%USERPROFILE%\.armada-harbor\settings.json`), generating a Harbor id and defaulting the name to the machine
name. Change these settings in the app (**Settings > General**, see
[Managing Harbor and Armada from the app](#managing-harbor-and-armada-from-the-app)), which validates them, keeps a
backup of the previous file, and reconnects when a link setting changes. To edit the file by hand, use **Open File** on
that tab and then **Reload from File**, or edit it with Harbor stopped (it rewrites the file on startup). Keys are
PascalCase and case-sensitive: a camelCase key is ignored and replaced with the default when Harbor saves.

| Field | Description |
|---|---|
| `ServerLinkUrl` | WebSocket URL of the Admiral's Harbor link (`ws://` or `wss://`), on the Admiral's REST port. Default `ws://127.0.0.1:7890/v1.0/harbor/connect`. |
| `DashboardUrl` | Dashboard URL opened by the app's "Open Dashboard" action. Default `http://127.0.0.1:7890/dashboard`. |
| `HarborId` | Harbor identifier (`hbr_` prefix). Generated on first run when empty. |
| `Name` | Human-facing Harbor name. Defaults to the machine name. |
| `UserId` / `TenantId` | Sent at connect as `x-user-guid` and `x-tenant-guid`. The Admiral does not read `x-user-guid`: the owning user always comes from the Harbor token in `AccessKey` (none without one). `TenantId` applies only to a Harbor without a Harbor token; otherwise the token's tenant applies. |
| `Capabilities` | Runtimes and host tools advertised at handshake (e.g. `git`, `claude`). Default `["git"]`. Drives capability-based routing. |
| `Appearance` | Window color scheme: `System` (default), `Light`, or `Dark`. |
| `ShowActivityDetails` | Whether the main window's Activity log shows every request and result with request IDs and full paths (`true`) or the summary (`false`, the default). Set by the Activity log's **Show details** box. |
| `MaxConcurrentJobs` | Maximum concurrent jobs this Harbor will accept, advertised at handshake. Default 16. |
| `HeartbeatIntervalMs` | Heartbeat interval in milliseconds; `0` disables heartbeats. Default 15000. |
| `AccessKey` / `Secret` | `AccessKey` holds this Harbor's **Harbor token** (the **Harbor token** field in **Settings > General**), on the Admiral's machine too. **Pair This Harbor...** in **Settings > General** creates it and stores it here. Without the app, create it with `armada token create --kind harbor --harbor <HarborId>` (the app shows the id and the command); the Harbor registers under the tenant and user who created it. It opens this Harbor's link and answers the Status window's questions about this Harbor, and nothing else. A personal token is refused ("This is not a Harbor token"). `Secret` is sent as `x-secret-key` but not used for authentication today, and is never logged. |

To increase capacity, open Harbor **Settings > General > Jobs at once**, change the limit (1 to 64),
and **Save**. Saving reconnects the link to advertise the new `MaxConcurrentJobs`. Change the setting
on the Harbor itself: a server-side capacity edit can be overwritten by the next Harbor handshake.
Conversation turns and other interactive work consume slots as well as missions, so idle captains do not
necessarily mean free slots. Check **Running now** to see what occupies this computer. Queued missions
wait for capacity; a failed interactive request must be retried once a slot is available.

A Harbor does not have to be pre-registered: it self-registers on its first handshake. Pre-registering is
useful when you want to reserve a name and capacity, or set routing preferences, before the host connects. A Harbor id
that is already registered to a different tenant or user is refused.

### Managing Harbor and Armada from the app

The app has three windows, and every entry point opens the same ones:

- **Armada Harbor** (the main window): the connection state as the header (**Connected**, **Connecting**,
  **Disconnected**, **Refused**, or **Error**, with the Admiral's address and a plain-language detail), one **Connect** /
  **Disconnect** button, **Running now** (each job on this machine, with how many of `MaxConcurrentJobs` slots are in
  use; see **Running now** below), and **Activity** (the link's recent work, with
  Show details, Copy, Clear, and All Logs; see **The Activity log** below). **Dashboard**, **Status**, and
  **Settings** are in the header. Closing the window keeps Harbor running in the tray.
- **Armada Harbor - Status**, with **Overview**, **Activity**, **Employees**, **Logins**, **Secrets**, **Toolchains**, and **Logs** tabs.
- **Armada Harbor - Settings**, with **General**, **Repositories**, and **Admiral** tabs.

**Running now.** Each job running on this machine is one row, shown in the main window and on the Status window's
Overview:

```
(o) Add rate limiting middleware                          [ClaudeCode]
    PrettyId  >  Voyage "API hardening" (2 of 3)          12m 34s
    Captain ada (claude-sonnet-4)  -  Build stage
    Branch armada/msn_mhq2k7c9xw4e8r1t    msn_mhq2k7c9xw4e8r1t [copy]
    > Running tests: dotnet test src/PrettyId.sln
                                       [Open in Dashboard] [View output]
(o) conversation turn: "What MCP tools do you have for Armada?"    [Codex]
    Captain grace (gpt-5)  -  conversation ath_...k3 [copy]   41s
    > Calling tool find_tools
```

- The first line is the mission's title (or "conversation turn:" and the first line of the question) and the runtime; then the
  vessel and the voyage with the mission's position in it, the elapsed time, the captain with its model and the
  pipeline stage (or, for a conversation turn, the conversation), the branch and the mission ID, and the captain's latest
  activity. These come from the launch's display fields (see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)); with an older
  Admiral that sends none, the row shows the kind of job and the captain's ID instead. When the launch names an
  employee, the captain's line starts with the employee's name, title and duty ("Ada, Staff Engineer  -  Judge duty") in
  place of the stage, then its manager ("Reports to Grace"; an executive's own turn shows neither).
- When the launch names a lineage, the row also says which executive the work is for ("Executive Ada"), or "Direct" for
  work a person started without one, and shows the lineage ID with a copy button. A freeze or a closed lineage names the
  same IDs, so you can tell which jobs it reaches.
- A job whose work a freeze holds gets an amber dot and a line that says so. It finishes, and nothing follows until a person
  releases the freeze (see [FREEZES.md](FREEZES.md)). The mark follows a freeze, or its release, within two heartbeats (30
  seconds by default).
- While a freeze holds work here, a banner above the rows says so: how many of the jobs are frozen and whose work they are,
  or "All work is frozen" when the freeze covers everything this Harbor's tenant could send here, which shows also while
  nothing runs. **See Freezes** opens the dashboard's list, where a person releases it. The Harbor app cannot.
- A turn that a standing order or a trigger started is a job of its own kind: "Wake:" and the order's title, with the
  conversation it runs in.
- The `>` line is the captain's latest activity (a tool call with its command or path, text it wrote, or reasoning),
  read from the runtime's structured output (Claude Code stream-json, Codex exec --json) and refreshed every second.
  Missions stream it (see [Mission progress streaming](CAPTAINS.md#mission-progress-streaming)); conversation and chat turns,
  which already stream JSON for the Admiral, are read for it too without changing what reaches the Admiral. Runtimes
  without structured output show no `>` line.
- A click on a row (or Enter or Space on it) shows its last five output lines (readable output and activity lines; the
  raw events of a conversation turn are not shown); a second click hides them.
- **Open in Dashboard** opens the mission (`/missions/{id}`) or the conversation (`/conversations/{id}`) under the dashboard
  address in Settings > General. **View output** opens Status > Logs on the job's log in
  `~/.armada-harbor/logs/jobs`, which records the same activity lines.

The menus are in the macOS menu bar while any Harbor window (including About and dialogs) is in front (the app menu is **Armada Harbor**); on Windows
and Linux they are in a menu bar at the top of each Harbor window. The tray (menu bar) icon offers the windows and the
connection too, with the Harbor's version and the link status at the top, so nothing needs a window open.

| Menu | Items |
|---|---|
| **Armada Harbor** (macOS) | About Armada Harbor, Settings... (Cmd+,), and the standard Services, Hide, and Quit |
| **Harbor** | Connect, Disconnect, Reconnect (Cmd/Ctrl+R), Copy Harbor ID, Copy MCP URL, Open Harbor Folder, Open Dashboard (Cmd/Ctrl+D; opens `DashboardUrl` in the default browser), Needs You, and on macOS Close Window (Cmd+W) (on Windows and Linux Settings... (Ctrl+,) and Quit (Ctrl+Q) instead) |
| **Edit** (macOS) | Undo (Cmd+Z), Redo (Shift+Cmd+Z), Cut, Copy, Paste, Select All, acting on the focused text field, plus the items macOS adds (Writing Tools, AutoFill, Dictation, Emoji & Symbols) |
| **View** | Status (Cmd/Ctrl+I), Activity, Logs (Cmd/Ctrl+L), Logins, Appearance (System, Light, or Dark; saved like the Settings color scheme), and on macOS Enter Full Screen |
| **Window** (macOS) | Minimize (Cmd+M), Zoom, Armada Harbor, Bring All to Front |
| **Help** | Armada Documentation, Changelog, Report an Issue..., Join the Discord Server, Copy Diagnostics (versions, paths, link state, recent activity; credentials are reported only as configured or not), and About on Windows and Linux |
| Tray | Armada Harbor and its version (for example Armada Harbor 2.0.0), link status, a **Warning:** item while a login Armada uses on this computer is signed out (it opens the Logins tab; the tray icon's tooltip repeats the warning), Open Armada Harbor, Status, Logs, Connect, Disconnect, Reconnect, **Needs You** with its count (or **Sign In to See Needs You...**), Open Dashboard, Copy MCP URL, Settings..., a **Help** submenu (Armada Documentation, Changelog, Report an Issue..., Join the Discord Server, Open Harbor Folder, Copy Diagnostics), About Armada Harbor, Quit Armada Harbor |

### Language

The Harbor app speaks the languages of the other clients (English, Spanish, Mandarin in Simplified and Traditional
characters, Cantonese, Japanese, German, French, Italian, Brazilian Portuguese, Russian, Malay, Hindi and Arabic), from the same catalog
(`src/Armada.Core/Resources/i18n`). Choose it under **Settings > General > Appearance > Language**:
**Follow the system** (the default, saved as `"Language": "auto"` in `~/.armada-harbor/settings.json`) uses the
operating system's language when Armada ships it and English otherwise. Any other choice is saved as its code, such as
`"de"`. **Save** applies it at once, without a restart: the open windows, the menus and the tray change language, and
numbers and dates follow it. Harbor sends the language to the Admiral (`Accept-Language`, and the language of a first
sign-in), and the Needs You notices are worded in it. Names, paths, IDs, captain output, the Activity log and the log
files stay as written, in English for logs.

### Desktop notifications

From 2.0.0 Harbor tells the person signed in to it what waits for them. Choose **Sign In to See Needs You...** in the tray
(Harbor keeps the session until it quits). Then, every 30 seconds:

- the tray icon shows the count of Needs You items, and **Needs You** opens the dashboard there, or at the item when one waits;
- each new item of the Decision tier arrives as a notification of the operating system, and a click opens the dashboard at the
  item. Several at once arrive as one that opens Needs You.

A question from an employee opens its conversation at the card of that question, from the tray and from the notification. You
answer it there; Harbor itself has no question card.

Your [delivery preferences](NOTIFICATIONS.md#delivery-preferences) decide: a tier or kind that is not `PushNow` is only counted,
and an item held by quiet hours is told when they end if it still waits. To silence one computer, turn Armada Harbor's
notifications off in its system settings. macOS asks once whether Harbor may notify; a Harbor that does not run from its app
bundle shows a plain notification that opens nothing. Windows shows them under the name Windows PowerShell, which Harbor uses
to send them. Linux needs `notify-send` (libnotify); with one too old for its `--action` option a click opens nothing.

The **About Armada Harbor** window shows the version, links to GitHub, the changelog, a new issue and the Discord
server, then two sections: **This Harbor** (name, Harbor ID, Admiral address) and **Environment** (settings file and
Armada data folder). Copy Diagnostics copies the same report as Help > Copy Diagnostics.

The Status window:

| Tab | What it does |
|---|---|
| **Overview** | This computer (Harbor name and id, connection, MCP URL, Harbor's log file, and the jobs running now), **Last 24 hours** (three small charts of this Harbor from the Admiral: jobs, slot usage against the capacity, and link health, each with a one-line caption; **Open Activity** opens the full charts; refreshed every 60 seconds while shown), the Admiral server's health, version, uptime, and ports (refreshed every 5 seconds while shown), captains, missions, and voyages, and, when the Admiral is on this machine, the disk used by each item in the Armada data directory. |
| **Activity** | This Harbor's charts from the Admiral (see [Harbor metrics](#harbor-metrics)) over the last hour, 24 hours, or 7 days: totals (finished, failed, running, peak slots, share of time connected, median round trip), **Jobs over time** (stacked bars: missions finished and failed, interactive finished and failed), **Slot usage** (peak and average concurrent jobs against a dashed line at the capacity; the value axis tops out at the capacity, `MaxConcurrentJobs`, with whole-number ticks), **Link health** (a strip of connected, reconnecting, and down stretches, disconnects, the reconnects Harbor reported, and the heartbeat round trip), **Token usage** (totals, stacked bars of tokens by type, and a table of totals per runtime and model; see below), and **Launch speed** (per runtime: jobs, median and p95 time to first output and total runtime, and a trend sparkline). Token bars stack uncached input, cached input, and output, and hovering a bar shows each part and the total. Recorded input already includes cache reads (Claude Code's input is input plus cache read plus cache creation; Codex's cached input is part of its input), so uncached input is input minus cached and each bar adds up to input plus output, the recorded total, without counting cached tokens twice. Refreshes every 30 seconds while the tab is shown and stops when it is hidden. |
| **Employees** | Who the jobs on this computer worked for, over the last hour, 24 hours, or 7 days: **Seats in use** and **Tokens** (stacked bars, the five employees with the most seat time apart in the same color in both, the others in gray) and **By employee** (per employee: jobs, running now, seat time, peak seats, tokens, median and p95 time to first output with its trend; the p95 says "Too few" below five launches). A seat is one of this Harbor's slots, held from a job's start until it ends. "No employee" is work that ran as nobody, such as a model check. The frozen-work banner shows here too. Refreshes like **Activity**. |
| **Logins** | This computer's harness logins, grouped by harness, with status and account. See [The Logins tab](#the-logins-tab). |
| **Secrets** | The secrets that live on this computer. See [Secrets this computer holds](#secrets-this-computer-holds). |
| **Toolchains** | The versions of the tools that releases use. |
| **Logs** | Always: **Harbor** (Harbor's own log) and **Jobs on this machine** (the output of every job this Harbor ran, see below). When the Admiral runs on this machine, also its groups: **Admiral: Server log**, Missions, Captains, Diffs, Instructions, Final messages, and Docks. **Open a mission's log** takes a mission (`msn_`) id, or a captain (`cpt_`) id for a local Admiral: the Admiral's log when it is local (it holds the whole transcript), else this machine's job log. The viewer shows the last 256 KB of a file, follows it as it grows, filters by level (continuation lines such as stack traces stay with their line), and finds text. |

By keyboard, `Tab` and `Shift+Tab` move through what you can act on (buttons, fields, the copy and **Validate**
buttons, a running job's row) and skip read-only values such as the Harbor name, an address, the health or a count,
on Overview and in About and the message dialogs. A screen reader still reads each value with its row label, and a
click still selects its text to copy. `Tab` past the last control of a tab returns to the tab strip, the arrow keys
choose another tab, and `Ctrl+Tab` / `Ctrl+Shift+Tab` move to the next or previous tab.

The Settings window:

| Tab | What it does |
|---|---|
| **General** | This machine's Harbor settings in `~/.armada-harbor/settings.json`: name and id, the connection to the Admiral (address, dashboard address, Harbor token, secret, tenant and user ids), work (jobs at once, tools offered, heartbeat), and the color scheme (follow the system, light, or dark; applied at once and kept on Save). Save validates the values, writes the file atomically keeping the previous version as `settings.json.bak-<timestamp>`, and reconnects the link when a connection setting changed. |
| **Repositories** | Where this machine keeps vessel checkouts and mission docks (see [Where docks live](#dock-affinity-and-routing)): **Vessel checkouts** (a vessel name or ID and its checkout folder, which must contain `.git`), **Root folders** searched for checkouts by remote URL, the **Docks folder** (default `~/.armada-harbor/docks`, not inside a checkout), and the **Clones folder** (default `~/.armada-harbor/repos`). Saved in `settings.json` as `Repositories`, `RepositoryRoots`, `DocksDirectory`, and `ReposDirectory`; validated on save and applied to new missions without reconnecting. |
| **Admiral** | The Admiral's own settings, not this machine's. **Change live**: the common Admiral settings (captain limits, heartbeat and stall timing, landing mode, ports), read from and applied to the running Admiral, once you choose **Sign in**, through `GET`/`PUT /api/v1/settings`, so they take effect at once (ports after a restart). **Edit file (settings.json)**, when the Admiral is on this machine: its whole `settings.json` as JSON. Save refuses text the Admiral would not load (with the line and column of a syntax error, or the setting that is out of range), asks before overwriting a file that changed on disk, and keeps the previous version as a backup. The Admiral reads this file only at startup, so the tab offers **Restart Admiral** after a save. Until it restarts, a settings change made from the dashboard or Change live rewrites the file from the running settings and discards edits made here. **Restart Admiral** requires administrator privileges (see below). |

#### The Logins tab

The Logins tab (Status window, View > Logins, or the tray warning) lists the runtime logins on this computer (see
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md) and the Runtime Logins section of [REST_API.md](REST_API.md#runtime-logins)).
Rows are grouped by harness under a small heading with the count ("CLAUDE CODE  3 logins"). In each row the account
email is the most prominent text (an API-key login the Admiral tracks shows its name), followed by the status
(**Signed in**, **Signed out**, **Expired**, **Host unreachable**, **Check failed**, or **Not verified**). The row also shows the
Admiral's name for the login (or "Not tracked by the Admiral"), the mode (host default, own directory, or API key), the
plan, when it was last checked, what is left of its limits for a login the Admiral tracks ("88% of the 5-hour limit
left, 38% of the weekly limit left", in the warning color when either window has less than 20 percent left; "No usage
reported yet" or "API key: no plan limits" otherwise), the directory, and the last detail. While the Admiral's records
are missing, an untracked row says that Adopt needs the Admiral. In a narrow window (a row under 640 pixels) the
buttons sit under the text, so the account and details keep the full width.

Where the rows come from:

- **This computer.** Harbor runs the same discovery the Admiral asks a Harbor for (`runtimeLoginDiscover`): the default
  location of each harness CLI installed here, and each directory under the managed root
  (`RuntimeLogins.ManagedRoot` in `~/.armada-harbor/settings.json`, default `~/.armada/logins`, or `<ARMADA_HARBOR_HOME>/logins` when `ARMADA_HARBOR_HOME` is set) whose contents identify
  a harness. It probes each one with the harness's own status command, as Verify does.
- **The Admiral.** When the Admiral can be asked (the link address maps to its REST address and the Harbor
  credential is accepted), Harbor also lists the logins the Admiral tracks on this Harbor, with their usage
  (`GET /api/v1/runtime-logins?harborId=&includeUsage=true`).
  Each record is joined to the local row with the same harness and directory, compared under this computer's case
  rules. A tracked login that discovery did not find, such as a directory outside the managed root, is probed here on
  its own. The tab says when the Admiral's records are missing and why.

The tab scans when it is first shown, when you click the refresh button, and every
`RuntimeLogins.VerifyIntervalMinutes` (default 60) in the background, starting 15 seconds after Harbor starts. The
tray warning comes from the background scan.

Actions on a row:

| Action | What it does |
|---|---|
| **Sign in** | Opens a terminal on this desktop in the login's directory with the harness's sign-in command running, built by the same code as the dashboard's sign-in instructions (for example `CLAUDE_CONFIG_DIR=<dir> claude auth login`). A missing directory is created owner-only first. macOS: Terminal, through a launcher script in `~/.armada-harbor/launchers/` (owner-only; it holds the directory variables and the command, never a token or key). Windows: Windows Terminal (`wt.exe`), else a PowerShell window; the command is passed as `-EncodedCommand`, so nothing is written. Linux: the first of `x-terminal-emulator`, `gnome-terminal`, `konsole`, and `xterm` that starts, running `sh -c`. Every value is quoted for its shell and every program gets its arguments one at a time. Signing in to a host default login asks first, because it changes the account that every captain without its own login uses. API-key and Mux logins have no Sign in. When no terminal can be opened (no desktop session, or no terminal installed), the tab says why and copies the command to the clipboard. |
| **Verify** | Probes the login here. When the Admiral tracks it, Harbor also asks the Admiral to verify it (`POST /api/v1/runtime-logins/{id}/verify`), so the Admiral records the result. That needs a tenant administrator who is signed in (see **Authorization** below). |
| **Adopt default** / **Adopt** | For an untracked login, while the Admiral's records are shown: asks the Admiral to track it on this Harbor in place (`POST /api/v1/runtime-logins/adopt`, a signed-in tenant administrator). A host default login is named "Host default"; a directory is named after its account or folder. |

What an action is doing (Verify says how long the check can take) and how it ended appear under the row it was used
on. A failed scan of this computer shows in red under the summary.

`scripts/harbor/capture-logins.sh [OUTPUT_DIRECTORY]` renders the real Status window on the Logins tab headless
(Avalonia.Headless with Skia) in six fixed states (populated, empty, Admiral unavailable, scanning, scan error, an
action result) at the minimum window size and at 1400x900, light and dark, with example accounts only. It probes
nothing and contacts no Admiral (`HarborLoginMonitor.ShowState` supplies the state), and Harbor's settings and logs
go to a temporary folder.

Harbor never reads what you type in the terminal or the browser sign-in. Credentials stay where the harness CLI keeps
them. The link does not push login candidates or status to the Admiral. The Admiral discovers and verifies a Harbor's
logins when asked and on its own schedule, through the `runtimeLogin*` messages in
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md#runtime-logins). The dashboard asks a connected Harbor to open the
sign-in terminal (`POST /api/v1/runtime-logins/{id}/open-terminal`); for a Harbor that cannot, it shows the command to copy.

**IDs and URLs.** Every ID Harbor shows (the Harbor ID, mission, captain, and job IDs in Running now and Logs, tenant
and user IDs in General, and the Harbor ID in Status and About) is in a fixed-width font with a copy button beside it;
the button copies the ID and turns into a green check for about a second and a half. Every URL field (the Admiral
address and dashboard address in General, the Admiral address, MCP URL, and REST address in Status, and the link URL
in About) has a **Validate** button. It tests the URL from this computer, one stage at a time: DNS (skipped for an IP
address), the TCP connection, TLS for `https://` and `wss://` (the certificate must be trusted and match the host),
then an HTTP `GET` for `http(s)://` or a WebSocket upgrade for `ws(s)://`. It shows each stage with its time and a
success or failure reason (for example "Connection refused ... nothing is listening on that port"). It never sends
credentials: no Harbor token, secret, API key, or cookie, and a user name or password in the URL is ignored. A server
that answers 401 or 403 is reported as reachable and asking for credentials. The test gives up after 10 seconds, and
Cancel stops it. The probe is `Armada.Core.Connectivity.UrlProbe`.

**Pair This Harbor...** (in General, above the Harbor token) gives this Harbor its own Harbor token. Set the Admiral address
first. Harbor saves the page, asks you to sign in if nobody is signed in, asks for your password again when your last
proof of presence is too old. It then has the Admiral create a Harbor token for this Harbor ID in your name, so you become the
Harbor's owner. Harbor stores the token in the **Harbor token** field and reconnects. The token is never shown. Pair again
to replace it: once the new token is saved, Harbor revokes every earlier Harbor token of this Harbor ID in your name (a
settings backup may still hold one), and says so when the Admiral refused that. When the new token cannot be saved, Harbor
revokes it at once. A Harbor on the Admiral's machine that connected before it was paired has no owner. Where the Admiral
has one tenant, pairing as a global administrator makes it
yours, and from then on it connects only with its Harbor token.

**Unpair...** (beside it, while this Harbor has a Harbor token) revokes every Harbor token of this Harbor ID on the Admiral in
your name, removes the token from this computer and disconnects. The Harbor ID, its logs and its history stay, so you can
pair again. When nobody signs in or the Admiral cannot be reached, Harbor offers to remove the Harbor token from this computer
only. Then revoke the token on the dashboard. A Harbor token that is revoked or disabled on the dashboard ends the
Harbor's link within half a minute, and the Harbor says that its Harbor token is not valid.

**Restarting the Admiral requires an administrator.** Restart Admiral sends `POST /api/v1/server/restart`, which the
Admiral allows only for a global administrator. A Harbor token is not one, so sign in on this tab first. Harbor asks
the Admiral (`GET /api/v1/whoami`) who is signed in: without an administrator, or when the Admiral cannot be reached, the
button is disabled and the reason is shown under it. The confirmation says "This operation requires administrator privileges", and Harbor
checks again just before sending the request.

**Restore Previous Version.** General and the Admiral's settings file each have **Restore Previous Version...**, which
lists the kept versions of that file (newest first, with when each was replaced) and, after you confirm, puts the
chosen one back. The restore is an ordinary save: the version is validated first, and the current file is kept as a new
backup, so a restore can be undone the same way. Harbor keeps the newest 3 versions of its own `settings.json` and the
newest 5 of the Admiral's. Harbor does not show, restore, or delete the Admiral's database backups (`backups/` in the
data directory); see [UPGRADING.md](UPGRADING.md#backups-during-normal-operation).

**The terminal UI's settings** are not edited by Harbor. `armada tui` keeps them in `~/.armada/tui.json` (or the file
`ARMADA_TUI_PREFERENCES` names) and changes them from its own menus; see [TUI.md](TUI.md).

**Which Admiral's files.** The Armada data directory is `ARMADA_DATA_DIR`, or `~/.armada`. Harbor treats it as the
linked Admiral's only when the link URL points at this machine (`localhost` or a loopback address) and the directory
exists. Otherwise (a Harbor linked to an Admiral on another host) the Admiral's data folder, settings file, and logs are
unavailable and say so; Harbor's own log and its jobs' logs are always available, and Status and **Change live** still
work over the network.

**Authorization.** Status and Change live call the Admiral's REST API at the link URL's host and port (`ws://` becomes
`http://`, `wss://` becomes `https://`). Harbor sends its `AccessKey`, which may read
what concerns this Harbor. Changing the Admiral's settings, restarting it, and recording a verified or adopted login need
a person. Choose **Sign in** under Settings > Admiral, with your email and password or a one-time code. Harbor keeps the
session in memory only and forgets it when it quits or you choose **Sign out**; it asks for the password again where the
Admiral does. The link itself always uses the Harbor token. The health line needs no credential.

**The Activity log.** The main window's Activity log shows a summary by default (the summary view):

- A request and its result are one line without the request ID, for example
  `Check run Build in DocConverter: /bin/sh -lc dotnet build -> exit 0`, and a launch and its start are one line,
  `Mission msn_mv092791 started in DocConverter (ClaudeCode)`.
- Routine git and file work is not shown one command at a time. A run of it in the same dock or checkout is one line
  that counts the commands in place, as heartbeats do: `DocConverter msn_mv092791: prepared dock (14 git commands, 2 file
  writes)` before the job starts, `worked in dock` while it runs, and `landed and cleaned up (6 git commands)` after it
  exits. A line for the dock, its job, or a failure ends the run; later work starts a new line.
- Paths are short: a dock is `DocConverter/msn_mv092791...`, a vessel's checkout is the vessel's name, a job's scratch
  directory is `scratch`, and the home folder is `~`.
- A failure always gets its own line, even inside a run, with the command and its exit code (`git push -u origin HEAD
  -> failed (exit 128)`). A non-zero exit that the Admiral declared an expected answer (for example 1 from `git grep`
  or `git show-ref --verify --quiet` for no match, or from `git ls-files --error-unmatch` for an untracked file) is not
  a failure.
- Shown: connecting, the handshake, settings saved, job launches, starts, and exits (`Mission msn_mv092791 exited ok in
  36.7s (first output 36.4s)`, `conversation turn started (ClaudeCode)`), docks made and removed, check runs and other commands
  an operator asked for, failures, and heartbeats (consecutive heartbeats collapse into one line with a count).

**Show details**, in the Activity header, shows every entry as logged instead: each request and result, with request
IDs and full paths. Harbor remembers the choice (`ShowActivityDetails` in `settings.json`). Copy copies the view shown;
Help > Copy Diagnostics always includes the detailed lines. Harbor's log file always has full detail. Entries are
classified by typed fields set where they are logged (a level, a category, an outcome, the request ID that pairs a
request with its result, and the vessel, mission, job, and directory they are about), never by reading the message; the
Admiral declares what a command is for and which exit codes are answers in the `git` message (see
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)).

**Harbor's logs.** The link, the job runner, and the activity log are written to `~/.armada-harbor/logs/harbor.log.<date>`
(one file per day, like the Admiral's `admiral.log.<date>`). Each job's output (stdout, stderr lines marked `[stderr]`,
and the exit code, but not the prompt) is written to `~/.armada-harbor/logs/jobs/`: a mission's runs append to
`<missionId>.log`, and every other job gets its own file named for what it is, its captain, and when it started (for
example `ask-cpt_abc-20261008T093000Z.log`). The newest 200 job logs are kept. The Admiral tells the Harbor what each
launch is through the optional `jobKind`, `missionId`, and `captainId` fields of the `launch` message (see
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)).

### Secrets this computer holds

The **Secrets** tab of the Status window lists the secrets of the Admiral that live on this computer, and whether each has a value here. Enter or
replace a value there, or pipe it in with `armada-harbor --set-secret NAME`. The value is encrypted on this computer and never
sent to the Admiral. Showing a value asks for a reason and for your fingerprint, face or password, and the reveal is recorded.
See [VAULT.md](VAULT.md#where-a-value-lives).

A registry that answers only with a key this computer holds is asked from here: the Admiral sends the address, the package and the
version, and gets back whether the version is there (2.0.0, capability `registry-probe-v1`).

A release whose registry key this computer holds is built and published here too, from the checkout that missions use, in a folder under
the docks directory. `release-pushes.json` in the settings folder records each push. Do not delete it: it keeps a version
from being pushed twice. See [PUBLISHING.md](PUBLISHING.md#a-release-on-a-harbor).

### Tools on this computer

The **Toolchains** tab of the Status window shows the versions of the tools that releases use: `dotnet`, `node`, `npm`, `docker`,
`docker buildx`, `git`, `gh`, `python` and `twine`. A signed-in admin can keep the computer for publishing there. Work that receives
no secret then stays away from it.

### Admiral settings

The Admiral side is configured in `settings.json`. The Harbor link endpoint is always registered; there is no switch
that turns split mode on or off. Whenever at least one Harbor is connected, each captain launch is routed to an eligible Harbor when there is one (see
[Dock affinity and routing](#dock-affinity-and-routing)).

| Key | Default | Description |
|---|---|---|
| `harbor.linkPath` | `/v1.0/harbor/connect` | WebSocket path Harbors connect to, on the REST port. Restart required. |
| `harbor.requireAuth` | `false` | When true, every Harbor must present a Harbor token. When false, a Harbor without one is still accepted only if the Admiral listens on a loopback hostname and the Harbor connects from loopback. |
| `harbor.advertisedMcpBaseUrl` | Derived: `http://<rest.hostname>:<mcpPort>/mcp` (`localhost` when listening on all interfaces) | MCP URL sent to Harbors in `handshakeAck` so captains can call home. When the file leaves it empty, the Admiral derives it from its own MCP port and hostname and writes it to `settings.json` at startup, which is right in Local mode; in split mode change it to a URL the Harbor host can reach. Conversation turns and other interactive launches on a Harbor also bind their token to this URL, so it must be a plain `http://host:port/mcp` URL the Harbor host can reach (for an Admiral in Docker, use the published host port, not the container's 7891). Left at the derived value with a Harbor on another machine, captains get the Admiral's `localhost` URL and report that the Armada MCP server failed to connect. |
| `requireHarborForLaunch` | `false` | When true, a mission is assigned only while an eligible Harbor owned by the mission's user is connected; it stays Pending otherwise and never runs on the Admiral host or another user's Harbor. A Harbor's owner is the user who created its Harbor token. |
| `deploymentMode` | `Local` | `Local` or `Split`. Reserved and informational: nothing reads it. Routing to a Harbor happens whenever one is connected; `requireHarborForLaunch` is what keeps captains off the Admiral host. |

`harbor.defaultMaxJobsPerHarbor` (4) is the capacity given to a Harbor that registers through its handshake without
advertising `maxConcurrentJobs` (omitted, or not positive); an existing registration keeps its capacity in that case.
The Harbor app always advertises its `MaxConcurrentJobs`, so the default matters only for other link clients.
`harbor.heartbeatIntervalSeconds` (15) is reserved: accepted and validated but not read.
`harbor.heartbeatTimeoutSeconds` (45) is how long a closed link counts as reconnecting in the
[Harbor metrics](#harbor-metrics) link timeline before it counts as down. Liveness is separate: a link silent for longer
than max(45 seconds, 3x the Harbor's heartbeat interval) is closed and the Harbor marked `Disconnected`, and job output
produced while a link is down is replayed after the reconnect (see
[Reconnection](HARBOR_PROTOCOL.md#reconnection)).

## Managing Harbors

Harbor registrations are managed through the same REST and MCP surfaces as the rest of Armada.

Over REST, the routes live under `/api/v1/harbors`: list, register, read, update, delete,
enable/disable, `POST /api/v1/harbors/{id}/probe`, which runs a one-off host command (default `git --version`) on a
connected Harbor over its link (only for the Harbor's owner or a server admin, signed in with an elevation as for every
[command on a host](AUTHORITY.md#commands-on-hosts), and only `git --version`, `gh --version`,
`gh auth status` or a runtime CLI's `--version`, for at most 60 seconds), and `GET /api/v1/harbors/{id}/jobs` with `POST /api/v1/harbors/{id}/jobs/{jobId}/stop`
(see [Stopping a job directly](#stopping-a-job-directly)). They are documented with request and response shapes in
[REST_API.md](REST_API.md#harbors). Only `name`, `maxConcurrentJobs`, and `enabled` are operator-editable;
everything else (`connectionStatus`, `lastSeenUtc`, `protocolVersion`, `osPlatform`, `architecture`) is
reported by the link and preserved server-side.

Over MCP, the tools are `get_harbor`, `get_harbor_metrics`, `create_harbor`, `update_harbor`, `delete_harbor`,
`set_harbor_enabled`, `list_harbor_jobs`, and `stop_harbor_job`, and the `enumerate` tool accepts an entityType of `harbors` for paginated browsing.
See [MCP_API.md](MCP_API.md) for the tool schemas.

Disabling a Harbor is a soft off-switch: it keeps its docks and any running work, but the router stops
sending it new missions. Deleting a Harbor removes the registration entirely, with its metrics.

### Stopping a job directly

Cancelling a mission or voyage stops the mission's agent on its Harbor before the mission is marked `Cancelled`; when
the Harbor does not confirm the exit, the cancel is refused and nothing changes. To find and stop an agent no mission or
captain points at any more, list the Harbor's open jobs (`GET /api/v1/harbors/{id}/jobs?open=true`, or MCP
`list_harbor_jobs` with `openOnly`) and stop one by its job ID (`POST /api/v1/harbors/{id}/jobs/{jobId}/stop`, or MCP
`stop_harbor_job`; TenantAdmin). A disconnected Harbor cannot receive the stop, but it stops every job this Admiral no
longer owns when it reconnects.

A freeze with cancel stops the jobs of its scope the same way: the missions and turns of the frozen employee, subtree,
lineage or tenant are killed on their Harbors, and other jobs run on. The Admiral tries again when a Harbor did not
confirm the exit.

## Harbor metrics

The Admiral keeps the numbers behind each Harbor's charts, so the dashboard, the mobile app, and any `Armada.Client`
consumer show the same data. `GET /api/v1/harbors/{id}/metrics?range=1h|24h|7d` (MCP `get_harbor_metrics`,
`client.Harbors.GetMetricsAsync`) returns, over one set of buckets (1h in 1-minute buckets, 24h in 30-minute
buckets, the default, and 7d in 3-hour buckets, aligned to the UTC clock and ending with the bucket that holds now):

| Series | What it shows | Source |
|---|---|---|
| `jobs` | Jobs finished and failed per bucket, by when they ended, with missions apart from every other launch (conversation turns and captain chat, context builds). Succeeded and Stopped count as finished; Failed and Lost as failed. Also the number running now. | `harbor_jobs` |
| `slots` | Peak and time-weighted average of concurrent jobs per bucket, against the Harbor's `maxConcurrentJobs`. A job holds a slot from its start until it ends. | `harbor_jobs` |
| `launchSpeed` | Per runtime, over the jobs that ended in the window: count, median and p95 time to first output, median and p95 total runtime, and the median time to first output per bucket (a sparkline). | `harbor_jobs` |
| `link` | A timeline of `Connected`, `Reconnecting`, `Down`, and `Unknown` stretches, the share of time connected, link drops in the window, heartbeat round trip per bucket (average and largest) and its median, and the reconnect count and last reconnect the Harbor reported. | `harbor_link_events`, `harbor_link_samples` |
| `employees` | Jobs, seats (seat time, peak, average per bucket), tokens and time to first output per employee, most seat time first. The entries add up to the Harbor's jobs, seats and tokens. | `harbor_jobs`, `token_usage` |
| `tokens` | Tokens per bucket and over the window by runtime and model, for captains that ran on this Harbor. Armada records token counts, not prices, so there is no cost series. | `token_usage` rows with this `harbor_id` |

How the Admiral records them:

- **Jobs.** Every captain launch the Admiral sends to a Harbor gets a `harbor_jobs` row: kind (`Mission`, `AskTurn`, `Wake`,
  `Consult`, `ContextBuild`, `ModelProbe`, `UsageProbe`, `Other`; 2.0.0 removed `Planning` and `Refinement`, whose work is a conversation turn in a reading
  dock), runtime, model, mission, and captain, with the launch time. The
  row is updated when the Harbor reports `started` and `exited` (exit code, the Harbor's measured runtime and time to
  first output) or an `error` for the job (a refused launch fails). A job the Admiral asked to stop counts as Stopped.
  A job launched over an earlier link that the Harbor no longer lists in its first heartbeat after a reconnect is Lost.
- **Link.** Heartbeats report the round trip of the previous heartbeat and the Harbor's reconnect counters (see
  [Link health in heartbeats](HARBOR_PROTOCOL.md#link-health-in-heartbeats)); the Admiral writes one sample per Harbor
  per minute. A closed link counts as reconnecting for `harbor.heartbeatTimeoutSeconds` and as down after that. A Harbor
  that predates the link-health fields still gets the timeline, but no round trips or reconnect counts.
- **Tokens.** Token-usage records carry `harborId` for mission runs, captain chat and conversation turns that ran on a Harbor. The Token Usage APIs (`GET /api/v1/token-usage/summary`, `GET /api/v1/token-usage`, MCP
  `token_usage_summary`) filter by `harborId`, and the dashboard's Token Usage page takes `?harborId=`.

Anyone who can read a Harbor can read its metrics (the same tenant scoping as `GET /api/v1/harbors/{id}`). Token usage
follows the token-usage rules: an admin, a tenant admin, or the Harbor's owner sees every record on the Harbor in the
tenant; another user sees only their own. `employees` is for people of the Harbor's own tenant: the Harbor itself, its owner
and a tenant admin see every name, another user the teams Insights shows them, and the rest is counted under "Others" without
names. Anyone of another tenant, the installation's administrator included, gets no entries, and `employeesWithheld` says why.
Harbor metrics follow `retention.jobRetentionDays` (default 30 days; 0 keeps
them): job records that ended, minute samples, and link events older than that are pruned, keeping each Harbor's latest
link event so its timeline still knows the state it opens with. The 7d range needs at least 7 days of retention.

The dashboard shows the charts on the Harbors page (pick a Harbor below the table) and in a Harbor's detail view, with
a 1h/24h/7d selector; the mobile app shows them on the Harbor detail screen; the TUI shows them under the Harbors
table for the selected Harbor (see [TUI.md](TUI.md)).

**In the Harbor app.** The Status window's Overview shows the last 24 hours in three small charts, its Activity tab
shows every series but `employees`, and its Employees tab shows that one (see [the Status window](#managing-harbor-and-armada-from-the-app)). Harbor asks the Admiral for its
own ID with its Harbor token (Settings > General). The charts are drawn by the app itself and follow the light and dark color scheme; hovering a bar,
point, or stretch shows its time and values, and each chart's accessible name summarizes what it shows (for example
"Jobs over time, last 24 hours: Missions finished 51, Missions failed 5, ..."). When the Admiral cannot answer, the tab
says why and keeps the last charts it had:

| Situation | What Harbor says |
|---|---|
| 401 | The Admiral needs this Harbor's own sign-in: choose **Pair This Harbor** in Settings > General, or enter its Harbor token there. |
| 403 | The Harbor token belongs to another Harbor, or the token is not a Harbor token. |
| 404, and the Admiral knows the Harbor | The Admiral needs updating: it is older than this Harbor and has no metrics endpoint. |
| 404, and the Admiral does not know the Harbor | The Harbor has not connected to this Admiral yet. |
| No connection, timeout, 502, 503, 504 | Cannot reach the Admiral; the charts load again when it is back. |

## Dock affinity and routing

A dock is a git worktree, and a worktree exists on exactly one host's filesystem. That single fact drives
how the router assigns work. When a mission first needs a dock, the router picks a Harbor for it; from that
point on the mission is pinned to that Harbor, because its checkout, its branch, and its later git
operations all live there. A mission cannot hop hosts mid-flight: the router never re-routes it to another Harbor.

For a mission that does not yet own a dock, the router chooses among the registered Harbors in a fixed
order:

1. **Affinity.** If the mission's dock is already pinned to a Harbor, it goes to that Harbor and no other
   Harbor is considered. If that Harbor is offline, no longer registered, disabled, or does not advertise the
   captain's runtime, no Harbor is chosen and the reason says which.
2. **Preference.** An eligible Harbor named by `vessel.preferredHarborId` wins.
3. **Capability.** A Harbor is eligible only if it is enabled, connected, under its `maxConcurrentJobs`
   capacity, and advertises the requested runtime plus every capability in `vessel.requiredCapabilities`.
   API captains also need `api-inference-policy-v1` when their endpoint restricts tools or generation, and
   `api-inference-context-v1` when it sets `contextLength`, and `api-inference-streaming-v1` when its
   `streamingMode` is `On` or it sets `firstResponseTimeoutMs`; an older Harbor would ignore those settings.
   `Automatic` streaming requires nothing: the Admiral streams only on a Harbor that advertises the flag.
4. **Least load.** Among the remaining eligible Harbors, the least loaded one is chosen, with larger
   remaining headroom and then name used as deterministic tie-breakers.

If nothing is eligible, the router returns a specific reason (no connected Harbor, no Harbor with the
required capabilities, all capable Harbors at capacity, or the dock's Harbor is offline), and what happens next
depends on `requireHarborForLaunch`:

- **Off (default):** the captain runs on the Admiral host, as in Local mode. The same happens when no Harbor is
  connected at all. The exception is capacity: when a connected Harbor could run the work but is full, the mission
  waits for a slot instead of running on the Admiral, where the runtime may not be installed.
- **On:** the mission is not assigned until an eligible Harbor owned by the mission's user is connected; it stays
  Pending and is retried on each dispatch pass. Routing then considers only that user's Harbors, so a launch never
  lands on a shared Harbor or another user's Harbor, and if none can take it at launch time the launch is refused and
  the mission returns to Pending.

Interactive launches use the same routing: conversation turns and narrations, direct captain chat, and vessel Model Context builds. With an eligible Harbor connected, the CLI runs on that Harbor and
its output streams back over the link. With `requireHarborForLaunch` on, or when the turn is bound to one Harbor
(the conversation's Harbor, or the one that holds the captain's runtime login), a launch whose Harbor is not connected waits
up to 30 seconds for it to reconnect, if it was connected in the last 5 minutes (also shortly before an Admiral restart). It
does not wait for a Harbor that is full, disabled, or without the runtime. With `requireHarborForLaunch` on, a turn that gets
no Harbor fails, and nothing runs on the Admiral host. The message gives the cause: no Harbor is paired, the Harbor it needs is
paired but not connected, no paired Harbor can run the captain, or no slot is free. Chat turns run in a
per-job scratch directory the Harbor creates and removes. A turn of a conversation on a vessel runs in its reading dock,
which the Harbor creates and reclaims like any other dock. Model Context builds require the path to exist.
API-endpoint captains still run in-process on the Admiral, and fleet categorization always runs on the Admiral, so it
is refused while `requireHarborForLaunch` is on. See [CAPTAINS.md](CAPTAINS.md#where-interactive-turns-run).

**Where docks live.** A mission routed to a Harbor gets its dock (a git worktree) on that Harbor's machine, and the whole
mission runs there. The Admiral picks the Harbor *before* it creates the dock: routing (above) chooses a Harbor, and
the Admiral asks it whether it can serve the vessel. The Harbor answers from its own settings, because each machine
keeps code in different places:

1. **A checkout named for the vessel** in Harbor > Settings > Repositories (vessel name or ID, and the checkout's
   folder).
2. **A checkout discovered under a root folder** listed there (searched three folders deep): one whose remote URL names
   the vessel's repository URL. `https://`, `ssh://`, and `git@host:owner/repo` forms match each other; a `.git`
   suffix, a user or port, and case do not matter.
3. **Otherwise its own bare clone** of the vessel's repository URL, under `~/.armada-harbor/repos/<vessel>.git`
   (fetched before each new dock).

The dock is a worktree of that repository under the Harbor's docks folder, `~/.armada-harbor/docks/<vessel>/<mission>`
by default, never inside your code folder. Creating it from your checkout only fetches `origin` and adds the mission
branch (with no upstream) and the worktree: your checkout's files, index, current branch, and configuration are not
touched. The mission branch lives in your repository. Armada also adds its instruction file name (for example
`CLAUDE.md`) and `.armada/playbooks/` to the repository's `.git/info/exclude`, which git shares between a checkout and
its worktrees.

Everything after provisioning runs on the Harbor too: instruction files, the captain, checks, diff and commit
capture, landing, and dock cleanup. Landing integrates the current target **before** final verification. Build,
unit-test and integration commands from the workflow profile run against that resulting commit, with one bounded
execution budget. Failure, timeout, an unavailable command, or a check that changes HEAD or the working tree refuses
publication and preserves the mission branch. A profile with no checks produces an explicit `Skipped` receipt.
Armada's own repository always runs all of Test.Smoke before a landing: once when the profile's own command already runs it,
in whatever spelling, and in addition when the profile runs something else or only part of it.

**MergeAndPush** pushes the exact verified commit from the isolated dock to the remote target, without merging into
the developer checkout. It never force-pushes: a concurrently advanced, divergent target refuses the push and requires
integration and verification again. A mapped checkout is refreshed only when it is clean, on the target branch, and
can fast-forward; local edits and unpublished commits remain untouched. No mapped checkout is required to publish.
**LocalMerge** fast-forwards a clean mapped target checkout to the verified commit without pushing or creating a new
untested merge commit. Without a mapped checkout it leaves the work `WorkProduced`. **PullRequest** pushes the checked
mission branch and opens its PR; completion still waits for the PR to merge.

Retries resolve git and file operations through the dock's owning host, including Harbor-only repositories with no
Admiral-side clone. A disconnected Harbor cannot fall back to the Admiral. A missing dock is reported with its path and
preserved branch; it is not recreated automatically. `WorkProduced` and `LandingFailed` docks survive orphan cleanup.

**MergeQueue** landing processes the entry on the Harbor that holds the branch (found from the most recent dock of the
vessel on that branch, so a manual entry without a mission resolves too): in that repository the queue fetches the
origin, creates a temporary integration worktree from `origin/<target>` next to the dock (your checkout's own branches
are not touched), merges the mission branch, runs its resolved test commands there, and pushes the verified commit to the
target branch on the origin. Landing an entry moves its mission to `Complete` (with the same `mission.completed` event
and broadcast as other landings); a conflict, failed tests, or a failed push moves it to `LandingFailed` with the reason.
While that Harbor is not connected (or if it disconnects mid-run) the entry stays `Queued` with "Waiting for Harbor ...
to reconnect" in its test output and is retried on later passes; the mission is not failed. Before processing on a host,
the queue removes integration worktrees and `armada/merge-queue/*` branches an interrupted earlier run left there.
Deleting an entry deletes its branch (locally and on the origin) only when the entry Landed, or was Cancelled and the
branch is already merged into the target; a Failed entry's branch is always kept, since in your checkout it may be the
only copy of the work. Enqueueing a mission that is already `Complete`, or a branch already contained in the target, is
refused (REST 409, MCP Conflict).

If no connected eligible Harbor can serve the vessel, the earlier behavior applies: with `requireHarborForLaunch` on the
mission waits (Pending) and the Admiral logs why, for example "Harbor Mac (hbr_...) cannot serve vessel app: it has no
checkout of vessel app, and the vessel has no repository URL to clone; set the checkout's path in Harbor > Settings >
Repositories or add a root folder that contains it"; with it off the dock is created on the Admiral host, under its own
`docksDirectory`. A Harbor that cannot create a dock (for example a clone it has no credentials for) fails provisioning
with its reason, and the mission returns to Pending.

A dock on a Harbor stays there: later pipeline stages, retries, and rework on the same branch wait for that Harbor,
and a dock on a Harbor never runs on the Admiral host or another Harbor. Harbors from before Harbor-side docks (they do
not advertise the `harbor-docks` capability) are never asked; with only such Harbors the dock is created on the Admiral,
and before a launch goes to a Harbor the Admiral asks it (`git -C <dock> rev-parse --git-dir`) whether the dock exists
there. A Harbor that does not have it never receives the launch; with `requireHarborForLaunch` off the captain runs on
the Admiral host, and otherwise (or with the captain's CLI missing there) the mission fails once (`Infra`) with a reason
naming the Harbor and the dock path. Conversation turns and chat are unaffected: they run in Harbor scratch directories.

A dock that is already pinned to a Harbor never moves to another Harbor. If that Harbor is offline or no longer
registered, a relaunch of a dock created on the Admiral runs on the Admiral host when `requireHarborForLaunch` is off (a
warning names the pinned Harbor) and is refused when it is on; a dock created on the Harbor waits for it.

## Checkouts outside missions

Missions are not the only work that needs a vessel's code. Check runs (including the ones an executive starts with
`run_check`), Workspace (browse, read, save, search, exec, changes, and diff), readiness, vessel health, the vessel's
git status and branch, history, push, and merge views, the manual-landing check, and fleet categorization all work in
the vessel's checkout. Armada finds it the same way for all of them:

1. **The Admiral host**, when the vessel's working directory exists there (as before; also when a Harbor on the same
   machine could serve it).
2. Otherwise **a connected Harbor that has a checkout of the vessel**: a folder named for it in Harbor > Settings >
   Repositories, or one discovered under a root folder by its remote URL. The Admiral asks Harbors as it does for a
   mission dock (`Resolve`), and uses the first that reports a checkout: the Harbor that owns the vessel's most recent
   docks, then the vessel's preferred Harbor, then the others by name. A Harbor's own bare clone does not count: it has
   no working tree. Harbors are scoped as launch routing scopes them: the vessel's tenant or a shared Harbor, and with
   `requireHarborForLaunch` only the requesting user's Harbors. A Harbor's answer is remembered for 30 seconds.

On a Harbor, commands run there in the checkout (a check runs through `/bin/sh -lc`, so the user's login PATH applies,
and Workspace exec through `/bin/sh -c`; `cmd.exe /c` on a Windows Harbor) and their output and exit code come back over
the link. A check run's expected artifacts are read from the Harbor and parsed for test and coverage results as on the
Admiral. On either host, only artifacts the run wrote are parsed: the expected files are stat'ed on the host before the
command runs, and afterward only files that are new or whose size or write time changed (as that host reports them, so
clock differences between the Harbor and the Admiral do not matter) supply results. Older files are still listed in the
run's artifacts. Every file operation goes through the Harbor's file protocol, and the Harbor confines it: it accepts a root
only when it is the checkout it maps that vessel to (or inside its docks folder), and refuses absolute paths, paths that
leave the root, symbolic links, and `.git` (see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)). Workspace exec keeps its
tenant-administrator rule, and every command still writes an `audit.command` event, whose `host` names the Harbor.
Readiness reports the vessel as having a checkout, names the Harbor and its path (`harborId`, `harborName` (the
Harbor's name alone), `checkoutPath`, and an Info issue), and probes git state, toolchains, and command dependencies on
the Harbor. The dashboard, the mobile app, and the TUI show it in every readiness panel as "Checkout: on Harbor
Ada-Laptop at /Users/ada/Code/DocConverter" with the Harbor ID (a copy button in the dashboard, selectable text
in the app, and `Y` Copy Harbor ID on the TUI vessel page), as "on the Admiral at <path>" when the working directory is
on the Admiral host, or with the reason from `checkoutErrorCode` when there is none. Vessel health on a Harbor checkout
runs the dependency tools there and decides `RestoreRequired` from `obj/project.assets.json` in the Harbor's checkout
(read with a `Stat` file request), never from the Admiral's disk.

When neither has a checkout, the operation fails with a reason that says what to set, for example:

> No connected Harbor has a checkout of DocConverter; in Harbor > Settings > Repositories set its folder or add a root
> folder that contains it (it has no working directory on the Admiral host; Harbor Mac (hbr_...): it has no checkout of
> vessel DocConverter, only its own clone for mission docks).

or, with no Harbor connected, "No connected Harbor has a checkout of DocConverter, and it has no working directory on
the Admiral host; start Harbor on the machine that has the checkout and, in Harbor > Settings > Repositories, set its
folder or add a root folder that contains it." REST returns 409 with `data.code` `VesselCheckoutUnavailable` and
`data.reason` `NoHarborConnected` or `NoHarborCheckout`; MCP tools (and so an executive) return an `Unavailable` tool error
with `code` `VesselCheckoutUnavailable.NoHarborConnected` or `VesselCheckoutUnavailable.NoHarborCheckout` and the same
message. Readiness reports it as the `working_directory_missing` issue with `checkoutErrorCode`; the read-only views
(Workspace status, git status, branches, and history) return it in their `error` field.

Reading docks of conversations on a vessel and Model Context builds create their docks the way missions do: on a
connected Harbor that can serve the vessel (the turn then runs in that dock there), or on the Admiral host. With
`requireHarborForLaunch` on and no Harbor able to serve the vessel, the turn or build fails at once with the reason instead of starting without the
code.

What stays on the Admiral: merge queue entries from missions that ran on the Admiral (they are tested and merged in the
Admiral's own clone), fleet actions (they run on
the vessel's preferred Harbor in the working directory as configured), and workflow inputs (environment variables
and files a workflow profile requires are checked on the Admiral, where secrets are resolved). A Harbor from before
checkout operations (no `harbor-checkouts` capability) is never asked; update it.

Approve in Armada (CLI tool permission prompts) works on a Harbor that advertises the `cli-permission-prompt`
capability, which lists the runtimes it can prompt for: Claude Code, and Mux when the Harbor's `mux` is 1.5.0 or later
(checked when the Harbor connects, so restart it after upgrading `mux`). An older Harbor runs Approve in Armada as
Refuse.

## Running a second Harbor on one computer

Set `ARMADA_HARBOR_HOME` to a folder to give a Harbor its own settings, docks, repositories, and logs instead of
`~/.armada-harbor`, for example to link a test Harbor to a second Admiral while your main Harbor stays connected. The
CLIs it runs (claude, codex, mux) still use your normal home directory and logins.

## Refused links

A handshake can be refused instead of dropped. The window then says **Refused** with the reason under it, the tray menu
starts its status line with "Refused by" and the Admiral's address, and **Status** > **Overview** and **Copy
Diagnostics** hold the whole reason.

| Reason | What to do |
|---|---|
| The Harbor speaks protocol 1.x | Install Armada Harbor 2.0.0 or later on this computer. A 1.x Harbor shows "Disconnected", and gives the reason only in the **Activity** list of its window and in its log |
| The Admiral is a 1.x release, or speaks an older protocol | Install Armada 2.0.0 or later on the Admiral's computer, or use the Harbor release that matches the Admiral |
| The Harbor token is missing or not valid, or "This is not a Harbor token" | Choose **Pair This Harbor...** in **Settings** > **General**, or enter a token from `armada token create --kind harbor --harbor <id>` in the **Harbor token** field |
| The Harbor ID is registered to a different tenant or user | Use a Harbor token of that tenant, or give this Harbor its own ID |
| The tenant is at its limit of Harbors | Remove a Harbor, or ask for a higher limit |

A refusal does not heal by itself, so Harbor waits longer after each one: 10 seconds, then 20, 40, 80 and 160, then 5
minutes. It never stops trying, so it links within 5 minutes of the cause going away. If the Admiral stops in between, as
it does while it is updated, Harbor goes back to trying every 3 seconds. To try at once, choose **Reconnect** in
the Harbor or tray menu.

## Harbor disconnects

When a Harbor's link closes, the Admiral marks the Harbor `Disconnected`, fails any git or deferred-launch request
still waiting for its reply, and stops routing new work to it. Captain processes already running on that host keep
running, and the Harbor app reconnects on its own (it retries every 3 seconds).

Output and exit events a captain produces while the link is down are kept on the Harbor and replayed in order after
it reconnects, so a captain that finished during a Wi-Fi drop or a closed lid still reports its result. After the
reconnect the Admiral compares the jobs it tracks with the jobs the Harbor lists: a started job the Harbor no longer
has is reported as interrupted within about 20 seconds and its mission is redispatched, and a job the Admiral no longer
owns is stopped on the Harbor.

### Unreachable is not stalled

While a captain's Harbor is not linked, the captain is **unreachable**, not stalled: it may still be working on the
Harbor, and the Admiral simply cannot see its output. The health check therefore:

1. Records one `captain.unreachable` event for the outage (payload: `harborId`, `since` (when the Harbor was last
   heard from), `detectedUtc`, `lastActivityUtc`, `graceMinutes`). It does not judge the captain stalled, starts no
   recovery, counts no recovery attempt, and leaves the mission `InProgress`, however long the captain has been quiet.
2. Keeps doing so for `harborDisconnectGraceMinutes` (default 60). After the grace the unreachable captain is handed to
   normal stall recovery (see below). `0` turns the grace off: an unreachable captain is judged by
   `stallThresholdMinutes` at once.
3. When the Harbor reconnects, waits for it to report (its first heartbeat, which follows the replay of its job
   outbox, or 30 seconds) and then **reconciles** the captain against the job's real state (the jobs the Harbor lists):
   - **Still running.** Monitoring resumes with the stall clock restarted at the reconnect, so a captain that kept
     working through the outage is not judged stalled for the time the link was down; activity reported after the
     reconnect counts. Records `captain.reconciled` with outcome `Resumed`.
   - **Already exited.** Nothing is stopped or relaunched by the health check: the replayed exit (or, after about 20
     seconds, the vanished-job report) goes through the normal exit path, which records `captain.reconciled` with
     outcome `Exited`.

**Stops the Harbor cannot confirm.** When stall recovery (after the grace) asks for the captain's process to stop and
the owning host does not confirm it (the Harbor is disconnected, or does not answer in time), no replacement is launched
and the mission keeps its status. The attempt counts ("Automatic recovery N of M" advances), one
`captain.stop_unconfirmed` event is recorded for the episode (payload: `attempt`, `maxAttempts`, `purpose`,
`stopRequestedUtc`, `retryDelayMinutes`, `nextRetryUtc`), and recovery waits instead of re-entering on every health
check: the next attempt runs after a backoff of 1, 2, 4, 8 and then 15 minutes, each with one `captain.stalled` event
that says it follows an unconfirmed stop. The wait is rebuilt from these events after an Admiral restart, so a restart
does not start the retries over. The pending stop ends when:

- **The Harbor reconnects.** If the job is still running and has reported activity since the stop was requested, the
  stop is cancelled (`captain.reconciled`, `Resumed`) and the attempts spent waiting are given back. If it is running
  and silent, the stop is delivered at once (`captain.stop_redelivered`, with whether the Harbor `confirmed` it) and,
  once confirmed, recovery continues where it stopped: the captain is relaunched in its dock with the waiting attempt
  counted once (`captain.reconciled`, `Stopped`). If the job already ended, its exit is applied through the normal exit
  path.
- **The process exit is reported** (`captain.reconciled`, `Exited`).
- **The backoff elapses** and the next attempt's stop is confirmed.

Over a 60-minute outage with the default grace, a captain therefore records two captain events (`captain.unreachable`
and, after the reconnect, `captain.reconciled`) instead of one stall and one unconfirmed stop every health check.

**When the Harbor stays away past the grace**, stall recovery takes over:

1. The Admiral keeps treating the delegated captain process as alive (it cannot probe a process on another host), so
   the mission is not failed the moment the link drops.
2. Once the grace has passed and no output has arrived for `stallThresholdMinutes` (default 10), the health check
   marks the captain stalled, asks the Harbor to stop it (the stop cannot be confirmed while the Harbor is disconnected,
   so recovery waits with the backoff above), and runs auto-recovery once a stop is confirmed: it relaunches the
   captain in the mission's existing dock, up to `maxRecoveryAttempts` (default 3) times. The dock is pinned to its
   Harbor, so the relaunch lands there if that Harbor has reconnected, and never on another Harbor. If it is still
   offline, the relaunch falls back to the Admiral host when `requireHarborForLaunch` is off. When it is on, the
   relaunch is refused and spends one recovery attempt; the captain keeps the mission with no process, and the
   relaunch runs on the first health check after that Harbor reconnects (or at the next stall check if it does not),
   so a Harbor that reconnects within the remaining attempts gets the mission back at once.
3. When recovery is exhausted and the stop is confirmed, the mission fails with `StallRecoveryExhausted`. A recovery
   that cannot use the dock fails the mission as `Infra`. `maxMissionRuntimeMinutes` still applies throughout.

**When the Harbor app itself stops** (it crashed, or was killed), a CLI captain it started (Claude Code, Codex, Mux)
can keep running with nobody reading its output, while the Admiral relaunches the mission into the same dock. Harbor
records the agent processes it starts in `running-agents.json` in its settings folder and, on its next start, stops
any recorded process that is still running before it connects, so two agents never edit one worktree. A process whose
id was reused by something unrelated (a different start time) is left alone. API-endpoint captains run inside the
Harbor process and end with it.

**When the Admiral restarts**, Harbor missions keep running and are reattached. A mission whose captain finished just
before the restart has its recorded exit replayed once its Harbor is back (up to 10 minutes), and a stage's build
and test check waits up to 3 minutes for a briefly disconnected Harbor, so a restart is not mistaken for a failed
check.

So a short blip costs nothing, while a Harbor that stays away holds its missions for `harborDisconnectGraceMinutes`
plus about `stallThresholdMinutes` before recovery starts (and, with `requireHarborForLaunch` on, for up to
`maxRecoveryAttempts` stall intervals before they fail). Lower `harborDisconnectGraceMinutes` to give up on a missing
Harbor sooner, and `stallThresholdMinutes` to recover a quiet captain sooner, at the cost of flagging captains that
are merely quiet.

## Black box evidence on Harbor-hosted missions

The black box (see [BLACKBOX.md](BLACKBOX.md)) works the same in split mode, with one rule: everything about an entry
is decided and stored on the Admiral, and only git and file system reads go to the Harbor.

**At the failure (capture).** The Admiral writes the entry from its own rows. For a mission whose dock or assignment
names a Harbor, the record's site says `HostKind` `Harbor` and `Host` `Harbor:<harborId>`, the subject names the Harbor,
and `workspace.harborLinkState` and `workspace.harborLastSeenUtc` record the link as the Admiral saw it at that moment
(`Linked`, `Silent`, `NotLinked` or `Unknown`, from the Harbor connection manager, with the Harbor row's last-seen time
as a fallback). Nothing waits on the Harbor during capture.

**After the failure (enrichment).** The enrichers inspect the dock on the host that owns it, through the same
`VesselGitInspector` and `DockHostResolver` the Admiral uses for landing and vessel cleanup:

- A dock created on a Harbor (it records the Harbor and the repository path on that Harbor) is read on that Harbor.
  Each git command (branch exists, branch tip, divergence from the target, `git status --porcelain`, unfinished merge
  conflicts, changed files, commit ranges, the worktree diff) is delegated over the link as a host command
  (`GitService` over `RemoteHostCommandExecutor`) and runs in the Harbor's repository and worktree; the worktree
  existence check goes through the Harbor's dock file system the same way. Every other dock, including one created on
  the Admiral and only launched by a Harbor that shares its file system, is read on the Admiral.
- A checkout path recorded for a Harbor dock is read on the Harbor; any other checkout path is read on the Admiral.
- Target movement (commits that landed on the target since the mission started), conflict attribution and concurrent
  overlap (at most 10 branch reads of other missions) use the same owning host.
- The mission log tail (`evidence/mission.log`) comes from the Admiral's own log directory
  (`missions/<missionId>.log`), not from the Harbor; the agent output, diff snapshot, events and stage outcomes come
  from the Admiral's database.

**When the Harbor is not connected.** The Harbor resolves to no host, so nothing is read from it and nothing fails:
`workspace.inspectedHost` is null, `workspace.inspectionNote` says "Harbor `<harborId>` is not connected; the
worktree, branch and target state on it are unknown.", the same sentence goes into the record's truncation notes, and
target movement is omitted with that reason. A fact the capture already recorded is kept; the rest stays unknown
(null) rather than guessed. If the Harbor is connected but the worktree check itself fails, the note says the
worktree on `Harbor:<harborId>` could not be checked, with the error, and the same applies. The `BBX-INFRA-001` rule matches a disconnected or unavailable Harbor and votes the triage
`External`. When the Harbor is back, a tenant admin can re-read the dock with `POST /api/v1/blackbox/{id}/reanalyze`
(MCP `reanalyze_blackbox`); facts captured at the failure still win over facts read later. An enricher that fails for
any other reason (a git error on the Harbor, a timeout) also leaves a note instead of failing the entry.

**Where the objects go.** The Admiral writes every object (`record.json`, the briefs, `evidence/git-status.txt`,
`evidence/target-commits.txt` and the rest) to its own configured `blackBox.storage` target. Nothing is stored on the
Harbor and the Harbor needs no black box settings. Text read from the Harbor is redacted like all evidence before it is
written. Git output read from the Harbor is bounded like any other evidence: tails of 256 KB, file rows
capped per role, and every object capped at `blackBox.storage.maxEvidenceObjectBytes`.

## Status

Split mode ships and works: the `Harbor` entity and its persistence, the REST and MCP management APIs, the multi-Harbor
router with dock affinity, the link (the Admiral's WebSocket endpoint, Harbor token authentication, and captains,
git and files delegated to the Harbor), and the `Armada.Harbor` app. It is still **experimental**: Local mode is the
supported way to run Armada. The link, the Harbor management REST routes and MCP tools, the `harbor.*`,
`deploymentMode`, and `requireHarborForLaunch` settings, and the link protocol in
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md) are excluded from the compatibility promise and may change in a minor release
(see [COMPATIBILITY.md](COMPATIBILITY.md)). Experimental routes and tools are marked `[Experimental]` in OpenAPI and in
their MCP descriptions.

## Worktree ownership during restart recovery

Each newly provisioned dock uses a distinct directory for its provisioning attempt, including attempts
for the same mission. Late cleanup of an older dock must not remove a replacement attempt's worktree.
Legacy records that share a path can be retired or deleted without removing the path while another
active dock owns it. Harbor also refuses a reclaim request while a live captain job runs in that
worktree or one of its subdirectories; retry cleanup after the job exits. This host-side guard also
protects jobs when connected to an older Admiral.

API captain `run_process` commands are noninteractive and receive EOF on standard input. Use an explicit
heredoc or input redirection when a command needs data. A bare `cat` or `read` cannot wait on Harbor's
inherited terminal input until the tool timeout.

## API captain MCP session recovery

Long-running API captains can outlive an idle MCP session. When a session-bearing
request receives HTTP 404, the runtime initializes a replacement session without the
expired session header, using the same scoped authentication, then replays the rejected
request once. A second 404 is surfaced. Authentication failures, timeouts and other
HTTP errors are not replayed by this recovery path.

Reproduce the session lifecycle locally with the committed Postman fixture:

```sh
postman simulation run postman/simulations/model-providers.sim.yaml --port 4918 --no-history --output ndjson
# In another terminal:
ARMADA_MCP_SIMULATION=http://127.0.0.1:4918/mcp dotnet run --project src/Test.Automated -f net10.0 -- --suites Runtimes.McpToolClientProtocol
```

This exercises the actual HTTP client against expired sessions, repeated expiry, and
permission rejection. It does not require production credentials.

## Codex CLI permissions

A Codex launch whose resolved CLI tool policy is **Bypass** passes Codex's own approval-and-sandbox bypass flag
(`--dangerously-bypass-approvals-and-sandbox`), on the Admiral and on a Harbor alike. Codex's `full-auto` approval mode
keeps the workspace sandbox, so on macOS and Linux it is not the same as Bypass. Refuse, and policies Codex has no
approval hook for, stay sandboxed. This only applies the resolved policy; it does not change the stored captain, vessel,
or server permission settings.

## Verification and failure evidence

`mission.landing_verification` events record the tested commit, resolved command, status, exit code, start/end times,
and bounded output for passes, failures, timeouts, unavailable commands and explicit skips. Merge queue entries persist
passing `TestExitCode` and the latest receipt in `TestOutput` as well; events preserve each command's receipt. An explicit
queue command takes precedence over the global queue command; otherwise the vessel workflow checks apply.

Before cancellation or hard deletion, Armada writes a tenant-scoped `mission.archive` event containing the mission's
failure, branch/commit, dock and captain references, stage outcomes, and up to 500 recent diagnostic events. Mission,
vessel, voyage and captain cascade cleanup preserves these archives; normal event retention still applies. The archive
marks cancellation/deletion as an operation, not proof of resolution. The snapshot is written before destructive work,
so a failed deletion can leave a deletion-request snapshot while the original mission still exists.

`GET /api/v1/status/health` exposes `BuildVersion` and `CommitHash` from the running server assembly. Compare this revision
with the intended deployment; inspecting the source checkout or the product version alone cannot identify a deployed fix.
