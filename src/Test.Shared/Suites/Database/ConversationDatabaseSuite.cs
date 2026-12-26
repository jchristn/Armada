namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for the Ask Armada conversation persistence added by migration 75: conversations (owner scoping, ordering,
    /// search, archive filter, paging, read marker, cascade delete), conversation_messages (sequence assignment under concurrency,
    /// counters, paging), conversation_tool_calls, proposals (compare-and-set transitions, expiry query), and
    /// tracked_work (create-or-get, update, active queries).
    /// </summary>
    public sealed class ConversationDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.Conversations";
        private static readonly DateTime _Fixed = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Utc);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("thread_roundtrip_and_owner_scoping", "Threads round-trip and are only readable by their owner", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = NewThread("usr_owner");
                conversation.Title = "Deploy plan";
                conversation.CaptainId = "cpt_a";
                conversation.SummaryText = "summary";
                conversation.SummaryUtc = _Fixed;
                await db.Conversations.CreateAsync(conversation).ConfigureAwait(false);

                Conversation? read = await db.Conversations.ReadAsync(Constants.DefaultTenantId, "usr_owner", conversation.Id).ConfigureAwait(false);
                AssertNotNull(read, "owner read");
                AssertEqual("Deploy plan", read!.Title);
                AssertEqual("cpt_a", read.CaptainId);
                AssertEqual("summary", read.SummaryText);
                AssertSameInstant(_Fixed, read.SummaryUtc!.Value, "summary utc");
                AssertFalse(read.Pinned, "pinned default");
                AssertFalse(read.Archived, "archived default");
                AssertEqual(0, read.MessageCount);
                AssertNull(read.LastMessageUtc, "no messages yet");

                AssertNull(await db.Conversations.ReadAsync(Constants.DefaultTenantId, "usr_other", conversation.Id).ConfigureAwait(false), "another user");
                AssertNull(await db.Conversations.ReadAsync("ten_other", "usr_owner", conversation.Id).ConfigureAwait(false), "another tenant");
                AssertNotNull(await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false), "internal read by id");
            }));

            cases.Add(CaseAsync("thread_update", "Conversation user-editable fields update", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_u")).ConfigureAwait(false);
                conversation.Title = "Renamed";
                conversation.Pinned = true;
                conversation.Archived = true;
                conversation.CaptainId = null;
                Conversation updated = await db.Conversations.UpdateAsync(conversation).ConfigureAwait(false);
                AssertEqual("Renamed", updated.Title);
                AssertTrue(updated.Pinned, "pinned");
                AssertTrue(updated.Archived, "archived");
                AssertNull(updated.CaptainId, "captain cleared");
            }));

            cases.Add(CaseAsync("thread_harbor_and_working_directory_roundtrip", "Conversation HarborId and WorkingDirectory (migration 132) round-trip on create and update and clear to null", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation fresh = await db.Conversations.CreateAsync(NewThread("usr_loc")).ConfigureAwait(false);
                Conversation? plain = await db.Conversations.ReadByIdAsync(fresh.Id).ConfigureAwait(false);
                AssertNull(plain!.HarborId, "no Harbor by default");
                AssertNull(plain.WorkingDirectory, "no working directory by default");

                string longPath = "/Users/someone/" + new string('d', 900) + "/project";
                Conversation conversation = NewThread("usr_loc");
                conversation.HarborId = "hbr_laptop";
                conversation.WorkingDirectory = "~/Code/Armada";
                await db.Conversations.CreateAsync(conversation).ConfigureAwait(false);

                Conversation? read = await db.Conversations.ReadAsync(Constants.DefaultTenantId, "usr_loc", conversation.Id).ConfigureAwait(false);
                AssertNotNull(read, "owner read");
                AssertEqual("hbr_laptop", read!.HarborId);
                AssertEqual("~/Code/Armada", read.WorkingDirectory);

                read.HarborId = "hbr_desktop";
                read.WorkingDirectory = longPath;
                Conversation updated = await db.Conversations.UpdateAsync(read).ConfigureAwait(false);
                AssertEqual("hbr_desktop", updated.HarborId);
                AssertEqual(longPath, updated.WorkingDirectory, "a long path is stored in full");

                updated.HarborId = null;
                updated.WorkingDirectory = null;
                Conversation cleared = await db.Conversations.UpdateAsync(updated).ConfigureAwait(false);
                AssertNull(cleared.HarborId, "Harbor cleared");
                AssertNull(cleared.WorkingDirectory, "working directory cleared");

                EnumerationResult<Conversation> listed = await db.Conversations.EnumerateAsync(Constants.DefaultTenantId, "usr_loc", new ConversationEnumerateRequest()).ConfigureAwait(false);
                AssertEqual(2L, listed.TotalRecords, "both conversations listed");
            }));

            cases.Add(CaseAsync("thread_enumerate_order_search_archive_paging", "Enumeration orders pinned first then recent, filters, and pages", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                string user = "usr_enum";

                Conversation old = NewThread(user); old.Title = "Alpha release"; old.CreatedUtc = _Fixed;
                Conversation recent = NewThread(user); recent.Title = "Beta fixes"; recent.CreatedUtc = _Fixed.AddMinutes(10);
                Conversation pinned = NewThread(user); pinned.Title = "Pinned alpha"; pinned.CreatedUtc = _Fixed.AddMinutes(-30); pinned.Pinned = true;
                Conversation archived = NewThread(user); archived.Title = "Archived alpha"; archived.CreatedUtc = _Fixed.AddMinutes(20); archived.Archived = true;
                Conversation foreign = NewThread("usr_someone_else"); foreign.Title = "Alpha foreign";
                foreach (Conversation t in new[] { old, recent, pinned, archived, foreign }) await db.Conversations.CreateAsync(t).ConfigureAwait(false);

                // A message on the oldest conversation makes it the most recently active unpinned conversation.
                await db.ConversationMessages.CreateAsync(NewMessage(old, "hello"), false).ConfigureAwait(false);

                EnumerationResult<Conversation> all = await db.Conversations.EnumerateAsync(Constants.DefaultTenantId, user, new ConversationEnumerateRequest()).ConfigureAwait(false);
                AssertEqual(3L, all.TotalRecords, "archived and foreign conversations excluded");
                AssertEqual(pinned.Id, all.Objects[0].Id, "pinned first");
                AssertEqual(old.Id, all.Objects[1].Id, "most recent activity next");
                AssertEqual(recent.Id, all.Objects[2].Id, "older activity last");

                ConversationEnumerateRequest withArchived = new ConversationEnumerateRequest();
                withArchived.IncludeArchived = true;
                withArchived.Search = "ALPHA";
                EnumerationResult<Conversation> searched = await db.Conversations.EnumerateAsync(Constants.DefaultTenantId, user, withArchived).ConfigureAwait(false);
                AssertEqual(3L, searched.TotalRecords, "case-insensitive search including archived");
                AssertFalse(searched.Objects.Any(t => t.Id == foreign.Id), "other users never match");

                ConversationEnumerateRequest paged = new ConversationEnumerateRequest();
                paged.MaxResults = 2;
                paged.Skip = 2;
                EnumerationResult<Conversation> page2 = await db.Conversations.EnumerateAsync(Constants.DefaultTenantId, user, paged).ConfigureAwait(false);
                AssertEqual(1, page2.Objects.Count, "second page");
                AssertEqual(2, PageCount.Of(page2), "total pages");
                AssertEqual(recent.Id, page2.Objects[0].Id, "second page content");
            }));

            cases.Add(CaseAsync("thread_delete_cascades", "Deleting a conversation removes its messages, tool calls, proposals, and tracked work", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_del")).ConfigureAwait(false);
                ConversationMessage message = await db.ConversationMessages.CreateAsync(NewMessage(conversation, "hi"), false).ConfigureAwait(false);
                await db.ConversationToolCalls.CreateManyAsync(new List<ConversationToolCall> { NewToolCall(message, "status") }).ConfigureAwait(false);
                Proposal proposal = await db.Proposals.CreateAsync(NewProposal(conversation, "dispatch")).ConfigureAwait(false);
                TrackedWork work = await db.TrackedWork.CreateOrGetAsync(NewWork(conversation, TrackedEntityTypeEnum.Voyage, "vyg_1")).ConfigureAwait(false);

                AssertFalse(await db.Conversations.DeleteAsync(Constants.DefaultTenantId, "usr_intruder", conversation.Id).ConfigureAwait(false), "another user cannot delete");
                AssertTrue(await db.Conversations.DeleteAsync(Constants.DefaultTenantId, "usr_del", conversation.Id).ConfigureAwait(false), "owner deletes");

                AssertNull(await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false), "conversation gone");
                AssertNull(await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, message.Id).ConfigureAwait(false), "message gone");
                AssertEqual(0, (await db.ConversationToolCalls.EnumerateByMessagesAsync(Constants.DefaultTenantId, conversation.Id, new List<string> { message.Id }).ConfigureAwait(false)).Count, "tool calls gone");
                AssertNull(await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false), "proposal gone");
                AssertNull(await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false), "tracked work gone");
            }));

            cases.Add(CaseAsync("message_sequence_counters_and_read", "Messages get sequences, update counters, and the read marker resets unread", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_seq")).ConfigureAwait(false);
                ConversationMessage first = await db.ConversationMessages.CreateAsync(NewMessage(conversation, "user says"), false).ConfigureAwait(false);
                ConversationMessage reply = NewMessage(conversation, "assistant says");
                reply.Role = ConversationMessageRoleEnum.Assistant;
                reply.ThinkingText = "pondering";
                reply.DurationMs = 1234;
                reply.CaptainId = "cpt_x";
                reply = await db.ConversationMessages.CreateAsync(reply, true).ConfigureAwait(false);
                ConversationMessage update = NewMessage(conversation, "voyage landed");
                update.Role = ConversationMessageRoleEnum.System;
                update.Kind = ConversationMessageKindEnum.WorkUpdate;
                update.TrackedWorkId = "atw_1";
                update = await db.ConversationMessages.CreateAsync(update, true).ConfigureAwait(false);

                AssertEqual(1, first.Sequence, "first sequence");
                AssertEqual(2, reply.Sequence, "second sequence");
                AssertEqual(3, update.Sequence, "third sequence");

                Conversation? afterAppend = await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false);
                AssertEqual(3, afterAppend!.MessageCount, "message count");
                AssertEqual(2, afterAppend.UnreadCount, "unread counts only flagged messages");
                AssertNotNull(afterAppend.LastMessageUtc, "last message time");

                ConversationMessage? readReply = await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, reply.Id).ConfigureAwait(false);
                AssertEqual(ConversationMessageRoleEnum.Assistant, readReply!.Role);
                AssertEqual("pondering", readReply.ThinkingText);
                AssertEqual(1234L, readReply.DurationMs);
                AssertEqual("cpt_x", readReply.CaptainId);

                readReply.ContentText = "edited";
                readReply.ProposalId = "aap_1";
                await db.ConversationMessages.UpdateAsync(readReply).ConfigureAwait(false);
                ConversationMessage? edited = await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, reply.Id).ConfigureAwait(false);
                AssertEqual("edited", edited!.ContentText);
                AssertEqual("aap_1", edited.ProposalId);
                AssertEqual(2, edited.Sequence, "sequence unchanged by update");

                AssertFalse(await db.Conversations.MarkReadAsync(Constants.DefaultTenantId, "usr_other", conversation.Id).ConfigureAwait(false), "another user cannot mark read");
                AssertTrue(await db.Conversations.MarkReadAsync(Constants.DefaultTenantId, "usr_seq", conversation.Id).ConfigureAwait(false), "owner marks read");
                Conversation? afterRead = await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false);
                AssertEqual(0, afterRead!.UnreadCount, "unread reset");

                AssertFalse(await db.Conversations.MarkUnreadAsync(Constants.DefaultTenantId, "usr_other", conversation.Id).ConfigureAwait(false), "another user cannot mark unread");
                AssertEqual(0, (await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.UnreadCount, "stranger left it read");
                AssertFalse(await db.Conversations.MarkUnreadAsync(Constants.DefaultTenantId, "usr_seq", "ath_missing").ConfigureAwait(false), "missing conversation");
                AssertTrue(await db.Conversations.MarkUnreadAsync(Constants.DefaultTenantId, "usr_seq", conversation.Id).ConfigureAwait(false), "owner marks unread");
                AssertEqual(1, (await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.UnreadCount, "unread set to one");
                AssertTrue(await db.Conversations.MarkUnreadAsync(Constants.DefaultTenantId, "usr_seq", conversation.Id).ConfigureAwait(false), "marking unread again");
                AssertEqual(1, (await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.UnreadCount, "marking unread again keeps one");

                AssertTrue(await db.Conversations.IncrementUnreadAsync(Constants.DefaultTenantId, conversation.Id).ConfigureAwait(false), "increment unread");
                AssertEqual(2, (await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.UnreadCount, "increment adds one");
                AssertFalse(await db.Conversations.IncrementUnreadAsync(Constants.DefaultTenantId, "ath_missing").ConfigureAwait(false), "increment on a missing conversation");
                AssertFalse(await db.Conversations.IncrementUnreadAsync("ten_other", conversation.Id).ConfigureAwait(false), "increment is tenant scoped");
                AssertEqual(2, (await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.UnreadCount, "other tenant left it alone");
            }));

            cases.Add(CaseAsync("message_turn_metrics_roundtrip", "A reply's turn telemetry (migration 82) round-trips through create, update, read, and enumerate", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_metrics")).ConfigureAwait(false);
                ConversationMessage question = await db.ConversationMessages.CreateAsync(NewMessage(conversation, "how fast?"), false).ConfigureAwait(false);

                // The reply's place is reserved first (no telemetry yet), then completed with the turn's metrics, as
                // AskTurnCoordinator does.
                ConversationMessage reply = NewMessage(conversation, String.Empty);
                reply.Role = ConversationMessageRoleEnum.Assistant;
                reply = await db.ConversationMessages.CreateAsync(reply, true).ConfigureAwait(false);
                ConversationMessage? reserved = await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, reply.Id).ConfigureAwait(false);
                AssertNull(reserved!.Metrics, "no telemetry on the reservation");

                reserved.ContentText = "Fast enough.";
                reserved.DurationMs = 2500;
                reserved.Metrics = new CaptainChatMetrics
                {
                    TimeToFirstTokenMs = 400.25,
                    TimeToFirstTextMs = 1000.5,
                    StreamingMs = 2099.75,
                    TotalMs = 2500,
                    TokensPerSecond = 57.125,
                    PromptTokens = 1050,
                    CompletionTokens = 120,
                    CachedTokens = 900,
                    TokensEstimated = false,
                    CostUsd = 0.0123,
                    ToolCallCount = 2,
                    ToolTimeMs = 812.5
                };
                await db.ConversationMessages.UpdateAsync(reserved).ConfigureAwait(false);

                ConversationMessage? read = await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, reply.Id).ConfigureAwait(false);
                CaptainChatMetrics? m = read!.Metrics;
                AssertNotNull(m, "metrics read back");
                AssertEqual(400.25, m!.TimeToFirstTokenMs, "ttft");
                AssertEqual(1000.5, m.TimeToFirstTextMs, "first text");
                AssertEqual(2099.75, m.StreamingMs, "streaming");
                AssertEqual(2500.0, m.TotalMs, "total is duration_ms");
                AssertEqual(57.125, m.TokensPerSecond, "tokens/sec");
                AssertEqual(1050, m.PromptTokens, "input");
                AssertEqual(120, m.CompletionTokens, "output");
                AssertEqual(900, m.CachedTokens, "cached");
                AssertEqual(1170, m.TotalTokens, "total tokens derived");
                AssertEqual(false, m.TokensEstimated, "reported");
                AssertTrue(m.CostUsd.HasValue && Math.Abs(m.CostUsd.Value - 0.0123) < 1e-9, "cost");
                AssertEqual(2, m.ToolCallCount, "tool calls");
                AssertEqual(812.5, m.ToolTimeMs, "tool time");

                // A runtime without usage: only timing and an estimate are stored; the rest stays null.
                ConversationMessage estimated = NewMessage(conversation, "plain");
                estimated.Role = ConversationMessageRoleEnum.Assistant;
                estimated.DurationMs = 900;
                estimated.Metrics = new CaptainChatMetrics { TimeToFirstTokenMs = 300, TimeToFirstTextMs = 300, StreamingMs = 600, CompletionTokens = 2, TokensEstimated = true, TokensPerSecond = 3.3333, ToolCallCount = 0, ToolTimeMs = 0 };
                estimated = await db.ConversationMessages.CreateAsync(estimated, true).ConfigureAwait(false);

                ConversationMessagePage page = await db.ConversationMessages.EnumerateAsync(Constants.DefaultTenantId, conversation.Id, null, 10).ConfigureAwait(false);
                ConversationMessage pagedQuestion = page.Messages.Single(x => x.Id == question.Id);
                ConversationMessage pagedReply = page.Messages.Single(x => x.Id == reply.Id);
                ConversationMessage pagedEstimated = page.Messages.Single(x => x.Id == estimated.Id);
                AssertNull(pagedQuestion.Metrics, "a user message has no telemetry");
                AssertEqual(120, pagedReply.Metrics!.CompletionTokens, "enumerate reads the columns too");
                AssertEqual(true, pagedEstimated.Metrics!.TokensEstimated, "estimate flag");
                AssertNull(pagedEstimated.Metrics.PromptTokens, "no input reported");
                AssertNull(pagedEstimated.Metrics.CachedTokens, "no cache reported");
                AssertNull(pagedEstimated.Metrics.CostUsd, "no cost reported");
                AssertNull(pagedEstimated.Metrics.TotalTokens, "no total without input");
                AssertEqual(0, pagedEstimated.Metrics.ToolCallCount, "zero tool calls stored as zero");

                // Clearing the metrics clears every column.
                pagedReply.Metrics = null;
                await db.ConversationMessages.UpdateAsync(pagedReply).ConfigureAwait(false);
                ConversationMessage? cleared = await db.ConversationMessages.ReadAsync(Constants.DefaultTenantId, reply.Id).ConfigureAwait(false);
                AssertNull(cleared!.Metrics, "cleared");
                AssertEqual(2500L, cleared.DurationMs, "duration kept");
            }));

            cases.Add(CaseAsync("message_sequence_monotonic_under_concurrency", "Concurrent appends to one conversation get unique, gap-free sequences", TestTags.Reliability, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_conc")).ConfigureAwait(false);
                List<Task<ConversationMessage>> appends = new List<Task<ConversationMessage>>();
                for (int i = 0; i < 25; i++)
                {
                    int n = i;
                    appends.Add(Task.Run(() => db.ConversationMessages.CreateAsync(NewMessage(conversation, "milestone " + n), true)));
                }

                ConversationMessage[] created = await Task.WhenAll(appends).ConfigureAwait(false);
                List<int> sequences = created.Select(m => m.Sequence).OrderBy(s => s).ToList();
                AssertEqual(25, sequences.Distinct().Count(), "unique sequences");
                AssertEqual(1, sequences.First(), "starts at 1");
                AssertEqual(25, sequences.Last(), "no gaps");

                Conversation? after = await db.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false);
                AssertEqual(25, after!.MessageCount, "count");
                AssertEqual(25, after.UnreadCount, "unread");
            }));

            cases.Add(CaseAsync("message_paging", "Message pages go backwards by sequence and report HasMore", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_page")).ConfigureAwait(false);
                for (int i = 1; i <= 5; i++) await db.ConversationMessages.CreateAsync(NewMessage(conversation, "m" + i), false).ConfigureAwait(false);

                ConversationMessagePage newest = await db.ConversationMessages.EnumerateAsync(Constants.DefaultTenantId, conversation.Id, null, 2).ConfigureAwait(false);
                AssertEqual(2, newest.Messages.Count, "page size");
                AssertEqual(4, newest.Messages[0].Sequence, "ascending order within the page");
                AssertEqual(5, newest.Messages[1].Sequence, "newest last");
                AssertTrue(newest.HasMore, "older messages exist");

                ConversationMessagePage older = await db.ConversationMessages.EnumerateAsync(Constants.DefaultTenantId, conversation.Id, 2, 10).ConfigureAwait(false);
                AssertEqual(1, older.Messages.Count, "before sequence 2");
                AssertEqual("m1", older.Messages[0].ContentText);
                AssertFalse(older.HasMore, "nothing older");

                ConversationMessagePage foreign = await db.ConversationMessages.EnumerateAsync("ten_other", conversation.Id, null, 10).ConfigureAwait(false);
                AssertEqual(0, foreign.Messages.Count, "tenant scoped");
            }));

            cases.Add(CaseAsync("message_create_missing_thread_throws", "Appending to a missing conversation throws", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation ghost = NewThread("usr_ghost");
                bool threw = false;
                try { await db.ConversationMessages.CreateAsync(NewMessage(ghost, "x"), false).ConfigureAwait(false); }
                catch (KeyNotFoundException) { threw = true; }
                AssertTrue(threw, "KeyNotFoundException expected");
            }));

            cases.Add(CaseAsync("tool_calls_roundtrip", "Tool calls round-trip per message", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_tc")).ConfigureAwait(false);
                ConversationMessage a = await db.ConversationMessages.CreateAsync(NewMessage(conversation, "a"), false).ConfigureAwait(false);
                ConversationMessage b = await db.ConversationMessages.CreateAsync(NewMessage(conversation, "b"), false).ConfigureAwait(false);

                ConversationToolCall okCall = NewToolCall(a, "enumerate");
                okCall.Ok = true;
                okCall.ElapsedMs = 42;
                okCall.ArgumentsText = "{\"entityType\":\"voyage\"}";
                okCall.ResultText = "{\"objects\":[]}";
                ConversationToolCall unknown = NewToolCall(b, "dispatch");
                unknown.Ok = null;
                ConversationToolCall failed = NewToolCall(b, "cancel_voyage");
                failed.Ok = false;
                await db.ConversationToolCalls.CreateManyAsync(new List<ConversationToolCall> { okCall, unknown, failed }).ConfigureAwait(false);

                List<ConversationToolCall> forA = await db.ConversationToolCalls.EnumerateByMessagesAsync(Constants.DefaultTenantId, conversation.Id, new List<string> { a.Id }).ConfigureAwait(false);
                AssertEqual(1, forA.Count, "one call on a");
                AssertEqual("enumerate", forA[0].ToolName);
                AssertEqual(true, forA[0].Ok);
                AssertEqual(42L, forA[0].ElapsedMs);
                AssertEqual("{\"entityType\":\"voyage\"}", forA[0].ArgumentsText);

                List<ConversationToolCall> both = await db.ConversationToolCalls.EnumerateByMessagesAsync(Constants.DefaultTenantId, conversation.Id, new List<string> { a.Id, b.Id }).ConfigureAwait(false);
                AssertEqual(3, both.Count, "three calls");
                AssertNull(both.First(c => c.ToolName == "dispatch").Ok, "null ok preserved");
                AssertEqual(false, both.First(c => c.ToolName == "cancel_voyage").Ok);
            }));

            cases.Add(CaseAsync("proposal_query_and_tally", "Proposals are read by approver, mission, deadline and tool, lists leave the diff out, and an answer keeps who gave it", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DateTime now = DateTime.UtcNow;
                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_query")).ConfigureAwait(false);
                Proposal open = NewProposal(conversation, "dispatch");
                open.EmployeeId = "emp_q";
                open.MissionId = "msn_q";
                open.DiffText = "+ one line";
                open.BasisKind = ProposalBasisEnum.BranchHead;
                open.BasisValue = "abc123";
                await db.Proposals.CreateAsync(open).ConfigureAwait(false);
                Proposal lapsed = NewProposal(conversation, "cancel_voyage");
                lapsed.EmployeeId = "emp_q";
                lapsed.ExpiresUtc = now.AddMinutes(-5);
                await db.Proposals.CreateAsync(lapsed).ConfigureAwait(false);

                ProposalQuery Query() => new ProposalQuery { TenantId = Constants.DefaultTenantId, Status = ProposalStatusEnum.Pending };
                AssertEqual(2L, (await db.Proposals.EnumerateAsync(Query()).ConfigureAwait(false)).TotalRecords, "both are pending");
                ProposalQuery query = Query();
                query.OpenAtUtc = now;
                EnumerationResult<Proposal> page = await db.Proposals.EnumerateAsync(query).ConfigureAwait(false);
                AssertEqual(open.Id, page.Objects.Single().Id, "a lapsed offer is left out");
                AssertNull(page.Objects.Single().DiffText, "a list has no diff");
                AssertEqual("abc123", page.Objects.Single().BasisValue, "but the basis");
                AssertEqual("+ one line", (await db.Proposals.ReadAsync(Constants.DefaultTenantId, open.Id).ConfigureAwait(false))!.DiffText, "one read has it");
                query = Query();
                query.MissionId = "msn_q";
                AssertEqual(open.Id, (await db.Proposals.EnumerateAsync(query).ConfigureAwait(false)).Objects.Single().Id, "by mission");
                query = Query();
                query.ExcludeTools = new List<string> { "dispatch" };
                AssertEqual(lapsed.Id, (await db.Proposals.EnumerateAsync(query).ConfigureAwait(false)).Objects.Single().Id, "without a tool");
                query = Query();
                query.ExcludeIds = new[] { open.Id };
                AssertEqual(lapsed.Id, (await db.Proposals.EnumerateAsync(query).ConfigureAwait(false)).Objects.Single().Id, "without an id");
                query = Query();
                query.ApproverUserId = "usr_stranger";
                AssertEqual(0L, (await db.Proposals.EnumerateAsync(query).ConfigureAwait(false)).TotalRecords, "a stranger approves nothing");
                query = Query();
                query.TenantId = "ten_other";
                AssertEqual(0L, (await db.Proposals.EnumerateAsync(query).ConfigureAwait(false)).TotalRecords, "another tenant sees nothing");
                AssertEqual(lapsed.Id, (await db.Proposals.EnumerateLapsedAsync(now).ConfigureAwait(false)).Single().Id, "the lapsed one");
                Proposal approved = new Proposal { TenantId = Constants.DefaultTenantId, ToolName = "dispatch", ArgumentsText = "{}", SummaryText = "approved", Status = ProposalStatusEnum.Approved, DecidedUtc = now.AddMinutes(-2) };
                await db.Proposals.CreateAsync(approved).ConfigureAwait(false);
                AssertEqual(approved.Id, (await db.Proposals.EnumerateApprovedBeforeAsync(now).ConfigureAwait(false)).Single().Id, "approved without an outcome");
                AssertEqual(0, (await db.Proposals.EnumerateApprovedBeforeAsync(now.AddMinutes(-3)).ConfigureAwait(false)).Count, "approved later");

                ProposalAnswer answer = new ProposalAnswer { UserId = "usr_query", Client = CredentialClientEnum.Cli, CredentialId = "crd_q", Reason = "not now" };
                AssertTrue(await db.Proposals.TryAnswerAsync(Constants.DefaultTenantId, open.Id, ProposalStatusEnum.Rejected, answer).ConfigureAwait(false), "answered");
                AssertFalse(await db.Proposals.TryAnswerAsync(Constants.DefaultTenantId, open.Id, ProposalStatusEnum.Approved, answer).ConfigureAwait(false), "once");
                Proposal? read = await db.Proposals.ReadAsync(Constants.DefaultTenantId, open.Id).ConfigureAwait(false);
                AssertEqual("not now", read!.DecisionReason);
                AssertEqual(CredentialClientEnum.Cli, read.DecidedClient!.Value);
                AssertEqual("crd_q", read.DecidedCredentialId);
                ProposalTally tally = await db.Proposals.CountAnswersAsync(Constants.DefaultTenantId, "emp_q", "dispatch").ConfigureAwait(false);
                AssertEqual(1L, tally.Denied, "one denial");
                AssertEqual(0L, tally.Approved, "no approval");
            }));

            cases.Add(CaseAsync("inbox_snoozes", "A snooze belongs to one person, can be changed and removed, and ends", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                DateTime now = DateTime.UtcNow;
                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = "msn_s", Kind = InboxItemKinds.Failed, UntilUtc = now.AddHours(1) }).ConfigureAwait(false);
                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = "msn_s", Kind = InboxItemKinds.Failed, UntilUtc = now.AddHours(3) }).ConfigureAwait(false);
                AssertEqual("msn_s", (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", InboxItemKinds.Failed, now.AddHours(2)).ConfigureAwait(false)).Single(), "the later time holds");
                AssertEqual(0, (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", InboxItemKinds.Review, now).ConfigureAwait(false)).Count, "of its kind only");
                AssertEqual(0, (await db.InboxSnoozes.ReadActiveIdsAsync("usr_b", InboxItemKinds.Failed, now).ConfigureAwait(false)).Count, "of its person only");
                AssertEqual(0, (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", InboxItemKinds.Failed, now.AddHours(4)).ConfigureAwait(false)).Count, "it ends");
                AssertEqual(0, await db.InboxSnoozes.DeletePastAsync(now).ConfigureAwait(false), "a live one stays");
                AssertEqual(1, await db.InboxSnoozes.DeletePastAsync(now.AddHours(4)).ConfigureAwait(false), "a past one is pruned");
                AssertFalse(await db.InboxSnoozes.DeleteAsync("usr_a", "msn_s", InboxItemKinds.Failed).ConfigureAwait(false), "nothing left");

                const string tasks = InboxItemKinds.BackgroundJobFailed;
                Job job = await db.Jobs.CreateAsync(new Job("dismissed", JobKindEnum.Sync) { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = job.Id, Kind = tasks, UntilUtc = InboxSnooze.Never }).ConfigureAwait(false);
                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = "job_later", Kind = tasks, UntilUtc = now.AddHours(1) }).ConfigureAwait(false);
                AssertEqual(2, (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", tasks, now).ConfigureAwait(false)).Count, "both are away");
                AssertEqual("job_later", (await db.InboxSnoozes.ReadAsideIdsAsync("usr_a", tasks, now).ConfigureAwait(false)).Single(), "only the snoozed one comes back");
                AssertEqual(1, await db.InboxSnoozes.DeletePastAsync(now.AddYears(10)).ConfigureAwait(false), "a dismissal does not pass");
                AssertEqual(job.Id, (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", tasks, now.AddYears(10)).ConfigureAwait(false)).Single(), "it holds");
                await db.Jobs.DeleteAsync(job.Id).ConfigureAwait(false);
                AssertEqual(1, await db.InboxSnoozes.DeletePastAsync(now).ConfigureAwait(false), "it goes with its job");

                // A dismissed merge entry, landing, mission or deployment goes with what it dismissed, and only then.
                MergeEntry entry = await db.MergeEntries.CreateAsync(new MergeEntry("feature/dismissed") { TenantId = Constants.DefaultTenantId, Status = MergeStatusEnum.Failed }).ConfigureAwait(false);
                Mission landing = await db.Missions.CreateAsync(new Mission("landing dismissed") { TenantId = Constants.DefaultTenantId, Status = MissionStatusEnum.LandingFailed }).ConfigureAwait(false);
                Mission failed = await db.Missions.CreateAsync(new Mission("failure dismissed") { TenantId = Constants.DefaultTenantId, Status = MissionStatusEnum.Failed }).ConfigureAwait(false);
                Deployment deployment = await db.Deployments.CreateAsync(new Deployment { TenantId = Constants.DefaultTenantId, Title = "dismissed", Status = DeploymentStatusEnum.Failed }).ConfigureAwait(false);
                DateTime dismissedUtc = now.AddMinutes(-1);
                foreach (InboxSnooze dismissal in new[]
                {
                    new InboxSnooze { EntityId = entry.Id, Kind = InboxItemKinds.MergeFailed },
                    new InboxSnooze { EntityId = landing.Id, Kind = InboxItemKinds.LandingFailed },
                    new InboxSnooze { EntityId = failed.Id, Kind = InboxItemKinds.Failed },
                    new InboxSnooze { EntityId = deployment.Id, Kind = InboxItemKinds.DeploymentFailed },
                })
                {
                    foreach (string user in new[] { "usr_a", "usr_b" })
                        await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = user, TenantId = Constants.DefaultTenantId, EntityId = dismissal.EntityId, Kind = dismissal.Kind, UntilUtc = InboxSnooze.Never, CreatedUtc = dismissedUtc }).ConfigureAwait(false);
                }

                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = "mrg_snoozed", Kind = InboxItemKinds.MergeFailed, UntilUtc = now.AddHours(1) }).ConfigureAwait(false);
                InboxSnooze read = (await db.InboxSnoozes.ReadDismissalsAsync("usr_a", InboxItemKinds.MergeFailed).ConfigureAwait(false)).Single();
                AssertEqual(entry.Id, read.EntityId, "a dismissal, and not the snooze");
                AssertTrue(Math.Abs((read.CreatedUtc - dismissedUtc).TotalSeconds) < 1, "with the time it was made");
                AssertEqual(0, (await db.InboxSnoozes.ReadDismissalsAsync("usr_c", InboxItemKinds.MergeFailed).ConfigureAwait(false)).Count, "of its person only");
                AssertEqual(0, await db.InboxSnoozes.DeletePastAsync(now).ConfigureAwait(false), "while they exist, the dismissals hold");

                AssertEqual(2, await db.InboxSnoozes.DeleteDismissalsAsync(failed.Id, InboxItemKinds.Failed).ConfigureAwait(false), "every person's dismissal of an item that left its failure");
                AssertEqual(0, await db.InboxSnoozes.DeleteDismissalsAsync("mrg_snoozed", InboxItemKinds.MergeFailed).ConfigureAwait(false), "a snooze is no dismissal");
                await db.InboxSnoozes.SetAsync(new InboxSnooze { UserId = "usr_a", TenantId = Constants.DefaultTenantId, EntityId = failed.Id, Kind = InboxItemKinds.Failed, UntilUtc = InboxSnooze.Never }).ConfigureAwait(false);

                await db.MergeEntries.DeleteAsync(entry.Id).ConfigureAwait(false);
                await db.Missions.DeleteAsync(landing.Id).ConfigureAwait(false);
                await db.Missions.DeleteAsync(failed.Id).ConfigureAwait(false);
                await db.Deployments.DeleteAsync(deployment.Id).ConfigureAwait(false);
                AssertEqual(7, await db.InboxSnoozes.DeletePastAsync(now).ConfigureAwait(false), "they go with the merge entry, the missions and the deployment");
                AssertEqual("mrg_snoozed", (await db.InboxSnoozes.ReadActiveIdsAsync("usr_a", InboxItemKinds.MergeFailed, now).ConfigureAwait(false)).Single(), "a snooze waits for its own time");
            }));

            cases.Add(CaseAsync("proposal_roundtrip_and_cas", "Proposals round-trip and transitions are compare-and-set", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_prop")).ConfigureAwait(false);
                Proposal proposal = NewProposal(conversation, "dispatch");
                proposal.ArgumentsText = "{\"title\":\"x\"}";
                proposal.SummaryText = "Dispatch voyage x";
                proposal.Source = ProposalSourceEnum.QuickAction;
                await db.Proposals.CreateAsync(proposal).ConfigureAwait(false);

                Proposal? read = await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Pending, read!.Status);
                AssertEqual(ProposalSourceEnum.QuickAction, read.Source);
                AssertEqual("{\"title\":\"x\"}", read.ArgumentsText);
                AssertEqual("Dispatch voyage x", read.SummaryText);
                AssertNull(await db.Proposals.ReadAsync("ten_other", proposal.Id).ConfigureAwait(false), "tenant scoped");

                List<Task<bool>> racers = new List<Task<bool>>();
                for (int i = 0; i < 8; i++)
                    racers.Add(Task.Run(() => db.Proposals.TryTransitionAsync(Constants.DefaultTenantId, proposal.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Approved, "usr_prop")));
                bool[] outcomes = await Task.WhenAll(racers).ConfigureAwait(false);
                AssertEqual(1, outcomes.Count(o => o), "exactly one transition wins");

                Proposal? approved = await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Approved, approved!.Status);
                AssertEqual("usr_prop", approved.DecidedByUserId);
                AssertNotNull(approved.DecidedUtc, "decided utc");

                approved.Status = ProposalStatusEnum.Executed;
                approved.ResultText = "{\"id\":\"vyg_1\"}";
                approved.ExecutedUtc = _Fixed;
                approved.MessageId = "amg_1";
                await db.Proposals.UpdateAsync(approved).ConfigureAwait(false);
                Proposal? executed = await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, executed!.Status);
                AssertEqual("{\"id\":\"vyg_1\"}", executed.ResultText);
                AssertSameInstant(_Fixed, executed.ExecutedUtc!.Value, "executed utc");
                AssertEqual("amg_1", executed.MessageId);

                AssertFalse(await db.Proposals.TryTransitionAsync(Constants.DefaultTenantId, proposal.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Rejected, "usr_prop").ConfigureAwait(false), "no longer pending");
            }));

            cases.Add(CaseAsync("proposal_queries", "Proposal queries filter by conversation, status, and age", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_pq")).ConfigureAwait(false);
                Proposal oldPending = NewProposal(conversation, "dispatch"); oldPending.CreatedUtc = DateTime.UtcNow.AddHours(-3);
                Proposal newPending = NewProposal(conversation, "cancel_voyage");
                Proposal rejected = NewProposal(conversation, "delete_vessel"); rejected.Status = ProposalStatusEnum.Rejected; rejected.CreatedUtc = DateTime.UtcNow.AddHours(-5);
                foreach (Proposal p in new[] { oldPending, newPending, rejected }) await db.Proposals.CreateAsync(p).ConfigureAwait(false);

                List<Proposal> pending = await db.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id, ProposalStatusEnum.Pending).ConfigureAwait(false);
                AssertEqual(2, pending.Count, "two pending");
                AssertEqual(oldPending.Id, pending[0].Id, "oldest first");
                List<Proposal> all = await db.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id, null).ConfigureAwait(false);
                AssertEqual(3, all.Count, "all");

                List<Proposal> expired = await db.Proposals.EnumeratePendingBeforeAsync(DateTime.UtcNow.AddHours(-1)).ConfigureAwait(false);
                AssertTrue(expired.Any(p => p.Id == oldPending.Id), "old pending is due");
                AssertFalse(expired.Any(p => p.Id == newPending.Id), "new pending is not due");
                AssertFalse(expired.Any(p => p.Id == rejected.Id), "decided proposals never expire");
            }));

            cases.Add(CaseAsync("tracked_work_lifecycle", "Tracked work is create-or-get, updates, and is queryable while active", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;

                Conversation conversation = await db.Conversations.CreateAsync(NewThread("usr_tw")).ConfigureAwait(false);
                TrackedWork first = await db.TrackedWork.CreateOrGetAsync(NewWork(conversation, TrackedEntityTypeEnum.Voyage, "vyg_track")).ConfigureAwait(false);
                TrackedWork again = await db.TrackedWork.CreateOrGetAsync(NewWork(conversation, TrackedEntityTypeEnum.Voyage, "vyg_track")).ConfigureAwait(false);
                AssertEqual(first.Id, again.Id, "same row for the same entity");
                TrackedWork job = await db.TrackedWork.CreateOrGetAsync(NewWork(conversation, TrackedEntityTypeEnum.Job, "job_track")).ConfigureAwait(false);
                AssertNotEqual(first.Id, job.Id, "different entity gets its own row");

                List<TrackedWork> concurrent = (await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => db.TrackedWork.CreateOrGetAsync(NewWork(conversation, TrackedEntityTypeEnum.Mission, "msn_race"))))).ConfigureAwait(false)).ToList();
                AssertEqual(1, concurrent.Select(w => w.Id).Distinct().Count(), "concurrent create-or-get yields one row");

                first.Status = "InProgress";
                first.SnapshotHash = "abc";
                first.LastChangeUtc = _Fixed;
                first.Title = "Voyage title";
                await db.TrackedWork.UpdateAsync(first).ConfigureAwait(false);
                TrackedWork? read = await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, first.Id).ConfigureAwait(false);
                AssertEqual("InProgress", read!.Status);
                AssertEqual("abc", read.SnapshotHash);
                AssertEqual("Voyage title", read.Title);
                AssertSameInstant(_Fixed, read.LastChangeUtc!.Value, "last change");

                List<TrackedWork> byEntity = await db.TrackedWork.EnumerateActiveByEntityAsync(TrackedEntityTypeEnum.Voyage, "vyg_track").ConfigureAwait(false);
                AssertEqual(1, byEntity.Count, "active by entity");

                read.State = TrackedWorkStateEnum.Succeeded;
                read.CompletedUtc = _Fixed.AddMinutes(5);
                await db.TrackedWork.UpdateAsync(read).ConfigureAwait(false);
                AssertEqual(0, (await db.TrackedWork.EnumerateActiveByEntityAsync(TrackedEntityTypeEnum.Voyage, "vyg_track").ConfigureAwait(false)).Count, "finished rows are not active");
                List<TrackedWork> active = await db.TrackedWork.EnumerateActiveAsync().ConfigureAwait(false);
                AssertFalse(active.Any(w => w.Id == first.Id), "finished not in sweep");
                AssertTrue(active.Any(w => w.Id == job.Id), "job still active");

                List<TrackedWork> byThread = await db.TrackedWork.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id).ConfigureAwait(false);
                AssertEqual(3, byThread.Count, "three tracked items");
                AssertEqual(0, (await db.TrackedWork.EnumerateByConversationAsync("ten_other", conversation.Id).ConfigureAwait(false)).Count, "tenant scoped");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Ask Conversation Database",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static Conversation NewThread(string userId)
        {
            Conversation conversation = new Conversation();
            conversation.TenantId = Constants.DefaultTenantId;
            conversation.UserId = userId;
            return conversation;
        }

        private static ConversationMessage NewMessage(Conversation conversation, string content)
        {
            ConversationMessage message = new ConversationMessage();
            message.TenantId = conversation.TenantId;
            message.UserId = conversation.UserId;
            message.ConversationId = conversation.Id;
            message.ContentText = content;
            return message;
        }

        private static ConversationToolCall NewToolCall(ConversationMessage message, string toolName)
        {
            ConversationToolCall call = new ConversationToolCall();
            call.TenantId = message.TenantId;
            call.UserId = message.UserId;
            call.ConversationId = message.ConversationId;
            call.MessageId = message.Id;
            call.CallId = "call_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            call.ToolName = toolName;
            return call;
        }

        private static Proposal NewProposal(Conversation conversation, string toolName)
        {
            Proposal proposal = new Proposal();
            proposal.TenantId = conversation.TenantId;
            proposal.UserId = conversation.UserId;
            proposal.ConversationId = conversation.Id;
            proposal.ToolName = toolName;
            proposal.SummaryText = toolName;
            return proposal;
        }

        private static TrackedWork NewWork(Conversation conversation, TrackedEntityTypeEnum type, string entityId)
        {
            TrackedWork work = new TrackedWork();
            work.TenantId = conversation.TenantId;
            work.UserId = conversation.UserId;
            work.ConversationId = conversation.Id;
            work.EntityType = type;
            work.EntityId = entityId;
            work.Title = entityId;
            return work;
        }

        private static void AssertSameInstant(DateTime expected, DateTime actual, string label)
        {
            double delta = Math.Abs((expected.ToUniversalTime() - actual.ToUniversalTime()).TotalMilliseconds);
            AssertTrue(delta < 1.0, label + ": expected " + expected.ToString("o") + " but was " + actual.ToString("o"));
        }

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
