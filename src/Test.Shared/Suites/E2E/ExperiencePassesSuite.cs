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
    /// What the UX and DX passes of iteration 2 (AG-2.46, AG-2.47) found and fixed: a captain that cannot hold an act for
    /// approval is refused when it is chosen, a 1.x API key and a token kind sent to the wrong route are told the change, a
    /// member who may not approve is told who can, the members of an office see each other's work, and a lent mission review
    /// approval is recorded with the person and the token.
    /// </summary>
    public sealed class ExperiencePassesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ExperiencePasses";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "UX and DX passes of iteration 2 (AG-2.46, AG-2.47)", new List<TestCaseDescriptor>
            {
                Case("captain_without_gating_refused", "A conversation refuses a captain that cannot hold an act for approval and names the runtimes that can", TestTags.Negative, GatingAsync),
                Case("removed_api_key_named", "A request with the 1.x X-Api-Key header is told to send a bearer token", TestTags.Negative, ApiKeyAsync),
                Case("credential_kind_routed", "A token kind other than personal on POST /credentials is refused with the route that creates it", TestTags.Negative, KindAsync),
                Case("non_approver_told_who_approves", "A member who may not answer a shared proposal sees who can, and an asker whose role does not cover it is told who can approve", TestTags.Negative, NonApproverAsync),
                Case("office_members_see_the_work", "The members of an office see the lineages of its executive that run for another member, and outsiders do not", TestTags.Positive, LineagesAsync),
                Case("lent_mission_review_recorded", "A harness token lent MissionReview approves a review, and the event names the person and the token", TestTags.Positive, MissionReviewAsync)
            });
        }

        private static async Task GatingAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "gating");
            using HttpClient person = owner.CreateSessionClient(fx);
            Captain agy = await JsonHelper.DeserializeAsync<Captain>(await person.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "agy-" + Short(), Runtime = "Antigravity" })));
            Captain claude = await JsonHelper.DeserializeAsync<Captain>(await person.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "cc-" + Short(), Runtime = "ClaudeCode" })));

            using HttpResponseMessage created = await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { CaptainId = agy.Id }));
            string body = await created.Content.ReadAsStringAsync();
            AssertEqual(HttpStatusCode.BadRequest, created.StatusCode, body);
            AssertContains("cannot hold a tool call for approval", body);
            AssertContains(String.Join(", ", ExecutiveCaptainReader.SupportedRuntimes()), body, "the runtimes that can");

            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { CaptainId = claude.Id })));
            using HttpResponseMessage changed = await person.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { CaptainId = agy.Id }));
            AssertEqual(HttpStatusCode.BadRequest, changed.StatusCode, "and when the captain is changed");
            AssertContains("ClaudeCode", await changed.Content.ReadAsStringAsync());
        }

        private static async Task ApiKeyAsync(E2EServerFixture fx)
        {
            using HttpRequestMessage old = new HttpRequestMessage(HttpMethod.Get, "/api/v1/fleets");
            old.Headers.Add("X-Api-Key", "a-1.x-key");
            using HttpResponseMessage refused = await fx.UnauthClient.SendAsync(old);
            AssertEqual(HttpStatusCode.Unauthorized, refused.StatusCode);
            AssertContains("Authorization: Bearer", await refused.Content.ReadAsStringAsync(), "the one change a script needs");
            using HttpResponseMessage bare = await fx.UnauthClient.GetAsync("/api/v1/fleets");
            AssertFalse((await bare.Content.ReadAsStringAsync()).Contains("X-Api-Key", StringComparison.Ordinal), "no hint without the header");
        }

        private static async Task KindAsync(E2EServerFixture fx)
        {
            using HttpResponseMessage harness = await fx.AuthClient.PostAsync("/api/v1/credentials", JsonHelper.ToJsonContent(new { Name = "kind-" + Short(), Kind = "Harness" }));
            AssertEqual(HttpStatusCode.BadRequest, harness.StatusCode);
            AssertContains("/api/v1/credentials/harness", await harness.Content.ReadAsStringAsync());
            using HttpResponseMessage unknown = await fx.AuthClient.PostAsync("/api/v1/credentials", JsonHelper.ToJsonContent(new { Name = "kind-" + Short(), Kind = "Robot" }));
            AssertEqual(HttpStatusCode.BadRequest, unknown.StatusCode, "a kind that does not exist");
            using HttpResponseMessage personal = await fx.AuthClient.PostAsync("/api/v1/credentials", JsonHelper.ToJsonContent(new { Name = "kind-" + Short(), Kind = "Personal" }));
            AssertEqual(HttpStatusCode.Created, personal.StatusCode, await personal.Content.ReadAsStringAsync());
        }

        private static async Task NonApproverAsync(E2EServerFixture fx)
        {
            using Office office = await Office.CreateAsync(fx, "who");
            Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(await office.Admin.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "who-" + Short(), RepoUrl = "https://example.invalid/who.git" })));
            Conversation shared = await JsonHelper.DeserializeAsync<Conversation>(await office.B.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { EmployeeId = office.ExecutiveId, Title = "shared", Shared = true })));
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            string runToken = await RunTokenFixture.ForThreadAsync(db, office.TenantId, office.BUser.UserId, shared.Id);
            using (McpToolClient run = await McpAsync(fx, runToken))
            {
                McpToolCallResult proposed = await run.CallToolResultAsync("dispatch", JsonHelper.Serialize(new { title = "who", vesselId = vessel.Id, missions = new[] { new { title = "one", description = "do one thing" } } }));
                AssertContains("Proposed as", proposed.Text, "outside what the person who asked may do");
            }

            Proposal proposal = (await db.Proposals.EnumerateByConversationAsync(office.TenantId, shared.Id, ProposalStatusEnum.Pending)).Single();

            // A member who may not answer reads the card in the shared conversation with the people who can.
            string listed = await (await office.A.PostAsync("/api/v1/conversations/" + shared.Id + "/proposals/enumerate", JsonHelper.ToJsonContent(new { }))).Content.ReadAsStringAsync();
            AssertContains(proposal.Id, listed, "the member sees the request");
            AssertContains(office.AdminEmail, listed, "with who can answer it");
            AssertEqual(HttpStatusCode.NotFound, (await office.A.PostAsync("/api/v1/conversations/" + shared.Id + "/proposals/" + proposal.Id + "/approve", JsonHelper.ToJsonContent(new { }))).StatusCode, "and cannot answer it");

            // The person who asked may deny it, and is told who can approve what their role does not cover.
            using HttpResponseMessage refused = await office.B.PostAsync("/api/v1/conversations/" + shared.Id + "/proposals/" + proposal.Id + "/approve", JsonHelper.ToJsonContent(new { }));
            string body = await refused.Content.ReadAsStringAsync();
            AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, body);
            AssertContains("Who can approve:", body);
            AssertContains(office.AdminEmail, body, "the owner is named");
            AssertEqual(ProposalStatusEnum.Pending, (await db.Proposals.ReadAsync(office.TenantId, proposal.Id))!.Status, "nothing ran");
        }

        private static async Task LineagesAsync(E2EServerFixture fx)
        {
            using Office office = await Office.CreateAsync(fx, "work");
            E2ETenantUser outsider = await E2ETenantUser.CreateAsync(fx.AuthClient, "work-out", false, office.TenantId);
            using HttpClient stranger = outsider.CreateSessionClient(fx);
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Lineage started = new Lineage { TenantId = office.TenantId, RootKind = LineageRootKindEnum.Person, RootReference = "ath_private", RootEmployeeId = office.ExecutiveId };
            started.RootLineageId = started.Id;
            started.People.Add(new LineagePerson { UserId = office.AUser.UserId });
            await db.Lineages.CreateAsync(started);

            AssertEqual(started.Id, (await ListAsync(office.B, office.ExecutiveId)).Objects.Single().Id, "another member sees it");
            AssertEqual(HttpStatusCode.OK, (await office.B.GetAsync("/api/v1/lineages/" + started.Id)).StatusCode, "and opens it");
            AssertEqual(0, (await ListAsync(office.B, null)).Objects.Count, "without the filter only their own");
            AssertEqual(0, (await ListAsync(stranger, office.ExecutiveId)).Objects.Count, "nobody outside the office");
            AssertEqual(HttpStatusCode.NotFound, (await stranger.GetAsync("/api/v1/lineages/" + started.Id)).StatusCode);
        }

        private static async Task MissionReviewAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "review");
            using HttpClient person = owner.CreateSessionClient(fx);
            string credentialId = await owner.UseHarnessTokenAsync(fx);
            Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(await person.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "review-" + Short(), RepoUrl = "https://example.invalid/review.git" })));
            Mission mission = await JsonHelper.DeserializeAsync<Mission>(await person.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "review me", Description = "x", VesselId = vessel.Id })));
            foreach (string status in new[] { "Assigned", "InProgress", "Review" })
                AssertEqual(HttpStatusCode.OK, (await person.PutAsync("/api/v1/missions/" + mission.Id + "/status", JsonHelper.ToJsonContent(new { Status = status }))).StatusCode, status);
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Mission gated = (await db.Missions.ReadAsync(mission.Id))!;
            gated.RequiresReview = true;
            await db.Missions.UpdateAsync(gated);

            using McpToolClient token = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + owner.BearerToken });
            await token.InitializeAsync();
            string approve = JsonHelper.Serialize(new { missionId = mission.Id });
            AssertContains("PersonOnly", (await token.CallToolResultAsync("approve_mission_review", approve)).Text, "nothing is lent yet");
            AssertEqual(HttpStatusCode.OK, (await person.PutAsync("/api/v1/credentials/" + credentialId + "/approvals", JsonHelper.ToJsonContent(new { Approvals = new[] { new { Kind = "MissionReview" } } }))).StatusCode);
            McpToolCallResult approved = await token.CallToolResultAsync("approve_mission_review", approve);
            AssertFalse(approved.IsError, approved.Text);
            AssertNotEqual(MissionStatusEnum.Review, (await db.Missions.ReadAsync(mission.Id))!.Status, "the review was decided");

            ArmadaEvent used = (await db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = ApprovalLendingService.DelegatedEvent })).Objects.Single(e => e.TenantId == owner.TenantId);
            AssertEqual(owner.UserId, used.UserId, "the person");
            AssertEqual(mission.Id, used.EntityId);
            AssertContains(credentialId, used.Payload ?? "", "and the token");
            AssertContains("MissionReview", used.Payload ?? "");
        }

        private static async Task<EnumerationResult<Lineage>> ListAsync(HttpClient client, string? rootEmployeeId)
        {
            return await JsonHelper.DeserializeAsync<EnumerationResult<Lineage>>(await client.PostAsync("/api/v1/lineages/enumerate", JsonHelper.ToJsonContent(new { RootEmployeeId = rootEmployeeId })));
        }

        private static string Short()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 6);
        }

        private static async Task<McpToolClient> McpAsync(E2EServerFixture fx, string sessionToken)
        {
            McpToolClient client = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", sessionToken);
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

        // A tenant whose admin owns the built-in executive, with member A, who may not approve, and member B, who may.
        private sealed class Office : IDisposable
        {
            internal string TenantId { get; private set; } = "";

            internal string ExecutiveId { get; private set; } = "";

            internal string AdminEmail { get; private set; } = "";

            internal E2ETenantUser AUser { get; private set; } = null!;

            internal E2ETenantUser BUser { get; private set; } = null!;

            internal HttpClient Admin { get; private set; } = null!;

            internal HttpClient A { get; private set; } = null!;

            internal HttpClient B { get; private set; } = null!;

            internal static async Task<Office> CreateAsync(E2EServerFixture fx, string label)
            {
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, label);
                Office office = new Office { TenantId = admin.TenantId };
                office.AUser = await E2ETenantUser.CreateAsync(fx.AuthClient, label + "-a", false, admin.TenantId);
                office.BUser = await E2ETenantUser.CreateAsync(fx.AuthClient, label + "-b", false, admin.TenantId);
                office.Admin = admin.CreateSessionClient(fx);
                office.A = office.AUser.CreateSessionClient(fx);
                office.B = office.BUser.CreateSessionClient(fx);
                Conversation first = await JsonHelper.DeserializeAsync<Conversation>(await office.Admin.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })));
                office.ExecutiveId = first.EmployeeId!;
                AssertEqual(HttpStatusCode.OK, (await office.Admin.PutAsync("/api/v1/executives/" + office.ExecutiveId, JsonHelper.ToJsonContent(new { OwnerUserId = admin.UserId }))).StatusCode, "owner");
                AssertEqual(HttpStatusCode.OK, (await office.Admin.PutAsync("/api/v1/executives/" + office.ExecutiveId + "/members/" + office.AUser.UserId, JsonHelper.ToJsonContent(new { CanApprove = false }))).StatusCode, "member a");
                AssertEqual(HttpStatusCode.OK, (await office.Admin.PutAsync("/api/v1/executives/" + office.ExecutiveId + "/members/" + office.BUser.UserId, JsonHelper.ToJsonContent(new { CanApprove = true }))).StatusCode, "member b");
                UserMaster user = await JsonHelper.DeserializeAsync<UserMaster>(await office.Admin.GetAsync("/api/v1/users/" + admin.UserId));
                office.AdminEmail = user.Email;
                return office;
            }

            /// <summary>
            /// Dispose the clients.
            /// </summary>
            public void Dispose()
            {
                Admin?.Dispose();
                A?.Dispose();
                B?.Dispose();
            }
        }
    }
}
