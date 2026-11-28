namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Antigravity (<c>agy</c>) has no status command (1.5.18); <c>agy --gemini_dir &lt;dir&gt; models</c> with the login's
    /// environment is the cheapest signed-in check and spends no quota: it lists models when signed in and exits 1 with
    /// <c>Please sign in</c> when not. For a Google-account login whose directory has no token file the probe reports
    /// SignedOut without running <c>agy</c>, so an older <c>agy</c> cannot fall through to the shared OS keyring. Antigravity
    /// reports no account email. Running <c>agy</c> may refresh an expired access token, as any launch does. Thread safe.
    /// </summary>
    public sealed class AntigravityLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.Antigravity;

        /// <inheritdoc />
        public string DefaultExecutable => "agy";

        /// <inheritdoc />
        public bool Verified => true;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));

            if (context.ConfigDirectory != null && !File.Exists(Path.Combine(context.ConfigDirectory, AntigravityLoginEnvironment.TokenFileRelativePath)))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "No Antigravity sign-in in this login's directory. Run agy with the sign-in command and paste the code it shows.");

            List<string> args = new List<string>(context.LoginArguments) { "models" };
            RuntimeLoginCommandOutcome outcome = await runner.RunAsync(context.Executable, args, context.Environment, null, context.Timeout, token).ConfigureAwait(false);
            RuntimeLoginProbeResult? unfinished = RuntimeLoginProbeOutcomes.Unfinished(outcome, context);
            if (unfinished != null) return unfinished;
            return Parse(outcome, context);
        }

        /// <summary>
        /// Map recorded <c>agy models</c> output to a result.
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
            if (RuntimeLoginProbeOutcomes.Mentions(text, "sign in") || RuntimeLoginProbeOutcomes.Mentions(text, "authentication required"))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "Antigravity is not signed in for this login. Run agy with the sign-in command and paste the code it shows.");
            if (outcome.ExitCode == 0 && !String.IsNullOrWhiteSpace(outcome.Stdout))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, "Signed in with Google.");
            return RuntimeLoginProbeOutcomes.Unrecognized(context, outcome.ExitCode);
        }

        #endregion
    }
}
