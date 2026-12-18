namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Services;
    using Armada.Runtimes.Interfaces;
    using Armada.Runtimes.Logins;
    using SyslogLogging;

    /// <summary>
    /// Agent runtime adapter for the Google Antigravity CLI (<c>agy</c>). Captains run in print mode
    /// (<c>agy --output-format stream-json --print &lt;prompt&gt;</c>, verified on <c>agy</c> 1.5.18) in the dock as the
    /// working directory. The final message is the terminal <c>result</c> event's <c>response</c>; a failed result is
    /// read as a provider error (<see cref="RuntimeProviderErrorParser.TryParseAntigravityJsonLine"/>). The auto-updater
    /// is always disabled for captain runs. Login environments (<c>--gemini_dir</c>, the file token store, API keys) come
    /// from <see cref="AntigravityLoginEnvironment"/> through the runtime-login planner.
    /// </summary>
    public class AntigravityRuntime : BaseAgentRuntime
    {
        #region Public-Members

        /// <summary>
        /// Runtime display name.
        /// </summary>
        public override string Name => "Antigravity";

        /// <summary>
        /// Session resume (<c>--conversation</c>) is not wired through Armada yet.
        /// </summary>
        public override bool SupportsResume => false;

        /// <summary>
        /// Path to the agy executable.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string ExecutablePath
        {
            get => _ExecutablePath;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(ExecutablePath));
                _ExecutablePath = value;
            }
        }

        /// <summary>
        /// Capability check run before a Google-account session. Default <see cref="RuntimeLoginHost.AntigravityProbe"/>;
        /// setting null restores it.
        /// </summary>
        public AntigravityCompatibilityProbe CompatibilityProbe
        {
            get => _CompatibilityProbe ?? RuntimeLoginHost.AntigravityProbe;
            set => _CompatibilityProbe = value;
        }

        /// <summary>
        /// The profile a captain without a login directory runs with, or null for <c>~/.gemini</c>.
        /// </summary>
        public string? HostProfileDirectory { get; set; } = null;

        #endregion

        #region Private-Members

        private string _ExecutablePath = "agy";
        private AntigravityCompatibilityProbe? _CompatibilityProbe = null;
        private readonly LoggingModule _Logging;
        private readonly string _Header = "[AntigravityRuntime] ";
        private readonly AntigravityFinalMessage _FinalMessage = new AntigravityFinalMessage();
        private string? _ProfileDirectory = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public AntigravityRuntime(LoggingModule logging) : base(logging)
        {
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a captured output line is an Antigravity stream-json protocol event, so callers can keep raw JSON out of
        /// human-readable output.
        /// </summary>
        /// <param name="line">Raw output line.</param>
        /// <returns>True when the line is an Antigravity protocol event.</returns>
        public static bool IsProtocolEventLine(string? line)
        {
            return AntigravityStreamEvent.TryParse(line, out AntigravityStreamEvent? _);
        }

        /// <summary>
        /// Reply text carried by an Antigravity protocol line (a <c>text_delta</c> of an agent response), or null.
        /// </summary>
        /// <param name="line">Raw protocol line.</param>
        /// <returns>The text, or null.</returns>
        public static string? TryExtractAssistantText(string? line)
        {
            if (!AntigravityStreamEvent.TryParse(line, out AntigravityStreamEvent? evt) || evt == null) return null;
            return evt.ReplyTextDelta;
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Recognize provider failures: a failed <c>result</c> event on stdout, or a sign-in, quota or model message, HTTP
        /// status, RPC status or network error on stderr. Reply text is never parsed.
        /// </summary>
        /// <param name="line">One output line.</param>
        /// <param name="fromStdout">True for a stdout line.</param>
        /// <returns>The provider error, or null.</returns>
        protected override RuntimeProviderError? TryParseProviderError(string line, bool fromStdout)
        {
            if (fromStdout)
            {
                _FinalMessage.Observe(line);
                return RuntimeProviderErrorParser.TryParseAntigravityJsonLine(line);
            }
            return RuntimeProviderErrorParser.TryParseAntigravityStderrLine(line);
        }

        /// <summary>
        /// Start a launch: collect the reply for the final-message file.
        /// </summary>
        /// <param name="finalMessageFilePath">The launch's final-message file, or null.</param>
        protected override void BeginLaunch(string? finalMessageFilePath)
        {
            _FinalMessage.Begin(finalMessageFilePath);
        }

        /// <summary>
        /// On a clean exit, write the reply as the final message; exit 0 after a failed result is reported as a failure.
        /// </summary>
        /// <param name="exitCode">The process exit code, or null when unknown.</param>
        /// <returns>The resolved exit code.</returns>
        protected override int? ResolveExitCode(int? exitCode)
        {
            return _FinalMessage.Complete(exitCode);
        }

        /// <summary>
        /// The runtime this adapter drives.
        /// </summary>
        protected override Armada.Core.Enums.AgentRuntimeEnum RuntimeType => Armada.Core.Enums.AgentRuntimeEnum.Antigravity;

        /// <summary>
        /// Get the command to execute for this runtime.
        /// </summary>
        /// <returns>The resolved executable.</returns>
        protected override string GetCommand()
        {
            return ResolveExecutable(_ExecutablePath);
        }

        /// <summary>
        /// Build the print-mode arguments (<see cref="AntigravityCommandBuilder.BuildPrintArguments"/>).
        /// </summary>
        /// <param name="workingDirectory">Working directory (the process starts there; not an argument).</param>
        /// <param name="prompt">The prompt.</param>
        /// <param name="model">Model, or null.</param>
        /// <param name="finalMessageFilePath">Final-message file, or null.</param>
        /// <param name="captain">Captain, or null.</param>
        /// <returns>The arguments.</returns>
        protected override List<string> BuildArguments(
            string workingDirectory,
            string prompt,
            string? model,
            string? finalMessageFilePath,
            Captain? captain)
        {
            string? effort = ReasoningEffortTranslator.ToAntigravityEffort(captain?.ReasoningEffort);
            return AntigravityCommandBuilder.BuildPrintArguments(prompt, model, effort, CaptainRuntimeOptions.GetAutoApprove(captain));
        }

        /// <summary>
        /// Disable the agy auto-updater for every captain run, so a run never replaces the executable mid-mission.
        /// </summary>
        /// <param name="startInfo">The process start.</param>
        /// <param name="captain">Captain, or null.</param>
        protected override void ApplyEnvironment(ProcessStartInfo startInfo, Captain? captain)
        {
            startInfo.Environment[AntigravityLoginEnvironment.DisableAutoUpdateVariable] = "true";
        }

        /// <summary>
        /// Put launch-plan and login arguments (<c>--gemini_dir</c>, <c>--settings</c>, isolation) before the print flag, so
        /// the prompt stays the last argument.
        /// </summary>
        /// <param name="args">The runtime's arguments, modified in place.</param>
        /// <param name="extraArguments">The arguments to add.</param>
        protected override void AppendLaunchArguments(List<string> args, List<string> extraArguments)
        {
            int index = args.FindIndex(a => a == "--print" || a.StartsWith("--print=", StringComparison.Ordinal));
            if (index < 0) args.AddRange(extraArguments);
            else args.InsertRange(index, extraArguments);
        }

        /// <summary>
        /// Read the profile's MCP servers, which this launch loads whatever it is told.
        /// </summary>
        /// <param name="request">The plan request to fill.</param>
        protected override void PopulateHostMcpConfiguration(Armada.Core.Services.CaptainThreadMcpPlanRequest request)
        {
            _ProfileDirectory = String.IsNullOrWhiteSpace(request.LoginConfigDirectory) ? HostProfileDirectory : request.LoginConfigDirectory;
            request.HostAntigravityMcpJson = TryReadHostFile(AntigravityLoginEnvironment.McpConfigPath(_ProfileDirectory));
        }

        /// <summary>
        /// Why the launch is refused: the profile holds an Armada entry, and agy has no switch to leave it out.
        /// </summary>
        /// <param name="names">Names of the entries.</param>
        /// <returns>The reason, with what to do about it.</returns>
        protected override string DescribeUnavoidableEntries(List<string> names)
        {
            return AntigravityProfileEntries.Describe(_ProfileDirectory, names);
        }

        /// <summary>
        /// Before a Google-account session, run the capability check (<see cref="AntigravityCompatibilityProbe"/>) with the
        /// launch's executable and final environment, while the login's shared lease is held. Records the version on
        /// <see cref="BaseAgentRuntime.LaunchedHarnessVersion"/>, logs a one-time warning for an unverified version, and
        /// refuses the launch when a required capability is missing or the version is below the minimum.
        /// </summary>
        /// <param name="startInfo">The launch's final start info.</param>
        /// <param name="captain">Captain, or null.</param>
        /// <param name="loginPlan">The launch's login plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null: nothing to finish after exit.</returns>
        /// <exception cref="RuntimeLoginUnavailableException">The installed agy cannot isolate the login.</exception>
        protected override async Task<IRuntimeCredentialSession?> BeginCredentialSessionAsync(ProcessStartInfo startInfo, Captain? captain, RuntimeLoginLaunchPlan loginPlan, CancellationToken token)
        {
            if (loginPlan == null || !loginPlan.IsBound || !loginPlan.RequiresAccountIsolation) return null;

            Dictionary<string, string?> environment = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string?> kvp in startInfo.Environment) environment[kvp.Key] = kvp.Value;
            AntigravityCompatibilityReport report = await CompatibilityProbe.CheckAsync(startInfo.FileName, environment, true, token).ConfigureAwait(false);
            LaunchedHarnessVersion = report.Version;
            if (report.Warning != null && report.WarningIsNew) _Logging.Warn(_Header + report.Warning);
            if (!report.CanLaunch)
                throw new RuntimeLoginUnavailableException(Armada.Core.Enums.AgentRuntimeEnum.Antigravity, loginPlan.LoginId, report.RefusalReason ?? "Antigravity cannot isolate this login.");
            return null;
        }

        #endregion
    }
}
