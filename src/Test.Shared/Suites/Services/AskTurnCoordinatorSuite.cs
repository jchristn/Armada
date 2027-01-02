namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Thread turns with a stubbed captain: background turn with persisted reply and tool calls, owner-scoped streaming
    /// and turn events, one running turn per thread (409), cancel, server-side history, conversation-scoped token, summaries.
    /// </summary>
    public sealed class AskTurnCoordinatorSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.AskTurnCoordinator";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(CaseAsync("timeout_keeps_tool_calls", "A timed out turn names its limit and keeps its timing and the tool calls it made", () =>
            {
                ToolCallCollector calls = new ToolCallCollector();
                calls.Observe(new CaptainToolActivity { Id = "dispatch", Name = "mcp__armada__armada_dispatch", Phase = "completed", Ok = true, ElapsedMs = 12 });
                CaptainChatTurnResult timed = Armada.Server.CaptainChatService.TimedOut(900000, new ChatTurnTelemetryRecorder(), calls);
                AssertFalse(timed.Response.Success, "a timeout is still a failure");
                AssertTrue(timed.TimedOut, "the result says it timed out");
                AssertContains("15 min", timed.Response.Error!, "the configured limit is named");
                AssertContains("1 tool call", timed.Response.Error!, "the error says work may have started");
                AssertNotNull(timed.Response.Metrics.TotalMs, "turn metrics are kept");
                AssertEqual(1, timed.ToolCalls.Count, "completed calls are kept");
                AssertTrue(timed.ToolCalls[0].Ok == true, "the dispatch succeeded before the timeout");
                CaptainChatTurnResult silent = Armada.Server.CaptainChatService.TimedOut(3600000, new ChatTurnTelemetryRecorder(), new ToolCallCollector());
                AssertContains("60 min", silent.Response.Error!, "the limit is not hard-coded");
                AssertFalse(silent.Response.Error!.Contains("tool call"), "a silent timeout says nothing of tool calls");
                AssertEqual(0, silent.ToolCalls.Count, "a silent timeout has no calls");
                AssertContains("90 s", Armada.Server.CaptainChatService.TimedOut(90000, new ChatTurnTelemetryRecorder(), new ToolCallCollector()).Response.Error!, "a limit in seconds");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("timeout_reply_keeps_duration_and_tool_calls", "The error reply of a timed out turn carries its duration and the tool calls made before the deadline", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_timeout");
                Captain captain = await NewCaptainAsync(h, "usr_timeout").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Error = "The captain reached the 15 min turn limit.";
                h.Runner.TimesOut = true;
                h.Runner.ToolCalls = new List<ConversationToolCall> { new ConversationToolCall { CallId = "c1", ToolName = "mcp__armada__armada_dispatch", ArgumentsText = "{}", ResultText = "{\"id\":\"vyg_1\"}", Ok = true } };

                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Dispatch the batch" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                ConversationMessage reply = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                AssertEqual(ConversationMessageKindEnum.Error, reply.Kind, "the turn failed");
                AssertEqual("The captain reached the 15 min turn limit.", reply.ContentText);
                AssertEqual(1500L, reply.DurationMs, "the duration is kept");
                AssertEqual(1, reply.ToolCallCount, "the error carries its tool call count");
                AssertEqual("mcp__armada__armada_dispatch", (await h.ToolCallsAsync(owner, reply).ConfigureAwait(false)).Single().ToolName, "the dispatch is recorded on the error");
            }));

            cases.Add(CaseAsync("inactive_captain_preserves_turn_and_rejects_new_work", "Disabling preserves an in-flight Ask turn, rejects new turns and summaries, and reactivation works", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_active");
                Captain captain = await NewCaptainAsync(h, "usr_active");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id });
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                AssertEqual(202, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Known request" })).StatusCode);
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count == 1), 10000));
                captain.Active = false;
                await h.Db.Driver.Captains.UpdateAsync(captain, updateActive: true);
                h.Runner.Gate.SetResult(true);
                await WaitForTurnEndAsync(h, thread.Id);
                AssertEqual(2, (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null))!.Messages.Count);
                AssertEqual(409, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Refused" })).StatusCode);
                AssertEqual(409, (await h.Turns.SummarizeAsync(owner, thread.Id)).StatusCode);
                AssertEqual(1, h.Runner.Calls.Count);
                captain.Active = true;
                await h.Db.Driver.Captains.UpdateAsync(captain, updateActive: true);
                AssertEqual(202, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Resumed" })).StatusCode);
                await WaitForTurnEndAsync(h, thread.Id);
                AssertEqual(2, h.Runner.Calls.Count);
            }));


            cases.Add(CaseAsync("turn_persists_reply_and_tool_calls", "A turn runs in the background and persists the reply and its tool calls", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_turn");
                Captain captain = await NewCaptainAsync(h, "usr_turn").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Reply = "There are 2 voyages.";
                h.Runner.ToolCalls = new List<ConversationToolCall> { new ConversationToolCall { CallId = "c1", ToolName = "mcp__armada__enumerate", ArgumentsText = "{\"entityType\":\"voyage\"}", ResultText = "{}", Ok = true } };

                AskTurnStart start = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "How many voyages?" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode);
                AssertNotNull(start.Response!.TurnId, "turn id");
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertEqual(2, page.Messages.Count, "user + assistant");
                ConversationMessage reply = page.Messages[1];
                AssertEqual(ConversationMessageRoleEnum.Assistant, reply.Role);
                AssertEqual("There are 2 voyages.", reply.ContentText);
                AssertEqual(captain.Id, reply.CaptainId);
                AssertEqual(1, reply.ToolCallCount, "the message carries its tool call count");
                List<ConversationToolCall> replyCalls = await h.ToolCallsAsync(owner, reply).ConfigureAwait(false);
                AssertEqual(1, replyCalls.Count, "tool call persisted");
                AssertEqual("mcp__armada__enumerate", replyCalls[0].ToolName);

                CaptainChatTurnOptions options = h.Runner.Calls.Single();
                AssertContains("User: How many voyages?", options.Prompt);
                AssertContains("Proposed as aap_", options.Prompt, "prompt explains proposals");
                AssertNotNull(options.McpSessionToken, "conversation-scoped token");

                List<AskRecordedEvent> turnEvents = h.EventsFor("usr_turn", "turn.changed");
                AssertEqual(2, turnEvents.Count, "started and completed");
                AssertEqual("started", AskTurnEventPayload.From(turnEvents[0].Payload).State, "first turn.changed state");
                AskTurnEventPayload completed = AskTurnEventPayload.From(turnEvents[1].Payload);
                AssertEqual("completed", completed.State, "second turn.changed state");
                AssertEqual(thread.Id, completed.ConversationId, "turn.changed carries conversationId");
                AssertTrue(h.EventsFor("usr_turn", "conversation.chunk").Count > 0, "chunks streamed");
                AssertEqual(thread.Id, AskToolEventPayload.From(h.EventsFor("usr_turn", "conversation.tool")[0].Payload).ConversationId, "conversation.tool carries conversationId");
            }));

            cases.Add(CaseAsync("reply_sorts_before_messages_posted_mid_turn", "A confirm card or work update posted while the captain is still writing sorts after the captain's reply", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_order");
                Captain captain = await NewCaptainAsync(h, "usr_order").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Reply = "I proposed the dispatch; approve it below.";
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                AskTurnStart start = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Dispatch it." }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode);
                for (int i = 0; i < 100 && h.Runner.Calls.Count == 0; i++) await Task.Delay(20).ConfigureAwait(false);
                AssertEqual(1, h.Runner.Calls.Count, "turn is running");

                Conversation internalThread = (await h.Threads.ReadConversationInternalAsync(thread.Id).ConfigureAwait(false))!;
                ConversationMessage midTurn = new ConversationMessage();
                midTurn.Role = ConversationMessageRoleEnum.System;
                midTurn.Kind = ConversationMessageKindEnum.WorkUpdate;
                midTurn.ContentText = "Voyage started.";
                await h.Threads.AppendMessageAsync(internalThread, midTurn, true).ConfigureAwait(false);

                ConversationMessagePage during = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                h.Runner.Gate.TrySetResult(true);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                List<ConversationMessage> ordered = page.Messages.OrderBy(m => m.Sequence).ToList();
                AssertEqual(3, ordered.Count, "user, reply, update (no extra placeholder)");
                AssertEqual(ConversationMessageRoleEnum.User, ordered[0].Role);
                AssertEqual("I proposed the dispatch; approve it below.", ordered[1].ContentText, "reply filled in at its reserved position");
                AssertEqual(ConversationMessageKindEnum.WorkUpdate, ordered[2].Kind, "mid-turn update sorts after the reply");
                AssertEqual(3, during.Messages.Count, "reservation existed while the captain was writing");
            }));

            cases.Add(CaseAsync("focus_scopes_follow_up_questions", "A turn's prompt names the work this conversation started and its vessels, so follow-ups are scoped", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_focus");
                Captain captain = await NewCaptainAsync(h, "usr_focus").ConfigureAwait(false);

                Vessel vessel = new Vessel("TUIKit", "https://github.com/example/tuikit.git");
                vessel.TenantId = Constants.DefaultTenantId;
                vessel = await h.Db.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
                Voyage voyage = new Voyage("Fix the table renderer");
                voyage.TenantId = Constants.DefaultTenantId;
                voyage = await h.Db.Driver.Voyages.CreateAsync(voyage).ConfigureAwait(false);
                Mission mission = new Mission("Fix column widths");
                mission.TenantId = Constants.DefaultTenantId;
                mission.VoyageId = voyage.Id;
                mission.VesselId = vessel.Id;
                await h.Db.Driver.Missions.CreateAsync(mission).ConfigureAwait(false);

                Conversation unfocused = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                await h.Turns.SendMessageAsync(owner, unfocused.Id, new ConversationMessageSendRequest { Content = "What's running?" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, unfocused.Id).ConfigureAwait(false);
                AssertFalse(h.Runner.Calls.Last().Prompt.Contains("Conversation focus"), "no focus block before any work is started");

                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                TrackedWork work = new TrackedWork();
                work.TenantId = Constants.DefaultTenantId;
                work.UserId = "usr_focus";
                work.ConversationId = thread.Id;
                work.EntityType = TrackedEntityTypeEnum.Voyage;
                work.EntityId = voyage.Id;
                work.Title = voyage.Title;
                work.Status = "InProgress";
                await h.Db.Driver.TrackedWork.CreateOrGetAsync(work).ConfigureAwait(false);

                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "What's running?" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                string prompt = h.Runner.Calls.Last().Prompt;
                AssertContains("Conversation focus", prompt);
                AssertContains("\"Fix the table renderer\" (" + voyage.Id + ") on TUIKit (" + vessel.Id + "): InProgress (active)", prompt);
                AssertContains("Vessels this conversation is working with: TUIKit (" + vessel.Id + ")", prompt);
                AssertTrue(prompt.IndexOf("Conversation focus", StringComparison.Ordinal) < prompt.IndexOf("User: What's running?", StringComparison.Ordinal), "focus precedes the question");
            }));

            cases.Add(CaseAsync("turns_join_lineages", "A message opens a lineage, what follows in the conversation continues it, and only answers count as work", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Turns.Lineages = new LineageContext(h.Db.Driver, h.Settings, h.Logging);
                AuthContext owner = AskTestHarness.User("usr_lineage");
                Captain captain = await NewCaptainAsync(h, "usr_lineage").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                Turn first = await SendAsync(h, owner, thread.Id, "one").ConfigureAwait(false);
                Lineage lineage = (await h.Db.Driver.Lineages.ReadAsync(first.LineageId!).ConfigureAwait(false))!;
                AssertEqual("usr_lineage", lineage.People.Single().UserId);
                AssertEqual(first.EmployeeId, lineage.RootEmployeeId, "the executive that answers is the root");
                AssertEqual(1L, lineage.TurnCount);

                AskTurnStart summary = await h.Turns.SummarizeAsync(owner, thread.Id).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                AssertEqual(lineage.Id, (await h.Db.Driver.Turns.ReadAsync(summary.Response!.TurnId!).ConfigureAwait(false))!.LineageId, "a summary stays in the lineage");
                AssertEqual(1L, (await h.Db.Driver.Lineages.ReadAsync(lineage.Id).ConfigureAwait(false))!.TurnCount, "and is not work");
                AssertEqual(0L, await h.Turns.Lineages.Turns.CountAsync(lineage.TenantId, "emp_other", DateTime.UtcNow.AddDays(-1)).ConfigureAwait(false));
                if (lineage.RootEmployeeId != null) AssertEqual(1L, await h.Turns.Lineages.Turns.CountAsync(lineage.TenantId, lineage.RootEmployeeId, DateTime.UtcNow.AddDays(-1)).ConfigureAwait(false));
                AssertEqual(0, (await h.Turns.Lineages.Turns.FindOpenAsync(new List<string> { lineage.Id }).ConfigureAwait(false)).Count, "nothing is open");

                Turn next = await SendAsync(h, owner, thread.Id, "two").ConfigureAwait(false);
                AssertFalse(next.LineageId == lineage.Id, "the person's next message opens another");
            }));

            cases.Add(CaseAsync("freeze_stops_a_turn", "A freeze lists the turns it reaches, and with cancel it stops them and takes their token away", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Turns.Lineages = new LineageContext(h.Db.Driver, h.Settings, h.Logging);
                AuthContext owner = AskTestHarness.User("usr_freeze");
                Captain captain = await NewCaptainAsync(h, "usr_freeze").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                string turnId = (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "one" }).ConfigureAwait(false)).Response!.TurnId!;
                await WaitUntilRunningAsync(h, turnId).ConfigureAwait(false);

                FreezableTurns work = new FreezableTurns(h.Db.Driver, h.Turns);
                AssertEqual(0, (await work.ListAsync(new FreezeReach { Scope = FreezeScopeEnum.Tenant, TenantId = "ten_other" }).ConfigureAwait(false)).Count, "another tenant's freeze");
                FreezableWorkItem item = (await work.ListAsync(new FreezeReach { Scope = FreezeScopeEnum.Tenant, TenantId = thread.TenantId }).ConfigureAwait(false)).Single();
                AssertEqual(turnId, item.Id);
                AssertTrue(item.Running, "it runs");
                await work.CancelAsync(item, new Freeze { Scope = FreezeScopeEnum.Tenant, TenantId = thread.TenantId }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                Turn stopped = (await h.Db.Driver.Turns.ReadAsync(turnId).ConfigureAwait(false))!;
                AssertEqual(TurnStateEnum.Cancelled, stopped.State);
                AssertContains("freeze", stopped.EndReason ?? "");
                AssertEqual(0, (await work.ListAsync(new FreezeReach { Scope = FreezeScopeEnum.Server }).ConfigureAwait(false)).Count, "nothing is left");
            }));

            cases.Add(CaseAsync("stopped_turn_read_as_failed_is_cancelled", "A turn stopped while its captain runs is cancelled even when the runner reports a failure first, and the note it held is not redelivered", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_stopfail");
                Captain captain = await NewCaptainAsync(h, "usr_stopfail").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                // As in the Admiral: a failed turn returns a note it held for redelivery.
                h.Turns.Queue.Returns = new EmployeeInboxService(h.Db.Driver, h.Logging);
                // The stop ends the captain's process, and its exit is read before the cancellation: the runner returns a failure.
                h.Runner.FailsWhenStopped = true;
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                AssertTrue(await h.Turns.WakeAsync(thread.Id, "A task was handed to you.", null).ConfigureAwait(false), "the note is filed");
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count == 1), 30000).ConfigureAwait(false), "the captain reads the note");
                Turn running = (await h.Db.Driver.Turns.ReadAsync(h.Turns.ActiveTurnId(thread.Id)!).ConfigureAwait(false))!;

                await h.Turns.StopAsync(running, "Task tsk_x was cancelled.").ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                AssertEqual(TurnStateEnum.Cancelled, (await h.Db.Driver.Turns.ReadAsync(running.Id).ConfigureAwait(false))!.State, "the turn is cancelled");
                EmployeeInboxItem note = (await h.Db.Driver.EmployeeInbox.ReadAsync(running.InboxItemId!).ConfigureAwait(false))!;
                AssertEqual(InboxItemStateEnum.Done, note.State, "the note is settled, not returned for redelivery");
                AssertEqual(InboxItemOutcomeEnum.Cancelled, note.Outcome, "as cancelled");
                AssertNull(note.RedeliverUtc, "no redelivery is scheduled");
                List<string?> states = h.EventsFor("usr_stopfail", "turn.changed").Select(e => AskTurnEventPayload.From(e.Payload).State).ToList();
                AssertEqual("started,cancelled", String.Join(",", states), "clients are told it was cancelled");
                AssertEqual(1, h.Runner.Calls.Count, "the captain ran once");
            }));

            cases.Add(CaseAsync("one_turn_per_thread", "A second message while a turn runs waits with its place in the queue; cancel stops the turn and the next one answers it", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_busy");
                Captain captain = await NewCaptainAsync(h, "usr_busy").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                AskTurnStart first = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "one" }).ConfigureAwait(false);
                AssertEqual(202, first.StatusCode);
                AssertEqual(first.Response!.TurnId, h.Turns.ActiveTurnId(thread.Id), "active turn id");
                AssertEqual(first.Response.TurnId, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.ActiveTurnId, "ActiveTurnId on the conversation");

                // A turn reads everything that waits when it starts, so the second message is sent once the first is with the captain.
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count == 1), 30000).ConfigureAwait(false), "the captain answers the first");
                AskTurnStart second = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "two" }).ConfigureAwait(false);
                AssertEqual(202, second.StatusCode, "stored");
                AssertNull(second.Response!.TurnId, "no turn of its own yet");
                AssertEqual(1, second.Response.QueuePosition, "first in the queue");
                AssertEqual(second.Response.MessageId, (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!.Queue.Single().MessageId, "the conversation lists it");
                AssertEqual(409, (await h.Turns.SummarizeAsync(owner, thread.Id).ConfigureAwait(false)).StatusCode, "a summary does not wait");
                AssertEqual(2, (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Count(m => m.Role == ConversationMessageRoleEnum.User), "both are in the conversation");

                AssertEqual(404, await h.Turns.CancelAsync(AskTestHarness.User("usr_else"), thread.Id).ConfigureAwait(false), "another user cannot cancel");
                TaskCompletionSource<bool> held = h.Runner.Gate;
                h.Runner.Gate = null;
                AssertEqual(200, await h.Turns.CancelAsync(owner, thread.Id).ConfigureAwait(false), "owner cancels");
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(held.Task.IsCanceled), 30000).ConfigureAwait(false), "the running turn was stopped");
                AssertTrue(await AskTestHarness.WaitUntilAsync(async () => h.Turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false), "the queue drained");
                List<string?> states = h.EventsFor("usr_busy", "turn.changed").Select(e => AskTurnEventPayload.From(e.Payload).State).ToList();
                AssertEqual("started,cancelled,started,completed", String.Join(",", states));
                AssertContains("User: two", h.Runner.Calls.Last().Prompt, "the waiting message is answered");
                AssertEqual(409, await h.Turns.CancelAsync(owner, thread.Id).ConfigureAwait(false), "nothing to cancel");

                h.Runner.Gate = null;
                AssertEqual(202, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "three" }).ConfigureAwait(false)).StatusCode, "a new turn can start");
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("history_and_summary", "History comes from persisted messages and is bounded; summaries are stored", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.HistoryTurns = 4;
                AuthContext owner = AskTestHarness.User("usr_hist");
                Captain captain = await NewCaptainAsync(h, "usr_hist").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                for (int i = 1; i <= 3; i++)
                {
                    h.Runner.Reply = "answer " + i;
                    await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "question " + i }).ConfigureAwait(false);
                    await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                }

                string prompt = h.Runner.Calls.Last().Prompt;
                AssertContains("User: question 3", prompt);
                AssertContains("Assistant: answer 2", prompt);
                AssertFalse(prompt.Contains("question 1"), "older history trimmed to HistoryTurns");

                h.Runner.Reply = "- Asked three questions.";
                AskTurnStart summary = await h.Turns.SummarizeAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(202, summary.StatusCode);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                Conversation? summarized = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual("- Asked three questions.", summarized!.SummaryText);
                AssertNotNull(summarized.SummaryUtc, "summary time");

                h.Runner.Reply = "ok";
                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "question 4" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                AssertContains("Summary of the conversation so far:", h.Runner.Calls.Last().Prompt, "summary used as context");

                foreach (Captain each in await h.Db.Driver.Captains.EnumerateAsync(Constants.DefaultTenantId).ConfigureAwait(false))
                {
                    each.Active = false;
                    await h.Db.Driver.Captains.UpdateAsync(each, updateActive: true).ConfigureAwait(false);
                }

                Conversation noCaptain = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.Turns.SendMessageAsync(owner, noCaptain.Id, new ConversationMessageSendRequest { Content = "remember this" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, noCaptain.Id).ConfigureAwait(false);
                await h.Turns.SummarizeAsync(owner, noCaptain.Id).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, noCaptain.Id).ConfigureAwait(false);
                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, noCaptain.Id, null).ConfigureAwait(false))!;
                AssertContains("First request: remember this", page.Messages.Single(m => m.Kind == ConversationMessageKindEnum.Summary).ContentText, "deterministic summary");
            }));

            cases.Add(CaseAsync("failed_turn_posts_error", "A failed captain turn posts an Error message and a failed turn.changed", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_err");
                Captain captain = await NewCaptainAsync(h, "usr_err").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Error = "The captain did not respond within the time limit.";
                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "hello" }).ConfigureAwait(false);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                ConversationMessage last = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                AssertEqual(ConversationMessageKindEnum.Error, last.Kind);
                AssertContains("time limit", last.ContentText);
                AskTurnEventPayload failedTurn = AskTurnEventPayload.From(h.EventsFor("usr_err", "turn.changed").Last().Payload);
                AssertEqual("failed", failedTurn.State, "last turn.changed state");
                AssertEqual("The captain did not respond within the time limit.", failedTurn.Error, "turn.changed error");
                AssertEqual(last.Id, failedTurn.MessageId, "turn.changed names the error message");
                AssertEqual(400, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "   " }).ConfigureAwait(false)).StatusCode, "empty message");
            }));

            cases.Add(CaseAsync("detail_restores_running_turn_progress", "Thread detail read mid-turn carries what the captain streamed so far (text, thinking, tool calls with details), so a reopened conversation restores its live cards", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_live");
                Captain captain = await NewCaptainAsync(h, "usr_live").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Reply = "All quiet.";
                h.Runner.ToolCalls = new List<ConversationToolCall> { new ConversationToolCall { CallId = "call_1", ToolName = "mcp__armada__status", ArgumentsText = "{\"verbose\":true}", ResultText = "{\"Health\":\"ok\"}", Ok = true } };
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                h.Runner.BeforeGate = options =>
                {
                    options.OnThinking?.Invoke("Checking status.");
                    options.OnTool?.Invoke(new CaptainToolActivity { Phase = "started", Id = "call_1", Name = "mcp__armada__status", Arguments = "{\"verbose\":true}" });
                    options.OnTool?.Invoke(new CaptainToolActivity { Phase = "completed", Id = "call_1", Name = "mcp__armada__status", Ok = true, ElapsedMs = 12, Result = "{\"Health\":\"ok\"}" });
                    options.OnTool?.Invoke(new CaptainToolActivity { Phase = "started", Id = "call_2", Name = "mcp__armada__enumerate", Arguments = "{\"entityType\":\"voyage\"}" });
                    options.OnChunk?.Invoke("so far");
                };

                AskTurnStart start = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "How is the fleet?" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode);
                bool streamed = await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.EventsFor("usr_live", "conversation.chunk").Count >= 2), 10000).ConfigureAwait(false);
                AssertTrue(streamed, "the turn streamed its events");

                ConversationDetail during = (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!;
                ConversationTurnProgress? live = during.ActiveTurn;
                AssertNotNull(live, "detail carries the running turn's progress");
                AssertEqual(start.Response!.TurnId, live!.TurnId, "progress names the running turn");
                AssertEqual(during.Conversation.ActiveTurnId, live.TurnId, "progress matches the conversation's ActiveTurnId");
                ConversationMessage reserved = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Single(m => m.Role == ConversationMessageRoleEnum.Assistant);
                AssertEqual(reserved.Id, live.MessageId, "progress names the reserved reply");
                AssertEqual(0, reserved.ToolCallCount, "nothing is persisted on the reply until the turn ends");
                AssertEqual("partial so far", live.Text, "streamed text so far");
                AssertEqual("Checking status.", live.ThinkingText, "streamed thinking so far");
                AssertEqual(2, live.ToolCalls.Count, "both tool calls, merged by call id");
                AssertEqual(2, live.ToolCallCount, "the progress carries the tool call count");
                EnumerationResult<ConversationToolCall> livePage = (await h.Threads.EnumerateToolCallsAsync(owner, thread.Id, new ConversationToolCallQuery { TurnId = live.TurnId, MaxResults = 1, Order = EnumerationOrderEnum.CreatedAscending }).ConfigureAwait(false))!;
                AssertEqual(2L, livePage.TotalRecords, "the running turn's tool calls are paged");
                AssertEqual(1, livePage.Objects.Count, "one per page");
                AssertEqual("call_1", livePage.Objects[0].CallId, "first-seen order");
                ConversationToolCall done = live.ToolCalls[0];
                AssertEqual("call_1", done.CallId);
                AssertEqual("mcp__armada__status", done.ToolName);
                AssertEqual("{\"verbose\":true}", done.ArgumentsText, "arguments kept for the expanded card");
                AssertEqual("{\"Health\":\"ok\"}", done.ResultText, "result kept for the expanded card");
                AssertEqual(true, done.Ok, "completed call is ok");
                AssertEqual(12L, done.ElapsedMs, "elapsed time kept");
                ConversationToolCall running = live.ToolCalls[1];
                AssertEqual("call_2", running.CallId);
                AssertNull(running.Ok, "a call still running has no outcome");
                AssertNull(running.ResultText, "a call still running has no result");

                // The REST and MCP surfaces serialize the detail: the progress survives a JSON round trip.
                ConversationDetail roundTrip = JsonSerializer.Deserialize<ConversationDetail>(JsonSerializer.Serialize(during))!;
                AssertEqual("partial so far", roundTrip.ActiveTurn!.Text, "text after a round trip");
                AssertEqual(2, roundTrip.ActiveTurn.ToolCallCount, "tool call count after a round trip");
                AssertEqual(0, roundTrip.ActiveTurn.ToolCalls.Count, "the tool calls themselves are not serialized with the detail");
                AssertFalse(JsonSerializer.Serialize(during).Contains("\"ToolCalls\"", StringComparison.Ordinal), "no ToolCalls array in the serialized detail");
                AssertNull(JsonSerializer.Deserialize<ConversationDetail>("{}")!.ActiveTurn, "minimal detail has no active turn");
                ConversationTurnProgress minimal = JsonSerializer.Deserialize<ConversationDetail>("{\"ActiveTurn\":{\"Text\":null,\"ToolCalls\":null}}")!.ActiveTurn!;
                AssertEqual(String.Empty, minimal.Text, "null text defaults to empty");
                AssertEqual(String.Empty, minimal.TurnId, "missing turn id defaults to empty");
                AssertEqual(0, minimal.ToolCalls.Count, "null tool calls default to empty");

                AssertNull((await h.Threads.GetConversationDetailAsync(AskTestHarness.User("usr_other"), thread.Id).ConfigureAwait(false)), "another user cannot read the progress");

                h.Runner.Gate.TrySetResult(true);
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);
                AssertNull((await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!.ActiveTurn, "no progress once the turn ended");
                ConversationMessage reply = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Single(m => m.Id == reserved.Id);
                AssertEqual("All quiet.", reply.ContentText);
                List<ConversationToolCall> stored = await h.ToolCallsAsync(owner, reply).ConfigureAwait(false);
                AssertEqual(1, stored.Count, "the runner's tool calls are stored once, not again from the live record");
                AssertEqual("{\"Health\":\"ok\"}", stored[0].ResultText, "persisted tool result");
            }));

            cases.Add(CaseAsync("stopped_turn_keeps_tool_calls", "A turn stopped mid-way keeps the tool calls it already made on its stopped message", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_stop");
                Captain captain = await NewCaptainAsync(h, "usr_stop").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                h.Runner.BeforeGate = options => options.OnTool?.Invoke(new CaptainToolActivity { Phase = "started", Id = "call_1", Name = "mcp__armada__status", Arguments = "{\"verbose\":true}" });

                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Status?" }).ConfigureAwait(false);
                bool running = await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.EventsFor("usr_stop", "conversation.tool").Count >= 2), 10000).ConfigureAwait(false);
                AssertTrue(running, "the tool call streamed");
                AssertEqual(200, await h.Turns.CancelAsync(owner, thread.Id).ConfigureAwait(false), "owner stops the turn");
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                ConversationMessage last = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                AssertEqual(ConversationMessageKindEnum.Error, last.Kind, "stopped message");
                AssertContains("Stopped before", last.ContentText);
                List<ConversationToolCall> kept = await h.ToolCallsAsync(owner, last).ConfigureAwait(false);
                AssertEqual(1, kept.Count, "the tool call made before the stop is kept");
                AssertEqual("mcp__armada__status", kept[0].ToolName);
                AssertEqual("{\"verbose\":true}", kept[0].ArgumentsText, "its arguments are kept");
            }));

            cases.Add(CaseAsync("crashed_turn_keeps_tool_calls", "A turn whose runtime throws keeps the tool calls it already made on its error message", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_crash");
                Captain captain = await NewCaptainAsync(h, "usr_crash").ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Status?" }).ConfigureAwait(false);
                bool running = await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.EventsFor("usr_crash", "conversation.tool").Count >= 1), 10000).ConfigureAwait(false);
                AssertTrue(running, "the tool call streamed");
                h.Runner.Gate.TrySetException(new InvalidOperationException("runtime crashed"));
                await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                ConversationMessage last = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                AssertEqual(ConversationMessageKindEnum.Error, last.Kind, "error message");
                AssertContains("runtime crashed", last.ContentText);
                List<ConversationToolCall> kept = await h.ToolCallsAsync(owner, last).ConfigureAwait(false);
                AssertEqual(1, kept.Count, "the tool call made before the crash is kept");
                AssertEqual("call_1", kept[0].CallId);
                AssertEqual("failed", AskTurnEventPayload.From(h.EventsFor("usr_crash", "turn.changed").Last().Payload).State, "failed turn.changed");
            }));

            foreach (bool stopped in new[] { true, false })
            {
                string end = stopped ? "stopped" : "failed";
                cases.Add(CaseAsync("unstored_end_of_" + end + "_turn_is_logged", "When the last message of a " + end + " turn cannot be stored, a warning names the turn, the conversation and the error, and the turn still ends", async () =>
                {
                    using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                    string log = Path.Combine(TestTemp.NewDirectory("ask-log"), "log.txt");
                    h.Logging.Settings.LogFilename = log;
                    h.Logging.Settings.FileLogging = SyslogLogging.FileLoggingMode.SingleLogFile;
                    h.Logging.Warn("capture probe");
                    AuthContext owner = AskTestHarness.User("usr_unstored");
                    Captain captain = await NewCaptainAsync(h, "usr_unstored").ConfigureAwait(false);
                    Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                    h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    string turnId = (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Status?" }).ConfigureAwait(false)).Response!.TurnId!;
                    AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.EventsFor("usr_unstored", "conversation.tool").Count >= 1), 10000).ConfigureAwait(false), "the tool call streamed");

                    // The tool call of the turn can no longer be stored: the conversation it belongs to is gone.
                    await h.Db.Driver.Conversations.DeleteAsync(thread.TenantId!, thread.UserId!, thread.Id).ConfigureAwait(false);
                    if (stopped) h.Runner.Gate.TrySetCanceled();
                    else h.Runner.Gate.TrySetException(new InvalidOperationException("runtime crashed"));
                    await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                    string expected = "could not store the last message of " + end + " turn " + turnId + " in conversation " + thread.Id + ": ";
                    string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                    AssertContains("capture probe", text, "the log file records warnings");
                    AssertContains(expected, text);
                    AssertContains("Exception", text.Substring(text.IndexOf(expected, StringComparison.Ordinal) + expected.Length).Split('\n')[0], "the warning carries the error");
                    AssertEqual(stopped ? "cancelled" : "failed", AskTurnEventPayload.From(h.EventsFor("usr_unstored", "turn.changed").Last().Payload).State, "the turn ends as before");
                }));
            }

            foreach (bool stopped in new[] { true, false })
            {
                string end = stopped ? "stopped" : "failed";
                cases.Add(CaseAsync("stored_end_of_" + end + "_turn_logs_no_failure", "When the last message of a " + end + " turn is stored, no warning claims that it was not", async () =>
                {
                    using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                    string log = Path.Combine(TestTemp.NewDirectory("ask-log"), "log.txt");
                    h.Logging.Settings.LogFilename = log;
                    h.Logging.Settings.FileLogging = SyslogLogging.FileLoggingMode.SingleLogFile;
                    h.Logging.Warn("capture probe");
                    AuthContext owner = AskTestHarness.User("usr_stored");
                    Captain captain = await NewCaptainAsync(h, "usr_stored").ConfigureAwait(false);
                    Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                    h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Status?" }).ConfigureAwait(false);
                    AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.EventsFor("usr_stored", "conversation.tool").Count >= 1), 10000).ConfigureAwait(false), "the tool call streamed");

                    if (stopped) h.Runner.Gate.TrySetCanceled();
                    else h.Runner.Gate.TrySetException(new InvalidOperationException("runtime crashed"));
                    await WaitForTurnEndAsync(h, thread.Id).ConfigureAwait(false);

                    ConversationMessage last = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!.Messages.Last();
                    AssertContains(stopped ? "Stopped before" : "runtime crashed", last.ContentText, "the last message is stored");
                    string text = await File.ReadAllTextAsync(log).ConfigureAwait(false);
                    AssertContains("capture probe", text, "the log file records warnings");
                    AssertFalse(text.Contains("could not store the last message", StringComparison.Ordinal), "no warning about a message that was stored");
                }));
            }

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Ask Turn Coordinator", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<Turn> SendAsync(AskTestHarness h, AuthContext owner, string conversationId, string content)
        {
            string turnId = (await h.Turns.SendMessageAsync(owner, conversationId, new ConversationMessageSendRequest { Content = content }).ConfigureAwait(false)).Response!.TurnId!;
            await WaitForTurnEndAsync(h, conversationId).ConfigureAwait(false);
            return (await h.Db.Driver.Turns.ReadAsync(turnId).ConfigureAwait(false))!;
        }

        private static async Task WaitUntilRunningAsync(AskTestHarness h, string turnId)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                if ((await h.Db.Driver.Turns.ReadAsync(turnId).ConfigureAwait(false))?.State == TurnStateEnum.Running) return;
                await Task.Delay(50).ConfigureAwait(false);
            }
            throw new InvalidOperationException("The turn did not start.");
        }

        private static async Task<Captain> NewCaptainAsync(AskTestHarness h, string userId)
        {
            return await h.Db.Driver.Captains.CreateAsync(new Captain("captain-" + userId) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
        }

        private static async Task WaitForTurnEndAsync(AskTestHarness h, string conversationId)
        {
            bool done = await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(conversationId) == null), 10000).ConfigureAwait(false);
            AssertTrue(done, "turn finished");
            await Task.Delay(50).ConfigureAwait(false);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
