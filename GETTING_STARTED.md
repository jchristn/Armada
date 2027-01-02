# Getting Started with Armada

Armada runs AI agents for you: talk to an executive that has a team of them, or hand work to them yourself. Pick
where you start:

| You want to | Read |
|---|---|
| Ask an executive about your own repository | [Install](#install), [Start the server and sign in](#start-the-server-and-sign-in), [Your first executive's answer](#your-first-executives-answer) |
| Hand one task to an agent yourself | The same, then [Your first dispatch](#your-first-dispatch) |
| Have several agents change code in parallel | The same, then [Three agents in parallel](#three-agents-in-parallel) |
| Set up a team with an executive of its own | [Your first organization from a file](#your-first-organization-from-a-file) |
| Install on WSL or Linux, or behind a proxy | [Install notes](#install-notes) |
| Register many repositories at once | [FAST_TRACK_SETUP.md](FAST_TRACK_SETUP.md), after the first three parts here |
| Upgrade an installation of 1.7.0 | [Upgrading from 1.7.0](#upgrading-from-170) |
| Run it in containers | [Running with Docker](#running-with-docker) |
| Know what 2.0 lets you do that 1.7 did not | [docs/WHATS_NEW_2.0.md](docs/WHATS_NEW_2.0.md) |

> **Security Note:** Armada runs AI agent captains with permission-bypassing flags enabled by default (for example `--dangerously-skip-permissions` for Claude Code, `--approval-mode yolo` for Gemini, `--force` for Cursor; Codex runs non-interactively in its `workspace-write` sandbox). Agents can read, write, and execute code without user confirmation. Be aware of this before proceeding; the **CLI tool permissions** policy of a captain or an employee turns the flags off (`Refuse`, or `Approve in Armada` to be asked). See [Running agents safely](#running-agents-safely).

## Install

You need:

- git and the [.NET 10 SDK](https://dot.net/download). Armada targets `net10.0` only.
- [Node.js](https://nodejs.org) 22.12 or later (20.19 also works) with npm, to build the dashboard. Without it the install works only where the dashboard was built
  before: `src/Armada.Dashboard/dist` is not in the repository.
- At least one agent runtime on your PATH, signed in:
  - [Claude Code](https://docs.anthropic.com/en/docs/claude-code) (`claude`)
  - [Codex](https://github.com/openai/codex) (`codex`)
  - [Gemini CLI](https://github.com/google-gemini/gemini-cli) (`gemini`)
  - [Cursor](https://cursor.com/cli) (`cursor-agent`)
  - Mux (`mux`)
  - [OpenCode](https://opencode.ai) (`opencode`)
  - [pi](https://pi.dev) (`pi`; install with `curl -fsSL https://pi.dev/install.sh | sh` or `npm install -g --ignore-scripts @earendil-works/pi-coding-agent`, sign in to a provider or set its API key, and confirm with `pi auth check --provider <name>`). See [docs/INSTRUCTIONS_FOR_PI.md](docs/INSTRUCTIONS_FOR_PI.md).

```bash
git clone https://github.com/jchristn/armada.git
cd armada
./scripts/macos/install.sh      # Linux: ./scripts/linux/install.sh   Windows: scripts\windows\install.bat
```

The script builds the solution, deploys the dashboard and installs the `armada` CLI as a global .NET tool. Other scripts for each
system are in the same folder. On WSL, on a Linux without desktop libraries, or behind a proxy that inspects TLS, see
[Install notes](#install-notes).

Verify:

```bash
armada doctor
```

If the shell does not find `armada`, add `~/.dotnet/tools` (`%USERPROFILE%\.dotnet\tools` on Windows) to your PATH and open a new shell.

You can also install without a checkout, from the [Releases page](https://github.com/jchristn/armada/releases): with
`dotnet tool install -g Armada`, or with a package for Windows, macOS or Linux
([list](README.md#prebuilt-installers-and-docker-images)).

## Start the server and sign in

```bash
armada server start   # names the file with the first password
armada login          # admin@armada, and the password from first-sign-in.txt
```

The first command starts the server, called the Admiral, in the background and returns once it answers. `armada server status`
shows it and `armada server stop` stops it. You sign in once: the CLI and the terminal UI share the session, which is kept in the OS
keychain.

### Passwords and tokens

On first boot, Armada creates a default tenant and its administrator, `admin@armada`. No password or token is known in advance:

- The Admiral generates the password, prints it once, and keeps it in `first-sign-in.txt` in the data directory (`~/.armada` by
  default, readable only by you) until somebody signs in with it. The sign-in of the TUI and of the phone app says where the file is.
- With `ARMADA_INITIAL_ADMIN_PASSWORD` set (8 or more characters) before the first start, it uses that one and prints nothing. Use it
  for Docker and other headless installs.

A program gets a token of its own with `armada token create --name my-script`, which asks for your password and shows the token once.
If you ever lose the password and nobody else is an administrator, run `armada server reset-admin` on the Admiral's computer. See
[OPERATIONS.md](docs/OPERATIONS.md#when-the-only-administrator-lost-the-password).

A headless installation that nobody signs in to can redeem one enrollment code for its first token: set `ARMADA_ENROLLMENT_CODE` (for example from `openssl rand -hex 24`) for the Admiral, and run `armada token enroll --redeem`.

### Start Armada with the computer

To start Armada when you sign in to the computer, use the deployment scripts of a source checkout:

| Task | Linux | macOS | Windows |
|------|-------|-------|---------|
| Publish server and dashboard only | `./scripts/linux/publish-server.sh` | `./scripts/macos/publish-server.sh` | `scripts\windows\publish-server.bat` |
| Install and register a user-scoped local deployment | `./scripts/linux/install-startup.sh` | `./scripts/macos/install-startup.sh` | `scripts\windows\install-startup.bat` |
| Update the deployed server from the current checkout | `./scripts/linux/update-startup.sh` | `./scripts/macos/update-startup.sh` | `scripts\windows\update-startup.bat` |
| Verify the running deployment | `./scripts/linux/healthcheck-server.sh` | `./scripts/macos/healthcheck-server.sh` | `scripts\windows\healthcheck-server.bat` |
| Remove the startup-managed deployment | `./scripts/linux/remove-startup.sh` | `./scripts/macos/remove-startup.sh` | `scripts\windows\remove-startup.bat` |

These scripts publish `Armada.Server` into `~/.armada/bin` on Linux and macOS, or `%USERPROFILE%\.armada\bin` on Windows, and deploy dashboard assets into `~/.armada/dashboard` or `%USERPROFILE%\.armada\dashboard`.

The remove scripts unregister the user-scoped startup entry or service, but they do not delete the published files under `~/.armada` or `%USERPROFILE%\.armada`.

## Your first executive's answer

### In the dashboard

The setup wizard takes you from an empty Armada to an answer about your own repository. It opens on its own the first
time you sign in to an empty Armada (and later from Dashboard, Setup Wizard). You can close it at any step: what you
created stays. The TUI (`armada tui`) and the phone app have the same wizard.

1. Open `http://localhost:7890/dashboard` and sign in as `admin@armada` with the password that the Admiral printed at its
   first start. Until you have signed in it is also in `first-sign-in.txt` in the data directory (`~/.armada`).
2. **Start:** select Start Setup.
3. **Fleet:** keep "Armada Starter Fleet" and select Create Fleet.
4. **Vessel:** enter a name and the repository (a clone URL or a local path such as `~/code/hello`). Leave Landing Mode
   on None to review finished work yourself, or choose Local Merge and give the path of your checkout as Working
   Directory. Select Register Vessel. No repository yet? Select **No Repository Yet** instead: nothing is registered,
   setup goes on, and you add a repository later under Vessels.
5. **Captain:** choose the agent you have installed and signed in to, then select Create Captain. It must be one that can
   ask you before it acts: Antigravity and Custom captains can work on missions but cannot answer you here.
6. **First Answer:** keep the suggested question or write your own, and select Ask. Your executive reads the repository
   and answers, which can take a minute or two. If you chose No Repository Yet, the suggested question needs no
   repository. You do not have to wait: the answer stays in the conversation. If there
   is no answer, the wizard says why and lets you try again or choose another captain.

Select Keep Talking to ask for a first change, for example "Add the line 'Armada was here.' to README.md". Prepare
Repository opens the checklist that gets the repository ready for more work.

### In the terminal

```bash
armada vessel add hello ~/code/hello                     # the repository; a clone URL works too
armada captain add claude-1 --runtime claude             # the agent that does the thinking
armada executive say CEO "What is in the hello repository, and what would you improve first?" --follow
```

The CEO is the executive that every installation starts with. It reads without asking. When it wants to change something it
makes a proposal: `armada inbox` lists what waits for you, and `armada inbox answer <id> approve` or `deny` answers it. The same
conversation is open under **Executives** at `http://localhost:7890/dashboard/executives` and in `armada tui`.

To have an executive of your own for one product, see [Your first organization from a file](#your-first-organization-from-a-file), or
create one now:

```bash
armada executive create "Product" --template VpOfProduct
```

How all of it fits together is in [docs/ORGANIZATIONS.md](docs/ORGANIZATIONS.md).

## Your first dispatch

You can also hand work to agents yourself, as in 1.x:

```bash
cd ~/code/your-project
armada go "Add input validation to the signup form"
armada watch   # live progress
```

`armada go` finds the vessel of the repository you are in, provisions a worktree for the agent, and dispatches. It registers a
repository that is not a vessel yet, when that has a remote named `origin`; add one without a remote with `armada vessel add` first.
When you have no captain, it detects your runtime and creates one.

With the default landing mode (`MergeAndPush`), finished work is merged into your checkout's default branch and pushed. Pass
`--landing-mode PullRequest` to open a pull request instead, or `--landing-mode None` to leave the branch for you to review
(`armada diff` shows it).

## Running agents safely

Captains run as CLI agents with your account's permissions, and by default with their auto-approve flags (Claude Code `--dangerously-skip-permissions`, Codex `--sandbox workspace-write`, or `--dangerously-bypass-approvals-and-sandbox` on Windows, Gemini `--approval-mode yolo`, Cursor `--force`, Mux `--yolo`, OpenCode `--auto`, pi by default since it never prompts), so they can read, write, and execute without confirmation. To run a captain or an employee without them, set its **CLI tool permissions** to Refuse (MCP `set_captain_cli_permission_policy` or `set_employee_cli_permission_policy`); the runtime then uses its safer mode (for example Claude Code `--permission-mode acceptEdits`, Codex `--sandbox workspace-write`, pi `--exclude-tools bash,powershell`).

Which of a captain's own tools may run is set by the CLI tool permission policy of the employee, or of the captain it runs on: `Refuse`, `ApproveInArmada` (permission prompts become approval cards in the conversation and in Needs You, on every client, with remembered allow and deny rules; available for Claude Code, Mux 1.5.0 or later, pi (through Armada's pi permission gate extension), and `ApiEndpoint` captains), or `Bypass`. See [CLI tool permissions](docs/CAPTAINS.md#cli-tool-permissions) and the `Permissions` settings.

Run Armada under a dedicated account, keep it on localhost unless you need remote access (then follow [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md): a non-default admin password, TLS in front, and one bearer token per user or machine), and review `audit.command` events for commands run through workspace exec, fleet actions, and check runs. A command that a person chooses on a host (a Harbor probe, a workspace command, a check with a command override, a fleet action that runs a command) needs a signed-in person who gives the password again. It is refused to tokens and through the Proxy. See [Running agents safely](docs/SECURITY_REVIEW.md#running-agents-safely) and [SECURITY.md](SECURITY.md).

## Connect your own agent

Do this when you want Claude Code or another agent of yours (Codex, Gemini, Cursor, Mux, OpenCode, pi, Antigravity) to drive Armada.
Sign in with `armada login` first. Executives and captains do not need it.

```bash
armada mcp install    # asks for your password once
```

This configures Armada MCP for Claude Code, Codex, Gemini, and Cursor (plus Mux, OpenCode, pi and Antigravity when they are installed), and installs the `armada` agent for Claude Code. The entries use a harness token that Armada makes for you: it has your permissions on the MCP endpoint and works nowhere else. Use `armada mcp remove` to remove the entries and revoke the token later. See [MCP Integration](README.md#mcp-integration).

---

## Your first organization from a file

A manifest describes an organization in one YAML file: who is in it, who reports to whom, and what each is told to do. Save this
as `product-team.yaml`:

```yaml
apiVersion: armada.organization/v1
kind: Organization
name: My Product
employees:
  - name: Product
    title: VP of Product
    executive: true
    duties: [Converse, Manage]
    instructions: |
      You look after one product. Decide what to work on next and say why.
      Hand the work to your team, follow it, and report what landed and what did not.

  - name: Product Builder
    title: Software engineer
    manager: Product
    duties: [Build]
    instructions: |
      Keep changes small. Run the tests before you finish, and say what you changed.

  - name: Product Reviewer
    title: Reviewer
    manager: Product
    duties: [Judge]
    instructions: |
      Review the change against what was asked. Name each fault with its file and line.
```

Look at what it would do, apply it, and talk to your executive:

```bash
armada org apply product-team.yaml --dry-run
armada org apply product-team.yaml --reason "First organization"    # asks for your password: it creates an executive
armada org tree
armada executive say "Product" "What should we work on first?" --follow
```

Nothing it asks for runs without your approval yet. When you want it to start work by itself on one repository, grant that. Pipeline
and captain choices need authority of their own:

```bash
armada authority grant "Product" Dispatch --scope Vessel=hello --reason "Trusted with this repository"
armada authority show "Product"
```

These commands took 10 seconds together on a Mac, with a scripted agent that answers at once; your agent's answer takes a minute or
two. The apply prints the command that undoes all of it, `armada org revert <id>`. The fields of a manifest are in
[docs/ORG_MANIFESTS.md](docs/ORG_MANIFESTS.md), and the 31 job descriptions you can hire from are in [docs/HIRING.md](docs/HIRING.md).

---

## Upgrading from 1.7.0

Only 1.7.0 and later upgrade to 2.1.0. From an older release, install 1.7.0 and start it once first.

Let running missions finish. Stop the old Admiral first, because the update replaces the files it runs from:

```bash
armada server stop
git pull                               # in your checkout of Armada
./scripts/macos/reinstall.sh           # or scripts/linux, or scripts\windows\reinstall.bat
armada doctor --upgrade-check          # changes nothing; says what moves and what would stop the upgrade
```

If you installed a package instead, install the 2.1.0 package once it is on the
[Releases page](https://github.com/jchristn/armada/releases).

The first start backs up a SQLite database and upgrades it; on PostgreSQL take a `pg_dump` first.

```bash
armada server start                    # says where the one-time code is, when there is one
armada login                           # add --code when your password was still "password"
armada mcp install                     # entries of 1.x no longer work
armada token create --name my-script   # one for each script that sent X-Api-Key
armada doctor                          # names what is left to do
```

These commands took 25 seconds together on a Mac with a small SQLite database, 13 of them for the backup, the upgrade and the first
start. A large database takes longer ([timing](docs/UPGRADING.md#one-machine)).

Settings > What Changed in the dashboard lists what the upgrade did to your data. Personas are now employees, Ask threads are
conversations, the CEO (Ask Armada before) is an executive, and it holds no authority, so it asks you before it starts work. The whole procedure, with Docker, Kubernetes and
Harbors, is in [docs/UPGRADING.md](docs/UPGRADING.md#runbooks-for-coming-from-1x).

---

## Planning before dispatch

To work out a plan first, talk it through with an executive or any employee, in a conversation on the repository:

1. Open the vessel's Workspace and select **Plan**, **Plan This** on a backlog item, or **Plan Hotfix** on an incident. A conversation opens with the
   planning prompt as a draft.
2. Send it, and go on until you trust the plan. The captain reads the code in a checkout of its own. Nothing lands from there.
3. Dispatch from the conversation. The voyage remembers which conversation it came from.

2.0.0 replaced planning sessions with these conversations; `/planning` and `/planning/{id}` redirect.

- A conversation on a vessel reads the code in a reading dock: a checkout of the vessel made at its first turn, on the Admiral or on the Harbor that serves the vessel. Nothing lands from it; it is removed when the conversation is archived or deleted, or after `conversations.readingDockIdleMinutes` (120) idle minutes.
- Each turn shows Markdown replies, live tool calls, and a Stop button.

## Backlog

Keep work you do not want to start yet in the backlog, under **Dispatch > Backlog** (`/dispatch?tab=backlog`) or from the CLI:

```bash
armada backlog create --title "Stabilize release rollout" --priority P1 --backlog-state Inbox
armada backlog list
armada backlog update obj_abc123 --kind Feature --target-version 1.2.0
armada backlog reorder obj_abc123 --rank 10
```

An item needs no repository until you plan or dispatch it. It stays linked to its conversations, voyages, releases, deployments
and incidents. See [docs/BACKLOG.md](docs/BACKLOG.md).

---

## Three agents in parallel

This part builds a small project with Claude Code as your harness: your own agent tells Armada what to do. Run
`armada mcp install` first ([Connect your own agent](#connect-your-own-agent)). The same without it is
[below](#without-a-harness).

### Create a project

We'll create an empty repo and let Armada's agents build the whole thing.

```bash
mkdir ~/code/bookshelf && cd ~/code/bookshelf
git init
git commit --allow-empty -m "Initial commit"
```

If you want agents to push branches, add a remote:

```bash
# Create a repo on GitHub first, then:
git remote add origin https://github.com/you/bookshelf.git
git push -u origin main
```

A local-only repo works too: agents work in local worktrees.

### Launch your harness

```bash
claude --agent armada
```

Everything up to [When a mission fails](#when-a-mission-fails) happens inside this Claude session.

### Register the project

> Create a fleet called "demo" and add a vessel named "bookshelf" pointing to ~/code/bookshelf.

Claude calls `create_fleet` and `add_vessel`. You'll see IDs like `flt_...` and `vsl_...` in the response.

### Scaffold the project

> Create a mission on bookshelf: "Initialize a Python project. Create pyproject.toml with FastAPI, uvicorn, and pytest as dependencies. Create src/main.py with a FastAPI app that has a GET /health endpoint returning {"status": "ok"}. Create a README.md with the project name and a one-line description. Run no tests yet."

One captain spins up, creates a worktree, builds the scaffold, and completes. This gives the parallel missions a foundation to build on.

> Check mission status.

Wait until it shows Complete.

### Dispatch a parallel voyage

Now three agents work simultaneously on non-overlapping parts of the codebase:

> Dispatch a voyage called "Core Features" to bookshelf with these missions:
>
> 1. "Book CRUD endpoints. Create src/models.py with a Book dataclass (id, title, author, year, isbn). Create src/books.py with an in-memory store and FastAPI router mounted at /books with GET (list all), GET /{id}, POST (create), PUT /{id} (update), DELETE /{id}. Return 404 for missing books. Import and include the router in src/main.py."
>
> 2. "Search endpoint. Create src/search.py with a FastAPI router mounted at /search. Add GET /search?q=term that searches books by title or author (case-insensitive substring match). Import the book store from src/books.py. Include the router in src/main.py."
>
> 3. "Test suite. Create tests/test_books.py with pytest tests using FastAPI TestClient. Test: create a book, get it by ID, list all books, update a book, delete a book, get a missing book returns 404. Create tests/test_search.py testing search by title, search by author, and empty results. Import the app from src/main.py."

Three captains spin up in isolated worktrees, each working on their own files.

Each running mission takes one captain slot. A CLI captain such as Claude Code has one slot, so three parallel missions need three CLI captains; with fewer, the rest wait as Pending until a slot frees. An `ApiEndpoint` or `Mux` captain has four slots by default and can run several missions at once. The vessel's per-voyage limit (`MaxParallelMissionsPerVoyage`, default 4) also applies. See [SCHEDULING.md](docs/SCHEDULING.md#capacity).

### Monitor progress

> Check voyage status.

You'll see each mission's status: Pending, InProgress, or Complete.

> Show the diff for the book CRUD mission.

Review the code changes. You can do this while other missions are still running.

> Show the captain log for the search mission.

See what the agent is doing in real time.

### Review and land

Each mission lands when it finishes, by the vessel's landing mode. The default, `MergeAndPush`, merges the branch into
your checkout and pushes it when there is a remote. To read every diff before anything lands, register the vessel with
landing mode `None` (or set it now):

> Set the landing mode of bookshelf to None.

Then, once all three missions show WorkProduced:

> Show the diff for each mission of the voyage.

When you're satisfied:

> Enqueue the three mission branches to the merge queue, then process it.

Armada tests and merges each branch into main, one at a time. Your project is built.

## When a mission fails

Every failed mission or voyage gets a black box entry that says where it failed, how, why, and what to do next. Open
the mission in the dashboard and read its Black box panel; **Copy Markdown** copies a brief you can paste straight into
a coding agent, and **Ask an executive about this failure** opens a conversation with an executive, with the question already written. Without the
dashboard, `curl -H "Authorization: Bearer <token>" "http://localhost:7890/api/v1/missions/msn_mvu1fjp0_9Wd6Uuyp262/blackbox/brief"`
returns the same brief as Markdown, and from Claude Code you can ask:

> Why did mission msn_mvu1fjp0_9Wd6Uuyp262 fail?

which calls the MCP tool `get_blackbox {"missionId": "msn_mvu1fjp0_9Wd6Uuyp262"}`. Recovery paths in the entry run as
a dry run first and only run for real when you confirm. See [docs/BLACKBOX.md](docs/BLACKBOX.md).

Before a mission reaches Failed, Armada has often already resumed its captain, repaired its report or moved it up to
a stronger model. `armada mission attempts <mission>` (or the Attempts card on the mission page) lists every try with
its captain, model, failure kind and what came next, which tells you whether a redispatch would only repeat one of
them.

---

## Without a harness

Everything above works from the CLI. No Claude Code required.

```bash
# Register
armada fleet add demo
armada vessel add bookshelf ~/code/bookshelf --fleet demo

# Quick dispatch from inside the repo
cd ~/code/bookshelf
armada go "Initialize a Python FastAPI project with a /health endpoint"

# Parallel voyage
armada voyage create "Core Features" --vessel bookshelf \
  --mission "Book CRUD endpoints..." \
  --mission "Search endpoint..." \
  --mission "Test suite..."

# Monitor
armada watch

# Review
armada diff msn_abc123
armada log captain-1
```

---

## Next Steps

**CLI.** The most used commands. Every command is in [docs/CLI_REFERENCE.md](docs/CLI_REFERENCE.md).

```
armada login                   Sign in
armada executive list|say|create  Executives and conversations
armada go <prompt>             Dispatch a task (infers repo from CWD; repeat --task for several missions)
armada watch                   Live status
armada diff [mission]          Review changes
armada log <captain|mission>   Tail agent output
armada status                  System overview
armada inbox                   Items awaiting your attention
armada health                  Vessel health
armada doctor                  Health check
armada tui                     Terminal UI

armada mission  list|create|show|attempts|cancel|restart|retry
armada voyage   list|create|show|cancel|retry
armada vessel   list|add|import|remove
armada captain  list|add|update|stop|remove
armada freeze   tenant|server|employee|subtree|lineage|list
armada unfreeze <freeze>
armada lineage  list|show
armada fleet    list|add|remove
armada action   list|run|status|cancel
armada playbook list|add|show|remove
armada backlog  list|create|show|update|delete|reorder
armada server   start|status|stop|restart
armada config   show|set|init
armada mcp      install|remove|stdio
armada employee  list|show|priorities|stage-time|ladder|revisions|rollback
armada org      tree|apply|export|revert|advice
armada authority show|grant|revoke
armada model-profile list|show|update
armada battery  runs|cancel|report
```

**Configuration.** `armada config show` to see all settings. Key ones: `MaxCaptains` (concurrent agents), `StallThresholdMinutes` (stall detection), `LandingMode`, `DefaultRuntime`.

**Web dashboard.** Built-in web UI with live dashboards, diff viewer, log viewer, and settings editor. Served by the Admiral server at `http://localhost:7890/dashboard/`.

**REST API.** Full CRUD on port 7890 under `/api/v1/`. See [docs/REST_API.md](docs/REST_API.md).

**MCP tools.** Tools for fleets, vessels, voyages, missions, employees, executives, authority, the merge queue, the backlog and the rest of Armada. Any MCP client can drive Armada. See [docs/MCP_API.md](docs/MCP_API.md) and [docs/CLAUDE_CODE_HARNESS.md](docs/CLAUDE_CODE_HARNESS.md).

**Open models in the same pipeline.** Run Qwen3.8 or another open model through an `ApiEndpoint` captain next to
Opus and GPT-6.1. Give an employee a ladder so stuck work moves up to a stronger model, and keep the
pipeline's Judge strength rule on so a weak Judge cannot approve strong work. See [docs/OPEN_MODELS.md](docs/OPEN_MODELS.md).

**More than one account per CLI.** Bind captains to runtime logins to run three Claude subscriptions, or a Codex
subscription next to a Codex API key, on one machine. Each captain runs as its own account, a usage limit pauses only
the captains on that account, and a dispatch can ask for the login with the most headroom. Captains without a login
keep using the machine's default sign-in. See [docs/RUNTIME_LOGINS.md](docs/RUNTIME_LOGINS.md).

**Remote Admiral.** Run the Admiral on a server and use it from other machines: `armada profile add prod --server https://armada.example.com --token <bearer>`, then `--profile prod` (or `armada profile use prod`) on any command, `armada tui --profile prod`, and `armada mcp install --profile prod` for MCP clients. See [docs/REMOTE_SERVER.md](docs/REMOTE_SERVER.md).

---

## Install notes

### On WSL

On WSL, use `scripts/wsl2/` (WSL 2) or `scripts/wsl/` (WSL 1). They have the same script names as `scripts/linux/` and fix what breaks under WSL: Windows `dotnet`/`node`/`claude` shims on the PATH, `~/.dotnet/tools` missing from the PATH, CRLF checkouts, and (WSL 2) an Admiral on Windows that is not reachable at `localhost`.

### Native libraries on Linux and WSL

Building never loads these, so a missing one only shows when a program starts. The install-type scripts (`install`, `reinstall`, `update`, `install-startup`, `update-startup`) install what is missing themselves, with `sudo apt-get install -y` (or `dnf install -y`): ICU always, plus `xclip` for the TUI's clipboard and, on WSL, `wslu xdg-utils` for opening links. Set `INSTALL_SYSTEM_PACKAGES=0` to have them only list the packages (they still stop when ICU is missing). The `run-*` scripts only check, with `ldconfig`, and print the command:

- .NET itself needs ICU. Without it `dotnet` fails with "Couldn't find a valid ICU package installed on the system": `sudo apt install libicu-dev` (or the `libicuNN` package; Fedora: `sudo dnf install libicu`). The Admiral server needs nothing else.
- Harbor (an Avalonia desktop app) needs the X11 client libraries. WSLg supplies only the display, and the stock WSL images lack them, so Harbor fails with "Unable to load shared library 'libICE.so.6'" (or another of these): `sudo apt install libx11-6 libice6 libsm6 libxext6 libxrandr2 libxi6 libxcursor1 libxfixes3 libfontconfig1` (Fedora: `sudo dnf install libX11 libICE libSM libXext libXrandr libXi libXcursor libXfixes fontconfig`). `run-harbor` and `run-local` stop before building when they are missing; Harbor itself prints the same command and keeps running headless.
- The terminal UI (`armada tui`) copies with `wl-copy`, `xclip` or `xsel` (`sudo apt install xclip`) and opens links with `xdg-open`; under WSL install `sudo apt install wslu xdg-utils` so links reach the Windows browser through `wslview`.

### Behind an enterprise proxy or firewall

TLS-inspecting proxies make the dashboard's npm build fail with `SELF_SIGNED_CERT_IN_CHAIN`. Add `--insecure` (alias `-k` or `--no-strict-ssl`) to any install, update, reinstall, publish, mcp, or task script, for example `./scripts/linux/install.sh --insecure` or `scripts\windows\install.bat net10.0 --insecure` (framework first). The flag sets `NODE_TLS_REJECT_UNAUTHORIZED=0` and `npm_config_strict_ssl=false` for that run and propagates to every sub-script. It affects only npm and Node: `dotnet` and NuGet use the OS certificate store, so if `dotnet restore` also fails on certificates, an administrator must install the proxy's root CA. To avoid passing the flag each time, set `NODE_TLS_REJECT_UNAUTHORIZED=0` in your shell or run `npm config set strict-ssl false` once.

---

## Running with Docker

If you prefer Docker over a local .NET SDK install:

```bash
cd docker/armada
mkdir -m 700 secrets && openssl rand -base64 32 > secrets/master.key   # once: the key that encrypts stored secrets
export ARMADA_INITIAL_ADMIN_PASSWORD='choose-a-password'
export ARMADA_GRAFANA_ADMIN_PASSWORD='choose-another-password'
docker compose up -d
```

This starts the Armada server on port 7890 (REST and the built-in dashboard; MCP on 7891), a standalone React dashboard container on port 3000, and the bundled observability stack. Open `http://localhost:7890/dashboard` or `http://localhost:3000/dashboard/` in your browser.

Set both passwords (8+ characters) before `docker compose up`, in your shell or in a `.env` file next to `compose.yaml`, and sign in as `admin@armada` with the first one. Create a token for scripts with `armada token create` or under Settings > Access (the token is shown once).

Data is kept in `docker/armada/db/` and the volume `admiral-data`. Keep a copy of `secrets/master.key` apart from them. To stop: `docker compose down`. To reset all data: run `docker/armada/factory/reset.sh` (or `reset.bat` on Windows).

See [docs/DOCKER.md](docs/DOCKER.md) for full Docker details including volume layout, configuration, and building images from source.

---

## Authentication

All REST API endpoints except the health check (`GET /api/v1/status/health`) need a credential. People sign in, and programs use a token:

```bash
armada login                                   # admin@armada and your password
armada token create --name my-script           # asks for the password again, shows the token once
curl -H "Authorization: Bearer <token>" http://localhost:7890/api/v1/status
```

No password or token is known in advance. The first administrator's password is generated and shown once at the first start, or comes from `ARMADA_INITIAL_ADMIN_PASSWORD`. See [SECURITY.md](SECURITY.md).

Creating a tenant also creates a protected `admin@armada` user for it. Its password is the one you give, or a generated one that the answer shows once. The tenant starts without a token.

`IsAdmin` is the global admin flag. `IsTenantAdmin` is the tenant-scoped admin flag. The `admin@armada` user that a new tenant gets has `IsAdmin = false` and `IsTenantAdmin = true`.

The effective access tiers are:

- `IsAdmin = true`: full system-wide access.
- `IsAdmin = false`, `IsTenantAdmin = true`: full access within the user's tenant, including user and credential management in that tenant.
- `IsAdmin = false`, `IsTenantAdmin = false`: regular-user access limited to tenant-scoped visibility plus self-service on that user's own account and credentials.

Operational records are owned by both tenant and user.

`IsProtected` is server-controlled for tenants, users, and credentials. Protected objects cannot be deleted directly, and immutable fields such as IDs, ownership columns, and creation timestamps are preserved by the API on update.

User creation and user updates accept a plaintext `Password` field. Armada hashes the password server-side before storing it. If `Password` is omitted on update, the existing password is preserved. The dashboard Users modal supports both admin-managed password resets and self-service password changes.

Server stop, restart, rebuild, and rollback (`POST /api/v1/server/...`) always require a global admin (`IsAdmin = true`); tenant admins and regular users cannot shut the server down through the REST API.

For production use, create more users and tokens in the dashboard (Settings > Access) or through the API. See [docs/REST_API.md](docs/REST_API.md#authentication).
