namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.RegularExpressions;
    using Armada.Core.Models;
    using Armada.Core.Services.Untrusted;

    /// <summary>
    /// The fingerprint of a review round (AG-7.11): its findings in plain form and the hash of the diff it judged. Two rounds with
    /// the same fingerprint changed nothing and said nothing new. Wording in capitals, spacing, the order of the findings and the
    /// line numbers do not count, because a reviewer that repeats itself changes those.
    /// </summary>
    public static class ReviewRoundFingerprint
    {
        private static readonly Regex _Space = new Regex(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex _Lines = new Regex(@"(?<=:)\d+(-\d+)?|\blines?\s+\d+(\s*(-|to)\s*\d+)?", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// The fingerprint of a round.
        /// </summary>
        /// <param name="findings">What the reviewer found.</param>
        /// <param name="report">The reviewer's report, used when it named no findings.</param>
        /// <param name="change">The diff the round judged, or its commit when no diff is kept.</param>
        /// <returns>The fingerprint, or null when there is nothing to compare.</returns>
        /// <exception cref="ArgumentNullException">findings is null.</exception>
        public static string? Of(IEnumerable<HandoffFinding> findings, string? report, string? change)
        {
            ArgumentNullException.ThrowIfNull(findings);
            if (String.IsNullOrWhiteSpace(change)) return null;
            List<string> found = findings.Select(f => f.Severity + "|" + Plain(f.File) + "|" + Plain(f.Summary) + "|" + Plain(f.RequiredFix)).Distinct(StringComparer.Ordinal).OrderBy(f => f, StringComparer.Ordinal).ToList();
            if (found.Count == 0 && String.IsNullOrWhiteSpace(report)) return null;
            return Hash((found.Count == 0 ? Plain(report) : String.Join("\n", found)) + "\n\n" + OfChange(change));
        }

        /// <summary>
        /// The hash of a change: a unified diff without the lines that hold object ids and line numbers, or any other text as it is.
        /// </summary>
        /// <param name="change">The diff, or a commit.</param>
        /// <returns>The hash.</returns>
        /// <exception cref="ArgumentNullException">change is null.</exception>
        public static string OfChange(string change)
        {
            ArgumentNullException.ThrowIfNull(change);
            IEnumerable<string> lines = change.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n').Where(l => !l.StartsWith("index ", StringComparison.Ordinal)).Select(l => l.StartsWith("@@", StringComparison.Ordinal) ? "@@" : l);
            return Hash(String.Join("\n", lines).Trim());
        }

        // The mark around outside text is not part of what it says, and its id changes when the Admiral starts again.
        internal static string Plain(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? "" : _Space.Replace(_Lines.Replace(UntrustedContent.Unwrap(text)!, "#"), " ").Trim().ToLowerInvariant();
        }

        internal static string Hash(string text)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        }
    }
}
