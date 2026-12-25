# Claude Code as your harness

Connect Claude Code to Armada's MCP server and use natural language to orchestrate parallel AI agents across your repositories.

Claude Code is the harness here: the coding agent you work in. Through MCP it drives Armada, and Armada runs the work on
captains. See [GLOSSARY.md](GLOSSARY.md) for the terms.

## Prerequisites

1. **Armada installed** - `dotnet tool install -g Armada.Helm`
2. **Claude Code installed** - `npm install -g @anthropic-ai/claude-code`
3. **At least one vessel registered** - a git repository for agents to work in

## Setup

```bash
armada login          # once, with the Admiral running (armada server start)
armada mcp install
```

For Claude Code this does two things:

1. **Adds the Armada MCP server** to `~/.claude.json` (an `armada` entry under `mcpServers` with `"type": "http"` and your harness token; user-scoped, available from any directory)
2. **Installs the Armada agent** to `~/.claude/agents/armada.md` (a custom agent with full Armada context)

It also configures Codex, Gemini CLI, Cursor (`.cursor/mcp.json` in the current directory), and Mux, OpenCode, pi and Antigravity when they are installed, and writes an Armada-managed block into `AGENTS.md` and `GEMINI.md` in the current directory.

The command asks before each change; pass `--yes` to accept them all, or `--dry-run` to preview without writing. `armada mcp remove` undoes it.

## Launch

Start the Admiral server, then launch the Armada agent from any directory:

```bash
armada server start
claude --agent armada
```

The `armada` agent is a standalone Claude Code instance that:
- Knows Armada's domain model, workflows, and conventions
- Has access to all `mcp__armada__*` tools
- Is instructed to work only through Armada's MCP tools - no file editing, no bash
- Works from any directory, not tied to a project

## Default Permission Mode

Armada runs Claude Code captains with `--dangerously-skip-permissions` by default, so all tool calls are auto-approved without user prompts. To run a captain without it, set its **CLI tool permissions** to Refuse in the dashboard (or call the MCP tool `set_captain_cli_permission_policy` with `Refuse`; `set_employee_cli_permission_policy` does the same for one employee); the captain then runs with `--permission-mode acceptEdits --allowedTools mcp__armada`: edits are accepted, Armada's own MCP tools stay usable, and shell commands need an allow rule in the project's Claude Code settings. A policy on the employee wins over the captain's.

Each mission captain also gets a run token and is launched with `--setting-sources project,local --strict-mcp-config --mcp-config <per-launch file>`. It therefore reaches only Armada's MCP server, acting as the mission's employee, and ignores your user-level Claude Code settings and the other MCP servers in your configuration.

## Authentication

Every MCP call needs a token. `armada mcp install` makes a **harness token** for the person who is signed in, asks for the
password once, and writes it into the entry in `~/.claude.json`. The token acts with your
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

Claude Code cannot approve anything for you until you lend its token that right. It can always deny. Lend it when you want to answer from
your agent session, and name only the kinds you need:

