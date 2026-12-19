namespace Test.Shared.Suites.Docs
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every link from one page of the repository to another leads to a file, and to a heading when it names one.
    /// </summary>
    public sealed class LinksSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.Links";

        // Pages of the release under construction, which refer to work that is not there yet.
        private static readonly string[] _Skipped = { "AGENTS_PLAN.md", "CHANGELOG.md" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Links between documents", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "links_resolve", "Links from the root pages, docs/ and the deployment folders resolve", (CancellationToken ct) => Links(), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static Task Links()
        {
            string root = DashboardSource.RepoRoot();
            List<string> pages = new[] { "", "docs", "k8s", "k3s", "minikube", "factory" }.SelectMany(d => Directory.GetFiles(Path.Combine(root, d), "*.md"))
                .Where(f => !_Skipped.Contains(Path.GetFileName(f))).ToList();
            Dictionary<string, HashSet<string>> anchors = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            List<string> broken = new List<string>();
            foreach (string page in pages)
            {
                foreach (string line in Prose(page))
                {
                    foreach (Match match in Regex.Matches(Regex.Replace(line, "`[^`]*`", ""), @"\]\(([^)\s]+)(?: ""[^""]*"")?\)"))
                    {
                        string link = match.Groups[1].Value;
                        if (Regex.IsMatch(link, "^[a-z]+:")) continue;
                        string[] parts = link.Split('#', 2);
                        string target = parts[0].Length == 0 ? page : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(page)!, parts[0]));
                        if (!File.Exists(target) && !Directory.Exists(target)) broken.Add(Path.GetRelativePath(root, page) + ": " + link);
                        else if (parts.Length == 2 && target.EndsWith(".md", StringComparison.Ordinal))
                        {
                            if (!anchors.TryGetValue(target, out HashSet<string>? known)) anchors[target] = known = Anchors(target);
                            if (!known.Contains(parts[1])) broken.Add(Path.GetRelativePath(root, page) + ": " + link + " (no such heading)");
                        }
                    }
                }
            }

            AssertEqual("", String.Join("\n", broken), "links that lead nowhere");
            return Task.CompletedTask;
        }

        private static IEnumerable<string> Prose(string page)
        {
            bool code = false;
            foreach (string line in File.ReadLines(page))
            {
                if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) code = !code;
                else if (!code) yield return line;
            }
        }

        // The ids GitHub gives headings: lower case, punctuation dropped, spaces as hyphens, a number on a repeat.
        private static HashSet<string> Anchors(string page)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string line in Prose(page))
            {
                foreach (Match explicitId in Regex.Matches(line, "(?:id|name)=\"([^\"]+)\"")) ids.Add(explicitId.Groups[1].Value);
                Match heading = Regex.Match(line, @"^#{1,6} +(.*?)#*\s*$");
                if (!heading.Success) continue;
                string text = Regex.Replace(heading.Groups[1].Value.Trim(), @"\[([^\]]*)\]\([^)]*\)", "$1").ToLowerInvariant();
                string id = Regex.Replace(text, @"[^\w\- ]", "").Replace(' ', '-');
                seen.TryGetValue(id, out int count);
                seen[id] = count + 1;
                ids.Add(count == 0 ? id : id + "-" + count);
            }

            return ids;
        }

        #endregion
    }
}
