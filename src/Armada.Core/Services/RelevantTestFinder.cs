namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Picks the test files that matter to a change (R17-5.7): changed files that are tests, then tracked test files whose
    /// name carries the name of a changed file (<c>Tally.cs</c> finds <c>TallyTests.cs</c> and <c>test_tally.py</c>).
    /// Stateless and thread safe.
    /// </summary>
    public static class RelevantTestFinder
    {
        #region Public-Members

        /// <summary>Default most paths returned.</summary>
        public const int DefaultMax = 20;

        #endregion

        #region Private-Members

        private static readonly string[] _TestDirectories = new[] { "test", "tests", "spec", "specs", "__tests__", "testing" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a path looks like a test file: under a test directory, or named like a test.
        /// </summary>
        /// <param name="path">Repository-relative path, or null.</param>
        /// <returns>True for a test path.</returns>
        public static bool IsTestPath(string? path)
        {
            if (String.IsNullOrWhiteSpace(path)) return false;
            string normalized = path!.Replace('\\', '/');
            string[] parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return false;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                string dir = parts[i].ToLowerInvariant();
                if (_TestDirectories.Contains(dir) || dir.EndsWith(".tests", StringComparison.Ordinal) || dir.EndsWith(".test", StringComparison.Ordinal)
                    || dir.StartsWith("test.", StringComparison.Ordinal)) return true;
            }

            string name = parts[parts.Length - 1];
            string lower = name.ToLowerInvariant();
            if (lower.Contains(".spec.", StringComparison.Ordinal) || lower.Contains(".test.", StringComparison.Ordinal)) return true;
            string stem = Stem(name);
            string lowerStem = stem.ToLowerInvariant();
            if (lowerStem == "test" || lowerStem == "tests" || lowerStem.StartsWith("test_", StringComparison.Ordinal)) return true;
            if (lowerStem.EndsWith("_test", StringComparison.Ordinal) || lowerStem.EndsWith("_tests", StringComparison.Ordinal)
                || lowerStem.EndsWith("-test", StringComparison.Ordinal) || lowerStem.EndsWith("_spec", StringComparison.Ordinal)) return true;
            // CamelCase: TallyTest, TallyTests, TallySpec (not "latest" or "contest").
            return stem.Length > 4 && (stem.EndsWith("Test", StringComparison.Ordinal) || stem.EndsWith("Tests", StringComparison.Ordinal)
                || stem.EndsWith("Spec", StringComparison.Ordinal));
        }

        /// <summary>
        /// The relevant tests for a change, changed tests first, at most <paramref name="max"/>.
        /// </summary>
        /// <param name="changedFiles">Paths the change touches.</param>
        /// <param name="trackedFiles">Every tracked path in the repository.</param>
        /// <param name="max">Most paths returned (at least 1).</param>
        /// <returns>Paths, without duplicates.</returns>
        /// <exception cref="ArgumentNullException">Thrown when changedFiles or trackedFiles is null.</exception>
        public static List<string> Find(IReadOnlyList<string> changedFiles, IReadOnlyList<string> trackedFiles, int max = DefaultMax)
        {
            if (changedFiles == null) throw new ArgumentNullException(nameof(changedFiles));
            if (trackedFiles == null) throw new ArgumentNullException(nameof(trackedFiles));
            int limit = Math.Max(1, max);
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string changed in changedFiles.Where(IsTestPath))
            {
                if (result.Count >= limit) return result;
                if (seen.Add(changed)) result.Add(changed);
            }

            List<string> stems = changedFiles.Where(p => !IsTestPath(p))
                .Select(p => Normalize(Stem(FileName(p))))
                .Where(s => s.Length >= 3)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (stems.Count == 0) return result;
            foreach (string tracked in trackedFiles)
            {
                if (result.Count >= limit) break;
                if (seen.Contains(tracked) || !IsTestPath(tracked)) continue;
                string name = Normalize(Stem(FileName(tracked)));
                if (stems.Any(s => name.Contains(s, StringComparison.Ordinal)) && seen.Add(tracked)) result.Add(tracked);
            }

            return result;
        }

        #endregion

        #region Private-Methods

        private static string FileName(string path)
        {
            string normalized = path.Replace('\\', '/');
            int slash = normalized.LastIndexOf('/');
            return slash >= 0 ? normalized.Substring(slash + 1) : normalized;
        }

        private static string Stem(string name)
        {
            int dot = name.IndexOf('.', 1);
            return dot > 0 ? name.Substring(0, dot) : name;
        }

        private static string Normalize(string stem)
        {
            return new string(stem.Where(Char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        }

        #endregion
    }
}
