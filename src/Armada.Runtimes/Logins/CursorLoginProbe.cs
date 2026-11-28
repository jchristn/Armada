namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Cursor: <c>cursor-agent status</c> with the login's HOME. Not verified against an installed CLI (ML-0.12 open for
    /// Cursor): the probe expects <c>Logged in as &lt;email&gt;</c> or <c>Not logged in</c> and says in the detail that the
    /// contract is unverified. Thread safe.
    /// </summary>
    public sealed class CursorLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.Cursor;

        /// <inheritdoc />
        public string DefaultExecutable => "cursor-agent";

        /// <inheritdoc />
        public bool Verified => false;

        #endregion

        #region Private-Members

        private static readonly string _Unverified = " (Cursor's status output has not been verified with this Armada version.)";
        private static readonly Regex _LoggedInAs = new Regex("Logged in as\\s+(?<email>[^\\s<>()]+@[^\\s<>()]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            List<string> args = new List<string>(context.LoginArguments) { "status" };
            RuntimeLoginCommandOutcome outcome = await runner.RunAsync(context.Executable, args, context.Environment, null, context.Timeout, token).ConfigureAwait(false);
            RuntimeLoginProbeResult? unfinished = RuntimeLoginProbeOutcomes.Unfinished(outcome, context);
            if (unfinished != null) return unfinished;
            return Parse(outcome, context);
        }

        /// <summary>
        /// Map recorded <c>cursor-agent status</c> output to a result.
        /// </summary>
        /// <param name="outcome">The command outcome.</param>
        /// <param name="context">The probe context.</param>
        /// <returns>The result.</returns>
        /// <exception cref="ArgumentNullException">outcome or context is null.</exception>
        public static RuntimeLoginProbeResult Parse(RuntimeLoginCommandOutcome outcome, RuntimeLoginProbeContext context)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (context == null) throw new ArgumentNullException(nameof(context));
            string text = outcome.Stdout + "\n" + outcome.Stderr;
            if (RuntimeLoginProbeOutcomes.Mentions(text, "Not logged in") || RuntimeLoginProbeOutcomes.Mentions(text, "not authenticated"))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "Cursor is not signed in for this login." + _Unverified);

            Match match = _LoggedInAs.Match(text);
            if (outcome.ExitCode == 0 && (match.Success || RuntimeLoginProbeOutcomes.Mentions(text, "Logged in")))
            {
                RuntimeLoginProbeResult signedIn = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "Signed in." + _Unverified);
                if (match.Success) signedIn.AccountEmail = match.Groups["email"].Value.TrimEnd('.', ',');
                return signedIn;
            }

            RuntimeLoginProbeResult unrecognized = RuntimeLoginProbeOutcomes.Unrecognized(context, outcome.ExitCode);
            unrecognized.StatusDetail += _Unverified;
            return unrecognized;
        }

        #endregion
    }
}
