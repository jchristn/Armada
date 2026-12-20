namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Tool servers over REST and MCP (AG-6.10): a tenant admin registers, probes and grants; another tenant and a user
    /// cannot; and an employee's own call becomes a proposal that shows how the server is reached, where, and its class.
    /// </summary>
    public sealed class ToolServersSurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ToolServers";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Tool servers over REST and MCP", new List<TestCaseDescriptor>
            {
                Case("who_may", "Another tenant finds nothing, a user changes nothing, and a bad request says what is wrong", TestTags.Negative, WhoAsync),
                Case("command_line", "armada toolserver registers, lists, probes, grants and removes, and says what a wrong call lacks", TestTags.Positive, CommandLineAsync),
                Case("an_employee_proposes", "An employee's registration or grant is a proposal with the command, the host and the effect class", TestTags.Negative, ProposalAsync)
            });
        }

        private static async Task WhoAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "tools-b").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "tools-c").ConfigureAwait(false);
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "tools-d", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            using ArmadaClient other = Client(fx, stranger);
            using ArmadaClient low = Client(fx, user);
            // A stdio server's command on the Admiral host of several tenants is stored by a signed-in server admin with an
            // elevation (O-26); the admin's token is refused.
            using ArmadaClient person = await PersonAsync(fx, admin).ConfigureAwait(false);
            await ExpectAsync(403, () => mine.ToolServers.RegisterAsync(Request("token"))).ConfigureAwait(false);
            ToolServer server = (await person.ToolServers.RegisterAsync(Request("docs")).ConfigureAwait(false))!;
            Employee employee = (await mine.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tool owner" }).ConfigureAwait(false))!;
            Employee theirs = (await other.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Stranger" }).ConfigureAwait(false))!;

            await ExpectAsync(404, () => other.ToolServers.GetAsync(server.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.ToolServers.RemoveAsync(server.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.ToolServers.GrantAsync(theirs.Id, server.Id)).ConfigureAwait(false);
            await ExpectAsync(404, () => other.ToolServers.ListGrantsAsync(employee.Id)).ConfigureAwait(false);
            AssertEqual(0, (await other.ToolServers.ListAsync().ConfigureAwait(false))!.Objects.Count);
            await ExpectAsync(403, () => low.ToolServers.RegisterAsync(Request("mine"))).ConfigureAwait(false);
            await ExpectAsync(403, () => low.ToolServers.ProbeAsync(server.Id)).ConfigureAwait(false);
            await ExpectAsync(403, () => low.ToolServers.GrantAsync(employee.Id, server.Id)).ConfigureAwait(false);
            await ExpectAsync(409, () => person.ToolServers.RegisterAsync(Request("docs"))).ConfigureAwait(false);
            await ExpectAsync(400, () => mine.ToolServers.RegisterAsync(new ToolServerRequest { Name = "no-class", Transport = ToolServerTransportEnum.Stdio, Command = "x" })).ConfigureAwait(false);
        }

        private static async Task CommandLineAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "tools-f").ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, admin);
            await mine.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Cli user" }).ConfigureAwait(false);
            AssertContains("No tool servers found", await CliAsync(fx, admin, 0, "list").ConfigureAwait(false));
            string script = StdioToolServerScript.Write(null);
            AssertContains("--effect", await CliAsync(fx, admin, null, "add", "docs", "--command", "/bin/sh").ConfigureAwait(false));
            AssertContains("NAME=SECRET", await CliAsync(fx, admin, null, "add", "docs", "--command", "/bin/sh", "--effect", "ReadOnly", "--env", "KEY").ConfigureAwait(false));
            // A token stores no command (O-26): the CLI says so, and a signed-in server admin with an elevation registers it.
            AssertContains("signed-in person", await CliAsync(fx, admin, null, "add", "docs", "--command", "/bin/sh", "--arg", script, "--arg=--root", "--effect", "ReadOnly").ConfigureAwait(false));
            using ArmadaClient person = await PersonAsync(fx, admin).ConfigureAwait(false);
            await person.ToolServers.RegisterAsync(new ToolServerRequest
            {
                Name = "docs", Transport = ToolServerTransportEnum.Stdio, Command = "/bin/sh", Arguments = new List<string> { script, "--root" },
                Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly
            }).ConfigureAwait(false);
            AssertEqual(script + " --root", String.Join(" ", (await mine.ToolServers.GetAsync("docs").ConfigureAwait(false))!.Arguments));
            if (!OperatingSystem.IsWindows()) AssertContains("search, write", (await CliAsync(fx, admin, 0, "probe", "docs").ConfigureAwait(false)).Replace("\n", " "));
            AssertContains("Granted", await CliAsync(fx, admin, 0, "grant", "docs", "Cli user").ConfigureAwait(false));
            AssertContains("Revoked", await CliAsync(fx, admin, 0, "revoke", "docs", "Cli user", "--yes").ConfigureAwait(false));
            AssertContains("Changed", await CliAsync(fx, admin, 0, "update", "docs", "--tool", "search").ConfigureAwait(false));
            AssertEqual(2, (await mine.ToolServers.GetAsync("docs").ConfigureAwait(false))!.Arguments.Count, "an option left out keeps its value");
            AssertContains("docs", await CliAsync(fx, admin, 0, "list", "--json").ConfigureAwait(false));
            AssertContains("Removed", await CliAsync(fx, admin, 0, "remove", "docs", "--yes").ConfigureAwait(false));
        }

        private static async Task<string> CliAsync(E2EServerFixture fx, E2ETenantUser user, int? exitCode, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunHandledAsync(new[] { "toolserver" }.Concat(args).Concat(new[] { "--server", fx.BaseUrl, "--token", user.BearerToken }).ToArray()).ConfigureAwait(false);
            if (exitCode.HasValue) AssertEqual(exitCode.Value, run.ExitCode, String.Join(" ", args) + ": " + run.Output);
            else AssertNotEqual(0, run.ExitCode, String.Join(" ", args));
            return run.Output + run.StandardOutput + run.StandardError;
        }

        private static async Task ProposalAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "tools-e").ConfigureAwait(false);
            // The server runs on the Admiral host of several tenants, so its approver is a server admin (O-26).
            await owner.MakeServerAdminAsync(fx).ConfigureAwait(false);
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
            string token = await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id).ConfigureAwait(false);
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await run.InitializeAsync().ConfigureAwait(false);
            await run.CallToolAsync("register_tool_server", JsonHelper.Serialize(new { name = "crm", transport = "Stdio", command = "crm-server", arguments = new[] { "--live" }, hosts = new[] { "admiral" }, effectClass = "Outward" })).ConfigureAwait(false);
            using ArmadaClient mine = Client(fx, owner);
            AssertFalse((await mine.ToolServers.ListAsync().ConfigureAwait(false))!.Objects.Any(s => s.TenantId == owner.TenantId), "nothing is registered by the call");
            Proposal proposal = (await db.Proposals.EnumerateByConversationAsync(owner.TenantId, thread.Id, ProposalStatusEnum.Pending).ConfigureAwait(false)).Single();
            foreach (string part in new[] { "crm", "crm-server --live", "admiral", "Outward" }) AssertContains(part, proposal.SummaryText ?? "");

            using HttpResponseMessage approved = await person.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + proposal.Id + "/approve", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertTrue(approved.IsSuccessStatusCode, await approved.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual("crm-server", (await mine.ToolServers.GetAsync("crm").ConfigureAwait(false))!.Command, "a person's approval registers it");
        }

        private static ToolServerRequest Request(string name)
        {
            return new ToolServerRequest
            {
                Name = name, Transport = ToolServerTransportEnum.Stdio, Command = "/bin/sh", Arguments = new List<string> { StdioToolServerScript.Write(null) },
                Hosts = new List<string> { ToolServer.AdmiralHost }, EffectClass = ToolServerEffectClassEnum.ReadOnly
            };
        }

        private static async Task<ArmadaClient> PersonAsync(E2EServerFixture fx, E2ETenantUser user)
        {
            await user.MakeServerAdminAsync(fx).ConfigureAwait(false);
            TestAdmin signedIn = await TestAdmin.SignInAsync(fx.Server, user.TenantId, user.UserId).ConfigureAwait(false);
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { Token = signedIn.Session, Elevation = signedIn.Elevation });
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
