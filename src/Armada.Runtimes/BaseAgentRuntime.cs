namespace Armada.Runtimes
{
    using System.Diagnostics;
    using System.Text;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Services;
    using Armada.Runtimes.Interfaces;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// Base implementation for agent runtimes with common process management.
    /// </summary>
    public abstract class BaseAgentRuntime : IAgentRuntime, IRawStdoutSource, IRuntimeLoginAware, ISecretReceiver
    {
        #region Public-Members

        /// <summary>
        /// Runtime display name.
        /// </summary>
        public abstract string Name { get; }

        /// <summary>
        /// Whether this runtime supports session resume.
        /// </summary>
        public abstract bool SupportsResume { get; }

        /// <summary>
        /// Event raised when the agent writes a line to either stdout or stderr.
        /// </summary>
        public event Action<int, string>? OnOutputReceived;

        /// <summary>
        /// Event raised only when the agent writes a line to stdout (never stderr). Interactive consumers
        /// (chat, planning) subscribe here so CLI stderr banners are excluded from the captured reply.
        /// </summary>
        public event Action<int, string>? OnStdoutReceived;

        /// <summary>
        /// Event raised for each non-empty stdout line exactly as the CLI wrote it, before any structured decoding (see
        /// <see cref="IRawStdoutSource"/>). Without structured decoding it carries the same lines as
        /// <see cref="OnStdoutReceived"/>.
        /// </summary>
        public event Action<int, string>? OnRawStdoutReceived;

        /// <summary>
        /// Event raised only when the agent writes a line to stderr (every such line is also raised on
        /// <see cref="OnOutputReceived"/>). A Harbor uses it to report stdout and stderr on separate streams.
        /// </summary>
        public event Action<int, string>? OnStderrReceived;

        /// <summary>
        /// Event raised immediately after the agent process starts and a PID is available.
        /// </summary>
        public event Action<int>? OnProcessStarted;

        /// <summary>
        /// Event raised when the agent process exits.
        /// Parameters: processId, exitCode (null if unavailable).
        /// </summary>
        public event Action<int, int?>? OnProcessExited;

        /// <summary>
        /// Event raised when the runtime reports a structured provider error. Base runtimes raise it for output lines
        /// that <see cref="TryParseProviderError"/> recognizes as the CLI's own protocol error.
        /// </summary>
        public event Action<int, RuntimeProviderError>? OnProviderError;

        /// <summary>
        /// Event raised for each activity the captain reports in its structured output (a tool call it started, text it
        /// wrote, or reasoning) while <see cref="StructuredProgress"/> is in effect.
        /// </summary>
        public event Action<int, RuntimeActivity>? OnActivity;

        /// <summary>
        /// When true, a mission launch runs the CLI with its structured output (Claude Code stream-json, Codex exec
        /// --json) so its progress is visible while it runs. Each structured stdout line is decoded
        /// (<see cref="Armada.Core.Services.MissionStreamDecoder"/>): the readable output the CLI prints in text mode (the
        /// final reply, protocol lines) is raised on <see cref="OnOutputReceived"/> and <see cref="OnStdoutReceived"/> and
        /// written to the log as before, and each activity is raised on <see cref="OnActivity"/> and written to the log as
        /// "&gt; " and its summary. Ignored by runtimes without structured output and by an interactive launch that
        /// already streams JSON (chat). Default false.
        /// </summary>
        public bool StructuredProgress { get; set; } = false;

        /// <summary>
        /// Run the harness in its own read-only mode: no file edits and no commands that change anything. Set for a shadow
        /// run (AG-3.7). A runtime whose <see cref="SupportsReadOnly"/> is false refuses to start with it set.
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// Whether the harness has a read-only mode Armada can turn on. False unless a runtime says otherwise.
        /// </summary>
        public virtual bool SupportsReadOnly => false;

        /// <summary>
        /// Whether every tool call of the launch is put to Armada first, whatever the CLI's own settings allow (AG-8.12). Set
        /// for a Publish stage, together with Approve in Armada. The process then also inherits no variable of the host that
        /// looks like a credential, except those of its own harness.
        /// </summary>
        public bool AskEveryTool { get; set; } = false;

        /// <summary>
        /// Whether this runtime can be held to <see cref="AskEveryTool"/>.
        /// </summary>
        public virtual bool SupportsAskEveryTool => false;

        /// <summary>
        /// When true together with <see cref="StructuredProgress"/>, the CLI still runs with its structured mission output
        /// (Claude Code stream-json without partial messages, Codex exec --json, Mux jsonl), but the runtime does not
        /// decode it: every stdout line is raised unchanged on <see cref="OnOutputReceived"/> and
        /// <see cref="OnStdoutReceived"/>, so a consumer elsewhere (the Admiral, for a mission run on a Harbor) decodes
        /// the raw events itself. Default false.
        /// </summary>
        public bool StructuredPassthrough { get; set; } = false;

        /// <summary>
        /// Milliseconds to wait for an agent process to exit gracefully (after SIGTERM on Unix) before it
        /// is force-killed during <see cref="StopAsync"/>. Defaults to 10000 (10s) for production. Test
        /// harnesses lower this so recalling agents does not block on the full graceful window. Clamped to
        /// a non-negative value on set.
        /// </summary>
        public static int GracefulStopTimeoutMs
        {
            get => _GracefulStopTimeoutMs;
            set => _GracefulStopTimeoutMs = value < 0 ? 0 : value;
        }

        /// <summary>
        /// When an agent process exits, how long to wait for its redirected stdout and stderr to be read to the end before
        /// raising <see cref="OnProcessExited"/> and disposing the process, in milliseconds. Default 5000, minimum 0,
        /// maximum 60000. The bound only matters when a child the agent left behind still holds the pipes open.
        /// </summary>
        public static int OutputDrainTimeoutMs
        {
            get => _OutputDrainTimeoutMs;
            set => _OutputDrainTimeoutMs = value < 0 ? 0 : (value > 60000 ? 60000 : value);
        }

        /// <summary>
        /// The run token of this launch. The launch's MCP configuration sends it to Armada as an X-Token header and is written to
        /// a directory of its own that is deleted when the process exits. Default null: the process gets no Armada server.
        /// </summary>
        public string? McpSessionToken { get; set; } = null;

        /// <summary>
        /// The harness session of this launch, chosen by Armada, or null to let the harness choose (AG-5.13). Only a runtime
        /// whose <see cref="SupportsResume"/> is true reads it.
        /// </summary>
        public string? SessionId { get; set; } = null;

        /// <summary>
        /// Whether this launch continues <see cref="SessionId"/> instead of starting it.
        /// </summary>
        public bool ResumeSession { get; set; } = false;

        /// <summary>
        /// Address to connect to in place of <see cref="McpUrl"/>, or null. A Harbor's relay for a run with secrets (AG-8.7). The
        /// host's own entries are still recognized by <see cref="McpUrl"/>.
        /// </summary>
        public string? McpRelayUrl { get; set; } = null;

        /// <summary>
        /// Armada's full MCP URL when it is not <c>http://host:port/mcp</c> (a Harbor may be given an https address), or null to
        /// use <see cref="McpHost"/> and the port passed to <see cref="StartAsync"/>.
        /// </summary>
        public string? McpUrl { get; set; } = null;

        /// <inheritdoc />
        public SecretRunMaterial? SecretMaterial { get; set; } = null;

        /// <summary>
        /// Tool servers of this run (AG-6.10), written into its MCP configuration beside Armada's entry.
        /// </summary>
        public List<Armada.Core.Models.ToolServerLaunchEntry> ToolServers { get; set; } = new List<Armada.Core.Models.ToolServerLaunchEntry>();

        /// <summary>
        /// Host placed in the Armada MCP URLs written for a launch. The Admiral's MCP listener
        /// only answers requests whose Host matches the name it was bound with, so the caller sets this from
        /// <see cref="Armada.Core.Services.ArmadaMcpConfigBuilder.ClientHostFor"/> of the configured REST hostname.
        /// Default "localhost"; null or empty also means localhost.
        /// </summary>
        public string McpHost
        {
            get => _McpHost;
            set => _McpHost = String.IsNullOrWhiteSpace(value) ? Armada.Core.Services.ArmadaMcpConfigBuilder.DefaultHost : value;
        }

        /// <summary>
        /// The runtime login the next launch runs as, set by <see cref="RuntimeLoginBinding"/> before
        /// <see cref="StartAsync"/>. Null (default) or a host default login launches exactly as in 1.5.0. A bound login points
        /// the harness at its config directory (or API key) through <see cref="LoginPlanner"/>, strips inherited credential
        /// variables first, applies the login's variables last (so they win over caller, runtime and isolation values), and
        /// holds a shared lease on the login in <see cref="LoginLeases"/> until the process exits.
        /// </summary>
        public Armada.Core.Models.RuntimeLogin? Login { get; set; } = null;

        /// <summary>
        /// The harness version the last launch observed (set by a runtime that checks its CLI before a login session, such
        /// as Antigravity), or null. Reset at the start of every launch.
        /// </summary>
        public string? LaunchedHarnessVersion { get; protected set; } = null;

        /// <summary>
        /// Planner that turns <see cref="Login"/> into the launch's environment and arguments. Default
        /// <see cref="RuntimeLoginHost.Planner"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RuntimeLoginEnvironmentPlanner LoginPlanner
        {
            get => _LoginPlanner ?? RuntimeLoginHost.Planner;
            set => _LoginPlanner = value ?? throw new ArgumentNullException(nameof(LoginPlanner));
        }

        /// <summary>
        /// Per-login leases of this host. Default <see cref="RuntimeLoginHost.Leases"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RuntimeLoginLeases LoginLeases
        {
            get => _LoginLeases ?? RuntimeLoginHost.Leases;
            set => _LoginLeases = value ?? throw new ArgumentNullException(nameof(LoginLeases));
        }

        /// <summary>
        /// Resolves the CLI for a direct launch (npm Windows shims to node and the JavaScript entry). Default
        /// <see cref="CliExecutableResolver.Default"/>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public CliExecutableResolver ExecutableResolver
        {
            get => _ExecutableResolver;
            set => _ExecutableResolver = value ?? throw new ArgumentNullException(nameof(ExecutableResolver));
        }

        #endregion

        #region Private-Members

        private string _McpHost = Armada.Core.Services.ArmadaMcpConfigBuilder.DefaultHost;
        private RuntimeLoginEnvironmentPlanner? _LoginPlanner = null;
        private RuntimeLoginLeases? _LoginLeases = null;
        private CliExecutableResolver _ExecutableResolver = CliExecutableResolver.Default;

        private string _Header = "[BaseAgentRuntime] ";
        private LoggingModule _Logging;
        /// <summary>
        /// The Admiral's default MCP port: what an Armada entry is recognized by when a launch names no port.
        /// </summary>
        private const int _DefaultMcpPort = 7891;

        private static int _GracefulStopTimeoutMs = 10000;
        private const int _KillWaitMs = 5000;
        private static int _OutputDrainTimeoutMs = 5000;

        // UTF-8 without a byte order mark for the agent's stdin. Encoding.UTF8 emits a BOM preamble, and Process.Start
        // builds the stdin writer with AutoFlush, whose setter flushes immediately: the BOM was written to the pipe
        // inside Process.Start (an agent that had already exited made Start throw "Broken pipe", escaping the guarded
        // prompt write), and every prompt the agent read began with a stray U+FEFF.
        private static readonly UTF8Encoding _StdinEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        // Process start failures meaning "not found": ENOENT (2) on Unix; ERROR_FILE_NOT_FOUND (2), ERROR_PATH_NOT_FOUND (3)
        // and ERROR_DIRECTORY (267, an invalid working directory) on Windows.
        private static readonly int[] _NotFoundErrors = new int[] { 2, 3, 267 };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public BaseAgentRuntime(LoggingModule logging)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start an agent process.
        /// </summary>
        /// <param name="workingDirectory">Working directory for the agent.</param>
        /// <param name="prompt">Prompt/instructions for the agent.</param>
        /// <param name="environment">Optional environment variables.</param>
        /// <param name="logFilePath">Optional path to write agent stdout/stderr output.</param>
        /// <param name="finalMessageFilePath">Optional path to write the agent's final response artifact.</param>
        /// <param name="model">Optional model override.</param>
        /// <param name="captain">Optional captain metadata used by runtimes that need persisted runtime-specific options.</param>
        /// <param name="isolateLaunch">Keep the person's own Armada entry out of the process and give it Armada's tools only with
        /// <see cref="McpSessionToken"/>. Default true; false is for a check that starts no agent.</param>
        /// <param name="mcpPort">The Admiral MCP port.</param>
        /// <param name="showThinking">When true, ask the runtime to surface the model's reasoning for this run
        /// (honored by runtimes with a thinking channel, e.g. Mux).</param>
        /// <param name="token">Cancellation token.</param>
        public virtual async Task<int> StartAsync(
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
            if (String.IsNullOrEmpty(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (String.IsNullOrEmpty(prompt)) throw new ArgumentNullException(nameof(prompt));

            ShowThinking = showThinking;
            LaunchedHarnessVersion = null;
            BeginLaunch(finalMessageFilePath);
            string command = GetCommand();
            HarnessLaunchGuard.Check(command);

            // Runtime login (ML-2.1, ML-2.2, ML-2.14): resolve and check the login's directory (and API key) on this host
            // before anything is written. A missing directory fails the launch instead of silently using the host default
            // login. Arguments that would replace the login's directory or credential store are refused.
            RuntimeLoginLaunchPlan loginPlan = LoginPlanner.Plan(RuntimeType, Login);
            ActiveLoginPlan = loginPlan;
            List<string> args = BuildArguments(workingDirectory, prompt, model, finalMessageFilePath, captain);
            if (loginPlan.IsBound)
            {
                LoginPlanner.ValidateArguments(RuntimeType, args);
                if (loginPlan.AccessWarning != null) _Logging.Warn(_Header + loginPlan.AccessWarning);
            }

            // The process reaches Armada as the run it is, or not at all. The person's own entry in the CLI's configuration holds
            // that person's harness token, so it is kept out of every launch, and a CLI that loads it regardless is not started.
            Armada.Core.Services.CaptainLaunchIsolationPlan isolationPlan = new Armada.Core.Services.CaptainLaunchIsolationPlan();
            string? perLaunchConfigDirectory = null;
            List<Armada.Core.Services.IsolationConfigFile> removeAfterExit = new List<Armada.Core.Services.IsolationConfigFile>();
            if (isolateLaunch)
            {
                string scopedConfigDirectory = Path.Combine(Path.GetTempPath(), "armada", "isolation", "launch-" + Guid.NewGuid().ToString("N"));
                Armada.Core.Services.CaptainThreadMcpPlanRequest isolationRequest = new Armada.Core.Services.CaptainThreadMcpPlanRequest
                {
                    Runtime = RuntimeType,
                    McpPort = mcpPort > 0 ? mcpPort : _DefaultMcpPort,
                    McpHost = McpHost,
                    ScopedConfigDirectory = scopedConfigDirectory,
                    WorkingDirectory = workingDirectory,
                    SessionToken = McpSessionToken ?? String.Empty,
                    LoginConfigDirectory = loginPlan.ConfigDirectory,
                    ToolServers = ToolServers,
                    AskEveryTool = AskEveryTool
                };
                if (Uri.TryCreate(McpUrl, UriKind.Absolute, out Uri? mcpUri))
                {
                    isolationRequest.McpUrl = McpRelayUrl ?? McpUrl;
                    isolationRequest.McpPort = mcpUri.Port;
                    isolationRequest.McpHost = mcpUri.Host;
                }

                PopulateHostMcpConfiguration(isolationRequest);
                isolationPlan = Armada.Core.Services.CaptainLaunchIsolationPlanner.Plan(isolationRequest);
                if (isolationPlan.UnavoidableHostEntries.Count > 0)
                    throw new Armada.Core.Services.RuntimeLoginUnavailableException(RuntimeType, Login?.Id, DescribeUnavoidableEntries(isolationPlan.UnavoidableHostEntries));

                foreach (Armada.Core.Services.IsolationConfigFile file in isolationPlan.FilesToWrite)
                {
                    string baseDirectory = file.RelativeToWorkingDirectory ? workingDirectory : scopedConfigDirectory;
                    string absolutePath = Path.Combine(baseDirectory, file.RelativePath);
                    if (file.RelativeToWorkingDirectory)
                    {
                        if (file.ExcludeFromGit) await ExcludeFromGitAsync(workingDirectory, file.RelativePath, token).ConfigureAwait(false);
                        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath)!);
                        if (file.RemoveAfterExit) removeAfterExit.Add(file);
                    }
                    else
                    {
                        perLaunchConfigDirectory = scopedConfigDirectory;
                        CreatePrivateDirectory(scopedConfigDirectory);
                    }

                    File.WriteAllText(absolutePath, file.Contents);
                    if (!OperatingSystem.IsWindows() && !file.RelativeToWorkingDirectory) File.SetUnixFileMode(absolutePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }

                AppendLaunchArguments(args, isolationPlan.ExtraArguments);
                _Logging.Debug(_Header + RuntimeType + " launch is connected to " + (String.IsNullOrEmpty(McpSessionToken) ? "no Armada tools" : "Armada with its run token"));
            }

            // The login's own arguments (Codex: the file credential store) go after the launch plan's.
            if (loginPlan.ExtraArguments.Count > 0) AppendLaunchArguments(args, loginPlan.ExtraArguments);

            // Windows: an npm .cmd shim runs as node plus its JavaScript entry, so arguments never pass through cmd.exe.
            ResolvedCliCommand resolvedCommand = _ExecutableResolver.ResolveForLaunch(command);
            if (resolvedCommand.PrefixArguments.Count > 0) args.InsertRange(0, resolvedCommand.PrefixArguments);

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = resolvedCommand.FileName,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = _StdinEncoding,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                CreateNoWindow = true
            };

            // Armada's own variables configure the Admiral and stay with it. What this run needs of them is set below.
            LaunchEnvironment.Strip(startInfo.Environment);
            if (AskEveryTool) LaunchEnvironment.StripCredentials(startInfo.Environment);

            // A bound login never inherits the host's credentials: strip them before anything else is applied.
            loginPlan.StripInherited(startInfo.Environment);

            // Cross-runtime hardening: captains frequently shell out to `dotnet`, and MSBuild node reuse
            // leaves orphaned build-server processes behind after a mission; disable it at launch. Opt out
            // of dotnet CLI telemetry so it does not add noise to captured captain output. Set before the
            // caller-supplied environment and ApplyEnvironment so a runtime can still override if needed.
            startInfo.Environment["MSBUILDDISABLENODEREUSE"] = "1";
            startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            if (environment != null)
            {
                foreach (KeyValuePair<string, string> kvp in environment)
                {
                    startInfo.Environment[kvp.Key] = kvp.Value;
                }
            }

            ApplyEnvironment(startInfo, captain);

            // The granted secrets of this run, for this process alone (AG-8.5). What follows still wins.
            SecretRunMaterial? secrets = SecretMaterial;
            SecretMaterial = null;
            if (secrets != null)
            {
                foreach (KeyValuePair<string, string> kvp in secrets.Environment) startInfo.Environment[kvp.Key] = kvp.Value;
            }

            // Apply isolation environment overrides last so a scoped HOME/CODEX_HOME/MUX_CONFIG_DIR wins
            // over any inherited or runtime-default value.
            foreach (KeyValuePair<string, string> kvp in isolationPlan.EnvironmentOverrides)
            {
                startInfo.Environment[kvp.Key] = kvp.Value;
            }

            // The login's variables are applied last, so the login always wins for credential locations.
            loginPlan.ApplyOverrides(startInfo.Environment);

            // Credential session of the login this launch runs as (the macOS Keychain bridge for a Claude Code login, the
            // agy capability check for an Antigravity Google account). It begins below, once the login's shared lease is
            // held, and ends after the process exits and before the lease is released.
            Armada.Runtimes.Interfaces.IRuntimeCredentialSession? credentialSession = null;

            // Set up optional log file writer
            StreamWriter? logWriter = null;
            if (!String.IsNullOrEmpty(logFilePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(logFilePath)!);
                logWriter = new StreamWriter(logFilePath, append: true) { AutoFlush = true };
                string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
                string argsJoined = String.Join(" ", args);
                // Write the command and its leading arguments on the first line, then the prompt argument (when the
                // prompt is passed as an argument) preserving newlines. The prompt is located by its position in the
                // argument list, not by searching the joined text for a marker.
                string firstFlag = "";
                string promptContent = argsJoined;
                int promptIndex = String.IsNullOrEmpty(prompt) ? -1 : args.IndexOf(prompt);
                if (promptIndex > 0)
                {
                    firstFlag = String.Join(" ", args.GetRange(0, promptIndex)).Trim();
                    promptContent = String.Join(" ", args.GetRange(promptIndex, args.Count - promptIndex));
                }
                await logWriter.WriteLineAsync("[" + timestamp + "] Agent starting: " + command + " " + firstFlag).ConfigureAwait(false);
                await logWriter.WriteLineAsync(promptContent).ConfigureAwait(false);
                if (UsePromptStdin)
                {
                    // The prompt is delivered on stdin rather than as a CLI argument, so it is not part of
                    // the argument list above; log it explicitly so mission logs still capture the prompt.
                    await logWriter.WriteLineAsync(prompt).ConfigureAwait(false);
                }
                await logWriter.WriteLineAsync("").ConfigureAwait(false);
            }

            Process process = new Process { StartInfo = startInfo };

            // A bound launch holds a shared lease on its login for the life of the process, so exclusive login operations
            // (sign-in, rotation, renewal, delete) wait until no mission runs on it (ML-3.12, ML-2.19).
            IDisposable? loginLease = null;

            // Mission progress: decode structured stdout into the readable output text mode prints plus activities.
            // A passthrough launch keeps the structured lines raw for a consumer that decodes them itself.
            Armada.Core.Services.MissionStreamDecoder? decoder = StructuredProgressActive && !StructuredPassthrough ? Armada.Core.Services.MissionStreamDecoder.For(RuntimeType) : null;
            object decoderLock = new object();

            // Captured once after Start: the Exited handler disposes the Process, after which reading process.Id throws.
            // Handlers used to read process.Id on every line, so a line delivered after the exit (common for the last
            // lines of a short-lived process) threw inside the swallowed try and was silently dropped.
            int launchedPid = 0;
            TaskCompletionSource<bool> readersStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            // Every line loses the delivered values before anything else sees it, so no log, event, handoff or upload gets one.
            process.OutputDataReceived += (sender, e) =>
            {
                string? line = DeliveredSecrets.Redact(e.Data);
                if (!String.IsNullOrEmpty(line))
                {
                    try { OnRawStdoutReceived?.Invoke(launchedPid, line); }
                    catch { }
                }

                if (!String.IsNullOrEmpty(line) && decoder != null)
                {
                    _Logging.Debug(_Header + "[stdout] " + line);
                    RaiseProviderErrorIfAny(launchedPid, line, true);
                    Armada.Core.Services.MissionStreamDecodeResult decoded;
                    lock (decoderLock) decoded = decoder.Decode(line, DateTime.UtcNow);
                    if (decoded.Structured)
                    {
                        RaiseDecoded(launchedPid, decoded, logWriter);
                        return;
                    }

                    // Plain text in a structured stream (a CLI warning): handled as text-mode output below, without
                    // parsing it for a provider error a second time.
                    RaisePlainStdout(launchedPid, line, logWriter);
                    return;
                }

                if (!String.IsNullOrEmpty(line))
                {
                    _Logging.Debug(_Header + "[stdout] " + line);
                    try { logWriter?.WriteLine(line); }
                    catch (ObjectDisposedException) { }

                    try { OnOutputReceived?.Invoke(launchedPid, line); }
                    catch { }

                    // stdout-only consumers (chat, planning) rely on this to exclude stderr banners.
                    try { OnStdoutReceived?.Invoke(launchedPid, line); }
                    catch { }

                    RaiseProviderErrorIfAny(launchedPid, line, true);
                }
            };

            process.ErrorDataReceived += (sender, e) =>
            {
                string? line = DeliveredSecrets.Redact(e.Data);
                if (!String.IsNullOrEmpty(line))
                {
                    _Logging.Debug(_Header + "[stderr] " + line);
                    try { logWriter?.WriteLine("[stderr] " + line); }
                    catch (ObjectDisposedException) { }

                    // Treat stderr as runtime output for heartbeat/progress/output capture.
                    // Some agent CLIs emit useful diagnostics or status lines on stderr.
                    try { OnOutputReceived?.Invoke(launchedPid, line); }
                    catch { }

                    try { OnStderrReceived?.Invoke(launchedPid, line); }
                    catch { }

                    RaiseProviderErrorIfAny(launchedPid, line, false);
                }
            };

            // Async so draining output after an exit never blocks a thread-pool thread; the outer catch keeps a fault
            // here from escaping an async event handler and taking down the process.
            process.Exited += async (sender, e) =>
            {
                try
                {
                    // Let the async readers deliver the remaining stdout/stderr lines before subscribers learn of the exit and
                    // before the process (and its streams) is disposed. A process can exit before StartAsync has begun reading
                    // (it raced through its work while the prompt was being written), so first wait for the readers to start;
                    // then WaitForExitAsync completes when both redirected streams reach end of file.
                    await Task.WhenAny(readersStarted.Task, Task.Delay(_OutputDrainTimeoutMs)).ConfigureAwait(false);
                    try
                    {
                        using (CancellationTokenSource drain = new CancellationTokenSource(_OutputDrainTimeoutMs))
                        {
                            await process.WaitForExitAsync(drain.Token).ConfigureAwait(false);
                        }
                    }
                    catch (OperationCanceledException) { }
                    catch (InvalidOperationException) { }

                    // Output a structured stream still held (a Codex message whose turn never completed).
                    if (decoder != null)
                    {
                        Armada.Core.Services.MissionStreamDecodeResult rest;
                        lock (decoderLock) rest = decoder.Flush(DateTime.UtcNow);
                        RaiseDecoded(launchedPid, rest, logWriter);
                    }

                    int? code = null;
                    int processId = launchedPid;
                    if (processId == 0)
                    {
                        try { processId = process.Id; } catch { }
                    }
                    try { code = ((Process?)sender)?.ExitCode; } catch { }

                    // The runtime decides what its CLI's exit means (Mux exits non-zero after a recoverable error even when its
                    // run completed) and may supply the final message the CLI skipped.
                    int? reportedCode = code;
                    try { reportedCode = ResolveExitCode(code); }
                    catch (Exception ex) { _Logging.Warn(_Header + "exit code resolution failed for process " + processId + ": " + ex.Message); }

                    string exitNote = "Agent exited with code " + (code?.ToString() ?? "unknown");
                    if (reportedCode != code)
                        exitNote += " (its run completed; reported as " + (reportedCode?.ToString() ?? "unknown") + ")";
                    try { logWriter?.WriteLine("[" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "] " + exitNote); }
                    catch (ObjectDisposedException) { }
                    logWriter?.Dispose();

                    // A CLI that writes its final message itself wrote it as it was.
                    DeliveredSecretFiles.Redact(finalMessageFilePath);

                    // The files of the run's secrets go with the process, and its leases end.
                    if (secrets != null)
                    {
                        try { await secrets.DisposeAsync().ConfigureAwait(false); }
                        catch (Exception ex) { _Logging.Warn(_Header + "could not remove the secrets of process " + processId + ": " + ex.Message); }
                    }

                    // Launch files written into the working directory (pi's .pi/mcp.json) go before the exit is reported, so
                    // the dock's git status is clean when completion and landing look at it.
                    RemoveLaunchFiles(workingDirectory, removeAfterExit);

                    // Save what the CLI refreshed while it ran (a Claude Code login in the macOS Keychain) before the exit is reported.
                    await EndCredentialSessionAsync(credentialSession, launchedPid).ConfigureAwait(false);

                    // Notify subscribers that the process has exited BEFORE disposing.
                    // Disposing first invalidates the PID, which can cause the health check
                    // to race with the exit handler and trigger spurious recovery.
                    try { OnProcessExited?.Invoke(processId, reportedCode); }
                    catch (Exception ex) { _Logging.Warn(_Header + "error in OnProcessExited handler for process " + processId + ": " + ex.ToString()); }

                    // A per-launch scoped config holds a session token; remove it as soon as the process is gone.
                    RemoveLaunchConfig(perLaunchConfigDirectory);

                    // The credential session ended above, while the lease was still held; now release the login's shared lease.
                    loginLease?.Dispose();

                    // Dispose the Process object to release the working directory handle.
                    // On Windows, undisposed Process objects hold handles on the WorkingDirectory
                    // which prevents dock worktree directories from being deleted.
                    try { process.Dispose(); }
                    catch { }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error handling exit of process " + launchedPid + ": " + ex.ToString());
                }
            };
            process.EnableRaisingEvents = true;

            // Take the login's shared lease, then begin the credential session with the final environment. A failure stops
            // the launch before anything starts.
            try
            {
                if (loginPlan.IsBound && loginPlan.LoginId != null)
                    loginLease = await LoginLeases.AcquireSharedAsync(loginPlan.LoginId, token).ConfigureAwait(false);
                credentialSession = await BeginCredentialSessionAsync(startInfo, captain, loginPlan, token).ConfigureAwait(false);
            }
            catch
            {
                loginLease?.Dispose();
                RemoveFailedLaunch(workingDirectory, removeAfterExit, perLaunchConfigDirectory, logWriter);
                throw;
            }
            if (loginPlan.IsBound) _Logging.Debug(_Header + RuntimeType + " launch runs as " + loginPlan);

            bool started;
            try
            {
                started = process.Start();
            }
            catch (System.ComponentModel.Win32Exception startFailure) when (IsNotFoundError(startFailure.NativeErrorCode))
            {
                // "File not found" is reported for a missing executable and for a missing working directory alike; tell
                // them apart so the caller can say which one (the CLI not installed on this host, or a bad directory).
                RemoveFailedLaunch(workingDirectory, removeAfterExit, perLaunchConfigDirectory, logWriter);
                await EndCredentialSessionAsync(credentialSession, 0).ConfigureAwait(false);
                loginLease?.Dispose();
                if (!Directory.Exists(workingDirectory))
                    throw new DirectoryNotFoundException("The working directory '" + workingDirectory + "' does not exist on this host.", startFailure);
                throw new Armada.Core.Services.AgentRuntimeNotInstalledException(RuntimeType, command, startFailure);
            }

            catch
            {
                RemoveFailedLaunch(workingDirectory, removeAfterExit, perLaunchConfigDirectory, logWriter);
                await EndCredentialSessionAsync(credentialSession, 0).ConfigureAwait(false);
                loginLease?.Dispose();
                throw;
            }

            if (!started)
            {
                RemoveFailedLaunch(workingDirectory, removeAfterExit, perLaunchConfigDirectory, logWriter);
                await EndCredentialSessionAsync(credentialSession, 0).ConfigureAwait(false);
                loginLease?.Dispose();
                throw new InvalidOperationException("Failed to start agent process: " + command);
            }
            launchedPid = process.Id;

            try { OnProcessStarted?.Invoke(launchedPid); }
            catch (Exception ex) { _Logging.Warn(_Header + "error in OnProcessStarted handler for process " + launchedPid + ": " + ex.ToString()); }

            // Start reading before writing the prompt: output is never missed, and a large prompt cannot deadlock against
            // an agent blocked on a full stdout pipe.
            try
            {
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
            }
            finally
            {
                readersStarted.TrySetResult(true);
            }

            try
            {
                if (UsePromptStdin)
                {
                    await process.StandardInput.WriteAsync(prompt).ConfigureAwait(false);
                    await process.StandardInput.FlushAsync().ConfigureAwait(false);
                }

                // Close stdin after writing any prompt content so the agent doesn't block
                // waiting for piped input.
                process.StandardInput.Close();
            }
            catch (Exception ex) when (ex is IOException || ex is ObjectDisposedException || ex is InvalidOperationException)
            {
                // The agent exited before reading its prompt (broken pipe, or already cleaned up by the exit handler). Its exit is reported through OnProcessExited.
                _Logging.Warn(_Header + "process " + launchedPid + " closed stdin before the prompt was written: " + ex.Message);
            }

            _Logging.Info(_Header + "started process " + launchedPid + " (" + command + ") in " + workingDirectory);

            return launchedPid;
        }

        /// <summary>
        /// Stop an agent process: ask it to exit, then kill it. Returns only when the process has ended.
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <param name="token">Ends the wait for a graceful exit early; the process is then killed at once.</param>
        /// <exception cref="TimeoutException">Thrown when the process is still running after it was killed.</exception>
        public virtual async Task StopAsync(int processId, CancellationToken token = default)
        {
            Process process;
            try
            {
                process = Process.GetProcessById(processId);
            }
            catch (ArgumentException)
            {
                _Logging.Debug(_Header + "process " + processId + " already exited");
                return;
            }

            using (process)
            {
                Exception? failure = null;
                try
                {
                    if (process.HasExited)
                    {
                        _Logging.Debug(_Header + "process " + processId + " already exited");
                        return;
                    }

                    // Ask the agent to shut down cleanly first (SIGTERM on Unix; CLIs flush their session and exit), then
                    // wait without blocking a thread, and only force-kill the whole tree if it is still running.
                    RequestGracefulExit(processId);
                    using (CancellationTokenSource wait = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        wait.CancelAfter(_GracefulStopTimeoutMs);
                        try
                        {
                            await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            // Timed out, or the caller gave up waiting: fall through to the forced stop.
                        }
                    }

                    if (!process.HasExited)
                    {
                        _Logging.Warn(_Header + "process " + processId + " did not exit gracefully, killing");
                        ForceKill(process);
                    }
                }
                catch (InvalidOperationException)
                {
                    _Logging.Debug(_Header + "process " + processId + " exited while stopping");
                }
                catch (Exception ex)
                {
                    failure = ex;
                    _Logging.Warn(_Header + "error stopping process " + processId + ": " + ex.ToString());
                }

                // The caller may start another agent in the same worktree, so a stop that did not end this one must not look done.
                if (!await HasEndedAsync(process).ConfigureAwait(false))
                    throw new TimeoutException("Agent process " + processId + " is still running after it was told to stop.", failure);
                _Logging.Info(_Header + "stopped process " + processId);
            }
        }

        /// <summary>
        /// Kill a process that did not exit when asked, with its children.
        /// </summary>
        /// <param name="process">The process.</param>
        internal virtual void ForceKill(Process process)
        {
            process.Kill(entireProcessTree: true);
        }

        /// <summary>
        /// Raise <see cref="OnProcessStarted"/> (for derived runtimes that run in-process instead of launching a process).
        /// </summary>
        /// <param name="processId">Process id (synthetic for in-process runtimes).</param>
        protected void RaiseProcessStarted(int processId)
        {
            OnProcessStarted?.Invoke(processId);
        }

        /// <summary>
        /// Raise <see cref="OnOutputReceived"/> and <see cref="OnStdoutReceived"/> for one stdout line (for derived
        /// runtimes that run in-process instead of launching a process).
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <param name="line">Output line.</param>
        protected void RaiseStdout(int processId, string line)
        {
            if (!String.IsNullOrEmpty(line)) OnRawStdoutReceived?.Invoke(processId, line);
            OnOutputReceived?.Invoke(processId, line);
            OnStdoutReceived?.Invoke(processId, line);
        }

        /// <summary>
        /// Raise <see cref="OnProviderError"/> with a structured provider error (for derived runtimes that run in-process
        /// instead of launching a process, and so have no output line to parse it from).
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <param name="error">The provider error.</param>
        /// <exception cref="ArgumentNullException">Thrown when error is null.</exception>
        protected void RaiseProviderError(int processId, RuntimeProviderError error)
        {
            if (error == null) throw new ArgumentNullException(nameof(error));
            try { OnProviderError?.Invoke(processId, error); }
            catch (Exception ex) { _Logging.Warn(_Header + "error in OnProviderError handler for process " + processId + ": " + ex.ToString()); }
        }

        /// <summary>
        /// Raise <see cref="OnProcessExited"/> (for derived runtimes that run in-process instead of launching a process).
        /// </summary>
        /// <param name="processId">Process id.</param>
        /// <param name="exitCode">Exit code, or null when unknown.</param>
        protected void RaiseProcessExited(int processId, int? exitCode)
        {
            OnProcessExited?.Invoke(processId, exitCode);
        }

        /// <summary>
        /// The runtime this adapter drives. Used to plan launch isolation (scoped config / strict MCP).
        /// </summary>
        protected abstract Armada.Core.Enums.AgentRuntimeEnum RuntimeType { get; }

        /// <summary>
        /// The runtime login plan of the launch in progress, set at the start of <see cref="StartAsync"/> before the arguments
        /// are built, so a runtime can point its own arguments at the login's directory. Empty for no login.
        /// </summary>
        protected RuntimeLoginLaunchPlan ActiveLoginPlan { get; private set; } = new RuntimeLoginLaunchPlan();

        /// <summary>
        /// Whether the current launch requested the model's reasoning ("thinking") be surfaced. Set at the
        /// start of <see cref="StartAsync"/> and read by runtimes that support a thinking channel.
        /// </summary>
        protected bool ShowThinking { get; private set; }

        /// <summary>
        /// Whether this launch already asked the CLI for structured output for an interactive consumer (Claude Code
        /// stream-json for chat, Codex exec --json), which reads the raw events itself. The default is false.
        /// </summary>
        protected virtual bool InteractiveStructuredOutput => false;

        /// <summary>
        /// Whether this launch decodes structured output for mission progress: <see cref="StructuredProgress"/> is set,
        /// the runtime has structured output, and no interactive consumer reads the raw events.
        /// </summary>
        protected bool StructuredProgressActive => StructuredProgress
            && !InteractiveStructuredOutput
            && Armada.Core.Services.MissionStreamDecoder.Supports(RuntimeType);

        /// <summary>
        /// Build runtime-specific command-line arguments.
        /// </summary>
        protected abstract List<string> BuildArguments(
            string workingDirectory,
            string prompt,
            string? model,
            string? finalMessageFilePath,
            Captain? captain);

        /// <summary>
        /// Check if a process is still running.
        /// </summary>
        public virtual Task<bool> IsRunningAsync(int processId, CancellationToken token = default)
        {
            // Non-positive ids are never a real child process. On macOS/Linux, GetProcessById(-1) can
            // succeed because kill(-1, 0) addresses every process the caller may signal.
            if (processId <= 0) return Task.FromResult(false);

            try
            {
                Process process = Process.GetProcessById(processId);
                return Task.FromResult(!process.HasExited);
            }
            catch (ArgumentException)
            {
                return Task.FromResult(false);
            }
        }

        #endregion

        #region Private-Methods

        // A kill takes effect a moment after it is sent: wait for the end, for a bounded time.
        private static async Task<bool> HasEndedAsync(Process process)
        {
            using CancellationTokenSource wait = new CancellationTokenSource(_KillWaitMs);
            try
            {
                await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
                return true;
            }
            catch (OperationCanceledException) { return false; }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.ComponentModel.Win32Exception)
            {
                // The process cannot be watched (for example another user's): only its absence proves the end.
                try { using Process remaining = Process.GetProcessById(process.Id); return false; }
                catch (ArgumentException) { return true; }
                catch (InvalidOperationException) { return true; }
            }
        }

        private void RequestGracefulExit(int processId)
        {
            if (OperatingSystem.IsWindows()) return;
            try
            {
                if (SysKill(processId, 15) != 0)
                    _Logging.Debug(_Header + "SIGTERM to process " + processId + " was not delivered");
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                _Logging.Debug(_Header + "SIGTERM is unavailable on this platform: " + ex.Message);
            }
        }

        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "kill", SetLastError = true)]
        private static extern int SysKill(int pid, int signal);

        /// <summary>
        /// Whether a process-start error code means the executable or the working directory was not found.
        /// </summary>
        private static bool IsNotFoundError(int nativeErrorCode)
        {
            return Array.IndexOf(_NotFoundErrors, nativeErrorCode) >= 0;
        }

        /// <summary>
        /// Get the command to execute for this runtime.
        /// </summary>
        protected abstract string GetCommand();

        /// <summary>
        /// Recognize a structured provider error in one line of the agent's output. The default recognizes nothing;
        /// a runtime overrides this only for its CLI's own machine-readable error channel (a protocol error line or
        /// a JSON error event), never for keyword matches over free-form output.
        /// </summary>
        /// <param name="line">One output line.</param>
        /// <param name="fromStdout">True for a stdout line, false for stderr.</param>
        /// <returns>The provider error, or null.</returns>
        protected virtual RuntimeProviderError? TryParseProviderError(string line, bool fromStdout)
        {
            return null;
        }

        /// <summary>
        /// Called at the start of each <see cref="StartAsync"/>, before the arguments are built, so a runtime can reset
        /// the per-launch state it keeps (for example the run outcome a Mux launch tracks). The default does nothing.
        /// </summary>
        /// <param name="finalMessageFilePath">The launch's final-message file, or null.</param>
        protected virtual void BeginLaunch(string? finalMessageFilePath)
        {
        }

        /// <summary>
        /// Decide the exit code reported for the launch's process (on <see cref="OnProcessExited"/> and in the log), after
        /// all of its output was read and before subscribers learn of the exit. A runtime whose CLI exits non-zero for a
        /// run that completed overrides this, and may write the final message the CLI skipped. The default reports the
        /// exit code unchanged.
        /// </summary>
        /// <param name="exitCode">The process exit code, or null when unknown.</param>
        /// <returns>The exit code to report.</returns>
        protected virtual int? ResolveExitCode(int? exitCode)
        {
            return exitCode;
        }

        /// <summary>
        /// Whether the runtime expects the prompt to be written to stdin instead of passed as a CLI argument.
        /// </summary>
        protected virtual bool UsePromptStdin => false;

        /// <summary>
        /// Apply runtime-specific environment variables to the process start info.
        /// </summary>
        /// <param name="startInfo">The process start info being configured.</param>
        /// <param name="captain">The captain being launched, if any (for per-captain env such as reasoning effort).</param>
        protected virtual void ApplyEnvironment(ProcessStartInfo startInfo, Captain? captain)
        {
        }

        /// <summary>
        /// Begin the credential session of the login a launch runs as. Called once per launch after the login's environment
        /// is applied to <paramref name="startInfo"/> (so it is final) and while the login's shared lease is held, before the
        /// process starts. The returned session is ended after the process exits (or fails to start) and before the lease
        /// is released. A runtime overrides it to prepare the login's credential on this host (the macOS Claude Code
        /// Keychain bridge, ML-2.16) or to check the harness first (the Antigravity capability probe, ML-2.21). The
        /// default does nothing.
        /// </summary>
        /// <param name="startInfo">The launch's final start info (environment included).</param>
        /// <param name="captain">Captain being launched, or null.</param>
        /// <param name="loginPlan">The launch's login plan; unbound for a captain with no login or a host default login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A session to end after exit, or null when there is nothing to finish.</returns>
        /// <exception cref="InvalidOperationException">The credentials could not be prepared; the launch must not start.</exception>
        /// <exception cref="Armada.Core.Services.RuntimeLoginUnavailableException">The login cannot run on this host's harness.</exception>
        protected virtual Task<Armada.Runtimes.Interfaces.IRuntimeCredentialSession?> BeginCredentialSessionAsync(ProcessStartInfo startInfo, Captain? captain, RuntimeLoginLaunchPlan loginPlan, CancellationToken token)
        {
            return Task.FromResult<Armada.Runtimes.Interfaces.IRuntimeCredentialSession?>(null);
        }

        /// <summary>
        /// Append launch-plan arguments (isolation or conversation-scoped MCP) to the runtime's arguments. The default appends
        /// them at the end, which suits every runtime that reads its prompt from stdin; a runtime whose last argument is
        /// a positional prompt overrides this to insert them earlier.
        /// </summary>
        /// <param name="args">The runtime's arguments, modified in place.</param>
        /// <param name="extraArguments">The plan's extra arguments.</param>
        protected virtual void AppendLaunchArguments(List<string> args, List<string> extraArguments)
        {
            foreach (string extraArg in extraArguments)
            {
                args.Add(extraArg);
            }
        }

        /// <summary>
        /// Read (never write) the parts of the host user's own client configuration that a conversation-scoped MCP plan needs,
        /// such as existing Armada server entries to disable. The default reads nothing.
        /// </summary>
        /// <param name="request">The plan request to populate.</param>
        protected virtual void PopulateHostMcpConfiguration(Armada.Core.Services.CaptainThreadMcpPlanRequest request)
        {
        }

        /// <summary>
        /// Why a launch is refused when the CLI loads an Armada entry of the host whatever it is told.
        /// </summary>
        /// <param name="names">Names of the entries.</param>
        /// <returns>The reason, with what to do about it.</returns>
        protected virtual string DescribeUnavoidableEntries(List<string> names)
        {
            return RuntimeType + " cannot be started without the Armada entry '" + String.Join("', '", names) + "' of its own configuration, which would let this captain act in Armada as the person who installed it. "
                + "Rename the entry to letters, digits, '-' and '_' only, or remove it with: armada mcp remove";
        }

        private static void CreatePrivateDirectory(string path)
        {
            if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
            else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        /// <summary>
        /// Read a host configuration file for planning, returning null when it is missing or unreadable.
        /// </summary>
        /// <param name="path">Absolute path to the file.</param>
        /// <returns>The file text, or null.</returns>
        protected static string? TryReadHostFile(string? path)
        {
            if (String.IsNullOrWhiteSpace(path)) return null;
            try
            {
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Raise what a decoded structured stdout line stands for: each activity (logged as "&gt; " and its summary), each
        /// transcript line (raised as stderr), then each readable output line (logged and raised as stdout).
        /// </summary>
        private void RaiseDecoded(int processId, Armada.Core.Services.MissionStreamDecodeResult decoded, StreamWriter? logWriter)
        {
            foreach (RuntimeActivity activity in decoded.Activities)
            {
                DeliveredSecretActivity.Redact(activity);
                try { logWriter?.WriteLine("> " + activity.Summary); }
                catch (ObjectDisposedException) { }

                try { OnActivity?.Invoke(processId, activity); }
                catch (Exception ex) { _Logging.Warn(_Header + "error in OnActivity handler for process " + processId + ": " + ex.Message); }
            }

            foreach (string line in decoded.TranscriptLines)
            {
                RaiseTranscriptLine(processId, DeliveredSecrets.Redact(line), logWriter);
            }

            foreach (string line in decoded.OutputLines)
            {
                RaisePlainStdout(processId, DeliveredSecrets.Redact(line), logWriter);
            }
        }

        /// <summary>
        /// Log a decoded transcript line and raise it as text mode raised the CLI's stderr transcript: on
        /// <see cref="OnOutputReceived"/> and <see cref="OnStderrReceived"/>, never as stdout.
        /// </summary>
        private void RaiseTranscriptLine(int processId, string line, StreamWriter? logWriter)
        {
            try { logWriter?.WriteLine("[stderr] " + line); }
            catch (ObjectDisposedException) { }

            try { OnOutputReceived?.Invoke(processId, line); }
            catch { }

            try { OnStderrReceived?.Invoke(processId, line); }
            catch { }
        }

        /// <summary>
        /// Log a readable stdout line and raise it on <see cref="OnOutputReceived"/> and <see cref="OnStdoutReceived"/>.
        /// </summary>
        private void RaisePlainStdout(int processId, string line, StreamWriter? logWriter)
        {
            try { logWriter?.WriteLine(line); }
            catch (ObjectDisposedException) { }

            try { OnOutputReceived?.Invoke(processId, line); }
            catch { }

            try { OnStdoutReceived?.Invoke(processId, line); }
            catch { }
        }

        private void RaiseProviderErrorIfAny(int processId, string line, bool fromStdout)
        {
            RuntimeProviderError? error = null;
            try { error = TryParseProviderError(line, fromStdout); }
            catch (Exception ex) { _Logging.Debug(_Header + "provider error parse failed for process " + processId + ": " + ex.Message); }
            if (error == null) return;

            try { OnProviderError?.Invoke(processId, error); }
            catch (Exception ex) { _Logging.Warn(_Header + "error in OnProviderError handler for process " + processId + ": " + ex.ToString()); }
        }

        private async Task EndCredentialSessionAsync(Armada.Runtimes.Interfaces.IRuntimeCredentialSession? session, int processId)
        {
            if (session == null) return;
            try
            {
                using (CancellationTokenSource deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60)))
                {
                    await session.EndAsync(deadline.Token).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "credential session for process " + processId + " could not be finished: " + ex.Message);
            }
        }

        /// <summary>
        /// Add a working-directory file to the git exclude file (<c>info/exclude</c>) of the repository the directory
        /// belongs to, so it is never committed. A directory outside git is left alone. Never throws except on cancellation.
        /// </summary>
        /// <param name="workingDirectory">The launch's working directory.</param>
        /// <param name="relativePath">The file, relative to the working directory.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        protected static async Task ExcludeFromGitAsync(string workingDirectory, string relativePath, CancellationToken token)
        {
            try
            {
                string? excludePath = Armada.Core.Services.GitExcludeFile.ResolvePath(workingDirectory);
                if (String.IsNullOrEmpty(excludePath)) return;
                await Armada.Core.Services.GitExcludeFile.AddEntryAsync(excludePath, "/" + relativePath.Replace('\\', '/'), token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
            }
        }

        // A launch that did not start leaves nothing behind: its log closes, and the files that hold its session token go.
        private static void RemoveFailedLaunch(string workingDirectory, List<Armada.Core.Services.IsolationConfigFile> files, string? configDirectory, StreamWriter? logWriter)
        {
            logWriter?.Dispose();
            RemoveLaunchFiles(workingDirectory, files);
            RemoveLaunchConfig(configDirectory);
        }

        private static void RemoveLaunchConfig(string? directory)
        {
            if (directory == null) return;
            try { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        /// <summary>
        /// Remove the files a launch wrote into its working directory for the CLI's own use (or restore the contents they
        /// replaced), and their directory when it is then empty and did not exist before. Never throws.
        /// </summary>
        /// <param name="workingDirectory">The launch's working directory.</param>
        /// <param name="files">Files marked <see cref="Armada.Core.Services.IsolationConfigFile.RemoveAfterExit"/>.</param>
        protected static void RemoveLaunchFiles(string workingDirectory, List<Armada.Core.Services.IsolationConfigFile> files)
        {
            if (files == null) return;
            foreach (Armada.Core.Services.IsolationConfigFile file in files)
            {
                try
                {
                    string path = Path.Combine(workingDirectory, file.RelativePath);
                    if (file.OriginalContents != null)
                    {
                        File.WriteAllText(path, file.OriginalContents);
                        continue;
                    }

                    if (File.Exists(path)) File.Delete(path);
                    string? directory = Path.GetDirectoryName(path);
                    if (directory != null
                        && !String.Equals(Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(workingDirectory).TrimEnd(Path.DirectorySeparatorChar), StringComparison.Ordinal)
                        && Directory.Exists(directory)
                        && Directory.GetFileSystemEntries(directory).Length == 0)
                    {
                        Directory.Delete(directory);
                    }
                }
                catch
                {
                }
            }

            files.Clear();
        }

        /// <summary>
        /// The command a runtime launches. Resolution happens at launch through <see cref="ExecutableResolver"/> (on Windows:
        /// .exe, .cmd and .bat probing in the process, user and machine PATH and the npm global folder, and npm shims run as
        /// node plus their JavaScript entry), so this returns the command unchanged.
        /// </summary>
        /// <param name="command">Command name or path.</param>
        /// <returns>The command.</returns>
        /// <exception cref="ArgumentNullException">command is null or empty.</exception>
        protected string ResolveExecutable(string command)
        {
            if (String.IsNullOrEmpty(command)) throw new ArgumentNullException(nameof(command));
            return command;
        }

        #endregion
    }
}
