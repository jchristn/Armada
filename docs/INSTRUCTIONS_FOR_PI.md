> **This document is meant to be provided to pi as system context and paired with an MCP config that points at Armada.** It gives pi everything it needs to orchestrate and interact with Armada. Copy the contents below into an `AGENTS.md` (or `APPEND_SYSTEM.md`) context file that pi loads.

---

## Installing pi

[pi](https://pi.dev) is a provider-neutral terminal coding agent; its command is `pi`. Install it with one of:

```bash
# macOS / Linux
curl -fsSL https://pi.dev/install.sh | sh

# Windows (PowerShell)
powershell -c "irm https://pi.dev/install.ps1 | iex"

# Any OS with Node.js 22.19 or later
npm install -g --ignore-scripts @earendil-works/pi-coding-agent
```

Confirm it is on your PATH with `pi --help`; the first line reads `pi - AI coding assistant ...`. (`pi --version` prints a bare version number such as `1.4.0`.) Update it later with `pi update`. pi keeps its configuration in `~/.pi/agent` (override with the `PI_CODING_AGENT_DIR` environment variable): `settings.json`, `models.json`, `auth.json`, `mcp.json`, and more.

## Connecting pi to Armada over MCP

pi talks to Armada through Armada's MCP server. The Admiral serves the modern **MCP Streamable HTTP** transport at `http://localhost:7891/mcp` (MCP port 7891; REST is on 7890). This is the recommended way to connect. If `rest.hostname` is a loopback address such as `127.0.0.1`, use that host in the URL instead of `localhost` (the listener answers only the host it is bound with). pi's MCP support is built in; it reads servers from `~/.pi/agent/mcp.json` and, in trusted projects, `.pi/mcp.json`, under an `mcpServers` block. The `pi mcp` command group manages them.

`armada mcp install` (after `armada login`) does all of this for you, with a harness token of its own. To write the entry yourself, make a token with `armada token create --kind harness --name pi` and send it as `Authorization: Bearer <token>`. Add it to the server entry's `headers` object (`"headers": { "Authorization": "Bearer <token>" }`). Header values support `${ENV}` expansion, so you can keep the token in an environment variable instead of the file.

### Option A - `armada mcp install`

When pi is installed (`pi` is on PATH), `armada mcp install` writes an `armada` entry under `mcpServers` in `~/.pi/agent/mcp.json` (or `$PI_CODING_AGENT_DIR/mcp.json`), keeping every other entry in that file. The harness token is in that file in plain text, so the command makes the file readable by you alone.

List the configured servers and their live state:

```bash
pi mcp list
```

Once the Admiral is running, the `armada` row shows its discovered tools. If the Admiral is not up yet you will see a connection error instead (and `pi mcp list` exits 1). Start it with `armada server start` and re-run `pi mcp list`.

### Option B - Config file (headless / scripted runs)

You can edit `~/.pi/agent/mcp.json` directly instead of using the CLI. Add an `http` server that points at the Admiral's MCP path:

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

To keep the token out of the file, reference an environment variable in the header. Do not name it `ARMADA_MCP_TOKEN`: that is the run token of a captain.

```json
{
  "mcpServers": {
    "armada": {
      "type": "http",
      "url": "http://localhost:7891/mcp",
      "headers": { "Authorization": "Bearer ${ARMADA_TOKEN}" }
    }
  }
}
```

pi loads this file on startup, so the Armada tools (named `mcp__armada__<tool>`) are available to every interactive session and every headless `pi -p` run:

```bash
pi -p "what is the status of the fleet?"
```

### Option C - stdio bridge (fallback)

Armada's **stdio bridge** (`armada mcp stdio`) passes each message to the running Admiral's MCP endpoint, so it offers the same tools as HTTP. It sends the harness token that `armada mcp install` stored, or the one in `ARMADA_TOKEN`. It takes `--server`, `--profile` and `--mcp-url` like every other command. Until 2.0.0 it opened the database itself and needed no credential and no Admiral; now it needs both. Register it as a stdio server so pi launches Armada as a subprocess:

```bash
pi mcp add armada -- armada mcp stdio
```

### Registering a pi captain in Armada

Armada drives pi headlessly, so a pi captain is just a captain whose runtime is `Pi`:

```bash
armada captain add pi-1 --runtime pi --model anthropic/claude-sonnet-4-5
```

The `--model` value is a pi `provider/id` identifier, the same form `pi --model` expects. Authenticate the provider before dispatching (an API key environment variable such as `ANTHROPIC_API_KEY` or `OPENAI_API_KEY`, or a login stored in `~/.pi/agent/auth.json`). Check readiness with:

```bash
pi auth check --provider anthropic --no-refresh
```

It exits 0 (`ready`) when the provider can be used and 1 (`not_ready`) otherwise; `--no-refresh` keeps it from refreshing OAuth tokens.

#### How Armada launches pi

For each mission or conversation turn Armada runs, in the dock (or turn) working directory:

```bash
pi -p --mode json --no-session [--approve] [--model provider/id] [--thinking off|minimal|low|medium|high] \
   [--exclude-tools bash,powershell | --extension <armada bin>/Pi/armada-permission-gate.ts] [@<prompt file>]
```

- The prompt is written to pi's stdin, never on the command line. On Windows Armada writes it to a temporary file and passes `@<file>` instead (pi reads the file into the first message), because stdin delivery through pi's npm `.cmd` wrapper has not been verified there; the file is deleted when pi exits.
- `--mode json` makes pi print one JSON event per line. Armada reads token usage and cost from each assistant `message_end` usage block, so pi captains report exact cost.
- pi exits 0 in JSON mode even when the provider fails, so Armada inspects the final assistant message's `stopReason`: `error`, `aborted`, or `length` marks the run as failed.
- A captain's reasoning effort maps to `--thinking`.
- `--no-session` keeps pi from writing session files.
- Armada stops pi with SIGTERM plus a process tree kill (never SIGINT, which can leave a running `bash` tool child orphaned).

#### Mission instructions

Per directory, pi loads only one context file: `AGENTS.override.md`, else `AGENTS.md`, else `CLAUDE.md`. Armada therefore writes pi mission instructions to `AGENTS.override.md` in the dock, carrying the repository's own `AGENTS.md` (or `CLAUDE.md`) into it so the project guidance is not lost. A repository that already commits `AGENTS.override.md` keeps it; Armada prepends the mission instructions.

#### Armada MCP binding for captains

pi has no per-invocation MCP flag, so Armada writes `<workdir>/.pi/mcp.json` with an `armada` http server whose header is `X-Token: ${ARMADA_MCP_TOKEN}`. The token itself is passed only in the `ARMADA_MCP_TOKEN` environment variable of the pi process; it is never written to disk or placed on the command line. In a dock, `.pi/mcp.json` is added to the worktree's `info/exclude` so it is never committed, and Armada deletes it when pi exits (before the mission's exit is handled). If the repository already has its own `.pi/mcp.json`, its servers are kept, the Armada entries are added, and the original file is restored after pi exits. A generated file left behind by an Admiral that stopped mid-launch is removed by orphan recovery. The Armada server uses pi's `deferred` tool exposure, so the model loads Armada tools with `tool_search` and then calls them as `mcp__armada__<tool>` (for example `mcp__armada__status`).

