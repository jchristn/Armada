namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.Ask;
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// Runs an interactive chat turn with a captain by launching its agent runtime headlessly, the same
    /// way missions drive the CLI. Every runtime (Mux, Claude Code, Codex, Gemini,
    /// Cursor) is invoked through its <see cref="IAgentRuntime"/> adapter in a throwaway working directory;
    /// the agent's final response is read from the runtime's final-message artifact. With a
    /// <see cref="LaunchRouter"/>, a turn goes to a connected, eligible Harbor exactly as a mission would: the CLI runs
    /// on the Harbor host in a scratch directory the Harbor owns, its output and final message stream back over the
    /// link, and stopping the turn kills it there. There is no separate
    /// model-endpoint (PolyPrompt) path: Mux, like the others, is a CLI that runs headless.
    /// Streaming events of the direct chat endpoint go only to the caller's own sockets; conversations use
    /// <see cref="RunTurnAsync"/>, which takes a fully built prompt, a run token, and callbacks.
    /// </summary>
    public class CaptainChatService : IAskCaptainTurnRunner
    {
        #region Public-Members

        /// <summary>
        /// Routes each turn to a connected, eligible Harbor (the captain's CLI then runs on that machine and its output
        /// streams back over the link) or to the Admiral host, with the same policy missions use, including
        /// requireHarborForLaunch. Null runs every turn on the Admiral host.
        /// </summary>
        public CaptainLaunchRouter? LaunchRouter { get; set; } = null;

        /// <summary>
        /// Prepares an employee's turn for the secrets it was granted, or null: get_secret then gives a turn nothing.
        /// </summary>
        public TurnSecretDelivery? Secrets { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly AgentRuntimeFactory _RuntimeFactory;
        private readonly ArmadaWebSocketHub? _WebSocketHub;
        private readonly int _McpPort;
        private readonly string _McpHost;
        private readonly LoggingModule _Logging;
        private readonly string _Header = "[CaptainChatService] ";

        // A chat turn spawns a real agent process; bound how long we wait and how much stdout we retain.
        private const int _DefaultTimeoutMs = 300000;
        private const int _MaxOutputChars = 200000;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="runtimeFactory">Agent runtime factory used to launch the captain's CLI headlessly.</param>
        /// <param name="webSocketHub">WebSocket hub used to stream reply chunks live; may be null.</param>
        /// <param name="mcpPort">The port Armada's MCP server listens on, used to build the in-runtime MCP
        /// endpoint URL; a non-positive value disables MCP tool access.</param>
        /// <param name="logging">Logging module.</param>
        public CaptainChatService(DatabaseDriver database, AgentRuntimeFactory runtimeFactory, ArmadaWebSocketHub? webSocketHub, int mcpPort, LoggingModule logging)
            : this(database, runtimeFactory, webSocketHub, mcpPort, logging, Armada.Core.Services.ArmadaMcpConfigBuilder.DefaultHost)
        {
        }

        /// <summary>
        /// Instantiate with the host MCP clients must use to reach Armada's MCP listener.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="runtimeFactory">Agent runtime factory used to launch the captain's CLI headlessly.</param>
        /// <param name="webSocketHub">WebSocket hub used to stream reply chunks live; may be null.</param>
        /// <param name="mcpPort">The port Armada's MCP server listens on; a non-positive value disables MCP tool access.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="mcpHost">Host placed in generated MCP URLs (see
        /// <see cref="Armada.Core.Services.ArmadaMcpConfigBuilder.ClientHostFor"/>); null or empty means localhost.</param>
        public CaptainChatService(DatabaseDriver database, AgentRuntimeFactory runtimeFactory, ArmadaWebSocketHub? webSocketHub, int mcpPort, LoggingModule logging, string? mcpHost)
        {
            _McpHost = String.IsNullOrWhiteSpace(mcpHost) ? Armada.Core.Services.ArmadaMcpConfigBuilder.DefaultHost : mcpHost!;
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _RuntimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
            _WebSocketHub = webSocketHub;
            _McpPort = mcpPort > 0 ? mcpPort : 0;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Send one chat turn to a captain and return the reply plus per-turn metrics. The captain's runtime
        /// is launched headlessly in a temporary working directory; the reply is the runtime's final-message
        /// artifact (falling back to accumulated stdout).
        /// </summary>
        /// <param name="captainId">Captain identifier (cpt_ prefix).</param>
        /// <param name="request">The new message and prior conversation.</param>
        /// <param name="auth">Caller authentication context, used to scope which captain can be chatted with.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The assistant reply and its timing statistics.</returns>
        /// <exception cref="Armada.Core.Services.CollectionLimitExceededException">Thrown when the history holds more than CollectionLimits.MaxRequestItems messages.</exception>
        public async Task<CaptainChatResponse> ChatAsync(string captainId, CaptainChatRequest request, AuthContext auth, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(request.Message)) return Fail("A message is required.");
            Armada.Core.Services.CollectionBounds.Validate(request);

            // Scope the captain read so a caller can only chat with a captain they can see: a global admin any,
            // a tenant admin any in their tenant, a regular user only their own. Not-visible reads as not-found.
            Captain? captain = auth.IsAdmin
                ? await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false)
                : auth.IsTenantAdmin
                    ? await _Database.Captains.ReadAsync(auth.TenantId!, captainId, token).ConfigureAwait(false)
                    : await _Database.Captains.ReadAsync(auth.TenantId!, auth.UserId!, captainId, token).ConfigureAwait(false);
            if (captain == null) return Fail("Captain not found.");
            if (!captain.Active) return Fail("Captain is inactive. Enable Active before starting new work.");

            string prompt = BuildPrompt(captain, request, await Armada.Core.Services.Localization.PersonLocale.PromptLineForAsync(_Database, auth.UserId, token).ConfigureAwait(false));

            CaptainChatTurnOptions options = new CaptainChatTurnOptions();
            options.Captain = captain;
            options.Prompt = prompt;
            options.ShowThinking = request.ShowThinking;
            options.TenantId = captain.TenantId;
            options.TimeoutMs = _DefaultTimeoutMs;

            // Stream to the caller's own sockets only (never to other users or tenants).
            string? turnId = request.TurnId;
            if (!String.IsNullOrEmpty(turnId) && !String.IsNullOrEmpty(auth.TenantId) && !String.IsNullOrEmpty(auth.UserId))
            {
                string tenantId = auth.TenantId!;
                string userId = auth.UserId!;
                options.OnChunk = delta => SendToCaller(tenantId, userId, "conversation.chunk", new { turnId, delta });
                options.OnThinking = delta => SendToCaller(tenantId, userId, "conversation.thinking", new { turnId, delta });
                options.OnTool = activity => SendToCaller(tenantId, userId, "conversation.tool", new { turnId, phase = activity.Phase, id = activity.Id, name = activity.Name, arguments = activity.Arguments, ok = activity.Ok, elapsedMs = activity.ElapsedMs, result = activity.Result, permissionDenied = activity.PermissionDenied });
            }

            CaptainChatTurnResult result = await RunCoreAsync(options, false, token).ConfigureAwait(false);
            return result.Response;
        }

        /// <inheritdoc />
        public async Task<CaptainChatTurnResult> RunTurnAsync(CaptainChatTurnOptions options, CancellationToken token = default)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (String.IsNullOrWhiteSpace(options.Prompt)) return new CaptainChatTurnResult { Response = Fail("A prompt is required.") };
            return await RunCoreAsync(options, true, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // A conversation is the work of its employee, started by what opened its lineage; a chat with one captain has no employee.
        private async Task<WorkAttribution> ChatAttributionAsync(CaptainChatTurnOptions options, Captain captain, RunToken? run, CancellationToken token)
        {
            Employee? employee = String.IsNullOrEmpty(options.EmployeeId) ? null : await _Database.Employees.ReadAsync(options.EmployeeId, token).ConfigureAwait(false);
            Lineage? lineage = String.IsNullOrEmpty(options.LineageId) ? null : await _Database.Lineages.ReadAsync(options.LineageId, token).ConfigureAwait(false);
            WorkAttribution attribution = await EmployeeAttribution.OfAsync(_Database, employee, EmployeeAttribution.TriggerOf(lineage?.RootKind), lineage?.Id, token).ConfigureAwait(false);
            attribution.LoginId = captain.LoginId;
            attribution.ObjectiveId = lineage?.RootKind == LineageRootKindEnum.Objective ? lineage.RootReference : null;
            attribution.Duty = employee == null ? null : DutyEnum.General;

            // A consult costs the lineage and the organization that asked, not the ones of the employee that answers.
            Consult? consult = run?.TurnId == null ? null : await _Database.Consults.FindByTurnAsync(run.TurnId, token).ConfigureAwait(false);
            if (consult == null) return attribution;
            attribution.RevisionId = consult.RevisionId;
            attribution.ExecutiveId = consult.ExecutiveId;
            attribution.LineageId = consult.LineageId;
            attribution.ObjectiveId = consult.ObjectiveId;
            attribution.TriggerKind = WorkTriggerKindEnum.Employee;
            return attribution;
        }

        private async Task<string> AppendHarborContextAsync(string prompt, Func<string, CancellationToken, Task<string?>> context, string harborId, string captainId, CancellationToken token)
        {
            try
            {
                string? extra = await context(harborId, token).ConfigureAwait(false);
                return String.IsNullOrWhiteSpace(extra) ? prompt : prompt + "\n\n" + extra!.Trim() + "\n";
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not build the Harbor context of a chat turn for captain " + captainId + ": " + ex.Message);
                return prompt;
            }
        }

        /// <summary>
        /// Run one headless turn. When <paramref name="scopedMcp"/> is true and a session token is supplied, the captain's
        /// Armada MCP connection is bound to that token: ApiEndpoint captains through ARMADA_MCP_URL/ARMADA_MCP_TOKEN, and
        /// every CLI runtime through the per-launch override built by CaptainThreadMcpPlanner (an X-Token header that
        /// keeps the CLI's own login and configuration directory in place).
        /// </summary>
        private async Task<CaptainChatTurnResult> RunCoreAsync(CaptainChatTurnOptions options, bool scopedMcp, CancellationToken token)
        {
            Captain captain = options.Captain;
            string captainId = captain.Id;
            string prompt = options.Prompt;
            bool showThinking = options.ShowThinking;
            ToolCallCollector toolCalls = new ToolCallCollector();
            // Each line is already free of delivered secrets, but a value can be spread over several deltas.
            SecretStreamRedactor chunkGuard = new SecretStreamRedactor();
            SecretStreamRedactor thinkingGuard = new SecretStreamRedactor();
            Action<string> emitChunk = delta => { if (!String.IsNullOrEmpty(delta)) PassOn(chunkGuard, delta, options.OnChunk); };
            Action<string> emitThinking = delta => { if (!String.IsNullOrEmpty(delta)) PassOn(thinkingGuard, delta, options.OnThinking); };
            Action<CaptainToolActivity> emitTool = activity =>
            {
                toolCalls.Observe(activity);
                // A tool server's output never passes through Armada, so the harness's report is the only count of its calls.
                if (activity.Ok.HasValue && Armada.Core.Services.ToolServerTelemetry.IsToolServerTool(activity.Name))
                    Armada.Core.Services.ToolServerTelemetry.RecordCall(Armada.Core.Services.ToolServerTelemetry.ToolServerSource, activity.Ok.Value);
                try { options.OnTool?.Invoke(activity); } catch { }
            };

            // The captain's spans and the log lines below belong to the turn that its run token was minted for.
            RunToken? run = String.IsNullOrEmpty(options.McpSessionToken) ? null : await _Database.RunTokens.ReadByHashAsync(CredentialTokens.Hash(options.McpSessionToken), token).ConfigureAwait(false);
            using IDisposable logScope = RunLogScope.Push(new RunWork { LineageId = run?.LineageId, EmployeeId = run?.EmployeeId, TurnId = run?.TurnId, Duty = DutyEnum.Converse });
            Activity? turnSpan = HeldSpans.Find(run?.TurnId);
            if (turnSpan != null) Activity.Current = turnSpan;

            // A turn in a harness session keeps one scratch directory for the session: Claude Code finds a session by the
            // directory it ran in.
            string workingDirectory = Path.Combine(Path.GetTempPath(), "armada-chat-" + (Guid.TryParse(options.SessionId, out Guid session) ? session.ToString("N") : Guid.NewGuid().ToString("N")));
            string finalMessageFilePath = Path.Combine(workingDirectory, "reply.txt");

            // Where the conversation asked to run: a pinned Harbor (the turn runs there or fails) and a folder on the
            // machine that runs it. Without either, the turn runs in the scratch directory above as before.
            string? pinnedHarborId = String.IsNullOrWhiteSpace(options.HarborId) ? null : options.HarborId!.Trim();
            string? requestedDirectory = String.IsNullOrWhiteSpace(options.WorkingDirectory) ? null : options.WorkingDirectory!.Trim();

            IAgentRuntime? runtime = null;
            RemoteAgentRuntime? remoteRuntime = null;
            IAsyncDisposable? secrets = null;
            int processId = -1;

            try
            {
                // Holds the final-message artifact. A turn on the Admiral host also runs here; a turn on a Harbor runs in
                // a scratch directory the Harbor creates on its own host, and its final message is written back here.
                Directory.CreateDirectory(workingDirectory);

                try
                {
                    if (LaunchRouter != null)
                    {
                        CaptainLaunchContext launch = new CaptainLaunchContext(captain, "chat turn")
                        {
                            Kind = options.HarborJobKind,
                            Display = options.Display,
                            TenantId = options.TenantId ?? captain.TenantId,
                            UserId = options.UserId,
                            PinnedHarborId = pinnedHarborId,
                            // A named folder must exist on the Harbor host: a missing one fails the turn instead of
                            // silently running in a Harbor scratch folder.
                            AllowScratchWorkingDirectory = requestedDirectory == null
                        };
                        CaptainLaunchTarget target = await LaunchRouter.SelectAsync(launch, token).ConfigureAwait(false);
                        runtime = target.Runtime;
                        remoteRuntime = runtime as RemoteAgentRuntime;

                        // A pinned turn runs on its Harbor or not at all. The router falls back to the Admiral host when
                        // the pinned Harbor is not connected (unless Harbor execution is required), so refuse that here.
                        if (pinnedHarborId != null && (remoteRuntime == null || !String.Equals(remoteRuntime.HarborId, pinnedHarborId, StringComparison.Ordinal)))
                        {
                            _Logging.Warn(_Header + "chat turn for captain " + captainId + " is pinned to Harbor " + pinnedHarborId + " but was routed elsewhere (" + target.Reason + "); not running it");
                            return Failed(DescribePinnedHarborUnavailable(options, pinnedHarborId, captain, target.WaitedForHarbor), CaptainChatErrorCodeEnum.HarborRequired);
                        }

                        if (remoteRuntime != null && requestedDirectory != null) remoteRuntime.UseScratchWorkingDirectory = false;
                        if (remoteRuntime != null && run != null) await HarborLaunchOrigin.ApplyAsync(_Database, remoteRuntime, run, _Logging, token).ConfigureAwait(false);
                        if (options.DescribeRunLocation)
                            prompt = AppendRunLocation(prompt, DescribeRunLocation(options, remoteRuntime, requestedDirectory));
                        if (remoteRuntime != null && options.HarborContext != null)
                            prompt = await AppendHarborContextAsync(prompt, options.HarborContext, remoteRuntime.HarborId, captainId, token).ConfigureAwait(false);
                    }
                    else
                    {
                        if (pinnedHarborId != null)
                            return Failed(DescribePinnedHarborUnavailable(options, pinnedHarborId, captain), CaptainChatErrorCodeEnum.HarborRequired);
                        runtime = _RuntimeFactory.Create(captain.Runtime);
                        if (options.DescribeRunLocation)
                            prompt = AppendRunLocation(prompt, DescribeRunLocation(options, null, requestedDirectory));
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception e)
                {
                    if (pinnedHarborId != null && e is Armada.Core.Services.HarborLaunchUnavailableException refused)
                        return Failed(DescribePinnedHarborUnavailable(options, pinnedHarborId, captain, refused.WaitedForHarbor), CaptainChatErrorCodeEnum.HarborRequired);
                    if (CaptainLaunchRouter.TryDescribeFailure(e, out string described, out CaptainChatErrorCodeEnum code))
                        return Failed(described, code);
                    return Failed("This captain's runtime (" + captain.Runtime + ") could not be launched for chat: " + e.Message);
                }

                // A turn on the Admiral host runs in the conversation's folder when it names one (~ is this host's home
                // directory), which must exist; the final-message artifact stays in the scratch directory either way.
                string localDirectory = workingDirectory;
                if (remoteRuntime == null && requestedDirectory != null)
                {
                    string expanded = Armada.Core.Hosting.HomePath.Expand(requestedDirectory) ?? requestedDirectory;
                    if (!Directory.Exists(expanded))
                        return Failed("The working directory '" + expanded + "' does not exist on the Armada server's machine, where this conversation runs. "
                            + "Create it there, change the conversation's working directory, or set a Harbor to run on your own machine.");
                    localDirectory = expanded;
                }

                if (options.ReadOnly)
                {
                    try { AgentLaunchPlanStarter.RequireReadOnly(runtime); }
                    catch (NotSupportedException e) { return Failed(e.Message); }
                }

                // A conversation runs as its employee. A chat with one captain has no token, and its tools are not counted.
                long listTokens = !scopedMcp || run == null ? 0 : options.ReadOnly ? ToolOffers.ContributorTokens : await ListTokensAsync(run.EmployeeId, token).ConfigureAwait(false);
                string? tooSmall = await new ModelWindowReader(_Database, _Logging).RefusalAsync(captain, runtime, prompt, listTokens, token).ConfigureAwait(false);
                if (tooSmall != null) return Failed(tooSmall, CaptainChatErrorCodeEnum.ContextWindowTooSmall);

                // Claude Code streams token-by-token only in streaming-JSON mode; enable it for chat so the
                // reply renders incrementally and we can read a clean final message + metrics from the
                // terminal "result" event instead of scraping human-readable --print output.
                // Codex likewise runs 'codex exec --json' so its items (reply, reasoning, tool calls) and the turn's token
                // usage arrive as typed events. On a Harbor both ride the launch's StreamJsonOutput flag.
                if (runtime is ClaudeCodeRuntime claudeRuntime)
                {
                    claudeRuntime.StreamJsonOutput = true;
                }
                else if (runtime is CodexRuntime codexRuntime)
                {
                    codexRuntime.JsonOutput = true;
                }
                else if (remoteRuntime != null)
                {
                    remoteRuntime.StreamJsonOutput = true;
                }

                TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
                object outputLock = new object();
                StringBuilder output = new StringBuilder();
                StringBuilder thinking = new StringBuilder();
                // Per-turn telemetry (time to first output and first text, total time, the usage and cost the runtime
                // reports), recorded from the captain's own output as it arrives, on the monotonic clock: a wall-clock
                // difference grows by however long the host slept during the turn (or goes negative on a backward NTP
                // step). A turn on a Harbor streams the same lines back over the link, so it is recorded the same way.
                Armada.Core.Services.ChatTurnTelemetryRecorder telemetry = new Armada.Core.Services.ChatTurnTelemetryRecorder();

                bool isMux = captain.Runtime == AgentRuntimeEnum.Mux;
                bool isOpenCode = captain.Runtime == AgentRuntimeEnum.OpenCode;
                bool isPi = captain.Runtime == AgentRuntimeEnum.Pi;
                bool isAntigravity = captain.Runtime == AgentRuntimeEnum.Antigravity;
                bool isClaude = captain.Runtime == AgentRuntimeEnum.ClaudeCode;
                bool isCodex = captain.Runtime == AgentRuntimeEnum.Codex;
                string? reportedModel = null;
                string? claudeFinalReply = null;
                string? openCodeProviderFailure = null;

                // The in-process (ApiEndpoint) runtime reports tool activity on a typed channel; its stdout carries only the
                // model's reply text, so reply text can never spoof a tool card and no diagnostic line leaks into the answer.
                if (runtime is ApiAgentRuntime apiRuntime)
                {
                    apiRuntime.OnToolEvent += (pid, toolEvent) => { telemetry.MarkOutput(); emitTool(new CaptainToolActivity
                    {
                        Phase = toolEvent.Phase == ApiRuntimeToolPhaseEnum.Completed ? "completed" : "started",
                        Id = toolEvent.Id,
                        Name = toolEvent.Name,
                        Arguments = toolEvent.Arguments,
                        Ok = toolEvent.Ok,
                        ElapsedMs = toolEvent.ElapsedMs,
                        Result = toolEvent.Result,
                        PermissionDenied = toolEvent.PermissionDenied
                    }); };
                }

                // CLI tool permissions for the in-process (API-endpoint) runtime: its built-in shell tool is gated here,
                // whether or not the turn has a scoped MCP token.
                if (runtime is ApiAgentRuntime gatedRuntime && options.CliPermissionPolicy.HasValue)
                    CliPermissionLaunch.Apply(gatedRuntime, options.CliPermissionPolicy.Value, options.PermissionPromptTimeoutSeconds ?? 600, options.PermissionPrompt);

                runtime.OnStdoutReceived += (pid, line) =>
                {
                    if (isClaude)
                    {
                        // Claude Code streaming-JSON: each stdout line is one typed event. Incremental text deltas stream
                        // the reply token-by-token; the terminal "result" event carries the authoritative final message
                        // and metrics. Non-event lines are ignored.
                        if (!ClaudeStreamLine.TryParse(line, out ClaudeStreamLine? claudeEvent) || claudeEvent == null)
                        {
                            // A Harbor that predates streaming-JSON launches runs Claude Code in --print text mode: keep
                            // its plain reply lines instead of dropping them.
                            if (remoteRuntime != null && !String.IsNullOrEmpty(line) && !line.TrimStart().StartsWith("{", StringComparison.Ordinal))
                            {
                                telemetry.ObservePlainText(line);
                                lock (outputLock)
                                {
                                    if (output.Length < _MaxOutputChars) output.Append(line).Append('\n');
                                }
                                emitChunk(line + "\n");
                            }
                            return;
                        }

                        telemetry.ObserveClaude(claudeEvent);
                        string? deltaText = claudeEvent.TextDelta;
                        if (!String.IsNullOrEmpty(deltaText))
                        {
                            lock (outputLock)
                            {
                                if (output.Length < _MaxOutputChars) output.Append(deltaText);
                            }
                            emitChunk(deltaText!);
                        }
                        else if (claudeEvent.Type == ClaudeStreamLine.TypeAssistant || claudeEvent.Type == ClaudeStreamLine.TypeUser)
                        {
                            ObserveClaudeToolBlocks(claudeEvent, toolCalls, emitTool);
                        }

                        if (claudeEvent.Type == ClaudeStreamLine.TypeAssistant && !String.IsNullOrEmpty(claudeEvent.Message?.Model))
                        {
                            lock (outputLock) reportedModel = claudeEvent.Message!.Model;
                        }
                        else if (claudeEvent.Type == ClaudeStreamLine.TypeResult)
                        {
                            // Typed permission denials: mark the refused calls so the transcript can explain the policy.
                            if (claudeEvent.PermissionDenials != null)
                            {
                                foreach (ClaudePermissionDenial denial in claudeEvent.PermissionDenials)
                                {
                                    if (denial == null || String.IsNullOrEmpty(denial.ToolUseId)) continue;
                                    emitTool(new CaptainToolActivity
                                    {
                                        Phase = "completed",
                                        Id = denial.ToolUseId,
                                        Name = denial.ToolName ?? toolCalls.NameOf(denial.ToolUseId),
                                        Ok = false,
                                        PermissionDenied = true
                                    });
                                }
                            }

                            lock (outputLock)
                            {
                                if (claudeEvent.Result != null) claudeFinalReply = claudeEvent.Result;
                            }
                        }

                        return;
                    }

                    if (isMux && MuxProtocolEvent.TryParse(line, out MuxProtocolEvent? muxEvent) && muxEvent != null)
                    {
                        // Telemetry and live text from the typed Mux event. The final reply still comes from the
                        // final-message artifact; assistant_text carries the streamed deltas.
                        telemetry.ObserveMux(muxEvent);
                        string? deltaText = null;
                        lock (outputLock)
                        {
                            if (!String.IsNullOrEmpty(muxEvent.Model)) reportedModel = muxEvent.Model;
                            if (muxEvent.EventType == MuxProtocolEvent.AssistantText)
                            {
                                deltaText = muxEvent.Text;
                                // Accumulate streamed assistant text so a reply survives even if the final-message
                                // artifact (reply.txt) is not written.
                                if (!String.IsNullOrEmpty(deltaText) && output.Length < _MaxOutputChars)
                                    output.Append(deltaText);
                            }
                        }

                        // When --show-thinking is active, Mux streams the model's reasoning as assistant_thinking events
                        // on a separate channel from the answer.
                        string? thinkingDelta = null;
                        if (muxEvent.EventType == MuxProtocolEvent.AssistantThinking && !String.IsNullOrEmpty(muxEvent.Text))
                        {
                            thinkingDelta = muxEvent.Text;
                            lock (outputLock)
                            {
                                if (thinking.Length < _MaxOutputChars) thinking.Append(thinkingDelta);
                            }
                        }

                        if (!String.IsNullOrEmpty(deltaText)) emitChunk(deltaText!);
                        if (!String.IsNullOrEmpty(thinkingDelta)) emitThinking(thinkingDelta!);

                        // Surface tool activity to the chat UI: when a tool call is proposed and when it completes (with
                        // success/failure, runtime, and result for inspection).
                        if (muxEvent.EventType == MuxProtocolEvent.ToolCallProposed && muxEvent.ToolCall != null)
                        {
                            emitTool(new CaptainToolActivity { Phase = "started", Id = muxEvent.ToolCall.Id, Name = muxEvent.ToolCall.Name, Arguments = Truncate(muxEvent.ToolCall.Arguments, 4000) });
                        }
                        else if (muxEvent.EventType == MuxProtocolEvent.ToolCallCompleted)
                        {
                            bool? ok = muxEvent.Result?.Success;
                            string? resultJson = muxEvent.Result == null
                                ? null
                                : Truncate(muxEvent.Result.Content ?? JsonSerializer.Serialize(muxEvent.Result), 16000);
                            emitTool(new CaptainToolActivity { Phase = "completed", Id = muxEvent.ToolCallId, Name = muxEvent.ToolName, Ok = ok, ElapsedMs = muxEvent.ElapsedMs, Result = resultJson });
                        }

                        return;
                    }

                    if (isOpenCode && OpenCodeStreamEvent.TryParse(line, out OpenCodeStreamEvent? openCodeEvent) && openCodeEvent != null)
                    {
                        // OpenCode --format json streams typed events with a nested part. Surface assistant text and
                        // tool-call chips; the raw JSON envelope never leaks.
                        telemetry.ObserveOpenCode(openCodeEvent);
                        string? providerFailure = openCodeEvent.DescribeProviderFailure();
                        if (providerFailure != null)
                        {
                            lock (outputLock) openCodeProviderFailure = providerFailure;
                            return;
                        }

                        OpenCodePart? part = openCodeEvent.Part;
                        if (openCodeEvent.Type == OpenCodeStreamEvent.TypeText)
                        {
                            string? deltaText = openCodeEvent.AssistantText;
                            if (!String.IsNullOrEmpty(deltaText))
                            {
                                lock (outputLock)
                                {
                                    if (output.Length < _MaxOutputChars) output.Append(deltaText);
                                }
                                emitChunk(deltaText!);
                            }
                        }
                        else if (openCodeEvent.Type == OpenCodeStreamEvent.TypeReasoning)
                        {
                            // OpenCode --thinking streams reasoning on a separate channel; surface it as thinking (never
                            // as reply text).
                            string? thinkingDelta = part?.Text;
                            if (!String.IsNullOrEmpty(thinkingDelta) && showThinking)
                            {
                                lock (outputLock)
                                {
                                    if (thinking.Length < _MaxOutputChars) thinking.Append(thinkingDelta);
                                }
                                emitThinking(thinkingDelta!);
                            }
                        }
                        else if (openCodeEvent.Type == OpenCodeStreamEvent.TypeToolUse && part != null)
                        {
                            OpenCodeToolState? state = part.State;
                            string? status = state?.Status;
                            bool failed = String.Equals(status, "error", StringComparison.Ordinal);
                            bool completed = failed || String.Equals(status, "completed", StringComparison.Ordinal);
                            bool? ok = failed ? false : (state?.Metadata?.Exit.HasValue == true ? state.Metadata.Exit.Value == 0 : (bool?)null);
                            string? resultText = failed ? (state?.Error ?? state?.Output) : state?.Output;
                            emitTool(new CaptainToolActivity
                            {
                                Phase = completed ? "completed" : "started",
                                Id = part.CallId,
                                Name = part.Tool,
                                Arguments = Truncate(state?.Input, 4000),
                                Ok = ok,
                                Result = Truncate(resultText, 16000)
                            });
                        }

                        return;
                    }

                    if (isPi && PiStreamEvent.TryParse(line, out PiStreamEvent? piEvent) && piEvent != null)
                    {
                        // pi --mode json: text deltas are reply text, thinking deltas are thinking, and tool executions
                        // become tool-call chips (with pi's own durationMs). The raw JSON envelope never leaks.
                        telemetry.ObservePi(piEvent);
                        PiMessage? assistantEnd = piEvent.AssistantMessageEnd;
                        if (assistantEnd != null)
                        {
                            lock (outputLock)
                            {
                                string? model = assistantEnd.ResponseModel ?? assistantEnd.Model;
                                if (!String.IsNullOrWhiteSpace(model)) reportedModel = model;
                            }
                        }

                        string? deltaText = piEvent.TextDelta;
                        if (!String.IsNullOrEmpty(deltaText))
                        {
                            lock (outputLock)
                            {
                                if (output.Length < _MaxOutputChars) output.Append(deltaText);
                            }
                            emitChunk(deltaText!);
                        }

                        string? thinkingDelta = piEvent.ThinkingDelta;
                        if (!String.IsNullOrEmpty(thinkingDelta) && showThinking)
                        {
                            lock (outputLock)
                            {
                                if (thinking.Length < _MaxOutputChars) thinking.Append(thinkingDelta);
                            }
                            emitThinking(thinkingDelta!);
                        }

                        if (piEvent.Type == PiStreamEvent.TypeToolExecutionStart)
                        {
                            emitTool(new CaptainToolActivity { Phase = "started", Id = piEvent.ToolCallId, Name = piEvent.ToolName, Arguments = Truncate(piEvent.Args, 4000) });
                        }
                        else if (piEvent.Type == PiStreamEvent.TypeToolExecutionEnd)
                        {
                            emitTool(new CaptainToolActivity
                            {
                                Phase = "completed",
                                Id = piEvent.ToolCallId,
                                Name = piEvent.ToolName,
                                Ok = piEvent.IsError.HasValue ? !piEvent.IsError.Value : (bool?)null,
                                ElapsedMs = piEvent.DurationMs,
                                Result = Truncate(PiToolResult.TextOf(piEvent.Result), 16000)
                            });
                        }

                        return;
                    }

                    if (isAntigravity && AntigravityRuntime.IsProtocolEventLine(line))
                    {
                        // agy stream-json: agent_response text deltas are reply text; init, tool steps and the result
                        // record (which repeats the reply) are not shown, so the raw JSON envelope never leaks.
                        telemetry.ObserveLine(captain.Runtime, line);
                        lock (outputLock) reportedModel = telemetry.Model;
                        string? antigravityText = AntigravityRuntime.TryExtractAssistantText(line);
                        if (!String.IsNullOrEmpty(antigravityText))
                        {
                            lock (outputLock)
                            {
                                if (output.Length < _MaxOutputChars) output.Append(antigravityText);
                            }
                            emitChunk(antigravityText!);
                        }

                        return;
                    }

                    if (isCodex && CodexStreamEvent.TryParse(line, out CodexStreamEvent? codexEvent) && codexEvent != null)
                    {
                        // codex exec --json: a completed agent message is reply text, reasoning is thinking, and command
                        // and MCP tool items become tool-call chips. The raw JSON envelope never leaks into the reply.
                        telemetry.ObserveCodex(codexEvent);
                        ObserveCodexItem(codexEvent, showThinking, outputLock, output, thinking, emitChunk, emitThinking, emitTool);
                        return;
                    }

                    telemetry.ObservePlainText(line);
                    lock (outputLock)
                    {
                        if (output.Length < _MaxOutputChars)
                        {
                            output.Append(line);
                            output.Append('\n');
                        }
                    }
                    emitChunk(line + "\n");
                };
                runtime.OnProcessExited += (pid, code) => exitSource.TrySetResult(code);

                // Why a turn failed: the harness's own error (a Mux error event, a Codex error) or its last readable lines,
                // so a failure says more than its exit code. Every stdout and stderr line arrives here, local or on a Harbor.
                Armada.Core.Services.CaptainFailureReason failureReason = new Armada.Core.Services.CaptainFailureReason();
                runtime.OnOutputReceived += (pid, line) => failureReason.Observe(line);

                // Bind the captain's Armada MCP connection to the supplied session token. ApiEndpoint captains read the
                // endpoint and token from the environment. A CLI runtime gets a configuration of its own that leaves the CLI's
                // login in place. A turn with no token (captain chat) is isolated too: it has no Armada tools, and it never
                // sees the entry the person installed in that CLI.
                Dictionary<string, string>? environment = null;
                bool sessionApplied = false;
                if (runtime is BaseAgentRuntime localRuntime)
                {
                    localRuntime.McpHost = _McpHost;
                    if (remoteRuntime == null && runtime.SupportsResume && !String.IsNullOrEmpty(options.SessionId))
                    {
                        localRuntime.SessionId = options.SessionId;
                        localRuntime.ResumeSession = options.ResumeSession;
                        sessionApplied = true;
                    }
                }

                // A turn that only carries what is new must continue its session; one that cannot is run fresh by the caller.
                if (options.ResumeSession && !sessionApplied) return new CaptainChatTurnResult { Response = Fail("The harness session cannot be continued here."), SessionUnavailable = true };
                if (remoteRuntime != null)
                {
                    // On a Harbor the captain reaches Armada's MCP server at the URL the Admiral advertised in the
                    // handshake (harbor.advertisedMcpBaseUrl); the Harbor binds the turn's token to it, as for missions.
                    if (scopedMcp
                        && !String.IsNullOrEmpty(options.McpSessionToken)
                        && Armada.Core.Services.CaptainThreadMcpPlanner.SupportsApprovalGating(captain.Runtime))
                    {
                        remoteRuntime.McpSessionToken = options.McpSessionToken;

                        // AG-6.28: an employee's turn gets the tool servers that may run on this Harbor. None that needs a secret.
                        if (LaunchRouter != null && LaunchRouter.HarborSupports(remoteRuntime.HarborId, Armada.Core.Harbor.HarborCapabilityFlags.ToolServers))
                        {
                            Armada.Core.Models.ToolServerLaunchSet remoteServers = await Armada.Core.Services.ToolServerLaunchPlanner.PlanAsync(_Database, options.TenantId, options.EmployeeId,
                                remoteRuntime.HarborId, captain.Runtime, false, token: token).ConfigureAwait(false);
                            remoteRuntime.ToolServers = remoteServers.Entries;
                            string remoteSection = Armada.Core.Services.ToolServerLaunchPlanner.PromptSection(remoteServers.Entries);
                            if (remoteSection.Length > 0) prompt += "\n\n" + remoteSection;
                        }
                    }

                    // API-endpoint Harbors require an explicit policy; omitted values fail closed there.
                    // Approval still needs the scoped prompt bridge checked below.
                    CliPermissionLaunch.Apply(remoteRuntime,
                        options.CliPermissionPolicy == CliPermissionPolicyEnum.Bypass ? CliPermissionPolicyEnum.Bypass : CliPermissionPolicyEnum.Refuse,
                        options.PermissionPromptTimeoutSeconds ?? 600);

                    // ApproveInArmada on a Harbor: a Harbor that advertises the prompt capability for the runtime points the
                    // CLI's permission prompts at Armada over the turn's run token. Otherwise it runs as Refuse there (the
                    // launched captain's auto-approve is already off for anything but Bypass).
                    if (options.CliPermissionPolicy == CliPermissionPolicyEnum.ApproveInArmada)
                    {
                        if (!String.IsNullOrEmpty(remoteRuntime.McpSessionToken) && LaunchRouter != null && LaunchRouter.HarborCanPrompt(remoteRuntime.HarborId, captain.Runtime))
                        {
                            CliPermissionLaunch.Apply(remoteRuntime, CliPermissionPolicyEnum.ApproveInArmada, options.PermissionPromptTimeoutSeconds ?? 600);
                        }
                        else
                        {
                            _Logging.Info(_Header + "chat turn for captain " + captainId + " runs on Harbor " + remoteRuntime.HarborId + ": ApproveInArmada runs as Refuse there (the Harbor cannot send " + captain.Runtime + " permission prompts, or the turn has no scoped token)");
                        }
                    }
                }
                else if (!String.IsNullOrEmpty(options.McpSessionToken) && _McpPort > 0)
                {
                    if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                    {
                        // Use the same MCP URL captains' generated configs target (http://<host>:<port>/mcp). The MCP
                        // listener binds to the configured hostname (default "localhost") and only answers requests whose
                        // Host matches it, so the host comes from ArmadaMcpConfigBuilder.ClientHostFor of that hostname.
                        environment = new Dictionary<string, string>
                        {
                            ["ARMADA_MCP_URL"] = Armada.Core.Services.ArmadaMcpConfigBuilder.GetMcpUrl(_McpPort, _McpHost),
                            ["ARMADA_MCP_TOKEN"] = options.McpSessionToken!
                        };
                    }
                    else if (scopedMcp
                        && runtime is BaseAgentRuntime scopedRuntime
                        && Armada.Core.Services.CaptainThreadMcpPlanner.SupportsApprovalGating(captain.Runtime))
                    {
                        scopedRuntime.McpSessionToken = options.McpSessionToken;

                        // ApproveInArmada: Claude Code sends permission prompts to Armada's prompt tool on the scoped
                        // "armada" server bound to this session's token.
                        if (options.CliPermissionPolicy.HasValue)
                            CliPermissionLaunch.Apply(runtime, options.CliPermissionPolicy.Value, options.PermissionPromptTimeoutSeconds ?? 600);

                        // AG-6.10: an employee's turn gets its tool servers, and its prompt names each as untrusted.
                        Armada.Core.Models.ToolServerLaunchSet toolServers = await Armada.Core.Services.ToolServerLaunchPlanner.PlanAsync(_Database, options.TenantId, options.EmployeeId,
                            Armada.Core.Models.ToolServer.AdmiralHost, captain.Runtime, false, token: token).ConfigureAwait(false);
                        scopedRuntime.ToolServers = toolServers.Entries;
                        string toolSection = Armada.Core.Services.ToolServerLaunchPlanner.PromptSection(toolServers.Entries);
                        if (toolSection.Length > 0) prompt += "\n\n" + toolSection;
                    }
                }

                string? traceParent = turnSpan?.Id ?? LineageTrace.TraceParentOf(run?.LineageId);
                if (traceParent != null)
                {
                    environment ??= new Dictionary<string, string>();
                    environment[LineageTrace.TraceParentVariable] = traceParent;
                }

                try
                {
                    Armada.Core.Services.CaptainEligibility.RequireActive(await _Database.Captains.ReadAsync(captain.Id).ConfigureAwait(false) ?? captain);
                    await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, token).ConfigureAwait(false);
                    if (Secrets != null) secrets = await Secrets.PrepareAsync(run, runtime, token).ConfigureAwait(false);
                    processId = await runtime.StartAsync(
                        remoteRuntime != null ? (requestedDirectory ?? String.Empty) : localDirectory,
                        prompt,
                        environment: environment,
                        finalMessageFilePath: finalMessageFilePath,
                        model: captain.Model,
                        captain: captain,
                        isolateLaunch: true,
                        mcpPort: _McpPort,
                        showThinking: showThinking,
                        token: token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception startFailure) when (CaptainLaunchRouter.TryDescribeFailure(startFailure, out string startMessage, out CaptainChatErrorCodeEnum startCode))
                {
                    _Logging.Warn(_Header + "chat turn for captain " + captainId + " could not start: " + startFailure.Message);
                    return Failed(startMessage, startCode);
                }

                using (CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    timeoutCts.CancelAfter(options.TimeoutMs);

                    Task finished = await Task.WhenAny(
                        exitSource.Task,
                        Task.Delay(Timeout.Infinite, timeoutCts.Token)).ConfigureAwait(false);

                    if (finished != exitSource.Task)
                    {
                        try { await runtime.StopAsync(processId, CancellationToken.None).ConfigureAwait(false); }
                        catch { }

                        if (token.IsCancellationRequested) throw new OperationCanceledException(token);
                        return TimedOut(options.TimeoutMs, telemetry, toolCalls);
                    }
                }

                int? exitCode = await exitSource.Task.ConfigureAwait(false);
                PassOn(chunkGuard, null, options.OnChunk);
                PassOn(thinkingGuard, null, options.OnThinking);

                string? recordedFailure;
                lock (outputLock) recordedFailure = openCodeProviderFailure;
                if (!String.IsNullOrWhiteSpace(recordedFailure))
                    return Failed(recordedFailure!);

                string reply = String.Empty;
                try
                {
                    if (File.Exists(finalMessageFilePath))
                    {
                        string artifact = await File.ReadAllTextAsync(finalMessageFilePath).ConfigureAwait(false);
                        if (!String.IsNullOrWhiteSpace(artifact)) reply = artifact.Trim();
                    }
                }
                catch { }

                if (String.IsNullOrWhiteSpace(reply))
                {
                    // Prefer Claude's authoritative streaming-JSON "result" text; otherwise fall back to the
                    // accumulated streamed output (concatenated deltas for Claude, raw stdout for others).
                    lock (outputLock)
                        reply = (!String.IsNullOrWhiteSpace(claudeFinalReply) ? claudeFinalReply! : output.ToString()).Trim();
                }

                if (String.IsNullOrWhiteSpace(reply))
                {
                    string noReply = exitCode.HasValue && exitCode.Value != 0
                        ? "The captain exited with code " + exitCode.Value + " before producing a response."
                        : "The captain produced no response.";
                    string? why = failureReason.Reason;
                    if (why != null) _Logging.Warn(_Header + "chat turn for captain " + captainId + " (" + captain.Runtime + ") failed: " + why);
                    return Failed(Armada.Core.Services.CaptainFailureReason.Append(noReply, why));
                }

                reply = DeliveredSecrets.Redact(reply);

                // For non-Mux runtimes, lift the prompt-instructed <thinking> block out of the reply so it
                // renders in the collapsible thinking section instead of inline with the final answer.
                if (showThinking && !isMux)
                {
                    string extractedThinking = ExtractAndStripThinking(ref reply);
                    if (!String.IsNullOrEmpty(extractedThinking))
                    {
                        lock (outputLock)
                        {
                            thinking.Clear();
                            thinking.Append(extractedThinking);
                        }
                    }
                }

                // All timing is on the recorder's one monotonic base, so time to first token never exceeds the total
                // and streaming always resolves. Real token counts come only from a runtime's own usage report (Claude
                // Code's result event, Codex's turn.completed, OpenCode's step_finish, pi's message_end, mux's run_completed usage in
                // contract version 2); otherwise the shared builder estimates completion tokens from the reply. (Mux's finalEstimatedTokens is a whole-context estimate, not the reply, and is
                // never used.)
                List<ConversationToolCall> finishedToolCalls = toolCalls.ToList();
                CaptainChatMetrics metrics = telemetry.Build(reply, finishedToolCalls);
                long? realOutputTokens = telemetry.OutputTokens;

                string thinkingText;
                lock (outputLock) thinkingText = DeliveredSecrets.Redact(thinking.ToString().Trim());

                CaptainChatResponse response = new CaptainChatResponse
                {
                    Success = true,
                    Reply = reply,
                    Thinking = String.IsNullOrEmpty(thinkingText) ? null : thinkingText,
                    Model = !String.IsNullOrEmpty(reportedModel) ? reportedModel
                        : (String.IsNullOrEmpty(captain.Model) ? captain.Runtime.ToString() : captain.Model),
                    Metrics = metrics,
                };

                // Best-effort token accounting: the runtime's reported usage where it has one, estimated otherwise.
                using IDisposable asked = Armada.Core.Services.WorkContext.Push(await ChatAttributionAsync(options, captain, run, token).ConfigureAwait(false));
                await Armada.Core.Services.TokenUsageCapture.CaptureAsync(
                    _Database, _Logging, "chat",
                    model: response.Model,
                    runtime: captain.Runtime.ToString(),
                    tenantId: options.TenantId ?? captain.TenantId,
                    userId: options.UserId,
                    vesselId: null,
                    captainId: captain.Id,
                    sourceId: captain.Assignment?.Id,
                    inputTokens: telemetry.InputTokens,
                    outputTokens: realOutputTokens,
                    cachedTokens: telemetry.CachedTokens,
                    inputText: prompt,
                    outputText: reply,
                    token: token,
                    harborId: remoteRuntime?.HarborId,
                    partial: telemetry.IsPartial).ConfigureAwait(false);

                _Logging.Debug(_Header + "chat turn for captain " + captainId + " (" + captain.Runtime + "): " +
                    (response.Metrics.TotalMs?.ToString("F0") ?? "?") + "ms, exit " + (exitCode?.ToString() ?? "?"));

                return new CaptainChatTurnResult { Response = response, ToolCalls = finishedToolCalls };
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                _Logging.Warn(_Header + "chat turn failed for captain " + captainId + ": " + e.ToString());
                return Failed(e.Message);
            }
            finally
            {
                if (secrets != null) await secrets.DisposeAsync().ConfigureAwait(false);
                try { DirectoryRemoval.Delete(workingDirectory); }
                catch { }
            }
        }

        // Pass a delta on without the values of delivered secrets; null passes on what was held back.
        private static void PassOn(SecretStreamRedactor guard, string? delta, Action<string>? to)
        {
            lock (guard)
            {
                string ready = delta == null ? guard.Flush() : guard.Push(delta);
                if (ready.Length == 0) return;
                try { to?.Invoke(ready); }
                catch { }
            }
        }

        private static string HarborLabel(CaptainChatTurnOptions options, string harborId)
        {
            return String.IsNullOrWhiteSpace(options.HarborName) ? harborId : options.HarborName!.Trim();
        }

        private string DescribePinnedHarborUnavailable(CaptainChatTurnOptions options, string harborId, Captain captain, bool waited = false)
        {
            string harbor = HarborLabel(options, harborId);
            if (LaunchRouter != null && LaunchRouter.IsHarborConnected(harborId))
            {
                if (captain.Runtime == AgentRuntimeEnum.ApiEndpoint)
                    return "The Harbor " + harbor + " that runs this conversation is connected, but the captain " + captain.Name
                        + " is an API-endpoint captain, which runs inside the Armada server. Choose a CLI captain for this conversation, or clear its Harbor.";
                return "The Harbor " + harbor + " that runs this conversation is connected but cannot run the captain " + captain.Name + " (" + captain.Runtime
                    + "): the Harbor is disabled or does not have that runtime. Enable it or install the runtime there, choose another captain, or clear the conversation's Harbor.";
            }

            if (waited)
                return "The Harbor " + harbor + " that runs this conversation is not connected, so this turn did not run. Armada waited for it to reconnect. "
                    + "The connection may only be interrupted, so try again in a moment. If it keeps failing, open Armada Harbor on that machine, or clear the conversation's Harbor to run on the Armada server.";

            return "The Harbor " + harbor + " that runs this conversation is not connected, so this turn did not run. "
                + "Start Armada Harbor on that machine and try again, or clear the conversation's Harbor to run on the Armada server.";
        }

        private static string DescribeRunLocation(CaptainChatTurnOptions options, RemoteAgentRuntime? remote, string? requestedDirectory)
        {
            StringBuilder text = new StringBuilder();
            text.AppendLine("## Where you are running");
            if (remote != null)
            {
                string harbor = HarborLabel(options, remote.HarborId);
                text.AppendLine("You are running on the user's machine, through the Harbor " + harbor + ".");
                if (requestedDirectory != null)
                    text.AppendLine("Your working directory is " + requestedDirectory
                        + (Armada.Core.Hosting.HomePath.StartsWithHome(requestedDirectory) ? " (~ is the home directory on that machine)." : "."));
                else
                    text.AppendLine("Your working directory is a temporary scratch folder on that machine.");
            }
            else
            {
                text.AppendLine("You are running on the Armada server's machine (the Admiral host), not on the user's own computer.");
                if (requestedDirectory != null)
                    text.AppendLine("Your working directory is " + (Armada.Core.Hosting.HomePath.Expand(requestedDirectory) ?? requestedDirectory) + ".");
                else
                    text.AppendLine("Your working directory is a temporary scratch folder on that machine.");
            }

            text.Append("Questions about \"files\", \"the current directory\", \"here\", or paths starting with ~ refer to this machine and this folder. "
                + "Answer them by inspecting it with your own tools (list the directory, read the files), not from memory.");
            return text.ToString();
        }

        private static string AppendRunLocation(string prompt, string section)
        {
            return prompt.TrimEnd() + "\n\n" + section + "\n";
        }

        private async Task<long> ListTokensAsync(string? employeeId, CancellationToken token)
        {
            Employee? employee = String.IsNullOrEmpty(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            return employee?.HasOffice == true ? ToolOffers.ExecutiveListTokens : ToolOffers.ManagerListTokens;
        }

        /// <summary>
        /// The result of a turn that ran past its deadline. The deadline bounds the whole turn, tool calls included, so a
        /// timed out turn may already have launched work: the result keeps the calls it made and its timing, and the
        /// error names the limit. Partial text never becomes a reply.
        /// </summary>
        /// <param name="timeoutMs">The turn's deadline in milliseconds.</param>
        /// <param name="telemetry">The turn's telemetry.</param>
        /// <param name="toolCalls">The tool calls observed before the deadline.</param>
        /// <returns>A failed result with metrics and tool calls.</returns>
        /// <exception cref="ArgumentNullException">Thrown when telemetry or toolCalls is null.</exception>
        internal static CaptainChatTurnResult TimedOut(int timeoutMs, Armada.Core.Services.ChatTurnTelemetryRecorder telemetry, ToolCallCollector toolCalls)
        {
            if (telemetry == null) throw new ArgumentNullException(nameof(telemetry));
            if (toolCalls == null) throw new ArgumentNullException(nameof(toolCalls));
            List<ConversationToolCall> calls = toolCalls.ToList();
            string limit = timeoutMs % 60000 == 0
                ? (timeoutMs / 60000).ToString(CultureInfo.InvariantCulture) + " min"
                : TimeSpan.FromMilliseconds(timeoutMs).TotalSeconds.ToString(CultureInfo.InvariantCulture) + " s";
            string reason = "The captain reached the " + limit + " turn limit.";
            if (calls.Count > 0) reason += " It made " + calls.Count.ToString(CultureInfo.InvariantCulture) + " tool call" + (calls.Count == 1 ? "" : "s") + " first: check the work they started before asking again, so nothing runs twice.";
            CaptainChatResponse response = Fail(reason);
            response.Metrics = telemetry.Build(null, calls);
            return new CaptainChatTurnResult { Response = response, ToolCalls = calls, TimedOut = true };
        }

        private CaptainChatTurnResult Failed(string error)
        {
            return new CaptainChatTurnResult { Response = Fail(error) };
        }

        private CaptainChatTurnResult Failed(string error, CaptainChatErrorCodeEnum code)
        {
            CaptainChatResponse response = Fail(error);
            response.ErrorCode = code;
            return new CaptainChatTurnResult { Response = response };
        }

        private static void ObserveClaudeToolBlocks(ClaudeStreamLine parsed, ToolCallCollector collector, Action<CaptainToolActivity> emitTool)
        {
            if (parsed.Message?.Content == null) return;

            foreach (ClaudeStreamContentBlock block in parsed.Message.Content)
            {
                if (block == null) continue;
                if (String.Equals(block.Type, ClaudeStreamContentBlock.TypeToolUse, StringComparison.Ordinal))
                {
                    emitTool(new CaptainToolActivity
                    {
                        Phase = "started",
                        Id = block.Id,
                        Name = block.Name,
                        Arguments = Truncate(block.Input, 4000)
                    });
                }
                else if (String.Equals(block.Type, ClaudeStreamContentBlock.TypeToolResult, StringComparison.Ordinal))
                {
                    emitTool(new CaptainToolActivity
                    {
                        Phase = "completed",
                        Id = block.ToolUseId,
                        Name = collector.NameOf(block.ToolUseId),
                        Ok = block.IsError.HasValue ? !block.IsError.Value : true,
                        ElapsedMs = collector.ElapsedSince(block.ToolUseId),
                        Result = Truncate(block.ContentText(), 16000)
                    });
                }
            }
        }

        /// <summary>
        /// Surface one 'codex exec --json' item: a completed agent message is reply text (several messages are joined by
        /// a blank line), completed reasoning is thinking when the turn shows thinking, and command executions and MCP
        /// tool calls are tool-call chips (started, then completed with their status and exit code).
        /// </summary>
        private static void ObserveCodexItem(
            CodexStreamEvent evt,
            bool showThinking,
            object outputLock,
            StringBuilder output,
            StringBuilder thinking,
            Action<string> emitChunk,
            Action<string> emitThinking,
            Action<CaptainToolActivity> emitTool)
        {
            CodexStreamItem? item = evt.Item;
            if (item == null) return;
            bool started = evt.Type == CodexStreamEvent.TypeItemStarted;
            bool completed = evt.Type == CodexStreamEvent.TypeItemCompleted;

            if (item.Type == CodexStreamItem.TypeAgentMessage)
            {
                if (!completed || String.IsNullOrEmpty(item.Text)) return;
                string delta;
                lock (outputLock)
                {
                    delta = output.Length > 0 ? "\n\n" + item.Text : item.Text!;
                    if (output.Length < _MaxOutputChars) output.Append(delta);
                }

                emitChunk(delta);
                return;
            }

            if (item.Type == CodexStreamItem.TypeReasoning)
            {
                if (!completed || !showThinking || String.IsNullOrEmpty(item.Text)) return;
                string delta;
                lock (outputLock)
                {
                    delta = thinking.Length > 0 ? "\n\n" + item.Text : item.Text!;
                    if (thinking.Length < _MaxOutputChars) thinking.Append(delta);
                }

                emitThinking(delta);
                return;
            }

            bool isCommand = item.Type == CodexStreamItem.TypeCommandExecution;
            bool isMcp = item.Type == CodexStreamItem.TypeMcpToolCall;
            if (!isCommand && !isMcp) return;
            if (!started && !completed) return;

            string name = isCommand
                ? "shell"
                : (String.IsNullOrEmpty(item.Server) ? (item.Tool ?? "tool") : item.Server + "." + (item.Tool ?? "tool"));
            bool failed = String.Equals(item.Status, "failed", StringComparison.Ordinal) || (item.ExitCode.HasValue && item.ExitCode.Value != 0);
            emitTool(new CaptainToolActivity
            {
                Phase = completed ? "completed" : "started",
                Id = item.Id,
                Name = name,
                Arguments = isCommand ? Truncate(item.Command, 4000) : null,
                Ok = completed ? !failed : (bool?)null
            });
        }


        private static string BuildPrompt(Captain captain, CaptainChatRequest request, string language)
        {
            StringBuilder builder = new StringBuilder();

            builder.AppendLine(Armada.Core.Services.Untrusted.UntrustedContent.WithAskSection(null));
            builder.AppendLine();
            builder.AppendLine(language);
            builder.AppendLine();

            if (!String.IsNullOrWhiteSpace(captain.SystemInstructions))
            {
                builder.AppendLine(captain.SystemInstructions.Trim());
                builder.AppendLine();
            }

            // Mux surfaces reasoning natively via --show-thinking; every other runtime has no headless
            // thinking channel, so when the user asks to see thinking we instruct the model to emit its
            // reasoning in a single delimited block that the service then lifts out of the answer.
            if (request.ShowThinking && captain.Runtime != AgentRuntimeEnum.Mux)
            {
                builder.AppendLine("Before your final answer, briefly work through your reasoning inside a single block delimited by <thinking> and </thinking>. Write the final answer after the closing </thinking> tag. Use those tags only once, and never inside the final answer.");
                builder.AppendLine();
            }

            if (request.History != null && request.History.Count > 0)
            {
                foreach (CaptainChatMessage message in request.History)
                {
                    if (String.IsNullOrWhiteSpace(message.Content)) continue;
                    string speaker = String.Equals(message.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "Assistant" : "User";
                    builder.AppendLine(speaker + ": " + message.Content.Trim());
                }
                builder.AppendLine();
            }

            builder.Append("User: " + request.Message.Trim());
            return builder.ToString();
        }

        /// <summary>
        /// Lift the prompt-instructed reasoning out of a reply: return the concatenated text of every
        /// &lt;thinking&gt;...&lt;/thinking&gt; block and rewrite <paramref name="reply"/> to the answer with those
        /// blocks removed. If removing them would leave no answer, the reply is left intact and empty is
        /// returned (so a model that put everything in the block does not yield a blank answer).
        /// </summary>
        /// <param name="reply">The reply to strip; rewritten in place when a block is removed.</param>
        /// <returns>The extracted reasoning text, or empty when none was present.</returns>
        private static string ExtractAndStripThinking(ref string reply)
        {
            if (String.IsNullOrEmpty(reply)) return String.Empty;

            MatchCollection matches = Regex.Matches(reply, "<thinking>(.*?)</thinking>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            if (matches.Count == 0) return String.Empty;

            StringBuilder collected = new StringBuilder();
            foreach (Match match in matches)
            {
                string piece = match.Groups[1].Value.Trim();
                if (piece.Length == 0) continue;
                if (collected.Length > 0) collected.AppendLine();
                collected.Append(piece);
            }

            string stripped = Regex.Replace(reply, "<thinking>.*?</thinking>", String.Empty, RegexOptions.Singleline | RegexOptions.IgnoreCase).Trim();
            if (String.IsNullOrWhiteSpace(stripped)) return String.Empty;

            reply = stripped;
            return collected.ToString().Trim();
        }




        private void SendToCaller(string tenantId, string userId, string eventType, object payload)
        {
            if (_WebSocketHub == null) return;
            try { _WebSocketHub.SendToUser(tenantId, userId, eventType, payload); }
            catch { }
        }

        private static string? Truncate(string? value, int max)
        {
            if (String.IsNullOrEmpty(value) || value!.Length <= max) return value;
            return value.Substring(0, max) + "... (truncated)";
        }

        private static CaptainChatResponse Fail(string error)
        {
            return new CaptainChatResponse { Success = false, Error = error };
        }

        #endregion
    }
}
