namespace Armada.Runtimes.Logins
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// Shared mapping of status command outcomes every probe treats the same way: a CLI that is not installed, a command
    /// that ran past its deadline, and output Armada does not recognize. Thread safe (stateless).
    /// </summary>
    public static class RuntimeLoginProbeOutcomes
    {
        #region Public-Methods

        /// <summary>
        /// The result for an outcome that did not produce output to parse, or null when it did.
        /// </summary>
        /// <param name="outcome">The outcome.</param>
        /// <param name="context">The probe context.</param>
        /// <returns>An Error result for a missing CLI or a timeout, otherwise null.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static RuntimeLoginProbeResult? Unfinished(RuntimeLoginCommandOutcome outcome, RuntimeLoginProbeContext context)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (outcome.NotStarted)
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, "'" + context.Executable + "' was not found or could not be started on this host. Install the " + context.Runtime + " CLI or set its path.");
            if (outcome.TimedOut)
                return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, "The " + context.Runtime + " status check did not finish within " + ((int)context.Timeout.TotalSeconds).ToString(CultureInfo.InvariantCulture) + " seconds.");
            return null;
        }

        /// <summary>
        /// The result for output a probe does not recognize. Never includes the output, which can name an account or key.
        /// </summary>
        /// <param name="context">The probe context.</param>
        /// <param name="exitCode">The command's exit code.</param>
        /// <returns>An Error result.</returns>
        /// <exception cref="ArgumentNullException">context is null.</exception>
        public static RuntimeLoginProbeResult Unrecognized(RuntimeLoginProbeContext context, int exitCode)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            return RuntimeLoginProbeResult.Of(RuntimeLoginStatusEnum.Error, "The " + context.Runtime + " status check returned output Armada does not recognize (exit code " + exitCode.ToString(CultureInfo.InvariantCulture) + "). Check the CLI version.");
        }

        /// <summary>
        /// Whether text contains a phrase, ignoring case.
        /// </summary>
        /// <param name="text">Text, or null.</param>
        /// <param name="phrase">Phrase.</param>
        /// <returns>True when found.</returns>
        public static bool Mentions(string? text, string phrase)
        {
            return !String.IsNullOrEmpty(text) && text.IndexOf(phrase, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
