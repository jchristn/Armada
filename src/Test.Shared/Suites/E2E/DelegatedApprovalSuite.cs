namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-2.4: a person lends a token one kind of approval, the token approves within it over MCP, and nothing else opens.
    /// </summary>
    public sealed class DelegatedApprovalSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.DelegatedApproval";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Delegated approvals (AG-2.4)", new List<TestCaseDescriptor>
            {
                Case("lent_proposal_approval", "A token approves a proposal only while its owner lends it that, and each use is recorded", TestTags.Positive, LentProposalAsync),
                Case("lent_deployment_approval", "A deployment approval is limited to its vessel and its expiry, and denying needs no loan", TestTags.Negative, LentDeploymentAsync),
                Case("only_the_owner_lends", "Only the owner lends, signed in, and the request is checked", TestTags.Negative, OnlyTheOwnerLendsAsync),
                Case("what_is_never_lent", "A lent approval opens no other act: a standing rule, a conversation, a user, a grant", TestTags.Negative, NeverLentAsync),
                Case("authority_over_rest", "Authority is granted by a person, listed, previewed and revoked over REST and MCP", TestTags.Positive, AuthorityOverRestAsync),
                Case("bounded_by_the_owner", "A lent approval covers only what its owner may approve, a run token approves nothing, and no other kind can be lent", TestTags.Negative, BoundedByTheOwnerAsync)
            });
        }

        private static async Task LentProposalAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "lend");
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using HttpClient person = owner.CreateSessionClient(fx);
            using McpToolClient token = await ReadyAsync(owner.CreateMcpClient(fx));
            Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(await person.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "lend-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = "https://example.invalid/lend.git" })));
            Conversation thread = await ThreadAsync(person);
            Proposal first = await ProposeAsync(fx, owner, thread.Id, vessel.Id);
            string approve = JsonHelper.Serialize(new { conversationId = thread.Id, proposalId = first.Id });
            string answer = JsonHelper.Serialize(new { itemId = first.Id, option = "approve" });

            await AssertRefusedAsync(token, "approve_proposal", approve, "nothing is lent");
            await AssertRefusedAsync(token, "answer_inbox_item", answer, "nothing is lent");
            AssertFalse((await token.ListToolsAsync()).Any(t => t.Name == "approve_proposal"), "and the tool is not shown");
            await LendAsync(person, credentialId, new { Kind = "Proposal" });
            AssertTrue((await token.ListToolsAsync()).Any(t => t.Name == "approve_proposal"), "the tool appears with the loan");
            McpToolCallResult approved = await token.CallToolResultAsync("answer_inbox_item", answer);
            AssertFalse(approved.IsError, approved.Text);

            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            AssertEqual(ProposalStatusEnum.Executed, (await db.Proposals.ReadAsync(owner.TenantId, first.Id))!.Status);
            ArmadaEvent used = (await db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = ApprovalLendingService.DelegatedEvent })).Objects.Single(e => e.TenantId == owner.TenantId);
            AssertEqual(owner.UserId, used.UserId);
            AssertEqual(first.Id, used.EntityId);
            AssertContains(credentialId, used.Payload ?? "", "the event names the token");
            LentApprovals lent = await JsonHelper.DeserializeAsync<LentApprovals>(await person.GetAsync("/api/v1/credentials/" + credentialId + "/approvals"));
            AssertNotNull(lent.Approvals.Single().LastUsedUtc, "its last use is shown");

            Proposal second = await ProposeAsync(fx, owner, thread.Id, vessel.Id);
            await LendAsync(person, credentialId);
            await AssertRefusedAsync(token, "approve_proposal", JsonHelper.Serialize(new { conversationId = thread.Id, proposalId = second.Id }), "the loan was taken back");
            AssertEqual(HttpStatusCode.OK, (await person.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + second.Id + "/approve", JsonHelper.ToJsonContent(new { }))).StatusCode, "its owner approves it signed in");
        }

        private static async Task LentDeploymentAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "lenddpl");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using McpToolClient token = await ReadyAsync(owner.CreateMcpClient(fx));
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Deployment here = await DeploymentAsync(db, owner, "here");
            Deployment there = await DeploymentAsync(db, owner, "there");

            AssertEqual(HttpStatusCode.Forbidden, (await bearer.PostAsync("/api/v1/deployments/" + here.Id + "/approve", JsonHelper.ToJsonContent(new { }))).StatusCode, "a token on REST");
            await LendAsync(person, credentialId, new { Kind = "Deployment", VesselId = here.VesselId });
            await AssertRefusedAsync(token, "approve_deployment", JsonHelper.Serialize(new { deploymentId = there.Id }), "another vessel");
            await AssertRefusedAsync(token, "approve_deployment", JsonHelper.Serialize(new { deploymentId = "dpl_missing" }), "a deployment that is not there");
            AssertEqual(HttpStatusCode.Forbidden, (await bearer.PostAsync("/api/v1/deployments/" + here.Id + "/approve", JsonHelper.ToJsonContent(new { }))).StatusCode, "the loan is for MCP, where each use is recorded");

            await db.CredentialApprovals.ReplaceAsync(owner.TenantId, credentialId, new List<LentApproval>
            {
                new LentApproval { Kind = LendableApprovalEnum.Deployment, LentByUserId = owner.UserId, LentUtc = DateTime.UtcNow.AddHours(-2), ExpiresUtc = DateTime.UtcNow.AddHours(-1) }
            });
            await AssertRefusedAsync(token, "approve_deployment", JsonHelper.Serialize(new { deploymentId = here.Id }), "the loan has expired");

            await LendAsync(person, credentialId, new { Kind = "Deployment", VesselId = here.VesselId, ExpiresUtc = DateTime.UtcNow.AddHours(1) });
            McpToolCallResult approved = await token.CallToolResultAsync("approve_deployment", JsonHelper.Serialize(new { deploymentId = here.Id }));
            AssertFalse((approved.Text ?? "").Contains("PersonOnly", StringComparison.Ordinal), "within the loan: " + approved.Text);
            McpToolCallResult denied = await token.CallToolResultAsync("deny_deployment", JsonHelper.Serialize(new { deploymentId = there.Id, comment = "not today" }));
            AssertFalse(denied.IsError, denied.Text);
            AssertEqual(DeploymentStatusEnum.Denied, (await db.Deployments.ReadAsync(there.Id))!.Status);
        }

        private static async Task OnlyTheOwnerLendsAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendowner", false);
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendadmin", true, owner.TenantId);
            E2ETenantUser peer = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendpeer", false, owner.TenantId);
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using HttpClient adminPerson = admin.CreateSessionClient(fx);
            using HttpClient peerPerson = peer.CreateSessionClient(fx);
            string path = "/api/v1/credentials/" + credentialId + "/approvals";
            AssertEqual(HttpStatusCode.Forbidden, await PutAsync(bearer, new { Kind = "Proposal" }), "the token itself");
            AssertEqual(HttpStatusCode.Forbidden, await PutAsync(adminPerson, new { Kind = "Proposal" }), "an admin lends nothing of another's");
            AssertEqual(HttpStatusCode.NotFound, await PutAsync(peerPerson, new { Kind = "Proposal" }), "another user does not see it");
            AssertEqual(HttpStatusCode.BadRequest, await PutAsync(person, new { Kind = "Proposal" }, new { Kind = "Proposal" }), "one kind twice");
            AssertEqual(HttpStatusCode.BadRequest, await PutAsync(person, new { Kind = "Proposal", VesselId = "vsl_missing" }), "an unknown vessel");
            AssertEqual(HttpStatusCode.BadRequest, await PutAsync(person, new { Kind = "Proposal", ExpiresUtc = DateTime.UtcNow.AddDays(-1) }), "a past expiry");
            AssertEqual(HttpStatusCode.OK, await PutAsync(person, new { Kind = "MissionReview" }), "its owner");
            AssertEqual(HttpStatusCode.OK, (await adminPerson.GetAsync(path)).StatusCode, "an admin may look");

            async Task<HttpStatusCode> PutAsync(HttpClient client, params object[] approvals)
            {
                return (await client.PutAsync(path, JsonHelper.ToJsonContent(new { Approvals = approvals }))).StatusCode;
            }
        }

        private static async Task NeverLentAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendnever");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using McpToolClient token = await ReadyAsync(owner.CreateMcpClient(fx));
            await LendAsync(person, credentialId, Enum.GetNames<LendableApprovalEnum>().Select(k => (object)new { Kind = k }).ToArray());
            await AssertRefusedAsync(token, "decide_cli_permission_request", "{\"requestId\":\"cpr_x\",\"decision\":\"AllowAndRemember\"}", "a standing rule");
            await AssertRefusedAsync(token, "decide_cli_permission_request", "{\"requestId\":\"cpr_x\",\"decision\":\"AllowForConversation\"}", "a whole conversation");
            await AssertRefusedAsync(token, "create_cli_permission_rule", "{\"pattern\":\"Bash(make:*)\",\"action\":\"Allow\"}", "a stored rule");
            await AssertRefusedAsync(token, "answer_inbox_item", "{\"itemId\":\"aap_x\",\"option\":\"approve_and_allow\"}", "an answer that also grants an authority");
            await AssertRefusedAsync(token, "answer_inbox_item", "{\"itemId\":\"aap_x\",\"option\":\"anything\"}", "an answer nobody declared");
            AssertFalse((await token.CallToolResultAsync("create_conversation", "{}")).IsError, "one that asks is no person's act");
            foreach (string path in new[] { "/api/v1/users", "/api/v1/credentials", "/api/v1/employees/emp_x/authority" })
                AssertEqual(HttpStatusCode.Forbidden, (await bearer.PostAsync(path, JsonHelper.ToJsonContent(new { }))).StatusCode, path);
            AssertFalse(fx.Server.RegisteredMcpTools.Any(t => t == "restore"), "acts that are only ever a person's have no tool");

            AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(await token.CallToolResultAsync("grant_authority", "{\"employeeId\":\"emp_x\",\"kind\":\"Dispatch\"}")).ErrorCode, "passing authority down is for the runs of employees");

            string session = (await TestAdmin.SignInAsync(fx.Server, owner.TenantId, owner.UserId)).Session;
            await AssertThrowsAsync<McpClientException>(() => McpAsync(fx, session), "a session is no caller on MCP");
        }

        private static async Task AuthorityOverRestAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "authrest");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            using McpToolClient token = await ReadyAsync(owner.CreateMcpClient(fx));
            HttpResponseMessage hired = await person.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = "Head", PromptTemplateName = "employee.worker" }));
            AssertEqual(HttpStatusCode.Created, hired.StatusCode, await hired.Content.ReadAsStringAsync());
            Employee head = await JsonHelper.DeserializeAsync<Employee>(hired);
            string path = "/api/v1/employees/" + head.Id + "/authority";
            object grant = new { Kind = "Dispatch", Scopes = new[] { new { Kind = "Vessel", Value = "*" } }, Reason = "It runs the release" };

            HttpResponseMessage refused = await bearer.PostAsync(path, JsonHelper.ToJsonContent(grant));
            AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode);
            AssertContains("PersonOnly", await refused.Content.ReadAsStringAsync());
            HttpResponseMessage granted = await person.PostAsync(path, JsonHelper.ToJsonContent(grant));
            AssertEqual(HttpStatusCode.Created, granted.StatusCode, await granted.Content.ReadAsStringAsync());
            AuthorityItem item = await JsonHelper.DeserializeAsync<AuthorityItem>(granted);
            AssertEqual(owner.UserId, item.GrantedByUserId);
            EnumerationResult<AuthorityItem> listed = await JsonHelper.DeserializeAsync<EnumerationResult<AuthorityItem>>(await bearer.PostAsync(path + "/enumerate", JsonHelper.ToJsonContent(new { })));
            AssertEqual(item.Id, listed.Objects.Single().Id);

            AuthorityPreview preview = JsonHelper.Deserialize<AuthorityPreview>(await token.CallToolAsync("preview_authority", JsonHelper.Serialize(new { employeeId = head.Id, tool = "dispatch", arguments = new { vesselId = "vsl_any" } })));
            AssertEqual(AuthorityOutcomeEnum.Allowed, preview.Decision!.Outcome, preview.Decision.Message);
            McpToolCallResult revoked = await token.CallToolResultAsync("revoke_authority", JsonHelper.Serialize(new { employeeId = head.Id, itemId = item.Id }));
            AssertFalse(revoked.IsError, "taking authority away needs no person: " + revoked.Text);
            AuthorityPreview after = await JsonHelper.DeserializeAsync<AuthorityPreview>(await person.PostAsync(path + "/preview", JsonHelper.ToJsonContent(new { Tool = "dispatch" })));
            AssertEqual(AuthorityOutcomeEnum.NeedsApproval, after.Decision!.Outcome);
            AssertEqual(HttpStatusCode.NotFound, (await person.DeleteAsync(path + "/aui_missing")).StatusCode);
        }

        private static async Task BoundedByTheOwnerAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendbound", false);
            E2ETenantUser peer = await E2ETenantUser.CreateAsync(fx.AuthClient, "lendboundpeer", false, owner.TenantId);
            using HttpClient person = owner.CreateSessionClient(fx);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            using McpToolClient token = await ReadyAsync(owner.CreateMcpClient(fx));
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            await LendAsync(person, credentialId, new { Kind = "Deployment" });

            Deployment theirs = await DeploymentAsync(db, peer, "theirs");
            McpToolCallResult other = await token.CallToolResultAsync("approve_deployment", JsonHelper.Serialize(new { deploymentId = theirs.Id }));
            AssertTrue(other.IsError, "the owner may not approve another user's deployment, so neither may the token: " + other.Text);
            AssertEqual(DeploymentStatusEnum.PendingApproval, (await db.Deployments.ReadAsync(theirs.Id))!.Status, "it still waits");

            Deployment mine = await DeploymentAsync(db, owner, "mine");
            McpToolCallResult own = await token.CallToolResultAsync("approve_deployment", JsonHelper.Serialize(new { deploymentId = mine.Id }));
            AssertFalse((own.Text ?? "").Contains("PersonOnly", StringComparison.Ordinal), "the owner's own: " + own.Text);

            // A run token is no credential, so nothing can be lent to it, whatever its person lent their harness token.
            Conversation thread = await ThreadAsync(person);
            string runToken = await RunTokenFixture.ForThreadAsync(fx, owner, thread.Id);
            using McpToolClient run = await McpAsync(fx, runToken);
            Deployment forRun = await DeploymentAsync(db, owner, "run");
            McpToolCallResult byRun = await run.CallToolResultAsync("approve_deployment", JsonHelper.Serialize(new { deploymentId = forRun.Id }));
            AssertTrue(byRun.IsError || (byRun.Text ?? "").Contains("proposal", StringComparison.OrdinalIgnoreCase), "a run token approves nothing: " + byRun.Text);
            AssertEqual(DeploymentStatusEnum.PendingApproval, (await db.Deployments.ReadAsync(forRun.Id))!.Status, "it still waits for a person");

            // Only the four lendable kinds exist: a version, a standing rule or a grant is never lent.
            foreach (string kind in new[] { "ApproveVersion", "Version", "StandingCommandRule", "GrantAuthority", "AllowForConversation" })
            {
                HttpResponseMessage refused = await person.PutAsync("/api/v1/credentials/" + credentialId + "/approvals", JsonHelper.ToJsonContent(new { Approvals = new[] { new { Kind = kind } } }));
                AssertEqual(HttpStatusCode.BadRequest, refused.StatusCode, kind + ": " + await refused.Content.ReadAsStringAsync());
            }
        }

        private static async Task<Conversation> ThreadAsync(HttpClient person)
        {
            return await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })));
        }

        private static async Task<Proposal> ProposeAsync(E2EServerFixture fx, E2ETenantUser owner, string conversationId, string vesselId)
        {
            string threadToken = await RunTokenFixture.ForThreadAsync(fx, owner, conversationId);
            using McpToolClient conversation = await McpAsync(fx, threadToken);
            await conversation.CallToolAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = vesselId, modelContext = "lent " + Guid.NewGuid().ToString("N") }));
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            return (await db.Proposals.EnumerateByConversationAsync(owner.TenantId, conversationId, ProposalStatusEnum.Pending)).Single();
        }

        private static async Task<Deployment> DeploymentAsync(DatabaseDriver db, E2ETenantUser owner, string name)
        {
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("lenddpl-" + name + "-" + Guid.NewGuid().ToString("N").Substring(0, 6), "https://example.invalid/" + name + ".git") { TenantId = owner.TenantId, UserId = owner.UserId });
            return await db.Deployments.CreateAsync(new Deployment { TenantId = owner.TenantId, UserId = owner.UserId, VesselId = vessel.Id, Title = name, Status = DeploymentStatusEnum.PendingApproval, ApprovalRequired = true });
        }

        private static async Task LendAsync(HttpClient person, string credentialId, params object[] approvals)
        {
            HttpResponseMessage response = await person.PutAsync("/api/v1/credentials/" + credentialId + "/approvals", JsonHelper.ToJsonContent(new { Approvals = approvals }));
            AssertEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
            AssertEqual(approvals.Length, (await JsonHelper.DeserializeAsync<LentApprovals>(response)).Approvals.Count);
        }

        private static async Task AssertRefusedAsync(McpToolClient client, string tool, string json, string context)
        {
            McpToolCallResult result = await client.CallToolResultAsync(tool, json);
            McpToolResultProbe probe = McpToolResultProbe.From(result);
            AssertEqual(McpToolErrorCodeEnum.Forbidden, probe.ErrorCode, context + ": " + result.Text);
            AssertEqual("PersonOnly", probe.Code, context + ": " + result.Text);
        }

        private static Task<McpToolClient> McpAsync(E2EServerFixture fx, string sessionToken)
        {
            return ReadyAsync(new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", sessionToken));
        }

        private static async Task<McpToolClient> ReadyAsync(McpToolClient client)
        {
            await client.InitializeAsync();
            return client;
        }

        private static async Task<DatabaseDriver> OpenDatabaseAsync(E2EServerFixture fx)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            await db.InitializeAsync();
            return db;
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this);
                await body(fx);
            }, tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
