namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// AG-2.14 and AG-2.21: an executive acts by itself inside its authority, never does for a person what that person could not
    /// do, and everything else waits for one of its approvers, who answers it through the inbox.
    /// </summary>
    public sealed class ActingForSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ActingFor";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Acting for people (AG-2.14, AG-2.21)", new List<TestCaseDescriptor>
            {
                Case("allow_from_now_on", "An ask is approved and allowed from now on only by an elevated person who confirms the authority shown, and the next act runs without asking", TestTags.Positive, AllowFromNowOnAsync),
                Case("server_wide_refused", "An executive of a tenant admin that calls backup or stop_server is refused at once, names a server administrator, and nothing waits in Needs You", TestTags.Negative, ServerWideAsync),
                Case("person_behind", "An executive with the authority does not use it for a person who could not do the act, and the objective keeps that person", TestTags.Negative, PersonBehindAsync),
                Case("limit_through_delegation", "Work handed down to another employee still acts for the member it runs for, and is limited by that member", TestTags.Negative, DelegationAsync),
                Case("own_request", "The person whose request raised a proposal approves it when the act is one they could do, and nobody else of the tenant sees it", TestTags.Positive, OwnRequestAsync),
                Case("denied_with_reason", "A denial keeps its reason, who gave it and from where, and a snoozed item comes back", TestTags.Positive, DeniedAsync),
                Case("stale", "An approval whose basis has moved runs nothing", TestTags.Negative, StaleAsync),
                Case("runs_never_answer", "No run answers, snoozes or reads an inbox item, and another tenant does not find it", TestTags.Negative, RunsNeverAnswerAsync),
                Case("checked_again", "The arguments are checked again when the act is approved", TestTags.Negative, CheckedAgainAsync),
                Case("no_auto_approve", "The switch of 1.x is refused and the answer names what replaced it", TestTags.Negative, NoAutoApproveAsync),
                Case("standing_order_person_behind", "A standing order's dispatch acts for the person who set it: inside the authority for one who could, refused for one who could not (AG-5.5)", TestTags.Negative, StandingOrderAsync)
            });
        }

        private static async Task AllowFromNowOnAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actallow");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            Vessel vessel = await VesselAsync(person);
            Conversation thread = await ThreadAsync(person);
            using McpToolClient turn = await TurnAsync(fx, owner, thread.Id);
            AssertContains("Proposed as", await DispatchAsync(turn, vessel.Id), "nothing is granted yet");
            Proposal pending = await PendingAsync(fx, owner, thread.Id);
            AssertEqual(AuthorityKindEnum.Dispatch, pending.MissingKind);
            AssertEqual(AuthorityReasonEnum.NotGranted, pending.Reason);
            AssertNull(pending.ExpiresUtc, "it waits");

            InboxItemDetail item = await JsonHelper.DeserializeAsync<InboxItemDetail>(await person.GetAsync("/api/v1/inbox/" + pending.Id));
            StandingAllowPreview allow = item.Proposal!.StandingAllow!;
            AssertEqual(AuthorityKindEnum.Dispatch, allow.Kind);
            AssertEqual(vessel.Id, allow.Scopes.Single().Value, "as narrow as the act");
            AssertEqual(0L, allow.ApprovedBefore);
            AssertTrue(item.Proposal.Approvers.Any(a => a.Id == owner.UserId), "its owner may answer");

            AssertEqual(HttpStatusCode.Forbidden, (await AnswerAsync(bearer, pending.Id, new { Option = "approve_and_allow", Confirm = true })).StatusCode, "a token");
            AssertEqual(HttpStatusCode.BadRequest, (await AnswerAsync(person, pending.Id, new { Option = "approve_and_allow" })).StatusCode, "never in one tap");
            AssertEqual(ProposalStatusEnum.Pending, (await PendingAsync(fx, owner, thread.Id)).Status);
            InboxAnswer answer = await JsonHelper.DeserializeAsync<InboxAnswer>(await OkAsync(AnswerAsync(person, pending.Id, new { Option = "approve_and_allow", Confirm = true, ExpiresUtc = DateTime.UtcNow.AddDays(7) })));
            AssertEqual(ProposalStatusEnum.Executed, answer.Proposal!.Status, answer.Proposal.ErrorText);
            AssertNotNull(answer.Proposal.GrantedItemId, answer.Message);

            using McpToolClient next = await TurnAsync(fx, owner, thread.Id);
            string ran = await DispatchAsync(next, vessel.Id);
            AssertFalse(ran.Contains("Proposed as", StringComparison.Ordinal), "the authority covers it: " + ran);
            Vessel other = await VesselAsync(person);
            AssertContains("Proposed as", await DispatchAsync(next, other.Id), "another vessel is outside it");
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            EnumerationResult<Voyage> voyages = await db.Voyages.EnumerateAsync(owner.TenantId, new EnumerationQuery(50));
            AssertEqual(2, voyages.Objects.Count, "one approved, one allowed");
            AssertTrue((await person.DeleteAsync("/api/v1/employees/" + thread.EmployeeId + "/authority/" + answer.Proposal.GrantedItemId)).IsSuccessStatusCode, "revoked where the preview said");
            AssertContains("Proposed as", await DispatchAsync(next, vessel.Id), "and it asks again");
        }

        private static async Task PersonBehindAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "actadmin");
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "actmember", false, admin.TenantId);
            using HttpClient adminPerson = admin.CreateSessionClient(fx);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            Vessel vessel = await VesselAsync(adminPerson);
            Conversation thread = await ThreadAsync(memberPerson);
            HttpResponseMessage granted = await adminPerson.PostAsync("/api/v1/employees/" + thread.EmployeeId + "/authority", JsonHelper.ToJsonContent(new { Kind = "Dispatch", Scopes = new[] { new { Kind = "Vessel", Value = "*" } } }));
            AssertEqual(HttpStatusCode.Created, granted.StatusCode, await granted.Content.ReadAsStringAsync());

            using McpToolClient turn = await TurnAsync(fx, member, thread.Id);
            AssertContains("waits for an approver", await DispatchAsync(turn, vessel.Id), "the executive may, the person may not");
            Proposal pending = await PendingAsync(fx, member, thread.Id);
            AssertEqual(AuthorityReasonEnum.PersonBehindCannot, pending.Reason);
            AssertEqual(ProposalWaitEnum.WaitingForApprover, pending.WaitReason);
            string page = await (await memberPerson.PostAsync("/api/v1/conversations/" + thread.Id + "/messages/enumerate", JsonHelper.ToJsonContent(new { }))).Content.ReadAsStringAsync();
            AssertContains("waits for an approver", page, "the conversation says who can approve it");
            HttpResponseMessage refused = await AnswerAsync(memberPerson, pending.Id, new { Option = "approve" });
            AssertEqual(HttpStatusCode.Forbidden, refused.StatusCode, await refused.Content.ReadAsStringAsync());
            InboxAnswer answer = await JsonHelper.DeserializeAsync<InboxAnswer>(await OkAsync(AnswerAsync(adminPerson, pending.Id, new { Option = "approve" })));
            AssertEqual(ProposalStatusEnum.Executed, answer.Proposal!.Status, answer.Proposal.ErrorText);
            AssertEqual(admin.UserId, answer.Proposal.DecidedByUserId);

            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Voyage voyage = (await db.Voyages.EnumerateAsync(admin.TenantId, new EnumerationQuery(10))).Objects.Single();
            AssertNotNull(voyage.LineageId, "the work has a lineage");
        }

        // Fuzz finding 2: such a call became a proposal that no tenant admin may approve and no server administrator can read.
        private static async Task ServerWideAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "actserverwide");
            using HttpClient person = admin.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            using McpToolClient turn = await TurnAsync(fx, admin, thread.Id);
            List<string> shown = (await turn.ListEveryToolAsync()).Select(t => t.Name).ToList();
            foreach (string tool in new[] { "backup", "stop_server" })
            {
                AssertFalse(shown.Contains(tool), tool + " is not offered to the turn");
                McpToolCallResult refused = await turn.CallToolResultAsync(tool, "{}");
                AssertTrue(refused.IsError, tool + " is refused: " + refused.Text);
                AssertContains("Only a server administrator can do this: " + tool + ".", refused.Text ?? "", tool + " says who can");
                AssertContains("ServerAdminOnly", refused.Text ?? "", tool + " carries its code");
            }

            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            AssertEqual(0, (await db.Proposals.EnumerateByConversationAsync(admin.TenantId, thread.Id, ProposalStatusEnum.Pending)).Count, "no proposal waits");
            AssertFalse((await InboxAsync(person)).Any(i => (i.Title.Contains("backup", StringComparison.OrdinalIgnoreCase) || i.Title.Contains("stop", StringComparison.OrdinalIgnoreCase))), "nothing in Needs You");
            AssertEqual(HttpStatusCode.OK, (await fx.AuthClient.GetAsync("/api/v1/status")).StatusCode, "the server still runs");
        }

        private static async Task DelegationAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "delegadmin");
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "delegmember", false, admin.TenantId);
            using HttpClient adminPerson = admin.CreateSessionClient(fx);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            Vessel vessel = await VesselAsync(adminPerson);
            Conversation thread = await ThreadAsync(memberPerson);
            object dispatch = new { Kind = "Dispatch", Scopes = new[] { new { Kind = "Vessel", Value = "*" } } };

            // A direct report of the member's executive, given Dispatch.
            HttpResponseMessage hired = await adminPerson.PostAsync("/api/v1/employees", JsonHelper.ToJsonContent(new { Name = "Delegate " + Guid.NewGuid().ToString("N").Substring(0, 6), PromptTemplateName = "employee.worker", ParentEmployeeId = thread.EmployeeId }));
            AssertEqual(HttpStatusCode.Created, hired.StatusCode, await hired.Content.ReadAsStringAsync());
            Employee helper = await JsonHelper.DeserializeAsync<Employee>(hired);
            AssertEqual(HttpStatusCode.Created, (await adminPerson.PostAsync("/api/v1/employees/" + helper.Id + "/authority", JsonHelper.ToJsonContent(dispatch))).StatusCode);

            string forMember;
            string forAdmin;
            using (DatabaseDriver db = await OpenDatabaseAsync(fx))
            {
                // The member's request handed down: a stage of the member's lineage, on the helper.
                LoggingModule quiet = LocalLogging.Create();
                LineageContext lineages = new LineageContext(db, new ArmadaSettings(), quiet);
                LineageOpening opening = new LineageOpening { TenantId = admin.TenantId, RootKind = LineageRootKindEnum.Person, RootEmployeeId = thread.EmployeeId };
                opening.UserIds.Add(member.UserId);
                Lineage requested = await lineages.OpenAsync(opening);
                Mission handed = new Mission("handed", "do it") { TenantId = admin.TenantId, UserId = admin.UserId, VesselId = vessel.Id };
                LineageContext.Apply(new LineagePosition { LineageId = requested.Id, Hop = 1, Depth = 1 }, handed);
                forMember = await RunAsync(db, admin, await db.Missions.CreateAsync(handed), helper);

                // The same employee on work of the admin's own lineage, for comparison.
                LineageOpening own = new LineageOpening { TenantId = admin.TenantId, RootKind = LineageRootKindEnum.Person };
                own.UserIds.Add(admin.UserId);
                Mission direct = new Mission("direct", "do it") { TenantId = admin.TenantId, UserId = admin.UserId, VesselId = vessel.Id };
                LineageContext.Apply(new LineagePosition { LineageId = (await lineages.OpenAsync(own)).Id, Hop = 1, Depth = 1 }, direct);
                forAdmin = await RunAsync(db, admin, await db.Missions.CreateAsync(direct), helper);
            }

            using (McpToolClient run = await McpAsync(fx, forAdmin))
            {
                McpToolCallResult allowed = await run.CallToolResultAsync("dispatch", Dispatch(vessel.Id));
                AssertFalse(allowed.IsError, "for the admin the helper may: " + allowed.Text);
            }

            int voyages;
            using (DatabaseDriver db = await OpenDatabaseAsync(fx))
                voyages = (await db.Voyages.EnumerateAsync(admin.TenantId, new EnumerationQuery(100))).Objects.Count;
            using (McpToolClient run = await McpAsync(fx, forMember))
            {
                McpToolCallResult limited = await run.CallToolResultAsync("dispatch", Dispatch(vessel.Id));
                AssertFalse(!limited.IsError && !(limited.Text ?? "").Contains("approver", StringComparison.OrdinalIgnoreCase), "for the member it may not: " + limited.Text);
            }

            using (DatabaseDriver db = await OpenDatabaseAsync(fx))
                AssertEqual(voyages, (await db.Voyages.EnumerateAsync(admin.TenantId, new EnumerationQuery(100))).Objects.Count, "nothing was dispatched for the member");

            static string Dispatch(string vesselId)
            {
                return JsonHelper.Serialize(new { title = "handed down", vesselId = vesselId, missions = new[] { new { title = "one", description = "do one thing" } } });
            }
        }

        // Put a mission on a captain as the given employee's stage and mint the token of its run.
        private static async Task<string> RunAsync(DatabaseDriver db, E2ETenantUser owner, Mission mission, Employee employee)
        {
            // Inactive, so the dispatcher gives it no other work while the test holds it.
            Captain captain = await db.Captains.CreateAsync(new Captain("deleg-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId, State = CaptainStateEnum.Working, Active = false });
            mission.EmployeeId = employee.Id;
            mission.EmployeeName = employee.Name;
            mission.CaptainId = captain.Id;
            mission.Status = MissionStatusEnum.InProgress;
            await db.Missions.UpdateAsync(mission);
            return await RunTokenFixture.ForMissionAsync(db, mission.Id);
        }

        private static async Task<McpToolClient> McpAsync(E2EServerFixture fx, string token)
        {
            McpToolClient client = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await client.InitializeAsync();
            return client;
        }

        private static async Task OwnRequestAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "ownadmin");
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "ownmember", false, admin.TenantId);
            E2ETenantUser peer = await E2ETenantUser.CreateAsync(fx.AuthClient, "ownpeer", false, admin.TenantId);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            using HttpClient peerPerson = peer.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(memberPerson);
            Proposal pending = await RememberAsync(fx, member, thread.Id);
            AssertEqual(0, (await InboxAsync(peerPerson)).Count(i => i.EntityId == pending.Id), "not in a peer's inbox");
            AssertEqual(HttpStatusCode.NotFound, (await AnswerAsync(peerPerson, pending.Id, new { Option = "approve" })).StatusCode);
            InboxItem shown = (await InboxAsync(memberPerson)).Single(i => i.EntityId == pending.Id);
            AssertEqual(InboxTierEnum.Decision, shown.Tier);
            AssertTrue(shown.Options.Contains("approve"));
            InboxAnswer answer = await JsonHelper.DeserializeAsync<InboxAnswer>(await OkAsync(AnswerAsync(memberPerson, pending.Id, new { Option = "approve" })));
            AssertEqual(ProposalStatusEnum.Executed, answer.Proposal!.Status, answer.Proposal.ErrorText);
            AssertEqual(HttpStatusCode.Conflict, (await AnswerAsync(memberPerson, pending.Id, new { Option = "deny" })).StatusCode, "answered once");
        }

        private static async Task DeniedAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actdeny");
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            Proposal pending = await RememberAsync(fx, owner, thread.Id);
            AssertEqual(HttpStatusCode.BadRequest, (await person.PostAsync("/api/v1/inbox/" + pending.Id + "/snooze", JsonHelper.ToJsonContent(new { Minutes = -1 }))).StatusCode);
            await OkAsync(person.PostAsync("/api/v1/inbox/" + pending.Id + "/snooze", JsonHelper.ToJsonContent(new { Minutes = 60 })));
            AssertFalse((await InboxAsync(person)).Any(i => i.EntityId == pending.Id), "snoozed");
            await OkAsync(person.PostAsync("/api/v1/inbox/" + pending.Id + "/snooze", JsonHelper.ToJsonContent(new { Minutes = 0 })));
            AssertTrue((await InboxAsync(person)).Any(i => i.EntityId == pending.Id), "back");
            AssertFalse((await AnswerAsync(person, pending.Id, new { Option = "whatever" })).IsSuccessStatusCode, "an option the kind does not declare");
            await OkAsync(AnswerAsync(person, pending.Id, new { Option = "deny", Reason = "Not while the release runs" }));
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Proposal denied = (await db.Proposals.ReadAsync(owner.TenantId, pending.Id))!;
            AssertEqual(ProposalStatusEnum.Rejected, denied.Status);
            AssertEqual("Not while the release runs", denied.DecisionReason);
            AssertEqual(owner.UserId, denied.DecidedByUserId);
            AssertNotNull(denied.DecidedClient, "from which client");
            AssertNull(denied.DecidedCredentialId, "no token answered");
        }

        private static async Task StaleAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actstale");
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Mission mission = await db.Missions.CreateAsync(new Mission("stale", "x") { TenantId = owner.TenantId, UserId = owner.UserId, CommitHash = "aaaa" });
            Proposal pending = await db.Proposals.CreateAsync(new Proposal
            {
                TenantId = owner.TenantId, UserId = owner.UserId, ConversationId = thread.Id, EmployeeId = thread.EmployeeId, ExecutiveId = thread.EmployeeId, ToolName = "cancel_mission",
                ArgumentsText = JsonHelper.Serialize(new { missionId = mission.Id }), SummaryText = "Cancel it", BasisKind = ProposalBasisEnum.BranchHead, BasisReference = mission.Id, BasisValue = "aaaa"
            });
            mission.CommitHash = "bbbb";
            await db.Missions.UpdateAsync(mission);
            HttpResponseMessage answered = await AnswerAsync(person, pending.Id, new { Option = "approve" });
            AssertEqual(HttpStatusCode.Conflict, answered.StatusCode);
            AssertContains("Stale", await answered.Content.ReadAsStringAsync());
            AssertEqual(ProposalStatusEnum.Stale, (await db.Proposals.ReadAsync(owner.TenantId, pending.Id))!.Status);
            AssertEqual(MissionStatusEnum.Pending, (await db.Missions.ReadAsync(mission.Id))!.Status, "nothing ran");

            Proposal unknown = await db.Proposals.CreateAsync(new Proposal { TenantId = owner.TenantId, UserId = owner.UserId, ConversationId = thread.Id, EmployeeId = thread.EmployeeId, ExecutiveId = thread.EmployeeId, ToolName = "run_ask_quick_action", SummaryText = "Old" });
            AssertEqual(HttpStatusCode.Conflict, (await AnswerAsync(person, unknown.Id, new { Option = "approve" })).StatusCode, "a tool that no longer exists");
            AssertEqual(ProposalStatusEnum.Stale, (await db.Proposals.ReadAsync(owner.TenantId, unknown.Id))!.Status);
        }

        private static async Task RunsNeverAnswerAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actruns");
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "actother");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient outside = stranger.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            Proposal pending = await RememberAsync(fx, owner, thread.Id);
            using (McpToolClient turn = await TurnAsync(fx, owner, thread.Id))
            {
                foreach (string option in new[] { "approve", "approve_and_allow", "deny" })
                    AssertForbidden(await turn.CallToolResultAsync("answer_inbox_item", JsonHelper.Serialize(new { itemId = pending.Id, option = option })), option);
                AssertForbidden(await turn.CallToolResultAsync("approve_proposal", JsonHelper.Serialize(new { proposalId = pending.Id })), "approve_proposal");
                AssertForbidden(await turn.CallToolResultAsync("deny_proposal", JsonHelper.Serialize(new { proposalId = pending.Id })), "deny_proposal");
                AssertForbidden(await turn.CallToolResultAsync("snooze_inbox_item", JsonHelper.Serialize(new { itemId = pending.Id, minutes = 5 })), "snooze");
                McpToolCallResult explained = await turn.CallToolResultAsync("explain_proposal", JsonHelper.Serialize(new { proposalId = pending.Id, reason = "So the next run knows" }));
                AssertFalse(explained.IsError, explained.Text);
            }

            AssertEqual(HttpStatusCode.NotFound, (await outside.GetAsync("/api/v1/inbox/" + pending.Id)).StatusCode);
            foreach (string option in new[] { "approve", "deny" }) AssertEqual(HttpStatusCode.NotFound, (await AnswerAsync(outside, pending.Id, new { Option = option })).StatusCode, option);
            AssertEqual(HttpStatusCode.NotFound, (await outside.PostAsync("/api/v1/inbox/" + pending.Id + "/snooze", JsonHelper.ToJsonContent(new { Minutes = 5 }))).StatusCode);
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Proposal stored = (await db.Proposals.ReadAsync(owner.TenantId, pending.Id))!;
            AssertEqual(ProposalStatusEnum.Pending, stored.Status);
            AssertEqual("So the next run knows", stored.ReasonText);
        }

        private static async Task CheckedAgainAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actagain");
            E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "actforeign");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient foreign = other.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            Vessel theirs = await VesselAsync(foreign);
            using McpToolClient turn = await TurnAsync(fx, owner, thread.Id);
            AssertContains("Proposed as", await turn.CallToolAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = theirs.Id, modelContext = "taken over" })));
            Proposal pending = await PendingAsync(fx, owner, thread.Id);
            InboxAnswer answer = await JsonHelper.DeserializeAsync<InboxAnswer>(await OkAsync(AnswerAsync(person, pending.Id, new { Option = "approve" })));
            AssertEqual(ProposalStatusEnum.Failed, answer.Proposal!.Status, "the approver does not reach it either");
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            AssertFalse(((await db.Vessels.ReadAsync(theirs.Id))!.ModelContext ?? "").Contains("taken over", StringComparison.Ordinal));
        }

        private static async Task NoAutoApproveAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "actauto");
            using HttpClient person = owner.CreateSessionClient(fx);
            Conversation thread = await ThreadAsync(person);
            foreach (HttpResponseMessage response in new[]
            {
                await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { AutoApprove = true })),
                await person.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { AutoApprove = true }))
            })
            {
                string body = await response.Content.ReadAsStringAsync();
                AssertFalse(response.IsSuccessStatusCode, body);
                AssertContains("/authority", body, "what replaced it");
            }
        }

        private static async Task StandingOrderAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "sordadmin");
            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "sordmember", false, admin.TenantId);
            using HttpClient adminPerson = admin.CreateSessionClient(fx);
            using HttpClient memberPerson = member.CreateSessionClient(fx);
            Vessel vessel = await VesselAsync(adminPerson);
            Conversation thread = await ThreadAsync(memberPerson);
            HttpResponseMessage granted = await adminPerson.PostAsync("/api/v1/employees/" + thread.EmployeeId + "/authority", JsonHelper.ToJsonContent(new { Kind = "Dispatch", Scopes = new[] { new { Kind = "Vessel", Value = "*" } } }));
            AssertEqual(HttpStatusCode.Created, granted.StatusCode, await granted.Content.ReadAsStringAsync());

            // The member sets an order that dispatches to a vessel only the admin may dispatch to.
            StandingOrder memberOrder = await JsonHelper.DeserializeAsync<StandingOrder>(await OkAsync(memberPerson.PostAsync("/api/v1/standing-orders", JsonHelper.ToJsonContent(new
            {
                EmployeeId = thread.EmployeeId, Objective = "Rebuild the cache", Action = "Dispatch", VesselId = vessel.Id, MinIntervalMinutes = 60
            }))));
            AssertEqual(member.UserId, memberOrder.RequestedByUserId, "it acts for the member");
            Wake refused = await WakeAndWaitAsync(memberPerson, memberOrder.Id);
            AssertEqual(WakeOutcomeEnum.Failed, refused.Outcome, refused.Summary);
            AssertNull(refused.VoyageId, "nothing was dispatched for the member");

            StandingOrder adminOrder = await JsonHelper.DeserializeAsync<StandingOrder>(await OkAsync(adminPerson.PostAsync("/api/v1/standing-orders", JsonHelper.ToJsonContent(new
            {
                EmployeeId = thread.EmployeeId, Objective = "Rebuild the cache", Action = "Dispatch", VesselId = vessel.Id, MinIntervalMinutes = 60
            }))));
            Wake acted = await WakeAndWaitAsync(adminPerson, adminOrder.Id);
            AssertEqual(WakeOutcomeEnum.Acted, acted.Outcome, acted.Summary);
            AssertNotNull(acted.VoyageId, "dispatched for the admin");
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            Voyage voyage = (await db.Voyages.ReadAsync(acted.VoyageId!))!;
            Lineage lineage = (await db.Lineages.ReadAsync(voyage.LineageId!))!;
            AssertEqual(LineageRootKindEnum.Schedule, lineage.RootKind, "the work's lineage starts at the order");
            AssertEqual(adminOrder.Id, lineage.RootReference);
        }

        private static async Task<Wake> WakeAndWaitAsync(HttpClient person, string orderId)
        {
            Wake wake = await JsonHelper.DeserializeAsync<Wake>(await OkAsync(person.PostAsync("/api/v1/standing-orders/" + orderId + "/wake", JsonHelper.ToJsonContent(new { Reason = "now" }))));
            DateTime until = DateTime.UtcNow.AddSeconds(30);
            while (wake.State != WakeStateEnum.Ended && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
                wake = await JsonHelper.DeserializeAsync<Wake>(await OkAsync(person.GetAsync("/api/v1/wakes/" + wake.Id)));
            }

            AssertEqual(WakeStateEnum.Ended, wake.State, "the wake ends");
            return wake;
        }

        private static async Task<Vessel> VesselAsync(HttpClient person)
        {
            return await JsonHelper.DeserializeAsync<Vessel>(await person.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "act-" + Guid.NewGuid().ToString("N").Substring(0, 8), RepoUrl = "https://example.invalid/act.git" })));
        }

        private static async Task<Conversation> ThreadAsync(HttpClient person)
        {
            Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await OkAsync(person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { }))));
            AssertNotNull(thread.EmployeeId, "an executive answers");
            return thread;
        }

        private static async Task<McpToolClient> TurnAsync(E2EServerFixture fx, E2ETenantUser owner, string conversationId)
        {
            McpToolClient client = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForThreadAsync(fx, owner, conversationId));
            await client.InitializeAsync();
            return client;
        }

        private static Task<string> DispatchAsync(McpToolClient client, string vesselId)
        {
            return client.CallToolAsync("dispatch", JsonHelper.Serialize(new { title = "act", vesselId = vesselId, missions = new[] { new { title = "one", description = "do one thing" } } }));
        }

        // An act every member of a tenant may do, that no authority kind covers.
        private static async Task<Proposal> RememberAsync(E2EServerFixture fx, E2ETenantUser owner, string conversationId)
        {
            using McpToolClient turn = await TurnAsync(fx, owner, conversationId);
            AssertContains("Proposed as", await turn.CallToolAsync("create_memory", JsonHelper.Serialize(new { topic = "note", content = "a fact " + Guid.NewGuid().ToString("N") })));
            return await PendingAsync(fx, owner, conversationId);
        }

        private static async Task<Proposal> PendingAsync(E2EServerFixture fx, E2ETenantUser owner, string conversationId)
        {
            using DatabaseDriver db = await OpenDatabaseAsync(fx);
            return (await db.Proposals.EnumerateByConversationAsync(owner.TenantId, conversationId, ProposalStatusEnum.Pending)).Single();
        }

        private static async Task<List<InboxItem>> InboxAsync(HttpClient person)
        {
            return (await JsonHelper.DeserializeAsync<EnumerationResult<InboxItem>>(await OkAsync(person.PostAsync("/api/v1/inbox/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 1000 }))))).Objects;
        }

        private static Task<HttpResponseMessage> AnswerAsync(HttpClient client, string itemId, object answer)
        {
            return client.PostAsync("/api/v1/inbox/" + itemId + "/answer", JsonHelper.ToJsonContent(answer));
        }

        private static async Task<HttpResponseMessage> OkAsync(Task<HttpResponseMessage> sent)
        {
            HttpResponseMessage response = await sent;
            AssertTrue(response.IsSuccessStatusCode, (int)response.StatusCode + ": " + await response.Content.ReadAsStringAsync());
            return response;
        }

        private static void AssertForbidden(McpToolCallResult result, string context)
        {
            AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(result).ErrorCode, context + ": " + result.Text);
        }

        private static async Task<DatabaseDriver> OpenDatabaseAsync(E2EServerFixture fx)
        {
            LoggingModule quiet = LocalLogging.Create();
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            await db.InitializeAsync();
            return db;
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
