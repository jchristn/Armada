<p align="center">
  <img src="assets/logo.png" alt="Armada Logo" width="160" />
</p>

<h1 align="center">Armada</h1>

<p align="center">
  <strong>Run an organization of AI agents, on top of an orchestrator for coding agents: you talk to an executive, its employees do the work, and every act is bounded and on the record.</strong>
  <br />
  <em>v2.1.0</em>
</p>

<p align="center">
  <a href="#whats-new-in-20">What's New in 2.0</a> |
  <a href="#why-armada">Why Armada</a> |
  <a href="#use-cases">Use Cases</a> |
  <a href="#how-it-compares">How It Compares</a> |
  <a href="#quick-start">Quick Start</a> |
  <a href="#how-it-works">How It Works</a> |
  <a href="#organizations-of-agents">Organizations</a> |
  <a href="#executives">Executives</a> |
  <a href="#black-box-why-did-it-fail-and-what-now">Black Box</a> |
  <a href="#pipelines">Pipelines</a> |
  <a href="#terminal-ui">TUI</a> |
  <a href="#mobile-app">Mobile</a> |
  <a href="#activity-and-monitoring">Activity</a> |
  <a href="#screenshots">Screenshots</a> |
  <a href="#harbor-run-agents-on-your-machine">Harbor</a> |
  <a href="#deployment">Deployment</a> |
  <a href="#cli-reference">CLI</a> |
  <a href="#rest-api">API</a> |
  <a href="#mcp-integration">MCP</a> |
  <a href="#documentation">Docs</a> |
  <a href="#community">Community</a>
</p>

<p align="center">
  <a href="https://apps.apple.com/us/app/armada-ai/id6840046585"><img src="assets/app-store-badge.svg" alt="Download on the App Store" height="44" /></a>
</p>

---

Armada is two things in one self-hosted server.

- **An organization of agents.** Every installation starts with a company: a CEO, two VPs and the employees below them. You hire more, say what each may do without asking, and talk to an executive instead of to every agent.
- **Orchestration for coding agents.** It coordinates the agents you already use: Claude Code, Codex, Gemini CLI, Antigravity, Cursor, Mux, OpenCode, pi, and any model behind an API endpoint.

Start with either. You can dispatch work yourself and never create an employee, or give one executive a repository and let it run the work.

## What's new in 2.1

