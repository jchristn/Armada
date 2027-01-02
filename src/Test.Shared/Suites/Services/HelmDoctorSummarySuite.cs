namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Settings;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The last line of <c>armada doctor</c> reflects warnings (UT-19): it never says "All checks passed." under WARN rows,
    /// and every WARN row the command prints is counted.
    /// </summary>
    public sealed class HelmDoctorSummarySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmDoctorSummary";

        /// <summary>
        /// Build the doctor summary descriptors.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("summary_reflects_warnings", "UT-19: the summary says all checks passed only with no failures and no warnings", () =>
            {
                AssertEqual("All checks passed.", DoctorSummary.Text(0, 0), "clean run");
                AssertEqual("green", DoctorSummary.Color(0, 0), "clean run is green");
                string warned = DoctorSummary.Text(0, 3);
                AssertFalse(warned.Contains("All checks passed", StringComparison.Ordinal), "warnings never read as all passed: " + warned);
                AssertContains("3 warning(s)", warned, "warnings counted");
                AssertEqual("gold1", DoctorSummary.Color(0, 3), "warnings are gold");
                AssertEqual("1 issue(s) found. See suggestions above.", DoctorSummary.Text(1, 0), "failures unchanged");
                AssertContains("2 issue(s) found and 4 warning(s)", DoctorSummary.Text(2, 4), "both counted");
            }));

            cases.Add(Case("every_warn_row_is_counted", "UT-19: DoctorCommand prints every WARN row through the counting helper", () =>
            {
                string path = Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Helm", "Commands", "DoctorCommand.cs");
                string[] lines = File.ReadAllLines(path);
                List<string> direct = lines
                    .Select((text, index) => new { text, index })
                    .Where(l => l.text.Contains("[gold1]WARN[/]", StringComparison.Ordinal) && !l.text.Contains("AnsiConsole.MarkupLine(\"[gold1]WARN[/]  \" + markup)", StringComparison.Ordinal))
                    .Select(l => "line " + (l.index + 1) + ": " + l.text.Trim())
                    .ToList();
                AssertEqual(0, direct.Count, "WARN rows printed without Warn(), so the summary would not count them:\n" + String.Join("\n", direct));
                AssertFalse(lines.Any(l => l.Contains("\"[green]All checks passed.[/]\"", StringComparison.Ordinal)), "the summary comes from DoctorSummary");
            }));

            cases.Add(Case("skip_says_why", "A skipped check says why: not signed in, not allowed, an older Admiral, or no answer", () =>
            {
                AssertContains("armada login", DoctorSkip.Reason(new AdmiralTargetException(AdmiralTargetErrorEnum.Unauthorized, "x")), "not signed in");
                AssertContains("may not", DoctorSkip.Reason(new AdmiralTargetException(AdmiralTargetErrorEnum.Forbidden, "x")), "no permission");
                AssertContains("older", DoctorSkip.Reason(new HttpRequestException("x", null, HttpStatusCode.NotFound)), "no such route");
                AssertContains("could not be asked", DoctorSkip.Reason(new HttpRequestException("x")), "no connection");
                AssertContains("did not answer", DoctorSkip.Reason(new HttpRequestException("x", null, HttpStatusCode.InternalServerError)), "a server error");
            }));

            cases.Add(Case("limit_above_cap_is_found", "SU-4: a recovery limit above MaxRecoveryAttempts is named with its cap, and one within it is not", () =>
            {
                AssertEqual("", Findings(new ArmadaSettings()), "the defaults");
                AssertEqual("", Findings(new ArmadaSettings { MaxModelTimeoutRecoveries = 2, MaxRecoveryAttempts = 3 }), "below the cap");
                AssertEqual("", Findings(new ArmadaSettings { MaxModelTimeoutRecoveries = 5, MaxHostLostRecoveries = 5, MaxRecoveryAttempts = 5 }), "at the cap");
                AssertEqual("", Findings(new ArmadaSettings { MaxProcessExitRecoveries = 10, MaxAdmiralRestartRecoveries = 20, MaxLandingRetries = 10 }), "limits without a cap");

                string timeout = Findings(new ArmadaSettings { MaxModelTimeoutRecoveries = 5, MaxRecoveryAttempts = 3 });
                AssertEqual("MaxModelTimeoutRecoveries is 5, above its cap: MaxRecoveryAttempts is 3, so Armada uses 3. Raise MaxRecoveryAttempts to 5 or lower MaxModelTimeoutRecoveries to 3 in settings.json.", timeout);

                List<string> all = DoctorCommand.RecoveryLimitFindings(new ArmadaSettings { MaxModelTimeoutRecoveries = 10, MaxHostLostRecoveries = 10, UnclassifiedResumeLimit = 3, MaxRecoveryAttempts = 0 });
                AssertEqual(3, all.Count, String.Join("\n", all));
                AssertContains("MaxHostLostRecoveries is 10", all[1]);
                AssertContains("UnclassifiedResumeLimit is 3", all[2]);
                AssertContains("no MaxResumes", all[2], "a model profile can set another cap");
            }));

            cases.Add(new TestCaseDescriptor(SuiteId, "limit_above_cap_warns", "SU-4: armada doctor warns about a model timeout limit of 5 with a cap of 3, and not about one of 3",
                async (CancellationToken ct) =>
                {
                    string above = await DoctorAsync(5, ct).ConfigureAwait(false);
                    AssertContains("WARN MaxModelTimeoutRecoveries is 5, above its cap: MaxRecoveryAttempts is 3", above);
                    string within = await DoctorAsync(3, ct).ConfigureAwait(false);
                    AssertContains("PASS Settings file is valid JSON", within, "the settings were read");
                    AssertFalse(within.Contains("above its cap", StringComparison.Ordinal), within);
                }, tags: new List<string> { TestTags.Positive }));

            cases.Add(Case("limits_read_the_same", "SU-4: docs/RECOVERY.md and the comments of ArmadaSettings ask the same question about each recovery limit, and the defaults are true", () =>
            {
                string source = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Core", "Settings", "ArmadaSettings.cs"));
                string doc = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "RECOVERY.md")).Replace("\r\n", "\n");
                int start = doc.IndexOf("## Which limit is which\n", StringComparison.Ordinal);
                AssertTrue(start >= 0, "the section exists");
                string section = doc.Substring(start, doc.IndexOf("\n## ", start + 3, StringComparison.Ordinal) - start);
                string comments = Regex.Replace(source, @"\s+(///\s*)?", " ");
                ArmadaSettings defaults = new ArmadaSettings();
                List<string> groups = new List<string>();
                List<string> names = new List<string>();
                foreach (string line in section.Split('\n').Where(l => l.StartsWith("| The ", StringComparison.Ordinal)))
                {
                    string[] cells = line.Trim('|', ' ').Split('|').Select(c => c.Trim()).ToArray();
                    string name = cells[2].Trim('`');
                    names.Add(name);
                    if (!groups.Contains(cells[0])) groups.Add(cells[0]);
                    object? owner = defaults;
                    foreach (string part in name.Split('.')) owner = owner!.GetType().GetProperty(part)?.GetValue(owner);
                    AssertEqual(cells[3], owner?.ToString(), "default of " + name);
                    if (name.Contains('.')) continue; // Documented on its own settings class.
                    string expected = "<summary> Recovery limit (" + Char.ToLowerInvariant(cells[0][0]) + cells[0].Substring(1) + "): " + cells[1].Replace("`", "");
                    int property = comments.IndexOf(" public int " + name + " {", StringComparison.Ordinal);
                    AssertTrue(property > 0, name + " is a setting");
                    int summary = comments.LastIndexOf("<summary>", property, StringComparison.Ordinal);
                    AssertTrue(comments.Substring(summary, property - summary).StartsWith(expected, StringComparison.Ordinal), name + ": the comment starts with \"" + expected + "\"");
                }

                AssertEqual("The agent stopped,The work is wrong,The landing did not happen", String.Join(",", groups));
                AssertEqual(Regex.Matches(source, @"/// Recovery limit \(").Count, names.Count(n => !n.Contains('.')), "every recovery limit of the settings is in the table");
                AssertEqual(names.Count, names.Distinct().Count(), "each limit once");
            }));

            return new TestSuiteDescriptor(SuiteId, "Helm doctor summary", cases);
        }

        private static string Findings(ArmadaSettings settings) => String.Join("\n", DoctorCommand.RecoveryLimitFindings(settings));

        // Runs the real command against a stub on this machine, with the settings file of the test run.
        private static async Task<string> DoctorAsync(int modelTimeouts, CancellationToken token)
        {
            string path = ArmadaSettings.DefaultSettingsPath;
            byte[]? previous = File.Exists(path) ? await File.ReadAllBytesAsync(path, token).ConfigureAwait(false) : null;
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            try
            {
                ArmadaSettings settings = new ArmadaSettings
                {
                    DataDirectory = TestTemp.NewDirectory("helm-doctor"),
                    AdmiralPort = new Uri(stub.BaseUrl).Port,
                    MaxModelTimeoutRecoveries = modelTimeouts,
                    MaxRecoveryAttempts = 3
                };
                await settings.SaveAsync(path).ConfigureAwait(false);
                HelmCliRun run = await HelmCliHarness.RunHandledAsync("doctor").ConfigureAwait(false);
                return Regex.Replace(run.Output, @"\s+", " ");
            }
            finally
            {
                if (previous != null) await File.WriteAllBytesAsync(path, previous, CancellationToken.None).ConfigureAwait(false);
                else File.Delete(path);
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { TestTags.Positive });
        }
    }
}
