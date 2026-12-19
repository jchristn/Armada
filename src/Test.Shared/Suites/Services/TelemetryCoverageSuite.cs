namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every instrument of the Admiral is tested, documented and shown (AG-9.9): a new one fails here until it has a test, a
    /// row in docs/TELEMETRY.md with its labels, and a Grafana panel or the words "API only".
    /// </summary>
    public sealed class TelemetryCoverageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.TelemetryCoverage";

        // Instruments of the rollups (AG-9.2). Their rule and panels are here; this allowance ends when the rollups arrive.
        private static readonly HashSet<string> _Arriving = new HashSet<string>(StringComparer.Ordinal) { "armada.insights.rollup.duration", "armada.insights.rollup.lag" };

        // Counters a service adds to in passing, with the suite that runs that service and measures them.
        private static readonly Dictionary<string, string> _MeasuredIn = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "armada.admission.lock_timeouts", "SequentialDispatchSuite" },
            { "armada.admission.lock_wait_seconds", "SequentialDispatchSuite" },
            { "armada.admission.stuck", "AdmissionStuckSuite" },
            { "armada.artifacts.bytes", "ArtifactsSuite" },
            { "armada.artifacts.refused.total", "ArtifactsSuite" },
            { "armada.artifacts.stored.total", "ArtifactsSuite" },
            { "armada.captains.recoveries", "StallRecoverySuite" },
            { "armada.captains.stalls", "StallRecoverySuite" },
            { "armada.concurrency.limit_violations", "ConcurrencyInvariantSuite" },
            { "armada.docks.provisioned", "DockServiceSuite" },
            { "armada.docks.reclaimed", "DockServiceSuite" },
            { "armada.fleet_action.target_duration", "FleetActionRunnerSuite" },
            { "armada.fleet_action.targets", "FleetActionRunnerSuite" },
            { "armada.handoffs.redriven", "ReviewGateSuite" },
            { "armada.mergequeue.processed", "MergeQueueProcessingSuite" },
            { "armada.missions.failed", "StallRecoverySuite" },
            { "armada.missions.queue_seconds", "SequentialDispatchSuite" },
            { "armada.missions.runtime_exceeded", "StageOverrunSuite" },
            { "armada.missions.slot_wait_seconds", "SequentialDispatchSuite" },
            { "armada.reviews.overdue", "ReviewGateSuite" },
            { "armada.runtime_login.renewals", "UsagePerLoginSuite" },
            { "armada.storage.collection_duration", "StorageInventorySuite" },
            { "armada.storage.collections", "StorageInventorySuite" },
            { "armada.storage.observed_bytes", "StorageInventorySuite" },
            { "armada.storage.stage_duration", "StorageInventorySuite" },
            { "armada.vessel_import.items", "VesselImportServiceSuite" },
            { "armada.workspaces.created.total", "ScratchWorkspacesSuite" }
        };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Telemetry coverage", cases: new List<TestCaseDescriptor>
            {
                Case("every_instrument_is_seen", "The instruments the source creates are the ones the running code publishes, each by one owner", SeenAsync),
                Case("labels_are_bounded_and_documented", "Every instrument is recorded by a test, with the labels its row names and no text from outside", LabelsAsync),
                Case("every_instrument_has_a_row_and_a_panel", "docs/TELEMETRY.md lists every instrument with its series, kind and labels, and the dashboards that show it or API only", RowsAsync)
            });
        }

        private static Task SeenAsync()
        {
            List<string> source = InstrumentCatalog.InSource();
            List<string> twice = source.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            AssertEqual("", String.Join(", ", twice), "created twice, so two meanings share one series");
            List<string> published = InstrumentCatalog.Published().Select(r => r.Name).ToList();
            AssertEqual("", String.Join(", ", source.Except(published)), "in the source, and not seen here");
            AssertTrue(source.Count > 100, "the source is read");
            return Task.CompletedTask;
        }

        private static async Task LabelsAsync()
        {
            Dictionary<string, SortedSet<string>> keys = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            List<string> problems = new List<string>();
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            List<InstrumentRow> published = InstrumentCatalog.Published();
            using MeasurementLog log = new MeasurementLog("armada.");
            await InstrumentExercises.RunAsync(db).ConfigureAwait(false);
            log.ReadGauges();
            foreach (MeasurementLogEntry entry in log.Entries)
            {
                if (!keys.TryGetValue(entry.Name, out SortedSet<string>? found)) keys[entry.Name] = found = new SortedSet<string>(StringComparer.Ordinal);
                foreach (string tag in entry.Tags)
                {
                    string[] parts = tag.Split('=', 2);
                    found.Add(parts[0]);
                    if (!Regex.IsMatch(parts[1], "^[A-Za-z0-9][A-Za-z0-9_.+-]{0,63}$")) problems.Add(entry.Name + " has the label value " + tag);
                    foreach (string word in InstrumentExercises.Hostile.Split(' '))
                        if (parts[1].Contains(word, StringComparison.Ordinal)) problems.Add(entry.Name + " shows text from outside: " + tag);
                    if (parts[1] == "999") problems.Add(entry.Name + " shows a number outside the enum: " + tag);
                }
            }

            Dictionary<string, InstrumentRow> rows = InstrumentCatalog.Documented().ToDictionary(r => r.Name, StringComparer.Ordinal);
            string suites = Path.Combine(DashboardSource.RepoRoot(), "src", "Test.Shared", "Suites");
            foreach (InstrumentRow row in published)
            {
                if (_Arriving.Contains(row.Name)) continue;
                if (_MeasuredIn.TryGetValue(row.Name, out string? suite))
                {
                    string? file = Directory.GetFiles(suites, suite + ".cs", SearchOption.AllDirectories).FirstOrDefault();
                    string text = file == null ? "" : File.ReadAllText(file);
                    if (!text.Contains("\"" + row.Name + "\"", StringComparison.Ordinal) || !Regex.IsMatch(text, "MeasurementLog|MeterListener")) problems.Add(row.Name + " is not measured in " + suite);
                }
                else if (!keys.TryGetValue(row.Name, out SortedSet<string>? found)) problems.Add(row.Name + " has no test: record it in InstrumentExercises");
                else if (rows.TryGetValue(row.Name, out InstrumentRow? documented) && !found.SetEquals(documented.Labels)) problems.Add(row.Name + " has the labels " + String.Join(", ", found) + " and its row says " + String.Join(", ", documented.Labels));
            }

            foreach (string name in _MeasuredIn.Keys.Except(published.Select(r => r.Name))) problems.Add(name + " is gone: remove it from the list of this suite");
            AssertEqual("", String.Join("\n", problems.Distinct()), "labels");
        }

        private static Task RowsAsync()
        {
            SortedDictionary<string, GrafanaDashboardFile> dashboards = InstrumentCatalog.Dashboards();
            List<InstrumentRow> documented = InstrumentCatalog.Documented();
            List<string> problems = new List<string>();
            List<InstrumentRow> published = InstrumentCatalog.Published();
            foreach (InstrumentRow row in published)
            {
                row.ShownOn = InstrumentCatalog.ShownOn(row, dashboards);
                InstrumentRow? found = documented.SingleOrDefault(r => r.Name == row.Name);
                if (found == null || found.Series != row.Series || found.Kind != row.Kind || found.ShownOn != row.ShownOn)
                    problems.Add("| `" + row.Name + "` | `" + row.Series + "` | " + row.Kind + " | " + (found == null ? "?" : String.Join(", ", found.Labels.Select(l => "`" + l + "`"))) + " | " + row.ShownOn + " |");
            }

            AssertEqual("", String.Join("\n", problems), "rows to write under \"" + InstrumentCatalog.Heading + "\" of docs/TELEMETRY.md. An instrument no dashboard shows needs a panel, or the row says API only");
            AssertEqual("", String.Join(", ", documented.Select(r => r.Name).Except(published.Select(r => r.Name)).Except(_Arriving)), "rows of instruments that are gone");
            AssertFalse(documented.Any(r => r.Labels.Contains("persona")), "the persona label is gone");
            foreach (string name in new[] { "armada.a2a.tasks.active", "armada.vault.redactions.total", "armada.publish.attempts.total" }) AssertTrue(documented.Any(r => r.Name == name), name);
            return Task.CompletedTask;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });
    }
}
