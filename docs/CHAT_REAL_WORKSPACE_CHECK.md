# Checking chat in a real Slack workspace and a real Teams tenant

A step-by-step guide to connect a real Slack app and a real Microsoft Teams bot to your Admiral, run the exit check of chat,
and remove everything again. Every command here is typed by you, and every token or secret is typed by you at a prompt that
does not echo. What each feature does is in [CHAT.md](CHAT.md); this page only says what to do, in order. For a first setup
with every portal step explained (where to click in Slack, Azure, the Teams Developer Portal and the Teams admin center, and where
each value goes in Armada), follow [SETUP_SLACK.md](SETUP_SLACK.md) and [SETUP_TEAMS.md](SETUP_TEAMS.md) first.

The examples use these names. Change them to yours.

| Name | What it is |
|---|---|
| `acme` | The Slack connection |
| `contoso` | The Teams connection |
| `Ava` | The executive people talk to |
| `#armada-office` | The channel where people talk to `Ava` |
| `#armada-team` | The channel that shows what `Ava`'s team says to each other |

## 1. Before you start

- **Admiral.** Version 2.0.0, from the commit you are testing. Write down what it reports:

  ```bash
  armada status
  ```

  The line `Admiral 2.0.0, commit ...` under the banner goes into your evidence (`armada server status` prints it as `Version:`,
  and `curl -s http://127.0.0.1:7890/api/v1/status/health` gives `Version` and the whole `CommitHash`). You are signed in as a tenant admin: connecting a chat service, linking a
  channel and granting authority are acts of a signed-in person, never of a token or an MCP tool, and some of them ask for
  your password again. Run them in a terminal, not through a pipe.
- **A captain that works.** The executive and its team run on real captains. Check that `armada doctor` shows no failing line for
  captains before you start, or the check stops at the first turn.
- **Slack.** A workspace where you may create and install apps (an admin of the workspace, or one that allows it).
- **Teams.** A Microsoft 365 tenant where you may register an app in Microsoft Entra ID, and where uploading custom apps is
  allowed (Teams admin center, Setup policies, **Upload custom apps** on, and the org-wide setting that allows custom apps).
- **The cast.** An executive with two employees below it, allowed to start work. Skip what you have already:

  ```bash
  armada executive create "Ava" --start dispatch --vessel <your vessel>
  armada employee hire "Builder" --duty Build --manager Ava
  armada employee hire "Reviewer" --duty Judge --manager Ava
  ```

- **A public address, Teams only.** Slack needs none: the Admiral opens a Socket Mode connection to Slack itself. Teams calls
  the bot over HTTPS, so pick one way now:

| Way | When | What you set |
|---|---|---|
| Your own HTTPS address | The Admiral is reachable from the internet with a valid certificate | `a2a.publicBaseUrl` to that address |
| Through the Proxy | The Admiral is at home, and a [Proxy](REMOTE_MGMT.md) with a public HTTPS address is connected to it | `a2a.publicBaseUrl` to `https://{proxy}/instances/{instanceId}` |
| Socket (Microsoft preview) | No public address at all, and a newly created bot | `--delivery Socket`, and **Socket mode** for the bot. Microsoft recommends HTTPS for production |

## 2. Slack

1. **Print the manifest.**

   ```bash
   armada chat manifest Slack --output slack-manifest.json
   ```

   It also prints, in short, steps 2 to 5 below.

   It asks for the scopes `chat:write`, `chat:write.customize`, `app_mentions:read`, `channels:history`, `groups:history`,
   `im:history`, `users:read`, `channels:read` and `groups:read`, subscribes to the events `app_mention`, `message.channels`,
   `message.groups` and `message.im`, and turns on `socket_mode_enabled`. `armada chat manifest Slack --json` also gives
   `CreateUrl`, a link that opens Slack with the manifest filled in.
2. **Create the app.** At https://api.slack.com/apps choose **Create New App**, **From a manifest**, pick the workspace, and paste
   the file. Keep the name: it is what people see in the channel.
3. **Make the app-level token.** On the app's **Basic Information** page, **App-Level Tokens**, **Generate Token and Scopes**, add the
   scope `connections:write`, and create it. It starts with `xapp-`. Leave the page open.
4. **Install the app.** **Install App** (or **OAuth & Permissions**), **Install to Workspace**, allow. Copy the **Bot User OAuth
   Token**. It starts with `xoxb-`.
