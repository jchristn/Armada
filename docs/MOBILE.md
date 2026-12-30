# Armada Mobile

Armada for iPhone, iPad, and Android phones and tablets. The app is a client of the Admiral, like the web dashboard:
it talks to the same REST API and WebSocket, shows the same data, and offers the same actions, laid out for touch.
Developer setup, the code layout, and the test tooling are in
[src/Armada.Mobile/README.md](../src/Armada.Mobile/README.md).

- [What the app does](#what-the-app-does)
- [Getting the app](#getting-the-app)
- [Connecting to an Admiral](#connecting-to-an-admiral)
- [Face ID, Touch ID, and fingerprint](#face-id-touch-id-and-fingerprint)
- [Push notifications](#push-notifications)
- [Security](#security)
- [Building and store submission](#building-and-store-submission)
- [Troubleshooting](#troubleshooting)
- [Runtime logins](#runtime-logins)
- [Insights on the phone](#insights-on-the-phone)
- [Employee routing configuration](#employee-routing-configuration)

## What the app does

| Tab (phone) | What is there |
|---|---|
| **Executives** | Conversations with an executive. The tab reopens the conversation you had open last (or a new one); the back arrow at the top left, beside its title, opens the **Conversations** list of that executive, newest first with pinned ones on top: **New conversation**, search, **Show archived**, **Shared with me** (the conversations people of the office share with you, read-only), unread counts, the row actions (swipe or long-press: Pin, Archive, Delete, Rename, Summarize), and your [folders](#folders-for-conversations). The arrow carries the unread count of the other conversations; Android back does the same. The list has the menu button at its top left. On a tablet the list stands beside the conversation. In both, the bar at the top names the executive and opens the list of executives, with **New executive**; an executive's page has **Conversations**, which opens its list. A conversation has streaming replies with thinking and tool steps, `/` commands (quick actions and forms, `/new`, `/rename`, and more), the captain picker, request cards, CLI permission cards, live work cards, and the captain's report when work finishes (tagged "Report") |
| **Needs You** | Everything that needs you, decided in place: **Waiting for your approval** (requests of employees, hire and retune requests, CLI permission requests, mission reviews, deployment approvals), **Needs intervention** (failed landings to retry, failed missions to restart, stalled captains to stop; a mission's card names its vessel and employee) and **Good to know**; filters for requests, problems and notices and for one executive, 20 at a time; **Your answers** below; recent alerts last |
| **Work** | Home: status, KPIs, health, mission history, voyage progress, recent missions and events |
| **Menu** | Opens the menu drawer (below) over the current screen |

**The menu drawer** lists every place in the app, in the dashboard's order and with its names: **Executives**,
**Needs You**, **Notifications** and **Dashboard** (Home), then **Agents** (Organization, Captains), **Work**
(Dispatch, Missions with Voyages, the Merge Queue and the Black Box, Fleet Actions, Delivery, Vessels), **Insights**
(Activity; the Insights page itself is for a desk), **Setup** (Configuration, Settings, API Explorer) and **App**
(**Preferences**: theme, language, Face ID unlock and saved password, notifications; **Servers**; the account portal
pages on a hosted Admiral; **Sign out**). It opens from the **Menu** tab and from the menu button at the top left of
each tab's first screen, marks the place you are on, and closes when you choose a place, tap outside it, swipe it to
the left, or press Android back. Configuration, Settings, API Explorer, Preferences and Servers open in the Menu tab's
stack, whose first screen is the same list with a line about each place. Paths below such as **Menu > Preferences**
mean "open the menu drawer, then Preferences".

In a conversation, typing `/` opens the command menu: the quick actions plus `/new` (also `/clear`), `/help`, `/summarize`,
`/rename <title>`, `/archive`, `/captain <name>`, and `/thinking on|off` (see "Commands in the message box" in
[EXECUTIVES.md](EXECUTIVES.md#commands-in-the-message-box)). The first entry is highlighted (a bar on its left edge), and
Return or **Send** runs it, or runs the command you typed with its arguments (`/rename Billing retry fix`). An unknown
command shows a short hint under the message box and keeps your text. **New conversation**, `/new`, and `/clear`
always start with an empty message box; each conversation keeps its own unsent draft while the app runs.

Questions of an executive stand on a card in the conversation, up to four on one: tap an option (several where the question
allows it; the recommended one is marked, never chosen for you) or write under **Other**, then **Send the answer**, which works
once every question has an answer, or **Dismiss**. What you filled in is kept while the app runs. **Open the question** in Needs
You and the notification (kind `question`, under the switch of employee requests) open the conversation at the card. See
[EXECUTIVES.md](EXECUTIVES.md#questions-from-an-executive).

The black box of a failed mission or voyage (its detail page and the entry screen) puts an **Armada resilience**
section right after the summary: whether Armada's own handoff and landing could have healed the failure (and what it
could have done), the detection gap, severity and recurrence, the recoveries Armada already attempted, code pointers
at the Armada build, the proposed Armada changes with their acceptance tests, and the regression test. An entry
triaged ArmadaDefect carries a **Suspected Armada defect** badge. **Draft Armada fix mission** opens a conversation
with the top proposed change filled in (nothing is sent until you press Send), and **Copy fix brief** copies one change as
a mission brief. Outside handoff and landing the section is one line saying why no Armada change is suggested. See
"Resilience bias" in [BLACKBOX.md](BLACKBOX.md).

Concurrency and mission hierarchy (v1.3.0) appear on the detail screens. A voyage with parent links or pipeline
stages has a **Mission Tree** section: one row per logical mission, indented under its parent, with its pipeline
stages and a continues parent, forks from parent or integration marker on the caption line, and the running count
against the vessel's per-voyage limit; rows open the mission and the section refreshes on mission and voyage events.
A mission has a **Wait Time** section (the summary line, the slot wait, and the last 5 waits with readable reasons)
and a **Children (N)** section listing its child missions with branch markers (the first 50). A vessel has a
**Concurrency** section: voyage slots in use against the limit (a **Full** badge when full), running missions, slot
wait over 24 hours and 7 days, and up to 10 waiting missions. The vessel form has **Parallel voyages** and **Parallel
missions per voyage** (0 means unlimited), and the captain form has **Maximum concurrent missions**. The setup
wizard's captain step asks **How many missions should run at once?**: a CLI runtime creates that many single-slot
captains and a Mux runtime creates one captain with that many slots (the button reads **Create N
Captains**). See [SCHEDULING.md](SCHEDULING.md#capacity). The wizard ends when the built-in executive answers a first
question about the vessel.

Settings has the dashboard's tabs: Server, Access (Access, Users, Tenants), Security (Vault, CLI Tool Permissions,
Auto-approve, Guards), Integrations (Chat) and Diagnostics (the checks, Storage). A tab that holds more than one section
shows them one at a time under a switch at its top (`?part=` in the address, as on the dashboard); what is pushed to you
is in the app's own preferences, and outside agents are changed at a desk. Links to the tabs Settings had before 2.0,
such as `/server?tab=vault` in a notification, open their section.

After an upgrade from an older major version, the app opens **Settings > What Changed** once for each person. The tab stays
there; a server that was never upgraded does not have it.

**Flow** (v2.0.0) is a tab of every mission, next to Overview, Diff, Log and Instructions (also **View Flow** in its
Actions, and `/missions/{id}?tab=flow`; a dashboard link `/missions/{id}#flow` opens it too). It shows the whole journey
of the work, whichever stage you opened: who asked, one card for each run of each stage, and the result, with the
numbers of the whole journey above them (elapsed, working, tokens in and out, cost, rework rounds). A card has the
employee and its duty, its status in words and with an icon, the captain and model, the time and the tokens; the stage
you opened is marked **This stage**. The line above a card says what was handed over (a plan, a commit, a verdict,
findings). Work that came back or ran again (sent back, run again, a stronger captain, a rescue) has its own icon and an amber line
that says so. On a phone the cards are one under the other in the order the work took, and a rework or a branch is moved in. On a
tablet, also beside the mission list, the request, the steps and the result stay in one column, top to bottom, and
the parent, child and other slice missions stand in a **Linked missions** column beside it, each saying which step it
hangs off. A linked mission's card opens that mission's own flow. Tap a step to open it: a full-screen sheet on a phone, a large sheet on a tablet,
with the X in its upper right. It has **Inputs** (the brief and what the step before handed over, with its summary),
**Output** (the run summary), **Telemetry** and **Result**. Briefs and summaries are drawn as markdown. Each section has a
copy button in its upper right that copies the section as text, with the brief and the summary as they were written.
**Instructions**, **Diff** and **Log** open inside the sheet, and **Back** returns to the step. The Log shows the run's last
500 lines and has its own **Copy**. When the journey cannot be read, the tab shows the one stage it knows and offers
**Retry**.

Mixed open-model and frontier pipelines (v1.5.0) appear on the same screens. A mission that a captain has run has
an **Attempts (N)** section, newest first: each attempt's captain and model, its disposition, failure kind, runtime
failure, contract repair, tier-up, Judge verdict, and duration, with the tier-up, redispatch, output repair,
and stall recovery counts underneath; it refreshes on the `mission.attempt_changed`, `mission.tiered_up`, and
`mission.repaired` events. A **Submitted Results** section shows the verdict or result that decided each attempt,
its summary, and its findings with severity, file and line, and the required fix. The Captains hub has a **Model
Profiles** tab: each model as served, with its tier; a profile shows its served context and where that came from,
tools and MCP as set by an administrator or as probed, the tier and the outcome-data suggestion, the recovery policy
and timeouts in effect (and which ones the profile overrides), rendering, and measured speed. Model profiles are
read-only in the app; edit them on the dashboard. An employee shows its tier-up ladder (editable by administrators,
as on the dashboard), and a pending mission's blocker shows its typed reason with the action that clears it.

**Organization** (v2.0.0) has the **Org Chart**, the **Employees** and the [standing orders](#briefs-and-standing-orders). The **Org Chart** is a glance at the tree: every employee under
the manager it reports to, read-only. The employees at the top answer to a person and are shown first; each manager's
group starts collapsed, and tapping its heading (or **Expand all**) shows its reports. A search shows every match.
Above the chart is the **health of the last seven days**: the employee that stands out, when one measurably does, with the changes
that landed, the first-pass rate and the failure rate, each with its counts. Each row ends with the employee's own rate, or
its counts when there are fewer than five.
**Employees** is the list, with filters for duty and state. A *duty* is what an employee does in a stage (for example
Specify, Build, Test, Judge), and it decides what the stage has to hand in. An employee opens with a **Summary** (who
hired it and when, or that it is built into Armada; its direct reports and the size of its team; **Incoming**, how many
items wait for it in its inbox; **Talk**, which opens a
conversation with it and answers while you wait; and **Leave a message**, a note it reads at its next run), a **Scorecard** of its last 30 days (missions, first-pass rate, failures and acts of people first,
the rest under **More numbers**), its **Track record** (how many planted defects it found, how many clean changes it stopped by mistake and how many findings held up, each with its counts and likely range; read only), then **Overview** (manager, direct reports, state), **Definition** (duties,
prompt, captain priorities, tier-up ladder, constraints) and **History**: its revisions, newest first, each with who
wrote it (and the person who asked, if one did), why, what it changed, and the definition it holds; an administrator can restore an older one, which writes a new revision. An
employee is retired, never deleted: **Retire** shows the work, reports and permissions that stop with it, and asks who
takes over its direct reports, before anything happens. Captains take duties too: **Allowed duties** on a captain limits what it may run.
The addresses `/personas` and `/personas/<name>` open the employees. Hiring, retuning, moving and the other changes to
the tree are made on the dashboard, in the CLI or by an executive in a conversation.

### Folders for conversations

Your folders with the executive stand above the conversations that are in none, nested up to five levels
([what folders are](EXECUTIVES.md#folders)). A tap opens or closes a folder, here and in your other clients. **New folder** is above
the list. A long press on a folder, or its **...** button, opens its actions: **New conversation here**, **New folder here**,
**Rename**, **Move to folder...**, **Move up**, **Move down** and **Delete**. A conversation's own actions have the moves too, and
**Take out of folder**.

**Organize** turns the list into rows with a grip at the end. Drag by the grip to reorder, to put a conversation or a folder into
another folder, or onto **No folder** to take it out. A closed folder opens while you hold a row over it, the list scrolls at its
edges, and a place that cannot take the row is marked in red. **Done**, or Android back, ends it. With VoiceOver or TalkBack, use the
actions of the row: **Move up**, **Move down** and **Move to folder...**.

A search is one flat list, and each result names its folder. **Shared with me** has no folders. With an Admiral older than 2.1.0 the
list is flat, as before.

### Briefs and standing orders

An executive's page has, besides its desk and members, **Reports** and **Orders** (v2.0.0). See
[REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md) and [STANDING_ORDERS.md](STANDING_ORDERS.md).

- **A brief** opens from its notification as a page to read: what the executive says first, then open problems and
  decisions, then the figures. A figure that Armada counted says so and opens the list it was counted from; a figure
  the executive gave is marked as its own. The desk shows the latest brief, and **Reports** lists it with the reports of
  the team, newest first.
- **Standing orders** are in **Organization > Standing Orders**, on the employee that holds them and under **Orders**. Each
  says where it stands, when it wakes next and what it waits for. **Pause**, **Resume** and **Wake now** ask
  first. An order is written and changed on the dashboard.
- **Wakes** say why each one started (its schedule, a person, a webhook, GitHub, something in Armada) and how it ended. Three
  or more quiet wakes in a row are one line, which opens. A wake opens to what it found, what came of it and its lineage.
- **When it wakes** on an employee says when it wakes next and why, or that nothing wakes it. **Wake it once** has it look at
  something once, later, with a note that says what for. The ones that wait are listed there; open one to cancel it. A row
  of the Org Chart says the next wake too.
- **Pinned notes** on an employee are the notes it always reads, each with who wrote it and when; a note that came from
  outside content says so. Notes are written on the dashboard.
- **Activity > Agent Acts** lists what employees did and whether a permission allowed it, a person approved it or it was refused.

**What came of a piece of work.** A lineage (an activity's **Lineages** tab, or the link on a card in Needs You) shows how
close it is to its limits (`Hop 5 of 8`), what it took so far or in all (time, missions, changes landed, decisions by people,
review rounds, tokens and cost) and how it ended, and what the reviewers found: each finding with
its file and line and, in a few words, what was done about it. A finding opens with the whole of it: what would settle
it, the answer, the commit, and who decided when two employees disagreed. Below are its disputes and the questions that
went up, with their answers. See [FEEDBACK.md](FEEDBACK.md).

**Hire requests and retune requests** arrive in **Needs You** like any other request of an employee. A hire request
shows who would be hired, under whom, with which duties, template and instructions, and the authority asked for. A
retune request shows the employee it changes, why, the change itself (each field before and after) and the findings it
cites, each marked as having happened again since or not. Approve and **Deny** (with an optional reason) work on the
phone. Changing a request before approving it is done on the dashboard: **Open on desktop to edit** opens Needs You
there.

Planning and refinement happen in conversations. On a backlog item, **Plan This** opens a conversation on its vessel
with a planning prompt, and **Refine** opens one with the employee that holds Specify (the built-in executive when no
employee does), which writes the item's summary, acceptance criteria, non-goals and rollout constraints. The old
address `/planning` opens Executives, and `/planning/<id>` the conversation that planning session became.

On a tablet (a window 600 dp and wider) the tabs and the menu drawer become the dashboard's sidebar, which lists the
same places as the drawer, and lists open their detail side by side.
Links work both ways: `armada://` links and pasted dashboard URLs (`https://admiral.example.com/dashboard/missions/msn_...`)
open the same screen in the app, and every screen can open its page on the web dashboard.

### Plans, artifacts and work without a repository

- **A plan that waits for review** shows its slices on its Needs You card and on its mission, above the buttons that answer
  it. One line sums them up ("1 of 3 slices does not fit"). Each slice then says who does it, on which captain, how large it
  is, and whether it **Fits**, is **Too large**, has no captain that can take it, or was not checked for size. A slice that
  does not fit says why and what to do about it; tap any slice for the same, who checks it and who chose it. A slice is
  given to someone else on the dashboard. See [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).
- **Artifacts** that a mission stored are listed on it and open in a viewer: Markdown, text, JSON, CSV tables and pictures.
  The viewer shows the first 100,000 characters or 200 rows, and nothing over 2 MiB of text or 20 MiB of picture. **Share**
  hands any file, whole, to another app. See [ARTIFACTS.md](ARTIFACTS.md).
- **A mission without a repository** says what it works on and has no branch, changes, checks or landing on its screen. Its
  text is under **Answer** and the files it stored are under **Artifacts**.

Nothing of this is set up on a phone: what size of task an employee takes, pipelines, tool servers and files to attach are
on the dashboard.

## Getting the app

- **iPhone and iPad:** [Armada AI on the App Store](https://apps.apple.com/us/app/armada-ai/id6840046585).
- **Android:** the app is in Google Play review. Until it is published there, install a build from the person who
  builds it for your organization (an internal-testing link or an APK).

You can also build the app yourself (see [Building and store submission](#building-and-store-submission)).

## Connecting to an Admiral

The first launch asks for a server. A device can keep several server profiles and switch between them in **Menu >
Servers**; each profile keeps its own sign-in.

### Direct (LAN or a public URL)

1. Enter the Admiral's URL, for example `http://192.168.1.20:7890` or `https://armada.example.com`.
2. Sign in with your email and password (the app looks up your tenant), with a one-time code, or with
   a personal token.
3. If the account has no password yet, which is so after a one-time code, the app asks you to choose one. On a 1.x server
   that still uses the default admin password it asks you to change it, and **Skip for now** is allowed after a
   confirmation.

Some acts on a 2.0 server, such as approving and allowing a request from now on, ask you to confirm that it is you.
At sign-in the Admiral gives the device a secret for this, which the app keeps behind Face ID, Touch ID, or a
fingerprint; confirming releases it, so you do not type the password. Without biometrics, or when the check is
cancelled, the app asks for the password. If no face or fingerprint is set up on the device any more, the app deletes
the secret without reading it and asks for the password. It keeps the proof in memory only. A sign-in with a personal token cannot do
these acts, and the message then says to sign in.

**Sign out** ends the session on the Admiral too, so its token stops working, and forgets the device's secret. When the
server cannot be reached, the app signs out on the phone and says that the session there stays open until it expires.

### Requests, freezes and tokens

- **A request card** says who asks, for what, why you are asked, what the executive recommends in its own words and
  what permission is missing; a permission that does not reach the act names the place by its name, as the server sends
  it. Its choices are **Approve**, **Deny** (with an optional reason the employee reads),
  **Approve and allow from now on** (shows exactly what the employee may then do without asking and where to take it
  back, and needs the confirmation above) and **Snooze** (an hour, four hours, until tomorrow, a week).
- **A question that went up** shows who asks, the question, what the employee needs you to know, and each option as a
  button, with the one it would choose marked **Recommended**. **Answer in words** takes an answer of your own.
- **A dispute** shows the finding, then both sides with what each points to, then four choices: the finding stands, it
  is dropped, the plan changes, or the specification changes. A reason is required, and both sides read it.
- **A limit that stopped work** says in one sentence what was reached. **Let it go on** releases the work, **Go on with
  a higher limit** raises the limit for this piece of work only, and **End this work** cancels what waits, after a
  confirmation. Work that runs for many days asks the same way whether it should go on.
- **Good to know** holds warnings such as a budget that is almost used. **Dismiss these notices** clears them.
- **A notification** of any of these opens that item first in Needs You (`/inbox?item=<id>`). When somebody answered it
  in the meantime, the page says so.
- **Every answer shows whether it was sent.** It is **Sending**, then **Sent**; when the connection breaks before the
  Admiral confirms, it reads **Not confirmed yet** and the app checks again every 10 seconds, when the connection
  returns and when the app comes back to the front, until it knows whether the answer arrived or did not (then
  **Not sent**, with **Retry**). An item that someone else answered says who and from where. **Your answers** in
  Needs You keeps the latest ones.
- **Freezes.** A banner shows while work is frozen and opens **Settings > Security > Guards**, the list of freezes with who placed
  each, why and what it holds, and **Release** for those allowed to release it. An executive's page has **Freeze**, a
  lineage has **Freeze** and **Close**.
- **Tokens.** **Settings > Access** shows each token and what it may do, and lets you take back approvals lent to it.
  A phone never shows a token itself: create, replace or reveal one in the dashboard on a computer.

The Admiral must be reachable from the phone:

- By default the Admiral listens on `localhost` only. Set `rest.hostname` to the machine's LAN address (or `*` for all
  interfaces) in `settings.json`, or put a TLS reverse proxy in front of it (see [OPERATIONS.md](OPERATIONS.md)).
- On macOS, allow incoming connections for the Admiral when the firewall asks.
- Plain `http://` works (on a LAN or through a public host name such as a dynamic DNS name), and the app warns
  about it on every such profile: the password and session token travel unencrypted. While you are signed in over
  `http://` a small **Not encrypted** mark stays in the header (in the sidebar on a tablet); tap it for what that
  exposes. Use `https://` for anything that leaves your network.

### Through Armada.Proxy (away from your network)

Choose **Armada.Proxy** when adding a server to reach an Admiral that is not directly reachable:

1. Enter the proxy's URL and its password. The app proves it knows the password with a challenge, so the password
   itself is not sent. Over `http://` that is not enough: someone who can watch the exchange can guess the password
   offline from the challenge and the proof (a fast, unsalted hash), and everything after it (the proxy session, your
   Admiral password and token) travels in plain text anyway. Use an `https://` proxy address.
2. Pick one of the Admirals connected to the proxy.
3. Sign in to that Admiral as usual.

When the proxy session ends (after 24 hours), the app asks only for the proxy password and returns to the same
Admiral. **Change Admiral** and **Sign out of Armada.Proxy** are on the sign-in screen. Setting up the proxy and
connecting an Admiral to it is described in [REMOTE_SERVER.md](REMOTE_SERVER.md).

### Which Admiral versions work

The app is made for an Admiral of the same major contract (`2.x`) and sends `X-Armada-Contract` on its requests, its
WebSocket, and the API Explorer.

| Admiral | What the app does |
|---|---|
| 2.x | Everything |
| 1.x | Requests (approve and deny), notifications, missions, and voyages work, under a banner that names the server's version; every other screen says **This screen needs a 2.0 Admiral** and links to [UPGRADING.md](UPGRADING.md) |
| 3.x or later | One screen that asks to update the app, with **Try again** and **Other servers** |

On a 1.x server the app differs in a few places from what this guide describes:

- The **Work** tab opens on the missions instead of Home, with the missions and voyages only.
- You sign in with email and password. One-time codes are new in 2.0, and the token field does not take a 1.x access token.
- Denying a proposal asks for no reason, and the notification switches are those that 1.x knows.
- Buttons that would open a screen that needs 2.0 are left out of the request cards.

The app reads the contract when it connects, when the connection comes back, and when it returns to the foreground, so
nothing has to be done on the phone after the server is updated. The 1.x mode lasts for the 2.0.x releases and goes in
the first 2.x minor after them: it is there so that a phone updated before its server can still answer a request.

## Face ID, Touch ID, and fingerprint

Two independent settings per server profile, both in **Menu > Preferences > Sign-in and security** (for the current
server) and in the server's edit form (**Menu > Servers**). They appear once Face ID, Touch ID, or a fingerprint is set
up on the device; the labels use the device's own method.

| Setting | What it does |
|---|---|
| **Saved password for Face ID sign-in** | Signs you in with Face ID after you sign out or your session expires, instead of typing the password |
| **Unlock with Face ID** | Locks the app while you stay signed in: asks for Face ID when Armada opens and after 5 minutes in the background (also while the server is unreachable, and before a stored session is resumed after an Armada.Proxy sign-in) |

Saving the password:

- On the password step of sign-in, turn on **Save password and use Face ID** (also offered for the Armada.Proxy
  password). It is saved only after the sign-in succeeds. If you sign in without it, the app asks once, **Use Face ID
  next time?**; **Not now** is remembered for that server.
- Next time, the sign-in screen shows **Sign in with Face ID** and asks right away when it opens (except right after
  you signed out yourself). Cancelling, or a failed scan, leaves the normal password form.
- If the server no longer accepts the saved password (it was changed elsewhere), the app removes it and asks for the
  password. Changing the password in the app updates the saved one.
- Adding a face or fingerprint on the device makes the saved password unreadable (by design); the app then forgets it
  and asks for the password once. Turning Face ID or the fingerprint off, or removing every face or fingerprint, does
  the same: the app deletes the saved password without reading it.
- You see one Face ID, Touch ID or fingerprint prompt, the phone's own, when the saved password or the elevation
  secret is read. The app reads neither while no face or fingerprint is set up.
- Sign-out keeps the saved password; the sign-out confirmation offers **Sign out and forget saved password**.
  **Forget saved password** is also in Preferences and the server form. Deleting a server, or changing its address or
  connection kind, deletes it.

## Push notifications

The Admiral can notify your phone about the things that need a person, the same items Needs You shows:

| Category | When | Who gets it |
|---|---|---|
| Employee request | An employee asks for approval (`proposal`) | The executive's owner and approvers |
| Question, dispute or limit | An executive asks you in a conversation (kind `question`), an employee's question went up to you (kind `escalation`), two employees disagree and you decide (`dispute`), a limit stopped work (`guard_freeze`), or long work asks whether to go on (`lineage_renewal`). They share the switch of employee requests | The executive's owner and approvers |
| CLI permission | A captain asks to use a tool | The owner and the tenant's admins |
| Mission review | A mission is waiting for review | The owner and the tenant's admins |
| Deployment approval | A deployment is waiting for approval | The owner and the tenant's admins |
| Mission failed, landing failed, captain stalled, voyage finished | As named | The owner (the tenant's admins when there is no active owner) |
| Mission tiered up | A mission moved to the next captain on its employee's tier-up ladder (one per tier-up; category `MissionTieredUp`, kind `tiered_up`) | The owner (the tenant's admins when there is no active owner) |
| Recovery exhausted | A failed mission used up its rescue attempts and needs a person (one per recovery incident) | The owner and the tenant's admins |
| Runtime login | A login signed out or expired (kind `login_signed_out`, once until it verifies again), or its automatic renewal failed twice in a row (kind `login_renewal_failed`) | The login's owner and the tenant's admins |
| Release approval | A release waits for its version, or a withdrawal for a yes or no (category `ReleaseApproval`) | Whoever started it and the tenant's admins |
| Release result | A release was published (`release_published`), or failed or stopped until a person acts (`release_failed`); category `ReleaseResult` | Whoever started it (the tenant's admins when there is no active owner) |
| Registry key | The key of a registry has three days left, expired or was refused (category `KeyExpiry`) | The tenant's admins |
| Executive brief | An executive filed its brief (category `Brief`, kind `brief`) | The executive's owner |
| Wake needs you | A standing order's wake ended in Attention or Escalated (category `WakeAttention`, kind `wake_attention`), or an order was paused after failures (`standing_order_paused`) | The executive's owner |

- A brief's notification opens the brief, and a wake's opens the standing order that waits for you.
- **An item answered elsewhere leaves this phone.** When someone answers on another device, the Admiral sends a silent
  message and the app takes the notification off the screen. A phone does not wake a closed app for that message, so a
  notification that is still there when you return is taken away as soon as the app has read Needs You again.
- Tier-up and recovery-exhausted notifications open the mission; runtime login notifications open the login
  (`/captains/logins/<id>`, the payload's `entityId` is the login id). Expiry warnings are not pushed; they stay in the
  event log and the notification center.
- **Two settings in Menu > Preferences decide what you see**, and the screen says which is which:
  - **What is sent to you** applies to you on every phone and tablet. For requests, problems and notices you choose **Push to
    my phone now**, **Wait for the next brief** or **Only show it in Armada**, and may make an exception for one kind
    of item. **Quiet hours** (from, until, time zone) hold everything back; **Let requests through** still delivers the
    requests that wait for your answer. What is held back waits in Needs You. See
    [NOTIFICATIONS.md](NOTIFICATIONS.md#delivery-preferences).
  - **What this phone shows** has a switch for each category, on by default for a newly registered device. A switch that
    is off hides the category here; your other devices still get it.
- The app asks for permission once after sign-in (or from **Menu > Preferences**), never at launch.
- Each signed-in server registers the device separately. Preferences shows whether this device receives
  notifications from the current server, a switch for each category, and **Send a test notification**.
- Tapping a notification opens the matching screen. Employee requests and CLI permission requests carry **Approve** and
  **Deny** buttons, which require an unlocked device. **Deny** is sent at once (after Face ID, Touch ID, or a
  fingerprint when biometric unlock is on for the profile). **Approve** never decides from the notification, whose
  text is only a short summary (a long command is cut): it opens the app to the full request (the whole command or
  the request's arguments, who asked, where) with the request card's choices, and you approve there. After either
  button the app shows whether the answer was sent, as above.
- Only a notification that names a device this app registered with that server can approve or deny anything; any
  other notification just opens its (validated) link.
- The app icon badge is your number of pending approvals.
- Notification text is short (titles up to 64 characters, bodies up to 178) and passes the Admiral's secret
  redactor, but it is not content-free: it names missions, voyages, captains, and tools, and a CLI permission
  request includes the start of the command (at most 60 characters). It travels through the Expo Push Service and
  Apple or Google and shows on the lock screen; to keep it off the lock screen, set notification previews to "When
  Unlocked" (iOS) or hide sensitive content on the lock screen (Android). It never contains diffs, failure details,
  or full tool input.

Notifications are delivered through the Expo Push Service, which relays to Apple (APNs) and Google (FCM), so they
also work when the app reaches the Admiral through Armada.Proxy. The Admiral needs outbound HTTPS access to
`exp.host`.

### Admiral settings

Push is on by default. The `push` section of `settings.json` (also in the dashboard under **Settings > Server** and
in `GET`/`PUT /api/v1/settings`):

| Setting | Default | Meaning |
|---|---|---|
| `enabled` | `true` | Send push notifications at all |
| `expoAccessToken` | none | Only needed when "enhanced push security" is turned on for the Expo project; redacted on reads |
| `categories` | all | The categories a newly registered device receives |
| `maxPerUserPerMinute` | `20` | Per-user rate limit |
| `dedupeWindowSeconds` | `300` | Identical notifications within the window are sent once |
| `maxDevicesPerUser` | `10` | Active devices per user; registering one more deactivates that user's least recently seen device |

For production, turn on **enhanced push security** for the Expo project and set `expoAccessToken`: without it,
anyone who learns a device's Expo push token can send that device notifications that look like the Admiral's (the
app never acts on one that does not name a device it registered, but it can still be shown). A phone's push token
belongs to one user at a time: when another account registers the same phone, the previous registration is deleted
and the new one gets a new device id.

A release that waits for its version is decided from its card in Needs You: the proposed number and the alternatives (or one
you type), what changed, where the packages go, and what cannot be undone. Approving always asks for a fresh biometric
check (the password when the device has none enrolled), and never works from the notification itself. The release page shows
every step and package, why a release stopped, and lets an administrator try again, go on, stop or ask for a withdrawal.
Keys are never typed or shown on a phone; registries, grants and release settings are on the dashboard.

Three categories belong to publishing: `ReleaseApproval` when a version or a withdrawal waits for a person, `ReleaseResult` when
a release is published, fails or stops until a person acts, and `KeyExpiry` when a registry key has three days left, expired or
was refused. A dry run sends nothing. None of them can be answered from the lock screen.

The device API (`/api/v1/push/devices`) and the payload format are documented in
[REST_API.md](REST_API.md#push-notifications).

## Security

- Admiral and proxy session tokens are kept in the platform's secure storage (iOS Keychain, Android Keystore), never
  in plain preferences. Biometric unlock can be required per profile.
- A saved password (email, tenant, and password, per profile) is stored only in a Keychain item bound to the device's
  current biometric set (this device only, never backed up, removed if the device passcode is removed) or, on Android,
  encrypted with a Keystore key that requires biometric authentication for each use. Reading it needs Face ID,
  Touch ID, or a fingerprint; the device passcode is not accepted. It is never written to preferences or logs. The
  elevation secret of a session is stored the same way. The app reads either item only while strong biometrics are
  enrolled (the read then shows the phone's own prompt), deletes it unread when none are, saves only when they are,
  and saves an item from an earlier build again under these options after a successful read (or deletes it).
- Notification taps and deep links are validated before they navigate: only known app routes and Armada-shaped
  ids are accepted, and an Approve or Deny on a notification is only sent for a device this app registered with
  that server.
- Signing out removes this device's push registration from the server. If the server cannot be reached then (or
  the session had already expired), the device is remembered as retired: its notifications are no longer shown while
  the app is open or acted on, and the removal is retried the next time you sign in to that server. Notifications
  delivered while the app is closed can still appear until then.
- Push device tokens are masked in every API response; a device is managed by its owner, the tenant's admins, and
  global admins, and deleting a user or tenant deletes its devices.
- Admin-only screens follow the same role rules as the dashboard; secrets such as stored credentials and
  `expoAccessToken` are never shown in full.
- Biometric unlock is an app lock, not hardware-bound encryption of the session: session tokens are stored with
  "after first unlock, this device only" protection (so push cleanup can run in the background), and the app asks
  for Face ID, Touch ID, or a fingerprint before it uses them. On a jailbroken, rooted, or instrumented device the
  stored tokens can be read without it.
- While the app is not in the foreground it is covered by a plain screen, so the app switcher (iOS) and Recents
  (Android) show no conversation, code, or log. On Android the Recents thumbnail can be taken before the cover is
  drawn; the app does not set FLAG_SECURE, because that would also block your own screenshots and screen sharing.
- The notification center's history is kept per server profile and user, is never shown to another user or for
  another server, and is deleted when you sign out or remove the profile.
- Links from the server (pull requests, advisories, an objective's source link, links in captain replies) open
  outside the app only when they are `http://` or `https://` (no other app schemes, no `user@host` addresses); links in
  captain replies and objective source links first show the destination host and ask before leaving the app.
- Armada.Proxy sessions are kept only in secure storage: the app logs in to the proxy without a cookie and never
  sends or stores cookies for the proxy.

## Building and store submission

Store reviewers and screenshots use a demo Admiral with fictional content; see [DEMO_ADMIRAL.md](DEMO_ADMIRAL.md).

Builds are made with Expo Application Services (EAS) from `src/Armada.Mobile`. `eas.json` has four profiles:
`development` (simulator builds and an Android APK), `development-device` (a physical iPhone), `preview` (a store
build for TestFlight and Play internal testing), and `production` (a store build for App Store review and Google
Play). Store profiles take their build numbers from EAS remote versioning (`autoIncrement`); the version comes from
`app.config.ts` (with `extra.releaseVersion` for display).

The bundle id and Android package are `ai.latticetech.armada`. One-time setup by the maintainer who publishes the
app:

1. **Expo project.** Run `npx eas-cli login` and `npx eas-cli init` in `src/Armada.Mobile`, then set
   `ARMADA_MOBILE_EAS_OWNER` and `ARMADA_MOBILE_EAS_PROJECT_ID` (shell and EAS variables). Without a project id the
   app works but cannot receive push notifications.
2. **Apple.** An Apple Developer Program membership, an App Store Connect app record for the bundle id, and an APNs
   auth key (`.p8`). Attach the key with `npx eas-cli credentials` (iOS, Push Notifications). Supply the App Store
   Connect app id and team id for `submit` at submission time (the committed `eas.json` holds placeholders).
3. **Google.** A Firebase project with an Android app for the bundle id: put its `google-services.json` in
   `src/Armada.Mobile` (ignored by git; EAS builds read the `GOOGLE_SERVICES_JSON` file variable) and upload the FCM
   V1 service account key with `npx eas-cli credentials` (Android, FCM V1). For Play submission, a Play Console app
   and a service account key at `src/Armada.Mobile/secrets/google-play-service-account.json` (ignored by git). Both
   submit profiles send to the internal track as a draft.

To build for your own iPhone under a free personal Apple team, set `ARMADA_MOBILE_LOCAL_TEAM_ID`: the build uses
`ai.latticetech.armada.dev` and leaves out push and associated domains.

Then:

```bash
cd src/Armada.Mobile
npx eas-cli build --profile preview --platform all      # store builds for testers
npx eas-cli build --profile production --platform all   # store builds
npx eas-cli submit --profile preview --platform ios         # to App Store Connect / TestFlight
npx eas-cli submit --profile preview --platform android     # to the Play internal track (draft)
```

The iOS profiles in `eas.json` pin the EAS build image to `macos-tahoe-26.6-xcode-27.2`. Left to `auto`, Expo SDK 57
builds on Xcode 26.6 (iOS 26.5 SDK), and App Store Connect warns (ITMS-90725) that from April 2027 uploads need the
iOS 27 SDK. Xcode 27 builds launch on iOS 27 only with the UIKit scene life cycle, which
`plugins/withSceneLifecycle.js` provides until the app moves to an SDK whose template does it.

To run the app on your own phone from a Mac without EAS: connect it with USB, turn on Developer Mode (iOS) or USB
debugging (Android), and run `npx expo run:ios --device` or `npx expo run:android --device`. On iOS this needs an
Apple ID signed in to Xcode (**Settings > Accounts**); with a free Apple ID the build expires after 7 days and push
notifications are not available.

## Troubleshooting

| Symptom | Check |
|---|---|
| "Server unreachable" | The phone and the Admiral are on the same network, `rest.hostname` is not `localhost`, the firewall allows the port, and the URL includes the port |
| No notifications | Preferences says the device receives notifications from this server; the category switch is on; iOS or Android notification permission is granted; `push.enabled` is true; the Admiral can reach `exp.host`; the build has an EAS project id |
| Approve or Deny on a notification does nothing | Unlock the device; complete the biometric prompt; the notification must come from a server this app is signed in to. Approve opens the request for you to approve in the app; if the request was already decided the app says so |
| Asked for the proxy password again | The 24-hour proxy session ended; the Admiral sign-in is kept |
| **Sign in with Face ID** is gone and the app asks for the password | A face or fingerprint was added on the device, or the server rejected the saved password; sign in once with the switch on to save it again |
| No **Save password and use Face ID** switch | Set up Face ID, Touch ID, or a strong (class 3) fingerprint on the device; Android face unlock that is not class 3 cannot protect a keystore key |
| A reply in a conversation says the CLI "is not installed on the Admiral host" | The Admiral (for example a Docker image) has no agent CLI. Connect a Harbor on a machine where the CLI and its login live: conversation turns then run there (see [CAPTAINS.md](CAPTAINS.md#where-interactive-turns-run)) |
| A reply in a conversation says a Harbor "is paired but not connected" | `requireHarborForLaunch` is on and the Harbor that can run the captain has no link. If the reply says that Armada waited, try again in a moment; otherwise open Harbor on that computer |
| A reply in a conversation says the captain "reached the 15 min turn limit" | The turn ran past `executives.turnTimeoutMinutes`. The error shows how long it ran and the tool calls it made first; when it made any, open the work they started (a dispatch may already be running) before asking again, so nothing runs twice |
| A reply in a conversation says "No Harbor is paired with your account" | `requireHarborForLaunch` is on and you have no Harbor. Open Harbor on the computer that runs your agents and pair it, signed in as yourself |

## Runtime logins

A runtime login is one vendor account for one harness on one host (see [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md)). The
app shows them, checks them, and lets you choose which one runs your work. It does not create them: signing in to a
vendor account happens in a terminal on the login's host, and logins are added from the dashboard's Logins tab, with
`armada runtime-login add`, or in Harbor. A login appears in the app as soon as it exists.

- **Captains > Logins** lists every login you can see. The account email (or the login name) is the most prominent
  text of a row, then the harness, the host (Admiral host or the Harbor's name), and how many captains run as it.
  The status is a badge with a word (Signed in, Not verified, Signed out, Expired, Host unreachable, Check failed,
  and Inactive for a drained login), never color alone. Two bars show how much of the five-hour and weekly limits is
  left, each with its reset time, and when usage was last checked; an API key login says it has no plan limits. Search
  by name and filter by harness, host, and status (the filters run on the server). With no logins the tab says where
  to add one; when loading fails it shows the error and **Retry**. On a tablet the login opens beside the list.
- **A login's page** (`/captains/logins/:id`) shows the account, harness and host, status, plan, and what to do when
  it needs attention (signed out, expired, unreachable, a sign-in expiring soon, automatic renewal failing). Tenant
  administrators get **Verify** (checks the login on its host now; it can take up to a minute), **Drain** or
  **Activate**, and the **Sign-in command**: the exact command for the host, one choice per shell with the host's own
  shell first, with **Copy command** and **Copy directory**. Armada never runs it; paste it into a terminal on that
  host, finish the vendor's sign-in, then Verify. The section opens by itself while the login is not signed in.
  An API key login shows only the key's last four characters; **Set API key** takes a new key in a hidden field,
  sends it once to the login's host, and shows only the new preview afterward. The page also lists the usage, every
  field of the record, the captains that run as it, and **View JSON** (which never contains a credential). Other
  users see the same page without the actions, with a note to ask a tenant administrator.
- **The captain form** has a **Login** field for harness runtimes: **Host default login** (whatever the host user is
  signed into, as before 1.6.0) or a login of the captain's runtime, each with its host and status. A login that keeps
  captains from running shows a warning and **Fix the login**. The captain's page shows the login it runs as.
- **Who runs it.** Dispatch, Create Voyage (for every mission, and optionally per mission), and a conversation's
  `/dispatch` form choose a captain target: **Automatic** (the usual routing), **This captain**, **Any captain on a
  login**, **Any captain of a runtime** (optionally one model), or **Lowest usage of a runtime** (the captain whose
  login has the most allowance left). **Strict** starts on for the login and runtime choices, so "any Claude Code"
  waits for a Claude Code captain instead of running elsewhere. A live preview under the choice says who would run
  the work now, as which account, how much of the limit is left, and the runner-up; or why it would wait, with a
  button to the screen that fixes it.
- **Employee priorities** can match one **Captain** and one **Login** (with runtime, model, endpoint, and tier, all of
  which must match), show how many active captains each entry matches today, and set the employee's **Selection
  strategy** (Server setting, First available, Lowest usage, or Use one login up first).
- **Mission detail** explains a captain choice: what the work asked for and where that came from (the mission,
  voyage, stage, employee, or server), the strategy, the login it runs as with its band and remaining allowance (tap
  to open the login), and the routing step that matched. Candidates show the login each runs as and why it lost. A
  Pending mission held by a login (signed out, at its concurrency limit, cooling down, no captain bound, a Harbor too
  old, the login unusable on its host) says so with the step that clears it.
- **Voyage detail** shows the voyage's captain assignments (any captain on a login, any or lowest usage of a runtime,
  a captain) and its default target, reading the assignment rows first and the older JSON field only when a voyage
  has none.
- **Settings > Server > Runtime Logins** (administrators) edits how often logins are verified and their usage read,
  the check timeout, the expiry warning, idle renewal, how account emails are shown (full or masked), the managed
  login directory, API keys at launch, and the Antigravity version gate.

A login that signs out or expires, or whose automatic renewal fails twice in a row, adds an entry to the notification
center and a toast while the app is connected (the `login.changed` and `login.renewal_failed` events); the entry opens
the login. While the app is closed the same two events arrive as push notifications in the `RuntimeLogin` category
(kinds `login_signed_out` and `login_renewal_failed`, carrying the login id), which open the login; see
[Push notifications](#push-notifications).

## Insights on the phone

The phone has the numbers a person acts on, not the whole [Insights](INSIGHTS.md) hub. They are the API's own numbers in its own
words, so they read the same as on the dashboard. A number that is unknown says why, and is never shown as zero.

- **Home** and the top of **Needs You**: how often people had to act in the last seven days against the seven before, and the item
  that has waited the longest. Tap it to open it first in Needs You.
- **Organization > Org Chart**: the health of the last seven days, and the first-pass rate of each employee.
- **An employee**: its scorecard of the last 30 days. **A lineage**: what it took.
- **Activity > Account Limits**: where the allowance went, which window runs out first, and the time that work waited for a seat.
- **Activity > Token Usage**: tokens and API-equivalent cost by employee for 7 or 30 whole days, which **Share as CSV** sends on.

A link to Insights, as in a report or the weekly digest, opens the screen above that shows those numbers.

## Employee routing configuration

The **Definition** tab of an employee has its captain priorities: an ordered list of entries, each matching on runtime,
model, Mux endpoint and minimum tier. Add, remove and reorder entries; they are separate from the employee's duties.
Choose whether a busy entry lets work fall to a lower one, and whether work waits or takes any eligible captain when
every entry is used up. A first entry set to wait always waits. Saving an empty list goes back to the routing an employee
has without priorities, and duplicating an employee keeps its list. See
[CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md).

**Activity > Token Usage** and Harbor Charts also have a token calendar (in UTC). Choose 31, 90 or 365 days and total,
input, output or cached tokens, scroll sideways, and tap a day for its exact counts. The calendar's summary marks
synthetic records.
