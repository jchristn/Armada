namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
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

            return new TestSuiteDescriptor(SuiteId, "Helm doctor summary", cases);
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
