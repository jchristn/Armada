namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// ConversationService: owner scoping (another user's thread reads as not found everywhere), automatic titles, unread
    /// counts, captain clearing, owner-only events, message population, and sequence monotonicity under concurrent
    /// milestone posts.
    /// </summary>
    public sealed class ConversationServiceSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ConversationService";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("other_user_thread_is_not_found", "Another user's thread is not found by any owner-scoped operation", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_owner");
                AuthContext other = AskTestHarness.User("usr_other");
                AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_admin", true, true, "Test");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { Title = "Private" }).ConfigureAwait(false);

                foreach (AuthContext stranger in new[] { other, admin })
                {
                    AssertNull(await h.Threads.GetConversationAsync(stranger, thread.Id).ConfigureAwait(false), "get");
                    AssertNull(await h.Threads.GetConversationDetailAsync(stranger, thread.Id).ConfigureAwait(false), "detail");
                    AssertNull(await h.Threads.UpdateConversationAsync(stranger, thread.Id, new ConversationUpdateRequest { Title = "x" }).ConfigureAwait(false), "update");
                    AssertNull(await h.Threads.EnumerateMessagesAsync(stranger, thread.Id, null).ConfigureAwait(false), "messages");
                    AssertNull(await h.Threads.MarkReadAsync(stranger, thread.Id).ConfigureAwait(false), "read");
                    AssertNull(await h.Threads.MarkUnreadAsync(stranger, thread.Id).ConfigureAwait(false), "unread");
                    AssertFalse(await h.Threads.DeleteConversationAsync(stranger, thread.Id).ConfigureAwait(false), "delete");
                    AssertEqual(0L, (await h.Threads.EnumerateConversationsAsync(stranger, null).ConfigureAwait(false)).TotalRecords, "enumerate");
                    AssertEqual(404, (await h.Turns.SendMessageAsync(stranger, thread.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, "send");
                    AssertEqual(404, (await h.Actions.SubmitQuickActionAsync(stranger, thread.Id, new ConversationActionRequest { ToolName = "status" }).ConfigureAwait(false)).StatusCode, "action");
                }

                AssertNotNull(await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false), "owner still sees it");
                AssertEqual(1L, (await h.Threads.EnumerateConversationsAsync(owner, null).ConfigureAwait(false)).TotalRecords, "owner enumerate");
            }));

            cases.Add(CaseAsync("detail_counts_pending_cli_permissions", "Thread detail counts the conversation's pending CLI permission requests instead of embedding them", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext admin = AuthContext.Authenticated(Constants.DefaultTenantId, "usr_admin_owner", true, true, "Test");
                AuthContext user = AskTestHarness.User("usr_plain_owner", false);

                foreach (AuthContext owner in new[] { admin, user })
                {
                    Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { Title = "Permissions" }).ConfigureAwait(false);
                    CliPermissionRequest request = new CliPermissionRequest();
                    request.TenantId = Constants.DefaultTenantId;
                    request.UserId = owner.UserId;
                    request.ConversationId = thread.Id;
                    request.ToolName = "Bash";
                    request.InputText = "git status";
                    request.SummaryText = "git status";
                    await h.Db.Driver.CliPermissionRequests.CreateAsync(request).ConfigureAwait(false);

                    ConversationDetail? detail = await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false);
                    AssertEqual(1L, detail!.PendingCliPermissionCount, "one pending request counted for " + owner.UserId);
                    AssertFalse(System.Text.Json.JsonSerializer.Serialize(detail).Contains("PendingCliPermissions\":[", StringComparison.Ordinal), "the requests are not embedded");
                }
            }));

            cases.Add(CaseAsync("auto_title_from_first_message", "The first message names a default-titled thread", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_title");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest()).ConfigureAwait(false);
                AssertEqual(ConversationService.DefaultTitle, thread.Title, "default title");

                AskTurnStart start = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Please dispatch a cleanup voyage for the payments service and then report back on the results" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode, "accepted");
                AssertNotNull(start.Response!.TurnId, "the executive's own routing finds a captain");
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(thread.Id) == null)).ConfigureAwait(false), "answered");
                Conversation? named = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertStartsWith("Please dispatch a cleanup voyage", named!.Title, "title from message");
                AssertTrue(named.Title.Length <= 63, "title is short");

                await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "Second message" }).ConfigureAwait(false);
                Conversation? still = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(named.Title, still!.Title, "later messages do not rename");

                AssertEqual("Short", ConversationService.BuildAutoTitle("  Short  ", 60));
                AssertEqual(String.Empty, ConversationService.BuildAutoTitle("   ", 60));
            }));

            cases.Add(CaseAsync("unread_counts_and_read_marker", "Captain and Armada messages count as unread until marked read; user messages do not", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_unread");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Conversation fresh = (await h.Threads.ReadConversationInternalAsync(thread.Id).ConfigureAwait(false))!;
                await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.User, Kind = ConversationMessageKindEnum.Text, ContentText = "hello" }, false).ConfigureAwait(false);
                AssertEqual(0, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.UnreadCount, "own message is read");

                await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.System, Kind = ConversationMessageKindEnum.WorkUpdate, ContentText = "Voyage started." }, true).ConfigureAwait(false);
                await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.System, Kind = ConversationMessageKindEnum.WorkUpdate, ContentText = "Voyage finished." }, true).ConfigureAwait(false);
                Conversation? unread = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(2, unread!.UnreadCount, "two unread updates");
                AssertEqual(3, unread.MessageCount, "message count");

                Conversation? read = await h.Threads.MarkReadAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(0, read!.UnreadCount, "marked read");
                AssertTrue(h.EventsFor("usr_unread", "conversation.changed").Any(), "conversation.changed announced");

                int threadEvents = h.EventsFor("usr_unread", "conversation.changed").Count();
                Conversation? markedUnread = await h.Threads.MarkUnreadAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(1, markedUnread!.UnreadCount, "marked unread");
                AssertTrue(h.EventsFor("usr_unread", "conversation.changed").Count() > threadEvents, "mark unread announced");
                await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.System, Kind = ConversationMessageKindEnum.WorkUpdate, ContentText = "Another update." }, true).ConfigureAwait(false);
                AssertNotNull(await h.Threads.MarkUnreadAsync(owner, thread.Id).ConfigureAwait(false), "unread thread can be marked unread again");
                AssertEqual(2, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.UnreadCount, "a non-zero count is kept");
                AssertNull(await h.Threads.MarkUnreadAsync(owner, "").ConfigureAwait(false), "blank id");
            }));

            cases.Add(CaseAsync("reserved_reply_counts_unread_when_completed", "A reply reserved at turn start is not unread until its content lands, so a reply that arrives after the user marked the conversation read shows as unread", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_reserved");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Conversation fresh = (await h.Threads.ReadConversationInternalAsync(thread.Id).ConfigureAwait(false))!;

                ConversationMessage placeholder = await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.Assistant, Kind = ConversationMessageKindEnum.Text, ContentText = String.Empty }, false).ConfigureAwait(false);
                AssertEqual(0, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.UnreadCount, "the empty reservation is not unread");

                // The user is looking at the conversation while the captain works, then leaves; the open view marks it read.
                await h.Threads.MarkReadAsync(owner, thread.Id).ConfigureAwait(false);
                int threadEvents = h.EventsFor("usr_reserved", "conversation.changed").Count();

                placeholder.ContentText = "Here is the answer.";
                await h.Threads.CompleteMessageAsync(fresh, placeholder, true).ConfigureAwait(false);
                Conversation? after = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(1, after!.UnreadCount, "the finished reply is unread");
                AssertEqual(1, after.MessageCount, "completing does not add a message");
                AssertTrue(h.EventsFor("usr_reserved", "conversation.changed").Count() > threadEvents, "conversation.changed announced with the new count");

                ConversationMessage second = await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.Assistant, Kind = ConversationMessageKindEnum.Text, ContentText = String.Empty }, false).ConfigureAwait(false);
                second.ContentText = "And a follow-up.";
                await h.Threads.CompleteMessageAsync(fresh, second, true).ConfigureAwait(false);
                AssertEqual(2, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.UnreadCount, "unread replies accumulate");
            }));

            cases.Add(CaseAsync("completed_message_not_counted_when_flag_false", "Completing a reserved message with countsAsUnread false leaves the unread count alone", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_reserved_read");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Conversation fresh = (await h.Threads.ReadConversationInternalAsync(thread.Id).ConfigureAwait(false))!;

                ConversationMessage placeholder = await h.Threads.AppendMessageAsync(fresh, new ConversationMessage { Role = ConversationMessageRoleEnum.Assistant, Kind = ConversationMessageKindEnum.Text, ContentText = String.Empty }, false).ConfigureAwait(false);
                placeholder.ContentText = "Quiet edit.";
                await h.Threads.CompleteMessageAsync(fresh, placeholder, false).ConfigureAwait(false);
                AssertEqual(0, (await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false))!.UnreadCount, "not counted");
            }));

            cases.Add(CaseAsync("update_semantics_and_captain_clear", "Updates change only given fields; CaptainId present with null clears the captain", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_upd");
                Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("ask-captain") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                AssertEqual(captain.Id, thread.CaptainId, "captain set on create");

                Conversation? pinned = await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { Pinned = true }).ConfigureAwait(false);
                AssertTrue(pinned!.Pinned, "pinned");
                AssertEqual(captain.Id, pinned.CaptainId, "absent CaptainId keeps the captain");

                Conversation? cleared = await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { CaptainId = null, CaptainIdSpecified = true }).ConfigureAwait(false);
                AssertNull(cleared!.CaptainId, "explicit null clears the captain");
                AssertTrue(cleared.Pinned, "other fields unchanged");

                bool threw = false;
                try { await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { CaptainId = "cpt_missing", CaptainIdSpecified = true }).ConfigureAwait(false); }
                catch (ArgumentException) { threw = true; }
                AssertTrue(threw, "unknown captain rejected");

                Captain foreign = await h.Db.Driver.Captains.CreateAsync(new Captain("foreign") { TenantId = (await h.Db.Driver.Tenants.CreateAsync(new TenantMetadata("foreign-" + Guid.NewGuid().ToString("N").Substring(0, 6))).ConfigureAwait(false)).Id }).ConfigureAwait(false);
                threw = false;
                try { await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = foreign.Id }).ConfigureAwait(false); }
                catch (ArgumentException) { threw = true; }
                AssertTrue(threw, "another tenant's captain is not visible");
            }));

            cases.Add(CaseAsync("events_go_to_owner_only", "Thread events are addressed to the owner only", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_evt");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.Actions.SubmitQuickActionAsync(owner, thread.Id, new ConversationActionRequest { ToolName = "status" }).ConfigureAwait(false);

                List<AskRecordedEvent> events;
                lock (h.Events) events = h.Events.ToList();
                AssertTrue(events.Count > 0, "events emitted");
                AssertTrue(events.All(e => e.UserId == "usr_evt" && e.TenantId == Constants.DefaultTenantId), "every event addressed to the owner");
                AssertTrue(events.Any(e => e.EventType == "conversation.message"), "conversation.message");
                AssertTrue(events.Any(e => e.EventType == "proposal.changed"), "proposal.changed");
            }));

            cases.Add(CaseAsync("sequence_monotonic_under_concurrent_milestones", "Concurrent milestone posts get unique increasing sequences", TestTags.Reliability, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_mono");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                ConversationMessage[] posted = await Task.WhenAll(Enumerable.Range(0, 30).Select(i => Task.Run(() =>
                    h.Threads.AppendMessageAsync(thread, new ConversationMessage { Role = ConversationMessageRoleEnum.System, Kind = ConversationMessageKindEnum.WorkUpdate, ContentText = "m" + i }, true)))).ConfigureAwait(false);

                List<int> sequences = posted.Select(m => m.Sequence).OrderBy(s => s).ToList();
                AssertEqual(30, sequences.Distinct().Count(), "unique");
                AssertEqual(String.Join(",", Enumerable.Range(1, 30)), String.Join(",", sequences), "gap-free and increasing");

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, new ConversationMessageEnumerateRequest { MaxResults = 10 }).ConfigureAwait(false))!;
                AssertEqual(10, page.Messages.Count, "newest page");
                AssertEqual(21, page.Messages.First().Sequence, "newest page starts at 21");
                AssertTrue(page.HasMore, "has more");
            }));

            cases.Add(CaseAsync("messages_embed_proposal_and_tool_calls", "Messages embed tool calls, proposals (without a deadline unless one was set), and tracked work", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_embed");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.CallAsync("dispatch", "{\"title\":\"x\",\"vesselId\":\"vsl_1\",\"missions\":[{\"title\":\"a\"}]}", owner, thread.Id).ConfigureAwait(false);
                ConversationMessage reply = new ConversationMessage { Role = ConversationMessageRoleEnum.Assistant, ContentText = "Proposed." };
                await h.Threads.AppendMessageAsync(thread, reply, true, new List<ConversationToolCall> { new ConversationToolCall { CallId = "c1", ToolName = "mcp__armada__dispatch", Ok = true } }).ConfigureAwait(false);

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                ConversationMessage card = page.Messages.First(m => m.Kind == ConversationMessageKindEnum.ActionProposal);
                AssertNotNull(card.Proposal, "card embeds proposal");
                AssertEqual(ProposalStatusEnum.Pending, card.Proposal!.Status);
                AssertNull(card.Proposal.ExpiresUtc, "a proposal waits until a person answers it");
                ConversationMessage text = page.Messages.First(m => m.Role == ConversationMessageRoleEnum.Assistant);
                AssertEqual(1, text.ToolCallCount, "tool call counted on the message");
                List<ConversationToolCall> calls = await h.ToolCallsAsync(owner, text).ConfigureAwait(false);
                AssertEqual(1, calls.Count, "tool call read from its page");
                AssertEqual("mcp__armada__dispatch", calls[0].ToolName);
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Ask Thread Service", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
