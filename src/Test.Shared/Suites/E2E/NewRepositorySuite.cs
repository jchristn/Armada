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
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// New repositories (AG-6.16) through a running Admiral, with bare repositories under its data directory as the host.
    /// </summary>
    public sealed class NewRepositorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.NewRepository";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rest", "A tenant admin previews and scaffolds a vessel over REST; a user who is no admin and a bad name are refused", TestTags.Positive, RestAsync),
                Case("approved_proposal", "An employee's request becomes a proposal, and approving it creates the repository and the vessel", TestTags.Positive, ApprovedAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "New repositories through a running Admiral", cases);
        }

        private static async Task RestAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "newrepo");
            E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "newrepouser", false, owner.TenantId);
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient other = user.CreateSessionClient(fx);
            string fleetId = await FleetAsync(person);
            string name = Unique();
            VesselScaffoldPreview preview = await JsonHelper.DeserializeAsync<VesselScaffoldPreview>(await person.PostAsync("/api/v1/vessels/scaffold/preview", Body(name, fleetId)));
            AssertEqual(VesselScaffoldOutcomeEnum.Registered, preview.Outcome, preview.Message);
            AssertEqual(HttpStatusCode.Forbidden, (await other.PostAsync("/api/v1/vessels/scaffold", Body(name, fleetId))).StatusCode);
            AssertEqual(HttpStatusCode.BadRequest, (await person.PostAsync("/api/v1/vessels/scaffold", Body("../x", fleetId))).StatusCode);
            HttpResponseMessage created = await person.PostAsync("/api/v1/vessels/scaffold", Body(name, fleetId));
            AssertEqual(HttpStatusCode.Created, created.StatusCode, await created.Content.ReadAsStringAsync());
            VesselScaffoldResult result = await JsonHelper.DeserializeAsync<VesselScaffoldResult>(created);
            AssertEqual(name, result.Vessel!.Name);
            AssertTrue(Directory.Exists(Remote(fx, name)), "the bare repository exists");
            AssertEqual(HttpStatusCode.OK, (await person.GetAsync("/api/v1/vessels/" + result.Vessel.Id)).StatusCode);
        }

        private static async Task ApprovedAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "newrepoask");
            using HttpClient person = owner.CreateSessionClient(fx);
            string fleetId = await FleetAsync(person);
            string name = Unique();
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })));
            using (McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id)))
            {
                await run.InitializeAsync();
                await run.CallToolAsync("scaffold_vessel", JsonHelper.Serialize(new { name = name, account = "acme", fleetId = fleetId }));
            }

            AssertFalse(Directory.Exists(Remote(fx, name)), "nothing is created before a person decides");
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") }, logging);
            await db.InitializeAsync();
            Proposal pending = (await db.Proposals.EnumerateByConversationAsync(owner.TenantId, thread.Id, ProposalStatusEnum.Pending)).Single();
            AssertEqual("scaffold_vessel", pending.ToolName);
            AssertContains("Create the private repository acme/" + name, pending.SummaryText);
            HttpResponseMessage answered = await person.PostAsync("/api/v1/inbox/" + pending.Id + "/answer", JsonHelper.ToJsonContent(new { Option = "approve" }));
            AssertEqual(HttpStatusCode.OK, answered.StatusCode, await answered.Content.ReadAsStringAsync());
            Proposal decided = (await db.Proposals.ReadAsync(owner.TenantId, pending.Id))!;
            AssertEqual(ProposalStatusEnum.Executed, decided.Status, decided.ErrorText);
            AssertTrue(Directory.Exists(Remote(fx, name)), "created on approval");
            AssertNotNull(await db.Vessels.ReadByNameAsync(owner.TenantId, name), "registered");
        }

        private static string Unique()
        {
            return "new-" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static HttpContent Body(string name, string fleetId)
        {
            return JsonHelper.ToJsonContent(new { Name = name, Account = "acme", Visibility = "Private", FleetId = fleetId });
        }

        private static string Remote(E2EServerFixture fx, string name)
        {
            return Path.Combine(fx.TempDir, "remotes", "acme", name + ".git");
        }

        private static async Task<string> FleetAsync(HttpClient person)
        {
            HttpResponseMessage response = await person.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = Unique() }));
            response.EnsureSuccessStatusCode();
            return (await JsonHelper.DeserializeAsync<Fleet>(response)).Id;
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                fx.Settings.Scaffolding.LocalRepositoryRoot = Path.Combine(fx.TempDir, "remotes");
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
