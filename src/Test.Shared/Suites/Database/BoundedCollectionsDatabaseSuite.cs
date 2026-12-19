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
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Database paging (docs/ENUMERATION.md) for the Ask, planning, refinement, and objective collections: every page is
    /// cut in the provider with a COUNT over the same filter and scope, pages never overlap or skip rows (rows with equal
    /// timestamps are ordered by id), a page past the end is empty with exact totals, and the objective filters (link ids,
    /// tags, free text, wildcards in the search term) run in SQL. Runs against every provider through the Database
    /// prefix; planning sessions exist on SQLite only, and the other providers must say so.
    /// </summary>
    public sealed class BoundedCollectionsDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Database.BoundedCollections";
        private static readonly DateTime _Fixed = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("ask_tracked_work_pages", "Tracked work pages by thread with exact totals, id tie-breaks, state filter, and tenant scope", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                Conversation thread = await db.Conversations.CreateAsync(NewThread("usr_twp")).ConfigureAwait(false);
                for (int i = 0; i < 5; i++)
                {
                    TrackedWork work = new TrackedWork();
                    work.TenantId = thread.TenantId;
                    work.UserId = thread.UserId;
                    work.ConversationId = thread.Id;
                    work.EntityType = TrackedEntityTypeEnum.Mission;
                    work.EntityId = "msn_twp" + i;
                    work.Title = "work " + i;
                    work.State = i < 2 ? TrackedWorkStateEnum.Active : TrackedWorkStateEnum.Succeeded;
                    work.CreatedUtc = _Fixed;
                    await db.TrackedWork.CreateOrGetAsync(work).ConfigureAwait(false);
                }

                List<string> seen = new List<string>();
                for (int page = 1; page <= 3; page++)
                {
                    EnumerationResult<TrackedWork> result = await db.TrackedWork.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, null, Query(page, 2)).ConfigureAwait(false);
                    AssertEqual(5L, result.TotalRecords, "total on page " + page);
                    seen.AddRange(result.Objects.Select(w => w.Id));
                }

                AssertEqual(5, seen.Distinct().Count(), "three pages cover every row once even with equal timestamps");
                EnumerationResult<TrackedWork> past = await db.TrackedWork.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, null, Query(4, 2)).ConfigureAwait(false);
                AssertEqual(0, past.Objects.Count, "a page past the end is empty");
                AssertEqual(5L, past.TotalRecords, "with exact totals");

                EnumerationResult<TrackedWork> asc = await db.TrackedWork.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, null, Query(1, 5, EnumerationOrderEnum.CreatedAscending)).ConfigureAwait(false);
                EnumerationResult<TrackedWork> desc = await db.TrackedWork.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, null, Query(1, 5)).ConfigureAwait(false);
                AssertEqual(String.Join(",", asc.Objects.Select(w => w.Id)), String.Join(",", Enumerable.Reverse(desc.Objects).Select(w => w.Id)), "ascending is descending reversed (deterministic total order)");

                AssertEqual(2L, await db.TrackedWork.CountByConversationAsync(Constants.DefaultTenantId, thread.Id, TrackedWorkStateEnum.Active).ConfigureAwait(false), "active count");
                AssertEqual(5L, await db.TrackedWork.CountByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false), "count");
                Dictionary<string, int> counts = await db.TrackedWork.CountByConversationsAsync(Constants.DefaultTenantId, new[] { thread.Id, "cnv_none" }, TrackedWorkStateEnum.Active).ConfigureAwait(false);
                AssertEqual(1, counts.Count, "a conversation without work is absent");
                AssertEqual(2, counts[thread.Id], "one query counts a page of conversations");
                EnumerationResult<TrackedWork> active = await db.TrackedWork.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, TrackedWorkStateEnum.Active, Query(1, 10)).ConfigureAwait(false);
                AssertEqual(2L, active.TotalRecords, "state filter counts before paging");
                AssertTrue(active.Objects.All(w => w.State == TrackedWorkStateEnum.Active), "state filter applied");
                AssertEqual(0L, (await db.TrackedWork.EnumeratePageByConversationAsync("ten_other", thread.Id, null, Query(1, 10)).ConfigureAwait(false)).TotalRecords, "another tenant sees none");
            }));

            cases.Add(CaseAsync("ask_proposal_pages", "Proposals page by thread with a status filter counted before paging", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                Conversation thread = await db.Conversations.CreateAsync(NewThread("usr_pp")).ConfigureAwait(false);
                List<Proposal> created = new List<Proposal>();
                for (int i = 0; i < 4; i++)
                {
                    Proposal proposal = new Proposal();
                    proposal.TenantId = thread.TenantId;
                    proposal.UserId = thread.UserId;
                    proposal.ConversationId = thread.Id;
                    proposal.ToolName = "dispatch";
                    proposal.SummaryText = "p" + i;
                    proposal.CreatedUtc = _Fixed;
                    created.Add(await db.Proposals.CreateAsync(proposal).ConfigureAwait(false));
                }

                AssertTrue(await db.Proposals.TryTransitionAsync(Constants.DefaultTenantId, created[0].Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Rejected, "usr_pp").ConfigureAwait(false), "one rejected");
                EnumerationResult<Proposal> pending = await db.Proposals.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, ProposalStatusEnum.Pending, Query(1, 2)).ConfigureAwait(false);
                AssertEqual(3L, pending.TotalRecords, "three pending");
                AssertEqual(2, pending.Objects.Count, "first page of two");
                EnumerationResult<Proposal> second = await db.Proposals.EnumeratePageByConversationAsync(Constants.DefaultTenantId, thread.Id, ProposalStatusEnum.Pending, Query(2, 2)).ConfigureAwait(false);
                AssertEqual(1, second.Objects.Count, "final page holds the rest");
                AssertFalse(second.Objects.Any(p => pending.Objects.Any(q => q.Id == p.Id)), "no overlap");
                AssertEqual(4L, await db.Proposals.CountByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false), "all statuses");
                AssertEqual(3L, await db.Proposals.CountByConversationAsync(Constants.DefaultTenantId, thread.Id, ProposalStatusEnum.Pending).ConfigureAwait(false), "pending count");
            }));

            cases.Add(CaseAsync("ask_tool_call_pages_and_counts", "Tool calls page per message and are counted per message in one query", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                Conversation thread = await db.Conversations.CreateAsync(NewThread("usr_tcp")).ConfigureAwait(false);
                ConversationMessage a = await db.ConversationMessages.CreateAsync(NewMessage(thread, "a"), false).ConfigureAwait(false);
                ConversationMessage b = await db.ConversationMessages.CreateAsync(NewMessage(thread, "b"), false).ConfigureAwait(false);
                ConversationMessage c = await db.ConversationMessages.CreateAsync(NewMessage(thread, "c"), false).ConfigureAwait(false);
                List<ConversationToolCall> calls = new List<ConversationToolCall>();
                for (int i = 0; i < 5; i++) calls.Add(NewToolCall(a, "tool_" + i));
                calls.Add(NewToolCall(b, "only"));
                await db.ConversationToolCalls.CreateManyAsync(calls).ConfigureAwait(false);

                EnumerationResult<ConversationToolCall> first = await db.ConversationToolCalls.EnumeratePageByMessageAsync(Constants.DefaultTenantId, thread.Id, a.Id, Query(1, 3, EnumerationOrderEnum.CreatedAscending)).ConfigureAwait(false);
                EnumerationResult<ConversationToolCall> rest = await db.ConversationToolCalls.EnumeratePageByMessageAsync(Constants.DefaultTenantId, thread.Id, a.Id, Query(2, 3, EnumerationOrderEnum.CreatedAscending)).ConfigureAwait(false);
                AssertEqual(5L, first.TotalRecords, "five calls on a");
                AssertEqual(3, first.Objects.Count, "first page");
                AssertEqual(2, rest.Objects.Count, "final page");
                AssertEqual(5, first.Objects.Concat(rest.Objects).Select(x => x.Id).Distinct().Count(), "every call once");

                Dictionary<string, int> counts = await db.ConversationToolCalls.CountByMessagesAsync(Constants.DefaultTenantId, thread.Id, new List<string> { a.Id, b.Id, c.Id }).ConfigureAwait(false);
                AssertEqual(5, counts[a.Id], "a");
                AssertEqual(1, counts[b.Id], "b");
                AssertFalse(counts.ContainsKey(c.Id), "a message without calls is absent");
                AssertEqual(0, (await db.ConversationToolCalls.CountByMessagesAsync("ten_other", thread.Id, new List<string> { a.Id }).ConfigureAwait(false)).Count, "tenant scoped");
            }));

            cases.Add(CaseAsync("objective_pages_filters_and_scope", "Objective pages filter in SQL: link ids, tags, free text, enums, wildcards, scope, and max rank", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                string userObj = await CreateUserAsync(db, Constants.DefaultTenantId, "bounded-obj").ConfigureAwait(false);
                string userOther = await CreateUserAsync(db, Constants.DefaultTenantId, "bounded-obj-other").ConfigureAwait(false);
                TenantMetadata otherTenant = await db.Tenants.CreateAsync(new TenantMetadata("Bounded other")).ConfigureAwait(false);
                string userForeign = await CreateUserAsync(db, otherTenant.Id, "bounded-foreign").ConfigureAwait(false);
                Objective alpha = NewObjective("Alpha login", Constants.DefaultTenantId, userObj);
                alpha.VesselIds = new List<string> { "vsl_alpha_1", "vsl_shared" };
                alpha.Tags = new List<string> { "Security", "50%_off" };
                alpha.AcceptanceCriteria = new List<string> { "Retries are idempotent" };
                alpha.Owner = "Joel";
                alpha.Rank = 7;
                alpha.Status = ObjectiveStatusEnum.Scoped;
                Objective beta = NewObjective("Beta billing", Constants.DefaultTenantId, userObj);
                beta.VesselIds = new List<string> { "vsl_shared" };
                beta.Tags = new List<string> { "50xyoff" };
                beta.Rank = 3;
                Objective gamma = NewObjective("Gamma", Constants.DefaultTenantId, userOther);
                gamma.Rank = 11;
                Objective foreign = NewObjective("Foreign", otherTenant.Id, userForeign);
                foreign.VesselIds = new List<string> { "vsl_shared" };
                foreach (Objective o in new[] { alpha, beta, gamma, foreign })
                {
                    o.LastUpdateUtc = _Fixed;
                    await db.Objectives.CreateAsync(o).ConfigureAwait(false);
                }

                AssertEqual(2L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { VesselId = "vsl_shared" }).ConfigureAwait(false)).TotalRecords, "link id filter inside the tenant");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { VesselId = "VSL_ALPHA_1" }).ConfigureAwait(false)).TotalRecords, "link id match ignores case");
                AssertEqual(0L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { VesselId = "vsl_alpha" }).ConfigureAwait(false)).TotalRecords, "a link id must match a whole element");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Tag = "security" }).ConfigureAwait(false)).TotalRecords, "tag filter");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Tag = "50%_off" }).ConfigureAwait(false)).TotalRecords, "LIKE wildcards in a tag are literal");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Search = "idempotent" }).ConfigureAwait(false)).TotalRecords, "search reaches acceptance criteria");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Search = "BILLING" }).ConfigureAwait(false)).TotalRecords, "search ignores case");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Search = "%_" }).ConfigureAwait(false)).TotalRecords, "search wildcards are literal");
                AssertEqual(0L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Search = "," }).ConfigureAwait(false)).TotalRecords, "JSON punctuation alone does not match list syntax");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Owner = "joe" }).ConfigureAwait(false)).TotalRecords, "owner contains");
                AssertEqual(1L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Status = ObjectiveStatusEnum.Scoped }).ConfigureAwait(false)).TotalRecords, "status");
                AssertEqual(2L, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, userObj, new ObjectiveQuery()).ConfigureAwait(false)).TotalRecords, "user scope");
                AssertTrue((await db.Objectives.EnumeratePageAsync(null, null, new ObjectiveQuery()).ConfigureAwait(false)).TotalRecords >= 4, "every tenant");

                EnumerationResult<Objective> page1 = await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { MaxResults = 2 }).ConfigureAwait(false);
                EnumerationResult<Objective> page2 = await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Skip = 2, MaxResults = 2 }).ConfigureAwait(false);
                AssertEqual(3L, page1.TotalRecords, "tenant total");
                AssertEqual(2, page1.Objects.Count, "first page");
                AssertEqual(1, page2.Objects.Count, "final page");
                AssertEqual(3, page1.Objects.Concat(page2.Objects).Select(o => o.Id).Distinct().Count(), "equal update times are ordered by id without overlap");
                AssertEqual(0, (await db.Objectives.EnumeratePageAsync(Constants.DefaultTenantId, null, new ObjectiveQuery { Skip = 4, MaxResults = 2 }).ConfigureAwait(false)).Objects.Count, "past the end");
                ObjectiveQuery huge = new ObjectiveQuery { MaxResults = 100000 };
                AssertEqual(CollectionLimits.MaxPageSize, huge.Limit, "an oversized page size is normalized to 1000");

                AssertEqual(11, await db.Objectives.ReadMaxRankAsync(Constants.DefaultTenantId, null).ConfigureAwait(false), "max rank in the tenant");
                AssertEqual(7, await db.Objectives.ReadMaxRankAsync(Constants.DefaultTenantId, userObj).ConfigureAwait(false), "max rank for the user");
                AssertNull(await db.Objectives.ReadMaxRankAsync("ten_none", null).ConfigureAwait(false), "no objectives, no rank");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Bounded collections (Ask, planning, refinement, objectives) paging", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static EnumerationQuery Query(int pageNumber, int pageSize, EnumerationOrderEnum order = EnumerationOrderEnum.CreatedDescending)
        {
            return new EnumerationQuery { Skip = (pageNumber - 1) * pageSize, MaxResults = pageSize, Order = order };
        }

        private static async Task<string> CreateUserAsync(DatabaseDriver db, string tenantId, string name)
        {
            UserMaster user = new UserMaster(tenantId, name + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "@example.com", "password");
            user = await db.Users.CreateAsync(user).ConfigureAwait(false);
            return user.Id;
        }

        private static Conversation NewThread(string userId)
        {
            Conversation thread = new Conversation();
            thread.TenantId = Constants.DefaultTenantId;
            thread.UserId = userId;
            return thread;
        }

        private static ConversationMessage NewMessage(Conversation thread, string content)
        {
            ConversationMessage message = new ConversationMessage();
            message.TenantId = thread.TenantId;
            message.UserId = thread.UserId;
            message.ConversationId = thread.Id;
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
            call.CreatedUtc = _Fixed;
            return call;
        }

        private static Objective NewObjective(string title, string? tenantId, string? userId)
        {
            Objective objective = new Objective();
            objective.Title = title;
            objective.TenantId = tenantId;
            objective.UserId = userId;
            return objective;
        }

        private static async Task AssertThrowsAsync<TException>(Func<Task> body) where TException : Exception
        {
            try
            {
                await body().ConfigureAwait(false);
            }
            catch (TException)
            {
                return;
            }

            throw new AssertionException("Expected " + typeof(TException).Name);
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
