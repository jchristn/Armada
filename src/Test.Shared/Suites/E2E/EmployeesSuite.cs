namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Employees over REST, the WebSocket and MCP (AG-1.20, AG-1.22): who may see and change them, what another tenant is
    /// told, and the employee.changed event.
    /// </summary>
    public sealed class EmployeesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Employees";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("other_tenant_is_told_nothing", "Every employee route answers another tenant 404 for an employee it does not own, and lists none of it", TestTags.Negative, OtherTenantAsync),
                Case("person_keeps_to_their_own", "A person who is no admin reads shared employees, changes only their own, and does not see another person's", TestTags.Negative, PersonAsync),
                Case("server_sets_the_rest", "A create ignores what a caller may not set, and an unauthenticated call is refused", TestTags.Negative, ServerSetsAsync),
                Case("query_string_filters", "Query string filters win over the body, and a wrong value is 400", TestTags.Positive, QueryStringAsync),
                Case("removed_names_refused", "A request that still says persona is refused with the removal notice and stores nothing", TestTags.Negative, RemovedNamesAsync),
                Case("unknown_names_refused", "Work for an employee nobody has, and an employee on a prompt template that does not exist, are refused and store nothing", TestTags.Negative, UnknownNamesAsync),
                Case("socket_commands", "The employee commands answer over the WebSocket, the tree for one employee and for all", TestTags.Positive, SocketCommandsAsync),
                Case("changed_event", "Each change raises employee.changed once, to the tenant, and to nobody else when the employee is private", TestTags.Positive, ChangedEventAsync),
                new TestCaseDescriptor(SuiteId, "mcp_tools", "The MCP tools create, read, update, roll back, preview and retire, with typed refusals", ct => McpAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Employees over REST, WebSocket and MCP", cases);
        }

        private static async Task OtherTenantAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-a").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-b").ConfigureAwait(false);
            using ArmadaClient a = Client(fx, owner);
            using ArmadaClient b = Client(fx, stranger);
            Employee employee = (await a.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Secret" }).ConfigureAwait(false))!;
            Employee own = (await b.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Own" }).ConfigureAwait(false))!;
            string path = "/api/v1/employees/" + employee.Id;

            using HttpClient http = stranger.CreateClient(fx.BaseUrl);
            foreach (string call in new[]
            {
                "GET " + path, "GET /api/v1/employees/by-name/Secret", "PUT " + path, "DELETE " + path, "GET " + path + "/duties", "POST " + path + "/revisions/enumerate",
                "GET " + path + "/revisions/1", "POST " + path + "/revisions/1/rollback", "GET /api/v1/organization/tree/" + employee.Id
            })
            {
                string[] parts = call.Split(' ');
                using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(parts[0]), parts[1]);
                if (parts[0] != "GET" && parts[0] != "DELETE") request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                using HttpResponseMessage response = await http.SendAsync(request).ConfigureAwait(false);
                AssertEqual(404, (int)response.StatusCode, call);
            }

            AssertFalse((await b.Employees.EnumerateAsync(new EmployeeEnumerateRequest { MaxResults = 1000 }).ConfigureAwait(false))!.Objects.Any(e => e.Id == employee.Id), "not listed");
            AssertFalse((await b.Organization.GetTreeAsync(new PagedQuery { MaxResults = 1000 }).ConfigureAwait(false))!.Objects.Any(t => t.Employee.Id == employee.Id), "not in the tree");
            AssertEqual("ManagerNotFound", (await ExpectAsync(400, () => b.Employees.UpdateAsync(own.Id, new EmployeeUpdateRequest { ParentEmployeeId = employee.Id })).ConfigureAwait(false)).Code, "a foreign manager reads as missing");
            await ExpectAsync(404, () => b.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { Employee = employee.Id })).ConfigureAwait(false);
            await ExpectAsync(404, () => b.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { Employee = employee.Id, TenantId = owner.TenantId })).ConfigureAwait(false);
            Employee untouched = (await a.Employees.GetAsync(employee.Id).ConfigureAwait(false))!;
            AssertEqual(EmployeeStatusEnum.Active, untouched.Status, "nothing changed");
            AssertEqual(employee.ChangeNumber, untouched.ChangeNumber);
        }

        private static async Task PersonAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-admin").ConfigureAwait(false);
            E2ETenantUser one = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-one", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser two = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-two", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient first = Client(fx, one);
            using ArmadaClient second = Client(fx, two);

            Employee wide = (await boss.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Everybody's" }).ConfigureAwait(false))!;
            Employee mine = (await first.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Mine", Scope = ScopeEnum.TenantWide }).ConfigureAwait(false))!;
            AssertEqual(ScopeEnum.UserSpecific, mine.Scope, "a person who is no admin owns what they create");
            AssertEqual(wide.Id, (await first.Employees.GetAsync(wide.Id).ConfigureAwait(false))?.Id, "a tenant-wide employee is readable");
            await ExpectAsync(403, () => first.Employees.UpdateAsync(wide.Id, new EmployeeUpdateRequest { Title = "Taken" })).ConfigureAwait(false);
            await ExpectAsync(403, () => first.Employees.RetireAsync(wide.Id)).ConfigureAwait(false);
            await ExpectAsync(403, () => first.Employees.RollbackAsync(wide.Id, 1)).ConfigureAwait(false);
            await ExpectAsync(404, () => second.Employees.GetAsync(mine.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => second.Employees.GetByNameAsync("Mine")).ConfigureAwait(false);
            await ExpectAsync(404, () => second.Employees.UpdateAsync(mine.Id, new EmployeeUpdateRequest { Title = "Taken" })).ConfigureAwait(false);
            await ExpectAsync(404, () => second.Organization.GetSubtreeAsync(mine.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => second.CaptainSelection.PreviewEmployeePrioritiesAsync(new EmployeePriorityPreviewRequest { Employee = "Mine" })).ConfigureAwait(false);
            AssertFalse((await second.Employees.EnumerateAsync(new EmployeeEnumerateRequest { MaxResults = 1000 }).ConfigureAwait(false))!.Objects.Any(e => e.Id == mine.Id), "not listed");
            AssertEqual("Me", (await first.Employees.UpdateAsync(mine.Id, new EmployeeUpdateRequest { Title = "Me" }).ConfigureAwait(false))?.Title, "the owner may");
            AssertEqual("Admin", (await boss.Employees.UpdateAsync(mine.Id, new EmployeeUpdateRequest { Title = "Admin" }).ConfigureAwait(false))?.Title, "and an admin of the tenant");
        }

        private static async Task ServerSetsAsync(E2EServerFixture fx)
        {
            using HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new
            {
                Name = "Spoof " + Guid.NewGuid().ToString("N"), Id = "emp_chosen", TenantId = "ten_other", IsBuiltIn = true, Status = "Retired", CurrentRevisionId = "erv_chosen", CreatedByEmployeeId = "emp_other"
            })).ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode);
            Employee created = await JsonHelper.DeserializeAsync<Employee>(response).ConfigureAwait(false);
            AssertFalse(created.Id == "emp_chosen", "id");
            AssertFalse(created.TenantId == "ten_other", "tenant");
            AssertFalse(created.IsBuiltIn, "IsBuiltIn");
            AssertEqual(EmployeeStatusEnum.Active, created.Status);
            AssertFalse(created.CurrentRevisionId == "erv_chosen", "revision");
            AssertNull(created.CreatedByEmployeeId);

            using HttpClient nobody = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            foreach (string path in new[] { "/api/v1/employees/" + created.Id, "/api/v1/organization/tree" })
            {
                using HttpResponseMessage refused = await nobody.GetAsync(path).ConfigureAwait(false);
                AssertEqual(401, (int)refused.StatusCode, path);
            }
        }

        private static async Task RemovedNamesAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-removed").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            foreach (string call in new[]
            {
                "POST pipelines|{\"Name\":\"old\",\"Stages\":[{\"Order\":1,\"PersonaName\":\"Judge\"}]}", "POST missions|{\"Title\":\"old\",\"Persona\":\"Judge\"}",
                "POST voyages|{\"Title\":\"old\",\"Missions\":[{\"Title\":\"m\",\"persona\":\"Judge\"}]}", "GET stage-outcomes?persona=Judge|"
            })
            {
                using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(call.Split(' ')[0]), "/api/v1/" + call.Substring(call.IndexOf(' ') + 1).Split('|')[0]);
                if (!call.EndsWith('|')) request.Content = new StringContent(call.Split('|')[1], Encoding.UTF8, "application/json");
                using HttpResponseMessage response = await http.SendAsync(request).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertEqual(400, (int)response.StatusCode, call + ": " + body);
                AssertContains("was removed in 2.0.0", body, call);
                AssertContains("UPGRADING.md", body, call);
            }

            // The word itself is fine where a person writes it.
            using HttpResponseMessage word = await http.PostAsync("/api/v1/pipelines", JsonHelper.ToJsonContent(new { Name = "words", Description = "the old \"persona\": gone", Stages = new[] { new { Order = 1, EmployeeName = "Judge" } } })).ConfigureAwait(false);
            AssertEqual(201, (int)word.StatusCode, await word.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpResponseMessage old = await http.GetAsync("/api/v1/pipelines/old").ConfigureAwait(false);
            AssertEqual(404, (int)old.StatusCode, "nothing stored");
        }

        private static async Task QueryStringAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-query").ConfigureAwait(false);
            using ArmadaClient client = Client(fx, owner);
            await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Builder", Duties = new List<DutyEnum> { DutyEnum.Build } }).ConfigureAwait(false);
            await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Second Judge", Duties = new List<DutyEnum> { DutyEnum.Judge } }).ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            using HttpResponseMessage response = await http.PostAsync("/api/v1/employees/enumerate?duty=judge&isBuiltIn=false", JsonHelper.ToJsonContent(new { Duty = "Build" })).ConfigureAwait(false);
            EnumerationResult<Employee> page = await JsonHelper.DeserializeAsync<EnumerationResult<Employee>>(response).ConfigureAwait(false);
            AssertEqual("Second Judge", page.Objects.Single(e => !e.IsBuiltIn).Name);
            foreach (string wrong in new[] { "employees/enumerate?duty=Sweep", "employees/enumerate?shared=maybe", "employees/enumerate?status=Asleep" })
            {
                using HttpResponseMessage refused = await http.PostAsync("/api/v1/" + wrong, JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                AssertEqual(400, (int)refused.StatusCode, wrong);
            }

            using HttpResponseMessage flag = await http.GetAsync("/api/v1/organization/tree?includeRetired=maybe").ConfigureAwait(false);
            AssertEqual(400, (int)flag.StatusCode, "includeRetired");
        }

        private static async Task UnknownNamesAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-unknown").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            using (HttpResponseMessage typo = await http.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "typo", EmployeeName = "Jugde" })).ConfigureAwait(false))
            {
                string body = await typo.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertEqual(400, (int)typo.StatusCode, body);
                AssertContains("Employee Jugde was not found", body);
            }

            AssertFalse((await http.GetStringAsync("/api/v1/missions").ConfigureAwait(false)).Contains("typo", StringComparison.Ordinal), "no mission stored");
            using ArmadaClient client = Client(fx, owner);
            ArmadaApiException refused = await ExpectAsync(400, () => client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Lost text", PromptTemplateName = "employee.missing" })).ConfigureAwait(false);
            AssertContains("employee.missing", refused.Message);
            Employee kept = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Kept", Duties = new List<DutyEnum> { DutyEnum.Judge } }).ConfigureAwait(false))!;
            await ExpectAsync(400, () => client.Employees.UpdateAsync(kept.Id, new EmployeeUpdateRequest { PromptTemplateName = "employee.missing" })).ConfigureAwait(false);
            AssertEqual("employee.judge", (await client.Employees.GetAsync(kept.Id).ConfigureAwait(false))!.PromptTemplateName, "unchanged");
        }

        private static async Task SocketCommandsAsync(E2EServerFixture fx)
        {
            using ArmadaSocket socket = await ConnectAsync(fx, fx.AdminToken).ConfigureAwait(false);
            string name = "Socket " + Guid.NewGuid().ToString("N").Substring(0, 8);
            Employee created = (await socket.CommandAsync<Employee>("create_employee", new ArmadaSocketCommand { Data = new { Name = name } }).ConfigureAwait(false))!;
            AssertEqual(name, (await socket.CommandAsync<Employee>("get_employee", new ArmadaSocketCommand(created.Id)).ConfigureAwait(false))?.Name);
            await socket.CommandAsync<Employee>("update_employee", new ArmadaSocketCommand(created.Id, new { Description = "two" })).ConfigureAwait(false);
            Employee back = (await socket.CommandAsync<Employee>("rollback_employee", new ArmadaSocketCommand(created.Id) { Path = new Dictionary<string, string> { ["number"] = "1" } }).ConfigureAwait(false))!;
            AssertNull(back.Description, "revision 1 restored");
            OrganizationTreeNode tree = (await socket.CommandAsync<OrganizationTreeNode>("get_organization_tree", new ArmadaSocketCommand(created.Id)).ConfigureAwait(false))!;
            AssertEqual(created.Id, tree.Employee.Id, "the tree of one employee");
            EnumerationResult<OrganizationTreeNode> all = (await socket.CommandAsync<EnumerationResult<OrganizationTreeNode>>("get_organization_tree").ConfigureAwait(false))!;
            AssertTrue(all.TotalRecords >= 1, "every tree");
            EnumerationResult<EmployeeRevision> revisions = (await socket.CommandAsync<EnumerationResult<EmployeeRevision>>("enumerate", new ArmadaSocketCommand(created.Id) { EntityType = "employee_revisions" }).ConfigureAwait(false))!;
            AssertEqual(3, (int)revisions.TotalRecords);
            AssertEqual(EmployeeStatusEnum.Retired, (await socket.CommandAsync<Employee>("retire_employee", new ArmadaSocketCommand(created.Id)).ConfigureAwait(false))?.Status);
        }

        private static async Task ChangedEventAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-ev").ConfigureAwait(false);
            E2ETenantUser one = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-ev-one", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser two = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-ev-two", false, admin.TenantId).ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "emp-ev-other").ConfigureAwait(false);
            using ArmadaClient boss = Client(fx, admin);
            using ArmadaClient first = Client(fx, one);
            using ArmadaSocket adminSocket = await ConnectAsync(fx, admin.BearerToken).ConfigureAwait(false);
            using ArmadaSocket oneSocket = await ConnectAsync(fx, one.BearerToken).ConfigureAwait(false);
            using ArmadaSocket twoSocket = await ConnectAsync(fx, two.BearerToken).ConfigureAwait(false);
            using ArmadaSocket otherSocket = await ConnectAsync(fx, stranger.BearerToken).ConfigureAwait(false);
            ConcurrentQueue<EmployeeChange> adminSaw = Record(adminSocket);
            ConcurrentQueue<EmployeeChange> oneSaw = Record(oneSocket);
            ConcurrentQueue<EmployeeChange> twoSaw = Record(twoSocket);
            ConcurrentQueue<EmployeeChange> otherSaw = Record(otherSocket);

            Employee secret = (await first.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Private" }).ConfigureAwait(false))!;
            Employee wide = (await boss.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Wide" }).ConfigureAwait(false))!;
            await boss.Employees.UpdateAsync(wide.Id, new EmployeeUpdateRequest { Description = "two" }).ConfigureAwait(false);
            await boss.Employees.RollbackAsync(wide.Id, 1).ConfigureAwait(false);
            await ExpectAsync(400, () => boss.Employees.RollbackAsync(wide.Id, 1)).ConfigureAwait(false);
            await boss.Employees.RetireAsync(wide.Id).ConfigureAwait(false);

            // Frames arrive in order, so once the last one is here the private one would be too.
            foreach (ConcurrentQueue<EmployeeChange> saw in new[] { adminSaw, oneSaw, twoSaw })
                AssertTrue(SpinWait.SpinUntil(() => saw.Any(c => c.Kind == EmployeeChangeKindEnum.Retired), 15000), "the last change arrives");
            AssertEqual("Created,Updated,RolledBack,Retired", String.Join(",", twoSaw.Select(c => c.Kind)), "one event for each stored change, and none for the private employee");
            AssertEqual(wide.Id, twoSaw.First().EmployeeId);
            AssertEqual("Wide", twoSaw.First().Name);
            AssertEqual(wide.CurrentRevisionId, twoSaw.First().RevisionId);
            AssertEqual(EmployeeStatusEnum.Retired, twoSaw.Last().Status);
            AssertEqual(1, oneSaw.Count(c => c.EmployeeId == secret.Id), "its owner is told");
            AssertEqual(1, adminSaw.Count(c => c.EmployeeId == secret.Id), "and an admin of the tenant");
            AssertEqual(0, otherSaw.Count, "another tenant is told nothing");
        }

        private static async Task McpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(rest, "emp-mcp").ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(false);
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.BearerToken);

            AssertContains("\"Planner\"", await CallAsync(mcp, "create_employee", new { name = "Planner", duties = new[] { "Plan" }, stageBudgetMinutes = 20 }).ConfigureAwait(false));
            using HttpResponseMessage read = await owner.CreateClient(rest.BaseAddress!.ToString().TrimEnd('/')).GetAsync("/api/v1/employees/by-name/Planner").ConfigureAwait(false);
            Employee planner = await JsonHelper.DeserializeAsync<Employee>(read).ConfigureAwait(false);
            AssertContains(planner.Id, await CallAsync(mcp, "get_employee", new { name = "Planner" }).ConfigureAwait(false));
            AssertContains("InvalidArgument", await CallAsync(mcp, "get_employee", new { }).ConfigureAwait(false));
            string updated = await CallAsync(mcp, "update_employee", new { employeeId = planner.Id, name = "Planner", description = "two", stageBudgetMinutes = (int?)null, reason = "shorter" }).ConfigureAwait(false);
            AssertContains("two", updated);
            AssertFalse(updated.Contains("20,", StringComparison.Ordinal), "null clears the budget: " + updated);
            AssertContains("shorter", await CallAsync(mcp, "enumerate", new { entityType = "employee_revisions", employeeId = planner.Id }).ConfigureAwait(false));
            AssertContains("employeeId is required", await CallAsync(mcp, "enumerate", new { entityType = "employee_revisions" }).ConfigureAwait(false));
            AssertContains("\"Planner\"", await CallAsync(mcp, "enumerate", new { entityType = "employees", duty = "Plan", status = "Active" }).ConfigureAwait(false));
            AssertFalse((await CallAsync(mcp, "enumerate", new { entityType = "employees", duty = "Record" }).ConfigureAwait(false)).Contains(planner.Id, StringComparison.Ordinal), "duty filter");
            AssertContains("StageBudgetMinutes", await CallAsync(mcp, "rollback_employee", new { employeeId = planner.Id, number = 1 }).ConfigureAwait(false));
            AssertContains("Cycle", await CallAsync(mcp, "update_employee", new { employeeId = planner.Id, parentEmployeeId = planner.Id }).ConfigureAwait(false));
            AssertContains("ManagerNotFound", await CallAsync(mcp, "create_employee", new { name = "Lost", parentEmployeeId = "emp_missing" }).ConfigureAwait(false));
            AssertContains(planner.Id, await CallAsync(mcp, "get_organization_tree", new { }).ConfigureAwait(false));
            AssertContains(planner.Id, await CallAsync(mcp, "get_organization_tree", new { employeeId = planner.Id }).ConfigureAwait(false));
            AssertContains(planner.Id, await CallAsync(mcp, "preview_employee_priorities", new { employee = "Planner" }).ConfigureAwait(false));
            AssertContains("Retired", await CallAsync(mcp, "retire_employee", new { employeeId = planner.Id }).ConfigureAwait(false));
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            // Tool results are JSON inside a JSON string.
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx, string token)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => token));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static ConcurrentQueue<EmployeeChange> Record(ArmadaSocket socket)
        {
            ConcurrentQueue<EmployeeChange> changes = new ConcurrentQueue<EmployeeChange>();
            socket.On<EmployeeChange>(ArmadaEventTypes.EmployeeChanged, (change, message) => { if (change != null) changes.Enqueue(change); });
            return changes;
        }

        private static async Task<ArmadaApiException> ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return ex;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
