namespace Armada.Core
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Finds the name a caller may have meant, for the "did you mean" of an error.
    /// </summary>
    public static class NearestName
    {
        /// <summary>
        /// The closest of the known names, or null when none is close: at most one letter in four may differ.
        /// </summary>
        /// <param name="asked">The name as sent.</param>
        /// <param name="known">The known names.</param>
        /// <returns>The name, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when known is null.</exception>
        public static string? Of(string? asked, IEnumerable<string> known)
        {
            ArgumentNullException.ThrowIfNull(known);
            if (String.IsNullOrWhiteSpace(asked) || asked.Length > 64) return null;
            string name = asked.Trim().ToLowerInvariant();
            string? best = null;
            int least = Math.Max(1, name.Length / 4) + 1;
            foreach (string candidate in known.Distinct(StringComparer.Ordinal).OrderBy(k => k, StringComparer.Ordinal))
            {
                int distance = Distance(name, candidate.ToLowerInvariant());
                if (distance >= least) continue;
                least = distance;
                best = candidate;
            }

            return best;
        }

        private static int Distance(string first, string second)
        {
            int[] previous = Enumerable.Range(0, second.Length + 1).ToArray();
            for (int i = 1; i <= first.Length; i++)
            {
                int[] row = new int[second.Length + 1];
                row[0] = i;
                for (int j = 1; j <= second.Length; j++)
                    row[j] = Math.Min(Math.Min(row[j - 1], previous[j]) + 1, previous[j - 1] + (first[i - 1] == second[j - 1] ? 0 : 1));
                previous = row;
            }

            return previous[second.Length];
        }
    }
}
