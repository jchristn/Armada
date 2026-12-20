namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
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
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-11.1: a person's standing approval of the proposals for commands on hosts (O-26). Off by default; turning it on is a
    /// person's act with a fresh elevation; while on it approves an employee's proposal at once in that person's name and the
    /// proposal says so; it answers nothing under a freeze, for a held account, for a proposal raised through the Proxy, or on
    /// the Admiral host of several tenants unless its person is a server admin; revoking it needs no elevation. Also the
    /// approval-time check: a tenant admin's approval of a command on the Admiral host of several tenants is refused with
    /// AdmiralHostAdminOnly and the proposal waits for a server admin.
    /// </summary>
    public sealed class StandingApprovalsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.StandingApprovals";
        private const string Route = "/api/v1/standing-approvals";
        private const string AdminHostCode = "AdmiralHostAdminOnly";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Standing approvals of commands on hosts (AG-11.1)", new List<TestCaseDescriptor>
            {
                Case("off_by_default", "Without a standing approval an employee's proposal to store a command waits in Needs You", OffByDefaultAsync),
                Case("turning_on_is_a_persons_act", "Only a tenant admin, signed in with a fresh elevation and an account nobody outside changed, turns one on; no token, no MCP tool, and the socket asks for the elevation", TurningOnAsync),
                Case("approves_at_once", "A standing approval approves a covered proposal at once in its person's name and records it; other kinds of act and plain proposals still wait", ApprovesAtOnceAsync),
                Case("scope", "An employee's own, its team's and the tenant's standing approval reach it; another employee's, or a team below it, do not", ScopeAsync),
                Case("not_while_frozen_held_or_relayed", "A freeze, a held account of its person, and a proposal raised through the Proxy keep the proposal waiting", HeldBackAsync),
                Case("revoke", "Revoking needs no elevation, a token of a tenant admin may, and afterwards the proposal waits again", RevokeAsync),
                Case("admiral_host_needs_server_admin", "On the Admiral host of several tenants a tenant admin's standing approval answers nothing there; a server admin's does", AdmiralHostAsync),
                Case("battery_pack", "An employee's call that stores a battery pack's commands waits in Needs You, asks the approver for the password, and a server admin's standing approval of StoreCommand answers it", BatteryPackAsync),
                Case("approval_time_check", "On the Admiral host of several tenants a tenant admin's approval is refused with AdmiralHostAdminOnly and the proposal stays pending; on a Harbor, or a server admin's, it runs", ApprovalTimeCheckAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task OffByDefaultAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);
            string text = await run.CallAsync("create_workflow_profile", new { name = "off", buildCommand = "echo off" }).ConfigureAwait(false);
            Proposal proposal = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, proposal.Status, "it waits: " + text);
            AssertNull(proposal.StandingApprovalId);
            AssertEqual(0, (await server.Server!.Components.Database.StandingApprovals.EnumerateAsync(Constants.DefaultTenantId, ct).ConfigureAwait(false)).Count, "none exist");
        }

        private static async Task TurningOnAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            object tenantWide = new { Scope = "Tenant", Acts = new[] { "StoreCommand" }, Reason = "Our executive sets up builds" };

            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, tenantWide, server.AdminToken).ConfigureAwait(false), "a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, tenantWide, server.Admin.Session).ConfigureAwait(false), "a session without an elevation").ConfigureAwait(false);

            E2ETenantUser member = await E2ETenantUser.CreateAsync(server.Client, "member", false, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin memberPerson = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, member.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, tenantWide, memberPerson.Session, memberPerson.Elevation).ConfigureAwait(false), "a person who is no tenant admin");

            E2ETenantUser held = await E2ETenantUser.CreateAsync(server.Client, "held", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin heldPerson = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, held.UserId).ConfigureAwait(false);
            await server.Server!.Components.Database.AccountNotices.CreateAsync(new AccountNotice { TenantId = Constants.DefaultTenantId, UserId = held.UserId, Email = "held@example.invalid", HeldUntilUtc = DateTime.UtcNow.AddHours(3) }, ct).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.AccountHeld, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, tenantWide, heldPerson.Session, heldPerson.Elevation).ConfigureAwait(false), "an account changed from outside").ConfigureAwait(false);

            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, new { Scope = "Employee", Acts = new[] { "StoreCommand" } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "an employee scope without the employee");
            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(client, HttpMethod.Post, Route, new { Scope = "Tenant", Acts = new string[0] }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "no kind of act");

            HttpResponseMessage created = await CredentialApi.SendAsync(client, HttpMethod.Post, Route, tenantWide, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, "an elevated tenant admin");
            StandingApproval approval = await JsonHelper.DeserializeAsync<StandingApproval>(created).ConfigureAwait(false);
            AssertStartsWith("sap_", approval.Id);
            AssertTrue(approval.Active);
            AssertEqual(Constants.DefaultUserId, approval.GrantedByUserId, "it names who turned it on");
            AssertEqual(1, (await server.Server!.Components.Database.Events.EnumerateByTypeAsync(StandingApprovalService.GrantedEvent, 10, ct).ConfigureAwait(false)).Count, "an event says it was turned on");

            EnumerationResult<StandingApproval> listed = await JsonHelper.DeserializeAsync<EnumerationResult<StandingApproval>>(await server.Client.PostAsync(Route + "/enumerate", JsonHelper.ToJsonContent(new { }), ct).ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual(approval.Id, listed.Objects.Single().Id, "a token lists it");

            // MCP reads it and has no tool that turns one on.
            using HttpClient mcp = new HttpClient { BaseAddress = new Uri("http://127.0.0.1:" + server.Settings.McpPort), Timeout = TimeSpan.FromSeconds(60) };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", server.AdminToken);
            AssertContains(approval.Id, await McpTestCalls.CallToolAsync(mcp, "list_standing_approvals", new { }).ConfigureAwait(false), "list_standing_approvals");
            AssertEqual(1, McpToolAuthorizationRegistry.GetDeclaredTools().Count(t => t.Contains("standing_approval", StringComparison.Ordinal)), "the read tool only");

            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, server.Admin.Session).ConfigureAwait(false);
            Dictionary<string, object> body = new Dictionary<string, object> { ["data"] = tenantWide };
            CommandReplyFrame refused = await CommandReplyFrame.CallAsync(socket, "create_standing_approval", body).ConfigureAwait(false);
            AssertEqual(ActRefusal.ElevationRequired, (string?)refused.Data?["code"], "the socket without the elevation: " + refused.Error);
            body["elevation"] = server.Admin.Elevation;
            CommandReplyFrame accepted = await CommandReplyFrame.CallAsync(socket, "create_standing_approval", body).ConfigureAwait(false);
            AssertEqual("command.result", accepted.Type, accepted.Error ?? "");
        }

        private static async Task ApprovesAtOnceAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            DatabaseDriver db = server.Server!.Components.Database;
            StandingApproval approval = await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);

            string text = await run.CallAsync("create_workflow_profile", new { name = "auto", buildCommand = "echo auto" }).ConfigureAwait(false);
            AssertContains(approval.Id, text, "the run is told");
            Proposal proposal = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, proposal.Status, "it ran: " + proposal.ErrorText);
            AssertEqual(approval.Id, proposal.StandingApprovalId, "the proposal names the standing approval");
            AssertEqual(Constants.DefaultUserId, proposal.DecidedByUserId, "and the person who turned it on");
            AssertNotNull(proposal.DecidedUtc, "and when");
            List<ArmadaEvent> used = await db.Events.EnumerateByTypeAsync(StandingApprovalService.UsedEvent, 10, ct).ConfigureAwait(false);
            AssertEqual(proposal.Id, used.Single().EntityId, "an event records the use");
            StandingApproval after = (await db.StandingApprovals.ReadAsync(Constants.DefaultTenantId, approval.Id, ct).ConfigureAwait(false))!;
            AssertEqual(1, after.UseCount, "it counts the use");
            AssertNotNull(after.LastUsedUtc);

            string vesselId = await CreateVesselAsync(server, null).ConfigureAwait(false);
            await run.CallAsync("run_fleet_action", new { vesselIds = new[] { vesselId }, name = "Echo", kind = "Command", commandText = "echo not covered" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await run.LastProposalAsync("run_fleet_action").ConfigureAwait(false)).Status, "a kind of act it does not cover waits");
            await run.CallAsync("update_vessel_context", new { vesselId = vesselId, modelContext = "plain" }).ConfigureAwait(false);
            Proposal plain = await run.LastProposalAsync("update_vessel_context").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, plain.Status, "a proposal that runs no command waits");
            AssertNull(plain.StandingApprovalId);
        }

        private static async Task ScopeAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            DatabaseDriver db = server.Server!.Components.Database;
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);
            string executiveId = run.Thread.EmployeeId!;
            Employee below = await db.Employees.CreateAsync(new Employee("Builder", "employee.worker") { TenantId = Constants.DefaultTenantId, ParentEmployeeId = executiveId }, ct).ConfigureAwait(false);

            await TurnOnAsync(server, server.Admin, new { Scope = "Employee", EmployeeId = below.Id, Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            await TurnOnAsync(server, server.Admin, new { Scope = "Team", EmployeeId = below.Id, Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            await run.CallAsync("create_workflow_profile", new { name = "below", buildCommand = "echo below" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false)).Status, "another employee's and a team below it do not reach it");

            StandingApproval team = await TurnOnAsync(server, server.Admin, new { Scope = "Team", EmployeeId = executiveId, Acts = new[] { "StoreCommand", "FleetActionCommand" } }).ConfigureAwait(false);
            await run.CallAsync("create_workflow_profile", new { name = "team", buildCommand = "echo team" }).ConfigureAwait(false);
            Proposal approved = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, approved.Status, "its own team reaches it: " + approved.ErrorText);
            AssertEqual(team.Id, approved.StandingApprovalId);

            StandingApprovalService standing = new StandingApprovalService(db);
            List<StandingApproval> reaching = await standing.FindReachingAsync(Constants.DefaultTenantId, below.Id, HostCommandActKindEnum.StoreCommand, ct).ConfigureAwait(false);
            AssertEqual(3, reaching.Count, "the employee below is reached by its own, its team's and its manager's team's");
            AssertEqual(StandingApprovalScopeEnum.Employee, reaching[0].Scope, "its own first");
            AssertEqual(0, (await standing.FindReachingAsync(Constants.DefaultTenantId, below.Id, HostCommandActKindEnum.CheckCommand, ct).ConfigureAwait(false)).Count, "a kind none covers");
        }

        private static async Task HeldBackAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            DatabaseDriver db = server.Server!.Components.Database;
            await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);

            Freeze freeze = await db.Freezes.CreateAsync(new Freeze { TenantId = Constants.DefaultTenantId, Scope = FreezeScopeEnum.Employee, ScopeId = run.Thread.EmployeeId, Reason = "hold", PlacedByUserId = Constants.DefaultUserId }, ct).ConfigureAwait(false);
            Proposal frozen = await ProposeDirectAsync(server, run, "frozen", false).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, frozen.Status, "a freeze on the employee");
            await db.Freezes.ReleaseAsync(freeze.Id, Constants.DefaultUserId, "test", "done", DateTime.UtcNow, ct).ConfigureAwait(false);

            Freeze tenant = await db.Freezes.CreateAsync(new Freeze { TenantId = Constants.DefaultTenantId, Scope = FreezeScopeEnum.Tenant, Reason = "hold", PlacedByUserId = Constants.DefaultUserId }, ct).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await ProposeDirectAsync(server, run, "tenant-frozen", false).ConfigureAwait(false)).Status, "a freeze on the tenant");
            await db.Freezes.ReleaseAsync(tenant.Id, Constants.DefaultUserId, "test", "done", DateTime.UtcNow, ct).ConfigureAwait(false);

            AssertEqual(ProposalStatusEnum.Pending, (await ProposeDirectAsync(server, run, "relayed", true).ConfigureAwait(false)).Status, "raised through the Proxy");

            AccountNotice notice = await db.AccountNotices.CreateAsync(new AccountNotice { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Email = "admin@example.invalid", HeldUntilUtc = DateTime.UtcNow.AddHours(3) }, ct).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await ProposeDirectAsync(server, run, "held", false).ConfigureAwait(false)).Status, "the account of its person is held");
            await db.AccountNotices.DeleteAsync(notice.Id, ct).ConfigureAwait(false);

            AssertEqual(ProposalStatusEnum.Executed, (await ProposeDirectAsync(server, run, "free", false).ConfigureAwait(false)).Status, "and once nothing holds it back it answers");
        }

        private static async Task RevokeAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            StandingApproval first = await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            StandingApproval second = await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);

            HttpResponseMessage revoked = await CredentialApi.SendAsync(client, HttpMethod.Delete, Route + "/" + first.Id, null, server.Admin.Session).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, revoked, "a session without an elevation revokes");
            AssertFalse((await JsonHelper.DeserializeAsync<StandingApproval>(revoked).ConfigureAwait(false)).Active, "it is off");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, Route + "/" + second.Id, null, server.AdminToken).ConfigureAwait(false), "a token of a tenant admin revokes");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, Route + "/" + second.Id, null, server.AdminToken).ConfigureAwait(false), "revoking again leaves it as it is");
            CredentialApi.AssertStatus(404, await CredentialApi.SendAsync(client, HttpMethod.Delete, Route + "/sap_none", null, server.AdminToken).ConfigureAwait(false), "an unknown one");

            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);
            await run.CallAsync("create_workflow_profile", new { name = "after", buildCommand = "echo after" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false)).Status, "after revoking it waits again");
            AssertEqual(1, (await server.Server!.Components.Database.Events.EnumerateByTypeAsync(StandingApprovalService.RevokedEvent, 10, ct).ConfigureAwait(false)).Count(e => e.EntityId == first.Id), "an event says it was revoked");
        }

        private static async Task AdmiralHostAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(server.Client, "standing", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, tenantAdmin.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = "second-" + Guid.NewGuid().ToString("N").Substring(0, 8) }), ct).ConfigureAwait(false), "a second tenant");

            await TurnOnAsync(server, person, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);
            await run.CallAsync("create_workflow_profile", new { name = "shared-host", buildCommand = "echo shared" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, (await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false)).Status, "a tenant admin's standing approval answers nothing on the Admiral host of several tenants");

            StandingApproval admins = await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            AssertTrue(admins.GrantedByServerAdmin, "it says a server admin turned it on");
            await run.CallAsync("create_workflow_profile", new { name = "admin-host", buildCommand = "echo admin" }).ConfigureAwait(false);
            Proposal approved = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, approved.Status, "a server admin's does: " + approved.ErrorText);
            AssertEqual(admins.Id, approved.StandingApprovalId);
        }

        private static async Task ApprovalTimeCheckAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            DatabaseDriver db = server.Server!.Components.Database;
            HttpResponseMessage harbor = await server.Client.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "Rig", MaxConcurrentJobs = 1 }), ct).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, harbor, "Harbor");
            string harborVesselId = await CreateVesselAsync(server, (await JsonHelper.DeserializeAsync<Harbor>(harbor).ConfigureAwait(false)).Id).ConfigureAwait(false);
            E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(server.Client, "approver", true, Constants.DefaultTenantId).ConfigureAwait(false);
            TestAdmin person = await TestAdmin.SignInAsync(server.Server!, Constants.DefaultTenantId, tenantAdmin.UserId).ConfigureAwait(false);
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);

            await run.CallAsync("create_workflow_profile", new { name = "tenant-wide", buildCommand = "echo all" }).ConfigureAwait(false);
            Proposal shared = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            await run.CallAsync("create_workflow_profile", new { name = "on-harbor", scope = "Vessel", vesselId = harborVesselId, buildCommand = "echo harbor" }).ConfigureAwait(false);
            Proposal onHarbor = await run.LastProposalAsync("create_workflow_profile").ConfigureAwait(false);
            AssertFalse(shared.Id == onHarbor.Id, "two proposals");

            CredentialApi.AssertStatus(201, await server.Client.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new { Name = "second-" + Guid.NewGuid().ToString("N").Substring(0, 8) }), ct).ConfigureAwait(false), "a second tenant");

            HttpResponseMessage refused = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + shared.Id + "/answer", new { Option = "approve" }, person.Session, person.Elevation).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, refused, "a tenant admin approves a command on the Admiral host of several tenants").ConfigureAwait(false);
            AssertContains("server administrator", await refused.Content.ReadAsStringAsync(ct).ConfigureAwait(false), "it says why");
            AssertEqual(ProposalStatusEnum.Pending, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, shared.Id, ct).ConfigureAwait(false))!.Status, "it stays pending for a server admin");

            string approve = "/api/v1/conversations/" + run.Thread.Id + "/proposals/" + shared.Id + "/approve";
            await CredentialApi.AssertRefusedAsync(AdminHostCode, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, approve, new { }, person.Session, person.Elevation).ConfigureAwait(false), "the approve route as well").ConfigureAwait(false);

            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + onHarbor.Id + "/answer", new { Option = "approve" }, person.Session, person.Elevation).ConfigureAwait(false), "a command on a Harbor");
            AssertEqual(ProposalStatusEnum.Executed, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, onHarbor.Id, ct).ConfigureAwait(false))!.Status, "ran");

            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + shared.Id + "/answer", new { Option = "approve" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "a server admin approves it");
            AssertEqual(ProposalStatusEnum.Executed, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, shared.Id, ct).ConfigureAwait(false))!.Status, "and it runs");
        }

        private static async Task BatteryPackAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            DatabaseDriver db = server.Server!.Components.Database;
            server.Settings.Evaluation.BatteryDirectory = TestTemp.NewDirectory("standing-battery");
            StandingApprovalRun run = await RunAsync(server).ConfigureAwait(false);

            await run.CallAsync("create_battery_pack", new { packId = "waits", manifestJson = PackManifest("waits") }).ConfigureAwait(false);
            Proposal waits = await run.LastProposalAsync("create_battery_pack").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, waits.Status, "without a standing approval it waits");
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + waits.Id + "/answer", new { Option = "approve" }, server.Admin.Session).ConfigureAwait(false), "answering it without an elevation").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/inbox/" + waits.Id + "/answer", new { Option = "approve" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "answering it with one");
            AssertEqual(ProposalStatusEnum.Executed, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, waits.Id, ct).ConfigureAwait(false))!.Status, "the pack was stored");

            StandingApproval approval = await TurnOnAsync(server, server.Admin, new { Scope = "Tenant", Acts = new[] { "StoreCommand" } }).ConfigureAwait(false);
            string text = await run.CallAsync("create_battery_pack", new { packId = "auto", manifestJson = PackManifest("auto") }).ConfigureAwait(false);
            Proposal approved = await run.LastProposalAsync("create_battery_pack").ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, approved.Status, "a server admin's standing approval answers it: " + text + " " + approved.ErrorText);
            AssertEqual(approval.Id, approved.StandingApprovalId);
            AssertTrue(File.Exists(Path.Combine(server.Settings.Evaluation.BatteryDirectory!, "auto", "battery-pack.json")), "and the pack is on disk");
        }

        private static string PackManifest(string id)
        {
            return "{ \"id\": \"" + id + "\", \"tasks\": [ { \"id\": \"t1\", \"grader\": { \"type\": \"command\", \"commands\": [ { \"executable\": \"dotnet\", \"arguments\": [ \"test\" ] } ] } } ] }";
        }

        // A proposal filed as an employee's call files it, then answered at once if a standing approval reaches it.
        private static async Task<Proposal> ProposeDirectAsync(InProcessArmadaServer server, StandingApprovalRun run, string name, bool relayed)
        {
            DatabaseDriver db = server.Server!.Components.Database;
            Proposal proposal = await db.Proposals.CreateAsync(new Proposal
            {
                TenantId = Constants.DefaultTenantId,
                UserId = Constants.DefaultUserId,
                EmployeeId = run.Thread.EmployeeId,
                ToolName = "create_workflow_profile",
                ArgumentsText = JsonHelper.Serialize(new { name = name, buildCommand = "echo " + name }),
                SummaryText = "Create " + name,
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending
            }).ConfigureAwait(false);
            AuthContext raisedBy = AuthContext.Authenticated(Constants.DefaultTenantId, Constants.DefaultUserId, false, false, "Run");
            raisedBy.EmployeeId = run.Thread.EmployeeId;
            raisedBy.IsRelayed = relayed;
            Proposal? answered = await server.Server!.Components.AskActions.Decisions.AutoApproveAsync(raisedBy, proposal).ConfigureAwait(false);
            return answered ?? (await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false))!;
        }

        private static async Task<StandingApproval> TurnOnAsync(InProcessArmadaServer server, TestAdmin person, object body)
        {
            using HttpClient client = Anonymous(server);
            HttpResponseMessage created = await CredentialApi.SendAsync(client, HttpMethod.Post, Route, body, person.Session, person.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, "turned on");
            return await JsonHelper.DeserializeAsync<StandingApproval>(created).ConfigureAwait(false);
        }

        private static async Task<StandingApprovalRun> RunAsync(InProcessArmadaServer server)
        {
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await server.Client.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
            string token = await RunTokenFixture.ForThreadAsync(server.Server!.Components.Database, Constants.DefaultTenantId, Constants.DefaultUserId, thread.Id).ConfigureAwait(false);
            return new StandingApprovalRun(server, thread, token);
        }

        private static async Task<string> CreateVesselAsync(InProcessArmadaServer server, string? harborId)
        {
            string workDir = Path.Combine(server.Settings.DataDirectory, "standing-vessel-" + Guid.NewGuid().ToString("N").Substring(0, 6));
            Directory.CreateDirectory(workDir);
            HttpResponseMessage response = await server.Client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new
            {
                Name = "Standing " + Path.GetFileName(workDir),
                RepoUrl = "file:///tmp/" + Path.GetFileName(workDir) + ".git",
                WorkingDirectory = workDir,
                DefaultBranch = "main",
                PreferredHarborId = harborId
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
            string data = TestTemp.NewDirectory("standing-approvals");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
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
