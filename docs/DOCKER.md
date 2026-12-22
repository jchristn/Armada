# Running Armada with Docker

This guide covers running the Armada server and dashboard using Docker containers.

---

## Prerequisites

- [Docker](https://docs.docker.com/get-docker/) installed and running
- [Docker Compose](https://docs.docker.com/compose/install/) (included with Docker Desktop)

---

## Quick Start

To come from 1.x, follow [Upgrading from 1.x to 2.0.0](#upgrading-from-1x-to-200) instead.

**1. Write the two passwords** into the file `docker/armada/.env`. Git ignores it, and compose reads it on every platform:

```ini
ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-strong-password'
ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-strong-password'
```

On Windows, save it as `.env`, not `.env.txt`. A variable of the same name in your shell takes precedence. Every `docker compose`
command of this stack needs both values, including `logs` and `down`.

**2. On a Linux host only,** let the container's user (UID 1654) write the database, the logs and the settings. Docker Desktop on
Windows and macOS does not need this:

```bash
sudo chown -R 1654:1654 docker/armada/db docker/armada/logs
sudo chgrp 1654 docker/armada/armada.json && sudo chmod 664 docker/armada/armada.json
```

**3. Start the stack** from the root of the repository. The script makes the [master key](#the-master-key) when there is none, pulls
the images and starts them:

```bash
docker/update.sh          # Linux, macOS
```

```bat
docker\update.bat
```

Or do the same by hand:

```bash
# Linux, macOS
cd docker/armada
mkdir -m 700 secrets && openssl rand -base64 32 > secrets/master.key   # once
docker compose up -d
```

```powershell
# Windows PowerShell
cd docker\armada
New-Item -ItemType Directory -Force secrets | Out-Null                 # this line and the next three: once
$key = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($key)
[IO.File]::WriteAllText("$PWD\secrets\master.key", [Convert]::ToBase64String($key))
docker compose up -d
```

Never make a second key for an installation that has one. Compose refuses to start without the key file and the two passwords.
`ARMADA_INITIAL_ADMIN_PASSWORD` (8 or more characters) becomes the password of `admin@armada` at the first start. Once that account
has a password, the Admiral ignores the variable.

The stack has seven containers:

| Service | Port | Description |
|---------|------|-------------|
| `armada-server` | 7890 | REST API, built-in dashboard, and WebSocket at /ws |
| `armada-server` | 7891 | MCP (agent communication) |
| `armada-dashboard` | 3000 (container port 8080) | Standalone React dashboard |
| `otel-collector` | private 4317/4318 | Receives OTLP; metrics exporter on private 9465 |
| `tempo` | loopback 3200 | Trace store |
| `prometheus` | loopback 9090 | Metrics store, scrapes the collector |
| `loki` | loopback 3100 | Log store |
| `grafana` | loopback 3001 | Dashboards (login `admin` / configured password) |

Open the dashboard at **http://localhost:3000** (the standalone container, which redirects to `/dashboard/`) or **http://localhost:7890/dashboard** (served by the Admiral). Both serve the same React build.

The stack also brings up a Collector / Prometheus / Tempo / Loki / Grafana observability stack (telemetry is enabled in the
container config). Open Grafana at **http://localhost:3001** and see [TELEMETRY.md](TELEMETRY.md) for
the full metric list and configuration reference.

### Credentials

Sign in as `admin@armada` with the password you set in `ARMADA_INITIAL_ADMIN_PASSWORD`. For scripts, create a token with
`armada token create` or under Settings > Access (it is shown once) and send it as a bearer token:

```bash
curl -H "Authorization: Bearer <token>" http://localhost:7890/api/v1/status
```

MCP clients on the host must also send a credential, because the MCP listener is not loopback-bound inside the
container: `claude mcp add --transport http armada http://localhost:7891/mcp --header "Authorization: Bearer <token>"`.

### Non-root containers

The images run as non-root users on pinned base images: the Admiral and proxy as UID 1654 (`app`), the dashboard as
UID 101 on port 8080 (nginx-unprivileged). On a Linux host the bind-mounted directories `db` and `logs` must be writable by UID
1654, as in step 2 of the [Quick Start](#quick-start).

The Admiral reads its settings from `/app/data/settings.json` (`ARMADA_DATA_DIR=/app/data`); compose mounts
`docker/armada/armada.json` there. The Admiral also writes that file: it adds the settings of a new version at each start, keeps what
you change in the dashboard, and moves secrets out of it into the [vault](VAULT.md). When it can only read the file it still runs,
but dashboard changes are not kept, a secret stays in the file in the clear, and the log warns about it.

---

## Architecture

```
+--------------------+         +--------------------+
|  Dashboard         |  :7890  |  Armada Server     |
|  (nginx, React)    |-------->|  REST + WS  :7890  |
|  port 3000         |         |  MCP        :7891  |
+--------------------+         +---------+----------+
                                         |
                                +--------+---------+
                                |  SQLite DB       |
                                |  /app/data/db    |
                                +------------------+
```

The dashboard container serves the React build under `/dashboard/` and proxies everything else (the REST API, the WebSocket at `/ws`, images, and translations) to the Admiral at `ARMADA_SERVER_URL` (default `http://armada-server:7890`), so the browser only talks to port 3000. The server container runs the .NET application with an embedded SQLite database; it also serves the same React build at `/dashboard` on port 7890.

The server image includes `git`, which the Admiral needs for every mission it runs itself (vessel clones, dock worktrees, landing), for example missions on an API-endpoint captain. It does not include agent CLIs such as Claude Code or Codex; run those through a Harbor (split mode) or on a host install.

---

## Docker Compose Configuration

`docker/armada/compose.yaml` defines the stack. The Admiral is the service `armada-server`, which mounts:

| Host | Container | Holds |
|---|---|---|
| `docker/armada/armada.json` | `/app/data/settings.json` | The settings |
| `docker/armada/db/` | `/app/data/db/` | The SQLite database |
| `docker/armada/logs/` | `/app/data/logs/` | The logs |
| `docker/armada/secrets/master.key`, or the file that `ARMADA_MASTER_KEY_FILE` names | `/app/data/master.key`, read-only | The master key |
| Volume `admiral-data` | `/app/data` | Everything else the Admiral keeps: the key's fingerprint, artifacts, scratch workspaces, the copies made before an upgrade, docks and repository clones |
| Volume `battery-packs` | `/app/data/battery-packs` | Battery packs |

The stack also defines the standalone dashboard, the telemetry collector, Tempo, Prometheus, Loki and Grafana, each with the
health check that the next one waits for.

### The master key

The Admiral encrypts stored secrets, and the copies of tokens that an admin can show again, with a master key
([VAULT.md](VAULT.md)). In this stack the key is a file of yours, which compose mounts. `docker/update.sh` and
`docker\update.bat` create it when it is missing. To keep the file elsewhere, set `ARMADA_MASTER_KEY_FILE` to its full path as an
environment variable. The update scripts do not see it when it is only in `.env`.

Keep a copy of it apart from the backups of `db/`: whoever has both can read every stored secret, and without the key none of
them opens. The Admiral notices when the file holds another key than before, and refuses to start until the right one is back.
The file must be readable by the container's user (UID 1654), and the closed folder around it keeps other accounts of the host
away. `armada secret rotate-key` cannot change a mounted key.

### An Admiral that nobody signs in to

A script or a CI job can get its first token without a person. Give the Admiral a code before it starts:

```bash
export ARMADA_ENROLLMENT_CODE="$(openssl rand -hex 24)"
docker compose up -d       # in docker/armada
curl -s -X POST http://localhost:7890/api/v1/credentials/enroll \
  -H 'Content-Type: application/json' -d "{\"Code\":\"$ARMADA_ENROLLMENT_CODE\",\"Name\":\"ci\"}"
```

The answer holds a personal token of `admin@armada` in `BearerToken`. The code works once, also when the container restarts with
the same value. On a machine with the CLI, `armada token enroll --redeem` does the same and keeps the token. Acts that only a
person may do, such as creating another token, still need a sign-in.

### Battery packs

Battery packs ship in the image at `/app/battery`. At every start the Admiral copies each pack that its own directory
(`ARMADA_BATTERY_DIR`, `/app/data/battery-packs`) does not have. It never overwrites a pack, and a bundled pack that you deleted
stays deleted. `evaluation.batteryDirectory` in the settings takes precedence over the variable.

### The proxy

The proxy has a stack of its own, `docker/proxy/compose.yaml`: one service on port 7893, with its settings in
`docker/proxy/proxysettings.json` and its state and logs in `docker/proxy/data` and `docker/proxy/logs`.

`ARMADA_PROXY_PASSWORD` is required: it is the shared proxy login and tunnel password, and the proxy refuses to start
with the built-in default. Give each Armada instance that tunnels in the same value: in its dashboard under **Settings** > **Server** >
**Remote Control**, or as `remoteControl.password` in its settings file. The Admiral keeps it in the vault, and moves it there from the
file at the next start.

### Server Configuration

Edit `docker/armada/armada.json` and restart the Admiral. The settings are described in [OPERATIONS.md](OPERATIONS.md). When
callers outside the host reach the Admiral at another address than `localhost`, set the address that Agent Cards name:

```json
{ "a2a": { "publicBaseUrl": "https://armada.example.com" } }
```

To use PostgreSQL instead of SQLite, change the `database` section:

```json
{
  "database": {
    "type": "Postgresql",
    "hostname": "db-host",
    "port": 5432,
    "username": "armada",
    "password": "secret",
    "databaseName": "armada"
  }
}
```

Valid `type` values: `Sqlite`, `Postgresql`. MySQL and SQL Server were removed in 1.7.0.

Stopping, restarting, rebuilding, and rolling back the server always require an admin.

### Vessels from repositories mounted into the container

A vessel's repository URL can be a path inside the container, for example a host checkout mounted at
`/repos/myproject`. The mounted files keep their host owner (your UID on Linux, `root` as seen through Docker
Desktop), which is not the container's user (UID 1654), and git refuses to read a repository owned by another user:
dock provisioning fails with `fatal: detected dubious ownership in repository` (exit 128) and the mission stays
Pending. Trust each mounted path in a git config file and point `GIT_CONFIG_GLOBAL` at it:

```ini
# docker/armada/gitconfig
[safe]
	directory = /repos/myproject
```

```yaml
services:
  armada-server:
    environment:
      - GIT_CONFIG_GLOBAL=/app/data/gitconfig
    volumes:
      - ./gitconfig:/app/data/gitconfig:ro
      - /home/me/code/myproject:/repos/myproject
```

Use the global or system scope. Command-scope settings (`git -c`, or `GIT_CONFIG_COUNT` / `GIT_CONFIG_KEY_n` /
`GIT_CONFIG_VALUE_n` in the container environment) do not work here: a local clone runs `git-upload-pack` in the
source repository, and git removes command-scope configuration from that process's environment. List each path
rather than `*`, which trusts every repository the Admiral can read. Repositories cloned over HTTPS or SSH are not
affected. `scripts/common/install-verify/verify-docker.sh` uses exactly this setup for its test repository.

---

## Split Mode (Admiral in Docker, captains on the host)

`docker/armada/compose.split.yaml` runs the Admiral and the observability stack without the standalone dashboard,
using `docker/armada/armada.split.json`. That file sets `deploymentMode: "Split"`, `requireHarborForLaunch: true`, and
`harbor.advertisedMcpBaseUrl: "http://127.0.0.1:7891/mcp"`, so missions wait for a Harbor that can serve their vessel
instead of running in the container; the Harbor creates each mission's dock in its own checkout of the repository (see
[HARBOR.md](HARBOR.md#dock-affinity-and-routing)). Split mode is experimental (see [COMPATIBILITY.md](COMPATIBILITY.md)).

Do steps 1 and 2 of the [Quick Start](#quick-start), with `armada.split.json` in place of `armada.json`. Then start it from the root
of the repository. The script makes the master key when there is none:

```bash
docker/update.sh armada/compose.split.yaml          # Linux, macOS
```

```bat
docker\update.bat armada\compose.split.yaml
```

It uses the same `db`, `logs`, key and volumes as `compose.yaml`, so run one of the two, not both. Then start Armada Harbor on the same host, set its `ServerLinkUrl` to `ws://127.0.0.1:7890/v1.0/harbor/connect`, and set its Harbor token (`AccessKey`) to
the token from `armada token create --kind harbor --harbor <its id>` (the app shows the id), or choose **Pair This Harbor...** in its **Settings > General**. The advertised MCP URL
uses `127.0.0.1`, which works only when the Harbor runs on the Docker host; change it in `armada.split.json` for a
Harbor on another machine. See [HARBOR.md](HARBOR.md).

---

## Optional: Weathertop rate cards

The Admiral can show the API-equivalent cost of token usage, priced from [Weathertop](https://weathertop.info) rate
cards ([USAGE_COST.md](USAGE_COST.md)). It is on by default (`weathertop.enabled: true` in `armada.json` and
`armada.split.json`) and uses the public `https://weathertop.info`, so running Weathertop locally is optional. Set
`weathertop.enabled` to `false` for an Admiral that must make no outbound request.

Both compose files define a `weathertop` service under the opt-in compose profile `weathertop`; a plain
`docker compose up -d` does not start it. To run it locally:

```bash
cd docker/armada
docker compose --profile weathertop up -d
```

Then set `weathertop.baseUrl` to `http://weathertop:8000` in `armada.json` (restart the Admiral), or do the same live in the dashboard (**Settings** > **Server** > **Usage Cost (Weathertop)**, then **Test connection**).
The image name (`jchristn77/weathertop:latest`) and its port (8000) are marked `TODO(confirm image)` in the compose
files until the published image is confirmed. The Admiral sends only GET requests for rate cards; usage is never sent.

---

## Stopping and Restarting

```bash
# Stop Armada containers (preserves data)
cd docker/armada
docker compose down

# Restart
docker compose up -d

# View logs
docker compose logs -f armada-server
docker compose logs -f armada-dashboard
```

To pick up a new version, `git pull` and run `docker/update.sh` (or `docker\update.bat`). It pulls the images the compose
file names (the release tags, for example `jchristn77/armada-server:v2.0.0`) and recreates the stack; `db/`, `logs/`, and the named
volumes are kept. Pass a compose file relative to `docker/` to update another stack, for example
`docker/update.sh armada/compose.split.yaml` or `docker/update.sh proxy/compose.yaml`. When `git pull` refuses because `armada.json`
changed, do as in step 3 of the next section.

For the proxy stack:

```bash
cd docker/proxy
export ARMADA_PROXY_PASSWORD='replace-with-a-strong-shared-secret'
docker compose down
docker compose up -d
docker compose logs -f armada-proxy
```

---

## Upgrading from 1.x to 2.0.0

The upgrade starts from 1.7.0 or later. An older installation goes to 1.7.0 first
([how](UPGRADING.md#supported-upgrade-paths)). The only way back to 1.x is the copy you make in step 2. Run the commands from the root
of the repository. The commands for Windows are for PowerShell. When you run split mode, use `compose.split.yaml` and
`armada.split.json` in every step in place of `compose.yaml` and `armada.json`, and pass `armada/compose.split.yaml` to the script.

**1. Let running missions finish and land their work.** A 1.x container keeps docks and repository clones only inside itself, so a
mission branch that was never pushed goes with the container, as in every update of 1.x. From 2.0.0 the volume `admiral-data` keeps
them.

**2. Stop the stack and copy what you have.**

```bash
# Linux, macOS
docker compose -f docker/armada/compose.yaml stop
mkdir -p ../armada-1x
sudo cp -a docker/armada/db docker/armada/armada.json docker/armada/compose.yaml ../armada-1x/
```

```powershell
# Windows
docker compose -f docker\armada\compose.yaml stop
New-Item -ItemType Directory -Force ..\armada-1x | Out-Null
Copy-Item -Recurse docker\armada\db, docker\armada\armada.json, docker\armada\compose.yaml ..\armada-1x
```

The copy of `armada.json` may hold secrets, so keep it private. When the database is PostgreSQL, take a `pg_dump` as well.

**3. Get 2.0.0, and keep your settings.** The 1.x Admiral writes to `armada.json`, and 2.0.0 changes that file too, so a plain
`git pull` usually stops with "Your local changes to the following files would be overwritten by merge". Put the original files back,
pull, and return your own settings:

```bash
# Linux, macOS
git checkout -- docker/armada/armada.json docker/armada/compose.yaml
git pull
sudo cp ../armada-1x/armada.json docker/armada/armada.json
```

```powershell
# Windows
git checkout -- docker/armada/armada.json docker/armada/compose.yaml
git pull
Copy-Item -Force ..\armada-1x\armada.json docker\armada\armada.json
```

Leave your `armada.json` of 1.x as it is: the new Admiral reads the old names and writes the new ones. Do not put the old
`compose.yaml` back. Copy your own changes, such as mounted repositories or other ports, from `../armada-1x/compose.yaml` into the
new one, and keep the new volume `admiral-data` and the new secret `armada-master-key` in it.

**4. Check the passwords.** Compose needs `ARMADA_INITIAL_ADMIN_PASSWORD` and `ARMADA_GRAFANA_ADMIN_PASSWORD`, as in 1.8.0, in
`docker/armada/.env` or in the environment. Your own password of `admin@armada` stays. When it was still `password`, the value of
`ARMADA_INITIAL_ADMIN_PASSWORD` becomes the new one.

**5. On a Linux host only,** let the container write its files:

```bash
sudo chown -R 1654:1654 docker/armada/db docker/armada/logs
sudo chgrp 1654 docker/armada/armada.json && sudo chmod 664 docker/armada/armada.json
```

**6. Start 2.0.0.**

```bash
docker/update.sh          # Linux, macOS
```

```bat
docker\update.bat
```

The script makes `docker/armada/secrets/master.key` when it is missing. Copy that file now to a safe place, apart from the copy of the
database: without it no stored secret opens, and the Admiral refuses to start with another key.

**7. Read the log.**

```bash
docker compose -f docker/armada/compose.yaml logs armada-server
```

- **SQLite:** the Admiral takes a checked backup of its own, migrates and starts. While a large database migrates, the script can end
  with `dependency failed to start: container ... is unhealthy`. The Admiral goes on working. When the log says that it runs, start
  the rest with `docker compose -f docker/armada/compose.yaml up -d`.
- **PostgreSQL:** the Admiral stops with `Startup refused` until you confirm the dump, and so the script ends with an error. Add
  `- ARMADA_CONFIRM_BACKUP_FOR_SCHEMA_VERSION=<the number in the log>` to `environment` of `armada-server` in `compose.yaml`, and run
  the same `up -d`. Take the line out afterwards.

**8. Sign in** at `http://localhost:7890/dashboard`. **Settings** > **What Changed** lists what the upgrade did and what is left for you, such
as new tokens for scripts and MCP clients that used `default` or the API key, and pairing each Harbor again.

**To go back,** run `docker compose -f docker/armada/compose.yaml down`, check out the release tag you came from, put `db`,
`armada.json` and `compose.yaml` from the copy back, and run `docker compose -f docker/armada/compose.yaml up -d`. What happened after
the upgrade is lost.

[UPGRADING.md](UPGRADING.md#changes-to-act-on-when-coming-to-200) explains the changes behind these steps.

---

## Factory Reset

To delete all data and start fresh while preserving configuration:

**Windows:**
```bat
cd docker\armada\factory
reset.bat
```

**Linux / macOS:**
```bash
cd docker/armada/factory
./reset.sh
```

Both scripts ask for confirmation, stop the containers, and delete the local SQLite database, the logs and the `admiral-data` volume with everything stored in it. The `armada.json` configuration file and the master key are kept. If the Docker config points at PostgreSQL instead of the mounted SQLite file, the external database is not modified by the reset scripts.

---

## Building Images from Source

Build scripts are split by platform under `scripts/windows/`, `scripts/linux/`, and `scripts/macos/`. Shared shell implementations live under `scripts/common/`. They build with `docker buildx` on the `cloud-jchristn77-jchristn77` cloud builder (server, dashboard, and proxy for `linux/amd64` and `linux/arm64/v8`, each on a native node), push to Docker Hub, and then pull the pushed tags back into the local Docker registry so the same images are available locally. Every build script names that builder explicitly, so the current `docker buildx use` selection does not matter. You need access to that Docker Build Cloud builder and a `docker login` with push rights to `jchristn77`.

### Build latest only

| | Server | Dashboard |
|---|---|---|
| Linux | `./scripts/linux/build-server.sh` | `./scripts/linux/build-dashboard.sh` |
| macOS | `./scripts/macos/build-server.sh` | `./scripts/macos/build-dashboard.sh` |
| Windows | `scripts\windows\build-server.bat` | `scripts\windows\build-dashboard.bat` |

### Build latest + versioned tag

Give the same scripts the tag, for example `./scripts/linux/build-server.sh v2.0.0` or
`scripts\windows\build-dashboard.bat v2.0.0`.

This produces both `jchristn77/armada-server:latest` and `jchristn77/armada-server:v2.0.0` (and the same for the dashboard). After the push completes, each script pulls those tags back into the local registry so they are also available for local `docker run` / compose use.

### Build everything at once

To build, push, and locally pull the server, dashboard, and proxy images in one command, use the `build-all` script with an optional version tag:

| | Command |
|---|---|
| Linux | `./scripts/linux/build-all.sh v2.0.0` |
| macOS | `./scripts/macos/build-all.sh v2.0.0` |
| Windows | `scripts\windows\build-all.bat v2.0.0` |

`build-all` covers the server, dashboard, and proxy images on every platform. Omit the tag argument to build and push `:latest` only.

### Repository-root release scripts

The repository root also carries `build-all`, `build-admiral`, `build-dashboard`, `build-proxy`, and `build-onboarding` scripts, as `.bat` for Windows and `.sh` for Linux/macOS. Each requires an image tag and builds both that tag and `latest` on the `cloud-jchristn77-jchristn77` cloud builder for `linux/amd64` and `linux/arm64/v8`, pushes to Docker Hub, then pulls both tags back to refresh the local copy:

```bat
build-all.bat v2.0.0
```

```bash
./build-all.sh v2.0.0
```

`build-all` calls `build-admiral` (`jchristn77/armada-server`), `build-dashboard` (`jchristn77/armada-dashboard`), `build-proxy` (`jchristn77/armada-proxy`), and then `build-onboarding` (`jchristn77/armada-onboarding`, see [ONBOARDING.md](ONBOARDING.md)), and packages the VS Code extension with `build-vscode`. It stops at the first failure.

### Building locally (no push)

If you want to build for local use without pushing to Docker Hub, run `docker build` directly:

```bash
# Server
docker build -f src/Armada.Server/Dockerfile -t armada-server:local .

# Dashboard
docker build -f src/Armada.Dashboard/Dockerfile -t armada-dashboard:local .

# Proxy
docker build -f src/Armada.Proxy/Dockerfile -t armada-proxy:local .
```

Run these from the repository root. The compose files run the published release tags (`image:
jchristn77/armada-server:v2.0.0` and so on); to run a local build, change the service's `image:` to your tag, for
example `armada-server:local`.

---

## Ports Reference

| Port | Protocol | Service | Description |
|------|----------|---------|-------------|
| 7890 | HTTP | Admiral REST API | REST endpoints, OpenAPI, built-in dashboard, WebSocket at /ws |
| 7891 | HTTP | MCP | Model Context Protocol for agent communication (`/mcp`) |
| 3000 | HTTP | React Dashboard | Standalone SPA (nginx) |
| 3200 | HTTP | Tempo | Traces, bound to 127.0.0.1 |
| 9090 | HTTP | Prometheus | Metrics, bound to 127.0.0.1 |
| 3100 | HTTP | Loki | Logs, bound to 127.0.0.1 |
| 3001 | HTTP | Grafana | Dashboards, bound to 127.0.0.1 |
| 8000 | HTTP | Weathertop (profile `weathertop`, optional) | Local rate cards, bound to 127.0.0.1 |

---

## Troubleshooting

**Container won't start:**
```bash
cd docker/armada
docker compose logs armada-server
```
Check that `docker/armada/armada.json` exists, is valid JSON, and is readable by UID 1654 (it is mounted at
`/app/data/settings.json`), and that `ARMADA_INITIAL_ADMIN_PASSWORD` is set. `MasterKeyUnavailableException` in the log says
what is wrong with the [master key](#the-master-key). `bind source path does not exist` from compose names a file that is
missing, often `secrets/master.key`.

**Database permission errors:**
The container runs as UID 1654, so `docker/armada/db/` and `docker/armada/logs/` must be writable by that user. On a
Linux host, fix the ownership rather than making the directories world writable:
```bash
sudo chown -R 1654:1654 docker/armada/db docker/armada/logs
```

**Missions stay Pending with `detected dubious ownership` in `admiral.log`:**
The vessel's repository is a path mounted from the host. Trust it as described under
[Vessels from repositories mounted into the container](#vessels-from-repositories-mounted-into-the-container).

**Dashboard can't reach server:**
The standalone dashboard proxies API and WebSocket calls to `ARMADA_SERVER_URL` from inside the container. Check that the variable names the Admiral as the dashboard container sees it (the compose default is `http://armada-server:7890`) and that `armada-server` is healthy; `docker compose logs armada-dashboard` shows proxy errors.

**CORS errors:**
The Armada server enables CORS on all routes by default. If you see CORS errors, verify you're accessing the correct port (7890 for the API).
