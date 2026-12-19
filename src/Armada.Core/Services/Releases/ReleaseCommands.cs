namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;

    /// <summary>
    /// Runs the commands that Armada itself runs for a release and records each as a check run (AG-8.10). Output is redacted before
    /// it is stored or returned.
    /// </summary>
    public sealed class ReleaseCommands
    {
        #region Public-Members

        /// <summary>
        /// Most characters of output that are kept.
        /// </summary>
        public const int MaxOutput = 60000;

        #endregion

        #region Private-Members

        private readonly ArmadaSettings _Settings;
        private readonly IHostCommandExecutor _Commands;
        private readonly CheckRunService _Checks;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="commands">Runs commands on the Admiral's host.</param>
        /// <param name="checks">Check runs.</param>
        public ReleaseCommands(ArmadaSettings settings, IHostCommandExecutor commands, CheckRunService checks)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Checks = checks ?? throw new ArgumentNullException(nameof(checks));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run a command line in a directory.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="type">Kind of check it is recorded as.</param>
        /// <param name="label">Label of the check.</param>
        /// <param name="command">Command line.</param>
        /// <param name="directory">Directory.</param>
        /// <param name="environment">Variables to add, or null. A variable that holds a key is never recorded.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The recorded check, with its redacted output.</returns>
        public async Task<CheckRun> RunAsync(ReleaseRun run, CheckRunTypeEnum type, string label, string command, string directory, Dictionary<string, string>? environment = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            DateTime started = DateTime.UtcNow;
            HostCommandRequest request = ShellRequest(command, directory, _Settings.Publishing.CommandMinutes * 60000);
            request.Environment = environment;
            HostCommandResult result = await _Commands.RunAsync(request, token).ConfigureAwait(false);
            string output = result.StandardOutput + (result.StandardError.Length == 0 ? "" : (result.StandardOutput.Length == 0 ? "" : "\n") + result.StandardError) + (result.TimedOut ? "\nIt ran out of time." : "");
            output = SecretRedactor.Redact(DeliveredSecrets.Redact(output) ?? "");
            if (output.Length > MaxOutput) output = "(the start was cut)\n" + output.Substring(output.Length - MaxOutput);
            return await RecordAsync(run, type, label, command, directory, result.ExitCode, output, started, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Record something Armada did without a command line, such as a push over HTTP.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="type">Kind of check.</param>
        /// <param name="label">Label.</param>
        /// <param name="what">What was done, in the place of a command.</param>
        /// <param name="directory">Directory, or null.</param>
        /// <param name="exitCode">0 when it worked.</param>
        /// <param name="output">What came of it, redacted.</param>
        /// <param name="started">When it started.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The recorded check.</returns>
        public async Task<CheckRun> RecordAsync(ReleaseRun run, CheckRunTypeEnum type, string label, string what, string? directory, int exitCode, string output, DateTime started, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            return await _Checks.RecordCompletedAsync(new CheckRun
            {
                TenantId = run.TenantId, UserId = run.UserId, VesselId = run.VesselId, Type = type, Label = label, Command = what, WorkingDirectory = directory, BranchName = run.BranchName,
                CommitHash = run.ReleaseCommit ?? run.BaseCommit, ExitCode = exitCode, Output = output, Status = exitCode == 0 ? CheckRunStatusEnum.Passed : CheckRunStatusEnum.Failed, StartedUtc = started,
                CompletedUtc = DateTime.UtcNow
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Put a version into a command of a workflow profile.
        /// </summary>
        /// <param name="command">Command with <c>{version}</c>.</param>
        /// <param name="version">Version.</param>
        /// <returns>The command line.</returns>
        public static string WithVersion(string command, string version)
        {
            ArgumentNullException.ThrowIfNull(command);
            return command.Replace("{version}", RegistryKindRules.Plain(version, "version"), StringComparison.Ordinal);
        }

        /// <summary>
        /// The end of an output, for a message.
        /// </summary>
        /// <param name="check">Check.</param>
        /// <returns>At most 600 characters.</returns>
        public static string Tail(CheckRun check)
        {
            ArgumentNullException.ThrowIfNull(check);
            string text = (check.Output ?? "").Trim();
            return text.Length <= 600 ? text : "..." + text.Substring(text.Length - 600);
        }

        #endregion

        #region Private-Methods

        private static HostCommandRequest ShellRequest(string command, string directory, int timeoutMs)
        {
            bool windows = OperatingSystem.IsWindows();
            return new HostCommandRequest
            {
                Executable = windows ? "cmd.exe" : "/bin/sh", WorkingDirectory = directory, TimeoutMs = timeoutMs,
                Arguments = new List<string> { windows ? "/c" : "-c", command }
            };
        }

        #endregion
    }
}
