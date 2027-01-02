# Operating Armada

Read this if you are the person who keeps an Armada install running: picking a deployment shape, knowing which ports
are open and why, protecting the data, keeping storage in check, and getting a stuck install moving again. It
assumes Armada is already installed. For first-time setup, start with [GETTING_STARTED.md](../GETTING_STARTED.md)
or [DOCKER.md](DOCKER.md); for moving between versions, read [UPGRADING.md](UPGRADING.md).

Most settings named below live in the Admiral's settings file. On a single box that is `~/.armada/settings.json`
(the data directory can be moved with the `ARMADA_DATA_DIR` environment variable). In the Docker stack it is
`docker/armada/armada.json`, mounted into the container at `/app/data/settings.json`. Changes to the settings file
take effect on the next server start. A data directory that 2.0.0 creates is readable by your account only. An older one keeps its
permissions, and `armada doctor` names what others can read. [CONTAINMENT.md](CONTAINMENT.md) says how to keep captains out of it.

## Deployment topologies

Armada has four shapes in practice, and any of them can serve other machines (see Remote Admiral below). They differ mainly in where the agent CLIs run, because a captain needs the
code, the git credentials, and the agent's own login on the machine that launches it.

### Single box (Local mode)

The Admiral, the dashboard, and every captain run on one machine, usually the developer's own. This is the default
(`deploymentMode` is `Local`), it has the fewest moving parts, and it is the shape the README walks through. The
Admiral serves the REST API, WebSocket, and React dashboard on port 7890 and the MCP server on port 7891; captains
are launched as child processes in git worktrees under `~/.armada/docks`.

Pick this unless you have a reason not to. To keep it running across reboots, see
[RUN_ON_STARTUP.md](RUN_ON_STARTUP.md), which covers a Windows startup entry, a `systemd --user` unit, and a
`launchd` agent.

### Docker

`docker/armada/compose.yaml` runs the Admiral (`armada-server`), the standalone React dashboard (`armada-dashboard`,
nginx on host port 3000), and an observability stack (Prometheus, Tempo, Loki, Grafana). The database is in `docker/armada/db`,
the logs in `docker/armada/logs`, the master key in `docker/armada/secrets`, and the rest in the volume `admiral-data`. The container
binds `0.0.0.0`, so the published ports are reachable from other hosts on the network.

