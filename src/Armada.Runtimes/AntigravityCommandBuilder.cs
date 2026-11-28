namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Builds the <c>agy</c> print-mode arguments for a headless captain run (verified on <c>agy</c> 1.5.18): stream-json
    /// output, the permission flag, the optional model and effort, and the prompt as the value of <c>--print</c>. The
    /// workspace is the process working directory, so no directory argument is passed. <c>agy</c> does not read a text
    /// prompt from stdin, so the prompt is an argument (one argument list entry, never through a shell).
    /// </summary>
    public static class AntigravityCommandBuilder
    {
        #region Public-Members

        /// <summary>
        /// Flag that auto-approves every tool permission request. Print mode otherwise runs in <c>request-review</c> and
        /// soft-denies every tool call that needs approval.
        /// </summary>
        public const string SkipPermissionsFlag = "--dangerously-skip-permissions";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the print-mode arguments.
        /// </summary>
        /// <param name="prompt">The prompt.</param>
        /// <param name="model">Model id (for example <c>gemini-4-neon-high</c>), or null for the default.</param>
        /// <param name="effort">Effort level (low, medium, high, xhigh, max), or null to omit.</param>
        /// <param name="autoApprove">True to auto-approve tool permissions.</param>
        /// <returns>The arguments.</returns>
        /// <exception cref="ArgumentNullException">The prompt is null or empty.</exception>
        public static List<string> BuildPrintArguments(string prompt, string? model, string? effort, bool autoApprove)
        {
            if (String.IsNullOrEmpty(prompt)) throw new ArgumentNullException(nameof(prompt));

            List<string> args = new List<string>();
            args.Add("--output-format");
            args.Add("stream-json");
            if (autoApprove) args.Add(SkipPermissionsFlag);
            if (!String.IsNullOrWhiteSpace(model))
            {
                args.Add("--model");
                args.Add(model!);
            }
            if (!String.IsNullOrWhiteSpace(effort))
            {
                args.Add("--effort");
                args.Add(effort!);
            }

            // agy rejects "-p <value>" when the value looks like a flag; the attached form keeps such a prompt intact.
            if (prompt.StartsWith("-", StringComparison.Ordinal))
            {
                args.Add("--print=" + prompt);
            }
            else
            {
                args.Add("--print");
                args.Add(prompt);
            }

            return args;
        }

        #endregion
    }
}
