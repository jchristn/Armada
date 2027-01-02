# Captain Routing and Employee Priorities

Armada assigns pending missions to available captains. Employees define the role and can also define an ordered hierarchy of captain classes. A role does not imply a provider, model, or deployment location: any employee can prefer Codex, Claude Code, Mux, or another runtime in any order.

## Define a hierarchy

Set `captainPriorities` on an employee through REST, MCP, or its configuration editor. Each entry matches all its supplied fields. Array order establishes priority; entries need at least one matching field.

| Field | Meaning |
|---|---|
| `runtime` | Exact Armada runtime: ClaudeCode, Codex, Gemini, Cursor, Mux, OpenCode, Pi, Antigravity, ApiEndpoint, or Custom |
| `model` | Exact captain model identifier, ignoring case (maximum 1024 characters); no wildcard or substring matching |
| `endpoint` | For `runtime: Mux`, an exact endpoint name ignoring case. For `runtime: ApiEndpoint`, the exact, case-sensitive managed inference endpoint ID (`mep_...`), matched against `Captain.ModelEndpointId`. Maximum 1024 characters. Other runtimes cannot set this field. |
| `minimumTier` | Minimum effective Economy, Standard, or Premium tier; explicit captain tier overrides model classification (see Effective tier below) |

For example, an employee can prefer Codex, then Claude Code, then a Mux endpoint. Reverse the entries to prefer Mux. Model and endpoint fields select already-configured captains; routing does not modify their launch configuration. Configure the Mux captain's model and `RuntimeOptionsJson.endpoint` separately.

```json
{
  "captainPriorities": [
    { "runtime": "ApiEndpoint", "endpoint": "mep_your_grok_endpoint" },
    { "runtime": "Codex", "minimumTier": "Premium" },
    { "runtime": "ClaudeCode", "minimumTier": "Premium" },
    { "runtime": "Mux", "endpoint": "local", "model": "gpt-oss:120b" }
  ],
  "priorityAvailability": "FallThrough",
  "priorityExhaustion": "Wait"
}
```

## Select a specific API endpoint

