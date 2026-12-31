namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Which duty and employee a running Admiral stores for work that names the Technical Writer or asks for a security review,
    /// over REST and MCP, and that the Recorded and FullPipeline voyages still end with a recording.
    /// </summary>
    public sealed class DocumentDispatchSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.DocumentDispatch";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Dispatch of documentation, recording and security reviews", new List<TestCaseDescriptor>
            {
                Case("missions_store_the_duty", "A mission that names the Technical Writer is Document, with the duty Record or the name Recorder it is Record, and an Audit security review goes to the Security Engineer, over REST and MCP", TestTags.Positive, MissionsAsync),
                Case("voyages_still_record", "Recorded and FullPipeline voyages end with a Record stage, also when a mission names the Technical Writer without a duty in a voyage of its own", TestTags.Positive, VoyagesAsync),
                Case("duty_the_writer_lacks", "The Technical Writer is refused for a duty it does not have, and an unknown duty is refused; nothing is created", TestTags.Negative, RefusedAsync)
            });
        }

        private static async Task MissionsAsync(E2EServerFixture fx, ArmadaClient admin, Vessel vessel, CancellationToken token)
        {
            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", fx.AdminToken);
            await mcp.InitializeAsync(token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, "Technical Writer", null, null, "Technical Writer", DutyEnum.Document, token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, "Technical Writer", "Record", null, "Technical Writer", DutyEnum.Record, token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, "Recorder", null, null, "Technical Writer", DutyEnum.Record, token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, null, "Document", null, "Technical Writer", DutyEnum.Document, token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, null, "SecurityReview", "Audit", "Security Engineer", DutyEnum.SecurityReview, token).ConfigureAwait(false);
            await StoredAsync(fx, vessel, mcp, "Security Engineer", null, "Audit", "Security Engineer", DutyEnum.SecurityReview, token).ConfigureAwait(false);
        }

        private static async Task VoyagesAsync(E2EServerFixture fx, ArmadaClient admin, Vessel vessel, CancellationToken token)
        {
            foreach (string pipeline in new[] { "Recorded", "FullPipeline" })
            {
                List<Mission> stages = await VoyageAsync(fx, new { Title = vessel.Name + pipeline, VesselId = vessel.Id, Pipeline = pipeline, Missions = new[] { new { Title = "Work", Description = "Do it." } } }, token).ConfigureAwait(false);
                AssertTrue(stages.Count > 1, pipeline + " has stages");
                Mission last = stages.Single(m => !stages.Any(o => o.DependsOnMissionId == m.Id));
                AssertEqual(DutyEnum.Record, last.Duty, pipeline);
                AssertEqual("Technical Writer", last.EmployeeName, pipeline);
                AssertFalse(stages.Any(m => m.Duty == DutyEnum.Document || m.Duty == DutyEnum.SecurityReview), pipeline + " got no new stage");
            }

            List<Mission> alone = await VoyageAsync(fx, new { Title = vessel.Name + "alone", VesselId = vessel.Id, Pipeline = "WorkerOnly", Missions = new[] { new { Title = "Guide", Description = "Correct it.", Employee = "Technical Writer" } } }, token).ConfigureAwait(false);
            AssertEqual(DutyEnum.Document, alone.Single().Duty, "a voyage of one stage is a mission that names it");
        }

        private static async Task RefusedAsync(E2EServerFixture fx, ArmadaClient admin, Vessel vessel, CancellationToken token)
        {
            foreach (string duty in new[] { "Build", "SecurityReview", "Documentation", " " })
            {
                HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "No", Description = "No.", VesselId = vessel.Id, Employee = "Technical Writer", EmployeeName = "Technical Writer", Duty = duty }), token).ConfigureAwait(false);
                AssertEqual(400, (int)response.StatusCode, "'" + duty + "': " + await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            }

            AssertEqual(0, (await fx.Server.Database.Missions.EnumerateByVesselAsync(vessel.Id, token).ConfigureAwait(false)).Count, "nothing is created");
        }

        // Create the same mission over REST and MCP, and compare what is stored, not what the answer says.
        private static async Task StoredAsync(E2EServerFixture fx, Vessel vessel, McpToolClient mcp, string? employee, string? duty, string? mode, string expected, DutyEnum expectedDuty, CancellationToken token)
        {
            string title = "m-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            Dictionary<string, object> rest = new Dictionary<string, object> { ["Title"] = title, ["Description"] = "Do it.", ["VesselId"] = vessel.Id };
            Dictionary<string, object> tool = new Dictionary<string, object> { ["title"] = title, ["description"] = "Do it.", ["vesselId"] = vessel.Id };
            if (employee != null) { rest["EmployeeName"] = employee; tool["employee"] = employee; }
            if (duty != null) { rest["Duty"] = duty; tool["duty"] = duty; }
            if (mode != null) { rest["Mode"] = mode; tool["mode"] = mode; }
            HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(rest), token).ConfigureAwait(false);
            string answer = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertTrue(response.IsSuccessStatusCode, answer);
            string called = await mcp.CallToolAsync("create_mission", System.Text.Json.JsonSerializer.Serialize(tool), token).ConfigureAwait(false);

            List<Mission> stored = (await fx.Server.Database.Missions.EnumerateByVesselAsync(vessel.Id, token).ConfigureAwait(false)).Where(m => m.Title == title).ToList();
            AssertEqual(2, stored.Count, "one over REST and one over MCP: " + called);
            foreach (Mission mission in stored)
            {
                AssertEqual(expected, mission.EmployeeName, employee + "/" + duty);
                AssertEqual(expectedDuty, mission.Duty, employee + "/" + duty);
                if (mode != null) AssertEqual(MissionModeEnum.Audit, mission.Mode);
            }
        }

        private static async Task<List<Mission>> VoyageAsync(E2EServerFixture fx, object body, CancellationToken token)
        {
            HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(body), token).ConfigureAwait(false);
            string answer = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertTrue(response.IsSuccessStatusCode, answer);
            Voyage voyage = JsonHelper.Deserialize<Voyage>(answer);
            return await fx.Server.Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, ArmadaClient, Vessel, CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, SuiteId + "." + id, name, async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using ArmadaClient admin = LiveServerSetup.Admin(fx);
                string label = "documents-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                Vessel vessel = await fx.Server.Database.Vessels.CreateAsync(new Vessel(label, "https://example.invalid/" + label + ".git") { TenantId = Constants.DefaultTenantId }, token).ConfigureAwait(false);
                await body(fx, admin, vessel, token).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
