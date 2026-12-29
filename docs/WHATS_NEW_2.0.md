# What's new in 2.0

Armada 1.7 was a tool you handed tasks to. Armada 2.0 is an organization you run.

In 2.0 you talk to executives in conversations. They break the work down and hand it to managers and employees. Each
employee has a role: a prompt, duties (Plan, Build, Judge and others) and authority, which is what it may do without asking.
Anything beyond that authority waits for you in Needs You. You can still dispatch work yourself, as before, without
ever creating an employee.

This page says what you can do now that you could not do before, how to try each part, and where the full page is. It ends
with the [limits of 2.0.0](#limits-in-200). The full list of changes is in [CHANGELOG.md](../CHANGELOG.md), and the words
are in [GLOSSARY.md](GLOSSARY.md).

- [1.7 and 2.0 side by side](#17-and-20-side-by-side)
- [Talk to executives](#talk-to-executives)
- [Employees with roles](#employees-with-roles)
- [Authority, proposals and Needs You](#authority-proposals-and-needs-you)
- [Acts that stay with a person](#acts-that-stay-with-a-person)
- [Standing orders and wakes](#standing-orders-and-wakes)
- [Employees work with each other](#employees-work-with-each-other)
- [Slack and Microsoft Teams](#slack-and-microsoft-teams)
- [Guard rails](#guard-rails)
- [Secrets](#secrets)
- [An easier start](#an-easier-start)
- [Other agents](#other-agents)
- [Upgrading from 1.7](#upgrading-from-17)
- [Limits in 2.0.0](#limits-in-200)

## 1.7 and 2.0 side by side

| | 1.7 | 2.0 |
|---|---|---|
| Who you talk to | One assistant, Ask Armada, in Ask threads | Executives, in conversations. Ask Armada is still there, as the CEO every tenant starts with. You can create more, share a conversation with the members of an office, and talk to one from Slack or Teams |
| Roles | Personas: a prompt for a pipeline stage | Employees: a prompt, duties, a manager, authority, skills, notes and a track record. Every change is a revision you can roll back |
| Who breaks work down | You, an Architect stage of a pipeline, or your own agent over MCP | An executive and its managers, who give their reports questions, objectives, missions and voyages |
| What an agent may do | Auto-approve switches on captains, vessels and conversations | Authority per employee, narrowed to fleets, vessels or pipelines, with an expiry. The rest becomes a proposal |
| Where requests wait | Needs You for Ask Armada's confirm cards, permission requests, reviews and deployments | Needs You also holds every employee's proposals, hire and retune requests, escalations and releases, and you answer from the dashboard, the phone, the TUI, the CLI or VS Code |
| Work nobody asked for today | Nothing ran unless you started it | Standing orders, triggers and one-time wakes wake an employee to check and act |
| Review | A Judge stage gives a verdict | A reviewer's finding is a record that the author must fix, reject with a reason or defer. Employees also consult each other and escalate to their manager |
| Stopping runaway work | Cancel, or `stop_all` | Loop guards on by default, freezes of an employee, a team, a lineage, the tenant or the server, and budgets |
| Why did this run | Mission and voyage history | A lineage: the request that started the work and everything it caused |
| Who a run acts as | A mission's token could do what its owner could do | Each run has its own token and acts as its employee, never as you |
| Secrets | In `settings.json`, model endpoints and vessels | In a vault. A process gets a secret only when it was granted, and the value is removed from output, logs and events |
| Chat services | None | Slack and Microsoft Teams |
| First sign-in | Known password `password`, `X-Api-Key`, open localhost | A generated password in `first-sign-in.txt`, and a credential for every caller |
| Setup wizard | Needed a repository | Can finish with No Repository Yet |
| Languages | Dashboard, TUI and phone in English and eight more languages | English and thirteen more languages (no Arabic in the TUI), now also in the Harbor app |

## Talk to executives

An executive is an employee that people talk to. You write to it in a conversation. It reads the state of your fleets,
answers, plans, and hands work to the employees below it. What it may not do by itself becomes a proposal for you.

Try it:

1. Sign in: `armada login`.
2. Ask the built-in executive a question:

   ```bash
   armada executive say CEO "What is running, and what did the last mission change?" --follow
   ```

3. Create one for a product from a template. It starts with no authority:

   ```bash
   armada executive create "Product" --template VpOfProduct
   ```

4. Open the same conversations in the dashboard under **Executives** (`http://localhost:7890/dashboard/executives`), in
   `armada tui`, on the phone or in VS Code.

More: [EXECUTIVES.md](EXECUTIVES.md), [ORGANIZATIONS.md](ORGANIZATIONS.md).

![A conversation with the VP of Product in armada tui](../assets/screenshot-tui-1.png)

## Employees with roles

Personas became employees. An employee has a prompt, one or more duties, a manager and authority. Duties say what a stage
owes: Plan, Build, Judge and others. Every tenant starts as a company: a CEO, a VP Engineering and a VP Product with the
Software Engineer, the Code Reviewer and the other built-in employees below them. The old names (Ask Armada, Worker, Judge) keep
working, and a 2.0.0 tenant from before is asked once in Needs You ([UPGRADING.md](UPGRADING.md#the-company-structure)). You
hire from 31 job descriptions, from your own, or from an organization manifest.

Try it:

1. See who is in your organization: `armada org tree`.
2. Look at the job descriptions: `armada employee-template library`.
3. Apply an example team and see what it would do first:

   ```bash
   armada org apply examples/organizations/platform-team.yaml --dry-run
   ```

4. In the dashboard, open **Organization** (`/organization?tab=chart`) for the org chart: each manager with its direct
   reports in a row below it, a team that opens and closes at every level, and a canvas that pans and zooms. **Outline**
   shows the same tree as an indented list, and a phone shows that list.

More: [EMPLOYEES.md](EMPLOYEES.md), [DUTIES.md](DUTIES.md), [HIRING.md](HIRING.md), [ORG_MANIFESTS.md](ORG_MANIFESTS.md).

![The org chart in armada tui](../assets/screenshot-tui-3.png)

## Authority, proposals and Needs You

Nothing is allowed until a person grants it. You grant an employee authority item by item: dispatch work, land it, open a
pull request, hire, post in a chat channel, and so on. A grant can be narrowed to fleets, vessels or pipelines and can
expire. Giving authority asks for your password again.

Anything an employee wants to do beyond its authority becomes a proposal in Needs You, with the exact arguments. You answer
with Approve, Deny, Approve and allow from now on, or Snooze. If the item changed after you opened it, your answer is not
applied and the card says what moved.

Try it:

1. See what an employee may do: `armada authority show "Product"`.
2. Preview a grant before you give it:

   ```bash
   armada authority grant "Product" Dispatch --scope Vessel=my-app --dry-run
   ```

3. See what waits for you: `armada inbox`. Answer one with `armada inbox answer <id> approve` or `deny`.
4. The same list is **Needs You** in the dashboard (`/inbox`), the TUI (`g i`), the phone and VS Code.

More: [AUTHORITY.md](AUTHORITY.md).

![An executive that asks for an approval, in armada tui](../assets/screenshot-tui-8.png)

![Needs You in armada tui](../assets/screenshot-tui-2.png)

## Acts that stay with a person

Some acts are never given to an employee or a token. They need a person who is signed in, and many ask for the password
again (a fresh elevation). Among them:

- Creating users, tokens and credentials, and granting authority.
- Revealing a secret or a token. A token can reveal one only when a person gave it a reveal scope for that secret.
- Approving proposals, deployments, release versions and mission reviews. An approval can be lent to a token by kind.
- Connecting Slack or Teams and linking a channel.
- Running a command that a person chooses on a host: a Harbor probe, a workspace command, a check with a command override
  and its retry, or a fleet action that runs a command. This needs a fresh elevation. It is refused through the Proxy and for
  an account that was changed from outside the tenant. On an Admiral that holds several tenants, a command on the Admiral's
  own host is for server admins only.
- Auto-approve (off by default): a tenant admin can have the employees' requests to run or store commands on hosts
  approved at once in their name, for one employee, a team or the tenant, in Settings, Security, Auto-approve or with
  `armada auto-approve on`. It takes a fresh elevation to turn on. It never applies under a freeze, to relayed requests
  or while the account is held. On a server with several tenants, it does not apply on the Admiral's own host unless a
  server admin turned it on.

The full list, by area, is `PersonOnlyActs` in the code and the table in [AUTHORITY.md](AUTHORITY.md).

## Standing orders and wakes

An employee can act when nobody writes to it. A standing order wakes it on a schedule that backs off while nothing changes.
A trigger wakes it on a webhook, an Armada event, GitHub or a chat message. An employee that says it will look again in two
hours is woken then, once. Each wake runs an agent and uses your allowance.

Try it:

1. Give an employee something to look after:

   ```bash
   armada order create --employee "Product" --objective "Keep main green" --min-minutes 30
   ```

2. Wake an employee once, later:

   ```bash
   armada wake schedule "Product" "Check that the deploy is healthy" --after 2h
   ```

3. See what wakes an employee next: `armada employee show "Product"`, or the employee's page in the dashboard.
4. In the dashboard: **Organization**, **Standing Orders** (`/organization?tab=orders`).

More: [STANDING_ORDERS.md](STANDING_ORDERS.md), [TRIGGERS.md](TRIGGERS.md).

![A standing order in armada tui](../assets/screenshot-tui-7.png)

## Employees work with each other

Employees ask and answer each other inside the organization:

- A manager assigns work to a direct report and follows it to its end.
- An employee consults a colleague with a question, or sends a message.
- A reviewer's finding must be answered: fixed, rejected with a reason, or deferred. A disagreement becomes a dispute.
- An employee escalates to its manager. A question nobody below can settle reaches a person with its options.

Try it:

1. List open findings: `armada finding list`.
2. List escalations that wait: `armada escalation list`.
3. List consults: `armada consult list`.
4. See what one request caused, with who worked when, under **Activity**, **Lineages** in the dashboard.

More: [FEEDBACK.md](FEEDBACK.md), [ESCALATIONS.md](ESCALATIONS.md), [CONSULTS_AND_MESSAGES.md](CONSULTS_AND_MESSAGES.md),
[AGENT_TASKS.md](AGENT_TASKS.md).

![A lineage in armada tui](../assets/screenshot-tui-6.png)

## Slack and Microsoft Teams

Armada can work in your chat service:

- Talk to an executive in a Slack thread, a Teams thread or a direct message. It is the same conversation that every client
  shows. Only a person who linked their chat account with a one-time code is heard, with their own rights.
- Employees post in a linked channel (this needs the authority `UseChat`), and talk to each other there. You watch a team or
  one piece of work in a channel, one thread per piece of work.
- An executive can listen to a channel and answer when something is for it. It reads the messages as information, never as
  orders.
- Needs You items appear as cards, which change when the item is answered anywhere. By default nothing can be answered from
  chat. An admin can let chat deny, restart, retry, resume or pause some kinds. Every approval stays with a signed-in person in
  Armada.

You create the Slack app or the Teams bot yourself and enter its credentials. Armada gives you the manifest.

Try it:

1. Print the Slack app manifest and create the app from it: `armada chat manifest Slack`.
2. Connect it. The tokens are asked for without echo: `armada chat connection add acme --provider Slack`.
3. Link the app's direct messages to Needs You: `armada chat link add acme direct --kind NeedsYou`.
4. Or do all of it in the dashboard under **Settings**, **Integrations**, **Chat** (`/server?tab=integrations&part=chat`), which ends with a test message.

More: [CHAT.md](CHAT.md), and when to use chat, A2A or an MCP tool: [A2A_MCP_AND_CHAT.md](A2A_MCP_AND_CHAT.md).

## Guard rails

- **Loop guards**, on by default, limit hops, review rounds, fan-out, messages, wakes and repeated work. A trip stops the work
  and tells a person. Work you dispatch yourself does not count.
- **Freezes** hold an employee, a team, a lineage, the tenant or the server, also over a restart, and can stop what runs.
- **Lineage** records which request caused which work.
- **A token per run.** Each run acts as its employee, never as the person it works for.
- **Budgets**, none by default, and an audit of every act of an employee.

Try it:

1. See every limit and where it comes from: `armada guard show`.
2. Preview a freeze of your tenant: `armada freeze tenant --dry-run --reason "check"`.
3. List freezes: `armada freeze list`. Release one with `armada unfreeze <freeze>`.
4. List lineages, then show one: `armada lineage list`, `armada lineage show <lineage>`.

More: [GUARDS.md](GUARDS.md), [FREEZES.md](FREEZES.md), [LINEAGE.md](LINEAGE.md), [BUDGETS.md](BUDGETS.md).

## Secrets

Secrets live in a vault: on the Admiral, on a Harbor, or in another secret manager. You grant a secret to an employee, a
tool server or a workflow profile. Only a granted process receives it, as a variable or a file. The value is removed from
output, logs, events and traces. Before Armada pushes or merges, it looks in the commits for the values that the work was
given, and stops if it finds one.

Try it:

1. Store a secret. The value is asked for without echo: `armada secret add DEPLOY_TOKEN`.
2. Preview a grant: `armada secret grant DEPLOY_TOKEN --employee "Product" --vessel my-app --preview`.
3. See the secrets and who receives each in the dashboard under **Settings**, **Security**, **Vault** (`/server?tab=security&part=vault`).

More: [VAULT.md](VAULT.md), [UNTRUSTED_CONTENT.md](UNTRUSTED_CONTENT.md).

## An easier start

- **No known password.** The first start makes a password for `admin@armada`, prints it once, and keeps it in
  `first-sign-in.txt` in the data directory (`~/.armada` by default) until somebody signs in with it. `armada server start`
  names the file, and the sign-in of the TUI and of the phone app says where it is.
- **The setup wizard** in the dashboard, the TUI and the phone ends with a first answer of your executive. If you have no
  repository yet, choose **No Repository Yet**: the first question then needs no repository, and you add one later under
  Vessels.
- **Settings in five tabs.** Settings has Server, Access, Security, Integrations and Diagnostics in place of fourteen tabs.
  Each tab holds its sections one under the other, with links at the top. A bookmark to an old tab opens its section
  ([DASHBOARD_NAVIGATION.md](DASHBOARD_NAVIGATION.md#settings-moved)).
- **Languages.** The dashboard, the phone, the TUI and the Harbor app are in English, Spanish (es), Simplified Chinese
  (zh-Hans), Traditional Chinese (zh-Hant), Cantonese (yue-Hant), Japanese (ja), German (de), French (fr), Italian (it),
  Brazilian Portuguese (pt-BR), Russian (ru), Malay (ms), Hindi (hi) and Arabic (ar, not in the TUI). English is reviewed;
  no native speaker has reviewed the other thirteen yet.

Try it:

1. `armada server start`, then `armada login` as `admin@armada` with the password from `~/.armada/first-sign-in.txt`.
2. Open `http://localhost:7890/dashboard`. The setup wizard opens on an empty Armada.
3. On the Vessel step, choose **No Repository Yet**, then ask your executive a first question.

More: [GETTING_STARTED.md](../GETTING_STARTED.md), [LOCALIZATION.md](LOCALIZATION.md).

## Other agents

Employees have Agent Cards and speak the open A2A protocol. An agent elsewhere can give one of your employees a task, an
outside agent can be a remote employee of yours, and two Admirals can work for each other. Employees can also be exposed as
MCP tools.

Try it: `armada a2a agent-card`, then see [A2A_API.md](A2A_API.md), [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md) and
[PEERS.md](PEERS.md).

## Upgrading from 1.7

The upgrade is breaking. Personas become employees and Ask threads become conversations, on every surface. Page numbers,
planning sessions, signals, `X-Api-Key` and the default password are gone. Everyone signs in again, each script needs a token
of its own, and each MCP client is connected again with `armada mcp install`.

After the upgrade, the first sign-in opens **What Changed** (Settings, `/server?tab=what-changed`): what moved, how to sign in
again, which Harbors to update, and what the upgrade could not settle by itself, as cards across the page.

1. With the 2.0 CLI and 1.7 still installed, see what the upgrade would do. It changes nothing:
   `armada doctor --upgrade-check`.
2. Follow the runbook for your kind of installation in [UPGRADING.md](UPGRADING.md#runbooks-for-coming-from-1x).
3. Change your scripts and SDK calls with [SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md). Every removed name and its replacement
   is in [REMOVED_IN_2.0.md](REMOVED_IN_2.0.md).

## Limits in 2.0.0

What is not done, not measured or limited in this release. [READINESS_2.0.md](READINESS_2.0.md) has the measurements and
[SECURITY_REVIEW.md](SECURITY_REVIEW.md) the open findings.

- **Containment depends on how you run captains.** At the level Shared account, a captain runs as the same operating system
  user as the Admiral. It can read the Admiral's files, including the database and the master key, so the checks of the API do
  not hold it. A hostile captain at that level can approve its own proposal by going around the API. The levels Separate
  account and Separate host were not tested live. See [CONTAINMENT.md](CONTAINMENT.md).
- **No review by an outside party** has been done.
- **Stored commands run unattended.** Storing or changing a command needs a signed-in person with a fresh elevation, but the
  stored command then runs without one, so pipelines keep working. A file written into a battery pack that names no command
  yet is not checked again when a command is added later; adding the command itself needs the elevation.
- **Slack and Teams were not tried in a real workspace or tenant.** They were tested end to end against a scripted stand-in.
  Teams over a socket is a Microsoft preview, and Teams bots do not hear each other. Through the Proxy, whoever can see a
  Teams call's token can reuse it for about an hour (inherent to Bot Framework). Deliver Teams directly when the relay is not
  trusted.
- **The organization in real use is not measured.** An organization was not run on the maintainer's own repositories. The
  reliability gate ran only in three short runs, on another configuration than the baseline. The first-time journeys were
  run by script, not timed with people who do not know Armada.
- **Leaked secret values are measured only in part.** No planted value leaked in one full release run with scripted captains.
  PostgreSQL, a run after the registry keys are entered, and a Harbor on another computer were not part of it.
- **Clients.** The TypeScript and Python clients (`armada-ai-client`) reach npm and PyPI with the release. In the run with a 1.7 Admiral, the phone app
  ran as a web export; an iOS or Android build and a delivered push were not tested there. The VS Code extension 2.0 works only
  with a 2.x Admiral.
- **Split mode with Harbors is experimental.**
- **No native speaker has reviewed the languages other than English.**