5. **Connect.**

   ```bash
   armada chat connection add acme --provider Slack
   ```

   It asks for the app-level token, then the bot token, without echo. Armada stores them in the vault of your organization as
   the secrets `chat.<connection id>.app` (the `xapp-` token) and `chat.<connection id>` (the `xoxb-` token), of kind `Token`.
   You never create these vault entries by hand, and they are never shown again; `armada secret list` shows them by name. The
   command waits up to 20 seconds and prints the state. You want `Connected` and no missing permission.
6. **Link your own account.**

   ```bash
   armada chat person link acme
   ```

   It prints a code. Open a direct message with the app in Slack and send `link <code>` within ten minutes. The app answers there.
   `armada chat person list` then shows your account.
7. **Create the two channels and invite the app.** In Slack create `#armada-office` and `#armada-team`, and in each type
   `/invite @Armada` (the app's name).
8. **Link them.**

   ```bash
   armada chat link add acme "#armada-office" --kind Office --employee Ava
   armada chat link add acme "#armada-team" --kind TeamFeed --employee Ava
   armada chat link add acme direct --kind NeedsYou
   ```

   A channel name is looked up in the workspace; if that fails, paste the channel's link instead (channel menu, **Copy link**).
   Then let Ava write first in its channel, up to three posts an hour. Without this grant, what Ava writes by itself waits as a
   proposal in Needs You:

   ```bash
   armada authority grant Ava UseChat --scope "Channel=#armada-office" --rate 3
   ```
9. **Verify.**

   ```bash
   armada chat link test "#armada-office"
   armada chat connection show acme
   ```

   The test message appears in the channel, and the command says it arrived. Write down the connection id (`chc_`) and the two
   link ids (`chl_`) from `armada chat link list`.

## 3. Teams

1. **Make the bot.** In the Teams Developer Portal (https://dev.teams.microsoft.com), **Tools**, **Bot management**, **New Bot**. This also
   registers its app in Microsoft Entra ID. Note three values:
   - the bot id, which is the application (client) id (`--app-id`),
   - the directory (tenant) id, on the app registration's **Overview** page in Microsoft Entra (`--tenant-id`),
   - a new client secret (**Client secrets**, **Add a client secret**): copy its **Value**, not its ID, and the day it expires.

   Microsoft no longer accepts new multi-tenant bots, so the registration must be single tenant. If the portal made it multi
   tenant, change **Supported account types** to this directory only in Microsoft Entra, or create an **Azure Bot** resource
   with the type single tenant in the Azure portal and turn on its Microsoft Teams channel.
2. **Tell the Admiral its public address** (HTTPS or Proxy only), on the computer of the Admiral, and restart the Admiral:

   ```bash
   armada config set a2a.publicBaseUrl https://armada.example.com
   armada server restart
   ```

   This writes `"a2a": { "publicBaseUrl": ... }` in the Admiral's `settings.json` (`~/.armada/settings.json` by default);
   `armada config show` shows it.
   Through the Proxy the value is `https://{proxy}/instances/{instanceId}`, and `RemoteTunnel.State` in the health answer of
   section 1 must be `Connected`.
3. **Connect.**

   ```bash
   armada chat connection add contoso --provider Teams --tenant-id <tenant id> --app-id <app id> --secret-expires 2027-06-30
   ```

   Add `--delivery Socket` for socket mode. It asks for the client secret without echo, and stores it as the vault secret
   `chat.<connection id>`. Armada warns in Needs You and in `armada doctor` before the date you gave. Over HTTPS the state then
   reads `Waiting for Microsoft`: Microsoft gave Armada a token, so the tenant, app id and secret are right, but nothing has
   arrived from Microsoft yet. It turns to `Connected` with the first message (step 7).
4. **Get the app package and the endpoint.**

   ```bash
   armada chat manifest Teams --connection contoso --output armada-teams.zip
   ```

   It prints `Enter this as the messaging endpoint of the bot:` followed by the address, which ends in
   `/api/v1/chat/connections/<connection id>/teams`. When it prints a note instead, it says what is missing: usually the
   public address (step 2), which you may also give with `--address https://...`.
5. **Set the endpoint.** In **Bot management**, open the bot, **Configure**, and paste the endpoint address. For socket mode choose
   **Socket mode** there instead.
6. **Import and install the app.** Developer Portal, **Apps**, **Import app**, choose `armada-teams.zip`. Then **Publish**, **Publish to your
   org** (and approve it in the Teams admin center), or **Preview in Teams** to upload it for yourself. Add the app to the team
   that holds your two channels. The package asks for `ChannelMessage.Read.Group`, so that the bot hears every message of a
   channel; the team's owner accepts that when adding it. The bot cannot work in a private channel.
7. **Link your own account.** `armada chat person link contoso`, then send `link <code>` to the bot in a chat with it. The answer is
   the first proof that Microsoft reaches your Admiral, and `armada chat connection show contoso` no longer says
   `Waiting for Microsoft`.
8. **Link the channels.** Teams tells a bot no channel names, so use each channel's link (channel menu, **Copy link**):

   ```bash
   armada chat link add contoso "<link of armada-office>" --kind Office --employee Ava
   armada chat link add contoso "<link of armada-team>" --kind TeamFeed --employee Ava
   ```

   One channel holds one link. Teams gives Armada no channel names, so grant `UseChat` by the link id from
   `armada chat link list`: `armada authority grant Ava UseChat --scope Channel=<chl_ id of armada-office> --rate 3`, and
   name that link id where this page says `#armada-office` in a wake note.
9. **Verify** with `armada chat link test <link id>` and `armada chat connection show contoso`.

## 4. The exit check

Run it once in Slack and once in Teams. Keep a folder per service for the evidence. Before you start, link the channels and
grant `UseChat` as in sections 2 and 3, and have the cast of section 1 ready.
For a message, the link to it (Slack: **Copy link**; Teams: **Copy link** in the message menu) is better than a screenshot;
take both where you can.

- [ ] **A person asks an executive for work in the channel.** In `#armada-office`, write a message that mentions the app, for
  example `@Armada Ava, please add a short CONTRIBUTING section to the README`. Ava answers in the thread.
  Record: the link of your message and of the answer, and the conversation id from `armada executive conversations Ava`.
- [ ] **Two employees discuss it.** Ava starts the work. In `#armada-team`, one thread opens for it, and the messages, consults and
  findings between `Builder` and `Reviewer` appear in order, each under the employee's name (Slack), or with the name in the
  text (Teams). The first post names the work. Record: the link of the thread, and the lineage id (`lin_`) of the work, from
  the dashboard's lineage view.

  The feed shows what employees say to each other (a finding and its answer, a consult, a message), not the stages. A review
  that passes the first time without a finding posts one line, `Review passed: nothing to fix in the work of Builder`, under
  `Reviewer`'s name; then there is no back and forth to watch. Run the step again with a bigger change if you want to see a
  finding answered.
- [ ] **You step in once.** Reply in that `#armada-team` thread, for example `Please also check the spelling`. It becomes an
  ordinary message to the employees who spoke in the thread (or to the ones you name with `@` and their handle), and their
  answer comes to the same thread. Record: the link of your reply and of
  the answer, and the message id from the lineage in the dashboard.
- [ ] **You answer one decision.** When the work needs something Ava may not do alone (for example opening a pull request, which
  `dispatch` does not allow), the thread in `#armada-office` says that a decision waits, and a card appears in your direct
  messages with the app (Slack, from the `NeedsYou` link). Writing "yes" approves nothing. Answer it in Armada:

  ```bash
  armada inbox
  armada inbox answer <item id> approve
  ```

  or in the dashboard, **Needs You**. If no decision came up, ask Ava in the channel for something outside its authority, such as
  `@Armada Ava, open a pull request for it`. Record: the item id, the card (screenshot), and the follow-up in the thread.
- [ ] **The executive writes because it woke by itself.** In the thread of the first step in `#armada-office`, write
  `@Armada Ava, check the README work again in 5 minutes and tell me here.` Ava asks to be woken (`schedule_wake`) and says when.

  ```bash
  armada wake list
  ```

  shows the wake, due in 5 minutes, with the source `Once`. When it is due, Ava wakes in that conversation, and its answer comes to
  the same thread by itself, without anybody writing first. That needs no `UseChat` grant: the thread is yours. If Ava answers
  without asking to be woken, write again and name the tool: `use schedule_wake`.

  For a repeating check, write in the same thread `@Armada Ava, keep an eye on the README work every 10 minutes and tell me
  here.` Ava sets a standing order for itself (at most every 5 minutes), and each of its wakes answers in this thread the same
  way. Setting its own orders needs the authority `SetStandingOrders`, which a new executive does not have: grant it first
  with `armada authority grant Ava SetStandingOrders`. Without it the order waits in Needs You, and once you approve it there it
  runs in Ava's own thread, not in this one. `armada order list` shows the order; pause it after the check with
  `armada order pause <order id>`.

  A wake or an order that you set yourself with the CLI runs in Ava's own thread instead, and so posts only with
  `post_to_chat` and the `UseChat` grant of section 2:

  ```bash
  armada wake schedule Ava "Post a two-line status of the README work in #armada-office with post_to_chat." --after 2m
  armada order create --employee Ava --objective "Post the status of open work in #armada-office with post_to_chat" --min-minutes 5 --max-minutes 10
  ```
  Record: the wake id (`wak_`) and its state `Ended` from
  `armada wake list`, the post id (`cho_`) from `armada chat post list`, and the link of the message.

## 5. Troubleshooting

Look in these places first: `armada chat connection show <name>` (state, `LastError` and the permissions the app lacks, in plain
words), `armada doctor` (lines `Chat Connections`, `Chat Secrets`, `Chat Channels`), `armada chat post list` (why a post waits or
was not delivered), the dashboard at **Settings**, **Integrations**, **Chat**, and the Admiral's log, `admiral.log` under the log directory
(`~/.armada/logs` by default).

| What you see | Likely cause | What to do |
|---|---|---|
| Slack connection reads `Needs you to act` (`Failed` in the API) with `invalid_auth`, `not_allowed_token_type` or `no_credentials` | The two tokens were swapped, mistyped, or the app was reinstalled and the bot token changed | `armada chat connection update acme --replace-credentials`, and type both again |
| Slack `socket_mode_disabled` or `link_disabled` | Socket Mode is off at the app | On the app's page, **Socket Mode**, turn it on, or create the app again from the manifest |
| Messages in a channel get no answer, and the code in a direct message is ignored | The app is not in the channel, a scope is missing, or your account is not linked | `/invite @Armada`; check `MissingPermissions` in `armada chat connection show`; reinstall the app after adding a scope; `armada chat person list` |
| Teams stays at `Waiting for Microsoft`, or says `Connected` but the bot never answers | Microsoft cannot reach the endpoint: wrong or no messaging endpoint, no public HTTPS, Proxy tunnel down, or the app is not installed in that team | Run `armada chat manifest Teams --connection contoso` again and compare the endpoint; check `RemoteTunnel.State` in `/api/v1/status/health`; look in `admiral.log` for refused Teams calls (a 401 or 403 means the tenant or app id does not match) |
| The executive answers, but nothing appears in `#armada-team` | The TeamFeed shows only what happens after the link was made, and only work of employees below the linked one | Start the work after linking; link the TeamFeed to the executive that starts the work |
| The woken post never comes | A wake or order asked for in the thread: it was skipped (freeze, `wakeRate`), is still waiting, or the thread's guard stopped it after 20 employee posts without yours. A wake or order you set with the CLI: no `UseChat` grant, so the post waits as a proposal | `armada wake list` for a `Skipped` wake and its reason; `armada authority show Ava`; `armada inbox` for a waiting proposal; `armada chat post list` |

## 6. Removing it afterwards

1. In Armada:

   ```bash
   armada order pause <order id>
   armada authority show Ava
   armada authority revoke Ava <aui id of UseChat> --yes
   armada chat connection remove acme --yes
   armada chat connection remove contoso --yes
   armada secret list
   ```

   Removing a connection deletes its links, its linked accounts and its vault secrets (`chat.<connection id>`, and for
   Slack also `chat.<connection id>.app`). Conversations stay. `armada secret list` should show no `chat.` secret of it any more.
2. In Slack: on the app's page, **Basic Information**, revoke the app-level token, then **Install App**, **Revoke tokens** or
   **Uninstall**, and finally **Delete App** at the bottom of **Basic Information**.
3. In Teams: remove the app from the team, delete it in the Developer Portal (**Apps**) and, if it was published, in the Teams admin
   center (**Manage apps**). Delete the client secret in Microsoft Entra ID, then the bot (**Bot management**) or the Azure Bot
   resource, and the app registration.
4. If you set `a2a.publicBaseUrl` only for this check, clear it again.
