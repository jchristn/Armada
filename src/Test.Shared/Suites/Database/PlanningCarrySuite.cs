namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migration 221 (AG-3.17): every planning and refinement session becomes an archived conversation with the same id,
    /// private to its holder, with its transcript; voyages keep the conversation they came from, objectives join their two
    /// session lists, captains held by a session are freed, the verification agrees, a second run changes nothing, and the
    /// closing phase drops the old tables.
    /// </summary>
    public sealed class PlanningCarrySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.PlanningCarry";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "sessions_become_archived_conversations", "Sessions become archived conversations with their transcripts, links and freed captains; a second run changes nothing; the old tables are dropped",
                    CarryAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "merge_keeps_order_and_drops_duplicates", "The objective lists merge in order without duplicates or blanks, and a broken list reads as empty",
                    ct => { MergeCase(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Planning and refinement sessions carried over (AG-3.17)", cases);
        }

        private static async Task CarryAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("planningcarry", token: ct).ConfigureAwait(false);
            bool sqlite = isolated.Type == DatabaseTypeEnum.Sqlite;
            using (DatabaseDriver keep = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>())))
            {
                await keep.InitializeAsync(ct).ConfigureAwait(false);
                Captain captain = await keep.Captains.CreateAsync(new Captain("carry-captain"), ct).ConfigureAwait(false);
                Vessel vessel = await keep.Vessels.CreateAsync(new Vessel("carry-vessel", "https://example.invalid/carry.git"), ct).ConfigureAwait(false);
                Objective objective = await keep.Objectives.CreateAsync(new Objective { Title = "Carry objective" }, ct).ConfigureAwait(false);
                Voyage voyage = await keep.Voyages.CreateAsync(new Voyage("Carry voyage", "From a plan"), ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE captains SET state = 'Refining', current_session_id = 'ors_carry' WHERE id = '" + captain.Id + "'", ct).ConfigureAwait(false);

                string tenant = Constants.DefaultTenantId;
                string user = Constants.DefaultUserId;
                await isolated.QueryStringsAsync("INSERT INTO objective_refinement_sessions (id, objective_id, tenant_id, user_id, captain_id, vessel_id, title, status, created_utc, last_update_utc) VALUES "
                    + "('ors_carry', '" + objective.Id + "', '" + tenant + "', '" + user + "', '" + captain.Id + "', '" + vessel.Id + "', 'Refine it', 'Completed', '2026-11-01 00:00:00', '2026-11-01 00:05:00')", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("INSERT INTO objective_refinement_messages (id, objective_refinement_session_id, objective_id, tenant_id, user_id, role, sequence, content, created_utc, last_update_utc) VALUES "
                    + "('orm_b', 'ors_carry', '" + objective.Id + "', '" + tenant + "', NULL, 'assistant', 1, 'Here is a sharper scope.', '2026-11-01 00:02:00', '2026-11-01 00:02:00'), "
                    + "('orm_a', 'ors_carry', '" + objective.Id + "', '" + tenant + "', '" + user + "', 'User', 1, 'Sharpen this.', '2026-11-01 00:01:00', '2026-11-01 00:01:00')", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("INSERT INTO objective_refinement_sessions (id, objective_id, tenant_id, user_id, captain_id, title, status, created_utc, last_update_utc) VALUES "
                    + "('ors_orphan', '" + objective.Id + "', NULL, NULL, '" + captain.Id + "', 'Nobody holds it', 'Completed', '2026-11-01 00:00:00', '2026-11-01 00:00:00')", ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("UPDATE objectives SET planning_session_ids_json = '[\"psn_carry\",\"ors_carry\"]', refinement_session_ids_json = '[\"ors_carry\"]' WHERE id = '" + objective.Id + "'", ct).ConfigureAwait(false);

                if (sqlite)
                {
                    // Planning sessions only ever existed on SQLite. This one lost its owner: it goes to the tenant's administrator.
                    await isolated.QueryStringsAsync("INSERT INTO planning_sessions (id, tenant_id, user_id, captain_id, vessel_id, title, status, created_utc, last_update_utc) VALUES "
                        + "('psn_carry', '" + tenant + "', NULL, '" + captain.Id + "', '" + vessel.Id + "', 'Plan it', 'Stopped', '2026-11-02 00:00:00', '2026-11-02 00:00:00')", ct).ConfigureAwait(false);
                    await isolated.QueryStringsAsync("INSERT INTO planning_session_messages (id, planning_session_id, tenant_id, user_id, role, sequence, content, created_utc, last_update_utc) VALUES "
                        + "('psm_carry', 'psn_carry', '" + tenant + "', NULL, 'System', 1, 'Plan ready.', '2026-11-02 00:01:00', '2026-11-02 00:01:00')", ct).ConfigureAwait(false);
                    await isolated.QueryStringsAsync("UPDATE voyages SET source_planning_session_id = 'psn_carry', source_planning_message_id = 'psm_carry' WHERE id = '" + voyage.Id + "'", ct).ConfigureAwait(false);
                }

                await RunStepAsync(isolated, ct).ConfigureAwait(false);
                await RunStepAsync(isolated, ct).ConfigureAwait(false);

                Conversation refined = (await keep.Conversations.ReadByIdAsync("ors_carry", ct).ConfigureAwait(false))!;
                AssertNotNull(refined, "the refinement session is a conversation with the same id");
                AssertTrue(refined.Archived, "archived");
                AssertFalse(refined.Shared, "private");
                AssertEqual(user, refined.UserId, "to its holder");
                AssertEqual(objective.Id, refined.ObjectiveId, "about its objective");
                AssertEqual(vessel.Id, refined.VesselId, "on its vessel");
                List<string> transcript = await isolated.QueryStringsAsync("SELECT id || ':' || sequence || ':' || role FROM conversation_messages WHERE conversation_id = 'ors_carry' ORDER BY sequence", ct).ConfigureAwait(false);
                AssertEqual("orm_a:1:User|orm_b:2:Assistant", String.Join("|", transcript), "numbered again in order, roles mapped, carried once");
                AssertNull(await keep.Conversations.ReadByIdAsync("ors_orphan", ct).ConfigureAwait(false), "a session nobody holds is not carried");

                Captain freed = (await keep.Captains.ReadAsync(captain.Id, ct).ConfigureAwait(false))!;
                AssertEqual(CaptainStateEnum.Idle, freed.State, "freed");
                AssertNull(freed.CurrentSessionId, "no session");

                Objective merged = (await keep.Objectives.ReadAsync(objective.Id, ct).ConfigureAwait(false))!;
                AssertEqual("psn_carry,ors_carry", String.Join(",", merged.ConversationIds), "lists joined in order without duplicates");

                if (sqlite)
                {
                    Conversation planned = (await keep.Conversations.ReadByIdAsync("psn_carry", ct).ConfigureAwait(false))!;
                    AssertNotNull(planned, "the planning session is a conversation with the same id");
                    AssertEqual(user, planned.UserId, "an ownerless session goes to the tenant's administrator");
                    AssertTrue(planned.Archived, "archived");
                    Voyage linked = (await keep.Voyages.ReadAsync(voyage.Id, ct).ConfigureAwait(false))!;
                    AssertEqual("psn_carry", linked.SourceConversationId, "voyage source conversation");
                    AssertEqual("psm_carry", linked.SourceMessageId, "voyage source message");
                }

                await VerifyAsync(isolated, 0, ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("DELETE FROM conversation_messages WHERE id = 'orm_b'", ct).ConfigureAwait(false);
                await VerifyAsync(isolated, 1, ct).ConfigureAwait(false);
                await isolated.QueryStringsAsync("INSERT INTO conversation_messages (id, tenant_id, user_id, conversation_id, sequence, role, kind, content_text, created_utc, last_update_utc) VALUES "
                    + "('orm_b', '" + tenant + "', NULL, 'ors_carry', 2, 'Assistant', 'Text', 'Here is a sharper scope.', '2026-11-01 00:02:00', '2026-11-01 00:02:00')", ct).ConfigureAwait(false);
            }

            using (DatabaseDriver closing = Driver(isolated, SchemaPlan.Shipped))
            {
                await closing.InitializeAsync(ct).ConfigureAwait(false);
                AssertEqual(0, (await closing.GetPendingRemovalsAsync(ct).ConfigureAwait(false)).Count, "nothing pending");
                AssertNotNull(await closing.Conversations.ReadByIdAsync("ors_carry", ct).ConfigureAwait(false), "the conversation outlives the old tables");
            }

            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            SchemaStepContext context = new SchemaStepContext(connection, null, isolated.Type);
            foreach (string table in new[] { "planning_sessions", "planning_session_messages", "objective_refinement_sessions", "objective_refinement_messages" })
                AssertFalse(await context.TableExistsAsync(table, ct).ConfigureAwait(false), table + " dropped");
            AssertFalse(await context.ColumnExistsAsync("objectives", "planning_session_ids_json", ct).ConfigureAwait(false), "objective planning list dropped");
            AssertFalse(await context.ColumnExistsAsync("objectives", "refinement_session_ids_json", ct).ConfigureAwait(false), "objective refinement list dropped");
            AssertFalse(await context.ColumnExistsAsync("voyages", "source_planning_session_id", ct).ConfigureAwait(false), "voyage planning source dropped");
        }

        private static void MergeCase()
        {
            List<string> merged = PlanningCarryStep.Merge(new List<string> { "a", " " }, new List<string> { "B", "c" }, new List<string> { "b", "a" });
            AssertEqual("a,B,c", String.Join(",", merged), "first spelling kept, blanks dropped");
            AssertEqual(0, PlanningCarryStep.Read("not json").Count, "broken list");
            AssertEqual(0, PlanningCarryStep.Read(DBNull.Value).Count, "null list");
            AssertEqual("x", String.Join(",", PlanningCarryStep.Read("[\"x\"]")), "list read");
        }

        private static async Task RunStepAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            // SQLite commits only under the write gate, as the migration runner holds it.
            using IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite
                ? await Armada.Core.Database.Sqlite.SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct).ConfigureAwait(false)
                : null;
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            await new PlanningCarryStep().RunAsync(new SchemaStepContext(connection, null, isolated.Type), ct).ConfigureAwait(false);
        }

        private static async Task VerifyAsync(IsolatedTestDatabase isolated, int expected, CancellationToken ct)
        {
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            List<string> mismatches = await PlanningCarryVerification.Instance.VerifyAsync(new SchemaStepContext(connection, null, isolated.Type), ct).ConfigureAwait(false);
            AssertEqual(expected, mismatches.Count, "verification: " + String.Join("; ", mismatches));
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, SchemaPlan plan)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, logging);
            driver.SchemaPlan = plan;
            return driver;
        }
    }
}
