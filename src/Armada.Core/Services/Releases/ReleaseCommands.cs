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
        private readonly CheckRunService _Checks;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="checks">Check runs.</param>
        public ReleaseCommands(ArmadaSettings settings, CheckRunService checks)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Checks = checks ?? throw new ArgumentNullException(nameof(checks));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Run a command line in a directory.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="host">The host of the release.</param>
        /// <param name="type">Kind of check it is recorded as.</param>
        /// <param name="label">Label of the check.</param>
        /// <param name="command">The command. Its key is never recorded.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The recorded check, with its redacted output.</returns>
        public async Task<CheckRun> RunAsync(ReleaseRun run, IReleaseHost host, CheckRunTypeEnum type, string label, ReleaseHostCommand command, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(host);
            ArgumentNullException.ThrowIfNull(command);
            DateTime started = DateTime.UtcNow;
            if (command.TimeoutMs <= 0) command.TimeoutMs = _Settings.Publishing.CommandMinutes * 60000;
            HostCommandResult result = await host.RunAsync(command, token).ConfigureAwait(false);
            return await RecordAsync(run, type, label, command.Command, command.Directory, result.ExitCode, OutputOf(result), started, token).ConfigureAwait(false);
        }

        /// <summary>
        /// What a command printed, redacted and cut to its end.
        /// </summary>
        /// <param name="result">Result of the command.</param>
        /// <returns>The text.</returns>
        public static string OutputOf(HostCommandResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            string output = result.StandardOutput + (result.StandardError.Length == 0 ? "" : (result.StandardOutput.Length == 0 ? "" : "\n") + result.StandardError) + (result.TimedOut ? "\nIt ran out of time." : "");
            output = SecretRedactor.Redact(DeliveredSecrets.Redact(output) ?? "");
            if (output.Length > MaxOutput) output = "(the start was cut)\n" + output.Substring(output.Length - MaxOutput);
            return output;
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
    }
}
