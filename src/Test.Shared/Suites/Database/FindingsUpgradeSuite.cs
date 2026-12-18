namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migrations 253 (AG-7.1, findings) and 255 (AG-7.18, signals become events) on a database stored before them: the
    /// finding tables work, what a signal said is kept, the signals table goes, and it stays while anything in it has no
    /// event.
    /// </summary>
    public sealed class FindingsUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.FindingsUpgrade";
        private const string At = "2026-11-01T08:30:00.0000000Z";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_adds_findings_and_carries_signals", "A database from before findings upgrades: findings store, signals are events, the signals table is gone",
                    UpgradeAsync, tags: new List<string> { TestTags.Positive, TestTags.Database }),
                new TestCaseDescriptor(SuiteId, "signals_table_stays_until_every_row_is_carried", "The signals table is kept while a carried row has no event, and a second carry adds nothing twice",
                    KeptAsync, tags: new List<string> { TestTags.Negative, TestTags.Database })
            };
            return new TestSuiteDescriptor(SuiteId, "Findings and signals upgrade (migrations 253 and 255)", cases);
        }

        private static async Task UpgradeAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("findings253", token: ct).ConfigureAwait(false);
            string provider = isolated.Type.ToString();
            using (DatabaseDriver db = Driver(isolated, SchemaPlan.Shipped))
            {
                await MigrateBelowAsync(db, isolated, FindingsSchema.Version, ct).ConfigureAwait(false);
                await SeedSignalsAsync(isolated, ct).ConfigureAwait(false);

                await db.InitializeAsync(ct).ConfigureAwait(false);
                AssertTrue(await db.GetSchemaVersionAsync(ct).ConfigureAwait(false) >= SignalCarrySchema.Version, provider + " reaches migration 255");
                AssertEqual(0, (await db.GetPendingRemovalsAsync(ct).ConfigureAwait(false)).Count, provider + " nothing pending");

                await AssertCarriedAsync(db, provider, ct).ConfigureAwait(false);

                Finding stored = new Finding { TenantId = "ten_carry", Scenario = "An empty list throws" };
                AssertTrue(await db.Findings.CreateAsync(stored, new FindingEvent { Act = FindingActEnum.Filed, Text = stored.Scenario }, ct).ConfigureAwait(false), provider + " stored");
                Finding? read = await db.Findings.ReadAsync(stored.Id, ct).ConfigureAwait(false);
                AssertEqual("An empty list throws", read?.Scenario, provider + " a finding stores after the upgrade");
            }

            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            SchemaStepContext context = new SchemaStepContext(connection, null, isolated.Type);
            AssertFalse(await context.TableExistsAsync("signals", ct).ConfigureAwait(false), provider + " signals dropped");
            AssertTrue(await context.ColumnExistsAsync("stage_submissions", "finding_ids_json", ct).ConfigureAwait(false), provider + " submissions carry finding ids");
        }

        private static async Task KeptAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("signals255", token: ct).ConfigureAwait(false);
            using DatabaseDriver keep = Driver(isolated, new SchemaPlan(Array.Empty<SchemaRemoval>()));
            await keep.InitializeAsync(ct).ConfigureAwait(false);
            await SeedSignalsAsync(isolated, ct).ConfigureAwait(false);
            AssertEqual(9, (await VerifyAsync(isolated, ct).ConfigureAwait(false)).Count, "every carried signal is missing first; the others were written beside an event");

            await CarryAsync(isolated, ct).ConfigureAwait(false);
            AssertEqual("", String.Join("|", await VerifyAsync(isolated, ct).ConfigureAwait(false)), "all carried");
            await CarryAsync(isolated, ct).ConfigureAwait(false);
            await AssertCarriedAsync(keep, isolated.Type.ToString(), ct).ConfigureAwait(false);

            await isolated.QueryStringsAsync("DELETE FROM events WHERE id = 'evt_sig_mail'", ct).ConfigureAwait(false);
            List<string> missing = await VerifyAsync(isolated, ct).ConfigureAwait(false);
            AssertEqual("signal sig_mail has no event", String.Join("|", missing), "the row that would be lost is named");
        }

        private static async Task AssertCarriedAsync(DatabaseDriver db, string provider, CancellationToken ct)
        {
            List<ArmadaEvent> events = new List<ArmadaEvent>();
            foreach (string type in new[] { "mission.assigned", "mission.launch_failed", "mission.failed", "captain.progress", "captain.recovery_attempted", "escalation.fired", "signal.sent" })
                events.AddRange(await db.Events.EnumerateByTypeAsync(type, 100, ct).ConfigureAwait(false));
            AssertEqual("evt_sig_assign=mission.assigned:Fix the parser|evt_sig_error=signal.sent:It broke|evt_sig_escalated=escalation.fired:Escalation: Captain stalled|evt_sig_failed=mission.failed:Mission msn_1 failed: No worktree"
                + "|evt_sig_launch=mission.launch_failed:Failed to launch agent: not found|evt_sig_mail=signal.sent:Please look|evt_sig_nudge=signal.sent:|evt_sig_progress=captain.progress:Halfway|evt_sig_recover=captain.recovery_attempted:Auto-recovery attempt 1 for mission: Fix the parser",
                String.Join("|", events.OrderBy(e => e.Id, StringComparer.Ordinal).Select(e => e.Id + "=" + e.EventType + ":" + e.Message)), provider + " what was said is kept, once each");
            ArmadaEvent progress = events.Single(e => e.Id == "evt_sig_progress");
            AssertEqual("ten_carry", progress.TenantId, provider + " tenant kept");
            AssertEqual("cpt_carry", progress.CaptainId, provider + " captain kept");
            AssertEqual(DateTime.Parse(At, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal), progress.CreatedUtc, provider + " time kept");
            AssertNull(events.Single(e => e.Id == "evt_sig_nudge").CaptainId, provider + " a signal to the Admiral names no captain");
        }

        private static async Task SeedSignalsAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            string owner = "'ten_carry', NULL";
            string active = isolated.Type == DatabaseTypeEnum.Sqlite ? "1" : "TRUE";
            await isolated.QueryStringsAsync("INSERT INTO tenants (id, name, active, created_utc, last_update_utc) SELECT v.id, v.id, " + active + ", '" + At + "', '" + At + "' "
                + "FROM (SELECT 'ten_carry' AS id UNION ALL SELECT '" + Constants.DefaultTenantId + "') v WHERE NOT EXISTS (SELECT 1 FROM tenants t WHERE t.id = v.id)", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("INSERT INTO captains (id, tenant_id, user_id, name, runtime, state, created_utc, last_update_utc) VALUES ('cpt_carry', " + owner + ", 'carry', 'ClaudeCode', 'Idle', '" + At + "', '" + At + "')", ct).ConfigureAwait(false);
            await isolated.QueryStringsAsync("INSERT INTO signals (id, tenant_id, user_id, from_captain_id, to_captain_id, type, payload, created_utc) VALUES "
                + "('sig_assign', " + owner + ", NULL, 'cpt_carry', 'Assignment', 'Fix the parser', '" + At + "'), "
                + "('sig_progress', " + owner + ", 'cpt_carry', NULL, 'Progress', 'Halfway', '" + At + "'), "
                + "('sig_mail', " + owner + ", NULL, 'cpt_carry', 'Mail', 'Please look', '" + At + "'), "
                + "('sig_nudge', " + owner + ", NULL, NULL, 'Nudge', NULL, '" + At + "'), "
                + "('sig_heartbeat', " + owner + ", 'cpt_carry', NULL, 'Heartbeat', NULL, '" + At + "'), "
                + "('sig_error', " + owner + ", 'cpt_carry', NULL, 'Error', 'It broke', '" + At + "'), "
                + "('sig_launch', " + owner + ", 'cpt_carry', NULL, 'Error', 'Failed to launch agent: not found', '" + At + "'), "
                + "('sig_failed', " + owner + ", 'cpt_carry', NULL, 'Error', 'Mission msn_1 failed: No worktree', '" + At + "'), "
                + "('sig_escalated', NULL, NULL, NULL, NULL, 'Error', 'Escalation: Captain stalled', '" + At + "'), "
                + "('sig_recover', " + owner + ", NULL, 'cpt_carry', 'Assignment', 'Auto-recovery attempt 1 for mission: Fix the parser', '" + At + "'), "
                + "('sig_outcome', " + owner + ", 'cpt_carry', NULL, 'Error', 'Mission failed: Fix the parser (No worktree)', '" + At + "'), "
                + "('sig_done', " + owner + ", 'cpt_carry', NULL, 'Completion', 'Work produced: Fix the parser', '" + At + "'), "
                + "('sig_job', " + owner + ", NULL, NULL, 'Error', '{\"JobId\":\"job_1\",\"Status\":\"Failed\"}', '" + At + "')", ct).ConfigureAwait(false);
        }

        private static async Task MigrateBelowAsync(DatabaseDriver db, IsolatedTestDatabase isolated, int version, CancellationToken ct)
        {
            bool sqlite = isolated.Type == DatabaseTypeEnum.Sqlite;
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            using IDisposable? lease = sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct).ConfigureAwait(false) : null;
            using (DbCommand ddl = connection.CreateCommand())
            {
                ddl.CommandText = "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc " + (sqlite ? "TEXT" : "TIMESTAMP") + " NOT NULL);";
                await ddl.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }

            foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < version))
            {
                using DbTransaction transaction = await connection.BeginTransactionAsync(ct).ConfigureAwait(false);
                await db.ApplyMigrationAsync(connection, transaction, migration, ct).ConfigureAwait(false);
                using DbCommand record = connection.CreateCommand();
                record.Transaction = transaction;
                record.CommandText = "INSERT INTO schema_migrations(version,description,applied_utc) VALUES(" + migration.Version.ToString(CultureInfo.InvariantCulture) + ",'" + migration.Description.Replace("'", "''", StringComparison.Ordinal) + "','2026-11-01 00:00:00');";
                await record.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                await transaction.CommitAsync(ct).ConfigureAwait(false);
            }
        }

        private static async Task CarryAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            using IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct).ConfigureAwait(false) : null;
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            await new SignalCarryStep().RunAsync(new SchemaStepContext(connection, null, isolated.Type), ct).ConfigureAwait(false);
        }

        private static async Task<List<string>> VerifyAsync(IsolatedTestDatabase isolated, CancellationToken ct)
        {
            using DbConnection connection = SchemaSourceSuite.Connection(isolated);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            return await SignalCarryVerification.Instance.VerifyAsync(new SchemaStepContext(connection, null, isolated.Type), ct).ConfigureAwait(false);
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