```bash
armada token create --kind harness --name "Claude Code on this computer" --approve Proposal,MissionReview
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

Claude Code can also work with your organization, not only dispatch to it:

- **Talk to an executive** when you know the goal but not the missions: what to do next, work across several repositories, or
  anything its organization already looks after. It plans, dispatches what its authority covers and asks you for the rest. Say
  "Ask VP Product what is left for the release."
- **Dispatch by hand** when you know which files change and what the result must be. It is shorter and needs no executive.
- **Ask an employee as a tool.** On the page of an executive, a manager or a remote employee in the dashboard, you can offer it as an
  MCP tool. It then shows up in Claude Code's tool list, as `employee_` and its handle unless you name it. Restart Claude Code to see it. An
  employee that only builds or judges takes no questions this way: start a conversation with it or dispatch to it. See
  [REMOTE_EMPLOYEES.md](REMOTE_EMPLOYEES.md#employees-as-mcp-tools).

## Verify It Works

In the agent session, type:

> "Check Armada status."

Claude will call `status` and report active captains, missions, and voyages. If it doesn't recognize the tool, verify the Admiral is running and check `claude mcp list` for the armada entry.

## Dispatching a Mission Tree

When one mission needs another's code, dispatch both in one `dispatch` call: give the first a `key` and the dependent one a matching `parentKey`. The child starts after its parent finishes and builds on its branch; missions without a `parentKey` run in parallel. Give each mission `ownedPaths` (the files or directories it may change), and never let two missions that can run at the same time own the same file. Before adding more work, call `vessel_concurrency` to see the vessel's free voyage slots and waiting missions, and `voyage_tree` to see a voyage's missions as a tree. A CLI captain runs one mission at a time, so N parallel missions need N captains. See [`INSTRUCTIONS_FOR_CLAUDE_CODE.md`](INSTRUCTIONS_FOR_CLAUDE_CODE.md#dispatching-a-mission-tree) and [SCHEDULING.md](SCHEDULING.md#capacity).

## Choosing who runs a mission

Since 1.6.0 a `dispatch` call (and `create_mission`) can say who runs the work with a `captainTarget`: a captain (`kind` `Captain`, `captainId`), any captain on a runtime login (`Login`, `loginId`), or any captain of a runtime (`Runtime`, `runtime`, optional `model`), with an optional `strategy` (`MostRemainingAllowance` is lowest usage, measured per login) and `strict` to wait instead of falling back. A top-level `captainTarget` is the default for every mission in the call, for example `{ "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance", "strict": true }` for whichever Claude Code login has the most headroom. List logins with `enumerate` (`entityType` `runtime_logins`) and check the choice first with `preview_captain_selection`. See [`INSTRUCTIONS_FOR_CLAUDE_CODE.md`](INSTRUCTIONS_FOR_CLAUDE_CODE.md#choosing-who-runs-a-mission), [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160) and [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md).

## Mixed pipelines and failed missions

Each mission in a `dispatch` call can name an `employee` and a `mode` (`Implementation`, `Audit`,
`Research`). A pipeline with several stages assigns its own employees instead. A pipeline can mix
open models such as Qwen3.8 with Opus and GPT-6.1: an employee's ladder moves a stuck stage up to a stronger
model on the same branch, and the pipeline's Judge strength rule keeps a weak reviewer from approving strong work. When a
mission does fail, call `get_mission_attempts` before redispatching to see what Armada already tried, and
`get_mission_submissions` for the reviewer's findings. See [OPEN_MODELS.md](OPEN_MODELS.md).

## Quick Start

> "Show me all fleets and vessels."

> "Register a new vessel for https://github.com/org/repo in the default fleet, then dispatch a voyage to add input validation to all REST API endpoints."

> "Check on voyage vyg_abc123. If any missions failed, look at the logs and redispatch with better prompts."

> "Refactor the authentication system. Decompose into parallel missions and dispatch them."

## Project-Scoped Orchestration

If you want Claude Code to orchestrate Armada from within a specific project (not as a standalone agent), add to your project's `CLAUDE.md`:

```markdown
## Armada Integration

This project is managed by Armada. When asked to perform large tasks:
1. Use `enumerate({ entityType: "vessels" })` to find this repository's vessel ID
2. Decompose work into missions that touch **non-overlapping files** - never assign the same file to two missions
3. For monolithic/shared files, combine all changes into a single mission, make the dependent mission a child (`key` and `parentKey` in one dispatch), or chain sequential voyages
4. Use `dispatch` to create a voyage with missions (include explicit file paths in descriptions and `ownedPaths`)
5. Check `vessel_concurrency` before adding more work; monitor with `voyage_status` and `voyage_tree` until complete
6. Do NOT dispatch a second voyage that touches the same files while a prior voyage is still running
7. Review results and redispatch failures if needed

Vessel ID: vsl_xxxxxxxx
Fleet ID: flt_xxxxxxxx
```

For full tool reference and decision-making guidance, see [`INSTRUCTIONS_FOR_CLAUDE_CODE.md`](INSTRUCTIONS_FOR_CLAUDE_CODE.md).

---

## Appendix: Manual Configuration

If you prefer to configure MCP manually instead of using `armada mcp install`:

**Add MCP server** (user-scoped, works from any directory):

```bash
claude mcp add --transport http --scope user armada http://localhost:7891/mcp --header "Authorization: Bearer <token>"
```

Or add directly to `~/.claude.json`:

```json
{
  "mcpServers": {
    "armada": {
      "type": "http",
      "url": "http://localhost:7891/mcp",
      "headers": { "Authorization": "Bearer <token>" }
    }
  }
}
```

**Stdio Transport** - Armada runs as a subprocess instead of over HTTP:

```bash
claude mcp add --scope user armada -- armada mcp stdio
```

The stdio bridge passes each message to the running Admiral's MCP endpoint, so it offers the same tools as HTTP. It sends the harness token that `armada mcp install` stored, or the one in `ARMADA_TOKEN`. It takes `--server`, `--profile` and `--mcp-url` like every other command. Until 2.0.0 it opened the database itself and needed no credential and no Admiral; now it needs both.

**Install the agent manually** - create `~/.claude/agents/armada.md` with the agent definition. `armada mcp install --dry-run` shows where it goes; the content is generated by `GenerateAgentDefinition` in `src/Armada.Helm/Commands/McpConfigHelper.cs`.
