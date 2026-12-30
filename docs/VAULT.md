# The vault

Armada keeps secrets for a tenant: tokens of other systems, passwords, signing keys, webhook secrets and the
credentials other Admirals use to reach this one. The Admiral encrypts each value under its
[master key](OPERATIONS.md#the-master-key-and-token-reveals), uses it for its own work (a peer's credential, a webhook
signature), and shows it to a person only through a recorded reveal. This page says what is stored and how, who can read a
value, how to let a script read one, what a stolen copy of the data exposes, and which private addresses the Admiral may
reach for a tenant.

## What is stored and how

```bash
armada secret add ci-registry --kind Token --description "npm token for CI"   # asks for the value without echo
armada secret add signing --kind SigningKey --from-file ./key.pem
armada secret list
armada secret add npm-publish --kind RegistryKey --expires 90d
armada secret replace ci-registry                  # asks for the new value without echo
armada secret remove ci-registry
```

A secret has an id (`sec_`), a name unique in its tenant (letters, digits, `.`, `-` and `_`, at most 128 characters), a
kind (`Token`, `Password`, `RegistryKey`, `File`, `KeyPair`, `SigningKey`, `WebhookSecret`, `PeerCredential` or `Other`), a
description, an optional expiry, and a value of 8 to 65,536 characters. A value of fewer than 8 characters is refused,
because Armada takes the values of secrets out of logs, and a short one would take ordinary words with it. The value is
encrypted with AES-256-GCM under a key derived from the master key for the purpose `secret`, and bound to the secret's id: a value copied onto another row does not open. The CLI takes the value from
a prompt or a file (`--from-file`), never from an argument, so it stays out of the shell's history. Adding or replacing a
secret asks for your password again, and a pipe cannot answer that: give the value of another program as a file, for example
`--from-file <(op read op://ci/npm/token)`.

No list, read, event or log carries a value. A secret shows `HasValue` and, for a value of twelve characters or more that is
not a signing key, key pair or file, its last four characters (`ValuePreview`). A `PeerCredential` is also stored as a SHA-256 hash, so the
Admiral finds the peer that presented it without decrypting every row.

