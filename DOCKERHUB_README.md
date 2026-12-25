<p align="center">
  <img src="https://raw.githubusercontent.com/jchristn/armada/main/assets/logo.png" alt="Armada Logo" width="200" />
</p>

<h1 align="center">Armada</h1>

<p align="center">
  <strong>Run an organization of AI agents, on top of an orchestrator for coding agents.</strong>
</p>

<p align="center">
  <a href="https://github.com/jchristn/armada">GitHub</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/DOCKER.md">Docker guide</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/ORGANIZATIONS.md">Organizations</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/REST_API.md">REST API</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/MCP_API.md">MCP API</a>
</p>

---

## What Armada is

Armada coordinates AI coding agents (Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, pi, or a hosted model
endpoint) across your git repositories. You describe the work; Armada gives each agent its own git worktree and branch, runs
it through a pipeline (plan, implement, test, review), lands the result, and keeps the whole history: missions,
logs, diffs, status changes, and the context agents learned about each repository.

It exists for two problems. Coming back to a project means rebuilding context: what was in flight, what landed,
what failed. And agent sessions vanish into terminal scrollback, so a week later nobody can answer "what happened
here?" Armada keeps the state of the work outside your head and behind a dashboard, a REST API, and MCP tools that
both you and the agents can query.

On top of that you can run an organization of agents. You talk to an **executive**, such as a VP of Product who looks after one
product. It hands work to its employees, they check each other, and what they may not decide comes back to you. Nothing is
allowed until you grant it, and every act can be traced to the request that caused it. See
[Organizations](https://github.com/jchristn/armada/blob/main/docs/ORGANIZATIONS.md).

Armada uses its own nautical vocabulary. The **Admiral** is the server. A **captain** is an agent. A **vessel** is a
repository, a **fleet** is a group of them, a **mission** is one unit of work, a **voyage** is a batch of missions,
and a **dock** is the worktree a captain works in.

## Images

| Image | What it runs | Port |
|-------|--------------|------|
| [`jchristn77/armada-server`](https://hub.docker.com/r/jchristn77/armada-server) | The Admiral: REST API, built-in dashboard, WebSocket (`/ws`), MCP server | 7890, 7891 |
| [`jchristn77/armada-dashboard`](https://hub.docker.com/r/jchristn77/armada-dashboard) | Standalone React dashboard served by nginx (unprivileged) | 8080 |
| [`jchristn77/armada-proxy`](https://hub.docker.com/r/jchristn77/armada-proxy) | Armada.Proxy, a relay for reaching an Admiral that is not directly exposed | 7893 |

Published release tags: `v2.0.0` and `latest`, multi-arch (`linux/amd64`, `linux/arm64/v8`). All three images run as non-root users
(UID 1654 for the Admiral and proxy, 101 for the dashboard).

Every image that serves HTTP includes `curl`, and the compose files define healthchecks that probe
`http://127.0.0.1:<port>/...` every 5 seconds.

## Use cases

- **An executive for a product.** Ask what to do next, approve what it proposes, and let it start work by itself where you trust it.
- **Solo developer multiplier.** Dispatch three tasks across two repositories, go do something else, and come
  back to branches that were implemented, tested, and reviewed in parallel.
- **Multi-repo coordination.** One voyage can touch a backend, a frontend, and a shared library, each in its own
  worktree.
- **Ship with confidence.** Pipelines put a test and review step between "the agent says it is done" and your main
  branch.
- **Let AI manage AI.** The coding agent you work in (Claude Code, Codex and other harnesses) can drive Armada through its
  MCP tools: create voyages, watch missions, and retry failures.
- **A record of what agents changed.** Tech leads and teams get searchable history instead of scattered terminal
  sessions.

## Architecture

<p align="center">
  <img src="https://raw.githubusercontent.com/jchristn/armada/main/assets/screenshot-dashboard-1.png" alt="Armada dashboard" width="800" />
</p>

The Admiral is a single .NET process. It stores everything in SQLite by default (PostgreSQL is also
supported), serves the REST API and dashboard on port 7890, and serves MCP on port 7891 so agents can call
home. Captains run as CLI processes in their own worktrees.

The server image includes `git` but no agent CLIs, so in the default compose stack the Admiral can run missions on
API-endpoint captains (a hosted or local model endpoint) but not on Claude Code, Codex, or the other CLI runtimes.
For those, use **split mode** (`compose.split.yaml`): the
Admiral runs in Docker while the **Harbor** host-runner app on your machine executes agents, git, and worktrees
where your repositories and tool logins already are. Split mode is experimental in this release.

The compose stack ships with an observability set: the Admiral sends metrics, traces and logs to an OpenTelemetry collector,
which passes them to Prometheus, Tempo and Loki, and Grafana comes with provisioned dashboards.

## Getting started

Clone the repository for the compose files and default configuration. The compose files run the published `v2.0.0`
images and the observability images:

```bash
git clone https://github.com/jchristn/armada.git
cd armada/docker/armada
mkdir -m 700 secrets && openssl rand -base64 32 > secrets/master.key   # once: the key that encrypts stored secrets
export ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-strong-password'        # 8+ characters, or put both in .env
export ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-strong-password'
docker compose up -d
```

| Service | Host port | Notes |
|---------|-----------|-------|
| `armada-server` | 7890 | REST API, built-in dashboard at `/dashboard`, WebSocket at `/ws` |
| `armada-server` | 7891 | MCP endpoint for agents |
| `armada-dashboard` | 3000 | Standalone dashboard at `/dashboard/` (proxies the API to `armada-server`) |
| `prometheus` / `loki` / `grafana` | 9090 / 3100 / 3001 | Observability on 127.0.0.1 (Grafana login `admin` and the password you set) |

### Your first executive's answer

1. Open `http://localhost:7890/dashboard` and sign in as `admin@armada` with the password you set. Close the setup wizard for now.
2. Add a model under **Configuration > Endpoints**: a hosted one, or a local one such as Ollama. The server image holds no agent CLI,
   so it needs an endpoint. To run Claude Code or Codex on your own machine instead, use split mode (below).
3. Under **Captains**, create a captain with the runtime API Endpoint and choose the model you added.
4. Open the setup wizard again (**Dashboard > Setup Wizard**). Create the fleet, register a repository by its clone URL, and at the
   captain step choose Use Existing Idle.
5. Ask the suggested question. The executive reads the repository and answers in the conversation.

With the [CLI on your machine](https://github.com/jchristn/armada/blob/main/GETTING_STARTED.md#install), the same conversation goes on in a terminal:

```bash
armada login
armada executive say CEO "What would you improve first?" --follow
```

Create a token under Settings > Access, or with `armada token create --name <name>`, for each script and MCP client.

Coming from 1.x? Read [the runbook for Docker Compose](https://github.com/jchristn/armada/blob/main/docs/UPGRADING.md#docker-compose)
before you pull: the stack needs a master key file and a new volume.

The SQLite database and logs are bind-mounted from `docker/armada/db` and `docker/armada/logs` (writable by UID
1654, the image's non-root user), the master key is `secrets/master.key` (keep a copy of it apart from the database), the
volume `admiral-data` holds stored files, and the server configuration `docker/armada/armada.json` is mounted at
`/app/data/settings.json`. To use a repository checked out on the host as a vessel, mount it and trust its path for
git as described in the Docker guide.

To update, pull the repository, then refresh the stack. The script pulls the images the compose file names and recreates
the containers without touching your data:

```bash
git pull
cd docker
./update.sh                       # or update.bat on Windows
./update.sh armada/compose.split.yaml
```

To wipe the local database and logs and start over, run `./reset.sh` (or `reset.bat`) from `docker/armada/factory`.

The proxy runs from `docker/proxy/compose.yaml` on port 7893 and refuses to start until `ARMADA_PROXY_PASSWORD` is
set (use the same value as `RemoteControl.Password` on each Armada instance that connects to it).

For split mode, the proxy, TLS, backups, and troubleshooting, see the
[Docker guide](https://github.com/jchristn/armada/blob/main/docs/DOCKER.md) and the
[operations guide](https://github.com/jchristn/armada/blob/main/docs/OPERATIONS.md).

## License

MIT. See [LICENSE.md](https://github.com/jchristn/armada/blob/main/LICENSE.md).
