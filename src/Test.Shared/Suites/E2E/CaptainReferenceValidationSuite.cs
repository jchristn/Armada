namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A routing setting that names a captain or runtime login that does not exist is refused on every surface (ML-5):
    /// employee priority and tier-up ladder matchers, pipeline stage targets (create and update), mission captain
    /// targets and voyage targets and captain assignments answer 400 over REST, InvalidArgument over MCP and a
    /// WebSocket InvalidArgument error, with a message naming the field and the id. Known ids are accepted.
    /// </summary>
    public sealed class CaptainReferenceValidationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "E2E.CaptainReferenceValidation";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (string surface in new[] { "rest", "mcp", "ws" })
            {
                string s = surface;
                cases.Add(new TestCaseDescriptor(Suite, s + "_employee_matchers", s.ToUpperInvariant() + ": employee priorities and tier-up ladder refuse unknown captain and login ids on create and update",
                    async ct => await EmployeeAsync(s).ConfigureAwait(false)));
                cases.Add(new TestCaseDescriptor(Suite, s + "_pipeline_stage_targets", s.ToUpperInvariant() + ": pipeline stage CaptainTarget refuses unknown captain and login ids on create and update",
                    async ct => await PipelineAsync(s).ConfigureAwait(false)));
                cases.Add(new TestCaseDescriptor(Suite, s + "_mission_target", s.ToUpperInvariant() + ": mission CaptainTarget refuses an unknown captain or login",
                    async ct => await MissionAsync(s).ConfigureAwait(false)));
            }

            cases.Add(new TestCaseDescriptor(Suite, "rest_voyage_targets_and_assignments", "REST: voyage mission targets and captain assignments refuse unknown ids and create nothing", async ct =>
                await VoyageRestAsync().ConfigureAwait(false)));
            cases.Add(new TestCaseDescriptor(Suite, "mcp_dispatch_targets_and_assignments", "MCP dispatch: voyage targets and captain assignments refuse unknown ids", async ct =>
                await VoyageMcpAsync().ConfigureAwait(false)));

            return new TestSuiteDescriptor(Suite, "Unknown captain and login references are refused", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task EmployeeAsync(string surface)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Captain captain = await db.Captains.CreateAsync(new Captain("ref-captain") { TenantId = Armada.Core.Constants.DefaultTenantId }).ConfigureAwait(false);
            RuntimeLogin login = await CreateLoginAsync(db, captain.TenantId, "ref-login").ConfigureAwait(false);
            EmployeeSurface api = new EmployeeSurface(fx, surface);

            AssertEqual("invalid", await api.CreateAsync(new { Name = "ref-unknown-captain", PromptTemplateName = "employee.worker", CaptainPriorities = new[] { new { CaptainId = "cpt_missing_ref" } } }).ConfigureAwait(false), "unknown priority captain on create");
            AssertEqual("invalid", await api.CreateAsync(new { Name = "ref-unknown-login", PromptTemplateName = "employee.worker", Ladder = new[] { new { LoginId = "rlg_missing_ref" } } }).ConfigureAwait(false), "unknown ladder login on create");
            AssertNull(await db.Employees.ReadByNameAsync(Armada.Core.Constants.DefaultTenantId, "ref-unknown-captain").ConfigureAwait(false), "a refused create stores nothing");

            AssertEqual("ok", await api.CreateAsync(new
            {
                Name = "ref-known", PromptTemplateName = "employee.worker",
                CaptainPriorities = new object[] { new { CaptainId = captain.Id }, new { LoginId = login.Id } },
                Ladder = new object[] { new { LoginId = login.Id } }
            }).ConfigureAwait(false), "known ids are accepted");

            AssertEqual("invalid", await api.UpdateAsync("ref-known", new { CaptainPriorities = new[] { new { LoginId = "rlg_missing_ref" } } }).ConfigureAwait(false), "unknown priority login on update");
            AssertEqual("invalid", await api.UpdateAsync("ref-known", new { Ladder = new[] { new { CaptainId = "cpt_missing_ref" } } }).ConfigureAwait(false), "unknown ladder captain on update");
            Employee stored = (await db.Employees.ReadByNameAsync(Armada.Core.Constants.DefaultTenantId, "ref-known").ConfigureAwait(false))!;
            AssertEqual(captain.Id, stored.CaptainPriorities[0].CaptainId, "a refused update changes nothing");
            AssertEqual(login.Id, stored.Ladder[0].LoginId, "a refused update keeps the ladder");
        }

        private static async Task PipelineAsync(string surface)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Captain captain = await db.Captains.CreateAsync(new Captain("ref-pipeline-captain")).ConfigureAwait(false);
            RuntimeLogin login = await CreateLoginAsync(db, captain.TenantId, "ref-pipeline-login").ConfigureAwait(false);

            string unknownCaptain = await PipelineWriteAsync(fx, surface, true, "ref-pipeline", new { Kind = "Captain", CaptainId = "cpt_missing_ref" }).ConfigureAwait(false);
            AssertStartsWith("invalid", unknownCaptain, "unknown stage captain on create");
            AssertContains("cpt_missing_ref", unknownCaptain, "the message names the captain");
            AssertNull(await db.Pipelines.ReadByNameAsync("ref-pipeline").ConfigureAwait(false), "a refused create stores nothing");

            AssertEqual("ok", await PipelineWriteAsync(fx, surface, true, "ref-pipeline", new { Kind = "Login", LoginId = login.Id }).ConfigureAwait(false), "a known login is accepted");
            string unknownLogin = await PipelineWriteAsync(fx, surface, false, "ref-pipeline", new { Kind = "Login", LoginId = "rlg_missing_ref" }).ConfigureAwait(false);
            AssertStartsWith("invalid", unknownLogin, "unknown stage login on update");
            AssertContains("rlg_missing_ref", unknownLogin, "the message names the login");
            Pipeline stored = (await db.Pipelines.ReadByNameAsync("ref-pipeline").ConfigureAwait(false))!;
            AssertEqual(login.Id, stored.Stages.Single().CaptainTarget!.LoginId, "a refused update changes nothing");
            AssertEqual("ok", await PipelineWriteAsync(fx, surface, false, "ref-pipeline", new { Kind = "Captain", CaptainId = captain.Id }).ConfigureAwait(false), "a known captain is accepted on update");
        }

        private static async Task MissionAsync(string surface)
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Vessel vessel = await CreateVesselAsync(db).ConfigureAwait(false);

            string login = await MissionCreateAsync(fx, surface, vessel.Id, new { Kind = "Login", LoginId = "rlg_missing_ref" }).ConfigureAwait(false);
            AssertStartsWith("invalid", login, "unknown mission login");
            AssertContains("rlg_missing_ref", login, "the message names the login");
            string captain = await MissionCreateAsync(fx, surface, vessel.Id, new { Kind = "Captain", CaptainId = "cpt_missing_ref" }).ConfigureAwait(false);
            AssertStartsWith("invalid", captain, "unknown mission captain");
            AssertContains("cpt_missing_ref", captain, "the message names the captain");
            AssertFalse((await db.Missions.EnumerateAsync().ConfigureAwait(false)).Any(m => m.Title == "ref-mission"), "no mission was stored");
        }

        private static async Task VoyageRestAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Vessel vessel = await CreateVesselAsync(db).ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);

            using HttpResponseMessage target = await rest.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new
            {
                Title = "ref-voyage-target", VesselId = vessel.Id,
                Missions = new[] { new { Title = "m1", Description = "d1", CaptainTarget = new { Kind = "Login", LoginId = "rlg_missing_ref" } } }
            })).ConfigureAwait(false);
            string targetBody = await target.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.BadRequest, target.StatusCode, targetBody);
            AssertContains("rlg_missing_ref", targetBody, "the message names the login");

            using HttpResponseMessage assignment = await rest.PostAsync("/api/v1/voyages", JsonHelper.ToJsonContent(new
            {
                Title = "ref-voyage-assignment", VesselId = vessel.Id,
                Missions = new[] { new { Title = "m1", Description = "d1" } },
                CaptainAssignments = new[] { new { EmployeeName = "Worker", CaptainId = "cpt_missing_ref" } }
            })).ConfigureAwait(false);
            string assignmentBody = await assignment.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(HttpStatusCode.BadRequest, assignment.StatusCode, assignmentBody);
            AssertContains("cpt_missing_ref", assignmentBody, "the message names the captain");

            AssertFalse((await db.Voyages.EnumerateAsync().ConfigureAwait(false)).Any(v => v.Title.StartsWith("ref-voyage", StringComparison.Ordinal)), "no voyage was created");
        }

        private static async Task VoyageMcpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Vessel vessel = await CreateVesselAsync(db).ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(true);

            string target = await McpTestCalls.CallToolAsync(mcp, "dispatch", new
            {
                title = "ref-voyage-target", vesselId = vessel.Id,
                captainTarget = new { kind = "Captain", captainId = "cpt_missing_ref" },
                missions = new[] { new { title = "m1", description = "d1" } }
            }).ConfigureAwait(false);
            AssertContains("cpt_missing_ref", target, "the voyage default target names the captain");
            AssertContains("not found", target, "the error says the captain was not found");

            string assignment = await McpTestCalls.CallToolAsync(mcp, "dispatch", new
            {
                title = "ref-voyage-assignment", vesselId = vessel.Id,
                missions = new[] { new { title = "m1", description = "d1" } },
                captainAssignments = new[] { new { employeeName = "Worker", loginId = "rlg_missing_ref" } }
            }).ConfigureAwait(false);
            AssertContains("rlg_missing_ref", assignment, "the assignment names the login");
            AssertContains("not found", assignment, "the error says the login was not found");

            AssertFalse((await db.Voyages.EnumerateAsync().ConfigureAwait(false)).Any(v => v.Title.StartsWith("ref-voyage", StringComparison.Ordinal)), "no voyage was created");
        }

        private static async Task<string> PipelineWriteAsync(SecurityTestServer fx, string surface, bool create, string name, object target)
        {
            switch (surface)
            {
                case "rest":
                {
                    using HttpClient rest = fx.CreateRestClient(true);
                    object body = new { Name = name, Stages = new[] { new { Order = 1, EmployeeName = "Worker", CaptainTarget = target } } };
                    using HttpResponseMessage response = create
                        ? await rest.PostAsync("/api/v1/pipelines", JsonHelper.ToJsonContent(body)).ConfigureAwait(false)
                        : await rest.PutAsync("/api/v1/pipelines/" + name, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
                    string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (response.IsSuccessStatusCode) return "ok";
                    return response.StatusCode == HttpStatusCode.BadRequest ? "invalid: " + text : "http " + (int)response.StatusCode + ": " + text;
                }
                case "mcp":
                {
                    using HttpClient mcp = fx.CreateMcpClient(true);
                    string text = await McpTestCalls.CallToolAsync(mcp, create ? "create_pipeline" : "update_pipeline", new
                    {
                        name = name,
                        stages = new[] { new { employeeName = "Worker", captainTarget = Lower(target) } }
                    }).ConfigureAwait(false);
                    return FromText(text);
                }
                default:
                {
                    string action = create ? "create_pipeline" : "update_pipeline";
                    object data = new { Name = name, Stages = new[] { new { Order = 1, EmployeeName = "Worker", CaptainTarget = target } } };
                    return FromText(await SendAsync(fx, action, create ? null : name, data).ConfigureAwait(false));
                }
            }
        }

        private static async Task<string> MissionCreateAsync(SecurityTestServer fx, string surface, string vesselId, object target)
        {
            switch (surface)
            {
                case "rest":
                {
                    using HttpClient rest = fx.CreateRestClient(true);
                    using HttpResponseMessage response = await rest.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "ref-mission", Description = "d", VesselId = vesselId, CaptainTarget = target })).ConfigureAwait(false);
                    string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (response.IsSuccessStatusCode) return "ok";
                    return response.StatusCode == HttpStatusCode.BadRequest ? "invalid: " + text : "http " + (int)response.StatusCode + ": " + text;
                }
                case "mcp":
                {
                    using HttpClient mcp = fx.CreateMcpClient(true);
                    return FromText(await McpTestCalls.CallToolAsync(mcp, "create_mission", new { title = "ref-mission", description = "d", vesselId = vesselId, captainTarget = Lower(target) }).ConfigureAwait(false));
                }
                default:
                    return FromText(await SendAsync(fx, "create_mission", null, new { Title = "ref-mission", Description = "d", VesselId = vesselId, CaptainTarget = target }).ConfigureAwait(false));
            }
        }

        private static async Task<string> SendAsync(SecurityTestServer fx, string action, string? id, object data)
        {
            Uri rest = new Uri(fx.BaseUrl);
            using WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(rest.Port, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false);
            await ws.SendAsync(new { Route = "command", action = action, id = id, data = data }).ConfigureAwait(false);
            string? reply = await ws.WaitForAsync(m => m.Contains("\"" + action + "\"") && (m.Contains("command.result") || m.Contains("command.error"))).ConfigureAwait(false);
            AssertNotNull(reply, "No WebSocket reply to " + action);
            return reply!;
        }

        private static Dictionary<string, object?> Lower(object value)
        {
            Dictionary<string, object?> source = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object?>>(System.Text.Json.JsonSerializer.Serialize(value)) ?? new Dictionary<string, object?>();
            Dictionary<string, object?> lowered = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, object?> kvp in source) lowered[Char.ToLowerInvariant(kvp.Key[0]) + kvp.Key.Substring(1)] = kvp.Value;
            return lowered;
        }

        private static string FromText(string reply)
        {
            if (reply.Contains("InvalidArgument") || reply.Contains("\"code\":\"BadRequest\"")) return "invalid: " + reply;
            if (reply.Contains("command.error") || reply.Contains("ErrorCode")) return "error: " + reply;
            return "ok";
        }

        private static async Task<DatabaseDriver> OpenAsync(SecurityTestServer fx)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        private static async Task<RuntimeLogin> CreateLoginAsync(DatabaseDriver db, string? tenantId, string name)
        {
            return await db.RuntimeLogins.CreateAsync(new RuntimeLogin
            {
                Name = name,
                Runtime = AgentRuntimeEnum.ClaudeCode,
                TenantId = tenantId ?? Armada.Core.Constants.DefaultTenantId,
                ConfigDirectory = Path.Combine(Path.GetTempPath(), "armada-test-logins", name + "-" + Guid.NewGuid().ToString("N"))
            }).ConfigureAwait(false);
        }

        private static async Task<Vessel> CreateVesselAsync(DatabaseDriver db)
        {
            Fleet fleet = await db.Fleets.CreateAsync(new Fleet("ref-fleet")).ConfigureAwait(false);
            Vessel vessel = new Vessel("ref-vessel", "https://example.invalid/ref.git");
            vessel.FleetId = fleet.Id;
            return await db.Vessels.CreateAsync(vessel).ConfigureAwait(false);
        }

        #endregion
    }
}