Writing, changing and deleting a secret take a tenant admin, signed in, with a fresh [elevation](AUTHORITY.md#elevation). No
token writes a secret, and no MCP tool does. Any member of the tenant lists secrets by name (`GET /api/v1/secrets`, the
`enumerate` type `secrets`). Deleting a secret deletes the reveal scopes that name it; the record of its reveals stays.

Replacing a value forgets the old one and its expiry. `GET /api/v1/secrets/{id}` lists under `ValueChanges` who wrote a value
and when, the latest 100, never what it was. The key of a model endpoint and the GitHub token of a vessel are secrets too,
named after their record; they are renamed and deleted only with it.

## Where a value lives

`Location` says where, and only the first is revealed through the Admiral:

| `Location` | The value | How to create it |
|---|---|---|
| `Admiral` | In the Admiral's database, encrypted | `armada secret add <name>` |
| `Harbor` | Only on the computer of one Harbor, encrypted under a key in that computer's credential store. The Admiral knows the name, when a value was entered and when it expires | `armada secret add <name> --harbor hbr_...`, then enter the value on that computer |
| `Host` | In a variable or file of the Admiral's host, or of a Harbor's | `--provider EnvironmentVariable --key NPM_TOKEN`, or `--provider FilePath --key /run/secrets/npm` |
| `Provider` | In another secret manager, read when it is needed | `--provider AwsSecretsManager`, `AzureKeyVaultSecret`, `HashiCorpVault` or `OnePassword`, with `--key` and, where the answer has fields, `--field` |
| `Lease` | Nowhere: each use gets a credential of at most one hour | `--provider LeaseCommand` or `LeaseTokenExchange` |

**On a Harbor.** The Harbor app shows its secrets under Status, Secrets: add one, enter or replace a value, remove it, or
show it after you unlock the computer. Without a window, pipe the value in on that computer:

```bash
op read op://ci/npm/token | armada-harbor --set-secret npm-publish
```

A reveal there is reported to the Admiral with its reason, also later when the link was down, and listed with the others. A
secret deleted at the Admiral while the Harbor is connected is deleted there at once. When the Harbor was not connected, its
app lists the value as one the Admiral no longer knows, no run gets it, and a person removes it. Armada does not remove it by
itself, because an Admiral restored from an older backup would otherwise destroy the only copy. Back these values up where you
got them.

**At another secret manager.** Armada runs the manager's own command-line tool (`aws`, `az`, `vault`, `op`) on the host that
reads the value, with the sign-in that host has. The answer is kept in memory only, and an error says which tool failed, never
what it printed.

**Leased.** A `LeaseCommand` runs a program of yours that prints the credential and its lifetime as JSON; a
`LeaseTokenExchange` exchanges another credential at a token endpoint (RFC 8693). A lease over an hour is given back and
refused. It is revoked when its run ends, with the revoke command or the revocation address (RFC 7009). The program and the
revoke command are [stored commands](AUTHORITY.md#stored-commands): setting a new one takes a signed-in person with a fresh
elevation. Setting one that the Admiral host runs takes a server admin while the Admiral holds more than one tenant.

A reference that the Admiral's own host reads takes a global admin to create, because that host serves every tenant. A file in
the Admiral's data directory is never read. On a hosted Admiral all of these live on the tenant's own Harbor, and the Admiral
keeps no registry key, file or key pair: it stores only what it uses itself, such as a webhook secret. `MaxSecrets` of the
tenant's plan limits how many it has.

### Where a record sends a secret

A notification endpoint, a tool server, a registry, a workflow profile and a remote employee can name a secret, and Armada then
hands it to that address or that command. So naming a secret in one of them, and changing the address or the command of one that
has a secret, takes a tenant admin, signed in, with a fresh [elevation](AUTHORITY.md#elevation). A token is refused
(`PersonOnly`), also when it approves a proposal, and so is a session that came through the remote-access Proxy. Every other
change of such a record works as before.

## Expiry

`--expires` takes a date or a number of days. A secret is in its notice when a quarter of its life is left, urgent at three
days, and then expired. `armada secret list` and `armada doctor` show it, and `armada_vault_secrets_expiring` counts it.
Each stage is announced once as the `secret.expiring` WebSocket event. The key of a registry is also a `key_expiry` item in Needs
You ([REGISTRIES.md](REGISTRIES.md#when-a-key-expires)). `MaxRegistries` of the tenant's plan limits how many registries it has.

## Changing the master key

```bash
armada secret rotate-key --yes
```

A global admin, signed in, with a fresh elevation makes a new master key. The Admiral encrypts every stored secret and token
again under it while it keeps working, and then discards the old key. An interrupted change is finished at the next start:
both keys are kept until nothing needs the old one. A key mounted read-only is changed by whoever mounts it.

**Back up the database again afterwards.** A backup holds ciphertext and never the key, so one taken before the change opens
only under the old key. Restored without it, secrets and tokens have to be written again; tokens keep working, and cannot be
revealed. Keep a copy of the key apart from the backups.

## Who reveals a secret

```bash
armada secret reveal ci-registry --reason "Setting up the new build agent"
armada secret reveals
```

`POST /api/v1/secrets/{id}/reveal` (also by name, and the socket command `reveal_secret`) returns the value to:

| Caller | Needs |
|---|---|
| A tenant admin's session (or a global admin's) | A fresh elevation and a reason of at most 1,000 characters. When the admin's account was changed from outside the tenant, the hold of `access.outsideChangeHoldHours` applies |
| A personal token | A [reveal scope](#letting-a-script-read-a-secret) that names the secret, set by an admin who still holds the role. No reason |

Every other credential is refused with `PersonOnly`: a harness, Harbor, provisioning or run token, and a user's session. A
token outside its scope gets `OutsideRevealScope`; a scope whose admin has since lost the role gets `RevealScopeSuspended`
until another admin sets it again. A reveal through the remote-access Proxy is refused. In hosted mode a global admin reveals
only in their own tenant, and another tenant's secret answers `404`. A value the Admiral cannot read, because it was
encrypted under another master key, answers `409` `NotRevealable` and says to write the value again.

Before the value leaves, the reveal is stored with the secret, who asked, the reason, the client and its address, the token
and the admin who scoped it, and the time. The answer is never cached (`Cache-Control: no-store`) or kept in the request
history. The event [`secret.revealed`](WEBSOCKET_API.md#secretrevealed) goes to the tenant's admins and the global admins,
without the value, and `armada_reveals_total` counts it with `what=secret`. `GET /api/v1/reveals` lists secret reveals
beside token reveals, with `SubjectKind` `secret`.

## Letting a script read a secret

A script that needs a secret at run time gets a personal token that may reveal only that secret:

```bash
armada token create --name release-script --reveal ci-registry,signing
armada token update crd_abc123 --reveal ci-registry       # replace the list
armada token update crd_abc123 --reveal ""                # take the right away
```

and reads the value with nothing else on standard output:

```bash
NPM_TOKEN="$(ARMADA_TOKEN=... armada secret reveal ci-registry)"
```

`PUT /api/v1/credentials/{id}/reveal-scope` sets the whole list, by id or name, at most 100 secrets. Only a tenant admin's
elevated session sets a scope, and only on a personal token of the tenant; a global admin's token takes a global admin.
`GET` on the same path shows the list to the token's owner and the admins, with `Suspended` on a row whose admin has lost
the role. `armada doctor` lists, under **Tokens That Reveal**, every token with a scope, the secrets it names and when it
last revealed one.

A scoped token is as good as the secrets it names. Where captains run under the account the token is stored on, they can
reveal with it too. Keep it on a machine and account of its own, the way [CONTAINMENT.md](CONTAINMENT.md) describes.

## Giving a secret to an employee

A run gets a secret only through a secret grant (`sgr_`): one secret, for one employee, tool server of an employee, or workflow
profile. Look first, then grant:

```bash
armada secret grant npm-publish --employee Publisher --vessel my-lib --variable NPM_TOKEN --preview
armada secret grant npm-publish --employee Publisher --vessel my-lib --variable NPM_TOKEN --days 30
armada secret grant signing --employee Publisher --vessel my-lib --file --variable SIGNING_KEY_FILE --file-name key.pem
armada secret grant test-db --workflow-profile wfp_abc123 --vessel my-lib --variable TEST_DB_URL
armada secret grants
armada secret revoke sgr_abc123
```

| A grant says | |
|---|---|
| Where it applies | At least one vessel (`*` for all), and, when you name them, duties. A `RegistryKey` also names its registries, never all of them |
| How the run gets the value | In an environment variable, as a file that only its owner reads, or brokered: Armada uses it in a tool of its own and the run never has it |
| On which host | The value of a secret that the Admiral stores goes to a Harbor only when the grant names that Harbor |
| Until when | An optional expiry |
| What the key itself can do | `--key-reach`, in your words. Armada cannot read it from the key |
| Whether it can be passed down | `--delegable`, off by default |

**Who grants.** A tenant admin, signed in, with a fresh [elevation](AUTHORITY.md#elevation). No token makes a first grant. An
employee that holds a delegable grant may pass it to employees below it, in its own run (`grant_secret`), with the same reach or
less: never more vessels, duties, registries, time, or another way of delivery. What it passes down ends when its own grant ends.
A [remote employee](REMOTE_EMPLOYEES.md) never receives a secret, because it runs outside Armada.

The preview lists the open missions that would receive the value and says of the others why not. It and every list state
[how well the value is kept apart](CONTAINMENT.md). Retiring an employee revokes its grants, and bringing it back does not
restore them.

## What a run receives

One planner in the server decides it when a process starts, for captains and checks, on the Admiral's host and on a Harbor:

- **A mission** receives a secret when its employee is active and holds a grant that covers the vessel and the duty, on a host
  where the value may be. A secret that a Harbor holds sends its missions to that Harbor.
- **A conversation** receives nothing when it starts. When a person asks the employee to use a secret, the employee reads it
  with `get_secret`, as described [below](#a-secret-in-a-conversation). Nobody asks in a heartbeat, another wake or a turn that
  Armada starts, so those receive none. Neither does a check that a turn starts, nor a shadow run of a trial.
- **A check** receives the `VaultSecret` entries of its workflow profile's `RequiredInputs`, when the profile holds the grant and
  a person started the check, or when the stage's employee holds it. A check with a command of the caller's own receives none,
  and a retry runs the profile's command. Readiness asks the store on the host that will run the check, and says so when a
  profile declares nothing: its checks then inherit the environment of that host.
- **A tool server** receives what its `Environment` or `Headers` name, when the secret is granted to it for that employee.
- **A release** receives a registry's key only in the stage that publishes, after its conditions hold.

A file is written outside the workspace, in a folder of the run's own, and removed when the run ends. A restart removes what a
stopped Armada left. No captain and no check inherits a variable whose name starts with `ARMADA_`, except those that Armada sets
for that run. A grant cannot set `PATH`, `HOME`, a loader variable such as `LD_PRELOAD`, or a name that starts with `ARMADA_`.

The value is in no prompt, instruction file, handoff, message or memory. `armada secret uses` lists which run received which
secret, on which host, when, and when that run ended. A value that an employee read with `get_secret` is on the list too, with
the conversation or the mission as its run. A granted secret that stayed away is the event `secret.withheld`, with the
reason.

### A secret in a conversation

Ask an executive or another employee to use a secret, by its name. It calls the MCP tool `get_secret`, which returns the value
at once. There is no approval: the grant is the approval. The same rules decide as for a mission, with these for a conversation:

- **The grant covers every vessel** (`*`), because a conversation works on none. A grant that names duties also names `Converse`.
- **A signed-in person of the tenant started the turn.** A turn that a message from Slack or Teams, a webhook, a trigger or
  another Admiral started is refused, and so is one that Armada started.
- **The value may be on that host.** When the conversation runs on a Harbor, a value that the Admiral stores needs a grant that
  names the Harbor.
- **The employee works in Armada and is active.** A brokered grant, a grant to a tool server and a registry key are not read
  this way.

A mission can call `get_secret` as well, under the rules for its own vessel. That also reaches a grant given after it started.

When it is refused, the employee says why and what to change. For a missing grant, a tenant admin gives it in the vault:

```bash
armada secret grant deploy-token --employee "Chief of Staff" --vessel '*' --variable DEPLOY_TOKEN
```

**A value that only a Harbor holds** never goes to the Admiral, so the tool cannot return it. A turn that a person started on that
Harbor receives it when it starts, in the variable or the file of the grant, and `get_secret` answers with the name of that
variable. A turn on another host is refused.

The model has the value from then on. The stored conversation, the tool call shown under the reply, the logs and the events have
`[REDACTED]` in its place. A provider that serves the model sees it, as it sees everything the model reads. To let the value be
seen by nobody but Armada, choose a brokered grant.

### What is taken out of what a run says

While a run lasts and for a day after, Armada replaces every value that was handed out with `[REDACTED]` in captain output and
logs, check output, tool arguments, events, messages, memories, missions and their diffs, agent tasks, the black box,
socket broadcasts, trace attributes, text sent to other Admirals, and what a Harbor sends. It finds the value whole or split over
pieces of output, each line of a value with several lines, and its base64, URL, JSON, HTML and hex forms. A binary artifact that
contains a value is refused.

**A value that only a Harbor holds** is never known to the Admiral, so the Harbor takes it out. It does so in everything it sends, and
it stands between the run and Armada's tools: the run gets an address on its own computer and a token that works only there, and
each call loses the values before it goes on to the Admiral. What Armada then stores or posts for the run never had them.

**What it does not find:** a value that a run changed in another way: reversed, split with other text between, compressed or
encrypted. Armada also does not read what a run writes to a file of its workspace or a website. It looks in commits only before it
pushes or merges them, as below. A captain that has a value
can use it. Give it one with as little reach as the work needs, and see [CONTAINMENT.md](CONTAINMENT.md).

### What is looked for before a push or a merge

Before Armada pushes or merges anything, it looks in every commit that would go for the values of the secrets that the runs of that
work were given. The check covers a landing in each mode, the merge queue, the branch of a pull request, the branch of a stopped
mission, the tag of a release, and a branch that a person has Armada push or merge. A value that a later commit removed counts,
because it stays in the history. The message of a commit and the names of its files count too.

**When a value is found, nothing is pushed or merged and the work is kept.** Needs You names the secret, the file and the commit, and
never the value. Replace the key, have the commit rewritten so that no commit holds it, and ask again, for example with
**Retry landing**. Asking again looks again. A commit that was found stays refused after the key is replaced.

Only exact values are looked for, whole or in the forms listed above, so nothing is stopped because it looks like a key. Work without
a mission, such as a release, is compared with the secrets that any run on its vessel was given. Commits that the remote's target
branch has already are not read.

**Where it happens.** The Admiral looks for the values it can read, and a Harbor for the values it holds. No value is sent to the
other side. When the repository is on a Harbor and the value with the Admiral, the changes come to the Admiral, up to 32 million
characters. A Harbor that is away or too old (`commit-check-v1`, see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)) holds the push, and
Needs You says which secret could not be looked for.

**Time.** One look takes at most two minutes on each computer and reads at most 256 million characters of changes. When that is not
enough, nothing is pushed and Needs You says so. Ask again, have large files taken out of the commits, or look yourself and push the
branch by hand.

**What it does not find:** a value shorter than 8 characters (Armada delivers none); a value in a compressed file; one line of a value with several lines,
unless it is a line of a private key; and a value that was leased for a run or replaced more than a day ago, or before the Admiral or
the Harbor last started. A push that a person or a run makes with git itself is not looked at.

## What a copy of the data exposes

| Someone who has | Can read |
|---|---|
| The database alone, or a backup of it | Names, kinds, descriptions and previews of secrets, and the record of reveals. Not a value: it is encrypted |
| A backup from before a change of the master key | The same as the database alone. Its values open under the old key only |
| A Harbor's computer, as its user | The secrets that Harbor holds. Not those of the Admiral or of another Harbor |
| The database and the master key | Every secret's value, as well as every stored token |
| A personal token with a reveal scope | The secrets its scope names, until the scope is changed or the token revoked |

When the database and the key may both have leaked, replace each secret at its source and write the new value with
`armada secret replace <name>`, change the master key with `armada secret rotate-key`, then revoke or rotate the tokens as [OPERATIONS.md](OPERATIONS.md#what-a-copy-of-the-data-exposes)
says.

## Outbound addresses

Every request the Admiral sends on a tenant's behalf (to an A2A peer, a push endpoint, a webhook) goes through one address
policy. By default it reaches public addresses only: loopback, private, link-local (including the cloud metadata address
169.254.169.254), and other internal ranges are refused, for addresses written in the URL and for the addresses a host name
resolves to. The address is checked again when the connection is made, so a name that resolves differently the second time
cannot reach an internal address. Redirects are followed for `GET` and `HEAD` only, at most five, each target checked; an
`Authorization` header is not carried to another origin.

A tenant whose peers live on a private network allows those addresses:

```bash
curl -X PUT "$ADMIRAL/api/v1/outbound/allowed-networks" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"Networks":[{"Network":"10.20.0.0/16","Reason":"Build farm"}]}'
```

An entry is an address (`10.20.0.5`, `fd00::5`) or a CIDR range (`10.20.0.0/16`), at most 100 per tenant, set by a tenant
admin (`PUT` replaces the whole list; the socket commands are `get_outbound_allowed_networks` and
`update_outbound_allowed_networks`). Host names are not accepted: the policy decides by address. A hosted Admiral ignores the list (`IgnoredInHostedMode`
is true) and reaches public addresses only.
