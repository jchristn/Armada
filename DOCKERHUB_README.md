<p align="center">
  <img src="https://raw.githubusercontent.com/jchristn/armada/main/assets/logo.png" alt="Armada Logo" width="200" />
</p>

<h1 align="center">Armada</h1>

<p align="center">
  <strong>Reduce context switching across projects. Keep agent work in queryable memory.</strong>
</p>

<p align="center">
  <a href="https://github.com/jchristn/armada">GitHub</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/DOCKER.md">Docker guide</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/REST_API.md">REST API</a> |
  <a href="https://github.com/jchristn/armada/blob/main/docs/MCP_API.md">MCP API</a>
</p>

---

## Stages that do not wait forever (1.7.0)

A captain that is alive but slow, such as a local model on one GPU, used to hold a voyage until it timed out. In 1.7.0
each pipeline stage, employee and captain can carry a first-response timeout and a stage budget. A stage that runs over
moves to another eligible captain on its own branch, moves up a tier, or waits for a person with the reason and the
actions that apply. Recovery is counted per cause, so restarting the container can no longer use up a stage's
model-timeout allowance, and every voyage can say why it has not finished. SQLite and PostgreSQL are the two supported
database providers. See [Recovery](https://github.com/jchristn/armada/blob/main/docs/RECOVERY.md) and the
[upgrade notes](https://github.com/jchristn/armada/blob/main/docs/UPGRADING.md#changes-to-act-on-when-coming-to-170).

## Open and frontier models in one pipeline

Armada 1.7.0 runs open models such as Qwen3.8, served by Ollama, vLLM or an OpenAI-compatible proxy, in the same
pipeline as Opus and GPT-6.1. Work an open model cannot finish moves up an employee's ladder to a stronger
model on the same branch, a Judge must be at least as strong as the work it reviews, and each model profile carries
its own recovery policy, timeouts scaled to its speed and a prompt sized to its context window. See
[Open models](https://github.com/jchristn/armada/blob/main/docs/OPEN_MODELS.md).

## Employee captain priorities

Define an ordered hierarchy of preferred captain classes on each employee, matching runtime, model, Mux endpoint, and minimum capability tier. Configure whether busy classes permit lower priorities or wait for the first choice, and whether an exhausted hierarchy waits or allows any eligible captain. Pipelines and Architect-generated missions use the same routing. Existing employees retain their default-captain behavior until a hierarchy is configured. See [Captain routing](docs/CAPTAIN_ROUTING.md) for setup and examples.

The dashboard employee editor uses a wide, responsive two-column form with draggable priority cards, keyboard/arrow reordering, direct position selection, and visible save actions. Employee prompts provide evidence and validation guidance for downstream captains. Existing untouched defaults upgrade automatically; operator-edited templates remain intact. The [prompt improvement plan](https://github.com/jchristn/Armada/blob/main/archive/PROMPT_AND_HANDOFF_IMPROVEMENTS.md) includes live-template replication and rollback commands.

## Multiple logins per harness

An Admiral in a container still runs captains as real vendor accounts, and 1.6.0 lets it run several per harness. A runtime login is one Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, pi or Mux account on one host, usually a Harbor on a developer machine, and each captain bound to it runs as that account. A usage limit on one login cools down only its captains, and a dispatch, employee or pipeline stage can ask for "any Claude Code" or the login with the most remaining allowance. Sign-in tokens and API keys stay on the login's host and never enter the Admiral's database. See [Runtime logins](docs/RUNTIME_LOGINS.md).

## Usage-based captain selection

v1.3.0 can choose among qualified captains using captured account allowance, and records why each captain was chosen or why a mission waits. Observe is the default: it records what the configured strategy would have chosen without changing routing. Enforce is an explicit opt-in that commits the assignment, captain slot, decision and usage reservations atomically before launch. See the [operator guide](https://github.com/jchristn/armada/blob/main/docs/usage-selection/OPERATIONS.md) and the [enforcement and mission inspection guide](https://github.com/jchristn/armada/blob/main/docs/usage-selection/ENFORCEMENT_AND_MISSION_INSPECTION.md).

## What Armada is

Armada coordinates AI coding agents (Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, pi, or a hosted model endpoint)
across your git repositories. You describe the work; Armada gives each agent its own git worktree and branch, runs
it through a pipeline (plan, implement, test, review), lands the result, and keeps the whole history: missions,
logs, diffs, status changes, and the context agents learned about each repository.

It exists for two problems. Coming back to a project means rebuilding context: what was in flight, what landed,
what failed. And agent sessions vanish into terminal scrollback, so a week later nobody can answer "what happened
here?" Armada keeps the state of the work outside your head and behind a dashboard, a REST API, and MCP tools that
both you and the agents can query.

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

- **Solo developer multiplier.** Dispatch three tasks across two repositories, go do something else, and come
  back to branches that were implemented, tested, and reviewed in parallel.
- **Multi-repo coordination.** One voyage can touch a backend, a frontend, and a shared library, each in its own
  worktree.
- **Ship with confidence.** Pipelines put a test and review step between "the agent says it is done" and your main
  branch.
- **Let AI manage AI.** An orchestrating agent (Claude Code, Codex, and others) can drive Armada itself through its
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

Open `http://localhost:7890/dashboard` and sign in as `admin@armada` with the password you set. Create a
token under Settings > Access for scripts and MCP clients.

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
