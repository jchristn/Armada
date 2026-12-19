namespace Armada.Runtimes
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Runtimes.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Launches captains on the Harbor host in-process, using the local agent runtimes, and streams their
    /// lifecycle back to the link client. This is the Harbor-side counterpart to the Admiral's
    /// <see cref="RemoteAgentRuntime"/>: the Admiral sends a launch request, this runs the captain here, and
    /// reports started/output/exited over the link.
    /// </summary>
    public class LocalHarborJobRunner : IHarborJobRunner, IHarborJobProgressSource
    {
        #region Private-Members

        private readonly IHostProcessExecutor _Executor;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, JobEntry> _Jobs = new ConcurrentDictionary<string, JobEntry>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, string> _LogPaths = new ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly string _ScratchRoot;

        // Bound the final-message artifact sent back over the link.
        private const int _MaxFinalMessageChars = 1000000;

        #endregion

        #region Public-Members

        /// <summary>
        /// Where to write each job's output on this machine (the Harbor's jobs log directory), or null to write none.
        /// </summary>
        public HarborLogPaths? JobLogs { get; set; } = null;

        /// <summary>
        /// Where each job's agent process is recorded, so a later Harbor run can stop one that outlived this one; null to
        /// record none.
        /// </summary>
        public HarborProcessLedger? ProcessLedger { get; set; } = null;

        /// <summary>
        /// Where the context windows discovered for local endpoints are recorded for the Harbor app (RS-12.19); null to
        /// record none.
        /// </summary>
        public HarborDiscoveredContextLog? DiscoveredContexts { get; set; } = null;

        /// <inheritdoc />
        public event Action<string, Armada.Core.Models.RuntimeActivity>? ActivityReported;

        /// <summary>
        /// Lays out the secrets a launch carries (AG-8.5). The Harbor gives it the references that its host holds; by default only
        /// values that the Admiral sent are delivered.
        /// </summary>
        public SecretMaterialBuilder Secrets { get; set; } = new SecretMaterialBuilder(null);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public LocalHarborJobRunner(LoggingModule logging)
            : this(logging, new AgentRuntimeFactory(logging ?? throw new ArgumentNullException(nameof(logging))))
        {
        }

        /// <summary>
        /// Instantiate with a specific runtime factory (for example one whose runtimes point at test executables).
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="runtimeFactory">Runtime factory used for CLI runtimes.</param>
        public LocalHarborJobRunner(LoggingModule logging, AgentRuntimeFactory runtimeFactory)
            : this(logging, runtimeFactory, null)
        {
        }

        /// <summary>
        /// Instantiate with a specific runtime factory and scratch root.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="runtimeFactory">Runtime factory used for CLI runtimes.</param>
        /// <param name="scratchRoot">Directory under which per-job scratch directories and final-message files are
        /// created; null uses "armada-harbor" under the system temporary directory.</param>
        public LocalHarborJobRunner(LoggingModule logging, AgentRuntimeFactory runtimeFactory, string? scratchRoot)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            if (runtimeFactory == null) throw new ArgumentNullException(nameof(runtimeFactory));
            _Executor = new LocalHostProcessExecutor(runtimeFactory);
            _ScratchRoot = String.IsNullOrWhiteSpace(scratchRoot) ? Path.Combine(Path.GetTempPath(), "armada-harbor") : scratchRoot!;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task StartAsync(
            HarborLaunchRequest request,
            string? mcpBaseUrl,
            Action<int> onStarted,
            Action<HarborOutputStreamEnum, string> onOutput,
            Action<int> onExited,
            CancellationToken token)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            AgentRuntimeEnum? requested = request.RuntimeType;
            if (requested == null)
                throw new NotSupportedException("Unknown runtime requested: " + request.Runtime);
            AgentRuntimeEnum runtimeType = requested.Value;

            IAgentRuntime runtime;
            if (runtimeType == AgentRuntimeEnum.ApiEndpoint)
            {
                // An API-endpoint captain runs its tool-calling loop here on the Harbor, against the endpoint
                // the Admiral shipped in the launch (the Harbor has no database to resolve it).
                if (request.InferenceEndpoint == null)
                    throw new NotSupportedException("API-endpoint captain launch did not include an inference endpoint.");

                Armada.Core.Models.ModelEndpoint endpoint = request.InferenceEndpoint.ToEndpoint();
                runtime = new ApiAgentRuntime(endpoint, _Logging)
                {
                    // A Harbor must enforce the same resolved shell policy as the Admiral.
                    // Approval without a prompt bridge fails closed in ApiAgentRuntime.
                    ShellPolicy = request.CliPermissionPolicy ?? Armada.Core.Enums.CliPermissionPolicyEnum.Refuse,
                    // RS-7.8: read the window from the model server on this host, and keep it on the launch so the exit
                    // reports it to the Admiral.
                    ContextDiscovery = (snapshot, model, ct) => DiscoverContextAsync(request.InferenceEndpoint, snapshot, model, ct)
                };
            }
            else
            {
                runtime = _Executor.CreateRuntime(runtimeType);
            }

            string jobId = request.JobId;
            if (request.ReadOnly)
            {
                if (!(runtime is BaseAgentRuntime readOnly) || !readOnly.SupportsReadOnly)
                    throw new NotSupportedException(runtimeType + " has no read-only mode on this host, so it cannot run a shadow run.");
                readOnly.ReadOnly = true;
            }

            if (request.AskEveryTool)
            {
                if (!(runtime is BaseAgentRuntime asking) || !asking.SupportsAskEveryTool || request.CliPermissionPolicy != Armada.Core.Enums.CliPermissionPolicyEnum.ApproveInArmada)
                    throw new NotSupportedException(runtimeType + " cannot be made to ask Armada about every tool on this host, so it cannot run a Publish stage.");
                asking.AskEveryTool = true;
            }


            // A mission whose Admiral decodes the structured output itself (StructuredProgress with StreamJsonOutput): run
            // the CLI in its mission structured mode (Claude Code stream-json without partial messages, Codex exec
            // --json, Mux jsonl) and pass every event through unchanged, so the Admiral reads usage and errors from the
            // events. This Harbor decodes the same events for its Running now list and a readable job log.
            bool supportsStructured = MissionStreamDecoder.Supports(runtimeType);
            bool missionPassthrough = request.StructuredProgress && request.StreamJsonOutput && supportsStructured && runtime is BaseAgentRuntime;
            bool runtimeDecodes = false;
            if (missionPassthrough)
            {
                BaseAgentRuntime passthrough = (BaseAgentRuntime)runtime;
                passthrough.StructuredProgress = true;
                passthrough.StructuredPassthrough = true;
            }
            else
            {
                if (runtime is ClaudeCodeRuntime claudeRuntime && request.StreamJsonOutput)
                    claudeRuntime.StreamJsonOutput = true;
                else if (runtime is CodexRuntime codexRuntime && request.StreamJsonOutput)
                    codexRuntime.JsonOutput = true;

                // A mission streaming its progress from an Admiral that expects decoded output: the runtime decodes its
                // structured output into the readable output reported below (as text mode prints it) and activities,
                // which go to the Running now list and the Admiral.
                if (runtime is BaseAgentRuntime structured && request.StructuredProgress)
                {
                    structured.StructuredProgress = true;
                    runtimeDecodes = supportsStructured && !request.StreamJsonOutput;
                }
            }

            // Raw structured events reach the Admiral unchanged (a passthrough mission, an Ask or chat turn that streams
            // JSON, or any Mux launch, whose CLI only speaks jsonl): read them here too, for the Running now list.
            bool observeEvents = supportsStructured && !runtimeDecodes
                && (request.StreamJsonOutput || runtimeType == AgentRuntimeEnum.Mux);

            // Working directory: the requested one, or (for interactive launches that allow it) a per-job scratch
            // directory owned by this Harbor when the request names none or names a path that does not exist here (the
            // Admiral's own paths are not valid on this host).
            string? scratchDirectory = null;
            string workingDirectory = ResolveWorkingDirectory(request)
                ?? throw new ArgumentException("The launch request has no working directory.");
            if (UsesScratchDirectory(request))
            {
                scratchDirectory = workingDirectory;
                Directory.CreateDirectory(scratchDirectory);
            }
            else if (!Directory.Exists(workingDirectory))
            {
                throw new DirectoryNotFoundException("The working directory '" + workingDirectory + "' does not exist on this Harbor host.");
            }

            // The final-message artifact is written outside the working directory (never into a dock worktree) and sent
            // back just before the exit.
            string? finalMessageFilePath = null;
            if (request.ReturnFinalMessage)
            {
                string finalDirectory = Path.Combine(_ScratchRoot, "final");
                Directory.CreateDirectory(finalDirectory);
                finalMessageFilePath = Path.Combine(finalDirectory, SafeName(jobId) + ".txt");
            }

            // Keep the job's output on this machine too, so its log can be read here whether or not the Admiral is.
            HarborJobInfo jobInfo = HarborJobInfo.FromLaunch(request, DateTime.UtcNow);
            HarborJobLog? jobLog = null;
            if (JobLogs != null)
            {
                jobLog = HarborJobLog.TryOpen(JobLogs, jobInfo, workingDirectory, out string? logError);
                if (jobLog == null) _Logging.Warn("[LocalHarborJobRunner] could not open the log for job " + jobId + ": " + (logError ?? "unknown error").TrimEnd('.'));
                else _LogPaths[jobId] = jobLog.FilePath;
            }

            // A passthrough mission's job log shows the decoded, readable lines (written by the observer below), not the
            // raw events.
            Action<HarborOutputStreamEnum, string> report = (stream, line) =>
            {
                if (!(missionPassthrough && stream == HarborOutputStreamEnum.Stdout)) jobLog?.WriteOutput(stream, line);
                onOutput(stream, line);
            };

            runtime.OnProcessStarted += processId =>
            {
                _Jobs[jobId] = new JobEntry(runtime, processId);
                ProcessLedger?.Record(jobId, processId);
                onStarted(processId);
            };

            // Report stdout and stderr on their own streams, as a local run raises them: the Admiral's mission lifecycle
            // consumes both, while chat and planning read only stdout (CLI stderr banners stay out of a reply).
            if (runtime is BaseAgentRuntime split)
            {
                split.OnStdoutReceived += (processId, line) => report(HarborOutputStreamEnum.Stdout, line);
                split.OnStderrReceived += (processId, line) => report(HarborOutputStreamEnum.Stderr, line);
            }
            else
            {
                runtime.OnOutputReceived += (processId, line) => report(HarborOutputStreamEnum.Stdout, line);
            }

            if (request.ReturnProviderErrors)
                runtime.OnProviderError += (processId, error) =>
                    report(HarborOutputStreamEnum.ProviderError, System.Text.Json.JsonSerializer.Serialize(error));

            runtime.OnActivity += (processId, activity) =>
            {
                jobLog?.WriteActivity(activity);
                ReportActivity(jobId, activity);
            };

            // Launches whose raw events go to the Admiral unchanged: read the same events here for the Running now list
            // (and, for a passthrough mission, the readable job log); the output reported to the Admiral is not changed.
            MissionStreamDecoder? observer = observeEvents ? MissionStreamDecoder.For(runtimeType) : null;
            object observerLock = new object();
            if (observer != null)
            {
                runtime.OnStdoutReceived += (processId, line) =>
                {
                    MissionStreamDecodeResult observed;
                    lock (observerLock) observed = observer.Decode(line, DateTime.UtcNow);
                    if (missionPassthrough && !observed.Structured) jobLog?.WriteOutput(HarborOutputStreamEnum.Stdout, line);
                    ObserveDecoded(jobId, observed, missionPassthrough ? jobLog : null);
                };
            }

            runtime.OnProcessExited += (processId, exitCode) =>
            {
                if (observer != null)
                {
                    MissionStreamDecodeResult rest;
                    lock (observerLock) rest = observer.Flush(DateTime.UtcNow);
                    ObserveDecoded(jobId, rest, missionPassthrough ? jobLog : null);
                }

                _Jobs.TryRemove(jobId, out JobEntry? _);
                ProcessLedger?.Remove(jobId);
                _LogPaths.TryRemove(jobId, out string? _);
                SendFinalMessage(finalMessageFilePath, report);
                TryDeleteDirectory(scratchDirectory);
                jobLog?.WriteExit(exitCode ?? -1, DateTime.UtcNow, jobInfo.StartedUtc);
                jobLog?.Dispose();
                onExited(exitCode ?? -1);
            };

            _Logging.Info("[LocalHarborJobRunner] launching " + runtimeType + " for job " + jobId + " in " + workingDirectory);

            // Rebuild the captain the Admiral launched from what the request carries: its runtime options (a Mux
            // captain's endpoint, config directory, and so on), its reasoning effort, and whether the policy the Admiral
            // resolved lets it run with the bypass flag. The Harbor has no database, so
            // all of it travels in the launch request; fields an older Admiral does not send keep the defaults.
            Armada.Core.Models.Captain? launchCaptain = null;
            if (request.AutoApprove.HasValue || !String.IsNullOrWhiteSpace(request.RuntimeOptionsJson) || request.ReasoningEffort.HasValue)
            {
                launchCaptain = new Armada.Core.Models.Captain("harbor-job-" + jobId);
                launchCaptain.Runtime = runtimeType;
                launchCaptain.RuntimeOptionsJson = request.RuntimeOptionsJson;
                launchCaptain.ReasoningEffort = request.ReasoningEffort;
                launchCaptain = CaptainRuntimeOptions.WithEffectiveAutoApprove(launchCaptain, request.AutoApprove);
            }

            // Bind the captain's Armada MCP connection to the run token the Admiral shipped (O-04): the API
            // endpoint runtime reads ARMADA_MCP_URL / ARMADA_MCP_TOKEN; CLI runtimes get the same scoped
            // configuration as a local mission launch, against the MCP URL the Admiral advertised in the handshake.
            Dictionary<string, string> environment = new Dictionary<string, string>(request.Environment ?? new Dictionary<string, string>());
            if (!environment.ContainsKey(LineageTrace.TraceParentVariable) && LineageTrace.Accept(request.TraceParent) is string traceParent) environment[LineageTrace.TraceParentVariable] = traceParent;
            // A launch without a scoped binding must not inherit the Harbor process's credentials.
            environment[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = String.Empty;
            environment["ARMADA_MCP_URL"] = String.Empty;
            bool bindMcp = false;
            // Also without a token: the address is what this host's own Armada entries are recognized by, to keep them out.
            if (runtime is BaseAgentRuntime addressed) addressed.McpUrl = mcpBaseUrl;
            if (!String.IsNullOrEmpty(request.McpSessionToken) && !String.IsNullOrWhiteSpace(mcpBaseUrl))
            {
                environment[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = request.McpSessionToken!;
                environment["ARMADA_MCP_URL"] = mcpBaseUrl!;
                if (runtime is BaseAgentRuntime hosted)
                {
                    if (Uri.TryCreate(mcpBaseUrl, UriKind.Absolute, out Uri? mcpUri) && (mcpUri.Scheme == Uri.UriSchemeHttp || mcpUri.Scheme == Uri.UriSchemeHttps))
                    {
                        hosted.McpSessionToken = request.McpSessionToken;
                        bindMcp = true;
                    }
                    else
                    {
                        _Logging.Warn("[LocalHarborJobRunner] advertised MCP URL " + mcpBaseUrl + " is not an http or https URL; job " + jobId + " runs without Armada's tools");
                    }
                }
            }

            // Approve in Armada: the CLI's permission prompts go to Armada's prompt tool on the scoped MCP server bound above.
            // Without that binding the tool is unreachable, so the launch stays as the auto-approve option says (Refuse).
            bool asks = false;
            if (request.CliPermissionPolicy == Armada.Core.Enums.CliPermissionPolicyEnum.ApproveInArmada)
            {
                bool prompts = bindMcp && CliPermissionPromptSetup.Configure(runtime, Armada.Core.Enums.CliPermissionPolicyEnum.ApproveInArmada, request.PermissionPromptTimeoutSeconds ?? 600);
                asks = prompts;
                string note = prompts
                    ? "permission prompts go to Armada (Approve in Armada)"
                    : "Approve in Armada runs as Refuse here (" + (bindMcp ? "this host's " + runtimeType + " cannot send permission prompts" : "no scoped MCP binding") + ")";
                _Logging.Info("[LocalHarborJobRunner] job " + jobId + ": " + note);
                jobLog?.WriteNote(note);
            }

            if (request.CliPermissionPolicy.HasValue && request.CliPermissionPolicy != Armada.Core.Enums.CliPermissionPolicyEnum.ApproveInArmada)
                CliPermissionPromptSetup.Configure(runtime, request.CliPermissionPolicy.Value, request.PermissionPromptTimeoutSeconds ?? 600);

            SecretRunMaterial? secrets = null;
            SecretMcpRelay? relay = null;
            try
            {
                if (request.AskEveryTool && !asks) throw new NotSupportedException("This host cannot send permission prompts to Armada for " + runtimeType + ", so it cannot run a Publish stage.");
                if (request.Secrets != null && request.Secrets.Count > 0 && !String.IsNullOrEmpty(request.McpSessionToken)
                    && Uri.TryCreate(mcpBaseUrl, UriKind.Absolute, out Uri? admiral) && (admiral.Scheme == Uri.UriSchemeHttp || admiral.Scheme == Uri.UriSchemeHttps))
                {
                    // The run may hold a value that the Admiral never learns, so its calls to Armada lose it here.
                    relay = SecretMcpRelay.Start(mcpBaseUrl!, request.McpSessionToken!, _Logging);
                    SecretMcpRelay started = relay;
                    runtime.OnProcessExited += (processId, exitCode) => _ = started.DisposeAsync().AsTask();
                    environment[CaptainThreadMcpPlanner.TokenEnvironmentVariable] = relay.Token;
                    environment["ARMADA_MCP_URL"] = relay.Url;
                    if (runtime is BaseAgentRuntime relayed && bindMcp)
                    {
                        relayed.McpSessionToken = relay.Token;
                        relayed.McpRelayUrl = relay.Url;
                    }
                }

                if (request.Secrets != null && request.Secrets.Count > 0)
                {
                    if (!(runtime is ISecretReceiver receiver)) throw new NotSupportedException(runtimeType + " cannot be given secrets on this host.");
                    secrets = await Secrets.ReceiveAsync(request.Secrets, token).ConfigureAwait(false);
                    receiver.SecretMaterial = secrets;
                    foreach (SecretWithheld failed in secrets.Failed) jobLog?.WriteNote("secret " + failed.SecretName + " was not delivered: " + failed.Message);
                    foreach (SecretDelivery delivery in secrets.Delivered) jobLog?.WriteNote("secret " + delivery.SecretName + " delivered as " + delivery.VariableName);
                    onOutput(HarborOutputStreamEnum.Secrets, System.Text.Json.JsonSerializer.Serialize(new HarborSecretReport
                    {
                        DeliveredGrantIds = secrets.Delivered.Select(d => d.GrantId).Distinct(StringComparer.Ordinal).ToList(),
                        Failed = secrets.Failed.ToList()
                    }));
                    if (request.AskEveryTool && secrets.Failed.Count > 0) throw new InvalidOperationException("The key of the Publish stage could not be delivered on this host: " + secrets.Failed[0].Message);
                }

                if (request.ToolServers != null && request.ToolServers.Count > 0)
                {
                    if (!(runtime is BaseAgentRuntime served)) throw new NotSupportedException(runtimeType + " cannot be given tool servers on this host.");
                    served.ToolServers = HarborToolServers.Ready(request, secrets, note => jobLog?.WriteNote(note));
                }

                // The runtime login the Admiral named (ML-2.7): its directory is resolved and validated here, on this host,
                // when the runtime starts; a missing directory fails the launch with a typed runtime-login error.
                Armada.Core.Models.RuntimeLogin? login = Armada.Runtimes.Logins.RuntimeLoginBinding.BindHarborRequest(runtime, request, runtimeType);
                if (login != null) jobLog?.WriteNote("runs as runtime login " + login.Id + " (" + login.Mode + ")");
                await runtime.StartAsync(
                    workingDirectory,
                    request.Prompt ?? string.Empty,
                    environment,
                    finalMessageFilePath: finalMessageFilePath,
                    model: request.Model,
                    captain: launchCaptain,
                    isolateLaunch: true,
                    showThinking: request.ShowThinking,
                    // An API endpoint run lives in this process under the token it is started with. The token here ends with
                    // the link session, and a job outlives that; StopAsync ends the run.
                    token: runtimeType == AgentRuntimeEnum.ApiEndpoint ? CancellationToken.None : token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (secrets != null) await secrets.DisposeAsync().ConfigureAwait(false);
                if (relay != null) await relay.DisposeAsync().ConfigureAwait(false);
                _LogPaths.TryRemove(jobId, out string? _);
                jobLog?.WriteNote("launch failed: " + ex.Message);
                jobLog?.Dispose();
                TryDeleteDirectory(scratchDirectory);
                TryDeleteFile(finalMessageFilePath);
                throw;
            }
        }

        /// <inheritdoc />
        public async Task StopAsync(string jobId, int gracefulTimeoutMs, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return;
            if (_Jobs.TryRemove(jobId, out JobEntry? entry))
                await entry!.Runtime.StopAsync(entry.ProcessId, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public string? LogPathOf(string jobId)
        {
            if (String.IsNullOrEmpty(jobId)) return null;
            return _LogPaths.TryGetValue(jobId, out string? path) ? path : null;
        }

        /// <inheritdoc />
        public string? ResolveWorkingDirectory(HarborLaunchRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (UsesScratchDirectory(request)) return Path.Combine(_ScratchRoot, "scratch", SafeName(request.JobId));
            if (String.IsNullOrWhiteSpace(request.WorkingDirectory)) return null;
            return RequestedDirectory(request);
        }

        #endregion

        #region Private-Methods

        private async System.Threading.Tasks.Task DiscoverContextAsync(HarborInferenceEndpoint? shipped, Armada.Core.Models.ModelEndpoint snapshot, string? model, System.Threading.CancellationToken token)
        {
            if (snapshot.InferenceOptions.ContextLength.HasValue || !ModelContextDiscovery.Applies(snapshot)) return;
            Armada.Core.Models.ModelContextDiscoveryResult found = await ModelContextDiscovery.DiscoverAsync(snapshot, model, token).ConfigureAwait(false);
            if (!found.Found)
            {
                // A window the Admiral shipped still applies; it is not reported back as this Harbor's own.
                if (shipped != null) shipped.DiscoveredContextLength = null;
                DiscoveredContexts?.Record(new HarborDiscoveredContext { EndpointName = snapshot.Name, Model = model, Reason = found.Reason });
                _Logging.Debug("[LocalHarborJobRunner] no context window for " + snapshot.Name + ": " + found.Reason);
                return;
            }

            ModelContextDiscovery.Apply(snapshot, found, DateTime.UtcNow);
            DiscoveredContexts?.Record(new HarborDiscoveredContext { EndpointName = snapshot.Name, Model = model, ContextLength = found.ContextLength, Source = found.Source });
            if (shipped != null)
            {
                shipped.DiscoveredContextLength = found.ContextLength;
                shipped.DiscoveredContextSource = found.Source;
            }
        }

        /// <summary>
        /// Whether a launch runs in a per-job scratch directory: the request allows one and names no directory that
        /// exists on this host (the Admiral's own paths are not valid here).
        /// </summary>
        private static bool UsesScratchDirectory(HarborLaunchRequest request)
        {
            return request.ScratchWorkingDirectory
                && (String.IsNullOrWhiteSpace(request.WorkingDirectory) || !Directory.Exists(RequestedDirectory(request)));
        }

        // The requested working directory with a leading ~ expanded to this host's home directory (a conversation
        // can name a folder such as ~/Code, meaning the Harbor machine's home).
        private static string? RequestedDirectory(HarborLaunchRequest request)
        {
            return Armada.Core.Hosting.HomePath.Expand(request.WorkingDirectory);
        }

        private void SendFinalMessage(string? finalMessageFilePath, Action<HarborOutputStreamEnum, string> onOutput)
        {
            if (finalMessageFilePath == null) return;
            try
            {
                if (File.Exists(finalMessageFilePath))
                {
                    string text = File.ReadAllText(finalMessageFilePath);
                    if (text.Length > _MaxFinalMessageChars) text = text.Substring(0, _MaxFinalMessageChars);
                    if (!String.IsNullOrWhiteSpace(text)) onOutput(HarborOutputStreamEnum.FinalMessage, text);
                }
            }
            catch (Exception e)
            {
                _Logging.Warn("[LocalHarborJobRunner] could not read the final message " + finalMessageFilePath + ": " + e.Message);
            }
            finally
            {
                TryDeleteFile(finalMessageFilePath);
            }
        }

        private void ObserveDecoded(string jobId, MissionStreamDecodeResult decoded, HarborJobLog? jobLog)
        {
            foreach (Armada.Core.Models.RuntimeActivity activity in decoded.Activities)
            {
                jobLog?.WriteActivity(activity);
                ReportActivity(jobId, activity);
            }

            if (jobLog == null) return;
            foreach (string line in decoded.TranscriptLines) jobLog.WriteOutput(HarborOutputStreamEnum.Stderr, line);
            foreach (string line in decoded.OutputLines) jobLog.WriteOutput(HarborOutputStreamEnum.Stdout, line);
        }

        private void ReportActivity(string jobId, Armada.Core.Models.RuntimeActivity activity)
        {
            try { ActivityReported?.Invoke(jobId, activity); }
            catch (Exception e) { _Logging.Debug("[LocalHarborJobRunner] activity of job " + jobId + " not reported: " + e.Message.TrimEnd('.')); }
        }

        private static string SafeName(string jobId)
        {
            if (String.IsNullOrWhiteSpace(jobId)) return Guid.NewGuid().ToString("N");
            char[] chars = jobId.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (!Char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_') chars[i] = '_';
            }
            return new string(chars);
        }

        private static void TryDeleteDirectory(string? path)
        {
            if (String.IsNullOrEmpty(path)) return;
            try { if (Directory.Exists(path)) Directory.Delete(path, true); }
            catch { }
        }

        private static void TryDeleteFile(string? path)
        {
            if (String.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }

        #endregion

        #region Private-Members-Types

        private sealed class JobEntry
        {
            public IAgentRuntime Runtime { get; }

            public int ProcessId { get; }

            public JobEntry(IAgentRuntime runtime, int processId)
            {
                Runtime = runtime;
                ProcessId = processId;
            }
        }

        #endregion
    }
}
