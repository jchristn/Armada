namespace Armada.Helm.Commands
{
    using System;

    /// <summary>
    /// The last line of <c>armada doctor</c>: what failed, what only warned, or that everything passed. Warnings do not
    /// change the exit code (0 unless something failed), but the summary never says everything passed above a WARN row.
    /// </summary>
    public static class DoctorSummary
    {
        #region Public-Methods

        /// <summary>
        /// Plain-text summary for a run with <paramref name="issues"/> failures and <paramref name="warnings"/> warnings.
        /// </summary>
        /// <param name="issues">Failed checks.</param>
        /// <param name="warnings">Checks that warned.</param>
        /// <returns>Summary line.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when a count is negative.</exception>
        public static string Text(int issues, int warnings)
        {
            if (issues < 0) throw new ArgumentOutOfRangeException(nameof(issues));
            if (warnings < 0) throw new ArgumentOutOfRangeException(nameof(warnings));
            if (issues == 0 && warnings == 0) return "All checks passed.";
            if (issues == 0) return "No failures, " + warnings + " warning(s). See the WARN lines above.";
            if (warnings == 0) return issues + " issue(s) found. See suggestions above.";
            return issues + " issue(s) found and " + warnings + " warning(s). See suggestions above.";
        }

        /// <summary>
        /// Spectre markup color for the summary: green when everything passed, gold otherwise.
        /// </summary>
        /// <param name="issues">Failed checks.</param>
        /// <param name="warnings">Checks that warned.</param>
        /// <returns>Color name.</returns>
        public static string Color(int issues, int warnings)
        {
            return issues == 0 && warnings == 0 ? "green" : "gold1";
        }

        #endregion
    }
}
