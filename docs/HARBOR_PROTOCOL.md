# Harbor Link Protocol

The Harbor link is the authenticated, client-to-server WebSocket a Harbor (host runner) opens to the
Admiral. The Admiral pushes host work down the link; the Harbor executes it and streams results back.
This document is the contract both sides implement. It is versioned by `HarborProtocol.Version`
(currently `2.0`). Both ends compare it when a Harbor connects and link only when the major numbers match (see
[Protocol version](#protocol-version)).

> **Experimental.** The Harbor link (split mode) is experimental and excluded from the compatibility
> promise in [COMPATIBILITY.md](COMPATIBILITY.md). The protocol version above guards Harbor/Admiral pairing.

## Transport and framing

The Harbor dials the Admiral at the configured link path (default `/v1.0/harbor/connect`) over WSS.
Because the Harbor is the client, the connection works from behind NAT and from a container-published
port without the Admiral ever reaching into the host. Every frame is a UTF-8 JSON text message carrying
exactly one `HarborMessage`. Both ends serialize and deserialize through `Armada.Core.Harbor.HarborProtocol`
so the format is identical: camelCase properties, enums as strings, null properties omitted, and a `type`
discriminator that selects the concrete class.

Messages are polymorphic. The `type` field is written first and read to pick the subtype:

```json
{ "type": "launch", "correlationId": "c-1", "jobId": "job-1", "runtime": "claude", ... }
```

Every message carries an optional `correlationId` (tying a response to its request) and an optional
`traceParent` (W3C trace context, so delegated work joins the Admiral's trace).

## Authentication

The Harbor presents its Harbor token as headers on the WebSocket upgrade, and the Admiral checks them when the first
message arrives. That first message must be a `handshake`, and it must come within 15 seconds; anything else gets an
`error` and the link closes.

- The Harbor token is sent as either `x-access-key: <token>` or an `Authorization` header. It must be a
  credential of the kind `Harbor` whose scope is the id in the handshake (`armada token create --kind harbor --harbor
  <id>`). A person's token or session, and another Harbor's credential, are refused. The Harbor registers under that
  credential's tenant and user. A registration that 1.x made without a user, or for the API key, accepts the credential
  of a global administrator and keeps its tenant.
- Without a credential the link is accepted only when `harbor.requireAuth` is false, the Admiral listens on a loopback
  hostname, and the Harbor connects from loopback. The Harbor then registers with no owning user, in the tenant named
  by `x-tenant-guid` (if any). The `x-user-guid` header is never read: a user comes only from a validated credential,
  so a credential-less Harbor does not count as any user's Harbor for `requireHarborForLaunch`.
- A refused Harbor receives `handshakeAck { accepted: false, reason }` and the link closes. Where a credential is needed and
  none is presented, a peer that sends no handshake gets that answer after 2 seconds. A Harbor id already
  registered to a different tenant or user is refused the same way.

While the link stays open the Admiral checks the credential again every 30 seconds, and closes the link when it was
revoked, expired or disabled; the Harbor dials again and is told why. Use TLS (`wss://`) for any Harbor that is not on
the Admiral's host. Secrets never appear in any message, label, or log.

## Protocol version

The version is `major.minor`. The Harbor sends its own as `protocolVersion` in `handshake`, and the Admiral sends its
own as `protocolVersion` in every `handshakeAck`, accepted or not. Only the major decides. A missing version or one that
cannot be read is another major.

- The Admiral checks the Harbor's version after its credential and before it registers the Harbor. Another major gets
  `handshakeAck { accepted: false, reason }`, and nothing is stored.
- The Harbor checks the Admiral's version in the reply. A 1.x Admiral accepts any Harbor and sends no
  `protocolVersion`, so the Harbor closes the link itself. Such an Admiral has already registered the Harbor and lists
  it as connected for the moment the link is open.
- Each reason says which side to update and to what release.

The Admiral may send work before its reply is written. The Harbor holds what arrives before the reply, runs it when the
link is accepted, and drops it when the link is refused.

After a refusal the Harbor app waits 10 seconds and doubles the wait for each further refusal, up to 5 minutes. A link
that drops or cannot be made resets the wait to 3 seconds.

Inside 2.x the major stays at 2. A later release that needs something new from a Harbor adds a
[capability flag](#api-captain-capability-flags), and a Harbor without the flag gets the earlier behavior. Notes below
that say a message or field was added to protocol 1.0 record its history; all of them are part of 2.0.

## Message set

Server to Harbor:

| type | class | purpose |
|------|-------|---------|
| `handshakeAck` | `HarborHandshakeAck` | accept/reject the link (`accepted`, `reason`); state the Admiral's `protocolVersion`; advertise the MCP base URL |
| `launch` | `HarborLaunchRequest` | start a captain process for a job |
| `stdin` | `HarborStdinRequest` | write to a running captain's stdin |
| `kill` | `HarborKillRequest` | terminate a captain (graceful window, then kill tree) |
| `git` | `HarborGitRequest` | run a git/gh command in a working directory |
| `dock` | `HarborDockRequest` | resolve a vessel's repository on the Harbor host, or create or remove a mission dock there |
| `file` | `HarborFileRequest` | stat, read, or write a file in one of the Harbor's docks, or add a git exclude entry; with a `root`, list, read, save, create, rename, delete, or search in a vessel's checkout |
| `deferredLaunch` | `HarborDeferredLaunchRequest` | arm a one-shot cutover: after the Admiral exits, launch a new slot, health-check it, and roll back on failure |
| `heartbeatAck` | `HarborHeartbeatAck` | acknowledge a heartbeat that carries a `sequence`, so the Harbor can time the link's round trip |
| `jobAck` | `HarborJobAck` | confirm job messages on a link without heartbeats: every message up to `lastJobSequence` is handled, and the end of a job among them is stored (2.2.0, only to a Harbor that advertises `job-ack-v1`), see [Reconnection](#reconnection) |
| `runtimeLoginSetSecret` | `HarborRuntimeLoginSetSecretRequest` | store (or, with a null `apiKey`, remove) an API-key runtime login's key in the login directory on the Harbor host, owner-only (1.6.0, only to a Harbor that advertises `runtime-logins`) |
| `heldSecretList` | `HarborHeldSecretList` | the secrets whose values belong on the Harbor's computer (id, name, kind, description), the ones a person deleted, and the reveals that were recorded; never a value (2.0.0, `held-secrets-v1`) |
| `registryProbe` | `HarborRegistryProbeRequest` | ask a package registry about a version with a key the Harbor holds: the registry's kind and address, package, version and a reference to the secret; never a value (2.0.0, `registry-probe-v1`) |
| `commitCheck` | `HarborCommitCheckRequest` | look through commits in a repository on this host for the values of secrets the Harbor can read, before they are pushed: the path, the newest commit, the commits that are at the target already, references to the secrets and the bounds; never a value (2.0.0, `commit-check-v1`) |
| `release` | `HarborReleaseRequest` | one step of a release that runs on this Harbor, see [Release steps](#release-steps) (2.0.0, `release-publish-v1`) |
| `runtimeLoginProbe` | `HarborRuntimeLoginProbeRequest` | verify one runtime login on the Harbor host with the harness's own status command and the login's environment (1.6.0, `runtime-logins`) |
| `runtimeLoginDiscover` | `HarborRuntimeLoginDiscoverRequest` | list and probe the login locations on the Harbor host: each installed harness's host default and the directories under the managed root (1.6.0, `runtime-logins`) |
| `runtimeLoginSignIn` | `HarborRuntimeLoginSignInRequest` | create a login's directory owner-only on the Harbor host when needed and return its sign-in commands per shell; nothing is executed (1.6.0, `runtime-logins`) |
| `runtimeLoginOpenTerminal` | `HarborRuntimeLoginOpenTerminalRequest` | open a terminal on the Harbor's desktop running a login's sign-in command, creating its directory owner-only when needed (1.6.0, only to a Harbor that advertises `runtime-login-terminal`) |
| `runtimeLoginImport` | `HarborRuntimeLoginImportRequest` | copy a credential (the host's current login or a file on the Harbor host) into a login's directory, never moving or editing the source (1.6.0, `runtime-logins`) |
| `runtimeLoginCleanup` | `HarborRuntimeLoginCleanupRequest` | after a runtime login hosted on the Harbor is deleted, remove what it left outside its directory (the scoped macOS Keychain item of a Claude Code login); the default login and the directory are never touched (1.6.0, only to a Harbor that advertises `runtime-logins`) |

Harbor to server:

| type | class | purpose |
|------|-------|---------|
| `handshake` | `HarborHandshake` | identify the Harbor; advertise capabilities and capacity |
| `started` | `HarborStarted` | a launched process started (reports host PID) |
| `output` | `HarborOutput` | a chunk of stdout or stderr for a job |
| `activity` | `HarborActivity` | the latest activity of a job that asked for structured progress (a tool call, text, or reasoning) |
| `exited` | `HarborExited` | a captain process exited (exit code, plus optional `durationMs`, `timeToFirstTokenMs`, `discoveredContextLength` and `discoveredContextSource`) |
| `gitResult` | `HarborGitResult` | the result of a git/gh request |
| `dockResult` | `HarborDockResult` | the result of a dock request |
| `fileResult` | `HarborFileResult` | the result of a file request |
| `heldSecretReport` | `HarborHeldSecretReport` | which secrets have a value on the Harbor's computer, since when and until when, and the reveals made there that the Admiral has not confirmed; never a value. Sent after the handshake and within seconds of a change. The Admiral answers with `heldSecretList` (2.0.0) |
| `registryProbeResult` | `HarborRegistryProbeResult` | what the registry said, or why it was not asked. An answer that repeats the key is not passed on (2.0.0) |
| `commitCheckResult` | `HarborCommitCheckResult` | the first commit and file that hold a value and the secret's id, or that none does, which secrets were looked for, whether the time or the size ran out, or an error; never a value (2.0.0) |
| `releaseResult` | `HarborReleaseResult` | what the step gave, or why it was not carried out. Key values are taken out first (2.0.0) |
| `runtimeLoginSetSecretResult` | `HarborRuntimeLoginSetSecretResult` | the result of a set-secret request: `success`, the key's four-character `apiKeyPreview`, `resolvedDirectory`, an access `warning`, or an `error`; never the key |
| `runtimeLoginProbeResult` | `HarborRuntimeLoginProbeResult` | the observed `status`, `statusDetail`, `accountEmail`, `accountOrganization`, `accountPlan` and `loginExpiresUtc`; never a token |
| `runtimeLoginDiscoverResult` | `HarborRuntimeLoginDiscoverResult` | the probed `candidates` (runtime, mode, directory, status, email, plan) |
| `runtimeLoginSignInResult` | `HarborRuntimeLoginSignInResult` | the login's `configDirectory`, whether it was `createdDirectory`, the `commands` per shell (preferred shell first), `notes` and, from 1.6.0, `noteDetails` (each note's `key`, `template` and `parameters`; an older Harbor omits it and the Admiral keys what it recognizes from `notes`) |
| `runtimeLoginOpenTerminalResult` | `HarborRuntimeLoginOpenTerminalResult` | whether a terminal `opened`, the `message` saying why not, the `command` it runs and its `workingDirectory`; never a credential |
| `runtimeLoginImportResult` | `HarborRuntimeLoginImportResult` | the `importedFiles` (relative names only), `wroteKeychainItem` and a `warning`; never the credential |
| `runtimeLoginCleanupResult` | `HarborRuntimeLoginCleanupResult` | the result of a cleanup request: `success`, or an `error` |
| `deferredLaunchAck` | `HarborDeferredLaunchAck` | confirm a deferred-launch instruction is armed |
| `heartbeat` | `HarborHeartbeat` | liveness, the set of jobs still running, and the Harbor's view of link health (round trip and reconnects) |
| `error` | `HarborError` | a command could not be carried out, or a job failed abnormally |

## Identifiers

Jobs are keyed by a Harbor-scoped `jobId` assigned by the Admiral on `launch`. The host process id in
`started` is informational (it lives on the Harbor, not the Admiral); liveness and termination flow
through `jobId`, not PID. Git calls are keyed by `requestId`.

## Sequences

Connect and register:

```
Harbor -> handshake { harborId, name, protocolVersion, osPlatform, architecture, capabilities, maxConcurrentJobs, host }
Admiral -> handshakeAck { accepted: true, protocolVersion, mcpBaseUrl, missingCapabilities }
Harbor -> heartbeat { liveJobIds: [], sequence: 1, lastRoundTripMs: null, reconnectCount: 0, lastReconnectUtc: null }
Admiral -> heartbeatAck { sequence: 1 }
Harbor -> heartbeat { liveJobIds: [], sequence: 2, lastRoundTripMs: 14, reconnectCount: 0, lastReconnectUtc: null }
...                                            (repeated on the heartbeat interval)
```

### Link health in heartbeats

The heartbeat's link-health fields and the `heartbeatAck` message were added to protocol 1.0 additively. All four heartbeat fields are optional: a Harbor that predates them omits them, and an Admiral that
predates them ignores them.

| Field | Meaning |
|---|---|
| `sequence` | Heartbeat number within this link session, starting at 1. When it is present the Admiral answers with `heartbeatAck { sequence }` as soon as it reads the heartbeat, before any other work. Without it the Admiral sends no acknowledgement, so a Harbor that predates `heartbeatAck` never receives one. |
| `lastRoundTripMs` | Round-trip time of the most recent acknowledged heartbeat in this session, in milliseconds: from the Harbor writing that heartbeat to the socket (not from queueing it, so output queued ahead of it does not count) to the Harbor reading the matching `heartbeatAck`, timed on the Harbor's monotonic clock. Null on the first heartbeat of a session and while no acknowledgement has arrived. An acknowledgement that matches no recent heartbeat is ignored. |
| `reconnectCount` | How many times this Harbor process re-established its link after its first accepted session. The Harbor app keeps the count across sessions (one `HarborLinkStatistics` shared by every session's `HarborLinkClient`). |
| `lastReconnectUtc` | When this Harbor process last re-established its link (UTC, the Harbor's clock), or null when it has not reconnected. |

A `heartbeatAck` also carries `heldJobIds`: the Harbor's running jobs whose work a freeze holds. It is the state as of the
heartbeat before, so the lookup does not delay the acknowledgement, and it replaces what the Harbor knew. The Harbor only shows
it; the Admiral enforces the freeze. It is absent before the first lookup and from an Admiral that does not send it, and a Harbor
that does not know it ignores it. Next to it, `allWorkHeld` is true while a freeze covers all work of the Harbor's tenant, so the
Harbor can say so also while nothing runs; it is absent in the same cases.

The Admiral accumulates heartbeats per Harbor per minute (heartbeat count, round-trip count, total, and largest, and the
latest reconnect counters) and writes one `harbor_link_samples` row per Harbor per minute. It also records the link's
transitions in `harbor_link_events`: `Connected` when it accepts a handshake, `Reconnecting` when an open link closes,
and `Disconnected` when the Harbor has not dialed back in within `harbor.heartbeatTimeoutSeconds` (default 45) of the
close, dated at the end of that grace. At startup, before it accepts links, the Admiral closes any link a previous run
left open (at the Harbor's last heartbeat, or at the end of the grace after a close). These feed the link-health series
of `GET /api/v1/harbors/{id}/metrics`; see [Harbor metrics](HARBOR.md#harbor-metrics).

Run a captain:

```
Admiral -> launch { jobId, runtime, workingDirectory, model, prompt, promptViaStdin, arguments, environment,
                    inferenceEndpoint, autoApprove, mcpSessionToken,
                    scratchWorkingDirectory, streamJsonOutput, showThinking, returnFinalMessage,
                    jobKind, missionId, captainId, structuredProgress, display,
                    employeeId, employeeName, duty, revisionId,
                    lineageId, executiveId, executiveName,
                    cliPermissionPolicy, permissionPromptTimeoutSeconds,
                    loginId, loginMode, loginConfigDirectory,
                    reasoningEffort, runtimeOptionsJson, returnProviderErrors,
                    readOnly, askEveryTool, secrets, toolServers }
Harbor  -> started { jobId, processId }
Harbor  -> output  { jobId, stream: "Stdout", data }   (repeated; stream is "Stdout" or "Stderr")
Harbor  -> activity { jobId, activity }                (repeated, only with structuredProgress; at most ~1/s per job)
Admiral -> stdin   { jobId, data }                      (optional)
Admiral -> kill    { jobId, gracefulTimeoutMs }         (optional)
Harbor  -> output  { jobId, stream: "FinalMessage", data }   (once, only when returnFinalMessage was set)
Harbor  -> exited  { jobId, exitCode, durationMs, timeToFirstTokenMs, discoveredContextLength, discoveredContextSource }
```

Context discovery (`api-context-discovery-v1`): for an API captain whose `inferenceEndpoint.inferenceOptions` sets
no `contextLength`, a Harbor that advertises this capability reads the window from the model server on its own host before
the first turn (Ollama `/api/ps`, then `/api/show` `num_ctx`; `/v1/models` `max_model_len` for an OpenAI-compatible server),
uses it for compaction and the context-limit stop, and returns it in `exited.discoveredContextLength` with
`discoveredContextSource`. `inferenceEndpoint.discoveredContextLength` and `discoveredContextSource` carry the window the
Admiral already knows; the Harbor uses it when its own read finds nothing, and does not report it back. The Admiral stores a
reported window on the endpoint only from a Harbor that advertised the capability, and never over a configured
`contextLength`. All four fields are optional and additive; a Harbor that predates them ignores them and runs without a
window.

The `launch` fields after `mcpSessionToken` were added for interactive launches (captain chat and conversation
turns). They are additive and optional: each defaults to `false`, a Harbor that predates them ignores
them, and the Admiral never sends anything a Harbor did not ask for, so they needed no new protocol version. `jobKind`,
`missionId`, and `captainId` came later on the same terms: optional strings (absent from an older Admiral) that only
label the job on the Harbor.

| Field | Meaning |
|---|---|
| `scratchWorkingDirectory` | When `workingDirectory` is empty or does not exist on the Harbor host, run the job in a per-job scratch directory the Harbor creates (under its temporary directory, `armada-harbor/scratch/<jobId>`) and removes when the job ends. Without it the working directory must exist; a missing one fails the launch. Missions never set it. |
| `streamJsonOutput` | Run a Claude Code captain with `--output-format stream-json --include-partial-messages`, or a Codex captain with `codex exec --json` (chat turns: streaming and per-turn telemetry). Ignored for other runtimes; a Harbor that predates the Codex case runs Codex in plain text, which the Admiral also reads. |
| `showThinking` | Ask the runtime to surface the model's reasoning (Mux `--show-thinking`). |
| `returnFinalMessage` | Have the runtime write its final-message artifact (Codex `--output-last-message`, Mux) to a Harbor-side file outside the working directory, and send its content back as one `output` message on the `FinalMessage` stream just before `exited`. |
| `jobKind` | What the launch is for, as a string: `Mission`, `AskTurn`, `Wake` (a standing order or a trigger woke the employee), `Consult` (a turn that answers another employee), `ContextBuild`, `ModelProbe`, `UsageProbe` or `Other`. Informational: the Harbor shows it in its job list and names its job logs with it. A value the Harbor does not know is treated as unknown, never refused. |
| `missionId` | The mission a `Mission` launch runs. Informational. |
| `captainId` | The captain the launch runs as. Informational. |
| `structuredProgress` | Run a mission with the runtime's structured output (Claude Code `--output-format stream-json`, Codex `exec --json`) and decode it on the Harbor: the readable output the CLI prints in text mode (Claude Code's final reply, Codex's last agent message) goes out on the `Stdout` stream as before, and the captain's latest activity as `activity` messages. Ignored for other runtimes, which stay plain text. A Harbor that predates it ignores it and runs plain text, which the Admiral reads the same way; an Admiral that predates it never sets it, so it never receives `activity`. See [Mission progress streaming](CAPTAINS.md#mission-progress-streaming). |
| `display` | What the launch is about, for the Harbor's Running now list: an optional object whose fields are all optional strings or numbers. Informational only; a Harbor that predates it ignores it. See the table below. |
| `employeeId` | The employee (`emp_`) the job works as. Informational, like the next three. Absent when no employee is known. |
| `employeeName` | The employee's name, shown in the Running now list. |
| `duty` | The duty the employee does in this job, as text (for example `Judge`), shown beside the name. |
| `revisionId` | The revision of the employee the job was started with. |
| `lineageId` | The lineage (`lin_`) the job belongs to. Informational, like the next two. Sent for missions and conversation turns; absent when the work has none. |
| `executiveId` | The executive (`emp_`) the lineage works for. Absent for work a person started directly. |
| `executiveName` | The executive's name, shown in the Running now list. |
| `cliPermissionPolicy` | `Bypass`, `Refuse`, or `ApproveInArmada`, matching the Admiral's resolved policy. API-endpoint captains enforce this field for `run_process`; an absent policy fails closed as Refuse. CLI captains also receive the corresponding `autoApprove` value. The Admiral selects `ApproveInArmada` only for a Harbor that advertised the `cli-permission-prompt` capability with the captain's runtime in its detail (comma-separated runtime names; the Harbor lists `ClaudeCode`, and `Mux` when its `mux` is 1.5.0 or later). The Harbor then points the CLI at Armada's `cli_permission_prompt` tool on the scoped server it binds `mcpSessionToken` to (Claude Code `--permission-prompt-tool mcp__armada__cli_permission_prompt`; Mux `--approval-policy ask --permission-prompt-tool armada.cli_permission_prompt` with the workspace-write sandbox). Without a bound token it runs the launch as `autoApprove` says (Refuse), and it writes which way it went in the job log. A Harbor that predates it ignores it and runs Refuse. |
| `permissionPromptTimeoutSeconds` | With `cliPermissionPolicy: ApproveInArmada`: the seconds Armada waits for a decision. The Harbor sets the CLI's own wait two minutes longer, so Armada answers or stops the run first. Absent means 600. |
| `loginId` | The runtime login (`rlg_` id) the captain runs as on this Harbor (1.6.0). Absent or null runs the Harbor user's default login exactly as before. Sent only to a Harbor that advertises `runtime-logins`, and only for a login other than a host default one. See [Runtime logins](#runtime-logins). |
| `loginMode` | The login's mode as a string: `ConfigDirectory` (a subscription sign-in in its own directory) or `ApiKey`. A value the Harbor does not know fails the launch with the `runtime-login-unavailable` error code. |
| `loginConfigDirectory` | The login's config directory as the Harbor host wrote it (it may start with `~` or carry `%VAR%` or `$VAR`). The Harbor expands, normalizes and validates it on its own host; the Admiral never combines it with its own paths. |
| `reasoningEffort` | The captain's reasoning effort. Absent for the runtime's default. |
| `runtimeOptionsJson` | The captain's runtime options, such as a Mux captain's endpoint and temperature. The Harbor has no database, so they travel here. |
| `returnProviderErrors` | Have the runtime send typed errors of the model provider on a stream of their own. |
| `readOnly` | Run the harness in its own read-only mode (a shadow run). A Harbor whose runtime has none refuses the launch (2.0.0). |
| `askEveryTool` | Put every tool call to Armada before it runs, for a Publish stage. See [Release steps](#release-steps) (2.0.0, `release-publish-v1`). |
| `secrets` | The secrets the run is handed (2.0.0, `secret-delivery-v1`). |
| `toolServers` | The [tool servers](TOOL_SERVERS.md) of the run, without any secret value (2.0.0, `tool-servers-v1`). |

`display` fields (the Admiral fills the ones that apply; null ones are omitted):

| Field | Meaning |
|---|---|
| `missionTitle` | The mission's title. |
| `vesselName` | The mission's vessel. |
| `voyageId`, `voyageTitle` | The mission's voyage. |
| `voyagePosition`, `voyageMissionCount` | The mission's position in its voyage (from 1, by creation order) and how many missions the voyage has ("2 of 3"). |
| `captainName`, `captainModel` | The captain and the model it runs (when it names one). |
| `stage` | The pipeline stage or employee the mission runs as (for example `Software Engineer`). |
| `employeeName`, `duty` | The employee and its duty. The Harbor takes them from the launch itself when they are absent here. |
| `executiveName` | The executive the job works for. The Harbor takes it from the launch itself when it is absent here. |
| `employeeTitle`, `managerName` | The employee's title and the name of its manager. |
| `orderTitle` | The standing order that a wake runs for. |
| `branchName` | The branch the mission works on. |
| `workspaceKind` | `Dock`, `Scratch` or `None`: where the mission works (2.0.0). |
| `conversationId` | The conversation of a conversation turn (also set for its narration and summary turns). |
| `askQuestion` | The user's question of a conversation turn: its first line, at most 200 characters. |

`activity` carries `jobId` and `activity`, a `RuntimeActivity`: `kind` (`ToolCall`, `Text`, or `Thinking`),
`toolName`, `description` (the description a tool call gave, such as Claude Code's Bash description), `detail` (the short
input of a tool call, such as the command or file path, or the first line of text or reasoning, at most 200
characters), `summary` (one line, for example `Running tests: dotnet test src/App.sln`), and `timestampUtc`. The Harbor
sends at most one per job per second, newest wins, and none after `exited`. The Admiral records it as the mission's
current activity, counts it as output for stall detection and for the job's time to first output, and mirrors it into
the mission log as a `> ` line. `exited.timeToFirstTokenMs` counts the first activity as output, so a mission that
streams its work reports when it started answering, not when it printed its final reply.

A Harbor reports stdout lines on the `Stdout` stream and stderr lines on the `Stderr` stream (a Harbor that predates the
split reports both as `Stdout`). The Admiral's mission lifecycle reads both; chat and conversation turns read only `Stdout`.

`host` (2.0.0, optional) is `{ machineId, account, privileged, inContainer }`: a hash of the computer's id, the account the
Harbor runs under, whether it has administrator rights, and whether it runs in a container. The Admiral keeps it while the link
is open and works out the [containment level](CONTAINMENT.md) from it. An Admiral that predates it ignores it.

`capabilities` is a list of `{ name, available, detail }` objects. A `handshake.maxConcurrentJobs` that is omitted or
not positive means the Harbor advertises no capacity: a new registration gets `harbor.defaultMaxJobsPerHarbor` and an
existing one keeps its capacity. A Harbor is marked disconnected when its link closes, and the Admiral closes a link
that stays silent too long (see [Reconnection](#reconnection)). `kill.gracefulTimeoutMs` defaults to 10000. A
Harbor that cannot launch (for example a build without a job runner, a CLI that is not installed on the Harbor host, or
a working directory that does not exist there) answers with `error { jobId, message }`; the Admiral fails that launch at
once with the Harbor's message instead of waiting for `started`. Since 1.6.0 an `error` may also carry an optional
machine-readable `code`; `runtime-login-unavailable` means the launch's runtime login cannot be used on the Harbor host
(its directory or API key is missing, or the runtime cannot run as a login), and the Admiral reports it as the typed
`RuntimeLoginUnavailable` failure, which makes the captain unavailable instead of retrying it. An older Admiral ignores
`code`.

### Runtime logins

A runtime login points a harness (Claude Code, Codex, Gemini, Antigravity, Cursor, OpenCode, Pi, Mux) at its own config directory on
one host, so several accounts of one harness can run side by side. A login on a Harbor lives entirely on that Harbor:
the Admiral sends only `loginId`, `loginMode` and `loginConfigDirectory` (never a token or key), and the Harbor resolves
the directory on its own host, refuses a missing one with `runtime-login-unavailable`, strips the Harbor process's own
credential variables (for example `ANTHROPIC_API_KEY`, `CODEX_HOME`, `GEMINI_API_KEY`) from the child, and applies the
harness's login variables last (Claude Code `CLAUDE_CONFIG_DIR`, `CLAUDE_SECURESTORAGE_CONFIG_DIR` and
`ANTHROPIC_CONFIG_DIR`; Codex `CODEX_HOME` with `-c cli_auth_credentials_store="file"`; Gemini `GEMINI_CLI_HOME` and
`GEMINI_FORCE_FILE_STORAGE=true`, with `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE` removed; Antigravity `--gemini_dir` and its
file token store; Cursor `HOME`, and `USERPROFILE` on Windows; OpenCode `XDG_DATA_HOME`, `XDG_CONFIG_HOME`,
`XDG_STATE_HOME` and `XDG_CACHE_HOME` with `--standalone`; Pi `PI_CODING_AGENT_DIR`; Mux `MUX_CONFIG_DIR`). An API-key login reads its key from the owner-only
key file in the login directory at launch and passes it only in the harness's key variable. The key reaches the Harbor
once, in a `runtimeLoginSetSecret` request, and the Harbor answers with the preview only.

A Harbor advertises `runtime-logins` when it applies logins. The Admiral never sends a bound captain to a Harbor without
it: while such a Harbor is connected, admission holds the captain's missions with the blocker `HarborLacksRuntimeLogins`
("update the Harbor"), and a launch that still reaches it fails on the Admiral with `RuntimeLoginUnavailable`, never as
the Harbor's default login. A host default login is not held; it runs on an older Harbor as before.

#### Login operations on the Harbor host

Verification, discovery, sign-in guidance, sign-in terminals and import of a Harbor's logins run on that Harbor, through
five additive request and reply pairs (1.6.0, protocol 1.0), sent only to a Harbor that advertises `runtime-logins`
(and, for `runtimeLoginOpenTerminal`, `runtime-login-terminal`). Every request
carries `requestId`, `loginId` (null for discovery) and `runtime`, plus the display-only `loginName` and `accountEmail`
(masked when `RuntimeLogins.IdentityDisplay` is `Masked`) that the Harbor's activity log uses to name the login; every reply carries `requestId`, `success`,
`errorKind` (`None`, `InvalidRequest`, `Busy`, `NotFound`, `Unsupported`, `Failed`), an operator-facing `error`, and the
answering host's `hostPlatform`. The Admiral decides by `errorKind`, never by the error text. A Harbor without a login
handler answers each request with `Unsupported`.

| request | fields | reply fields |
|---------|--------|--------------|
| `runtimeLoginProbe` | `mode`, `configDirectory`, `lastLaunchAuthFailed`, `timeoutSeconds` | `status`, `statusDetail`, `accountEmail`, `accountOrganization`, `accountPlan`, `loginExpiresUtc`, `resolvedDirectory` |
| `runtimeLoginDiscover` | `managedRoot`, `timeoutSeconds` | `candidates` |
| `runtimeLoginSignIn` | `name`, `mode`, `configDirectory`, `managedRoot` | `configDirectory`, `createdDirectory`, `commands` (`shell`, `command`), `notes` |
| `runtimeLoginImport` | `mode`, `configDirectory`, `source` (`CurrentLogin` or `CredentialFile`), `path` | `importedFiles`, `wroteKeychainItem`, `warning` |
| `runtimeLoginOpenTerminal` | `name`, `mode`, `configDirectory` | `opened`, `message`, `command`, `workingDirectory` |

- **Probe.** The Harbor resolves the directory on its own host, takes the login's shared lease, applies the login's
  environment exactly as a launch would, and runs the harness's status command with a deadline (Claude Code
  `claude auth status`; Codex `codex -c cli_auth_credentials_store="file" login status`; Antigravity
  `agy --gemini_dir <dir> models`; Cursor `cursor-agent status`, not yet verified). Gemini has no status command, so the
  Harbor checks for `.gemini/oauth_creds.json` and reads the active email from `.gemini/google_accounts.json`; Mux checks
  for `endpoints.json`; OpenCode and Pi report `Unverified`. An API-key login reports `SignedIn` when its key file exists
  and the last launch did not fail to authenticate, without spending a request. A host default login of Codex or
  Antigravity on a Linux host with no desktop session reports `SignedOut` with "no keyring available". No token is read
  into the reply.
- **Discover.** The host default of each installed harness, and each directory under the managed root whose contents
  identify a harness, each probed. The Admiral drops the candidates it already tracks.
- **Sign-in.** A login with no directory gets `<managedRoot>/<loginId>`, created owner-only. Commands are written for
  the Harbor's shells, preferred first (PowerShell then cmd on Windows, POSIX sh then PowerShell elsewhere), with the
  login's variables quoted for each shell. The Admiral and the Harbor never run them.
- **Import.** Only the authentication artifact is copied (Claude Code `.credentials.json`, or on macOS the default
  Keychain item into the file and the login's scoped item; Codex `auth.json`; Gemini `.gemini/oauth_creds.json` and the
  account list `.gemini/google_accounts.json`; Antigravity `antigravity-cli/antigravity-oauth-token`; Mux
  `endpoints.json`), after a minimum shape check, under the login's exclusive lease (`Busy` while a launch or usage
  check holds it). A source or target that passes through a symbolic link or reparse point is refused. A sign-in kept
  only in an OS store the Harbor cannot read safely (Codex or Antigravity in a keyring) is `Unsupported` with "sign in
  instead".

### API captain capability flags

A Harbor that runs jobs also advertises one flag per captain runtime behavior that runs on the Harbor, each a capability
with `available: true` (names in `HarborCapabilityFlags`). A Harbor that lacks a flag runs the earlier behavior, and
the Admiral falls back to it: the launch still goes to that Harbor and nothing new is required of it.

| flag | behavior | advertised |
|------|----------|------------|
| `api-inference-streaming-v1` | streams API captain responses with idle and first-response deadlines | since 1.4.0 |
| `api-submit-tool-v1` | honors the native submit tool for a stage's structured output (`ARMADA_SUBMIT_TOOL`) | 1.5.0 |
| `api-tool-scope-v1` | limits scoped MCP tools to the employee's scope (`ARMADA_MCP_TOOL_SCOPE`) | 1.5.0 |
| `api-completion-line-v1` | treats a missing completion line as incomplete (`ARMADA_REQUIRES_COMPLETION_LINE`) | 1.5.0 |
| `cli-final-message-hygiene-v1` | CLI runtimes clean their final message: OpenCode JSON final message and stdout error events, no `--dir` for OpenCode 2, reasoning stripped | 1.5.0 |
| `api-text-tool-call-recovery-v1` | recovers tool calls a model wrote as text and runs them; reports `unknown_tool` with the available names for a name that does not exist | 1.5.0 |
| `api-malformed-call-retry-v1` | corrects instead of resending a request that failed on a malformed tool call or a repeat loop | 1.5.0 |
| `api-repetition-guard-v1` | notes repeated identical tool calls and stops the run at twice `repeatedToolCallLimit` | 1.5.0 |
| `api-reasoning-hygiene-v1` | strips reasoning from the final message and history | 1.5.0 |
| `api-tool-limits-scaled-v1` | scales tool output limits to the context window | 1.5.0 |
| `api-edit-encoding-preserve-v1` | keeps a file's byte order mark and line endings on edits | 1.5.0 |
| `api-edit-line-prefix-guard-v1` | rejects edits and writes whose text carries `read_file` line-number prefixes | 1.5.0 |
| `api-context-discovery-v1` | discovers a model's served context window on the Harbor | 1.5.0 |
| `api-model-warmup-v1` | loads an Ollama model with `keep_alive` before the first turn | 1.5.0 |
| `runtime-logins` | applies a launch's runtime login on the Harbor host and accepts `runtimeLoginSetSecret`, `runtimeLoginCleanup`, `runtimeLoginProbe`, `runtimeLoginDiscover`, `runtimeLoginSignIn` and `runtimeLoginImport`; unlike the flags above, a bound captain is refused (not downgraded) on a Harbor without it | 1.6.0 |
| `held-secrets-v1` | keeps secrets on its own computer only, reports them with `heldSecretReport` and takes `heldSecretList` | 2.0.0 |
| `tool-servers-v1` | starts a run with the tool servers it was granted, and resolves their secrets on its own computer | 2.0.0 |
| `registry-probe-v1` | asks a package registry with a key only it can read | 2.0.0 |
| `commit-check-v1` | looks through commits for the values of secrets before Armada pushes or merges them. Without it, a push of work that was given a secret which only this Harbor holds waits, and Needs You says so | 2.0.0 |
| `release-publish-v1` | carries out the steps of a release, also the push, with a key only it can read. An Admiral refuses a release on a Harbor without it and says to update | 2.0.0 |
| `secret-delivery-v1` | takes `secrets` on `launch` and on a command request: each names a grant and says variable or file, with a reference that the Harbor reads from its own store, or a value when the grant names this Harbor. It hands them to that process alone, removes files at its end, takes the values out of everything it sends and logs, and reports the ids of the grants it used. A run whose secrets a Harbor without this flag cannot take starts without them | 2.0.0 |
| `runtime-login-terminal` | accepts `runtimeLoginOpenTerminal` and opens a sign-in terminal on the Harbor's desktop with the launcher the Logins tab uses. Advertised only by a Harbor with a desktop session (not a container, a Windows service, or Linux without `DISPLAY` or `WAYLAND_DISPLAY`), so it is not expected of every Harbor and its absence is not "update recommended"; a login's sign-in guidance reports `CanOpenTerminal` only when its Harbor advertises it (the checkout `open-terminal` capability does not count) | 1.6.0 |
| `job-ack-v1` | takes `jobAck`, so with heartbeats off it also keeps its job messages until the Admiral confirms them, see [Reconnection](#reconnection). It is not expected of every Harbor: an older one is not "update recommended" because of it, and the Harbor app does not list it | 2.2.0 |

Reserved flags are declared but not advertised until their behavior ships. Apart from `runtime-login-terminal` and
`job-ack-v1`, the Admiral expects every flag its own Harbor build advertises. For a Harbor that lacks one, `handshakeAck.missingCapabilities` lists the missing names (null
when none are missing; an older Harbor ignores the field), the Harbor record's `missingCapabilities` and
`updateRecommended` (computed, not stored) report it on REST, and a captain whose exclusive session or active mission
runs on such a Harbor reads `harborUpdateRecommended: true`. The dashboard, TUI, and mobile app show "Harbor update
recommended" on the Harbor and the captain. The Harbor app shows it in its connection detail and as an update banner
with a "How to update" link, lists its capability flags in plain language (hover the "Harbor features" line for each
flag and whether the Admiral expects it), and shows the context window it discovered for each local endpoint and model
(`api-context-discovery-v1`).

Streaming default: an API captain endpoint whose `inferenceOptions.streamingMode` is `Automatic` streams on
OpenAI-compatible, Ollama, and Ollama Cloud endpoints. For a Harbor launch the Admiral resolves `Automatic` before it
sends the endpoint: on when the Harbor advertises `api-inference-streaming-v1`, off otherwise. It sends the result as
`streamingMode` and as `streaming`, so a 1.4.0 Harbor applies it. `On` or `Off` set by the operator always wins; `On`
still requires a Harbor with the flag.

Delegate a git operation:

```
Admiral -> git       { requestId, executable: "git", workingDirectory, arguments: ["worktree","add", ...], timeoutMs,
                       expectedExitCodes, kind, label, secrets }
Harbor  -> gitResult { requestId, exitCode, standardOutput, standardError, timedOut }
```

`timeoutMs` (the Harbor stops the command after it; 0 or absent means the Harbor's default of 120 seconds) and
`timedOut` are additive. A command that cannot start on the Harbor (a working directory that does not exist there, a
missing executable) is answered with a failed `gitResult` (`exitCode` -1, the reason in `standardError`). The Harbor runs
each `git` request off its receive loop, so a long command (a check run or a build) does not hold up launches, dock and
file requests, or heartbeat acknowledgements; requests with the same working directory still run one at a time, in the
order they arrived. Commands still running when the link closes are stopped.

`expectedExitCodes`, `kind`, and `label` are optional and additive; they only change how the Harbor presents the command
in its activity log, not how it runs or what `gitResult` reports. `expectedExitCodes` lists non-zero exit codes the
Admiral reads as an answer rather than a failure (for example `[1]` for `git grep`, `git show-ref --verify --quiet`,
`git merge-base --is-ancestor`, or `git ls-files --error-unmatch`, and `[128]` for `git rev-parse --git-dir` outside a
repository); the Harbor does not show such an exit as a failure. `kind` is `Routine` (the default when absent: git work
behind a mission, dock, or checkout, which the Harbor collapses into one line per dock), `CheckRun` (a check run's
command), or `Command` (a command an operator asked for, such as a fleet action or a Workspace command); check runs and
commands get their own line. `UsageProbe` asks the Harbor for the usage of an account: its `usageProbeJson` names the profile, never
a credential, and the answer comes back as JSON in `standardOutput`. `label` is a short name for the line, such as the check's name.

When the caller of a command cancels it or its time is up, the Admiral sends one more `git` message with the request's id in
`cancelsRequestId`. The Harbor stops the command, or never starts it when it still waits for the one before it, and sends no
answer. A Harbor of an earlier 2.0 build ignores the message.

Harbor-side mission docks (only with a Harbor that advertises the `harbor-docks` capability):

```
Admiral -> dock       { requestId, operation: "Resolve", vesselId, vesselName, repoUrl, defaultBranch }
Harbor  -> dockResult { requestId, success, message, source: "Mapped"|"Discovered"|"Clone"|"None",
                        repositoryPath, checkoutPath }
Admiral -> dock       { requestId, operation: "Provision", vesselId, vesselName, repoUrl, defaultBranch, branchName, dockName }
Harbor  -> dockResult { requestId, success, message, source, repositoryPath, checkoutPath, worktreePath, headCommit }
Admiral -> dock       { requestId, operation: "Reclaim", vesselId, vesselName, worktreePath, repositoryPath }
Harbor  -> dockResult { requestId, success, message, worktreePath }
Admiral -> file       { requestId, operation: "Stat"|"Read"|"Write"|"AddGitExclude", path, content }
Harbor  -> fileResult { requestId, success, exists, isDirectory, content, message }
```

The Harbor decides where repositories and docks live on its machine (see
[HARBOR.md](HARBOR.md#dock-affinity-and-routing)): `Resolve` reports the checkout named for the vessel in its settings,
a checkout under its root folders whose remote matches `repoUrl`, or the bare clone it would make; `success: false`
(source `None`) carries a `message` saying which Harbor setting to change. `Provision` creates the dock under the
Harbor's docks folder as `<vessel>/<dockName>` and returns its path and HEAD commit. `Reclaim` and every `file`
operation refuse paths outside the docks folder; `AddGitExclude` takes a dock path and adds `content` to the git exclude
file of the repository the dock belongs to. After `Provision` the Admiral sends ordinary `git` requests (with the
Harbor's paths) for everything else it does with the dock, and `launch` with the dock as the working directory. These
messages are additive: the Admiral sends them only to a Harbor that advertised `harbor-docks`, so they needed no new
protocol version.

Scratch workspaces (2.0.0; only with a Harbor that advertises the `harbor-scratch` capability), the directories of missions
without a repository ([WORKSPACES.md](WORKSPACES.md)):

```
Admiral -> dock       { requestId, operation: "ProvisionScratch", dockName }
Harbor  -> dockResult { requestId, success, message, worktreePath, bytesUsed }
Admiral -> dock       { requestId, operation: "MeasureScratch"|"ReclaimScratch", worktreePath }
Harbor  -> dockResult { requestId, success, message, worktreePath, bytesUsed }
```

`dockName` is the workspace's id. The Harbor makes the directory in the `scratch` folder of its docks folder and returns the
path, and it measures and removes only inside that folder. Files an agent makes there reach the Admiral as artifacts over
HTTPS, not over the link.

Link checks (2.0.0; only with a Harbor that advertises the `harbor-link-checks` capability). A hosted Admiral follows no link
that a tenant's agent wrote, so a Harbor of the tenant asks them. It refuses loopback, private and link-local addresses:

```
Admiral -> dock       { requestId, operation: "CheckLinks", links: [...] }
Harbor  -> dockResult { requestId, success, linkProblems: [...] }
```

### Release steps

A release that runs on a Harbor is steps that the Admiral asks for one at a time. Its state, its approvals and its publish intents stay with the Admiral.

| Operation | What the Harbor does |
|---|---|
| `Open` | Finds the checkout or makes a clone, checks that its origin is the vessel's repository, and fetches |
| `CreateDirectory`, `RemoveDirectory`, `List`, `Read`, `Write` | Works inside the release folder under its docks directory. A path outside it is refused |
| `Run` | Runs a build, test, pack or git command there |
| `Stage` | Puts the verified files and the scripts of a Publish stage in the mission's directory |
| `Check` | Compares them with what was approved, right before the key is used |
| `Clear` | Removes the scripts when the stage ended |
| `Push`, `DeleteTag` | Resolves the key itself and pushes, or withdraws an image tag |
| `Settle` | Says how a push ended, and closes its id so that it can never begin later |

A push has an id. The Harbor writes the id to `release-pushes.json` in its settings folder before it begins, and refuses an id it has seen.
A file it cannot read makes it refuse every push. A key in a request is a reference; no message holds a value in either direction. A `launch` for a
Publish stage has `askEveryTool`, and the Harbor refuses it when it cannot send the permission prompts to Armada or cannot deliver the key.

Operations in a vessel's checkout (only with a Harbor that advertises the `harbor-checkouts` capability, which a Harbor
with `harbor-docks` from this release advertises too):

```
Admiral -> file       { requestId, operation, root, path, vesselId, vesselName, repoUrl,
                        content, newPath, expectedHash, query, maxResults, skip, maxBytes }
Harbor  -> fileResult { requestId, success, errorCode, exists, isDirectory, sizeBytes, lastWriteUtc, truncated,
                        content, tree, file, saved, entry, search, message }
```

The Admiral uses these when the vessel has no working directory on its own host and a Harbor's `Resolve` reported a
checkout (`Mapped` or `Discovered`) for it: check runs, Workspace, readiness, health, and the vessel branch views (see
[HARBOR.md](HARBOR.md#checkouts-outside-missions)). Commands in the checkout (the check command, Workspace exec, git)
are ordinary `git` requests with the checkout as the working directory.

| Field | Meaning |
|---|---|
| `root` | The checkout (or a dock) the request is confined to, as an absolute path on the Harbor host. The Harbor accepts it only when it is inside its docks folder or is the checkout it maps the request's vessel to (it locates the vessel itself from `vesselId`, `vesselName`, and `repoUrl`, as for `Resolve`); any other root is refused. |
| `path` | Relative to `root`; empty for the root itself. An absolute path, a path that leaves the root, a path through a symbolic link or junction, and `.git` are refused. |
| `operation` | `Stat` and `Read` (root-relative; build output folders allowed; `Read` returns no content and `truncated: true` past `maxBytes`, default 8 MB), and the Workspace operations `List`, `ReadFile`, `SaveFile` (`content`, `expectedHash`), `CreateDirectory`, `Rename` (`newPath`), `Delete`, and `Search` (`query`, `maxResults`), which also hide `node_modules`, `bin`, `obj`, `dist`, and `coverage` as Workspace does on the Admiral. `OpenTerminal` opens a terminal window on the Harbor's desktop in the root (or the folder `path` inside it); unlike the other operations it is refused for a dock, so the root must be the checkout the Harbor maps the vessel to, and the Admiral sends it only to a Harbor that advertised `open-terminal`. |
| `tree`, `file`, `saved`, `entry`, `search` | The Workspace result of `List`, `ReadFile`, `SaveFile`, `CreateDirectory`/`Rename`/`Delete`, and `Search`: the same shapes as the REST Workspace routes. |
| `errorCode` | Why a request failed: `Refused` (a path or root that is not allowed), `NotFound`, `Conflict` (the file changed after it was opened), `Invalid` (for example a directory where a file was expected), or `Failed`; `None` on success. The Admiral raises the same error the failure has on its own disk, so REST and MCP report it the same way. Dock file requests (without `root`) carry it too. |

These fields and operations are additive: the Admiral sends them only to a Harbor that advertised `harbor-checkouts`,
so they needed no new protocol version. A desktop Harbor (the tray app) also advertises `open-terminal`, which enables
`OpenTerminal` for the Workspace's Open in Terminal; an Admiral linked to a Harbor without it tells the user to update
that Harbor instead of sending the operation.

Delegate a rebuild cutover (health-gated rollback):

```
Admiral -> deferredLaunch    { requestId, launchExePath, waitForPid, workingDirectory,
                               healthUrl, healthTimeoutSeconds, fallbackExePath, fallbackSlot, currentPointerPath }
Harbor  -> deferredLaunchAck  { requestId, armed: true }   (armed: false plus message when launchExePath is missing)
(Admiral then exits.)
Harbor  launches launchExePath with ARMADA_RESTART_WAIT_PID=waitForPid, polls healthUrl up to
        healthTimeoutSeconds; on failure it rewrites currentPointerPath to fallbackSlot and launches
        fallbackExePath.
```

The instruction is delivered and acknowledged while the Admiral is still alive, so the link being dead
during the actual cutover is irrelevant. See [SERVER_REBUILD.md](SERVER_REBUILD.md).

## Reconnection

If the link drops while jobs are running, the captain processes keep running on the Harbor. The Admiral marks the
Harbor disconnected and fails any `git`, `dock`, `file`, or `deferredLaunch` request still waiting for its reply. The Harbor app
reconnects every 3 seconds (more slowly after a refused handshake, see [Protocol version](#protocol-version)) and re-sends `handshake`; a close from an older, superseded socket does not disconnect the
newer link.

Job messages survive a drop. The Harbor keeps one job outbox for the life of the process: every `started`, `output`,
`activity`, `exited`, and job-scoped `error` carries a rising `outboxSequence`, and is kept until the Admiral
acknowledges it (`lastJobSequence` on `handshakeAck`, on heartbeat acks and, without heartbeats, on `jobAck`). After the next handshake the Harbor replays,
in order, everything not yet acknowledged; the Admiral drops duplicates per Harbor by sequence. The handshake carries a
`jobOutboxEpoch` that changes when the Harbor process restarts, which resets the sequence. A message counts in the
outbox of the link it arrived on: one that an earlier Harbor process sent, and that the Admiral finishes after the restarted
Harbor linked, is handled but neither acknowledged to the new process nor counted in its sequence. The outbox holds at most
20000 messages or 32 MiB; when full it drops the oldest `output` first and keeps `started` and `exited`. All of these
fields are optional, so an older Harbor or Admiral keeps the earlier behavior.

Confirmed results: an acknowledged sequence means that the Admiral handled every message up to it, and that the end of a
job among them is in its database. When the database refuses the end of a job, the Admiral does not acknowledge the
`exited`, does not complete the job, and closes the link; the Harbor reconnects and sends the `exited` again, also to an
Admiral that restarted meanwhile. How the acknowledgement travels depends on the link:

| Link | Acknowledged by | The Harbor keeps a sent message | Exit refused by the database |
|---|---|---|---|
| Heartbeats on | `heartbeatAck` | until acknowledged | sent again |
| Heartbeats off (`heartbeatIntervalMs` 0), `job-ack-v1` in the handshake and `jobAcks: true` in the answer (2.2.0) | `jobAck`, after each job message | until acknowledged | sent again |
| Heartbeats off and one side without `jobAck` | nothing | until it is written to the link | the Admiral keeps it in memory and writes it again until it is stored; lost when the Admiral restarts before that |
| A Harbor without `jobOutboxEpoch`, or an Admiral without `lastJobSequence` | nothing | until it is written to the link | as above |

"Sent again" holds while the Harbor process that sent the exit is the one linked. Once a restarted one has linked with another
`jobOutboxEpoch`, or with none, the outbox that held the exit is gone, and the Admiral keeps a refused exit as in the last two rows.

The Admiral logs a warning, "does not confirm results", for the last two kinds. It answers `jobAcks: true` to every Harbor
that advertises `job-ack-v1` and sends `jobOutboxEpoch`, and leaves the field out for any other. It sends `jobAck` only when
`jobAcks` was true and the Harbor does not send heartbeats: with heartbeats on, their answers go on carrying the sequence. A
Harbor that did not advertise the capability never receives a `jobAck`, since it may not know the message type.

```
Harbor  -> handshake    { heartbeatIntervalMs: 0, jobOutboxEpoch: "e1", capabilities: [ { name: "job-ack-v1", available: true } ] }
Admiral -> handshakeAck { accepted: true, lastJobSequence: 0, jobAcks: true }
Harbor  -> exited       { jobId, exitCode: 0, outboxSequence: 7 }
                                            (the Admiral stores the end of the job and completes it)
Admiral -> jobAck       { lastJobSequence: 7 }
                                            (the Harbor drops everything up to 7 from its outbox)
```

Reconciliation: the handshake lists the Harbor's running jobs (`liveJobIds`) and its `heartbeatIntervalMs`. A job the
Admiral tracks that has started but is missing from a handshake or heartbeat, and whose `exited` does not arrive within
20 seconds, is reported to its listener as failed; for a mission that is an interrupted exit, which redispatches it. The
`handshakeAck` carries `ownedJobIds`, and the Harbor stops any job it is running that the Admiral no longer owns (for
example a mission that was recovered while the laptop slept), so two agents never work in one dock.

Dead links: the Admiral closes a link silent for longer than max(45 seconds, 3x the Harbor's heartbeat interval), and
the Harbor ends a session on its side after the same gap once a heartbeat has been acknowledged, then reconnects. A
Harbor with heartbeats disabled is never swept.

### Optional storage inventory in heartbeats

Heartbeats may carry `storageReport`, a typed `StorageHostReport` using the protocol's camelCase JSON naming. The Harbor app collects its managed logs, job logs, docks, bare clones and explicitly mapped repositories on a background worker every five minutes. Heartbeat creation reads the last report without touching the filesystem. Heartbeats disabled means these reports are not delivered. Discovery search roots and external model/CLI caches are not recursively scanned. Older Harbors omit the field; older Admirals ignore it.

A report contains `measuredUtc`, `status`, `locations`, `volumes` and bounded warnings. Location detail uses logical file lengths and bounded largest-file lists, never file content. The Admiral accepts a report only on an authenticated linked Harbor, overrides its host identity with the link's Harbor ID, and bounds collection detail. The report is visible exclusively through the global administrator storage API, never through ordinary Harbor detail or metrics responses. Cached measurements survive a disconnect within the running Admiral process and become stale. Restarting the Admiral clears this cache.