Be clear about what the container can do: the server image includes `git` but no agent CLIs, so a containerized
Admiral in Local mode can run missions on API-endpoint captains (the tool loop runs inside the Admiral) but not on
Claude Code, Codex, or the other CLI runtimes. For CLI captains from a container, use split mode below. A vessel
whose repository is a host checkout mounted into the container needs that path trusted for git (the files belong to
your host user, not the container's UID 1654); [DOCKER.md](DOCKER.md#vessels-from-repositories-mounted-into-the-container)
shows the `GIT_CONFIG_GLOBAL` setup. The
standalone dashboard on port 3000 proxies the API and WebSocket to the Admiral, so it needs no extra configuration. [DOCKER.md](DOCKER.md) covers volumes, building images, and factory reset;
`docker/update.sh` (or `docker/update.bat`) pulls the images that the compose file
names, creates the master key when it is missing, and recreates the stack without touching volumes.

### Split mode with a Harbor (experimental)

Split mode is marked **experimental** and is excluded from the compatibility promise. It works, but its
transport and settings may still change.

In split mode the Admiral runs detached (typically in Docker via `docker/armada/compose.split.yaml`) and a Harbor
runs on each machine where code and agent logins live. The Harbor dials out to the Admiral over a WebSocket on the
Admiral port at `/v1.0/harbor/connect`, receives host work (git, worktrees, captain launches), and streams results
back. Captains it launches call home to the MCP URL the Admiral advertises in `harbor.advertisedMcpBaseUrl`. The
split profile sets `deploymentMode: "Split"` and `requireHarborForLaunch: true`, so a mission waits until an eligible
Harbor owned by the requesting user is connected rather than running inside the container.

Two operational details matter here. A Harbor that presents its Harbor token (`x-access-key` or an
`Authorization` header) registers under the tenant and user of that token; any other credential is refused. A Harbor without one is accepted only when
the Admiral listens on a loopback hostname and the Harbor connects from loopback; set `harbor.requireAuth: true` to
require a Harbor token in every case. The Docker split profile binds `0.0.0.0`, so its Harbors must present
one. And the advertised MCP URL must be reachable from the Harbor host, not from inside the container. [HARBOR.md](HARBOR.md) explains the model and
[HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md) the wire contract.

### Admiral rollouts while missions run

An Admiral restart leaves Harbor-hosted mission agents running. Before accepting Harbor links, the new Admiral
restores ownership from the persisted mission, captain, dock and Harbor job records. The reconnect acknowledgement
retains those jobs, and their output and exit events continue through the mission lifecycle. Mission ID, process ID,
branch, dock, start time and `RedispatchAttempts` remain unchanged when no new agent was launched. The mission log
records an explicit reattachment note rather than another "Agent starting" entry. Explicit captain stop and recall
operations still stop remote agents.

Startup allows restored jobs `harbor.heartbeatTimeoutSeconds` to reconnect before normal stall recovery applies;
after that, a captain whose Harbor is still not linked is held as unreachable for `harborDisconnectGraceMinutes` (see
[HARBOR.md](HARBOR.md#unreachable-is-not-stalled)), and an unreachable or stop-pending episode that began before the
restart continues from its recorded events instead of starting over.
If the Harbor reports that a job disappeared, Armada waits for its replayed exit, then handles a missing job as an
interruption. A real recovery launch retains the existing worktree and its uncommitted changes, adds continuation
instructions, and increments `RedispatchAttempts` before attempting the launch. Recovery limits still apply;
exhausted infrastructure interruptions are reported as infrastructure failures rather than model crashes.
Admiral-local agents cannot outlive their host restart and use this counted recovery path. The Admiral's database
and log directory must be persistent across image updates. This does not provide a distributed lease for multiple
Admirals running against the same database simultaneously, or preserve in-memory model execution across a Harbor
process restart.

### Remote Admiral

Any of the shapes above can serve other machines: bind `rest.hostname` beyond loopback (or put a TLS proxy in front),
give each user or machine a bearer token, and point clients at it. The `armada` CLI targets it with `--server`,
`--token`, and `--profile` (profiles shared with `armada tui`). [REMOTE_SERVER.md](REMOTE_SERVER.md) is the
end-to-end guide.

### Remote access through Armada.Proxy

`Armada.Proxy` lets you reach an Admiral that sits behind NAT without opening inbound ports to it. The Admiral opens
an outbound tunnel (`remoteControl.enabled`, `remoteControl.tunnelUrl`) to the proxy, and the proxy serves a portal
and a relayed dashboard on port 7893. The relay deliberately blocks or write-blocks some administrative routes; see
[PROXY_API.md](PROXY_API.md) for the policy. Setup is in [REMOTE_MGMT.md](REMOTE_MGMT.md) and day-two operations,
including the common failure modes, are in [TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md). The proxy and the tunnel
share one password. The proxy refuses to start while that password is blank or the built-in default `armadaadmin`
(set `password` in `proxysettings.json` or `ARMADA_PROXY_PASSWORD`; `allowDefaultPassword` overrides this for a local
test only), and the Admiral does not start the tunnel until `remoteControl.password` is set. Proxy logins and tunnel
handshakes are rate limited per client address (429 with `Retry-After`).

## Ports

Every port below is configurable. The table shows defaults and the process that binds each one.

| Port | Bound by | Purpose | Setting |
|------|----------|---------|---------|
| 7890 | Admiral | REST API, OpenAPI (`/openapi.json`), React dashboard at `/dashboard`, WebSocket at `/ws`, Harbor link at `/v1.0/harbor/connect` | `admiralPort`, `rest.hostname` |
| 7891 | Admiral | MCP server (`/mcp`) used by harnesses and other MCP clients, and by captains calling home | `mcpPort` (binds the same `rest.hostname`) |
| 9464 | Admiral | Prometheus scrape endpoint (`/metrics`), only when telemetry and its Prometheus endpoint are enabled (off in the Docker configs) | `telemetry.prometheusPort` |
| 7893 | Armada.Proxy | Proxy portal, relayed dashboard, tunnel endpoint at `/tunnel` | `ArmadaProxy.port` |
| 3000 | Docker `armada-dashboard` | Standalone React dashboard served by nginx | compose port mapping |
| 3200 | Docker `tempo` | Traces, bound to 127.0.0.1 | compose port mapping |
| 9090 | Docker `prometheus` | Prometheus UI, bound to 127.0.0.1 | compose port mapping |
| 3100 | Docker `loki` | Loki log store, bound to 127.0.0.1 | compose port mapping |
| 3001 | Docker `grafana` | Grafana UI, bound to 127.0.0.1 (login `admin` and the password you set) | compose port mapping |
| 514/udp | outbound only | Syslog target the Admiral sends to by default (`127.0.0.1:514`) | `syslogServers` |

On a single box `rest.hostname` defaults to `localhost`, which keeps both 7890 and 7891 off the network. Setting it to
`0.0.0.0`, `*`, or `+` exposes both listeners, and the Docker configs do exactly that. To run the Admiral for other
machines (credentials, TLS, and connecting the dashboard, TUI, CLI, MCP clients, and Harbors), follow
[REMOTE_SERVER.md](REMOTE_SERVER.md). When you change `admiralPort`,
also set `ARMADA_BASE_URL` before running the install, update, or health-check scripts so they probe the right
address.

## TLS

Terminate TLS in front of Armada. The Admiral has a `rest.ssl` flag that turns on TLS in
the underlying web server, but there is no setting for a certificate path, and the MCP listener has no TLS option at
all, so the flag alone does not give you a working HTTPS endpoint on every platform. Treat it as unsupported.

The reliable setup is a reverse proxy (nginx, Caddy, Traefik, or a cloud load balancer) on the same host that holds
the certificate and forwards to `localhost:7890` and `localhost:7891`. Forward WebSocket upgrades for `/ws` and, in
split mode, `/v1.0/harbor/connect`. Keep the Admiral bound to loopback behind the proxy so nothing bypasses it. Two
details matter, each verified through Caddy: the MCP listener answers only the `Host` it is bound to, so the proxy
must send `Host: localhost:7891` upstream (otherwise MCP returns 404); and
because the proxy connects from loopback, set `harbor.requireAuth: true`, or a Harbor without a credential is
accepted through it, without an owner. A tested Caddyfile and
the client setup are in [REMOTE_SERVER.md](REMOTE_SERVER.md#3-tls-with-a-reverse-proxy).

The tunnel to Armada.Proxy is the one place where TLS is built in: give `remoteControl.tunnelUrl` a `wss://` (or
`https://`) URL and the Admiral validates the proxy's certificate. Put the proxy itself behind a TLS-terminating
front end so the browser session and the tunnel both travel encrypted. Database connections to PostgreSQL can
require encryption with `database.requireEncryption`.

## Backups and restore

Back up before every upgrade, before a restore, and on a schedule that matches how much work you can afford to lose.

For SQLite (the default provider), the Admiral has a built-in backup. `GET /api/v1/backup` returns a ZIP containing
a consistent snapshot of `armada.db` taken with the SQLite online backup API, the current `settings.json`, and a
`manifest.json` with the schema version, Armada version, and record counts. The same operation is available as the
`backup` MCP tool, and backups written by the server land in `~/.armada/backups`.

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:7890/api/v1/backup -o armada-backup.zip
```

`POST /api/v1/restore` takes that ZIP as an `application/zip` body, checks that it contains a valid `armada.db` with
a `schema_migrations` table, writes a safety backup of the current database to `~/.armada/backups` first, and then
replaces the database, and `settings.json` when the ZIP has one. Settings of a 1.x backup get their 2.0 names during the
restore, as [an upgrade](UPGRADING.md#settings-that-moved-or-changed) does. Restart the server afterward; in-memory state is not reloaded until you do. Full request and
response details are in [REST_API.md](REST_API.md#backup-and-restore).

Two cautions. The backup ZIP includes `settings.json`, which can contain the database password, so
store backups as secrets. It does not include the master key, and should not: see
[The master key and token reveals](#the-master-key-and-token-reveals) for where the key is and how to keep it. And the built-in backup only understands SQLite. For PostgreSQL, use the database's
own tools (`pg_dump`) and copy the settings file separately. Restore those with the matching native tools while the Admiral is stopped.

In the Docker stack you can also stop the stack and copy `docker/armada/db` and `docker/armada/armada.json`. That is a
complete backup of the database. Keep `docker/armada/secrets/master.key` too, in another place. The pre-upgrade backup procedure and how schema migrations run are covered in
[UPGRADING.md](UPGRADING.md).

## The master key and token reveals

2.0.0 keeps an encrypted copy of every token it issues, so that a tenant admin can show a token's value again when a program
lost it, and keeps a record of each time somebody does. This section says where the key is, what to back up, who can show a
token, and what a stolen copy of the data exposes.

### Where the key is

| `vault.masterKeySource` | Where the key is kept |
|---|---|
| null (default) | The OS credential store for the per-user installation in `~/.armada`. A file in the data directory for an Admiral with a data directory of its own: a container, a service, a second installation |
| `CredentialStore` | The OS credential store, under the service name `armada-admiral` |
| `File` | `vault.masterKeyFile`, by default `master.key` in the data directory, readable by its owner only. A container or a cluster mounts it, also from a read-only directory ([DOCKER.md](DOCKER.md#the-master-key), [KUBERNETES.md](KUBERNETES.md#the-master-key)) |

The key is never read from an environment variable. The file `master.key.id` in the data directory records the key's
fingerprint, so an Admiral that finds the key missing or replaced refuses to make a new one and says which key to restore.
`armada doctor` names where the key is under **Master Key**, and warns when other accounts of the computer can read it.

**Back the key up apart from the database.** The backup ZIP and `pg_dump` hold the encrypted copies but not the key.
Without the key, every token still works, because sign-in checks a hash, but none can be shown again. Kept in the same
place as the database, the key undoes the encryption.

### When the only administrator lost the password

Another administrator can set a new password under **Settings > Access**. When there is none, reset the sign-in on the
Admiral's own computer, in a terminal, as the account the Admiral runs as. The Admiral may run or be stopped.

```bash
armada server reset-admin                          # the first administrator, or the only one
armada server reset-admin --email ada@example.com  # another one
armada login --code                                # enter the code, then choose a new password
```

The old password and every session of that account end. The code works once, within 24 hours; on the sign-in page of the
dashboard it goes into **One-time code**. Tokens and running work stay. The event `account.sign_in_reset` records the
account of the computer that did it and when, never the code.

The command writes the Admiral's database itself, so no network access, token or Armada role is enough for it: it needs
write access to the data directory or, with PostgreSQL, the connection in `settings.json`. It refuses `--server`, `--json`,
a pipe, and the run of a captain. Captains that run as the same account can write the same files, whatever this command
refuses; [CONTAINMENT.md](CONTAINMENT.md) says how to keep them apart. The Docker image has no CLI: run the command with
`ARMADA_DATA_DIR` set to the mounted data directory, as the user that owns it (UID 1654), while the container is stopped.

### Who can show a token again

```bash
armada token reveals                                   # who showed which token, and why
armada token reveal crd_abc123 --reason "CI lost its token after the runner was rebuilt"
```

A reveal takes a tenant admin, signed in, with a fresh [elevation](AUTHORITY.md#elevation), and a reason of at most 1,000
characters. A global admin's token takes a global admin. A session cannot be shown, and neither can a token whose copy was
made under another master key (`409` `NotRevealable`). A reveal through the Proxy is refused. In hosted mode a tenant admin
of another tenant gets `404`. When an admin's account was changed from outside the tenant, that admin cannot reveal or lend
for `access.outsideChangeHoldHours` (24 in hosted mode, otherwise 0).

Before the value leaves the Admiral, the reveal is stored with the token, its owner, who showed it, the reason, the client
and its address, and the time. A log line says the same, and the event `credential.revealed` goes to the tenant admins, the
token's owner and the global admins. `GET /api/v1/reveals` lists them: a tenant admin sees the tenant's, anyone else the
reveals of their own tokens.

### What a copy of the data exposes

| Someone who has | Can read |
|---|---|
| The database alone, or a backup of it | Everything in the database that is not a secret. Not a password, a session or a run token: those are hashes. Not a token's value, a model endpoint's API key, a vessel's GitHub token or a secret of the [vault](VAULT.md): those are encrypted. A backup made by a 1.x Admiral, also the one the upgrade makes, holds keys and tokens as written |
| `settings.json` | The database password with PostgreSQL. Its other secrets are in the vault, and the file names them |
| The database and the master key | Additionally the value of every personal, harness, Harbor and provisioning token, and can act as their owners until the tokens are revoked or rotated, and the value of every secret in the [vault](VAULT.md) |

When both may have leaked, revoke or rotate every token (`armada token revoke <id>`, `armada token rotate <id>`) and change
the model endpoint keys. `armada secret rotate-key --yes` replaces the master key and encrypts every stored value again under
the new one; back up again afterwards, because an older backup opens only under the old key
([VAULT.md](VAULT.md#changing-the-master-key)).

### Secrets and outbound addresses

The same key encrypts the [vault](VAULT.md): secrets a tenant stores for the Admiral's own use, such as the credentials of
A2A peers and webhook secrets, the keys of model endpoints and vessels, and the secrets of `settings.json`. A secret's value is shown only to a tenant admin's elevated session with a reason, or to a
personal token whose reveal scope names it, and each reveal is recorded beside token reveals with `SubjectKind` `secret`.
`armada doctor` lists the tokens that may reveal secrets under **Tokens That Reveal**. Requests the Admiral sends on a
tenant's behalf reach public addresses only, unless a tenant admin allowed a private address or range with
`PUT /api/v1/outbound/allowed-networks`; a hosted Admiral ignores that list. See [VAULT.md](VAULT.md#outbound-addresses).

### Secrets that runs receive

A run gets a secret only through a secret grant ([VAULT.md](VAULT.md#giving-a-secret-to-an-employee)). Its value is in the
environment of that process, or in a file that only its owner reads under the temporary directory, in a folder whose name starts
with `armada-secrets-`. The file is removed when the run ends, and a restart removes what a stopped Armada left. To see what a
run received, use `armada secret uses --run <id>`. To stop a secret from reaching any new run, revoke its grants or delete it;
a run that already has the value keeps it until it ends, so also replace the value at its source when it may have leaked.

Captains and checks inherit no variable whose name starts with `ARMADA_`. A check that read one, such as `ARMADA_DATA_DIR`, has
to name it as a secret or get it under another name.

### Triggers

A trigger's address takes posts with no credential; its signing secret is the proof, kept in the vault as
`trigger.<id>`. Put the Admiral behind TLS before you give a sender the address. A sender's clock must be within 300
seconds of the Admiral's. A delivery over 256 KiB is refused, each trigger takes at most its `RatePerMinute` (600 at most),
and a hosted tenant at most 600 a minute across its triggers and at most `MaxTriggers` triggers. `armada trigger fires
<name>` shows what each delivery was answered and what it started; `armada doctor` warns about a trigger with no secret
or whose recent deliveries all failed. Escalation rules are gone: an Event trigger on `mission.failed`, `captain.stalled`,
`mission.stage_over_budget`, `pool.exhausted` or `mission.recovery_exhausted` wakes an employee instead, and a
notification endpoint ([NOTIFICATIONS.md](NOTIFICATIONS.md)) tells a person. See [TRIGGERS.md](TRIGGERS.md).

### Standing orders

| Setting | Default | Meaning |
|---|---|---|
| `wakes.enabled` | `true` | Whether this Admiral runs the wake scheduler |
| `wakes.minIntervalMinutes` | 15 | Shortest interval of an order that names none. No order wakes more often than every 5 minutes |
| `wakes.maxIntervalHours` | 24 | Longest interval of an order that names none. No order waits longer than 168 hours |
| `wakes.maxConcurrent` | 4 | Wakes of one tenant that run at once. The rest wait their turn |
| `wakes.maxWaitingPerEmployee` | 10 | One-time wakes that may wait for one employee, 1 to 100 |

One Admiral holds the scheduler's lease; `armada doctor` says which and how late the oldest wake is. Tenants with wakes due
together are served in turn. See [STANDING_ORDERS.md](STANDING_ORDERS.md).

### Access settings

| Setting | Default | Meaning |
|---|---|---|
| `access.elevationMinutes` | 15 (1 to 60) | How long an elevation lasts after its last use |
| `access.outsideChangeHoldHours` | null: 24 in hosted mode, 0 otherwise (0 to 168) | How long an admin whose account was changed from outside the tenant cannot reveal or lend a token |
| `vault.masterKeySource`, `vault.masterKeyFile` | null | Where the master key is (above) |

## Insights rollups

A job counts each day into the rows that [Insights](INSIGHTS.md) reads. `armada doctor` warns when it is behind.

| Setting | Default | Effect |
|---|---|---|
| `insights.rollupIntervalMinutes` | 10 (1 to 60) | How often it runs. A pass that finds nothing new is cheap |
| `insights.rollupRetentionDays` | 400 (30 to 3,650) | How long its rows are kept. A smaller value is raised to 30 |
| `insights.weeklyDigest` | true | Whether `insights.digest` is sent on Mondays |

## Retention

Armada prunes some data on its own and lets other data grow. Know which is which before a long-running install
fills a disk.

| What | Setting | Default |
|------|---------|---------|
| Completed voyages, missions, events | `dataRetentionDays` (0 disables) | 30 days |
| Request history | `requestHistoryRetentionDays` (0 disables); `requestHistoryMaxBodyBytes` caps stored bodies | 30 days; 32 KB per body |
| Fleet action runs | `fleetActions.runRetentionDays` (1 to 3650) | 30 days |
| Scratch workspaces ([WORKSPACES.md](WORKSPACES.md)); `scratch.maxBytes` is the size each should stay under | `scratch.retentionDays` (0 to 365), from the day the lineage closes | 7 days; 1 GiB each |
| [Artifacts](ARTIFACTS.md); `artifacts.maxBytes` and `artifacts.maxBytesPerLineage` cap one file and one lineage | `RetentionDays` of the artifact | kept; 64 MiB each, 1 GiB per lineage |
| Server rebuild slots | `rebuildSlotRetentionCount` | 3 |
| Captain log files | `maxLogFileSizeBytes`, `maxLogFileCount` (rotation) | 10 MB, 5 files |
| Inactive conversations (pinned threads are kept) | `retention.conversationArchiveAfterDays`, `retention.conversationDeleteAfterDays` (0 disables each) | archive after 90 days; never delete |
| Reading docks of conversations on a vessel (the checkout a turn reads; also reclaimed when the conversation is archived or deleted) | `conversations.readingDockIdleMinutes` (5 to 10080) | 120 minutes idle |
| Finished background jobs (the newest of each kind is kept) | `retention.jobRetentionDays` (0 disables) | 30 days |
| Harbor metrics: ended Harbor job records, per-minute link samples, and link events (each Harbor's latest event is kept) | `retention.jobRetentionDays` (0 disables) | 30 days |
| Finished vessel import batches | `retention.importBatchRetentionDays` (0 disables) | 90 days |
| Decided, expired, or cancelled CLI permission requests (pending ones are kept; a deleted conversation takes its requests with it) | `retention.cliPermissionRequestRetentionDays` (0 disables) | 90 days |
| Rows of the agent audit (**Activity > Agent Acts**); export them first to keep them longer | `retention.agentAuditRetentionDays` (1 to 3650) | 90 days |
| Disposed items of employees' inboxes (open items are kept) | `retention.inboxItemRetentionDays` (0 disables) | 90 days |
| Ended wakes (the 5 latest of each standing order are kept) | `retention.wakeRetentionDays` (0 disables) | 90 days |
| Fires of triggers (one that still waits is kept) | `retention.triggerFireRetentionDays` (0 disables) | 90 days |
| Finished deliveries to notification endpoints | `retention.notificationDeliveryRetentionDays` (0 disables) | 90 days |
| Daily numbers of [Insights](INSIGHTS.md) and summaries of closed lineages; a hosted plan's `RetentionDays` shortens it | `insights.rollupRetentionDays` (30 to 3,650) | 400 days |
| Reports and briefs: archived first, then deleted | `retention.reportArchiveAfterDays` (0 never archives), `retention.reportDeleteAfterDays` (0 keeps them) | archived at 90 days, never deleted |
| Pre-migration database backups (the backup of the upgrade to 2.0 is not counted and never deleted) | `database.migrationBackupRetentionCount` | 5 |
| Black box entries (pinned entries are kept; see [Black box retention and storage](#black-box-retention-and-storage)) | `blackBox.retention.*` | 180 days; 30 days after resolution; 1000 per vessel; 1 GB in total |

Vessel health findings history is not pruned today and grows with the evaluation schedule. Completed voyages,
missions, merge entries, events, and inactive docks expire on every database provider (`dataRetentionDays`).
Expiry never removes an active or recent mission, or anything a remaining record points at: a mission stays while a
remaining mission names it as parent, rescue original or dependency, while it holds a captain slot or session, has an
open wait interval or an unfinished merge entry, or is referenced by a deployment, an incident, or a black box entry or
success that has not expired (so a failure with black box evidence stays until that evidence expires). A voyage stays
while any of its missions or such a record remains, and a dock while a mission, slot, or unexpired black box entry uses
it. The newest objective snapshot of each objective is always kept. On a busy install, check the size of the database
and of `~/.armada/logs` monthly.
Request history capture can be turned off entirely
with `requestHistoryEnabled: false`.

## Black box retention and storage

The black box keeps one entry per failed mission or voyage attempt: an index row in `blackbox_entries` plus a few
objects (`record.json`, the briefs, bounded evidence). The index rows are always in the Armada database; the object
bytes go to the configured storage target, `Database` by default. Black box data has its own retention and garbage
collector; `dataRetentionDays` and `retention.*` never touch it. The routes below that change or report on the whole
install need a global admin, except `GET /api/v1/blackbox/retention` (tenant admins see their own tenant) and the
per-entry routes (anyone who can see the entry). Every setting is in
[UPGRADING.md](UPGRADING.md#the-mission-and-voyage-black-box-migrations-103-to-106).

### Checking retention

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:7890/api/v1/blackbox/retention
```

```json
{"Policy":{"RetentionDays":180,"ResolvedRetentionDays":30,"KeepLatestPerMission":true,"MaxEntriesPerVessel":1000,"MaxTotalBytes":1073741824,"DeleteWithMission":false,"DeleteWithVessel":true,"GcIntervalMinutes":60,"GcBatchSize":200,"OrphanGraceHours":24},"TotalEntries":3,"TotalBytes":28653,"PinnedEntries":0,"DeletingEntries":0,"ExpiredEntries":0,"NextRunUtc":"2026-10-29T22:10:34.416490Z"}
```

After the first garbage collection run the response also carries `LastRun`, that run's report. MCP: `get_blackbox_retention`.

How an entry's expiry is set: `retentionDays` after capture (or the vessel's `BlackBoxRetentionDays` when set; 0 keeps
forever), or `resolvedRetentionDays` after it was resolved when that is sooner. Pinned entries never expire. Expiry is
recomputed when an entry is resolved, pinned or unpinned, when the retention settings change, and for one vessel's
entries when its `BlackBoxRetentionDays` changes. With `keepLatestPerMission` (default), the current entry of a
mission or voyage that still exists is kept past its expiry.

### Garbage collection

The collector runs every `gcIntervalMinutes` (default 60) while `blackBox.enabled` is true. Each run, in order:
finishes deletes left in the Deleting state, deletes expired entries, enforces the quotas, deletes entries whose vessel
was deleted (`deleteWithVessel`, default true) or whose mission row is gone (`deleteWithMission`, default false), sweeps
orphaned objects from external stores, and marks entries whose objects have vanished from their store as
ObjectMissing. It then emits `blackbox.gc_completed` with the counts.

Run it on demand, dry run first. A dry run counts and samples what would go and deletes nothing:

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  http://127.0.0.1:7890/api/v1/blackbox/gc -d '{"DryRun": true}'
```

```json
{"DryRun":true,"StartedUtc":"2026-10-29T21:11:39.927512Z","FinishedUtc":"2026-10-29T21:11:39.933498Z","DurationMs":5,"Expired":0,"Evicted":0,"Cascaded":0,"RetriedDeletes":0,"OrphansRemoved":0,"ObjectsMissing":0,"BytesFreed":0,"Failures":0,"CandidateEntryIds":[],"Errors":[]}
```

`CandidateEntryIds` lists at most 100 ids. Send `{"DryRun": false}` (the default for this route) to run it for real.
MCP: `run_blackbox_gc {"dryRun": true}`.

**Quotas and what goes first.** When a vessel holds more than `maxEntriesPerVessel` (default 1000) entries, its oldest
unpinned entries that are not the current entry of a mission are evicted down to the limit. Then, while the stored
bytes of all entries exceed `maxTotalBytes` (default 1 GB), the oldest unpinned resolved entries go first, then the
oldest unpinned entries of any resolution; with `keepLatestPerMission`, the current entry of a live mission or voyage
stays. Pinned entries are never evicted. Deleting a tenant deletes all of its entries, pinned ones included.

### Purging by filter

`POST /api/v1/blackbox/purge` deletes every entry that matches the list filters (`VesselId`, `MissionId`, `Phase`,
`Step`, `Triage`, `Resolution`, `CreatedBefore` and the rest of the `GET /api/v1/blackbox` filters), oldest first, up to
`MaxEntries` (1 to 100000, default 10000). `DryRun` defaults to true, and pinned entries are skipped unless
`IncludePinned` is true.

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  http://127.0.0.1:7890/api/v1/blackbox/purge \
  -d '{"VesselId": "vsl_mvu1ffz5_4Vb0gY5fhKv", "CreatedBefore": "2026-09-01T00:00:00Z"}'
```

```json
{"DryRun":true,"Matched":0,"Deleted":0,"Pending":0,"SkippedPinned":0,"BytesFreed":0,"SampleEntryIds":[]}
```

Read `Matched` and `SampleEntryIds` (at most 100), then repeat with `"DryRun": false`. `Pending` counts entries whose
store delete failed; they stay Deleting and the collector finishes them. MCP: `purge_blackbox`. To delete specific
entries, use `DELETE /api/v1/blackbox/{id}` or `POST /api/v1/blackbox/delete {"Ids": [...]}` (at most 1000 ids; tenant
admins), or MCP `delete_blackbox_entries`.

### Pinning

Pin an entry you want to keep (an incident you are still investigating, a regression fixture you have not exported):
`POST /api/v1/blackbox/{id}/pin`, MCP `pin_blackbox {"entryId": "bbx_mvu1ftcv_zcdofOBmjhY"}`. A pinned entry has no
expiry and is skipped by quotas, cascades and purges (unless `IncludePinned`). `POST /api/v1/blackbox/{id}/unpin` (or
`pin_blackbox` with `"pinned": false`) recomputes its expiry from the policy.

### Storage status and health

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:7890/api/v1/blackbox/storage
```

```json
{"Target":"Database","Health":{"Target":"Database","Healthy":true,"Message":"Database store reachable.","LatencyMs":0,"CheckedUtc":"2026-10-29T21:11:39.911573Z"},"FallbackToDatabase":true,"Usage":[{"Target":"Database","Entries":3,"Bytes":28653}]}
```

`Usage` has one row per target that holds entries (entries written before a target change stay where they were
written). MCP: `get_blackbox_storage`. The doctor check "Black Box Storage" in `GET /api/v1/doctor` runs the same
health check: Pass when the configured target validates and answers, Fail with the misconfigured setting or the store's
error plus what fallback will do, Warn when `blackBox.enabled` is false. The host storage report also lists one
`BlackBox` location per target that holds entries.

Choosing a target: keep `Database` unless the database should not hold the bytes. `Disk` writes under
`{DataDirectory}/blackbox` (or `blackBox.storage.disk.directory`) on the Admiral host; `S3` (AWS or an S3-compatible
store such as MinIO), `AzureBlob`, `GoogleCloud`, `Cifs` and `Nfs` take their settings under `blackBox.storage`. Objects
are stored at `{keyPrefix}/{tenantId}/{vesselId or _}/{yyyy}/{MM}/{entryId}/{objectName}`. `PUT /api/v1/settings`
refuses invalid storage settings (400 naming the setting) before it changes anything, and the new target applies to new
entries only.

**Fallback.** When a write to an external store fails and `fallbackToDatabase` is true (the default), the entry is
written to the database instead and a `blackbox.storage_fallback` event (`entryId`, `from`, `to`, `error`) is emitted;
watch for it after changing targets or when the store has an outage. With fallback off, `record.json` still goes to the
database (so the capture is never lost), the evidence objects are marked missing, and the entry is ObjectMissing.

### Migrating to another storage target

Configure the new target in `blackBox.storage` first (the migration validates its settings and runs its health check
before it starts), then start a job:

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  http://127.0.0.1:7890/api/v1/blackbox/storage/migrate -d '{"To": "Disk", "DeleteSource": false, "BatchSize": 100}'
```

```json
{"Id":"bbm_mvu1gk3j_HlaYvqBefrk","State":"Pending","To":"Disk","DeleteSource":false,"BatchSize":100,"TotalEntries":3,"MigratedEntries":0,"FailedEntries":0,"BytesCopied":0,"CreatedUtc":"2026-10-29T21:11:39.967161Z","LastUpdateUtc":"2026-10-29T21:11:39.967774Z"}
```

Poll it until `State` is `Completed` or `Failed`:

```bash
curl -H "Authorization: Bearer <token>" http://127.0.0.1:7890/api/v1/blackbox/storage/migrations/bbm_mvu1gk3j_HlaYvqBefrk
```

```json
{"Id":"bbm_mvu1gk3j_HlaYvqBefrk","State":"Completed","To":"Disk","DeleteSource":false,"BatchSize":100,"TotalEntries":3,"MigratedEntries":3,"FailedEntries":0,"BytesCopied":28653,"LastEntryId":"bbx_mvu1ftew_95PyT7WmtrV","CreatedUtc":"2026-10-29T21:11:39.967161Z","StartedUtc":"2026-10-29T21:11:39.970439Z","FinishedUtc":"2026-10-29T21:11:39.982809Z","LastUpdateUtc":"2026-10-29T21:11:39.982810Z"}
```

- `To` is required; `From` (optional) limits the job to entries on one target. `BatchSize` defaults to 50 and is
  clamped to 1 to 1000. `DeleteSource` **defaults to true**: send `false` to keep the source copies until you have
  checked the new target.
- Per entry, every object is read and checked against its SHA-256, written to the target, read back and checked again;
  only then is the entry switched to the new target and (with `DeleteSource`) the source copy deleted. A corrupt or
  unreadable object fails only its entry, which stays where it was and readable; the job ends `Failed` when any entry
  failed (`FailedEntries`, `LastError`), so fix the cause and start the same migration again.
- The job saves its cursor after every entry and resumes on the next Admiral start. Running it again skips entries
  already moved. Only one migration runs at a time; starting the same one again returns the running job.
- Migrating does not change `blackBox.storage.target`. Set it to the new target so new entries go there too.

### Backups

The SQLite backup (`GET /api/v1/backup`, MCP `backup`) contains the Database-target entries inside `armada.db`. Entries
on an external target are not copied: their index rows are in the backup, and `manifest.json` gains a `blackBox`
section (`databaseEntries`, `databaseBytes`, `externalEntries`, `externalTargets`, and `externalEntryRefs` with entry
id, target, storage prefix, object count and bytes for at most 10000 entries, plus `externalEntryRefsTruncated`). Back
up the external store with its own tools. A restore reports the same counts (and up to 100 external entry ids) in its
`BlackBox` section and says in its message when restored entries point at objects outside the database. On
PostgreSQL, your database dump holds the Database-target entries.

### Metrics

With telemetry on, the Admiral exports (Prometheus names, see [TELEMETRY.md](TELEMETRY.md)):

| Metric | Meaning |
|---|---|
| `armada_blackbox_entries_total{phase,step,kind,triage}` | Entries captured |
| `armada_blackbox_capture_failures_total` | Captures that failed |
| `armada_blackbox_bytes{target}` | Stored bytes per target, refreshed after each garbage collection run and each storage status read |
| `armada_blackbox_gc_deleted_total{reason}` | Entries and orphaned objects deleted, by reason (`expired`, `evicted`, `cascaded`, `retried`, `orphan`) |

A rise in `armada_blackbox_capture_failures_total` means failures are going unrecorded inline; the sweeper captures
them later at lower fidelity.

### Troubleshooting the black box

**503 `BlackBoxStoreUnavailable`.** The entry's store could not be reached (or the black box is not running on this
server). Read `GET /api/v1/blackbox/storage` and the "Black Box Storage" doctor check for the store's error; fix the
endpoint, credentials or mount. Capture keeps working meanwhile when `fallbackToDatabase` is on.

**410 `BlackBoxObjectMissing`.** The object's row exists but its bytes are gone from the store (deleted outside Armada,
or a bucket or directory was replaced). The collector checks a rotating batch of `gcBatchSize` entries per run and marks such an
entry ObjectMissing; the index row (phase, step, reason excerpt, summary, triage) still describes the failure. Restore the store from its backup to get the bytes back. A 409
`BlackBoxObjectCorrupt` means the bytes are there but fail their SHA-256 check.

**An entry stays Deleting.** A delete removes the external bytes before the rows; when the store refuses, the entry
stays Deleting (hidden from lists, 409 `BlackBoxDeleting` on reads) and `GET /api/v1/blackbox/retention` counts it in
`DeletingEntries`. Fix the store, then let the next run finish it or run `POST /api/v1/blackbox/gc {"DryRun": false}`
(a dry run does not retry deletes).

**An entry stays EnrichmentFailed.** Enrichment is retried by the sweeper with exponential backoff, up to
`blackBox.sweeper.maxEnrichmentAttempts` (default 5). The panel and `GET /api/v1/blackbox/{id}` show `LastError`. A
tenant admin can run it again with `POST /api/v1/blackbox/{id}/reanalyze` (MCP `reanalyze_blackbox`), and a backfill
re-queues every entry whose enrichment did not finish. A failing enricher (an unreachable Harbor, a git command that
fails) does not cause this state; it leaves a note in the record's `truncation.notes` instead.

**An entry says it was captured by the sweeper or the backfill.** `CaptureMode` `Sweeper` means the failure site did
not capture inline (the capture failed or timed out, or the path was not wired) and the sweeper found the failed
mission later; `Backfill` means it came from `POST /api/v1/blackbox/backfill`. Both are built from the stored mission,
dock and event rows, so the exception, the command output and the checkout state at the moment of failure are usually
missing and the analysis has lower confidence. Git facts that still exist (the worktree, the branch, the target) are
read during enrichment.

## Telemetry

Armada sends nothing to its authors. Telemetry here means exporting your own install's metrics, logs and traces to
backends you run. It is off by default on a single box (`telemetry.enabled: false`) and on in the Docker configs,
which send everything to the bundled `otel-collector` service (`telemetry.otlpEndpoint`). The collector hands metrics to
Prometheus, logs to Loki and traces to Tempo.

Without a collector, the Admiral exposes Prometheus metrics at `http://<host>:9464/metrics`
(`telemetry.prometheusEnabled`, off in the Docker configs), and can push logs straight to Loki (`telemetry.lokiEndpoint`). The Docker stack provisions Grafana with its
dashboards, and Prometheus with the rules of [ALERTS.md](ALERTS.md). Metric names, settings, and the stack layout are documented in
[TELEMETRY.md](TELEMETRY.md).

## Logs

Everything the Admiral writes lives under the log directory, `~/.armada/logs` by default (`logDirectory`;
`/app/data/logs` in Docker, which maps to `docker/armada/logs` on the host).

| Path under the log directory | Contents |
|------------------------------|----------|
| `admiral.log` | The Admiral's own log; rotated by size |
| `captains/` | Per-captain process output, rotated per `maxLogFileSizeBytes` and `maxLogFileCount` |
| `missions/<missionId>.log` | Output for one mission |
| `final-messages/` | The final message each captain reported |
| `diffs/` | Diffs captured at landing |
| `instructions/` | Snapshots of the instruction files a mission was launched with |
| `docks/` | Dock start metadata |
| `playbooks/` | Per-run material for playbooks (2.0.0 no longer writes `planning-sessions/` or `objective-refinement-sessions/`; an upgraded data directory may still hold them, and they can be deleted) |

The Admiral also sends its log stream to the syslog targets in `syslogServers` (by default `127.0.0.1:514`) and, with
telemetry on, to Loki. In Docker, `docker compose logs armada-server` shows the console output. Armada.Proxy logs to
its own `logDirectory` (`docker/proxy/logs` in Docker).

## Reading captain papercuts

Captains report friction they meet on an `[ARMADA:PAPERCUT]` line: a stale
document, a dead link, a brief that contradicts itself, a missing sibling
repository, a test that fails under load. Armada stores each report as a
`papercut` event with the reporting mission, captain, vessel, and voyage, and
the `papercut_summary` MCP tool reads them back collapsed into groups of
the same vessel, category, and problem.

Read them on a schedule. A report that nobody reads is worse than no report:
the captain paid to write it and the next captain still pays the same cost.

1. Run `papercut_summary` after a voyage closes, and again in the weekly
   sweep with `sinceHours: 168`.
2. Read the count and the distinct-captain count first. One captain reporting
   a problem is an anecdote. Several captains reporting it is a defect with
   evidence.
3. Route the group by category:

   | Category | Owner |
   | --- | --- |
   | `MissingDoc`, `BrokenLink`, `RepoFriction`, `TestFlake`, `Other` | Backlog item on that vessel |
   | `EnvSetup` | Dock or workflow-profile fix, then a Check to prove it |
   | `BriefContradiction`, `PlatformBug` | Armada objective, direct-edit only |
   | `ToolFailure` | Read the mission log before you accept it; a captain calling a tool it never received is a `BriefContradiction` |

4. Quote the group in the record you create: the count, the distinct-captain
   count, the sample title, and the sample mission IDs. Those missions are the
   evidence.
5. Keep the promotion manual. A high count is not authority to dispatch.

Two signals need a different response than a repository fix:

- **A `BriefContradiction` group is a captain-quality defect, not a vessel
  defect.** It means the brief asks for something the captain cannot do. Fix
  the instruction module, not the repository.
- **A category that one runtime reports and no other runtime reports** is
  usually about that runtime, not about the vessel. Compare the reports before
  you change vessel code.

Missions with the Plan or Judge duty do not file papercuts. A reviewer reports what it finds through
its verdict, and splitting review feedback across two surfaces means the
operator reads only one of them.

## When a mission fails: the black box

Start with the black box. When a mission or voyage fails, the Admiral writes an entry at the moment of failure (where:
phase, step, host and code site; how: exception, exit code, failing command or git error; why: rule findings with
confidence; a triage verdict saying whose fix it most likely is; and ranked recovery paths). Read it before you open
logs: it quotes the evidence and names the next step.

- **Dashboard:** the mission (or voyage) page has a Black box panel. **Copy Markdown** copies the FIX THIS brief, ready to paste
  into a coding agent; **Ask an Executive About This Failure** opens a conversation with a prompt about
  it; the panel also downloads the brief (.md) and every object (.zip), and resolves, pins and reanalyzes the entry.
- **REST:** `GET /api/v1/missions/{id}/blackbox` (the entry and its record) and
  `GET /api/v1/missions/{id}/blackbox/brief` (the FIX THIS brief as Markdown); the voyage routes are the same under
  `/api/v1/voyages/{id}`. There is one brief, written for a coding agent asked to FIX THIS; `redactHosts=true` strips
  absolute paths, host and user names before you share it.
- **MCP:** `get_blackbox {"missionId": "msn_mvu1fjp0_9Wd6Uuyp262"}` returns a summary of about 2 KB; add
  `"format": "brief"` for the brief or `"format": "json"` for the whole record, then `read_blackbox_section` and
  `read_blackbox_object` for detail.

```bash
curl -H "Authorization: Bearer <token>" \
  "http://127.0.0.1:7890/api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox/brief"
```

```markdown
# What went wrong: Retry landings deferred on a dirty checkout (mission msn_mvu1fjp0_9Wd6Uuyp262)

This is what Armada recorded when the mission failed, and what you can do next.

## Summary

Mission "Retry landings deferred on a dirty checkout" (msn_mvu1fjp0_9Wd6Uuyp262) failed during Execution at step
ProcessCrash (kind Crash). ... Triage: Transient (low confidence). Suggested next step: restart the mission
(bbx-exec-006.restart).

## What you can do

### 1. Restart the mission

Risk: Low. Expected: A fresh process runs the mission.
...
```

Capture writes the entry at once; enrichment (git state, conflicting missions, evidence) and analysis follow in the
background, so a brand-new entry can show "Analysis is still running" for a few seconds. The panel fills in when the
`blackbox.analyzed` event arrives. A 404 `BlackBoxNotFound` means no visible entry exists: the failure predates the
upgrade and has not been swept yet (see the backfill in [UPGRADING.md](UPGRADING.md#the-mission-and-voyage-black-box-migrations-103-to-106)),
the entry expired, or it belongs to another tenant.

**Recovering: dry run, then confirm.** Run only a recovery path recorded in the entry, never a free-form command. The
dry run returns the plan and a confirm token (single use, valid 10 minutes, bound to the entry, the path, you, and the
mission's state):

```bash
curl -X POST -H "Authorization: Bearer <token>" -H "Content-Type: application/json" \
  http://127.0.0.1:7890/api/v1/blackbox/bbx_mvu1ftcv_zcdofOBmjhY/recovery/bbx-exec-006.restart -d '{"DryRun": true}'
```

```json
{"EntryId":"bbx_mvu1ftcv_zcdofOBmjhY","PathId":"bbx-exec-006.restart","DryRun":true,"ConfirmToken":"bbc_db902eef4c9155c21cce09b96116f9e4","ConfirmTokenExpiresUtc":"2026-10-29T21:21:39.754998Z","Plan":[{"Order":1,"Description":"Restart msn_mvu1fjp0_9Wd6Uuyp262.","McpCommand":"restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}","RestCommand":"POST /api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/restart","CliCommand":"armada mission restart msn_mvu1fjp0_9Wd6Uuyp262","Action":{"Tool":"restart_mission","Arguments":{"missionId":"msn_mvu1fjp0_9Wd6Uuyp262"}},"DataLossRisk":false}],"StepResults":[],"Succeeded":true,"Refused":false,"UnmetPreconditions":[],"Message":"Would run: restart_mission {\"missionId\": \"msn_mvu1fjp0_9Wd6Uuyp262\"}. Confirm with confirmToken before 2026-10-29 21:21:39Z."}
```

Read the plan, then run it with `{"DryRun": false, "ConfirmToken": "bbc_db902eef4c9155c21cce09b96116f9e4"}`. A path
with `DataLossRisk` (deleting a branch, forcing a dock reclaim) also needs `"AcknowledgeDataLoss": true`. Each step is
authorized as if you had called its tool yourself (403 when you may not). A missing, used or expired token, or a
mission or plan that changed since the dry run, is 409 `BlackBoxConfirmationRequired`: dry run again. Every dry run and
run is noted on the entry and emits `blackbox.recovery_run`. Configuration recommendations (for example a vessel's
landing mode) apply the same way through `POST /api/v1/blackbox/{id}/recommendations/{recommendationId}/apply`. MCP:
`run_blackbox_recovery` and `apply_blackbox_recommendation`, with the same dry run and token.

**Closing the loop.** Record the outcome so the next reader does not repeat the work:

- Note what you found: `POST /api/v1/blackbox/{id}/notes {"Body": "..."}` (MCP `annotate_blackbox`).
- Resolve: `POST /api/v1/blackbox/{id}/resolve {"Resolution": "Resolved", "Note": "Restarted after the test host fix", "Link": "<commit or PR>"}`
  (`Open`, `Resolved`, `Duplicate`, `WontFix`, `ArmadaFixed`; MCP `resolve_blackbox`). A resolved entry expires
  `blackBox.retention.resolvedRetentionDays` (default 30) after resolution.
- Pin an entry you need to keep past retention: `POST /api/v1/blackbox/{id}/pin` (MCP `pin_blackbox`).

Repeated failures of the same kind share a fingerprint: `POST /api/v1/blackbox/fingerprints/enumerate` (MCP
`list_blackbox_fingerprints`) lists failure modes by count, and `POST /api/v1/blackbox/hotspots/enumerate` (MCP
`list_blackbox_hotspots`) the directories that keep conflicting. Storage, retention and garbage collection are in
[Black box retention and storage](#black-box-retention-and-storage); the full guide is [BLACKBOX.md](BLACKBOX.md).

## Reliability settings added in 1.5.0

Armada 1.5.0 adds a handful of server settings that decide how hard it works to rescue a mission before giving up, and
how it picks captains when open and frontier models share a pipeline. Every one of them has a default that keeps a
mixed pipeline running without tuning, so the usual reason to touch them is a specific symptom: missions that tier up
too eagerly, a merge queue that fails on a busy branch, or a small-context model that gets a prompt it cannot hold.

All of them are in `settings.json`, in the runtime settings API (`GET` and `PUT /api/v1/settings`), and on the
dashboard at **Settings > Server**, section **Reliability and Routing**. They apply live. The four `Max...Recoveries`
settings, the two prompt-variant thresholds, `TimeoutScaleReferenceTokensPerSecond` and the detection rates refuse an
out-of-range value with `400`; the others are clamped into range.

| Setting | Default | Range | Effect |
|---|---|---|---|
| `UnclassifiedResumeLimit` | 1 | 0 to 3 | In-place resumes after an `Unclassified` exit (non-zero, no recognized provider error) before the mission tiers up. Cap: `MaxRecoveryAttempts` |
| `JudgeReworkRounds` | 2 | 1 to 5 | Automatic rework rounds after a rejected review of one Build slice, before Armada tries another captain for the Build stage and then stops |
| `MaxTierUps` | 2 | 0 to 5 | Hops one mission may take up its employee's ladder, or to a strictly higher tier without a ladder. 0 turns automatic tier-up off |
| `MaxModelTimeoutRecoveries` | 3 | 0 to 10 | Times a stage is started again after its agent went silent (a stall) before it tiers up or fails. Cap: `MaxRecoveryAttempts`. Out of range is refused with `400` |
| `MaxProcessExitRecoveries` | 3 | 0 to 10 | Times a stage is started again after its agent was interrupted, vanished or was signed out. An exit with an error code is not counted here. Out of range is refused with `400` |
| `MaxAdmiralRestartRecoveries` | 5 | 1 to 20 | Recoveries for Admiral restarts that interrupt a stage or its landing. A restart never spends another cause's allowance. Out of range is refused with `400` |
| `MaxHostLostRecoveries` | 3 | 0 to 10 | Times a stage waits for a Harbor that is away when its agent has to be started again. Cap: `MaxRecoveryAttempts`. Out of range is refused with `400` |
| `TierUpOnOpenEndpointBreaker` | false | | Tiers up at once on a transient failure when the captain's endpoint circuit breaker is open, instead of riding out the outage on resumes |
| `TimeoutScaleReferenceTokensPerSecond` | 30 | 0 to 1000 | Reference speed for scaling the timeouts of slow models; see [Per-model timeouts](#per-model-timeouts-and-endpoint-concurrency). 0 turns scaling off. Out of range is refused with `400` |
| `PromptVariantCompactMaxContextTokens` | 32768 | 0 to 2097152 | Served context at or below which a mission gets the Compact prompt when nothing else picks a variant. 0 turns the automatic choice off. Out of range is refused with `400` |
| `PromptVariantLeanMaxContextTokens` | 65536 | 0 to 2097152 | The same for the Lean prompt, checked after the Compact threshold. Out of range is refused with `400` |
| `MergeQueueRequeueLimit` | 3 | 0 to 10 | Times a push refused because the target branch moved is retried from a fresh fetch, and times a lost landing handoff is enqueued again. 0 fails at once, as 1.4.0 did |
| `MergeQueueBatchSize` | 1 | 1 to 20 | Entries of one vessel and target branch merged, verified and pushed together. 1 is off; a failing batch is split in half until the bad entry is found |
| `MergeQueueLeaseSeconds` | 900 | 5 to 14400 | Lifetime of the merge queue's processing lease, renewed before every entry |
| `OutputRepairNormalizerCaptainId` | null | | Captain that runs the format-only repair turn. Null uses the captain that wrote the output |
| `RoutingData.RankByOutcomes` | false | | Ranks the captains of one tier by their model's recorded results for the employee. Until a model has `MinimumSamples` results, the 1.4.0 order applies. Off by default because it slows dispatch: in the 100-captain admission benchmark p50 went from 1.47 s to 1.90 s and p95 from 1.76 s to 3.07 s |
| `RoutingData.SuggestTiers` | false | | Raises a `TierSuggestion` alert in Needs You when outcome data suggests a different tier for a model profile. Never applied without an administrator |
| `RoutingData.MinimumSamples` | 20 | 5 to 1000 | Attempts a model needs for an employee before its results rank it or suggest a tier |
| `RoutingData.HalfLifeDays` | 14 | 1 to 365 | Days after which an attempt counts half as much as a new one |
| `Verification.MinDetectionRate.Economy`, `.Standard`, `.Premium` | unset | 0 to 1 | The share of seeded defects a reviewer must have found to meet the Judge strength rule for work of that tier. Unset refuses nothing. Only a person sets it. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#do-the-reviewers-catch-defects) |

`MaxRecoveryAttempts` (default 3, set in `settings.json` only) is the cap of three of these limits: a higher value of
`MaxModelTimeoutRecoveries`, `MaxHostLostRecoveries` or `UnclassifiedResumeLimit` does nothing, and `armada doctor`, run on the
Admiral's host, warns about it. [Which limit is which](RECOVERY.md#which-limit-is-which) lists every recovery limit with the
question it answers.

`RoutingData` is one object: a `PUT` that includes it replaces all four values, so send the whole object.

Three related knobs live on each model endpoint's inference options rather than on the server, because they depend on
the model server: `streamingMode` (`Automatic`, `On`, `Off`; `Automatic` streams OpenAI-compatible and Ollama
endpoints), `toolOutputWindowPercent` (default 12, 1 to 50: the share of a known context window one `read_file` or
process result may fill) and `repeatedToolCallLimit` (default 3, 2 to 20: identical consecutive tool calls before a
corrective note; twice the limit ends the run as degenerate output). Per-model recovery, timeouts, rendering and tier
are set on the model profile, described in [REST_API.md](REST_API.md#model-profiles).

## Freezes and guards

A freeze holds work until a person releases it, and guards place freezes by themselves when agents keep causing more work.
`armada freeze tenant --cancel --reason "..."` stops everything in the tenant now and holds the rest, also across a restart;
`armada unfreeze <freeze>` lets it go. The Stop All buttons of the clients do the same. What a freeze does to each kind of
work, and who may place and release one, is in [FREEZES.md](FREEZES.md). Every guard, its limit and how to change it is in
[GUARDS.md](GUARDS.md).

## Work breakdown

Plans say who does each slice, and the fit check keeps a slice too large for its employee from being dispatched.
`armada.plans.fit.total` counts plans by `result`, `armada.plans.slices` is the number of slices in a plan, and
`armada.envelopes.set.total` counts envelopes set. A plan that fails the check twice fails its Plan stage and puts a note
in the inbox of the executive that dispatched it. See [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

## Hiring

People and employees with `Hire` authority add employees from templates (`armada employee hire`, `hire_employee`). The
guards `guards.treeDepth` (5), `guards.span` (12), `guards.headcount` (50) and `guards.hireRate` (10 a day) bound what
employees hire: the first two refuse, the last two turn the hire into a hire request a person decides. The template
library, role files and hire requests are in [HIRING.md](HIRING.md).

## New repositories

`armada vessel scaffold` and the MCP tool `scaffold_vessel` create a repository and register it as a vessel. The Admiral
uses its `GitHubToken`, which then needs the right to create repositories under the accounts you use. To keep new
repositories on the Admiral instead, set `scaffolding.localRepositoryRoot` to a directory for bare repositories.
`scaffolding.templateDirectory` holds the templates, one directory each. A request that failed is in `vessel_scaffolds` with
its error, and its working copy stays in `scaffolds/` under the data directory. See
[NEW_REPOSITORIES.md](NEW_REPOSITORIES.md).

## Publishing

Settings of the [release pipeline](PUBLISHING.md#the-release-pipeline):

| Setting | Default | What it does |
|---|---|---|
| `Publishing.SettleMinutes` | `15` | How long after the start of a push a registry may still show it. Nothing is pushed again before that |
| `Publishing.ConfirmMinutes` | `60` | How long Armada waits for a registry to serve a pushed version before it asks a person |
| `Publishing.ProbeBackoffSeconds` | `10` | The first pause between two questions to a registry |
| `Publishing.MaxPublishAttempts` | `3` | Publish stages for one registry before a person has to look |
| `Publishing.CommandMinutes` | `60` | The most a build, test or publish command may run |
| `Publishing.RequestSeconds` | `60` | The most one request to a registry may take |
| `Publishing.LoopbackOnly` | `false` | Talk to registries on this machine only. For tests |

The alerts for keys are in [ALERTS.md](ALERTS.md), and the Armada Publishing dashboard is in [TELEMETRY.md](TELEMETRY.md).

## Outward posts

An employee with the `PostOutward` authority writes on GitHub ([PUBLISHING.md](PUBLISHING.md#outward-posts)). Two settings apply to all of them:

| Setting | Default | What it does |
|---|---|---|
| `Outward.MaxPostsPerHour` | `20` | The most posts an hour to one channel, from everyone together |
| `Outward.Footer` | `true` | End an employee's post with a line that says an AI agent wrote it |

## Employee memory and session continuity

| Setting | Default | Meaning |
|---|---|---|
| `memory.pinnedNotesPerEmployee` | 10 (1 to 50) | Pinned notes an employee may own |
| `memory.pinnedBytesPerEmployee` | 4096 (256 to 32768) | Bytes of pinned notes an employee may own, and the size of the pinned notes section of a `Current` prompt (half for `Lean`, a quarter for `Compact`) |
| `memory.lessonsAtLineageClose` | true | Closing a lineage writes lessons into the notes of the employees whose missions in it taught something |
| `memory.lessonMaxBytes` | 1024 (128 to 8192) | Longest lesson |
| `executives.resumeSessions` | false | Conversation turns of a Claude Code captain on the Admiral's host continue the session of the last turn and send only what is new |

Watch `armada_memory_injected_tokens` for what pinned notes add to prompts, and `armada_sessions_prompt_chars` by `outcome`
for what continued sessions save. Lessons are notes with `SourceKind` `Lesson`; `armada employee memory list <name> --key
lesson/...` shows them, and `remove` deletes one. See [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md).

## Notifications, inboxes and reports

Notification endpoints post signed JSON events to addresses a tenant admin chose (`armada notify`); each person's
delivery preferences decide which Needs You items push. Employees' inboxes, desks, reports and briefs are records the
Admiral keeps. See [NOTIFICATIONS.md](NOTIFICATIONS.md) and [REPORTS_AND_BRIEFS.md](REPORTS_AND_BRIEFS.md).

| Setting | Default | Meaning |
|---|---|---|
| `notificationEndpoints.missionOverdueMinutes` | 120 (5 to 10,080) | When a running mission counts as overdue (`mission.overdue`) |
| `notificationEndpoints.poolExhaustedMinutes` | 10 (1 to 1,440) | How long a mission waits with no free captain before `pool.exhausted` |
| `notificationEndpoints.maxAttempts` | 5 (1 to 10) | Attempts before a delivery fails |
| `notificationEndpoints.requestTimeoutSeconds` | 10 (1 to 60) | How long one attempt waits for an answer |

An endpoint's address passes the outbound address policy at every attempt, so a private address needs its network
allowed (`PUT /api/v1/outbound/allowed-networks`). Deliveries that were queued when the Admiral stopped are sent after it
starts. `POST /api/v1/notification-endpoints/{id}/deliveries/enumerate` shows each attempt's status and error.

## A2A, peers and remote employees

Other agents reach exposed employees over A2A, and Armada sends work to agents outside it. The settings are read from
`settings.json` at start.

| Settings | What they decide | Described in |
|---|---|---|
| `a2a.enabled`, `a2a.publicBaseUrl`, `a2a.bindings`, `a2a.maxMessageBytes`, `a2a.previousKeyDays` | Whether `/a2a` is served, the address Agent Cards name, and how long a rotated signing key still verifies | [A2A_API.md](A2A_API.md#settings) |
| `remoteEmployees.*` | How often cards are fetched again, how long an outside agent may take, and how often a stage is tried again | [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md#settings) |
| `guards.hopLimit` (8) | How many times work may be handed from agent to agent, across Admirals | [FREEZES.md](FREEZES.md) |
| `webhookRelay`, `webhooksPerMinute` (proxy) | Deliveries to triggers the proxy relays, and how many from one address | [PROXY_API.md](PROXY_API.md#relayed-webhooks) |
| `a2ARelay`, `a2ARequestsPerMinute`, `a2AOpenRequestsPerCaller`, `a2ATimeoutSeconds` (proxy) | What the proxy relays for outside callers | [PROXY_API.md](PROXY_API.md) |

`armada doctor` checks in "A2A Address" that `a2a.publicBaseUrl` is the address the tunnel gives this Admiral and that the
Admiral answers there. Publishing an Admiral without a public address is in
[TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md#publishing-employees-through-the-proxy), and letting another system in is in
[PEERS.md](PEERS.md).

## Stage time

Armada 1.7.0 lets you say how long a stage may take and what happens when it runs over. Two limits apply to each
stage attempt:

- **First-response timeout** (`FirstResponseTimeoutMs`, 1000 to 1800000 ms): how long an attempt may run before it
  produces its first output. Missing it ends the run, and the captain is resumed within `MaxRecoveryAttempts`. It
  does not spend `MaxModelTimeoutRecoveries`, which counts stalls. After `FirstResponseTimeoutsPerOverrun` misses
  (default 2) on the same captain, the stage overruns.
- **Stage budget** (`StageBudgetMinutes`, 1 to 1440): total minutes the stage may spend in `Assigned`, `InProgress`,
  `Testing` or `Verifying`, summed across relaunches. Time spent waiting (Pending, in review, held for a person) does
  not count.

The effective value of each setting comes from the first level that sets it: the pipeline stage (copied onto the
mission when it is created), the stage's employee, the captain, the model endpoint (first-response timeout only, from
its inference options), then the server. Unset everywhere means no limit, exactly as in 1.6.0. Every event names the
level each value came from.

The reason of a stage stopped for time names what it waited for: the innermost commands of the captain's process tree with
their running time, for example `still running: node --test lib/app.test.js (for 14:02)`, or, for a captain on a Harbor or on
Windows, the last activity its runtime reported. The server's maximum mission runtime names it too.

When a stage overruns, `OverrunAction` decides what happens (server default `RerouteThenTierUp`):

| Action | Effect |
|---|---|
| `RerouteThenTierUp` | Commit the dock's work, exclude the slow captain from this stage, and move the stage to another eligible captain, which resumes in the same dock (`mission.stage_rerouted`). A strict target or a pinned captain cannot be rerouted, so the stage moves up one tier instead (`mission.stage_tiered_up_for_time`). When neither is possible the stage is held `Blocked` with `FailureKind` `MaxRuntimeExceeded` and the reason, for a person to decide |
| `WarnOnly` | Record `mission.stage_over_budget` once per running segment and send a notification; the stage keeps running |
| `Fail` | Stop the attempt and fail the stage with `MaxRuntimeExceeded` |

Server settings (`settings.json`, `PUT /api/v1/settings`, dashboard **Settings > Server**, section **Reliability and Routing**):

| Setting | Default | Range | Effect |
|---|---|---|---|
| `FirstResponseTimeoutMs` | null | 1000 to 1800000 | Server-wide first-response timeout; `0` in a settings update clears it |
| `StageBudgetMinutes` | null | 1 to 1440 | Server-wide stage budget; `0` clears it |
| `StageOverrunAction` | `RerouteThenTierUp` | | Server default overrun action |
| `DispatchRouting` | `RerouteAndWarn` | | What a dispatch does with work that belongs to another duty: `RerouteAndWarn`, `WarnOnly` or `Off`. See [DUTIES.md](DUTIES.md#dispatch-routing) |
| `FirstResponseTimeoutsPerOverrun` | 2 | 1 to 10 | First-response timeouts on one captain before the stage overruns |
| `FirstResponseObservationWindow` | 50 | 5 to 1000 | Recent attempts read for the observed first response |
| `StageDurationObservationWindow` | 50 | 5 to 1000 | Completed stages per captain and employee read for the observed stage speed (routing tie-break, `Fastest`, the *slow* chip; see CAPTAIN_ROUTING.md, Speed) |

Set the per-level values on the pipeline stage editor, the employee and the captain (dashboard, TUI, MCP, REST), or
with `armada pipeline stage-time`, `armada employee stage-time` and `armada captain add|update
--first-response-timeout --stage-budget --overrun-action` (`inherit` clears one). To choose a timeout, read the
observed first response of a captain or endpoint (`GET /api/v1/captains/{id}/first-response`,
`GET /api/v1/model-endpoints/{id}/first-response`; the captain form shows p50 and p95 beside the field). A timeout a
little above the observed p95 catches stuck starts without cutting off slow ones. Armada never changes a timeout on its
own.

## Sizing the plan

Before a Plan stage starts, Armada measures the request in its dock, with no model call: the paths, dotted
modules and defined symbols it names that resolve to tracked files, their line counts, the paths it names that do not
exist yet, the repository's size, and the median diff of recent completed Build missions on the vessel. Three git
commands on the dock's host (the Admiral or a Harbor), under 2 seconds on a 10,000-file repository. The result is a size
class and a slice cap:

| Size class | When | Default cap |
|---|---|---|
| Small | At most 2 named files and 300 lines, or nothing named that resolves (unless at least 3 recent missions changed a median of more than 200 lines) | 1 |
| Medium | Between Small and Large | 2 |
| Large | 8 or more named files, or 1500 or more lines | 4 |

The planner's instructions carry a *Sizing* block with the numbers, the named files and the cap; the integration
slice counts toward it. A plan over the cap goes back once through output repair with the reason. A second over-cap
plan (or one that cannot be sent back, for example on a review-gated stage) is accepted, and `voyage.plan_over_cap`
records it with the slice count, the cap and where it came from: refusing work over a size guess would be worse than a
slow voyage. The probe runs once per Plan mission, so a relaunch or a repair plans against the same numbers. When
it cannot run (the dock is not a git checkout), the plan has no cap, as in 1.6.0.

| Setting | Default | Range | Effect |
|---|---|---|---|
| `ArchitectSliceCapSmall` | 1 | 1 to 50 | Cap for a Small request |
| `ArchitectSliceCapMedium` | 2 | 1 to 50 | Cap for a Medium request |
| `ArchitectSliceCapLarge` | 4 | 1 to 50 | Cap for a Large request |

A pipeline's `MaxArchitectSlices` overrides the probe: 1 to 50 caps every Plan stage it runs, and 0 allows any number
(the 1.6.0 behavior). Set it on the pipeline form (dashboard, TUI), with `armada pipeline slice-cap <pipeline> <cap>`
(`probe` clears it, `unlimited` is 0), or through REST, MCP and WebSocket. A voyage copies the pipeline's value when it
is created.

### Parallel slices

Disjoint slices of one plan run at the same time, each in its own dock (see PIPELINES.md, Parallel slices). How many
run at once:

| Setting | Default | Range | Meaning |
|---------|---------|-------|---------|
| `MaxParallelSlices` | 2 | 0 to 20 | Most slices of one plan that run at once when the pipeline sets none; 0 is no slice limit, 1 runs them one at a time |

A pipeline's `MaxParallelSlices` overrides it. Set it on the pipeline form (dashboard, TUI), with
`armada pipeline parallel-slices <pipeline> <limit>` (`server` clears it, `unlimited` is 0), or through REST, MCP and
WebSocket; the server setting through `PUT /api/v1/settings`. A slice that waits shows `SliceParallelLimit` or
`SliceOverlap`. A slice whose branch conflicts in the merge queue is sent back for a rework round
(`mission.landing_conflict_rework`) instead of failing; if conflicts are frequent, give the plan's slices narrower
`ownedPaths` or lower the limit to 1.

## Stage artifacts instead of a packed prompt

A Build, Test or Judge stage whose captain can read files (every CLI runtime, and Mux or API endpoint captains
with tools enabled) does not get the prior stage pasted into its instructions. Armada writes it into the dock under
`.armada/` and names it:

| Path | What it holds |
|---|---|
| `.armada/handoff/<employee>-<mission>.md` | The prior stage's complete artifact: every finding, check, the full output and the full diff; and one per earlier stage (the plan, earlier verdicts) |
| `.armada/handoff/<employee>-<mission>.diff` | The prior stage's diff alone |
| `.armada/context/project-context.md`, `style-guide.md`, `model-context.md`, `repository-instructions.md` | The vessel's project context, style guide and model context, and the repository's own instructions file |
| `.armada/playbooks/` | Playbooks delivered into the worktree |

The instructions keep the verdict, required actions, unresolved findings and check results, and add the diff stat, the
changed files, the tests that matter (changed tests, then tests named after a changed file) and those paths. A captain
without file tools gets the packed prompt, as in 1.6.0; so does any section whose file could not be written. The server
setting `StageInstructionsByReference` (default `true`) turns it off.

The whole `.armada/` directory is in the dock's git exclude file and counts as scratch: it is never committed, never
counts as the stage's work, and never blocks a landing.

Every launch records the size of its instructions on the mission (`PromptChars`, `PromptTokens`) and in a
`mission.prompt_sized` event with the size of each section, which the black box carries, so a large prompt can be traced
to the section that made it large.

## Per-model timeouts and endpoint concurrency

The health check takes four timeouts from the captain's model profile when it has one. Each value comes from
the profile override if one is set. If not, it is scaled from the profile's measured speed, or it is the global setting.

| Value | Global setting (default) | Profile override range | Effect |
|---|---|---|---|
| Stall threshold | `StallThresholdMinutes` (10) | 1 to 240 | Minutes without output before the captain is stalled and recovered |
| Tool-wait hard limit | `ToolWaitHardLimitMinutes` (60) | 1 to 1440 | Minutes a quiet runtime tool may run before the stall check applies anyway |
| Maximum runtime | `MaxMissionRuntimeMinutes` (240; 0 is no cap) | 1 to 2880 | Minutes before a mission is failed as a runaway; a profile cannot turn on a cap that is 0 |
| First-output time | the stall threshold | 1 to 240 | Replaces the stall threshold until the mission's first output |

`TimeoutScaleReferenceTokensPerSecond` sets the reference rate for scaling. The default is 30, the range is 0 to 1000,
and 0 turns scaling off. A profile measured slower than the reference gets each unset value multiplied by the reference
divided by its rate, at most four times. A slow first output measured by the Speed probe raises the first-output time
to four times that measurement. No value goes above four times its global setting. Profile reads return
`effectiveTimeouts` with each value and its source. After an in-place stall recovery relaunch, the stall threshold
applies from the relaunch on, not the first-output time.

An endpoint's `InferenceOptions.MaxConcurrentMissions` is counted per concurrency key. The key is the scope,
the normalized URL and the model. The URL is normalized: scheme and host are lower case, the default port and trailing
slashes are dropped, a trailing `/v1` is dropped, and every loopback name is read as `localhost`. A loopback URL is
scoped to the host that calls it, which is the Harbor of the mission's dock or the Admiral. Any other URL is shared
from every host. Admission checks the cap against the Admiral's host while choosing a captain, then checks it again
against the placed Harbor before the claim. Endpoint circuit breakers use the Admiral-host key.

## Runtime logins

A runtime login is one vendor account for one harness on one host: three Claude Code subscriptions on a laptop are
three logins, and each captain bound to one runs as that account. [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md) explains how
to set them up. The settings below decide where login directories live, how often Armada checks each login, when it
renews an idle Claude sign-in, and how a bound captain is launched. Most installs never change them; the two worth
knowing are `UsageRefreshMinutes`, which sets how fresh the numbers behind "lowest usage" are, and `IdentityDisplay`,
for a screen-shared Admiral where account emails should not be read off the dashboard.

They live under `RuntimeLogins` in `settings.json` and in the runtime settings API (`GET` and `PUT /api/v1/settings`).
A `PUT` that includes `RuntimeLogins` changes only the members it sends, and `Launch` likewise member by member; omitted
members keep their current values. A sent list (`AntigravityKnownGoodVersions`, `Launch.InheritedCredentialVariables`)
or `Launch.ApiKeyVariables` map replaces the current one. `ApiKeyVariables` keys are runtime names (`ClaudeCode`,
`Codex`, ...); GET returns them exactly so, and PUT accepts them in any letter case, so a GET then PUT round trip loses
nothing. Out-of-range numbers are clamped; an `AntigravityMinimumVersion` that is not a numeric version is rejected. Changes
apply to the Admiral host at once. A Harbor reads its own copy at startup, because its logins and directories are its
own.

| Setting | Default | Range | Effect |
|---|---|---|---|
| `ManagedRoot` | `~/.armada/logins` | | Directory under which Armada assigns new login directories (`<ManagedRoot>/<login id>`) and looks for untracked ones during discovery. The default resolves under each host's data directory: `<data directory>/logins` on the Admiral (so `ARMADA_DATA_DIR` moves it), and on a Harbor `<ARMADA_HARBOR_HOME>/logins` when that is set, else `~/.armada/logins`. Any other value is used as written, with `~`, `$HOME` and `%USERPROFILE%` expanded on the login's host, so on Windows the default is `%USERPROFILE%\.armada\logins`. A directory is created owner-only only when its sign-in command runs or a sign-in terminal opens, never when a login is added or its commands are shown. Blank restores the default |
| `VerificationEnabled` | true | | Whether the Admiral re-verifies active logins on its own every `VerifyIntervalMinutes` (and a Harbor rescans its Logins tab in the background). `false` stops only the schedule: Verify on any surface still probes on demand and launches are unchanged. Turn it off on a demo or test Admiral whose logins point at directories that do not exist, so their recorded state is kept |
| `RenewalEnabled` | true | | Whether a host renews an idle subscription sign-in within `RenewalLeadMinutes` of expiry during its usage refresh. `false` leaves every sign-in as the CLI wrote it; the CLI still renews it when a captain runs |
| `VerifyIntervalMinutes` | 60 | 5 to 1440 | Minutes between scheduled verifications of each active login. The first pass after an Admiral start verifies every login. A login that turns `SignedOut` or `Expired` quarantines its idle captains until it verifies again |
| `ProbeTimeoutSeconds` | 20 | 5 to 120 | Deadline for one verification probe (the harness's status command) on the login's host |
| `ExpiryWarningDays` | 7 | 1 to 90 | Days before a reported sign-in expiry at which the health check, `armada doctor` and the event log warn |
| `IdentityDisplay` | `Full` | `Full`, `Masked` | How every surface shows a login's account email. `Masked` shows `p***@example.com`. Telemetry and the black box never carry the email either way |
| `AdmiralOpensSignInTerminal` | `false` | `true`, `false` | Whether the Admiral may open a sign-in terminal on its own desktop for a login hosted on the Admiral (`POST /api/v1/runtime-logins/{id}/open-terminal`). Leave it off for an Admiral that runs as a service, in a container or on a remote server; even when on, the terminal opens only in a detected desktop session. Harbor logins follow the Harbor's `runtime-login-terminal` capability instead |
| `RenewalLeadMinutes` | 30 | 5 to 240 | Minutes before access-token expiry at which an idle Claude Code subscription sign-in is renewed on its host. Renewal never runs while a mission holds the login |
| `UsageRefreshMinutes` | 15 | 5 to 120 | Longest gap between usage refreshes of each active subscription login, whether or not it has missions, so per-login lowest usage always ranks on recent numbers. A shorter captain-level capture interval still applies |
| `AntigravityMinimumVersion` | `1.5.7` | numeric version | Oldest `agy` allowed for Antigravity Google-account logins. A launch below it is refused with a message naming the minimum |
| `AntigravityKnownGoodVersions` | `1.5.7`, `1.5.18` | up to 64 entries | `agy` versions verified with Armada. A version outside the list still launches; the list only suppresses the one-time "not yet verified with Armada" warning |
| `AntigravityProbeTimeoutSeconds` | 5 | 1 to 120 | Time limit for each `agy` capability probe (`agy --version` and the profile isolation check). The result is cached per executable and version; a timeout is not cached |
| `Launch.InheritedCredentialVariables` | the verified list | up to 256 names | Variables removed from a bound captain's inherited environment before its login's own are set, so a key or token in the Admiral's or Harbor's environment never reaches a login. The default covers the Anthropic, Claude Code, OpenAI, Codex, Gemini, Google, Cursor, Pi, Mux and Antigravity credential and selector variables. Host default captains are not stripped |
| `Launch.ApiKeyFileName` | `armada-api-key` | plain file name | Owner-only file inside an API-key login's directory that holds the key on the login's host |
| `Launch.MaxApiKeyFileBytes` | 65536 | 64 to 1048576 | Largest key file read at launch |
| `Launch.ApiKeyVariables` | see effect | one per harness | Variable that carries an API-key login's key: `ANTHROPIC_API_KEY` for Claude Code, `OPENAI_API_KEY` for Codex (which also gets an `auth.json` in API-key form), `GEMINI_API_KEY` for Gemini and Antigravity, `CURSOR_API_KEY` for Cursor. OpenCode, Pi and Mux have no default because each reads a different variable per model provider. A harness missing from the map cannot use an API-key login: creating one (or switching a login to `ApiKey`) is `400` with a message naming this setting |
| `Launch.GeminiForceFileStorage` | true | | Sets `GEMINI_FORCE_FILE_STORAGE=true` for Gemini logins, so a keychain-backed Gemini store falls back to a file inside the login directory instead of the one keychain item every login would share |

API-key logins have no plan windows, so lowest usage ranks them by the tokens their captains spent over the last
`UsageSelection.ApiKeyWindowHours` hours (default 5, 1 to 168; see [usage selection operations](usage-selection/OPERATIONS.md)).

## Troubleshooting

**The server will not start and the log says the address is in use.** Another process holds 7890 or 7891, often a
second Armada. Stop it, or move this one with `admiralPort` and `mcpPort`. Remember to export `ARMADA_BASE_URL` for
the scripts afterward.

**The scripts report the server never became healthy.** `scripts/common/healthcheck-server.sh` polls
`/api/v1/status/health` for about thirty seconds. Run `curl -fsS http://127.0.0.1:7890/api/v1/status/health`
yourself; if it fails, the reason is near the end of `admiral.log`. A schema migration on a large database can push
the first start past the probe window, so check the log before restarting.

**`/dashboard` says the dashboard is not built, or shows an old one.** The Admiral serves the React build from `dashboardPath` (on a
single box, `~/.armada/dashboard`). Re-run `scripts/common/deploy-dashboard.sh`, or point `dashboardPath` at
`src/Armada.Dashboard/dist`. Without a build, every `/dashboard` page answers `503` with the steps to build it.

**Missions sit in Pending forever in split mode.** With `requireHarborForLaunch: true`, a mission waits for a
connected Harbor owned by the same user that advertises the requested runtime. A Harbor's owner comes only from the
Harbor token it presents (the **Harbor token** field in the Harbor app): the user who created it. Create it as the mission's user, with
`armada token create --kind harbor --harbor <id>`. Check the Harbors page; a Harbor shows Disconnected once its
link closes or stays silent for more than 45 seconds (or three heartbeat intervals, when that is longer). Missions that were already running on a Harbor when it
disconnected are not moved to another Harbor. They are held for `harborDisconnectGraceMinutes` (default 60), since their
captains usually keep working, and spend no allowance. After that the stall watchdog (`stallThresholdMinutes`) relaunches
them on that Harbor once it is back; while it is still offline and the policy is on, each recovery attempt waits another
stall interval, and the mission fails with `StallRecoveryExhausted` when `maxRecoveryAttempts` run out. See
[HARBOR.md](HARBOR.md#unreachable-is-not-stalled).

**Final-stage sequencing.** The `waitForOtherMissions` barrier of a plan waits for sibling implementation pipelines, including their reviews and checks, rather than starting when Build missions merely produce a commit. It excludes its own downstream review and the Plan mission to avoid circular waits. Reworks retain the barrier, including existing reworks created before inheritance was persisted.

**Slices and rework.** Each Build slice of a plan has its own bounded rework budget. A slice starts a new budget even when it depends on an earlier slice that passed after tier-up; unchanged-work detection also stays within the current slice.

**Restarting a rejected review.** Prior structured rejection findings are included as historical context in the restarted review. The reviewer must independently recheck them against the current requirements and code and distinguish resolved, superseded and reproducible findings; the previous verdict is not automatically reused.

**A reviewer rejects the last rework.** Mission details and Needs You retain why automatic rework stopped: the bounded rework/tier-up limit, a missing Build dependency, or no eligible other captain for the Build stage. For an eligibility failure, check captain availability, ownership/scope, tier and employee priorities. Read the reviewer's affected-case report and dispatch a follow-up from the preserved work branch with an independent review; rejected work has not been approved for landing.

**An inference mission fails because of configuration.** Open the entry in Needs You or the mission details for the recorded provider error and remediation. Mission details link to the captain, its inference endpoints, and the vessel configuration. Authentication failures point to credentials; model-not-found failures point to the URL, model ID, and account access. Rejected requests (HTTP 400, 405, 415, or 422) require checking provider/model options and tool support, but may also indicate an SDK integration defect. Correct and validate the affected configuration before restarting. Endpoint health alone does not prove that its model supports the mission tool workflow.

**A reviewed provider upgrade passes tests but still fails in use.** Client-construction tests and a green build do not verify provider URLs, authentication, payloads, health probes, or configuration create/edit/save transitions. Exercise those paths through the actual client against local HTTP fixtures, and distinguish them from live-provider validation. The guidance of Build stages requests this evidence; a repeated review must check cumulative mission changes against the original requirements, rather than only the last correction. Required role contracts are delivered to the generated mission file even when a captain has no custom system instructions; older builds constructed the contract but omitted that section for default captains. These instructions improve coverage but do not prove that every case was tested.

**Images do not include a reviewed rework.** A mission that runs a publishing `build-all` script can overwrite image tags before its review runs, and a later source rework does not automatically republish those tags. Verify publication separately from source landing. Run the build/publish command through a Command fleet action against the reviewed default branch after landing; a source-review PASS alone does not establish which revision is deployed.

**Old recovery work reappears after cleanup.** A recovery incident can dispatch another rescue while its budget remains. Cancelling or deleting the original mission or its latest rescue now closes the recovery chain, with an operator-stop note rather than a claim that a fix landed. On older images, close the related recovery incident before stopping and deleting its missions; deleting only the voyage leaves standalone rescues outside that voyage.

**A captain launched from a Harbor cannot reach MCP.** The Harbor hands captains the URL in
`harbor.advertisedMcpBaseUrl`. From the Harbor host, `curl` that URL. In the split compose file it is
`http://127.0.0.1:7891/mcp`, which only works when the Harbor runs on the Docker host.

**A captain is stuck Working with no output.** The heartbeat watchdog marks captains stalled after
`stallThresholdMinutes` and attempts recovery up to `maxRecoveryAttempts` times. Read `captains/` and
`missions/<missionId>.log` for the last thing the agent printed; an expired agent login or a usage limit is the most
common cause, and the captain is quarantined for `captainQuarantineMinutes` after one.

**A captain shows `captain.unreachable` instead of `captain.stalled`.** Its process runs on a Harbor whose link is down
(a network or DNS outage between the Harbor and the Admiral, a sleeping laptop). The captain may still be working, so
it is not judged stalled: no recovery starts, no attempt is counted, and the mission stays `InProgress` for up to
`harborDisconnectGraceMinutes` (default 60; `0` turns the grace off). Fix the link (check that the Harbor can resolve
and reach the Admiral's address); when it reconnects the Admiral reconciles the captain (`captain.reconciled`): a
working captain resumes with its stall clock restarted at the reconnect, a stuck one gets its pending stop
(`captain.stop_redelivered`) and is recovered, and one that already exited goes through the normal exit path. Past the
grace, normal stall recovery applies. A stop the owning host cannot confirm is recorded once
(`captain.stop_unconfirmed`) and retried with a backoff of 1, 2, 4, 8 and then 15 minutes rather than on every health
check. See [HARBOR.md](HARBOR.md#unreachable-is-not-stalled).

**The Docker container exits with database permission errors.** The container user (UID 1654) must be able to
write `docker/armada/db` and `docker/armada/logs`. Fix the ownership on the host (`sudo chown -R 1654:1654
docker/armada/db docker/armada/logs`) rather than loosening permissions to world writable.

**Docker missions stay Pending and `admiral.log` shows `detected dubious ownership`.** The vessel's repository is a
path mounted from the host, so it is owned by another user than the container's, and git refuses it. Trust the path
as described in [DOCKER.md](DOCKER.md#vessels-from-repositories-mounted-into-the-container). Setting
`safe.directory` through `GIT_CONFIG_COUNT` / `GIT_CONFIG_KEY_0` or `git -c` does not work for this case.

**A captain says a shell command was refused, or a mission waits on approvals.** That is the CLI tool permission
policy. The first `Armada:` line of `missions/<missionId>.log`, and the CLI tools note in a conversation header,
say which policy the launch used, where it came from, and where to change it (`ApproveInArmada` runs as `Refuse` on
runtimes other than Claude Code, Mux 1.5.0 or later, and ApiEndpoint, on Harbors that do not advertise the
`cli-permission-prompt` capability for the runtime (update the Harbor, and its `mux`), and for Claude Code or Mux
without a scoped MCP token). Pending requests are listed at
Settings > Security > CLI Tool Permissions (`/server?tab=security&part=cli-permissions`) in the dashboard and in the TUI's Needs You; when nobody answers within
`permissions.promptParkSeconds` (default 600, 10 to 3600), the run is stopped, the mission shows `WaitingForApproval`, and
the answer starts it again. The server defaults are `permissions.turnDefaultPolicy`
(`ApproveInArmada`) and `permissions.missionDefaultPolicy` (`Bypass`), and `permissions.allowOwnerApproval` (default
false) lets owners decide their own requests; change them in `settings.json` or Settings > Security > CLI Tool Permissions (they
apply to the next launch). See [CAPTAINS.md](CAPTAINS.md#when-nobody-answers).

**The instance does not appear in the proxy.** Work through the failure modes in
[TUNNEL_OPERATIONS.md](TUNNEL_OPERATIONS.md#common-failure-modes): a wrong scheme in `tunnelUrl`, a password mismatch,
a TLS validation failure, or an unreachable proxy each show up differently in `admiral.log`.

**A restore "succeeded" but the dashboard still shows old data.** The server must be restarted after
`POST /api/v1/restore`. Until then it serves cached state.

**`npm` fails with `SELF_SIGNED_CERT_IN_CHAIN` during install or update.** A corporate TLS-inspecting proxy is in the
path. Pass `--insecure` to the script, as described in the README.

When none of these match, collect `admiral.log`, the relevant `missions/` and `captains/` files, the output of
`GET /api/v1/status`, and your settings file with secrets removed before filing an issue.

## Service and startup registration

The Admiral and Harbor register themselves with the operating system. The installers call the same flags (the WiX
and Inno installers on Windows, the `.pkg` on macOS, and the Deb/Rpm package scripts on Linux), so a manual install and
a packaged one end up with the same definition, and you can repair or remove either by hand. The scripts in
[RUN_ON_STARTUP.md](RUN_ON_STARTUP.md) predate these flags and still work; do not use both for the same install, or
two Admirals will race for the same ports. On macOS, `--install-service` warns when it finds the scripts' agent
(`com.armada.admiral`).

### Admiral: `--install-service`, `--uninstall-service`, `--run-service`

```bash
armada-server --install-service            # register, enable, and start
armada-server --install-service --dry-run  # print the definition and the commands, change nothing
armada-server --install-service --no-start # register and enable, start later
armada-server --uninstall-service          # stop and remove
```

`--run-service` is what the service manager passes when it starts the Admiral. It runs the same server as a plain
launch, without the banner and without console colors, and on Windows it runs under the service control manager.
You do not normally type it.

What `--install-service` creates depends on the platform and on whether you run it elevated:

| Platform | As a normal user | Elevated (root, or an administrator prompt) |
|----------|------------------|---------------------------------------------|
| Linux | `~/.config/systemd/user/armada.service` (`systemd --user`, `WantedBy=default.target`), then `systemctl --user enable` and start | `/etc/systemd/system/armada.service` (`WantedBy=multi-user.target`), then `systemctl enable` and start. Add `--service-user <account>` to set `User=`; without it the service runs as root |
| macOS | `~/Library/LaunchAgents/com.joelchristner.armada.server.plist`, bootstrapped into your GUI session | `/Library/LaunchAgents/com.joelchristner.armada.server.plist` for every user, bootstrapped into the session of the user at the console (this is what the `.pkg` does) |
| Windows | Refused with exit code 4: creating a service needs an elevated prompt | Windows Service `armada` ("Armada Admiral"), automatic start, restart on failure (5 s, 5 s, 60 s), then started |

Where the Admiral keeps its data follows the account it runs as, which matters more than it looks. A captain needs the
code, git credentials, and the agent CLI logins of a real user. A user-scope systemd unit or a LaunchAgent runs as
you, with `~/.armada` as usual. A Linux system unit without `--service-user` runs as root and uses `/root/.armada`.
The Windows service runs as LocalSystem by default; with no `ARMADA_DATA_DIR` set it keeps its data in
`%ProgramData%\Armada`, and captains launched from it do not see your logins. To run it as yourself, set the account
after installing with `sc.exe config armada obj= .\<you> password= <password>` and restart it; the data then lives in
that account's `.armada` directory.

Both flags are idempotent. Installing twice leaves one registration: an unchanged definition is left alone (and only
started if it is not running), a changed one is rewritten and the service restarted (systemd) or reloaded (launchd);
on Windows the existing service is reconfigured with `sc.exe config`. Uninstalling something that is not installed
prints "nothing to do" and succeeds. Every step is printed, and the exit code tells an installer what happened:

| Exit code | Meaning |
|-----------|---------|
| 0 | Done, nothing to do, or dry run |
| 1 | A file could not be written or a service-manager command failed (the error is printed) |
| 2 | Invalid arguments (two actions, a bad `--service-user`, or a Harbor flag passed to the Admiral) |
| 3 | No implementation for this operating system |
| 4 | Wrong privileges (a Windows service without elevation, or Harbor's login item as root) |

Check the result with `systemctl [--user] status armada.service`, `launchctl print gui/$(id -u)/com.joelchristner.armada.server`,
or `sc.exe query armada`. The service writes `admiral.log` in its data directory like any other launch.

The packages wire these flags in as follows. The WiX `.msi` runs `--install-service` as a deferred custom action
after the files are installed and fails the install when it returns non-zero; uninstall runs `--uninstall-service`.
The Deb and Rpm packages run `--install-service` from their after-install script (as root, so a system unit) and
`try-restart` the service on upgrade; removal runs `--uninstall-service`. Both scripts skip registration when systemd
is not running, for example inside a container, and never fail the package transaction. The `.pkg` postinstall runs
`--install-service` and `/usr/local/lib/armada-server/uninstall.sh` runs `--uninstall-service`.

### Harbor: `--install-startup`, `--uninstall-startup`

```bash
armada-harbor --install-startup            # start Harbor in the tray at every login
armada-harbor --install-startup --dry-run  # print the entry, change nothing
armada-harbor --uninstall-startup
```

Harbor's login item belongs to the user who runs Harbor, so the flags refuse to run as root on Linux and macOS. The
item starts Harbor with `--minimized`: it connects to the Admiral from the tray without opening its window. Nothing is
launched when you register; the item takes effect at the next login. Removing it does not stop a Harbor that is
already running.

| Platform | Login item |
|----------|------------|
| Windows | Value `Armada Harbor` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. The Inno installer runs `--install-startup` as the user who started Setup |
| macOS | `~/Library/LaunchAgents/com.joelchristner.armada.harbor.plist` with `RunAtLoad` and no `KeepAlive`, so quitting from the menu bar keeps it closed. It runs the binary inside the bundle with `--minimized`, so Harbor starts as a menu bar icon only (the bundle sets `LSUIElement`). The `.dmg` has no installer step; run `"/Applications/Armada Harbor.app/Contents/MacOS/Armada.Harbor" --install-startup` once after copying the app to Applications (the item records the path it was run from) |
| Linux | `~/.config/autostart/armada-harbor.desktop` (honors `XDG_CONFIG_HOME`). The Deb/Rpm package does not register it for you; run `armada-harbor --install-startup` as yourself |

The Windows paths of both programs (the service host, `sc.exe`, and `reg.exe`) are covered by tests of the exact
command lines they run, not by a run on Windows. Treat the first Windows install of a release as the real check.

## Employee prompts and stage handoffs

Built-in employee briefs live in `src/Armada.Core/Prompts/employee-briefs.json`. Each duty keeps its existing result or verdict protocol. A Plan stage plans the fewest useful missions with measurable acceptance criteria; a Build stage resolves the original requirements and prior findings; a Judge stage distinguishes blocking defects from optional improvements and rechecks every prior finding.

Startup upgrades exact, untouched legacy defaults and preserves customized templates. Reset a template to adopt the current default deliberately. Prompt-template API updates apply to newly generated instructions; running jobs keep their existing instructions. Changing an employee prompt does not change its captain priorities.

A stage handoff names the source mission, branch and commit. A captain that can read files gets the complete prior output and diff as files in its dock; any other captain gets a packed prompt that fits its context window and says what did not fit. See [Stage artifacts instead of a packed prompt](#stage-artifacts-instead-of-a-packed-prompt). Complete output and diffs stay on the prior mission; agents must retrieve omitted evidence before resolving findings. These bounds never truncate the mission's original acceptance criteria or stored artifacts.
