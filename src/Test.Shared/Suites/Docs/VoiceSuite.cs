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
    /// What a person reads holds no em-dash, and the published pages name no item of a working plan.
    /// </summary>
    public sealed class VoiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Docs.Voice";

        private static readonly HashSet<string> _SkippedDirectories = new HashSet<string>(StringComparer.Ordinal)
        {
            "node_modules", "bin", "obj", "dist", "artifacts", "archive", "installers", "coverage", "test", "__tests__", "Test.Shared"
        };

        private static readonly HashSet<string> _TextExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".md", ".cs", ".ts", ".tsx", ".js", ".css", ".html", ".json", ".yaml", ".yml", ".sh", ".bat", ".ps1", ".py", ".toml", ".props", ".csproj", ".axaml"
        };

        // Working documents: the inventory is the index of the plan, and the readiness report names the item behind each number.
        private static readonly HashSet<string> _MayNameItems = new HashSet<string>(StringComparer.Ordinal) { "RELEASE_INVENTORY_2.0.md", "READINESS_2.0.md" };

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Voice of what Armada ships", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "no_em_dash", "No text file that ships or is published holds an em-dash", (CancellationToken ct) => NoEmDash(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "no_plan_items", "The README and the pages of docs/ name no item number of a plan", (CancellationToken ct) => NoPlanItems(), new List<string> { TestTags.Positive })
            });
        }

        #endregion

        #region Private-Methods

        private static Task NoEmDash()
        {
            string root = DashboardSource.RepoRoot();
            List<string> found = new List<string>();
            int read = 0;
            foreach (string file in TextFiles(root))
            {
                read++;
                int number = 0;
                foreach (string line in File.ReadLines(file))
                {
                    number++;
                    if (line.Contains('\u2014')) found.Add(Path.GetRelativePath(root, file) + ":" + number);
                }
            }

            AssertTrue(read > 1000, "the scan reads the repository: " + read + " files");
            AssertEqual("", String.Join("\n", found), "em-dashes (use a period, a comma, a colon or parentheses)");
            return Task.CompletedTask;
        }

        private static Task NoPlanItems()
        {
            string root = DashboardSource.RepoRoot();
            List<string> found = new List<string>();
            foreach (string page in Directory.GetFiles(Path.Combine(root, "docs"), "*.md").Append(Path.Combine(root, "README.md")))
            {
                if (_MayNameItems.Contains(Path.GetFileName(page))) continue;
                int number = 0;
                foreach (string line in File.ReadLines(page))
                {
                    number++;
                    if (Regex.IsMatch(line, @"\bAG-\d+\.\d+\b|\bAGENTS_PLAN\b")) found.Add(Path.GetRelativePath(root, page) + ":" + number);
                }
            }

            AssertEqual("", String.Join("\n", found), "plan item numbers, which a reader cannot look up");
            return Task.CompletedTask;
        }

        private static IEnumerable<string> TextFiles(string directory)
        {
            foreach (string file in Directory.GetFiles(directory))
            {
                string name = Path.GetFileName(file);
                bool test = name.Contains(".test.", StringComparison.Ordinal);
                if (!test && (name == "Dockerfile" || _TextExtensions.Contains(Path.GetExtension(file)))) yield return file;
            }

            foreach (string child in Directory.GetDirectories(directory))
            {
                string name = Path.GetFileName(child);
                if (name.StartsWith(".", StringComparison.Ordinal) || _SkippedDirectories.Contains(name)) continue;
                foreach (string file in TextFiles(child)) yield return file;
            }
        }

        #endregion
    }
}
