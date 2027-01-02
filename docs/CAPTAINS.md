# Captain Support Matrix

## Captain capacity

Since v1.3.0 a captain runs up to `MaxConcurrency` (JSON `maxConcurrency`) missions at once, one per slot. Create and update clamp it to 1..`Concurrency.MaxCaptainConcurrency` (hard ceiling 256). The default depends on the runtime: 4 for ApiEndpoint and Mux and 1 for every other runtime (the CLI runtimes and Custom), unless the server's `Concurrency.DefaultCliCaptainMaxConcurrency` or `DefaultEndpointCaptainMaxConcurrency` say otherwise. Updates that omit it keep the current value, and changing the runtime alone does not rewrite it. Lowering it does not stop running work; the captain takes no new mission until it is below the new limit.

REST, MCP and WebSocket return the server-owned `ActiveMissionCount`, `ActiveMissionIds` and `CurrentSessionId`; client writes cannot replace them. The singular `CurrentMissionId` and `CurrentDockId` fields were removed: use `ActiveMissionIds`, and each mission's own `DockId` and `ProcessId`.

The turn of an executive takes one slot of its captain while it runs, like a mission, and counts against the captain's login, tenant, runtime, endpoint and global limits. With one slot, a captain that is on a mission answers when the mission is done, and the conversation says what it waits for.

