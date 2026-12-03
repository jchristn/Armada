namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Reads a unified diff into per-file line counts (R17-5.7), the way <c>git diff --numstat</c> reports them. Stateless
    /// and thread safe.
    /// </summary>
    public static class DiffStatReader
    {
        #region Public-Methods

        /// <summary>
        /// Per-file added and removed lines, in diff order. Lines before the first file header are ignored.
        /// </summary>
        /// <param name="diff">Unified diff, or null.</param>
        /// <returns>Entries; empty for an empty or null diff.</returns>
        public static List<DiffStatEntry> Read(string? diff)
        {
            List<DiffStatEntry> entries = new List<DiffStatEntry>();
            if (String.IsNullOrWhiteSpace(diff)) return entries;
            DiffStatEntry? current = null;
            bool inHunk = false;
            foreach (string raw in diff!.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.StartsWith("diff --git ", StringComparison.Ordinal))
                {
                    current = new DiffStatEntry { Path = PathOf(raw) };
                    entries.Add(current);
                    inHunk = false;
                    continue;
                }

                if (current == null) continue;
                if (raw.StartsWith("@@", StringComparison.Ordinal))
                {
                    inHunk = true;
                    continue;
                }

                if (!inHunk)
                {
                    // A rename or a new file names its path in the header lines; prefer the b-side.
                    if (raw.StartsWith("+++ b/", StringComparison.Ordinal)) current.Path = raw.Substring(6).Trim();
                    continue;
                }

                if (raw.StartsWith("+", StringComparison.Ordinal)) current.Added++;
                else if (raw.StartsWith("-", StringComparison.Ordinal)) current.Removed++;
            }

            return entries;
        }

        #endregion

        #region Private-Methods

        private static string PathOf(string header)
        {
            int b = header.LastIndexOf(" b/", StringComparison.Ordinal);
            return b >= 0 ? header.Substring(b + 3).Trim() : header.Substring("diff --git ".Length).Trim();
        }

        #endregion
    }
}
