namespace Armada.Core.Services.Untrusted
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The failure reason of a stage whose check failed: Armada's own sentences around the command's output. The stored reason
    /// is shown to people as it is. <see cref="ForPrompt"/> wraps the output on its way into a prompt (AG-2.28).
    /// </summary>
    public static class FailureReasonText
    {
        #region Public-Members

        /// <summary>
        /// What follows the output.
        /// </summary>
        public const string Closing = "\n```\nFix the cause, run the command again until it succeeds, and commit.";

        #endregion

        #region Private-Members

        private const string _Opening = " in the working tree. Its output:\n```\n";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Compose the reason.
        /// </summary>
        /// <param name="command">The command that failed.</param>
        /// <param name="exitCode">Its exit code.</param>
        /// <param name="output">Its summarized output.</param>
        /// <returns>The reason.</returns>
        public static string ForCheck(string command, int exitCode, string? output)
        {
            return "The stage check failed: `" + command + "` exited with code " + exitCode + _Opening + output + Closing;
        }

        /// <summary>
        /// The reason with the command's output wrapped. A reason without output is returned as it is. When the reason does
        /// not end with Armada's closing sentence, everything after the opening counts as output.
        /// </summary>
        /// <param name="reason">The reason, or null.</param>
        /// <returns>The reason for a prompt.</returns>
        public static string ForPrompt(string? reason)
        {
            if (String.IsNullOrEmpty(reason)) return String.Empty;
            int open = reason.IndexOf(_Opening, StringComparison.Ordinal);
            if (open < 0) return reason;
            int start = open + _Opening.Length;
            // Only at the very end: the output can hold a copy of the closing, and the real one can be cut off.
            int close = reason.EndsWith(Closing, StringComparison.Ordinal) ? reason.Length - Closing.Length : -1;
            string output = close < start ? reason.Substring(start) : reason.Substring(start, close - start);
            string after = close < start ? String.Empty : reason.Substring(close + "\n```".Length);
            return reason.Substring(0, start - "```\n".Length) + UntrustedContent.Wrap(UntrustedSourceEnum.CommandOutput, output) + after;
        }

        #endregion
    }
}
