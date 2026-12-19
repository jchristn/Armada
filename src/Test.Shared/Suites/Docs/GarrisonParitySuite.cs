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
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// docs/GARRISON_PARITY.md has a row for everything the plan compares, each with a level and a page to read, and the tools and
    /// addresses it names exist. Whether a level is right is for a person to judge.
    /// </summary>
    public sealed class GarrisonParitySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.GarrisonParity";

        private static readonly string[] _Levels = { "Full", "Extended", "Adapted", "Partial", "Not planned" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Garrison parity page", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "every_capability_has_a_row", "Every capability of the plan's matrix has one row with a level and a link", (CancellationToken ct) => Rows(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "names_exist", "Every tool and address the page names exists", (CancellationToken ct) => Names(), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static string Page()
        {
            return File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "GARRISON_PARITY.md")).Replace("\r\n", "\n");
        }

        private static List<string[]> Table(string text)
        {
            return text.Split('\n').Where(l => l.StartsWith("| ", StringComparison.Ordinal)).Select(l => l.Trim('|').Split('|').Select(c => c.Trim()).ToArray())
                .Where(c => c.Length == 4 && c[0] != "Garrison").ToList();
        }

        private static Task Rows()
        {
            string root = DashboardSource.RepoRoot();
            string plan = Path.Combine(root, "AGENTS_PLAN.md");
            if (!File.Exists(plan)) plan = Path.Combine(root, "archive", "AGENTS_PLAN.md");
            string text = File.ReadAllText(plan).Replace("\r\n", "\n");
            int begin = text.IndexOf("\n## Garrison parity\n", StringComparison.Ordinal);
            List<string> planned = Table(text.Substring(begin, text.IndexOf("\n## ", begin + 4, StringComparison.Ordinal) - begin)).Select(r => r[0]).ToList();
            AssertTrue(planned.Count > 40, "the matrix was read from the plan: " + planned.Count);
            List<string[]> rows = Table(Page());
            AssertEqual(String.Join("\n", planned.Order(StringComparer.Ordinal)), String.Join("\n", rows.Select(r => r[0]).Order(StringComparer.Ordinal)), "capabilities");
            AssertEqual("", String.Join("\n", rows.Where(r => !_Levels.Contains(r[2]) || !r[3].Contains("](", StringComparison.Ordinal)).Select(r => r[0])), "rows without a level or a link");
            return Task.CompletedTask;
        }

        private static Task Names()
        {
            ApiSurfaceDocument surface = ApiSurfaceFiles.LoadBaseline();
            HashSet<string> known = surface.Mcp.Select(t => t.Name).Concat(surface.Rest.Select(r => r.Method + " " + r.Route)).ToHashSet(StringComparer.Ordinal);
            List<string> unknown = Regex.Matches(Page(), "`([a-z]+(?:_[a-z]+)+|[A-Z]+ /api/[^`]+)`").Select(m => m.Groups[1].Value)
                .Where(n => !n.StartsWith("garrison_", StringComparison.Ordinal) && !known.Contains(n)).Distinct().ToList();
            AssertEqual("", String.Join("\n", unknown), "names that do not exist");
            return Task.CompletedTask;
        }

        #endregion
    }
}
