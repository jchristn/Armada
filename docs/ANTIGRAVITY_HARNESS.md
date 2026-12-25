# Antigravity as your harness

Connect the Google Antigravity CLI (`agy`) to Armada's MCP server and use natural language to orchestrate parallel AI
agents across your repositories.

Antigravity is the harness here: the coding agent you work in. Through MCP it drives Armada, and Armada runs the work on
captains. See [GLOSSARY.md](GLOSSARY.md) for the terms.

## Prerequisites

1. **Armada installed** - `dotnet tool install -g Armada.Helm`
2. **Antigravity CLI installed** - see the [Antigravity CLI install guide](https://antigravity.google/docs/install?tab=cli); the command is `agy`
3. **At least one vessel registered** - a git repository for agents to work in

## Setup

```bash
armada login          # once, with the Admiral running (armada server start)
armada mcp install
```

This writes the MCP configuration for all supported tools. When `agy` is on your PATH it adds an `armada` entry to
`~/.gemini/config/mcp_config.json` that starts `armada mcp stdio`, the bridge to the running Admiral. The entry holds no
token.

The command asks before each change; pass `--yes` to accept them all, or `--dry-run` to preview without writing.
`armada mcp remove` takes the entry out.

**Antigravity as your harness and as a captain needs two profiles.** `agy` reads MCP servers only from its profile directory
(`~/.gemini`, or the directory given with `--gemini_dir`), and Armada cannot keep an entry there out of a launch. A captain
must not act with your token, so Armada refuses to start an Antigravity captain while its profile holds an Armada entry, and
`armada doctor` reports the entry under `Harness entries`. If you use `agy` for both, give the captain a
[runtime login](RUNTIME_LOGINS.md) with a directory of its own. `armada mcp install --yes` leaves Antigravity out when a
captain uses `~/.gemini`; without `--yes` it asks.

## Default Permission Mode

Armada runs Antigravity captains in print mode with `--dangerously-skip-permissions`, so tool calls are auto-approved
without prompts. To run a captain without it, set its **CLI tool permissions** to Refuse in the dashboard (or call the MCP tool `set_captain_cli_permission_policy` with `Refuse`; `set_employee_cli_permission_policy` does the same for one employee). Print mode then runs in
`request-review` mode and declines every tool call that needs approval, because there is nobody to ask, so a captain
without auto-approve can read but not change the dock. `agy --mode` is not available in print mode.

## Permission Modes for Your Own Sessions

When you run `agy` yourself as your harness, interactive sessions ask before each tool call by default.
`--mode accept-edits` approves edits only, `--mode auto` lets the agent decide, and `--dangerously-skip-permissions`
approves everything. Because these sessions only call Armada MCP tools, auto-approving is convenient; keep the
default if you want to confirm each dispatch:

```bash
agy --dangerously-skip-permissions --print "Check Armada status and dispatch a test voyage"
```

## Authentication

Every MCP call needs a token. `armada mcp install` makes a **harness token** for the person who is signed in, asks for the
password once, and keeps it in the credential store that `armada login` uses, where the bridge finds it, so it is not in the profile. The token acts with your
permissions on the MCP endpoint and nowhere else: REST and the WebSocket refuse it. It is also refused the acts that only a
person may do, such as approving a deployment (`PersonOnly`), unless you lend it that kind of approval
([below](#let-it-approve-for-you)). `armada token list` shows it. `armada mcp remove` takes the entries out and revokes
it; `armada token revoke <id>` revokes it alone. An entry that a 1.x version installed has no harness token and stops
working with 2.0.0: run `armada mcp install` again.

For an entry that you write yourself, make a token with `armada token create --kind harness --name <name>` and use it as
`<token>` below. The stdio bridge takes it from the environment variable `ARMADA_TOKEN` when `armada mcp install` has not
stored one.

`armada mcp install` writes the MCP URL with the host the listener is bound with (for example `http://127.0.0.1:7891/mcp` when `rest.hostname` is `127.0.0.1`), because the listener answers only that host; the examples below use the default `localhost`.

## Let it approve for you

Antigravity cannot approve anything for you until you lend its token that right. It can always deny. Lend it when you want to answer from
your agent session, and name only the kinds you need:

```bash
armada token create --kind harness --name "Antigravity on this computer" --approve Proposal,MissionReview
armada mcp install --token <token>     # puts that token in the entries
```

The first command asks for your password. The kinds are `Proposal`, `Deployment`, `MissionReview` and `CommandRequest`. A lent
approval counts as yours and covers one act at a time: granting authority, hiring and "allow from now on" stay with you in
Armada. Take it back with `armada token revoke <id>`. See
[AUTHORITY.md](AUTHORITY.md#lending-an-approval-to-a-harness-token).

## Where the token is kept

The token acts as you, so whoever can read it can do what you lent it. On most computers the Admiral, the captains and your own
agents run under one account. That is the **Shared account** level: a captain that runs any command can read the token too.
Do not lend approvals there unless you accept that. To keep captains away from the token, run them on a Harbor under another
account. `armada doctor` states your level, and **Tokens That Approve** names each token that was lent an approval. See
[CONTAINMENT.md](CONTAINMENT.md).

## Employees and executives

Antigravity can also work with your organization, not only dispatch to it:

- **Talk to an executive** when you know the goal but not the missions: what to do next, work across several repositories, or
  anything its organization already looks after. It plans, dispatches what its authority covers and asks you for the rest. Say
  "Ask VP Product what is left for the release."
- **Dispatch by hand** when you know which files change and what the result must be. It is shorter and needs no executive.
- **Ask an employee as a tool.** On the page of an executive, a manager or a remote employee in the dashboard, you can offer it as an
  MCP tool. It then shows up in Antigravity's tool list, as `employee_` and its handle unless you name it. Restart Antigravity to see it. An
  employee that only builds or judges takes no questions this way: start a conversation with it or dispatch to it. See
  [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md#employees-as-mcp-tools).

## Verify It Works

Start the Admiral server (`armada server start`), then:

```bash
agy --print "Check Armada status and tell me what's running."
```

Antigravity will call `status` and report active captains, missions, and voyages.

## Giving Antigravity Full Instructions

For Antigravity to effectively orchestrate Armada, paste the contents of [`INSTRUCTIONS_FOR_ANTIGRAVITY.md`](INSTRUCTIONS_FOR_ANTIGRAVITY.md) into your project instructions (for example `AGENTS.md`). That document contains the complete tool reference, workflow patterns, and decision-making guidance Antigravity needs to manage fleets, voyages, missions, and captains.

## Dispatching a Mission Tree

When one mission needs another's code, dispatch both in one `dispatch` call: give the first a `key` and the dependent one a matching `parentKey`. The child starts after its parent finishes and builds on its branch; missions without a `parentKey` run in parallel. Give each mission `ownedPaths` (the files or directories it may change), and never let two missions that can run at the same time own the same file. Before adding more work, call `vessel_concurrency` to see the vessel's free voyage slots and waiting missions, and `voyage_tree` to see a voyage's missions as a tree. A CLI captain runs one mission at a time, so N parallel missions need N captains. See [`INSTRUCTIONS_FOR_ANTIGRAVITY.md`](INSTRUCTIONS_FOR_ANTIGRAVITY.md#dispatching-a-mission-tree) and [SCHEDULING.md](SCHEDULING.md#capacity).

## Choosing who runs a mission

Since 1.6.0 a `dispatch` call (and `create_mission`) can say who runs the work with a `captainTarget`: a captain (`kind` `Captain`, `captainId`), any captain on a runtime login (`Login`, `loginId`), or any captain of a runtime (`Runtime`, `runtime`, optional `model`), with an optional `strategy` (`MostRemainingAllowance` is lowest usage, measured per login) and `strict` to wait instead of falling back. A top-level `captainTarget` is the default for every mission in the call, for example `{ "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance", "strict": true }` for whichever Claude Code login has the most headroom. List logins with `enumerate` (`entityType` `runtime_logins`) and check the choice first with `preview_captain_selection`. See [`INSTRUCTIONS_FOR_ANTIGRAVITY.md`](INSTRUCTIONS_FOR_ANTIGRAVITY.md#choosing-who-runs-a-mission), [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160) and [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md).

## Mixed pipelines and failed missions

Each mission in a `dispatch` call can name an `employee` and a `mode` (`Implementation`, `Audit`, `Research`). Armada
applies them, except that a multi-stage pipeline still assigns its own employees. A pipeline can mix open models with
frontier models: an employee's ladder moves a stuck stage up to a stronger model on the same branch, and the
pipeline's Judge strength rule keeps a weak reviewer from approving strong work. When a mission does fail, call
`get_mission_attempts` before redispatching to see what Armada already tried, and `get_mission_submissions` for the
reviewer's findings. See [OPEN_MODELS.md](OPEN_MODELS.md).

## Antigravity captains

- **Command and output.** Armada runs `agy --output-format stream-json [--dangerously-skip-permissions] [--model <id>] [--effort <level>] --print <prompt>`
  in the dock. The final message is the `result` event's `response`; a `result` with status `ERROR` fails the mission
  and its error text is classified (sign-in, quota, unknown model). Model ids are the first column of `agy models`
  (for example `gemini-4-neon-high`); the captain's reasoning effort maps to `--effort` (Minimal and Low to `low`,
  Medium to `medium`, High to `high`).
- **Prompt as an argument.** `agy` does not read a text prompt from stdin, so the prompt is passed as the value of
  `--print`. On Windows a command line is limited to 32,767 characters, which bounds the prompt size there.
- **Auto-updater.** Armada sets `AGY_CLI_DISABLE_AUTO_UPDATE=true` for every captain run.
- **MCP.** `agy` reads MCP servers only from its profile directory, so a captain cannot be handed its run token and has no
  Armada tools; it reports through its output. A captain whose profile holds an Armada entry is refused at launch (see
  [Setup](#setup)). Asking in Armada before a command is not available for it.
- **Logins.** Google-account logins run with `--gemini_dir <login directory>`, `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`
  and a nonempty `SSH_CONNECTION`. Before a Google-account session Armada checks that the `agy` executable honors the
  profile directory and the file token store, and refuses the launch only if one of them is missing or the version is
  below the configured minimum (1.5.7). See [CAPTAINS.md](CAPTAINS.md#antigravity).

## Quick Start

> "Register this repository as a vessel in the default fleet, then dispatch a voyage to add input validation to all REST API endpoints."

> "Check on voyage vyg_abc123. If any missions failed, look at the events and redispatch with better prompts."

> "Refactor the authentication system. Decompose into parallel missions and dispatch them."

---

## Appendix: Manual Configuration

If you prefer to configure MCP manually instead of using `armada mcp install`, add to `~/.gemini/config/mcp_config.json`
(or use `agy mcp add`):

**HTTP Transport** - the entry holds the token (`agy mcp add` takes it with `--header "Authorization: Bearer <token>"`; not tried against an Admiral):

```json
{
  "mcpServers": {
    "armada": {
      "serverUrl": "http://localhost:7891/mcp",
      "headers": { "Authorization": "Bearer <token>" }
    }
  }
}
```

**Stdio Transport** (what `armada mcp install` uses; by hand `agy mcp add armada armada mcp stdio`):

```json
{
  "mcpServers": {
    "armada": {
      "command": "armada",
      "args": ["mcp", "stdio"]
    }
  }
}
```

The stdio bridge passes each message to the running Admiral's MCP endpoint, so it offers the same tools as HTTP. It sends the harness token that `armada mcp install` stored, or the one in `ARMADA_TOKEN`. It takes `--server`, `--profile` and `--mcp-url` like every other command. Until 2.0.0 it opened the database itself and needed no credential and no Admiral; now it needs both.
