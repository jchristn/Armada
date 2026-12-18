namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.8 to AG-3.11 over REST and MCP: statuses of the refusals, another tenant told nothing, and the MCP tools.
    /// </summary>
    public sealed class DirectorySurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Directory";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("refusals", "A bad override is 400, a second connection 409, another tenant 404, and a filter the directory lacks is refused", TestTags.Negative, RefusalsAsync),
                new TestCaseDescriptor(SuiteId, "mcp_tools", "The MCP tools search the directory, read and write a card, write skills and connect teams", ct => McpAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Directory, Agent Cards and team connections over REST and MCP", cases);
        }

        private static async Task RefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "dir-a").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "dir-b").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            Employee first = (await mine.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Dir one" }).ConfigureAwait(false))!;
            Employee second = (await mine.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Dir two" }).ConfigureAwait(false))!;
            AssertEqual("dir-one", first.Handle);

            await ExpectAsync(400, () => mine.AgentCards.UpdateAsync(first.Id, new AgentCardOverrides { IconUrl = "ftp://example.com/x.png" })).ConfigureAwait(false);
            await ExpectAsync(404, () => other.AgentCards.GetAsync(first.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Skills.GetForEmployeeAsync(first.Id)).ConfigureAwait(false);
            TeamConnection connection = (await mine.Organization.ConnectTeamsAsync(new TeamConnectionRequest { FirstEmployeeId = first.Id, SecondEmployeeId = second.Id }).ConfigureAwait(false))!;
            await ExpectAsync(409, () => mine.Organization.ConnectTeamsAsync(new TeamConnectionRequest { FirstEmployeeId = second.Id, SecondEmployeeId = first.Id })).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Organization.GetTeamConnectionAsync(connection.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.Organization.ConnectTeamsAsync(new TeamConnectionRequest { FirstEmployeeId = first.Id, SecondEmployeeId = second.Id })).ConfigureAwait(false);
            AssertEqual(0, (await other.Directory.SearchAsync().ConfigureAwait(false))!.Objects.Count(e => e.EmployeeId == first.Id), "another tenant's directory");

            using HttpClient http = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            using HttpResponseMessage unknown = await http.GetAsync("/api/v1/directory?colour=blue").ConfigureAwait(false);
            AssertEqual(400, (int)unknown.StatusCode, "an unknown filter");
            using HttpResponseMessage page = await http.GetAsync("/api/v1/directory?text=dir&maxResults=1").ConfigureAwait(false);
            EnumerationResult<DirectoryEntry> result = await JsonHelper.DeserializeAsync<EnumerationResult<DirectoryEntry>>(page).ConfigureAwait(false);
            AssertEqual(2L, result.TotalRecords);
            AssertEqual(1, result.Objects.Count);
        }

        private static async Task McpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(rest, "dir-mcp").ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(false);
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.BearerToken);

            string lead = Id(await CallAsync(mcp, "create_employee", new { name = "Mcp lead", duties = new[] { "Plan" } }).ConfigureAwait(false));
            string judge = Id(await CallAsync(mcp, "create_employee", new { name = "Mcp judge", parentEmployeeId = lead, duties = new[] { "Judge" }, description = "Reviews." }).ConfigureAwait(false));
            string builder = Id(await CallAsync(mcp, "create_employee", new { name = "Mcp builder", parentEmployeeId = lead, duties = new[] { "Build" } }).ConfigureAwait(false));

            AssertContains("\"Mcp judge\"", await CallAsync(mcp, "find_employees", new { duty = "Judge" }).ConfigureAwait(false));
            AssertContains("\"Kind\":\"ThroughManager\"", (await CallAsync(mcp, "find_employees", new { from = builder, duty = "Judge" }).ConfigureAwait(false)).Replace(" ", ""));
            AssertContains("duty-judge", await CallAsync(mcp, "get_agent_card", new { employeeId = judge }).ConfigureAwait(false));
            AssertContains("Written over MCP", await CallAsync(mcp, "update_agent_card", new { employeeId = judge, description = "Written over MCP" }).ConfigureAwait(false));
            string skill = Id(await CallAsync(mcp, "create_skill", new { name = "Mcp style", content = "Be brief.", reach = "Subtree", employeeId = lead }).ConfigureAwait(false));
            AssertStartsWith("skl_", skill);
            AssertContains("Be briefer.", await CallAsync(mcp, "update_skill", new { skillId = skill, content = "Be briefer." }).ConfigureAwait(false));
            AssertContains("Mcp style", await CallAsync(mcp, "find_employees", new { skill = "Mcp style", duty = "Build" }).ConfigureAwait(false));
            AssertContains(skill, await CallAsync(mcp, "delete_skill", new { skillId = skill }).ConfigureAwait(false));
            string connection = Id(await CallAsync(mcp, "connect_teams", new { firstEmployeeId = judge, secondEmployeeId = builder, reason = "pair" }).ConfigureAwait(false));
            AssertStartsWith("tcn_", connection);
            AssertContains(connection, await CallAsync(mcp, "enumerate", new { entityType = "team_connections", employeeId = judge }).ConfigureAwait(false));
            AssertContains("Conflict", await CallAsync(mcp, "connect_teams", new { firstEmployeeId = builder, secondEmployeeId = judge }).ConfigureAwait(false));
            AssertContains(connection, await CallAsync(mcp, "disconnect_teams", new { teamConnectionId = connection }).ConfigureAwait(false));
            AssertContains("NotFound", await CallAsync(mcp, "get_agent_card", new { employeeId = "emp_missing" }).ConfigureAwait(false));
        }

        private static string Id(string result)
        {
            int at = result.IndexOf("\"Id\":\"", StringComparison.Ordinal);
            if (at < 0) at = result.IndexOf("\"id\":\"", StringComparison.Ordinal);
            if (at < 0) throw new AssertionException("no Id in " + result);
            int start = at + 6;
            return result.Substring(start, result.IndexOf('"', start) - start);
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

        private static async Task ExpectAsync(int status, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                return;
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
