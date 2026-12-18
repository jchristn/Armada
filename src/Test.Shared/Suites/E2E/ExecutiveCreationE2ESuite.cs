namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Client;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Creating an executive over REST, the WebSocket, MCP and the command line (AG-2.16, AG-2.33, AG-2.34, AG-2.37).
    /// </summary>
    public sealed class ExecutiveCreationE2ESuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ExecutiveCreation";
        private const string Executives = "/api/v1/executives";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rest", "A person previews and creates; authority asks for the password, a token is refused, and the plan's limit says its code", TestTags.Positive, RestAsync),
                Case("socket", "The WebSocket commands do the same as the routes", TestTags.Positive, SocketAsync),
                Case("mcp_previews", "preview_authority judges an executive that does not exist, and no tool creates one", TestTags.Positive, McpAsync),
                Case("cli", "The command line shows the preview, creates after the password, and creates nothing in a dry run", TestTags.Positive, CliAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Creating an executive on every surface", cases);
        }

        private static async Task RestAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "exc-rest").ConfigureAwait(false);
            using HttpClient person = admin.CreateSessionClient(fx);
            using HttpClient client = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            string session = (await TestAdmin.SignInAsync(fx.Server, admin.TenantId, admin.UserId).ConfigureAwait(false)).Session;
            object strong = new { Name = "Vera", Template = "VpOfProduct", StartingPoint = "Dispatch", Reach = new[] { new { Kind = "Vessel", Value = "*" } } };

            using HttpResponseMessage templates = await CredentialApi.SendAsync(client, HttpMethod.Get, Executives + "/templates", null, session).ConfigureAwait(false);
            AssertEqual("VpOfProduct", (await JsonHelper.DeserializeAsync<ExecutiveTemplateList>(templates).ConfigureAwait(false)).Templates.Single().Id);
            using HttpResponseMessage previewed = await CredentialApi.SendAsync(client, HttpMethod.Post, Executives + "/preview", strong, session).ConfigureAwait(false);
            ExecutivePreview preview = await JsonHelper.DeserializeAsync<ExecutivePreview>(previewed).ConfigureAwait(false);
            AssertEqual(3, preview.Authority.Count, "the starting point written out");
            AssertNotNull(preview.Containment, "the containment statement");
            AssertTrue(preview.Captains.SupportedRuntimes.Contains(AgentRuntimeEnum.ClaudeCode) && !preview.Captains.SupportedRuntimes.Contains(AgentRuntimeEnum.Antigravity), "which runtimes can wait for approval");

            using HttpResponseMessage noPassword = await CredentialApi.SendAsync(client, HttpMethod.Post, Executives, strong, session).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, noPassword, "authority without the password").ConfigureAwait(false);
            using HttpResponseMessage token = await CredentialApi.SendAsync(client, HttpMethod.Post, Executives, new { Name = "Tess" }, admin.BearerToken).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, token, "a token").ConfigureAwait(false);

            using HttpResponseMessage created = await person.PostAsync(Executives, JsonHelper.ToJsonContent(strong)).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, "create");
            Employee made = await JsonHelper.DeserializeAsync<Employee>(created).ConfigureAwait(false);
            AssertTrue(made.HasOffice && made.OwnerUserId == admin.UserId, "an executive of the person");
            using HttpResponseMessage unreachable = await person.PostAsync(Executives, JsonHelper.ToJsonContent(new { Name = "Nowhere", StartingPoint = "Dispatch" })).ConfigureAwait(false);
            CredentialApi.AssertStatus(400, unreachable, "no reach");
            using HttpResponseMessage twice = await person.PostAsync(Executives, JsonHelper.ToJsonContent(new { Name = "Vera" })).ConfigureAwait(false);
            CredentialApi.AssertStatus(409, twice, "the same name");

            await fx.Server.Components.Database.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = admin.TenantId, MaxExecutives = 1 }).ConfigureAwait(false);
            using HttpResponseMessage full = await person.PostAsync(Executives, JsonHelper.ToJsonContent(new { Name = "One too many" })).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync("TenantLimitExceeded", 409, full, "over the plan").ConfigureAwait(false);

            // The owner of an employee decides who approves its acts, so a token cannot change it through the employee routes either.
            using HttpResponseMessage owner = await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/employees/" + made.Id, new { OwnerUserId = admin.UserId }, admin.BearerToken).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, owner, "owner by token").ConfigureAwait(false);
            using HttpResponseMessage manager = await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/employees/" + made.Id, new { ParentEmployeeId = made.Id }, admin.BearerToken).ConfigureAwait(false);
            AssertTrue((int)manager.StatusCode >= 400, "manager by token");
        }

        private static async Task SocketAsync(E2EServerFixture fx)
        {
            string name = "Socket " + Guid.NewGuid().ToString("N").Substring(0, 8);
            using WebSocketTestClient socket = await ConnectAsync(fx).ConfigureAwait(false);
            CommandReplyFrame preview = await CommandReplyFrame.CallAsync(socket, "preview_executive", new Dictionary<string, object> { { "data", new { StartingPoint = "AskFirst" } } }).ConfigureAwait(false);
            AssertEqual("command.result", preview.Type, preview.Error);
            CommandReplyFrame templates = await CommandReplyFrame.CallAsync(socket, "list_executive_templates").ConfigureAwait(false);
            AssertEqual("command.result", templates.Type, templates.Error);
            CommandReplyFrame created = await CommandReplyFrame.CallAsync(socket, "create_executive", new Dictionary<string, object> { { "data", new { Name = name } } }).ConfigureAwait(false);
            AssertEqual("command.result", created.Type, created.Error);
            AssertEqual(name, (string?)created.Data?["Name"] ?? (string?)created.Data?["name"]);
        }

        private static async Task McpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "exc-mcp").ConfigureAwait(false);
            using McpToolClient mcp = admin.CreateMcpClient(fx);
            await mcp.InitializeAsync().ConfigureAwait(false);
            ExecutivePreview preview = JsonHelper.Deserialize<ExecutivePreview>(await mcp.CallToolAsync("preview_authority", "{\"startingPoint\":\"RunATeam\",\"reach\":[{\"kind\":\"Vessel\",\"value\":\"*\"}]}").ConfigureAwait(false));
            AssertEqual(6, preview.Lines.Count(l => l.WithoutAsking), "what it would do without asking");
            AssertContains("InvalidArgument", await mcp.CallToolAsync("preview_authority", "{\"tool\":\"dispatch\"}").ConfigureAwait(false), "a call needs a caller");
            AssertFalse(fx.Server.RegisteredMcpTools.Any(t => t.Contains("executive", StringComparison.Ordinal)), "a person creates executives");
        }

        private static async Task CliAsync(E2EServerFixture fx)
        {
            string name = "Terminal " + Guid.NewGuid().ToString("N").Substring(0, 8);
            string session = fx.Admin.Session;
            HelmCliRun dry = await HelmCliHarness.RunHandledAsync("executive", "create", name, "--start", "dispatch", "--anywhere", "--dry-run", "--server", fx.BaseUrl, "--token", session).ConfigureAwait(false);
            AssertEqual(0, dry.ExitCode, dry.Output + dry.StandardError);
            AssertContains("Without asking", dry.Output);
            AssertContains("Containment", dry.Output);
            HelmCliRun nowhere = await HelmCliHarness.RunHandledAsync("executive", "create", name, "--start", "dispatch", "--server", fx.BaseUrl, "--token", session).ConfigureAwait(false);
            AssertEqual(1, nowhere.ExitCode, "it says where");
            HelmCliRun script = await HelmCliHarness.RunHandledAsync("executive", "create", name, "--start", "dispatch", "--anywhere", "--server", fx.BaseUrl, "--token", session, "--json").ConfigureAwait(false);
            AssertTrue(script.ExitCode != 0, "a script has no person at the terminal");
            AssertFalse(await ExistsAsync(fx, name).ConfigureAwait(false), "nothing so far");

            FakeElevationPrompt person = PromptedExecutiveCreateCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            TextWriter previousOut = Console.Out;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            Console.SetOut(output);
            try
            {
                CommandApp<PromptedExecutiveCreateCommand> app = new CommandApp<PromptedExecutiveCreateCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { name, "--start", "ship", "--ship-by", "merge", "--anywhere", "--headcount", "2", "--server", fx.BaseUrl, "--token", session, "--json" }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                Console.SetOut(previousOut);
                AnsiConsole.Console = previous;
            }

            AssertEqual(1, person.Asked, "asked for the password once");
            AssertTrue(await ExistsAsync(fx, name).ConfigureAwait(false), "created");
        }

        private static async Task<bool> ExistsAsync(E2EServerFixture fx, string name)
        {
            return await fx.Server.Components.Database.Employees.ReadByNameAsync(Armada.Core.Constants.DefaultTenantId, name).ConfigureAwait(false) != null;
        }

        private static async Task<WebSocketTestClient> ConnectAsync(E2EServerFixture fx)
        {
            return await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session).ConfigureAwait(false);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
