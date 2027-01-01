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
    using Npgsql;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migration 326: a dock stored before its release could be pending reads without one, and a pending release written after
    /// the upgrade is read back, on every provider.
    /// </summary>
    public sealed class DockReclaimUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.DockReclaim";
        private const int _Version = DockReclaimSchema.Version;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Pending release of docks (migration 326)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "rows_before_have_no_pending_release", "Docks of the schema before the migration are unchanged and have no pending release; one round-trips on them", UpgradeAsync, tags: new List<string> { TestTags.Positive, TestTags.Database })
            });
        }

        private static async Task UpgradeAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("dockreclaim326", token: ct);
            LoggingModule log = LocalLogging.Create();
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
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < _Version))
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
                string active = isolated.Type == DatabaseTypeEnum.Sqlite ? "1" : "TRUE";
                await ExecuteAsync(connection, "INSERT INTO vessels(id,name,repo_url,created_utc,last_update_utc) VALUES('vsl_before','before','https://example.invalid/r.git'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO docks(id,vessel_id,worktree_path,branch_name,active,state,created_utc,last_update_utc) VALUES('dck_before','vsl_before','/docks/a','armada/a'," + active + ",'Available'," + at + "," + at + ");", ct);
            }

            AssertEqual(_Version - 1, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= _Version, provider + " reaches the migration");

            Dock dock = (await db.Docks.ReadAsync("dck_before", ct))!;
            AssertTrue(dock.Active, provider);
            AssertEqual("Available//armada/a//0/", Shape(dock), provider + " unchanged, and nothing pending");

            dock.State = DockStateEnum.Reclaiming;
            dock.ReclaimRequestedUtc = DateTime.UtcNow;
            dock.ReclaimReason = "handoff";
            dock.ReclaimAttempts = 1;
            dock.ReclaimLastError = "offline";
            await db.Docks.UpdateAsync(dock, ct);
            dock = (await db.Docks.ReadAsync(dock.Id, ct))!;
            AssertNotNull(dock.ReclaimRequestedUtc, provider);
            AssertEqual("Reclaiming//armada/a/handoff/1/offline", Shape(dock), provider + " a pending release is stored");
        }

        private static string Shape(Dock d)
        {
            return d.State + "/" + d.CaptainId + "/" + d.BranchName + "/" + d.ReclaimReason + "/" + d.ReclaimAttempts + "/" + d.ReclaimLastError;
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
