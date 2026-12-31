namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The dispatch routing check on a live server: REST and MCP answer alike, the previews agree with the dispatch, and the
    /// employee that takes no missions is refused.
    /// </summary>
    public sealed class DispatchRoutingApiSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.DispatchRoutingApi";
        private const string _Title = "Run build-all.sh v2.1.0 at fc33a0fb2 and verify the pushed images";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Dispatch routing over REST and MCP", new List<TestCaseDescriptor>
            {
                Case("rest", "REST voyages and missions are rerouted when they name nobody, warned about otherwise, and the previews agree", TestTags.Positive, RestAsync),
                Case("mcp", "MCP dispatch and create_mission answer as REST does, and so do their preview tools", TestTags.Positive, McpAsync),
                Case("manager_refused", "REST and MCP refuse an employee that takes no missions and say what to do instead", TestTags.Negative, ManagerAsync)
            });
        }

        private async Task RestAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
            string vesselId = await VesselAsync(fx);
            Voyage voyage = await PostAsync<Voyage>(fx, "/api/v1/voyages", new { Title = "Images", VesselId = vesselId, Missions = new[] { new { Title = _Title, Description = "" } } }, HttpStatusCode.Created);
            RoutingAdvice rerouted = voyage.RoutingAdvice!.Single();
            AssertEqual(RoutingAdviceActionEnum.Rerouted, rerouted.Action);
            Mission stored = await JsonHelper.DeserializeAsync<Mission>(await fx.AuthClient.GetAsync("/api/v1/missions/" + rerouted.MissionId));
            AssertEqual(DutyEnum.Operate, stored.Duty);
            AssertNull(stored.RoutingAdvice, "only the answer of the dispatch carries it");

            Mission single = await PostAsync<Mission>(fx, "/api/v1/missions", new { Title = _Title, Description = "", VesselId = vesselId }, HttpStatusCode.Created);
            AssertEqual(RoutingAdviceActionEnum.Rerouted, single.RoutingAdvice!.Action);
            AssertEqual(DutyEnum.Operate, single.Duty);
            Mission named = await PostAsync<Mission>(fx, "/api/v1/missions", new { Title = _Title, Description = "", VesselId = vesselId, Duty = "Build" }, HttpStatusCode.Created);
            AssertEqual(RoutingAdviceActionEnum.Warned, named.RoutingAdvice!.Action);

            string preview = "/api/v1/vessels/" + vesselId + "/overlap-preview";
            AssertEqual(rerouted.Message, (await PostAsync<MissionOverlapPreview>(fx, preview, new { Title = _Title }, HttpStatusCode.OK)).RoutingAdvice?.Message, "voyage preview");
            AssertEqual(single.RoutingAdvice.Message, (await PostAsync<MissionOverlapPreview>(fx, preview, new { Title = _Title, Standalone = true }, HttpStatusCode.OK)).RoutingAdvice?.Message, "mission preview");
            AssertEqual(named.RoutingAdvice.Message, (await PostAsync<MissionOverlapPreview>(fx, preview, new { Title = _Title, Duty = "Build", Standalone = true }, HttpStatusCode.OK)).RoutingAdvice?.Message, "named preview");
            AssertNull((await PostAsync<MissionOverlapPreview>(fx, preview, new { Title = "Fix the crash when build-all.sh gets no tag" }, HttpStatusCode.OK)).RoutingAdvice, "software work");
            AssertEqual(HttpStatusCode.NotFound, (await fx.AuthClient.PostAsync(preview, JsonHelper.ToJsonContent(new { Title = _Title, Pipeline = "No such pipeline" }))).StatusCode);
        }

        private async Task McpAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
            string vesselId = await VesselAsync(fx);
            string voyage = await ToolAsync(fx, "dispatch", new { title = "Images", vesselId, missions = new[] { new { title = _Title, description = "Report the digests." } } });
            AssertContains("\"Action\":\"Rerouted\"", voyage);
            AssertContains("operate.script", voyage);
            string mission = await ToolAsync(fx, "create_mission", new { title = _Title, description = "Report the digests.", vesselId });
            AssertContains("\"Action\":\"Rerouted\"", mission);
            AssertContains(BuiltInEmployeeNames.DevOpsEngineer.Replace(" ", ""), mission);
            string named = await ToolAsync(fx, "create_mission", new { title = _Title, description = "Report the digests.", vesselId, duty = "Build" });
            AssertContains("\"Action\":\"Warned\"", named);
            AssertContains("\"Action\":\"Rerouted\"", await ToolAsync(fx, "preview_mission_overlap", new { vesselId, title = _Title }));
            AssertContains("\"Action\":\"Warned\"", await ToolAsync(fx, "preview_mission_overlap", new { vesselId, title = _Title, duty = "Build", standalone = true }));

            Pipeline pipeline = (await JsonHelper.DeserializeAsync<EnumerationResult<Pipeline>>(await fx.AuthClient.GetAsync("/api/v1/pipelines?maxResults=1"))).Objects.Single();
            AssertContains("\"Action\":\"Warned\"", await ToolAsync(fx, "preview_stage_resolution", new { pipeline = pipeline.Id, title = _Title }), "a pipeline asked for");
            AssertContains("\"Action\":\"Rerouted\"", await ToolAsync(fx, "preview_stage_resolution", new { pipeline = pipeline.Id, title = _Title, pipelineIsDefault = true }), "the default pipeline");
            AssertContains("\"Action\":\"Warned\"", await ToolAsync(fx, "preview_stage_resolution", new { pipeline = pipeline.Id, title = _Title, pipelineIsDefault = true, workspaceKind = "None" }), "no workspace");
            string right = await ToolAsync(fx, "preview_stage_resolution", new { pipeline = pipeline.Id, title = _Title, pipelineIsDefault = true, duty = "Operate" });
            AssertFalse(right.Contains("\"Action\"", StringComparison.Ordinal), "the right duty: " + right);
            AssertContains(BuiltInEmployeeNames.DevOpsEngineer.Replace(" ", ""), right);
        }

        private async Task ManagerAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
            string vesselId = await VesselAsync(fx);
            string name = "Head " + Guid.NewGuid().ToString("N").Substring(0, 8);
            HttpResponseMessage hired = await fx.AuthClient.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = name, PromptTemplateName = "employee.worker", Duties = new[] { "Manage" } }));
            AssertEqual(HttpStatusCode.Created, hired.StatusCode, await hired.Content.ReadAsStringAsync());
            AssertContains("assign_work", await RefusedAsync(fx, "/api/v1/missions", new { Title = "Refactor", Description = "", VesselId = vesselId, EmployeeName = name }));
            AssertContains("assign_work", await RefusedAsync(fx, "/api/v1/voyages", new { Title = "Refactor", VesselId = vesselId, Missions = new[] { new { Title = "Refactor", Description = "", Employee = name } } }));
            AssertContains("assign_work", await ToolAsync(fx, "dispatch", new { title = "Refactor", vesselId, missions = new[] { new { title = "Refactor", description = "d", employee = name } } }));
        }

        private static async Task<string> RefusedAsync(E2EServerFixture fx, string path, object body)
        {
            HttpResponseMessage response = await fx.AuthClient.PostAsync(path, JsonHelper.ToJsonContent(body));
            string text = await response.Content.ReadAsStringAsync();
            AssertEqual(HttpStatusCode.BadRequest, response.StatusCode, text);
            return text;
        }

        private static async Task<string> VesselAsync(E2EServerFixture fx)
        {
            string name = "routing-e2e-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            return (await PostAsync<Vessel>(fx, "/api/v1/vessels", new { Name = name, RepoUrl = "https://github.com/test/" + name }, HttpStatusCode.Created)).Id;
        }

        private static async Task<T> PostAsync<T>(E2EServerFixture fx, string path, object body, HttpStatusCode expected)
        {
            HttpResponseMessage response = await fx.AuthClient.PostAsync(path, JsonHelper.ToJsonContent(body));
            AssertEqual(expected, response.StatusCode, path + ": " + await response.Content.ReadAsStringAsync());
            return await JsonHelper.DeserializeAsync<T>(response);
        }

        // The answer without spaces, so that indentation does not matter.
        private static async Task<string> ToolAsync(E2EServerFixture fx, string tool, object arguments)
        {
            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + fx.AdminToken);
            string rpc = await McpTestCalls.CallToolAsync(mcp, tool, arguments);
            return (JsonHelper.Deserialize<E2eMcpToolEnvelope>(rpc).Result?.Content.FirstOrDefault()?.Text ?? rpc).Replace(" ", "");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, (CancellationToken _) => body(), tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
