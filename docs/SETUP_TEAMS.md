# Setting up Microsoft Teams

This page connects one Microsoft Teams bot to Armada, step by step, for a person who has never done it. It takes about 30
minutes. What chat does once it works is in [CHAT.md](CHAT.md); Slack is in [SETUP_SLACK.md](SETUP_SLACK.md); the full exit
check with a real tenant is in [CHAT_REAL_WORKSPACE_CHECK.md](CHAT_REAL_WORKSPACE_CHECK.md).

Everything in Armada here happens in **your Armada tenant**: the tenant you sign in to. Each Armada tenant connects its own
bot with its own app id, client secret and Microsoft tenant id, and no other tenant can see or use them
([Each tenant connects its own](#each-tenant-connects-its-own)). Two kinds of "tenant" appear on this page: your **Armada
tenant**, and your **Microsoft tenant** (the Microsoft Entra directory your Teams belongs to, a GUID).

The Microsoft labels on this page were checked against Microsoft's public documentation on 2026-12-20
([Create an Azure Bot resource](https://learn.microsoft.com/en-us/azure/bot-service/abs-quickstart?view=azure-bot-service-4.0),
[Connect a bot to Teams](https://learn.microsoft.com/en-us/azure/bot-service/channel-connect-teams?view=azure-bot-service-4.0),
[Add a client secret](https://learn.microsoft.com/en-us/entra/identity-platform/how-to-add-credentials?tabs=client-secret),
[Developer Portal](https://learn.microsoft.com/en-us/microsoftteams/platform/concepts/build-and-test/teams-developer-portal),
[Delivery methods](https://learn.microsoft.com/en-us/microsoftteams/platform/agents-in-teams/configure-delivery-methods-for-agents),
[Prepare your tenant](https://learn.microsoft.com/en-us/microsoftteams/platform/concepts/build-and-test/prepare-your-o365-tenant),
[Upload a custom app](https://learn.microsoft.com/en-us/microsoftteams/platform/concepts/deploy-and-publish/apps-upload)).
Microsoft renames portal items now and then. Where a label may read a little differently, this page says what to look for.

## What you need

| What | Why |
|---|---|
| An Armada account that is an **admin of your Armada tenant** | Connecting a chat service is an act of a tenant admin, signed in as a person. A token, an employee or an MCP tool cannot do it |
| An Azure subscription, and the right to create resources in a resource group | The bot is an **Azure Bot** resource. The free pricing tier (F0) is enough for Teams |
| The right to register an app in Microsoft Entra ID | Creating the Azure Bot registers its app. Many organizations allow this to every member; otherwise ask for the Application Developer role |
| Teams that allows custom apps | A Teams admin turns on **Upload custom apps** ([step 8](#8-let-teams-take-the-app-teams-admin)) |
| An executive in Armada | It answers what people write to the bot. Create one first if you have none (Executives, **New executive**, or `armada executive create`) |
| One way for Microsoft to reach Armada | See [Choose how messages reach Armada](#2-choose-how-messages-reach-armada) |

Values you will collect, and where each one goes:

| Value | Looks like | Where it comes from | Where it goes in Armada | Stored |
|---|---|---|---|---|
| Microsoft App ID (bot id) | GUID | Azure Bot, **Settings**, **Configuration**, **Microsoft App ID** | Field **Bot ID (app ID)**, or `--app-id` | In the connection (not secret) |
| App Tenant ID (Microsoft tenant id) | GUID | Azure Bot, **Configuration**, **App Tenant ID**; also Microsoft Entra, **Overview**, **Tenant ID** | Field **Tenant ID**, or `--tenant-id` | In the connection (not secret) |
| Client secret **Value** | About 40 characters | Microsoft Entra, the app registration, **Certificates & secrets**, **Client secrets** | Field **Client secret**, or the prompt `Client secret (its Value, not its ID):` | Vault secret `chat.<connection id>`, kind `Token`, with its end date |
| The day the secret expires | A date | Shown next to the secret | Field **The secret ends on (optional)**, or `--secret-expires 2027-06-30` | On the vault secret. Armada warns in Needs You and `armada doctor` before that day |
| Messaging endpoint | `https://.../api/v1/chat/connections/chc_.../teams` | Armada shows it | You paste it into the Azure Bot | Nowhere; it holds no secret |
| App package | `armada-teams.zip` | Armada makes it | You import it into Teams | Nowhere; it holds no secret |

Armada creates the vault secret itself, in your tenant's vault, when you connect. You never create it by hand, and Armada never
shows it again. `armada secret list` and **Settings**, **Security**, **Vault** show it by name only.

**Never paste the client secret** into a chat message, a ticket, a command line argument, an environment variable of a
captain, a standing order or a prompt. Type it only into the Armada field, the CLI prompt that does not echo, or a file you
name with `--client-secret-file` and delete afterwards. Copy the secret's **Value**, never its **Secret ID**.

## 1. Sign in to your Armada tenant

**Dashboard.** Open your Admiral's address, for example `https://armada.example.com/dashboard`. Enter your email and choose
**Continue**. When your email belongs to more than one tenant, choose the tenant, then enter your password.

**CLI.** Always name the Admiral with `--server`, or set a profile once:

```bash
armada login --server https://armada.example.com --email you@example.com --tenant ten_your_tenant
armada whoami --server https://armada.example.com
```

## 2. Choose how messages reach Armada

Teams sends each message to the bot. Pick one way now:

| Way | When | In Armada | At Microsoft |
|---|---|---|---|
| **HTTPS, your own address** (recommended) | The Admiral is reachable from the internet over `https` with a valid certificate | Dashboard: **Microsoft sends them**. CLI: `--delivery Https` (the default) | The messaging endpoint that Armada shows |
| **HTTPS through the Proxy** | The Admiral is at home, and a [Proxy](REMOTE_MGMT.md) with a public `https` address is connected to it | The same | The endpoint, with the Proxy's address `https://{proxy}/instances/{instanceId}` in front ([CHAT.md](CHAT.md#teams-through-the-proxy)) |
| **Socket mode (Microsoft preview)** | No public address at all, and a **newly created** bot | Dashboard: **Armada asks for them**. CLI: `--delivery Socket` | **Socket mode** in the Developer Portal. Microsoft calls it a preview, recommends HTTPS for production, and it can change |

**The public address.** Armada builds the messaging endpoint from the Admiral's public address. A server admin may set it once
for the whole Admiral (`a2a.publicBaseUrl`, [below](#what-stays-server-wide)). When it is not set, you type it yourself on the
connection's page (**Public address of this Admiral**) or give `--address https://armada.example.com` to the CLI. Either way
the endpoint ends in `/api/v1/chat/connections/<connection id>/teams`, and the connection id is what tells Armada that the call
is for your tenant.

## 3. Create the bot in Azure (single tenant)

Microsoft no longer accepts new **multi-tenant** bots (since 2025-07-31). Create a **single-tenant** one.

1. Open https://portal.azure.com and sign in with your work account.
2. Choose **Create a resource**.
3. In the search box type `bot`, press **Enter**, and choose the **Azure Bot** card. Choose **Create**.
4. Fill in **Project details**:
   - **Bot handle**: a unique name, for example `acme-armada-bot`. People do not see it in Teams.
   - **Subscription** and **Resource group**: yours (or **Create new**).
   - **Data residency**: **Global**, unless your organization needs local.
   - **Pricing tier**: **Free (F0)** is enough. (It may be under **Change plan**.)
5. Under **Microsoft App ID**:
   - **Type of App**: **Single Tenant**. (Do not choose **Multi Tenant**. **User-Assigned Managed Identity** does not work
     either: Armada signs in with a client secret.)
   - **Creation type**: **Create new Microsoft App ID**.
6. Choose **Review + create**, then **Create**. Wait for the deployment, then choose **Go to resource**.
7. In the bot's left menu, under **Settings**, choose **Configuration**. Copy **Microsoft App ID** and **App Tenant ID**.
   Leave **Messaging endpoint** empty for now (step 6).

**Already have a bot from the Teams Developer Portal** (https://dev.teams.microsoft.com, **Tools**, **Bot management**,
**New Bot**)? It works too, if its app registration is single tenant: in Microsoft Entra, **App registrations**, the app,
**Authentication**, **Supported account types** must be "Accounts in this organizational directory only". The bot's id is its
app id, and the Developer Portal page of the bot has **Client secrets** and **Configure** (the endpoint, and socket mode).

## 4. Add the Microsoft Teams channel to the bot

1. In the bot's left menu, under **Settings**, choose **Channels**.
2. Under **Available channels**, choose **Microsoft Teams**.
3. Read and agree to the terms of service.
4. On the **Messaging** tab choose your cloud, usually **Microsoft Teams Commercial (most common)**, then **Apply**.

**Microsoft Teams** is then listed under the bot's channels.

## 5. Make a client secret

1. On the bot's **Configuration** page, choose **Manage Password** next to **Microsoft App ID**. (It may read **Manage**.) This
   opens the app registration in Microsoft Entra at **Certificates & secrets**. You can also go there directly:
   https://entra.microsoft.com, **Identity** (or **Entra ID**), **App registrations**, **All applications**, the app named like
   your bot handle, **Certificates & secrets**.
2. Choose the **Client secrets** tab, then **New client secret**.
3. **Description**: for example `armada`. **Expires**: Microsoft recommends less than 12 months; the most is 24 months.
4. Choose **Add**.
5. Copy the **Value** at once. Microsoft never shows it again after you leave the page. Write down the date under
   **Expires**.

## 6. Connect it in Armada

**Dashboard.** Go to **Settings**, the **Integrations** tab, **Chat** (`/dashboard/server?tab=integrations&part=chat`), and choose **Connect Microsoft Teams**.
The page **Connect Microsoft Teams** asks for this, in order:

1. **Make the bot**: paste **Microsoft App ID** into **Bot ID (app ID)**, the secret's **Value** into **Client secret**, and the
   date into **The secret ends on (optional)**. (The buttons on this step open the Developer Portal; with the Azure Bot of
   step 3 you already have the values.)
2. **Say which organization it is in**: paste **App Tenant ID** into **Tenant ID**.
3. **Choose how messages reach Armada**: **Microsoft sends them** (HTTPS) or **Armada asks for them** (socket mode), as you
   chose in step 2. When you opened the dashboard at an address that is not public `https`, the page picks socket mode for you:
   change it if Microsoft can reach the Admiral another way.
4. If your tenant has more than one executive, **Choose who answers you**.
5. Choose **Connect**.

Each field says at once when the value has the wrong shape (for example not a GUID). The connection is named **Microsoft Teams** (or
**Microsoft Teams 2**); rename it later with **Edit**, **Name in Armada**.

**CLI.**

```bash
armada chat connection add contoso --provider Teams --tenant-id <App Tenant ID> --app-id <Microsoft App ID> --secret-expires 2027-06-30 --server https://armada.example.com
armada chat link add contoso direct --kind Office --employee Ava --server https://armada.example.com
```

It asks `Client secret (its Value, not its ID):` without echo (or give `--client-secret-file ./secret.txt`). Add
`--delivery Socket` for socket mode. The second command makes the executive answer direct messages to the bot.

**TUI.** `armada tui --server https://armada.example.com`, then **Settings**, **Integrations**, **Chat**, does the same.

**What the state means.** Armada asks Microsoft for a token with these values first. Over HTTPS the state then reads
**Waiting for Microsoft**: the Microsoft tenant id, the app id and the secret are right, but nothing has arrived from
Microsoft yet. It turns to **Connected** with the first message (step 9). With socket mode it reads **Connected** as soon as
the sockets are open.

## 7. Give Microsoft the messaging endpoint (HTTPS only)

**Get it from Armada.**

- Dashboard: the connection's page, **Finish setting up**, **Set up the bot and send it a code**: "In the portal, at the bot,
  choose Configure, then HTTPS endpoint, and save this address:" with the address and a copy button. When the Admiral's public
  address is not known, the page asks for **Public address of this Admiral** instead: type it (for example
  `https://armada.example.com`) and choose **Use this address**.
- CLI:

  ```bash
  armada chat manifest Teams --connection contoso --output armada-teams.zip --server https://armada.example.com
  ```

  It prints `Enter this as the messaging endpoint of the bot:` and the address. If it prints a note instead, the public address
  is missing: add `--address https://armada.example.com`.

**Put it into the bot.** In the Azure portal, the bot, **Settings**, **Configuration**, paste it into **Messaging endpoint**, and
choose **Apply**. (For a Developer Portal bot: **Tools**, **Bot management**, the bot, **Configure**, **Delivery method**
**HTTPS endpoint**, paste it, **Save**.)

**Socket mode instead.** In https://dev.teams.microsoft.com, **Tools**, **Bot management**, choose your bot, **Configure**, and under
**Delivery method** choose **Socket mode**, then **Save**. "Socket Mode is on" appears. Microsoft offers this only for newly
created bots. If an Azure Bot is not listed under **Bot management**, use HTTPS.

## 8. Let Teams take the app (Teams admin)

A Teams admin does this once for the Microsoft tenant. It can take up to 24 hours to take effect.

1. Open https://admin.teams.microsoft.com and sign in as a Teams admin.
2. **Teams apps**, **Setup policies**, **Global (Org-wide default)**: turn **Upload custom apps** on, and choose **Save**. (Or
   turn it on only in a policy assigned to the people who set this up.)
3. **Teams apps**, **Manage apps**, **Actions**, **Org-wide app settings**, under **Custom apps**: turn on "Let users install and
   use available apps by default" and "Let users interact with custom apps in preview", then **Save**.

## 9. Import and install the app

**Get the package from Armada.** Dashboard: the connection's page, **Finish setting up**, **Download the app package**. CLI: the
`armada chat manifest Teams --connection contoso --output armada-teams.zip` of step 7. The package holds the manifest
(the bot's id, its scopes `personal`, `team` and `groupChat`, and the permission `ChannelMessage.Read.Group`, so that the bot
hears every message of a channel) and two icons. It holds no secret. `--name "Acme Armada"` changes the name people see (at
most 30 characters).

Then one of these:

- **Developer Portal** (recommended): https://dev.teams.microsoft.com, **Apps**, **Import app**, choose `armada-teams.zip`,
  **Open**, **Import**. Then either **Preview in Teams** (installs it for you), or **Publish**, **Publish to your org**, after
  which a Teams admin approves it in https://admin.teams.microsoft.com under **Teams apps**, **Manage apps** (it shows as
  blocked or pending until then).
- **Teams itself**: **Apps**, **Manage your apps**, **Upload an app**, **Upload a custom app**, choose `armada-teams.zip`, **Add**.
- **Teams admin center** for the whole organization: **Teams apps**, **Manage apps**, **Upload new app**, **Upload**.

**Add it to a team.** In Teams, **Apps**, **Manage your apps**, the app, **Add to a team** (or the scope dialog after **Add**),
choose the team, **Set up**. The team's owner accepts the permission to read the team's channel messages. The bot cannot work
in a private channel.

## 10. Link your own Teams account

**Dashboard.** On the connection's page, **Finish setting up**, step **Set up the bot and send it a code**, shows `link ABCDEFGHJK`.
Later the same is under **Settings**, **Integrations**, **Chat**, **Your chat account**, **Get a code**.

**CLI.**

```bash
armada chat person link contoso --server https://armada.example.com
```

**Phone.** Settings, Integrations, Chat, the connection, **Get a code**.

In Teams, open a chat with the app (**Apps**, the app, **Open**; or **Chat**, search for its name) and send `link ABCDEFGHJK`
within ten minutes. The bot answers "Linked. ...". That answer is the first proof that Microsoft reaches your Admiral, and
the state turns from **Waiting for Microsoft** to **Connected**.

## 11. Say hello, then add channels

**Direct messages.** Write to the bot, for example `What are you working on?`. The executive answers in the same chat.

**A channel.** Teams tells a bot no channel names, so you link a channel by its link:

1. In Teams, on the channel, choose **More options** (the three dots), **Get link to channel** (newer Teams may say **Copy
   link**), **Copy**.
2. Dashboard: **Settings**, **Integrations**, **Chat**, **Channels**, **Link a channel**: **Connection** your Teams connection (asked only when you have more than one), **Which channel?**
   **A channel**, paste the link into **Link of the channel**, **What is it for?** (**Talk to an executive**, **Follow a team**,
   **Follow one piece of work**, **What needs you**), then **Link it**. Use **Test** on its row.
3. CLI:

   ```bash
   armada chat link add contoso "<the channel's link>" --kind Office --employee Ava --server https://armada.example.com
   armada chat link list --connection contoso --server https://armada.example.com
   armada chat link test <chl_ id> --server https://armada.example.com
   ```

The app must be installed in the channel's team (step 9).

## 12. Let an employee write first (optional)

Answers to people need no permission. For an employee to post on its own in a linked channel, give it **UseChat** for that
link. Teams channels have no names in Armada, so name the link by its id from `armada chat link list`:

```bash
armada authority grant Ava UseChat --scope Channel=<chl_ id> --rate 3 --server https://armada.example.com
```

Dashboard: **Organization**, the employee, **Permissions**, **Give a permission**, **Write first in a chat channel**,
**In which channels?**, **Most posts an hour in each channel (optional)**, **Give permission**.

## 13. Check that it works

| Where | What you should see |
|---|---|
| Armada, the connection's page (or `armada chat connection show contoso --server ...`) | **State** `Connected` (not **Waiting for Microsoft**), and "The client secret ends on ..." with your date |
| Teams, the chat with the app | "Linked. ..." after your code, then the executive's answer to your hello |
| Teams, a linked channel | The test message; a message that mentions the app is answered in its thread |
| Armada, **Executives**, the executive | The same conversation, marked as written in Teams |
| `armada doctor --server ...` | No warning on `Chat Connections`, `Chat Secrets` or `Chat Channels` |

## Each tenant connects its own

Every chat setting of Armada belongs to one Armada tenant. On an Admiral with several tenants, each tenant admin repeats this
page in their own tenant, with **their own bot** (its own Microsoft App ID and client secret, usually in their own Microsoft
tenant).

| Belongs to the Armada tenant | Who sets it |
|---|---|
| The connection: name, Microsoft tenant id, app id, client secret and its end date, HTTPS or socket mode | A tenant admin of that tenant, signed in |
| The vault secret `chat.<connection id>` | Armada, in that tenant's vault |
| The messaging endpoint `.../api/v1/chat/connections/<connection id>/teams` | Armada: it is different for every connection, so every tenant's bot has its own |
| Channel links, linked accounts, UseChat and PostOutward grants | A tenant admin (each person links their own account) |
| Chat guards `chatPostRate` and `chatReplies` | A tenant admin, `armada guard set chatReplies 10 --server ...` (on a hosted Admiral only stricter than the server's) |
| Allowed outbound networks | A tenant admin ([VAULT.md](VAULT.md#outbound-addresses)); Microsoft is on public addresses, so this is rarely needed |

What tenants cannot do:

- A tenant never sees, uses, changes, tests or removes another tenant's connection, links, linked accounts or posts, and cannot
  read another tenant's app package or endpoint through Armada. It gets "not found" for all of them.
- A tenant cannot grant UseChat on another tenant's channel or connection, nor link a channel through it.
- A call that Microsoft signed for one tenant's bot is refused at another tenant's endpoint (wrong bot: 401; wrong Microsoft
  tenant: 403), and stores nothing there. Armada checks the signature, the bot, the Microsoft tenant and the time of every
  call, and the check cannot be turned off.

A **server admin** (operator) has no view into a tenant's chat setup either: signed in, the operator sees only the connections
of the operator's own tenant ([HOSTED_MODE.md](HOSTED_MODE.md)).

## What stays server-wide

| Setting | Why it is one for the whole Admiral | Who sets it, and how |
|---|---|---|
| `a2a.publicBaseUrl`, the public address of the Admiral | Every tenant's bot calls the same Admiral; the connection id in the endpoint tells the tenants apart, so no tenant needs an address of its own. It is only a default: a tenant admin may type the address on the connection's page or give `--address` | A server admin, on the Admiral's computer: `armada config set a2a.publicBaseUrl https://armada.example.com`, then `armada server restart`. It is also what the **Open in Armada** button of a Needs You card links to |
| The Proxy and its tunnel | One Admiral has one Proxy connection, shared by its tenants. The Proxy relays calls for every tenant's bot and checks each one first | A server admin ([REMOTE_MGMT.md](REMOTE_MGMT.md)) |
| Microsoft's own addresses (sign-in, keys, Teams service) | They are Microsoft's, the same for everyone | Nobody |

## Troubleshooting

First look at the connection's page (or `armada chat connection show contoso --server ...`): **State**, the reason under it,
and the secret's end date. Then `armada doctor --server ...`, `armada chat post list --server ...`, and the Admiral's log
(`admiral.log`, ask your server admin on a shared Admiral).

| What you see | Likely cause | What to do |
|---|---|---|
| State **Needs you to act**, `invalid_auth` or `http_401` right after connecting | The secret's **Secret ID** was pasted instead of its **Value**, the secret ran out, or the app id or Microsoft tenant id is of another app | Make a new secret (step 5), then **Replace the client secret** on the connection's page, or `armada chat connection update contoso --replace-credentials --server ...`. Check both GUIDs against the bot's **Configuration** page |
| **Waiting for Microsoft** stays | Microsoft cannot reach the endpoint: no endpoint or a wrong one at the bot, no valid public `https`, the Proxy tunnel is down, the Teams channel is not added, or the app is not installed | Compare the bot's **Messaging endpoint** with the address Armada shows; add the Teams channel (step 4); install the app (step 9); ask your server admin to check the Proxy |
| The bot never answers in Teams, and the log shows refused Teams calls (401 or 403) | The bot's app id or Microsoft tenant id in Armada does not match the bot that Microsoft calls for | **Edit** the connection: **Bot ID (app ID)** and **Tenant ID** must be the bot's |
| `socket_mode_disabled` | Socket mode is off at the bot, or Microsoft does not offer it for this bot | Turn on **Socket mode** in the Developer Portal (step 7), or **Use https** on the connection's page |
| "Multi-tenant bot creation" is refused, or the bot is multi tenant | New multi-tenant bots are no longer accepted | Create the Azure Bot as **Single Tenant** (step 3) |
| Teams says custom apps are not allowed, or **Upload a custom app** is missing | The setup policy or org-wide setting is off, or it is not active yet | Step 8, and wait up to 24 hours |
| `#name` is refused for a Teams channel | Teams gives bots no names | Paste the channel's link |
| A channel gets no answer | The app is not in the channel's team, the channel is private, or it is not linked | Add the app to the team; use a standard channel; **Link a channel** |
| `Chat Secrets` warns in `armada doctor`, or Needs You asks for a secret | The client secret ends soon | Make a new secret (step 5) and enter it with **Replace the client secret**, with its new date |
| `address_refused` | On the Admiral's machine, Microsoft's host name leads to a private address (a proxy or a DNS filter), and Armada reaches public addresses only | Allow that address under **Settings**, **Integrations**, **Outside Agents**, **Private networks Armada may reach** ([VAULT.md](VAULT.md#outbound-addresses)) |

## Removing it

1. In Armada: **Settings**, **Integrations**, **Chat**, the connection, **Remove**, then **Remove** again. Or:

   ```bash
   armada chat connection remove contoso --yes --server https://armada.example.com
   armada secret list --server https://armada.example.com
   ```

   This deletes the connection, its channel links, its linked accounts and its vault secret. Conversations stay. Take back
   UseChat grants that named its links on the employee's **Permissions** tab, or with `armada authority revoke`.
2. In Teams: **Apps**, **Manage your apps**, the app, remove it from each team (the bin icon, **Remove**). If it was published to
   the organization, a Teams admin deletes it in https://admin.teams.microsoft.com, **Teams apps**, **Manage apps**. Delete it in
   the Developer Portal under **Apps** if you imported it there.
3. In Microsoft Entra: the app registration, **Certificates & secrets**, **Client secrets**, delete the secret (the bin icon).
4. In the Azure portal: delete the **Azure Bot** resource, and, if nothing else uses it, the app registration in Microsoft Entra
   (**App registrations**, the app, **Delete**).
5. If a server admin set `a2a.publicBaseUrl` only for this, they may clear it again.