A captain takes a new mission only when it is active, has a free slot, holds no exclusive session, and is `Idle` or `Working`. Analyzing is exclusive: it starts only on a captain with no active missions, and the captain takes no missions while in it. A `Stopping` or `Quarantined` captain takes no new missions; missions already running on it continue. A stalled mission is handled on its own, and the captain becomes `Stalled` (and takes nothing new) only when all of its active missions are stalled. Routing prefers the eligible captain with the fewest active missions (see [CAPTAIN_ROUTING.md](CAPTAIN_ROUTING.md#busy-classes-and-exhausted-hierarchies)). For how slots combine with vessel, endpoint, runtime and global limits, see [SCHEDULING.md](SCHEDULING.md#capacity). See also [testing](CONCURRENCY_TESTING.md).

A captain is whatever actually does the work on a mission: a coding-agent CLI that Armada launches as a child
process, or an in-process loop that talks to an inference endpoint directly. Armada ships nine runtimes. They are not
equal. Claude Code gets the most attention in the code (token streaming, tool cards), Mux,
OpenCode, pi, and Antigravity come close because they speak structured JSON, and Codex, Gemini, and Cursor are driven as plain-text CLIs.

Everything below is read from the runtime code (`src/Armada.Runtimes`, `src/Armada.Core/Services`, and the chat and
conversation coordinators in `src/Armada.Server`), not from vendor documentation. When a vendor CLI changes a flag, the
code is the thing to check first.

## Supported runtimes

| Runtime | `AgentRuntimeEnum` | Executable Armada runs | Install hint (`RuntimeDetectionService.GetInstallHint`) |
|---------|--------------------|------------------------|----------------------------------------------------------|
| Claude Code | `ClaudeCode` | `claude` | `npm install -g @anthropic-ai/claude-code` |
| Codex | `Codex` | `codex` | `npm install -g @openai/codex` |
| Gemini | `Gemini` | `gemini` | `npm install -g @google/gemini-cli` |
| Cursor | `Cursor` | `cursor-agent` | See https://docs.cursor.com/cli |
| Mux | `Mux` | `mux` | Install mux and ensure the `mux` command is on PATH |
| OpenCode | `OpenCode` | `opencode` | (see runtime documentation); not probed by `armada doctor` |
| pi | `Pi` | `pi` | Install pi (https://pi.dev) and ensure the `pi` command is on PATH |
| Antigravity | `Antigravity` | `agy` | Install the Antigravity CLI (https://antigravity.google/docs/install?tab=cli) and ensure the `agy` command is on PATH |
| API endpoint | `ApiEndpoint` | none (runs in the Admiral process) | Configure an inference endpoint in the dashboard |

`armada doctor` lists each runtime it finds; when it finds none it prints only the Claude Code hint.

A `Custom` value also exists in the enum. It is a hook for code that registers its own `IAgentRuntime` with
`AgentRuntimeFactory.Register`; it is not a product runtime, it cannot be used for conversations, and the rest of
this document ignores it.

## Versions

Armada does not check a minimum version of any agent CLI. There is no version parsing anywhere in the runtime code.
The only detection is `RuntimeDetectionService.IsCommandAvailable`, which starts `<executable> --version` and treats
"the process started" as "installed". It does not read the output, and it does not even look at the exit code. `armada
doctor` and default-runtime selection both use it, and they probe `claude`, `codex`, `gemini`, `cursor-agent`, and `mux`
in that order. OpenCode is not in that list, so `armada doctor` never reports it; `armada mcp install` finds OpenCode
separately by looking for `~/.config/opencode` or an `opencode` executable on PATH. pi is probed last, after `mux`, and
because `pi` is a short name that other tools also use (and `pi --version` prints only a bare version number), pi
detection also requires the first line of `pi --help` to start with `pi - AI coding assistant`. `agy` (Antigravity) is
probed after pi. Antigravity is the one runtime with a version-aware check, and only for Google-account logins (see
[Antigravity](#antigravity)).

In practice that means "supported version" is "a version that accepts the flags listed below". If a CLI renames or
drops one of them, the captain fails at launch and the error lands in the mission log. Pin the CLI versions on your
captain hosts and upgrade them on purpose.

## Feature matrix

| Feature | Claude Code | Codex | Gemini | Cursor | Mux | OpenCode | pi | Antigravity | ApiEndpoint |
|---------|:-----------:|:-----:|:------:|:------:|:---:|:--------:|:--:|:-----------:|:-----------:|
| Missions | Yes | Yes | Yes | Yes | Yes | Yes | Yes | Yes | Yes |
| Conversations with an executive | Yes | Yes | Yes | Yes | Yes | Yes | Yes | Yes | Yes |
| Approval of an executive's acts | Yes | Yes | Yes | Yes | Yes | Yes | Yes | No | Yes |
| CLI tool approval in Armada (`ApproveInArmada`) | Yes | Runs as `Refuse` | Runs as `Refuse` | Runs as `Refuse` | Mux 1.5.0 or later | Runs as `Refuse` | Yes | Runs as `Refuse` | `run_process` only |
| Streaming replies (conversations and captain chat) | Token deltas | Line by line | Line by line | Line by line | Token deltas | JSON events | JSON events | JSON events | Per model response |
| Thinking display | Prompted block | Prompted block | Prompted block | Prompted block | Native | Native | Native | Prompted block | Prompted block |
| Tool-call cards in chat | Yes | No | No | No | Yes | Yes | Yes | No | Yes |
| Model selection | `--model` | `--model` | `--model` | `--model` | `--model` | `--model` | `--model` | `--model` | Endpoint model, captain override |
| Reasoning effort | `MAX_THINKING_TOKENS` | `model_reasoning_effort` | No | No | `--effort` | `--variant` | `--thinking` | `--effort` | PolyPrompt reasoning effort |
| Resume | Yes | No | No | No | No | No | No | No | No |
| Launch keeps the host's Armada entry out | Yes | Yes | Yes | Yes | Yes | Yes | Yes | No: refused while the profile holds one | Not applicable |

A few of those cells need more than one word.

**Approval of an executive's acts** is the one that matters most. Conversations hold mutating Armada tool calls for a human to
approve unless the authority of the executive covers them. That only works when the captain's connection to Armada's MCP server
carries the turn's run token, because the token is how the server knows which thread a tool call belongs to.
ApiEndpoint captains get the token through `ARMADA_MCP_URL` and `ARMADA_MCP_TOKEN`. Every CLI runtime gets it from
`CaptainThreadMcpPlanner` for each conversation turn, using the CLI's own per-invocation override so its login stays where the
CLI expects it (no `HOME`, `CODEX_HOME`, or config-directory redirect). The token travels in the `ARMADA_MCP_TOKEN`
environment variable and is sent as an `X-Token` header; where the CLI expands environment variables in its MCP
configuration the token is not written to disk or put on the command line.

| Runtime | How a conversation turn reaches Armada with its run token | Other Armada entries in the user's config |
|---------|------------------------------------------------------|--------------------------------------------|
| Claude Code | `--strict-mcp-config --mcp-config <per-launch file>` (token in the file, deleted when the process exits) | Ignored (strict) |
| Codex | `-c mcp_servers.<name>={ url, env_http_headers = { "X-Token" = "ARMADA_MCP_TOKEN" }, default_tools_approval_mode = "approve" }` | Disabled with `-c mcp_servers.<alias>.enabled=false`; the scoped entry is named `armada`, or `armada_ask` when the user already has an `armada` entry |
| Gemini | `.gemini/settings.json` in the turn's throwaway working directory (`httpUrl`, header `$ARMADA_MCP_TOKEN`), `GEMINI_CLI_TRUST_WORKSPACE=true`, `--allowed-mcp-server-names armada` | Not loaded (allow list) |
| Cursor | `.cursor/mcp.json` in the throwaway working directory (header `${env:ARMADA_MCP_TOKEN}`); `--force` approves it | Each alias found in `~/.cursor/mcp.json` is redefined as the scoped server |
| Mux | `--mcp-config <per-launch file> --strict-mcp-config` (API-key auth in `X-Token`, value `${ARMADA_MCP_TOKEN}`) | Ignored (strict) |
| OpenCode | `OPENCODE_CONFIG_CONTENT` merged over the user's config: a fresh remote entry (header `{env:ARMADA_MCP_TOKEN}`) | Disabled with `"enabled": false`; same naming rule as Codex |
| pi | `.pi/mcp.json` in the working directory (an `http` entry named `armada`, header `X-Token: ${ARMADA_MCP_TOKEN}`) plus `--approve` so the headless run trusts the project; in a dock the file is added to the worktree's `info/exclude` and deleted after exit | Each alias found in `~/.pi/agent/mcp.json` (or `$PI_CODING_AGENT_DIR/mcp.json`) is redefined as the scoped server or disabled |

An "alias" is any server whose name contains `armada`, whose URL targets the Admiral MCP port, or whose command runs
the `armada` CLI or `Armada.Helm`. Codex and OpenCode merge an override into an existing entry of the same name (an
`Authorization` header in the user's entry would survive and win over `X-Token`), which is why they get a fresh entry
instead. Codex needs `default_tools_approval_mode = "approve"` because `codex exec` never prompts and otherwise refuses
every MCP call; the human approval happens in the conversation. The Gemini trust variable applies only to the throwaway
directory (an untrusted folder loads no MCP servers at all). Verified on macOS on 2026-10-04 with real CLIs: full conversation
turns with Codex 0.159.3 (signed in), Claude Code 2.1.289, and OpenCode 1.18.34 (free `opencode/big-pickle` model)
produced a pending proposal and nothing ran until approval; Gemini CLI 0.62.0, cursor-agent 2026.10.01, and Mux 1.1.1
were verified up to the MCP handshake (the server received the thread token in `X-Token`) because no signed-in account
or model endpoint was available for them. The Codex override uses `default_tools_approval_mode`, which older Codex
releases may not accept; Mux needs 0.7.0 or newer for `--strict-mcp-config`.

<a id="run-tokens"></a>
**Run tokens.** Missions use the same per-invocation binding. Every mission launch mints a run token for the mission on
that captain, good only while the mission is Assigned or InProgress there, and revoked when the process exits. A mission
calls Armada as its employee, with no role of the person it works for; [MCP API](MCP_API.md#run-tokens) lists what it may
do. The binding is the one in the table above, carried by the isolated configuration described under "How Armada launches
each runtime". The token is in the environment variable `ARMADA_MCP_TOKEN` and in no file that outlives the run. Gemini and
Cursor get it as every other CLI does: Cursor and pi through a project file in the worktree that git does not see and that is
removed after the run. ApiEndpoint missions receive `ARMADA_MCP_URL` and `ARMADA_MCP_TOKEN`, and Harbor launches bind the
token on the Harbor. A Claude Code, Gemini or Mux mission sees only Armada's MCP server; a Codex, Cursor, OpenCode or pi
mission still loads the other servers of the CLI's own configuration.

**Captains without a run token.** Antigravity and `Custom` captains cannot be handed one. Such a captain has no Armada tools
and reports through its output, with the marker lines. It can serve the duties whose result is in the output or the commits:
`General`, `Plan`, `Specify`, `Build`, `Test`, `Lint`, `ReviewUsability` and `Judge`. Do not give it `Record`, which keeps
memories through Armada's tools.

**Your own entry never reaches a captain.** `armada mcp install` puts a [harness token](MCP_API.md#harness-tokens) of yours
into each harness. A captain that loaded that entry would act as you, so every launch keeps it out, and no setting changes
this. Armada finds the entry by its address, its command or its token, whatever it is called. Antigravity cannot leave an entry of its profile
out: Armada refuses to start the captain while the profile holds one, and `armada doctor` names the file under
`Harness entries`. Give such a captain a [runtime login](RUNTIME_LOGINS.md) with its own directory, or remove the entry.
Captain chat is isolated too and gets no Armada token, so a captain in chat cannot call an Armada tool.

A `Custom` runtime is not gated, and neither is a captain on a server whose MCP listener is off. The dashboard reads
`askApprovalGated` from `GET /api/v1/captains/{id}/tools`; when it is false, the conversation shows a persistent
note under the header: "Actions from this captain run without approval cards."

**Planning** is a conversation turn since 2.0.0: planning sessions, and the captain fields
`SupportsPlanningSessions` and `PlanningSessionSupportReason`, were removed. A conversation on a vessel runs its turns
in a reading dock, on the Admiral host or on a Harbor.

**Streaming.** Claude Code switches to `--output-format stream-json --include-partial-messages` for conversation
turns, which gives real token deltas plus a clean final message and token counts from the `result` event.
Missions keep plain `--print` output. Mux streams `assistant_text` JSONL events, OpenCode streams `--format json`
events, and pi streams `--mode json` events. Codex, Gemini, and Cursor are read one stdout line at a time. The ApiEndpoint loop emits each model response
whole, between tool calls.

**Thinking.** Only Mux (`--show-thinking`, `assistant_thinking` events), OpenCode (`--thinking`, `reasoning`
events), and pi (`thinking` content blocks) have a native thinking channel. For every other runtime, when the user asks to see thinking, Armada appends an
instruction to wrap reasoning in a single `<thinking>...</thinking>` block and lifts that block out of the final reply.
That is the model describing its reasoning on request, not the provider's reasoning trace.

**Tool cards** come from structured output parsed into typed events (`Armada.Core.Protocol`): Claude Code
`tool_use` and `tool_result` blocks, Mux `tool_call_proposed` and `tool_call_completed` events, OpenCode `tool_use`
parts, pi `toolCall` blocks and tool execution events, and the ApiEndpoint runtime's typed `OnToolEvent` channel (its stdout carries only the model's reply text, so
reply text cannot fake a tool card). A JSON line counts as a protocol event only when its discriminator (`type` or
`eventType`) is one of the runtime's known event types. Plain-text runtimes produce no cards.

**Reasoning effort** is a per-captain setting (`Off`, `Minimal`, `Low`, `Medium`, `High`) translated by
`ReasoningEffortTranslator`:

| Setting | Claude Code `MAX_THINKING_TOKENS` | Codex `model_reasoning_effort` | Mux `--effort` | OpenCode `--variant` | pi `--thinking` | Antigravity `--effort` |
|---------|-----------------------------------|--------------------------------|----------------|----------------------|-----------------|------------------------|
| Off | 0 | (not passed) | off | (not passed) | off | (not passed) |
| Minimal | 2048 | minimal | minimal | minimal | minimal | low |
| Low | 4096 | low | low | minimal | low | low |
| Medium | 8192 | medium | medium | high | medium | medium |
| High | 16384 | high | high | high | high | high |

Gemini, Cursor, and ApiEndpoint ignore the setting.

## Harness limits

What each agent CLI tolerates, for features that hold a tool call open, add tool servers, or give a run its own token.
Measured on macOS on 2026-12-16 against a local MCP server whose `wait` tool answers after 900 seconds: Claude Code
2.1.350, Codex 0.173.0, OpenCode 2.2.0, pi 1.4.0 (driven by a scripted model), Antigravity 1.5.20 and Mux 3.0.0. Gemini
CLI 0.68.0 refused the test account ("no longer supported for Gemini Code Assist for individuals") and Cursor was not
installed, so their rows come from their own code, their documentation and the launch notes above. Nothing here was
measured on a Harbor.

| Runtime | Longest silent tool call | How to raise it |
|---------|--------------------------|-----------------|
| Claude Code | 60 s when the server sends nothing at all, 300 s when it streams comments | Both `MCP_TOOL_TIMEOUT` and `CLAUDE_CODE_MCP_TOOL_IDLE_TIMEOUT` (900 s passed). The first alone stops at 300 s. Progress notifications also keep the call open, and a stdio server had no limit within 900 s |
| Codex | 300 s. Progress does not extend it | `tool_timeout_sec` on the server entry (900 s passed) |
| Gemini | 600 s by its own constant, not run | `timeout` on the server entry |
| Cursor | Not measured | Not known |
| Mux | 60 s. Neither comments nor progress extend it | Nothing: the limit is a constant in Mux |
| OpenCode | No limit within 900 s | Not needed |
| pi | 60 s | `timeout` on the server entry, or progress notifications. Above 300 s the server must also start its answer early, or pi's HTTP client gives up |
| Antigravity | 180 s | No flag found |
| ApiEndpoint | 100 s | Armada's own client: the `McpToolClient` timeout, at most 600 s |
| Custom | Whatever the registered runtime does | |

| Runtime | Extra MCP servers per run | Its own token per run | Passes its environment to an MCP server it starts | Can be kept from the host's Armada entry |
|---------|---------------------------|-----------------------|---------------------------------------------------|------------------------------------------|
| Claude Code | `--mcp-config` | Yes | Yes | Yes, `--strict-mcp-config` |
| Codex | `-c mcp_servers.<name>=...` | Yes | No: name each variable in the entry's `env_vars` | Yes, by turning the entry off with `-c` |
| Gemini | Project or system settings file | Yes | Yes | Yes, `--allowed-mcp-server-names` |
| Cursor | Project `.cursor/mcp.json` | Yes | Not measured | Yes, by redefining the entry |
| Mux | `--mcp-config` | Yes | Yes | Yes, `--strict-mcp-config` |
| OpenCode | `OPENCODE_CONFIG_CONTENT` | Yes | Yes | Yes, by turning the entry off |
| pi | Project `.pi/mcp.json` with `--approve` | Yes | Yes | Yes, by redefining the entry |
| Antigravity | No: only the login's `config/mcp_config.json` | Not over HTTP, which sends `${VAR}` as written. A stdio server it starts does inherit the run's environment | Yes | No: the launch is refused |
| ApiEndpoint | Only Armada's own server today | Yes | Starts none | Yes, it reads no host file |
| Custom | No | No | | No |

| Runtime | Resume a session | Approval gating | Read-only mode Armada can force | After a refusal for lack of authority |
|---------|------------------|-----------------|---------------------------------|---------------------------------------|
| Claude Code | `--resume <id>`, works | Yes | `--tools Read,Glob,Grep`. No file was written and MCP tools stay | Reported it and went on |
| Codex | `codex exec resume <id>`, works | Yes | `--sandbox read-only`. No file was written and MCP tools stay | Reported it and went on |
| Gemini | `--resume`, `--session-id`, not run | Yes | `--approval-mode plan`, not run | Not measured |
| Cursor | Not measured | Yes | Not known | Not measured |
| Mux | `--resume <id>`, works | Yes | `--sandbox read-only`. No file was written, and every MCP tool is hidden with the rest | Reported it and went on |
| OpenCode | `--session <id>`, works | Yes | `permission` with `edit` and `bash` set to `deny`. No file was written and MCP tools stay | Tried the same tool on the other server once, then went on |
| pi | `--session-id <id>`, not run | Yes | `--tools read,grep,find,ls`. The model is offered only those, and MCP tools stay when the server's exposure is `direct` | Scripted model, so not measured |
| Antigravity | `--conversation <id>`, works | No | `--mode plan` wrote no file, but it had not answered after 100 s | Reported it and went on |
| ApiEndpoint | No | Yes | The endpoint's `ReadOnlyTools` policy, which also removes Armada's MCP tools | Depends on the model |
| Custom | No | No | No | |

Armada uses resume for conversation turns when `Executives.ResumeSessions` is on (2.0.0): only Claude Code on the
Admiral's host, where Armada chooses the session id (`--session-id <uuid>` on the first turn, `--resume <uuid>` after it). The
other runtimes that resume do so by an id their harness chooses, which Armada does not capture yet, so their turns run fresh.
See [EMPLOYEE_MEMORY.md](EMPLOYEE_MEMORY.md#session-continuity).

Variables and files reach a CLI on the Admiral through the launch environment and the per-launch files above. On a Harbor
the launch request carries the variables, and the Harbor writes the same files next to the process.

pi 1.4 offers the tools of a server only through its `codemode` tool unless the entry says `"exposure": "direct"` or
`"deferred"`. Armada's per-run entry uses `deferred`.

## Where interactive turns run

Turns and narrations of executives, direct captain chat, conversation summaries, and vessel
Model Context builds are routed exactly like missions (see
[HARBOR.md](HARBOR.md#dock-affinity-and-routing)): when an eligible Harbor is connected (enabled, under capacity,
advertising the captain's runtime and the vessel's required capabilities, the vessel's preferred Harbor first, a
pinned dock's Harbor only), the CLI runs on that Harbor and its output streams back over the link; with
`requireHarborForLaunch` on, only the launching user's Harbors count, and with none connected the turn waits
briefly for one that was connected recently, then fails with the cause instead of running on the Admiral host. With the policy off and no eligible
Harbor, the turn runs on the Admiral host as before. On a Harbor:

- A chat or conversation turn runs in a scratch directory the Harbor creates for the job and removes when it ends. A conversation turn's
  prompt then gets a "Repository checkouts on this machine" section: the conversation owner's active vessels that the
  Harbor has a checkout of (mapped in its settings or found under its root folders, not its own clones), with each
  checkout's path, because a vessel's `LocalPath` and `WorkingDirectory` describe the Admiral's machine. The Admiral
  learns a Harbor's checkouts when it links (four lookups at a time, in the background) and keeps the answers for 10
  minutes, refreshing them after that while still serving the old answer. A turn waits at most 10 seconds for vessels
  not looked up yet; lookups still running then finish in the background for the next turn. A turn of a
  conversation on a vessel runs in its reading dock, which the Harbor creates like any other dock. A Model Context build needs the repository, so
  it runs in the dock's path and fails when that path does not exist on the Harbor host.
- The turn's run token is bound on the Harbor against `harbor.advertisedMcpBaseUrl`, as for missions, so
  that URL must be reachable from the Harbor host. Only a plain `http://host:port/mcp` URL can be bound per launch; with
  any other form (for example `https://`) the CLI gets the token in `ARMADA_MCP_TOKEN` but no Armada MCP server.
- `ApproveInArmada` works for Claude Code and Mux when the Harbor advertises the `cli-permission-prompt` capability for
  the runtime, and otherwise runs as `Refuse`, as for missions (see [CLI tool permissions](#cli-tool-permissions));
  `Bypass` and `Refuse` apply unchanged.
- Stopping the turn kills the process on the Harbor.
- The CLI's final-message file (Codex `--output-last-message`, Mux) is returned over the link.

ApiEndpoint captains always run in-process on the Admiral for these turns (they have no CLI, and their tool activity and
in-process permission prompts need the in-process runtime). Fleet categorization reads files its captain writes on the
Admiral host, so it always runs there and is refused while `requireHarborForLaunch` is on. When a CLI is missing on the
Admiral host the turn fails with "The ClaudeCode CLI ('claude') is not installed on the Admiral host ..." (error code
`RuntimeNotInstalled`) instead of the raw process-start error; when it is missing on the Harbor, the turn fails at once
with the Harbor's reason (`HarborLaunchFailed`).

## How Armada launches each runtime

Every CLI runtime except Mux and Antigravity gets its prompt on standard input, not as an argument. On Windows these CLIs are usually npm `.cmd`
wrappers, and `cmd.exe` truncates a multi-line argument at the first newline; stdin avoids that on every platform. All
CLI launches also set `MSBUILDDISABLENODEREUSE=1` and `DOTNET_CLI_TELEMETRY_OPTOUT=1`, because captains build .NET code
often and orphaned MSBuild nodes outlive the mission otherwise.

Every launch is isolated: the captain gets its run token and the Armada MCP server that Armada writes for that launch, and
never the Armada entry of the person whose machine it is. Armada writes the configuration into a directory of that launch
under the system temp directory, readable by its own account alone, and removes it after the run. It contains the Armada MCP
server at `http://<host>:<mcpPort>/mcp` (`localhost` unless the Admiral is bound to another hostname; the advertised URL on a
Harbor). A launch without a run token, such as captain chat, gets no Armada server. Until 2.0.0 this was the setting
`IsolateCaptainLaunch`, off by default; the key is now ignored. Each runtime section names the mechanism.

Since 1.6.0 isolation scopes the MCP configuration and nothing else. In 1.5.0 it pointed `CODEX_HOME`, and `HOME` for
Gemini and Cursor, at the empty scoped directory, which hid the CLI's sign-in and made an isolated captain run signed
out. Now `CLAUDE_CONFIG_DIR`, `CODEX_HOME`, `GEMINI_CLI_HOME`, `HOME`, `USERPROFILE` and `MUX_CONFIG_DIR` always stay
where the captain's runtime login (or the host default login) puts them, and each runtime gets its Armada server
through a flag, an override or a project file instead. No isolation step uses a symbolic link.

### Runtime logins

A captain's optional `loginId` (`rlg_` id) binds it to a [runtime login](RUNTIME_LOGINS.md): one vendor account on one
host. Without one the captain runs as whatever the host user is signed into, exactly as in 1.5.0. The login must be
for the captain's runtime and live on the captain's launch host (the Admiral, or the Harbor in
`usageCaptureHarborId`); create and update reject a mismatch (`400` with code `RuntimeLoginMismatch` over REST), and the captain carries a
read-only `login` summary (name, runtime, host, account email, status). Several captains may share one login, and
then share its quota, its cooldowns and its `maxConcurrentMissions`.

For every bound captain (any mode other than `HostDefault`) the launch first removes every inherited credential and
selector variable on the configurable `RuntimeLogins.Launch.InheritedCredentialVariables` list (`ANTHROPIC_*` keys
and config, `CLAUDE_CODE_OAUTH_TOKEN`, the Bedrock, Vertex and Foundry switches, `OPENAI_API_KEY`, `CODEX_HOME`,
`GEMINI_API_KEY`, the `GOOGLE_*` credentials, `GEMINI_CLI_HOME`, `MUX_CONFIG_DIR`, `CURSOR_API_KEY`,
`PI_CODING_AGENT_DIR`, the `AGY_*` and `ANTIGRAVITY_*` credentials and more), so a key in the Admiral's or Harbor's own
environment can never leak into a login. Then it applies the login's own variables last:

| Runtime | What a login sets |
|---------|-------------------|
| Claude Code | `CLAUDE_CONFIG_DIR` and `CLAUDE_SECURESTORAGE_CONFIG_DIR` set to the login directory, `ANTHROPIC_CONFIG_DIR` set to `<dir>/anthropic` |
| Codex | `CODEX_HOME` set to the directory, plus `-c cli_auth_credentials_store="file"` so the sign-in never goes to an OS store |
| Gemini | `GEMINI_CLI_HOME` set to the directory and `GEMINI_FORCE_FILE_STORAGE=true`; an inherited `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE` is removed because it selects one keychain item every login would share |
| Antigravity | `--gemini_dir <dir>` and the file token store (see [Antigravity](#antigravity)) |
| Cursor | `HOME` (and `USERPROFILE` on Windows) set to the directory; unverified, because `cursor-agent` was not available when 1.6.0 was checked |
| OpenCode | `XDG_DATA_HOME`, `XDG_CONFIG_HOME`, `XDG_STATE_HOME` and `XDG_CACHE_HOME` under the directory (`data`, `config`, `state`, `cache`), plus `--standalone` so the CLI runs a private server instead of joining the host's shared one |
| pi | `PI_CODING_AGENT_DIR` |
| Mux | `MUX_CONFIG_DIR` |

An API-key login also reads its key at launch from the owner-only `armada-api-key` file in the login directory on its
host and sets only that runtime's key variable (`ANTHROPIC_API_KEY`, `OPENAI_API_KEY` for Codex, which also gets an
API-key `auth.json`, `GEMINI_API_KEY` for Gemini and Antigravity, `CURSOR_API_KEY`). The key never goes on the command
line or through a shell. A login directory that is missing on the host fails the launch with `RuntimeLoginUnavailable`
rather than falling back to the host default login. A bound captain's arguments may not replace the login: Claude
Code `--settings`, Mux `--config-dir`, Codex overrides of `cli_auth_credentials_store` or `forced_login_method`, and
the Antigravity directory, provider and updater flags are refused (`RuntimeLoginConflictException`).

### Claude Code

```
claude --print --verbose [--output-format stream-json [--include-partial-messages]] [--model <model>]
    (--dangerously-skip-permissions | --permission-mode acceptEdits --allowedTools mcp__armada
     [--permission-prompt-tool mcp__armada__cli_permission_prompt])
```

Missions run with `--output-format stream-json` so their progress is visible while they run (see
[Mission progress streaming](#mission-progress-streaming)); conversation turns add
`--include-partial-messages` to stream the reply token by token. Without auto-approve (the `Refuse` and
`ApproveInArmada` policies, see [CLI tool permissions](#cli-tool-permissions)) Claude Code accepts file edits, allows
Armada's own MCP tools, and refuses any other tool, including shell commands, that the project's Claude Code settings do
not allow; print mode refuses rather than prompts. Under `ApproveInArmada` the launch adds `--permission-prompt-tool
mcp__armada__cli_permission_prompt`, so such a tool is sent to Armada and waits for an approver instead of being refused,
and `MCP_TOOL_TIMEOUT` and `CLAUDE_CODE_MCP_TOOL_IDLE_TIMEOUT` are raised to `Permissions.PromptParkSeconds` plus two
minutes so Claude Code does not abandon the waiting call first (the second one ends a silent call after 300 seconds whatever
the first one says). Armada sets
`CLAUDE_CODE_DISABLE_NONINTERACTIVE_HINT=1`, removes `CLAUDECODE` and `CLAUDE_CODE_ENTRYPOINT` so a captain can start
even when the Admiral itself was launched from inside a Claude Code session, and sets `MAX_THINKING_TOKENS` from the
captain's reasoning effort. Every launch adds `--setting-sources project,local --strict-mcp-config --mcp-config
<dir>/armada-mcp.json`, whose `X-Token` header takes the run token from the environment. The user's own
`~/.claude/settings.json` is therefore not read: an `apiKeyHelper` or `env` that lives only there does not reach a captain, so
use a [runtime login](RUNTIME_LOGINS.md) for it. Claude Code is the only runtime that reports `SupportsResume`.

Guides: [INSTRUCTIONS_FOR_CLAUDE_CODE.md](INSTRUCTIONS_FOR_CLAUDE_CODE.md),
[CLAUDE_CODE_HARNESS.md](CLAUDE_CODE_HARNESS.md).

### Codex

```
codex exec --skip-git-repo-check [--json] --sandbox workspace-write [--model <model>] [-c model_reasoning_effort=<level>] [--output-last-message <file>]
```

`--json` is added for missions (see [Mission progress streaming](#mission-progress-streaming)) and for conversation and chat
turns, which read its typed events.

The approval mode defaults to `full-auto`, sent as `--sandbox workspace-write` (Codex 0.159 removed the `--full-auto`
alias from `codex exec`, which never prompts). A captain without auto-approve always gets `--sandbox workspace-write`,
on every OS. `--skip-git-repo-check` lets chat and conversation turns start in their
throwaway directory, which is not a git repository. On Windows, `full-auto` is sent as
`--dangerously-bypass-approvals-and-sandbox` instead, and a `dangerous` mode sends that flag on every OS. The final reply is read from the
`--output-last-message` file. Launches keep `CODEX_HOME` where the login puts it (it holds `auth.json`):
they disable every server of that `config.toml` with `-c mcp_servers.<name>.enabled=false` overrides and add a fresh
Armada entry with one more `-c`. When Armada validates a Codex captain it first runs `git init` in the scratch
directory, since Codex expects to run inside a git repository.

Guides: [INSTRUCTIONS_FOR_CODEX.md](INSTRUCTIONS_FOR_CODEX.md), [CODEX_HARNESS.md](CODEX_HARNESS.md).

### Gemini

```
gemini [--model <model>] --approval-mode (yolo | auto_edit)
```

`auto_edit` is used when the captain runs without auto-approve.

Gemini reads the prompt from piped stdin when no `-p` is given. Launches leave `GEMINI_CLI_HOME` and `HOME`
alone (they hold `.gemini/oauth_creds.json`), write a scoped system settings file with the Armada server, point
`GEMINI_CLI_SYSTEM_SETTINGS_PATH` at it (system settings merge last, so the entry wins), and add
`--allowed-mcp-server-names armada` to keep every other server out.

Guides: [INSTRUCTIONS_FOR_GEMINI.md](INSTRUCTIONS_FOR_GEMINI.md), [GEMINI_HARNESS.md](GEMINI_HARNESS.md).

### Antigravity

```
agy --output-format stream-json [--dangerously-skip-permissions] [--model <id>] [--effort <level>] --print <prompt>
```

`agy` (verified on 1.5.18) has no stdin prompt mode for text, so the prompt is the value of `--print` (attached as
`--print=<prompt>` when it starts with a dash). `agy` is a native executable on every OS, so the argument never passes
through `cmd.exe`, but a Windows command line is limited to 32,767 characters. `--dangerously-skip-permissions` is
dropped when the captain runs without auto-approve; print mode then soft-denies every tool call that needs approval.
Every run sets `AGY_CLI_DISABLE_AUTO_UPDATE=true`.

The stream is one JSON object per line keyed by `event`: `init`, `step_update` (an `agent_response` step carries
`text_delta` reply text) and a terminal `result` with `status` `SUCCESS` or `ERROR`, the `response`, the `error`
text and token `usage`. The final message is the result's `response`. A result with status `ERROR` makes exit 0 a
failure, and its first error line is compared as a whole line to the sign-in, quota and unknown-model messages `agy`
prints (`authentication_error`, `usage_limit_reached`, `model_not_found`); other text is read for an HTTP status, a
Google RPC status or a network error.

`agy` reads MCP servers only from `<profile>/config/mcp_config.json` (`~/.gemini` unless `--gemini_dir` moves it), so
a run token and the approval of an executive's acts are not expressed for it: redirecting the profile would also move its login. A launch is
refused while that file holds an Armada entry (see [Captains without a run token](#run-tokens)).

**Logins.** A Google-account login runs with `--gemini_dir <login directory>`, `AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true`
(on 1.5.18 the SSH indicator alone no longer keeps the token out of the shared OS keyring on macOS), a nonempty
`SSH_CONNECTION` (a real one is kept, otherwise a loopback placeholder; what 1.5.7 needs), `AGY_CLI_DISABLE_AUTO_UPDATE=true`,
inherited Google and Antigravity credentials removed, and `--settings {"modelProvider":""}`. Tools started inside an
Antigravity session inherit the SSH indicator, which can change how they detect a remote session. An API-key login
passes `GEMINI_API_KEY` in the child environment and `--settings {"modelProvider":"gemini"}`.

Before a Google-account session Armada reads `agy --version` (recorded in the logs) and checks capability, not an
exact version: it runs `agy --gemini_dir <empty temp dir> models` with the login environment and expects the CLI to
create `<dir>/antigravity-cli` and report that it is signed out. The result is cached per executable path and
version. A launch is refused only when a capability is missing (the directory is ignored, or an empty profile still
finds an account, which means the shared keyring), or when the version is below the configurable minimum (1.5.7). A
version outside the configurable known-good list (1.5.7 and 1.5.18) launches with a one-time warning,
`agy X.Y.Z has not been verified with Armada.` API-key logins skip the check. See
[runtime-logins/CLI_VERIFICATION_1.6.0.md](runtime-logins/CLI_VERIFICATION_1.6.0.md).

Usage: Armada reads the account's five-hour and weekly limits with `agy usage --json`, which makes no model call. It needs
`agy` 1.5.22 or later; on an older one the captain's usage is `Unsupported` and names that version; update `agy`, then capture again. The account has one pair of
limits for the Gemini models and another for the Claude and GPT models. Every view names the group, and routing and quota holds
judge a captain by the group its model belongs to. A captain with no model set, or a model of neither group, is judged by the
tighter one, so set a model when one group may run out. A login with an API key has no plan windows.

For token totals Armada adds up the usage of each model step and takes the total of the final result; a run that ended without
one is marked as estimated. The tokens are recorded under the model `agy` names in its `init` event, or else the captain's
model. When neither names one, they are recorded under `Antigravity` and have no price.

Guides: [INSTRUCTIONS_FOR_ANTIGRAVITY.md](INSTRUCTIONS_FOR_ANTIGRAVITY.md), [ANTIGRAVITY_HARNESS.md](ANTIGRAVITY_HARNESS.md).

### Cursor

```
cursor-agent -p [--model <model>] [--force] --output-format text
```

`--force` is omitted when the captain runs without auto-approve. Launches leave `HOME` alone and write a
project `.cursor/mcp.json` into the dock's working directory that redefines `armada` (and any host alias of it) as the
scoped server. The file is excluded from git and removed after exit, or the dock's own copy is restored.

Guides: [INSTRUCTIONS_FOR_CURSOR.md](INSTRUCTIONS_FOR_CURSOR.md), [CURSOR_HARNESS.md](CURSOR_HARNESS.md).

### Mux

```
mux print [--config-dir <dir>] [--mcp-config <dir>/mcp-servers.json] [--effort <level>] [--show-thinking]
    --output-format jsonl [--output-last-message <file>] (--yolo | --approval-policy <policy>)
    [--endpoint <name>] [--model <model>] [--base-url <url>] [--adapter-type <type>]
    [--temperature <t>] [--max-tokens <n>] [--system-prompt <path>] --working-directory <dir> <prompt>
```

Mux is the most configurable runtime because its per-captain options (endpoint, base URL, adapter
type, temperature, max tokens, system prompt path, approval policy) are stored on the captain and passed through.
`--mcp-config` is added whenever `mcp-servers.json` exists in the Mux config directory (`--config-dir`, then
`MUX_CONFIG_DIR`, then `~/.mux`). An empty, `auto`, or `autoapprove` approval policy becomes `--yolo`; anything else is passed as
`--approval-policy`. When the CLI tool permission policy resolves to `Refuse`, the policy is `deny` whatever the captain sets. Mux is the only runtime with a
named approval policy per captain (`muxApprovalPolicy` on the captain MCP tools); the other runtimes have only the
on/off policy. Launches keep `MUX_CONFIG_DIR` where the login puts it (it holds
`endpoints.json`) and pass a scoped `mcp-servers.json` with `--mcp-config` and `--strict-mcp-config`; for a mission with a
run token that document authenticates with the token (API-key auth in `X-Token`).
Mux is the one CLI runtime that takes the prompt as a positional argument (the last one) rather than on stdin.
The per-captain `configDirectory` option was removed in 2.0.0. A Mux captain with a config directory of its own is bound
to a Mux runtime login that names it (see [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md)); a captain that still carries the
option and has no login is refused at launch and when saved, with a message that says so.

Guides: [INSTRUCTIONS_FOR_MUX.md](INSTRUCTIONS_FOR_MUX.md), [MUX_HARNESS.md](MUX_HARNESS.md).

### OpenCode

```
opencode run --format json [--model <model>] [--variant <variant>] [--thinking] [--auto]
```

The prompt goes to stdin and OpenCode runs in the dock working directory; there is no `--dir` flag, because OpenCode 2
rejects it. `--auto` is omitted when the captain runs without auto-approve. The final message is rebuilt from the JSON
events: the `text` events after the last `tool_use`, never `reasoning` or `error` events, with any leaked think block
removed. A failed model call is an `error` event on stdout, read as a provider error (status, open-model message, or
the event's own type such as `provider.no-route`); exit 0 after an error event with no later reply counts as a failure.
OpenCode 2 also dropped `--variant` (the variant is now a `#variant` suffix on `--model`), so a captain with a reasoning
effort set fails to launch on OpenCode 2 until Armada detects the CLI version; leave reasoning effort Off for an
OpenCode 2 captain. OpenCode
always reads the user's `~/.config/opencode/opencode.json` (or `.jsonc`), so Armada turns the Armada entry there off through
`OPENCODE_CONFIG_CONTENT` and adds its own in the same variable. It is also missing from `armada doctor` runtime detection, as noted above.

Guides: [INSTRUCTIONS_FOR_OPENCODE.md](INSTRUCTIONS_FOR_OPENCODE.md),
[OPENCODE_HARNESS.md](OPENCODE_HARNESS.md).

### pi

```
pi -p --mode json --no-session [--approve] [--model <provider/id>] [--thinking <level>]
   [--exclude-tools bash,powershell | --extension <bin>/Pi/armada-permission-gate.ts] [@<prompt file> (Windows)]
```

The prompt goes to stdin (on Windows to a temporary file passed as `@<file>`, because stdin through pi's npm `.cmd`
wrapper is unverified there) and pi runs in the dock (or turn) working directory; pi has no directory flag.
`--exclude-tools bash,powershell` is added under the `Refuse` policy and
`--extension <bin>/Pi/armada-permission-gate.ts` under `ApproveInArmada` (see the permissions table below). `--approve` is added when Armada
writes the per-run `.pi/mcp.json` binding, so the headless run trusts the project; it also loads the repository's own
`.pi/extensions` and `.pi/settings.json`, the same trust a captain already has through `bash`. Mission instructions are
written to `AGENTS.override.md` (pi loads only one of `AGENTS.override.md`, `AGENTS.md`, `CLAUDE.md` per directory),
which carries the repository's `AGENTS.md` (or `CLAUDE.md`). Token usage and cost come from each assistant
`message_end` usage. pi exits 0 in JSON mode even on a provider error, so Armada treats a final `stopReason` of
`error`, `aborted`, or `length` (or a missing `agent_end`) as a failure. pi is stopped with SIGTERM and a process tree
kill, never SIGINT. An Armada entry in
`~/.pi/agent/mcp.json` is redefined by the project `.pi/mcp.json` that Armada writes for the run.
Windows behavior (the `@file` prompt, Git Bash, the `powershell` tool) is unverified on a real Windows host.

Guides: [INSTRUCTIONS_FOR_PI.md](INSTRUCTIONS_FOR_PI.md), [PI_HARNESS.md](PI_HARNESS.md).

### ApiEndpoint

No process is started. `ApiAgentRuntime` resolves the captain's model endpoint (configured under **Configuration >
Endpoints** in the dashboard) and runs a tool-calling loop inside the Admiral, up to the endpoint's `maxIterations` per run (default 100), with Armada's built-in
coding tools: read, write, edit, multi-edit, glob, grep, list and manage directories, file metadata, delete, run
process, and a task-plan pair. The model comes from the endpoint; a captain-level model overrides it. When Armada
supplies `ARMADA_MCP_URL` and `ARMADA_MCP_TOKEN`, the loop also connects to Armada's own MCP server as that caller and
exposes its tools to the model. Conversation turns and missions always supply them.

A run ends when the model replies without calling a tool. The Admiral sets `ARMADA_REQUIRES_COMPLETION_LINE=1` on
mission launches whose employee must end with `[ARMADA:RESULT] COMPLETE` (every stage except Judge, Plan and
Record, which end with a verdict, a plan or a record). With it set, a reply without that line gets a nudge to finish;
bold, backticked or bulleted forms of the line are accepted. The variable travels to Harbors in the launch environment.

Since 1.5.0 a mission launch also names the stage's submit tool (`ARMADA_SUBMIT_TOOL`, with the
stage's duty in `ARMADA_SUBMIT_DUTY`; 1.x sent the persona's name in `ARMADA_SUBMIT_PERSONA`), and the loop offers it as
a native tool: `armada_submit_plan` for a Plan stage,
`armada_submit_verdict` for a Judge stage, `armada_submit_result` for the other contract stages (see
[MCP API](MCP_API.md#stage-submissions)). The runtime checks each call with the Admiral's validator and returns the
errors in the same turn, so the model fixes the submission instead of the stage being rerun. A valid call is forwarded to
the Admiral's MCP tool when the run has MCP access, which stores it at once; without MCP it is written into the run's
output as an `[ARMADA:SUBMISSION]` block, which the Admiral stores at completion. An accepted submission finishes the
stage without a completion line. When the model stops calling tools without submitting and its reply does not meet the
text contract either (no valid plan, verdict line, completion line or verifier block), the loop sends up to two forced
turns that offer only the submit tool with `tool_choice` set to `required`; if the model still does not submit, the
marker text decides as before. A structured-output (`response_format: json_schema`) final turn is not used: the
inference client Armada uses does not expose it.

Armada's MCP catalog has more than 360 tools, and the schemas of a list are resent on every model turn. The Admiral
therefore keeps each list inside a budget and offers [`find_tools`](MCP_API.md#tool-lists-and-find_tools) for the rest, on
every runtime. The API runtime sends that list as it is. An endpoint with `AllowedTools` gets exactly those tools and no
search. Against an Admiral without `find_tools`, the runtime defers by itself as before (`ARMADA_MCP_TOOL_SCOPE` and
`armada_discover_mcp_tools`). The context-window check that
compacts earlier tool output counts the tool schemas sent, not only the messages.

Since 1.5.0 the loop also absorbs three common open-model tool-calling failures:

- **Tool calls written as text.** When a complete reply has no native tool calls but its text holds
  `<tool_call>{json}</tool_call>`, `<function=name>...</function>` (with a JSON body or `<parameter=x>` tags), or a fenced
  JSON block with a tool name and arguments, the calls are run as real calls and the markup is removed from the reply.
  Only permitted tools are recovered, and never from a reply cut at the output-token limit or from a failed stream. Each
  recovery is logged as a `[recovery]` diagnostic, and the run ends with a per-model count.
- **Unknown tool names.** A call to a tool that does not exist gets `unknown_tool` with the names the captain can call;
  `tool_not_allowed` is kept for a tool the endpoint's inference policy turns off.
- **Repeated identical calls.** After `repeatedToolCallLimit` (default 3) identical calls in a row, each further result
  carries a note that the result will not change; twice that many ends the run as `degenerate_output`, a task failure
  that tier-up can route to another captain.

## Mission progress streaming

In text mode a captain prints nothing until it finishes (Claude Code's `--print` prints only the final reply), so a
mission looked silent until the end. Missions therefore run with the runtime's structured output where it has one, and
Armada decodes it as it arrives:

| Runtime | Mission launch | Readable output (as text mode printed it) | Activity |
|---|---|---|---|
| Claude Code | `--output-format stream-json` (with the existing `--verbose`, without partial messages) | the terminal `result` event's text | each `assistant` message's text, thinking, and `tool_use` blocks |
| Codex | `exec --json` (the final message is still written to `--output-last-message`) | on stdout, the turn's last `agent_message`, printed when the turn completes or fails (or when the process ends first), and an `error` event's message; on stderr, each `agent_message` as it completes, as text mode's transcript showed it | `command_execution` and `mcp_tool_call` items as they start; `reasoning`, `file_change`, and `agent_message` items as they complete |
| Gemini, Cursor, Mux, OpenCode, Antigravity | unchanged | unchanged (plain text, Mux's own events, or the OpenCode and Antigravity JSON lines, rendered by the log formatter) | none |
| pi | `--mode json` (always) | the last assistant message's text | each assistant message's text, thinking, and tool calls |
| ApiEndpoint | unchanged | unchanged | each tool call as it starts |

The decoded readable lines are what text mode printed, so the mission's final message, `AgentOutput`, the
`[ARMADA:...]` protocol lines in it, the diff capture, and landing work exactly as before. A plain line in a structured
stream (a CLI warning, or a CLI that ignores the flag) is passed through as text. The mission log gets the readable
lines plus one `> ` line per activity, never the raw JSON. Each activity is typed (`RuntimeActivity`: `Kind` ToolCall,
Text, or Thinking; `ToolName`; `Description`; `Detail`, the short input such as the command for Bash or the path for
an edit; and a one-line `Summary` such as `Running tests: dotnet test src/App.sln`), parsed by
`RuntimeActivityParser` in Core from the same stream models conversation turns use.

The latest activity counts as output for stall detection, is the mission's `Activity` on `GET /api/v1/missions/{id}`
and on the `mission.changed` WebSocket event, and is broadcast as `mission.activity` at most about once a second. On a
Harbor the Harbor decodes the stream: it reports the readable lines as ordinary output and the activity as `activity`
messages (see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md)), and shows it in its Running now list. A mission's time to
first output is now the time to its first activity, not to its final reply.

## Running agents safely

By default every mission launches its CLI with its "do not ask me" switch on (the `Bypass` CLI tool permission policy,
`Permissions.MissionDefaultPolicy`): `--dangerously-skip-permissions` for Claude Code, `--sandbox workspace-write` for
Codex (and `--dangerously-bypass-approvals-and-sandbox` on Windows), `--approval-mode yolo` for Gemini, `--force` for
Cursor, `--yolo` for Mux unless an approval policy is set, `--auto` for OpenCode, and pi's default (pi never prompts). A captain runs unattended inside a
git worktree, so there is nobody to answer a permission prompt; without these flags a mission stalls or is refused on
its first shell command.

The consequence is that a captain can run any command the Admiral's (or Harbor's) user account can run, on that
machine, with that user's credentials. The worktree is a working directory, not a sandbox. Run captains under an
account that has only what the work needs, keep secrets you do not want an agent to read out of that account's home
directory, and prefer a dedicated machine or VM for fleets that touch untrusted repositories.

These settings turn the switch off (the full resolution order is under [CLI tool permissions](#cli-tool-permissions)):

- **Per captain:** `CliPermissionPolicy` (`Refuse`, `ApproveInArmada`, `Bypass`, or unset to inherit), set with
  `PUT /api/v1/captains/{id}/cli-permission-policy`, the MCP tool `set_captain_cli_permission_policy`, or the captain
  page in the dashboard (global admins, or tenant admins of the captain's tenant). Under `Refuse`, Claude Code runs
  with `--permission-mode acceptEdits --allowedTools mcp__armada`, Codex with `--sandbox workspace-write`, Gemini with
  `--approval-mode auto_edit`, Cursor without `--force`, OpenCode without `--auto`, pi with `--exclude-tools bash,powershell`, and Mux with approval policy `deny`
  (a captain's `muxApprovalPolicy` can be stricter than the policy, never looser).
- **Per employee:** the same policy on the employee, set with `PUT /api/v1/employees/{id}/cli-permission-policy`, the MCP
  tool `set_employee_cli_permission_policy`, or the employee page. It wins over the captain the employee runs on.
- **Per vessel:** a command rule with scope `Vessel` and pattern `*`. A `Deny` rule for every tool turns a `Bypass`
  launch into `Refuse`.
- **Server defaults:** `Permissions.MissionDefaultPolicy` (default `Bypass`, the behavior before CLI tool permissions)
  and `Permissions.TurnDefaultPolicy` (default `ApproveInArmada`) in `settings.json` or Settings > Security > CLI Tool Permissions.
- **Executives:** the turns of an executive resolve their own policy: the conversation, the executive, its captain, then
  `Permissions.TurnDefaultPolicy`. A captain's `Bypass` applies to a turn only when `Permissions.TurnDefaultPolicy` is
  `Bypass` too, because any signed-in user can start a turn. Set that default to `Bypass` only when everyone who can use
  an executive is trusted with a shell on the Admiral host.

The per-captain and per-vessel `autoApprove` switches of 1.x are gone. The upgrade turned each one that was set into a
policy or a rule ([UPGRADING.md](UPGRADING.md#command-policies-replace-the-auto-approve-switches)).

Every command Armada itself runs on a user's behalf (workspace exec, fleet action commands, check runs, Harbor probes,
merge-queue tests) is recorded as an `audit.command` event. See [SECURITY_REVIEW.md](SECURITY_REVIEW.md#running-agents-safely) for the threat
model.

Proposals of a conversation cover Armada's own MCP tools, not the agent's shell or file tools. Those are governed by CLI tool
permissions, which under `ApproveInArmada` put a person in front of each tool call that needs approval.

## CLI tool permissions

A CLI tool permission policy decides what happens when a captain's own tool needs permission (a shell command, a web
fetch, a file tool outside the accepted edits). Armada's own MCP tools are not affected: they are authorized per tool
for the captain's caller, and conversations turn state changes into proposals.

| Policy | Effect |
|--------|--------|
| `Refuse` | Tools that need approval are refused; the turn or mission continues without them. |
| `ApproveInArmada` | The CLI's permission prompt becomes a CLI permission request that an approver allows or denies in Armada (dashboard Approvals and CLI Tool Permissions, TUI Approvals, the inbox, the conversation, REST, MCP, or WebSocket). A matching rule decides without asking. When nobody answers within `Permissions.PromptParkSeconds` (default 600), the run is stopped with its work kept and the request stays open ([below](#when-nobody-answers)). |
| `Bypass` | The runtime's own permission-bypass flag: the captain can run any command as the Admiral's (or Harbor's) user. |

**Resolution.** Each launch resolves one policy, most specific first, in `CliPermissionPolicyResolver`:

| Turns of an executive | Missions |
|-----------|----------|
| 1. The conversation's `CliPermissionPolicy` (`Bypass` only by an admin) | 1. Approve all, chosen for the run at dispatch: `Bypass` |
| 2. The employee's `CliPermissionPolicy` | 2. The employee's `CliPermissionPolicy` |
| 3. The captain's `CliPermissionPolicy`; a captain-level `Bypass` only when `Permissions.TurnDefaultPolicy` is `Bypass` | 3. The captain's `CliPermissionPolicy` |
| 4. `Permissions.TurnDefaultPolicy` (default `ApproveInArmada`) | 4. `Permissions.MissionDefaultPolicy` (default `Bypass`) |

A `Deny` rule for every tool (pattern `*`) that applies to the launch turns its `Bypass` into `Refuse` (source
`DenyRule`), except under Approve all. Milestone narrations and conversation
summaries resolve like turns but never prompt (nobody is waiting for them), so `ApproveInArmada` runs them as
`Refuse`. Finally, `ApproveInArmada` falls back to `Refuse` when the captain runs on a Harbor that cannot send its
permission prompts to Armada (`RemoteHarbor`, see below), when its
runtime has no permission prompt hook Armada can answer (`RuntimeUnsupported`; for Mux, when the `mux` on the Admiral
host is missing or older than 1.5.0), or when a Claude Code, Mux or pi launch has no run token
(`NoSessionToken`). The result
(`Requested`, `Effective`, `Source`, `FallbackReason`, and a one-line `Note` that says where to change it) is shown in
the conversation header (`Conversation.CliPermission`) and written as the first Armada line of every mission log.

Why the defaults differ: missions run unattended, and a prompting default would hold every mission on approvals. Conversation turns can be started by any user of the tenant and someone is watching the
conversation, so they ask instead.

### When nobody answers

A prompt holds its run while it waits. After `Permissions.PromptParkSeconds` (at most 85 seconds for a Mux captain, because
Mux ends the waiting call itself after 100) Armada stops the run instead of denying the
call: it commits the work to the mission branch, frees the captain, and gives the mission the status
`WaitingForApproval`. The request stays open in Needs You for as long as it takes, with the same choices.

The answer returns the mission to `Pending`, and the next run gets it. The prompt of that run names the request and the
decision. An allowed call runs the first time the employee makes it again. A denied call stays denied. A run whose stop
Armada cannot confirm, for example on a Harbor that is away, goes on, and finds the answer when it asks again.

Two cases differ. A run dispatched with **Approve** as its default answer is still approved by the clock. A mission that
is cancelled closes its open request.

Who may answer depends on who the work is for. In the organization of an executive it is the person the executive
answers to, and the admins. For work a person dispatched directly, the owner may answer when
`Permissions.AllowOwnerApproval` is on.

**Per runtime.**

| Runtime | `Refuse` | `ApproveInArmada` | `Bypass` |
|---------|----------|-------------------|----------|
| Claude Code | `--permission-mode acceptEdits --allowedTools mcp__armada` (print mode refuses) | The same plus `--permission-prompt-tool mcp__armada__cli_permission_prompt`, `MCP_TOOL_TIMEOUT` and `CLAUDE_CODE_MCP_TOOL_IDLE_TIMEOUT` raised above the prompt timeout | `--dangerously-skip-permissions` |
| Codex | `--sandbox workspace-write` | Runs as `Refuse` | The approval mode: `full-auto` (the default) is `--sandbox workspace-write`, still sandboxed, on macOS and Linux and `--dangerously-bypass-approvals-and-sandbox` on Windows; only `dangerous` bypasses on every OS |
| Gemini | `--approval-mode auto_edit` | Runs as `Refuse` | `--approval-mode yolo` |
| Cursor | Without `--force` | Runs as `Refuse` | `--force` |
| OpenCode | Without `--auto` | Runs as `Refuse` | `--auto` |
| Antigravity | Without `--dangerously-skip-permissions` (print mode soft-denies tools that need approval) | Runs as `Refuse` | `--dangerously-skip-permissions` |
| pi | `--exclude-tools bash,powershell` (file reads, edits, and MCP tools stay available) | `--extension <bin>/Pi/armada-permission-gate.ts`: the extension's `tool_call` hook sends `bash`, `powershell`, and any other tool that is not a file tool or an Armada MCP tool to `cli_permission_prompt` (bash is reported as `Bash`, so Bash rules apply); a denial becomes the tool's error result, and an unreachable Admiral or a timeout blocks the call | pi's default (all tools, no prompts) |
| Mux | `--approval-policy deny` | Mux 1.5.0 or later: `--approval-policy ask --permission-prompt-tool armada.cli_permission_prompt --permission-prompt-timeout <prompt timeout + 120> --auto-approve-tools armada.*,write_file,edit_file,multi_edit,process_stop --sandbox workspace-write`; older Mux runs as `Refuse` | `--yolo` |
| ApiEndpoint | No CLI flags; the built-in `run_process` tool refuses every call | Each `run_process` call becomes a CLI permission request, answered in-process (no MCP token needed) | `run_process` runs without asking |

`Refuse` and `Bypass` are carried by the policy of the launched captain, so a Mux captain with an explicit
`muxApprovalPolicy` keeps that policy in both. Under `ApproveInArmada` the prompt tool replaces an explicit `ask` or
`auto`, and an explicit `deny` stays (it is stricter). Harbor launches (missions, and conversation turns that run on a Harbor) apply `Refuse` and `Bypass` the same way (through the
launched captain's policy). `ApproveInArmada` works on a Harbor that advertises the `cli-permission-prompt`
capability for the captain's runtime (its detail lists the runtimes: Claude Code always, Mux when the Harbor's `mux` is
1.5.0 or later): the launch request carries `CliPermissionPolicy` and the prompt timeout, and the Harbor sets up the
same prompt tool flags as the Admiral host against the scoped MCP server it binds the token to. On an older Harbor, a
Harbor without that runtime in the list, or a launch without a run token, `ApproveInArmada` runs as `Refuse`
(`RemoteHarbor`). A conversation turn's policy is resolved before the turn is routed, so it counts any connected Harbor of the
tenant that can prompt for the runtime; if the turn then lands somewhere that cannot, it runs as `Refuse` and the Admiral
logs why.

ApiEndpoint captains have no CLI: the policy applies only to their built-in shell tool, `run_process`. Their other
built-in tools (read, write, edit, multi-edit, delete, directory and task-plan tools) run without asking under every
policy, and direct captain chat does not apply a policy at all. Rules for `run_process` take the
same specifiers as `Bash` rules, matched against its command line: `run_process(git status:*)`, `run_process(npm run *)`,
or an exact command. A command run through the shell is split like a Bash command line (every part must be allowed, and
substitution is never allowed); a call with an `args` vector runs without a shell, so it is one command: the command
followed by its arguments joined with spaces (operators and `$(...)` in an argument are literal text). The suggested rule,
which "Allow and remember" uses by default, names the command (`run_process(git status:*)`, or the exact command when the
program is not a plain word) and never the bare `run_process`, which would allow every command the captain runs. A bare
`run_process` (or `run_process(*)`) rule still allows everything, and the TUI rule dialog warns before remembering one.
`Bash` rules do not cover `run_process` and `run_process` rules do not cover `Bash`.

Mux captains (Mux 1.5.0 or later) send permission prompts the way Claude Code does: `mux print --permission-prompt-tool`
calls `cli_permission_prompt` on the scoped `armada` MCP server with Claude Code's arguments. Mux runs the `ask` policy
as auto-safe: read-only tools (read, list, glob, grep, web retrieval and search, task planning) run without asking.
Armada's own MCP tools and file edits (`write_file`, `edit_file`, `multi_edit`) are auto-approved like Claude Code's
`acceptEdits`, and `--sandbox workspace-write` refuses an edit outside the worktree. Everything else becomes a CLI
permission request with Mux's tool name: `run_process` (matched with the `run_process(...)` rules above), `process_start`,
`delete_file`, `manage_directory`, memory writes, and skills that run commands. Mux waits two minutes longer than
`Permissions.PromptParkSeconds`, so Armada stops the run first, and any error, timeout, or answer it
cannot read denies the call. A denial's message is returned to the model as the tool result.

**How a request flows (Claude Code).** Claude Code calls `cli_permission_prompt` on the scoped `armada` MCP server with
the tool name and input. Armada checks the applicable rules: a matching deny rule denies, a matching allow rule allows,
and either way the request is recorded with `DecisionSource` `DenyRule` or `AllowRule`. Otherwise it stores a `Pending`
request (input redacted; the original stays only in memory), posts a permission card when the request comes from a
conversation, announces `cli_permission.requested`, and holds the call until an approver decides, the run is parked, or the
turn or mission ends, or the captain cancels the call (`Cancelled`; Claude Code sends `notifications/cancelled` when a tool
call is interrupted, and the request is resolved at once). An allowed call runs with its original input; a denied one
returns a message that tells the model not to retry. On a permission card, the conversation's owner (when an admin)
can also choose **Allow for this conversation**: the call is allowed, the thread's policy becomes `Bypass` for later turns,
and the rest of the running turn's prompts are allowed without asking (`DecisionSource` `ConversationBypass`). Requests are listed in Settings > Security > CLI Tool Permissions (`/server?tab=security&part=cli-permissions`) in the dashboard and the
TUI (also in the TUI's Needs You). Decided, expired, and cancelled requests are deleted after
`Retention.CliPermissionRequestRetentionDays` (default 90; 0 keeps them), and a thread's requests are deleted with the
thread.

**Who decides.** Global admins and tenant admins of the request's tenant. The owner of the thread or mission can decide
too when `Permissions.AllowOwnerApproval` is `true` (default `false`). "Allow and remember" also stores an allow rule
(pattern defaulting to the request's suggested rule, scope `Captain`, `Vessel`, or `Global`) and is for admins only. A
captain session can never decide, and a conversation's captain cannot call the decide, rule, or policy tools.

**Rules.** Rules use Claude Code permission rule syntax and apply to the captain (`Captain` scope, missions and conversation
turns), the vessel (`Vessel` scope, missions), or every captain of the tenant (`Global`; a global admin can leave the
tenant empty for every tenant).

| Pattern | Matches |
|---------|---------|
| `Bash` or `Bash(*)` | Every shell command (an allow rule like this is `Bypass` for shell commands) |
| `Bash(git status:*)` | `git status` and `git status <anything>` |
| `Bash(npm run *)` | Glob: `*` matches any characters |
| `Bash(make test)` | Exactly `make test` |
| `run_process(git status:*)`, `run_process(npm run *)` | The ApiEndpoint shell tool's command line, with the same prefix, glob, and exact forms as `Bash` |
| `WebFetch(domain:example.com)` | URLs on that host; `domain:*.example.com` matches subdomains |
| `Edit(src/**)`, `Read(~/notes/*)`, `Edit(//srv/repo/**)` | Gitignore-style paths: relative to the mission's dock, under the home directory, or absolute (`//`). `*` stays within a path segment, `**` crosses segments. `Edit` covers Edit, Write, MultiEdit, NotebookEdit; `Read` covers Read, Glob, Grep, LS |
| `mcp__server`, `mcp__server__*`, `mcp__server__tool` | Every tool of an MCP server, or one tool |

Deny rules win over allow rules. A shell command line is split at `&&`, `||`, `;`, `|`, `|&`, `&`, and newlines outside
quotes, the way Claude Code applies Bash rules: it is allowed only when every subcommand matches an allow rule, and
denied when any subcommand matches a deny rule (deny rules also match the whole line and a prefix without a following
space). A command with command or process substitution (`$(...)`, backticks, `<(...)`, `>(...)`) or unbalanced quotes is never allowed by a
`Bash(...)` or shell `run_process(...)` rule, so it goes to an approver. A specifier on any other tool is not interpreted
and never matches.

### API captain limits and failure details

API missions require tool execution. If the endpoint disables tool calls or explicitly supplies an empty allowed-tool list, dispatch fails before creating a runtime or calling the provider. Mission details and the mission API retain the configuration problem and corrective action; the captain/dock are released and dependent stages are cancelled. Enable tools under **Configuration > Endpoints**, allow the tools needed for the task, then restart the mission. Blank/unrestricted and nonempty allowlists remain supported, as do read-only policies for appropriate tasks. This guard does not require a particular tool name, widen permissions, or disable conversations that intentionally have no tools.

Inference endpoints configure `inferenceOptions.maxIterations` (model turns, not individual tool calls),
`maxTokens` (reasoning and visible output share the provider's output budget), and `timeoutMs` per request.
An unset output limit uses PolyPrompt's provider defaults; a reasoning model may consume that limit before
returning a tool call or visible answer. Set an explicit sufficient output budget for long reasoning tasks.
Captain reasoning effort is forwarded to PolyPrompt; unsupported controls remain provider errors.

Mission details and the mission API's `failureReason` retain the precise runtime reason and an actionable
`Remediation:` paragraph when a limit or provider failure is reported. Output-token exhaustion, model-turn
exhaustion, and tool-call exhaustion have different remedies. Harbor sends typed failure metadata before
exit when requested by the Admiral, so API captain task failures do not become generic crashes or trigger
crash rescue. This does not change the existing `failureReason` wire format (a nullable string).

Partial work is not mission success. Built-in context guidance requires agents to preserve blocked work
and explain the blocker, without emitting a completion marker for an unfinished assignment. Untouched
legacy guidance is upgraded automatically; operator-edited templates are preserved.

### One-shot Claude mission lifetime

Claude missions are bounded jobs. Armada excludes the native `ScheduleWakeup` and `CronCreate` tools, disables session cron, turns automatic subagent fork mode off so delegated research can finish in the foreground, and sets a one-second idle-query exit delay. This does not change shell permission policy, remove foreground agent work, or alter nonmission chat/model-validation lifecycle settings. Mission completion still requires the real process outcome and the existing completion/review gates; output markers alone cannot approve work. Update Harbor as well as the Admiral for Harbor-owned jobs.

Heartbeat stalls publish caller-scoped `captain.stalled` history with elapsed inactivity, configured threshold, recovery availability and remediation. A captain whose Harbor lost its link is not judged stalled: it records one `captain.unreachable` and is held for `HarborDisconnectGraceMinutes` (default 60), then reconciled when the Harbor reconnects (`captain.reconciled`); see [HARBOR.md](HARBOR.md#unreachable-is-not-stalled). Successful recovery preserves that history even when the active mission no longer has a failure reason. Exhausted recovery includes the details in the mission failure reason.
