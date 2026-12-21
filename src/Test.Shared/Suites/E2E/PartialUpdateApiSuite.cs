namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// REST regressions for names with spaces in the path, partial captain and employee updates that keep omitted
    /// fields, and the RequireHarborForLaunch server setting.
    /// </summary>
    public sealed class PartialUpdateApiSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>Build the descriptors.</summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor("E2E.PartialUpdateApi", "Named routes and partial updates", new List<TestCaseDescriptor>
            {
                Case("employee_name_with_space_get_put_delete", "An employee named with a space can be read by name, updated and retired", EmployeeNameWithSpaceAsync),
                Case("employee_put_keeps_omitted_default_captain", "Employee PUT without DefaultCaptainId keeps it; explicit null clears it", EmployeeDefaultCaptainAsync),
                Case("captain_put_keeps_omitted_fields", "Captain PUT keeps employees and other fields the body omits", CaptainPartialUpdateAsync),
                Case("mission_employee_update_is_the_same_over_rest_and_mcp", "Mission PUT and MCP update_mission change the employee and duty alike, refuse the same ones, and a body sent back unchanged asks for nothing", MissionEmployeeUpdateAsync),
                Case("captain_merge_keeps_omitted_model_endpoint", "Captain merge keeps ModelEndpointId when the body omits it", CaptainMergeModelEndpointAsync),
                Case("settings_require_harbor_for_launch_roundtrip", "RequireHarborForLaunch is returned by GET and changed by PUT settings", RequireHarborSettingAsync),
                Case("settings_stage_check_timeout_roundtrip", "StageCheckTimeoutMinutes is returned by GET, changed by PUT, and refused outside 1 to 240", StageCheckTimeoutSettingAsync),
            });
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor("E2E.PartialUpdateApi", id, name, body);
        }

        private async Task EmployeeNameWithSpaceAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            string name = "Spaced Employee " + Guid.NewGuid().ToString("N").Substring(0, 8);
            string path = "";
            using (StringContent content = JsonHelper.ToJsonContent(new { Name = name, PromptTemplateName = "employee.worker", Description = "before" }))
            using (HttpResponseMessage created = await client.PostAsync("/api/v1/employees", content, token).ConfigureAwait(false))
                AssertEqual(HttpStatusCode.Created, created.StatusCode, await created.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            path = await EmployeeStore.PathOfAsync(client, name, token).ConfigureAwait(false);

            using (HttpResponseMessage get = await client.GetAsync(path, token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, get.StatusCode, "GET " + path);
                Employee read = await JsonHelper.DeserializeAsync<Employee>(get).ConfigureAwait(false);
                AssertEqual(name, read.Name);
            }

            using (StringContent content = JsonHelper.ToJsonContent(new { Description = "after" }))
            using (HttpResponseMessage put = await client.PutAsync(path, content, token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, put.StatusCode, "PUT " + path);
                Employee updated = await JsonHelper.DeserializeAsync<Employee>(put).ConfigureAwait(false);
                AssertEqual("after", updated.Description);
            }

            using (HttpResponseMessage deleted = await client.DeleteAsync(path, token).ConfigureAwait(false))
                AssertTrue(deleted.IsSuccessStatusCode, "DELETE " + path + " returned " + (int)deleted.StatusCode);
            AssertEqual(EmployeeStatusEnum.Retired, (await ReadEmployeeAsync(client, path, token).ConfigureAwait(false)).Status, "a retired employee keeps its record");
        }

        private async Task EmployeeDefaultCaptainAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            Captain captain = await CreateCaptainAsync(client, new { Name = "default-cpt-" + Guid.NewGuid().ToString("N").Substring(0, 8), Runtime = "ClaudeCode" }, token).ConfigureAwait(false);
            string name = "Default Captain Employee " + Guid.NewGuid().ToString("N").Substring(0, 8);
            string path = "/api/v1/employees/none";
            try
            {
                using (StringContent content = JsonHelper.ToJsonContent(new { Name = name, PromptTemplateName = "employee.worker", DefaultCaptainId = captain.Id }))
                using (HttpResponseMessage created = await client.PostAsync("/api/v1/employees", content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.Created, created.StatusCode, await created.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                path = await EmployeeStore.PathOfAsync(client, name, token).ConfigureAwait(false);

                // The Employees list editor sends name, description, template, scope and routing, not the default captain.
                using (StringContent content = JsonHelper.ToJsonContent(new { Description = "list edit", PromptTemplateName = "employee.worker" }))
                using (HttpResponseMessage put = await client.PutAsync(path, content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode);
                Employee kept = await ReadEmployeeAsync(client, path, token).ConfigureAwait(false);
                AssertEqual(captain.Id, kept.DefaultCaptainId, "an omitted DefaultCaptainId is kept");
                AssertEqual("list edit", kept.Description);

                using (StringContent content = RawJson("{\"defaultCaptainId\":null}"))
                using (HttpResponseMessage put = await client.PutAsync(path, content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode);
                Employee cleared = await ReadEmployeeAsync(client, path, token).ConfigureAwait(false);
                AssertNull(cleared.DefaultCaptainId, "an explicit null clears DefaultCaptainId");
            }
            finally
            {
                using (HttpResponseMessage deleted = await client.DeleteAsync(path, token).ConfigureAwait(false)) { }
                using (HttpResponseMessage deleted = await client.DeleteAsync("/api/v1/captains/" + captain.Id, token).ConfigureAwait(false)) { }
            }
        }

        private async Task CaptainPartialUpdateAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            Captain captain = await CreateCaptainAsync(client, new
            {
                Name = "partial-cpt-" + Guid.NewGuid().ToString("N").Substring(0, 8),
                Runtime = "Codex",
                SystemInstructions = "be brief",
                AllowedDuties = new[] { "Build", "Judge" },
                Tier = "Premium",
                ReasoningEffort = "High"
            }, token).ConfigureAwait(false);
            string path = "/api/v1/captains/" + captain.Id;
            try
            {
                // The Captains list editor did not carry the employee fields.
                string renamed = captain.Name + "-renamed";
                using (StringContent content = JsonHelper.ToJsonContent(new { Name = renamed, Runtime = "Codex" }))
                using (HttpResponseMessage put = await client.PutAsync(path, content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode, await put.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                Captain kept = await ReadCaptainAsync(client, path, token).ConfigureAwait(false);
                AssertEqual(renamed, kept.Name);
                AssertEqual("Build,Judge", String.Join(",", kept.AllowedDuties), "omitted AllowedDuties is kept");
                AssertEqual("be brief", kept.SystemInstructions, "omitted SystemInstructions is kept");
                AssertEqual(CaptainTierEnum.Premium, kept.Tier, "omitted Tier is kept");
                AssertEqual(ReasoningEffortEnum.High, kept.ReasoningEffort, "omitted ReasoningEffort is kept");

                // An explicit null still clears a field; other omitted fields stay.
                using (StringContent content = RawJson("{\"allowedDuties\":null,\"systemInstructions\":null}"))
                using (HttpResponseMessage put = await client.PutAsync(path, content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode, await put.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                Captain cleared = await ReadCaptainAsync(client, path, token).ConfigureAwait(false);
                AssertEqual(0, cleared.AllowedDuties.Count, "explicit null clears AllowedDuties");
                AssertNull(cleared.SystemInstructions, "explicit null clears SystemInstructions");
                AssertEqual(renamed, cleared.Name);
                AssertEqual(AgentRuntimeEnum.Codex, cleared.Runtime, "omitted Runtime is kept");
            }
            finally
            {
                using (HttpResponseMessage deleted = await client.DeleteAsync(path, token).ConfigureAwait(false)) { }
            }
        }

        private async Task MissionEmployeeUpdateAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            string name = "Mission Reviewer " + suffix;
            using (StringContent content = JsonHelper.ToJsonContent(new { Name = name, PromptTemplateName = "employee.judge", Duties = new[] { "Judge", "Test" } }))
            using (HttpResponseMessage created = await client.PostAsync("/api/v1/employees", content, token).ConfigureAwait(false))
                AssertEqual(HttpStatusCode.Created, created.StatusCode, await created.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            string employeePath = await EmployeeStore.PathOfAsync(client, name, token).ConfigureAwait(false);
            string employeeId = employeePath.Substring(employeePath.LastIndexOf('/') + 1);

            // The same caller on both surfaces, so both see the same tenant.
            using HttpClient tools = new HttpClient { BaseAddress = fixture.McpClient.BaseAddress };
            tools.DefaultRequestHeaders.Add("Authorization", "Bearer " + fixture.AdminToken);

            // The word the removal notice gives for persona works on a mission body too.
            Mission rest = await SendMissionAsync(client, HttpMethod.Post, "/api/v1/missions", new { Title = "rest " + suffix, Description = "d", employee = "Worker" }, token).ConfigureAwait(false);
            AssertEqual("Software Engineer", rest.EmployeeName, "employee on create, by its 1.x name");
            Mission mcp = await SendMissionAsync(client, HttpMethod.Post, "/api/v1/missions", new { Title = "mcp " + suffix, Description = "d", EmployeeName = "Worker" }, token).ConfigureAwait(false);
            string path = "/api/v1/missions/" + rest.Id;

            foreach (object change in new object[]
            {
                new { title = "by name", employee = name },
                new { title = "by duty", duty = "Build" },
                new { title = "by id and duty", employee = employeeId, duty = "Test" },
                new { title = "neither" }
            })
            {
                Dictionary<string, object?> arguments = JsonHelper.Deserialize<Dictionary<string, object?>>(JsonHelper.Serialize(change));
                rest = await SendMissionAsync(client, HttpMethod.Put, path, arguments, token).ConfigureAwait(false);
                arguments["missionId"] = mcp.Id;
                string answer = await McpTestCalls.CallToolAsync(tools, "update_mission", arguments).ConfigureAwait(false);
                mcp = await ReadMissionAsync(client, "/api/v1/missions/" + mcp.Id, token).ConfigureAwait(false);
                AssertEqual(mcp.Title, rest.Title, answer);
                AssertEqual(mcp.EmployeeId, rest.EmployeeId, rest.Title + " employee id");
                AssertEqual(mcp.EmployeeName, rest.EmployeeName, rest.Title + " employee name");
                AssertEqual(mcp.Duty, rest.Duty, rest.Title + " duty");
            }

            AssertEqual(employeeId, rest.EmployeeId, "the last change named the employee");
            AssertEqual(DutyEnum.Test, rest.Duty, "and the duty");

            await MissionEmployeeRefusedAsync(client, tools, path, mcp.Id, new Dictionary<string, object?> { ["employee"] = "Nobody " + suffix }, "was not found", token).ConfigureAwait(false);
            await MissionEmployeeRefusedAsync(client, tools, path, mcp.Id, new Dictionary<string, object?> { ["employee"] = name, ["duty"] = "Build" }, "does not have the duty Build", token).ConfigureAwait(false);

            // The record's own names work, and the name counts when only it changed.
            rest.EmployeeName = "Judge";
            rest.Duty = DutyEnum.Judge;
            rest = await SendMissionAsync(client, HttpMethod.Put, path, rest, token).ConfigureAwait(false);
            AssertEqual("Code Reviewer", rest.EmployeeName, "EmployeeName changed beside the stored EmployeeId");
            rest.EmployeeId = employeeId;
            rest = await SendMissionAsync(client, HttpMethod.Put, path, rest, token).ConfigureAwait(false);
            AssertEqual(name, rest.EmployeeName, "EmployeeId changed beside the stored EmployeeName");

            // Retired since: the stored record can still be sent back, and asking for the employee is refused.
            using (HttpResponseMessage retired = await client.DeleteAsync(employeePath, token).ConfigureAwait(false))
                AssertTrue(retired.IsSuccessStatusCode, await retired.Content.ReadAsStringAsync(token).ConfigureAwait(false));
            rest.Title = "edited after " + suffix;
            rest = await SendMissionAsync(client, HttpMethod.Put, path, rest, token).ConfigureAwait(false);
            AssertEqual(employeeId, rest.EmployeeId, "a retired employee keeps the work it has");
            await MissionEmployeeRefusedAsync(client, tools, path, mcp.Id, new Dictionary<string, object?> { ["employee"] = name }, "is retired", token).ConfigureAwait(false);

            rest.VesselId = "vsl_missing";
            using (StringContent content = JsonHelper.ToJsonContent(rest))
            using (HttpResponseMessage refused = await client.PutAsync(path, content, token).ConfigureAwait(false))
                AssertEqual(HttpStatusCode.NotFound, refused.StatusCode, "a vessel the caller cannot see");
        }

        private static async Task MissionEmployeeRefusedAsync(HttpClient client, HttpClient tools, string path, string mcpMissionId, Dictionary<string, object?> arguments, string reason, CancellationToken token)
        {
            Mission before = await ReadMissionAsync(client, path, token).ConfigureAwait(false);
            using (StringContent content = JsonHelper.ToJsonContent(arguments))
            using (HttpResponseMessage refused = await client.PutAsync(path, content, token).ConfigureAwait(false))
            {
                string body = await refused.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                AssertEqual(HttpStatusCode.BadRequest, refused.StatusCode, body);
                AssertContains(reason, body, "REST");
            }

            Mission after = await ReadMissionAsync(client, path, token).ConfigureAwait(false);
            AssertEqual(before.Title + before.EmployeeId + before.Duty, after.Title + after.EmployeeId + after.Duty, "a refused update changes nothing");
            arguments["missionId"] = mcpMissionId;
            AssertContains(reason, await McpTestCalls.CallToolAsync(tools, "update_mission", arguments).ConfigureAwait(false), "MCP");
        }

        private static async Task<Mission> SendMissionAsync(HttpClient client, HttpMethod method, string path, object body, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, path) { Content = JsonHelper.ToJsonContent(body) };
            using HttpResponseMessage response = await client.SendAsync(request, token).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertTrue(response.IsSuccessStatusCode, method + " " + path + ": " + text);
            return JsonHelper.Deserialize<Mission>(text);
        }

        private static async Task<Mission> ReadMissionAsync(HttpClient client, string path, CancellationToken token)
        {
            using HttpResponseMessage response = await client.GetAsync(path, token).ConfigureAwait(false);
            return JsonHelper.Deserialize<Mission>(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
        }

        private Task CaptainMergeModelEndpointAsync(CancellationToken token)
        {
            JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
            Captain existing = new Captain { Name = "api-cpt", Runtime = AgentRuntimeEnum.ApiEndpoint, ModelEndpointId = "mep_keep", AllowedDuties = new List<DutyEnum> { DutyEnum.Build } };

            string omitted = "{\"name\":\"api-cpt\",\"runtime\":\"ApiEndpoint\",\"model\":\"m\"}";
            Captain merged = EntityUpdateMerger.MergeCaptain(existing, JsonSerializer.Deserialize<Captain>(omitted, options)!, CaptainUpdateFieldPresence.FromJson(omitted, options));
            AssertEqual("mep_keep", merged.ModelEndpointId, "omitted ModelEndpointId is kept");
            AssertEqual(DutyEnum.Build, merged.AllowedDuties.Single());
            AssertEqual("m", merged.Model);

            string cleared = "{\"modelEndpointId\":null}";
            Captain clearedMerge = EntityUpdateMerger.MergeCaptain(existing, JsonSerializer.Deserialize<Captain>(cleared, options)!, CaptainUpdateFieldPresence.FromJson(cleared, options));
            AssertNull(clearedMerge.ModelEndpointId, "explicit null clears ModelEndpointId");
            AssertEqual("api-cpt", clearedMerge.Name, "omitted Name is kept");
            AssertEqual(AgentRuntimeEnum.ApiEndpoint, clearedMerge.Runtime, "omitted Runtime is kept");

            Captain replaced = EntityUpdateMerger.MergeCaptain(existing, new Captain { Name = "api-cpt", Runtime = AgentRuntimeEnum.ApiEndpoint });
            AssertEqual(0, replaced.AllowedDuties.Count, "the two-argument overload keeps full-replacement semantics");
            return Task.CompletedTask;
        }

        private async Task RequireHarborSettingAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            RequireHarborSettingsView before = await ReadSettingsAsync(client, token).ConfigureAwait(false);
            try
            {
                using (StringContent content = JsonHelper.ToJsonContent(new { RequireHarborForLaunch = !before.RequireHarborForLaunch }))
                using (HttpResponseMessage put = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.OK, put.StatusCode, await put.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                    RequireHarborSettingsView response = await JsonHelper.DeserializeAsync<RequireHarborSettingsView>(put).ConfigureAwait(false);
                    AssertEqual(!before.RequireHarborForLaunch, response.RequireHarborForLaunch, "PUT response");
                }
                AssertEqual(!before.RequireHarborForLaunch, (await ReadSettingsAsync(client, token).ConfigureAwait(false)).RequireHarborForLaunch, "GET after PUT");

                using (StringContent content = JsonHelper.ToJsonContent(new { MaxCaptains = before.MaxCaptains }))
                using (HttpResponseMessage put = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode);
                AssertEqual(!before.RequireHarborForLaunch, (await ReadSettingsAsync(client, token).ConfigureAwait(false)).RequireHarborForLaunch, "an unrelated PUT keeps the value");
            }
            finally
            {
                using (StringContent content = JsonHelper.ToJsonContent(new { RequireHarborForLaunch = before.RequireHarborForLaunch }))
                using (HttpResponseMessage restore = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false)) { }
            }
        }

        private async Task StageCheckTimeoutSettingAsync(CancellationToken token)
        {
            E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            HttpClient client = fixture.AuthClient;
            int before = (await ReadClientSettingsAsync(client, token).ConfigureAwait(false)).StageCheckTimeoutMinutes ?? -1;
            AssertEqual(Armada.Core.Constants.DefaultStageCheckTimeoutMinutes, before, "reported with its default");
            try
            {
                using (StringContent content = JsonHelper.ToJsonContent(new { StageCheckTimeoutMinutes = 45 }))
                using (HttpResponseMessage put = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, put.StatusCode, await put.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                AssertEqual(45, (await ReadClientSettingsAsync(client, token).ConfigureAwait(false)).StageCheckTimeoutMinutes, "GET after PUT");

                using (StringContent content = JsonHelper.ToJsonContent(new { StageCheckTimeoutMinutes = 241 }))
                using (HttpResponseMessage put = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.BadRequest, put.StatusCode, "out of range");
                AssertEqual(45, (await ReadClientSettingsAsync(client, token).ConfigureAwait(false)).StageCheckTimeoutMinutes, "a refused value changes nothing");
            }
            finally
            {
                using (StringContent content = JsonHelper.ToJsonContent(new { StageCheckTimeoutMinutes = before }))
                using (HttpResponseMessage restore = await client.PutAsync("/api/v1/settings", content, token).ConfigureAwait(false)) { }
            }
        }

        private static async Task<Armada.Client.Models.SettingsData> ReadClientSettingsAsync(HttpClient client, CancellationToken token)
        {
            using (HttpResponseMessage get = await client.GetAsync("/api/v1/settings", token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, get.StatusCode);
                return await JsonHelper.DeserializeAsync<Armada.Client.Models.SettingsData>(get).ConfigureAwait(false);
            }
        }

        private static async Task<RequireHarborSettingsView> ReadSettingsAsync(HttpClient client, CancellationToken token)
        {
            using (HttpResponseMessage get = await client.GetAsync("/api/v1/settings", token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, get.StatusCode);
                return await JsonHelper.DeserializeAsync<RequireHarborSettingsView>(get).ConfigureAwait(false);
            }
        }

        private static async Task<Captain> CreateCaptainAsync(HttpClient client, object body, CancellationToken token)
        {
            using (StringContent content = JsonHelper.ToJsonContent(body))
            using (HttpResponseMessage created = await client.PostAsync("/api/v1/captains", content, token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.Created, created.StatusCode, await created.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                return await JsonHelper.DeserializeAsync<Captain>(created).ConfigureAwait(false);
            }
        }

        private static async Task<Captain> ReadCaptainAsync(HttpClient client, string path, CancellationToken token)
        {
            using (HttpResponseMessage get = await client.GetAsync(path, token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, get.StatusCode);
                return await JsonHelper.DeserializeAsync<Captain>(get).ConfigureAwait(false);
            }
        }

        private static async Task<Employee> ReadEmployeeAsync(HttpClient client, string path, CancellationToken token)
        {
            using (HttpResponseMessage get = await client.GetAsync(path, token).ConfigureAwait(false))
            {
                AssertEqual(HttpStatusCode.OK, get.StatusCode, "GET " + path);
                return await JsonHelper.DeserializeAsync<Employee>(get).ConfigureAwait(false);
            }
        }

        private static StringContent RawJson(string json)
        {
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        #endregion
    }
}
