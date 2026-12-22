namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// End-to-end coverage of the conversation REST API through the real server: owner scoping (another user's or
    /// tenant's thread is 404), update semantics, messages, quick actions executed through the real MCP tool handlers,
    /// work tracking with embedded snapshots, and owner-only delivery of ask.* WebSocket events.
    /// </summary>
    public sealed class ConversationsApiSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.Conversations";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("crud_and_owner_scoping", "Threads are private: another user's or tenant's thread is 404", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "alice").ConfigureAwait(false);
                E2ETenantUser bob = await E2ETenantUser.CreateAsync(fx.AuthClient, "bob", true, alice.TenantId).ConfigureAwait(false);
                E2ETenantUser carol = await E2ETenantUser.CreateAsync(fx.AuthClient, "carol").ConfigureAwait(false);
                using HttpClient a = alice.CreateClient(fx.BaseUrl);
                using HttpClient b = bob.CreateClient(fx.BaseUrl);
                using HttpClient c = carol.CreateClient(fx.BaseUrl);

                HttpResponseMessage created = await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, created);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(created).ConfigureAwait(false);
                AssertEqual("New conversation", thread.Title);

                AssertStatusCode(HttpStatusCode.OK, await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
                foreach (HttpClient stranger in new[] { b, c, fx.AuthClient })
                {
                    AssertStatusCode(HttpStatusCode.NotFound, await stranger.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
                    AssertStatusCode(HttpStatusCode.NotFound, await stranger.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { Title = "x" })).ConfigureAwait(false));
                    AssertStatusCode(HttpStatusCode.NotFound, await stranger.PostAsync("/api/v1/conversations/" + thread.Id + "/messages/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
                    AssertStatusCode(HttpStatusCode.NotFound, await stranger.PostAsync("/api/v1/conversations/" + thread.Id + "/actions", JsonHelper.ToJsonContent(new { ToolName = "status" })).ConfigureAwait(false));
                    AssertStatusCode(HttpStatusCode.NotFound, await stranger.DeleteAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
                    EnumerationResult<Conversation> theirs = await JsonHelper.DeserializeAsync<EnumerationResult<Conversation>>(await stranger.PostAsync("/api/v1/conversations/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                    AssertFalse(theirs.Objects.Any(t => t.Id == thread.Id), "not listed for others");
                }

                EnumerationResult<Conversation> mine = await JsonHelper.DeserializeAsync<EnumerationResult<Conversation>>(await a.PostAsync("/api/v1/conversations/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 10 })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertTrue(mine.Objects.Any(t => t.Id == thread.Id), "listed for the owner");

                AssertStatusCode(HttpStatusCode.Unauthorized, await new HttpClient { BaseAddress = new Uri(fx.BaseUrl) }.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.NoContent, await a.DeleteAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("bulk_delete_owner_scoped", "POST /api/v1/conversations/delete/multiple deletes the caller's threads and skips another user's or an unknown ID with a reason", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "bulkdel").ConfigureAwait(false);
                E2ETenantUser bob = await E2ETenantUser.CreateAsync(fx.AuthClient, "bulkdelb", true, alice.TenantId).ConfigureAwait(false);
                using HttpClient a = alice.CreateClient(fx.BaseUrl);
                using HttpClient b = bob.CreateClient(fx.BaseUrl);

                Conversation first = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { Title = "bulk one" })).ConfigureAwait(false)).ConfigureAwait(false);
                Conversation second = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { Title = "bulk two" })).ConfigureAwait(false)).ConfigureAwait(false);
                Conversation theirs = await JsonHelper.DeserializeAsync<Conversation>(await b.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { Title = "bob private" })).ConfigureAwait(false)).ConfigureAwait(false);

                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/conversations/delete/multiple", JsonHelper.ToJsonContent(new { Ids = Array.Empty<string>() })).ConfigureAwait(false));
                ConversationDeleteMultipleResult empty = await JsonHelper.DeserializeAsync<ConversationDeleteMultipleResult>(
                    await a.PostAsync("/api/v1/conversations/delete/multiple", JsonHelper.ToJsonContent(new { Ids = new[] { "" } })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(0, empty.Deleted, "an empty ID deletes nothing");
                AssertTrue(empty.Skipped.Any(s => s.Id == "" && s.Reason == "Empty ID"), "an empty ID is skipped with its reason");
                AssertTrue(empty.Status == DeleteMultipleStatusEnum.NoneDeleted, "nothing deleted status: " + empty.Status);

                HttpResponseMessage response = await a.PostAsync(
                    "/api/v1/conversations/delete/multiple",
                    JsonHelper.ToJsonContent(new { Ids = new[] { first.Id, theirs.Id, "ath_missing" } })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, response);
                ConversationDeleteMultipleResult result = await JsonHelper.DeserializeAsync<ConversationDeleteMultipleResult>(response).ConfigureAwait(false);
                AssertEqual(1, result.Deleted, "one of the caller's threads deleted");
                AssertTrue(result.DeletedIds.SequenceEqual(new[] { first.Id }), "the response names the deleted ID: " + String.Join(",", result.DeletedIds));
                AssertEqual(2, result.Skipped.Count, "the stranger's and the unknown ID are skipped");
                AssertTrue(result.Skipped.Any(s => s.Id == theirs.Id && s.Reason == "Not found"), "another user's thread is skipped as not found");
                AssertTrue(result.Skipped.Any(s => s.Id == "ath_missing" && s.Reason == "Not found"), "the unknown ID is skipped as not found");
                AssertTrue(result.Status == DeleteMultipleStatusEnum.PartiallyDeleted, "partial delete status: " + result.Status);

                AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/conversations/" + first.Id).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.OK, await b.GetAsync("/api/v1/conversations/" + theirs.Id).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.OK, await a.GetAsync("/api/v1/conversations/" + second.Id).ConfigureAwait(false));

                ConversationDeleteMultipleResult all = await JsonHelper.DeserializeAsync<ConversationDeleteMultipleResult>(
                    await a.PostAsync("/api/v1/conversations/delete/multiple", JsonHelper.ToJsonContent(new { Ids = new[] { second.Id } })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(1, all.Deleted, "the second thread deleted");
                AssertEqual(0, all.Skipped.Count, "nothing skipped");
                AssertTrue(all.Status == DeleteMultipleStatusEnum.Deleted, "clean delete status: " + all.Status);
                AssertStatusCode(HttpStatusCode.NotFound, await a.GetAsync("/api/v1/conversations/" + second.Id).ConfigureAwait(false));

                AssertStatusCode(HttpStatusCode.Unauthorized, await new HttpClient { BaseAddress = new Uri(fx.BaseUrl) }.PostAsync("/api/v1/conversations/delete/multiple", JsonHelper.ToJsonContent(new { Ids = new[] { theirs.Id } })).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.OK, await b.GetAsync("/api/v1/conversations/" + theirs.Id).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("update_semantics", "PUT changes only sent fields; CaptainId null clears the captain", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "upd").ConfigureAwait(false);
                using HttpClient a = alice.CreateClient(fx.BaseUrl);
                HttpResponseMessage captainResp = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "ask-e2e-captain", Runtime = "ClaudeCode" })).ConfigureAwait(false);
                captainResp.EnsureSuccessStatusCode();
                Captain captain = await JsonHelper.DeserializeAsync<Captain>(captainResp).ConfigureAwait(false);

                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { CaptainId = captain.Id })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(captain.Id, thread.CaptainId);

                Conversation renamed = await JsonHelper.DeserializeAsync<Conversation>(await a.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { Title = "Renamed", Pinned = true })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("Renamed", renamed.Title);
                AssertTrue(renamed.Pinned, "pinned");
                AssertEqual(captain.Id, renamed.CaptainId, "absent captain kept");

                HttpResponseMessage cleared = await a.PutAsync("/api/v1/conversations/" + thread.Id, new StringContent("{\"CaptainId\":null}", System.Text.Encoding.UTF8, "application/json")).ConfigureAwait(false);
                Conversation clearedThread = await JsonHelper.DeserializeAsync<Conversation>(cleared).ConfigureAwait(false);
                AssertNull(clearedThread.CaptainId, "explicit null clears");
                AssertEqual("Renamed", clearedThread.Title, "title kept");

                AssertStatusCode(HttpStatusCode.BadRequest, await a.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { CaptainId = "cpt_missing" })).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("harbor_and_working_directory", "HarborId must be a Harbor in the caller's tenant; HarborId and WorkingDirectory are kept when null and cleared when empty", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "askloc").ConfigureAwait(false);
                E2ETenantUser carol = await E2ETenantUser.CreateAsync(fx.AuthClient, "asklocc").ConfigureAwait(false);
                using HttpClient a = alice.CreateClient(fx.BaseUrl);
                using HttpClient c = carol.CreateClient(fx.BaseUrl);

                HttpResponseMessage ownResp = await a.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "alice-laptop" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, ownResp);
                Harbor own = await JsonHelper.DeserializeAsync<Harbor>(ownResp).ConfigureAwait(false);
                HttpResponseMessage foreignResp = await c.PostAsync("/api/v1/harbors", JsonHelper.ToJsonContent(new { Name = "carol-laptop" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, foreignResp);
                Harbor foreign = await JsonHelper.DeserializeAsync<Harbor>(foreignResp).ConfigureAwait(false);

                // Create: a Harbor in another tenant or an unknown one is 400; the folder is trimmed.
                HttpResponseMessage rejected = await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { HarborId = foreign.Id })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.BadRequest, rejected);
                AssertContains("Harbor not found", await rejected.Content.ReadAsStringAsync().ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { HarborId = "hbr_missing" })).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { WorkingDirectory = "/" + new string('x', 1024) })).ConfigureAwait(false));

                HttpResponseMessage created = await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { HarborId = own.Id, WorkingDirectory = "  ~/Code  " })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, created);
                string createdJson = await created.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertContains("\"HarborId\":\"" + own.Id + "\"", createdJson, "HarborId on the response");
                AssertContains("\"WorkingDirectory\":\"~/Code\"", createdJson, "trimmed WorkingDirectory on the response");
                Conversation thread = System.Text.Json.JsonSerializer.Deserialize<Conversation>(createdJson, JsonHelper.Options)!;
                AssertEqual(own.Id, thread.HarborId);
                AssertEqual("~/Code", thread.WorkingDirectory);

                // Update: null or absent keeps both.
                Conversation renamed = await JsonHelper.DeserializeAsync<Conversation>(await a.PutAsync("/api/v1/conversations/" + thread.Id, new StringContent("{\"Title\":\"Here\",\"HarborId\":null,\"WorkingDirectory\":null}", System.Text.Encoding.UTF8, "application/json")).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("Here", renamed.Title);
                AssertEqual(own.Id, renamed.HarborId, "null HarborId keeps it");
                AssertEqual("~/Code", renamed.WorkingDirectory, "null WorkingDirectory keeps it");

                // Update: an invalid Harbor is 400 and changes nothing.
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { HarborId = foreign.Id })).ConfigureAwait(false));
                ConversationDetail afterReject = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(own.Id, afterReject.Conversation.HarborId, "rejected update kept the Harbor");

                Conversation moved = await JsonHelper.DeserializeAsync<Conversation>(await a.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { WorkingDirectory = "/srv/projects" })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("/srv/projects", moved.WorkingDirectory);
                AssertEqual(own.Id, moved.HarborId, "absent HarborId keeps it");

                // Update: empty or whitespace clears.
                Conversation cleared = await JsonHelper.DeserializeAsync<Conversation>(await a.PutAsync("/api/v1/conversations/" + thread.Id, JsonHelper.ToJsonContent(new { HarborId = "", WorkingDirectory = "   " })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertNull(cleared.HarborId, "empty HarborId clears it");
                AssertNull(cleared.WorkingDirectory, "whitespace WorkingDirectory clears it");
                AssertEqual("Here", cleared.Title, "title kept");
            }));

            cases.Add(CaseAsync("messages_and_quick_action_events_owner_only", "Messages and quick actions work, and ask.* events reach only the owner's sockets", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                StubCaptainRuntime.Install(fx.Server, new StubCaptainBehavior());
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "evta").ConfigureAwait(false);
                E2ETenantUser bob = await E2ETenantUser.CreateAsync(fx.AuthClient, "evtb", true, alice.TenantId).ConfigureAwait(false);
                E2ETenantUser carol = await E2ETenantUser.CreateAsync(fx.AuthClient, "evtc").ConfigureAwait(false);
                using HttpClient a = alice.CreateSessionClient(fx);

                using WebSocketTestClient aliceSocket = await WebSocketTestClient.ConnectAsync(fx.RestPort, alice.BearerToken).ConfigureAwait(false);
                using WebSocketTestClient bobSocket = await WebSocketTestClient.ConnectAsync(fx.RestPort, bob.BearerToken).ConfigureAwait(false);
                using WebSocketTestClient carolSocket = await WebSocketTestClient.ConnectAsync(fx.RestPort, carol.BearerToken).ConfigureAwait(false);
                using WebSocketTestClient adminSocket = await WebSocketTestClient.ConnectAsync(fx.RestPort, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false);
                foreach (WebSocketTestClient s in new[] { aliceSocket, bobSocket, carolSocket })
                {
                    await s.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe" }).ConfigureAwait(false);
                    AssertNotNull(await s.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "subscribed");
                }

                await adminSocket.SendAsync(new Dictionary<string, object> { ["Route"] = "subscribe", ["AllTenants"] = true }).ConfigureAwait(false);
                AssertNotNull(await adminSocket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "status.snapshot")).ConfigureAwait(false), "admin subscribed to all tenants");

                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);

                HttpResponseMessage sent = await a.PostAsync("/api/v1/conversations/" + thread.Id + "/messages", JsonHelper.ToJsonContent(new { Content = "What is the status of the fleet today?" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Accepted, sent);
                ConversationMessageSendResponse accepted = await JsonHelper.DeserializeAsync<ConversationMessageSendResponse>(sent).ConfigureAwait(false);
                AssertNotNull(accepted.MessageId, "message id");
                AssertNotNull(accepted.TurnId, "a turn was started for it");
                AssertNull(accepted.QueuePosition, "so it has no place in the queue");
                ConversationDetail? waits = null;
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () =>
                {
                    waits = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                    return waits.ActiveTurn?.WaitReason == MissionAssignmentBlockerReasonEnum.NoEligibleCaptain;
                }, 30000).ConfigureAwait(false), "the tenant has no captain, so the turn waits and says why");
                AssertEqual(accepted.MessageId, waits!.Queue.Single().MessageId, "the message shows as waiting");
                AssertNotNull(await aliceSocket.WaitForAsync(m => E2eWebSocketFrame.IsType(m, "employee.inbox.changed") && m.Contains("NoEligibleCaptain", StringComparison.Ordinal) && m.Contains(accepted.MessageId, StringComparison.Ordinal)).ConfigureAwait(false), "owner gets employee.inbox.changed");
                ConversationMessageSendResponse behind = await JsonHelper.DeserializeAsync<ConversationMessageSendResponse>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/messages", JsonHelper.ToJsonContent(new { Content = "And of the captains?" })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertNull(behind.TurnId, "the second message waits for the next turn");
                AssertEqual(2, behind.QueuePosition ?? 0, "behind the one that waits already");

                HttpResponseMessage action = await a.PostAsync("/api/v1/conversations/" + thread.Id + "/actions", JsonHelper.ToJsonContent(new { ToolName = "status", Arguments = new { } })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, action);
                Proposal proposal = await JsonHelper.DeserializeAsync<Proposal>(action).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, proposal.Status);
                AssertEqual(ProposalSourceEnum.QuickAction, proposal.Source);
                AssertEqual(System.Text.Json.JsonTokenType.Number, JsonShape.TopLevelProperty(proposal.ResultText ?? "", "ActiveVoyages")?.ValueToken, "real status handler result (ArmadaStatus.ActiveVoyages)");
                AssertEqual(System.Text.Json.JsonTokenType.Number, JsonShape.TopLevelProperty(proposal.ResultText ?? "", "TotalCaptains")?.ValueToken, "real status handler result (ArmadaStatus.TotalCaptains)");

                AssertNotNull(await aliceSocket.WaitForAsync(m => E2eWebSocketEventFrame.ParseOfType(m, "proposal.changed")?.Data?.Proposal?.Id == proposal.Id).ConfigureAwait(false), "owner gets proposal.changed");
                AssertNotNull(await aliceSocket.WaitForAsync(m => E2eWebSocketEventFrame.ParseOfType(m, "conversation.message")?.Data?.ConversationId == thread.Id).ConfigureAwait(false), "owner gets conversation.message");
                AssertNotNull(await aliceSocket.WaitForAsync(m => E2eWebSocketEventFrame.ParseOfType(m, "conversation.changed")?.Data?.ConversationId == thread.Id).ConfigureAwait(false), "owner gets conversation.changed");
                await Task.Delay(500).ConfigureAwait(false);
                // Leak check: an ask.* frame of any kind, or any frame that carries the conversation id.
                Func<string, bool> leaked = m => (E2eWebSocketFrame.Parse(m)?.Type ?? "").StartsWith("ask.", StringComparison.Ordinal) || m.Contains(thread.Id, StringComparison.Ordinal);
                AssertFalse(bobSocket.Received().Any(leaked), "another user of the same tenant gets no ask.* events");
                AssertFalse(carolSocket.Received().Any(leaked), "another tenant gets no ask.* events");
                AssertFalse(adminSocket.Received().Any(leaked), "an all-tenants admin gets no ask.* events either");

                ConversationMessagePage page = await JsonHelper.DeserializeAsync<ConversationMessagePage>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/messages/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 1 })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(1, page.Messages.Count, "page size");
                AssertTrue(page.HasMore, "older message exists");
                AssertEqual(ConversationMessageKindEnum.ActionResult, page.Messages[0].Kind, "newest is the action result");
                AssertEqual(proposal.Id, page.Messages[0].Proposal!.Id, "embedded proposal");

                ConversationDetail detail = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("What is the status of the fleet today?", detail.Conversation.Title, "auto title");
                AssertEqual(1, detail.Conversation.UnreadCount, "action result unread");
                Conversation read = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/read", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(0, read.UnreadCount, "marked read");

                AssertStatusCode(HttpStatusCode.NotFound, await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/aap_missing/approve", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.Conflict, await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + proposal.Id + "/approve", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.OK, await a.PostAsync("/api/v1/conversations/" + thread.Id + "/cancel", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false));
                AssertStatusCode(HttpStatusCode.BadRequest, await a.PostAsync("/api/v1/conversations/" + thread.Id + "/actions", JsonHelper.ToJsonContent(new { ToolName = "no_such_tool" })).ConfigureAwait(false));
            }));

            cases.Add(CaseAsync("dispatch_quick_action_tracks_voyage", "/dispatch runs the real dispatch handler and the voyage is tracked with a live snapshot", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "disp").ConfigureAwait(false);
                using HttpClient a = alice.CreateClient(fx.BaseUrl);
                using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(fx.RestPort, alice.BearerToken).ConfigureAwait(false);

                HttpResponseMessage vesselResp = await a.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "ask-dispatch-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = TestRepoHelper.GetLocalBareRepoUrl() })).ConfigureAwait(false);
                vesselResp.EnsureSuccessStatusCode();
                Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(vesselResp).ConfigureAwait(false);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);

                HttpResponseMessage action = await a.PostAsync("/api/v1/conversations/" + thread.Id + "/actions", JsonHelper.ToJsonContent(new
                {
                    ToolName = "dispatch",
                    Arguments = new { title = "Ask dispatch", vesselId = vessel.Id, missions = new[] { new { title = "Add a README line", description = "Append one line." } } }
                })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, action);
                Proposal proposal = await JsonHelper.DeserializeAsync<Proposal>(action).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, proposal.Status, proposal.ErrorText ?? "");

                ConversationDetail detail = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(1L, detail.TrackedWorkCount, "one tracked item counted");
                EnumerationResult<TrackedWork> workPage = await JsonHelper.DeserializeAsync<EnumerationResult<TrackedWork>>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/work/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                TrackedWork work = workPage.Objects.Single();
                AssertEqual(TrackedEntityTypeEnum.Voyage, work.EntityType);
                AssertNotNull(work.Snapshot, "snapshot embedded");
                AssertEqual("Ask dispatch", work.Snapshot!.Title);
                AssertEqual(1, work.Snapshot.TotalCount, "one mission");
                AssertEqual(1, work.Snapshot.MissionCount, "one mission row");
                EnumerationResult<TrackedWorkMissionSnapshot> missionRows = await JsonHelper.DeserializeAsync<EnumerationResult<TrackedWorkMissionSnapshot>>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/work/" + work.Id + "/missions/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("Add a README line", missionRows.Objects.Single().Title);

                AssertStatusCode(HttpStatusCode.OK, await a.GetAsync("/api/v1/voyages/" + work.EntityId).ConfigureAwait(false), "the voyage is visible in the caller's tenant");

                AssertNotNull(await socket.WaitForAsync(m => E2eWebSocketEventFrame.ParseOfType(m, "conversation.work")?.Data?.TrackedWorkId == work.Id).ConfigureAwait(false), "conversation.work delivered");
                TrackedWorkSnapshot snapshot = await JsonHelper.DeserializeAsync<TrackedWorkSnapshot>(await a.GetAsync("/api/v1/conversations/" + thread.Id + "/work/" + work.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(work.EntityId, snapshot.EntityId);

                // Cancel the voyage so this suite leaves nothing pending.
                await a.DeleteAsync("/api/v1/voyages/" + work.EntityId).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("mcp_tools_manage_threads", "MCP tools list, read, create, update, message, and delete the caller's own conversations, and never another user's", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "askmcp").ConfigureAwait(false);
                E2ETenantUser bob = await E2ETenantUser.CreateAsync(fx.AuthClient, "askmcpbob", true, alice.TenantId).ConfigureAwait(false);
                string aliceToken = alice.BearerToken;
                string bobToken = bob.BearerToken;

                using (Armada.Runtimes.Mcp.McpToolClient mcp = alice.CreateMcpClient(fx))
                using (Armada.Runtimes.Mcp.McpToolClient other = bob.CreateMcpClient(fx))
                {
                    await mcp.InitializeAsync().ConfigureAwait(false);
                    await other.InitializeAsync().ConfigureAwait(false);

                    Conversation first = JsonHelper.Deserialize<Conversation>(await mcp.CallToolAsync("create_conversation", "{\"title\":\"Over MCP\"}").ConfigureAwait(false));
                    Conversation second = JsonHelper.Deserialize<Conversation>(await mcp.CallToolAsync("create_conversation", "{}").ConfigureAwait(false));
                    AssertEqual("Over MCP", first.Title);

                    EnumerationResult<Conversation> listed = JsonHelper.Deserialize<EnumerationResult<Conversation>>(await mcp.CallToolAsync("enumerate", "{\"entityType\":\"conversations\",\"maxResults\":50}").ConfigureAwait(false));
                    AssertTrue(listed.Objects.Any(t => t.Id == first.Id) && listed.Objects.Any(t => t.Id == second.Id), "both listed for the owner");

                    Conversation renamed = JsonHelper.Deserialize<Conversation>(await mcp.CallToolAsync("update_conversation", "{\"conversationId\":\"" + first.Id + "\",\"title\":\"Renamed\",\"pinned\":true}").ConfigureAwait(false));
                    AssertEqual("Renamed", renamed.Title);
                    AssertTrue(renamed.Pinned, "pinned");

                    string detail = await mcp.CallToolAsync("get_conversation", "{\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertTrue(detail.Contains(first.Id, StringComparison.Ordinal), "detail for the owner");
                    string messages = await mcp.CallToolAsync("enumerate", "{\"entityType\":\"conversation_messages\",\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertFalse(messages.Contains("NotFound", StringComparison.Ordinal), "messages readable: " + messages);

                    string stranger = await other.CallToolAsync("get_conversation", "{\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertTrue(stranger.Contains("NotFound", StringComparison.Ordinal), "another user cannot read it: " + stranger);
                    string strangerDelete = await other.CallToolAsync("delete_conversation", "{\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertTrue(strangerDelete.Contains("NotFound", StringComparison.Ordinal), "another user cannot delete it: " + strangerDelete);

                    string deleted = await mcp.CallToolAsync("delete_conversation", "{\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertTrue(deleted.Contains("Deleted", StringComparison.Ordinal), "deleted: " + deleted);
                    string gone = await mcp.CallToolAsync("get_conversation", "{\"conversationId\":\"" + first.Id + "\"}").ConfigureAwait(false);
                    AssertTrue(gone.Contains("NotFound", StringComparison.Ordinal), "gone after delete");
                }
            }));

            cases.Add(CaseAsync("thread_scoped_mcp_token_gates_tools", "A turn's run token is MCP-only and turns state-changing calls into proposals", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser alice = await E2ETenantUser.CreateAsync(fx.AuthClient, "mcpgate").ConfigureAwait(false);
                using HttpClient a = alice.CreateSessionClient(fx);
                HttpResponseMessage vesselResp = await a.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "ask-gate-" + Guid.NewGuid().ToString("N").Substring(0, 6), RepoUrl = TestRepoHelper.GetLocalBareRepoUrl() })).ConfigureAwait(false);
                vesselResp.EnsureSuccessStatusCode();
                Vessel vessel = await JsonHelper.DeserializeAsync<Vessel>(vesselResp).ConfigureAwait(false);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await a.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);

                string threadToken = await RunTokenFixture.ForThreadAsync(fx, alice, thread.Id).ConfigureAwait(false);
                string plainToken = alice.BearerToken;

                using (HttpClient plain = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) })
                using (HttpClient scoped = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) })
                {
                    plain.DefaultRequestHeaders.Add("X-Token", plainToken);
                    scoped.DefaultRequestHeaders.Add("X-Token", threadToken);
                    AssertStatusCode(HttpStatusCode.OK, await plain.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false), "a normal session token works on REST");
                    AssertStatusCode(HttpStatusCode.Unauthorized, await scoped.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false), "a turn's run token is refused on REST");
                }

                bool wsAccepted;
                try
                {
                    using (WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(fx.RestPort, threadToken).ConfigureAwait(false)) { wsAccepted = true; }
                }
                catch (System.Net.WebSockets.WebSocketException) { wsAccepted = false; }
                AssertFalse(wsAccepted, "a turn's run token is refused on /ws");

                string proposed;
                using (Armada.Runtimes.Mcp.McpToolClient mcp = new Armada.Runtimes.Mcp.McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", threadToken))
                {
                    await mcp.InitializeAsync().ConfigureAwait(false);
                    string read = await mcp.CallToolAsync("enumerate", "{\"entityType\":\"vessel\",\"maxResults\":5}").ConfigureAwait(false);
                    EnumerationResult<Vessel> listed = JsonHelper.Deserialize<EnumerationResult<Vessel>>(read);
                    AssertTrue(listed.Objects.Any(v => v.Id == vessel.Id), "read-only tool runs as the user: " + read);

                    proposed = await mcp.CallToolAsync("dispatch", "{\"title\":\"Gated\",\"vesselId\":\"" + vessel.Id + "\",\"missions\":[{\"title\":\"m\",\"description\":\"d\"}]}").ConfigureAwait(false);
                }

                ConversationDetail detail = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(1L, detail.PendingProposalCount, "one pending proposal counted");
                EnumerationResult<Proposal> pendingPage = await JsonHelper.DeserializeAsync<EnumerationResult<Proposal>>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/enumerate", JsonHelper.ToJsonContent(new { Status = "Pending" })).ConfigureAwait(false)).ConfigureAwait(false);
                Proposal pending = pendingPage.Objects.Single();
                AssertEqual(String.Format(Armada.Server.Ask.AskActionService.ProposedResultFormat, pending.Id), proposed, "dispatch becomes this proposal (the tool replies with the proposal's own id)");
                AssertEqual("dispatch", pending.ToolName);
                AssertNull(pending.ExpiresUtc, "it waits until a person answers");
                AssertEqual(0L, detail.TrackedWorkCount, "nothing ran yet");

                // Two devices: this one read the proposal, then another one's edit changed what it asks for. Approving what
                // this device showed is refused on every path, nothing runs, and the proposal still waits.
                string seen = pending.ArgumentsBasis;
                AssertEqual(16, seen.Length, "the proposal carries the basis of its arguments");
                AssertEqual(seen, Proposal.ArgumentsBasisOf(pending.ToolName, pending.ArgumentsText), "the basis is the hash of the tool and its arguments");
                string changed = pending.ArgumentsText.Replace("\"Gated\"", "\"Gated, changed\"", StringComparison.Ordinal);
                AssertTrue(changed != pending.ArgumentsText, "the arguments name the title");
                AssertTrue(await fx.Server.Components.Database.Proposals.TryEditAsync(pending.TenantId!, pending.Id, changed, pending.SummaryText).ConfigureAwait(false), "the other device's edit is stored");
                HttpResponseMessage refused = await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + pending.Id + "/approve", JsonHelper.ToJsonContent(new { ArgumentsBasis = seen })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Conflict, refused, "approving what this device showed is refused");
                AssertContains("ProposalChanged", await refused.Content.ReadAsStringAsync().ConfigureAwait(false), "with its own code");
                HttpResponseMessage inboxRefused = await a.PostAsync("/api/v1/inbox/" + pending.Id + "/answer", JsonHelper.ToJsonContent(new { Option = "approve", ArgumentsBasis = seen })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Conflict, inboxRefused, "the same from Needs You");
                AssertContains("ProposalChanged", await inboxRefused.Content.ReadAsStringAsync().ConfigureAwait(false), "the same code from Needs You");
                Proposal waits = (await JsonHelper.DeserializeAsync<EnumerationResult<Proposal>>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/enumerate", JsonHelper.ToJsonContent(new { Status = "Pending" })).ConfigureAwait(false)).ConfigureAwait(false)).Objects.Single();
                AssertEqual(pending.Id, waits.Id, "the proposal still waits");
                AssertTrue(waits.ArgumentsBasis != seen, "with the basis of what it asks now");
                AssertEqual(0L, (await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false)).TrackedWorkCount, "nothing ran");

                HttpResponseMessage approved = await a.PostAsync("/api/v1/conversations/" + thread.Id + "/proposals/" + pending.Id + "/approve", JsonHelper.ToJsonContent(new { ArgumentsBasis = waits.ArgumentsBasis })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, approved);
                Proposal executed = await JsonHelper.DeserializeAsync<Proposal>(approved).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, executed.Status, executed.ErrorText ?? "");
                ConversationDetail after = await JsonHelper.DeserializeAsync<ConversationDetail>(await a.GetAsync("/api/v1/conversations/" + thread.Id).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(1L, after.TrackedWorkCount, "one item tracked after approval");
                EnumerationResult<TrackedWork> afterWork = await JsonHelper.DeserializeAsync<EnumerationResult<TrackedWork>>(await a.PostAsync("/api/v1/conversations/" + thread.Id + "/work/enumerate", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(TrackedEntityTypeEnum.Voyage, afterWork.Objects.Single().EntityType, "voyage tracked after approval");
                await a.DeleteAsync("/api/v1/voyages/" + afterWork.Objects.Single().EntityId).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("admin_reads_keep_caller_authorization", "Admin-level black box reads on the Ask allowlist (get_blackbox_retention: TenantAdmin, get_blackbox_storage: AdminOnly) run without a proposal but still check the conversation's owner's own authorization", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "askbbuser", false).ConfigureAwait(false);
                E2ETenantUser tenantAdmin = await E2ETenantUser.CreateAsync(fx.AuthClient, "askbbadmin", true, member.TenantId).ConfigureAwait(false);
                foreach (string tool in new[] { "get_blackbox_retention", "get_blackbox_storage" })
                    AssertTrue(AskToolPolicy.IsReadOnly(tool), tool + " is on the read-only allowlist");

                async Task<string> ThreadCallAsync(E2ETenantUser user, string tool)
                {
                    string conversationId;
                    using (Armada.Runtimes.Mcp.McpToolClient plain = user.CreateMcpClient(fx))
                    {
                        await plain.InitializeAsync().ConfigureAwait(false);
                        conversationId = JsonHelper.Deserialize<Conversation>(await plain.CallToolAsync("create_conversation", "{}").ConfigureAwait(false)).Id;
                    }

                    string threadToken = await RunTokenFixture.ForThreadAsync(fx, user, conversationId).ConfigureAwait(false);
                    using (Armada.Runtimes.Mcp.McpToolClient thread = new Armada.Runtimes.Mcp.McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", threadToken))
                    {
                        await thread.InitializeAsync().ConfigureAwait(false);
                        return await thread.CallToolAsync(tool, "{}").ConfigureAwait(false);
                    }
                }

                string memberRetention = await ThreadCallAsync(member, "get_blackbox_retention").ConfigureAwait(false);
                AssertContains("Forbidden", memberRetention, "a regular user is refused retention from Ask");
                AssertFalse(memberRetention.Contains("Proposed as", StringComparison.Ordinal), "refused, not proposed");
                string adminRetention = await ThreadCallAsync(tenantAdmin, "get_blackbox_retention").ConfigureAwait(false);
                AssertFalse(adminRetention.Contains("Forbidden", StringComparison.Ordinal) || adminRetention.Contains("Proposed as", StringComparison.Ordinal), "a tenant admin reads retention at once: " + adminRetention);
                string adminStorage = await ThreadCallAsync(tenantAdmin, "get_blackbox_storage").ConfigureAwait(false);
                AssertContains("Forbidden", adminStorage, "storage needs a global admin, also from Ask");
                AssertFalse(adminStorage.Contains("Proposed as", StringComparison.Ordinal), "refused, not proposed");
            }));

            cases.Add(CaseAsync("quick_action_catalog", "GET quick-actions returns the catalog", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<ConversationAction> actions = await JsonHelper.DeserializeAsync<List<ConversationAction>>(await fx.AuthClient.GetAsync("/api/v1/conversations/actions").ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual("dispatch,fleet-action,status,health,import,blackbox", String.Join(",", actions.Select(a => a.Name)));
                AssertTrue(actions.All(a => a.ArgumentsSchema != null), "schemas");
                ConversationAction blackBox = actions.Single(a => a.Name == "blackbox");
                AssertEqual("get_blackbox", blackBox.ToolName);
                AssertTrue(blackBox.ReadOnly, "/blackbox reads only");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Ask Threads API", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.EndToEnd });
        }

        #endregion
    }
}