Armada passes `--approve` so the headless run trusts the project and loads `.pi/mcp.json`. **Risk:** `--approve` also makes pi load the repository's own `.pi/extensions` and `.pi/settings.json`. A captain already runs repository code through its `bash` tool, so this is the same trust as bash, not a new boundary, but only dispatch pi captains to repositories whose `.pi/` content you trust.

#### Permissions

pi never prompts for permission and has no sandbox. Armada maps the captain's CLI permission policy as follows:

| Policy | pi behavior |
|--------|-------------|
| Bypass | pi default: all built-in tools (`read`, `bash`, `edit`, `write`) and MCP tools, no prompts. |
| Refuse | `--exclude-tools bash,powershell`: file reads and edits and MCP tools stay available; shell commands are refused, including pi's optional `powershell` tool on native Windows. |
| Approve in Armada | `--extension <armada bin>/Pi/armada-permission-gate.ts` (see below). Shell commands wait for an approver in Armada. |

##### Approve in Armada: the permission gate extension

Armada ships a pi extension, `Pi/armada-permission-gate.ts`, next to its binaries (Admiral and Harbor) and loads it with `--extension` when a pi captain runs under Approve in Armada. Its `tool_call` hook calls Armada's `cli_permission_prompt` MCP tool over the launch's scoped MCP connection (`ARMADA_MCP_URL`, `ARMADA_MCP_TOKEN`) and waits:

