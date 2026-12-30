# Dashboard navigation and breadcrumbs

## The sidebar

The sidebar starts with the agents, because in 2.0 people run an organization of them:

| Entry | What it holds |
|---|---|
| Dashboard | The overview |
| Executives | The agents people talk to, in conversations |
| Needs You | Everything that waits for a person: proposals, escalations, reviews, failures |
| **AGENTS** | Organization (org chart, employees, directory, templates, standing orders, peers), Captains (logins, model profiles, reliability, docks, battery packs) |
| **WORK** | Dispatch (with the Backlog), Missions (voyages, merge queue, feedback, black box), Fleet Actions, Delivery, Vessels (fleets, health, workspace) |
| **INSIGHTS** | Insights, Activity (requests, events, usage, agent acts, tasks, lineages) |
| **SETUP** | Configuration (pipelines, skills, prompts, playbooks, profiles, endpoints, harbors, memory, tool servers), Settings (five tabs: Server; Access with users and tenants; Security with the vault, CLI tool permissions, auto-approve and guards; Integrations with chat, notifications and outside agents; Diagnostics with the checks and storage), API Explorer |

Every page is reached from exactly one entry, as the entry itself or as a tab of its hub. The command palette (Cmd-K or
Ctrl-K) also finds the tabs people look for by name, such as Freezes, Standing Orders, Lineages, Auto-approve, Pipelines and
Fleets. `lib/navModel.ts` holds this model once; the phone app, the TUI and the VS Code Manage view show the same entries
in the same order, and their tests compare them with it.

A tab strip shows peer views of one thing, and the open tab is in the address (`?tab=`, or `?source=` on Activity and
`&view=` for a strip inside a tab), so back, refresh and links keep it. Clicking through the sidebar and the tabs moves
nothing around: the content pane keeps room for its scrollbar, the active entry is marked without changing its size, and
a line or a tab that loads late keeps its place until it arrives.

The dashboard layout owns one breadcrumb position above the routed page. Every signed-in route uses it, including loading, error, and not-found views. The shared renderer owns the HTML, accessibility attributes, separators, and CSS. Pages supply labels and links; they do not render or style their own breadcrumb navigation.

## Components

- `src/Armada.Dashboard/src/components/shared/Breadcrumbs.tsx` is the reusable component. Inside the dashboard provider it registers a page's trail; outside the provider it renders the same shared markup directly.
- `PageHeader` accepts `breadcrumb` items and delegates to `Breadcrumbs`.
- `DashboardBreadcrumbProvider` owns route-scoped registrations. Navigating by pathname, query, or hash clears the previous route's trail. Detail registrations take precedence over enclosing hub tabs, and closing a detail restores the hub trail.
- `DashboardBreadcrumbs` renders once in `Layout`. Page-loading Suspense boundaries live below it so lazy loading cannot replace the navigation shell.
- `lib/dashboardNavigation.ts` defines route fallbacks, hub/tab ancestry, and canonical collection links. Every trail starts at Dashboard. Collection links go directly to the owning hub tab, rather than through retired list routes. Loaded entity names replace fallback IDs through page registration.
- Every dialog, drawer and viewer closes with the X in its upper right, `components/shared/CloseButton.tsx` (its accessible
  name is Close). `DialogShell` draws it in its header, and an older `.modal` dialog puts its heading in `ModalHeader`, which
  adds the X at the right of the heading row. No dialog has a Close button with words: forms and confirmations keep Cancel,
  and Escape still closes a dialog. `NoWordedCloseButton.test.ts` fails when one comes back.
- Shared `Tabs` registers the actual selected, visible outer tab. A bookmarked admin-only or unknown tab therefore shows the same fallback tab in the breadcrumb and the page.

For example, a captain evaluation uses `Dashboard > Captains > {captain name} > Evaluations > {run}`. The captain and filtered evaluations list are links. An employee uses `Dashboard > Organization > Employees > {name}`. Vessel history uses `Dashboard > Vessels > {vessel name} > History`.

