namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// O-26, second part: a command that a record stores and Armada runs later on a host is held when it is created or changed,
    /// the way a command a person runs now is (E2E.HostCommands). Running it later is not held. A Needs You proposal that runs
    /// or stores such a command asks the person for the password (ElevationRequired) and stays pending until it is answered.
    /// </summary>
    public sealed class StoredCommandsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.StoredCommands";
        private const string AdminHostCode = "AdmiralHostAdminOnly";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Stored commands and approvals (O-26)", new List<TestCaseDescriptor>
            {
                Case("rule", "The rule itself: a new command needs a person with an elevation, the same or a removed one does not, the Proxy and a held account are refused, and the Admiral host of several tenants is a server admin's", RuleAsync),
                Case("workflow_profile", "A workflow profile's commands and its environments' commands", ct => WalkAsync("/api/v1/workflow-profiles", null,
                    v => new { Name = "ci", BuildCommand = "echo build" }, v => new { Name = "ci", BuildCommand = "echo build", Description = "Builds it" },
                    v => new { Name = "ci", BuildCommand = "echo build", Environments = new[] { new { EnvironmentName = "prod", DeployCommand = "echo deploy" } } }, v => new { Name = "ci", BuildCommand = "echo build" })),
                Case("vessel", "A vessel's Definition of Done, Test, Lint and Audit commands", ct => WalkAsync("/api/v1/vessels", null,
                    v => new { Name = "stored-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = "https://example.invalid/stored.git", TestCommand = "echo test" },
                    v => new { Name = "renamed-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = "https://example.invalid/stored.git", DefaultBranch = "main" },
                    v => new { Name = "renamed-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = "https://example.invalid/stored.git", DefaultBranch = "main", DefinitionOfDoneBuildCommand = "echo dod" }, null)),
                Case("fleet_action", "A fleet action's command and applicability check", ct => WalkAsync("/api/v1/fleet-actions", null,
                    v => new { Name = "Echo", Kind = "Command", CommandText = "echo fleet" }, v => new { Description = "Says hello" },
                    v => new { ApplicabilityCommand = "test -f README.md" }, null)),
                Case("tool_server", "A stdio tool server's command", ct => WalkAsync("/api/v1/tool-servers", null,
                    v => new { Name = "search", Transport = "Stdio", Command = "search-mcp", EffectClass = "ReadOnly" }, v => new { Description = "Finds things" },
                    v => new { Command = "other-mcp" }, null)),
                Case("registry", "A registry package's commands", ct => WalkAsync("/api/v1/registries", "vessel",
                    v => Registry(v, "feed", "echo publish"), v => Registry(v, "renamed-feed", "echo publish"), v => Registry(v, "renamed-feed", "echo publish again"), v => Registry(v, "renamed-feed", null))),
                Case("merge_entry", "A merge entry's own test command, and an entry without one", MergeEntryAsync),
                Case("battery_pack", "A battery pack's commands, and the files of a pack that runs commands, over REST and MCP", BatteryPackAsync),
                Case("secret_lease", "The program that mints a leased secret and the one that revokes it: a held account, and the Admiral host of several tenants", SecretLeaseAsync),
                Case("proposal_kinds", "An employee's proposal to store a battery pack's commands or write a file of a pack is a stored command, which a standing approval of StoreCommand covers", ProposalKindsAsync),
                Case("running_is_not_held", "A token still runs the check of a stored command", RunningAsync),
                Case("mcp_and_socket", "The MCP tools and the WebSocket commands that store a command hold it the same way", McpAndSocketAsync),
                Case("admiral_host", "On the Admiral host of several tenants a tenant admin stores no command that can run there; one for a vessel on a Harbor, or a server admin's, is stored", AdmiralHostAsync),
                Case("approval_asks_for_the_password", "Answering a proposal that runs or stores a command without an elevation answers ElevationRequired and leaves it pending; with one it runs", ApprovalAsync),
                Case("cli_answer_asks_for_the_password", "armada inbox answer asks the person at the terminal for the password and sends the answer again", CliAnswerAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task RuleAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            StoredCommands build = StoredCommands.Of(new WorkflowProfile { BuildCommand = "make" });
            StoredCommands other = StoredCommands.Of(new WorkflowProfile { BuildCommand = "make all" });
            StoredCommands none = StoredCommands.Of(new WorkflowProfile());

            AssertEqual(1, build.NewSince(null).Count, "a new record with a command");
            AssertEqual(0, build.NewSince(build).Count, "the same command");
            AssertEqual(1, other.NewSince(build).Count, "another command");
            AssertEqual(0, none.NewSince(build).Count, "a command taken away");
            AssertEqual(0, StoredCommands.Of(new FleetAction { Kind = FleetActionKindEnum.Mission, CommandText = "look" }).Commands.Count, "the text of a Mission action is no command");
            AssertEqual(1, StoredCommands.Of(new ToolServer { Command = "x", Hosts = new List<string> { "hbr_a" } }).NewSince(StoredCommands.Of(new ToolServer { Command = "x" })).Count, "a tool server that starts somewhere else");

            AssertEqual(ActRefusal.PersonOnly, await CodeAsync(db, TestPeople.Token(), null, build, false).ConfigureAwait(false), "a token stores a command");
            AssertEqual(ActRefusal.ElevationRequired, await CodeAsync(db, TestPeople.SignedIn(), null, build, false).ConfigureAwait(false), "a session without an elevation");
            AssertNull(await CodeAsync(db, TestPeople.Elevated(), null, build, true).ConfigureAwait(false), "an elevated session on an Admiral of one tenant");
            AssertNull(await CodeAsync(db, TestPeople.Token(), build, build, true).ConfigureAwait(false), "a token keeps the command");
            AssertNull(await CodeAsync(db, TestPeople.Token(), build, none, true).ConfigureAwait(false), "a token takes it away");

            AuthContext relayed = TestPeople.Elevated();
            relayed.IsRelayed = true;
            AssertEqual(ActRefusal.PersonOnly, await CodeAsync(db, relayed, null, build, false).ConfigureAwait(false), "through the Proxy");

            await db.Driver.Tenants.CreateAsync(new TenantMetadata { Name = "second" }, ct).ConfigureAwait(false);
            AssertEqual(AdminHostCode, await CodeAsync(db, TestPeople.Elevated(), null, build, true).ConfigureAwait(false), "a tenant admin, where it can run on the Admiral host of several tenants");
            AssertNull(await CodeAsync(db, TestPeople.Elevated(), null, build, false).ConfigureAwait(false), "where it runs on a Harbor");
            AuthContext admin = TestPeople.Elevated();
            admin.IsAdmin = true;
            AssertNull(await CodeAsync(db, admin, null, build, true).ConfigureAwait(false), "a server admin");
            AssertFalse(HostCommandRule.MayRunOnAdmiralHost(true, null), "a hosted Admiral runs none on its host");
            AssertFalse(HostCommandRule.MayRunOnAdmiralHost(false, new Vessel { PreferredHarborId = "hbr_a" }), "a vessel on a Harbor");
            AssertTrue(HostCommandRule.MayRunOnAdmiralHost(false, null), "a record of no single vessel");

            await db.Driver.AccountNotices.CreateAsync(new AccountNotice { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Email = "a@b", HeldUntilUtc = DateTime.UtcNow.AddHours(3) }, ct).ConfigureAwait(false);
            AssertEqual(ActRefusal.AccountHeld, await CodeAsync(db, TestPeople.Elevated(), null, build, false).ConfigureAwait(false), "an account that somebody outside the tenant just changed");
        }

        // A token is refused, a session is asked for the password, and the elevated session is let through. A token still changes
        // what sets no new command, and takes a command away.
        private static async Task WalkAsync(string path, string? needs, Func<string, object> create, Func<string, object> describe, Func<string, object> change, Func<string, object>? clear)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = needs == null ? String.Empty : await CreateVesselAsync(server).ConfigureAwait(false);
            string session = server.Admin.Session;

            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(vesselId), server.AdminToken).ConfigureAwait(false), "a token stores a command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(vesselId), session).ConfigureAwait(false), "a session without an elevation").ConfigureAwait(false);
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(vesselId), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "an elevated session");
            string one = path + "/" + (await JsonHelper.DeserializeAsync<ToolServer>(made).ConfigureAwait(false)).Id;

            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, describe(vesselId), server.AdminToken).ConfigureAwait(false), "a token changes what sets no new command");
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, one, change(vesselId), server.AdminToken).ConfigureAwait(false), "a token sets a new command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, one, change(vesselId), session).ConfigureAwait(false), "a session sets it").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, change(vesselId), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "an elevated session sets it");
            if (clear != null)
                CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, clear(vesselId), server.AdminToken).ConfigureAwait(false), "a token takes the command away");
        }

        private static async Task MergeEntryAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            object withCommand = new { VesselId = vesselId, BranchName = "feature/x", TestCommand = "echo merge-test" };
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/merge-queue", withCommand, server.AdminToken).ConfigureAwait(false), "a token sends a test command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/merge-queue", withCommand, server.Admin.Session).ConfigureAwait(false), "a session without an elevation").ConfigureAwait(false);
            HttpResponseMessage elevated = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/merge-queue", withCommand, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            AssertFalse(IsHeld(await elevated.Content.ReadAsStringAsync().ConfigureAwait(false)), "an elevated session sends it: " + (int)elevated.StatusCode);
            HttpResponseMessage plain = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/merge-queue", new { VesselId = vesselId, BranchName = "feature/y" }, server.AdminToken).ConfigureAwait(false);
            AssertFalse(IsHeld(await plain.Content.ReadAsStringAsync().ConfigureAwait(false)), "an entry without a test command is not held: " + (int)plain.StatusCode);
        }

        private static async Task BatteryPackAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            server.Settings.Evaluation.BatteryDirectory = TestTemp.NewDirectory("stored-battery");
            string session = server.Admin.Session;
            object create = new { PackId = "held", ManifestJson = Manifest("Held", "dotnet") };

            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/battery/packs", create, server.AdminToken).ConfigureAwait(false), "a token stores a pack's command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/battery/packs", create, session).ConfigureAwait(false), "a session without an elevation").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/battery/packs", create, session, server.Admin.Elevation).ConfigureAwait(false), "an elevated session");

            const string root = "/api/v1/battery/packs/held";
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/manifest", new { ManifestJson = Manifest("Renamed", "dotnet") }, server.AdminToken).ConfigureAwait(false), "a token changes what sets no new command");
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/manifest", new { ManifestJson = Manifest("Renamed", "make") }, server.AdminToken).ConfigureAwait(false), "a token sets a new command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/manifest", new { ManifestJson = "{ \"tasks\": \"not a list\" }" }, server.AdminToken).ConfigureAwait(false), "a manifest that cannot be read counts as a command").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/files?path=fixture/run.sh", new { Content = "echo run" }, server.AdminToken).ConfigureAwait(false), "a token writes a file of a pack that runs commands").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/files?path=fixture/run.sh", new { Content = "echo run" }, session, server.Admin.Elevation).ConfigureAwait(false), "an elevated session writes it");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, root + "/files?path=fixture/run.sh", null, server.AdminToken).ConfigureAwait(false), "a token deletes a file");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/manifest", new { ManifestJson = "{ \"id\": \"held\" }" }, server.AdminToken).ConfigureAwait(false), "a token takes the commands away");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, root + "/files?path=fixture/notes.txt", new { Content = "notes" }, server.AdminToken).ConfigureAwait(false), "a token writes a file of a pack that runs no command");

            using HttpClient mcp = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:" + server.Settings.McpPort), Timeout = TimeSpan.FromSeconds(60) };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", server.AdminToken);
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "create_battery_pack", new { packId = "mcp-held", manifestJson = Manifest("Mcp", "dotnet") }).ConfigureAwait(false), "create_battery_pack");
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "update_battery_pack_manifest", new { packId = "held", manifestJson = Manifest("Mcp", "make") }).ConfigureAwait(false), "update_battery_pack_manifest");
            string plain = await McpTestCalls.CallToolAsync(mcp, "create_battery_pack", new { packId = "mcp-plain", manifestJson = "{}" }).ConfigureAwait(false);
            AssertFalse(IsHeld(plain), "a pack without a command over MCP: " + plain);
        }

        private static async Task SecretLeaseAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            DatabaseDriver db = server.Server!.Database;
            HttpResponseMessage harbor = await server.Client.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "Rig", MaxConcurrentJobs = 1 }), ct).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, harbor, "Harbor");
            string harborId = (await JsonHelper.DeserializeAsync<Harbor>(harbor).ConfigureAwait(false)).Id;
            E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(server.Client, "lease", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, tenantAdmin.UserId).ConfigureAwait(false);

            AssertEqual(2, StoredCommands.Of(Leased(null, "/bin/echo", "/bin/true")).Commands.Count, "the program that mints and the one that revokes");
            AssertEqual(1, StoredCommands.Of(Leased(null, "/bin/echo", "/bin/false")).NewSince(StoredCommands.Of(Leased(null, "/bin/echo", "/bin/true"))).Count, "another revoke command");
            AssertEqual(0, StoredCommands.Of(new Secret { Provider = SecretProviderEnum.EnvironmentVariable, ReferenceKey = "/bin/echo" }).Commands.Count, "a variable runs nothing");

            CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", LeaseBody("one-tenant", harborId, "/bin/true"), person.Session, person.Elevation).ConfigureAwait(false), "one tenant: its admin stores a lease on a Harbor");
            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = "second-" + Guid.NewGuid().ToString("N").Substring(0, 8) }), ct).ConfigureAwait(false), "a second tenant");
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", LeaseBody("admiral-host", null, "/bin/true"), person.Session, person.Elevation).ConfigureAwait(false), "a tenant admin, a lease the Admiral host mints").ConfigureAwait(false);
            CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", LeaseBody("on-harbor", harborId, "/bin/true"), person.Session, person.Elevation).ConfigureAwait(false), "a lease a Harbor mints");
            HttpResponseMessage adminLease = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", LeaseBody("admin-host", null, "/bin/true"), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, adminLease, "a server admin stores one on the Admiral host");
            string adminLeaseId = (await JsonHelper.DeserializeAsync<Secret>(adminLease).ConfigureAwait(false)).Id;

            await db.AccountNotices.CreateAsync(new AccountNotice { TenantId = Constants.DefaultTenantId, UserId = tenantAdmin.UserId, Email = "held@example.invalid", HeldUntilUtc = DateTime.UtcNow.AddHours(3) }, ct).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", LeaseBody("held", harborId, "/bin/true"), person.Session, person.Elevation).ConfigureAwait(false), "an account somebody outside the tenant just changed").ConfigureAwait(false);
            string onHarbor = "/api/v1/secrets/on-harbor";
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, onHarbor, new { Lease = new { RevokeCommand = "/bin/false" } }, person.Session, person.Elevation).ConfigureAwait(false), "a held account changes the revoke command").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, onHarbor, new { Description = "Minted on the rig" }, person.Session, person.Elevation).ConfigureAwait(false), "a change that sets no new command");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/secrets/" + adminLeaseId, new { Lease = new { RevokeCommand = "/bin/false" } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a server admin changes it");
        }

        private static async Task ProposalKindsAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            AssertEqual(HostCommandActKindEnum.StoreCommand, await KindAsync(db, "create_battery_pack", new { packId = "p", manifestJson = Manifest("P", "dotnet") }).ConfigureAwait(false), "create_battery_pack with a command");
            AssertEqual(HostCommandActKindEnum.StoreCommand, await KindAsync(db, "update_battery_pack_manifest", new { packId = "p", manifestJson = "{ \"stageChecks\": { \"buildCommand\": \"make\" } }" }).ConfigureAwait(false), "a stage check");
            AssertEqual(HostCommandActKindEnum.StoreCommand, await KindAsync(db, "update_battery_pack_manifest", new { packId = "p", manifestJson = "{ \"tasks\": 5 }" }).ConfigureAwait(false), "a manifest that cannot be read");
            AssertNull(await KindAsync(db, "create_battery_pack", new { packId = "p", manifestJson = "{}" }).ConfigureAwait(false), "a pack without a command");
            AssertEqual(HostCommandActKindEnum.StoreCommand, await KindAsync(db, "write_battery_pack_file", new { packId = "p", path = "fixture/run.sh", content = "echo" }).ConfigureAwait(false), "a file of a pack, which its commands may run");
            AssertNull(await KindAsync(db, "delete_battery_pack_file", new { packId = "p", path = "fixture/run.sh" }).ConfigureAwait(false), "deleting a file runs nothing new");
        }

        private static async Task<HostCommandActKindEnum?> KindAsync(TestDatabase db, string tool, object arguments)
        {
            Proposal proposal = new Proposal { TenantId = Constants.DefaultTenantId, ToolName = tool, ArgumentsText = JsonHelper.Serialize(arguments) };
            return await HostCommandRule.KindOfAsync(db.Driver, proposal).ConfigureAwait(false);
        }

        private static string Manifest(string name, string executable)
        {
            return "{ \"id\": \"held\", \"name\": \"" + name + "\", \"tasks\": [ { \"id\": \"t1\", \"grader\": { \"type\": \"command\", \"commands\": [ { \"executable\": \"" + executable + "\", \"arguments\": [ \"test\" ] } ] } } ] }";
        }

        private static Secret Leased(string? harborId, string program, string revoke)
        {
            return new Secret { Provider = SecretProviderEnum.LeaseCommand, HarborId = harborId, ReferenceKey = program, Lease = new SecretLeaseOptions { RevokeCommand = revoke } };
        }

        private static object LeaseBody(string name, string? harborId, string revoke)
        {
            return new { Name = name, Kind = "Token", Provider = "LeaseCommand", HarborId = harborId, ReferenceKey = "/bin/echo", Lease = new { RevokeCommand = revoke } };
        }

        private static async Task RunningAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/workflow-profiles", JsonHelper.ToJsonContent(new { Name = "ci", Scope = "Vessel", VesselId = vesselId, IsDefault = true, BuildCommand = "echo stored" })).ConfigureAwait(false), "a person stores the command");
            HttpResponseMessage run = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/check-runs", new { VesselId = vesselId, Type = "Build" }, server.AdminToken).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, run, "a token runs the stored command");
            AssertFalse(IsHeld(await run.Content.ReadAsStringAsync().ConfigureAwait(false)), "and is not held");
        }

        private static async Task McpAndSocketAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            using HttpClient mcp = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:" + server.Settings.McpPort), Timeout = TimeSpan.FromSeconds(60) };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", server.AdminToken);

            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "create_workflow_profile", new { name = "mcp", buildCommand = "echo mcp" }).ConfigureAwait(false), "create_workflow_profile");
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "update_vessel", new { vesselId = vesselId, testCommand = "echo mcp" }).ConfigureAwait(false), "update_vessel");
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "add_vessel", new { name = "mcp-vessel", repoUrl = "https://example.invalid/mcp.git", fleetId = "", auditCommand = "echo mcp" }).ConfigureAwait(false), "add_vessel");
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "create_fleet_action", new { name = "mcp", kind = "Command", commandText = "echo mcp" }).ConfigureAwait(false), "create_fleet_action");
            AssertContains(ActRefusal.PersonOnly, await McpTestCalls.CallToolAsync(mcp, "enqueue_merge", new { vesselId = vesselId, branchName = "feature/z", testCommand = "echo mcp" }).ConfigureAwait(false), "enqueue_merge");
            string plain = await McpTestCalls.CallToolAsync(mcp, "create_workflow_profile", new { name = "mcp-plain", description = "No command" }).ConfigureAwait(false);
            AssertFalse(IsHeld(plain), "a profile without a command over MCP: " + plain);

            WorkflowProfile profile = await JsonHelper.DeserializeAsync<WorkflowProfile>(await server.Client.PostAsync("/api/v1/workflow-profiles", JsonHelper.ToJsonContent(new { Name = "socket", BuildCommand = "echo one" })).ConfigureAwait(false)).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false);
            Dictionary<string, object> update = new Dictionary<string, object> { ["id"] = profile.Id, ["data"] = new { Name = "socket", BuildCommand = "echo two" } };
            CommandReplyFrame refused = await CommandReplyFrame.CallAsync(socket, "update_workflow_profile", update).ConfigureAwait(false);
            AssertEqual("command.error", refused.Type, refused.Error ?? "");
            AssertEqual(ActRefusal.ElevationRequired, (string?)refused.Data?["code"], "update_workflow_profile without the elevation: " + refused.Error);
            update["elevation"] = server.Admin.Elevation;
            CommandReplyFrame accepted = await CommandReplyFrame.CallAsync(socket, "update_workflow_profile", update).ConfigureAwait(false);
            AssertEqual("command.result", accepted.Type, accepted.Error ?? "");
        }

        private static async Task AdmiralHostAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            HttpResponseMessage harbor = await server.Client.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "Rig", MaxConcurrentJobs = 1 })).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, harbor, "Harbor");
            string harborId = (await JsonHelper.DeserializeAsync<Harbor>(harbor).ConfigureAwait(false)).Id;
            HttpResponseMessage onHarbor = await server.Client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "On Harbor", RepoUrl = "https://example.invalid/harbor.git", PreferredHarborId = harborId })).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, onHarbor, "a vessel on the Harbor");
            string harborVesselId = (await JsonHelper.DeserializeAsync<Vessel>(onHarbor).ConfigureAwait(false)).Id;
            E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(server.Client, "store", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, tenantAdmin.UserId).ConfigureAwait(false);

            CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workflow-profiles", Profile("one", vesselId), person.Session, person.Elevation).ConfigureAwait(false), "one tenant: its admin stores a command");
            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = "second-" + Guid.NewGuid().ToString("N").Substring(0, 8) }), ct).ConfigureAwait(false), "a second tenant");
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workflow-profiles", Profile("two", vesselId), person.Session, person.Elevation).ConfigureAwait(false), "a profile of a vessel on the Admiral host").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workflow-profiles", new { Name = "tenant-wide", BuildCommand = "echo all" }, person.Session, person.Elevation).ConfigureAwait(false), "a profile of the whole tenant").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/fleet-actions", new { Name = "Echo", Kind = "Command", CommandText = "echo all" }, person.Session, person.Elevation).ConfigureAwait(false), "a fleet action").ConfigureAwait(false);
            CredentialApi.AssertStatus(201, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/workflow-profiles", Profile("harbor", harborVesselId), person.Session, person.Elevation).ConfigureAwait(false), "a profile of a vessel on a Harbor");
            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/workflow-profiles", JsonHelper.ToJsonContent(Profile("admin", vesselId)), ct).ConfigureAwait(false), "a server admin stores it");
        }

        private static async Task ApprovalAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await server.Client.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false)).ConfigureAwait(false);
            string actions = "/api/v1/conversations/" + thread.Id + "/actions";
            object run = new { ToolName = "run_fleet_action", Arguments = new { vesselIds = new[] { vesselId }, name = "Echo", kind = "Command", commandText = "echo approved" } };
            object store = new { ToolName = "create_workflow_profile", Arguments = new { name = "proposed", buildCommand = "echo proposed" } };

            // Straight from a form: the password first, and nothing recorded until then.
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, actions, run, server.Admin.Session).ConfigureAwait(false), "a form that runs a command").ConfigureAwait(false);

            string runId = await ProposeAsync(client, server, actions, run).ConfigureAwait(false);
            HttpResponseMessage asked = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + runId + "/answer", new { Option = "approve" }, server.Admin.Session).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, asked, "answering in Needs You without an elevation").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await server.Server!.Database.Proposals.ReadAsync(Constants.DefaultTenantId, runId, ct).ConfigureAwait(false))!.Status, "the proposal waits for the answer");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + runId + "/answer", new { Option = "approve" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "the answer with an elevation");
            AssertEqual(ProposalStatusEnum.Executed, (await server.Server!.Database.Proposals.ReadAsync(Constants.DefaultTenantId, runId, ct).ConfigureAwait(false))!.Status, "and the fleet action ran");

            string storeId = await ProposeAsync(client, server, actions, store).ConfigureAwait(false);
            string approve = "/api/v1/conversations/" + thread.Id + "/proposals/" + storeId + "/approve";
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, approve, new { }, server.Admin.Session).ConfigureAwait(false), "approving a stored command without an elevation").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, approve, new { }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "approving it with one");
            AssertEqual(ProposalStatusEnum.Executed, (await server.Server!.Database.Proposals.ReadAsync(Constants.DefaultTenantId, storeId, ct).ConfigureAwait(false))!.Status, "the profile was stored");

            string plainId = await ProposeAsync(client, server, actions, new { ToolName = "create_workflow_profile", Arguments = new { name = "plain" } }).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + plainId + "/answer", new { Option = "approve" }, server.Admin.Session).ConfigureAwait(false), "a proposal that stores no command needs no elevation");
        }

        private static async Task CliAnswerAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string vesselId = await CreateVesselAsync(server).ConfigureAwait(false);
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await server.Client.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false)).ConfigureAwait(false);
            string proposalId = await ProposeAsync(client, server, "/api/v1/conversations/" + thread.Id + "/actions",
                new { ToolName = "run_fleet_action", Arguments = new { vesselIds = new[] { vesselId }, name = "Echo", kind = "Command", commandText = "echo cli" } }).ConfigureAwait(false);

            FakeElevationPrompt person = PromptedInboxAnswerCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            TextWriter previousOut = Console.Out;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            Console.SetOut(output);
            int asked = person.Asked;
            try
            {
                CommandApp<PromptedInboxAnswerCommand> app = new CommandApp<PromptedInboxAnswerCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { proposalId, "approve", "--current", "--yes", "--server", server.BaseUrl, "--token", server.Admin.Session }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                Console.SetOut(previousOut);
                AnsiConsole.Console = previous;
            }

            AssertEqual(asked + 1, person.Asked, "asked once: " + output.ToString());
            AssertEqual(ProposalStatusEnum.Executed, (await server.Server!.Database.Proposals.ReadAsync(Constants.DefaultTenantId, proposalId, ct).ConfigureAwait(false))!.Status, "the answer was sent again and the fleet action ran");
        }

        private static async Task<string> ProposeAsync(HttpClient client, InProcessArmadaServer server, string actions, object action)
        {
            Dictionary<string, object?> body = JsonHelper.Deserialize<Dictionary<string, object?>>(JsonHelper.Serialize(action));
            body["Propose"] = true;
            HttpResponseMessage proposed = await CredentialApi.SendAsync(client, HttpMethod.Post, actions, body, server.Admin.Session).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, proposed, "proposed from a card");
            return (await JsonHelper.DeserializeAsync<Proposal>(proposed).ConfigureAwait(false)).Id;
        }

        private static async Task<string?> CodeAsync(TestDatabase db, AuthContext caller, StoredCommands? before, StoredCommands after, bool onAdmiralHost)
        {
            try
            {
                await HostCommandRule.RequireStoreAsync(db.Driver, caller, before, after, onAdmiralHost).ConfigureAwait(false);
                return null;
            }
            catch (PersonOnlyException ex)
            {
                return ex.Code;
            }
        }

        private static object Profile(string name, string vesselId)
        {
            return new { Name = name, Scope = "Vessel", VesselId = vesselId, BuildCommand = "echo " + name };
        }

        private static object Registry(string vesselId, string name, string? publish)
        {
            return new { Name = name, Kind = "Npm", Url = "https://registry.npmjs.org/", Packages = new[] { new { VesselId = vesselId, Package = "stored-pkg", ArtifactPattern = "*.tgz", PublishCommand = publish } } };
        }

        private static bool IsHeld(string body)
        {
            return body.Contains("\"" + ActRefusal.PersonOnly + "\"", StringComparison.Ordinal) || body.Contains("\"" + ActRefusal.ElevationRequired + "\"", StringComparison.Ordinal)
                || body.Contains(ActRefusal.PersonOnly + ":", StringComparison.Ordinal);
        }

        private static async Task<string> CreateVesselAsync(InProcessArmadaServer server)
        {
            string workDir = Path.Combine(server.Settings.DataDirectory, "stored-vessel");
            Directory.CreateDirectory(workDir);
            HttpResponseMessage response = await server.Client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new
            {
                Name = "Stored Vessel",
                RepoUrl = "file:///tmp/stored-vessel.git",
                WorkingDirectory = workDir,
                DefaultBranch = "main"
            })).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, response, "vessel");
            return (await JsonHelper.DeserializeAsync<Vessel>(response).ConfigureAwait(false)).Id;
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(60) };
        }

        private static async Task<InProcessArmadaServer> StartAsync()
        {
            string data = TestTemp.NewDirectory("stored-commands");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            // The seeded admin has the known password, which the CLI case types at its prompt.
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database, null).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd });
        }

        #endregion
    }
}
