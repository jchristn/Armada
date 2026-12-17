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
    /// Migration 154 (R17-5.14): pipelines and voyages stored at schema 153 upgrade with no parallel slice limit (the
    /// server's MaxParallelSlices applies), the limit round-trips on every provider, and the admission snapshot carries
    /// what the slice gate reads (R17-5.11).
    /// </summary>
    public sealed class ParallelSlicesUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.ParallelSlices";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_leaves_limit_unset", "Upgrading from schema 153 reads every pipeline and voyage parallel slice limit as unset", UpgradeLeavesUnsetAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "limit_round_trip", "MaxParallelSlices round-trips on pipelines and voyages, including 0 and a clear", LimitRoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "admission_snapshot_carries_slices", "The admission snapshot carries plan source, index, parent, owned and read paths and whether the mission started", SnapshotAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "limit_out_of_range_rejected", "A parallel slice limit below 0 or above 20 is rejected; the server default is 2", OutOfRangeAsync, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Parallel slice limit (migration 154)", cases);
        }

        private static async Task UpgradeLeavesUnsetAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("parallel154", token: ct);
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
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < 154))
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
                await ExecuteAsync(connection, "INSERT INTO voyages(id,title,status,created_utc,last_update_utc) VALUES('vyg_legacy','legacy','InProgress'," + at + "," + at + ");", ct);
            }

            AssertEqual(153, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= 154, provider + " reaches migration 154");

            Voyage? legacy = await db.Voyages.ReadAsync("vyg_legacy", ct);
            AssertNotNull(legacy, provider + " legacy voyage reads");
            AssertNull(legacy!.MaxParallelSlices, provider + " legacy voyage has no parallel slice limit");
            foreach (Pipeline pipeline in await db.Pipelines.EnumerateAsync(ct))
                AssertNull(pipeline.MaxParallelSlices, provider + " seeded pipeline " + pipeline.Name + " uses the server setting");
        }

        private static async Task LimitRoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;

            Pipeline pipeline = new Pipeline("parallel-slices-round-trip") { MaxParallelSlices = 3, MaxArchitectSlices = 4 };
            pipeline.Stages = new List<PipelineStage> { new PipelineStage(1, "Architect"), new PipelineStage(2, "Worker") };
            Pipeline created = await db.Pipelines.CreateAsync(pipeline, ct);
            Pipeline read = (await db.Pipelines.ReadAsync(created.Id, ct))!;
            AssertEqual(3, read.MaxParallelSlices, "pipeline limit");
            AssertEqual(4, read.MaxArchitectSlices, "the slice cap is its own column");
            created.MaxParallelSlices = 0;
            await db.Pipelines.UpdateAsync(created, ct);
            AssertEqual(0, (await db.Pipelines.ReadAsync(created.Id, ct))!.MaxParallelSlices, "0 is stored, not read as unset");
            created.MaxParallelSlices = null;
            await db.Pipelines.UpdateAsync(created, ct);
            AssertNull((await db.Pipelines.ReadAsync(created.Id, ct))!.MaxParallelSlices, "limit cleared");

            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("parallel") { MaxParallelSlices = 1 }, ct);
            AssertEqual(1, (await db.Voyages.ReadAsync(voyage.Id, ct))!.MaxParallelSlices, "voyage limit");
            Voyage stored = (await db.Voyages.ReadAsync(voyage.Id, ct))!;
            stored.MaxParallelSlices = null;
            await db.Voyages.UpdateAsync(stored, ct);
            AssertNull((await db.Voyages.ReadAsync(voyage.Id, ct))!.MaxParallelSlices, "voyage limit cleared");
        }

        private static async Task SnapshotAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            Vessel vessel = await db.Vessels.CreateAsync(new Vessel("parallel-snapshot", "https://example.test/repo.git"), ct);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("parallel snapshot") { Status = VoyageStatusEnum.InProgress }, ct);
            Mission architect = await db.Missions.CreateAsync(new Mission("Architect") { VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = "Architect", Status = MissionStatusEnum.WorkProduced }, ct);
            Mission slice = new Mission("Slice") { VesselId = vessel.Id, VoyageId = voyage.Id, EmployeeName = "Worker" };
            slice.ArchitectSourceMissionId = architect.Id;
            slice.ArchitectPlanIndex = 1;
            slice.ParentMissionId = architect.Id;
            slice.OwnedPathsJson = "[\"src/a.cs\"]";
            slice.ReadsPathsJson = "[\"src/b.cs\"]";
            slice.StartedUtc = DateTime.UtcNow;
            slice = await db.Missions.CreateAsync(slice, ct);
            Mission plain = await db.Missions.CreateAsync(new Mission("Plain") { VesselId = vessel.Id }, ct);

            List<MissionAdmissionSnapshot> snapshots = await db.Missions.EnumerateAdmissionSnapshotsAsync(vessel.Id, ct);
            MissionAdmissionSnapshot s = snapshots.Single(m => m.Id == slice.Id);
            AssertEqual(architect.Id, s.ArchitectSourceMissionId, "plan source");
            AssertEqual(1, s.ArchitectPlanIndex, "plan index");
            AssertEqual(architect.Id, s.ParentMissionId, "parent");
            AssertEqual("[\"src/a.cs\"]", s.OwnedPathsJson, "owned paths");
            AssertEqual("[\"src/b.cs\"]", s.ReadsPathsJson, "read paths");
            AssertTrue(s.Started, "started");
            MissionAdmissionSnapshot p = snapshots.Single(m => m.Id == plain.Id);
            AssertNull(p.ArchitectPlanIndex, "a plain mission has no plan index");
            AssertFalse(p.Started, "a plain mission has not started");
        }

        private static Task OutOfRangeAsync(CancellationToken ct)
        {
            AssertThrows<ArgumentOutOfRangeException>(() => new Pipeline { MaxParallelSlices = -1 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Pipeline { MaxParallelSlices = 21 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { MaxParallelSlices = -1 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { MaxParallelSlices = 21 });
            AssertEqual(20, new Pipeline { MaxParallelSlices = 20 }.MaxParallelSlices, "upper bound accepted");
            AssertEqual(2, new Armada.Core.Settings.ArmadaSettings().MaxParallelSlices, "server default (D11)");
            return Task.CompletedTask;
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
