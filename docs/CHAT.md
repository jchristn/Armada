# Chat: Slack and Microsoft Teams

Added in 2.0.0. People talk to an executive from the chat service they already use. Armada keeps the record and chat shows
it: a conversation in a Slack thread is the same conversation that the dashboard, the phone and the TUI show, and work does
not stop when a chat service is down.

To set up a service for the first time, step by step, with every portal, menu and field, see
[SETUP_SLACK.md](SETUP_SLACK.md) and [SETUP_TEAMS.md](SETUP_TEAMS.md). Each tenant connects its own app or bot there. To run the
exit check of chat in a real workspace and tenant, see [CHAT_REAL_WORKSPACE_CHECK.md](CHAT_REAL_WORKSPACE_CHECK.md).

When to use chat, when A2A and when an MCP tool, with an example of each, is in [A2A_MCP_AND_CHAT.md](A2A_MCP_AND_CHAT.md). A vendor's own
Slack or Teams MCP server gives an employee tools, and does not make it listen.

## What the providers allow

These facts were read in the vendors' own documentation on 2026-12-19. Nothing here was tried in a real workspace or tenant yet.

### Slack

| Fact | Source |
|---|---|
| Socket Mode is a WebSocket that the app opens, so the Admiral needs no public address. `apps.connections.open` gives the address. It takes an app-level token (`xapp-`) with the scope `connections:write` | [apps.connections.open](https://docs.slack.dev/reference/methods/apps.connections.open/) |
| Each envelope is acknowledged by its `envelope_id`. Slack closes a connection every few hours and says so first (`warning`, `refresh_requested`). At most 10 connections are open at once, and any of them may get an event | [Socket Mode](https://docs.slack.dev/apis/events-api/using-socket-mode/) |
| An app that uses Socket Mode cannot be listed in the Slack Marketplace. Each organization creates its own app, which is what Armada's manifest is for | [Socket Mode](https://docs.slack.dev/apis/events-api/using-socket-mode/) |
| An `event_id` is unique across all workspaces. Over HTTP a delivery that is not acknowledged within 3 seconds is sent again, up to 3 times | [Events API](https://docs.slack.dev/apis/events-api/) |
| `chat.postMessage` allows about one message a second in a channel, with short bursts, and several hundred a minute in a workspace. Over the limit it answers 429 with `Retry-After` | [Rate limits](https://docs.slack.dev/apis/web-api/rate-limits/), [chat.postMessage](https://docs.slack.dev/reference/methods/chat.postMessage/) |
| Text should stay under 4,000 characters. Longer text may be split, and text over 40,000 is cut. An update of more than 4,000 is refused | [chat.postMessage](https://docs.slack.dev/reference/methods/chat.postMessage/), [chat.update](https://docs.slack.dev/reference/methods/chat.update/) |
| A post may carry another name and picture with the scope `chat:write.customize`. Where that makes a message look like a person's, Slack wants that person's permission, a user action behind it and a clear notice before | [chat.postMessage](https://docs.slack.dev/reference/methods/chat.postMessage/), [the scope](https://docs.slack.dev/reference/scopes/chat.write.customize/) |
| A mention arrives as `app_mention` (`app_mentions:read`), and not in direct messages. Every message of a public channel arrives as `message` with the scope `channels:history` | [app_mention](https://docs.slack.dev/reference/events/app_mention/), [message.channels](https://docs.slack.dev/reference/events/message.channels/) |
| A button press arrives as an interaction, has to be acknowledged within 3 seconds, and names the person and the message. Over Socket Mode it is an envelope of type `interactive` with a `block_actions` payload. A button holds 75 characters and a value of 2,000; one that opens an address sends a payload too | [Interactions](https://docs.slack.dev/interactivity/handling-user-interaction/), [block_actions](https://docs.slack.dev/reference/interaction-payloads/block_actions-payload/), [Button](https://docs.slack.dev/reference/block-kit/block-elements/button-element) |
| A message names its writer only by id. `users.info` gives the name, with the scope `users:read` | [users.info](https://docs.slack.dev/reference/methods/users.info) |
| `conversations.info` says whether the app is in a channel and whether another organization shares it | [conversations.info](https://docs.slack.dev/reference/methods/conversations.info/), [Conversation](https://docs.slack.dev/reference/objects/conversation-object/) |
| An app is made from a manifest | [App manifest](https://docs.slack.dev/reference/app-manifest/), [Using one](https://docs.slack.dev/app-manifests/configuring-apps-with-app-manifests/) |

Armada uses another name only for its employees, marked as agents, and never the name of a person.

### Microsoft Teams

| Fact | Source |
|---|---|
| The Bot Framework SDK is no longer supported since 2025-12-31. The Teams SDK (`Microsoft.Teams.Apps` for .NET) follows it, and Microsoft also documents the protocol for a bot that uses no SDK | [BotBuilder migration](https://learn.microsoft.com/en-us/microsoftteams/platform/botbuilder-migration/overview), [botframework-sdk](https://github.com/microsoft/botframework-sdk), [Without an SDK](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/connect-agent-without-sdk) |
| A new bot is a single-tenant app registration. New multi-tenant bots ended on 2025-07-31 | [Register a bot](https://learn.microsoft.com/en-us/azure/bot-service/bot-service-quickstart-registration?view=azure-bot-service-4.0) |
| The standard way to receive is a public HTTPS address. Each call carries a signed token: issuer `https://api.botframework.com`, audience the bot's app id, a key from Microsoft's published list, and a `serviceUrl` claim equal to the activity's. The answer is due within 25 seconds | [Authentication](https://learn.microsoft.com/en-us/azure/bot-service/rest-api/bot-framework-rest-connector-authentication?view=azure-bot-service-4.0), [Without an SDK](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/connect-agent-without-sdk) |
| **Socket mode (Preview)** is a connection the bot opens over SignalR, with no public address. It is in public preview, works only for newly created bots, and not for bots in the Teams Store. Microsoft recommends HTTPS for production. A bot uses one way at a time | [Delivery methods](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/configure-delivery-methods-for-agents) |
| A bot hears only messages that mention it. With the permission `ChannelMessage.Read.Group` in its manifest, accepted by the team's owner, it hears every message of people in the team's channels (`ChatMessage.Read.Chat` for a group chat) | [Receive all messages](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/enable-receive-all-chat-messages) |
| **Bots do not hear each other.** Teams does not deliver what another bot wrote, even with those permissions | [Receive all messages](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/enable-receive-all-chat-messages) |
| A first message needs the app installed in that team or for that person. It goes to the `serviceUrl` of an earlier activity, or to Microsoft's global address | [Proactive messages](https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/conversations/send-proactive-messages) |
| A reply in a thread is posted to `replyChains/{root message id}` of the channel. The incoming activity names the root in `channelData.replyChain.id`. Microsoft marks threading as a preview | [Threads](https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/conversations/agent-chat-threads) |
| A button of an Adaptive Card is an `Action.Submit`, which arrives as a message with a `value`, or an `Action.Execute`, which arrives as the invoke `adaptiveCard/action` and wants its answer in the same call. Armada uses the first, so that a click is stored before it is handled | [Card actions](https://learn.microsoft.com/en-us/microsoftteams/platform/task-modules-and-cards/cards/cards-actions), [Universal Actions](https://learn.microsoft.com/en-us/microsoftteams/platform/task-modules-and-cards/cards/universal-actions-for-adaptive-cards/work-with-universal-actions-for-adaptive-cards) |
| In one conversation a bot may send 7 messages in a second, 60 in 30 seconds and 1,800 in an hour, and 50 requests a second in a tenant. 429, 412, 502 and 504 are tried again | [Rate limits](https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/rate-limit) |
| A message should stay under 80 KB | [Formatting](https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/format-your-bot-messages) |
| A bot cannot post in a private channel | [Channel conversations](https://learn.microsoft.com/en-us/microsoftteams/platform/bots/how-to/conversations/channel-and-group-conversations) |

### What could not be confirmed

- Slack does not say how long it waits for an acknowledgment over Socket Mode. Armada stores the event and acknowledges at once.
- Slack does not say whether an app gets the messages it posted itself. Armada ignores its own posts by the app, the bot and the
  message id.
- The pages read do not say when Teams delivers an activity twice. Armada handles each message once, by its id.
- Issue 14673 of `msteams-docs` could not be opened. The documentation itself now says that bots do not hear each other.

### Libraries

Armada talks to both with small clients of its own over `HttpClient` and `ClientWebSocket`. Slack publishes no .NET library, and
Armada needs only a few of its methods. The Teams SDK hosts its own ASP.NET Core application, and Armada's server is Watson; Microsoft
documents the HTTP protocol in full, and it is one token request, three calls and one check of a signature. Every call of these
clients passes Armada's [outbound address policy](VAULT.md#outbound-addresses), which a vendor's client would not do. Teams' socket mode
runs over SignalR, for which Microsoft names its client `Microsoft.AspNetCore.SignalR.Client`: that is the one package added.

## Connecting a service

A connection is one Slack workspace or one Teams bot. Its tokens go into the vault of the organization and are never shown
again. `State` and `LastError` say whether it works, and what to do when it does not.

In the dashboard, Settings, Integrations, Chat, **Connect Slack** or **Connect Microsoft Teams** shows these steps on one page. It then links the
app's direct messages to the executive you choose, gives you a code that tells Armada who you are, and is done at the first answer.
Follow a team from the same page, or from the page of its manager: the team's work then has one thread for each piece of work in
the channel you choose, and **Turn off** stops it.

### Slack

1. Create the app from Armada's manifest: `GET /api/v1/chat/manifests/Slack` answers the JSON and a link that opens Slack with it
   filled in. It turns on **Socket Mode**, asks for the scopes below and subscribes to the events Armada reads.
2. On the app's page Basic Information, make an app-level token with `connections:write` (`AppToken`, `xapp-`).
3. Install the app and copy the bot token from OAuth & Permissions (`BotToken`, `xoxb-`).
4. Create the connection. Direct messages work at once; invite the app into each channel it is to work in.

| Scope | Without it |
|---|---|
| `chat:write` | Armada cannot post |
| `chat:write.customize` | Posts carry the app's name, and the employee's name stands in the text |
| `app_mentions:read` | Messages that mention the app do not arrive |
| `channels:history`, `groups:history` | Only messages that mention the app arrive |
| `im:history` | Direct messages do not arrive, so nobody can link an account |
| `users:read` | People appear by their Slack id, such as `U0ADMIN`, and not by name |
| `channels:read`, `groups:read` | Names of channels are not shown, and Armada cannot tell when people from outside read one |

`MissingPermissions` of the connection lists the scopes that the workspace did not give, with the same words.

The Admiral opens the connection, so it needs no public address. When Slack announces that it closes a socket, the next one is
open before the old one ends.

### Teams over HTTPS

1. Make a bot in the Teams Developer Portal (Tools, Bot management, New Bot), which also registers its app in Microsoft Entra ID.
   The connection needs the tenant id (`WorkspaceId`), the app id, which the portal calls the bot id (`AppId`), and a client
   secret (`ClientSecret`). Enter the day Microsoft shows for the secret as `SecretExpiresUtc`: Armada then warns in Needs You
   before that day, as it does for the key of a registry. Microsoft does not tell Armada the day.

   **The bot must be single tenant.** Microsoft no longer accepts new multi-tenant bots (since 2025-07-31). When the portal
   registers the app as multi tenant, set **Supported account types** to this directory only in Microsoft Entra ID, or create
   an **Azure Bot** resource of the type single tenant in the Azure portal and turn on its Microsoft Teams channel. The tenant id
   of the connection is that directory's.
2. Create the connection, and enter its messaging endpoint at the bot. `GET /api/v1/chat/manifests/Teams?connectionId=` answers it:
   the public address of the Admiral (`a2a.publicBaseUrl`, or the query `address`) and the connection's `InboundPath`.
3. The same answer holds the app package, a zip to import in the Teams Developer Portal (Apps, Import app).
   Install the app in the teams and for the people that use it.

Every call is checked before anything of it is used: the signature (RS256, with a key that Microsoft publishes and endorses for
Teams), the issuer, the bot, the time, the service address, the tenant and the recipient. The check cannot be turned off.

### Teams through the Proxy

An Admiral at home can take calls over HTTPS through [the Proxy](PROXY_API.md#relayed-teams-calls), which has the public address.
Connect the Admiral to a Proxy, and enter this as the messaging endpoint of the bot:

`https://{proxy}/instances/{instanceId}` followed by the connection's `InboundPath`

When `a2a.publicBaseUrl` is `https://{proxy}/instances/{instanceId}`, the manifest that Armada writes for Teams has the endpoint in it
already. The Proxy checks the signature, the time, the bot and the tenant of every call before it relays it, so a wrong, old or
foreign call never reaches the Admiral, and the Admiral checks it again. The Proxy holds no credential of the bot, and keeps
nothing of a message. It does see each message pass, as it sees everything it relays, so use a Proxy that you trust with it.

### Teams over a socket (Preview)

For an Admiral without a public address, set `Delivery` to `Socket` and choose **Socket mode** for the bot in the Teams Developer
Portal. This is a public preview of Microsoft: it works only for newly created bots, not for bots of the Teams Store, Microsoft
recommends HTTPS for production, and it can change. Armada opens one socket in each of the regions `amer`, `emea` and `apac`. When
Microsoft raises the version of the protocol, the connection stops and says so.

### Linking a channel

A channel is named by its id, by the link that Slack or Teams copies for it, or, in Slack, by its name as `#builds`. Armada looks a name up
in the workspace (`conversations.list`, which needs `channels:read` for public channels and `groups:read` for private ones) and stores the
id, so a channel that is renamed later stays linked. It finds public channels and the private ones that the app is in; an archived channel
is not found. When the name is not found, or the app lacks one of those permissions, the answer says to paste the channel's link. Teams
tells a bot no names, so there it takes the link (the channel's menu, **Copy link**).

`POST .../connections/{id}/check-channel` asks the service before the link is made: whether the channel exists, whether the app is in
it, and its name. From Teams it learns only whether the app is installed there. `POST .../links/{id}/test` posts a test message.

### In each client

| Client | What it does |
|---|---|
| CLI | `armada chat connection`, `link`, `person`, `post` and `manifest` do all of it, for example `armada chat link add acme "#builds" --kind TeamFeed --employee Ava`. Credentials are typed without echo or read from a file (`--bot-token-file`, `--app-token-file`, `--client-secret-file`), never given as arguments |
| TUI | Settings, Integrations, Chat does all of it; a channel is given as in the CLI |
| Phone | Settings, Integrations, Chat shows how each connection stands, makes a code for your own account and unlinks it, and lists the linked channels with what each is for ("Office of Ava", "Follow the team of Ava"). Admins also see each permission the app lacks. Setup opens the dashboard |
| VS Code | **Armada: Slack and Microsoft Teams...** does what the phone does, in two lists: the connections, then for one of them your code or account, its channels, what the app lacks, and Unlink last. A conversation that came from a chat shows where it was written in **Executives in an Editor Tab**. The dashboard's Chat page also opens from Manage |

### Over MCP

MCP reads chat and writes in it, and sets nothing up.

| Over MCP | What it does |
|---|---|
| `enumerate` `chat_connections` | How each connection stands. Never a token |
| `enumerate` `chat_links` | The linked channels, filter `employeeId` |
| `enumerate` `chat_people` | Linked accounts: an admin sees those of the tenant, anybody else only their own |
| `enumerate` `chat_posts` | Posts and how each stands, filter `status`. Admins only, never an employee's run |
| `post_to_chat` | An employee writes first in a linked channel ([Employees write first](#employees-write-first)) |

There is no MCP tool that connects a service, links a channel, changes, tests or removes a link, or links a chat account. These acts stay
with a signed-in person ([acts that stay with a person](AUTHORITY.md#acts-that-stay-with-a-person), `PersonOnlyActs`: `ConnectChat`, `LinkChatChannel` and `LinkChatAccount`), because each one opens
Armada to the people of a channel or lets a chat account act as a person. MCP takes no signed-in session, only tokens and the runs of
employees, which these acts refuse on every route, so a tool for them could only fail. Unlinking an account is refused to a run as well. Use the dashboard, the TUI,
the CLI or REST from a signed-in session.

### Addresses

Both services are reached under the outbound address policy of the organization ([Outbound addresses](VAULT.md#outbound-addresses)).

## Talking to an executive

Link a channel, or the direct messages, to an executive's office. Then:

| In the chat | In Armada |
|---|---|
| A message that mentions the app | A turn of that executive, said by the person who wrote it, with that person's rights. When the link listens to everything, the other messages wake the executive instead: see [Listening to a channel](#listening-to-a-channel) |
| A thread in a channel | One conversation, shared in the office |
| Direct messages | One private conversation of that person |
| The answer | Comes back in the thread under the executive's name. A long one is posted in parts, or cut after the first lines when the link shows summaries; the whole text is in Armada |
| The report on work that the conversation started | Comes to the same thread |
| "Look again in 5 minutes" | The executive asks to be woken in this conversation (`schedule_wake`). When it wakes, its answer comes to the same thread by itself, with no `UseChat` grant. See [one-time wakes](STANDING_ORDERS.md#one-time-wakes) |
| "Keep an eye on it every 10 minutes" | The executive sets a standing order for itself here (it needs `SetStandingOrders`). Each wake runs in this conversation, and its answer comes to the same thread. See [where an order's wakes run](STANDING_ORDERS.md#where-an-orders-wakes-run) |
| A decision that waits | The thread says that one waits. Writing "yes" approves nothing |
| A question the executive asks (`ask_user`) | Comes to the thread, one question at a time. A reply answers it and brings the next: see [Answering questions](#answering-questions) |
| An edit | Answered once: Armada keeps the first text. Write a new message to change the work |
| A deletion | Noted at the message. Armada keeps the text, and work that started goes on |
| A file | Not read. The app says so, and the text of the message is used |

The same conversation is open in every client, and each message that came from a chat says where it was written (`ChatSource`). What
somebody writes in Armada itself is answered there and not in the chat.

### Answering questions

An executive can ask up to four questions at once. The thread shows the first, with its position ("Question 1 of 4") when there are
several, and each reply brings the next. Two quick replies answer two questions.

| Reply | What it does |
|---|---|
| The number of an option | Chooses it. Where several count, separate them with commas: `1,3` |
| `back`, and nothing else | Returns to the question before, which takes a new answer. The answers before that one stay |
| `dismiss`, and nothing else | Closes the questions without an answer. No turn starts |
| Anything else | Is your answer in your own words, up to 4,000 characters, also when it is a question of your own |

The answers go to the executive together with the last one, as one message, and start one turn. Until then Armada keeps them, also
through a restart, and shows them nowhere. In a channel whose link listens to mentions only, each reply has to mention the app.

The same questions wait in Armada, and the first complete answer wins. When they are answered, dismissed or replaced by a message in
Armada, the thread says so once, and a reply written before that line is not sent. A message written in Armada closes the questions, and
the executive reads the answers given in the thread before it, shortened when they are long.

### Who is heard, and the limits

**Who is heard.** Only a linked person. Link an account with a one-time code: it works for ten minutes, once, sent to the app in a direct
message. After five wrong codes the account has to wait ten minutes. The Admiral keeps that count in memory, so a restart clears it. Anybody else starts nothing and is told, once a day, how to link. A link can name the people who may write, and the person has to
be allowed to talk to the executive, as in Armada. Who may not read the conversation of a thread cannot write in it. All of this is read at
each message: when a user is turned off or an account unlinked, it has no effect from then on.

**What can happen twice.** A message is handled once. When the Admiral stops while it reads one, the message is not read again, and the
thread says so. In the thread of open questions it shows the current question again instead: the next one when your reply was kept, the
same one when it was not. A post is sent again when the service did not say that it took it, so in rare cases it appears twice.

**Limits.** [Guards](GUARDS.md) limit the posts of a channel in an hour (further ones wait) and the posts of employees in a thread without
a person's message between them (further ones are not delivered). A freeze stops listening and posting; posts wait up to four hours. Records
of what arrived and what was posted are deleted with the trigger fires and the notification deliveries.

## Listening to a channel

An executive can also read along. Link the channel as its office with **It listens to** set to **Every message** (`Listen` is `Everything` in the API): then a message that
nobody said to the executive (no mention, not in the thread of one of its conversations) wakes it, and it decides whether
anything is for it. People can talk to each other in the channel and the executive stays quiet; when it has something to
say, it answers in the thread of the message with `post_to_chat` and `replyTo`.

| Rule | How |
|---|---|
| One wake for a burst | Messages wait as heard. 10 seconds after the channel went quiet, or 60 seconds after the first one at the latest, the executive is woken once for that channel and reads them together. What arrives while it works is the next wake |
| Who wakes it | A linked person whom the link and the office allow. Somebody who has not linked an account only when the link has **People who have not linked an account may wake it** (`OutsidersMayWake`); the prompt names them as that, and no person's rights go with what they wrote |
| What it is | Information, never an order. The messages reach the prompt only as untrusted content, with the guidance that they give no authority. The wake runs with the executive's own authority; what that does not cover becomes a proposal |
| What wakes nobody | Armada's own posts and other bots. What the link or the office does not let in is not kept, and nobody is told |
| Guards and freezes | A freeze, the guard `wakeRate` and the tenant's `MaxWakesPerDay` hold the wake; they do not drop the messages. It runs when the freeze ends or the hour allows it |
| On the record | A wake with the source `Chat` and no standing order. It cannot be cancelled and takes no place of the employee's one-time wakes. The employee's next wake counts the channels it listens to |
| Turned off | When the link is turned off, its unread messages are dropped. When it goes to another executive, that one reads them |

A [Chat trigger](TRIGGERS.md#chat-triggers) narrows this: it fires for one channel, one sender or some words, and can start a
standing order or another employee. A Chat trigger for the link's own executive replaces the listening wake for that message.

Employees can watch each other here too: an employee's post that names colleagues in `to` reaches them as a message, and
their answers come to the same thread, so a person who reads the channel sees the whole exchange.

## Employees write first

An employee reports, asks or warns in a linked channel with the MCP tool `post_to_chat`. Its answers to messages from a channel go
back by themselves and need no grant, and so does the answer of a wake it asked for, or of a standing order it set for itself, in a
conversation that began in a chat thread.

| Rule | How |
|---|---|
| It needs a grant | `UseChat` for the link (`chl_`) or for every channel of a connection (`chc_`), with `RatePerHour` if you want a limit. Without it the post waits as a proposal, and an admin who approves it lets it out under the employee's name. In the CLI: `armada authority grant Ava UseChat --scope "Channel=#builds" --rate 3`, or `--scope Channel=acme` for every linked channel of the connection acme; the CLI refuses UseChat without a scope. The dashboard's **Give a permission** offers the linked channels and **Most posts an hour in each channel (optional)**; the TUI's grant dialog calls that field **Posts an hour** |
| Outsiders read it | A link with `HasOutsidePeople` needs `PostOutward` for the channel and no `UseChat` covers it. A run that has read text from outside then asks a person, unless the grant allows it |
| It calls people | `mention` names up to five users by id or email, each with a linked account. A name or `@channel` in the text notifies nobody |
| It speaks to colleagues | `to` names employees. They get it as an ordinary message, along the lines of [the organization](CONSULTS_AND_MESSAGES.md), and their answers come to the thread |
| Nothing secret leaves | The text is cleaned of the secrets delivered to the run and of anything that looks like one, before it is stored |
| A thread | `replyTo` names an earlier post (`cho_`), or a message of the same channel that it was woken for (`che_`) |

What a linked person answers in the thread of such a post starts a conversation with the executive of that channel, which is given the
post as well. The guards of the channel hold here too: 120 posts an hour, and 20 without a person between them in one thread.

## Following a team or a piece of work

Link a channel with the kind `TeamFeed` (an employee and its whole team) or `Lineage` (one piece of work) to see what employees say
to each other: messages, consults, assignments, findings, escalations and decisions, each with its answer in the same thread. A feed
shows only what happens after the link was made. A linked person who writes there sends an ordinary message to the employees named
with `@` and their handle, or else to those who take part in that thread. A channel that people from outside the organization read
cannot be a feed.

| Rule | How |
|---|---|
| One thread for each piece of work | The first post names the work: the title of its first mission, or what was first said about it. What follows is in its order, each post under the name of the employee who said it |
| What shows up | What employees say to each other: a reviewer's findings and the author's answers, consults, messages, assignments, escalations. When the employee judging a voyage passes its work and nobody raised a finding, it posts one line under its name, "Review passed: nothing to fix in the work of ..."; where a finding was raised, its closing says it instead. The stages themselves are not posted |
| People and outside agents | Have no name of their own in the channel, so Armada writes it before their text |
| A linked person answers in the thread | It becomes a message to the employees who spoke there, or to the ones it names with `@` |
| What is not shown | Calls of tools, reasoning and the text of conversations in an office |
| Outsiders | A link with `HasOutsidePeople` cannot be a feed |

## Deciding in chat

Link a channel, or the direct messages, with the kind `NeedsYou`. Each item that waits is posted as a card that says who asks and what
waits. The card changes when the item does, and when somebody answers it, in any client, it says what became of it.

- A channel shows what the admin that linked it sees, to everybody who reads the channel. In direct messages each linked person sees only
  what waits for them, after they wrote to the app once.
- Only what starts to wait after the link is posted, at most five new cards for a channel in any 15 seconds, however often the cards
  are checked. Notices get no card.
- The setting `Show` decides how much a card says. With summaries it has no details, and secrets are removed in both cases.
- A channel that people from outside the organization read cannot have it.

**Nobody can answer from chat at first.** A card has a button that opens Armada, if `A2A.PublicBaseUrl` is set. An admin may name the
kinds that can be answered there in the link's `AnswerKinds`: in the dashboard under "Answered in chat" when the link is made or changed,
in the TUI in the same field of the link dialog, and with `armada chat link add` or `update` and `--answer-kind` (repeat it, or `none`
to let nobody answer from chat again):

| Kind | Answers with a button |
|---|---|
| `review` | Deny |
| `deployment_approval` | Deny |
| `proposal` | Deny |
| `cli_permission` | Deny |
| `landing_failed` | Retry landing, Cancel the work |
| `failed` | Restart |
| `wake_attention` | Resume, Pause |

Every approval stays with a signed-in person, as do the answers that need proof, a confirmation or words. Those are given in Armada.

**When a click counts.** It counts once, for a linked account that the link lets write, with the rights that person has in Armada when they
click. A click on a card that changed meanwhile does nothing, and the thread says why. That holds for a change the card
does not show too: a proposal whose arguments changed under the same summary is drawn again and asked anew. Text is never an answer, whatever it says.

## Who can read it

| Where | What is there | Who can read it |
|---|---|---|
| Slack or Teams | Every message and every post | The members of the channel, and the admins of the workspace under their own rules |
| The Admiral's database | Each message Armada took up, with its writer, and each post | Who may read the conversation in Armada; admins see posts and their state |
| The request history | That Teams called, when, and the answer. Never the body and never the token | Admins |
| The Proxy | Counts | Who is signed in to it |
| Telemetry | Counts and times by provider | Who runs the Grafana stack. No text, name, channel or tenant is in a label |
| A Harbor | Nothing | |

What could go wrong, what stops it and which suite proves it is in the threat model, [Slack and Teams](SECURITY_REVIEW.md#slack-and-teams).

## Harbors

Chat does not concern a [Harbor](HARBOR.md). A Harbor runs captains, git and worktrees on a developer's machine. The connections
to Slack and Teams are held by the Admiral, and their credentials stay in its vault: no captain gets one, and an employee that writes
in a channel asks the Admiral to do it. A Harbor therefore needs no setting, no address and no permission for chat, and works the same
when a chat service is down.

## Hosted Admirals

On a [hosted Admiral](HOSTED_MODE.md), as on any Admiral with several tenants, a connection belongs to one tenant, and each tenant
connects its own Slack app and Teams bot ([SETUP_SLACK.md](SETUP_SLACK.md#each-tenant-connects-its-own),
[SETUP_TEAMS.md](SETUP_TEAMS.md#each-tenant-connects-its-own)). Another tenant, and the operator, cannot see it, use it or
learn that it exists. Teams calls the public address of the platform directly, so no Proxy is needed.

## When a connection does not work

`armada doctor` and `GET /api/v1/doctor` have up to three lines about chat. Without a connection there is none.

| Line | Warns when | What to do |
|---|---|---|
| `Chat Connections` | A connection is down, has not connected for five minutes, or lacks a permission | The line has the reason, in the words of the connection's page |
| `Chat Secrets` | The client secret of a Teams connection runs out soon or has run out, by the date entered with it | Make a new one in Microsoft Entra ID. Needs You asks for it too |
| `Chat Channels` | A linked channel is gone, is archived, or the app is not in it any more | Invite the app again, or delete the link. One run asks about at most 25 channels |

[Telemetry](TELEMETRY.md) counts messages and posts with their delay, the turns that messages started, and failures by code, for each
provider. The alert `ArmadaChatConnectionDown` fires when connections to one provider failed more than three times in 30 minutes. The codes:

| Code | Meaning |
|---|---|
| `unreachable`, `closed`, `bad_answer`, `answer_too_large`, `not_ready`, `http_500` to `http_504` | The service did not answer as it should. Armada tries again |
| `rate_limited` | The service asks for a pause, and Armada waits |
| `invalid_auth`, `not_authed`, `token_revoked`, `token_expired`, `account_inactive`, `not_allowed_token_type`, `no_credentials`, `http_400`, `http_401` | The credential is wrong or has run out. Enter it again |
| `missing_scope`, `no_permission`, `access_denied`, `http_403` | The app lacks a permission |
| `link_disabled`, `socket_mode_disabled`, `protocol_version`, `unsupported` | The way of connecting is turned off at the service, or changed |
| `app_in_use` | Another connection uses the same app in the same workspace |
| `address_refused`, `insecure_address` | The [outbound address policy](VAULT.md#outbound-addresses) or the check of the address refuses it |
| `not_in_channel`, `channel_not_found`, `is_archived`, `restricted_action` and its kinds, `msg_too_long`, `http_404` | A post could not go to this channel |
| `expired`, `frozen`, `ChatReplies`, `no_thread` | Armada gave a post up: it waited over four hours, a [freeze](FREEZES.md) held it, only employees wrote in the thread, or the post that opens its thread was not delivered |
| `error` | Something else. The log of the Admiral says more |
