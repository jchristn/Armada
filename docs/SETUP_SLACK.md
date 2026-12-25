# Setting up Slack

Follow this page to connect one Slack workspace to Armada, step by step. It is written for a person who has never done it,
and it takes about 15 minutes. What chat does once it works is in [CHAT.md](CHAT.md); Microsoft Teams is in [SETUP_TEAMS.md](SETUP_TEAMS.md); the
full exit check with a real workspace is in [CHAT_REAL_WORKSPACE_CHECK.md](CHAT_REAL_WORKSPACE_CHECK.md).

Everything here happens in **your tenant**: the tenant you sign in to. Each tenant of an Admiral connects its own Slack app
with its own tokens, and no other tenant can see or use them ([Each tenant connects its own](#each-tenant-connects-its-own)).

The Slack labels on this page were checked against Slack's public documentation on 2026-12-20
([app manifests](https://docs.slack.dev/app-manifests/configuring-apps-with-app-manifests/),
[Socket Mode](https://docs.slack.dev/apis/events-api/using-socket-mode/),
[apps.connections.open](https://docs.slack.dev/reference/methods/apps.connections.open/),
[app settings quickstart](https://docs.slack.dev/app-management/quickstart-app-settings),
[tokens](https://docs.slack.dev/authentication/tokens/)). Slack changes its pages now and then. Where a label may read a
little differently, this page says what to look for.

## What you need

| What | Why |
|---|---|
| An Armada account that is an **admin of your tenant** | Connecting a chat service is an act of a tenant admin, signed in as a person. A token, an employee or an MCP tool cannot do it |
| A Slack account that may **create and install apps** in the workspace | A workspace admin, or a workspace whose settings let members install apps. If you may not, Slack shows "Request to Install" instead of "Install"; ask a workspace admin to approve it |
| An executive in Armada | It answers what people write to the app. Create one first if you have none (Executives, **New executive**, or `armada executive create`) |
| Nothing public | Slack needs no public address for your Admiral. The Admiral opens the connection to Slack itself (Socket Mode) |

Values you will collect, and where each one goes:

| Value | Looks like | Where it comes from | Where it goes in Armada | Stored |
|---|---|---|---|---|
| The manifest | JSON | Armada prints it | You paste it into Slack | Nowhere; it holds no secret |
| App-level token | `xapp-1-...` | Slack: **Basic Information**, **App-Level Tokens** | Field **App-level token** (dashboard), or the prompt `App-level token (starts with xapp-):` (CLI) | Vault secret `chat.<connection id>.app`, kind `Token` |
| Bot token | `xoxb-...` | Slack: **OAuth & Permissions**, **Bot User OAuth Token** | Field **Bot token** (dashboard), or the prompt `Bot token (starts with xoxb-):` (CLI) | Vault secret `chat.<connection id>`, kind `Token` |

Armada creates both vault secrets itself, in your tenant's vault, when you connect. You never create them by hand, and Armada
never shows them again. `armada secret list` and the dashboard's **Settings**, **Security**, **Vault** show them by name only.

**Never paste a token** into a chat message, a ticket, a command line argument, an environment variable of a captain, a
standing order or a prompt. Type it only into the two Armada fields, the CLI prompt that does not echo, or a file you name with
`--app-token-file` or `--bot-token-file` and delete afterwards. Slack's **Signing Secret**, **Client Secret** and
**Verification Token** on the Basic Information page are not needed at all: leave them where they are.

## 1. Sign in to your tenant

**Dashboard.** Open your Admiral's address, for example `https://armada.example.com/dashboard`. Enter your email and choose
**Continue**. When your email belongs to more than one tenant, choose the tenant, then enter your password. Everything below
happens in the tenant you chose.

**CLI.** Always name the Admiral with `--server`, or set a profile once:

```bash
armada login --server https://armada.example.com --email you@example.com --tenant ten_your_tenant
armada whoami --server https://armada.example.com
```

`--tenant` is needed only when your email is in more than one tenant. `armada whoami` shows the tenant you are in.

## 2. Get Armada's manifest

The manifest tells Slack everything about the app: its name, its bot user, the scopes, the events and that Socket Mode is on.

**Dashboard.** Go to **Settings**, the **Integrations** tab, **Chat** (the address is `/dashboard/server?tab=integrations&part=chat`). With no connection yet you
see two cards: choose **Connect Slack**. With a connection already there, **Connect Slack** is a button at the top right.
The page **Connect Slack** opens. Its first step, **Create the app**, has the button **Create the app in Slack**: it opens
Slack with the manifest filled in. If nothing is filled in, open **Nothing filled in?** and choose **Copy the manifest**.

**CLI.**

```bash
armada chat manifest Slack --server https://armada.example.com --output slack-manifest.json
armada chat manifest Slack --server https://armada.example.com --json
```

The first saves the manifest to a file and prints the next steps in short. The second prints `CreateUrl` too, the link that
opens Slack with the manifest filled in. `--name "Acme Armada"` changes the app's name (at most 30 characters); people see
that name in Slack.

The manifest asks for these bot scopes: `chat:write`, `chat:write.customize`, `app_mentions:read`, `channels:history`,
`groups:history`, `im:history`, `users:read`, `channels:read` and `groups:read`. It subscribes to the bot events
`app_mention`, `message.channels`, `message.groups` and `message.im`, turns on interactivity and turns on
`socket_mode_enabled`. What each scope is for is in [CHAT.md](CHAT.md#slack).

## 3. Create the app in Slack

1. Open https://api.slack.com/apps (sign in to Slack in the browser if it asks). If you used **Create the app in Slack** or
   the `CreateUrl`, Slack opens at step 3 with the manifest already there.
2. Choose **Create New App**, then **From a manifest**. (Slack may show this as "From an app manifest". Do not choose "From
   scratch".)
3. **Pick a workspace to develop your app in**: choose your workspace in the list, then **Next**.
4. Paste the manifest into the box. Slack accepts JSON and YAML: if the box has tabs, choose the **JSON** tab first. Choose
   **Next**.
5. Slack shows a summary of the scopes and events. Check that it lists the scopes of step 2, then choose **Create**.

You land on the app's **Basic Information** page. Keep this browser tab open.

## 4. Make the app-level token (`xapp-`)

The manifest cannot make this token, so you make it by hand. Armada uses it to open the Socket Mode connection
(`apps.connections.open` takes only an app-level token with the scope `connections:write`).

1. On **Basic Information**, scroll down to **App-Level Tokens**.
2. Choose **Generate Token and Scopes**.
3. **Token Name**: anything, for example `armada-socket`.
4. Choose **Add Scope** and pick `connections:write`. It is the only scope this token needs.
5. Choose **Generate**.
6. Copy the token. It starts with `xapp-`. Choose **Done**.

You can see it again later under **Basic Information**, **App-Level Tokens**, by choosing the token's name.

## 5. Check that Socket Mode is on

The manifest turns it on. To check: in the left menu under **Settings**, choose **Socket Mode**. **Enable Socket Mode** should be
on. If it is off, turn it on. (When you turn it on there before step 4, Slack walks you through making the app-level token
itself.)

## 6. Install the app and copy the bot token (`xoxb-`)

1. In the left menu under **Features**, choose **OAuth & Permissions**. (The menu item **Install App** under **Settings** shows the
   same button.)
2. Choose **Install to Workspace**. (Slack may write "Install to *your workspace name*". If you see **Request to Install**, a
   workspace admin has to approve the app first.)
3. Slack lists what the app may do. Choose **Allow**.
4. Back on **OAuth & Permissions**, under **OAuth Tokens**, copy the **Bot User OAuth Token**. It starts with `xoxb-`.

There is no **User OAuth Token** to copy: Armada needs only the bot token.

## 7. Connect it in Armada

**Dashboard.** Back on the page **Connect Slack**, step **Copy two tokens from its pages**:

1. Paste the `xapp-` token into **App-level token**.
2. Paste the `xoxb-` token into **Bot token**.
   Each field says at once when you pasted the other kind of token.
3. If your tenant has more than one executive, **Choose who answers you**: pick the executive that answers direct messages to
   the app.
4. Choose **Connect**.

The connection is named **Slack** (or **Slack 2** when that name is taken). Rename it later with **Edit**, **Name in Armada**.
The connection's page opens and shows **State**. Wait for **Connected** (a few seconds).

**CLI.**

```bash
armada chat connection add acme --provider Slack --server https://armada.example.com
```

It asks `App-level token (starts with xapp-):`, then `Bot token (starts with xoxb-):`, without echo. To read them from files
instead (for example in a script), give `--app-token-file ./xapp.txt --bot-token-file ./xoxb.txt`, and delete the files after.
The command waits up to 20 seconds and prints the state. Then make the executive answer direct messages:

```bash
armada chat link add acme direct --kind Office --employee Ava --server https://armada.example.com
```

**TUI.** `armada tui --server https://armada.example.com`, then **Settings**, **Integrations**, **Chat**, does the same as the CLI.

## 8. Link your own Slack account

Armada acts on a message only when it knows which Armada person wrote it. You link your account once, with a one-time code.

**Dashboard.** On the connection's page, **Finish setting up**, step **Send a code to the app**, shows `link ABCDEFGHJK` and
**Open it in Slack**. Later the same is under **Settings**, **Integrations**, **Chat**, **Your chat account**, **Get a code**.

**CLI.**

```bash
armada chat person link acme --server https://armada.example.com
```

**Phone.** Settings, Integrations, Chat, the connection, **Get a code**.

Then, in Slack, open the app (left sidebar, **Apps**, the app's name; or search for it), and in its **Messages** tab send
`link ABCDEFGHJK` within ten minutes. The app answers "Linked. From now on what you write here counts as ...". Every person who
wants to talk to an executive does this for their own account.

## 9. Say hello, then add channels

**Direct messages.** Write to the app, for example `What are you working on?`. The executive answers in the same chat. In the
dashboard, when the first answer was posted, **Finish setting up** goes away and the page says "It works. To talk in a channel,
or to follow a team there, choose Link a channel."

**A channel.** For each channel the app is to work in:

1. In Slack, open the channel and type `/invite @Armada` (the app's display name), then send. Or open the channel's name at the
   top, **Integrations**, **Add apps**. A private channel works the same way.
2. In Armada, link the channel and say what it is for.

**Dashboard.** **Settings**, **Integrations**, **Chat**, **Channels**, **Link a channel** (or the same button on the connection's page):

| Field | What to choose |
|---|---|
| **Connection** | Your Slack connection. The field shows only when you have more than one connection |
| **Which channel?** | **A channel**, then **Name or link of the channel**: type `#builds`, or paste the link (in Slack: right-click the channel, **Copy**, **Copy link**). Or **Direct messages to the app** |
| **What is it for?** | **Talk to an executive** (then **Executive**), **Follow a team** (then **Manager**), **Follow one piece of work**, or **What needs you** |
| **It listens to** (under **How much**, which opens with a click) | **Only messages that mention the app**, or **Every message** (the executive then reads along and decides itself whether to answer) |
| **Who may write** (under **How much**) | Everybody who linked an account, or **Only these people** |

Choose **Link it**. Armada checks the channel with Slack first and says what is in the way (for example that the app is not in
the channel yet). Then use **Test** on the link's row: a short test message appears in the channel.

**CLI.**

```bash
armada chat link add acme "#builds" --kind Office --employee Ava --server https://armada.example.com
armada chat link add acme "#ava-team" --kind TeamFeed --employee Ava --server https://armada.example.com
armada chat link add acme direct --kind NeedsYou --server https://armada.example.com
armada chat link test "#builds" --server https://armada.example.com
```

A name is looked up in the workspace and the channel's id is stored, so renaming the channel later keeps the link. If the name
is not found, paste the channel's link instead.

## 10. Let an employee write first (optional)

Answers to people need no permission. For an employee to post on its own (a report, a warning) in a linked channel, give it
**UseChat** for that channel, with a limit of posts an hour. Without it, what it writes waits in Needs You as a proposal.

**Dashboard.** **Organization**, the employee, the **Permissions** tab, **Give a permission**. In **What it may do**, choose
**Write first in a chat channel**. In **In which channels?**, pick the channel (or **Every linked channel of
Slack**). Set **Most posts an hour in each channel (optional)**, then choose **Give permission**. You may be asked for your password.

**CLI.**

```bash
armada authority grant Ava UseChat --scope "Channel=#builds" --rate 3 --server https://armada.example.com
```

`--scope Channel=acme` covers every linked channel of the connection `acme`.

## 11. Check that it works

| Where | What you should see |
|---|---|
| Armada, the connection's page (or `armada chat connection show acme --server ...`) | **State** `Connected`, a workspace name under the title, and no list under "The app was not allowed everything" |
| Slack, the app's **Messages** tab | The answer "Linked. ..." to your code, then the executive's answer to your hello |
| Slack, a linked channel | The test message; a mention such as `@Armada what is the state of the nightly build?` is answered in the message's thread under the executive's name |
| Armada, **Executives**, the executive | The same conversation, marked as written in Slack |
| `armada doctor --server ...` | No warning on the lines `Chat Connections` and `Chat Channels` |

## Each tenant connects its own

Every chat setting of Armada belongs to one tenant. On an Admiral with several tenants, each tenant admin repeats this page in
their own tenant, with **their own Slack app**.

| Belongs to the tenant | Who sets it |
|---|---|
| The connection: its name, the app-level token and the bot token | A tenant admin of that tenant, signed in |
| The two vault secrets `chat.<connection id>` and `chat.<connection id>.app` | Armada, in that tenant's vault |
| Channel links, what each is for, who may write | A tenant admin |
| Linked accounts | Each person links their own; a tenant admin sees and may unlink those of the tenant |
| UseChat and PostOutward grants | A tenant admin, for the tenant's employees and the tenant's links only |
| Chat guards `chatPostRate` and `chatReplies` | A tenant admin: `armada guard set chatPostRate 60 --server ...` (on a hosted Admiral only stricter than the server's) |
| Allowed outbound networks | A tenant admin ([VAULT.md](VAULT.md#outbound-addresses)); Slack is on public addresses, so this is rarely needed |

What tenants cannot do:

- A tenant never sees, uses, changes, tests or removes another tenant's connection, links, linked accounts or posts. It gets
  "not found" for all of them, and they are in none of its lists, live events or doctor lines.
- A tenant cannot grant UseChat on another tenant's channel or connection, nor link a channel through it.
- A message that arrives through a tenant's app goes to that tenant alone, and a code from one tenant links nothing through
  another tenant's app.
- One Slack app in one workspace can be connected only once on an Admiral. A second tenant that enters the same app's tokens
  sees `app_in_use` ("This app is in use already in this workspace"), without being told which tenant has it. Create an app
  of its own for each tenant, from the same manifest.

A **server admin** (operator) has no view into a tenant's chat setup either: signed in, the operator sees only the connections
of the operator's own tenant, as [HOSTED_MODE.md](HOSTED_MODE.md) promises. Only counts by provider, without a tenant, are in the
[telemetry](TELEMETRY.md).

**Server-wide for Slack:** nothing. Slack needs no public address, no setting in `settings.json` and no restart.

## Troubleshooting

First look at the connection's page (or `armada chat connection show acme --server ...`): **State**, the reason under it, and
the permissions the app lacks. Then `armada doctor --server ...` and `armada chat post list --server ...`.

| What you see | Likely cause | What to do |
|---|---|---|
| "This is the bot token. The app-level token starts with xapp-." (or the other way round) | The two tokens were pasted into each other's place | Paste each into its own field |
| State **Needs you to act** (`Failed` in the API), `invalid_auth`, `not_authed` or `token_revoked` | A token was mistyped, revoked, or the app was reinstalled and has a new bot token | Dashboard: **Edit** (or **Replace the tokens**), paste both again. CLI: `armada chat connection update acme --replace-credentials --server ...` |
| `not_allowed_token_type` | The bot token was given where the app-level token belongs | Make the `xapp-` token of step 4 and enter it again |
| `socket_mode_disabled` or `link_disabled` | Socket Mode is off at the app | Slack: **Settings**, **Socket Mode**, **Enable Socket Mode** on. Then **Try again** in Armada |
| "The app was not allowed everything" lists scopes | The app was installed before the scopes were in its manifest, or a workspace admin removed some | Slack: **OAuth & Permissions**, **Reinstall to Workspace**, **Allow**. If the bot token changes, enter it again |
| `app_in_use` | The same app is connected already on this Admiral (in your tenant or another one) | Create a new app from the manifest for this connection, or remove the other connection |
| The app does not answer in a channel | The app is not in the channel, the channel is not linked, or your account is not linked | `/invite @Armada`; **Link a channel**; send a new code. `armada chat person list --server ...` shows linked accounts |
| The app answers "I do not know who you are in Armada" | Your Slack account is not linked | Step 8 |
| The app answers "This code does not work" | It ran out (ten minutes), was used, was made for another connection, or was sent in a channel instead of a direct message | Get a new code and send it in the app's **Messages** tab |
| `#name` is not found | The channel is private and the app is not in it, or it is archived | Invite the app first, or paste the channel's link |
| `address_refused` | On the Admiral's machine, Slack's host name leads to a private address (a proxy or a DNS filter), and Armada reaches public addresses only | Allow that address under **Settings**, **Integrations**, **Outside Agents**, **Private networks Armada may reach** ([VAULT.md](VAULT.md#outbound-addresses)) |

## Removing it

1. In Armada: **Settings**, **Integrations**, **Chat**, the connection, **Remove**, then **Remove** again. Or:

   ```bash
   armada chat connection remove acme --yes --server https://armada.example.com
   armada secret list --server https://armada.example.com
   ```

   This deletes the connection, its channel links, its linked accounts and its two vault secrets. Conversations stay. The
   secret list no longer shows `chat.<connection id>` or `chat.<connection id>.app`. Take back UseChat grants that named the
   connection's channels on the employee's **Permissions** tab, or with `armada authority revoke`.
2. In Slack, at https://api.slack.com/apps, choose the app:
   1. **Basic Information**, **App-Level Tokens**, the token, **Revoke**.
   2. **Install App** (or **OAuth & Permissions**), **Revoke All OAuth Tokens** or **Uninstall** (Slack names it one way or the other).
   3. **Basic Information**, at the bottom, **Delete App**, and confirm.