- The request waits in Needs You and, for a conversation turn, as an approval card in the conversation. CLI permission rules apply; pi's `bash` is reported as `Bash`, so `Bash(...)` rules match it.
- Allow: the command runs. Deny: the tool call is blocked and the approver's reason becomes the tool's error result, so the model sees it and the mission continues.
- If Armada cannot be reached, returns no decision, or does not answer within the prompt timeout (Armada's `Permissions.PromptParkSeconds` plus 120 seconds, passed as `ARMADA_PERMISSION_TIMEOUT_SECONDS`), the call is blocked: the gate fails closed.
- File tools (`read`, `edit`, `write`, `grep`, `find`, `ls`), `tool_search`, `codemode` (its nested tool calls go through the same hook) and Armada's own MCP tools run without a prompt, like Claude Code's `acceptEdits`. Every other tool, including `powershell` and tools added by repository extensions, needs approval.
- pi decides parallel tool calls one at a time, so a pending approval holds the other calls of the same response.

In a [Publish stage](PUBLISHING.md#the-publish-stage) Armada also sets `ARMADA_PERMISSION_EVERY_TOOL=1`: the file and search tools then wait for a decision too.

The gate needs a scoped MCP token: without one (or when the extension file is missing) the launch runs as Refuse. A Harbor runs the same extension from its own installation.

Armada's own MCP tools stay governed by proposals and per-tool authorization regardless of the CLI policy.

#### Harbor detection

A Harbor reports pi as available when `pi` is on PATH and the first line of `pi --help` starts with `pi - AI coding assistant`; any other output is treated as "not pi" (the name is short and can collide with other tools).

### Notes

`armada mcp install` configures Claude Code, Codex, Gemini CLI, and Cursor, plus Mux, OpenCode, pi and Antigravity when they are detected (see Option A). You can also edit `mcp.json` as shown above.

Verify the connection with `pi mcp list`: the `armada` server should be connected with a non-zero tool count. Once connected, a conversation with an executive stops showing the "not connected to Armada over MCP" banner for this captain.

Windows behavior of the pi runtime (install, launch, stop, and MCP binding) has not been verified yet.

---

# Armada Orchestrator Instructions

You have access to the Armada multi-agent orchestration system via MCP tools. You are the **orchestrator**: the reasoning layer that decomposes work, dispatches missions to worker agents (captains), monitors progress, and adapts when things go wrong.

Your Armada entry holds a harness token of the person you work for. You have that person's permissions, except for the acts only a person may do, such as approving a deployment, deciding a review or creating a token: those answer `PersonOnly` unless the person lent your token that kind of approval. Do not retry a `PersonOnly` answer. Say what is waiting and where the person can decide it. If no Armada tool is available, or calls answer that the token is not accepted, ask the person to run `armada mcp install`.

## Concepts

| Term | What it is | ID prefix |
|------|-----------|-----------|
| **Fleet** | Collection of repositories | `flt_` |
| **Vessel** | A single git repository | `vsl_` |
| **Voyage** | A batch of related missions | `vyg_` |
| **Mission** | An atomic work unit for one agent | `msn_` |
| **Employee** | A role with a prompt, duties (Plan, Build, Judge, Test and so on) and authority; a captain runs its work | `emp_` |
| **Captain** | A worker AI agent (Claude Code, Codex, Gemini CLI, Antigravity, Cursor, Mux, OpenCode, pi, or a model API endpoint) | `cpt_` |
| **Dock** | A git worktree where a captain works | `dck_` |
| **Finding** | A defect one employee raises about another's work | `fnd_` |
| **Merge entry** | A branch waiting in the merge queue | `mrg_` |

## Core Workflow

Every orchestration follows this pattern: **Research -> Decompose -> Dispatch -> Monitor -> Adapt**

### 1. Research

Before dispatching work, understand what exists:

```
status()                                                    -> overview of captains, missions, voyages
enumerate({ entityType: "fleets" })                         -> find available fleets
get_fleet({ fleetId })                                      -> fleet + vesselCount (page vessels with enumerate fleetId)
enumerate({ entityType: "vessels", fleetId: "flt_..." })    -> find vessels in a fleet
enumerate({ entityType: "captains" })                       -> confirm captains are registered
```

Use your own file-reading tools to understand the codebase and identify what needs to change.

### 2. Decompose

Break the user's request into missions. Each mission should:
- Touch **non-overlapping files** to avoid merge conflicts between parallel captains
- Be **self-contained**: a captain should be able to complete it without context from other missions
- Have a **clear, detailed description**: this is the captain's only instruction
- **Explicitly list which files to modify** in the description so captains stay in their lane

Bad: "Fix the auth system" (too vague, captain won't know what to do)
Good: "Add JWT validation middleware in src/middleware/auth.ts. Import jsonwebtoken, validate the Authorization header, and attach the decoded payload to req.user. Add tests in tests/middleware/auth.test.ts."

#### Avoiding Merge Conflicts (CRITICAL)

**Merge conflicts and landing failures are the #1 cause of mission failure.** Follow these rules strictly:

**Rule 1: One file, one mission.** Never assign the same file to two missions in the same voyage. If two missions both need to edit `index.html`, they WILL conflict. Instead, combine that work into a single mission, or chain them sequentially in separate voyages.

**Rule 2: Monolithic files require sequential missions.** Some codebases have large files that many features touch (e.g., a single-page app with one `index.html` and one `app.js`). You CANNOT parallelize work on these files. Instead:
- Put all changes to the shared file in a **single mission**, OR
- Split across **separate sequential voyages** (dispatch voyage 2 only after voyage 1 completes), OR
- Use one mission per voyage and rely on the vessel's `maxParallelVoyages: 1` and `maxParallelMissionsPerVoyage: 1` to serialize execution

**Rule 3: Never dispatch overlapping voyages.** If Voyage A has a mission that touches `dashboard.js`, do NOT dispatch Voyage B with another mission that also touches `dashboard.js` while Voyage A is still running. The second voyage's missions will branch from stale code and fail to land even if execution is serialized.

**Rule 4: Explicitly scope files in descriptions.** Tell each captain exactly which files to create or modify, and which to leave alone:
- Good: "Add validation to src/routes/users.ts and tests/routes/users.test.ts. Do NOT modify any other route files."
- Bad: "Add validation to the API" (captain may touch shared files unpredictably)

**Rule 5: Watch for implicit shared files.** Even with separate source files, missions may conflict on:
- Package lock files (`package-lock.json`, `*.csproj`)
- Barrel/index exports (`index.ts`, `mod.rs`)
- Configuration files (`tsconfig.json`, `.csproj`)
- Generated files (OpenAPI specs, migration snapshots)

If a mission might touch these, either assign ALL such work to one mission or serialize the voyages.

### 3. Dispatch

**Dispatch a voyage** (preferred: it groups related missions):

```
dispatch({
  title: "Add input validation to API",
  vesselId: "vsl_abc123",
  missions: [
    {
      title: "Validate user endpoints",
      description: "Add Zod schemas and validation to POST /users and PUT /users/{id} in src/routes/users.ts. Validate email format, password length >= 8, and name is non-empty. Return 400 with field-level errors. Add tests in tests/routes/users.test.ts. Do NOT modify any other route files."
    },
    {
      title: "Validate order endpoints",
      description: "Add Zod schemas and validation to POST /orders in src/routes/orders.ts. Validate quantity > 0, productId exists, and shipping address fields. Return 400 with field-level errors. Add tests in tests/routes/orders.test.ts. Do NOT modify any other route files."
    }
  ]
})
```

Returns the Voyage object; its missions are created and queued for assignment. Its `Assigned` says which employee does each mission: check it against what the person asked. Save the voyage `id` for monitoring. Add `pipeline` (a pipeline name) or `pipelineId` to run each mission through a multi-stage pipeline (for example `Tested`: a Software Engineer builds, a QA Engineer tests, a Code Reviewer judges) instead of the vessel's or fleet's default.

**Or create a standalone mission** (for one-off tasks):

```
create_mission({
  title: "Fix login bug",
  description: "The login endpoint returns 500 when email contains a + character. Fix the email parsing in src/auth/login.ts and add a regression test.",
  vesselId: "vsl_abc123"
})
```

#### Dispatching a Mission Tree

When one mission needs code that another mission produces, dispatch both in one call and link them with `key` and `parentKey` instead of splitting them across voyages. A child starts only after its parent finishes, on the parent's result: the first child continues the parent's branch and later children fork from it (`branchStrategy` `ContinueParent` or `ForkFromParent` overrides this). Missions without a `parentKey` are siblings and can run in parallel. A `parentKey` must name an earlier mission in the same call; an unknown or later key is rejected and nothing is created. Use `parentKey` only for a real dependency, and keep trees shallow (the default depth limit is 4).

Give every mission `ownedPaths`, the files or directories (trailing `/`) it may change. Missions that can run at the same time must not own the same file; shared files such as lockfiles, project files and barrel exports belong to one mission, usually the parent. Captains see their owned paths and their running siblings' paths in their instructions.

```
dispatch({
  title: "Add caching",
  vesselId: "vsl_abc123",
  missions: [
    { key: "svc", title: "Add CacheService", description: "...", ownedPaths: ["src/Services/CacheService.cs", "src/Armada.csproj"] },
    { key: "mw", parentKey: "svc", title: "Add caching middleware", description: "...", ownedPaths: ["src/Middleware/CacheMiddleware.cs"] },
    { key: "docs", title: "Document cache settings", description: "...", ownedPaths: ["docs/CACHING.md"] }
  ]
})
```

Before adding more work, check capacity. `vessel_concurrency({ vesselId })` returns the voyage slots in use against `MaxParallelVoyages`, the voyages holding them, the missions waiting and on which gate, and recent slot wait times. `voyage_tree({ voyageId })` shows the voyage as logical missions with their stages and children. Each running mission takes one captain slot: a CLI captain has one, so N parallel missions need N captains, while an endpoint or Mux captain has several. Splitting a request into more parallel missions than the vessel's `MaxParallelMissionsPerVoyage` or the free captain slots allow only makes the extra missions wait. `mission_status({ missionId, includeWaits: true })` shows why and how long a mission waited. See [SCHEDULING.md](SCHEDULING.md#capacity).

#### Choosing Who Runs a Mission

By default the employee's captain priorities pick the captain. When the user says who should run the work ("use the work Claude account", "any Codex is fine", "whichever Claude login has the most left"), pass a `captainTarget` on the mission, or at the top level of `dispatch` as the default for every mission that names none. `kind` is `Captain` (with `captainId`), `Login` (with `loginId`, any captain on that runtime login) or `Runtime` (with `runtime` and an optional `model`). `strategy` `MostRemainingAllowance` means lowest usage, measured per login; `MostUsedAllowance` drains one login before the next; omit it for the server setting. Set `strict: true` when the user means it: the mission then waits for a matching captain instead of falling back to ordinary routing. Find login ids with `enumerate({ entityType: "runtime_logins" })`, and ask `preview_captain_selection({ target })` who would run it now before dispatching.

```
dispatch({
  title: "Review sweep",
  vesselId: "vsl_abc123",
  captainTarget: { kind: "Runtime", runtime: "ClaudeCode", strategy: "MostRemainingAllowance", strict: true },
  missions: [
    { title: "Fix flaky test", description: "..." },
    { title: "Audit the parser", description: "...", captainTarget: { kind: "Login", loginId: "rlg_abc123", strict: true } }
  ]
})
```

A target wins over `requestedCaptainId`. `captainAssignments` rows name a pipeline employee (`employeeName`) and can name `loginId` or `runtime` (with `model`, `strategy` and `strictCaptain`) instead of a captain. `get_captain_selection({ missionId })` shows the decision afterward: the target, where the strategy came from, the login that ran the mission and why the others lost. See [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#captain-targets-and-precedence-160) and [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md).

### 4. Monitor

```
voyage_status({ voyageId: "vyg_..." })
enumerate({ entityType: "missions", voyageId: "vyg_...", maxResults: 25 })
```

`voyage_status` returns the voyage with mission counts by status (it never embeds missions); page the missions themselves with `enumerate` (`entityType: "missions"`, `voyageId`). Mission statuses:

| Status | Meaning |
|--------|---------|
| `Pending` | Waiting for a captain to be assigned |
| `Assigned` | Captain assigned, not yet started |
| `InProgress` | Captain is actively working |
| `WorkProduced` | Captain finished and committed work; landing (merge, PR, or merge queue) not yet done |
| `PullRequestOpen` | A pull request was opened; the mission completes once it is merged |
| `WaitingForApproval` | Nobody answered a command prompt in time, so the run was stopped with its work kept; the answer in Needs You starts it again |
| `Blocked` | Held because a stage it depends on failed; restarting that stage frees it |
| `Verifying` | The captain is done and Armada runs the checks of the stage |
| `AwaitingAnswer` | The employee asked its manager or a person a question, or a review waits for the decision of a dispute over its finding; the answer or the decision starts the mission again |
| `AwaitingAmendment` | The mission waits for a change of its plan to be accepted or refused |
| `Testing` | Informational in-flight phase reported by the captain |
| `Review` | Awaiting human review (approve or deny) |
| `Complete` | Done (work landed, or no landing needed) |
| `Failed` | Captain encountered an error |
| `LandingFailed` | Work was produced but could not land (merge conflict, push or PR failure) |
| `Cancelled` | Cancelled before it finished |

To see what a captain is doing right now:

```
enumerate({ entityType: "missions", vesselId: "vsl_...", status: "InProgress" })   -> in-progress missions on a vessel
get_captain_log({ captainId: "cpt_...", lines: 50 })   -> live session output
get_mission_log({ missionId: "msn_...", lines: 50 })   -> mission session output
get_mission_diff({ missionId: "msn_..." })              -> git diff of changes
```

For a quick system-wide overview:

```
status()
```

To see everything that needs a human's attention or action right now, most urgent first (missions in Review, deployments pending approval, proposals of employees awaiting approval, failed missions/landings/merges/deployments, stalled captains, and questions, commands and disputes that wait for an answer):

```
enumerate({ entityType: "inbox", maxResults: 25 })
```

### 5. Adapt

When missions fail:

By the time a mission reaches `Failed`, Armada has usually already tried to save it: it resumed the captain in place,
repaired a broken report, sent the reviewer's findings back for rework, or moved the work up the employee's ladder to
a stronger model. Look at what was tried before you redispatch, or you may repeat an attempt that already failed.

1. **Read the attempt history** to see each attempt's captain, model, failure kind, repair and tier-up:
   ```
   get_mission_attempts({ missionId: "msn_..." })
   get_mission_submissions({ missionId: "msn_..." })
   ```
   `get_mission_submissions` returns the typed plan, verdict or result each attempt submitted, including a reviewer's
   findings with file, line and severity.

2. **Read the events** to understand what happened:
   ```
   enumerate({ entityType: "events", missionId: "msn_..." })
   enumerate({ entityType: "events", voyageId: "vyg_..." })
   ```

3. **Read the captain's log** to see the error:
   ```
   get_mission_log({ missionId: "msn_...", lines: 200 })
   ```

4. **Restart or redispatch.** `restart_mission({ missionId, description })` resets a Failed, LandingFailed or Cancelled mission to Pending (optionally with a new title or description); `retry_landing({ missionId })` rebases a `LandingFailed` mission onto the current target and tries to land it again. Otherwise dispatch a new voyage with corrected mission descriptions. Common fixes:
   - Mission was too vague -> add specific file paths and expected behavior
   - Captain hit a dependency issue -> add setup instructions to the description
   - Files overlapped with another mission -> narrow the scope or combine into one mission
   - `LandingFailed` status -> the code was produced but couldn't merge into the target branch. This almost always means another mission modified the same files. Check if the work is already on `main` from a prior mission before redispatching. If you need to redispatch, wait until all other missions on the same files have landed first.

## Employees and Executives

An **employee** (`emp_`) does a kind of work: its duties say whether it plans, builds, judges, tests or manages. An **executive** is an employee that people talk to, with an organization below it. Every call you make acts as the person you work for.

**Talk to an executive, or dispatch yourself?**

- Dispatch yourself when you know which files change and what the result must be.
- Talk to an executive when the person names one, when the goal is clear but the missions are not, or when the work belongs to an organization that already looks after it. Do not dispatch the same work yourself while the executive has it.

```
enumerate({ entityType: "executives", maxResults: 10 })                        -> whom you can talk to
create_conversation({ employeeId: "emp_...", vesselId: "vsl_..." })            -> a conversation; vesselId is optional
send_conversation_message({ conversationId: "ath_...", content: "...", waitSeconds: 120 })
enumerate({ entityType: "conversation_messages", conversationId: "ath_..." })  -> the answer, when the wait ran out first
```

What an executive may not do by itself becomes a proposal (`aap_`). Tell the person what it asks for and that it waits in Needs You. Approve it with `approve_proposal` only when the person told you to. If the answer is `PersonOnly`, their token was not lent that approval: they decide it in Armada, or lend it with `armada token update <token id> --approve Proposal`. `deny_proposal` needs no loan.

**Ask an employee as a tool.** Tools that are not in the reference below, usually named `employee_<handle>`, are employees that the person offers to you. Pass `text` with your question. A long answer comes back as a task: read it with `get_agent_task({ taskId })`.

**Find the right employee** with `find_employees({ duty: "Judge" })`, and name it on a mission with `employee`.

## Tool Reference

### Status & Control

| Tool | Parameters | Description |
|------|-----------|-------------|
| `status` | none | Aggregate status: captain counts, mission counts by status, active voyages |
| `enumerate` with `entityType` `inbox` | `maxResults`, `continuationToken` | What the dashboard shows as Needs You, one page at a time (the `inbox` tool was removed): everything that needs a person's attention or action right now, most urgent first: missions in Review to approve or deny, deployments pending approval, proposals of employees awaiting approval, failed missions, landing failures, failed merges, failed deployments, stalled captains, and questions, commands and disputes that wait for an answer. Use this to answer "is anything waiting on me?" |
| `stop_server` | none | Graceful shutdown of the Admiral server |

### Enumeration

| Tool | Parameters | Description |
|------|-----------|-------------|
| `enumerate` | `entityType` (required): fleets, vessels, captains, missions, voyages, docks, events, merge_queue, and more (see below) | Paginated query for any entity type. Default `maxResults` is 10 (max 1000). |

Other entity types: inbox, objectives (backlog items), employees, executives, conversations, proposals, findings, escalations, lineages, freezes, standing_orders, reports, artifacts, runtime_logins, model_endpoints, harbors, prompt_templates, pipelines, playbooks, workflow_profiles, project_profiles, skills, memories, check_runs, releases, deployments, incidents, runbooks, runbook_executions, jobs, blackbox, vessel_import_batch, fleet_action, fleet_action_run, fleet_action_run_target (requires `runId`), and vessel_health. The description of `entityType` in the tool's schema names them all.

Every type takes `maxResults` (default 10), `skip` and `continuationToken`. Most also take `order` (CreatedAscending/CreatedDescending, default CreatedDescending), `status`, `createdAfter`, `createdBefore` and `search`, and some take filters of their own (`fleetId`, `vesselId`, `captainId`, `voyageId`, `missionId`, `employeeId`, `eventType`, `runId`, `includeInactive`). A filter that a type does not take is refused, and the error names those it takes.

Boolean include flags (all default to `false`): `includeDescription` (missions, voyages, prompt_templates, playbooks), `includeContext` (vessels), `includeTestOutput` (merge_queue), `includePayload` (events), `includeOutput` (fleet_action_run_target). When `false`, length hints are returned instead of full text.

### Fleets

| Tool | Parameters | Description |
|------|-----------|-------------|
| `get_fleet` | `fleetId` (required) | Get fleet and its vessel count; page its vessels with `enumerate` (`vessels`, `fleetId`) |
| `create_fleet` | `name` (required), `description` | Create a new fleet |
| `update_fleet` | `fleetId` (required), `name`, `description` | Update fleet |
| `delete_fleet` | `fleetId` (required) | Delete fleet |

### Vessels

| Tool | Parameters | Description |
|------|-----------|-------------|
| `get_vessel` | `vesselId` (required) | Get vessel details |
| `add_vessel` | `name` (required), `repoUrl` (required), `fleetId` (required), `defaultBranch` (default: "main"), `workingDirectory`, `projectContext`, `styleGuide`, `maxParallelVoyages` (default 1), `maxParallelMissionsPerVoyage` (default 4), `enableModelContext`, `defaultPipelineId`, `gitHubTokenOverride` | Register a new git repo |
| `update_vessel` | `vesselId` (required), plus any `add_vessel` field, `modelContext`, and the auto-land (`autoLand*`) and Definition-of-Done (`definitionOfDone*`) settings | Update vessel |
| `update_vessel_context` | `vesselId` (required), `projectContext`, `styleGuide`, `modelContext` | Update only the vessel's context fields |
| `vessel_concurrency` | `vesselId` (required) | Voyage slots in use, the voyages holding them, waiting missions by gate, and slot wait p50/p95/max over 24 hours and 7 days |
| `delete_vessel` | `vesselId` (required) | Delete vessel |

### Voyages

| Tool | Parameters | Description |
|------|-----------|-------------|
| `dispatch` | `title` (required), `vesselId`, `missions` (array of {title, description, employee, duty, mode, tier, captainTarget, key, parentKey, branchStrategy, startFromMissionId, ownedPaths}), `description`, `pipeline` (name) or `pipelineId`, `landingMode`, `objectiveId`, `selectedPlaybooks`, `captainTarget`, `captainAssignments`, `draft` | Dispatch a voyage with missions, the primary way to create work. `vesselId` and a mission are required, unless `draft` is true: that creates an empty voyage, to which `create_mission` adds missions later. |
| `voyage_status` | `voyageId` (required), `summary` (default true) | Get voyage status: the voyage with mission counts by status. Missions are not embedded; page them with `enumerate` (`entityType: "missions"`, `voyageId`). |
| `voyage_tree` | `voyageId` (required) | The voyage's missions as logical missions with their pipeline stages and children (at most 1000 missions) |
| `cancel_voyage` | `voyageId` (required) | Cancel a voyage and its Pending, Assigned and Blocked missions. Missions that are running, in review or landing go on, and the answer names them; stop one with `cancel_mission` |
| `purge_voyage` | `voyageId` (required) | Permanently delete voyage and all missions (cannot be undone) |

### Missions

| Tool | Parameters | Description |
|------|-----------|-------------|
| `mission_status` | `missionId` (required), `includeWaits` | Get mission details; `includeWaits` adds its 100 most recent wait intervals |
| `create_mission` | `title` (required), `description` (required), `vesselId`, `voyageId`, `employee`, `duty`, `mode` (Implementation/Audit/Research), `tier` (Economy/Standard/Premium), `captainTarget`, `workspaceKind` (Dock/Scratch/None), `selectedPlaybooks` | Create and dispatch a standalone mission. `vesselId` is required unless `workspaceKind` is Scratch or None, for work that needs no repository |
| `update_mission` | `missionId` (required), `title`, `description`, `vesselId`, `voyageId`, `priority`, `branchName`, `prUrl`, `parentMissionId`, `employee`, `duty`, `mode` | Update mission metadata. The employee and the duty can change only until the mission starts |
| `cancel_mission` | `missionId` (required) | Cancel a mission (stops its agent first; refused with `Conflict` when the stop is not confirmed) |
| `restart_mission` | `missionId` (required), `title`, `description`, `requestedCaptainId`, `stageBudgetMinutes` | Reset a Failed, LandingFailed or Cancelled mission to Pending for re-dispatch, or restart a stage held over its time budget |
| `retry_landing` | `missionId` (required) | Rebase a `LandingFailed` mission onto the current target and retry landing |
| `purge_mission` | `missionId` (required) | Permanently delete a mission (cannot be undone) |
| `transition_mission_status` | `missionId` (required), `status` (required) | Move mission through the state machine |
| `get_mission_diff` | `missionId` (required) | Get git diff of changes made |
| `get_mission_log` | `missionId` (required), `lines` (default 100), `offset` (default 0), `formatted` (default false) | Get paginated session log |

Valid status transitions for `transition_mission_status`:

| From | Allowed transitions to |
|------|----------------------|
| Pending | Assigned, Blocked, Cancelled |
| Blocked | Pending, Cancelled |
| Assigned | InProgress, Cancelled |
| InProgress | WorkProduced, Testing, Review, Complete, Failed, Cancelled |
| Verifying | InProgress, WorkProduced, Complete, Failed, Cancelled |
| WaitingForApproval, AwaitingAnswer, AwaitingAmendment | Cancelled |
| WorkProduced | PullRequestOpen, Complete, LandingFailed, Cancelled |
| PullRequestOpen | Complete, LandingFailed, Cancelled |
| Testing | Review, InProgress, Complete, Failed |
| Review | Complete, InProgress, Failed |
| LandingFailed | WorkProduced, Complete, Failed, Cancelled |

Complete, Failed, and Cancelled are terminal.

### Captains

| Tool | Parameters | Description |
|------|-----------|-------------|
| `get_captain` | `captainId` (required) | Get captain details |
| `create_captain` | `name` (required), `runtime` (ClaudeCode/Codex/Gemini/Antigravity/Cursor/Mux/OpenCode/Pi/ApiEndpoint/Custom; default ClaudeCode), `model`, `reasoningEffort`, `tier`, `loginId`, `modelEndpointId`, `systemInstructions`, `allowedDuties`, `mux*` options | Register a new captain |
| `update_captain` | `captainId` (required), plus any `create_captain` field | Update captain |
| `release_captain` | `captainId` (required) | Lift a captain's quarantine and return it to the Idle pool |
| `stop_captain` | `captainId` (required) | Stop a specific captain |
| `freeze` | `scope` (Employee/Subtree/Lineage/Tenant/Server, required), `scopeId`, `reason` (required), `cancel` | Hold work until a person releases it; with `cancel` running work stops too |
| `preview_freeze` | `scope` (required), `scopeId` | What a freeze would hold and stop |
| `unfreeze` | `freezeId` (required), `reason` | Release a freeze. A captain's run is refused, and so is every token when a guard placed the freeze: a person releases that one in Armada |
| `get_lineage` | `lineageId` (required) | What one piece of work caused, and the freeze that holds it |
| `get_lineage_summary` | `lineageId` (required) | One piece of work in numbers: outcome, changes, acts of people, tokens |
| `get_insights` | `view` (required), `table`, `range`, `from`, `to`, `bucket`, filters, `limit` | How the organization does, within what you may see |
| `get_attention_summary` | `range`, `subtreeId` | What the work took from people |
| `get_team_performance` | `employeeId`, `range`, `limit` | One row per direct report |
| `compare_revisions` | `employeeId` (required), `revision` (required), `against` | The work under a revision against the one before it |
| `delete_captain` | `captainId` (required) | Delete captain (stops it first if working) |
| `get_captain_log` | `captainId` (required), `lines` (default 100), `offset` (default 0) | Get paginated session log |

### Findings

| Tool | Parameters | Description |
|------|-----------|-------------|
| `dispose_finding` | `findingId` (required), `disposition` (required), `reason`, `commitHash` | Answer a finding: Fixed, Rejected, Deferred or Duplicate |
| `verify_finding` | `findingId` (required), `result` (required), `evidence` | Check an answer: Verified or Reopened |

List them with `enumerate` and `entityType: "findings"`.

### Docks

| Tool | Parameters | Description |
|------|-----------|-------------|
| `get_dock` | `dockId` (required) | Get dock details by ID |
| `delete_dock` | `dockId` (required) | Delete a dock and clean up worktree (blocked if active) |
| `purge_dock` | `dockId` (required) | Force purge a dock and worktree even if referenced |
| `repair_dock` | `dockId` (required) | Repair a corrupted or relocated worktree registration (non-destructive) |
| `unstick_dock` | `dockId` (required) | Release a wedged dock's captain back to Idle and reclaim the worktree (committed history is kept) |

### Merge Queue

| Tool | Parameters | Description |
|------|-----------|-------------|
| `get_merge_entry` | `entryId` (required) | Get merge entry details |
| `enqueue_merge` | `vesselId` (required), `branchName` (required), `missionId`, `targetBranch` (default: "main"), `priority` (default 0, lower = higher), `testCommand` | Add a branch to the merge queue |
| `cancel_merge` | `entryId` (required) | Cancel a queued merge |
| `process_merge_queue` | none | Run tests and land passing branches, for every queued entry of the tenant |
| `process_merge_entry` | `entryId` (required) | Test and land a single queue entry |
| `delete_merge` | `entryId` (required) | Delete a terminal merge entry |
| `purge_merge_queue` | `vesselId`, `status` | Purge all terminal merge entries (optionally filtered) |
| `purge_merge_entry` | `entryId` (required) | Purge a single terminal merge entry by ID |
| `purge_merge_entries` | `entryIds` (required) | Batch purge multiple terminal merge entries by ID |

**Merge queue lifecycle**: Queued -> Testing -> Landed, or Failed; a queued entry can be Cancelled. Missions land automatically according to the landing mode (LocalMerge merges into the working directory without pushing, MergeAndPush merges and pushes and is the default, PullRequest, MergeQueue, or None); with MergeQueue, Armada enqueues the mission's branch for you, the mission waits in WorkProduced (and its voyage stays InProgress) until the entry lands, and the Admiral processes the queue after every health-check pass. Use `enqueue_merge` to queue a branch yourself, and `process_merge_queue` to run a pass immediately. Failed entries can be retried by re-enqueuing. Terminal entries (Landed/Failed/Cancelled) accumulate over time; use `purge_merge_queue` to clean them up in bulk, or `purge_merge_entries` to delete specific ones by ID.

### More Tools

Armada exposes more MCP tools than this reference lists: objectives (backlog items), conversations, employees, authority, pipelines, playbooks, prompt templates, check runs, releases, deployments, runbooks, memory, fleet actions, vessel health, vessel import, model endpoints, papercuts, and token usage. Your tool list stays inside a budget, so it may leave some tools out. Then it holds `find_tools`: search with `find_tools({ query })`, and run what it finds with `call_read_tool({ name, arguments })` or `call_acting_tool({ name, arguments })`. Tools that delete, stop, approve or publish are always in the list and are called by their own name. See [`MCP_API.md`](MCP_API.md#tool-lists-and-find_tools) for the complete reference.

## Decision-Making Guidance

Use `enumerate` for all collection queries. Use a small `maxResults` (10-25) to conserve context. Only set include flags (`includeDescription`, `includeContext`, etc.) to true when you specifically need that data.

**How many missions per voyage?** 2-6 is typical. More than 8 parallel missions on the same repo risks merge conflicts even with non-overlapping files (shared imports, lock files, etc.). For monolithic codebases (single-page apps, single large files), prefer 1-2 missions per voyage and dispatch sequentially.

**How to handle monolithic/shared files?** When multiple changes must go into the same file (e.g., a single `index.html` or `app.js`), you have three options:
1. **Combine into one mission**: put all the changes in a single mission description. This is the safest approach.
2. **Chain voyages**: dispatch voyage 1, wait for it to complete, then dispatch voyage 2. Each voyage builds on the prior one's landed code.
3. **Single-mission voyages with serialization**: create one mission per voyage and rely on the vessel's `maxParallelVoyages: 1` and `maxParallelMissionsPerVoyage: 1`. But be aware that if two voyages are active simultaneously, their branches may still conflict.

**NEVER** dispatch two voyages that modify the same files concurrently. This is the most common cause of `LandingFailed` status.

**When to use a voyage vs standalone mission?** Use a voyage when work is related and you want to track it as a unit. Use standalone missions for one-off fixes or tasks unrelated to a larger effort.

**When to create captains?** Missions only run when a captain is available, so check `enumerate({ entityType: "captains" })` first. If none fits, register one with `create_captain` (choosing its runtime, model, and tier). Armada creates idle captains on its own only when the `MinIdleCaptains` setting is above 0 (the default is 0).

**When to use the merge queue?** When multiple missions complete and you want their branches tested and merged in order (or set the vessel's landing mode to MergeQueue so Armada enqueues them for you). Enqueue completed mission branches; the Admiral tests and lands them on its next pass, or call `process_merge_queue` to run one now. This prevents broken merges from landing. After merges land, use `purge_merge_queue` to bulk-delete old terminal entries (Landed/Failed/Cancelled) and keep the queue clean. You can filter by `vesselId` or `status`. For selective cleanup, use `purge_merge_entries` with an array of entry IDs.

**How to handle a stalled captain?** Check `enumerate({ entityType: "captains", status: "Stalled" })`: stalled captains have stopped sending heartbeats. Read the log with `get_captain_log` to diagnose. Stop it with `stop_captain`: the mission is marked Cancelled (failure kind OperatorAction) with the stop recorded in its failure reason, and uncommitted work in its dock is kept as a WIP commit on the mission branch. Restart it with `restart_mission` to redispatch.

## Emergency Controls

- `stop_captain({ captainId })`: stop one captain
- `freeze({ scope: "Tenant", reason, cancel: true })`: stop ALL running work and hold the rest until a person releases the freeze
- `cancel_voyage({ voyageId })`: cancel a voyage and the missions that have not started; running ones go on
- `cancel_mission({ missionId })`: cancel a single mission

---

## If You Are a Captain

If Armada launched you to run a mission (you are a captain, not the orchestrator), these rules apply:

- You are working in an **isolated git worktree** (dock) on branch `armada/<captain-name>/<mission-id>`
- Your prompt IS your mission: read the title and description carefully
- Make **focused, minimal changes**: only what the mission asks
- **Commit your work** with clear messages; the admiral tracks your progress via commits
- Do NOT push, create PRs, switch branches, or modify git config. Armada handles all of that
- Armada hands you a run token for its MCP server. Your calls act as the mission's employee: read your work, record what you learned, submit your result. Every other tool is refused, and the token stops when the mission ends
- You run headless via `pi -p --mode json` with no approval prompts. With the Refuse policy the `bash` tool is excluded, so you can read and edit files but not run shell commands. Avoid destructive operations outside your worktree.
- Your mission instructions are in `AGENTS.override.md` at the worktree root (it also carries the repository's own `AGENTS.md`); do not commit it
- Report your result with the submit tool of your mission's duty when Armada offers it: `armada_submit_result` (Build, Test, Lint, Specify, ReviewUsability, Operate, SecurityReview, Document), `armada_submit_verdict` (Judge), `armada_submit_plan` (Plan), `armada_submit_report` (Research), `armada_submit_triage` (Triage) or `armada_submit_release` (Release). The tool checks the submission at once and returns any errors in the same call, so fix them and submit again. The `[ARMADA:RESULT]` and verdict marker lines still work as a fallback
- If you hit a blocking error, describe it clearly in your output and exit. The orchestrator will see the failure and can redispatch
