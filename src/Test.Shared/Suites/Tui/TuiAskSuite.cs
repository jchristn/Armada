namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Ask;
    using Armada.Tui.Screens.Ask;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui.Bodies;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Ask Armada (W2) headless: the conversation list (render, search, archive, rename, pin, delete, paging, read marking),
    /// every message kind, streaming from a scripted event source, confirm card decisions (and that a decided status
    /// never regresses), live work card updates, the composer (optimistic send, history, newline, stop with the forced
    /// end), older pages, reconnect refetch, the header (auto-approve, captain picker, no-MCP note, summarize), the dock,
    /// and "Ask about this".
    /// </summary>
    public sealed class TuiAskSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Ask";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "thread_list_rows", "The thread list shows pinned first, unread, working, replying, and archived", () =>
            {
                AskFixtures fx = new AskFixtures();
                Conversation pinned = AskFixtures.Thread("ath_1", "TUIKit fixes");
                pinned.Pinned = true;
                Conversation unread = AskFixtures.Thread("ath_2", "Greeting rollout");
                unread.UnreadCount = 3;
                unread.ActiveWorkCount = 1;
                Conversation replying = AskFixtures.Thread("ath_3", "Billing cleanup");
                replying.ActiveTurnId = "atn_9";
                fx.AddThread(pinned).AddThread(unread).AddThread(replying);
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/executives", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AssertTrue(host.PumpUntil(() => ask.Threads.Count == 3), "threads loaded");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "CONVERSATIONS", "list heading");
                    TuiCase.Contains(frame, "^ TUIKit fixes", "pinned marker");
                    TuiCase.Contains(frame, "Greeting rollout", "row");
                    TuiCase.Contains(frame, " 3", "unread badge");
                    TuiCase.Contains(frame, "* Working", "working marker");
                    TuiCase.Contains(frame, "Replying...", "replying marker");
                    TuiCase.Contains(frame, "[ ] Show archived (A)", "archived toggle");
                    List<Conversation> sorted = AskThreadListLogic.Sort(new List<Conversation> { unread, pinned });
                    AssertEqual("ath_1", sorted[0].Id, "pinned sorts first");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "thread_list_actions", "Search, archive, rename, pin, delete, and new from the list", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes")).AddThread(AskFixtures.Thread("ath_2", "Other"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/executives", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    ask.SearchDebounceMs = 0;
                    host.PumpUntil(() => ask.Threads.Count == 2);
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    screen.Scope.Focus(screen.ThreadList);
                    host.Press("/").Type("tui");
                    AssertTrue(host.PumpUntil(() => fx.Stub.BodiesFor<ConversationEnumerateQuery>("POST", "/api/v1/conversations/enumerate").Any(q => q.Search == "tui")), "server-side search");
                    host.Press("enter").Press("A");
                    AssertTrue(host.PumpUntil(() => fx.Stub.BodiesFor<ConversationEnumerateQuery>("POST", "/api/v1/conversations/enumerate").Any(q => q.IncludeArchived)), "archived toggle reloads");
                    AssertTrue(ask.IncludeArchived, "archived shown");
                    ask.SetSearch("");
                    host.PumpUntil(() => ask.Query.Length == 0);
                    host.Press("home").Press("e");
                    AssertNotNull(screen.ThreadList.RenamingId, "inline rename");
                    host.Press("ctrl+u").Type("Renamed").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Threads.Any(t => t.Title == "Renamed")), "renamed through PUT");
                    host.Press("p");
                    AssertTrue(host.PumpUntil(() => ask.Threads.Any(t => t.Pinned)), "pinned through PUT");
                    host.Press("del");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "delete confirm");
                    TuiCase.Contains(host.Screen(), "Its messages and action history are removed", "dashboard delete text");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => ask.Threads.Count == 1), "deleted");
                    AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Conversation deleted.") && fx.Stub.CountFor("DELETE", "/api/v1/conversations/ath_1") + fx.Stub.CountFor("DELETE", "/api/v1/conversations/ath_2") == 1), "toast");
                    screen = (AskScreen)host.Tui.Shell.Screen!;
                    screen.Scope.Focus(screen.ThreadList);
                    host.Press("n");
                    AssertEqual("/executives", host.Tui.Context.Router.Current!.FullPath, "new conversation route");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "thread_list_paging", "Paging loads the next page when the cursor reaches Load more", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "First"));
                fx.Stub.On("POST", "/api/v1/conversations/enumerate", body => JsonHelper.Deserialize<ConversationEnumerateQuery>(body).Skip > 0
                    ? StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"Success\":true,\"Skip\":50,\"MaxResults\":50,\"TotalRecords\":2,\"Objects\":[{\"Id\":\"ath_2\",\"Title\":\"Second\"}]}")
                    : StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"Success\":true,\"ContinuationToken\":\"next\",\"MaxResults\":50,\"TotalRecords\":2,\"Objects\":[{\"Id\":\"ath_1\",\"Title\":\"First\"}]}"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/executives", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AssertTrue(host.PumpUntil(() => ask.ListHasMore), "has more");
                    TuiCase.Contains(host.Screen(), "[Load more]", "load more row");
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    screen.Scope.Focus(screen.ThreadList);
                    host.Press("end");
                    AssertTrue(host.PumpUntil(() => ask.Threads.Count == 2), "second page merged");
                    AssertFalse(ask.ListHasMore, "no more pages");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "read_marking", "Opening a thread marks it read, never while the terminal is unfocused", () =>
            {
                AskFixtures fx = new AskFixtures();
                Conversation t = AskFixtures.Thread("ath_1", "TUIKit fixes");
                t.UnreadCount = 2;
                fx.AddThread(t, AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "hello"));
                fx.AddThread(AskFixtures.Thread("ath_2", "Other"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/conversations/ath_1", fx.Stub))
                {
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/read") >= 1), "read on open");
                    int before = fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/read");
                    host.Tui.Context.Notifications.TerminalFocused = false;
                    Conversation bumped = AskFixtures.Thread("ath_1", "TUIKit fixes");
                    bumped.UnreadCount = 1;
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.changed", new ConversationChangedEvent { ConversationId = "ath_1", Conversation = bumped }));
                    host.Pump();
                    System.Threading.Thread.Sleep(100);
                    host.Pump();
                    AssertEqual(before, fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/read"), "not while unfocused");
                    host.Tui.Ask.OnTerminalFocusChanged(true);
                    host.Tui.Context.Notifications.TerminalFocused = true;
                    host.Tui.Ask.OnTerminalFocusChanged(true);
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/read") > before), "read when focus returns");
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.changed", new ConversationChangedEvent { ConversationId = "ath_1", Conversation = bumped }));
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/read") > before + 1), "read on conversation.changed with unread");
                    AssertEqual(0, host.Tui.Ask.Threads.First(x => x.Id == "ath_1").UnreadCount, "open thread unread stays zero");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "replies_name_the_executive", "A reply is labelled with the conversation's executive, the captain beside it, and the message box says whom it goes to", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.Stub.Page("/api/v1/executives/enumerate", "[{\"Id\":\"emp_ask\",\"Name\":\"Ask Armada\",\"IsBuiltIn\":true},{\"Id\":\"emp_vp\",\"Name\":\"VP of Product\",\"Title\":\"VP of Product\"}]");
                ConversationMessage reply = AskFixtures.Message("amg_2", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "Started.");
                reply.CaptainId = "cpt_1";
                reply.DurationMs = 4200;
                Conversation thread = AskFixtures.Thread("ath_1", "Partial refunds");
                thread.EmployeeId = "emp_vp";
                fx.AddThread(thread, AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "Go"), reply);
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/conversations/ath_1", fx.Stub))
                {
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Count == 2 && host.Tui.Ask.Executives.All.Count == 2), "loaded");
                    AssertTrue(host.WaitForText("VP of Product (claude-1)  4.2s"), "the executive speaks, its captain beside it\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "Message VP of Product, or type / for commands", "whom the message goes to");
                    TuiCase.Contains(screen.Transcript.ConversationMarkdown(), "**VP of Product**: Started.", "the copied conversation names the executive too");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "greeting_names_the_executive", "A new conversation's greeting names the executive that answers, the built-in one when none is chosen, as the dashboard does", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.Threads.Clear();
                fx.Stub.Page("/api/v1/executives/enumerate", "[{\"Id\":\"emp_ceo\",\"Name\":\"CEO\",\"IsBuiltIn\":true},{\"Id\":\"emp_vp\",\"Name\":\"VP of Product\"}]");
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/executives", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AssertTrue(host.PumpUntil(() => ask.Captains.Count > 0 && ask.Executives.All.Count == 2), "loaded");
                    AssertTrue(host.WaitForText("CEO answers questions about your fleet"), "the built-in executive answers\n" + host.Screen());
                    TuiCase.NotContains(host.Screen(), "claude-1 answers questions", "not the captain");
                    ask.ChooseExecutive("emp_vp");
                    AssertTrue(host.WaitForText("VP of Product answers questions about your fleet"), "the chosen executive answers\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "message_kinds", "Every message kind renders like the dashboard", () =>
            {
                AskFixtures fx = new AskFixtures();
                Proposal pending = AskFixtures.Proposal("aap_1", "ath_1", "dispatch", ProposalStatusEnum.Pending);
                Proposal executed = AskFixtures.Proposal("aap_2", "ath_1", "status", ProposalStatusEnum.Executed);
                executed.Source = ProposalSourceEnum.QuickAction;
                executed.SummaryText = "Summarize all active work";
                ConversationMessage user = AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "dispatch a voyage please");
                ConversationMessage reply = AskFixtures.Message("amg_2", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "Here is the **plan**:\n\n- step one\n- step two");
                reply.CaptainId = "cpt_1";
                reply.DurationMs = 4200;
                reply.ThinkingText = "Considering the vessel";
                ConversationToolCall call = new ConversationToolCall();
                call.Id = "atc_1";
                call.MessageId = "amg_2";
                call.ConversationId = "ath_1";
                call.CallId = "call_1";
                call.ToolName = "mcp__armada__enumerate";
                call.ArgumentsText = "{\"entityType\":\"vessels\"}";
                call.ResultText = "{\"count\":2}";
                call.Ok = true;
                call.ElapsedMs = 120;
                fx.SetToolCalls(reply, call);
                ConversationMessage empty = AskFixtures.Message("amg_3", "ath_1", 3, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "");
                ConversationMessage proposal = AskFixtures.Message("amg_4", "ath_1", 4, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.ActionProposal, "");
                proposal.ProposalId = "aap_1";
                proposal.Proposal = pending;
                ConversationMessage result = AskFixtures.Message("amg_5", "ath_1", 5, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.ActionResult, "Status ran.");
                result.ProposalId = "aap_2";
                result.Proposal = executed;
                ConversationMessage update = AskFixtures.Message("amg_6", "ath_1", 6, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.WorkUpdate, "Mission \"Mission 1\" landed.");
                ConversationMessage summary = AskFixtures.Message("amg_7", "ath_1", 7, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.Summary, "We dispatched one voyage.");
                ConversationMessage error = AskFixtures.Message("amg_8", "ath_1", 8, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.Error, "The captain could not be reached.");
                ConversationMessage system = AskFixtures.Message("amg_9", "ath_1", 9, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.Text, "Captain changed to claude-1.");
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), user, reply, empty, proposal, result, update, summary, error, system);
                using (TuiTestHost host = TuiCase.SignedIn(140, 80, "/conversations/ath_1", fx.Stub))
                {
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Count == 9 && host.Tui.Ask.Conversation.ToolCalls.ContainsKey("amg_2")), "loaded with the paged tool calls");
                    screen.Transcript.Layout(110);
                    string text = String.Join("\n", screen.Transcript.PlainLines());
                    TuiCase.Contains(text, "You", "user label");
                    TuiCase.Contains(text, "dispatch a voyage please", "user text");
                    TuiCase.Contains(text, "[ok] mcp__armada__enumerate", "tool chip");
                    TuiCase.Contains(text, "120ms", "tool time");
                    TuiCase.Contains(text, "claude-1  4.2s", "captain name and duration");
                    TuiCase.Contains(text, "> Thinking", "collapsed thinking");
                    TuiCase.Contains(text, "step one", "markdown list");
                    TuiCase.NotContains(text, "**plan**", "markdown rendered");
                    TuiCase.Contains(text, "Approval needed  dispatch  Proposed by the captain", "pending card heading");
                    TuiCase.Contains(text, "Dispatch voyage \"Fix tables\" to Alpha (1 mission)", "summary");
                    TuiCase.Contains(text, "Nothing runs until you approve. Expires", "expiry");
                    TuiCase.Contains(text, "[Approve] (a)   [Deny] (r)   [Arguments] (x)", "decision buttons and keys");
                    TuiCase.Contains(text, "* Action result", "action result");
                    TuiCase.Contains(text, "Quick action", "quick action source");
                    TuiCase.Contains(text, "Ran successfully.", "executed outcome");
                    TuiCase.Contains(text, "- Progress update", "milestone");
                    TuiCase.Contains(text, "= Conversation summary", "summary kind");
                    TuiCase.Contains(text, "! Error", "error kind");
                    TuiCase.Contains(text, "The captain could not be reached.", "error text");
                    TuiCase.Contains(text, "Captain changed to claude-1.", "system text");
                    AssertFalse(screen.Transcript.Blocks.Any(b => b.Key == "amg_3"), "empty assistant reply hidden");
                    screen.Transcript.ViewState.Toggle(screen.Transcript.ViewState.ExpandedTools, "amg_2");
                    screen.Transcript.ViewState.Toggle(screen.Transcript.ViewState.ExpandedThinking, "amg_2");
                    screen.Transcript.ViewState.Toggle(screen.Transcript.ViewState.ExpandedArguments, "aap_1");
                    screen.Transcript.Layout(110);
                    text = String.Join("\n", screen.Transcript.PlainLines());
                    TuiCase.Contains(text, "\"entityType\": \"vessels\"", "expanded tool arguments");
                    TuiCase.Contains(text, "Considering the vessel", "expanded thinking");
                    TuiCase.Contains(text, "\"vesselId\": \"vsl_a\"", "expanded proposal arguments");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "work_report_label", "The captain's report of finished work reads like a reply tagged [Report]; the final milestone shows its outcome; older replies are untagged", () =>
            {
                AskFixtures fx = new AskFixtures();
                ConversationMessage question = AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "run Test.Automated in DocConverter");
                ConversationMessage reply = AskFixtures.Message("amg_2", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "I proposed a dispatch.");
                reply.CaptainId = "cpt_1";
                ConversationMessage result = AskFixtures.Message("amg_3", "ath_1", 3, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.ActionResult, "Dispatch voyage: done.");
                result.TrackedWorkId = "atw_1";
                ConversationMessage final = AskFixtures.Message("amg_4", "ath_1", 4, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.WorkUpdate,
                    "Voyage \"Run tests\" finished (1 of 1 missions done).\n\n**Outcome** (took 3m 12s)\n- Mission \"Run Test.Automated\" on DocConverter: complete, landed. Took 3m 05s.\n  - Captain's final message: \"All 412 tests passed.\"");
                final.TrackedWorkId = "atw_1";
                ConversationMessage report = AskFixtures.Message("amg_5", "ath_1", 5, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.WorkReport, "Done: all 412 tests passed in DocConverter.");
                report.CaptainId = "cpt_1";
                report.TrackedWorkId = "atw_1";
                report.DurationMs = 3100;
                ConversationMessage reserved = AskFixtures.Message("amg_6", "ath_1", 6, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.WorkReport, "");
                reserved.CaptainId = "cpt_1";
                fx.AddThread(AskFixtures.Thread("ath_1", "Tests"), question, reply, result, final, report, reserved);
                using (TuiTestHost host = TuiCase.SignedIn(140, 60, "/conversations/ath_1", fx.Stub))
                {
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => host.Tui.Ask.Conversation.Messages.Count == 6), "loaded");
                    screen.Transcript.Layout(110);
                    List<string> lines = screen.Transcript.PlainLines().ToList();
                    string text = String.Join("\n", lines);
                    AssertTrue(lines.Any(l => l.Contains("claude-1  [Report]  3.1s", StringComparison.Ordinal)), "the report is a captain reply tagged [Report]\n" + text);
                    TuiCase.Contains(text, "Done: all 412 tests passed in DocConverter.", "report text");
                    AssertEqual(1, lines.Count(l => l.Contains("[Report]", StringComparison.Ordinal)), "only the report is tagged (the plain reply and the empty reservation are not)");
                    TuiCase.Contains(text, "I proposed a dispatch.", "older reply still renders");
                    TuiCase.Contains(text, "- Progress update", "final milestone");
                    TuiCase.Contains(text, "Outcome (took 3m 12s)", "the outcome heading renders as Markdown");
                    TuiCase.Contains(text, "Mission \"Run Test.Automated\" on DocConverter: complete, landed. Took 3m 05s.", "the mission outcome");
                    TuiCase.Contains(text, "Captain's final message: \"All 412 tests passed.\"", "the captain's final message");
                    AssertFalse(screen.Transcript.Blocks.Any(b => b.Key == "amg_6"), "an empty report reservation is hidden");
                    AssertEqual("amg_3", host.Tui.Ask.Conversation.WorkCardHosts()["atw_1"], "the live card stays on the message that started the work");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "turn_statistics", "A selected captain reply offers i Statistics in the status bar; i shows the full set (or an older reply's fallback) and hides it again", () =>
            {
                AskFixtures fx = new AskFixtures();
                ConversationMessage question = AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "how is the fleet?");
                ConversationMessage older = AskFixtures.Message("amg_2", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "Older reply.");
                older.CaptainId = "cpt_1";
                older.DurationMs = 900;
                fx.SetToolCalls(older, new ConversationToolCall { CallId = "c9", ToolName = "armada_status", Ok = true, ResultText = "{}", ElapsedMs = 120 });
                ConversationMessage reply = AskFixtures.Message("amg_3", "ath_1", 3, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "All quiet.");
                reply.CaptainId = "cpt_1";
                reply.DurationMs = 2500;
                fx.SetToolCalls(reply, new ConversationToolCall { CallId = "c1", ToolName = "armada_status", Ok = true, ResultText = "{}", ElapsedMs = 250 });
                reply.Metrics = new CaptainChatMetrics
                {
                    TimeToFirstTokenMs = 400,
                    TimeToFirstTextMs = 1000,
                    StreamingMs = 2100,
                    TotalMs = 2500,
                    PromptTokens = 1050,
                    CompletionTokens = 120,
                    TotalTokens = 1170,
                    TokensPerSecond = 57.14,
                    CachedTokens = 900,
                    CostUsd = 0.0123,
                    TokensEstimated = false,
                    ToolCallCount = 1,
                    ToolTimeMs = 250
                };
                fx.AddThread(AskFixtures.Thread("ath_1", "Fleet"), question, older, reply);
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Count == 3 && ask.Conversation.ToolCalls.Count == 2), "loaded with the paged tool calls");
                    host.Press("esc");
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Transcript), "Esc moves to the transcript");
                    TuiCase.NotContains(StatusLine(host), "Statistics", "nothing selected yet");
                    host.Press("up");
                    AssertEqual("amg_3", screen.Transcript.SelectedKey, "Up selects the newest reply");
                    string status = StatusLine(host);
                    TuiCase.Contains(status, "i Statistics", "the selected reply's statistics are discoverable from the status bar");
                    TuiCase.NotContains(host.Screen(), "Turn statistics", "closed until asked for");

                    host.Press("i");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Turn statistics", "panel heading");
                    foreach (string expected in new[] { "time to first token", "400ms", "time to first text", "1.00s", "streaming", "2.10s", "tokens/sec", "57.1", "output tokens", "120", "input tokens", "1050", "cached tokens", "900", "$0.0123", "2.50s", "tool calls", "tool time", "250ms" })
                        TuiCase.Contains(frame, expected, "full set: " + expected);
                    TuiCase.Contains(StatusLine(host), "i Hide statistics", "the hint says how to close it");
                    host.Press("i");
                    TuiCase.NotContains(host.Screen(), "Turn statistics", "i hides it again");

                    host.Press("up");
                    AssertEqual("amg_2", screen.Transcript.SelectedKey, "the older reply");
                    TuiCase.Contains(StatusLine(host), "i Statistics", "an older reply has statistics too");
                    host.Press("i");
                    List<AskTurnStatistic> fallback = AskTurnStatistics.Rows(older, ask.Conversation.ToolCallsFor(older));
                    AssertEqual("total,toolCalls,toolTime", String.Join(",", fallback.Select(r => r.Key)), "older reply: total and its tool calls");
                    frame = host.Screen();
                    TuiCase.Contains(frame, "900ms", "older reply total");
                    TuiCase.Contains(frame, "120ms", "older reply tool time");

                    host.Press("up");
                    AssertEqual("amg_1", screen.Transcript.SelectedKey, "the user's message");
                    TuiCase.NotContains(StatusLine(host), "Statistics", "a user message has no statistics");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "wait_reason_wraps", "Why a message waits wraps in a narrow terminal, so whom to ask is not cut off", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "Refunds"), AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "refunds?"));
                using (TuiTestHost host = TuiCase.SignedIn(80, 30, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    EventPump events = host.Tui.Context.Events;
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Count == 1), "loaded");
                    events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"state\":\"started\"}"));
                    events.Inject(AskFixtures.EventJson("employee.inbox.changed", "{\"conversationId\":\"ath_1\",\"queuedMessageIds\":[\"amg_1\"],\"waitDetail\":\"CEO cannot answer you: no captain (AI agent) may work for you here. A message waits until this changes. No captain may work for you here. A message waits until this changes. Ask: admin@armada.\"}"));
                    host.Pump();
                    AssertTrue(host.WaitForText("Ctrl+C Stop"), "the waiting line");
                    ActivitySystem.TuiScreenDump.Write("ask-wait-reason", host.Screen());
                    string frame = host.Screen().Replace("\n", " ").Replace("│", " ");
                    TuiCase.Contains(System.Text.RegularExpressions.Regex.Replace(frame, " +", " "), "Ask: admin@armada", "whom to ask is on screen\n" + host.Screen());
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "streaming","A scripted turn streams chunks, tools, and thinking, then the persisted reply replaces it", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "status?"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    EventPump events = host.Tui.Context.Events;
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Count == 1), "loaded");
                    events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"state\":\"started\"}"));
                    host.Pump();
                    AssertTrue(ask.Conversation.TurnActive, "turn active");
                    AssertTrue(host.WaitForText("Ctrl+C Stop"), "waiting line and stop hint");
                    events.Inject(AskFixtures.EventJson("conversation.thinking", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"delta\":\"Looking at the fleet\"}"));
                    events.Inject(AskFixtures.EventJson("conversation.tool", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"phase\":\"started\",\"id\":\"c1\",\"name\":\"mcp__armada__status\",\"arguments\":{}}"));
                    host.Pump();
                    TuiCase.Contains(host.Screen(), "[..] mcp__armada__status", "running chip");
                    events.Inject(AskFixtures.EventJson("conversation.tool", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"phase\":\"completed\",\"id\":\"c1\",\"ok\":true,\"elapsedMs\":42,\"result\":{\"active\":3}}"));
                    events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"delta\":\"Three things are running:\\n\\n- voyage A\\n\"}"));
                    events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"delta\":\"- voyage B\\n\\n```\\ncode line\"}"));
                    host.Pump();
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "[ok] mcp__armada__status", "completed chip");
                    TuiCase.Contains(frame, "Looking at the fleet", "live thinking shown");
                    TuiCase.Contains(frame, "voyage A", "streamed list item");
                    TuiCase.Contains(frame, "voyage B", "second chunk");
                    TuiCase.Contains(frame, "code line", "unclosed code block still shows");
                    TuiCase.Contains(frame, "replying...", "live label");
                    TuiCase.Contains(frame, "first token", "metrics line");
                    TuiCase.NotContains(frame, "- voyage A- voyage B", "newlines kept while streaming");
                    events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"state\":\"completed\",\"messageId\":\"amg_2\"}"));
                    ConversationMessage persisted = AskFixtures.Message("amg_2", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "Three things are running:\n\n- voyage A\n- voyage B");
                    persisted.CaptainId = "cpt_1";
                    events.Inject(AskFixtures.Event("conversation.message", new ConversationMessageEvent { ConversationId = "ath_1", Message = persisted }));
                    host.Pump();
                    AssertFalse(ask.Conversation.TurnActive, "turn finished");
                    AssertNull(ask.Conversation.Streaming, "stream replaced by the persisted reply");
                    AssertTrue(ask.Conversation.Metrics.ContainsKey("amg_2"), "metrics kept for the reply");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/messages/enumerate") >= 2), "newest page refetched after the turn");
                    events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"delta\":\"late\"}"));
                    host.Pump();
                    TuiCase.NotContains(host.Screen(), "late", "late chunk for a closed turn ignored");
                    events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_2\",\"state\":\"failed\",\"error\":\"runtime exited 1\"}"));
                    AssertTrue(host.WaitForText("The captain turn failed: runtime exited 1"), "failure shown");
                    events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_other\",\"turnId\":\"atn_9\",\"delta\":\"elsewhere\"}"));
                    host.Pump();
                    TuiCase.NotContains(host.Screen(), "elsewhere", "other threads ignored");
                    AssertTrue(ask.Activity["ath_other"].Replying, "other thread shows replying in the list");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "confirm_decisions", "Confirm cards approve and deny with a and r; a decided status never regresses", () =>
            {
                AskFixtures fx = new AskFixtures();
                Proposal pending = AskFixtures.Proposal("aap_1", "ath_1", "dispatch", ProposalStatusEnum.Pending);
                ConversationMessage proposal = AskFixtures.Message("amg_4", "ath_1", 4, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.ActionProposal, "");
                proposal.ProposalId = "aap_1";
                proposal.Proposal = pending;
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), proposal);
                fx.Pending["ath_1"] = new List<Proposal> { pending };
                fx.Decisions(pending);
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Proposals.ContainsKey("aap_1")), "loaded");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 1), "pending proposal in the approvals queue");
                    host.Press("esc");
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Transcript), "Esc moves to the transcript");
                    AssertEqual("amg_4", screen.Transcript.SelectedKey, "newest pending card focused");
                    host.Press("x");
                    TuiCase.Contains(host.Screen(), "\"missions\": [", "arguments expanded");
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/proposals/aap_1/approve") == 1), "approve call");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Proposals["aap_1"].Status == ProposalStatusEnum.Executed), "executed");
                    AssertTrue(host.WaitForText("Ran "), "outcome shown");
                    AssertEqual(0, host.Tui.Context.Approvals.Count, "left the queue");
                    Proposal stale = AskFixtures.Proposal("aap_1", "ath_1", "dispatch", ProposalStatusEnum.Pending);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_1", Proposal = stale }));
                    host.Pump();
                    AssertEqual(ProposalStatusEnum.Executed, ask.Conversation.Proposals["aap_1"].Status, "stale Pending ignored");
                    Proposal staleApproved = AskFixtures.Proposal("aap_1", "ath_1", "dispatch", ProposalStatusEnum.Approved);
                    AssertEqual(ProposalStatusEnum.Executed, AskConversation.MergeProposal(ask.Conversation.Proposals["aap_1"], staleApproved).Status, "stale Approved ignored");

                    Proposal second = AskFixtures.Proposal("aap_2", "ath_1", "cancel_voyage", ProposalStatusEnum.Pending);
                    fx.Decisions(second);
                    ConversationMessage secondMessage = AskFixtures.Message("amg_5", "ath_1", 5, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.ActionProposal, "");
                    secondMessage.ProposalId = "aap_2";
                    secondMessage.Proposal = second;
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.message", new ConversationMessageEvent { ConversationId = "ath_1", Message = secondMessage }));
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_1", Proposal = second }));
                    host.Pump();
                    screen.Transcript.SelectNewestPending();
                    host.Press("r");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Proposals["aap_2"].Status == ProposalStatusEnum.Rejected), "rejected");
                    AssertTrue(host.WaitForText("Denied. Nothing was run."), "deny outcome");
                    foreach (ProposalStatusEnum s in new[] { ProposalStatusEnum.Approved, ProposalStatusEnum.Expired, ProposalStatusEnum.Failed })
                    {
                        Proposal p = AskFixtures.Proposal("aap_s", "ath_1", "dispatch", s);
                        p.ErrorText = s == ProposalStatusEnum.Failed ? "Vessel not found" : null;
                        string card = String.Join("\n", AskCardRenderer.ConfirmCard(p, false, false, false, host.Tui.Context.Theme.Current, host.Tui.Context.Loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                        string expected = s == ProposalStatusEnum.Approved ? "Approved. Running now..." : s == ProposalStatusEnum.Expired ? "Expired without running." : "Vessel not found";
                        TuiCase.Contains(card, expected, s + " outcome");
                    }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "proposal_other_thread", "A proposal in a background thread joins the approvals queue with an actionable toast", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes")).AddThread(AskFixtures.Thread("ath_2", "Greeting rollout"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/missions", fx.Stub))
                {
                    host.PumpUntil(() => host.Tui.Ask.Threads.Count == 2);
                    int arrived = 0;
                    host.Tui.Context.Approvals.Arrived += (s, e) => arrived++;
                    Proposal p = AskFixtures.Proposal("aap_9", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = p }));
                    host.Pump();
                    AssertEqual(1, host.Tui.Context.Approvals.Count, "queued");
                    AssertEqual(1, arrived, "attention raised once");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Waiting for your approval: Dispatch voyage", "the toast says what would happen, as the inbox does");
                    AssertFalse(frame.Contains("Approval needed in", StringComparison.Ordinal), "the name of a tool is not a title");
                    TuiCase.Contains(frame, "[!1 Needs You]", "header count");
                    host.Press("ctrl+o");
                    AssertEqual("/conversations/ath_2", host.Tui.Context.Router.Current!.FullPath, "toast opens the conversation");
                    Proposal done = AskFixtures.Proposal("aap_9", "ath_2", "dispatch", ProposalStatusEnum.Expired);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = done }));
                    host.Pump();
                    AssertEqual(0, host.Tui.Context.Approvals.Count, "expired leaves the queue");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "work_cards", "Live work cards update from conversation.work with progress, counts, rows, and drill-down", () =>
            {
                AskFixtures fx = new AskFixtures();
                TrackedWork work = new TrackedWork();
                work.Id = "atw_1";
                work.ConversationId = "ath_1";
                work.EntityType = TrackedEntityTypeEnum.Voyage;
                work.EntityId = "vyg_1";
                work.Title = "Fix tables";
                work.Status = "InProgress";
                ConversationMessage result = AskFixtures.Message("amg_5", "ath_1", 5, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.ActionResult, "Dispatched.");
                result.TrackedWorkId = "atw_1";
                ConversationMessage milestone = AskFixtures.Message("amg_6", "ath_1", 6, ConversationMessageRoleEnum.System, ConversationMessageKindEnum.WorkUpdate, "Work started.");
                milestone.TrackedWorkId = "atw_1";
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), result, milestone);
                fx.Work["ath_1"] = new List<TrackedWork> { work };
                TrackedWorkSnapshot first = fx.ServeWorkRows("ath_1", "atw_1", AskFixtures.VoyageSnapshot("atw_1", "ath_1", "InProgress", true, "InProgress", "Pending"));
                fx.Stub.On("GET", "/api/v1/conversations/ath_1/work/atw_1", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, Armada.Client.ArmadaJson.Serialize(first)));
                using (TuiTestHost host = TuiCase.SignedIn(140, 60, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Snapshots.ContainsKey("atw_1") && ask.Conversation.WorkRowsFor("atw_1")?.Missions.Count == 2), "snapshot and its paged rows fetched for the card");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Voyage  Fix tables", "card heading");
                    TuiCase.Contains(frame, "0 of 2 finished", "progress");
                    TuiCase.Contains(frame, "Work in this conversation (1 active of 1, w)", "work strip");
                    TuiCase.Contains(frame, "[Show live card] Enter", "milestone links to the card");
                    TrackedWorkSnapshot next = fx.ServeWorkRows("ath_1", "atw_1", AskFixtures.VoyageSnapshot("atw_1", "ath_1", "InProgress", true, "Landed", "Failed"));
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.work", new TrackedWorkEvent { ConversationId = "ath_1", TrackedWorkId = "atw_1", Snapshot = next }));
                    AssertTrue(host.PumpUntil(() => ask.Conversation.WorkRowsFor("atw_1")?.Missions.Any(m => m.Status == "Failed") == true), "rows read again after conversation.work");
                    frame = host.Screen();
                    TuiCase.Contains(frame, "2 of 2 finished, 1 failed", "progress update");
                    TuiCase.Contains(frame, "Landed 1", "counts by status");
                    TuiCase.Contains(frame, "Tests failed", "failure reason");
                    TuiCase.Contains(frame, "Landing: Landed", "landing outcome");
                    TuiCase.Contains(frame, "https://example.com/pr/1", "pull request");
                    TrackedWorkSnapshot done = fx.ServeWorkRows("ath_1", "atw_1", AskFixtures.VoyageSnapshot("atw_1", "ath_1", "Complete", false, "Landed", "Landed"));
                    host.Tui.Context.Events.Inject(AskFixtures.Event("conversation.work", new TrackedWorkEvent { ConversationId = "ath_1", TrackedWorkId = "atw_1", Snapshot = done }));
                    host.Pump();
                    AssertTrue(host.WaitForText("1 finished"), "strip shows finished");
                    AssertFalse(AskThreadListLogic.IsWorking(ask.Threads.First(), ask.Activity), "thread no longer working");
                    host.Press("esc");
                    host.Press("w");
                    AssertEqual("amg_5", screen.Transcript.SelectedKey, "w jumps to the hosting card");
                    host.Press("down");
                    AssertEqual(0, screen.Transcript.SelectedRow, "row focus");
                    host.Tui.Context.External.UrlOpener = u => true;
                    host.Press("o");
                    AssertEqual("https://example.com/pr/1", host.Tui.Context.External.LastUrl, "o opens the PR");
                    host.Press("enter");
                    AssertEqual("/missions/msn_1", host.Tui.Context.Router.Current!.FullPath, "Enter opens the mission");
                    AssertEqual("/fleet-actions/runs/far_1", AskWorkLogic.Route(TrackedEntityTypeEnum.FleetActionRun, "far_1"), "run route");
                    AssertEqual("/vessels/import?batch=vib_1", AskWorkLogic.Route(TrackedEntityTypeEnum.VesselImportBatch, "vib_1"), "import route");
                    AssertEqual("/activity?source=jobs", AskWorkLogic.Route(TrackedEntityTypeEnum.Job, "job_1"), "job route");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "work_card_kinds", "Fleet action runs, jobs, and import batches render their cards", () =>
            {
                TrackedWorkSnapshot run = new TrackedWorkSnapshot();
                run.TrackedWorkId = "atw_2";
                run.EntityType = TrackedEntityTypeEnum.FleetActionRun;
                run.EntityId = "far_1";
                run.Title = "Bump deps";
                run.Status = "Running";
                TrackedWorkTargetSnapshot target = new TrackedWorkTargetSnapshot();
                target.Id = "fat_1";
                target.VesselId = "vsl_a";
                target.VesselName = "Alpha";
                target.Status = "Succeeded";
                target.MissionId = "msn_7";
                run.Targets.Add(target);
                TrackedWorkTargetSnapshot failed = new TrackedWorkTargetSnapshot();
                failed.Id = "fat_2";
                failed.VesselId = "vsl_b";
                failed.VesselName = "Beta";
                failed.Status = "Failed";
                failed.Reason = "exit 2";
                run.Targets.Add(failed);
                TrackedWorkSnapshot job = new TrackedWorkSnapshot();
                job.EntityType = TrackedEntityTypeEnum.Job;
                job.EntityId = "job_1";
                job.Title = "Evaluate health";
                job.Status = "Running";
                job.TotalCount = 10;
                job.CompletedCount = 4;
                TrackedWorkSnapshot import = new TrackedWorkSnapshot();
                import.EntityType = TrackedEntityTypeEnum.VesselImportBatch;
                import.EntityId = "vib_1";
                import.Title = "Import repos";
                import.Status = "Failed";
                import.State = TrackedWorkStateEnum.Failed;
                import.ErrorText = "Root not allowed";
                Armada.Tui.Theming.ArmadaTheme theme = Armada.Tui.Theming.ThemePalettes.Dark();
                LocalizationService loc = new LocalizationService();
                AskBlock b1 = new AskBlock();
                string r = String.Join("\n", AskCardRenderer.WorkCard(b1, null, run, new AskWorkRows { Targets = run.Targets.ToList(), TotalRecords = 2 }, false, 0, theme, loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                TuiCase.Contains(r, "Fleet action run  Bump deps", "run heading");
                TuiCase.Contains(r, "2 of 2 finished, 1 failed", "run progress counts terminal targets");
                TuiCase.Contains(r, "Alpha", "target row");
                TuiCase.Contains(r, "exit 2", "target reason");
                AssertEqual(2, b1.RowLines.Count, "target rows selectable");
                AssertEqual("/missions/msn_7", b1.RowRoutes[0], "target row opens its mission");
                TuiCase.NotContains(r, "Showing", "every row is on the card");
                string partial = String.Join("\n", AskCardRenderer.WorkCard(new AskBlock(), null, run, new AskWorkRows { Targets = run.Targets.ToList(), TotalRecords = 5 }, false, 0, theme, loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                TuiCase.Contains(partial, "Showing 2 of 5 rows", "a card with more rows than its first page says so");
                string j = String.Join("\n", AskCardRenderer.WorkCard(new AskBlock(), null, job, null, false, 0, theme, loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                TuiCase.Contains(j, "Background job  Evaluate health", "job heading");
                TuiCase.Contains(j, "4 of 10 finished", "job counters");
                string i = String.Join("\n", AskCardRenderer.WorkCard(new AskBlock(), null, import, null, false, 0, theme, loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                TuiCase.Contains(i, "Vessel import  Import repos", "import heading");
                TuiCase.Contains(i, "Root not allowed", "error text");
                string loading = String.Join("\n", AskCardRenderer.WorkCard(new AskBlock(), null, null, null, false, 0, theme, loc, DateTime.UtcNow, 90).Select(l => l.ToPlainString()));
                TuiCase.Contains(loading, "Loading live status...", "loading state");
            }));

            cases.Add(TuiCase.Sync(Suite, "black_box_card", "A black box card shows its chips, where and why, conflicting missions (rows that open the mission), recovery paths and follow-ups, and opens the entry", () =>
            {
                TrackedWorkSnapshot bb = new TrackedWorkSnapshot();
                bb.EntityType = TrackedEntityTypeEnum.BlackBox;
                bb.EntityId = "bbx_1";
                bb.Title = "Add retry";
                bb.Status = "LandingFailed";
                bb.State = TrackedWorkStateEnum.Failed;
                bb.ErrorText = "merge conflict in src/Sync/Runner.cs";
                ConversationBlackBoxCard card = new ConversationBlackBoxCard();
                card.Digest.EntryId = "bbx_1";
                card.Digest.MissionId = "msn_1";
                card.Digest.Phase = BlackBoxPhaseEnum.Landing;
                card.Digest.Step = BlackBoxStepEnum.TargetIntegration;
                card.Digest.Triage = BlackBoxTriageEnum.UserConfig;
                card.Digest.CaptureMode = BlackBoxCaptureModeEnum.Sweeper;
                card.Digest.SourceFile = "src/Armada.Core/Services/MissionLandingHandler.cs";
                card.Digest.Reason = "merge conflict in src/Sync/Runner.cs";
                card.Digest.Why.Add(new BlackBoxFinding { RuleId = "bbx-land-003", Statement = "Two missions edited the same file.", Confidence = BlackBoxConfidenceEnum.High });
                card.Digest.RecoveryPaths.Add(new BlackBoxRecoveryPath { Id = "bbx-land-003.rebase-retry", Rank = 1, Title = "Rebase and retry" });
                card.ConflictingMissions.Add(new BlackBoxConflictingMission { MissionId = "msn_2", Title = "Rename Sync.Run", CommitHash = "9b8e7d6c5a4f3e2d" });
                card.FollowUps.Add(new ConversationBlackBoxFollowUp { Name = "fix", Label = "Fix it", ToolName = "run_blackbox_recovery" });
                bb.BlackBox = card;
                AskBlock block = new AskBlock();
                string text = String.Join("\n", AskCardRenderer.WorkCard(block, null, bb, null, false, 0, Armada.Tui.Theming.ThemePalettes.Dark(), new LocalizationService(), DateTime.UtcNow, 100).Select(l => l.ToPlainString()));
                TuiCase.Contains(text, "Black box  Add retry", "heading");
                TuiCase.Contains(text, "Triage UserConfig", "triage chip");
                TuiCase.Contains(text, "Captured by Sweeper", "a sweeper capture says so");
                TuiCase.Contains(text, "MissionLandingHandler.cs", "where");
                TuiCase.Contains(text, "bbx-land-003", "why");
                TuiCase.Contains(text, "Rename Sync.Run 9b8e7d6c5a", "conflicting mission");
                TuiCase.Contains(text, "1. Rebase and retry (bbx-land-003.rebase-retry)", "recovery path");
                TuiCase.Contains(text, "Follow-ups: Fix it", "follow-ups");
                AssertEqual(1, block.RowRoutes.Count, "the conflicting mission is a selectable row");
                AssertEqual("/missions/msn_2", block.RowRoutes[0]);
                AssertEqual("/blackbox/bbx_1", AskWorkLogic.Route(TrackedEntityTypeEnum.BlackBox, "bbx_1"), "Enter opens the entry");
                AssertEqual("Black box", AskWorkLogic.EntityLabel(TrackedEntityTypeEnum.BlackBox));

                ConversationAction blackBox = new ConversationAction { Name = "blackbox", Command = "/blackbox", ToolName = "get_blackbox" };
                AssertEqual(AskQuickActionFormEnum.BlackBox, AskQuickActions.FormFor(blackBox));
                AssertTrue(AskQuickActions.TryParseBlackBox(" msn_1ab_C why did it fail? ", out string missionId, out string question), "mission id and question");
                AssertEqual("msn_1ab_C", missionId);
                AssertEqual("why did it fail?", question);
                AssertTrue(AskQuickActions.TryParseBlackBox("msn_only", out missionId, out question), "mission id only");
                AssertEqual("", question);
                AssertFalse(AskQuickActions.TryParseBlackBox("why did msn_1 fail", out missionId, out question), "the mission id comes first");
                AssertEqual("<missionId> [question]", AskCommands.Catalog(new List<ConversationAction> { blackBox }).First(i => i.Action != null).Usage);
            }));

            cases.Add(TuiCase.Sync(Suite, "quick_action_forms", "Dispatch and Fleet action forms build the MCP arguments; Status runs at once; Import opens the import route", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                fx.Stub.On("POST", "/api/v1/conversations/ath_1/actions", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, Armada.Client.ArmadaJson.Serialize(AskFixtures.Proposal("aap_q", "ath_1", "dispatch", ProposalStatusEnum.Executed))));
                using (TuiTestHost host = TuiCase.SignedIn(140, 60, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.PumpUntil(() => ask.Conversation.Thread != null);
                    host.Type("/");
                    AssertTrue(screen.Composer.MenuOpen, "slash opens the menu");
                    TuiCase.Contains(host.Screen(), "/fleet-action", "menu lists actions");
                    host.Type("dis").Press("enter");
                    AskDispatchFormView? dispatch = screen.Form as AskDispatchFormView;
                    AssertNotNull(dispatch, "dispatch form open");
                    AssertTrue(host.PumpUntil(() => !dispatch!.Loading), "vessels loaded");
                    TuiCase.Contains(host.Screen(), "Dispatch a voyage", "form heading");
                    dispatch!.SubmitForm();
                    AssertEqual("Choose a vessel.", dispatch.Errors["vessel"], "vessel required");
                    AssertEqual("Add at least one mission.", dispatch.Errors["missions"], "mission required");
                    dispatch.Vessel.SetValue("vsl_a");
                    dispatch.MissionTitles[0].Value = "Fix column widths";
                    dispatch.AddMission();
                    dispatch.MissionDescriptions[1].Value = "no title";
                    dispatch.SubmitForm();
                    AssertEqual("Every mission needs a title.", dispatch.Errors["missions"], "titles required");
                    dispatch.MissionTitles[1].Value = "Add tests";
                    dispatch.VoyageTitle.Value = "";
                    dispatch.SetChoices(new[] { new Vessel("alpha", "https://example.invalid/a.git") { Id = "vsl_a" } }, new List<Pipeline>(), null, new[] { TuiStandingFixtures.DevOps() });
                    dispatch.Worker.SetValue("employee:emp_ops");
                    AssertTrue(dispatch.SubmitForm(), "submitted");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/actions") == 1), "actions call");
                    AskQuickActionRunBody run = fx.Stub.Last("POST", "/api/v1/conversations/ath_1/actions").BodyAs<AskQuickActionRunBody>();
                    AssertEqual("dispatch", run.ToolName, "dispatch tool");
                    string argsJson = run.Arguments!.Json;
                    AskDispatchArgumentsBody args = JsonHelper.Deserialize<AskDispatchArgumentsBody>(argsJson);
                    AssertEqual("Fix column widths", args.Title, "voyage title defaults to the first mission");
                    AssertEqual("vsl_a", args.VesselId, "vessel");
                    AssertEqual(2, args.Missions!.Count, "two missions");
                    AssertEqual("Fix column widths", args.Missions[0].Description, "description defaults to the title");
                    AssertEqual("no title", args.Missions[1].Description, "description kept");
                    AssertTrue(args.Missions.All(m => m.Employee == "emp_ops" && m.Duty == null), "the employee that was chosen, on every mission");
                    AssertNull(JsonShape.TopLevelProperty(argsJson, "pipelineId"), "no pipeline beside an employee");
                    AssertTrue(host.PumpUntil(() => screen.Form == null), "form closes on success");

                    ConversationAction fleet = ask.QuickActions.First(a => a.Name == "fleet-action");
                    AskFleetActionFormView form = (AskFleetActionFormView)screen.OpenForm(fleet)!;
                    AssertTrue(host.PumpUntil(() => !form.Loading), "actions loaded");
                    form.ActionPicker.SetValue("fa_1");
                    form.Vessels.SetFilter("alp");
                    form.Vessels.ToggleAllVisible();
                    AssertEqual(1, form.Vessels.Selected.Count, "select visible");
                    form.Vessels.SetFilter("");
                    form.Vessels.Toggle("vsl_b");
                    AskFleetActionDraft draft = form.Draft();
                    string fargsJson = AskQuickActions.BuildFleetActionArguments(draft).ToJsonString();
                    AskFleetActionArgumentsBody fargs = JsonHelper.Deserialize<AskFleetActionArgumentsBody>(fargsJson);
                    AssertEqual("fa_1", fargs.ActionId, "run_fleet_action action id");
                    AssertEqual("vsl_a,vsl_b", String.Join(",", fargs.VesselIds!), "run_fleet_action vessel ids");
                    AssertEqual("actionId,vesselIds", String.Join(",", JsonShape.TopLevel(fargsJson).Select(p => p.Name)), "run_fleet_action argument names");
                    AssertTrue(form.SubmitForm(), "fleet submitted");
                    AssertTrue(host.PumpUntil(() => fx.Stub.BodiesFor<AskQuickActionRunBody>("POST", "/api/v1/conversations/ath_1/actions").Any(b => b.ToolName == "run_fleet_action" && b.Arguments != null && JsonHelper.Deserialize<AskFleetActionArgumentsBody>(b.Arguments.Json).ActionId == "fa_1" && String.Join(",", JsonHelper.Deserialize<AskFleetActionArgumentsBody>(b.Arguments.Json).VesselIds ?? new List<string>()) == "vsl_a,vsl_b")), "fleet action call");
                    host.PumpUntil(() => screen.Form == null);

                    screen.Composer.Choose(ask.QuickActions.First(a => a.Name == "status"));
                    AssertTrue(host.PumpUntil(() => fx.Stub.RequestsFor("POST", "/api/v1/conversations/ath_1/actions").Any(r => r.TryBodyAs<AskQuickActionRunBody>()?.ToolName == "status" && r.BodyProperty("Arguments")?.ValueToken == JsonTokenType.StartObject && JsonShape.TopLevel(r.BodyAs<AskQuickActionRunBody>().Arguments!.Json).Count == 0)), "status runs with no form");
                    AssertNull(screen.Form, "no form for status");
                    screen.Composer.Choose(ask.QuickActions.First(a => a.Name == "import"));
                    AssertEqual("/vessels/import", host.Tui.Context.Router.Current!.Path, "import opens its screen");
                    AskDispatchDraft empty = new AskDispatchDraft();
                    empty.VesselId = "vsl_a";
                    empty.PipelineId = "ppl_1";
                    empty.Title = "Voyage";
                    empty.Missions = new List<AskDispatchMissionDraft> { new AskDispatchMissionDraft("One", "Do one") };
                    string withPipelineJson = AskQuickActions.BuildDispatchArguments(empty).ToJsonString();
                    AskDispatchArgumentsBody withPipeline = JsonHelper.Deserialize<AskDispatchArgumentsBody>(withPipelineJson);
                    AssertEqual("Voyage", withPipeline.Title, "dispatch title");
                    AssertEqual("vsl_a", withPipeline.VesselId, "dispatch vessel");
                    AssertEqual("ppl_1", withPipeline.PipelineId, "dispatch pipeline");
                    AssertEqual(1, withPipeline.Missions!.Count, "one mission");
                    AssertEqual("One", withPipeline.Missions[0].Title, "mission title");
                    AssertEqual("Do one", withPipeline.Missions[0].Description, "mission description");
                    AssertEqual("title,vesselId,missions,pipelineId", String.Join(",", JsonShape.TopLevel(withPipelineJson).Select(p => p.Name)), "dispatch argument names");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "captain_key_from_composer", "From the composer, Esc then c opens the captain picker; c typed in the composer is text", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count > 0);
                    host.Press("c");
                    AssertEqual("c", screen.Composer.Text, "c in the composer is text");
                    host.Press("backspace");
                    host.Press("esc");
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Transcript), "Esc moves focus to the conversation");
                    host.Press("c");
                    AssertTrue(host.WaitForText("Any free captain"), "captain picker opened");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "composer", "Optimistic send, newline, history recall, and stop with the local force-end", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count > 0);
                    ask.ForceEndMs = 200;
                    host.Type("line one").Press("ctrl+j").Type("line two");
                    AssertEqual("line one\nline two", screen.Composer.Text, "Ctrl+J inserts a newline");
                    host.Press("enter");
                    AssertTrue(ask.Conversation.Messages.Any(m => AskConversation.IsLocal(m)), "optimistic message");
                    AssertTrue(ask.Conversation.TurnActive, "turn active");
                    AssertEqual("", screen.Composer.Text, "composer cleared");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Any(m => m.Id == "amg_sent")), "confirmed with the server id");
                    AssertTrue(fx.Stub.BodiesFor<ConversationSendMessageRequest>("POST", "/api/v1/conversations/ath_1/messages").Any(m => m.Content == "line one\nline two"), "sent text");
                    AssertEqual("atn_1", ask.Conversation.Streaming!.TurnId, "following the turn");
                    host.Press("ctrl+c");
                    AssertTrue(ask.Stopping, "stopping");
                    TuiCase.Contains(host.Screen(), "Stopping...", "stopping shown");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/cancel") == 1), "cancel call");
                    AssertTrue(host.PumpUntil(() => !ask.Conversation.TurnActive, 3000), "force-ended locally");
                    host.Press("up");
                    AssertEqual("line one\nline two", screen.Composer.Text, "history recall");
                    host.Press("down");
                    AssertEqual("", screen.Composer.Text, "history forward clears");
                    fx.Stub.On("POST", "/api/v1/conversations/ath_1/messages", body => StubHttpHandler.Response(System.Net.HttpStatusCode.InternalServerError, "{\"Message\":\"boom\"}"));
                    host.Type("fails").Press("enter");
                    AssertTrue(host.PumpUntil(() => !ask.Conversation.Messages.Any(m => AskConversation.IsLocal(m))), "optimistic copy dropped on failure");
                    AssertTrue(host.WaitForText("The message could not be sent."), "error dialog");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "queued_message", "A message sent while a turn runs shows as queued until the next turn takes it, and a turn that cannot start says why", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count > 0);
                    host.Type("first").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Streaming?.TurnId == "atn_1"), "a turn runs");
                    fx.Stub.On("POST", "/api/v1/conversations/ath_1/messages", body => StubHttpHandler.Response(System.Net.HttpStatusCode.Accepted, "{\"MessageId\":\"amg_waits\",\"TurnId\":null,\"QueuePosition\":1}"));
                    host.Type("second").Press("enter");
                    AssertTrue(host.WaitForText("Queued"), "shown as queued");
                    AssertEqual("amg_waits", ask.Conversation.QueuedMessageIds.Single(), "the message that waits");
                    AssertEqual("atn_1", ask.Conversation.Streaming!.TurnId, "still following the running turn");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("employee.inbox.changed", "{\"conversationId\":\"ath_1\",\"queuedMessageIds\":[\"amg_waits\"],\"waitReason\":\"Frozen\",\"waitDetail\":\"Frozen: end of month\"}"));
                    AssertTrue(host.WaitForText("Frozen: end of month"), "why the turn waits");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("employee.inbox.changed", "{\"conversationId\":\"ath_1\",\"queuedMessageIds\":[],\"waitReason\":null,\"waitDetail\":null}"));
                    AssertTrue(host.PumpUntil(() => ask.Conversation.QueuedMessageIds.Count == 0), "taken by a turn");
                    TuiCase.NotContains(host.Screen(), "Queued", "no longer queued");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "fast_turn_before_send_returns", "A turn that finishes before the send's response returns its turn id stays ended and shows the reply", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    EventPump events = host.Tui.Context.Events;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count > 0);
                    ConversationMessage user = AskFixtures.Message("amg_fast_q", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "ping");
                    ConversationMessage reply = AskFixtures.Message("amg_fast_a", "ath_1", 2, ConversationMessageRoleEnum.Assistant, ConversationMessageKindEnum.Text, "pong");
                    // The whole turn reaches the socket while the send's HTTP response is still in flight: the events are
                    // queued on the UI dispatcher before the send's continuation.
                    fx.Stub.On("POST", "/api/v1/conversations/ath_1/messages", body =>
                    {
                        events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_fast\",\"state\":\"started\"}"));
                        events.Inject(AskFixtures.Event("conversation.message", new ConversationMessageEvent { ConversationId = "ath_1", Message = user }));
                        events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_fast\",\"delta\":\"pong\"}"));
                        events.Inject(AskFixtures.Event("conversation.message", new ConversationMessageEvent { ConversationId = "ath_1", Message = reply }));
                        events.Inject(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_fast\",\"state\":\"completed\",\"messageId\":\"amg_fast_a\"}"));
                        return StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"MessageId\":\"amg_fast_q\",\"TurnId\":\"atn_fast\"}");
                    });
                    host.Type("ping").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Any(m => m.Id == "amg_fast_a") && !ask.Conversation.Messages.Any(m => AskConversation.IsLocal(m))), "reply shown and the send confirmed");
                    host.Pump();
                    AssertFalse(ask.Conversation.TurnActive, "the finished turn is not revived by the send response");
                    AssertNull(ask.Conversation.Streaming, "no stream for the finished turn");
                    TuiCase.NotContains(host.Screen(), "Ctrl+C Stop", "no stop hint");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "fast_turn_stale_snapshot", "A conversation snapshot taken before the turn finished does not revive it", () =>
            {
                AskConversation conv = new AskConversation("ath_1");
                conv.OptimisticUser(AskFixtures.Message("local-1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "ping"));
                conv.Apply(AskEventParser.Parse(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"state\":\"started\"}"))!, DateTime.UtcNow);
                conv.Apply(AskEventParser.Parse(AskFixtures.EventJson("turn.changed", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"state\":\"completed\"}"))!, DateTime.UtcNow);
                ConversationDetail detail = new ConversationDetail();
                detail.Conversation = AskFixtures.Thread("ath_1", "TUIKit fixes");
                detail.Conversation.ActiveTurnId = "atn_1";
                AskThreadState state = new AskThreadState { Detail = detail };
                conv.Loaded("ath_1", state, new List<ConversationMessage>(), false, DateTime.UtcNow);
                AssertFalse(conv.TurnActive, "stale snapshot ignored for a finished turn");
                AssertNull(conv.Streaming, "no stream");
                detail.Conversation.ActiveTurnId = "atn_2";
                conv.Loaded("ath_1", state, new List<ConversationMessage>(), false, DateTime.UtcNow);
                AssertTrue(conv.TurnActive, "a different running turn is still followed");
            }));

            cases.Add(TuiCase.Sync(Suite, "new_conversation_send","Sending from a new conversation creates the conversation with the draft captain and follows it", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_new", "New conversation"));
                fx.Threads.Clear();
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/executives", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Captains.Count > 0 && ask.DraftCaptainId == "cpt_1");
                    TuiCase.Contains(host.Screen(), "claude-1 answers questions about your fleet", "greeting sub text");
                    host.Type("hello").Press("enter");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == "/conversations/ath_new"), "navigated to the new thread");
                    AssertTrue(fx.Stub.BodiesFor<ConversationCreateRequest>("POST", "/api/v1/conversations").Any(c => c.CaptainId == "cpt_1"), "created with the draft captain");
                    AssertTrue(host.PumpUntil(() => fx.Stub.Saw("POST", "/api/v1/conversations/ath_new/messages", r => r.Query.Length == 0 && r.BodyAs<ConversationSendMessageRequest>().Content == "hello")), "message sent to it");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "refused_first_message", "A new conversation starts with an idle captain that can act for an executive, and a refused message comes back to the composer", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.Threads.Clear();
                StubHttpHandler stub = fx.Stub;
                stub.Json("GET", "/api/v1/captains", "{\"Objects\":[{\"Id\":\"cpt_a\",\"Name\":\"Anti\",\"Runtime\":\"Antigravity\",\"State\":\"Idle\",\"Active\":true},{\"Id\":\"cpt_b\",\"Name\":\"Busy\",\"Runtime\":\"ClaudeCode\",\"State\":\"Working\",\"Active\":true},{\"Id\":\"cpt_c\",\"Name\":\"Free\",\"Runtime\":\"Codex\",\"State\":\"Idle\",\"Active\":true}],\"TotalRecords\":3}");
                stub.Json("POST", "/api/v1/conversations", "{\"Message\":\"This captain cannot act for an executive.\"}", System.Net.HttpStatusCode.BadRequest);
                using (TuiTestHost host = TuiCase.SignedIn(120, 40, "/executives", stub))
                {
                    AskController ask = host.Tui.Ask;
                    AssertTrue(host.PumpUntil(() => ask.DraftCaptainId.Length > 0), "captains loaded");
                    AssertEqual("cpt_c", ask.DraftCaptainId, "idle and able");
                    host.Type("Add a CSV export").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/conversations") == 1), "asked");
                    AssertTrue(host.PumpUntil(() => ask.ComposerDraft == "Add a CSV export"), "the text is back");
                    TuiCase.Contains(host.Screen(), "Add a CSV export", "in the composer");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "older_and_reconnect", "Earlier pages load with BeforeSequence; a reconnect refetches the list and the conversation", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), AskFixtures.Message("amg_40", "ath_1", 40, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "newest"));
                fx.HasMore["ath_1"] = true;
                fx.OlderPages["ath_1"] = new List<ConversationMessage> { AskFixtures.Message("amg_10", "ath_1", 10, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "older question") };
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Conversation.HasMore);
                    TuiCase.Contains(host.Screen(), "[Load earlier messages]", "load earlier row");
                    host.Press("esc").Press("home");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Messages.Count == 2), "older page merged");
                    AssertTrue(fx.Stub.BodiesFor<ConversationMessageEnumerateQuery>("POST", "/api/v1/conversations/ath_1/messages/enumerate").Any(q => q.BeforeSequence == 40), "before the oldest sequence");
                    AssertEqual("amg_10", ask.Conversation.Messages[0].Id, "sorted by sequence");
                    int lists = fx.Stub.CountFor("POST", "/api/v1/conversations/enumerate");
                    int details = fx.Stub.CountFor("GET", "/api/v1/conversations/ath_1");
                    ask.HandleReconnect();
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/enumerate") > lists && fx.Stub.CountFor("GET", "/api/v1/conversations/ath_1") > details), "refetched after reconnect");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "header_controls", "Auto-approve warns and shows the banner; captain picker; no-MCP note; summarize", () =>
            {
                AskFixtures fx = new AskFixtures();
                Captain codex = new Captain();
                codex.Id = "cpt_2";
                codex.Name = "codex-1";
                codex.Runtime = AgentRuntimeEnum.Codex;
                fx.Captains.Add(codex);
                fx.Stub.On("GET", "/api/v1/captains/cpt_2/tools", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"CaptainId\":\"cpt_2\",\"Runtime\":\"Codex\",\"ArmadaToolCount\":0}"));
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count == 2);
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Composer), "the conversation opens in the composer");
                    TuiCase.Contains(host.Screen(), "Captain: claude-1 (ClaudeCode) [Esc c]", "while typing, the header says Esc first");
                    TuiCase.NotContains(host.Screen(), "not connected to Armada over MCP", "Claude Code gets MCP from the server");
                    host.Press("esc");
                    TuiCase.Contains(host.Screen(), "Captain: claude-1 (ClaudeCode) [c]", "in the conversation, c alone");
                    host.Press("c");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "captain picker");
                    TuiCase.Contains(host.Screen(), "Any free captain", "no-captain option");
                    TuiCase.Contains(host.Screen(), "Type to filter  Enter Select  Esc Cancel", "the picker's key hints fit its border");
                    host.Press("esc");
                    ask.SetCaptain("cpt_2");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.CaptainId == "cpt_2"), "captain changed");
                    AssertTrue(host.WaitForText("not connected to Armada over MCP"), "no-MCP note for Codex");
                    TuiCase.Contains(host.Screen(), "INSTRUCTIONS_FOR_CODEX.md", "per-runtime instructions");
                    ask.SetCaptain("");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.CaptainId == null), "captain cleared");
                    AssertTrue(fx.Stub.RequestsFor("PUT", "/api/v1/conversations/ath_1").Any(r => r.BodyProperty("CaptainId")?.ValueToken == JsonTokenType.Null), "explicit null clears the captain");
                    host.Press("s");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/summarize") == 1), "summarize call");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("Summarizing \"TUIKit fixes\"") && t.Severity == NotificationSeverityEnum.Info)), "summarize toast");
                    host.Press("e").Press("ctrl+u").Type("Renamed in header").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.Title == "Renamed in header"), "header rename");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "dock_and_ask_about_this", "The Ask dock tails the conversation and sends; Alt+A pre-fills context", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"), AskFixtures.Message("amg_1", "ath_1", 1, ConversationMessageRoleEnum.User, ConversationMessageKindEnum.Text, "what is running?"));
                fx.Stub.Json("GET", "/api/v1/vessels/vsl_a", "{\"Id\":\"vsl_a\",\"Name\":\"Alpha\"}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Conversation.Messages.Count == 1 && ask.Captains.Count > 0);
                    host.Tui.Context.Navigate("/missions");
                    host.Press("ctrl+j");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Executive: TUIKit fixes", "dock heading");
                    TuiCase.Contains(frame, "what is running?", "conversation tail");
                    host.Tui.Shell.FocusPane("dock");
                    host.Type("from the dock").Press("enter");
                    AssertTrue(host.PumpUntil(() => fx.Stub.BodiesFor<ConversationSendMessageRequest>("POST", "/api/v1/conversations/ath_1/messages").Any(m => m.Content == "from the dock")), "dock sends to the open thread");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("conversation.chunk", "{\"conversationId\":\"ath_1\",\"turnId\":\"atn_1\",\"delta\":\"Two voyages.\"}"));
                    AssertTrue(host.WaitForText("Two voyages."), "dock streams the reply");
                    host.Tui.Context.Navigate("/vessels/vsl_a");
                    host.Tui.Shell.FocusPane("main");
                    host.Press("alt+a");
                    AssertEqual("/executives", host.Tui.Context.Router.Current!.FullPath, "opens Ask");
                    AssertTrue(host.PumpUntil(() => ((AskScreen)host.Tui.Shell.Screen!).Composer.Text == "On vessel Alpha (vsl_a): "), "context pre-filled with the vessel name");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "narrow_layout", "Below 100 columns the list is an overlay toggled with Ctrl+T; Ask does not auto-refresh", () =>
            {
                AskFixtures fx = new AskFixtures();
                Conversation older = AskFixtures.Thread("ath_2", "Other");
                older.LastMessageUtc = DateTime.UtcNow.AddHours(-2);
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes")).AddThread(older);
                using (TuiTestHost host = TuiCase.SignedIn(96, 30, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Threads.Count == 2 && ask.Conversation.Thread != null);
                    AssertEqual(0, host.Tui.Context.Refresh.IntervalSeconds, "Ask is live, auto-refresh off by default");
                    TuiCase.NotContains(host.Screen(), "CONVERSATIONS", "list folded away");
                    host.Press("ctrl+t");
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertTrue(screen.ListOverlayOpen, "overlay open");
                    TuiCase.Contains(host.Screen(), "CONVERSATIONS", "overlay shows the list");
                    host.Press("down");
                    string focusInfo = (host.Tui.Shell.FocusedLeaf()?.GetType().Name ?? "none") + " cursor=" + screen.ThreadList.Cursor;
                    host.Press("enter");
                    AssertEqual("/conversations/ath_2", host.Tui.Context.Router.Current!.FullPath, "opened from the overlay (" + focusInfo + ")");
                    host.Tui.Context.Navigate("/missions");
                    AssertEqual(15, host.Tui.Context.Refresh.IntervalSeconds, "other screens keep the 15 s default");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "command_rules", "The shared command catalog: quick actions then local commands, exact matches first, aliases, arguments, unknown commands, captain matching", () =>
            {
                List<AskCommandItem> catalog = AskCommands.Catalog(AskQuickActions.Defaults());
                AssertEqual("/dispatch,/fleet-action,/status,/health,/import,/new,/help,/summarize,/rename,/archive,/captain,/thinking", String.Join(",", catalog.Select(i => i.Command)), "catalog order");
                AssertEqual("/health,/help", String.Join(",", AskCommands.Filter(catalog, "/he").Select(i => i.Command)), "prefix matches");
                AssertEqual("/new", String.Join(",", AskCommands.Filter(catalog, "/cl").Select(i => i.Command)), "alias prefix");
                AssertEqual(0, AskCommands.Filter(catalog, "/rename x").Count, "menu closes once arguments are typed");
                AssertEqual(0, AskCommands.Filter(catalog, "//new").Count, "a leading // opens no menu");
                AssertEqual(AskCommandParseKindEnum.Text, AskCommands.Parse(catalog, "//Users/joel/notes.md").Kind, "a leading // is plain text");
                AssertEqual("/Users/joel/notes.md", AskCommands.MessageText("  //Users/joel/notes.md "), "sent with one slash");
                AskCommandParse rename = AskCommands.Parse(catalog, "  /RENAME  Billing fix ");
                AssertEqual(AskCommandParseKindEnum.Command, rename.Kind, "exact command, any case");
                AssertEqual(AskLocalCommandEnum.Rename, rename.Item!.Local!.Name, "rename");
                AssertEqual("Billing fix", rename.Args, "arguments");
                AssertEqual(AskLocalCommandEnum.New, AskCommands.Parse(catalog, "/clear").Item!.Local!.Name, "/clear is /new");
                AskCommandParse unknown = AskCommands.Parse(catalog, "/foo bar");
                AssertEqual(AskCommandParseKindEnum.Unknown, unknown.Kind, "unknown");
                AssertEqual("/foo", unknown.Typed, "typed command");
                AssertEqual(AskCommandParseKindEnum.Text, AskCommands.Parse(catalog, "hello /new").Kind, "plain text");
                List<AskCommandItem> shadow = AskCommands.Catalog(new List<ConversationAction> { new ConversationAction { Name = "clear", Command = "/clear", ToolName = "x" } });
                AssertFalse(shadow.Any(i => i.Action != null), "a quick action cannot shadow a local command");
                List<Captain> captains = new List<Captain>
                {
                    new Captain { Id = "cpt_1", Name = "Ada" },
                    new Captain { Id = "cpt_2", Name = "Grace Hopper" },
                    new Captain { Id = "cpt_3", Name = "Grace Kelly" }
                };
                AssertEqual("cpt_1", String.Join(",", AskCommands.MatchCaptains(captains, "ADA").Select(c => c.Id)), "exact name");
                AssertEqual("cpt_2,cpt_3", String.Join(",", AskCommands.MatchCaptains(captains, "grace").Select(c => c.Id)), "ambiguous prefix");
                AssertEqual("cpt_3", String.Join(",", AskCommands.MatchCaptains(captains, "kelly").Select(c => c.Id)), "substring");
                AssertEqual("cpt_2", String.Join(",", AskCommands.MatchCaptains(captains, "ghop").Select(c => c.Id)), "letters in order");
                AssertEqual(0, AskCommands.MatchCaptains(captains, "zed").Count, "no match");
                AssertTrue(AskCommands.TryParseThinking("on", false, out bool on) && on, "on");
                AssertTrue(AskCommands.TryParseThinking("", true, out bool toggled) && !toggled, "empty toggles");
                AssertFalse(AskCommands.TryParseThinking("maybe", true, out bool _), "other values rejected");
            }));

            cases.Add(TuiCase.Sync(Suite, "slash_commands", "Enter runs exact commands with arguments and the highlighted menu entry; unknown commands hint and keep the text", () =>
            {
                AskFixtures fx = new AskFixtures();
                Captain codex = new Captain();
                codex.Id = "cpt_2";
                codex.Name = "codex-1";
                codex.Runtime = AgentRuntimeEnum.Codex;
                fx.Captains.Add(codex);
                fx.Stub.On("GET", "/api/v1/captains/cpt_2/tools", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"CaptainId\":\"cpt_2\",\"Runtime\":\"Codex\",\"ArmadaToolCount\":0}"));
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes"));
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count == 2);

                    host.Type("/Summarize").Press("enter");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/summarize") == 1), "summarize call");
                    AssertEqual("", screen.Composer.Text, "composer cleared");
                    AssertEqual(0, fx.Stub.CountFor("POST", "/api/v1/conversations/ath_1/messages"), "nothing sent to the captain");

                    host.Type("/rename Billing retry fix").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.Title == "Billing retry fix"), "renamed with the arguments");

                    host.Type("/rename").Press("enter");
                    AssertEqual("/rename ", screen.Composer.Text, "a command that needs arguments fills the composer");
                    host.Press("ctrl+u");

                    host.Type("/foo bar").Press("enter");
                    AssertEqual(AskCommands.UnknownCommandHint, screen.Composer.Hint, "unknown hint");
                    AssertEqual("/foo bar", screen.Composer.Text, "text kept");
                    TuiCase.Contains(host.Screen(), "Unknown command /foo. Type / to see commands", "hint shown");
                    host.Press("backspace");
                    AssertNull(screen.Composer.Hint, "typing clears the hint");
                    host.Press("ctrl+u");

                    host.Type("/he");
                    AssertEqual("/health,/help", String.Join(",", screen.Composer.Matches().Select(i => i.Command)), "menu matches");
                    host.Press("down").Press("enter");
                    AssertEqual("/", screen.Composer.Text, "/help opens the full menu");
                    AssertTrue(screen.Composer.MenuOpen, "menu open");
                    TuiCase.Contains(host.Screen(), "Commands", "menu heading");
                    host.Press("ctrl+u");

                    bool before = ask.ShowThinking;
                    host.Type("/thinking " + (before ? "off" : "on")).Press("enter");
                    AssertEqual(!before, ask.ShowThinking, "thinking set");
                    host.Type("/thinking").Press("enter");
                    AssertEqual(before, ask.ShowThinking, "thinking toggled back");

                    host.Type("/captain codex").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.CaptainId == "cpt_2"), "captain switched by name");
                    TuiCase.Contains(host.Screen(), "Captain: codex-1", "captain hint");
                    host.Type("/captain nobody").Press("enter");
                    AssertEqual("/captain nobody", screen.Composer.Text, "no match keeps the text");
                    TuiCase.Contains(host.Screen(), "No captain matches \"nobody\".", "no match hint");
                    host.Press("ctrl+u");
                    host.Type("/captain").Press("enter");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "the picker opens without a name");
                    host.Press("esc");

                    host.Type("/archive").Press("enter");
                    AssertTrue(host.PumpUntil(() => ask.Conversation.Thread!.Archived), "archived");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "new_conversation_clears_composer", "New, n, and /new open an empty composer; each conversation keeps its own draft; /new keeps the captain", () =>
            {
                AskFixtures fx = new AskFixtures();
                Captain codex = new Captain();
                codex.Id = "cpt_2";
                codex.Name = "codex-1";
                codex.Runtime = AgentRuntimeEnum.Codex;
                fx.Captains.Add(codex);
                fx.Stub.On("GET", "/api/v1/captains/cpt_2/tools", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, "{\"CaptainId\":\"cpt_2\",\"Runtime\":\"Codex\",\"ArmadaToolCount\":0}"));
                Conversation second = AskFixtures.Thread("ath_2", "Other");
                second.CaptainId = "cpt_2";
                fx.AddThread(AskFixtures.Thread("ath_1", "TUIKit fixes")).AddThread(second);
                using (TuiTestHost host = TuiCase.SignedIn(140, 50, "/conversations/ath_1", fx.Stub))
                {
                    AskController ask = host.Tui.Ask;
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Captains.Count == 2);
                    host.Type("half-written question");
                    host.Press("esc").Press("n");
                    AssertEqual("/executives", host.Tui.Context.Router.Current!.FullPath, "new conversation route");
                    AskScreen screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertEqual("", screen.Composer.Text, "New starts empty");
                    AssertTrue(ReferenceEquals(screen.Scope.Focused, screen.Composer), "composer focused");

                    host.Type("a new draft");
                    host.Press("esc").Press("n");
                    AssertEqual("", ((AskScreen)host.Tui.Shell.Screen!).Composer.Text, "New on a new conversation clears it too");

                    host.Tui.Context.Navigate("/conversations/ath_1");
                    host.PumpUntil(() => ask.Conversation.Thread != null);
                    AssertEqual("half-written question", ((AskScreen)host.Tui.Shell.Screen!).Composer.Text, "the old conversation keeps its draft");
                    host.Tui.Context.Navigate("/conversations/ath_2");
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Conversation.Thread.Id == "ath_2");
                    screen = (AskScreen)host.Tui.Shell.Screen!;
                    AssertEqual("", screen.Composer.Text, "another conversation does not carry it");

                    host.Type("/clear").Press("enter");
                    AssertEqual("/executives", host.Tui.Context.Router.Current!.FullPath, "/clear opens a new conversation");
                    AssertEqual("", ((AskScreen)host.Tui.Shell.Screen!).Composer.Text, "empty composer");
                    AssertEqual("cpt_2", ask.DraftCaptainId, "keeps the captain");
                    AssertTrue(ask.Threads.Any(t => t.Id == "ath_2"), "the old conversation stays in the list");
                    host.Tui.Context.Navigate("/conversations/ath_2");
                    host.PumpUntil(() => ask.Conversation.Thread != null && ask.Conversation.Thread.Id == "ath_2");
                    AssertEqual("", ((AskScreen)host.Tui.Shell.Screen!).Composer.Text, "the command is not left behind as a draft");

                    screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.Type("/summarize");
                    host.Tui.Context.Navigate("/executives");
                    screen = (AskScreen)host.Tui.Shell.Screen!;
                    host.Type("/summarize").Press("enter");
                    AssertEqual("Nothing to summarize yet.", screen.Composer.Hint, "thread commands explain themselves on a new conversation");
                    AssertEqual("/summarize", screen.Composer.Text, "text kept");
                    AssertEqual(0, fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/summarize"), "nothing summarized");
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Ask Armada", cases: cases);
        }

        /// <summary>
        /// The status bar (the frame's last line).
        /// </summary>
        private static string StatusLine(TuiTestHost host)
        {
            string[] lines = host.Screen().Split('\n');
            return lines[host.Height - 1];
        }
    }
}
