namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes.Interfaces;

    /// <summary>
    /// An agent runtime whose captain process runs on a Harbor host, not the Admiral. It sends a launch
    /// request over the Harbor link and translates the Harbor's reported lifecycle (started, output, exited)
    /// into the ordinary <see cref="IAgentRuntime"/> events, so the agent lifecycle handler works against it
    /// exactly as it does a local process. Liveness and termination route to the Harbor by the reported
    /// process id.
    /// </summary>
    public class RemoteAgentRuntime : IAgentRuntime, IHarborJobListener, IRawStdoutSource, IRuntimeLoginAware
    {
        #region Public-Members

        /// <summary>
        /// The runtime login the next launch runs as on the Harbor, or null for the Harbor user's default login. A login other
        /// than a host default one is sent only to a Harbor that advertises <see cref="HarborCapabilityFlags.RuntimeLogins"/>;
        /// otherwise the launch is refused with <see cref="RuntimeLoginUnavailableException"/> instead of running as the
        /// Harbor's default login.
        /// </summary>
        public RuntimeLogin? Login { get; set; } = null;

        /// <summary>
        /// Null: a Harbor launch does not report the harness version back to the Admiral yet.
        /// </summary>
        public string? LaunchedHarnessVersion => null;

        /// <inheritdoc />
        public string Name => _RuntimeType.ToString();

        /// <inheritdoc />
        public bool SupportsResume => false;

        /// <inheritdoc />
        public event Action<int, string>? OnOutputReceived;

        /// <inheritdoc />
        public event Action<int, string>? OnStdoutReceived;

        /// <summary>
        /// Raised for each stdout line the Harbor reported, exactly as the CLI wrote it, before this runtime decodes a
        /// mission's structured output (see <see cref="IRawStdoutSource"/>).
        /// </summary>
        public event Action<int, string>? OnRawStdoutReceived;

        /// <inheritdoc />
        public event Action<int>? OnProcessStarted;

        /// <inheritdoc />
        public event Action<int, int?>? OnProcessExited;

        /// <inheritdoc />
        public event Action<int, RuntimeProviderError>? OnProviderError;

        /// <inheritdoc />
        public event Action<int, RuntimeActivity>? OnActivity;

        /// <summary>
        /// Run token to ship with the launch so the Harbor binds the captain's Armada MCP
        /// connection to it, or null.
        /// </summary>
        public string? McpSessionToken { get; set; } = null;

        /// <summary>
        /// The resolved CLI tool permission policy, including Bypass and Refuse, sent to the Harbor
        /// so API-endpoint execution enforces the same policy as the Admiral (see <see cref="Armada.Core.Harbor.HarborLaunchRequest.CliPermissionPolicy"/>).
        /// </summary>
        public Armada.Core.Enums.CliPermissionPolicyEnum? CliPermissionPolicy { get; set; } = null;

        /// <summary>
        /// Ask the Harbor to run the harness read only (a shadow run).
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Ask the Harbor to put every tool call to Armada first (a Publish stage, AG-8.22). It refuses the launch when it cannot.
        /// </summary>
        public bool AskEveryTool { get; set; } = false;

        /// <summary>
        /// Seconds Armada waits for a permission decision, sent with <see cref="CliPermissionPolicy"/>.
        /// </summary>
        public int? PermissionPromptTimeoutSeconds { get; set; } = null;

        /// <summary>
        /// Whether the launch may run in a Harbor-owned scratch directory when its working directory is empty or does
        /// not exist on the Harbor host (see <see cref="HarborLaunchRequest.ScratchWorkingDirectory"/>). Interactive
        /// launches (chat, planning, refinement) set it; missions leave it false.
        /// </summary>
        public bool UseScratchWorkingDirectory { get; set; } = false;

        /// <summary>
        /// Whether a Claude Code captain runs in streaming-JSON output mode, or a Codex captain in 'codex exec --json'
        /// mode, on the Harbor (chat turns). Other runtimes ignore it.
        /// </summary>
        public bool StreamJsonOutput { get; set; } = false;

        /// <summary>
        /// What the launch is for, sent to the Harbor for its job list and logs. Informational.
        /// </summary>
        public HarborJobKindEnum JobKind { get; set; } = HarborJobKindEnum.Other;

        /// <summary>
        /// The mission the launch runs, when it is a mission; sent to the Harbor for its job list and logs.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The employee (emp_) the mission runs as, or null; sent to the Harbor with the name and duty of
        /// <see cref="Display"/>.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The revision (erv_) of that employee, or null.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The lineage (lin_) the job belongs to, or null; sent to the Harbor for its job list.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The executive (emp_) whose organization the job works for, or null; sent with the name in <see cref="Display"/>.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// The secrets the launch carries to the Harbor (AG-8.5), or null. Cleared when it is sent.
        /// </summary>
        public IReadOnlyList<HarborSecret>? Secrets { get; set; } = null;

        /// <summary>
        /// The tool servers of this launch, without secret values (AG-6.28). The Harbor fills those in.
        /// </summary>
        public List<Armada.Core.Models.ToolServerLaunchEntry> ToolServers { get; set; } = new List<Armada.Core.Models.ToolServerLaunchEntry>();

        /// <summary>
        /// Raised once when the Harbor said what it handed to the run and what it could not.
        /// </summary>
        public event Action<HarborSecretReport>? OnSecretsReported;

        /// <summary>
        /// Whether a mission runs with its runtime's structured output (Claude Code, Codex, Mux; see
        /// <see cref="MissionStreamDecoder.Supports"/>). The Harbor is asked to stream the raw structured events
        /// (<see cref="HarborLaunchRequest.StreamJsonOutput"/> together with
        /// <see cref="HarborLaunchRequest.StructuredProgress"/>), and this runtime decodes them here: the readable output
        /// text mode prints is raised on <see cref="OnOutputReceived"/> and <see cref="OnStdoutReceived"/>, each activity
        /// on <see cref="OnActivity"/>, and the raw events on <see cref="OnRawStdoutReceived"/>, so the Admiral reads the
        /// runtime's usage and errors from the events themselves. Ignored for runtimes without structured output.
        /// </summary>
        public bool StructuredProgress { get; set; } = false;

        /// <summary>
        /// What the launch is about, for the Harbor's Running now list (see <see cref="HarborLaunchRequest.Display"/>), or
        /// null.
        /// </summary>
        public HarborLaunchDisplay? Display { get; set; } = null;

        /// <summary>
        /// Job id of the next launch, or null to make one. A mission's launch uses the id stored with its launch intent, so a
        /// restarted Admiral finds the row of exactly this launch. Used once: a second start of this instance makes its own.
        /// </summary>
        public string? LaunchJobId { get; set; } = null;

        /// <summary>
        /// The Harbor this runtime launches on.
        /// </summary>
        public string HarborId => _HarborId;

        #endregion

        #region Private-Members

        private readonly HarborConnectionManager _Manager;
        private readonly string _HarborId;
        private readonly AgentRuntimeEnum _RuntimeType;
        private readonly Func<string, ModelEndpoint?>? _EndpointResolver;
        private readonly int _StartTimeoutMs = 60000;
        private string _JobId = string.Empty;
        private int _ProcessId = 0;
        private TaskCompletionSource<int>? _StartedTcs;
        private StreamWriter? _LogWriter;
        private readonly object _LogLock = new object();
        private string? _FinalMessageFilePath = null;
        private int _Finished = 0;
        private Armada.Core.Services.MissionStreamDecoder? _Decoder = null;
        private readonly object _DecoderLock = new object();
        private bool _DecodedAny = false;
        private MuxRunOutcomeTracker? _MuxOutcome = null;
        private bool _PiProviderErrorRaised = false;
        private bool _ParseStructuredErrors = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate for a specific target Harbor and runtime type.
        /// </summary>
        /// <param name="manager">Harbor connection manager.</param>
        /// <param name="harborId">Target Harbor identifier.</param>
        /// <param name="runtimeType">Agent runtime type.</param>
        /// <param name="endpointResolver">Optional resolver mapping a captain's model-endpoint id to a
        /// ModelEndpoint, used to ship the endpoint to the Harbor for API-endpoint captains.</param>
        public RemoteAgentRuntime(HarborConnectionManager manager, string harborId, AgentRuntimeEnum runtimeType, Func<string, ModelEndpoint?>? endpointResolver = null)
        {
            _Manager = manager ?? throw new ArgumentNullException(nameof(manager));
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            _HarborId = harborId;
            _EndpointResolver = endpointResolver;
            _RuntimeType = runtimeType;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Reattach an existing Harbor job after an Admiral restart, without starting a process or changing its dock.
        /// </summary>
        /// <param name="jobId">Durable job identifier.</param>
        /// <param name="processId">Existing process identifier.</param>
        /// <param name="logFilePath">Existing mission log to append.</param>
        /// <param name="finalMessageFilePath">Existing final-message artifact.</param>
        /// <param name="alreadyExited">Replay a durable exit without reclaiming live ownership.</param>
        /// <param name="stopRequested">Persisted intentional stop request; ignored for a job that already exited.</param>
        /// <returns>Unique Admiral process handle to persist for the restored assignment.</returns>
        public int Reattach(string jobId, int processId, string logFilePath, string finalMessageFilePath, bool alreadyExited = false, bool stopRequested = false)
        {
            _JobId = jobId;
            _ProcessId = processId;
            _FinalMessageFilePath = finalMessageFilePath;
            _Decoder = StructuredProgress && MissionStreamDecoder.Supports(_RuntimeType) ? MissionStreamDecoder.For(_RuntimeType) : null;
            _MuxOutcome = _RuntimeType == AgentRuntimeEnum.Mux ? new MuxRunOutcomeTracker() : null;
            _PiProviderErrorRaised = false;
            _ParseStructuredErrors = _Decoder != null;
            OpenLog(logFilePath, String.Empty, reattached: true);
            _ProcessId = alreadyExited
                ? _Manager.RegisterProcessId(processId, _HarborId, jobId)
                : _Manager.RestoreJob(_HarborId, jobId, processId, this, stopRequested);
            return _ProcessId;
        }

        /// <summary>
        /// Release Admiral-local log resources on shutdown without sending a stop to the Harbor.
        /// </summary>
        public void Detach()
        {
            CloseLog();
        }

        /// <inheritdoc />
        public async Task<int> StartAsync(
            string workingDirectory,
            string prompt,
            Dictionary<string, string>? environment = null,
            string? logFilePath = null,
            string? finalMessageFilePath = null,
            string? model = null,
            Captain? captain = null,
            bool isolateLaunch = true,
            int mcpPort = 0,
            bool showThinking = false,
            CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(workingDirectory) && !UseScratchWorkingDirectory) throw new ArgumentNullException(nameof(workingDirectory));

            // A bound login needs a Harbor that applies logins; an older Harbor would silently run the default login.
            RuntimeLogin? login = Login;
            if (login != null && login.Mode != RuntimeLoginModeEnum.HostDefault && !_Manager.Supports(_HarborId, HarborCapabilityFlags.RuntimeLogins))
                throw new RuntimeLoginUnavailableException(_RuntimeType, login.Id, "Harbor " + _HarborId + " does not support runtime logins (capability '" + HarborCapabilityFlags.RuntimeLogins + "'). Update the Harbor to run captains bound to login " + login.Id + ".");

            _JobId = String.IsNullOrWhiteSpace(LaunchJobId) ? Guid.NewGuid().ToString("N") : LaunchJobId;
            LaunchJobId = null;
            _StartedTcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            _FinalMessageFilePath = String.IsNullOrEmpty(finalMessageFilePath) ? null : finalMessageFilePath;
            Interlocked.Exchange(ref _Finished, 0);

            // A mission streaming its progress: the Harbor passes the raw structured events through and they are decoded
            // here. Older Harbors already pass raw events through for StreamJsonOutput (Claude Code, Codex) and always for
            // Mux, whose CLI only speaks jsonl; a current Harbor runs the mission's own structured mode (no partial
            // messages) and keeps its job log readable.
            bool decodeHere = StructuredProgress && MissionStreamDecoder.Supports(_RuntimeType);
            lock (_DecoderLock)
            {
                _Decoder = decodeHere ? MissionStreamDecoder.For(_RuntimeType) : null;
                _DecodedAny = false;
            }
            _MuxOutcome = _RuntimeType == AgentRuntimeEnum.Mux ? new MuxRunOutcomeTracker() : null;
            _PiProviderErrorRaised = false;
            bool streamsJson = StreamJsonOutput && (_RuntimeType == AgentRuntimeEnum.ClaudeCode || _RuntimeType == AgentRuntimeEnum.Codex);
            _ParseStructuredErrors = decodeHere || streamsJson;

            // Mirror the captain's streamed output into the Admiral-side mission log file so live-follow
            // (which tails this file) and the stored log read identically to a local run. The captain process
            // itself runs on the Harbor, so this is the only server-side copy of its transcript.
            OpenLog(logFilePath, prompt);

            HarborLaunchRequest request = new HarborLaunchRequest
            {
                JobId = _JobId,
                Runtime = _RuntimeType.ToString(),
                WorkingDirectory = workingDirectory ?? String.Empty,
                Model = model,
                Prompt = prompt,
                PromptViaStdin = true,
                Arguments = new List<string>(),
                Environment = environment ?? new Dictionary<string, string>(),
                AutoApprove = captain != null ? CaptainRuntimeOptions.GetAutoApprove(captain) : (bool?)null,
                RuntimeOptionsJson = captain != null && !String.IsNullOrWhiteSpace(captain.RuntimeOptionsJson) ? captain.RuntimeOptionsJson : null,
                ReasoningEffort = captain?.ReasoningEffort,
                McpSessionToken = String.IsNullOrEmpty(McpSessionToken) ? null : McpSessionToken,
                CliPermissionPolicy = CliPermissionPolicy,
                ReadOnly = ReadOnly,
                AskEveryTool = AskEveryTool,
                PermissionPromptTimeoutSeconds = CliPermissionPolicy.HasValue ? PermissionPromptTimeoutSeconds : null,
                ScratchWorkingDirectory = UseScratchWorkingDirectory,
                StreamJsonOutput = streamsJson || decodeHere,
                ShowThinking = showThinking,
                ReturnFinalMessage = _FinalMessageFilePath != null,
                ReturnProviderErrors = true,
                JobKind = JobKind.ToString(),
                MissionId = String.IsNullOrWhiteSpace(MissionId) ? null : MissionId,
                EmployeeId = String.IsNullOrWhiteSpace(EmployeeId) ? null : EmployeeId,
                EmployeeName = Display?.EmployeeName,
                Duty = Display?.Duty,
                RevisionId = String.IsNullOrWhiteSpace(RevisionId) ? null : RevisionId,
                LineageId = String.IsNullOrWhiteSpace(LineageId) ? null : LineageId,
                ExecutiveId = String.IsNullOrWhiteSpace(ExecutiveId) ? null : ExecutiveId,
                ExecutiveName = Display?.ExecutiveName,
                CaptainId = captain != null && !String.IsNullOrWhiteSpace(captain.Id) ? captain.Id : null,
                StructuredProgress = decodeHere,
                Display = Display != null && !Display.IsEmpty() ? Display.Clone() : null,
                LoginId = login != null && login.Mode != RuntimeLoginModeEnum.HostDefault ? login.Id : null,
                LoginMode = login != null && login.Mode != RuntimeLoginModeEnum.HostDefault ? login.Mode.ToString() : null,
                LoginConfigDirectory = login != null && login.Mode != RuntimeLoginModeEnum.HostDefault ? login.ConfigDirectory : null
            };

            // API-endpoint captains have no CLI on the Harbor; ship the resolved endpoint so the Harbor can
            // drive it. The Harbor has no database to resolve it itself.
            if (_RuntimeType == AgentRuntimeEnum.ApiEndpoint)
            {
                ModelEndpoint? endpoint = (_EndpointResolver != null && captain != null && !String.IsNullOrEmpty(captain.ModelEndpointId))
                    ? _EndpointResolver(captain.ModelEndpointId)
                    : null;
                if (endpoint == null)
                    throw new InvalidOperationException("API-endpoint captain has no resolvable inference endpoint to delegate to the Harbor.");
                request.InferenceEndpoint = HarborInferenceEndpoint.FromEndpoint(endpoint);
                // Resolve Automatic streaming for this Harbor and send it as an explicit choice, so a 1.4.0 Harbor (which
                // reads only the streaming flag) applies it. Automatic streams only where the Harbor advertises streaming.
                InferenceOptions sent = request.InferenceEndpoint.InferenceOptions;
                bool harborStreams = _Manager.Supports(_HarborId, HarborCapabilityFlags.InferenceStreaming);
                sent.StreamingMode = sent.ResolveStreaming(endpoint.Provider, harborStreams) ? InferenceStreamingModeEnum.On : InferenceStreamingModeEnum.Off;
            }

            if (ToolServers.Count > 0)
            {
                if (!_Manager.Supports(_HarborId, HarborCapabilityFlags.ToolServers)) throw new InvalidOperationException("Harbor " + _HarborId + " cannot be given tool servers. Update it.");
                request.ToolServers = ToolServers.ToList();
            }

            if (Secrets != null && Secrets.Count > 0)
            {
                if (!_Manager.Supports(_HarborId, HarborCapabilityFlags.SecretDelivery)) throw new InvalidOperationException("Harbor " + _HarborId + " cannot be given secrets. Update it.");
                request.Secrets = new List<HarborSecret>(Secrets);
                Secrets = null;
            }

            await _Manager.LaunchAsync(_HarborId, request, this, token).ConfigureAwait(false);

            using (CancellationTokenSource waitCts = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                Task delay = Task.Delay(_StartTimeoutMs, waitCts.Token);
                Task finished = await Task.WhenAny(_StartedTcs.Task, delay).ConfigureAwait(false);
                waitCts.Cancel();
                if (finished != _StartedTcs.Task)
                {
                    // The caller gave up (or the Harbor never answered): make sure the job does not start later unowned.
                    try { await _Manager.KillJobAsync(_HarborId, _JobId, 10000, CancellationToken.None).ConfigureAwait(false); }
                    catch { }
                    if (token.IsCancellationRequested) throw new OperationCanceledException(token);
                    throw new TimeoutException("Harbor " + _HarborId + " did not start job " + _JobId + " within the timeout.");
                }
            }

            return await _StartedTcs.Task.ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task StopAsync(int processId, CancellationToken token = default)
        {
            // This instance launched the job: stop it by its job id, which cannot collide with another Harbor's process
            // id. Otherwise (a runtime created only to stop a process) resolve the job from the process id.
            if (!String.IsNullOrEmpty(_JobId) && processId == _ProcessId && _ProcessId != 0)
            {
                _Manager.UnregisterProcessId(processId);
                try
                {
                    await _Manager.KillJobAsync(_HarborId, _JobId, 10000, token).ConfigureAwait(false);
                }
                finally
                {
                    // The kill drops this job's listener, so the Harbor's own exit report never arrives: report the exit
                    // here, as a local process kill would, so a caller waiting for it (a planning turn) finishes.
                    OnExited(-1);
                }
                return;
            }

            await _Manager.KillByProcessIdAsync(processId, 10000, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a stop of this mission stands, including one restored after a restart. Read from the connection manager, so it
        /// ends together with the stop: when that is withdrawn, or when the exit was handled.
        /// </summary>
        public bool StopRequested => _Manager.IsStopRequested(_JobId);

        /// <summary>Whether the exit being reported belongs to a caller that waits for the stop.</summary>
        public bool ExitClaimedByStop => _Manager.IsExitClaimedByStop(_JobId);

        /// <summary>Stop this owned mission and wait for its actual Harbor exit notification.</summary>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="HarborStopNotSentException">Thrown when the request could not be sent.</exception>
        /// <exception cref="TimeoutException">Thrown when the Harbor did not confirm the exit in time.</exception>
        public Task StopAndConfirmAsync(CancellationToken token = default)
        {
            return _Manager.StopJobAndConfirmAsync(_HarborId, _JobId, _Manager.StopConfirmTimeout, token);
        }

        /// <summary>Take back a stop of this mission whose agent works on (see <see cref="HarborConnectionManager.WithdrawStopAsync"/>).</summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when no stop stands any more; false when it still stands.</returns>
        public Task<bool> WithdrawStopAsync(CancellationToken token = default)
        {
            return String.IsNullOrEmpty(_JobId) ? Task.FromResult(true) : _Manager.WithdrawStopAsync(_JobId, token);
        }

        /// <inheritdoc />
        public Task<bool> IsRunningAsync(int processId, CancellationToken token = default)
        {
            return Task.FromResult(_Manager.IsProcessTracked(processId));
        }

        /// <inheritdoc />
        public void OnStarted(int processId)
        {
            // A handle of the Admiral's own, never the Harbor's process id, which could equal a local process's (L6).
            _ProcessId = _Manager.RegisterLaunchedJob(_HarborId, _JobId);
            OnProcessStarted?.Invoke(_ProcessId);
            _StartedTcs?.TrySetResult(_ProcessId);
        }

        /// <inheritdoc />
        public void OnOutput(HarborOutputStreamEnum stream, string data)
        {
            if (stream == HarborOutputStreamEnum.ProviderError)
            {
                // Only the Harbor runtime event channel can supply this metadata, never tool/stdout text.
                try { RaiseProviderError(System.Text.Json.JsonSerializer.Deserialize<RuntimeProviderError>(data)); }
                catch (System.Text.Json.JsonException) { WriteLog("[warning] Harbor sent invalid runtime failure metadata."); }
                return;
            }

            if (stream == HarborOutputStreamEnum.Secrets)
            {
                try
                {
                    HarborSecretReport? report = System.Text.Json.JsonSerializer.Deserialize<HarborSecretReport>(data);
                    if (report != null) OnSecretsReported?.Invoke(report);
                }
                catch (System.Text.Json.JsonException) { WriteLog("[warning] Harbor sent an invalid secret report."); }
                return;
            }

            // The Harbor removed what it delivered. What the Admiral sent is removed here once more.
            data = DeliveredSecrets.Redact(data);

            if (stream == HarborOutputStreamEnum.FinalMessage)
            {
                // The runtime's final-message artifact, captured on the Harbor: write it where a local run would have,
                // so callers read it the same way. It is not captain output.
                WriteFinalMessage(data);
                return;
            }

            bool fromStdout = stream == HarborOutputStreamEnum.Stdout;
            if (fromStdout && !String.IsNullOrEmpty(data))
            {
                try { OnRawStdoutReceived?.Invoke(_ProcessId, data); }
                catch { }
            }

            RaiseProviderError(ParseProviderError(data, fromStdout));

            if (fromStdout && !String.IsNullOrEmpty(data))
            {
                Armada.Core.Services.MissionStreamDecodeResult? decoded = null;
                lock (_DecoderLock)
                {
                    if (_Decoder != null)
                    {
                        decoded = _Decoder.Decode(data, DateTime.UtcNow);
                        if (decoded.Structured) _DecodedAny = true;
                    }
                }

                if (decoded != null && decoded.Structured)
                {
                    RaiseDecoded(decoded);
                    return;
                }
            }

            WriteLog(stream == HarborOutputStreamEnum.Stderr ? "[stderr] " + data : data);
            OnOutputReceived?.Invoke(_ProcessId, data);
            if (fromStdout)
                OnStdoutReceived?.Invoke(_ProcessId, data);
        }

        /// <summary>
        /// The Harbor reported the job's latest activity: mirror it into the mission log and raise <see cref="OnActivity"/>.
        /// Implemented explicitly because the runtime's <see cref="OnActivity"/> event has the same name.
        /// </summary>
        /// <param name="activity">The activity.</param>
        void IHarborJobListener.OnActivity(RuntimeActivity activity)
        {
            if (activity == null) return;
            DeliveredSecretActivity.Redact(activity);

            // The raw events are decoded here, which reports the same activity; the Harbor's copy would repeat it.
            lock (_DecoderLock)
            {
                if (_Decoder != null && _DecodedAny) return;
            }

            WriteLog("> " + activity.Summary);
            try { OnActivity?.Invoke(_ProcessId, activity); }
            catch { }
        }

        /// <inheritdoc />
        public void OnExited(int exitCode)
        {
            if (Interlocked.Exchange(ref _Finished, 1) == 1) return;
            _Manager.UnregisterProcessId(_ProcessId);

            // Output the decoder still holds (a Codex message whose turn never completed, a Mux line without a newline).
            Armada.Core.Services.MissionStreamDecodeResult? rest = null;
            lock (_DecoderLock)
            {
                if (_Decoder != null) rest = _Decoder.Flush(DateTime.UtcNow);
            }
            if (rest != null) RaiseDecoded(rest);

            // Mux exits 1 or 2 after a recoverable error even when its run completed, and then writes no final message:
            // decide from its run_completed event, as a local Mux launch does.
            int reported = exitCode;
            MuxRunOutcomeTracker? outcome = _MuxOutcome;
            if (outcome != null)
            {
                reported = outcome.ResolveExitCode(exitCode) ?? exitCode;
                if (reported == 0 && outcome.Succeeded) MuxRuntime.WriteFinalMessageIfMissing(_FinalMessageFilePath, outcome.FinalAssistantText);
                if (reported != exitCode) WriteLog("Agent exited with code " + exitCode + " (its run " + outcome.RunStatus + "; reported as " + reported + ")");
            }

            CloseLog();
            OnProcessExited?.Invoke(_ProcessId, reported);
        }

        /// <inheritdoc />
        public void OnFailed(string message)
        {
            OnFailed(message, null);
        }

        /// <inheritdoc />
        public void OnFailed(string message, string? code)
        {
            HarborJobFailedException harborFailure = new HarborJobFailedException(_HarborId, _JobId, message);
            Exception failure = String.Equals(code, HarborError.RuntimeLoginUnavailableCode, StringComparison.Ordinal)
                ? new RuntimeLoginUnavailableException(_RuntimeType, Login?.Id, "Harbor " + _HarborId + ": " + message, harborFailure)
                : harborFailure;
            WriteLog("Harbor " + _HarborId + " reported a failure: " + message);
            if (_StartedTcs != null && _StartedTcs.TrySetException(failure))
            {
                CloseLog();
                return;
            }

            // The job had already started: report it as ended so nobody waits for an exit that will never come.
            OnExited(-1);
        }

        #endregion

        #region Private-Methods

        private RuntimeProviderError? ParseProviderError(string data, bool fromStdout)
        {
            if (String.IsNullOrEmpty(data)) return null;
            switch (_RuntimeType)
            {
                case AgentRuntimeEnum.ClaudeCode:
                    // Text mode: the CLI's own whole-line protocol errors. Structured mode: the error result event too.
                    if (_ParseStructuredErrors && fromStdout)
                        return RuntimeProviderErrorParser.TryParseClaudeStreamJsonLine(data) ?? RuntimeProviderErrorParser.TryParseClaudeTextLine(data);
                    return RuntimeProviderErrorParser.TryParseClaudeTextLine(data);
                case AgentRuntimeEnum.Codex:
                    return _ParseStructuredErrors && fromStdout ? RuntimeProviderErrorParser.TryParseCodexJsonLine(data) : null;
                case AgentRuntimeEnum.Mux:
                    return fromStdout ? _MuxOutcome?.ObserveLine(data) : null;
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Pi:
                    // pi exits 0 on provider errors in JSON mode; the terminal stream records carry them. The same failure
                    // appears in agent_end and auto_retry_end, so only the first is raised.
                    if (!fromStdout) return RuntimeProviderErrorParser.TryParseCliStderrLine(data, _RuntimeType.ToString());
                    RuntimeProviderError? piError = RuntimeProviderErrorParser.TryParsePiJsonLine(data);
                    if (piError == null || _PiProviderErrorRaised) return null;
                    _PiProviderErrorRaised = true;
                    return piError;
                case AgentRuntimeEnum.OpenCode:
                    return fromStdout ? null : RuntimeProviderErrorParser.TryParseCliStderrLine(data, _RuntimeType.ToString());
                case AgentRuntimeEnum.Antigravity:
                    return fromStdout ? RuntimeProviderErrorParser.TryParseAntigravityJsonLine(data) : RuntimeProviderErrorParser.TryParseAntigravityStderrLine(data);
                default:
                    return null;
            }
        }

        private void RaiseProviderError(RuntimeProviderError? error)
        {
            if (error == null) return;
            try { OnProviderError?.Invoke(_ProcessId, error); }
            catch { }
        }

        private void RaiseDecoded(Armada.Core.Services.MissionStreamDecodeResult decoded)
        {
            foreach (RuntimeActivity activity in decoded.Activities)
            {
                DeliveredSecretActivity.Redact(activity);
                WriteLog("> " + activity.Summary);
                try { OnActivity?.Invoke(_ProcessId, activity); }
                catch { }
            }

            foreach (string line in decoded.TranscriptLines.Select(l => DeliveredSecrets.Redact(l)))
            {
                WriteLog("[stderr] " + line);
                try { OnOutputReceived?.Invoke(_ProcessId, line); }
                catch { }
            }

            foreach (string line in decoded.OutputLines.Select(l => DeliveredSecrets.Redact(l)))
            {
                WriteLog(line);
                try { OnOutputReceived?.Invoke(_ProcessId, line); }
                catch { }
                try { OnStdoutReceived?.Invoke(_ProcessId, line); }
                catch { }
            }
        }

        private void OpenLog(string? logFilePath, string prompt, bool reattached = false)
        {
            if (String.IsNullOrEmpty(logFilePath)) return;
            try
            {
                lock (_LogLock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
                    _LogWriter = new StreamWriter(logFilePath, append: true) { AutoFlush = true };
                    string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                    _LogWriter.WriteLine("[" + timestamp + "] " + (reattached ? "Admiral reattached to existing agent on Harbor " : "Agent starting on Harbor ") + _HarborId + " (" + _RuntimeType + ")");
                    if (!String.IsNullOrEmpty(prompt)) _LogWriter.WriteLine(prompt);
                    _LogWriter.WriteLine(String.Empty);
                }
            }
            catch
            {
                // A logging failure must never block the launch; live-follow simply shows less.
                _LogWriter = null;
            }
        }

        private void WriteFinalMessage(string data)
        {
            if (_FinalMessageFilePath == null) return;
            try
            {
                string? directory = Path.GetDirectoryName(_FinalMessageFilePath);
                if (!String.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(_FinalMessageFilePath, data ?? String.Empty);
            }
            catch
            {
                // The final message is optional; callers fall back to the streamed output.
            }
        }

        private void WriteLog(string data)
        {
            lock (_LogLock)
            {
                try { _LogWriter?.WriteLine(data); }
                catch (ObjectDisposedException) { }
                catch { }
            }
        }

        private void CloseLog()
        {
            lock (_LogLock)
            {
                try { _LogWriter?.Flush(); } catch { }
                try { _LogWriter?.Dispose(); } catch { }
                _LogWriter = null;
            }
        }

        #endregion
    }
}
