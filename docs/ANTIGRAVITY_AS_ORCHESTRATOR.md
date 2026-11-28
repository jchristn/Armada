# Antigravity as Orchestrator

Connect the Google Antigravity CLI (`agy`) to Armada's MCP server and use natural language to orchestrate parallel AI
agents across your repositories.

## Prerequisites

1. **Armada installed** - `dotnet tool install -g Armada.Helm`
2. **Antigravity CLI installed** - see the [Antigravity CLI install guide](https://antigravity.google/docs/install?tab=cli); the command is `agy`
3. **At least one vessel registered** - a git repository for agents to work in

## Setup

```bash
armada mcp install
```

This writes the MCP configuration for all supported tools. When `agy` is on your PATH it runs
`agy mcp add --type http armada http://localhost:7891/mcp`, which writes `~/.gemini/config/mcp_config.json`. If you
prefer to edit manually, the entry looks like this:

```json
{
  "mcpServers": {
    "armada": {
      "disabled": false,
      "serverUrl": "http://localhost:7891/mcp"
    }
  }
}
```

The command asks before each change; pass `--yes` to accept them all, or `--dry-run` to preview without writing.
`armada mcp remove` runs `agy mcp remove armada`.

`agy` keeps MCP servers in its profile directory (`~/.gemini` by default, or the directory given with `--gemini_dir`),
so an Antigravity runtime login with its own directory needs its own entry: run
`agy --gemini_dir <login directory> mcp add --type http armada http://localhost:7891/mcp` once for that login.

## Default Permission Mode

Armada runs Antigravity captains in print mode with `--dangerously-skip-permissions`, so tool calls are auto-approved
without prompts. To run a captain without it, untick **Auto-approve agent tool use** when editing the captain in the
dashboard (or pass `autoApprove: false` to the `create_captain` / `update_captain` MCP tools). Print mode then runs in
`request-review` mode and declines every tool call that needs approval, because there is nobody to ask, so a captain
without auto-approve can read but not change the dock. `agy --mode` is not available in print mode.

## Permission Modes for the Orchestrator

When you run `agy` yourself as the orchestrator, interactive sessions ask before each tool call by default.
`--mode accept-edits` approves edits only, `--mode auto` lets the agent decide, and `--dangerously-skip-permissions`
approves everything. Because the orchestrator only calls Armada MCP tools, auto-approving is convenient; keep the
default if you want to confirm each dispatch:

```bash
agy --dangerously-skip-permissions --print "Check Armada status and dispatch a test voyage"
```

## Authentication

The Admiral accepts MCP calls without a credential only while it listens on a loopback hostname (`rest.hostname` is `localhost`, `::1`, or a `127.x.x.x` address), the caller connects from the same machine, and `Mcp.AllowUnauthenticatedLoopback` is true (the default). Those calls act as the default tenant's tenant admin. If the Admiral is bound to any other hostname, or the setting is false, every MCP call must carry a credential: `Authorization: Bearer <token>`, `X-Token`, or `X-Api-Key`. With `agy mcp add`, pass the header as `--header "Authorization: Bearer <token>"`.

`armada mcp install` writes the MCP URL with the host the listener is bound with (for example `http://127.0.0.1:7891/mcp` when `rest.hostname` is `127.0.0.1`), because the listener answers only that host; the examples below use the default `localhost`.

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

Each mission in a `dispatch` call can name a `persona` and a `mode` (`Implementation`, `Audit`, `Research`). Armada
applies them, except that a multi-stage pipeline still assigns its own personas. A pipeline can mix open models with
frontier models: a persona's escalation ladder moves a stuck stage up to a stronger model on the same branch, and the
pipeline's Judge strength rule keeps a weak Judge from approving strong work. When a mission does fail, call
`get_mission_attempts` before redispatching to see what Armada already tried, and `get_mission_submissions` for the
Judge's findings. See [OPEN_MODELS.md](OPEN_MODELS.md).

## Antigravity captains

- **Command and output.** Armada runs `agy --output-format stream-json [--dangerously-skip-permissions] [--model <id>] [--effort <level>] --print <prompt>`
  in the dock. The final message is the `result` event's `response`; a `result` with status `ERROR` fails the mission
  and its error text is classified (sign-in, quota, unknown model). Model ids are the first column of `agy models`
  (for example `gemini-4-neon-high`); the captain's reasoning effort maps to `--effort` (Minimal and Low to `low`,
  Medium to `medium`, High to `high`).
- **Prompt as an argument.** `agy` does not read a text prompt from stdin, so the prompt is passed as the value of
  `--print`. On Windows a command line is limited to 32,767 characters, which bounds the prompt size there.
- **Auto-updater.** Armada sets `AGY_CLI_DISABLE_AUTO_UPDATE=true` for every captain run.
- **MCP.** `agy` reads MCP servers only from its profile directory, so per-launch isolation and Ask Armada approval
  gating are not available for Antigravity captains yet; they reach Armada through the entry `armada mcp install`
  writes.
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

**HTTP Transport (recommended)** - requires Admiral server running (`armada server start`):

```json
{
  "mcpServers": {
    "armada": {
      "serverUrl": "http://localhost:7891/mcp"
    }
  }
}
```

**Stdio Transport** - Armada runs as a subprocess instead of over HTTP (`agy mcp add armada armada mcp stdio`):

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

The stdio bridge opens the local Armada database directly, so the MCP connection needs no HTTP listener and no credential. It works only on the Admiral host, missions still run only while the Admiral server is running, and it lists the same tools as the HTTP MCP server, but `stop_server` and the fleet action tools (`create_fleet_action`, `update_fleet_action`, `delete_fleet_action`, `run_fleet_action`, `fleet_action_run_status`, `cancel_fleet_action_run`) need the Admiral process and answer an `Unavailable` error over stdio; use the HTTP endpoint for them.