Create an Inference model endpoint under Configuration > Endpoints, then configure an API Endpoint captain with that endpoint (`ModelEndpointId`). In employee create/edit, the priority target picker lists each visible inference endpoint by name, provider, and model alongside the CLI harnesses. Select the endpoint directly. Embedding endpoints are excluded. Dashboard, mobile (including the create/edit form's Captain priorities action), and TUI editors preserve its ID when saving, reordering, or duplicating priorities.

REST, MCP, and the TypeScript and .NET clients use the same contract:

```json
{ "runtime": "ApiEndpoint", "endpoint": "mep_your_grok_endpoint" }
```

This matches only captains bound to that endpoint, even if another endpoint uses the same provider and model. Renaming an endpoint does not change its identity. A deleted or unavailable endpoint remains an explicit criterion and follows the availability/exhaustion policy; it is never silently replaced by another API endpoint. Legacy `{ "runtime": "ApiEndpoint" }` entries still match any API captain. `Model` remains an optional constraint on the captain's explicit model override; it does not resolve the endpoint's default model. Routing selects configured captains and does not create a captain or change its launch configuration.

The .NET SDK uses the shared `EmployeeCaptainPriority` model:

```csharp
employee.CaptainPriorities.Add(new EmployeeCaptainPriority
{
    Runtime = AgentRuntimeEnum.ApiEndpoint,
    Endpoint = inferenceEndpoint.Id
});
await client.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { CaptainPriorities = employee.CaptainPriorities });
```

## API endpoint captains in pipelines

An employee priority selects a configured captain bound to a particular inference endpoint. The endpoint's `inferenceOptions` apply to every run of that captain, including pipeline stages and Harbor launches. The captain's explicit model override takes precedence over the endpoint's model; it does not override tool restrictions.

Pipeline missions prefer an eligible Harbor and run the API agent loop there, inside the mission's dock. Built-in file and process tools execute on that host against that worktree. Scoped MCP tools call their MCP server, normally the Admiral's Armada MCP server, with the mission's run token. Tool calls are executed by Armada, rather than by the inference provider. Interactive API captain sessions default to the Admiral unless the endpoint requires a Harbor.

Configure the endpoint in dashboard, mobile, or TUI create/edit, or use the REST/MCP/.NET SDK `inferenceOptions` object:

| Field | Default | Meaning |
| --- | --- | --- |
| `toolsEnabled` | `true` | Enable function tools. False sends plain chat without tool definitions or MCP discovery. |
| `readOnlyTools` | `false` | Only built-in tools classified read-only. Excludes shell, file changes, and all MCP tools because their effects are unclassified. |
| `mcpToolsEnabled` | `true` | Permit discovery and calls against the launch's scoped MCP server. Does not disable built-in tools. |
| `allowedTools` | `null` | Exact, case-sensitive names of otherwise permitted tools. `null` permits all eligible tools; `[]` permits none. Maximum 256 distinct names of at most 256 characters. |
| `maxIterations` | `100` | Maximum model turns per run, from 1 to 1000. Exhaustion exits with failure, so a pipeline cannot treat unfinished work as successful. |
| `maxTokens` | `null` | Optional output token limit per model turn, 1–10000000; provider/model limits still apply. |
| `temperature` | `null` | Optional temperature, 0–2; provider/model support still applies. Zero is preserved. |
| `topP` | `null` | Optional nucleus sampling setting, 0–1. |
| `requireHarbor` | `false` | Require an eligible Harbor owned by the launching user. Never fall back to execution on the Admiral. |
| `contextLength` | `null` | Optional context window, 512–2097152 tokens, sent as `num_ctx` on Ollama and Ollama Cloud. From 80% of the window, the oldest large tool outputs (all but the six most recent) are replaced with a one-line note saying what was removed, and assistant turns older than those six outputs keep only the path and a size note of the files they wrote (`write_file`, `edit_file`, `multi_edit`) and lose their reasoning, so long missions keep going; the system prompt and mission brief are never removed. The local estimate counts about 3.2 characters per token. A run stops with `context_limit_exceeded` only when its prompt reaches 95% and nothing is left to compact. Null uses the model default; Armada then reads the window the server runs (see [Context discovery](#context-discovery)) and compacts against it, and with no window found nothing is compacted. |
| `maxConcurrentMissions` | `null` | Optional cap, 1–64, on missions running at once against one server and model, across every captain and endpoint record that uses them. URLs are normalized (`localhost`, `127.0.0.1` and `::1`, a trailing slash, and `/v1` are the same server), two models on one server count separately, and a loopback URL gets its own budget on each Harbor and on the Admiral. Null is unlimited. |
| `streamingMode` | `Automatic` | `Automatic`, `On`, or `Off`. Streaming makes the endpoint's request timeout limit only the silence between chunks, so a long generation is not cut by an idle-based proxy or by the timeout itself, and each chunk is progress the stall detector sees. Tools run only after the provider signals a complete response; a stream that stops early is retried. `Automatic` streams on OpenAI-compatible, Ollama, and Ollama Cloud endpoints, in process and on a Harbor that advertises `api-inference-streaming-v1`; on an older Harbor it does not stream. `On` and `Off` always apply. |
| `streaming` | `false` | Compatibility form of `streamingMode` for clients before 1.5.0: reads true when the mode is `On`; writing true turns an `Automatic` mode `On`, and writing false changes nothing. A stored 1.4.0 `false` therefore reads as `Automatic`. |
| `firstResponseTimeoutMs` | `null` | Optional deadline, 1000–1800000 ms, for the model to start responding (cold model load, long prompt evaluation). With streaming it applies to each call's first chunk; without streaming it extends each call's timeout. Null uses the request timeout. |
| `toolOutputWindowPercent` | `null` | Optional share, 1–50 percent, of a known context window that one `read_file` or `run_process` result may fill (at about 3.2 characters per token). A longer read is paged with an offset to continue from, and longer process output is cut in the middle. The read maximum never drops below the default page of 200 lines and 24,000 characters, which does not change; process output keeps at least 8 KB per stream; both stop at 1 MB. Null uses 12 percent. With no known window (no `contextLength`) the fixed 1 MB read and 100 KB process caps apply, as does a Harbor older than 1.5.0. read_file refuses only files over 16 MB. |
| `repeatedToolCallLimit` | `null` | Optional number, 2 to 20, of identical consecutive tool calls (same tool, same arguments) after which each further repeat gets a corrective note in its result. Twice as many ends the run as `degenerate_output`, a task failure that tier-up can route to another captain. Null uses 3. A Harbor older than 1.5.0 runs without the guard. |

Null generation values use provider defaults. These controls are for inference execution; embedding operations and health probes do not use the captain's generation limits. Existing endpoints retain their prior defaults after migration. Omitting `inferenceOptions` on update preserves the entire stored object. Supplying the object replaces it, with omitted members taking defaults. REST explicit null resets defaults; MCP callers reset by sending an object with the desired defaults. Blank allowlist text in the editors means all otherwise eligible tools; use Enable tool calls to turn all tools off.

Armada filters definitions before sending them and rejects policy-excluded tool names if the model nevertheless returns them. The active run snapshots the endpoint settings; edits apply to subsequent runs. Endpoint policy is an additional restriction on top of existing shell permissions: it cannot grant a command refused by the captain/vessel policy. A Harbor now explicitly applies that resolved shell policy. Approve in Armada for a remote API captain currently falls back to Refuse because that runtime does not advertise a remote permission-prompt bridge; Bypass is still an explicit captain/vessel permission choice. File tools are controlled by endpoint policy and do not trigger individual CLI approval prompts.

An API captain gets the Admiral's budgeted tool list and finds the rest with `find_tools` (2.0.0, [MCP_API.md](MCP_API.md)). Only against an older Admiral that has no `find_tools` does the runtime load the catalog on demand itself: when more than 32 eligible remote tools are available and `allowedTools` is null, initial requests include built-ins plus `armada_discover_mcp_tools`. Search by exact tool name or task keywords to load up to four schemas per query; `query: "*"` and `offset` browse subsequent pages. Discovery only loads schemas and never executes a remote action. Loaded schemas remain available for that run. All otherwise permitted tools still route through the same caller-scoped MCP client, including direct calls to known names; this does not broaden permissions. Small catalogs, explicit allowlists and a real remote tool colliding with the discovery name retain eager exposure. Update the Harbor to apply this runtime optimization to Harbor-owned jobs. Accumulated conversation and tool-result size remain separate limits.

Harbors must advertise `api-inference-policy-v1` to run endpoints with nondefault policy or generation settings. Update the Harbor alongside the Admiral. Older Harbors are excluded for these endpoints rather than silently ignoring restrictions. In the same way, an endpoint with `contextLength` runs only on Harbors that advertise `api-inference-context-v1`, and one with `streamingMode` `On` or `firstResponseTimeoutMs` only on Harbors that advertise `api-inference-streaming-v1` (`Automatic` requires nothing and falls back to blocking calls).

A stalled call fails with `llm_timeout` and a reason naming the phase: the model never started responding (first-response deadline) or stopped sending mid-response (idle deadline). Both are transient, so the call is retried in the loop and the mission is resumed rather than failed. Streaming helps only when the deadline in front of the model is idle-based or time-to-first-byte, and the server sends bytes while it works; a proxy that limits total request time still needs a longer limit.

Measured behind a Conductor proxy whose endpoint `TimeoutMs` is 60 s (Conductor bounds the time until response headers, then streams the body without a limit): a blocking 5,200-token generation failed with 502 at 60 s, and the same generation streamed finished at 91 s. Ollama sends nothing while it loads a model, so a cold load longer than the proxy limit (an 81 GB model) fails even when streamed, and Ollama abandons the load when the proxy disconnects, so retrying cannot succeed. Armada reports such a long-wait 502 or 504 as a proxy deadline with what to change. Raise the proxy's limit (in Conductor, the virtual model runner's `TimeoutMs`; the smaller of it and the endpoint's applies) to cover cold loads, typically 300,000 ms to match Ollama's own `OLLAMA_LOAD_TIMEOUT` of 5 minutes, or keep large models loaded. A model that cannot load within Ollama's limit fails with Ollama's `timed out waiting for llama-server to start` whatever the proxy allows. Without `requireHarbor`, ordinary local fallback remains available when the dock can run locally; a dock belonging to a disconnected Harbor stays pending.

Example REST create body (also usable with `create_model_endpoint`):

```json
{
  "name": "read-only-grok-reviewer",
  "kind": "Inference",
  "provider": "XAI",
  "baseUrl": "https://api.x.ai",
  "model": "your-enabled-model",
  "apiKey": "your-provider-key",
  "inferenceOptions": {
    "toolsEnabled": true,
    "readOnlyTools": true,
    "mcpToolsEnabled": false,
    "allowedTools": ["read_file", "grep", "glob", "list_directory"],
    "maxIterations": 25,
    "maxTokens": 4096,
    "temperature": 0,
    "requireHarbor": true
  }
}
```

The .NET SDK uses the same contract: set `endpoint.InferenceOptions = new InferenceOptions { ReadOnlyTools = true, RequireHarbor = true, MaxIterations = 25 };` before `ModelEndpoints.CreateAsync` or `ModelEndpoints.UpdateAsync`. Dashboard/mobile share the typed `InferenceOptions` model.

### Remaining configuration queue

The following controls remain future work and are not implied by enabling function tools:

- Remote API captain approval prompts over the scoped MCP transport, with cancel/timeout and reconnect handling. Current behavior safely refuses shell calls when approval cannot be requested.
- Per-tool approval and argument/path/command policies, tool execution deadlines, and an MCP read-only classification contract. The present allowlist controls names, not argument-level permissions or a filesystem sandbox.
- Per-endpoint retry/backoff and rate and cost budgets. The request timeout is `timeoutMs`, and `maxIterations` and `maxConcurrentMissions` limit turns and missions.
- Structured output/JSON schemas, native hosted tools, parallel calls and tool-choice settings per endpoint. (A captain's reasoning effort is already forwarded to PolyPrompt.) These require capability negotiation and PolyPrompt support per provider/model rather than assuming all endpoints support them.

### Context discovery

When an endpoint sets no `contextLength`, Armada reads the window the model server actually runs and uses it the way a
configured one is used: compaction from 80% and `context_limit_exceeded` at 95%. The sources are Ollama's `/api/ps`
(the served window of a loaded model), then the Modelfile's `num_ctx` from `/api/show`, and `max_model_len` from an
OpenAI-compatible `/v1/models` (vLLM). The model's trained maximum is never used, because Ollama does not serve it unless
asked. Other providers report nothing and run as before. The window is read when the endpoint is validated and before
an API captain's first turn (reused for 10 minutes; a server that reports nothing is not asked again for 10 minutes), and
stored on the endpoint as `discoveredContextLength` with its source. A configured `contextLength` always wins.

Discovery runs on the host that serves the run. An endpoint with `requireHarbor` is not discovered by validation; the
Harbor reads the window on its own host before the first turn and reports it on exit, and the Admiral stores it only from a
Harbor that advertises `api-context-discovery-v1`. An older Harbor runs without a window, as in 1.4.0. The window is part
of the model profile's identity, so a captain whose window becomes known moves to a profile for that window; the profile
records whether the window was configured, discovered, or measured.

## Busy classes and exhausted hierarchies

`priorityAvailability` defaults to `FallThrough`: Armada selects an eligible captain with a free slot from the first entry with an available match, trying lower entries when earlier ones are busy, missing, quarantined, or otherwise ineligible. `WaitForFirstPriority` considers only the first entry and waits for it, including when no configured captain matches. It never falls through and ignores the exhaustion setting.

With `FallThrough`, `priorityExhaustion: Wait` keeps unmatched work Pending until a later scheduling tick. `UseEligibleCaptain` explicitly permits normal employee/tier routing after every entry is exhausted. Empty priorities preserve legacy behavior regardless of these policies.

**Effective tier.** A captain's explicit `tier` is used as declared. Without one, the tier is its model profile's administrator-set tier (see [Tier from data](#tier-from-data)), and without that it comes from the model name: 8B parameters or fewer (`:7b`, `-3b`) and families such as Haiku, mini, nano, flash and gpt-oss are Economy; Opus, GPT-5 and later (including `gpt-6.1`), `o3` and `o4` as model names, and Gemini models with `-pro` are Premium; everything else, including an unknown model, is Standard. A Claude Code, Codex or Gemini captain with no model runs its vendor's default flagship model, so it meets any tier floor (`minimumTier`, a mission tier) but still ranks as Standard when dispatch prefers the cheapest captain that qualifies. No configuration is needed; set `tier` only to override the inference.

All hierarchy candidates must satisfy mission ownership/tenant boundaries, AllowedDuties, the mission's tier floor, and availability. Within a matched class, the fewest active missions break ties, and then stable captain ID order. Hierarchy choices are reevaluated on every assignment attempt and are not saved as RequestedCaptainId.

### Matches now (1.6.0)

`POST /api/v1/captain-selection/employee-priorities/preview` (MCP `preview_employee_priorities`, SDK
`client.CaptainSelection.PreviewEmployeePrioritiesAsync`) answers, for each row of an employee's saved priorities or of an
unsaved list being edited, how many captains the row matches (`MatchCount`), how many of those pass the router's own
eligibility rules now (`EligibleCount`: active, not quarantined, login signed in and active, envelope, tier and employee
fences and the availability policy) and how many could start work now (`FreeCount`: a free slot within the runtime,
endpoint and login capacity limits). A row after the first under `WaitForFirstPriority` reports `Considered` false and
no eligible captains, and `SelectedIndex` names the row dispatch would draw from. Editors show these counts instead of
counting configured captains in the client. See [REST_API.md](REST_API.md#post-apiv1captain-selectionemployee-prioritiespreview).

## Captain slots

Each captain has `MaxConcurrency` slots, one per running mission: 4 by default for ApiEndpoint and Mux captains and 1 for every other runtime (see [CAPTAINS.md](CAPTAINS.md#captain-capacity)). Routing considers only captains with a free slot that are active, `Idle` or `Working`, and not in an exclusive Analyzing session; a `Stopping`, `Stalled` or `Quarantined` captain takes no new missions while its running missions continue. Inside each routing bucket (requested captain, employee default, hierarchy entry, tier), the captain with the fewest active missions, then (outside a hierarchy) the least recently updated, then captain ID. Equivalent work therefore spreads across captains instead of filling one captain's slots first. When every eligible captain is full, the mission waits with `CaptainConcurrencyLimit`; see [SCHEDULING.md](SCHEDULING.md#capacity).

## Missions without an employee

A mission dispatched without an employee (a plain dispatch with no pipeline, `create_mission`, a fleet action without an employee) is routed as the **Software Engineer** (called Worker before 2.0): that employee's captain priorities, the `AllowedDuties` fences for `Build`, and the voyage's Software Engineer or wildcard captain assignment apply to it. Its stored Employee stays empty.

## When a captain cannot start

If launching the chosen captain fails (for example its CLI is not installed on the host the mission was placed on), the mission returns to Pending and assignment backs off: 30 s, 1 m, 2 m, 4 m, then every 5 minutes. The mission's assignment blocker shows `LaunchFailing` with the reason and the next attempt time. After six failures caused by a missing CLI the mission fails (Infra) with a reason saying to connect the Harbor and turn on Require Harbor for launch. A captain marked Stalled by a provider condition (usage limit, authentication, model unavailable) is returned to Idle after 15 minutes and tried again.

The backoff is recorded against the captain as well as the mission: the retry goes to a different eligible captain when there is one. A launch that fails because of the captain's own configuration (for example an API captain with no usable endpoint) quarantines the captain, so it is not picked first for every waiting mission. A failed captain moves straight to Stalled or Quarantined; it is never briefly Idle in between.

When every connected Harbor that can run the captain's runtime is at capacity, the mission waits for a slot. It does not start on the Admiral instead, where the runtime may not be installed.

## When a model endpoint hiccups

A captain that exits because its model endpoint failed transiently (HTTP 500, 502, 503, or 504, a dropped connection, a timeout, a plain HTTP 429 rate limit, a model server whose runner crashed or is still loading) or because a mux run reached its iteration or token budget is relaunched in the same dock, with its edits so far intact and a note in its instructions to inspect `git status` and `git diff` and continue, up to `maxRecoveryAttempts` times. The voyage keeps running; only when the attempts are used up does the mission fail. Iteration and budget stops do not count toward the captain's crash-loop quarantine. An exit with no provider error Armada recognizes (`Unclassified`) is resumed once, then handed to the voyage's planner.

A 429 quarantines the captain only when the provider says the quota is gone: an `insufficient_quota` or usage-limit error, a stated reset time, or a `Retry-After` longer than 10 minutes. Otherwise it is backpressure: API captains wait out a `Retry-After` of up to 30 seconds inside the run, and a longer one ends the run and the resume waits for it. HTTP 402 is always a usage limit.

Each resume waits first, starting at `transientResumeDelaySeconds` (5) and doubling with jitter up to 60 seconds, so a struggling model server is not hit with an immediate retry. API captains also retry a failed inference call inside the run before giving up. When three runs in a row against one base URL fail at the endpoint level (transient errors or model unavailable), across all captains that use it, Armada stops giving missions to those captains for two minutes; the next clean run closes the breaker. The breaker, a mission's launch backoff, and the start of a transient outage are kept in the database, so restarting the Admiral does not reset them. `AgentSettings.MaxConcurrent` and the endpoint's `maxConcurrentMissions` limit how many missions run at once.

## Checks and tier-up between stages

A captain of any runtime that finishes a work stage (any duty except Specify, Plan, Judge and Record) is checked before the stage moves on: the vessel's workflow-profile `BuildCommand` and unit-test command run in the dock (on its Harbor), within `stageCheckTimeoutMinutes` (default 15). The unit-test command is `UnitTestCommand` (full) unless `[ARMADA:UNIT-TESTS] abbreviated` appears in the mission description or, failing that, in the stage employee's rendered prompt, in which case `AbbreviatedUnitTestCommand` runs (falling back to the full command when unset). `[ARMADA:UNIT-TESTS] full` forces the full suite; the mission description wins over the employee prompt. The chosen scope is recorded as `unitTestScope` on the `StageCheckResult`. Set `verifyAllStageRuntimes` to false to check only Mux and API-endpoint stages. A failure resumes the captain with the command output. A failed, timed-out, or unavailable check does not count as a pass. A check that fails on the stage's base commit as well is reported as a pre-existing failure, not blamed on the captain. Every check is recorded on its mission as a `mission.stage_check` event (list it with `enumerate` on events, filtered by mission) whose payload is the `StageCheckResult`: `status` is `Passed`, `Failed`, `Skipped`, or `CouldNotRun`, and `reason` says why (`RuntimeNotChecked`, `ReviewEmployee`, `VerifierReportedBlocker`, `NoDock`, `NoWorkflowProfile`, `NoCommands`, `NoNewCommit`, `HarborDisconnected`, `TimedOut`, `Error`), with the commands, the failed command and exit code, and any pre-existing failures. Only `Passed` means the stage was verified. Files the check itself produces are reverted, so build output is never committed to the branch. When a stage still cannot finish after its bounded resumes, its work is committed on the branch and one recovery attempt goes to a different eligible captain: the voyage's planner (its Plan stage, else its Specify stage), an idle alternative from the Build employee's priorities, the voyage's Judge (including its configured captain before the first review runs), or another eligible Build captain. Tenant/user visibility, employee restrictions, quarantine, and minimum tier apply. This also works for Build -> Judge pipelines with no Plan stage. Recovery waits for its selected captain instead of silently falling back to the failed one. If there is no alternative, or recovery fails, the mission fails.

### Ladder

An employee's `Ladder` lists captain classes, lowest rung first, with the same matcher fields as
`CaptainPriorities`. When a work stage's captain cannot finish (its resumes are spent, or the model profile's
`TierUpAfterResumes` is reached; an `Unclassified` exit past its resume; two unparsable tool calls in a row; two iteration-limit stops in a row; repeated
no-op completions; Judge rejections past the rework budget; optionally an open endpoint breaker with
`TierUpOnOpenEndpointBreaker`), the mission returns to Pending on the same branch, pinned to the first eligible
captain on a rung above the failed captain's rung (rung 1 when the failed captain matches none). Idle captains are
preferred within a rung; past the top rung there is no tier-up. With an empty ladder, the hop must reach a captain
with a strictly higher effective tier (the voyage planner, the Build employee's priorities, the reviewer, then any eligible Build captain, in
that order). Every hop counts toward `MaxTierUps`; strict captain assignments, and Specify, Plan, Judge
and Record stages, never tier up. Standalone missions tier up too. The rungs are
stored in order in `employee_ladder_rungs`; the dashboard, mobile and terminal employee editors edit it
with the same rung controls as the priorities.

The tiered-up captain also gets the previous attempt's memory in the mission's tier-up note: the failure
kind (mission kind, runtime classification and exit code), the black box rule hint for that failure (the strongest
specific rule the catalog matches; the catch-all rule is left out), the files changed on the branch since the dock
started (up to 25 named), and the last 2000 characters of the previous output, redacted with the black box redactor.
Parts that are not known are left out. The previous output is then cleared from the mission so it is not read as the
tiered-up attempt's output.

Autonomous rescues reuse the same selector and memory: from the second rescue of an incident on, the rescue is
pinned to the tier-up choice with the captain of the failed rescue excluded, and every rescue brief carries the last
failed attempt's failure kind, rule hint and output tail. A rescue keeps the original mission's `CaptainTarget`
(strict included) and its voyage: a strict target waits for a matching captain, and a tier-up outside a strict
target is not taken. A rescue shares its voyage's slot; when that voyage has already settled (for example halted by
the failure being rescued) it is not re-opened, the rescue still runs inside it, and it holds no voyage slot there.
See [Delivery operations](DELIVERY_OPERATIONS.md).

### How recovery is chosen

`UnlandedWorkRecovery` decides what happens to a stage that was interrupted, made no change, ran over its time or did not
land, with a separate allowance for each cause ([RECOVERY.md](RECOVERY.md)). For the other failures `RecoveryPolicyEngine`
decides from where the failure happened, its kind, the attempts already spent and the captain's recovery policy (its model profile over the global settings). It returns the
actions to try in order; the caller carries out the first one it can and falls through to the next when it cannot (for
example, no stronger captain is free). The decisions:

| Where | Order of actions |
|---|---|
| Dock provisioning failure | Back to Pending with the launch backoff (30s, 60s, 2m, 4m, then every 5 minutes) and a `LaunchFailing` blocker naming the cause; fail once the same cause repeats `MaxIdenticalProvisionFailures` times (default 8, 0 retries forever) |
| Agent exit, interrupted (a small negative exit code such as -1; a Windows crash status such as 0xC0000005 is a crash) | By cause: redispatch while the allowance of that cause lasts, then tier up a work stage or fail ([RECOVERY.md](RECOVERY.md)) |
| Agent exit, transient or task failure | Tier up first if the endpoint breaker is open (opt-in), two tool calls in a row were unparsable, or the captain stopped at its iteration limit twice in a row; resume in place within `MaxResumes` (a task failure stops resuming at `TierUpAfterResumes`; a transient outage also resumes within its grace); tier up; fail |
| Agent exit, Unclassified | Resume within `UnclassifiedResumes`, tier up, fail |
| Agent exit, usage limit, auth failure or crash | Fail (the captain may be quarantined) |
| Process lost (health monitor) | Redispatch an interruption within the budget, else fail |
| No-op or unfinished completion | Redispatch within `MaxNoOpRedispatchAttempts`, tier up, fail |
| Broken output contract | One format-only turn that restates the stage's own output (accepted only when it adds nothing), then rerun within `OutputRepairAttempts` (never on review-gated stages), else fail |
| Judge rejection | Rework within `JudgeReworkRounds`; past it, or on unchanged work, tier up one hop per round up to `MaxTierUps`; then stop |
| Recovery incident | Wait for a rescue in flight; rescue within `MaxMissionRecoveryAttempts`; then notify `RecoveryExhausted` and leave it for a human |

The Admiral logs each runtime-exit decision at debug level, for example `recovery for mission msn_x after TaskFailure:
Resume, then TierUp, then Fail`.

## Admission order and typed blockers

Every Pending mission goes through the same gates in the same order on each dispatch pass, and the first gate that
says no becomes the mission's one `MissionAssignmentBlocker`. The dispatch log, the assignment blocker in the
dashboard, TUI, mobile app and API, and the stuck-admission monitor all read that one result, so they cannot tell
different stories about why a mission is waiting.

1. **The vessel.** A missing vessel (`VesselMissing`) or one whose local repository and working directory are the same
   folder (`VesselMisconfigured`) stops the mission outright.
2. **Launch backoff.** A mission whose last launch failed waits out its backoff (`LaunchFailing`, with the reason and
   the next attempt time).
3. **Readiness.** The stage it depends on must be finished and its handoff prepared (`DependencyNotFinished`,
   `DependencyHandoffPending`), its parent mission must be finished (`ParentNotFinished`), and a mission the plan
   sequenced after the voyage's other implementation missions waits for them (`WaitingForVoyageWorkers`).
4. **Vessel safety.** Broad-scope missions and branch locks on the vessel (`VesselBroadScopeMissionActive`,
   `BroadScopeWaitingForVessel`, `BranchInUse`, `BranchHeld`), then the vessel and voyage limits (`VesselVoyageLimit`,
   `VoyageMissionLimit`).
5. **Global capacity.** `GlobalMissionLimit` when the server's mission limit is full.
6. **Usage selection**, when it is on, with its own reason codes under `NoEligibleCaptain`.
7. **The captain gate.** Routing as this page describes (priorities, tier, the context fit filter, the Judge strength
   rule, ranking), then captain, runtime and endpoint capacity and dock placement: `NoCaptains`, `NoEligibleCaptain`
   (with a `selectionReasonCode` such as `context_too_small` or `judge_strength`), `NoIdleCaptain`,
   `CaptainConcurrencyLimit`, `LoginConcurrencyLimit` (1.6.0: every captain that may take the mission is bound to a
   runtime login already running its `MaxConcurrentMissions`), `HarborLacksRuntimeLogins` (1.6.0: the captains' login
   is on a connected Harbor without the `runtime-logins` capability), `LoginInactive` (1.6.0: the captains' login is
   inactive or drained), `RuntimeMissionLimit`, `EndpointMissionLimit`, `EndpointUnavailable`, `PlacementWaiting`.

   A mission that an employee asked for may wait with `NoCaptainInAllowedSet` (2.0.0, below).

Other holds are a freeze, a suspended or full tenant, a plan's slice limits, a finding about the plan, an employee's
parallel limit, a login that is signed out, an allowance that is used up, and a remote agent that is away.
[SCHEDULING.md](SCHEDULING.md#why-a-mission-is-waiting) lists every code.

   A turn of an executive (2.0.0) uses the executive's own routing, tries its captains in order, and waits with the reason
   of the first one, or with `Frozen`, `LoginSignedOut` or `AllowanceExhausted`. A conversation that names a captain uses
   only that one.

A mission of a voyage that is still `Building` is never admitted. A mission that nothing blocks shows
`AwaitingDispatch` until the next pass, or a launch policy such as a required Harbor connection, lets it start. Each blocker carries a summary that names what clears it, and for captain reasons a per-captain
detail line. [SCHEDULING.md](SCHEDULING.md#why-a-mission-is-waiting) explains each reason from the operator's side.

## Captains an employee may use (2.0.0)

The run of an employee that dispatches work names captains only inside its `ChooseCaptain` authority. At dispatch Armada
writes the captains that authority reaches on the voyage and on every mission (`AllowedCaptainSetId`). The set is a hard
filter on every choice made later: the first assignment, employee priorities, a fallback, a reroute, a tier-up, rework and
rescue. When no captain in it can take a mission, the mission waits with `NoCaptainInAllowedSet`. When one of them is only
busy, the mission waits with the usual reason.

- The set holds the captains that existed at dispatch. One added later is not in it.
- An authority for any captain limits nothing. An employee with no `ChooseCaptain` authority names no captain, and its work
  is routed like any other.
- A person who restarts a mission with `RequestedCaptainId` lifts the set for that mission.
- A hire and a retune by an employee keep to the same captains: routing that names a captain, login, runtime, model or tier
  outside its `ChooseCaptain` authority waits for an approver.

The selection shows `Executive` as the source of a target that the employee chose, and `NotInAllowedSet` for each captain
outside the set.

## Capability-aware routing (1.5.0)

Four rules use what Armada measures about each model.

### Served context is a hard filter

A captain whose served context cannot hold the mission's prompt is not eligible. The served context is the
endpoint's configured context, else the context its server reported (context discovery), else the model profile's
served context; an unknown context never excludes a captain. The prompt is estimated from the parts the
instructions file never trims: the mission description, the employee's output contract and a 2,048-token allowance for
the role, rules and progress signals, plus the handoff's share of the context for a stage that reads an earlier
stage. It must fit in 75 percent of the context; the rest is kept for tool output and the reply. The rule applies to
requested and pinned captains too. When every available captain fails it, the blocker is `NoEligibleCaptain` with
`selectionReasonCode` `context_too_small`, and each captain's status says how many tokens the prompt needs.

### Tier from data

A captain's effective tier is its explicit `tier`, else its model profile's tier (`tiering.tier`, set by an
administrator with `PUT /api/v1/model-profiles/{id}`), else the tier classified from the model name. With
`RoutingData.SuggestTiers` on (default off), the model alert pass also scores each profile from its recent stage
outcomes and, when the data disagrees with the tier routing uses, records a suggestion on the profile
(`tiering.suggestedTier`, `suggestedReason`, `suggestedSamples`, `suggestedUtc`) and raises a `TierSuggestion` model
alert in Needs You. Nothing changes until an administrator clicks Apply tier (`POST /api/v1/model-alerts/{id}/apply`
with `action` `ApplyTier`) or dismisses it (`Ignore`, 7 days by default; a suggestion of another tier shows again at
once). Only employees with at least `RoutingData.MinimumSamples` attempts count; a pooled score of 85 percent or more
suggests Premium, 65 percent or more Standard, otherwise Economy.

### Ranking within a tier

Ranking is off by default because it slows dispatch: every pass reads outcome statistics for the
candidates. In the 100-captain admission benchmark (`benchmarks/baselines/1.5.0/admission-100.json` against
`admission-100-rank-off.json`), admission latency was p50 1.90 s and p95 3.07 s with ranking on, against
1.47 s and 1.76 s with it off: about 29% slower at the median and 74% slower at p95.

With `RoutingData.RankByOutcomes` on (default off), captains of one routing bucket are ordered by their model's
recorded results for the mission's employee: completion without failed checks, Judge PASS verdicts on the work, no-op
rate, tool-call validity and repair rate, each attempt weighted by age with a `RoutingData.HalfLifeDays` half-life
(default 14). A model needs `RoutingData.MinimumSamples` attempts for the employee (default 20); captains without
enough data follow the ranked ones in the 1.4.0 order (load, then last update). Employee captain priorities, the Judge
strength rule and the Judge's preference for captains that did not author the reviewed work still come first. An
assignment from a ranked bucket records a `mission.routing_ranked` event listing each captain's score and samples.

### Speed

Armada observes how long each captain takes for each employee (1.7.0): the p50 and p95 of its most recent completed
stages of that employee (`StageDurationObservationWindow`, default 50; evaluation runs and attempts that did not
complete are left out). A captain needs 3 completed stages of an employee before its speed counts.

- **Tie-break.** Among captains of one routing bucket that are otherwise equal (same outcome score, same load), the one
  with the lower p50 for the employee goes first. Speed is compared only when every captain in the bucket has a speed,
  so a fleet without statistics routes exactly as in 1.6.0. Under an explicit usage strategy, speed breaks a tie after
  the login's headroom and load.
- **`Fastest`.** A target, voyage assignment, stage, employee or the server can set the strategy `Fastest`: inside each
  routing bucket the lowest p50 goes first, and captains without enough stages of the employee come after, in routing
  order. Usage gates still apply under Enforce.
- **Never overridden.** Speed only orders captains inside a bucket. A requested captain, a strict pin, a strict target,
  employee priorities, the Judge rules and tiers keep their precedence.
- **Explained.** When speed decided, the assignment records a `mission.routing_speed` event, for example
  "gate-claude chosen over gate-qwen: p50 1.2 min vs. 38 min for QA Engineer", and the selection comparison shows each
  candidate's stage p50 and the loss reason `SlowerStageDuration`.
- **Slow captains.** The captain list shows a *slow* chip, and the captain page the speed per employee, when a captain's
  p50 for an employee is more than 5 times the fleet median (the median of the ranked captains' p50, with at least two
  of them). `GET /api/v1/stage-speed`, `GET /api/v1/captains/{id}/stage-speed`, MCP `get_stage_speed` and
  `get_captain_stage_speed`.

### Judge strength rule

A pipeline's `judgeStrength` sets the rule for the voyages it creates (copied to the voyage at creation):

| Value | Effect |
|-------|--------|
| `Off` (or null) | Any eligible captain judges, as in 1.4.0. Pipelines and voyages stored before 1.5.0 read as Off. |
| `Wait` | A Judge whose effective tier is below the highest tier among the captains that ran the stages it reviews is not eligible. The mission waits with `selectionReasonCode` `judge_strength` until a strong enough captain is free. The default for pipelines created through REST, MCP or WebSocket. |
| `ProceedAndFlag` | A Judge that meets the rule is preferred; when none is available the best available Judge runs and the mission gets a `mission.judge_strength_exception` event. |

The rule covers every verifying duty (2.0.0), and it is stricter for the weakest tier: work whose authors are all Economy
needs a Standard verifier, so a weak model is never the last word on work from its own tier.

With the rule on, a Judge of another model family than every author is preferred over one of the same family. A
requested captain (dispatch payload or voyage override) is not held to the rule. `ExcludeReviewAuthorsFromJudge` now
compares model identity: every captain on an author's model (the model name without a provider prefix, whatever
runtime serves it) is excluded, not only the author's captain.

#### Do the reviewers catch defects

A tier says how strong a captain should be, not whether its reviews find anything. The reviewer battery measures that. It shows
each verifying employee changes with seeded defects mixed with clean ones, on each captain it uses, and counts:

| Rate | Is |
|------|----|
| Detection rate | Seeded defects reported over seeded defects present |
| False positive rate | Clean changes reported as defective over clean changes reviewed. A remark beside a `PASS` is not a report |

Both are in the employee's track record per duty, captain, model and revision, with their counts and 95 percent intervals: `GET
/api/v1/employees/{id}/track-record`, MCP `get_employee_track_record`, or `armada employee show`. A change for which no review came
back is counted apart (`Unreviewed`) and is in neither rate. The same record has the employee's precision on real work: findings
upheld over findings raised. The rows behind the rates are kept in `review_detections` when a battery run is deleted.

Start a measurement with `POST /api/v1/battery/reviewer-runs` or MCP `run_reviewer_battery`. It needs an admin and starts only when
you ask, because it uses real captains and their allowance. Send `Preview: true` first to see which runs it would start, with the
tokens each will roughly use (`EstimatedTokens`, from earlier measured reviews on the same captain and model; empty when there are
none). The default pack, `review`, has 16 changes, so one employee on one captain with the default three runs makes 48 reviews.

| Where | Track record | Start a measurement | Minimum per tier |
|-------|--------------|---------------------|------------------|
| Dashboard | Overview of the employee's page | Measure it there, or Measure the reviewers in Captains, Battery Runs | Server, Minimum for Reviewers |
| TUI | Employee's page, Track record panel | `M` there or in Battery Runs | Server, Minimum for Reviewers |
| CLI | `armada employee show <name>` | `armada battery reviewers [--employee] [--captain] [--runs] [--dry-run] [--yes]` | `armada battery minimum [--economy] [--standard] [--premium]`, a percent or `off` |
| Mobile, VS Code | The employee's page, read only | | |

Each shows first what would run and starts only after a yes. A rate whose 95 percent interval is wider than 20 points is shown as
that range, for example "80% to 100% (15 of 15, too few to be sure)", and not as one number.

**A minimum, if you want one.** `verification.minDetectionRate` names, for each tier of reviewed work, the detection rate a reviewer
must have. It ships unset for every tier, and an unset tier refuses nothing: the rates are measured and shown, and routing does
not read them. Only a person can set it.

```json
"verification": { "minDetectionRate": { "standard": 0.6, "premium": 0.8 } }
```

With a minimum set for the tier, a captain on which the reviewing employee measured lower does not meet the Judge strength rule:

- Under `Wait` it is not eligible. The mission waits with `judge_strength`, and the blocker says how many defects it found.
- Under `ProceedAndFlag` it is used only when nothing better is free, with a `mission.judge_strength_exception` event.
- Under `Off` nothing changes, because the rule does not run.

The rate compared is the measured one over all revisions of the employee, on that captain and its present model. A captain that
was never measured, or that changed its model since, is not refused. The interval is shown and not compared, so give a captain
enough runs before you set a minimum: with 15 defects found 12 times, 0.8 measured could be anything from 0.55 to 0.93. A requested
captain is not held to the minimum, as it is not held to the rest of the rule.

## Targets chosen by a plan (2.0.0)

A slice of a plan may name its employee, a captain target and the lowest tier. The choice becomes the mission's own target,
so it wins as a mission target does in [Captain targets and precedence](#captain-targets-and-precedence-160). Before the
plan is dispatched, the fit check compares each slice's estimate with what its employee does reliably on those captains.
See [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md).

### A verifier is not the builder (2.0.0)

`VerifierIndependence` refuses a composed pipeline whose verifying employee also does the work before it, by name or by the
employee its duty resolves to. Whatever the judge strength rule says, a verifier on another login and another model than
every author is preferred when one is free. One that shares them still runs when nothing else can.

### Cheapest first (2.0.0)

A plan slice that names no captain, target or tier is given the lowest tier (Economy, then Standard, then Premium) whose
envelope fits its estimate, for the employee `StageEmployeeResolver` chose. The ladder moves it up on failure as before. A
slice with no estimate, or an employee with no envelope, is routed as in 1.x.

## Explicit overrides and legacy defaults

An explicit mission RequestedCaptainId takes precedence, followed by the voyage's exact per-employee captain assignment, then its wildcard (`*`) assignment. Those choices retain legacy behavior: an available requested captain bypasses AllowedDuties and tier checks; a busy or deleted one falls back through ordinary employee/tier routing. Ownership and quarantine checks still apply. These explicit overrides bypass the hierarchy.

A nonempty hierarchy supersedes Employee.DefaultCaptainId. Without a hierarchy, the default captain remains a preference: it is tried first and can fall back by tier. Dispatch pickers leave the captain on automatic routing when priorities are configured, even if a legacy default remains stored. An operator can still select an explicit override.

Pipelines and the Build missions a Plan stage generates resolve their employees through the same assignment path. Repeated stages using the same employee use the same hierarchy. Configure different employees when their routing should differ.

## Captain targets and precedence (1.6.0)

A captain target asks for one of three things: a specific captain (`Kind` `Captain`, `CaptainId`), any captain bound
to a runtime login (`Login`, `LoginId`), or any captain of a runtime, optionally one model (`Runtime`, `Runtime`,
`Model`). It may also name a selection strategy (`Strategy`, null for the server setting; `MostRemainingAllowance`
is "lowest usage") and whether to wait for a match (`Strict`). A target can be set in four places:

| Where | Field | Stored as |
|-------|-------|-----------|
| Mission dispatch | `CaptainTarget` on the mission or `MissionRequest` | typed `captain_target_*` columns on `missions` (migration 146) |
| Voyage assignment for an employee | `LoginId`, `Runtime`, `Model`, `Strategy` on `CaptainAssignmentOverride` | `voyage_captain_assignments` rows (migration 149) |
| Pipeline stage | `CaptainTarget` on `PipelineStage` | `pipeline_stage_captain_targets` rows (migration 148), copied onto each stage mission when the voyage is created |
| Employee | `CaptainId` and `LoginId` matchers on `CaptainPriorities` and `Ladder` entries (AND with runtime, model, endpoint and tier); `SelectionStrategy` | columns on `employee_captain_priorities`, `employee_ladder_rungs` and `employees` |

One resolver, `CaptainTargetResolver`, turns a target into its candidate set and decides which layer routes a
mission. The precedence, highest first:

1. The mission's own target, or its requested captain (dispatch payload, tier-up or rescue).
2. The voyage assignment for the mission's employee (exact employee, then `*`).
3. The pipeline stage's target.
4. The employee's captain priorities.
5. The employee's default captain.
6. Every other eligible captain, by tier when the mission asks for one.

The strategy follows the same order: the first of the mission target, the voyage assignment and the stage target
that names one wins, then the employee's `SelectionStrategy`, then the server's `UsageSelection.Strategy`.

`RequestedCaptainId` and `Tier` keep working: a requested captain is a `Captain` target with tier fallback. When a
dispatch sends both a target and a different `RequestedCaptainId`, the target wins and `POST /api/v1/missions`
answers with an `X-Armada-Captain-Target` header that says so.

A `Login` or `Runtime` target builds a `RequestedTarget` routing bucket ahead of the employee buckets, so usage
ranking compares every matching captain together. A matching captain bypasses the employee and tier fences, as a
requested captain does. A non-strict target falls back to the employee and general buckets when none of its captains
is free; a `Strict` target waits, and every other captain is ineligible with `LoginMismatch` (login targets) or
`TargetMismatch`. Judge rules still apply on top of a target: review authors are excluded when
`ExcludeReviewAuthorsFromJudge` is on (otherwise they rank last within the target), and the Judge strength rule ranks
captains that meet it first. When the only matching captain is the author, a strict target waits and a non-strict one
falls back, and the candidate records the reason. Tier-up pins its chosen captain on top of any target and records
both the tiered-up-from captain and its login (`TieredUpFromCaptainId`, `TieredUpFromLoginId`).

A captain bound to a login is ineligible while that login is signed out, expired, unreachable or missing
(`LoginSignedOut`), inactive or drained (`LoginInactive`), on a connected Harbor that cannot run logins
(`HarborLacksRuntimeLogins`), cooling down after a provider limit (`LoginCooldown`), or already running its maximum
number of concurrent missions (`LoginConcurrencyLimit`). The facts come from `IRuntimeLoginRoutingFacts`; with no
logins nothing changes. A login that signs out between scheduled checks is found by the first launch that fails on it:
an authentication failure or unclassified exit of a bound captain verifies its login at once, and when it is signed out
the mission returns to `Pending` and is routed again under the same target rules, without halting its voyage (see
[RUNTIME_LOGINS.md](RUNTIME_LOGINS.md#what-happens-when-a-login-signs-out-or-runs-out)). When no captain can take a mission and some are held only by their login, the mission's typed
blocker names the hold, checked in this order: `LoginConcurrencyLimit` (the login's other captains are held with it),
`HarborLacksRuntimeLogins` (advice: update the Harbor), `LoginInactive` (advice: reactivate the login; the blocker
lists the missions still running on it). `MaxConcurrentMissions` is enforced a second time in the claim transaction
that assigns the mission to the captain: a capped login's row is locked and its captains' running missions counted
again, and a claim that would exceed the limit is refused and held with `LoginConcurrencyLimit`.

A Harbor that cannot run logins is judged only while it is connected. A captain bound to a login (other than a host
default login) on a connected Harbor without the `runtime-logins` capability is held at admission with
`HarborLacksRuntimeLogins` and the action "update the Harbor", instead of failing at launch. If the Harbor's
capabilities are unknown (it is not connected), the captain stays eligible and placement decides; a launch that still
reaches such a Harbor fails on the Admiral with `RuntimeLoginUnavailable` and the same message, never silently as the
Harbor's default login (see [HARBOR_PROTOCOL.md](HARBOR_PROTOCOL.md#runtime-logins)).

### Strict or fallback

Over REST and MCP `Strict` defaults to false, so a target is a preference: if none of its captains can take the
mission on this pass, the mission routes the way it would have without the target. That is the right default for a
`Captain` target, which keeps the 1.5.0 meaning of a requested captain. For `Login` and `Runtime` targets the person
asking usually means it ("run this on the work account", "this review must be Codex"), so set `Strict` to true there.
The target pickers do that for you: on every surface Strict turns on when you pick a login, a runtime or lowest
usage, and off for a captain, and you can change it before you dispatch.

| Surface | Where the picker is | Strict |
|---|---|---|
| Dashboard | "Who runs it" on Dispatch and Voyage create; the stage target dialog on a pipeline | Follows the kind; the live preview says whether a strict mission would wait or fall back |
| Mobile | "Who runs it" on Dispatch, Voyage create and the conversation dispatch form | Same defaults (the mobile app uses the dashboard's target rules) |
| TUI | The target selector on Dispatch, Voyage create, the dispatch form of a conversation and the pipeline stage form | Follows the kind ("Strict: wait for a match instead of running elsewhere") |
| VS Code | The captain target fields of the dispatch commands | "Default (on for a login or runtime, off for a captain)", or on or off |
| Helm CLI | `--captain`, `--login` or `--runtime` with `--strategy` on `mission create`, `voyage create`, `go` and `pipeline stage-target` | `--strict` is the default for `--login` and `--runtime`; pass `--no-strict` for a preference |

Over REST and MCP nothing is filled in for you, so pass `strict` yourself. A strict mission
that cannot be served waits Pending with `NoEligibleCaptain`, and its candidates say why (`LoginMismatch`,
`TargetMismatch`, `LoginSignedOut`, `LoginInactive`, `HarborLacksRuntimeLogins`, `LoginCooldown`,
`LoginConcurrencyLimit`).

### Reroute when a stage runs over (1.7.0)

When a stage overruns its stage budget, or misses its first response twice on one captain, and its overrun action is
`RerouteThenTierUp` (the default), Armada moves it to another captain instead of waiting
([RECOVERY.md](RECOVERY.md#stage-time-budgets) has the budgets and how they resolve).

- **Who is eligible.** The stage is routed again under the same rules as before: its captain target, the employee's
  priorities and the general buckets, with tiers, usage and speed ordering as usual. The only difference is that the
  slow captain is excluded for this stage; its selection candidate reports `StageRerouted` with the reason ("this
  stage was rerouted away from it (no first response in 300 s, 2 times)"). Every captain it was rerouted away from stays
  excluded, so a second overrun moves it on again.
- **What moves with it.** The dock's work is committed and the stage requeued on its branch, so the next captain
  starts from the previous captain's commits, and its instructions say a previous attempt ran out of time. A reroute
  spends no recovery allowance and counts in `Mission.StageReroutes`.
- **Strict pins are not rerouted.** A requested captain with `StrictCaptain`, or a strict target, keeps its meaning:
  the stage is not moved to another captain. It moves up one tier only where the ladder allows it (never
  for a strict pin, review or planning employees), otherwise it is held for a person with an *Over budget* blocker. Use a
  preference (strict off) for a captain you would rather move away from when it is slow.
- **Nothing else eligible.** With no other captain eligible, the same tier-up-or-hold rule applies.
- **Person's choice.** The blocker's *Extend budget* and *Choose captain* actions restart the held stage on its branch
  (`POST /api/v1/missions/{id}/restart` with `StageBudgetMinutes` or `RequestedCaptainId`); both clear the stage's
  exclusions, and a chosen captain becomes a strict Captain target.

The events are `mission.stage_over_budget`, then `mission.stage_rerouted` (from and to captain) or
`mission.stage_tiered_up_for_time`, each with the resolved settings and where they came from.

### Lowest usage per login

An explicit strategy (from a mission, voyage, stage or employee) ranks by the freshest usage observation in any usage
selection mode except `Disabled`; the reserve and cooldown gates still apply only in `Enforce`. Under
`Observe` the ranked choice runs, and when nothing ranks as selectable the routed captain runs as before. With an
explicit `MostRemainingAllowance` or `MostUsedAllowance`:

- remaining allowance is measured per login by its binding window: the highest percent used across its five-hour,
  weekly and model windows, so a login at 10% of its five-hour window and 95% of its weekly window counts as nearly
  exhausted;
- captains that share a login share its load, so one busy account is not counted twice; ties break by that load,
  then routing order (which includes outcome scores), then last assignment, then captain id;
- logins with unknown usage rank after logins with known headroom (`UnknownUsageRankedLast`);
- with `UsageCapture.Enabled` off, a captain bound to a login is still ranked by its login refresh readings (the
  refresh runs whatever the switch says, see [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md#idle-renewal-and-usage)). A captain
  with no login has no readings then: it is `Unknown` with reason `UsageCaptureDisabled`, shown in the decision and the
  preview, so a tie among such captains is visibly a tie and not a usage ranking;
- API-key logins have no plan windows: they rank after subscription logins with known headroom
  (`ApiKeyRankedAfterSubscription`), and when a bucket holds only API-key logins they rank by token spend over the
  last `UsageSelection.ApiKeyWindowHours` hours, default 5 (`MoreApiKeySpend`).

A login's identity is its `LoginId`; a captain on its host default login is grouped by its existing usage account.
With no explicit strategy, the server-wide strategy ranks exactly as in 1.5.0.

`MostUsedAllowance` is the drain strategy, shown as Drain one login first: it spends one login before touching the next. Candidates in the
`Constrained` band rank ahead of `Comfortable` ones, and inside a band the login with the least remaining allowance
wins, measured by the same binding window. Logins with unknown usage come after both bands, and blocked ones last. Use it when one subscription resets
sooner than the others and its remaining headroom would otherwise go unused; use `MostRemainingAllowance` when the
goal is to keep every account away from its limit.

### Worked examples

Three Claude Code logins sit on one Mac: `personal@example.com` at 80% of its five-hour window,
`foundation@example.org` at 38%, and `work@example.net` at 12% of its five-hour window but 91% of its weekly one.
Each has one captain.

A dispatch with `{ "kind": "Runtime", "runtime": "ClaudeCode", "strategy": "MostRemainingAllowance", "strict": true }`
lands on the `foundation@example.org` captain. The work login's binding window is the weekly one at 91%, so it counts
as nearly exhausted despite its quiet five hours. The decision records target source `Mission`, strategy source
`Mission`, the selected login with its band and remaining percent, and `LessRemainingAllowance` on the other two
candidates. If the foundation captain is busy, the next pass picks the personal login; with all three busy the mission
waits, because the target is strict and only Claude Code captains match.

The same dispatch with `"strategy": "MostUsedAllowance"` drains instead: it picks the login closest to its limit that
is still selectable, which is `work@example.net` until its weekly window crosses the reserve.

A Judge stage with the stage target `{ "kind": "Runtime", "runtime": "Codex", "strategy": "MostRemainingAllowance" }`
runs on the Codex login with the most headroom, unless the voyage was created with an assignment for the Judge
employee, which wins over the stage. A target on the mission itself, such as `{ "kind": "Login", "loginId": "rlg_..." }`
sent with the dispatch, beats both. A stage mission keeps its copied target with source `Stage`, so the stage never
masquerades as a mission target.

An employee whose `CaptainPriorities` are `[{ "loginId": "rlg_personal" }, { "loginId": "rlg_foundation" },
{ "runtime": "ClaudeCode" }]` tries the personal login's captains first, then the foundation login's, then any Claude
Code captain. The decision's routing bucket (`EmployeePriority1`, `EmployeePriority2`, `EmployeePriority3`) shows which
matcher won.

### Explained decisions

Every captain selection decision records the target, its source (`Mission`, `Voyage`, `Stage`, `Employee`), the
effective strategy and its source (the same, or `Server`), the selected captain's login, band, remaining percent and
the routing bucket it came from (for example `RequestedTarget` or `EmployeePriority2`: which matcher won). Each stored
candidate records its login and why it lost (`LossReasonCode`: `LessRemainingAllowance`, `MoreRemainingAllowance`,
`UnknownUsageRankedLast`, `ApiKeyRankedAfterSubscription`, `MoreApiKeySpend`, `LowerRoutingPreference`, `TieBreak`,
(1.7.0) `SlowerStageDuration`, or its blocking reason). A captain the mission would run on but whose slots are all in use reports `AtCapacity` (1.7.0;
before 1.7.0 it was reported as excluded by routing) with `ActiveMissionCount`, `MaxConcurrency` and, in
`NextReconsiderUtc`, the expected free slot: for each running mission, its start plus the captain's median stage
duration for that employee (or over all its recent stages), the earliest of those. A captain that routing excludes
still reports a routing reason even when it is full. The mission preview and a dispatch preview without a mission
(`IMissionService.PreviewCaptainTargetAsync`, for a target and an optional employee) return the same fields and the
runner-up.

### Why this employee on this captain (2.0.0)

`GET /api/v1/missions/{id}/assignment`, the `explain_assignment` tool and `armada mission assignment <id>` answer for one
mission: the employee and how it was chosen, the captain, model, login and tier, who chose, the reason code, the fit result,
the captains passed over (at most 25) and the employee's first-pass rate on this captain over 90 days.

| `Chooser` | Meaning |
|---|---|
| `Person` | A person named the captain, target or tier |
| `Executive` | The employee that dispatched the work named it, under its `ChooseCaptain` authority |
| `Planner` | The plan set it for the slice, or cheapest first did |
| `Default` | Nothing named one, so routing chose |
| `Ladder` | A tier-up after a failure |

Each selection decision stores `Chooser`, `FitResult`, `SelectedTier` and `SizeBand`, and each stage attempt stores
`CaptainTier` and `SizeBand`. Records from before 2.0.0 have none of these. The size band is the largest that any of the
slice's files, steps or context tokens reaches; an attempt without an estimate uses the files it changed. The measured
envelope in [WORK_BREAKDOWN.md](WORK_BREAKDOWN.md) reads the same bands.

| Band | Files up to | Steps up to | Context tokens up to |
|---|---|---|---|
| `Tiny` | 1 | 3 | 8,000 |
| `Small` | 3 | 8 | 32,000 |
| `Medium` | 8 | 20 | 64,000 |
| `Large` | 20 | 50 | 128,000 |
| `Huge` | more | more | more |

A mission counts in the first-pass rate when a stage check passed or a verifier reviewed it. It passed first time when it
took one attempt, with no rework, and every review passed.

## Configuration and diagnostics

The dashboard's employee create/edit forms include ordered matching fields, add/remove/move controls, and availability policies. Mobile employee detail opens the same structured controls from Captain priorities. The terminal forms support add, edit, delete, and Alt+Up/Down ordering. Duplication copies the hierarchy and its policies.

Employee create accepts all routing fields. Partial REST/MCP updates preserve omitted routing fields; `captainPriorities: []` clears the hierarchy. Invalid classes or enum values are rejected. Legacy defaultCaptainId changes only when an update carries it, on every surface (REST, MCP, WebSocket): an omitted value keeps it, and an empty string clears it. REST and WebSocket also accept an explicit null; MCP tool arguments are schema-checked as strings, so MCP uses the empty string.

A Pending mission's assignmentBlocker uses the hierarchy to decide whether any captain is eligible. Successful hierarchy assignment logs the employee, chosen captain ID, and matched priority number. No matches stay Pending rather than failing the pipeline. See [SCHEDULING.md](SCHEDULING.md) for other blockers.

The priorities are stored in order in the table `employee_captain_priorities`, and the two policies on `employees`. An employee and its priorities are written in one transaction. The upgrade from 1.x moves the priorities and ladders of personas as they were.

API captains reject empty terminal replies and require the standalone completion marker when the bootstrap prompt requires it. They request continuation up to twice within the endpoint's existing iteration budget; repeated incomplete replies become a recoverable task failure, not a successful stage or a captain crash. The final-result file is replaced even when the terminal text is empty. Ordinary answers in a conversation do not require a mission marker. Each inference turn logs its iteration, finish reason, token usage when supplied, text length, and tool-call count without logging credentials or private reasoning. Update the Harbor as well as the Admiral to receive the runtime fixes.

A rejected rework that leaves the same commit as a preceding Build stage tiers up early rather than spending another round on the same captain (read-only missions are exempt). Judge-driven rework is bounded to `JudgeReworkRounds` ordinary rounds (default 2) and then one round on a stronger captain per hop, up to `MaxTierUps` hops (default 2). By default (`ExcludeReviewAuthorsFromJudge` false) the following Judge prefers an idle captain that did not run an earlier stage of the chain it reviews, falls back to an author captain when no other eligible captain is idle, and honors a requested or employee default captain even when it is an author. With `ExcludeReviewAuthorsFromJudge` true, every captain that ran an earlier stage of the chain is excluded from the Judge's assignment, including explicit captain overrides; configure an independent eligible reviewer or that review will wait, and the assignment blocker says that the authors were excluded.

Judges are instructed to restore dependencies in fresh worktrees and distinguish an unavailable check from a source defect. Built-in `run_process` uses Bash with `pipefail` on Unix when `/bin/bash` exists, so an upstream failure cannot be hidden by piping to `tail`; otherwise it uses `/bin/sh`. Use the tool's `timeout_ms` parameter rather than relying on an external GNU `timeout` executable on macOS. Direct executable argument vectors and Windows commands retain their existing behavior.
