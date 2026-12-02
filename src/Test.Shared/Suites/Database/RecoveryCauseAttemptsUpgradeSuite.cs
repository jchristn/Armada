namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migration 151 (R17-2.4): a mission stored at schema 150 upgrades with every per-cause recovery counter at 0, keeps
    /// its legacy counters, and the per-cause counters round-trip through create and update on every provider.
    /// </summary>
    public sealed class RecoveryCauseAttemptsUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.RecoveryCauseAttempts";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_starts_every_cause_at_zero", "Upgrading from schema 150 reads every per-cause counter as 0 and keeps the legacy counters", UpgradeStartsAtZeroAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "per_cause_counters_round_trip", "Per-cause recovery counters round-trip through create and update", RoundTripAsync, tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Recovery attempts per cause (migration 151)", cases);
        }

        private static async Task UpgradeStartsAtZeroAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("recoverycause151", token: ct);
            LoggingModule log = new LoggingModule();
            log.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, log);
            string provider = isolated.Type.ToString();
            using (DbConnection connection = Connection(isolated))
            {
                await connection.OpenAsync(ct);
                using IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct) : null;
                string ddl = isolated.Type == DatabaseTypeEnum.Sqlite
                    ? "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TEXT NOT NULL);"
                    : "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TIMESTAMP NOT NULL);";
                await ExecuteAsync(connection, ddl, ct);
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < RecoveryCauseAttemptsSchema.Version))
                {
                    using DbTransaction tx = await connection.BeginTransactionAsync(ct);
                    await db.ApplyMigrationAsync(connection, tx, migration, ct);
                    using DbCommand record = connection.CreateCommand();
                    record.Transaction = tx;
                    record.CommandText = "INSERT INTO schema_migrations(version,description,applied_utc) VALUES(@version,@description,@utc);";
                    AddParameter(record, "@version", migration.Version);
                    AddParameter(record, "@description", migration.Description);
                    AddParameter(record, "@utc", isolated.Type == DatabaseTypeEnum.Sqlite ? DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) : DateTime.UtcNow);
                    await record.ExecuteNonQueryAsync(ct);
                    await tx.CommitAsync(ct);
                }

                string at = "'2026-11-01T00:00:00Z'";
                await ExecuteAsync(connection, "INSERT INTO vessels(id,name,repo_url,created_utc,last_update_utc) VALUES('vsl_cause','cause','https://example.invalid/repo'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO missions(id,title,vessel_id,status,persona,redispatch_attempts,stall_recovery_attempts,created_utc,last_update_utc) "
                    + "VALUES('msn_legacy','legacy','vsl_cause','InProgress','Worker',2,1," + at + "," + at + ");", ct);
            }

            AssertEqual(RecoveryCauseAttemptsSchema.Version - 1, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= RecoveryCauseAttemptsSchema.Version, provider + " reaches migration 151");

            Mission? legacy = await db.Missions.ReadAsync("msn_legacy", ct);
            AssertNotNull(legacy, provider + " legacy mission reads");
            AssertEqual(0, legacy!.ModelTimeoutRecoveries, provider + " model timeouts");
            AssertEqual(0, legacy.ProcessExitRecoveries, provider + " process exits");
            AssertEqual(0, legacy.AdmiralRestartRecoveries, provider + " Admiral restarts");
            AssertEqual(0, legacy.HostLostRecoveries, provider + " host losses");
            AssertEqual(2, legacy.RedispatchAttempts, provider + " legacy redispatch counter kept");
            AssertEqual(1, legacy.StallRecoveryAttempts, provider + " legacy stall counter kept");

            legacy.AdmiralRestartRecoveries = 1;
            await db.Missions.UpdateAsync(legacy, ct);
            Mission? updated = await db.Missions.ReadAsync("msn_legacy", ct);
            AssertEqual(1, updated!.AdmiralRestartRecoveries, provider + " upgraded row updates");
        }

        private static async Task RoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            Mission created = await db.Missions.CreateAsync(new Mission("per cause")
            {
                ModelTimeoutRecoveries = 1,
                ProcessExitRecoveries = 2,
                AdmiralRestartRecoveries = 3,
                HostLostRecoveries = 4
            }, ct);
            Mission? read = await db.Missions.ReadAsync(created.Id, ct);
            AssertNotNull(read, "created mission reads");
            AssertEqual(1, read!.ModelTimeoutRecoveries, "model timeouts created");
            AssertEqual(2, read.ProcessExitRecoveries, "process exits created");
            AssertEqual(3, read.AdmiralRestartRecoveries, "Admiral restarts created");
            AssertEqual(4, read.HostLostRecoveries, "host losses created");

            read.ModelTimeoutRecoveries = 5;
            read.HostLostRecoveries = 0;
            await db.Missions.UpdateAsync(read, ct);
            Mission? updated = await db.Missions.ReadAsync(created.Id, ct);
            AssertEqual(5, updated!.ModelTimeoutRecoveries, "model timeouts updated");
            AssertEqual(2, updated.ProcessExitRecoveries, "process exits unchanged");
            AssertEqual(3, updated.AdmiralRestartRecoveries, "Admiral restarts unchanged");
            AssertEqual(0, updated.HostLostRecoveries, "host losses reset");
        }

        private static DbConnection Connection(IsolatedTestDatabase db)
        {
            return db.Type == DatabaseTypeEnum.Sqlite ? new SqliteProviderConnection(db.ConnectionString) : new NpgsqlConnection(db.ConnectionString);
        }

        private static void AddParameter(DbCommand cmd, string name, object value)
        {
            DbParameter parameter = cmd.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            cmd.Parameters.Add(parameter);
        }

        private static async Task ExecuteAsync(DbConnection connection, string sql, CancellationToken ct)
        {
            using DbCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }
}
