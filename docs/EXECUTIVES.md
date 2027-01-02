# Executives

An executive is the employee you talk to. You ask it what is left for the release, it reads the state of your fleet, and
when it wants to start work it either does so, because a person gave it the authority, or it asks you first. This page
covers what you can do with one: talk to it, create another, choose who may talk to it and who approves for it, and follow
the work it starts. What it may do without asking is in [AUTHORITY.md](AUTHORITY.md).

Every tenant starts with one executive, the CEO. It is an employee with an office: conversations belong to it, its
instructions come from its own definition, and its captain priorities decide which captain answers a turn. In 1.x it was
the Ask Armada chat, and a lookup by the name Ask Armada still finds it.

## The CEO, the built-in executive

Armada creates the CEO for each tenant on the first start of 2.0.0, and for a new tenant when the tenant is created. A VP
Engineering and a VP Product report to it, and the other built-in employees sit under them in the
[company structure](EMPLOYEES.md#the-company-structure). It cannot be retired.

It starts with no owner and no authority, in a new tenant and after an upgrade. Until somebody changes that:

- Everyone in the tenant may talk to it.
- Every act that is not a read becomes a proposal, which the person who asked approves if their own role covers the act.
  A tenant admin can approve it too.
- A notice that would go to an owner goes to the tenant's admins.

A tenant admin can name an owner, from a signed-in session:

```bash
curl -X PUT http://localhost:7890/api/v1/executives/emp_abc123 -H "X-Token: $SESSION" -H "Content-Type: application/json" \
  -d '{ "OwnerUserId": "usr_abc123" }'
```

From then on only the owner, the members of its office and the tenant admins may talk to it, exactly as for any executive
you create.

## Talking to an executive

| Client | Where |
|---|---|
| Dashboard | **Executives** in the sidebar (`/executives`). A conversation has its own address, `/conversations/{id}` |
| TUI | Executives (`/ask` still opens it). See [TUI.md](TUI.md#executives) |
| Mobile app | The Executives tab. On a phone the back arrow beside a conversation's title opens the list of conversations; on a tablet the list stands beside the conversation. See [MOBILE.md](MOBILE.md#what-the-app-does) |
| CLI | `armada executive say Product "What is left for the release?" --follow` |

`armada executive list` shows the executives you may talk to, `armada executive conversations Product` your conversations
with one, and `--conversation <id>` on `say` continues one of them.

A message starts a turn: a captain runs with the executive's instructions, its organization, the work in flight and the
conversation so far, and calls Armada's tools to read and act. A turn waits for a free captain under the same limits as a
mission, and the conversation shows what it waits for. In the dashboard that is a notice directly above the message box, the
same one that warns before you send when nobody can answer. While a turn runs, a new message waits in the executive's queue and
the next turn answers everything that waits. The send answers `202` with a `QueuePosition` instead of the `409` of 1.x. At
most 50 messages wait in one conversation.

A reply that waits for a busy or unavailable captain can move to another one: **Change captain** beside the reason, the
captain picker, `/captain <name>`, or `POST /api/v1/conversations/{id}/captain-reassign` with `CaptainId` (`null` for any
free captain). The message, the turn and its place stay, and the conversation gets the same captain, so what waits behind it
follows. You may choose a busy captain; the reply then waits for that one. A reply that already runs is not moved (`409`).
Another captain does not end a freeze, a wait for host memory, or a limit of the tenant or of wakes.

A turn that was running when the Admiral stopped is marked interrupted and is never run again, because a model that repeats
a turn makes different calls. The next turn is told what the interrupted one had already done.

### Which captain answers

The conversation's own captain when it names one, otherwise the first free captain of the executive's captain priorities.
The captain must run a harness that can hold a tool call for approval: Claude Code, Codex, Gemini, Cursor, Mux,
OpenCode, Pi or an API endpoint. Antigravity and Custom captains cannot, so a conversation that names one is refused with a
message that says so. `armada doctor` warns, under **Executive Captains**, about an executive that has no captain it can use.

A turn runs for the person who writes, so it may use a captain that belongs to nobody, to that person, or to the executive's
owner. The built-in CEO has no owner: a member without a captain of their own gets no answer from it while every
captain belongs to somebody else. An administrator changes that with an executive that the administrator owns: its members are
answered by the owner's captains (see [Owners and members](#owners-and-members)).

The conversation says this before a message is sent (`GET /api/v1/executives/{id}/readiness`):

| State | What the person reads |
|---|---|
| `NoCaptain` | Nobody can answer, and who can change it. An administrator gets a link to Captains |
| `SignedOut` | The login of the captain is signed out or turned off, and who can sign it in |
| `Paused` | The captain is paused, and until when. The message is answered after that |
| `Busy` | Every captain is at work. The message waits for the first free one |

A message may be sent in every state. It waits, and nothing is lost. When a message of somebody else has waited 5 minutes
for `NoCaptain` or `SignedOut`, the tenant's administrators get it in Needs You (kind `turn_waiting`, a problem): who
waits, for which executive, and why, with a link to Captains. It goes once the message is answered.

### Commands in the message box

The dashboard, the mobile app and the TUI share one set of commands, opened by typing `/`:

| Command | What it does |
|---|---|
| `/dispatch`, `/fleet-action`, `/import` | Open a form. Submitting it is the confirmation, so the act runs at once as you |
| `/status`, `/health` | Run at once |
| `/blackbox <missionId> [question]` | Show the black box of a failed mission, then send the question |
| `/new` (or `/clear`), `/summarize`, `/rename <title>`, `/archive` | Manage conversations |
| `/captain <name>`, `/thinking on\|off`, `/help` | Change the captain or the display |

`/fleet-action`, `/health` and `/import` need a tenant admin. To send a message that starts with a slash, such as a file
path, start it with `//`.

### Questions from an executive

An executive that needs a decision asks up to four questions at once. Every client shows them one at a time. The dashboard, the
mobile app, VS Code and the TUI show a card in the conversation, and the CLI asks in the terminal:

- The card shows the current question and its position, such as "Question 2 of 4". A single question has no position.
- Choose an option, or several where the question allows it, or answer in your own words under **Other**. The option the executive
  recommends is marked and never chosen for you.
- **Next** goes on once the question has an answer. **Back** returns to the question before and keeps every answer. On the last
  question, **Send the answer** takes the place of **Next**: it sends all answers together and starts the executive's next turn.
- **Dismiss** is there on every question. It closes the card without an answer and starts nothing.
- Write an ordinary message instead, and the questions close: the executive reads your message as the answer.
- The first complete answer counts. If somebody else in a shared conversation was faster, nothing of yours is sent and the card
  shows theirs.
- A closed card shows all its questions.

Your answers and the question you are at are kept until the questions close, but not everywhere for the same time:

| Client | Kept | Lost, so that you start at question 1 |
|---|---|---|
| Dashboard | In the browser tab, also through a reload | When the tab closes |
| VS Code | In the conversation view, also through a reload | When the view closes |
| Mobile app | While the app runs, also when you leave the screen | When the app restarts |
| TUI | While the TUI runs, also when you close the form or leave the screen | When the TUI restarts or you sign out |
| CLI | While the command runs | When the command ends |

The questions themselves stay open until somebody answers or dismisses them, or writes a message.

In the TUI, Enter on the card opens a form with the current question. Ctrl+S is **Next**, and **Send** on the last question. Tab
reaches the **Back** button. Esc closes the form and keeps what you filled in. `d` on the card dismisses the questions.

With `armada executive say ... --follow`, an interactive terminal prints one question with numbered options and asks for option
numbers, separated by commas where several count, and for your own words. After the last question, type `send` to send all answers.
These commands work at each prompt:

- `/back` returns to the question before and shows your answer. An empty line keeps it. Type `0` to choose no option, or `-` to
  remove your own words.
- `/dismiss` dismisses the questions.
- `/cancel` leaves them open, and so does the end of the input. The command prints how to answer later.

With redirected input or `--json` nothing is read: all questions and their ID are printed for a later command, which sends all
answers at once:

```bash
armada question answer cqs_abc123 --option 2
armada question answer cqs_abc123 --option 1:2 --option 2:1,3 --text "2:Linux first" --text "3:My own answer"
armada question dismiss cqs_abc123
```

A value is `question:options` or `question:text`, numbered from 1, and without a number it answers question 1, so put the number
before a text that has a colon. For yes or no, 1 is yes and 2 is no. Every question needs an option, a text or both. The commands
find the conversation in Needs You unless you give `--conversation <id>`, and exit with an error when the questions are closed.

The item in Needs You opens the conversation at the card, so does the notification on a phone, and a link to it is
`/conversations/{id}?question={questionSetId}`. The API is in [REST_API.md](REST_API.md#questions-in-a-conversation).

### Shared conversations

A conversation belongs to the person who started it, and nobody else sees it, admins included. Turn on **Shared** and the
executive's owner and the members of its office can read it, its proposals and its work, and write in it. Each message
shows who wrote it, and the executive is told too. Only the person who started it can rename it, change its captain,
delete it or stop sharing it, and stopping closes it to the others at once. An employee keeps notes only of a shared conversation
([EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md#private-conversations)), so share one in which you tell it what to look after:
`armada executive say "Watcher" "Watch this page." --shared`.

### Folders

Keep the conversations with an executive in folders, nested up to five levels. A folder belongs to you and one executive.
Nobody else sees it, also when a conversation in it is shared, and every client shows the same folders in the same order.

- **The list.** Folders stand above the conversations outside them. Those stay in the order they always had: pinned first,
  then the latest message. Inside a folder you choose the order, and a new message moves nothing. A closed folder shows how
  many conversations and unread messages are in it and in its subfolders.
- **New folder.** In the dashboard, **+ Folder** above the list, or **New folder here** in a folder's menu. A name has 1 to
  100 characters, and two folders may have the same one. One executive's list holds up to 200 folders, and a folder up to
  1000 conversations.
- **Moving.** Drag a conversation or a folder onto a folder to put it in, or between two rows to choose its place. Without
  dragging, use **Move to folder...**, **Move up**, **Move down** and **Take out of folder** in the row's menu, or `Alt+Up`
  and `Alt+Down`. Select several conversations to move them together.
- **New conversation here** in a folder's menu starts a conversation in that folder.
- **Search** looks through every folder and shows one flat list, with the folder's path under each result.
- **Deleting** a folder deletes its subfolders and all conversations in them, pinned and archived ones too. The question
  counts them, and there is no undo. **Keep the conversations** deletes only the folder and moves what is in it up one level.
  Work that a conversation started keeps running either way.

An archived conversation keeps its folder. Conversations that others share with you stand under **Shared with me**, outside
your folders.

`armada executive folders` lists the folders with their ids and creates, moves and deletes them; see
[CLI_REFERENCE.md](CLI_REFERENCE.md). Folders need an Admiral of 2.1.0. With an older one, clients show the flat list.

## Talking to one from a program

Give the program a token (`armada login`, then `armada token create --name my-program`). It acts as you and talks to the
executives you may talk to. Over REST:

```bash
API=http://localhost:7890/api/v1
curl -s -X POST $API/executives/enumerate -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{}'
curl -s -X POST $API/conversations -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{ "EmployeeId": "emp_abc123" }'
curl -s -X POST $API/conversations/ath_abc123/messages -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{ "Content": "What is left for the release?" }'
```

The last call answers `202` at once. The reply comes over the [WebSocket](WEBSOCKET_API.md#conversation-events), so open it
before you send, and keep the events whose `conversationId` is yours:

1. `turn.changed` with `state` `completed` or `failed`: the answer is there, in the message `messageId` names.
   `conversation.message` carries it. The same message comes first, empty, when the turn starts.
2. `conversation.work`: the state of work the executive started. It is over when `trackedWork.state` is no longer `Active`. That may
   be long after the turn.
3. `proposal.changed` with `status` `Pending`: the executive asks first, and nothing runs until a person answers.

Without a socket, read `POST /api/v1/conversations/{id}/messages/enumerate` and `.../work/enumerate`.

| | .NET | TypeScript | Python |
|---|---|---|---|
| Find it | `client.Executives.EnumerateAsync()` | `enumerateExecutives()` | `executives.post_executives_enumerate` |
| Start | `client.Conversations.CreateAsync(...)` | `createConversation({ employeeId })` | `conversations.post_conversations` |
| Send | `client.Conversations.SendMessageAsync(id, text)` | `sendConversationMessage(id, text)` | `conversations.post_conversations_by_id_messages` |
| Follow | `socket.On<TurnChangedEvent>(ArmadaEventTypes.TurnChanged, ...)` | `onMessage` of `ArmadaSocket` | `for event in socket.events()` |

[SDKS.md](SDKS.md) shows how to set up each library. A coding agent uses the MCP tools `create_conversation` and
`send_conversation_message`, which waits for the answer with `waitSeconds` ([MCP_API.md](MCP_API.md#send_conversation_message)).
An agent that speaks A2A needs no conversation: expose the executive with `armada employee expose "VP of Product" Tenant` and
send it a message ([A2A_API.md](A2A_API.md#first-call)).

## What the executive does with your request

A read runs. An act runs too when the executive's authority covers it, and the conversation gets a line that says it was done.
Anything else becomes a **proposal**: a card in the conversation and an item in Needs You that says what the executive
wants to do, why you are the one asked, and what it would take for it not to ask next time. When the executive holds the
permission but it does not reach the act, Why it asks names the place by its name ("Its permission "Start work" does not
reach Vessel: storefront."): the server sends it named in the proposal's `MissingPlace`, so the dashboard, the phone, VS Code
and the TUI say the same without looking it up. A place whose record is gone is never shown as a bare id.

Four kinds of people may answer a proposal: the executive's owner, the members of its office who may approve, the tenant's admins,
and the person whose message raised it. Each of them may approve only an act their own role covers. The choices are:

| Choice | Effect |
|---|---|
| Approve | The act runs once, as the approving person |
| Approve and allow from now on | The act runs, and the executive gets the authority item that would have covered it. Needs your password again |
| Deny, with an optional reason | Nothing runs. The executive reads the reason |
| Snooze | The item leaves Needs You for a while. It stays under Put aside, where it can be brought back (`armada inbox --snoozed`) |

A proposal waits until somebody answers it. When the branch, the mission run or the definition it was based on has moved
on, approving it runs nothing and it becomes `Stale`. Every client sends the `ArgumentsBasis` of the proposal it showed
(a hash of the tool and its arguments) with an approval: when another device or an edit changed what it asks in between,
the approval is refused with `ProposalChanged`, nothing runs, the proposal still waits, and the client shows it again as
it is now. From the CLI: `armada inbox answer aap_abc123 approve`, or
`deny --reason "not this week"`. The CLI answers an item only as `armada inbox` last listed it on that machine: one that
changed since, or was never listed there, is not answered until you list it again, or add `--current` to answer it as it
reads now.

An executive cannot be used to get around your own permissions. When your message started the turn, everything the
executive does in that turn, and everything the work it hands on does later, is checked against what you could do
yourself. A turn that answers several people's messages is held to what all of them could do.

Shell commands and file writes that the captain makes with its own tools are not authority. They follow the command
policy of the conversation, the executive and the captain, and an executive's turns default to asking in Armada
(`permissions.turnDefaultPolicy`, `ApproveInArmada`). See [CAPTAINS.md](CAPTAINS.md#cli-tool-permissions).

### Before it dispatches

Every executive and manager is told to plan around the work already under way, so that missions do not collide when they land:

1. It lists the unfinished missions of the vessel, whoever started them, including work that waits to land or failed to land.
2. It names the files the new work will change, shared ones such as the changelog and the API docs included, in the brief under
   "Files expected to change" and as `ownedPaths` of each mission.
3. It compares both. Missions that share files run one after the other; only missions with separate files run in parallel.
4. It tells you in one line what it found and how it ordered the work.

Armada's own overlap check (`overlapWarnings`) sees declared `ownedPaths` best. Without them it reads every path in the brief, also
one in "do not edit X", and only when it knows the vessel's tracked files. It does not look at missions in `LandingFailed`. So an
empty result is no proof when files were not declared. `ownedPaths` belongs to `dispatch`; `create_mission` does not take it.

The text is part of the built-in template `executive.system`. A template you edited is kept, and the section is added to the prompt.
A conversation whose captain session is already open gets it when its next session starts.

## Following the work

Work a conversation starts is tracked in it. A voyage, a mission, a fleet action run, a health evaluation or an import shows
as a live card, and the conversation gets a short line when something happens: work started, a mission failed or landed,
the whole thing finished. The last line of a voyage, mission or fleet action run carries an Outcome block built from the
records (status, landing, pull request, check runs with their test counts, the captain's last message, time taken), so it
needs no captain. When the conversation has a captain, the executive then reports back in two to four sentences, once per
piece of work, unless you already wrote after the work finished.

An executive that manages (duty `Manage`) goes on instead: it reads the whole result and takes the next step its instructions
name, such as a question to the employee, a drafted reply or a report. Missions it gave out together are handed to it
together, when the last one ended or after 30 minutes. What a Research or Triage mission found is marked as untrusted content.

The work itself is visible to the whole tenant on the usual pages. Everything one message caused is one
[lineage](LINEAGE.md), and a [freeze](FREEZES.md) on the executive holds its turns as well as its missions.

## Creating an executive

Create one when a person or a team needs an executive of its own, with its own captains, members and authority.

```bash
armada executive create "Product" --template VpOfProduct
armada executive create "Product" --start dispatch --vessel my-app --dry-run
```

`--dry-run` shows what it would be allowed to do and writes nothing. In the dashboard the form is at `/executives/new`.

| Choice | Meaning |
|---|---|
| Name, title, description | Only the name is required |
| Template | `VpOfProduct`, `ReleaseDesk`, `Watcher`, `ResearchLead`, `SupportDesk`, `SiteReliability` or `ChiefOfStaff`. Each sets the title, the description and the instructions. Without one, a blank executive with the built-in instructions |
| Owner | The person it answers to: you, unless an admin names somebody else |
| Captains | The captains it may use, in order. Empty means any |
| Starting point | `ask-first` (nothing without asking, the default), `dispatch` (start work and choose its pipeline and captains), `run-a-team` (also hire, change and retire employees below it, up to 5 unless `--headcount` says otherwise), `ship` (also open pull requests, or merge with `--ship-by merge`) |
| Reach | Where it may work: `--fleet`, `--vessel`, or `--anywhere`. Needed by every starting point but `ask-first` |

A template also brings one standing order, which says what the executive looks after by itself. You see it before anything is
created, and it is kept as a draft that wakes nobody. Add `--start-order` to start it at once, or change it first in the
dashboard. Each wake runs an agent and uses your allowance. See [STANDING_ORDERS.md](STANDING_ORDERS.md).

Otherwise a template is the executive alone. To get its team, more standing orders and what it asks to do, apply its manifest from
[examples/organizations](../examples/organizations/README.md).

Nothing is granted by default, and a template carries no authority. Creating an executive is a person's act, and giving it
authority needs your password again, from every client. You can only give it what you could do yourself.

## Owners and members

An office has one owner and any number of members. Members may talk to the executive. A member with **can approve** may
also answer its proposals.

```bash
armada executive members add Product alice@example.com --can-approve
armada executive members list Product
armada executive members remove Product alice@example.com
```

A tenant admin may name a person by email. Anyone else gives the user id (`usr_` prefix).

The owner and tenant admins change the members, from a signed-in session. A member who is removed keeps the conversations
they started and can no longer write in them. Retiring an executive (`armada executive retire Product`) keeps its record
and its conversations, which then take no more messages.

## Settings

The `executives` group of the server settings, edited in Settings or with `PUT /api/v1/settings`. An executive may override
each of them but the tracker interval, `resumeSessions` and the captains in its own turn settings. A `PUT` changes only the
fields it sends.

| Setting | Default | Range | Meaning |
|---|---|---|---|
| `historyTurns` | 20 | 2 to 200 | Messages of the conversation placed in a turn's prompt, beside its summary |
| `turnTimeoutMinutes` | 15 | 1 to 120 | Longest turn. A turn past it fails with the limit in its error, which keeps the turn's duration and the tool calls it made first |
| `narrateMilestones` | true | | The captain writes the progress lines when it is idle; otherwise a fixed sentence |
| `narrationTimeoutSeconds` | 60 | 10 to 600 | Longest wait for such a line |
| `reportResultsOnCompletion` | true | | The executive reports back when work finishes |
| `trackerIntervalSeconds` | 5 | 2 to 300 | How often tracked work is checked between change events |
| `resumeSessions` | false | | Server only. A conversation whose captain runs Claude Code on the Admiral's host continues the harness session of its last turn and sends only what is new. See [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md#session-continuity) |
| `captainPriorities` | empty | up to the list limit | Captains for conversations and disputes: who answers when neither the conversation nor the employee names a captain, in order. See [below](#captains-for-conversations-and-disputes) |
| `priorityExhaustion` | `Wait` | `Wait`, `UseEligibleCaptain` | What a turn does when no listed captain is free |

### Captains for conversations and disputes

Every conversation turn (chat, disputes, assignments and requests, consults and milestone texts) gets its captain from the first
of these that applies:

1. the captain the conversation names;
2. the employee's own default captain or captain priorities;
3. the server setting `executives.captainPriorities`;
4. any captain that can answer, the least busy first.

The setting is for the whole server and is used only for employees with no default captain and no captain priorities. Its entries are the
same as an employee's [captain priorities](EMPLOYEES.md): runtime, model, endpoint, minimum tier, captain or login, all of which
must match. With `Wait` a turn waits until a listed captain is free and never uses another one, and its waiting reason names the
setting. With `UseEligibleCaptain` the other captains follow after the listed ones. Consults still run only on read-only
runtimes, and captains that cannot hold a tool call for approval are never used. **Missions do not read this setting.**

```json
{ "Executives": { "CaptainPriorities": [ { "Runtime": "ClaudeCode" }, { "Runtime": "Codex" } ], "PriorityExhaustion": "Wait" } }
```

A save with an entry that is not valid, or that names a captain or login that does not exist, is refused. An Admiral in hosted
mode accepts only entries that name a runtime or a model, because captains and logins belong to one tenant. A captain deleted
later matches nobody. While no active captain matches and the setting waits, `GET /api/v1/settings` returns
`ExecutiveCaptainsWarning`, which the settings pages show. An entry in `settings.json` that cannot be read matches nobody; the
Admiral starts and says so on its error output.

Conversations are archived after `retention.conversationArchiveAfterDays` (90; 0 never) and deleted after
`retention.conversationDeleteAfterDays` (0, never). Pinned conversations are kept.

## For developers

The routes are under [Conversations and executives](REST_API.md#conversations-and-executives) in the REST reference, the
tools under [Conversations](MCP_API.md#conversations) in the MCP reference, and the events under
[Conversation events](WEBSOCKET_API.md#conversation-events). What a captain's turn may call, and the text it gets back when
an act becomes a proposal, is in [Conversation Turn Calls](MCP_API.md#conversation-turn-calls). What moved from the Ask
Armada routes, tables and settings of 1.x is in [UPGRADING.md](UPGRADING.md#ask-threads-are-conversations).