## The Organization hub

A tenant whose built-in employees are not in [the company structure](EMPLOYEES.md#the-company-structure) yet shows a notice above the
tabs to its admins: **Show the changes** lists them and **Reorganize** makes them.

Organization is the first entry of the AGENTS section, above Captains. It is where the employees live: who they are, whom
they report to, and what each may be asked to do. Its tabs are Org Chart (`/organization?tab=chart`, the default),
Employees (`/organization?tab=employees`), Directory (`/organization?tab=directory`), Templates
(`/organization?tab=templates`), Standing Orders (`/organization?tab=orders`, see below) and Peers
(`/organization?tab=peers`). An employee opens at `/employees/{id}` with the groups Overview, Definition, Agent
Card, Permissions, Activity and History (`?tab=overview`, `definition`, `agent-card`, `authority`, `activity`,
`history`) and the trail `Dashboard > Organization > Employees > {name}`. The address holds the employee's ID, so it
survives a rename. A template opens at `/employee-templates/{id}` with the trail
`Dashboard > Organization > Templates > {title}`.

The Org Chart is the working view. It has two views, Chart (the default) and Outline, and the choice is kept in the browser.
The chart is a classic top-down org chart. Each employee is a card (initials, name, its title when that differs from the
name, its duties, when it wakes next if something is scheduled, and one status: Idle, Working while a mission of its runs,
Needs attention when there is advice about it or its report is poor, Frozen or Retired). Its direct reports sit in one row
below it, joined by a stem, a bar and a stem to each report. The button under a manager's card opens or closes its team and,
closed, says how many are below it ("+5"). The top two levels are open at first; Expand all and Collapse all open or close
every team, and the teams you open stay open after a refresh (they are kept in the browser and shared with the outline). A
team always stays one row, however wide: a second row would need a second kind of line and would read as another level.
The chart sits on a canvas of fixed height that scrolls both ways: drag the background to pan, use the wheel or the trackpad
to scroll, and its toolbar (or Ctrl or Cmd with the wheel) to zoom in, zoom out, go back to the actual size or fit the
whole chart in the window. On the first visit (before you choose a zoom) and after Expand all or Collapse all the chart is
framed: fitted when it is still readable at 60% or more (never above the actual size), otherwise kept at the actual size
with the top in sight and the roots centered (the first root, when the roots spread wider than the window). Opening a team
keeps its manager's card where it was on screen, and scrolls only when the new row would be entirely out of sight.
Opening or closing a team moves nothing outside the canvas. The chart is a tree for the keyboard
and a screen reader: the arrow keys move between the cards as they stand (up to the manager, down to the first report,
left and right along the level), Enter opens the employee; Space, + and - open and close its team; and `M` moves it.
The chart is one Tab stop: Tab goes from the chosen card to its menu and then to the bar at the foot, not through every
card's menu. A screen reader hears each card's name, its title and its status.
Clicking a card opens the employee. The outline is the same tree as an indented list: up and down move, left and right
close and open a team. Below 769 pixels (a phone) the page shows the outline whatever was chosen.

A bar at the foot of either view tells where the chosen employee came from ("Hired by VP Product on 12 March, directed
by Ada Park") and what its advice means, with Hire under it, Move to... and Retire; a card has them in its menu too.
Move to... (also the `M` key and the employee's action menu) previews the move and lists the permissions the employee
would lose before it confirms; dragging a card onto another opens the same dialog. Hire, here and on a template, shows what the hire
would do before it is sent. Retire is the same previewed dialog everywhere: it shows who takes over the reports, the open
work and what stops, and a retired employee's page offers Bring back. Export and Apply a manifest sit above the chart; an
apply shows what would change first. Definition holds the skills, Agent Card holds the generated card, what was written
over it, what to improve and the JSON, Permissions says which items came from an approval card, which were never used and
what the employee could pass down, and History lists the trials beside the revisions. A revision shows who changed it, who
asked for it, the reason and a line by line diff. Talk on an employee without an office starts a conversation with it.
Hire and retune requests open in Needs You with the proposed definition and, for a retune, the diff.

A new executive is created at `/executives/new`, which the Employees tab links to. The form shows beside it what the
choices mean, and the Permissions group of the employee's page shows the same for an employee that exists.

Employees take the place of the personas of 1.x, and the Configuration hub no longer has a Personas tab. Wherever a
screen names an employee that did some work it links to this page and shows the duty the work ran with.

## Executives, freezes and lineages

Executives stands outside every section, at the place 1.x called Ask Armada, and Needs You follows it. `/executives` opens the executive the person opened last
in this browser, or the built-in one, and keeps the query, so `/executives?prompt=...` still fills in a first message.
An executive is `/executives/{id}` with the tabs Conversations (the default), Desk, Standing Orders, Reports and Members
(`?tab=desk`, `orders`, `reports`, `members`), a switcher for the executive, and links to its employee page and to `/executives/new`. A conversation is
`/conversations/{id}`; it stays on screen while the address changes. The trail is
`Dashboard > Executives > {name}`, followed by the tab or nothing for a conversation.

The Desk shows the requests that wait for the executive's people, what its organization works on, its team and the
freezes that hold its work. A request, wherever it is shown (a conversation, the Desk, the Inbox, CLI Tool
Permissions), is one card that says who asks, for what, why this person is asked, what the executive recommends and
what is missing (Why it asks names the place a permission does not reach, by the name the server sends), with the choices
Approve, Deny (with an optional reason), Approve and allow from now on, and Snooze.

While anything is frozen a banner stands above every page, with the way to the Freezes list
(`/server?tab=security&part=guards`) and, for a person who may, Release. Activity gains Agent Acts
(`/activity?source=agent-acts`, filtered by `employee` and `lineage`) and Lineages (`/activity?source=lineages`); a
lineage opens at `/lineages/{id}` with the trail `Dashboard > Activity > Lineages > {id}`. The Credentials tab of
Settings is Access (`/server?tab=access`); `?tab=credentials` still opens it.

## Insights

Insights (`/insights`, the first entry of INSIGHTS, above Activity) says how the organization does and what it takes from a person. Its tabs are Overview,
Attention, Organization, People, Feedback, Guards, Wakes, A2A, Publishing and Capacity (`?tab=`). Feedback, Guards, Wakes, A2A
and Publishing stay hidden until they have data; an address that names one opens it anyway. The range and the filters are in the
address too, so a link opens the same numbers. [INSIGHTS.md](INSIGHTS.md#in-the-dashboard) describes the page.

The same numbers stand where the work is:

- **Home** has cards for attention this week against last week and for how work passes its first review, with who needs a look.
  Frozen work and keys that expire in the next 90 days get a card only when there are any.
- **A lineage** (`/lineages/{id}`) starts with how it ended, who worked on it, what landed and what it cost, and then draws who
  worked when: a bar for each mission and answer, a mark for a limit and for what a person did, and a number where the work was
  handed over. The findings, the limits and the list of every step follow, and Trace opens its trace where one is configured.
- **Token Usage** (`/activity?source=tokens`) adds tokens by employee and by team, counted in whole days. It says which of the
  page's filters they do not know.
- **A revision of an employee** (the History group) compares the work before and after it and says whether it helped. Compare
  with picks an earlier revision.

## Standing orders, triggers, reports and notifications

Standing Orders is a tab of Organization, for everybody's orders, and of each executive's office
(`/executives/{id}?tab=orders`), for that executive's. Inside it are Orders, Triggers (`&view=triggers`) and One-time wakes
(`&view=once`), where an employee is woken once, later, and a waiting wake is cancelled. The list
shows each order's schedule, its next wake and a strip of its recent outcomes, in which a quiet wake is only a dot.

| Page | Address | Trail |
|---|---|---|
| A standing order | `/standing-orders/{id}` | `Dashboard > Organization > Standing Orders > {title}` |
| One wake | `/wakes/{id}` | `Dashboard > Organization > Standing Orders > {title} > {time}` |
| A trigger | `/triggers/{id}` | `Dashboard > Organization > Standing Orders > {name}` |

The page of an order says when it wakes next, why then, and which triggers can wake it sooner. Below that are the recent
outcomes, the wait between wakes over time, the order itself, every wake, and every change with what it changed. The page
of a trigger has the webhook address, the steps to take on GitHub, Test and the log of what arrived. The signing secret is
shown once, when the trigger is made or the secret is replaced. Test first shows what would start and what the employee
would read, and fires only when asked.

An executive's office also has Reports (`?tab=reports`): the latest brief in full and the list of its reports or its
team's. `&report={id}` opens one. Each number in a report opens its source, and one that names no source says so. Home
shows the latest brief of each executive. The Desk shows how the executive's work goes, why, and its recent wakes.

The Activity group of an employee's page has Acts, Incoming and Memory (`?tab=activity&view=acts`, `incoming`,
`memory`). Incoming lists what others sent the employee. Memory shows first the pinned notes that the employee has in
front of it, with who wrote each and whether it is trusted, and then every note it can read.

Settings > Integrations > Notifications (`/server?tab=integrations&part=notifications`) holds what is pushed to the person who is signed in, their quiet
hours and, for an administrator of the tenant, the notification endpoints with their delivery log.

Publishing has these places. Settings > Security > Vault (`/server?tab=security&part=vault`, `&secret={id}` opens one) holds the secrets and who
receives each; the Permissions group of an employee shows its own. Delivery > Registries (`/delivery?tab=registries`,
`/registries/{id}`) holds where packages are published and the tools of each computer. A release (`/releases/{id}`) shows
its pipeline, a vessel's page has Ready To Publish and Release Settings (`/vessels/{id}#release-settings`), and a fleet's
page shows what its repositories use of each other. Outward posts are `/activity?source=agent-acts&acts=posts`.

Two addresses take filters, so that a number in a brief or a push opens what it counted: Needs You
(`/inbox?tier=Decision`, or `kind=`) and Agent Acts (`/activity?source=agent-acts`, with `employee`, `lineage`,
`decision` and `createdAfter`). The page says that it is filtered and offers Show all.

## Plans, artifacts, tool servers and work without a repository

| Page | Address | Trail |
|---|---|---|
| One artifact | `/artifacts/{id}` | `Dashboard > Missions > {name}` |
| Tool Servers | `/configuration?tab=tool-servers` | `Dashboard > Configuration > Tool Servers` |
| One tool server | `/tool-servers/{id}` | `Dashboard > Configuration > Tool Servers > {name}` |
| Compose a pipeline | `/pipelines/compose` | `Dashboard > Configuration > Pipelines > Compose` |
| A scratch directory | `/workspace/scratch/{id}` | `Dashboard > Vessels > Workspace > Scratch directory` |

The page of a Plan stage shows its plan as a table with one row for each slice: who does it, on what captain and at
which lowest tier, the expected size, who checks it, and a fit mark. Hovering the mark says why it fits or not; pressing
it keeps the explanation on the page, and a slice that stops the plan is open from the start. While the plan waits for
review an administrator can press Change... on a row. The fit is checked again on saving.

The Definition group of an employee's page says how large a task the employee may get: the limits a person set beside
what its finished work shows, with how many pieces of work that rests on, and Use this to take the measured limit. Below
it are its tool servers. Give a tool server says, before it is given, in which runs the server is left out.

Dispatch asks first where the work runs: a repository, files without a repository, or just an answer. For the last two
it asks for no vessel, branch, pipeline or landing, and opens the mission, whose page starts with the answer and the
artifacts. Artifacts also appear on a conversation and a lineage. The Workspace tab lists scratch directories under the
vessels, and one opens in the same file browser.

## The flow of a mission

A mission page (`/missions/{id}`) starts with Flow, a flowchart of the whole journey of the work, whichever stage you open;
that stage has a blue ring. Flow in a row's action menu of the Missions list opens it (`/missions/{id}#flow`).

- **Reading it.** From left to right (top to bottom on a phone): who asked, one card for each run of each stage, and the result.
  A card has the employee, its duty, status, captain and model, time, tokens and cost. An arrow says what was handed over:
  a plan, a commit, a verdict, findings or artifacts. A dashed orange arrow is work that came back or ran again: a rework, a
  stronger captain, a retry or a rescue. A dashed card has not started. Parent and child missions are small cards that open
  their own flow.
- **The numbers** above it are for the whole journey, and stages that overlap count once. The bars below show per stage when a
  captain worked and when the stage waited. "Not recorded" is never a zero, and `~` marks tokens that were estimated.
- **Details.** Select a card, an arrow or a bar to open its details in a dialog that takes 95% of the window: inputs and output
  in two tall columns, telemetry and result beside them (stacked on a narrow window, one column on a phone). The
  instructions, the diff and the log are read only when you press their button, and open on top of it; Escape closes the
  top one. The address keeps the selected step (`?step=`), so a link opens the same dialog. Briefs and summaries are drawn
  as markdown. Each section has the copy control in its upper right: it copies the section as text, with the brief and the
  summary as they were written (markdown included). Log, in Telemetry, opens the run's log with its own copy control.
- **Moving.** Drag the background to pan; zoom with the buttons or Ctrl and the wheel. The arrow keys go from card to card, Enter
  opens one and Escape closes it. Steps as a list has the same steps and handovers as text.

It follows the work live. When the journey cannot be read, the page draws the one stage it knows and offers to try again.
The phone has the same journey as the Flow tab of a mission ([MOBILE.md](MOBILE.md)); a link to `/missions/{id}#flow` opens it there.

## The flow of a voyage

A voyage page (`/voyages/{id}`) starts with Flow, a flowchart of every mission of the voyage and every step in it, drawn like
the flow of a mission. It replaces the Mission Tree card.

- **Reading it.** From left to right (top to bottom on a phone): who asked, one frame for each mission with its steps as
  cards, and the result of the voyage. Missions one above another do not wait for each other. An arrow between two frames
  means that the second mission starts after the first. Reworks, retries, tier-ups and rescues are in the frame of their
  mission. An integration mission comes last. The heading of a frame says whether the mission continues its parent or forks
  from it.
- **The numbers** above it are for the whole voyage: missions done, running, failed and waiting, the elapsed time, tokens and
  cost. "Not recorded" is never a zero. The upper right has the number of running missions against the limit of the vessel.
- **Details.** Select a step, or an arrow inside a mission, to open the same dialog as on the mission page. The address keeps
  the selected step (`?step=`), so a link opens the same dialog. The heading of a frame opens that mission's own flow, and
  Back to the voyage there returns.
- **Collapsing.** The button on a frame collapses the mission to one card with a status for each step, however many.
  Collapse all and Expand all do it for every mission. A voyage with more than eight missions, or two on a phone, starts
  collapsed.
- **Moving.** Pan, zoom, fit, the arrow keys, Enter and Escape work as in the flow of a mission. Missions and steps as a list
  has the same content as text.

It follows the work live, and keeps the selection, the zoom and what is collapsed. It draws at most 300 steps. When some are
left out, the page says so, and the table below lists every mission. The phone app keeps its Mission Tree section
([MOBILE.md](MOBILE.md)).

## Findings, disputes, questions and guards

The Missions hub has a Feedback tab (`/missions?tab=feedback`) with five lists: Findings, Disputes, Escalations,
Consults and Messages (`&view=disputes`, `escalations`, `consults`, `messages`; `&employee={id}` keeps the messages of
one employee). Each record has a page with the trail `Dashboard > Missions > Feedback > {title}`:

| Page | Shows |
|---|---|
| `/findings/{id}` | What is wrong, what was done about it, whether that was accepted, and its dispute with both sides and the decision |
| `/escalations/{id}` | The question, its options, the way it went up and the answer |
| `/consults/{id}` | One question to a colleague and its answer |
| `/message-threads/{id}` | The messages of a thread, who read them, and a box to write in |

A mission, a voyage and a lineage list their findings, one row each. The lineage page adds the counters of its limits
("Hop 5 of 8") and a picture of who handed what to whom, with the same as a list below it. A finding, a question that
went up and a dispute each have a color, an icon and a border of their own, defined once in
`components/feedback/Feedback.css`.

Settings, Security, Guards (`/server?tab=security&part=guards`) has four views: Freezes (the default, so the older address still opens it),
Limits (`&view=limits`, for the tenant or for any employee), Limits reached (`&view=trips`) and Budgets
(`&view=budgets`, empty until somebody sets one).

Needs You has three sections: Waiting for your approval, Needs intervention, and Good to know, which needs no answer and can
be dismissed. Each item stands in the tier the server gives it, so the counts match the briefs and the phone: a registry key
that stops a release is a decision, one that only expires soon is good to know. A failure (a background task, merge, landing, mission or deployment)
can be dismissed too: it leaves your own list, nothing is deleted, cancelled or retried, others still see it, and it comes
back if it fails again. Dismiss all failures, in Needs intervention, takes every one of them after a confirmation.
Decisions, a merge that waits for its remote, a held release tag and other live conditions can only be snoozed. A failed
merge whose mission is Complete does not appear. A failed mission's card names its vessel and the employee whose work it is, and Open Mission
opens it. Questions, disputes and stops by a limit are answered on their cards, and items of one kind from one piece
of work stand under one line. When another device or person answered a question or decided a dispute first, its card
says so in place of its form, and the item moves to Answered elsewhere. A review answered after its stage ran again is
not applied, and the mission page says so in a note, not in an error dialog. `/inbox?item={id}` brings one item into view; when it no longer waits, the page says so and
links to what became of it. An employee's page offers Talk and Leave a message, each with a line that says when it is read.

## The Captains hub

The Captains hub is where everything about who does the work lives, so the views for model reliability (new in 1.5.0)
are there rather than in a top-level section of their own. Its tabs, in order, are Captains, Logins, Model Profiles, Reliability,
Docks, Battery Packs and Battery Runs (`/captains?tab=profiles`, `tab=reliability`, `tab=battery-runs`). Model Profiles lists
the models as served; a profile opens at `/model-profiles/{id}` with the trail
`Dashboard > Captains > Model Profiles > {model}`.
Reliability shows the captain tier, completion, failures, repairs, tier-ups and the `Unclassified` rate per model and employee, with
the latest gate report, and Battery Runs lists evaluation and gate runs with a Cancel action. Measure the reviewers there
(or Measure it under Track record on an employee's Overview) shows what would run and roughly what it uses, then starts it.
Minimum for Reviewers on the Server page is empty until a person fills it. The TUI and the mobile app
have the Model Profiles, Reliability and Battery Runs tabs too; their parity manifests track what each surface covers.

## Settings

Settings (`/server`) has five tabs. Each tab holds sections, one under the other, each under its own heading, so
that a person finds a setting by what it is about, not in a long strip of tabs:

| Tab | Address | Sections, in order (`&part=`) |
|---|---|---|
| Server | `/server?tab=server` (the default) | Server settings, version, health, backups and stopping the Admiral, in one page |
| Access | `/server?tab=access` | Access (sign-ins and tokens), Users (admins and tenant admins), Tenants (admins) |
| Security | `/server?tab=security` | Vault, CLI Tool Permissions, Auto-approve (admins and tenant admins), Guards |
| Integrations | `/server?tab=integrations` | Chat (Slack and Microsoft Teams), Notifications, Outside Agents (admins and tenant admins) |
| Diagnostics | `/server?tab=diagnostics` | Diagnostics (the checks), Storage (admins) |
| What Changed | `/server?tab=what-changed` | Only after an upgrade from an older major version |

A tab with more than one section starts with a line of links, **On this tab**, one per section. `&part=` names the
section a link opens at, for example `/server?tab=security&part=vault`: the page scrolls to it and holds it there while
the sections above it load, until you scroll. A section keeps its own address values (`&secret=`, `&request=`,
`&section=rules`, `&view=limits`). The tab strip and the section headings do not move while the sections load
(`scripts/dashboard/layout-stability.mjs`). `lib/settingsLayout.ts` holds the layout. The TUI and the phone show the
same tabs, with the sections of a tab in a second strip, because a terminal and a phone show one at a time. The
VS Code tree lists the same tabs.

### Settings moved

Early 2.0 builds and 1.x had these pages elsewhere. Every old address still works: it opens the section on its new tab,
and the address bar then shows the new address, so back and refresh stay there. Other values in the address are kept.

| Old address | Opens |
|---|---|
| `/server?tab=server` | Server (unchanged) |
| `/server?tab=access`, `/server?tab=credentials` | Access, Access (the first section) |
| `/server?tab=users` | Access, Users (`/server?tab=access&part=users`) |
| `/server?tab=tenants` | Access, Tenants (`/server?tab=access&part=tenants`) |
| `/server?tab=vault` | Security, Vault (`/server?tab=security&part=vault`) |
| `/server?tab=cli-permissions` | Security, CLI Tool Permissions (`/server?tab=security&part=cli-permissions`) |
| `/server?tab=auto-approve` | Security, Auto-approve (`/server?tab=security&part=auto-approve`) |
| `/server?tab=guards` | Security, Guards (`/server?tab=security&part=guards`; `&view=` is kept) |
| `/server?tab=budgets` | Security, Guards, Budgets (`/server?tab=security&part=guards&view=budgets`) |
| `/server?tab=chat` | Integrations, Chat (`/server?tab=integrations&part=chat`) |
| `/server?tab=notifications` | Integrations, Notifications (`/server?tab=integrations&part=notifications`) |
| `/server?tab=a2a` | Integrations, Outside Agents (`/server?tab=integrations&part=a2a`) |
| `/server?tab=diagnostics` | Diagnostics, Diagnostics (the first section) |
| `/server?tab=storage` | Diagnostics, Storage (`/server?tab=diagnostics&part=storage`) |
| `/server?tab=what-changed` | What Changed (unchanged) |

The server still writes the old addresses in some links (a CLI permission request in Needs You or a push notification);
every client opens them at the new place.

## Runtime logins

Runtime logins belong in the Captains hub for the same reason model profiles do: a login is part of who does the work.
The Logins tab is `/captains?tab=logins`, and a login's page is
`/captains/logins/{id}` with the trail `Dashboard > Captains > Logins > {name}`, in which Logins links back to the tab.

## What 2.0.0 moves

2.0.0 adds two sidebar entries, Organization and Insights, and Executives takes the place of Ask Armada. Needs You moves
out of a section to stand under Executives, and the sections of 1.x (OPERATIONS, BUILD, CONFIGURATION, SYSTEM) become
AGENTS, WORK, INSIGHTS and SETUP. Every other new page is a tab of a hub that exists.

| Retired in 2.0.0 | Redirects to |
|---|---|
| `/ask`, `/ask/{conversationId}` | `/executives`, `/conversations/{conversationId}` |
| `/personas`, `/personas/{name}`, `/configuration?tab=personas` | `/organization?tab=employees`, and the page of the employee with that name |
| `/planning`, `/planning/{id}` | the conversations of the vessel named in the query (`/vessels/{id}#conversations`), else `/executives`; `/conversations/{id}` |
| `/signals`, `/signals/{id}` | `/activity?source=events` |

`/ask`, `/ask/{id}`, `/planning` and `/planning/{id}` redirect: 2.0.0 carried every planning and refinement session
over as an archived conversation with the same id, so `/planning/{id}` and `/dispatch?tab=planning&session={id}` open
`/conversations/{id}`. `/planning?vesselId={id}` (or `vessel={id}`) and the same Dispatch address open the
Conversations section of that vessel's page, where the Planning tab was; without a vessel they open `/executives`. The
Dispatch hub has no Planning tab. `/signals`, `/signals/{id}` and `/activity?source=signals` open `/activity?source=events`.

The redirects that 1.x left behind are removed in 2.0.0: an older address, such as `/fleets`, `/checks` or
`/merge-queue`, opens Not Found, which links to this page. The address that took over is the hub tab of the same name:

| Hub | Tabs whose own addresses are gone |
|---|---|
| Dispatch | `/backlog` and `/objectives` (the Backlog tab; `/backlog/{id}` and `/objectives/{id}` stay) |
| Missions | `/voyages`, `/merge-queue`, `/blackbox` |
| Vessels | `/fleets`, `/workspace` |
| Captains | `/model-profiles`, `/docks`, `/battery`, `/captains/logins` |
| Configuration | `/pipelines`, `/prompt-templates`, `/playbooks`, `/workflow-profiles`, `/project-profiles`, `/skills` |
| Delivery | `/checks`, `/environments`, `/deployments`, `/releases`, `/incidents`, `/runbooks` |
| Activity | `/history`, `/events`, `/jobs`, `/requests` |
| Settings | `/settings`, `/storage`, `/doctor`, `/cli-permissions`, `/admin/tenants`, `/admin/users`, `/admin/credentials` (now the Access tab). **What Changed** (`/server?tab=what-changed`) is there only after an upgrade |
| Other | `/dashboard` is Home, `/notifications` is the Inbox |

A detail page keeps its address, for example `/fleets/{id}` or `/checks/{id}`. `/captains/logins` without an ID is now
read as the page of a captain called `logins`, which says that it could not be loaded.

## Adding a page

1. Register its route in `AppRoutes.tsx` and add its fallback ancestry to `dashboardNavigation.ts`. Every page must be reachable through a route or a mounted hub tab.
2. For a detail page, supply the loaded entity label through `PageHeader`:

```tsx
<PageHeader
  title={captain.name}
  breadcrumb={[
    { label: t('Captains'), to: '/captains' },
    { label: captain.name },
  ]}
/>
```

The layout supplies Dashboard, canonical hub ancestry, and the shared rendering. A page with a custom header can use `<Breadcrumbs items={...} />` instead. Do not add breadcrumb HTML, separators, inline styles, or another global renderer to a page.

3. Keep hub tab metadata aligned with the actual mounted tabs. Unknown URLs must reach the not-found page with recovery navigation. A collection URL retired in 2.x uses `LegacyPageRedirect` to keep filters, hash, and router state when moving to a hub; `PlanningRedirect` translates its query keys and `PersonaRedirect` looks the employee up by name. A redirect is kept until the next major version.
4. Run `npm --prefix src/Armada.Dashboard run build` and `npm --prefix src/Armada.Dashboard run test:run`.

## Audit coverage

The tests cover every page module, every active page-route pattern and every mounted tab of the hubs. They derive the actual router/page import graph and compare it with the breadcrumb registry. They reject unreachable page modules, unused router page loaders, missing route metadata, and sidebar, command-palette, or source link targets without an explicit route. A catch-all route cannot mask an invalid target in these checks.

Rendered tests cover a single global breadcrumb, router basenames, translated/static labels, loaded entity names, canonical hub links, current-page accessibility, route/query changes, StrictMode, nested detail precedence and cleanup, role-hidden tabs, lazy loading, and not-found recovery.

The account usage-capture controls are on the Server tab of Settings, and `UsageCaptureSettingsPanel` holds their tests.