- **Folders for conversations.** Keep the conversations with an executive in folders, nested up to five levels. Drag them into, out of and between folders, or move them by menu, by key or with `armada executive folders`. Folders are yours alone, and the same in every client. See [Folders](docs/EXECUTIVES.md#folders).

2.1.0 adds to 2.0.0 and takes nothing away, so 2.0 clients keep working. Upgrade as usual ([docs/UPGRADING.md](docs/UPGRADING.md)).

## What's new in 2.0

Armada 1.7 was a tool you handed tasks to. Armada 2.0 is an organization you run.

- **Talk to executives.** You write to an executive in a conversation. It breaks the work down and hands it to the managers and employees below it.
- **Employees with roles.** Personas became employees. Each has a prompt, duties (Plan, Build, Judge and others), a manager and authority: what it may do without asking.
- **Needs You.** Anything beyond an employee's authority becomes a proposal. You approve or deny it from the dashboard, the phone, the TUI, the CLI or VS Code.
- **Acts that stay with a person.** Some acts always need you, signed in: granting authority, creating users and tokens, revealing a secret, and running a command you choose on a host, which asks for your password again.
- **Work that starts by itself.** Standing orders and triggers wake an employee to check and act. Employees escalate to their manager, consult colleagues and review each other's work, and a finding must be answered.
- **Slack and Microsoft Teams.** Talk to an executive in a thread, watch employees talk to each other in a channel, and see what waits for you as cards. You create the Slack app or the Teams bot and enter its credentials yourself.
- **Guard rails.** Loop guards, freezes (of an employee, a team, a lineage, the tenant or the server), a lineage that says which request caused which work, a token per run that acts as its employee and never as you, and secrets only for the processes granted them.
- **An easier start.** No known password: the first one is in `first-sign-in.txt` in the data directory (`~/.armada` by default). The setup wizard can finish with **No Repository Yet**. The dashboard, the phone, the TUI and the Harbor app speak English and thirteen more languages (the TUI has all but Arabic).
- **Closed by default.** Every caller needs a credential, MCP on your own machine included, and `X-Api-Key` is gone.
- **Other agents and clients.** Employees take work over the open [A2A](docs/A2A_API.md) protocol, and there are [.NET, TypeScript and Python clients](docs/SDKS.md).

**Upgrading from 1.7 is breaking.** Personas become employees and Ask threads become conversations, and everyone signs in again. Run `armada doctor --upgrade-check` first, then follow [docs/UPGRADING.md](docs/UPGRADING.md) and [docs/SDK_MIGRATION_2.0.md](docs/SDK_MIGRATION_2.0.md).

What each part lets you do, how to try it in a few steps, and what is still limited in 2.0.0: [docs/WHATS_NEW_2.0.md](docs/WHATS_NEW_2.0.md). Every change is in [CHANGELOG.md](CHANGELOG.md).

## Organizations of agents

Every fresh installation has this company. See it with `armada org tree`, or under **Organization > Org Chart** in the dashboard:

```
CEO
  VP Engineering
    Engineering Manager
      Software Engineer
      Principal Architect
      QA Engineer
      Code Quality Engineer
      Code Reviewer
      Security Engineer
    Release Engineer
    DevOps Engineer
  VP Product
    Product Manager
    UX Designer
    Technical Writer
    Researcher
    Triager
```

You talk to the CEO from the first minute. The CEO, the managers, the Release Engineer and the DevOps Engineer hold no authority until you grant it, so what they want to change comes to you as a proposal. What each one does is in [Built-in Employees](#built-in-employees).

You can also give one product an executive of its own. The example here is a **VP of Product**: an executive that looks after one product. It decides what to work on next, turns that into missions, follows them, and reports back to you.

```bash
armada login                                           # sign in once
armada executive create "Product" --template VpOfProduct
armada executive say "Product" "What should we work on next in my-app?" --follow
```

It starts with no authority, so it reads and answers, and everything else comes to you as a proposal to approve. Let it start work by itself on one repository with `--start dispatch --vessel my-app`, and go further (`run-a-team`, `ship`) when you trust it. Giving authority asks for your password.

Other places to start:

| You want | Start from |
|---|---|
| Another role: a CEO, a security engineer, a data analyst, a support engineer | 31 job descriptions in the [library](examples/employee-templates), under **Organization** in the dashboard or `armada employee-template library` ([docs/HIRING.md](docs/HIRING.md)) |
| A team that builds a small to-do app from one sentence, to see it work from start to end | [Product development](docs/walkthroughs/product-development.md), one of [fourteen example organizations](examples/organizations/README.md) |
| A whole team at once | An organization in one YAML file: `armada org apply examples/organizations/platform-team.yaml --dry-run` ([docs/ORG_MANIFESTS.md](docs/ORG_MANIFESTS.md)) |
| Work that has no repository, such as a report or an analysis | A [workspace](docs/WORKSPACES.md), with the result kept as an [artifact](docs/ARTIFACTS.md) |
| An employee that acts when nobody writes to it | A [standing order](docs/STANDING_ORDERS.md) or a [trigger](docs/TRIGGERS.md) |
| An agent from another company or product on your team | A [peer](docs/PEERS.md) or a [remote employee](docs/REMOTE_EMPLOYEES.md), over the open A2A protocol |

How authority, findings, escalations, guards and freezes fit together is one page: [docs/ORGANIZATIONS.md](docs/ORGANIZATIONS.md).

## Orchestration

You describe the work. Armada hands it to agents, gives each one its own git worktree and branch, runs it through the stages you choose (plan, implement, test, review), lands the result the way you choose (merge, pull request, or merge queue), and records every log, diff, and decision in a database you can query later.

- **The problem.** One agent in one terminal is easy. Five agents across twelve repositories is not: you juggle branches and worktrees, babysit sessions, lose track of what landed and what failed, and rebuild context every time you switch projects.
- **What Armada does.** It turns agent work into durable, tracked units (missions) that run in parallel, in isolation, through review gates, with automatic recovery when an agent stalls or fails. When something does fail, the [black box](#black-box-why-did-it-fail-and-what-now) records where, how and why, and hands you a FIX THIS brief with ranked recovery paths.
- **Why not just run the CLIs.** Armada runs those same CLIs, and adds the parts you otherwise do by hand: worktree isolation, queueing and routing, quality gates, landing, retries, history, and approvals from a browser, terminal, or phone.
- **Who it's for.** Developers who work across several repositories, tech leads who want parallel agent work with a record of what changed, and AI engineers comparing runtimes and models on real tasks.

```bash
cd your-repo
armada go "Add rate limiting" --task "Add rate limiting middleware" --task "Add request logging" --task "Add input validation"
armada watch
```

This makes three missions, each with its own captain, worktree and branch. Watch them in the terminal, the [dashboard](#quick-start), the [TUI](#terminal-ui), or the [mobile app](#mobile-app).

---

## Why Armada

Agent CLIs are good at a single task in a single checkout. The work around them is where the time goes:

1. **Context switching across projects.** Coming back to a repository means reconstructing what was in flight, what landed, what failed, and what the agent was about to do next.
2. **No durable memory.** Agent sessions disappear into terminal scrollback and branch diffs. A week later, neither you nor the next agent can ask "what happened here?"
3. **Parallelism is manual.** Running agents side by side means creating worktrees, naming branches, keeping them from colliding, and merging the results yourself.
4. **Quality is ad hoc.** Whether a change gets tests or a review depends on what you remembered to ask for.

Armada addresses each one:

- **State lives outside your head.** Missions, voyages, logs, diffs, status changes, and landing results are stored by the Admiral and shown on every surface. Dispatch, walk away, and come back to a current picture.
- **Memory that agents can use too.** Each repository (vessel) carries project context, a style guide, and model-maintained notes that Armada includes in mission prompts. The Technical Writer distills durable memories that later agents recall through the `search_memory` MCP tool.
- **Parallel by default, isolated by construction.** Every mission gets its own dock (a git worktree on its own branch). Agents cannot step on each other or on your checkout until work lands.
- **Pipelines make quality repeatable.** Built-in and custom pipelines chain employees (Principal Architect, Software Engineer, QA Engineer, Code Quality Engineer, Code Reviewer, and your own) with optional human review gates between stages.

---

## Use Cases

Each scenario names who it is for, what they do, and what they get.

### Solo developer: multiply output without losing track

You have three independent refactors that would take an afternoon serially.

```bash
armada go "Refactors" --task "Extract UserRepository from UserService" --task "Add ILogger to all controllers" --task "Migrate config to the Options pattern"
```

Armada creates one mission per `--task`, auto-creates captains for parallel work (up to `MaxCaptains`, 5 when unset), and runs each in its own worktree. You get three branches and three diffs to review instead of a queue. Finished work lands by the vessel's landing mode (by default merged into your checkout and pushed; `--landing-mode PullRequest` opens pull requests instead).

### Team lead: parallel work across many repositories, with a record

You own forty repositories under `~/Code` and want dependency updates, cleanup, and fixes moving at once.

1. **Import** every repository in one pass: `armada vessel import --root ~/Code --dry-run`, then import the ones you keep.
2. **Grade** them with Vessel Health (`armada health`): commits behind, stale branches, outdated and vulnerable packages, test and CI setup, recent mission failures.
3. **Act** with a Fleet Action: select the failing rows and run "Update outdated dependencies". Each vessel gets its own voyage, paced so a large run does not starve other work.
4. **Review** in Needs You, and reconstruct any change later from the Activity timeline.

Multi-tenant authentication gives each teammate an account and bearer token on a shared Admiral. See [docs/FLEET_ACTIONS.md](docs/FLEET_ACTIONS.md), [docs/VESSEL_HEALTH.md](docs/VESSEL_HEALTH.md), and [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md).

### AI engineer: compare runtimes and models on the same task

You want evidence, not anecdotes, about which agent and model handle your codebase best.

- Register one captain per runtime or model: `armada captain add claude-1 --runtime claude`, `armada captain add codex-1 --runtime codex`, `armada captain add gemini-1 --runtime gemini`, or an `api` captain backed by a [model endpoint](docs/REST_API.md#model-endpoints) (Ollama, OpenAI-compatible, Anthropic, Bedrock, and others).
- Dispatch the same task as several missions, each pinned to a different captain with a per-mission `requestedCaptainId` (MCP `dispatch` or `POST /api/v1/voyages`), and use landing mode `None` so every result stays on its own branch.
- Compare the diffs (`armada diff <mission>`), the Code Reviewer's verdicts, mission runtimes, and token use (`token_usage_summary`), then keep the winner.
- Route each role according to your own requirements: rank preferred runtime/model/endpoint classes on its employee, set a capability-tier floor, and choose busy-class and exhaustion policies. Any role can prefer a local or hosted model. See [Employee Captain Priorities](#employee-captain-priorities).

### Quality-minded developer: ship with gates you define

Set `Tested` as a vessel's default pipeline and every dispatch goes to the Software Engineer, then the QA Engineer, then the Code Reviewer, with a review gate after each stage. Add a `SecurityAuditor` employee with your own prompt and insert it before the review stage. Attach playbooks (for example `CSHARP_BACKEND_ARCHITECTURE.md`) so the rules travel with the work. See [Pipelines](#pipelines).

### On the go: review and approve from your phone

The [mobile app](#mobile-app) for iOS and Android pushes the things that need a person: an executive's proposals, CLI tool permission requests, mission reviews, deployment approvals, failed missions and landings, and stalled captains. Deny straight from the notification; Approve opens the full request in the app so you see exactly what you are approving. Connect over your LAN, a public URL, or through [Armada.Proxy](#remote-access-through-armadaproxy) when you are away.

### Conversational operations: run Armada by asking

Open an [executive](#executives) (the CEO is there from the start) and type "What failed overnight on my-api? Restart it and add rate limiting." The executive answers from live fleet state and turns each state-changing step it has no authority for into a proposal with the exact arguments. Approve, and the conversation tracks the work through to landing.

### Agents on your machine, Admiral elsewhere (experimental)

Run the Admiral in Docker or on a server and install the [Harbor](#harbor-run-agents-on-your-machine) tray app on your machine. The Harbor dials out to the Admiral, so it works from behind NAT. Conversation turns and captain chat run on the Harbor with your CLI logins, and missions run in a worktree of the checkout you already have on that machine: the Harbor finds it from a path you set or by matching the vessel's remote URL under folders you list, falls back to its own clone, and does the commit and landing there.

### Let AI manage AI

Connect Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, or pi to Armada's MCP server and drive Armada from that harness: decompose a goal into missions, dispatch them, monitor progress, and redispatch failures. See [AI-Powered Orchestration](#ai-powered-orchestration).

---

## How It Compares

Armada does not replace your agent. It runs it. The comparison is with the work you would otherwise do around the agent.

| You want to... | Agent CLIs by hand (optionally in tmux or terminal tabs) | With Armada |
|---|---|---|
| Run several tasks at once | Create worktrees and branches yourself, one terminal each | One command or form; each mission gets its own dock and branch |
| Use several runtimes | Separate tools, flags, and logins per CLI | One dispatch model across Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, pi, and API endpoints |
| Use several accounts of one CLI | Sign out and back in, or juggle config directories by hand | Runtime logins: each captain runs as its own account, and a dispatch can ask for the login with the most headroom |
| Get tests and review every time | Remember to ask for them | Pipelines with employee stages and optional human review gates |
| Land the work | Merge, push, or open PRs by hand | Landing modes: local merge, merge and push, pull request, merge queue, or none |
| Recover from a stalled or failed agent | Notice it, then restart it | Stall detection, dock repair, relaunch, and bounded rescue missions |
| Know what happened last week | Scroll back, read branch diffs | Searchable missions, logs, diffs, events, and an activity timeline |
| Approve risky actions | Watch the terminal | Proposals and CLI tool permission requests, answered from Needs You on the web, in the TUI, the CLI, VS Code or the mobile app |
| Hand context to the next agent | Paste it again | Vessel context, playbooks, and agent memory injected automatically |

**Compared with single-agent tools** (an agent CLI or IDE assistant on its own): those are the right tool for one interactive change in one checkout. Armada is for when the work outgrows one session: many tasks, many repositories, more than one runtime, or a need for gates and a record. The captains Armada runs are those same tools.

**Compared with a terminal multiplexer:** tmux or terminal tabs give you parallel sessions. Armada adds what sits behind the sessions: a database of missions and outcomes, isolation, routing, landing, recovery, and access from other machines.

**When you do not need Armada:** a quick one-off edit in a single repository. Run the agent directly.

---

## What You Get

**Organizations**
- Employees with duties, a manager and their own instructions, hired from 31 job descriptions, from your own, or from a manifest.
- Authority per employee, with a scope; proposals for everything it does not cover; an executive cannot do for you what you could not do yourself.
- Standing orders and triggers, budgets, guards and freezes, findings, escalations and consults, and a lineage for every request.
- A [vault](docs/VAULT.md) for the keys employees use, and marking of [untrusted content](docs/UNTRUSTED_CONTENT.md).

**Orchestration**
- Parallel dispatch of missions and voyages (batches) to many captains across many repositories.
- [Pipelines](#pipelines) of employees, with human review gates you can turn on per stage.
- Per-employee captain priorities with runtime/model/endpoint matching and configurable availability policies ([Employee Captain Priorities](#employee-captain-priorities)).
- [Playbooks](#playbooks): reusable markdown guidance attached at dispatch time.
- Planning in a conversation: talk the work through with an employee on a vessel, then dispatch the agreed plan without copy and paste.
- Backlog of scoped objectives with acceptance criteria, optionally imported from GitHub issues or PRs.

**Black box: failure forensics**
- Every mission or voyage failure, of any kind and including landing failures, writes a [black box entry](#black-box-why-did-it-fail-and-what-now) at the moment of failure: where (phase, step, host, code site), how (exception, exit code, failing command, git error), status before and after, why (rule ids and confidence), conflicting missions with the files and directories they collided on, the configuration in effect, and ranked recovery paths with exact commands.
- A **FIX THIS** brief for any coding agent, a plain account for you, and a maintainer view for Armada itself; recovery paths run with a dry run and a confirmation.
- Stored in the database by default, or on disk, S3 and S3-compatible stores (Less3, MinIO), Azure Blob, Google Cloud Storage, CIFS or NFS, with retention and garbage collection ([docs/BLACKBOX.md](docs/BLACKBOX.md)).

**Safety and control**
- Git isolation: one worktree and branch per mission; your checkout is untouched until landing.
- Landing modes and a built-in merge queue that merges, tests, and lands branches one at a time per target ([docs/MERGING.md](docs/MERGING.md)).
- Approvals: executives' proposals, CLI tool permission requests with remembered allow and deny rules, mission reviews, and deployment approvals, gathered in Needs You in the dashboard, the TUI and the mobile app.
- Auto-recovery: stall detection with dock repair and relaunch, plus bounded rescue missions for mechanical failures ([Auto-Recovery](#auto-recovery)).
- Multi-tenant authentication with global admins, tenant admins, and users; bearer tokens shown once; audit events for commands run.

**Memory and context**
- Every mission's log, diff, status history, and landing result, queryable from every surface.
- Vessel context: project context, style guide, and model-maintained notes; **Build Context** launches a captain to write them.
- Agent memory (episodic, semantic, procedural) written by the Technical Writer and recalled through MCP.
- Activity timeline across missions, voyages, checks, deployments, merges, events, and request history.
- Papercuts: captains report friction (stale docs, flaky tests, contradictory briefs) as structured, groupable events.

**Surfaces**
- Web dashboard (React) served by the Admiral at `/dashboard`, with a repository Workspace (file tree, editing, search, git status) and an API Explorer.
- [Executives](#executives): private or shared conversations that read fleet state, act within their authority, and propose the rest.
- [Terminal UI](#terminal-ui) (`armada tui`) covering every dashboard screen, for SSH sessions and terminals.
- [Mobile app](#mobile-app) for iOS and Android with push approvals and biometric unlock.
- [CLI](#cli-reference), [REST API](#rest-api) with OpenAPI, WebSocket events, and an [MCP server](#mcp-integration).

**Models and runtimes**
- CLI runtimes: Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, and pi, plus a `Custom` runtime, behind one pluggable `IAgentRuntime` interface.
- `ApiEndpoint` captains: an in-process tool-calling loop against a registered inference endpoint, also usable for conversations.
- Managed model endpoints for inference and embeddings (Ollama, OpenAI, OpenAI-compatible, Azure OpenAI, Anthropic, Gemini, Vertex AI, Bedrock, VoyageAI, Ollama Cloud, xAI Grok) with health checks and write-only API keys.

**Many repositories**
- [Vessel import](#working-across-many-repositories) from a directory tree, with optional captain-suggested fleet grouping.
- Vessel Health grades, Fleet Actions across many vessels, and a commit-history heatmap per vessel.

**Delivery**
- Workflow profiles: per-vessel or per-fleet commands for lint, build, test, package, deploy, rollback, and verify.
- Checks, environments, deployments, releases, incidents, and runbooks as first-class records ([docs/DELIVERY_OPERATIONS.md](docs/DELIVERY_OPERATIONS.md)).
- Pull-based GitHub context: issue and PR import, GitHub Actions runs as checks, and PR review evidence.

**Deploy and operate**
- Local install, Docker Compose, Kubernetes ([docs/KUBERNETES.md](docs/KUBERNETES.md)), prebuilt installers for Windows, macOS, and Linux, and the CLI as a .NET tool.
- SQLite (default) or PostgreSQL, with automatic migrations and pre-migration backups.
- Remote use: an Admiral on another machine ([docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md)), Armada.Proxy for remote browsers and phones, and Harbors for split mode (experimental).
- OpenTelemetry export with a collector, Prometheus, Tempo, Loki, and Grafana stack ([docs/TELEMETRY.md](docs/TELEMETRY.md)).
- [Internationalized](#internationalization) dashboard, TUI, mobile app and Harbor app (English plus thirteen languages).
- [Self-rebuild](#rebuilding-armada-from-the-dashboard) from the dashboard when Armada's own source is a vessel.

---

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dot.net/download). Armada targets `net10.0` only.
- At least one agent runtime on your PATH, signed in:
  - [Claude Code](https://docs.anthropic.com/en/docs/claude-code) (`claude`)
  - [Codex](https://github.com/openai/codex) (`codex`)
  - [Gemini CLI](https://github.com/google-gemini/gemini-cli) (`gemini`)
  - [Cursor](https://cursor.com/cli) (`cursor-agent`)
  - Mux (`mux`)
  - [OpenCode](https://opencode.ai) (`opencode`)
  - [pi](https://pi.dev) (`pi`; install with `curl -fsSL https://pi.dev/install.sh | sh` or `npm install -g --ignore-scripts @earendil-works/pi-coding-agent`, sign in to a provider or set its API key, and confirm with `pi auth check --provider <name>`). See [docs/INSTRUCTIONS_FOR_PI.md](docs/INSTRUCTIONS_FOR_PI.md).
- Optional: Node.js to rebuild the dashboard (without it, the install needs a dashboard that was built before: `src/Armada.Dashboard/dist` is not in the repository).

### Install

```bash
git clone https://github.com/jchristn/armada.git
cd armada
./scripts/macos/install.sh      # Linux: ./scripts/linux/install.sh   Windows: scripts\windows\install.bat
```

On WSL, use `scripts/wsl2/` (WSL 2) or `scripts/wsl/` (WSL 1). They have the same script names as `scripts/linux/` and fix what breaks under WSL: Windows `dotnet`/`node`/`claude` shims on the PATH, `~/.dotnet/tools` missing from the PATH, CRLF checkouts, and (WSL 2) an Admiral on Windows that is not reachable at `localhost`.

**Native libraries on Linux and WSL.** Building never loads these, so a missing one only shows when a program starts. The install-type scripts (`install`, `reinstall`, `update`, `install-startup`, `update-startup`) install what is missing themselves, with `sudo apt-get install -y` (or `dnf install -y`): ICU always, plus `xclip` for the TUI's clipboard and, on WSL, `wslu xdg-utils` for opening links. Set `INSTALL_SYSTEM_PACKAGES=0` to have them only list the packages (they still stop when ICU is missing). The `run-*` scripts only check, with `ldconfig`, and print the command:

- .NET itself needs ICU. Without it `dotnet` fails with "Couldn't find a valid ICU package installed on the system": `sudo apt install libicu-dev` (or the `libicuNN` package; Fedora: `sudo dnf install libicu`). The Admiral server needs nothing else.
- Harbor (an Avalonia desktop app) needs the X11 client libraries. WSLg supplies only the display, and the stock WSL images lack them, so Harbor fails with "Unable to load shared library 'libICE.so.6'" (or another of these): `sudo apt install libx11-6 libice6 libsm6 libxext6 libxrandr2 libxi6 libxcursor1 libxfixes3 libfontconfig1` (Fedora: `sudo dnf install libX11 libICE libSM libXext libXrandr libXi libXcursor libXfixes fontconfig`). `run-harbor` and `run-local` stop before building when they are missing; Harbor itself prints the same command and keeps running headless.
- The terminal UI (`armada tui`) copies with `wl-copy`, `xclip` or `xsel` (`sudo apt install xclip`) and opens links with `xdg-open`; under WSL install `sudo apt install wslu xdg-utils` so links reach the Windows browser through `wslview`.

The install script builds the solution, deploys the dashboard, and installs the `armada` CLI as a global .NET tool. Prebuilt installers and Docker images are listed under [Deployment](#deployment).

#### Behind an enterprise proxy or firewall

TLS-inspecting proxies make the dashboard's npm build fail with `SELF_SIGNED_CERT_IN_CHAIN`. Add `--insecure` (alias `-k` or `--no-strict-ssl`) to any install, update, reinstall, publish, mcp, or task script, for example `./scripts/linux/install.sh --insecure` or `scripts\windows\install.bat net10.0 --insecure` (framework first). The flag sets `NODE_TLS_REJECT_UNAUTHORIZED=0` and `npm_config_strict_ssl=false` for that run and propagates to every sub-script. It affects only npm and Node: `dotnet` and NuGet use the OS certificate store, so if `dotnet restore` also fails on certificates, an administrator must install the proxy's root CA. To avoid passing the flag each time, set `NODE_TLS_REJECT_UNAUTHORIZED=0` in your shell or run `npm config set strict-ssl false` once.

### Start and Sign In

```bash
armada server start   # names the file with the first password
armada login          # admin@armada, and the password from ~/.armada/first-sign-in.txt
```

On first boot, Armada creates a default tenant and its administrator, `admin@armada`. No password or token is known in advance:

- The Admiral generates the password, prints it once, and keeps it in `first-sign-in.txt` in the data directory (`~/.armada` by default, readable only by you) until somebody signs in with it. The sign-in of the TUI and of the phone app says where the file is.
- With `ARMADA_INITIAL_ADMIN_PASSWORD` set (8 or more characters), it uses that one and prints nothing. Use it for Docker and other headless installs.

`armada login` signs the CLI and the TUI in; the session is kept in the OS keychain. A program gets a token of its own with `armada token create --name my-script`, which asks for your password and shows the token once. An administrator who lost the password, and whom nobody else can help, runs `armada server reset-admin` on the Admiral's computer. See [OPERATIONS.md](docs/OPERATIONS.md#when-the-only-administrator-lost-the-password).

A headless installation that nobody signs in to can redeem one enrollment code for its first token: set `ARMADA_ENROLLMENT_CODE` (for example from `openssl rand -hex 24`) for the Admiral, and run `armada token enroll --redeem`.

### Your First Executive's Answer

In the dashboard, open `http://localhost:7890/dashboard` and sign in. On an empty Armada the setup wizard opens by itself: it creates a fleet, registers a repository, creates a captain, and ends with your executive's first answer. No repository yet? Choose **No Repository Yet** on the Vessel step: the first question then needs no repository, and you add one later under Vessels. The TUI (`armada tui`) and the phone have the same wizard.

From the terminal:

```bash
armada executive say CEO "What is running, and what did the last mission change?" --follow
```

The CEO is the executive every installation starts with. It reads without asking. What it wants to change comes to you as a proposal: `armada inbox` lists what waits, and `armada inbox answer <id> approve` or `deny` answers it. The same conversation is open under **Executives** at `http://localhost:7890/dashboard/executives` and in `armada tui`. To give a product an executive of its own, see [Organizations of agents](#organizations-of-agents).

### Your First Dispatch

You can also hand work to agents yourself, as in 1.x:

```bash
cd your-project
armada go "Add input validation to the signup form"
armada watch   # live progress
```

`armada go` detects your runtime, registers the current repository as a vessel, creates a captain, provisions a worktree, and dispatches. With the default landing mode (`MergeAndPush`), finished work is merged into your checkout's default branch and pushed. Pass `--landing-mode PullRequest` to open a pull request instead, or `--landing-mode None` to leave the branch for you to review.

To let Claude Code (or Codex, Gemini, Cursor, Mux, OpenCode, pi, Antigravity) drive Armada, run `armada login` and then `armada mcp install`. See [MCP Integration](#mcp-integration). For a longer walkthrough, see the [Getting Started Guide](GETTING_STARTED.md); to onboard many repositories through an agent, see [FAST_TRACK_SETUP.md](FAST_TRACK_SETUP.md).

### Planning Before Dispatch

To work out a plan first, open a conversation on the vessel: **Plan** on a vessel's Workspace, **Plan This** on a backlog item, or **Plan Hotfix** on an incident opens one with the planning prompt as a draft. Talk it through with an executive or any employee, then dispatch from the conversation. 2.0.0 replaced planning sessions with these conversations; `/planning` and `/planning/{id}` redirect.

- A conversation on a vessel reads the code in a reading dock: a checkout of the vessel made at its first turn, on the Admiral or on the Harbor that serves the vessel. Nothing lands from it; it is removed when the conversation is archived or deleted, or after `conversations.readingDockIdleMinutes` (120) idle minutes.
- Each turn shows Markdown replies, live tool calls, and a Stop button.

### Running Agents Safely

Captains run as CLI agents with your account's permissions, and by default with their auto-approve flags (Claude Code `--dangerously-skip-permissions`, Codex `--sandbox workspace-write`, or `--dangerously-bypass-approvals-and-sandbox` on Windows, Gemini `--approval-mode yolo`, Cursor `--force`, Mux `--yolo`, OpenCode `--auto`, pi by default since it never prompts), so they can read, write, and execute without confirmation. To run a captain or an employee without them, set its **CLI tool permissions** to Refuse (MCP `set_captain_cli_permission_policy` or `set_employee_cli_permission_policy`); the runtime then uses its safer mode (for example Claude Code `--permission-mode acceptEdits`, Codex `--sandbox workspace-write`, pi `--exclude-tools bash,powershell`).

Which of a captain's own tools may run is set by the CLI tool permission policy of the employee, or of the captain it runs on: `Refuse`, `ApproveInArmada` (permission prompts become approval cards in the conversation and in Needs You, on every client, with remembered allow and deny rules; available for Claude Code, Mux 1.5.0 or later, pi (through Armada's pi permission gate extension), and `ApiEndpoint` captains), or `Bypass`. See [CLI tool permissions](docs/CAPTAINS.md#cli-tool-permissions) and the `Permissions` settings.

Run Armada under a dedicated account, keep it on localhost unless you need remote access (then follow [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md): a non-default admin password, TLS in front, and one bearer token per user or machine), and review `audit.command` events for commands run through workspace exec, fleet actions, and check runs. A command that a person chooses on a host (a Harbor probe, a workspace command, a check with a command override, a fleet action that runs a command) needs a signed-in person who gives the password again. It is refused to tokens and through the Proxy. See [Running agents safely](docs/SECURITY_REVIEW.md#running-agents-safely) and [SECURITY.md](SECURITY.md).

---

## How It Works

### Architecture

The Admiral is the one long-running server. Every surface talks to it; it launches captains (directly in Local mode, or through a Harbor) and owns the database.

```mermaid
flowchart LR
    subgraph surfaces["Surfaces"]
        dash["Web dashboard<br/>/dashboard"]
        tui["armada tui"]
        cli["armada CLI"]
        mobile["Mobile app<br/>iOS and Android"]
        mcpc["MCP clients<br/>Claude Code, Codex, ..."]
        rest["Scripts and REST clients"]
    end

    proxy["Armada.Proxy<br/>remote portal and relay"]

    subgraph admiral["Admiral (Armada.Server)"]
        api["REST API and WebSocket<br/>port 7890"]
        mcp["MCP server<br/>port 7891"]
        orch["Orchestration<br/>pipelines, routing, landing,<br/>merge queue, recovery"]
        db[("Database<br/>SQLite, PostgreSQL")]
        apicap["ApiEndpoint captains<br/>in-process"]
    end

    endpoints["Model endpoints<br/>Ollama, OpenAI, Anthropic,<br/>Bedrock, ..."]
    harbor["Harbor<br/>host runner, split mode"]
    captains["CLI captains<br/>Claude Code, Codex, Gemini,<br/>Antigravity, Cursor, Mux, OpenCode, pi"]
    docks["Docks<br/>one git worktree per mission"]
    repos[("Vessels<br/>your git repositories")]

    dash --> api
    tui --> api
    cli --> api
    rest --> api
    mobile --> api
    mcpc --> mcp
    mobile -. "when away" .-> proxy
    admiral -. "outbound tunnel" .-> proxy
    api --- orch
    mcp --- orch
    orch --- db
    orch -- "Local mode" --> captains
    harbor -. "outbound link" .-> api
    harbor -- "Split mode" --> captains
    orch --- apicap
    apicap --> endpoints
    captains --> docks
    docks --> repos
    captains -. "call home" .-> mcp
```

- **Local mode (default):** the Admiral launches captain processes as children on its own machine.
- **Split mode (experimental):** a Harbor opens an outbound link to the Admiral and runs host work there. See [Harbor](#harbor-run-agents-on-your-machine) for what runs on a Harbor today.
- **Remote access:** each Admiral opens an outbound tunnel to Armada.Proxy, so remote browsers and the mobile app can reach it without exposing the Admiral. Alternatively, expose the Admiral directly ([docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md)).
- **Captains call home:** every mission and every conversation turn gets its own run token, which stops working when the run ends, so agents can read and update Armada as themselves and never as an administrator.

### Mission lifecycle

```mermaid
flowchart TD
    dispatch["Dispatch<br/>armada go, dashboard, executives, MCP, REST"]
    resolve["Resolve pipeline<br/>dispatch, then vessel, then fleet, then WorkerOnly"]
    create["Create voyage and missions<br/>one mission per task per stage: Pending"]
    assign["Assign a captain<br/>preferred captain, employee, tier, Harbor routing"]
    dock["Provision dock<br/>git worktree on the mission branch"]
    work["Captain works: InProgress<br/>logs, progress, heartbeat"]
    stall["Stall recovery<br/>repair dock and relaunch,<br/>up to MaxRecoveryAttempts"]
    produced["WorkProduced"]
    gate{"Stage has a<br/>review gate?"}
    review["Review<br/>approve, request changes, or deny"]
    more{"More stages?"}
    handoff["Hand off to next employee<br/>same branch, prior output and diff"]
    landing{"Landing mode"}
    merge["LocalMerge or MergeAndPush<br/>merge into your working directory,<br/>then push for MergeAndPush"]
    pr["PullRequest<br/>PullRequestOpen until merged"]
    queue["MergeQueue<br/>merge, test, land one at a time"]
    none["None<br/>stays WorkProduced, branch kept"]
    complete["Complete"]
    landfail["LandingFailed"]
    failed["Failed<br/>with a typed FailureKind"]
    rescue["Bounded rescue mission<br/>for compile, test, landing,<br/>timeout, and crash failures"]

    dispatch --> resolve --> create --> assign --> dock --> work
    work -- "no output" --> stall --> work
    work -- "agent exits with work" --> produced
    work -- "error" --> failed
    produced --> gate
    gate -- "yes" --> review
    gate -- "no" --> more
    review -- "approve" --> more
    review -- "rework" --> work
    review -- "deny, FailPipeline" --> failed
    more -- "yes" --> handoff --> assign
    more -- "no" --> landing
    landing --> merge
    landing --> pr
    landing --> queue
    landing --> none
    merge --> complete
    pr --> complete
    queue --> complete
    merge -- "conflict or push failure" --> landfail
    queue -- "conflict or test failure" --> landfail
    failed --> rescue
    landfail --> rescue
```

1. **You choose the entry point.** `armada go`, the Dispatch page, a conversation, MCP, or REST.
2. **The Admiral resolves the pipeline** (dispatch parameter, then vessel default, then fleet default, then `WorkerOnly`) and creates one mission per task per stage, chained so each stage waits for the previous one.
3. **Missions are assigned** to an idle captain: the preferred captain when one was chosen, otherwise any captain allowed to serve the employee at or above the fallback tier. A Pending mission shows why it is waiting.
4. **Each mission gets a dock**, a git worktree on its own branch, and the captain runs with the mission prompt, vessel context, playbooks, and (for later stages) the prior stage's output and diff.
5. **Review gates** pause a stage in `Review` until someone approves, asks for more work, or denies. Approving the last stage continues to landing.
6. **Landing** follows the landing mode resolved from the voyage, then the vessel, then the global default (`MergeAndPush`). See [docs/MERGING.md](docs/MERGING.md#landing-mode).
7. **A Plan stage** can fan out into several Build missions, each on a fresh branch.

### Parallel Tasks

Each `--task` becomes its own mission, and Armada can assign them to different agents. The prompt becomes the voyage title. Without `--task` the whole prompt is one mission; Armada does not split prompts on semicolons or list numbering.

```bash
armada go "API hardening" --task "Add rate limiting" --task "Add request logging" --task "Add input validation"
armada go "Auth" -t "Add auth middleware" -t "Add login endpoint" -t "Add token validation"
```

### Auto-Recovery

Armada recovers from these kinds of trouble without you:

- **Stalled captains.** When a captain produces no output for `StallThresholdMinutes` (10), the Admiral repairs the dock and relaunches the agent in it, up to `MaxRecoveryAttempts` times (default 3). A mission that runs past `MaxMissionRuntimeMinutes` (240) is failed as a runaway.
- **Endpoint and handoff trouble.** A transient model failure resumes the captain in place after a backoff, and keeps resuming through an outage for `TransientOutageGraceMinutes` (10) before the mission fails as `Infra`; three endpoint-level failures in a row pause new work to that endpoint for two minutes, and an endpoint that failed a recent health check gets no new missions. A Build stage that ends with no commit and no completion line is re-dispatched rather than handed off. A captain that keeps failing is excluded or quarantined instead of being picked again. A Judge or Plan stage whose output breaks its contract gets one repair turn. Every work stage is built and tested before it hands off, whatever runtime ran it, and the next stage starts from the exact commit that passed. API captains compact their context before it overflows. A verifier that cannot verify reports `BLOCKED` instead of passing. See [docs/CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md).
- **Restarts and lost processes.** After an Admiral restart, in-flight missions are reconciled with their captains instead of being abandoned, and a Harbor that was killed reaps the agents it launched when it comes back. A mission that was cancelled is never revived by a late status write.
- **Failed stages.** When a pipeline stage fails, the stages waiting on it are cancelled by default; set `BlockDependentsOfFailedStages` to show them as Blocked until the failed stage is restarted.
- **Mechanical failures.** A mission that failed with a compile error, failing tests, a landing conflict, a timeout, or a crash opens an incident, and Armada dispatches a bounded rescue mission for it, up to `MaxMissionRecoveryAttempts` (default 2, maximum 5, 0 disables). Failures that need judgment (scope, Judge verdicts, environment problems) are left for a person.

---

## Components and Concepts

| Term | Plain language | What it is |
|------|---------------|-------------|
| **Admiral** | Coordinator | The server process (`Armada.Server`): REST API and WebSocket (built on [Watson](https://github.com/dotnet/WatsonWebserver)), the MCP server (built on [Voltaic](https://github.com/jchristn/voltaic)), the embedded dashboard, and the orchestration logic. It owns the database. The CLI starts it when needed. |
| **Captain** | Agent | A worker agent backed by a runtime (`Armada.Runtimes`): a CLI runtime (Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, Pi, Custom) or an in-process `ApiEndpoint` runtime. Has a model, an optional capability tier, and allowed duties. |
| **Fleet** | Group of repos | A named group of vessels. A default fleet is created automatically. |
| **Vessel** | Repository | A git repository registered with Armada, with its own default pipeline, landing mode, project context, style guide, and model-maintained notes. |
| **Mission** | Task | One atomic unit of work, assigned to one captain, targeting one vessel. |
| **Voyage** | Batch | A group of related missions dispatched together. |
| **Dock** | Worktree | The git worktree provisioned for a mission so its work stays isolated on its own branch. A dock lives on one host's filesystem. |
| **Finding** | Feedback | A defect one employee raises about another's work. Its addressee answers, and its author checks the answer. |
| **Employee** | Role | A named member of the organization (Software Engineer, Principal Architect, Code Reviewer, or one you hire) with a prompt, duties, a manager and limits. |
| **Pipeline** | Workflow | An ordered sequence of employee stages, set per fleet or vessel and overridable per dispatch. |
| **Prompt Template** | Instructions | A user-editable template; every prompt Armada sends is template-driven with `{Placeholder}` parameters. |
| **Playbook** | Reusable guidance | A markdown document attached to missions at dispatch time. |
| **Workflow Profile** | Delivery recipe | Vessel- or fleet-scoped commands for build, test, package, deploy, rollback, and verify. |
| **Check Run** | Structured validation | A durable record of a build, test, deploy, or verification run, with logs and artifacts. |
| **Harbor** | Host runner | A tray app (`Armada.Harbor`) that runs captains, git, and worktrees on a developer machine and dials out to the Admiral (split mode). |

`armada` (`Armada.Helm`) is the CLI, a thin HTTP client to the Admiral. `armada tui` (`Armada.Tui`) is the terminal UI and uses `Armada.Client`, the typed .NET client. For mission scheduling and assignment details, see [docs/SCHEDULING.md](docs/SCHEDULING.md).

---

<a id="ask-armada"></a>

## Executives

An [executive](docs/EXECUTIVES.md) is an employee you talk to. The CEO is the one every tenant starts with, and you [create others](#organizations-of-agents) when a product or a team needs its own. You find them under **Executives** in the dashboard (`http://localhost:7890/dashboard/executives`), in the TUI (`armada tui`), in the mobile app, and with `armada executive say`. All of them work on the same server-side conversations, so you can start in the browser and continue in a terminal or on your phone.

**Conversations.** Create one by typing (it is named after your first message), or press `n` in the TUI list. Search, rename, pin, summarize, archive, and delete; unread counts and a "working" marker show activity. A conversation is private to the user who created it unless they turn on **Shared** (another user, even an admin, gets 404), but the work it starts is ordinary tenant work visible on the normal pages. Idle conversations are archived after 90 days (pinned ones never); see [data retention](docs/UPGRADING.md#data-retention).

**The captain.** Each conversation has a captain that answers in plain language and calls Armada's MCP tools for you through the turn's run token. Pick it in the conversation header (in the TUI, press `Esc` to leave the message box, then `c`). Choose **No captain (quick actions only)** to use the conversation only for quick actions. The captain must run on a runtime that can hold a call for approval; Antigravity and `Custom` captains cannot answer a conversation. See [docs/CAPTAINS.md](docs/CAPTAINS.md) for per-runtime details.

**What you can do**

- **Ask about fleet state.** "What is running?", "Any failures since yesterday?", "Which vessels fail health?" Read-only tools run without asking.
- **Propose work.** Dispatch a voyage, restart a mission, run a fleet action, evaluate health, import repositories. Anything that changes state and that the executive holds no [authority](docs/AUTHORITY.md) for becomes a **proposal** with the tool, a summary, and the exact arguments. It waits until somebody answers it.
- **Approve or deny.** Approve runs the stored call as you, through the same handler and permission checks as a direct call. In the TUI, `a` approves and `r` denies; `Ctrl+A` opens **Needs You** with only the decisions (proposals, CLI permission requests, mission reviews, deployment approvals, failed landings, stalled captains).
- **Quick actions.** Type `/`: `/dispatch`, `/fleet-action`, `/status`, `/health`, and `/import`. Submitting the form is the confirmation. They work without a captain.
- **Let the executive act by itself.** Give it an authority, such as dispatching to one vessel, on its page or with **approve and allow from now on**. What its authority covers runs without a proposal.
- **Track work to landing.** Whatever a conversation starts appears as a live **work card** through captain assignment, pipeline stage, checks, merge queue, pull request, and landing, with progress updates at each milestone.

```
You:      What failed overnight on my-api?
claude-1: One mission failed: "Add request logging" (msn_...) on my-api. The Code
          Reviewer returned FAIL: the new middleware is not registered in Program.cs.
You:      Restart it, and also dispatch a voyage to add rate limiting to the
          public endpoints.
          [Proposal] restart_mission  { "missionId": "msn_..." }       Approve | Deny
          [Proposal] dispatch  "Rate limiting" on my-api, 1 mission    Approve | Deny
You:      (approves both)
Armada:   Started: "Rate limiting" (vyg_...) - mission assigned to claude-2.
          [Work card] Rate limiting  InProgress  Build -> Judge  ....
Armada:   Mission "Add request logging" landed on main.
Armada:   "Rate limiting" finished: 1 of 1 missions landed.
```

Executives, their offices and settings are in [docs/EXECUTIVES.md](docs/EXECUTIVES.md), what they may do without asking in [docs/AUTHORITY.md](docs/AUTHORITY.md), how to stop them in [docs/FREEZES.md](docs/FREEZES.md), and the limits that stop them by themselves in [docs/GUARDS.md](docs/GUARDS.md); TUI keys are in [docs/TUI.md](docs/TUI.md#executives).

---

## Black box: why did it fail, and what now?

When a mission or voyage fails, for any reason (dispatch, execution, completion gates, review, handoff, landing, the merge queue, recovery, voyage settlement), Armada writes a **black box entry** at the moment of failure, before anything can erase the evidence. Restarting or rescuing the mission later never deletes it; each attempt keeps its own entry.

**What an entry contains**

- **Which** mission and voyage failed, on which vessel, captain, dock and host.
- **Where** it failed: phase and step (for example `Landing / DirtyCheckout`), host (Admiral or a Harbor), the code site and the Armada build.
- **How** it failed: the exception, exit code, failing command and its output, or the git operation and its error.
- **Status** before and after, and the status timeline.
- **Why**: findings from a versioned rule catalog, each with a rule id, confidence and the evidence it rests on, and a triage verdict: your configuration (`UserConfig`), the mission brief (`MissionBrief`), a `Transient` condition, an `ArmadaDefect`, or something `External`.
- **Conflicts**: the missions that landed on the target since this one started and touched the same files (found by commit trailer), the conflicted files and the directories they cluster in.
- **Configuration** in effect, with where each value came from, and what would have prevented the failure.
- **What Armada could change**, with source pointers. For failures in Armada's own handoff and landing the black box is biased toward Armada: it assumes Armada could have been more resilient, says whether Armada could have healed the failure by itself, and writes the Armada change, with the test that would have caught it, as a mission brief (see [Resilience bias](docs/BLACKBOX.md#11-resilience-bias)).
- **Recovery paths**, ranked, each step with its MCP call, REST request and CLI command.
- Bounded, redacted **evidence**: agent output, the diff, the mission log tail, check output, `git status` of the worktree and target, the target commits and the events.

**Three ways to get the FIX THIS brief** (paste it into any coding agent and say "FIX THIS"):

1. The dashboard black box panel on the mission page: **Copy Markdown**.
2. The terminal: `armada blackbox show <id> --brief | pbcopy`. Over REST: `curl -s -H "Authorization: Bearer $TOKEN" http://localhost:7890/api/v1/missions/<id>/blackbox/brief | pbcopy`.
3. MCP: `get_blackbox {"missionId": "<id>"}` for the 2 KB summary, or `{"missionId": "<id>", "format": "brief"}` for the brief.

The panel shows the same sections as the brief, **Copy Markdown**, **Copy JSON**, a `.zip` download, recovery buttons that dry run and then confirm, Resolve, Pin, notes, links to the conflicting missions and similar failures, and **Ask an executive about this failure**. The **Black Box** tab on the Missions page lists every entry with filters, fingerprints, hotspots and retention (with a garbage collection preview), and server settings choose the storage target and retention. The VS Code extension (`src/Armada.VSCode`) and the mobile app show the same entry. The TUI has a Failure tab on mission and voyage screens and a Black Box tab on the Missions screen (`g b`), and the CLI has the `armada blackbox` commands.

Over MCP, an agent can take "Review the black box for mission msn_x and fix it" end to end: read the summary, read the sections and evidence it needs, dry run a recorded recovery path, confirm it with the token, and resolve the entry. It can only run actions recorded in the entry, each authorized as if you had called that tool, and anything that risks data loss needs an explicit acknowledgement.

Ask an executive:

```
Show me the pertinent details from the black box for mission msn_x and give me your opinion
on why it failed and what could have been done differently.
```

The captain reads the entry (read tools need no approval), answers with what happened, why, its opinion clearly labeled, and what you or Armada could change, and offers the recovery paths as proposals.

**Storage and retention**

| | Default | Options |
|---|---|---|
| Storage target | Database (BLOBs indexed by mission, voyage, vessel, captain and other ids; included in backups) | Disk, S3 and S3-compatible (AWS, Less3, MinIO), Azure Blob, Google Cloud Storage, CIFS, NFS; per-entry target, migration between targets, fallback to the database |
| Retention | 180 days (`blackBox.retention.retentionDays`; 0 keeps forever), resolved entries 30 days, the latest entry of each mission kept | Per-vessel override, pinning, 1000 entries per vessel, 1 GB total, garbage collection every 60 minutes, manual GC, purge by filter (dry run first) |

Everything is in [docs/BLACKBOX.md](docs/BLACKBOX.md) (user guide and developer contract) and [docs/BLACKBOX_SCHEMA.md](docs/BLACKBOX_SCHEMA.md) (the record schema for consumers).

---

## Pipelines

Pipelines run work through explicit stages instead of treating every task as one agent session. Each stage is defined by a **duty** (Plan, Build, Test, Judge and so on) and carried out by the **employee** that holds it, each with its own prompt template.

### Built-in Employees

| Employee | Duty | What it does |
|---------|------|-------------|
| **Product Manager** | Specify | Clarifies the user outcome and turns the request into durable requirements before design starts |
| **Principal Architect** | Plan | Reads the codebase and decomposes a goal into concrete missions with file lists and dependency ordering |
| **Software Engineer** | Build | Writes code. The default; this is what you get without a pipeline |
| **UX Designer** | ReviewUsability | Improves usability, edge-case experience, and consistency with the surrounding product |
| **QA Engineer** | Test | Receives the Software Engineer's diff, finds gaps in coverage, and writes tests |
| **Code Quality Engineer** | Lint | Checks changed code and docs for style and correctness, fixes clear in-scope violations, and flags the rest |
| **Code Reviewer** | Judge | Checks the diff against the original mission for completeness, correctness, scope, and style, and returns a verdict |
| **Technical Writer** | Record, Document | Distills durable memories from the voyage into the vessel context and the memory store, as a non-gating final stage. Writes and updates documentation when a mission asks for it |
| **Security Engineer** | SecurityReview | Reviews for security defects and reports findings, exploit paths and fixes. Changes nothing and decides no landing |
| **Researcher** | Research | Answers a question with a report and its sources |
| **Triager** | Triage | Sorts an incoming item: priority, duplicates and who should take it |
| **Release Engineer** | Release | Prepares releases and publishes what another employee verified, once a person allows it |
| **DevOps Engineer** | Operate | Builds and pushes images, deploys, operates servers and runs scripts. A failed run waits for a person |

They report to an Engineering Manager, a VP Engineering and a VP Product below the CEO: [the company structure](docs/EMPLOYEES.md#the-company-structure). The seeded pipeline stages still store the employees' 1.x names (Worker, Architect, TestEngineer, Linter, Judge, UsabilityEngineer, Recorder), and those names keep working everywhere: each resolves to the built-in employee that holds the duty.

Every working employee is also told to recall the vessel's existing memory (the `search_memory` MCP tool and the vessel context) before it starts.

### Built-in Pipelines

| Pipeline | Stages (duties) | When to use |
|----------|--------|------------|
| **WorkerOnly** | Build | Quick fixes; the system fallback |
| **Reviewed** | Build -> Judge | Normal development |
| **Tested** | Build -> Test -> Judge | When you need coverage |
| **Recorded** | Build -> Record | Capture durable memories from the work |
| **FullPipeline** | Specify -> Plan -> Build -> ReviewUsability -> Test -> Lint -> Judge -> Record | Big features, unfamiliar codebases |

The built-in pipelines run unattended: a Judge that does not PASS fails the pipeline and nothing lands. Turn on a stage's human review gate (`RequiresReview`) to have its mission wait in `Review` until someone resolves it from the mission page or Needs You, on any client. Approve continues; More Work Required sends the stage back with your feedback; Deny retries the stage, or fails the pipeline for a Judge stage. See [Review Gates](docs/PIPELINES.md#review-gates).

### Pipeline Resolution

| Priority | Source | How to set |
|----------|--------|-----------|
| 1 (highest) | Dispatch parameter | The Pipeline field on the Dispatch page or `/dispatch` form, or `pipeline` / `pipelineId` in REST and MCP dispatch calls |
| 2 | Vessel default | Set on the repository in the dashboard or via API |
| 3 | Fleet default | Applies to all repositories in the fleet unless overridden |
| 4 (lowest) | System fallback | WorkerOnly |

### Employee Captain Priorities

Define an ordered hierarchy of preferred captain classes on each employee, matching runtime, model, Mux endpoint, and minimum capability tier. Configure whether busy classes permit lower priorities or wait for the first choice, and whether an exhausted hierarchy waits or allows any eligible captain. Pipelines and the missions a Plan stage generates use the same routing. Existing employees retain their default-captain behavior until a hierarchy is configured. See [Captain routing](docs/CAPTAIN_ROUTING.md) for setup and examples. Build recovery also works in Build -> Judge pipelines without a Plan stage: rejected reworks with unchanged commits switch captain early, recovery attempts remain bounded, and an independent captain is preferred for the review (set `ExcludeReviewAuthorsFromJudge` to forbid the implementation captain from reviewing its own work). API captains reject incomplete terminal responses and log inference finish reasons and usage for diagnosis.

### Multiple logins per harness

Three Claude subscriptions used to mean three Claude Code captains all running as whichever account the machine was
signed into, and a five-hour limit on one of them stopped all three. Runtime logins fix that. A login is one vendor
account for one harness on one host: a directory the CLI keeps its sign-in in (for example
`~/.armada/logins/rlg_...`), or an API key that stays on that host. Bind a captain to a login and it runs as that
account, and the launch record names the account it ran as. A usage limit cools down only the captains on that login,
and the other two keep working.

Logins work for Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, pi and Mux, on the Admiral host and on
every Harbor, on macOS, Windows and Linux. Armada never drives the vendor's sign-in: it creates the directory, shows
the exact command for the host's shell, and verifies the result. Tokens and keychain items stay where the CLI keeps
them and never reach the Admiral's database.

Logins also give dispatch something to choose between. A mission, a voyage assignment, an employee priority or a
pipeline stage can ask for a specific captain, any captain on one login, any captain of a runtime, or the captain
whose login has the most remaining allowance ("lowest usage"), measured per account by its binding window. A Judge
stage set to "lowest usage Codex" lands on whichever Codex account has the most headroom right now. A captain with no
login runs as whoever is signed in on its host. See [Runtime logins](docs/RUNTIME_LOGINS.md) for setup and
[Captain routing](docs/CAPTAIN_ROUTING.md) for targets and precedence.

### Custom Employees and Pipelines

The built-ins are starting points. Create your own employees and compose them into pipelines (MCP tool calls shown):

```bash
# Create a security auditor employee with custom instructions
create_prompt_template name=employee.security_auditor category=employee content="Review for OWASP vulnerabilities..."
create_employee name=SecurityAuditor duties='["Judge"]' promptTemplateName=employee.security_auditor

# Build a pipeline that includes security review
create_pipeline name=SecureRelease stages='[{"employeeName":"Software Engineer"},{"employeeName":"SecurityAuditor"},{"employeeName":"Code Reviewer"}]'
```

Every prompt Armada sends is backed by an editable template, and the dashboard has a template editor with a parameter reference. Use the same approach for a PerformanceAnalyst, MigrationPlanner, DocsWriter, ReleaseManager, or any internal role. For the full reference, see [docs/PIPELINES.md](docs/PIPELINES.md) and [docs/EMPLOYEES_GUIDE.md](docs/EMPLOYEES_GUIDE.md).

### Employee Prompts and Handoffs

Default employee guidance requires explicit evidence, tool limitations, self-contained planned missions, executable acceptance checks, and actionable reviewer/test handoffs. A default you have not edited is updated at startup; one you customized stays as it is.

## Playbooks

Playbooks are tenant-scoped markdown instruction documents that you manage in the dashboard (`Configuration > Playbooks`) or CLI (`armada playbook ...`) and attach to work at dispatch time.

- Select any number of playbooks for a voyage or mission, each with a delivery mode: `InlineFullContent`, `InstructionWithReference`, or `AttachIntoWorktree`.
- Armada snapshots the exact content, filename, order, and delivery mode used for each mission, so later edits do not change historical context.
- File-based delivery gives the agent readable files without polluting repository history.

Use them for architecture rules, coding standards, migration checklists, release procedures, or security requirements that should travel with the work.

---

## Agent Memory

When included in a pipeline, the Technical Writer writes durable **memory** that survives across sessions: episodic (what happened), semantic (standalone facts), and procedural (how-to) records with provenance, tags, and a salience used to order recall. Manage it over MCP (`search_memory`, `create_memory`, `update_memory`, `delete_memory`), REST (`/api/v1/memories`), or the dashboard under `Configuration > Memory`.

---

## Terminal UI

`armada tui` is the dashboard in a terminal: the same Admiral, REST API, and WebSocket, for people who live in a shell, work over SSH, or have no browser. It ships inside the `armada` CLI.

```
armada tui                                 # last profile, or the local Admiral
armada tui --server http://127.0.0.1:7890  # a specific server (saved as a profile)
armada tui --profile work --route /missions
```

Every dashboard screen opens a real TUI screen (Dashboard, Executives, Needs You, Organization, Captains and Docks, Dispatch with its Backlog tab, Missions, Voyages, Merge Queue, Fleet Actions, Delivery, Vessels, Insights, Activity, Configuration, API Explorer, Settings with its Server, Access, Security, Integrations and Diagnostics tabs). Profiles live in `~/.armada/tui.json` with tokens in the OS keychain, and are shared with `armada profile`.

| Key | Does |
|-----|------|
| `Ctrl+K` | Command palette: every screen, tab, and command; type an id (`msn_...`, `vsl_...`) to open it |
| `g` then a letter | Go to: `g a` Executives, `g h` Dashboard, `g i` Needs You, `g r` Organization, `g m` Missions, `g v` Vessels, `g c` Captains, `g d` Delivery, `g s` Settings, `g k` Settings > Security > CLI Tool Permissions |
| `Ctrl+A` | Needs You with only the decisions; `f` shows everything |
| `Ctrl+J` | Conversation dock on any screen |
| `Alt+A` | Ask about this: a new conversation about the current screen's subject |
| `F10`, `?`, `Ctrl+N` | Menu bar, help for the current screen, notification center |

Dark, Light, High contrast, and Auto themes; Unicode or ASCII icons; works from 80x24 up; no state is shown by color alone. See [docs/TUI.md](docs/TUI.md) for every screen and the full key map.

<details>
<summary>Text capture: an executive's conversation (120x40)</summary>

```
 Armada  [Default Tenant] admin@armada  [Global Admin]                                             o Offline  [bell 0]
 File  Go  View  Actions  Ask  Help                                                                            F10 Menu
+----------------------++----------------------------------------------------------------------------------------------+
|  Dashboard           || Release checklist [e]                                  Captain: claude-1 (ClaudeCode) [Esc c]|
|> Executives          || CLI tools: Inherit [Esc p]                                                                   |
|  Needs You           |+----------------------------------------------------------------------------------------------+
|- AGENTS              ||  You                                                                                   1m ago|
|   Organization       ||    What is left before we cut the 1.0 release?                                               |
|   Captains           ||                                                                                              |
|- WORK                ||  claude-1  3.8s                                                                        1m ago|
|   Dispatch           ||  Two things are open:                                                                        |
|   Missions           ||                                                                                              |
|   Fleet Actions      ||  1. Fix column widths is in progress on DemoRepo.                                            |
|   Delivery           ||  2. Broken failed its tests; I can restart it.                                               |
|   Vessels            ||                                                                                              |
|- INSIGHTS            ||  Want me to dispatch a voyage for the remaining docs work?                                   |
|   Insights           ||                                                                                              |
|   Activity           ||  You                                                                                   1m ago|
|- SETUP               ||    Yes, one mission for the README.                                                          |
|   Configuration      ||                                                                                              |
|   Settings           ||                                                                                              |
|   API Explorer       ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      ||                                                                                              |
|                      |#==============================================================================================#
|                      |#>  Message the captain, or type / for commands                                                #
|                      |#[typing]  [ ] Show thinking (Alt+T)   / Commands   Ctrl+E Editor                    Enter Send#
+----------------------+#==============================================================================================#
 Esc Leave the message box  Enter Send  Ctrl+J Newline  / Quick actions  F1 Help  Ctrl+K Palette  F10 Menu       manual
```

More captures: [login](docs/tui-screens/login-120x40.txt), [Dashboard](docs/tui-screens/home-120x40.txt), [Missions](docs/tui-screens/missions-120x40.txt), [Needs You](docs/tui-screens/approvals-120x40.txt), [Logins](docs/tui-screens/logins-120x40.txt). They are rendered from stub data by the `Tui.ReadmeFrames` test suite (`ARMADA_TUI_README_DIR=docs/tui-screens`), so the header shows Offline.

</details>

## Mobile App

Armada for iPhone, iPad, and Android phones and tablets (`src/Armada.Mobile`, Expo / React Native) is a client of the Admiral like the web dashboard: the same REST API and WebSocket, the same data, and every dashboard screen, laid out for touch.

- **Executives, Needs You, Work, and Menu tabs** on phones, with a menu drawer that lists every place; a sidebar with
  the same places and list and detail side by side on tablets.
- **Push notifications** for proposals, CLI permission requests, mission reviews, deployment approvals, failed missions and landings, stalled captains, and finished voyages. Deny from the notification; Approve opens the full request in the app.
- **Face ID, Touch ID, or fingerprint** unlock, and an optional saved password in the device keychain.
- **Connect** directly (LAN or public URL) or through Armada.Proxy, with several server profiles.
- `src/Armada.Mobile/parity.json` maps every dashboard surface to its mobile screen, and CI fails when the dashboard gains one the app does not cover.

<a href="https://apps.apple.com/us/app/armada-ai/id6840046585"><img src="assets/app-store-badge.svg" alt="Download on the App Store" height="44" /></a>

The iPhone and iPad app is on the [App Store](https://apps.apple.com/us/app/armada-ai/id6840046585). On Android, install a build from whoever builds it for your organization, or build it yourself. See [docs/MOBILE.md](docs/MOBILE.md) for installing, connecting, push setup, security, and store builds.

## Activity and Monitoring

Mission history on the dashboard shows completed and failed work over time. Activity gathers the cross-entity timeline, API requests, events, and model usage. Background task outcomes appear in Events, and the latest actionable failure appears in Needs You. Harbor Charts show jobs, concurrency, launch speed, link health, and tokens for one host.

Token Usage (under Activity in the dashboard and the mobile app, and in Harbor Charts) adds a calendar of daily token use. In the TUI, the Token Usage tab shows daily activity and `u` opens the calendar.

### Synthetic Activity for Screenshots

Populate mission, API, event, and Harbor activity charts with the [C# synthetic activity generator](docs/SYNTHETIC_ACTIVITY.md), using configurable database/API targets, density, entropy, seed, and history windows.

## Screenshots

Browse the dashboard, Harbor desktop app, and terminal UI. Expand a section to view its screenshots. The organization in them is made up; `scripts/common/start-review.sh` starts the same one on your computer ([docs/REVIEW_2.0.md](docs/REVIEW_2.0.md)).

<details>
<summary>Dashboard (11 screenshots)</summary>

### The state of the system, the latest brief and what it needs from you

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-1-dark.png">
  <img src="assets/screenshot-dashboard-1.png" alt="The state of the system, the latest brief and what it needs from you">
</picture>

### A conversation with an executive, from the request to the result

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-2-dark.png">
  <img src="assets/screenshot-dashboard-2.png" alt="A conversation with an executive, from the request to the result">
</picture>

### Needs You: a hire, a release and a dispute that wait for an answer

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-3-dark.png">
  <img src="assets/screenshot-dashboard-3.png" alt="Needs You: a hire, a release and a dispute that wait for an answer">
</picture>

### The org chart of the VP of Product organization

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-4-dark.png">
  <img src="assets/screenshot-dashboard-4.png" alt="The org chart of the VP of Product organization">
</picture>

### A release that waits for a person to approve its version

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-5-dark.png">
  <img src="assets/screenshot-dashboard-5.png" alt="A release that waits for a person to approve its version">
</picture>

### Everything that one request caused, and who worked when

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-6-dark.png">
  <img src="assets/screenshot-dashboard-6.png" alt="Everything that one request caused, and who worked when">
</picture>

### A standing order and the time between its wakes

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-7-dark.png">
  <img src="assets/screenshot-dashboard-7.png" alt="A standing order and the time between its wakes">
</picture>

### Insights: how the organization does and what it takes from you

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-8-dark.png">
  <img src="assets/screenshot-dashboard-8.png" alt="Insights: how the organization does and what it takes from you">
</picture>

### Runtime logins: who each captain runs as and how much allowance is left

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-9-dark.png">
  <img src="assets/screenshot-dashboard-9.png" alt="Runtime logins: who each captain runs as and how much allowance is left">
</picture>

### Captain selection: why a mission ran on a login

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-10-dark.png">
  <img src="assets/screenshot-dashboard-10.png" alt="Captain selection: why a mission ran on a login">
</picture>

### A finding that two employees do not agree on

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/screenshot-dashboard-11-dark.png">
  <img src="assets/screenshot-dashboard-11.png" alt="A finding that two employees do not agree on">
</picture>

</details>

<details>
<summary>Harbor desktop app (2 screenshots)</summary>

### Harbor activity and jobs over time

![Harbor activity and jobs over time](assets/screenshot-harbor-3.png)

### Harbor token usage and launch speed

![Harbor token usage and launch speed](assets/screenshot-harbor-4.png)

</details>

<details>
<summary>Terminal UI (TUI) (8 screenshots)</summary>

### The same conversation in the terminal

![The same conversation in the terminal](assets/screenshot-tui-1.png)

### Needs You in the terminal

![Needs You in the terminal](assets/screenshot-tui-2.png)

### The org chart in the terminal

![The org chart in the terminal](assets/screenshot-tui-3.png)

### Insights in the terminal

![Insights in the terminal](assets/screenshot-tui-4.png)

### Employees in the terminal

![Employees in the terminal](assets/screenshot-tui-5.png)

### A lineage in the terminal

![A lineage in the terminal](assets/screenshot-tui-6.png)

### A standing order in the terminal

![A standing order in the terminal](assets/screenshot-tui-7.png)

### An executive asks for approval

![An executive asks for approval](assets/screenshot-tui-8.png)

These are rendered at 120x40 from the demo Admiral by `scripts/tui/capture-screenshots.sh`.

</details>

---

## Working Across Many Repositories

### Onboarding Many Repositories, Fleet Actions, and Vessel Health

- **Import.** **Import repositories** on the Vessels page (or `armada vessel import --root ~/Code --dry-run`) scans directories on the Admiral host, shows every git repository it found with a status (new, already onboarded, worktree, and so on), and creates vessels only for the ones you keep. Imported vessels point at your existing checkout and never set `LocalPath`, so removing a vessel never touches your clone. Scanning is limited to `Import.AllowedRoots`. A captain can also recommend fleet groupings.
- **Vessel Health** (the Health tab, or `armada health`) grades each vessel: commits ahead of or behind the default branch, uncommitted changes, stale `armada/*` branches, outdated and vulnerable NuGet and npm packages, tests and the latest check run, CI configuration, and recent mission failures. Evaluations run every 6 hours (`RepositoryHealth.IntervalMinutes`) or on demand; a check that cannot run shows as Unknown, not healthy.
- **Fleet Actions** apply one action across many vessels: a Command action runs a shell command in each working directory and records the output; a Mission action dispatches one voyage per vessel, paced. Armada ships [25 built-in actions](docs/FLEET_ACTIONS.md#built-in-actions) for common repository tasks, including performance, cleanliness, security, and license compliance.
- **View History** (`H` in the TUI, or `armada vessel history <vessel>`) shows a commit heatmap and the commits behind it, with authors, line counts, and files changed.

See [docs/FLEET_ACTIONS.md](docs/FLEET_ACTIONS.md), [docs/VESSEL_HEALTH.md](docs/VESSEL_HEALTH.md), and the Vessel Import section of [docs/REST_API.md](docs/REST_API.md).

## Internationalization

The dashboard, TUI, mobile app and Harbor app support live language selection and locale-aware date, time, and number formatting.

- Locales: English, Spanish, Mandarin (Simplified), Mandarin (Traditional), Cantonese, Japanese, German, French, Italian, Portuguese (Brazil), Russian, Malay, Hindi, and Arabic (right to left).
- English is the reviewed locale. No native speaker has reviewed the other thirteen yet; untranslated text falls back to English.
- Language selection is available from login, setup, and the authenticated shell, and persists between sessions.

---

## Deployment

Armada runs as a local developer install, in Docker, or as a split Admiral and Harbor topology. To run the Admiral on another machine and use it from the dashboard, TUI, CLI, MCP clients, and Harbors, see [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md). Operating an install (ports, TLS, backups, retention, troubleshooting) is covered in [docs/OPERATIONS.md](docs/OPERATIONS.md).

### Deployment modes

```mermaid
flowchart LR
    subgraph local["Local mode: default, fully supported"]
        a1["Admiral"] --> c1["Captain CLIs<br/>child processes"] --> d1["Docks and<br/>your repositories"]
    end
    subgraph split["Split mode: experimental"]
        a2["Admiral<br/>in Docker or on a server"]
        h2["Harbor<br/>on a developer machine"]
        c2["Captain CLIs<br/>with your logins"]
        h2 -- "outbound authenticated link" --> a2
        h2 --> c2
    end
```

- **Local mode (default).** The Admiral and the agent processes share one machine; there is no Harbor and no link. This is the right mode for a developer running Armada where they code, and it is what every install path gives you.
- **Split mode (experimental).** The Admiral runs detached and Harbors connect to it from other hosts. Whenever a Harbor is connected, captain launches are routed to an eligible one; `requireHarborForLaunch` keeps them off the Admiral host. The `deploymentMode` setting is informational; routing also depends on connected Harbors and `requireHarborForLaunch`. See [Harbor](#harbor-run-agents-on-your-machine) for what runs on a Harbor today.

### Prebuilt installers and Docker images

Installing from source (above) is the path the project uses day to day. Each release also comes with these packages. The installers are on the [Releases page](https://github.com/jchristn/armada/releases), and the CLI is on NuGet:

| Platform | What you get |
|----------|--------------|
| Any OS with .NET | The CLI as a global tool: `dotnet tool install --global Armada` |
| Windows | Harbor `.exe` (Inno Setup), the CLI `.msi` (`armada`, `armada tui`, and the embedded Admiral; adds `armada` to PATH), and the Admiral server `.msi` (WiX) |
| macOS | `Armada Harbor.app` in a `.dmg`, the CLI `.pkg` (`/usr/local/bin/armada`, with `armada tui`), and the Admiral server `.pkg` |
| Linux | `.deb` and `.rpm` packages for the CLI, Harbor, and the server |
| Docker | Admiral, dashboard, and proxy images on Docker Hub (`jchristn77/armada-server`, `jchristn77/armada-dashboard`, `jchristn77/armada-proxy`; tags `v2.1.0` and `latest`). `docker/update.sh` or `docker/update.bat` pulls them and recreates the stack without touching its data |

Each release carries a `SHA256SUMS` file. Installers are code-signed only when the release was built with signing credentials; an unsigned Windows installer shows a SmartScreen prompt ("More info", then "Run anyway"), and an unsigned macOS app or package must be allowed once in **System Settings > Privacy & Security** ("Open Anyway"), or cleared with `xattr -dr com.apple.quarantine "/Applications/Armada Harbor.app"`. See [BUILDING_INSTALLERS.md](BUILDING_INSTALLERS.md).

### Deploy locally

The Admiral serves its REST API and dashboard on port **7890** (`http://localhost:7890/dashboard`, WebSocket at `/ws`) and MCP on port **7891** (`AdmiralPort` and `McpPort` in `~/.armada/settings.json`). On first run Armada creates the SQLite database, applies migrations, and seeds default data.

To run the server as a user-scoped background service from your checkout, use the startup scripts under `scripts/<os>/`:

| Task | Linux | macOS | Windows |
|------|-------|-------|---------|
| Publish server and dashboard only | `./scripts/linux/publish-server.sh` | `./scripts/macos/publish-server.sh` | `scripts\windows\publish-server.bat` |
| Install and register at startup | `./scripts/linux/install-startup.sh` | `./scripts/macos/install-startup.sh` | `scripts\windows\install-startup.bat` |
| Update from the current checkout | `./scripts/linux/update-startup.sh` | `./scripts/macos/update-startup.sh` | `scripts\windows\update-startup.bat` |
| Verify the running deployment | `./scripts/linux/healthcheck-server.sh` | `./scripts/macos/healthcheck-server.sh` | `scripts\windows\healthcheck-server.bat` |
| Remove the startup registration | `./scripts/linux/remove-startup.sh` | `./scripts/macos/remove-startup.sh` | `scripts\windows\remove-startup.bat` |

On WSL, run the same scripts from `scripts/wsl2/` (WSL 2) or `scripts/wsl/` (WSL 1). Their `install-startup.sh` puts a hidden launcher in the Windows Startup folder that starts the server through `wsl.exe` at Windows login (systemd units and desktop autostart entries do not run at Windows login). The earlier per-OS names (`install-systemd-user.sh` on Linux, `install-launchd-agent.sh` on macOS, `install-windows-task.bat` on Windows, and their `update-`/`remove-` partners) still work and forward to the `*-startup` scripts; see [docs/RUN_ON_STARTUP.md](docs/RUN_ON_STARTUP.md#script-names).

Every script directory (`scripts/macos`, `scripts/linux`, `scripts/wsl2`, `scripts/wsl`, `scripts/windows`) has the same set: `install`, `reinstall`, `remove`, `update`, `install-mcp`, `remove-mcp`, `install-startup`, `update-startup`, `remove-startup`, `publish-server`, `deploy-dashboard`, `healthcheck-server`, `start-armada-server`, `stop-armada-server`, `stop-repo-mcp-hosts`, `factory-reset`, `run-local`, `run-harbor`, `run-tui`, `build-server`, `build-dashboard`, `build-proxy`, `build-all`, `run-db-parity-tests`, `run-upgrade-test`, `e2e-split-mode`, `generate-api-surface`, `generate-blackbox-schema` and `generate-python-sdk`. They are `.sh` on macOS, Linux and WSL and `.bat` on Windows, where `start-armada-server`, `stop-armada-server` and `stop-repo-mcp-hosts` are PowerShell (`.ps1`). Each prints its usage with `-h` and rejects arguments it does not know. `install` fails when the `armada` tool is already installed (use `reinstall`), `reinstall` works whether or not it is installed, `remove` succeeds with "nothing to remove", and all three refuse while an Armada server is running (stop it with `stop-armada-server`). macOS also has `build-harbor-app.sh`, which builds the Harbor `.app` bundle.

These publish `Armada.Server` into `~/.armada/bin` (`%USERPROFILE%\.armada\bin` on Windows) and the dashboard into `~/.armada/dashboard`. The remove scripts unregister the startup entry but keep the published files. `scripts/<os>/run-local.sh` (or `.bat`) builds and starts the server, then runs a Harbor in the foreground for exercising the Harbor link. See [docs/RUN_ON_STARTUP.md](docs/RUN_ON_STARTUP.md).

<a id="running-locally-with-docker"></a>

### Deploy with Docker

Docker Compose runs the server (and an optional standalone dashboard) in containers, so the host does not need the .NET SDK. You need [Docker](https://docs.docker.com/get-docker/) with Compose v2.

```bash
cd docker/armada
mkdir -m 700 secrets && openssl rand -base64 32 > secrets/master.key   # once: the key that encrypts stored secrets
export ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-strong-password'        # required; 8+ characters
export ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-strong-password'
docker compose up -d       # start
docker compose down        # stop (data is kept)
```

Sign in as `admin@armada` with the password you set. The compose file requires the key file, `ARMADA_INITIAL_ADMIN_PASSWORD` and `ARMADA_GRAFANA_ADMIN_PASSWORD`. Keep a copy of the key file apart from the backups of `db/`. Observability ports bind to loopback; use an authenticated proxy or tunnel for remote access.

| Service | Port | URL | Description |
|---------|------|-----|-------------|
| `armada-server` | 7890 | `http://localhost:7890/dashboard` | REST API, WebSocket (`/ws`), dashboard |
| `armada-server` | 7891 | `http://localhost:7891/mcp` | MCP server (send a credential; the container is not loopback-bound) |
| `armada-dashboard` | 3000 | `http://localhost:3000/dashboard/` | Standalone React dashboard (nginx, proxies the API to `armada-server`) |
| `prometheus` / `loki` / `grafana` / `tempo` | loopback 9090 / 3100 / 3001 / 3200 | `http://localhost:3001` | Observability stack (Grafana login `admin` / configured password) |

Data persists under `docker/armada/` (`db/`, `logs/`) and in the volume `admiral-data`, and configuration is `docker/armada/armada.json` (restart `armada-server` after editing). `docker/armada/factory/reset.sh` (or `reset.bat`) deletes the local database and logs while keeping configuration. The compose files run the published `v2.1.0` images; to build images from source (`src/Armada.Server/Dockerfile`, `src/Armada.Dashboard/Dockerfile`, `src/Armada.Proxy/Dockerfile`) and for the volume layout, split mode, and the proxy stack, see [docs/DOCKER.md](docs/DOCKER.md).

### Deploy on Kubernetes

The hosted platform (Admiral, dashboard, proxy, onboarding service, optionally PostgreSQL) runs on Kubernetes from three folders: [`k8s/`](k8s/README.md), a Kustomize base for any cluster; [`minikube/`](minikube/README.md), an overlay for local development with `start`, `stop`, `reset` and `urls` scripts; and [`k3s/`](k3s/README.md), an overlay for a small self-hosted cluster with Traefik and `install`, `upgrade` and `backup` scripts. The Admiral always runs exactly one replica (one dispatcher, one SQLite writer), Harbors connect through the ingress over `wss://`, and Secrets come only from your own `secrets.yaml`. See [docs/KUBERNETES.md](docs/KUBERNETES.md).

```bash
cd minikube && ./start.sh        # local cluster: builds the images from this checkout and applies the overlay
```

### Harbor: run agents on your machine

A Harbor (`Armada.Harbor`, a small tray app) is the host runner for split mode. You do not need it in Local mode. It runs on the machine that has your repositories, git credentials, and agent CLI logins, dials out to the Admiral (so it works from behind NAT and against a container's published port), and executes the work the Admiral routes to it. The main window shows whether it is connected, what is running on your machine now, and recent activity. A **Status** window shows the Admiral's health and workload and the logs (Harbor's own, the jobs run on your machine, and the Admiral's when it runs on the same machine), and a **Settings** window has this machine's Harbor settings (General), where your repositories are (Repositories), and the Admiral server's settings. See [docs/HARBOR.md](docs/HARBOR.md#managing-harbor-and-armada-from-the-app).

**What runs on a Harbor today**

- **Interactive turns:** conversation turns and narrations, captain chat, and vessel context builds run on an eligible connected Harbor, using your CLI logins. Chat turns use a scratch directory the Harbor creates.
- **Missions:** the Admiral picks a Harbor that can serve the vessel before it creates the dock. The dock is a worktree of your own checkout on the Harbor's machine (set per vessel in Harbor's Repositories settings, or found by remote URL under root folders you list), or of the Harbor's own clone when you have none, under `~/.armada-harbor/docks`. Instruction files, the commit, and landing (merge into your checkout, or push and open a pull request) run there; your working tree and current branch are not touched while the mission runs. When no connected Harbor can serve the vessel, the mission waits with a reason naming what to set (`requireHarborForLaunch` on) or runs on the Admiral host. Merge-queue landing and vessel-context docks still run on the Admiral. See [docs/HARBOR.md](docs/HARBOR.md#dock-affinity-and-routing).
- `ApiEndpoint` captains always run in-process on the Admiral.

Split mode is **experimental**: the link, the Harbor REST routes and MCP tools, and the `harbor.*`, `deploymentMode`, and `requireHarborForLaunch` settings are outside the [compatibility promise](docs/COMPATIBILITY.md) and may change in a minor release.

**Install and start the Harbor**

| Platform | Install | Start at login |
|----------|---------|----------------|
| Windows | Harbor `.exe` installer (Inno Setup) | The installer registers it (`--install-startup`) |
| macOS | `Armada Harbor.app` from the `.dmg` | Run `"/Applications/Armada Harbor.app/Contents/MacOS/Armada.Harbor" --install-startup` once |
| Linux | `.deb` / `.rpm` Harbor package (`armada-harbor`) | Run `armada-harbor --install-startup` as yourself |
| From source | `scripts/<os>/run-harbor.sh` (or `scripts\windows\run-harbor.bat`); or `dotnet run --project src/Armada.Harbor` | Not registered |

**Configure it.** On first run Harbor writes `~/.armada-harbor/settings.json` (`%USERPROFILE%\.armada-harbor\settings.json` on Windows); change it in the app (**Settings > General**), which validates, backs up, and reconnects. Keys are PascalCase and case-sensitive:

| Field | Description |
|---|---|
| `ServerLinkUrl` | The Admiral's Harbor link: `ws://<admiral-host>:7890/v1.0/harbor/connect` (the Admiral port, not the MCP port). Use `wss://` behind a TLS proxy. |
| `DashboardUrl` | Opened by the app's Dashboard button. Default `http://127.0.0.1:7890/dashboard`. |
| `AccessKey` | This Harbor's Harbor token (the **Harbor token** field in Settings > General), from **Pair This Harbor...** or `armada token create --kind harbor --harbor <HarborId>`. The Harbor registers under the tenant and user who created it. A personal token is refused. |
| `Capabilities` | Runtimes and tools this host offers (for example `git`, `claude`, `codex`); used for routing. Default `["git"]`. |
| `MaxConcurrentJobs` | Jobs this Harbor accepts at once. Default 16. |
| `Name`, `HarborId`, `HeartbeatIntervalMs`, `Appearance` | Display name, id (`hbr_`), heartbeat (default 15000 ms), and window color scheme. |

**Run split mode with Docker.** `docker/armada/compose.split.yaml` runs the Admiral with `docker/armada/armada.split.json` (`deploymentMode: "Split"`, `requireHarborForLaunch: true`):

```bash
cd docker/armada
mkdir -m 700 secrets && openssl rand -base64 32 > secrets/master.key   # once: the key that encrypts stored secrets
ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-password' ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-password' docker compose -f compose.split.yaml up -d
```

Run `armada login` and `armada token create --kind harbor --harbor <HarborId>`, put the Harbor token in the Harbor's **Harbor token** field (`AccessKey`), start Harbor on the host, and check that it shows Connected on `Configuration > Harbors`. The Harbor self-registers on its first handshake. Captains launched by the Harbor call Armada's MCP server at `harbor.advertisedMcpBaseUrl`, which must be reachable from the Harbor host.

Harbors are managed over REST at `/api/v1/harbors` and over MCP (`get_harbor`, `create_harbor`, `update_harbor`, `delete_harbor`, `set_harbor_enabled`, and `enumerate` with entityType `harbors`). Routing (dock affinity, preferred Harbor, capabilities, least load) is in [docs/HARBOR.md](docs/HARBOR.md), the wire contract in [docs/HARBOR_PROTOCOL.md](docs/HARBOR_PROTOCOL.md), and troubleshooting in [docs/OPERATIONS.md](docs/OPERATIONS.md).

### Remote Access Through Armada.Proxy

`Armada.Proxy` is a portal and relay for the real Armada dashboard: each Armada instance opens an outbound tunnel to the proxy (`RemoteControl` settings), and remote browsers and the mobile app reach that instance through the proxy. Run it with `docker/proxy/compose.yaml` (port 7893) or the `jchristn77/armada-proxy` image; it refuses to start with a blank or default password, so set `ARMADA_PROXY_PASSWORD` (the same value as `RemoteControl.Password` on each instance).

In a browser: open the proxy URL, sign in with the proxy password, pick a connected deployment, and use the same React dashboard at `/dashboard` on the proxy origin (signing in to Armada if required). The proxy keeps its own routes under `/proxy-api/v1/*`, relays Armada REST at `/api/v1/*` and the WebSocket at `/ws`, and blocks some local-only administrative actions. See [docs/REMOTE_MGMT.md](docs/REMOTE_MGMT.md) and [docs/PROXY_API.md](docs/PROXY_API.md). To expose the Admiral itself instead (for the CLI, TUI, MCP clients, and Harbors on other machines), see [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md).

### Hosted Sign-up Through Armada.Onboarding

`Armada.Onboarding` is the sign-up and account service for a hosted Admiral: people sign up (with a sign-up code or openly), verify their email and get their own tenant; the portal on port 7895 then handles users, invitations, credentials, plans and Stripe billing, data export, account deletion and support cases, and staff pages for codes, accounts, support and the audit log. Build its image from `src/Armada.Onboarding/Dockerfile` and run it with the Admiral URL and a provisioning token (`armada token create --kind provisioning`) in `ARMADA_ONBOARDING_*` environment variables. See [docs/ONBOARDING.md](docs/ONBOARDING.md). Run the shared Admiral with `hostedMode` on; [docs/HOSTED_MODE.md](docs/HOSTED_MODE.md) explains what it enforces.

---

### Rebuilding Armada from the Dashboard

When Armada's own source is one of its vessels, set **Self Vessel ID** under **Settings > Server** and use **Rebuild Armada**: pick a branch, tag, or commit, and Armada builds it from a throwaway worktree into a fresh versioned slot while the current server keeps running, backs up the database, and cuts over only after a successful build. **Roll Back** reverts to the previous slot. Self-rebuild is experimental and targets configured native Windows deployments; Docker image updates are separate. See [docs/SERVER_REBUILD.md](docs/SERVER_REBUILD.md).

### Upgrading / Migration

Schema migrations run automatically at startup, and SQLite is backed up first. Upgrade 1.7.0 or later directly to 2.1.0; install 1.7.0 first, and start it once, if you are on anything older, because 2.0.0 and later refuse to start on an older database. Update each Harbor along with the Admiral. Downgrades are not supported. Backups, restores, supported paths, and the upgrade test are in [docs/UPGRADING.md](docs/UPGRADING.md), and the release-by-release notes (v0.1.0 through v2.1.0) are in [Version-by-version upgrade notes](docs/UPGRADING.md#version-by-version-upgrade-notes). Every change is in [CHANGELOG.md](CHANGELOG.md).

---

## CLI Reference

The `armada` CLI is a thin HTTP client to the Admiral. Run `armada` (or `armada help`) for the grouped command menu, and `armada <command> --help` for per-command help. All commands accept names or IDs.

```
armada go <prompt>           Quick dispatch (infers repo from current directory; --task, --vessel, --landing-mode)
armada status [--all]        Status for the current repo, or across all repos
armada watch                 Live status with notifications
armada log <captain> [-f]    Tail (or follow) an agent's output
armada diff [mission]        Show a mission's diff
armada inbox                 Items waiting on you (Needs You)
armada health                Vessel health [--status Fail] [--fleet <id>] [--evaluate]
armada doctor                System health check (--upgrade-check: what the upgrade to 2.0 would do)
armada tui                   Terminal UI (the dashboard in a terminal)

armada login|logout|whoami                       Sign in, sign out, who is signed in
armada token    list|create|rotate|revoke        Tokens for programs
armada executive list|create|say|show            Executives and their conversations
armada employee list|hire|show|retune|retire     Employees
armada mission  list|create|show|cancel|restart|retry
armada voyage   list|create|show|cancel|retry
armada backlog  list|show|create|update|delete|reorder
armada playbook list|add|show|remove
armada vessel   list|add|remove|import|history
armada captain  list|add|update|stop|remove
armada freeze   tenant|server|employee|subtree|lineage|list
armada unfreeze <freeze>                         Release a freeze
armada lineage  list|show                        What one piece of work caused
armada fleet    list|add|remove
armada action   list|run|status|cancel           Fleet actions

armada server   start|status|stop|restart
armada config   show|set|init
armada mcp      install|remove|stdio
armada profile  list|add|use|remove              Saved remote Admirals, shared with armada tui
armada reset                                     Danger zone: reset all Armada data
```

Commands that talk to the Admiral accept `--server <url>`, `--token <bearer>`, and `--profile <name>` (or `ARMADA_SERVER_URL` and `ARMADA_TOKEN`, or the active profile) to act on an Admiral on another machine; `server start`, `reset`, `config set`, and `config init` refuse a remote target. See [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md#9-cli-command-reference-for-remote-targets). Locally, the CLI talks to `http://127.0.0.1:<AdmiralPort>` and can auto-start an embedded server.

### Examples

```bash
# Dispatch a single task in your current repo
armada go "Fix the null reference in UserService.cs"

# Work with a specific repo, and open a pull request instead of merging
armada go "Fix the login bug" --vessel my-api --landing-mode PullRequest

# A voyage with several missions on one vessel
armada voyage create "Pre-review cleanup" --vessel my-api \
  --mission "Add XML documentation to all public methods in Controllers/" \
  --mission "Replace magic strings with constants in Services/"

# Register additional repos, or import a whole directory tree
armada vessel add my-api https://github.com/you/my-api
armada vessel import --root ~/Code --dry-run

# Add more agents (--runtime accepts: claude, codex, gemini, antigravity or agy, cursor, mux, opencode, pi, api, custom)
armada captain add claude-2 --runtime claude
armada captain add codex-1 --runtime codex
armada captain add gemini-1 --runtime gemini
armada captain add agy-1 --runtime agy
armada captain add cursor-1 --runtime cursor
armada captain add opencode-1 --runtime opencode
armada captain add pi-1 --runtime pi
armada captain add mux-1 --runtime mux --mux-endpoint local-openai

# Stop all agents and hold the rest of the work until you release it
armada freeze tenant --cancel --reason "wrong branch"
armada freeze list
armada unfreeze frz_abc123

# Retry a failed mission, or every failed mission in a voyage
armada mission retry msn_abc123
armada voyage retry "API Hardening"

# Read a failure's black box, copy its FIX THIS brief for an agent, and dry run a recovery path
armada mission failure msn_abc123
armada blackbox show msn_abc123 --brief | pbcopy
armada blackbox recover bbx_abc123 <pathId>            # add --execute to run it

# Before dispatch: preview a brief's overlaps on a vessel and lint it; after a failure: compare attempts and see the cascade
armada vessel overlap-preview my-repo --brief-file brief.md
armada blackbox diff bbx_abc123 bbx_def456
armada voyage cascade vyg_abc123

# Why isn't this voyage finished? Then give a stage held over its budget more time, or another captain
armada voyage why vyg_abc123
armada mission restart msn_abc123 --stage-budget 90
armada mission restart msn_abc123 --captain cpt_abc123
```

`--runtime` (on `captain add`, `captain update`, and `config set DefaultRuntime`) also accepts the enum names such as `ClaudeCode`; an unknown value is an error. An `api` captain needs an inference endpoint, chosen with `--model-endpoint <endpoint-id>`, in the dashboard or TUI, or through the REST and MCP captain APIs. Mux captains require a named endpoint, validated through `mux probe --require-tools`; to use a Mux config directory of its own, bind the captain to a Mux runtime login with `--login`. See [docs/CAPTAINS.md](docs/CAPTAINS.md) for what each runtime supports.

## Configuration

Settings live in `~/.armada/settings.json` (or `docker/armada/armada.json` in Docker) and are created on first use. The Admiral rewrites the file at startup so every current setting appears with its default.

```bash
armada config show              # View current settings
armada config set MaxCaptains 8 # Change a setting
armada config init              # Interactive setup (optional)
```

| Setting | Default | Description |
|---------|---------|-------------|
| `AdmiralPort` | 7890 | REST API port |
| `MaxCaptains` | 0 (no limit; `armada go` auto-creates at most 5) | Maximum total captains |
| `StallThresholdMinutes` | 10 | Minutes before a captain is considered stalled |
| `StageCheckTimeoutMinutes` | 15 | Minutes each stage-check command (the vessel workflow profile's build and unit-test commands, run in the dock after an API-endpoint or Mux stage) may take before it is reported as timed out (1 to 240). Set it above the slowest command, or give the profile a narrower test command |
| `MaxRecoveryAttempts` | 3 | Stall recovery attempts before the mission fails |
| `TransientOutageGraceMinutes` | 10 | How long transient model or endpoint failures keep resuming in place, past `MaxRecoveryAttempts`, before the mission fails (0 turns this off, maximum 120) |
| `UnclassifiedResumeLimit` | 1 | In-place resumes after an `Unclassified` exit (non-zero, no provider error Armada recognizes) before the mission goes to tier-up (0 to 3, never more than `MaxRecoveryAttempts`) |
| `JudgeReworkRounds` | 2 | Automatic Judge rework rounds for one implementation slice before Armada tries a different Build captain (1 to 5). A model profile's recovery policy can raise it for the Build stage's model, and can override the other recovery budgets too (see `docs/REST_API.md`, Model profiles) |
| `MaxTierUps` | 2 | Hops one mission may take up its employee's ladder (or, with no ladder, to a captain with a strictly higher tier) when its captain cannot finish (0 to 5; 0 turns automatic tier-up off). See `Ladder` under Employees in `docs/REST_API.md` |
| `TierUpOnOpenEndpointBreaker` | `false` | When on, a transient failure on a captain whose managed endpoint's circuit breaker is open tiers up right away instead of riding out the outage on resumes |
| `DispatchRouting` | `RerouteAndWarn` | What a dispatch does with work that clearly belongs to another duty and names nobody: `RerouteAndWarn` sends it to the employee with that duty, `WarnOnly` only warns, `Off` does not check. See [DUTIES.md](docs/DUTIES.md#dispatch-routing) |
| `HarborDisconnectGraceMinutes` | 60 | How long a captain whose Harbor lost its link is held as unreachable (no stall, no recovery, no attempt counted) before normal stall recovery applies; the stall clock restarts when the Harbor reconnects (0 turns the grace off, maximum 1440) |
| `BlockDependentsOfFailedStages` | `false` | Also under Settings > Server > Agent Settings in the dashboard and TUI. When on, the stages waiting on a failed stage (and a final integration slice whose sibling slice failed) show `Blocked` instead of `Cancelled`, and the voyage stays open until the failed stage is restarted (they return to Pending) or the voyage is cancelled. When off, they are cancelled and the voyage settles as Failed; restarting the failed stage restores them either way |
| `OutputRepairNormalizerCaptainId` | none | Also under Settings > Server > Agent Settings in the dashboard, TUI and mobile app. The captain that runs the format-only repair turn: when a Judge, Plan or verifier stage finishes its work but its report breaks the output contract, one tool-less call restates the stage's own output in the contract's format before the stage is ever rerun. The restatement is kept only when it parses and adds no verdict, evidence, finding or mission the original lacked. None uses the captain that wrote the report; an unknown id falls back to it. `MaxOutputRepairAttempts` 0 turns the format turn off too |
| `ExcludeReviewAuthorsFromJudge` | `false` | When on, a Judge is never assigned to a captain that ran an earlier stage (Build, Test and so on) of the chain it reviews, even when that captain is requested, so the Judge waits for an independent captain. When off, an idle non-author captain is still preferred, but an author reviews the work when no other eligible captain is idle, and a requested (or employee default) author captain is honored |
| `MaxMissionRecoveryAttempts` | 2 | Rescue missions per incident for recoverable failures (0 disables, maximum 5) |
| `LandingMode` | `MergeAndPush` | Default landing policy (vessels and voyages can override it): `MergeAndPush`, `LocalMerge` (merge, no push), `PullRequest`, `MergeQueue`, or `None`. See [docs/MERGING.md](docs/MERGING.md#landing-mode) |
| `AutoMergePullRequests` | false | Enable auto-merge on pull requests opened by the `PullRequest` landing mode |
| `BranchCleanupPolicy` | `LocalOnly` | Branch cleanup after landing: `LocalOnly`, `LocalAndRemote`, or `None` |
| `GitHubToken` | null | Optional global GitHub token for issue and PR import, Actions sync, and PR evidence; vessels can override it. Never returned on reads |
| `Mcp.ToolCallsPerSecond` | 100 | Per-client MCP tool call limit; 0 disables it |
| `Permissions.TurnDefaultPolicy` | `ApproveInArmada` | CLI tool permission policy for an executive's turns when no conversation, employee or captain sets one: `Refuse`, `ApproveInArmada`, or `Bypass` |
| `Permissions.MissionDefaultPolicy` | `Bypass` | CLI tool permission policy for missions when neither the employee nor its captain sets one |
| `Permissions.AllowOwnerApproval` | false | Let the owner of a mission or conversation decide its CLI permission requests (admins always can) |
| `Permissions.PromptParkSeconds` | 600 | Seconds a run waits for an answer before it is stopped with its work kept; the request stays open (10-3600) |
| `TerminalBell` | true | Ring terminal bell during `armada watch` |
| `DefaultRuntime` | null (auto-detect) | Default agent runtime |
| `Conversations.ReadingDockIdleMinutes` | 120 | Idle minutes before a conversation's reading dock is removed (5-10080) |

The file uses camelCase keys (for example `mcp.toolCallsPerSecond`). The full list is in [docs/API_SURFACE_2.0.md](docs/API_SURFACE_2.0.md#settings), and the operational settings (ports, TLS, backups, retention) are explained in [docs/OPERATIONS.md](docs/OPERATIONS.md).

### Administrator storage inventory

System administrators can open **Settings > Diagnostics > Storage** (`/server?tab=diagnostics&part=storage`) to inspect managed file sizes, log categories, database allocation and record counts, host coverage, containing volumes, largest-file samples, retention policies and recent growth. Use **Collect now** for a bounded background scan, or **Count records exactly** to opt in to database table scans. Normal page refreshes only read cached data.

Storage includes configured roots outside the default data directory. Updated Harbors collect on their own machines and attach cached reports to heartbeats; older or offline Harbors show unavailable or stale coverage. File bytes describe logical lengths, database allocation is separate, and volume usage includes unrelated files. Recent history resets on Admiral restart. The limits and the settings are under [Storage inventory](docs/REST_API.md#storage-inventory) in the REST reference.

## Authentication

Armada supports multi-tenant authentication with two methods:

| Method | Header | Description |
|--------|--------|-------------|
| **Session** | `X-Token: <token>` | A signed-in person, from `POST /api/v1/authenticate` or `armada login`. 24 hours, or 30 days for the CLI and the TUI |
| **Token** | `Authorization: Bearer <token>` | A program, from `armada token create` or Settings > Access. Linked to a tenant and user; it cannot do what is left to a person |

The Admiral stores tokens as hashes, with an encrypted copy of personal, harness, and Harbor tokens that an administrator can reveal. Creating a token asks for your password again. All operational data is tenant-scoped:

- `IsAdmin = true`: global system admin with access to every tenant and object.
- `IsAdmin = false`, `IsTenantAdmin = true`: tenant admin with management access inside that tenant, including users and credentials.
- `IsAdmin = false`, `IsTenantAdmin = false`: regular user with tenant-scoped visibility plus self-service on their own account and credentials.

For full details, see [docs/REST_API.md](docs/REST_API.md#authentication).

## REST API

The Admiral exposes a REST API on port 7890. Endpoints are under `/api/v1/` and require authentication unless noted otherwise. Errors use a standard format with `Error`, `Description`, `Message`, and `Data` fields, where `Error` matches the HTTP status; see [REST_API.md](docs/REST_API.md#error-responses). Within 2.x the REST, MCP, WebSocket, CLI, and settings surface only grows; see [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md).

```bash
API="http://localhost:7890/api/v1"
AUTH="Authorization: Bearer $ARMADA_TOKEN"   # armada token create

curl -H "$AUTH" $API/status              # System status
curl -H "$AUTH" $API/fleets              # List fleets
curl -H "$AUTH" $API/vessels             # List vessels
curl -H "$AUTH" $API/missions            # List missions
curl -H "$AUTH" $API/captains            # List captains
curl $API/status/health                  # Health check (no auth required)
```

Full CRUD is available for fleets, vessels, missions, voyages, captains, events, playbooks, prompt templates, employees, pipelines, model endpoints, Harbors, tenants, users, and credentials. Beyond those, the API covers conversations, the vessel Workspace, workflow profiles, check runs, objectives and backlog, releases, environments, deployments, incidents, runbooks, the cross-entity history timeline, request history, push devices, and Mux endpoint discovery. Live OpenAPI is at `/openapi.json` and `/swagger`, and the dashboard's API Explorer can run any route.

See [docs/REST_API.md](docs/REST_API.md), [docs/WEBSOCKET_API.md](docs/WEBSOCKET_API.md), [docs/DELIVERY_OPERATIONS.md](docs/DELIVERY_OPERATIONS.md) for the delivery workflow, and [docs/TELEMETRY.md](docs/TELEMETRY.md) for metrics and dashboards.

## MCP Integration

Armada exposes an MCP (Model Context Protocol) server so Claude Code and other MCP clients can call Armada tools directly.

```bash
armada login          # Once, with the Admiral running
armada mcp install    # Configure Claude Code, Codex, Gemini, Cursor (and Mux, OpenCode, pi, Antigravity when installed) for Armada MCP
armada mcp remove     # Remove those entries again and revoke their token
```

The install makes a harness token for you and asks for your password once. The token acts with your permissions on the MCP endpoint and nowhere else, and is refused the acts only a person may do, such as approving a deployment, unless you lend it that kind of approval. Claude Code, Gemini CLI, Mux, OpenCode and pi get the token in their own configuration file, readable by you alone; Codex, Cursor and Antigravity start `armada mcp stdio`, a bridge to the running Admiral that finds the token in your credential store. `armada token list` shows the token and `armada token revoke <id>` revokes it. Entries that a 1.x version installed stop working with 2.0.0: run the install again.

For pi, `armada mcp install` adds an `armada` entry under `mcpServers` in `~/.pi/agent/mcp.json` (or `$PI_CODING_AGENT_DIR/mcp.json`) when `pi` is on PATH, keeping the file's other servers; pi loads Armada's tools through its tool search. See [docs/PI_HARNESS.md](docs/PI_HARNESS.md).

From a source checkout, the same installer is `scripts/macos/install-mcp.sh` (or the `linux` / `windows` equivalent); it runs `armada mcp install --yes`.

To add Armada to Claude Code manually, make a token with `armada token create --kind harness --name claude` and register the HTTP MCP endpoint, or run the bridge over stdio with the token that `armada mcp install` stored:

```bash
claude mcp add --transport http --scope user armada http://localhost:7891/mcp --header "Authorization: Bearer <token>"
claude mcp add --scope user armada -- armada mcp stdio
```

Check the connection with `claude mcp list`; inside Claude Code, `/mcp` lists Armada's tools. On **enterprise-managed** Claude Code this may fail with `not allowed by enterprise policy`; an administrator must allow `http://localhost:7891/mcp` in `allowedMcpServers` (see [docs/MCP_API.md](docs/MCP_API.md#http-transport)). For instructions to paste into a `CLAUDE.md` so Claude Code drives Armada, see [docs/INSTRUCTIONS_FOR_CLAUDE_CODE.md](docs/INSTRUCTIONS_FOR_CLAUDE_CODE.md).

You do not need any of this for conversations or missions: every conversation turn and every mission gets a run token of its own, valid only while that turn or mission runs. Your own entry is kept out of every captain's launch; an Antigravity captain is refused while its profile holds one, and `armada doctor` says so. See [docs/MCP_API.md](docs/MCP_API.md#run-tokens).

MCP clients can call `status`, `dispatch`, `enumerate`, `voyage_status`, `cancel_voyage`, the black box tools (`get_blackbox`, `read_blackbox_section`, `read_blackbox_object`, `list_blackbox_entries`, `search_blackbox`, `run_blackbox_recovery`, `apply_blackbox_recommendation`, `resolve_blackbox`, `annotate_blackbox` and the retention and storage tools, plus the `armada://blackbox/...` resources and the `review_blackbox` and `explain_blackbox` prompts), and tools for checks, releases, objectives, deployments, runbooks, playbooks, employees, pipelines, prompt templates, memory, model endpoints, Harbors, vessel import (`discover_vessels`, `import_vessels`), fleet actions (`run_fleet_action`, `fleet_action_run_status`), and vessel health (`vessel_health`, `evaluate_vessel_health`). A failed call returns `isError` with a machine-readable `ErrorCode` (`NotFound`, `InvalidArgument`, `Conflict`, `Forbidden`, `Unavailable`, `Failed`); branch on the code, not the text. Tool calls are rate limited per client (`mcp.toolCallsPerSecond`, default 100). See [docs/MCP_API.md](docs/MCP_API.md).

### Papercuts

Captains report friction they meet on an `[ARMADA:PAPERCUT]` line: a stale document, a dead link, a brief that contradicts itself, a missing sibling repository, a test that fails under load. Armada stores each report as a `papercut` event with its mission, captain, vessel, and voyage, and the `papercut_summary` MCP tool reads them back grouped by vessel, category, and problem. Read them after a voyage closes and in a weekly sweep; how to triage and route each category is in [Reading captain papercuts](docs/OPERATIONS.md#reading-captain-papercuts).

### AI-Powered Orchestration

Connect an MCP-capable harness (the coding agent you work in) to Armada and it can direct the work: it plans, dispatches and monitors through MCP. Armada handles the worktrees, state, and process management underneath.

```
Claude Code (harness) --MCP--> Armada Admiral --launches--> Captain agents (workers)
```

```
> "Refactor the authentication system. Decompose it into parallel missions
   and dispatch them via Armada. Monitor progress and redispatch failures."
```

Harness guides: [Claude Code](docs/CLAUDE_CODE_HARNESS.md), [Codex](docs/CODEX_HARNESS.md), [Gemini](docs/GEMINI_HARNESS.md), [Cursor](docs/CURSOR_HARNESS.md), [Mux](docs/MUX_HARNESS.md), [OpenCode](docs/OPENCODE_HARNESS.md), [pi](docs/PI_HARNESS.md), and [Antigravity](docs/ANTIGRAVITY_HARNESS.md).

---

## Development

Build from source, run the shared test suites, or use the project map below to find the implementation you need. For installed or containerized use, see [Deployment](#deployment).

<a id="running-locally-without-docker"></a>

### Build and Run from Source

Prerequisites: the [.NET 10 SDK](https://dot.net/download) and at least one agent runtime on your PATH, or a registered inference endpoint for an `ApiEndpoint` captain.

```bash
git clone https://github.com/jchristn/armada.git
cd armada
dotnet build src/Armada.sln
dotnet run --project src/Armada.Server --framework net10.0 # foreground dev session
```

Open `http://127.0.0.1:7890/dashboard` (REST, dashboard, and WebSocket on 7890; MCP on 7891). Configuration is in `~/.armada/settings.json`. To install the CLI from the checkout without the install script:

```bash
dotnet pack src/Armada.Helm -p:TargetFrameworks=net10.0 -o ./nupkg
dotnet tool install --global --add-source ./nupkg Armada
armada doctor
```

For a background service registered at login, see [Deploy locally](#deploy-locally) and [docs/RUN_ON_STARTUP.md](docs/RUN_ON_STARTUP.md).

### Tests

Run the tests:

```bash
dotnet run --project src/Test.Automated --framework net10.0
```

For test suites, provider parity, and frontend checks, see [docs/TESTING.md](docs/TESTING.md).

### Project Structure

| Project | Description |
|---------|-------------|
| **Armada.Core** | Domain models (including tenants, users, credentials), database interfaces and providers, service interfaces, settings |
| **Armada.Runtimes** | Agent runtime adapters (Claude Code, Codex, Gemini, Antigravity, Cursor, Mux, OpenCode, Pi, ApiEndpoint; extensible via `IAgentRuntime`) |
| **Armada.Server** | Admiral process: REST API and WebSocket ([Watson](https://github.com/dotnet/WatsonWebserver)), MCP server ([Voltaic](https://github.com/jchristn/voltaic)), Harbor link, embedded dashboard |
| **Armada.Dashboard** | React dashboard (Vite), served by the Admiral at `/dashboard` and also available as a standalone container |
| **Armada.Helm** | CLI ([Spectre.Console](https://spectreconsole.net/)), thin HTTP client to the Admiral; hosts `armada tui` |
| **Armada.Tui** | Terminal UI (built on the TUIKit NuGet package) covering every dashboard screen ([docs/TUI.md](docs/TUI.md)) |
| **Armada.Mobile** | iOS and Android app (Expo / React Native) sharing the dashboard's API client, types, and translations ([docs/MOBILE.md](docs/MOBILE.md)) |
| **Armada.Client** | Typed .NET client for the REST API and WebSocket, used by the TUI and the reliability gate |
| **Armada.Harbor** | Avalonia tray app that links to the Admiral and runs agent processes, git, and worktrees on the developer's machine ([docs/HARBOR.md](docs/HARBOR.md)) |
| **Armada.LoadGenerator** | CLI for synthetic screenshot activity through database or API targets ([docs/SYNTHETIC_ACTIVITY.md](docs/SYNTHETIC_ACTIVITY.md)) |
| **Armada.VSCode** | VS Code extension ([src/Armada.VSCode/README.md](src/Armada.VSCode/README.md)) |
| **Armada.Onboarding** | Sign-up and account service for a hosted Admiral ([docs/ONBOARDING.md](docs/ONBOARDING.md)) |
| **Armada.Proxy** | Optional remote-access portal and tunnel relay ([docs/REMOTE_MGMT.md](docs/REMOTE_MGMT.md)) |
| **Armada.Publisher** | Packaging orchestrator for the installers, driven by `publisher.json` ([BUILDING_INSTALLERS.md](BUILDING_INSTALLERS.md)) |
| **Armada.Benchmark**, **Armada.Gate** | Benchmark harness, and the reliability gate's reference pipelines against an isolated Admiral |
| **Armada.PerfSeed**, **Armada.DemoSeed** | Seed a throwaway data directory for the performance baseline, and the demo Admiral used for screenshots ([docs/DEMO_ADMIRAL.md](docs/DEMO_ADMIRAL.md)) |
| **Test.Shared**, **Test.Automated**, **Test.Smoke**, **Test.Xunit**, **Test.Nunit** | The test suites, their console runner, the fast landing-gate list, and the xUnit and NUnit adapters ([docs/TESTING.md](docs/TESTING.md)) |

### Data Model

```mermaid
erDiagram
    FLEET ||--o{ VESSEL : contains
    VESSEL ||--o{ DOCK : "has worktrees"
    VESSEL ||--o{ MISSION : "is targeted by"
    VOYAGE ||--o{ MISSION : groups
    CAPTAIN |o--o{ MISSION : runs
    CAPTAIN |o--o| DOCK : "works in"
    HARBOR |o--o{ DOCK : pins
    PIPELINE ||--|{ PIPELINE_STAGE : "ordered stages"
    EMPLOYEE ||--o{ PIPELINE_STAGE : "does"
    EMPLOYEE |o--o{ EMPLOYEE : manages
    MISSION }o--o| MISSION : "depends on"
```

ID prefixes include `flt_` (fleet), `vsl_` (vessel), `cpt_` (captain), `msn_` (mission), `vyg_` (voyage), `emp_` (employee), `dck_` (dock), `fnd_` (finding), `mrg_` (merge entry), `evt_` (event), `hbr_` (Harbor), `ath_` (conversation), `usr_`, `ten_`, and `crd_`. Each mission carries the employee of its stage and depends on the previous stage's mission.

### Technology Stack

| Component | Technology | Notes |
|-----------|-----------|-------|
| Language | C# / .NET 10 | Cross-platform |
| Database | SQLite, PostgreSQL | SQLite default; zero-install, embedded |
| REST API + WebSocket | [Watson](https://github.com/dotnet/WatsonWebserver) | OpenAPI built-in |
| MCP/JSON-RPC | [Voltaic](https://github.com/jchristn/voltaic) | Standards-compliant MCP server |
| CLI | [Spectre.Console](https://spectreconsole.net/) | Rich terminal output |
| Dashboard | React (Vite) | Shared API client with the mobile app |
| Mobile | Expo / React Native | iOS and Android |
| Logging | [SyslogLogging](https://github.com/jchristn/LoggingModule) | Structured logging |
| ID Generation | [PrettyId](https://github.com/jchristn/prettyid) | Prefixed IDs (flt_, vsl_, cpt_, msn_, etc.) |

---

## Documentation

| Topic | Read |
|-------|------|
| What is new in 2.0 | [docs/WHATS_NEW_2.0.md](docs/WHATS_NEW_2.0.md), [CHANGELOG.md](CHANGELOG.md) |
| First steps | [GETTING_STARTED.md](GETTING_STARTED.md), [FAST_TRACK_SETUP.md](FAST_TRACK_SETUP.md), [docs/NEW_REPOSITORIES.md](docs/NEW_REPOSITORIES.md) |
| The organization on one page, and its words | [docs/ORGANIZATIONS.md](docs/ORGANIZATIONS.md), [docs/GLOSSARY.md](docs/GLOSSARY.md), and for people who know Garrison [docs/GARRISON_PARITY.md](docs/GARRISON_PARITY.md) |
| Employees: hiring, changing, finding them | [docs/EMPLOYEES.md](docs/EMPLOYEES.md), [docs/EMPLOYEES_GUIDE.md](docs/EMPLOYEES_GUIDE.md), [docs/DUTIES.md](docs/DUTIES.md) ([who does what](docs/DUTIES.md#who-does-what)), [docs/HIRING.md](docs/HIRING.md), [docs/RETUNING.md](docs/RETUNING.md), [docs/EMPLOYEE_MEMORY.md](docs/EMPLOYEE_MEMORY.md), [docs/DIRECTORY.md](docs/DIRECTORY.md), [docs/ORG_MANIFESTS.md](docs/ORG_MANIFESTS.md) |
| Executives, authority and approvals | [docs/EXECUTIVES.md](docs/EXECUTIVES.md), [docs/AUTHORITY.md](docs/AUTHORITY.md), [docs/LINEAGE.md](docs/LINEAGE.md), [docs/NOTIFICATIONS.md](docs/NOTIFICATIONS.md) |
| Limits and stops | [docs/GUARDS.md](docs/GUARDS.md), [docs/FREEZES.md](docs/FREEZES.md), [docs/BUDGETS.md](docs/BUDGETS.md), [docs/CONTAINMENT.md](docs/CONTAINMENT.md), [docs/UNTRUSTED_CONTENT.md](docs/UNTRUSTED_CONTENT.md) |
| Findings, disputes and messages | [docs/FEEDBACK.md](docs/FEEDBACK.md), [docs/ESCALATIONS.md](docs/ESCALATIONS.md), [docs/CONSULTS_AND_MESSAGES.md](docs/CONSULTS_AND_MESSAGES.md) |
| Work that starts by itself | [docs/STANDING_ORDERS.md](docs/STANDING_ORDERS.md), [docs/TRIGGERS.md](docs/TRIGGERS.md) |
| How it is going | [docs/REPORTS_AND_BRIEFS.md](docs/REPORTS_AND_BRIEFS.md), [docs/INSIGHTS.md](docs/INSIGHTS.md), [docs/USAGE_COST.md](docs/USAGE_COST.md) |
| Breaking work down and assigning it | [docs/BACKLOG.md](docs/BACKLOG.md), [docs/WORK_BREAKDOWN.md](docs/WORK_BREAKDOWN.md), [docs/AGENT_TASKS.md](docs/AGENT_TASKS.md) |
| Work without a repository | [docs/WORKSPACES.md](docs/WORKSPACES.md), [docs/ARTIFACTS.md](docs/ARTIFACTS.md) |
| Skills, tools and keys | [docs/SKILLS.md](docs/SKILLS.md), [docs/TOOL_SERVERS.md](docs/TOOL_SERVERS.md), [docs/VAULT.md](docs/VAULT.md) |
| Agents elsewhere, tools and chat: which one | [docs/A2A_MCP_AND_CHAT.md](docs/A2A_MCP_AND_CHAT.md), [docs/CHAT.md](docs/CHAT.md) |
| Connecting Slack and Microsoft Teams, step by step | [docs/SETUP_SLACK.md](docs/SETUP_SLACK.md), [docs/SETUP_TEAMS.md](docs/SETUP_TEAMS.md), [docs/CHAT_REAL_WORKSPACE_CHECK.md](docs/CHAT_REAL_WORKSPACE_CHECK.md) |
| Agents elsewhere | [docs/A2A_API.md](docs/A2A_API.md), [docs/AGENT_CARDS.md](docs/AGENT_CARDS.md), [docs/PEERS.md](docs/PEERS.md), [docs/REMOTE_EMPLOYEES.md](docs/REMOTE_EMPLOYEES.md), [docs/REGISTRIES.md](docs/REGISTRIES.md) |
| Runtimes, captains and models | [docs/CAPTAINS.md](docs/CAPTAINS.md), [docs/CAPTAIN_ACTIVE.md](docs/CAPTAIN_ACTIVE.md), [docs/CAPTAIN_ROUTING.md](docs/CAPTAIN_ROUTING.md), [docs/RUNTIME_LOGINS.md](docs/RUNTIME_LOGINS.md), [docs/SCHEDULING.md](docs/SCHEDULING.md), [docs/OPEN_MODELS.md](docs/OPEN_MODELS.md), [docs/MODEL_GUIDANCE.md](docs/MODEL_GUIDANCE.md), [docs/MODEL_HETEROGENEITY.md](docs/MODEL_HETEROGENEITY.md) |
| Pipelines, recovery and landing | [docs/PIPELINES.md](docs/PIPELINES.md), [docs/RECOVERY.md](docs/RECOVERY.md), [docs/MERGING.md](docs/MERGING.md), [docs/MESSAGE_TEMPLATES.md](docs/MESSAGE_TEMPLATES.md) |
| Why a mission failed (black box) | [docs/BLACKBOX.md](docs/BLACKBOX.md), [docs/BLACKBOX_SCHEMA.md](docs/BLACKBOX_SCHEMA.md) |
| Many repositories | [docs/FLEET_ACTIONS.md](docs/FLEET_ACTIONS.md), [docs/VESSEL_HEALTH.md](docs/VESSEL_HEALTH.md) |
| Delivery and publishing | [docs/DELIVERY_OPERATIONS.md](docs/DELIVERY_OPERATIONS.md), [docs/PUBLISHING.md](docs/PUBLISHING.md) |
| Dashboard, terminal UI and mobile | [docs/DASHBOARD_NAVIGATION.md](docs/DASHBOARD_NAVIGATION.md), [docs/TUI.md](docs/TUI.md), [docs/MOBILE.md](docs/MOBILE.md), [docs/LOCALIZATION.md](docs/LOCALIZATION.md) |
| Harbors and split mode | [docs/HARBOR.md](docs/HARBOR.md), [docs/HARBOR_PROTOCOL.md](docs/HARBOR_PROTOCOL.md) |
| Remote access | [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md), [docs/REMOTE_MGMT.md](docs/REMOTE_MGMT.md), [docs/PROXY_API.md](docs/PROXY_API.md), [docs/TUNNEL_OPERATIONS.md](docs/TUNNEL_OPERATIONS.md), [docs/TUNNEL_PROTOCOL.md](docs/TUNNEL_PROTOCOL.md) |
| Client libraries | [docs/SDKS.md](docs/SDKS.md), [docs/SDK_MIGRATION_2.0.md](docs/SDK_MIGRATION_2.0.md) |
| API references | [docs/REST_API.md](docs/REST_API.md), [docs/MCP_API.md](docs/MCP_API.md), [docs/WEBSOCKET_API.md](docs/WEBSOCKET_API.md), [docs/CLI_REFERENCE.md](docs/CLI_REFERENCE.md), [docs/ERRORS.md](docs/ERRORS.md), [docs/ENUMERATION.md](docs/ENUMERATION.md), [docs/API_SURFACE_2.0.md](docs/API_SURFACE_2.0.md), [docs/COMPATIBILITY.md](docs/COMPATIBILITY.md) |
| Your own harness driving Armada | [Claude Code](docs/INSTRUCTIONS_FOR_CLAUDE_CODE.md), [Codex](docs/INSTRUCTIONS_FOR_CODEX.md), [Gemini](docs/INSTRUCTIONS_FOR_GEMINI.md), [Cursor](docs/INSTRUCTIONS_FOR_CURSOR.md), [Mux](docs/INSTRUCTIONS_FOR_MUX.md), [OpenCode](docs/INSTRUCTIONS_FOR_OPENCODE.md), [pi](docs/INSTRUCTIONS_FOR_PI.md), [Antigravity](docs/INSTRUCTIONS_FOR_ANTIGRAVITY.md) |
| Upgrading from 1.x | [docs/UPGRADING.md](docs/UPGRADING.md), [docs/REMOVED_IN_2.0.md](docs/REMOVED_IN_2.0.md) |
| Operating an install | [docs/OPERATIONS.md](docs/OPERATIONS.md), [docs/DOCKER.md](docs/DOCKER.md), [docs/KUBERNETES.md](docs/KUBERNETES.md), [docs/HOSTED_PLATFORM_CONTRACT.md](docs/HOSTED_PLATFORM_CONTRACT.md), [docs/RUN_ON_STARTUP.md](docs/RUN_ON_STARTUP.md), [docs/TELEMETRY.md](docs/TELEMETRY.md), [docs/ALERTS.md](docs/ALERTS.md), [docs/PERFORMANCE.md](docs/PERFORMANCE.md) |
| Security | [SECURITY.md](SECURITY.md), [docs/SECURITY_REVIEW.md](docs/SECURITY_REVIEW.md) |
| Activity and screenshot data | [docs/SYNTHETIC_ACTIVITY.md](docs/SYNTHETIC_ACTIVITY.md), [docs/DEMO_ADMIRAL.md](docs/DEMO_ADMIRAL.md), [docs/REVIEW_2.0.md](docs/REVIEW_2.0.md) |
| Contributing and testing | [docs/TESTING.md](docs/TESTING.md), [docs/TESTING_PIPELINES.md](docs/TESTING_PIPELINES.md), [docs/CONCURRENCY_TESTING.md](docs/CONCURRENCY_TESTING.md), [docs/TUI_PERFORMANCE.md](docs/TUI_PERFORMANCE.md), [BUILDING_INSTALLERS.md](BUILDING_INSTALLERS.md), [docs/RELEASING.md](docs/RELEASING.md), [docs/RELEASE_INVENTORY_2.0.md](docs/RELEASE_INVENTORY_2.0.md), [docs/READINESS_2.0.md](docs/READINESS_2.0.md) |

## Community

[@developervariety/Armada](https://github.com/developervariety/Armada) is a fork that the community maintains.

## Contributors

Thank you to the people who sent changes:

- [@developervariety](https://github.com/developervariety)
- [@kevin-v96](https://github.com/kevin-v96)

## Issues and Questions

- **Bug reports and feature requests**: [Open an issue](https://github.com/jchristn/armada/issues) on GitHub. Please include your OS, .NET version, agent runtime, and steps to reproduce.
- **Questions and ideas**: [Open an issue](https://github.com/jchristn/armada/issues) for these too.

When filing an issue, include:

1. What you expected to happen
2. What actually happened
3. Output of `armada doctor`
4. Relevant log output (`armada log <captain>`)

## License

Armada is released under the [MIT License](LICENSE.md). See the LICENSE.md file for details.
