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
    /// The shipped Grafana dashboards and alert rules (AG-9.10, AG-9.11): the files are valid and provisioned, and every
    /// query reads instruments and labels that exist.
    /// </summary>
    public sealed class GrafanaDashboardsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.GrafanaDashboards";
        private static readonly string[] _Shipped =
        {
            "armada-a2a", "armada-agent-traffic", "armada-attention", "armada-captain-selection", "armada-concurrency", "armada-fleet-operations", "armada-guards", "armada-organization",
            "armada-pipeline-reliability", "armada-publishing", "armada-reliability", "armada-runtime-logins", "armada-storage", "armada-usage", "armada-wakes"
        };

        private static readonly string[] _New = { "armada-a2a", "armada-agent-traffic", "armada-attention", "armada-guards", "armada-organization", "armada-publishing", "armada-wakes" };

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Grafana dashboards and alert rules", cases: new List<TestCaseDescriptor>
            {
                Case("files_are_valid", "Every dashboard parses, is named after its uid, and lays its panels out without overlap", FilesAsync),
                Case("panels_query_what_exists", "Every panel reads instruments that exist, by labels they carry", PanelsAsync),
                Case("rules_query_what_exists", "Every alert rule reads instruments that exist, says what to do, and is described in docs/ALERTS.md", RulesAsync),
                Case("compose_provisions_them", "Both compose files mount the dashboards, data sources and rules, and offer an Alertmanager that is commented out", ComposeAsync)
            });
        }

        private static Task FilesAsync()
        {
            SortedDictionary<string, GrafanaDashboardFile> dashboards = InstrumentCatalog.Dashboards();
            AssertEqual(String.Join(", ", _Shipped), String.Join(", ", dashboards.Keys), "dashboards");
            string sources = File.ReadAllText(Directory.GetFiles(Path.Combine(InstrumentCatalog.Observability(), "grafana", "provisioning", "datasources")).Single()).Replace("\r\n", "\n");
            foreach (KeyValuePair<string, GrafanaDashboardFile> pair in dashboards)
            {
                AssertEqual(pair.Key, pair.Value.Uid, "uid");
                AssertFalse(String.IsNullOrWhiteSpace(pair.Value.Title), pair.Key + " has a title");
                AssertTrue(pair.Value.Panels.Count > 0, pair.Key + " has panels");
                foreach (GrafanaPanelFile panel in pair.Value.Panels)
                {
                    string where = pair.Key + " " + panel.Title;
                    if (panel.Type == "row") continue;
                    AssertTrue(panel.Targets.Count > 0 && panel.Targets.All(t => !String.IsNullOrWhiteSpace(t.Expr)), where + " has a query");
                    AssertFalse(_New.Contains(pair.Key) && String.IsNullOrWhiteSpace(panel.Description), where + " explains itself");
                    if (panel.Datasource?.Uid != null) AssertContains("uid: " + panel.Datasource.Uid + "\n", sources, where + " names a data source that is provisioned");
                    GrafanaGridFile grid = panel.GridPos;
                    AssertTrue(grid.W > 0 && grid.H > 0 && grid.X >= 0 && grid.X + grid.W <= 24, where + " fits the grid");
                    foreach (GrafanaPanelFile other in pair.Value.Panels.Where(p => !ReferenceEquals(p, panel)))
                        AssertFalse(grid.X < other.GridPos.X + other.GridPos.W && other.GridPos.X < grid.X + grid.W && grid.Y < other.GridPos.Y + other.GridPos.H && other.GridPos.Y < grid.Y + grid.H, where + " lies over " + other.Title);
                }
            }

            return Task.CompletedTask;
        }

        private static Task PanelsAsync()
        {
            List<InstrumentRow> rows = InstrumentCatalog.Documented();
            List<string> problems = new List<string>();
            foreach (KeyValuePair<string, GrafanaDashboardFile> pair in InstrumentCatalog.Dashboards())
                foreach (GrafanaPanelFile panel in pair.Value.Panels)
                    foreach (GrafanaTargetFile target in panel.Targets)
                        problems.AddRange(Check(target.Expr, rows).Select(p => pair.Key + " " + panel.Title + ": " + p));
            AssertEqual("", String.Join("\n", problems), "queries");
            AssertEqual(1, Check("sum(armada_nothing_total)", rows).Count, "an instrument that does not exist is found");
            AssertEqual(1, Check("sum by (persona) (armada_turns_total)", rows).Count, "so is a label");
            AssertEqual(1, Check("sum(armada_turns_total{persona=\"x\"})", rows).Count, "and a label in a selector");
            return Task.CompletedTask;
        }

        private static Task RulesAsync()
        {
            List<InstrumentRow> rows = InstrumentCatalog.Documented();
            string text = File.ReadAllText(Path.Combine(InstrumentCatalog.Observability(), "prometheus-rules.yml"));
            string docs = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "ALERTS.md"));
            Dictionary<string, string> rules = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string rule in text.Split("- alert: ").Skip(1))
            {
                string name = rule.Split('\n')[0].Trim();
                string expression = Regex.Match(rule, "expr: (.+)").Groups[1].Value;
                rules.Add(name, expression);
                AssertEqual("", String.Join("; ", Check(expression, rows)), name);
                AssertTrue(rule.Contains("summary: \"", StringComparison.Ordinal) && rule.Contains("description: \"", StringComparison.Ordinal) && rule.Contains("severity: ", StringComparison.Ordinal), name + " says what it means");
                AssertContains("`" + name + "`", docs, "docs/ALERTS.md describes it");
            }

            AssertContains("armada_lineages_frozen_longest_seconds) > 3600", rules["ArmadaLineageFrozen"], "a lineage frozen for more than an hour");
            AssertContains("armada_guards_trips_total[1h])) > ", rules["ArmadaGuardTripsHigh"], "guard trips above a rate");
            AssertContains("armada_wakes_lag_seconds_bucket[10m]))) > 60", rules["ArmadaWakesLate"], "wakes late by more than a minute");
            AssertContains("armada_a2a_auth_failures_total[15m])) > ", rules["ArmadaA2AAuthenticationFailures"], "refused A2A credentials");
            AssertContains("outcome=\"abandoned\"", rules["ArmadaPushDeliveriesFail"], "push deliveries given up");
            AssertContains("state=\"Failed\"", rules["ArmadaNotificationsFail"], "notifications given up");
            AssertContains("window=~\"expired|3d|7d\"", rules["ArmadaSecretExpiresSoon"], "a secret inside seven days of its expiry");
            AssertContains("> 3600", rules["ArmadaInsightsRollupLate"], "rollups more than an hour behind");
            return Task.CompletedTask;
        }

        private static Task ComposeAsync()
        {
            string folder = InstrumentCatalog.Observability();
            string prometheus = File.ReadAllText(Path.Combine(folder, "prometheus.yml"));
            AssertContains("/etc/prometheus/prometheus-rules.yml", prometheus, "Prometheus loads the rules");
            AssertContains("# alerting:", prometheus, "the Alertmanager is off");
            AssertContains("path: /var/lib/grafana/dashboards", File.ReadAllText(Directory.GetFiles(Path.Combine(folder, "grafana", "provisioning", "dashboards")).Single()), "the provider reads the mounted folder");
            AssertContains("receiver: nobody", File.ReadAllText(Path.Combine(folder, "alertmanager.yml")), "the shipped configuration sends nothing");
            foreach (string file in new[] { "compose.yaml", "compose.split.yaml" })
            {
                // A checkout on Windows may have CRLF line endings.
                string compose = File.ReadAllText(Path.Combine(folder, "..", file)).Replace("\r\n", "\n");
                foreach (string mount in new[] { "./observability/prometheus-rules.yml:/etc/prometheus/prometheus-rules.yml", "./observability/grafana/provisioning:/etc/grafana/provisioning", "./observability/grafana/dashboards:/var/lib/grafana/dashboards" })
                    AssertContains("      - " + mount, compose, file);
                AssertContains("\n  # alertmanager:\n", compose, file + " offers the Alertmanager");
                AssertFalse(compose.Contains("\n  alertmanager:", StringComparison.Ordinal), file + " starts none by itself");
                foreach (Match mount in Regex.Matches(compose, "- (\\./observability/[^:]+):")) AssertTrue(Path.Exists(Path.Combine(folder, "..", mount.Groups[1].Value)), file + " mounts " + mount.Groups[1].Value);
            }

            return Task.CompletedTask;
        }

        // What is wrong with a query: a series nothing emits, or a label that none of its series carries.
        private static List<string> Check(string expression, List<InstrumentRow> rows)
        {
            List<InstrumentRow> read = InstrumentCatalog.Read(expression, rows, out List<string> unknown);
            List<string> problems = unknown.Select(n => n + " is emitted by nothing").ToList();
            HashSet<string> labels = read.SelectMany(r => r.Labels).Concat(new[] { "le", "service" }).ToHashSet(StringComparer.Ordinal);
            IEnumerable<string> used = Regex.Matches(expression, "by ?\\(([a-z0-9_, ]+)\\)").SelectMany(m => m.Groups[1].Value.Split(',')).Select(l => l.Trim())
                .Concat(Regex.Matches(expression, "[{,] ?([a-z0-9_]+) ?(?:=~|!~|!=|=)\"").Select(m => m.Groups[1].Value));
            if (unknown.Count == 0) problems.AddRange(used.Distinct().Where(l => !labels.Contains(l)).Select(l => "no series of it has the label " + l));
            return problems;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });
    }
}
