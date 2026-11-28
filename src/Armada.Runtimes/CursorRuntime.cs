namespace Armada.Runtimes
{
    using Armada.Core.Models;
    using Armada.Core.Services;
    using System.Diagnostics;
    using SyslogLogging;

    /// <summary>
    /// Agent runtime adapter for Cursor agent CLI.
    /// </summary>
    public class CursorRuntime : BaseAgentRuntime
    {
        #region Public-Members

        /// <summary>
        /// Runtime display name.
        /// </summary>
        public override string Name => "Cursor";

        /// <summary>
        /// Cursor does not support session resume.
        /// </summary>
        public override bool SupportsResume => false;

        /// <summary>
        /// Path to the cursor CLI executable.
        /// </summary>
        public string ExecutablePath
        {
            get => _ExecutablePath;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(ExecutablePath));
                _ExecutablePath = value;
            }
        }

        #endregion

        #region Private-Members

        private string _ExecutablePath = "cursor-agent";
        private readonly CliTextFinalMessage _FinalMessage = new CliTextFinalMessage();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public CursorRuntime(LoggingModule logging) : base(logging)
        {
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Recognize provider failures the CLI writes to stderr (an HTTP error status, a Google RPC status, a network
        /// error) so a rate limit, an auth failure or an outage is classified instead of reported as a crash. Text-mode
        /// stdout is the agent's own narration and is never parsed.
        /// </summary>
        /// <param name="line">One output line.</param>
        /// <param name="fromStdout">True for a stdout line.</param>
        /// <returns>The provider error, or null.</returns>
        protected override RuntimeProviderError? TryParseProviderError(string line, bool fromStdout)
        {
            if (fromStdout)
            {
                _FinalMessage.Observe(line);
                return null;
            }
            return RuntimeProviderErrorParser.TryParseCliStderrLine(line, "Cursor");
        }

        /// <summary>
        /// Start a launch: collect its stdout reply for the final-message file.
        /// </summary>
        /// <param name="finalMessageFilePath">The launch's final-message file, or null.</param>
        protected override void BeginLaunch(string? finalMessageFilePath)
        {
            _FinalMessage.Begin(finalMessageFilePath);
        }

        /// <summary>
        /// On a clean exit, write the stdout reply as the final message, so handoff reads the reply rather than a transcript.
        /// </summary>
        /// <param name="exitCode">The process exit code, or null when unknown.</param>
        /// <returns>The exit code, unchanged.</returns>
        protected override int? ResolveExitCode(int? exitCode)
        {
            _FinalMessage.Complete(exitCode);
            return exitCode;
        }

        /// <summary>
        /// Get the cursor CLI command.
        /// </summary>
        /// <summary>
        /// The runtime this adapter drives.
        /// </summary>
        protected override Armada.Core.Enums.AgentRuntimeEnum RuntimeType => Armada.Core.Enums.AgentRuntimeEnum.Cursor;

        /// <summary>
        /// Get the command to execute for this runtime.
        /// </summary>
        protected override string GetCommand()
        {
            return ResolveExecutable(_ExecutablePath);
        }

        /// <summary>
        /// Build Cursor agent CLI arguments.
        /// </summary>
        protected override List<string> BuildArguments(
            string workingDirectory,
            string prompt,
            string? model,
            string? finalMessageFilePath,
            Captain? captain)
        {
            List<string> args = new List<string>();

            // -p selects non-interactive print mode. The prompt itself is delivered on stdin (see
            // UsePromptStdin), not as a positional argument, because on Windows the cursor-agent executable
            // is an npm ".cmd" wrapper and a multi-line argument passed through cmd.exe is truncated at the
            // first newline. cursor-agent reads the prompt from stdin in print mode.
            args.Add("-p");

            if (!String.IsNullOrEmpty(model))
            {
                args.Add("--model");
                args.Add(model);
            }

            if (CaptainRuntimeOptions.GetAutoApprove(captain)) args.Add("--force");
            args.Add("--output-format");
            args.Add("text");

            return args;
        }

        /// <summary>
        /// Deliver the prompt on stdin rather than as a positional argument, avoiding the Windows cmd.exe
        /// multi-line-argument truncation. cursor-agent reads the prompt from stdin in -p (print) mode.
        /// </summary>
        protected override bool UsePromptStdin => true;

        /// <summary>
        /// Read the host user's ~/.cursor/mcp.json so a thread-scoped launch can redefine the user's own Armada entries
        /// in the turn's project configuration. The file is never modified.
        /// </summary>
        /// <param name="request">The plan request to populate.</param>
        protected override void PopulateHostMcpConfiguration(Armada.Core.Services.CaptainThreadMcpPlanRequest request)
        {
            // A bound login's HOME is its directory.
            string home = !String.IsNullOrWhiteSpace(request.LoginConfigDirectory)
                ? request.LoginConfigDirectory!
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            request.HostCursorMcpJson = TryReadHostFile(Path.Combine(home, ".cursor", "mcp.json"));
            if (!String.IsNullOrWhiteSpace(request.WorkingDirectory))
                request.ExistingCursorProjectMcpJson = TryReadHostFile(Path.Combine(request.WorkingDirectory, ".cursor", "mcp.json"));
        }

        #endregion
    }
}
