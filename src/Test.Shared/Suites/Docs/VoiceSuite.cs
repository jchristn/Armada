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
    /// What a person reads holds no em-dash, and the published pages name no item of a working plan, no curly quote and
    /// none of the phrases that mark text as written by a chat assistant.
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

        // Unambiguous signs of generated text (blader/humanizer, Wikipedia:Signs of AI writing): chat residue, a
        // knowledge-limit disclaimer, and words that no page of Armada needs.
        private static readonly Regex _AssistantPhrases = new Regex(
            @"\bI hope this helps\b|\bgreat question\b|\bcertainly!|\bas an AI\b|\bas of my (last|latest) (update|training)\b|\blet me know if you\b|\bdelv(e|es|ed|ing)\b|\btapestry\b|\btestament to\b|\bgame[- ]changer\b|\bseamless(ly)?\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex _CurlyQuotes = new Regex("[\u2018\u2019\u201C\u201D]", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Voice of what Armada ships", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "no_em_dash", "No text file that ships or is published holds an em-dash", (CancellationToken ct) => NoEmDash(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "no_plan_items", "The README and the pages of docs/ name no item number of a plan", (CancellationToken ct) => NoPlanItems(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "no_assistant_voice", "The README and the pages of docs/ hold no curly quote and no phrase of a chat assistant", (CancellationToken ct) => NoAssistantVoice(), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "assistant_voice_found_in_sample", "The voice check flags each pattern in a sample and passes plain text", (CancellationToken ct) => AssistantVoiceFoundInSample(), new List<string> { TestTags.Negative })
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
            foreach (string page in PublishedPages(root))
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

        private static Task NoAssistantVoice()
        {
            string root = DashboardSource.RepoRoot();
            List<string> found = new List<string>();
            foreach (string page in PublishedPages(root))
            {
                int number = 0;
                foreach (string line in File.ReadLines(page))
                {
                    number++;
                    string? sign = AssistantSign(line);
                    if (sign != null) found.Add(Path.GetRelativePath(root, page) + ":" + number + " " + sign);
                }
            }

            AssertEqual("", String.Join("\n", found), "curly quotes or chat assistant phrases (write straight quotes and say the thing plainly)");
            return Task.CompletedTask;
        }

        private static Task AssistantVoiceFoundInSample()
        {
            List<string> samples = new List<string>
            {
                "Great question! The Admiral lands the work.",
                "I hope this helps you set up a Harbor.",
                "Let's delve into the merge queue.",
                "Armada offers a seamless experience.",
                "The black box is a testament to careful design.",
                "Certainly! Here is the command.",
                "As of my last update, the route was new.",
                "The dashboard\u2019s Settings page.",
                "Choose \u201CConnect Slack\u201D."
            };

            foreach (string sample in samples)
            {
                AssertTrue(AssistantSign(sample) != null, "the check flags: " + sample);
            }

            AssertEqual<string?>(null, AssistantSign("The Admiral's merge queue lands one entry at a time, and \"Connect Slack\" opens the form."), "plain text passes");
            return Task.CompletedTask;
        }

        private static string? AssistantSign(string line)
        {
            Match curly = _CurlyQuotes.Match(line);
            if (curly.Success) return "curly quote";
            Match phrase = _AssistantPhrases.Match(line);
            if (phrase.Success) return "\"" + phrase.Value + "\"";
            return null;
        }

        private static IEnumerable<string> PublishedPages(string root)
        {
            return Directory.GetFiles(Path.Combine(root, "docs"), "*.md").Append(Path.Combine(root, "README.md"));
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
