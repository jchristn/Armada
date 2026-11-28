namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Codex: <c>codex -c cli_auth_credentials_store="file" login status</c> with the login's CODEX_HOME (prints
    /// <c>Not logged in</c> and exits 1 when signed out, verified on 0.171.0; prints <c>Logged in using ...</c> and exits 0
    /// when signed in). Codex reports no account email here, so the email stays unknown. The output can include a key
    /// preview, so it is never copied into the detail. Thread safe.
    /// </summary>
    public sealed class CodexLoginProbe : IRuntimeLoginProbe
    {
        #region Public-Members

        /// <inheritdoc />
        public AgentRuntimeEnum Runtime => AgentRuntimeEnum.Codex;

        /// <inheritdoc />
        public string DefaultExecutable => "codex";

        /// <inheritdoc />
        public bool Verified => true;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<RuntimeLoginProbeResult> ProbeAsync(RuntimeLoginProbeContext context, RuntimeLoginCommandRunner runner, CancellationToken token = default)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (runner == null) throw new ArgumentNullException(nameof(runner));
            List<string> args = new List<string>(context.LoginArguments) { "login", "status" };
            RuntimeLoginCommandOutcome outcome = await runner.RunAsync(context.Executable, args, context.Environment, null, context.Timeout, token).ConfigureAwait(false);
            RuntimeLoginProbeResult? unfinished = RuntimeLoginProbeOutcomes.Unfinished(outcome, context);
            if (unfinished != null) return unfinished;
            return Parse(outcome, context);
        }

        /// <summary>
        /// Map recorded <c>codex login status</c> output to a result.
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

            if (RuntimeLoginProbeOutcomes.Mentions(text, "Not logged in"))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedOut, "Codex is not signed in for this login. Sign in again.");
            if (RuntimeLoginProbeOutcomes.Mentions(text, "expired"))
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Expired, "The Codex sign-in expired. Sign in again.");
            if (outcome.ExitCode == 0 && RuntimeLoginProbeOutcomes.Mentions(text, "Logged in"))
            {
                bool apiKey = RuntimeLoginProbeOutcomes.Mentions(text, "API key");
                RuntimeLoginProbeResult signedIn = RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.SignedIn, apiKey ? "Signed in with an API key." : "Signed in with ChatGPT.");
                return signedIn;
            }

            return RuntimeLoginProbeOutcomes.Unrecognized(context, outcome.ExitCode);
        }

        #endregion
    }
}
