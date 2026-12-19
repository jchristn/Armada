namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Splits the fields of a finding into lines of their own. The output contract shows a finding as one item,
    /// "Severity: blocking. File: src/A.cs:4. Scenario: ... Required fix: ...", and models write it like that.
    /// </summary>
    internal static class ReviewFieldLines
    {
        private static readonly Regex _NextField = new Regex(
            @"(?<=[.;,)`*_])\s+(?=(?:\*\*|__)?(?:Severity|File|Scenario|Required fix)(?:\*\*|__)?\s*:)",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex _FieldStart = new Regex(
            @"^\s*(?:\d+[.)]|[-*])?\s*(?:\*\*|__)?(?:Severity|File|Scenario|Required fix)(?:\*\*|__)?\s*:",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex _Number = new Regex(@"^\s*\d+[.)]\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>
        /// The fields of one line. A line that does not start with a field comes back as it is.
        /// </summary>
        /// <param name="line">The line.</param>
        /// <returns>One entry for each field, without the number of the item.</returns>
        internal static IReadOnlyList<string> Split(string line)
        {
            if (!_FieldStart.IsMatch(line)) return new[] { line };
            string[] fields = _NextField.Split(_Number.Replace(line, String.Empty));
            for (int i = 0; i < fields.Length - 1; i++) fields[i] = fields[i].TrimEnd(' ', '.', ';', ',');
            return fields;
        }
    }
}
