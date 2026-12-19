namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Fails when a guard lacks a row of the decision table, a test, a metric, a name or a line in docs/GUARDS.md (AG-7.10).
    /// </summary>
    public sealed class GuardCoverageSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.GuardCoverage";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rows", "Every guard has one row, with what it counts and what to do instead", Rows),
                Case("settings", "Every row names its limits, every limit belongs to a row, and every guard setting is a limit", Settings),
                Case("tests", "Every guard has a case in the decision table suite", Tests),
                Case("metrics", "Every guard is counted under its own name and its action", Metrics),
                Case("docs", "Every guard has a line in GUARDS.md with its limits and their defaults", Docs)
            };
            return new TestSuiteDescriptor(SuiteId, "Every guard is whole", cases);
        }

        private static void Rows()
        {
            foreach (GuardEnum guard in Enum.GetValues<GuardEnum>())
            {
                AssertEqual(1, GuardDecisionTable.Rows.Count(r => r.Guard == guard), guard + " rows");
                GuardRule rule = GuardDecisionTable.For(guard);
                AssertFalse(String.IsNullOrWhiteSpace(rule.Counts), guard + " says what it counts");
                AssertFalse(String.IsNullOrWhiteSpace(rule.Advice), guard + " says what to do instead");
            }

            AssertEqual(Enum.GetValues<GuardEnum>().Length, GuardDecisionTable.Rows.Count, "no row without a guard");
        }

        private static void Settings()
        {
            // A budget has amounts of its own (AG-7.16) and no limit here.
            foreach (GuardRule rule in GuardDecisionTable.Rows) AssertEqual(rule.Guard != GuardEnum.Budget, rule.Settings.Count > 0, rule.Guard + " has a limit");
            AssertEqual(String.Join(",", GuardSettingCatalog.All.Select(s => s.Name).OrderBy(n => n, StringComparer.Ordinal)),
                String.Join(",", GuardDecisionTable.Rows.SelectMany(r => r.Settings).OrderBy(n => n, StringComparer.Ordinal)), "limits of the rows");
            foreach (GuardSetting setting in GuardSettingCatalog.All) AssertTrue(GuardDecisionTable.For(setting.Guard).Settings.Contains(setting.Name), setting.Name + " belongs to " + setting.Guard);
            List<string> properties = typeof(GuardSettings).GetProperties().Where(p => p.PropertyType == typeof(GuardLimitSettings)).Select(p => p.Name == "ReviewRounds" ? GuardSettingCatalog.ReviewRounds : Char.ToLowerInvariant(p.Name[0]) + p.Name.Substring(1)).ToList();
            AssertEqual("", String.Join(",", properties.Except(GuardSettingCatalog.All.Select(s => s.Name))), "settings that no guard reads");
            GuardSettings defaults = new GuardSettings();
            AssertEqual(GuardSettingCatalog.All.Count, GuardSettingCatalog.All.Select(s => GuardSettingCatalog.Read(defaults, s.Name)).Distinct().Count(), "each name reads a setting of its own");
        }

        private static void Tests()
        {
            HashSet<string> cases = new LoopGuardDecisionTableSuite().Build().Cases.Select(c => c.CaseId).ToHashSet(StringComparer.Ordinal);
            AssertEqual("", String.Join(",", Enum.GetNames<GuardEnum>().Where(guard => !cases.Contains("guard_" + guard))), "guards without a test");
        }

        private static void Metrics()
        {
            List<string> seen = new List<string>();
            using MeterListener listener = new MeterListener();
            listener.InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == ArmadaMetrics.MeterName && instrument.Name == "armada.guards.trips.total") l.EnableMeasurementEvents(instrument);
            };
            listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) =>
            {
                lock (seen) seen.Add(String.Join("|", tags.ToArray().Select(t => t.Key + "=" + t.Value)));
            });
            listener.Start();
            foreach (GuardRule rule in GuardDecisionTable.Rows)
            {
                string expected = "guard=" + TelemetryLabel.Of<GuardEnum>(rule.Guard) + "|action=";
                lock (seen) seen.Clear();
                LineageTelemetry.Tripped(new GuardEvent { Guard = rule.Guard, Action = rule.Action });
                lock (seen)
                {
                    string? found = seen.FirstOrDefault(s => s.StartsWith(expected, StringComparison.Ordinal));
                    AssertNotNull(found, rule.Guard + " is counted");
                    AssertFalse(found!.EndsWith("=" + TelemetryLabel.Other, StringComparison.Ordinal), rule.Action + " has a label");
                }
            }
        }

        private static void Docs()
        {
            string[] lines = File.ReadAllLines(Path.Combine(DashboardSource.RepoRoot(), "docs", "GUARDS.md"));
            GuardSettings defaults = new GuardSettings();
            foreach (GuardRule rule in GuardDecisionTable.Rows)
            {
                string? line = lines.SingleOrDefault(l => l.StartsWith("| `" + rule.Guard + "` |", StringComparison.Ordinal));
                AssertNotNull(line, rule.Guard + " has one line in docs/GUARDS.md");
                foreach (string setting in rule.Settings) AssertContains("`" + setting + "` " + GuardSettingCatalog.Read(defaults, setting).Limit, line!, rule.Guard + " names its limit and default");
            }
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
