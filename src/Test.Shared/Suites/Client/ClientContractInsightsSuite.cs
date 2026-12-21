namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for Insights (AG-9.4): every view, its exports, the definitions, the state
    /// of the rollups, the effect of a revision and one lineage in numbers. The numbers themselves are in E2E.Insights.
    /// </summary>
    public sealed class ClientContractInsightsSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.Contract.Insights";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "Armada.Client contract: Insights", new List<TestCaseDescriptor>
            {
                ClientContract.Case(Suite, this, "views", "Every view answers as itself, and a range that does not read is refused", ViewsAsync),
                ClientContract.Case(Suite, this, "rollups", "Definitions, state, a new count, the time zone and both exports", RollupsAsync),
                ClientContract.Case(Suite, this, "revision_and_lineage", "The effect of a revision, and a lineage's summary and timeline", RevisionAndLineageAsync)
            });
        }

        private static async Task ViewsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            InsightsQuery week = new InsightsQuery { Range = "7d", Bucket = InsightBucketEnum.Week };
            AssertEqual(InsightViewEnum.Attention, (await c.Insights.GetAttentionAsync(week))!.View);
            AssertEqual(InsightViewEnum.Organization, (await c.Insights.GetOrganizationAsync(week))!.View);
            AssertEqual(InsightViewEnum.People, (await c.Insights.GetPeopleAsync(week))!.View);
            AssertEqual(InsightViewEnum.Feedback, (await c.Insights.GetFeedbackAsync(week))!.View);
            AssertEqual(InsightViewEnum.Escalations, (await c.Insights.GetEscalationsAsync(week))!.View);
            AssertEqual(InsightViewEnum.Guards, (await c.Insights.GetGuardsAsync(week))!.View);
            AssertEqual(InsightViewEnum.Wakes, (await c.Insights.GetWakesAsync(week))!.View);
            AssertEqual(InsightViewEnum.A2a, (await c.Insights.GetA2aAsync(week))!.View);
            AssertEqual(InsightViewEnum.Publishing, (await c.Insights.GetPublishingAsync(week))!.View);
            AssertEqual(InsightViewEnum.Capacity, (await c.Insights.GetCapacityAsync(week))!.View);
            AssertEqual(InsightViewEnum.Cost, (await c.Insights.GetCostAsync(week))!.View);
            AssertEqual(InsightViewEnum.Cost, (await c.Insights.GetAsync(InsightViewEnum.Cost, week))!.View);
            await ClientContract.ExpectErrorAsync(() => c.Insights.GetCostAsync(new InsightsQuery { Range = "soon" }), "a range", 400, 400);
        }

        private static async Task RollupsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            AssertTrue((await c.Insights.GetDefinitionsAsync())!.Count > 20);
            AssertEqual(3, (await c.Insights.GetStatusAsync())!.Tables.Count);
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            AssertEqual(1, (await c.Insights.RollUpAsync(new InsightsRollupRequest { From = today, To = today }))!.Days);
            AssertEqual("UTC", (await c.Insights.SetTimeZoneAsync("UTC"))!.TimeZone);
            AssertStartsWith("View,Table,", (await c.Insights.ExportCsvAsync(InsightViewEnum.People))!);
            AssertEqual(InsightViewEnum.People, (await c.Insights.ExportAsync(InsightViewEnum.People))!.View);
        }

        private static async Task RevisionAndLineageAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Employee worker = (await c.Employees.GetByNameAsync("Software Engineer"))!;
            AssertEqual(worker.Id, (await c.Employees.GetRevisionEffectAsync(worker.Id, 1))!.EmployeeId);
            Mission mission = (await c.Missions.CreateAsync(new Mission("insights", "work")))!;
            AssertEqual(1L, (await c.Lineages.GetSummaryAsync(mission.LineageId!))!.Missions);
            AssertTrue((await c.Lineages.EnumerateTimelineAsync(mission.LineageId!, new ArmadaPageQuery { MaxResults = 5 }))!.Objects.Count > 0);
        }
    }
}
