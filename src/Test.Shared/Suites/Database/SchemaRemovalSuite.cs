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
    /// AG-1.4 and AG-1.6: schema steps that drop and rename, data steps, and the closing phase that works off a removal
    /// list. The database cases run on the configured provider with a <see cref="SchemaPlan"/> of their own, so they
    /// prove the mechanism on the real schema whatever <see cref="SchemaRemovals.All"/> holds.
    /// </summary>
    public sealed class SchemaRemovalSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.SchemaRemoval";
        private const string _Item = "Test";
        private const string _Nothing = "Nothing to keep.";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("generator_drops_and_renames", "The generator writes drops, renames and data steps for both providers and refuses unsafe names", TestTags.Positive, GeneratorAsync),
                Case("sqlite_definition_without_column", "A stored SQLite table definition loses one column and the constraints that use it, and nothing else", TestTags.Positive, DefinitionAsync),
                Case("closing_phase_drops_everything", "After the data step and the verification, one start drops the persona tables, two captain columns and the unique token column, and keeps the rest", TestTags.Positive, ClosingAsync),
                Case("failed_verification_drops_nothing", "Verifications that fail stop the start before the first drop and are all reported, and the next start finishes", TestTags.Negative, VerificationAsync),
                Case("failed_drop_rolls_back", "A drop that fails takes back the drops before it", TestTags.Negative, RollbackAsync),
                Case("failed_data_step_is_not_recorded", "A data step that fails takes its whole migration back, and the next start runs it again", TestTags.Negative, DataStepAsync),
                Case("renames_keep_rows_and_links", "A renamed table and column keep their rows, foreign keys and indexes, and running the migration again changes nothing", TestTags.Positive, RenameAsync),
                Case("newer_database_is_left_alone", "A database that a newer build migrated loses nothing", TestTags.Negative, NewerAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Schema removals, renames and data steps (AG-1.4, AG-1.6)", cases);
        }

        private static Task GeneratorAsync(CancellationToken ct)
        {
            DatabaseTypeEnum lite = DatabaseTypeEnum.Sqlite;
            DatabaseTypeEnum pg = DatabaseTypeEnum.Postgresql;
            AssertEqual("DROP TABLE IF EXISTS t;", SchemaSqlGenerator.Statement(lite, SchemaOperation.DropTable("t")), "SQLite drop table");
            AssertEqual("DROP TABLE IF EXISTS t;", SchemaSqlGenerator.Statement(pg, SchemaOperation.DropTable("t")), "PostgreSQL drop table");
            AssertEqual("ALTER TABLE t DROP COLUMN c;", SchemaSqlGenerator.Statement(lite, SchemaOperation.DropColumn("t", "c")), "SQLite drop column");
            AssertEqual("ALTER TABLE t DROP COLUMN IF EXISTS c;", SchemaSqlGenerator.Statement(pg, SchemaOperation.DropColumn("t", "c")), "PostgreSQL drop column");
            AssertEqual("DROP INDEX IF EXISTS i;", SchemaSqlGenerator.Statement(pg, SchemaOperation.DropIndex("t", "i")), "drop index");
            AssertEqual("ALTER TABLE a RENAME TO b;", SchemaSqlGenerator.Statement(lite, SchemaOperation.RenameTable("a", "b")), "rename table");
            AssertEqual("ALTER TABLE t RENAME COLUMN a TO b;", SchemaSqlGenerator.Statement(pg, SchemaOperation.RenameColumn("t", "a", "b")), "rename column");

            TestDataStep first = new TestDataStep("move", 1, (context, token) => Task.CompletedTask);
            TestDataStep second = new TestDataStep("move", 2, (context, token) => Task.CompletedTask);
            SchemaMigration one = new SchemaMigrationDefinition(999, "test").RenameTable("a", "b").DataStep(first).Build(lite);
            SchemaMigration two = new SchemaMigrationDefinition(999, "test").RenameTable("a", "b").DataStep(second).Build(lite);
            AssertEqual("-- data step: move, revision 1", one.Statements[1], "the step is a comment among the statements");
            AssertNotEqual(SchemaSourceSuite.Canonical(one), SchemaSourceSuite.Canonical(two), "the pinned text covers the revision");
            AssertNull(one.AlreadyAppliedCheckSql, "a migration that ends in a data step has nothing to look for");
            AssertNotNull(new SchemaMigrationDefinition(999, "test").DataStep(first).RenameTable("a", "b").Build(lite).AlreadyAppliedCheckSql, "a rename at the end can be looked for");

            AssertThrows<ArgumentException>(() => SchemaOperation.DropTable("t; DROP TABLE users"), "not an identifier");
            AssertThrows<ArgumentException>(() => SchemaOperation.RenameTable("t", "t"), "renamed to itself");
            AssertThrows<ArgumentException>(() => SchemaOperation.RunDataStep(new TestDataStep("two\nlines", 1, (context, token) => Task.CompletedTask)), "a step name on two lines");
            AssertThrows<ArgumentException>(() => SchemaOperation.RunDataStep(new TestDataStep("move", 0, (context, token) => Task.CompletedTask)), "a step without a revision");
            AssertThrows<ArgumentNullException>(() => SchemaRemoval.OfTable("t", _Item, "", _Nothing), "a removal without a reason");
            AssertThrows<ArgumentNullException>(() => SchemaRemoval.OfTable("t", _Item, "Unused.", ""), "a removal that does not say how it was verified");
            return Task.CompletedTask;
        }

        private static Task DefinitionAsync(CancellationToken ct)
        {
            SqliteTableDefinition table = new SqliteTableDefinition("t", "CREATE TABLE IF NOT EXISTS t (\n id TEXT PRIMARY KEY, -- the key, (always)\n \"token\" TEXT NOT NULL UNIQUE,\n"
                + " note TEXT DEFAULT 'a, (token) UNIQUE', amount DECIMAL(18, 6) CHECK (amount > 0), owner TEXT REFERENCES users(token), plain TEXT,\n"
                + " UNIQUE (note, token), /* token */ CONSTRAINT c CHECK (length(token) > 3), FOREIGN KEY (note) REFERENCES notes(token) ON DELETE CASCADE) STRICT");
            AssertTrue(table.NeedsRebuild("token"), "unique");
            AssertTrue(table.NeedsRebuild("amount"), "in a check");
            AssertTrue(table.NeedsRebuild("owner"), "in a foreign key");
            AssertTrue(table.NeedsRebuild("note"), "in a table constraint");
            AssertFalse(table.NeedsRebuild("plain"), "plain column");
            AssertThrows<InvalidOperationException>(() => table.CreateWithoutColumn("id", "n"), "the primary key stays");
            AssertThrows<InvalidOperationException>(() => table.CreateWithoutColumn("missing", "n"), "no such column");
            AssertThrows<InvalidOperationException>(() => table.CreateWithoutColumn("token", "n"), "the foreign key of another column names it");

            table = new SqliteTableDefinition("t", "CREATE TABLE \"t\" (id TEXT, token TEXT UNIQUE, note TEXT DEFAULT 'a, (token) UNIQUE', UNIQUE (note, token), FOREIGN KEY (note) REFERENCES notes(token), PRIMARY KEY (id, note)) WITHOUT ROWID");
            AssertEqual("CREATE TABLE \"n\" (id TEXT, note TEXT DEFAULT 'a, (token) UNIQUE', FOREIGN KEY (note) REFERENCES notes(token), PRIMARY KEY (id, note)) WITHOUT ROWID;", table.CreateWithoutColumn("token", "n"), "only the column and its unique constraint go");
            AssertThrows<InvalidOperationException>(() => table.CreateWithoutColumn("note", "n"), "part of the key");
            AssertFalse(SchemaSqlGenerator.RebuildWithoutColumn(table, "token", new[] { "id", "note" }, Array.Empty<string>()).Exists(sql => sql.Contains("ORDER BY rowid", StringComparison.Ordinal)), "a table without rowid is copied as it comes");
            return Task.CompletedTask;
        }

        private static async Task ClosingAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("closing", ct);
            List<string> credentials = await isolated.QueryStringsAsync("SELECT id || user_id || name FROM credentials ORDER BY id", ct);
            AssertTrue(credentials.Count >= 1, "credentials seeded");
            long personas = await isolated.CountAsync("personas", ct);
            AssertEqual(2L, personas, "personas seeded");
            HashSet<string> before = await SnapshotAsync(isolated, ct);

            TestCountVerification verification = Verification();
            SchemaPlan plan = new SchemaPlan(PersonaRemovals(verification), MoveDefinition());
            using DatabaseDriver driver = Driver(isolated, plan);
            AssertEqual(PersonaRemovals(verification).Count, (await driver.GetPendingRemovalsAsync(ct)).Count, "everything is pending");
            await driver.InitializeAsync(ct);

            HashSet<string> expected = new SchemaExpectation(isolated.Type, before).Apply(MoveDefinition().Operations).Apply(plan.Removals.Select(r => r.Operation)).Items;
            await AssertSchemaAsync(isolated, expected, "after the closing phase", ct);
            AssertEqual(1, verification.Runs, "a verification shared by three entries ran once");
            AssertEqual(personas, await isolated.CountAsync("moved_personas", ct), "personas moved");
            AssertTrue(credentials.SequenceEqual(await isolated.QueryStringsAsync("SELECT id || user_id || name FROM credentials ORDER BY id", ct)), "every credential kept");
            AssertEqual(1L, await isolated.CountAsync("captains", ct), "captain kept");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "nothing pending");

            if (isolated.Type == DatabaseTypeEnum.Sqlite)
            {
                AssertEqual(2, (await isolated.QueryStringsAsync("SELECT \"table\" FROM pragma_foreign_key_list('credentials')", ct)).Count, "the rebuilt table keeps its foreign keys");
                AssertEqual("ok", (await isolated.QueryStringsAsync("PRAGMA integrity_check;", ct))[0], "integrity");
            }

            // The next start and a replay of every migration leave it as it is.
            await driver.InitializeAsync(ct);
            AssertEqual(1, verification.Runs, "nothing left to verify");
            await driver.ReplayMigrationsAsync(ct);
            await AssertSchemaAsync(isolated, expected, "after a replay", ct);
        }

        private static async Task VerificationAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("verify", ct);
            List<SchemaRemoval> removals = PersonaRemovals(Verification());
            removals.Add(SchemaRemoval.OfColumn("missions", "employee_name", _Item, "Renamed.", "Counted.", new TestCountVerification("second", "SELECT 1", "SELECT 2")));
            using DatabaseDriver failing = Driver(isolated, new SchemaPlan(removals, MoveDefinition("WHERE name <> 'persona-b'")));
            SchemaVerificationException? stopped = null;
            try { await failing.InitializeAsync(ct); }
            catch (SchemaVerificationException ex) { stopped = ex; }
            AssertNotNull(stopped, "the start stopped");
            AssertEqual("personas: 2 old rows, 1 moved|second: 1 old rows, 2 moved", string.Join("|", stopped!.Mismatches), "every mismatch is reported");
            AssertContains("No old table or column was dropped", stopped.Message, "message");
            AssertEqual(901, await failing.GetSchemaVersionAsync(ct), "the migration itself is recorded");
            AssertEqual(removals.Count, (await failing.GetPendingRemovalsAsync(ct)).Count, "nothing dropped");
            AssertEqual(2L, await isolated.CountAsync("personas", ct), "the old rows are there");

            // Fixed by hand: the next start has no migration left and still finishes the closing phase.
            await isolated.QueryStringsAsync("INSERT INTO moved_personas (id, name) SELECT id, name FROM personas WHERE name = 'persona-b'", ct);
            using DatabaseDriver fixedDriver = Driver(isolated, new SchemaPlan(PersonaRemovals(Verification()), MoveDefinition()));
            await fixedDriver.InitializeAsync(ct);
            AssertEqual(0, (await fixedDriver.GetPendingRemovalsAsync(ct)).Count, "dropped on the next start");
            AssertEqual(2L, await isolated.CountAsync("moved_personas", ct), "moved rows kept");
        }

        private static async Task RollbackAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("rollback", ct);
            await isolated.QueryStringsAsync("CREATE TABLE test_parent (id TEXT PRIMARY KEY)", ct);
            await isolated.QueryStringsAsync("CREATE TABLE test_child (id TEXT PRIMARY KEY, parent_id TEXT REFERENCES test_parent(id) ON DELETE CASCADE)", ct);
            await isolated.QueryStringsAsync("INSERT INTO test_parent (id) VALUES ('p')", ct);
            await isolated.QueryStringsAsync("INSERT INTO test_child (id, parent_id) VALUES ('c', 'p')", ct);
            HashSet<string> before = await SnapshotAsync(isolated, ct);
            List<SchemaRemoval> wrongOrder = new List<SchemaRemoval>
            {
                SchemaRemoval.OfColumn("credentials", "bearer_token", _Item, "Hashed.", _Nothing),
                SchemaRemoval.OfTable("test_parent", _Item, "Unused.", _Nothing),
                SchemaRemoval.OfTable("test_child", _Item, "Unused.", _Nothing)
            };

            using DatabaseDriver driver = Driver(isolated, new SchemaPlan(wrongOrder));
            bool failed = false;
            try { await driver.InitializeAsync(ct); }
            catch (Exception ex) when (ex is InvalidOperationException || ex is DbException) { failed = true; }
            AssertTrue(failed, "a table that another one refers to is not dropped");
            await AssertSchemaAsync(isolated, before, "after the rollback", ct);
            AssertEqual(1L, await isolated.CountAsync("test_child", ct), "no cascade reached the child");

            wrongOrder.Reverse();
            using DatabaseDriver ordered = Driver(isolated, new SchemaPlan(wrongOrder));
            await ordered.InitializeAsync(ct);
            AssertEqual(0, (await ordered.GetPendingRemovalsAsync(ct)).Count, "children first works");
        }

        private static async Task DataStepAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("datastep", ct);
            HashSet<string> before = await SnapshotAsync(isolated, ct);
            int latest;
            bool fail = true;
            SchemaMigrationDefinition definition = new SchemaMigrationDefinition(901, "Test move").CreateTable(MovedTable()).DataStep(new TestDataStep("move", 1, async (context, token) =>
            {
                await context.ExecuteAsync("INSERT INTO moved_personas (id, name) SELECT id, name FROM personas", token).ConfigureAwait(false);
                if (fail) throw new SchemaVerificationException("move", new[] { "a row is missing" });
            }));
            using DatabaseDriver driver = Driver(isolated, new SchemaPlan(PersonaRemovals(Verification()), definition));
            using (DatabaseDriver shipped = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>()))) latest = shipped.GetLatestSchemaVersion();

            await AssertThrowsAsync<SchemaVerificationException>(() => driver.InitializeAsync(ct), "the start stopped").ConfigureAwait(false);
            AssertEqual(latest, await driver.GetSchemaVersionAsync(ct), "the migration is not recorded");
            await AssertSchemaAsync(isolated, before, "after the failed step", ct);

            fail = false;
            await driver.InitializeAsync(ct);
            AssertEqual(901, await driver.GetSchemaVersionAsync(ct), "recorded");
            AssertEqual(2L, await isolated.CountAsync("moved_personas", ct), "moved once");
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "closed");
        }

        private static async Task RenameAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("rename", ct);
            SchemaMigrationDefinition create = new SchemaMigrationDefinition(901, "Test tables")
                .CreateTable(new SchemaTable("test_threads", new[]
                {
                    new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                    new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text)
                }))
                .CreateIndex(new SchemaIndex("idx_test_threads_thread", "test_threads", false, "thread_id"));
            using (DatabaseDriver first = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>(), create))) await first.InitializeAsync(ct);
            await isolated.QueryStringsAsync("INSERT INTO test_threads (id, thread_id) VALUES ('a', 'b')", ct);
            await isolated.QueryStringsAsync("CREATE TABLE test_child (id TEXT PRIMARY KEY, thread TEXT REFERENCES test_threads(id))", ct);
            await isolated.QueryStringsAsync("INSERT INTO test_child (id, thread) VALUES ('c', 'a')", ct);
            HashSet<string> before = await SnapshotAsync(isolated, ct);

            SchemaMigrationDefinition rename = new SchemaMigrationDefinition(902, "Test renames")
                .RenameTable("test_threads", "test_conversations")
                .RenameColumn("test_conversations", "thread_id", "conversation_id")
                .DropIndex("test_conversations", "idx_test_threads_thread")
                .CreateIndex(new SchemaIndex("idx_test_conversations_conversation", "test_conversations", false, "conversation_id"));
            using DatabaseDriver driver = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>(), create, rename));
            await driver.InitializeAsync(ct);
            HashSet<string> expected = new SchemaExpectation(isolated.Type, before).Apply(rename.Operations).Items;
            await AssertSchemaAsync(isolated, expected, "after the renames", ct);
            AssertEqual("b", (await isolated.QueryStringsAsync("SELECT conversation_id FROM test_conversations WHERE id = 'a'", ct))[0], "row kept");

            // The foreign key followed the table: the child still holds its parent.
            string parents = isolated.Type == DatabaseTypeEnum.Sqlite
                ? "SELECT \"table\" FROM pragma_foreign_key_list('test_child')"
                : "SELECT confrelid::regclass::text FROM pg_constraint WHERE conrelid = 'test_child'::regclass AND contype = 'f'";
            AssertEqual("test_conversations", string.Join(",", await isolated.QueryStringsAsync(parents, ct)), "foreign key follows");

            // Again, with the ledger row gone and as a replay of the whole list.
            await isolated.QueryStringsAsync("DELETE FROM schema_migrations WHERE version = 902", ct);
            await driver.InitializeAsync(ct);
            await driver.ReplayMigrationsAsync(ct);
            await AssertSchemaAsync(isolated, expected, "after running again", ct);
        }

        private static async Task NewerAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await SeededAsync("newer", ct);
            await isolated.QueryStringsAsync("INSERT INTO schema_migrations (version, description, applied_utc) VALUES (2000, 'a later build', '2026-01-01 00:00:00')", ct);
            using DatabaseDriver driver = Driver(isolated, new SchemaPlan(new[] { SchemaRemoval.OfTable("persona_escalation_rungs", _Item, "Unused.", _Nothing) }));
            AssertEqual(0, (await driver.GetPendingRemovalsAsync(ct)).Count, "nothing is pending for this build");
            await driver.InitializeAsync(ct);
            AssertEqual(0L, await isolated.CountAsync("persona_escalation_rungs", ct), "the table is still there");
        }

        private static List<SchemaRemoval> PersonaRemovals(ISchemaVerification verification)
        {
            return new List<SchemaRemoval>
            {
                SchemaRemoval.OfTable("persona_captain_priorities", _Item, "Moved.", "Counted.", verification),
                SchemaRemoval.OfTable("persona_escalation_rungs", _Item, "Moved.", "Counted.", verification),
                SchemaRemoval.OfTable("personas", _Item, "Moved.", "Counted.", verification),
                SchemaRemoval.OfColumn("captains", "allowed_personas", _Item, "Moved.", _Nothing),
                SchemaRemoval.OfColumn("captains", "preferred_persona", _Item, "Unused.", _Nothing),
                SchemaRemoval.OfColumn("credentials", "bearer_token", _Item, "Hashed.", _Nothing)
            };
        }

        private static TestCountVerification Verification()
        {
            return new TestCountVerification("personas", "SELECT COUNT(*) FROM personas", "SELECT COUNT(*) FROM moved_personas");
        }

        private static SchemaTable MovedTable()
        {
            return new SchemaTable("moved_personas", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false)
            });
        }

        private static SchemaMigrationDefinition MoveDefinition(string filter = "WHERE 1 = 1")
        {
            return new SchemaMigrationDefinition(901, "Test move")
                .CreateTable(MovedTable())
                .DataStep(new TestDataStep("move personas", 1, (context, token) =>
                    context.ExecuteAsync("INSERT INTO moved_personas (id, name) SELECT id, name FROM personas p " + filter + " AND NOT EXISTS (SELECT 1 FROM moved_personas m WHERE m.id = p.id)", token)))
                .CreateIndex(new SchemaIndex("idx_moved_personas_name", "moved_personas", false, "name"));
        }

        private static async Task<IsolatedTestDatabase> SeededAsync(string label, CancellationToken ct)
        {
            IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("removal" + label, token: ct);
            using DatabaseDriver driver = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>()));
            await driver.InitializeAsync(ct);
            foreach (string name in new[] { "persona-a", "persona-b" })
                await isolated.QueryStringsAsync("INSERT INTO personas (id, scope, name, prompt_template_name, created_utc, last_update_utc) VALUES ('prs_" + name + "', 'TenantWide', '" + name + "', 'persona.worker', '2026-11-01 00:00:00', '2026-11-01 00:00:00')", ct);
            await driver.Captains.CreateAsync(new Captain("removal-captain"), ct);
            string yes = isolated.Type == DatabaseTypeEnum.Postgresql ? "TRUE" : "1";
            await isolated.QueryStringsAsync("INSERT INTO credentials (id, tenant_id, user_id, name, bearer_token, token_hash, active, created_utc, last_update_utc) VALUES ('crd_second', '"
                + Constants.DefaultTenantId + "', '" + Constants.DefaultUserId + "', 'second', 'canary', 'hash', " + yes + ", '2026-11-01 00:00:00', '2026-11-01 00:00:00')", ct);
            return isolated;
        }

        private static DatabaseDriver Driver(IsolatedTestDatabase isolated, SchemaPlan plan)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            DatabaseDriver driver = DatabaseDriverFactory.Create(isolated.Settings, logging);
            driver.SchemaPlan = plan;
            return driver;
        }

        private static async Task<HashSet<string>> SnapshotAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct);
            return await SchemaSourceSuite.SnapshotAsync(connection, isolated.Type, ct);
        }

        private static async Task AssertSchemaAsync(IsolatedTestDatabase isolated, HashSet<string> expected, string label, CancellationToken ct)
        {
            HashSet<string> actual = await SnapshotAsync(isolated, ct);
            List<string> missing = expected.Where(item => !actual.Contains(item)).OrderBy(item => item, StringComparer.Ordinal).ToList();
            List<string> extra = actual.Where(item => !expected.Contains(item) && !item.StartsWith("index", StringComparison.Ordinal)).OrderBy(item => item, StringComparer.Ordinal).ToList();
            AssertTrue(missing.Count == 0 && extra.Count == 0, isolated.Type + " " + label + ": missing [" + string.Join("; ", missing) + "] not expected [" + string.Join("; ", extra) + "]");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
