namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server with a scripted stub captain (<see cref="StubCaptainRuntime"/>):
    /// Ask Armada turns, quick actions and proposal decisions, tracked-work snapshots, captain chat, planning sessions
    /// through dispatch, objectives and backlog items, and refinement sessions through apply.
    /// </summary>
    public sealed class ClientContractAskPlanningSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.AskPlanning";
        private const int LiveTimeoutMs = 60000;
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("ask_turns_and_proposals", "Ask: send, read, summarize, cancel; quick action proposals rejected and approved; work snapshot; captain chat", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "ask");
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-ask");
                await LiveServerSetup.CreateCaptainAsync(c, "contract-ask-worker");
                _Behavior.OnTurn = turn => Task.FromResult("Contract reply.");
                Conversation thread = (await c.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Contract ask", CaptainId = captain.Id }))!;

                ConversationSendMessageResult? sent = await c.Conversations.SendMessageAsync(thread.Id, "Hello captain");
                AssertFalse(String.IsNullOrEmpty(sent?.MessageId), "message id");
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => ((await c.Conversations.EnumerateMessagesAsync(thread.Id))?.Messages ?? new List<ConversationMessage>()).Any(m => m.ContentText == "Contract reply."), LiveTimeoutMs), "captain replied");
                AssertEqual(thread.Id, (await c.Conversations.MarkUnreadAsync(thread.Id))?.Id, "mark unread");
                await c.Conversations.MarkReadAsync(thread.Id);
                await c.Conversations.SummarizeAsync(thread.Id);
                try
                {
                    await c.Conversations.CancelTurnAsync(thread.Id);
                }
                catch (ArmadaApiException ex)
                {
                    AssertTrue(ex.StatusCode == 404 || ex.StatusCode == 409, "no turn to cancel: " + ex.StatusCode);
                }

                ArmadaRawJson args = new ArmadaRawJson(JsonSerializer.Serialize(new StubDispatchArguments { Title = "Contract quick dispatch", VesselId = setup.Vessel.Id, Missions = new List<MissionDescription> { new MissionDescription("Contract quick dispatch", "Add a file.") } }));
                Proposal? quick = await c.Conversations.RunActionAsync(thread.Id, "dispatch", args);
                AssertEqual(ProposalStatusEnum.Executed, quick?.Status, "a user's quick action runs at once");

                _Behavior.OnTurn = async turn =>
                {
                    if (!turn.Prompt.Contains("PROPOSE-DISPATCH", StringComparison.Ordinal)) return "Noted.";
                    StubDispatchArguments proposed = new StubDispatchArguments { Title = "Contract proposed dispatch", VesselId = setup.Vessel.Id };
                    proposed.Missions.Add(new MissionDescription("Contract proposed dispatch", "Add a file."));
                    await turn.CallToolAsync("dispatch", JsonSerializer.Serialize(proposed)).ConfigureAwait(false);
                    return "Proposed.";
                };
                Proposal toReject = await ProposeAsync(c, thread.Id);
                AssertEqual(ProposalStatusEnum.Rejected, (await c.Conversations.RejectProposalAsync(thread.Id, toReject.Id))?.Status, "captain proposal rejected");
                Proposal toDeny = await ProposeAsync(c, thread.Id);
                InboxItemDetail? item = await c.Inbox.GetItemAsync(toDeny.Id);
                AssertEqual(toDeny.Id, item?.Proposal?.Id, "the inbox item is the proposal");
                AssertTrue(item!.Options.Any(o => o.Name == "deny"), "with its answers");
                AssertNotNull(await c.Inbox.SnoozeAsync(toDeny.Id, 30), "snoozed");
                AssertFalse((await c.Inbox.GetAsync())!.Any(i => i.Id == toDeny.Id), "a snoozed item is hidden");
                await c.Inbox.SnoozeAsync(toDeny.Id, 0);
                AssertTrue((await c.Inbox.GetAsync())!.Any(i => i.Id == toDeny.Id), "and shown again");
                InboxAnswer? denied = await c.Inbox.AnswerAsync(toDeny.Id, new InboxAnswerRequest { Option = "deny", Reason = "Not now" });
                AssertEqual(ProposalStatusEnum.Rejected, denied?.Proposal?.Status, "denied from the inbox");
                AssertEqual("Not now", denied!.Proposal!.DecisionReason, "with its reason");
                Proposal toApprove = await ProposeAsync(c, thread.Id);
                Proposal? executed = await c.Conversations.ApproveProposalAsync(thread.Id, toApprove.Id);
                AssertTrue(executed?.Status == ProposalStatusEnum.Executed || executed?.Status == ProposalStatusEnum.Approved, "captain proposal approved: " + executed?.Status);
                TrackedWork? work = null;
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    work = (await c.Conversations.EnumerateWorkAsync(thread.Id))?.Objects.FirstOrDefault();
                    return work != null;
                }, LiveTimeoutMs), "dispatch tracked in the conversation");
                TrackedWorkSnapshot? snapshot = await c.Conversations.GetWorkSnapshotAsync(thread.Id, work!.Id);
                AssertEqual(work.Id, snapshot?.TrackedWorkId, "work snapshot");
                AssertEqual((long)(snapshot?.MissionCount ?? -1), (await c.Conversations.EnumerateWorkMissionsAsync(thread.Id, work.Id))?.TotalRecords, "mission rows paged with the snapshot's count");
                await ClientContract.ExpectErrorAsync(() => c.Conversations.EnumerateWorkTargetsAsync(thread.Id, work.Id), "a voyage has mission rows, not targets");
                ConversationMessage? withCalls = ((await c.Conversations.EnumerateMessagesAsync(thread.Id))?.Messages ?? new List<ConversationMessage>()).FirstOrDefault(m => m.ToolCallCount > 0);
                if (withCalls != null) AssertEqual((long)withCalls.ToolCallCount, (await c.Conversations.EnumerateToolCallsAsync(thread.Id, new ConversationToolCallQuery { MessageId = withCalls.Id }))?.TotalRecords, "tool calls paged with the message's count");
                else await ClientContract.ExpectErrorAsync(() => c.Conversations.EnumerateToolCallsAsync(thread.Id, new ConversationToolCallQuery { MessageId = "amg_none" }), "an unknown message has no tool calls");
                AssertNotNull(await c.Conversations.EnumerateToolCallsAsync(thread.Id, new ConversationToolCallQuery { TurnId = "trn_none" }), "running turn tool calls page");

                CaptainChatRequest chat = new CaptainChatRequest();
                chat.Message = "Status?";
                CaptainChatResponse? reply = await c.Captains.ChatAsync(captain.Id, chat);
                AssertTrue(reply?.Success == true, "chat succeeded: " + reply?.Error);
                AssertFalse(String.IsNullOrEmpty(reply!.Reply), "chat reply");
            }));

            cases.Add(Case("planning_sessions", "Planning: create, message, summarize, dispatch, stop turn, stop, get, delete", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "planning");
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-planner");
                _Behavior.OnPrompt = prompt => "Plan: add one file written by the stub captain.";
                PlanningSessionCreateRequest create = new PlanningSessionCreateRequest();
                create.Title = "Contract planning";
                create.CaptainId = captain.Id;
                create.VesselId = setup.Vessel.Id;
                PlanningSessionDetail session = (await c.PlanningSessions.CreateAsync(create))!;
                string id = session.Session!.Id;
                await c.PlanningSessions.SendMessageAsync(id, new PlanningSessionMessageRequest { Content = "Plan a tiny change." });
                PlanningSessionMessage? answer = null;
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    PlanningSessionDetail? detail = await c.PlanningSessions.GetAsync(id);
                    EnumerationResult<PlanningSessionMessage>? newest = await c.PlanningSessions.ListMessagesAsync(id, new EnumerationQuery { MaxResults = 100 });
                    answer = newest?.Objects.FirstOrDefault(m => m.Role != "User" && m.Content.Contains("Plan:", StringComparison.Ordinal));
                    return answer != null && detail!.Session!.Status != PlanningSessionStatusEnum.Responding;
                }, LiveTimeoutMs), "captain answered: " + String.Join("; ", _Behavior.Errors));
                PlanningSessionSummaryResponse? summary = await c.PlanningSessions.SummarizeAsync(id, new PlanningSessionSummaryRequest { MessageId = answer!.Id });
                AssertEqual(id, summary?.SessionId, "summary");
                Voyage? voyage = await c.PlanningSessions.DispatchAsync(id, new PlanningSessionDispatchRequest { MessageId = answer.Id, Title = "Contract planned voyage" });
                AssertStartsWith("vyg_", voyage?.Id, "dispatched voyage");
                await c.PlanningSessions.StopTurnAsync(id);
                await c.PlanningSessions.StopAsync(id);
                AssertTrue((await c.PlanningSessions.ListAsync(new EnumerationQuery { MaxResults = 1000 }))!.Objects.Any(p => p.Id == id), "listed");
                await c.PlanningSessions.DeleteAsync(id);
            }));

            cases.Add(Case("objectives_and_refinement", "Objectives and backlog: CRUD, enumerate, reorder, GitHub import error; refinement sessions through apply", async (c, fx) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "objectives");
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "contract-refiner");
                Objective first = (await c.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = "Contract objective one" }))!;
                Objective second = (await c.Objectives.CreateAsync(new ObjectiveUpsertRequest { Title = "Contract objective two" }))!;
                AssertEqual(first.Title, (await c.Objectives.GetAsync(first.Id))?.Title, "get objective");
                AssertEqual("updated", (await c.Objectives.UpdateAsync(first.Id, new ObjectiveUpsertRequest { Description = "updated" }))?.Description, "update objective");
                AssertTrue((await c.Objectives.ListAsync(new ObjectiveQuery { MaxResults = 100 }))!.Objects.Any(o => o.Id == first.Id), "list objectives");
                AssertTrue((await c.Objectives.EnumerateAsync(new ObjectiveQuery { MaxResults = 100 }))!.Objects.Any(o => o.Id == second.Id), "enumerate objectives");
                ObjectiveReorderRequest reorder = new ObjectiveReorderRequest();
                reorder.Items = new List<ObjectiveReorderItem> { new ObjectiveReorderItem { ObjectiveId = second.Id, Rank = 1 }, new ObjectiveReorderItem { ObjectiveId = first.Id, Rank = 2 } };
                AssertTrue((await c.Objectives.ReorderAsync(reorder))!.Items.Any(o => o.ObjectiveId == second.Id && o.Rank == 1), "reorder objectives");
                AssertTrue((await c.Objectives.ReorderBacklogAsync(reorder))!.Items.Any(o => o.ObjectiveId == first.Id && o.Rank == 2), "reorder backlog");
                AssertEqual("backlog edit", (await c.Objectives.UpdateBacklogItemAsync(second.Id, new ObjectiveUpsertRequest { Description = "backlog edit" }))?.Description, "update backlog item");
                await ClientContract.ExpectErrorAsync(() => c.Objectives.ImportFromGitHubAsync(new GitHubObjectiveImportRequest { VesselId = setup.Vessel.Id, Number = 1 }), "a local vessel has no GitHub repository");

                _Behavior.OnPrompt = prompt => "Summary: ship a tiny change.\nAcceptance criteria:\n- A file exists.";
                ObjectiveRefinementSessionCreateRequest refine = new ObjectiveRefinementSessionCreateRequest();
                refine.CaptainId = captain.Id;
                refine.VesselId = setup.Vessel.Id;
                refine.Title = "Contract refinement";
                ObjectiveRefinementSessionDetail backlogSession = (await c.Objectives.CreateBacklogRefinementSessionAsync(first.Id, refine))!;
                string sid = backlogSession.Session.Id;
                await c.Objectives.SendRefinementMessageAsync(sid, new ObjectiveRefinementMessageRequest { Content = "Refine it." });
                ObjectiveRefinementMessage? answer = null;
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    ObjectiveRefinementSessionDetail? detail = await c.Objectives.GetRefinementSessionAsync(sid);
                    EnumerationResult<ObjectiveRefinementMessage>? newest = await c.Objectives.ListRefinementMessagesAsync(sid, new EnumerationQuery { MaxResults = 100 });
                    answer = newest?.Objects.FirstOrDefault(m => m.Role != "User" && m.Content.Contains("Summary:", StringComparison.Ordinal));
                    return answer != null && detail!.Session.Status != ObjectiveRefinementSessionStatusEnum.Responding;
                }, LiveTimeoutMs), "captain answered: " + String.Join("; ", _Behavior.Errors));
                AssertEqual(sid, (await c.Objectives.SummarizeRefinementSessionAsync(sid, new ObjectiveRefinementSummaryRequest { MessageId = answer!.Id }))?.SessionId, "summarize");
                AssertEqual(first.Id, (await c.Objectives.ApplyRefinementSummaryAsync(sid, new ObjectiveRefinementApplyRequest { MessageId = answer.Id }))?.Objective.Id, "apply");
                AssertTrue((await c.Objectives.ListBacklogRefinementSessionsAsync(first.Id))!.Objects.Any(r => r.Id == sid), "backlog sessions");
                await c.Objectives.StopRefinementSessionAsync(sid);
                await c.Objectives.DeleteRefinementSessionAsync(sid);

                ObjectiveRefinementSessionDetail objectiveSession = (await c.Objectives.CreateRefinementSessionAsync(second.Id, refine))!;
                AssertTrue((await c.Objectives.ListRefinementSessionsAsync(second.Id))!.Objects.Any(r => r.Id == objectiveSession.Session.Id), "objective sessions");
                await c.Objectives.StopRefinementSessionAsync(objectiveSession.Session.Id);
                await c.Objectives.DeleteRefinementSessionAsync(objectiveSession.Session.Id);

                await c.Objectives.DeleteAsync(first.Id);
                await c.Objectives.DeleteBacklogItemAsync(second.Id);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: Ask, planning, backlog (live server, stub captain)", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<Proposal> ProposeAsync(ArmadaClient c, string conversationId)
        {
            List<string> before = ((await c.Conversations.EnumerateProposalsAsync(conversationId, new EnumerationQuery { Status = "Pending", MaxResults = 1000 }))?.Objects ?? new List<Proposal>()).Select(p => p.Id).ToList();
            // A turn may still be running (the follow-up after a decision); the message then waits for the next one.
            bool sent = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                try
                {
                    await c.Conversations.SendMessageAsync(conversationId, "Please PROPOSE-DISPATCH now");
                    return true;
                }
                catch (ArmadaApiException ex) when (ex.StatusCode == 409)
                {
                    return false;
                }
            }, LiveTimeoutMs);
            if (!sent) throw new AssertionException("the conversation stayed busy");
            Proposal? found = null;
            bool ok = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                found = ((await c.Conversations.EnumerateProposalsAsync(conversationId, new EnumerationQuery { Status = "Pending", MaxResults = 1000 }))?.Objects ?? new List<Proposal>()).FirstOrDefault(p => !before.Contains(p.Id));
                return found != null;
            }, LiveTimeoutMs);
            if (!ok) throw new AssertionException("the captain did not propose");
            return found!;
        }

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body, fx => StubCaptainRuntime.Install(fx.Server, _Behavior));
        }

        #endregion
    }
}
