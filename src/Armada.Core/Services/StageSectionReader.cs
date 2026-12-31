namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Finds the report sections of a stage result that was written as text instead of submitted through its tool
    /// (<see cref="StageOutputContract.MissingSections"/>). Thread safe (stateless).
    /// </summary>
    internal static class StageSectionReader
    {
        private static readonly Regex _Heading = new Regex(@"^\s{0,3}(?:[-*]\s+)?[*_`]*(?<marks>#{1,6})\s+(?<name>.+?)\s*#*\s*$", RegexOptions.Compiled);
        private static readonly Regex _Fence = new Regex(@"^\s{0,3}(?<mark>`{3,}|~{3,})(?<info>.*)$", RegexOptions.Compiled);
        private static readonly Regex _ListMark = new Regex(@"^\s*(?:[-*+]|\d+[.)])\s+", RegexOptions.Compiled);
        private static readonly char[] _Decoration = { '*', '_', '`', ' ', '\t' };

        /// <summary>
        /// The names that open no section with text in the output.
        /// </summary>
        /// <param name="output">Stage output without submission blocks.</param>
        /// <param name="names">Required section names.</param>
        /// <returns>The missing names, in the given order.</returns>
        internal static List<string> Missing(string? output, IReadOnlyList<string> names)
        {
            HashSet<string> filled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string? open = null;
            int level = 0;
            string? fence = null;
            foreach (string line in (output ?? String.Empty).Replace("\r\n", "\n").Split('\n'))
            {
                Match mark = _Fence.Match(line);
                if (fence != null)
                {
                    // Commands and their output are often shown in a code block: they are text of the section around them.
                    bool closes = mark.Success && mark.Groups["mark"].Value.StartsWith(fence, StringComparison.Ordinal) && String.IsNullOrWhiteSpace(mark.Groups["info"].Value);
                    if (closes) fence = null;
                    else if (open != null && !String.IsNullOrWhiteSpace(line)) filled.Add(open);
                    continue;
                }

                if (mark.Success)
                {
                    fence = mark.Groups["mark"].Value;
                    continue;
                }

                if (line.TrimStart().StartsWith("[ARMADA:", StringComparison.Ordinal))
                {
                    // A signal is no text, and what follows the completion line is the summary.
                    if (line.TrimStart().StartsWith(StageOutputContract.ResultMarker, StringComparison.Ordinal)) open = null;
                    continue;
                }

                Match heading = _Heading.Match(line);
                string? opened = Opened(heading.Success ? heading.Groups["name"].Value : line, names, out string rest);
                if (opened != null)
                {
                    open = opened;
                    level = heading.Success ? heading.Groups["marks"].Length : 0;
                    if (rest.Length > 0) filled.Add(open);
                    continue;
                }

                if (heading.Success)
                {
                    // A deeper heading belongs to the section, but a heading alone is no text.
                    if (level == 0 || heading.Groups["marks"].Length <= level) open = null;
                    continue;
                }

                if (open != null && line.Trim(_Decoration).Length > 0) filled.Add(open);
            }

            return names.Where(name => !filled.Contains(name)).ToList();
        }

        // The section a line opens, and the text that follows its name on the same line. A sentence that only begins with the
        // name ("Verification was skipped") opens none.
        private static string? Opened(string line, IReadOnlyList<string> names, out string rest)
        {
            rest = String.Empty;
            string text = _ListMark.Replace(line, String.Empty).TrimStart(_Decoration);
            text = _ListMark.Replace(text, String.Empty).TrimStart(_Decoration);
            foreach (string name in names)
            {
                if (!text.StartsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
                string after = text.Substring(name.Length).Trim(_Decoration);
                if (after.Length == 0) return name;
                if (after[0] != ':') continue;
                rest = after.Substring(1).Trim(_Decoration);
                return name;
            }

            return null;
        }
    }
}
