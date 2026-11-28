# Cursor as Orchestrator

Connect Cursor to Armada's MCP server and use natural language to orchestrate parallel AI agents across your repositories.

## Prerequisites

1. **Armada installed** - `dotnet tool install -g Armada.Helm`
2. **Cursor installed** - Download from [cursor.com](https://cursor.com); install the `cursor-agent` CLI separately if you want to orchestrate from a terminal (Armada's Cursor captains also run through `cursor-agent`)
3. **At least one vessel registered** - a git repository for agents to work in

## Setup

```bash
armada mcp install
```

This writes the MCP configuration for all supported tools. For Cursor it writes `.cursor/mcp.json` in the current directory (project-scoped, so run it from the project root you open in Cursor) and an Armada-managed block in `AGENTS.md` there. If you prefer to edit manually, use:

```json
{
  "mcpServers": {
    "armada": {
      "url": "http://localhost:7891/mcp",
      "transport": "http"
    }
  }
}
```

The command asks before each change; pass `--yes` to accept them all, or `--dry-run` to preview without writing.

## Default Permission Mode

Armada runs Cursor captains in print mode (`cursor-agent -p`) with `--force` by default, so tool calls proceed without approval prompts. To run a captain without it, untick **Auto-approve agent tool use** when editing the captain in the dashboard (or pass `autoApprove: false` to the `create_captain` / `update_captain` MCP tools); the captain then runs without `--force`.

## Authentication

The Admiral accepts MCP calls without a credential only while it listens on a loopback hostname (`rest.hostname` is `localhost`, `::1`, or a `127.x.x.x` address), the caller connects from the same machine, and `Mcp.AllowUnauthenticatedLoopback` is true (the default). Those calls act as the default tenant's tenant admin. If the Admiral is bound to any other hostname, or the setting is false, every MCP call must carry a credential: `Authorization: Bearer <token>`, `X-Token`, or `X-Api-Key`.

`armada mcp install` writes the MCP URL with the host the listener is bound with (for example `http://127.0.0.1:7891/mcp` when `rest.hostname` is `127.0.0.1`), because the listener answers only that host; the examples below use the default `localhost`.

## Using Cursor Agent Mode

Cursor's Agent mode (the default Composer mode) is the natural fit for orchestration. In Agent mode, Cursor calls MCP tools autonomously, reasons about results, and chains operations together.

### Via Composer (GUI)

1. Ensure the Armada MCP server shows as connected in Settings > MCP
2. Open Composer (Cmd/Ctrl+I)
3. Type your orchestration prompt

### Via CLI

```bash
cursor-agent -p "Check Armada status and dispatch a voyage to add tests"
```

Run it from the project directory that holds `.cursor/mcp.json`; `cursor-agent mcp list` shows the servers it loaded.

## Verify It Works

Start the Admiral server (`armada server start`), then open Composer and type:

> "Check Armada status and tell me what's running."

Cursor will call `status` and report active captains, missions, and voyages.

## Giving Cursor Full Instructions

For Cursor to effectively orchestrate Armada, paste the contents of [`INSTRUCTIONS_FOR_CURSOR.md`](INSTRUCTIONS_FOR_CURSOR.md) into your project rules or system prompt. That document contains the complete tool reference, workflow patterns, and decision-making guidance Cursor needs to manage fleets, voyages, missions, and captains.

## Dispatching a Mission Tree

When one mission needs another's code, dispatch both in one `dispatch` call: give the first a `key` and the dependent one a matching `parentKey`. The child starts after its parent finishes and builds on its branch; missions without a `parentKey` run in parallel. Give each mission `ownedPaths` (the files or directories it may change), and never let two missions that can run at the same time own the same file. Before adding more work, call `vessel_concurrency` to see the vessel's free voyage slots and waiting missions, and `voyage_tree` to see a voyage's missions as a tree. A CLI captain runs one mission at a time, so N parallel missions need N captains. See [`INSTRUCTIONS_FOR_CURSOR.md`](INSTRUCTIONS_FOR_CURSOR.md#dispatching-a-mission-tree) and [SCHEDULING.md](SCHEDULING.md#capacity).

## Choosing who runs a mission

Since 1.6.0 a `dispatch` call (and `create_mission`) can say who runs the work with a `captainTarget`: a captain (`kind` `Captain`, `captainId`), any captain on a runtime login (`Login`, `loginId`), or any captain of a runtime (`Runtime`, `runtime`, optional `model`), with an optional `strategy` (`MostRemainingAllowance` is lowest usage, measured per login) and `strict` to wait instead of falling back. A top-level `captainTarget` is the default for every mission in the call, for example `{ "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance", "strict": true }` for whichever Claude Code login has the most headroom. List logins with `enumerate` (`entityType` `runtime_logins`) and check the choice first with `preview_captain_selection`. See [`INSTRUCTIONS_FOR_CURSOR.md`](INSTRUCTIONS_FOR_CURSOR.md#choosing-who-runs-a-mission), [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160) and [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md).

## Mixed pipelines and failed missions

From 1.5.0 each mission in a `dispatch` call can name a `persona` and a `mode` (`Implementation`, `Audit`,
`Research`). Armada applies them, except that a multi-stage pipeline still assigns its own personas; earlier
releases accepted `persona` over MCP and dropped it. A pipeline can mix
open models such as Qwen3.8 with Opus and GPT-6.1: a persona's escalation ladder moves a stuck stage up to a stronger
model on the same branch, and the pipeline's Judge strength rule keeps a weak Judge from approving strong work. When a
mission does fail, call `get_mission_attempts` before redispatching to see what Armada already tried, and
`get_mission_submissions` for the Judge's findings. See [OPEN_MODELS.md](OPEN_MODELS.md).

## Quick Start

> "Register this repository as a vessel in the default fleet, then dispatch a voyage to add input validation to all REST API endpoints."

> "Check on voyage vyg_abc123. If any missions failed, look at the events and redispatch with better prompts."

> "Refactor the authentication system. Decompose into parallel missions and dispatch them."

---

## Appendix: Manual Configuration

If you prefer to configure MCP manually instead of using `armada mcp install`, add to `.cursor/mcp.json` (or Cursor Settings > MCP):

**HTTP Transport (recommended)** - requires Admiral server running (`armada server start`):

```json
{
  "mcpServers": {
    "armada": {
      "url": "http://localhost:7891/mcp",
      "transport": "http"
    }
  }
}
```

**Stdio Transport** - Armada runs as a subprocess instead of over HTTP:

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
