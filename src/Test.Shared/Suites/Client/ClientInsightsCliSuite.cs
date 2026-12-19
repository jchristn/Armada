namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Insights in the CLI at 80 columns (AG-9.15): every value stays whole, a wide table continues in a second block, and words
    /// stand where codes and ids were.
    /// </summary>
    public sealed class ClientInsightsCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.InsightsCli";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Insights in the CLI at 80 columns", cases: new List<TestCaseDescriptor>
            {
                Case("views", "Every view fits, with whole values, words for codes and names for ids", ViewsAsync),
                Case("json_has_every_row", "--json reads the export with every row, and the limit that was asked for otherwise", JsonAsync),
                Case("usage", "Cost by employee, team and lineage fits", UsageAsync),
                Case("effect_and_status", "The effect of a revision sets before and after under each other, and the rollup status fits", EffectAsync)
            });
        }

        private static async Task ViewsAsync()
        {
            using HelmStubServer server = new HelmStubServer(Server());
            foreach (string view in new[] { "attention", "organization", "people", "feedback", "guards", "wakes", "a2a", "publishing", "capacity" })
            {
                string shown = await server.FitsAsync("insights-" + view, "insights", view).ConfigureAwait(false);
                AssertFalse(shown.Contains("emp_", StringComparison.Ordinal), view + " shows names, not ids: " + shown);
                AssertFalse(shown.Contains("/api/v1", StringComparison.Ordinal), view + " names no route");
                if (view == "people")
                {
                    AssertContains("25 of 30 (83%)", shown, "a value is not broken over lines");
                    AssertTrue(shown.Split('\n').Count(l => l.StartsWith("\u2502 Payments Release Enginee", StringComparison.Ordinal)) > 1, "each block names its rows");
                    AssertContains("better than 52 of 98", shown, "beside the range before");
                }

                if (view == "attention")
                {
                    AssertContains("Command permissions", shown, "words for a code");
                    AssertFalse(shown.Contains("Hours are those of", StringComparison.Ordinal), "168 hours are not listed");
                }

                if (view == "a2a") AssertContains("From other teams: Completed", shown, "direction and state");
                if (view == "capacity") AssertContains("5-hour window", shown, "window in words");
            }
        }

        private static async Task JsonAsync()
        {
            StubHttpHandler stub = Server();
            stub.Json("GET", "/api/v1/insights/people/export", ArmadaJson.Serialize(TuiInsightsFixtures.Report(InsightViewEnum.People)));
            using HelmStubServer server = new HelmStubServer(stub);
            await server.RunAsync("insights-json", "insights", "people", "--json").ConfigureAwait(false);
            AssertContains("format=json", stub.Last("GET", "/api/v1/insights/people/export").Query);
            await server.RunAsync("insights-json", "insights", "people", "--json", "--limit", "5").ConfigureAwait(false);
            AssertContains("limit=5", stub.Last("GET", "/api/v1/insights/people").Query);
        }

        private static async Task UsageAsync()
        {
            using HelmStubServer server = new HelmStubServer(Server());
            foreach (string by in new[] { "employee", "subtree", "lineage" })
            {
                string shown = await server.FitsAsync("usage-" + by, "usage", "--by", by).ConfigureAwait(false);
                AssertFalse(shown.Contains("emp_", StringComparison.Ordinal), by + " shows names");
            }
        }

        private static async Task EffectAsync()
        {
            StubHttpHandler stub = Server();
            stub.Json("GET", "/api/v1/employees/emp_ada", ArmadaJson.Serialize(new Employee { Id = "emp_ada", Name = "Ada", TenantId = "ten_default" }));
            using HelmStubServer server = new HelmStubServer(stub);
            string effect = await server.FitsAsync("revisions-effect", "employee", "revisions", "emp_ada", "--number", "4", "--effect").ConfigureAwait(false);
            AssertContains("First-pass rate: better", effect, "verdict");
            AssertContains("    before  12 of 30 (40%, 25 to 58)", effect, "before");
            AssertContains("    after   24 of 30 (80%, 63 to 90)", effect, "after");
            await server.FitsAsync("insights-status", "insights", "status").ConfigureAwait(false);
        }

        private static StubHttpHandler Server()
        {
            StubHttpHandler stub = TuiInsightsFixtures.Server();
            stub.Json("GET", "/api/v1/insights/definitions", ArmadaJson.Serialize(InsightsService.Definitions()));
            stub.Json("GET", "/api/v1/insights/status", ArmadaJson.Serialize(new InsightsRollupStatus { TimeZone = "Europe/Berlin", Tables = new List<InsightsRollupTable> { new InsightsRollupTable { Table = "insight_days", RolledUtc = DateTime.UtcNow.AddMinutes(-12), LagSeconds = 720 } } }));
            return stub;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> run)
        {
            return new TestCaseDescriptor(suiteId: Suite, caseId: id, displayName: name, executeAsync: async ct => await run().ConfigureAwait(false));
        }
    }
}
