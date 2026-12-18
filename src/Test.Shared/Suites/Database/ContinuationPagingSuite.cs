namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.19: MaxResults, Skip and ContinuationToken against the database. Each list that only grows is walked by its token
    /// with equal timestamps while rows arrive, its tokens are refused where they do not belong, and its page query uses an
    /// index. Runs against every provider.
    /// </summary>
    public sealed class ContinuationPagingSuite : IArmadaTestSuite
    {
        private const string _SuiteId = "Database.ContinuationPaging";
        private static readonly DateTime _Fixed = new DateTime(2026, 9, 1, 10, 0, 0, DateTimeKind.Utc).AddTicks(1234560);

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (string name in GrowingLists.Names)
            {
                cases.Add(Case("walk_" + name, name + ": a walk returns every row once under equal timestamps while rows arrive", async () =>
                {
                    using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    await WalkAsync(await GrowingLists.CreateAsync(name, database.Driver).ConfigureAwait(false)).ConfigureAwait(false);
                }));
            }

            cases.Add(Case("tokens_stay_with_their_query", "A token is refused for another tenant, list, filter or order, and when changed", async () =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = database.Driver;
                GrowingList events = await GrowingLists.CreateAsync("events", db).ConfigureAwait(false);
                GrowingList otherTenant = await GrowingLists.CreateAsync("events", db).ConfigureAwait(false);
                GrowingList signals = await GrowingLists.CreateAsync("signals", db).ConfigureAwait(false);
                for (int i = 0; i < 3; i++)
                {
                    await events.AddAsync(_Fixed).ConfigureAwait(false);
                    await otherTenant.AddAsync(_Fixed).ConfigureAwait(false);
                    await signals.AddAsync(_Fixed).ConfigureAwait(false);
                }

                string token = (await events.ReadAsync(1, null, null).ConfigureAwait(false)).Token!;
                await RefusedAsync(PagingException.MismatchedTokenCode, () => otherTenant.ReadAsync(1, null, token)).ConfigureAwait(false);
                await RefusedAsync(PagingException.MismatchedTokenCode, () => signals.ReadAsync(1, null, token)).ConfigureAwait(false);
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Events.EnumerateAsync(new EnumerationQuery { ContinuationToken = token })).ConfigureAwait(false);
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Fleets.EnumerateAsync(new EnumerationQuery { ContinuationToken = token })).ConfigureAwait(false);

                string all = (await db.Events.EnumerateAsync(new EnumerationQuery { MaxResults = 1 }).ConfigureAwait(false)).ContinuationToken!;
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Events.EnumerateAsync(new EnumerationQuery { ContinuationToken = all, EventType = "other" })).ConfigureAwait(false);
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Events.EnumerateAsync(new EnumerationQuery { ContinuationToken = all, Order = EnumerationOrderEnum.CreatedAscending })).ConfigureAwait(false);
                AssertEqual(2, (await db.Events.EnumerateAsync(new EnumerationQuery { ContinuationToken = all, MaxResults = 2 }).ConfigureAwait(false)).Objects.Count, "the page size may change during a walk");

                for (int i = 0; i < token.Length; i += 7)
                {
                    StringBuilder changed = new StringBuilder(token);
                    changed[i] = changed[i] == 'A' ? 'B' : 'A';
                    await RefusedAsync(PagingException.InvalidTokenCode, () => events.ReadAsync(1, null, changed.ToString())).ConfigureAwait(false);
                }

                await RefusedAsync(PagingException.InvalidTokenCode, () => events.ReadAsync(1, null, "not a token")).ConfigureAwait(false);
                await RefusedAsync(PagingException.MixedCode, () => events.ReadAsync(1, 1, token)).ConfigureAwait(false);
            }));

            cases.Add(Case("ascending_walk", "An oldest-first walk also picks up the rows that arrive at its end", async () =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = database.Driver;
                string tenant = (await db.Tenants.CreateAsync(new TenantMetadata("growing-ascending")).ConfigureAwait(false)).Id;
                List<string> added = new List<string>();
                for (int i = 0; i < 5; i++) added.Add((await db.Events.CreateAsync(new ArmadaEvent("paging.test", "row") { TenantId = tenant, CreatedUtc = _Fixed }).ConfigureAwait(false)).Id);
                List<string> seen = new List<string>();
                string? token = null;
                do
                {
                    EnumerationResult<ArmadaEvent> page = await db.Events.EnumerateAsync(tenant, new EnumerationQuery { MaxResults = 2, ContinuationToken = token, Order = EnumerationOrderEnum.CreatedAscending }).ConfigureAwait(false);
                    seen.AddRange(page.Objects.Select(row => row.Id));
                    if (token == null) added.Add((await db.Events.CreateAsync(new ArmadaEvent("paging.test", "late") { TenantId = tenant, CreatedUtc = _Fixed.AddSeconds(1) }).ConfigureAwait(false)).Id);
                    token = page.ContinuationToken;
                }
                while (token != null);
                AssertEqual(6, seen.Count, "every row once");
                AssertEqual(added[5], seen[5], "the late row is last");
                AssertTrue(added.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual(seen.OrderBy(id => id, StringComparer.Ordinal)), "the same rows");
            }));

            cases.Add(Case("offset_lists_take_tokens", "A list that does not grow serves the same members by offset", async () =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = database.Driver;
                string tenant = (await db.Tenants.CreateAsync(new TenantMetadata("growing-offset")).ConfigureAwait(false)).Id;
                for (int i = 0; i < 5; i++) await db.Fleets.CreateAsync(new Fleet("fleet-" + i) { TenantId = tenant, CreatedUtc = _Fixed }).ConfigureAwait(false);
                List<string> seen = new List<string>();
                string? token = null;
                do
                {
                    EnumerationResult<Fleet> page = await db.Fleets.EnumerateAsync(tenant, new EnumerationQuery { MaxResults = 2, ContinuationToken = token }).ConfigureAwait(false);
                    AssertEqual(5L, page.TotalRecords, "total");
                    AssertEqual(2, page.MaxResults!.Value, "size");
                    seen.AddRange(page.Objects.Select(row => row.Id));
                    token = page.ContinuationToken;
                }
                while (token != null);
                AssertEqual(5, seen.Distinct().Count(), "every fleet once");
                AssertEqual(5, seen.Count, "no repeat");

                string first = (await db.Fleets.EnumerateAsync(tenant, new EnumerationQuery { MaxResults = 2 }).ConfigureAwait(false)).ContinuationToken!;
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Vessels.EnumerateAsync(tenant, new EnumerationQuery { ContinuationToken = first })).ConfigureAwait(false);
                await RefusedAsync(PagingException.MismatchedTokenCode, () => db.Events.EnumerateAsync(tenant, new EnumerationQuery { ContinuationToken = first })).ConfigureAwait(false);
                EnumerationResult<Fleet> skipped = await db.Fleets.EnumerateAsync(tenant, new EnumerationQuery { MaxResults = 2, Skip = 3 }).ConfigureAwait(false);
                AssertTrue(seen.Skip(3).SequenceEqual(skipped.Objects.Select(row => row.Id)), "skip starts there");
                AssertNull(skipped.ContinuationToken, "nothing follows");
            }));

            cases.Add(Case("page_queries_use_an_index", "The page query of every growing list seeks in an index instead of reading the table", async () =>
            {
                using TestDatabase database = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                await PlanAsync(database, "events", "tenant_id = 'x'", "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "events", null, "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "signals", "tenant_id = 'x'", "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "signals", null, "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "request_history", "tenant_id = 'x'", "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "request_history", null, "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "token_usage", "tenant_id = 'x'", "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "token_usage", null, "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "usage_snapshots", "tenant_id = 'x'", "captured_utc").ConfigureAwait(false);
                await PlanAsync(database, "harbor_jobs", "harbor_id = 'x'", "launched_utc").ConfigureAwait(false);
                await PlanAsync(database, "stage_outcomes", "tenant_id = 'x'", "ended_utc").ConfigureAwait(false);
                await PlanAsync(database, "stage_outcomes", null, "ended_utc").ConfigureAwait(false);
                await PlanAsync(database, "captain_selection_decisions", "tenant_id = 'x' AND mission_id = 'x'", "evaluated_utc").ConfigureAwait(false);
                await PlanAsync(database, "blackbox_entries", null, "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "model_probe_runs", "tenant_id = 'x'", "created_utc").ConfigureAwait(false);
                await PlanAsync(database, "model_probe_runs", null, "created_utc").ConfigureAwait(false);
                // The calls of one message are few, so finding the message by index is enough.
                await PlanAsync(database, "conversation_tool_calls", "tenant_id = 'x' AND message_id = 'x'", null).ConfigureAwait(false);
            }));

            return new TestSuiteDescriptor(_SuiteId, "Continuation tokens and keyset paging", cases);
        }

        private static async Task WalkAsync(GrowingList list)
        {
            string last = await list.AddAsync(_Fixed.AddMinutes(-1)).ConfigureAwait(false);
            List<string> added = new List<string> { last };
            for (int i = 0; i < 5; i++) added.Add(await list.AddAsync(_Fixed).ConfigureAwait(false));
            string first = await list.AddAsync(_Fixed.AddMinutes(1)).ConfigureAwait(false);
            added.Add(first);

            List<string> whole = (await list.ReadAsync(100, null, null).ConfigureAwait(false)).Ids;
            AssertEqual(7, whole.Count, list.Name + " rows");
            AssertEqual(first, whole[0], list.Name + " newest first");
            AssertEqual(last, whole[6], list.Name + " oldest last");

            List<string> seen = new List<string>();
            string? token = null;
            int pages = 0;
            do
            {
                GrowingListPage page = await list.ReadAsync(2, null, token).ConfigureAwait(false);
                AssertEqual(7L + pages, page.Total, list.Name + " total counts the whole list on page " + pages);
                AssertTrue(page.Ids.Count <= 2, list.Name + " page size");
                seen.AddRange(page.Ids);
                token = page.Token;
                pages++;
                await list.AddAsync(_Fixed.AddMinutes(1 + pages)).ConfigureAwait(false);
            }
            while (token != null && pages < 20);

            AssertEqual(4, pages, list.Name + " pages");
            AssertTrue(whole.SequenceEqual(seen), list.Name + " walks the rows of the start, once and in order");
            AssertTrue((await list.ReadAsync(3, 4, null).ConfigureAwait(false)).Ids.SequenceEqual(whole.Take(3)), list.Name + " skips the four rows added during the walk");
        }

        private static async Task PlanAsync(TestDatabase database, string table, string? filter, string? timeColumn)
        {
            EnumerationQuery query = new EnumerationQuery { MaxResults = 25 };
            query.ContinuationToken = new ContinuationToken { List = table, Binding = QueryBinding.Of(query), SortKey = _Fixed.Ticks, Id = "x" }.Encode();
            KeysetPage page = new KeysetPage(table, query, QueryBinding.Of(query), timeColumn ?? "created_utc", false);
            string sql = "SELECT * FROM " + table + page.Where(filter == null ? String.Empty : " WHERE " + filter) + page.Tail + ";";
            bool sqlite = database.Driver is Armada.Core.Database.Sqlite.SqliteDatabaseDriver;
            using DbConnection connection = sqlite ? new SqliteConnection(database.ConnectionString) : new NpgsqlConnection(database.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            if (!sqlite)
            {
                // The tables are nearly empty, where PostgreSQL rightly scans. The question is whether an index can serve the query.
                using DbCommand settings = connection.CreateCommand();
                settings.CommandText = "SET enable_seqscan = off;";
                await settings.ExecuteNonQueryAsync().ConfigureAwait(false);
            }

            using DbCommand command = connection.CreateCommand();
            command.CommandText = (sqlite ? "EXPLAIN QUERY PLAN " : "EXPLAIN ") + sql;
            foreach (QueryParameter parameter in page.Parameters)
            {
                DbParameter bound = command.CreateParameter();
                bound.ParameterName = parameter.Name;
                bound.Value = parameter.Value;
                if (parameter.Value is DateTime time)
                {
                    bool text = sqlite || table == "events" || table == "signals" || table == "captain_selection_decisions";
                    bound.Value = text ? time.ToString("o") : DateTime.SpecifyKind(time, DateTimeKind.Unspecified);
                }

                command.Parameters.Add(bound);
            }

            StringBuilder plan = new StringBuilder();
            using (DbDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false))
            {
                while (await reader.ReadAsync().ConfigureAwait(false)) plan.AppendLine(reader.GetValue(reader.FieldCount - 1).ToString());
            }

            string text2 = plan.ToString();
            string label = table + (filter == null ? " without a filter" : " where " + filter) + ": " + text2;
            if (sqlite)
            {
                AssertTrue(text2.Contains("SEARCH", StringComparison.Ordinal), label);
                if (timeColumn != null) AssertTrue(text2.Contains(timeColumn + "<", StringComparison.Ordinal) || text2.Contains("(" + timeColumn + ",id)<", StringComparison.Ordinal), label);
                return;
            }

            AssertFalse(text2.Contains("Seq Scan", StringComparison.Ordinal), label);
            string condition = String.Join("\n", text2.Split('\n').Where(line => line.Contains("Index Cond", StringComparison.Ordinal)));
            AssertTrue(condition.Contains(timeColumn ?? "tenant_id", StringComparison.Ordinal), label);
        }

        private static async Task RefusedAsync(string code, Func<Task> act)
        {
            PagingException? refusal = null;
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (PagingException ex)
            {
                refusal = ex;
            }

            AssertNotNull(refusal, "refused with " + code);
            AssertEqual(code, refusal!.Code, "code");
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: _SuiteId, caseId: id, displayName: name, executeAsync: (CancellationToken token) => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
