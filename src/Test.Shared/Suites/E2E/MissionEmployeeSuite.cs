namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The employee of a mission on the surfaces: the list filter, the refusal to change it once the mission has started,
    /// the name a pipeline stage shows after a rename, and the page size of a voyage list with blockers.
    /// </summary>
    public sealed class MissionEmployeeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.MissionEmployee";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "The employee of a mission", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "list_filter", "The mission list takes an employee id or name on REST, MCP and WebSocket, also after a rename",
                    async (CancellationToken ct) => await ListFilterAsync(ct).ConfigureAwait(false), new List<string> { TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "started_mission_keeps_employee", "REST and MCP refuse another employee or duty on a mission that has started, and take the same one",
                    async (CancellationToken ct) => await StartedAsync(ct).ConfigureAwait(false), new List<string> { TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "stage_follows_rename", "A pipeline stage shows the name its employee has now, and keeps the duty an update leaves out",
                    async (CancellationToken ct) => await StageAsync(ct).ConfigureAwait(false), new List<string> { TestTags.EndToEnd }),
                new TestCaseDescriptor(SuiteId, "blockers_page_is_lowered", "includeBlockers with more than 100 per page answers 100 per page on REST and MCP",
                    async (CancellationToken ct) => await BlockersAsync(ct).ConfigureAwait(false), new List<string> { TestTags.EndToEnd })
            });
        }

        private static async Task ListFilterAsync(CancellationToken ct)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            Employee ada = await EmployeeAsync(rest, "Ada", ct).ConfigureAwait(false);
            Employee bob = await EmployeeAsync(rest, "Bob", ct).ConfigureAwait(false);
            using DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, Quiet());
            Mission first = await MissionAsync(db, "ada one", ada, MissionStatusEnum.Complete).ConfigureAwait(false);
            Mission second = await MissionAsync(db, "ada two", ada, MissionStatusEnum.Complete).ConfigureAwait(false);
            await MissionAsync(db, "bob one", bob, MissionStatusEnum.Complete).ConfigureAwait(false);
            string expected = String.Join(",", new[] { first.Id, second.Id }.OrderBy(id => id, StringComparer.Ordinal));

            await RenameAsync(rest, ada, "Grace", ct).ConfigureAwait(false);
            foreach (string employee in new[] { ada.Id, "Ada", "grace" })
            {
                using HttpResponseMessage list = await rest.GetAsync("/api/v1/missions?employee=" + employee, ct).ConfigureAwait(false);
                EnumerationResult<Mission> page = await JsonHelper.DeserializeAsync<EnumerationResult<Mission>>(list).ConfigureAwait(false);
                AssertEqual(expected, Ids(page.Objects.Select(m => m.Id)), "GET missions by " + employee);
                AssertEqual(2L, (long)page.TotalRecords, "the total counts the same rows");
                using HttpResponseMessage posted = await rest.PostAsync("/api/v1/missions/summaries/enumerate", JsonHelper.ToJsonContent(new { Employee = employee }), ct).ConfigureAwait(false);
                EnumerationResult<MissionSummary> summaries = await JsonHelper.DeserializeAsync<EnumerationResult<MissionSummary>>(posted).ConfigureAwait(false);
                AssertEqual(expected, Ids(summaries.Objects.Select(m => m.Id)), "enumerate summaries by " + employee);

                using HttpClient mcp = fx.CreateMcpClient(true);
                string text = await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "missions", employee = employee }).ConfigureAwait(false);
                AssertTrue(text.Contains(first.Id) && text.Contains(second.Id) && !text.Contains("bob one"), "MCP enumerate by " + employee + ": " + text);
            }

            using WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(new Uri(fx.BaseUrl).Port, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false);
            await ws.SendAsync(new { Route = "command", action = "list_missions", data = new { Employee = "Bob" } }).ConfigureAwait(false);
            string? reply = await ws.WaitForAsync(m => m.Contains("\"list_missions\"")).ConfigureAwait(false);
            AssertTrue(reply != null && reply.Contains("bob one") && !reply.Contains("ada one"), "WebSocket list by Bob: " + reply);
        }

        private static async Task StartedAsync(CancellationToken ct)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            using HttpClient mcp = fx.CreateMcpClient(true);
            Employee ada = await EmployeeAsync(rest, "Ada", ct).ConfigureAwait(false);
            Employee bob = await EmployeeAsync(rest, "Bob", ct).ConfigureAwait(false);
            using DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, Quiet());
            Mission done = await MissionAsync(db, "done", ada, MissionStatusEnum.Complete).ConfigureAwait(false);

            using HttpResponseMessage refused = await rest.PutAsync("/api/v1/missions/" + done.Id, JsonHelper.ToJsonContent(new { Title = "new title", employee = "Bob" }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Conflict, refused, "REST, another employee");
            AssertContains("can only change while the mission is Pending", await refused.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            using HttpResponseMessage duty = await rest.PutAsync("/api/v1/missions/" + done.Id, JsonHelper.ToJsonContent(new { Title = "new title", Duty = "Judge" }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Conflict, duty, "REST, another duty");
            string tool = await McpTestCalls.CallToolAsync(mcp, "update_mission", new { missionId = done.Id, title = "new title", employee = bob.Id }).ConfigureAwait(false);
            AssertContains("can only change while the mission is Pending", tool, "MCP, another employee");
            Mission stored = (await db.Missions.ReadAsync(done.Id).ConfigureAwait(false))!;
            AssertEqual(ada.Id, stored.EmployeeId, "the employee stays");
            AssertEqual("done", stored.Title, "a refused update changes nothing");

            using HttpResponseMessage same = await rest.PutAsync("/api/v1/missions/" + done.Id, JsonHelper.ToJsonContent(new { Title = "new title", employee = "Ada", Duty = "Build" }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, same, "the same employee and duty");
            string sameTool = await McpTestCalls.CallToolAsync(mcp, "update_mission", new { missionId = done.Id, title = "newer title", employee = ada.Id, duty = "Build" }).ConfigureAwait(false);
            AssertContains("newer title", sameTool, "MCP, the same employee");
        }

        private static async Task StageAsync(CancellationToken ct)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            Employee ada = await EmployeeAsync(rest, "Ada", ct).ConfigureAwait(false);
            string name = "renamed-" + Guid.NewGuid().ToString("N").Substring(0, 6);
            using HttpResponseMessage created = await rest.PostAsync("/api/v1/pipelines", JsonHelper.ToJsonContent(new { Name = name, Stages = new object[] { new { Order = 1, EmployeeName = "Ada", Duty = "Build" } } }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Created, created, "create the pipeline");

            await RenameAsync(rest, ada, "Grace", ct).ConfigureAwait(false);
            PipelineStage stage = await StageOfAsync(rest, name, ct).ConfigureAwait(false);
            AssertEqual("Grace", stage.EmployeeName, "the stage shows the name of now");
            AssertEqual(ada.Id, stage.EmployeeId, "and the same employee");

            using HttpResponseMessage put = await rest.PutAsync("/api/v1/pipelines/" + name, JsonHelper.ToJsonContent(new { Stages = new object[] { new { Order = 1, EmployeeName = "Grace" } } }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, put, "update without the id and the duty");
            stage = await StageOfAsync(rest, name, ct).ConfigureAwait(false);
            AssertEqual(ada.Id, stage.EmployeeId, "the employee is kept");
            AssertEqual((DutyEnum?)DutyEnum.Build, stage.Duty, "the duty is kept");
        }

        private static async Task BlockersAsync(CancellationToken ct)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            using HttpResponseMessage response = await rest.PostAsync("/api/v1/voyages/progress/enumerate?includeBlockers=true", JsonHelper.ToJsonContent(new { MaxResults = 500 }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, "a large page is lowered, not refused");
            AssertEqual(100, (await JsonHelper.DeserializeAsync<EnumerationResult<VoyageProgress>>(response).ConfigureAwait(false)).MaxResults);
            using HttpClient mcp = fx.CreateMcpClient(true);
            string text = await McpTestCalls.CallToolAsync(mcp, "list_voyage_progress", new { includeBlockers = true, maxResults = 500 }).ConfigureAwait(false);
            AssertFalse(text.Contains("InvalidArgument"), "MCP: " + text);
        }

        private static async Task<Employee> EmployeeAsync(HttpClient rest, string name, CancellationToken ct)
        {
            using HttpResponseMessage response = await rest.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = name, Duties = new[] { "Build" } }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Created, response, "create " + name + ": " + await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<Employee>(response).ConfigureAwait(false);
        }

        private static async Task RenameAsync(HttpClient rest, Employee employee, string name, CancellationToken ct)
        {
            using HttpResponseMessage response = await rest.PutAsync("/api/v1/employees/" + employee.Id, JsonHelper.ToJsonContent(new { Name = name }), ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, "rename: " + await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
        }

        private static async Task<PipelineStage> StageOfAsync(HttpClient rest, string pipeline, CancellationToken ct)
        {
            using HttpResponseMessage response = await rest.GetAsync("/api/v1/pipelines/" + pipeline, ct).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, "read the pipeline");
            return (await JsonHelper.DeserializeAsync<Pipeline>(response).ConfigureAwait(false)).Stages.Single();
        }

        private static async Task<Mission> MissionAsync(DatabaseDriver db, string title, Employee employee, MissionStatusEnum status)
        {
            return await db.Missions.CreateAsync(new Mission(title)
            {
                TenantId = employee.TenantId,
                UserId = Armada.Core.Constants.DefaultUserId,
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                Duty = DutyEnum.Build,
                Status = status
            }).ConfigureAwait(false);
        }

        private static string Ids(IEnumerable<string> ids)
        {
            return String.Join(",", ids.OrderBy(id => id, StringComparer.Ordinal));
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }
    }
}
