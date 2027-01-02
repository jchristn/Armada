namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Services.Localization;
    using Armada.Helm.Rendering;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The words of the mission statuses: the table in Armada.Core and the one in TypeScript hold the same names, and every status
    /// has a name, a description and a tone on every client.
    /// </summary>
    public sealed class StatusWordsSuite : IArmadaTestSuite
    {
        private const string Suite = "Services.StatusWords";
        private const string WordsFile = "src/Armada.Dashboard/src/lib/statusDescriptions.ts";
        private const string ToneFile = "src/Armada.Mobile/src/lib/statusTone.ts";
        private const string AskToneFile = "src/Armada.Mobile/src/components/ask/statusTone.ts";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "every_status_has_words_and_a_tone", "Every mission status has one name in Core and TypeScript, a description, and a tone on the phone and in the terminal UI", () =>
            {
                AssertEqual("", String.Join("\n", Problems(StatusWords.Names, Read(WordsFile), Read(ToneFile), Read(AskToneFile), StatusBadge.Severity)), "status words");
            }));

            cases.Add(TuiCase.Sync(Suite, "a_removed_entry_is_reported", "Taking a name, a description or a tone of any status away fails the comparison", () =>
            {
                string words = Read(WordsFile);
                string tones = Read(ToneFile);
                string ask = Read(AskToneFile);
                foreach (string status in Enum.GetNames<MissionStatusEnum>())
                {
                    string key = status.ToLowerInvariant();
                    Dictionary<string, string> names = StatusWords.Names.Where(n => n.Key != status).ToDictionary(n => n.Key, n => n.Value);
                    AssertReported(status + ": no name in Core", Problems(names, words, tones, ask, StatusBadge.Severity));
                    AssertReported(status + ": no name in TypeScript", Problems(StatusWords.Names, Without(words, "  " + status + ": '"), tones, ask, StatusBadge.Severity));
                    AssertReported(status + ": no description", Problems(StatusWords.Names, Without(words, "  " + key + ": '"), tones, ask, StatusBadge.Severity));
                    AssertReported(status + ": no tone on the phone", Problems(StatusWords.Names, words, Without(tones, "  " + key + ": '"), ask, StatusBadge.Severity));
                    AssertReported(status + ": no tone in the phone's conversations", Problems(StatusWords.Names, words, tones, ask.Replace("'" + key + "'", "''"), StatusBadge.Severity));
                    AssertReported(status + ": no tone in the terminal UI", Problems(StatusWords.Names, words, tones, ask, s => s == status ? StatusSeverityEnum.Info : StatusBadge.Severity(s)));
                }

                string renamed = words.Replace("  InProgress: 'Working',", "  InProgress: 'In Progress',");
                AssertReported("InProgress: \"Working\" in Core, \"In Progress\" in TypeScript", Problems(StatusWords.Names, renamed, tones, ask, StatusBadge.Severity));
                AssertReported("Parked: no mission status", Problems(StatusWords.Names, words.Replace("  InProgress: 'Working',", "  InProgress: 'Working',\n  Parked: 'Parked',"), tones, ask, StatusBadge.Severity));
            }));

            cases.Add(TuiCase.Sync(Suite, "typed_and_named_tones_agree", "The terminal UI gives a mission status the same tone as an enum value and as a name", () =>
            {
                foreach (MissionStatusEnum status in Enum.GetValues<MissionStatusEnum>())
                    AssertEqual(StatusBadge.Severity(status), StatusBadge.Severity(status.ToString()), status.ToString());
            }));

            cases.Add(TuiCase.Sync(Suite, "names_are_translated", "Every name is in every language of the catalog", () =>
            {
                string[] files = Directory.GetFiles(CatalogFiles.Folder, "*.json").Where(f => Path.GetFileName(f) != "index.json").ToArray();
                AssertTrue(files.Length >= 13, "languages");
                foreach (string file in files)
                {
                    string text = File.ReadAllText(file);
                    foreach (string name in StatusWords.Names.Values)
                        AssertTrue(text.Contains("\"" + name + "\": \"", StringComparison.Ordinal), Path.GetFileName(file) + ": " + name);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "cli_and_tui_show_the_name", "The CLI and the terminal UI print the name, in their own color and marker", () =>
            {
                LocalizationService english = new LocalizationService();
                AssertEqual("[gold1]Working[/]", TableRenderer.MissionStatusMarkup("InProgress"), "CLI");
                AssertEqual("[darkorange]Waiting for an answer[/]", TableRenderer.MissionStatusMarkup("AwaitingAnswer"), "CLI, a wait");
                AssertEqual("~ Working", StatusBadge.Label(MissionStatusEnum.InProgress, english), "TUI, typed");
                AssertEqual("! Work produced", StatusBadge.Label("WorkProduced", english), "TUI, by name");
                AssertEqual("", StatusWords.Name(null), "no status");
                AssertEqual("RollingBack", StatusWords.Name("RollingBack"), "a status without a name of its own");
            }));

            return new TestSuiteDescriptor(Suite, "Status words", cases);
        }

        private static List<string> Problems(IReadOnlyDictionary<string, string> core, string words, string tones, string ask, Func<string, StatusSeverityEnum> severity)
        {
            List<string> problems = new List<string>();
            Dictionary<string, string> names = Table(words, "STATUS_WORDS");
            Dictionary<string, string> descriptions = Table(words, "STATUS_DESCRIPTIONS");
            Dictionary<string, string> phone = Table(tones, "TONES");
            HashSet<string> conversation = Regex.Matches(ask, @"'([a-z]+)'").Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
            string[] statuses = Enum.GetNames<MissionStatusEnum>();
            foreach (string status in statuses)
            {
                string key = status.ToLowerInvariant();
                string? name = core.GetValueOrDefault(status);
                string? typeScript = names.GetValueOrDefault(status);
                if (String.IsNullOrWhiteSpace(name)) problems.Add(status + ": no name in Core");
                if (String.IsNullOrWhiteSpace(typeScript)) problems.Add(status + ": no name in TypeScript");
                if (name != null && typeScript != null && name != typeScript) problems.Add(status + ": \"" + name + "\" in Core, \"" + typeScript + "\" in TypeScript");
                if (String.IsNullOrWhiteSpace(descriptions.GetValueOrDefault(key))) problems.Add(status + ": no description");
                if (phone.GetValueOrDefault(key, "info") == "info") problems.Add(status + ": no tone on the phone");
                if (!conversation.Contains(key)) problems.Add(status + ": no tone in the phone's conversations");
                if (severity(status) == StatusSeverityEnum.Info) problems.Add(status + ": no tone in the terminal UI");
            }

            problems.AddRange(core.Keys.Union(names.Keys).Except(statuses).Select(k => k + ": no mission status"));
            return problems;
        }

        /// <summary>The entries of a table that is written with one <c>key: 'value',</c> on a line.</summary>
        private static Dictionary<string, string> Table(string source, string name)
        {
            Match block = Regex.Match(source, @"^(?:export )?const " + name + @"\b[^=]*= \{\n(.*?)^\};", RegexOptions.Singleline | RegexOptions.Multiline);
            AssertTrue(block.Success, "table " + name);
            return Regex.Matches(block.Groups[1].Value, @"^  (\w+): '(.*)',$", RegexOptions.Multiline).ToDictionary(m => m.Groups[1].Value, m => m.Groups[2].Value, StringComparer.Ordinal);
        }

        private static string Without(string source, string start)
        {
            List<string> lines = source.Split('\n').ToList();
            AssertEqual(1, lines.RemoveAll(l => l.StartsWith(start, StringComparison.Ordinal)), "lines that start with" + start);
            return String.Join("\n", lines);
        }

        private static void AssertReported(string expected, List<string> problems)
        {
            AssertEqual(expected, String.Join("\n", problems), "the one problem");
        }

        private static string Read(string path)
        {
            return File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), path)).Replace("\r\n", "\n");
        }
    }
}
