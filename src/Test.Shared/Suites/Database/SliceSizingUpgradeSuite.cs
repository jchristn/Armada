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
    /// Migration 153 (R17-5.1, R17-5.2): pipelines and voyages stored at schema 152 upgrade with no slice cap and no size
    /// probes, and the cap and the probe round-trip on every provider.
    /// </summary>
    public sealed class SliceSizingUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.SliceSizing";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_leaves_cap_unset", "Upgrading from schema 152 reads every pipeline and voyage slice cap as unset", UpgradeLeavesUnsetAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "cap_round_trip", "MaxArchitectSlices round-trips on pipelines and voyages, including 0 and a clear", CapRoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "probe_round_trip", "A size probe round-trips, is replaced on a second write, and goes with its mission", ProbeRoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "cap_out_of_range_rejected", "A slice cap below 0 or above 50 is rejected; the settings' class caps stay within 1 to 50", OutOfRangeAsync, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Architect slice cap and size probe (migration 153)", cases);
        }

        private static async Task UpgradeLeavesUnsetAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("slicesize153", token: ct);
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
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < 153))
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

            AssertEqual(152, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= 153, provider + " reaches migration 153");

            Voyage? legacy = await db.Voyages.ReadAsync("vyg_legacy", ct);
            AssertNotNull(legacy, provider + " legacy voyage reads");
            AssertNull(legacy!.MaxArchitectSlices, provider + " legacy voyage has no cap");
            foreach (Pipeline pipeline in await db.Pipelines.EnumerateAsync(ct))
                AssertNull(pipeline.MaxArchitectSlices, provider + " seeded pipeline " + pipeline.Name + " has no cap");
            AssertNull(await db.Missions.ReadSizeProbeAsync("msn_none", ct), provider + " no probes");
        }

        private static async Task CapRoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;

            Pipeline pipeline = new Pipeline("slice-cap-round-trip") { MaxArchitectSlices = 2 };
            pipeline.Stages = new List<PipelineStage> { new PipelineStage(1, "Architect"), new PipelineStage(2, "Worker") };
            Pipeline created = await db.Pipelines.CreateAsync(pipeline, ct);
            AssertEqual(2, (await db.Pipelines.ReadAsync(created.Id, ct))!.MaxArchitectSlices, "pipeline cap");
            created.MaxArchitectSlices = 0;
            await db.Pipelines.UpdateAsync(created, ct);
            AssertEqual(0, (await db.Pipelines.ReadAsync(created.Id, ct))!.MaxArchitectSlices, "0 is stored, not read as unset");
            created.MaxArchitectSlices = null;
            await db.Pipelines.UpdateAsync(created, ct);
            AssertNull((await db.Pipelines.ReadAsync(created.Id, ct))!.MaxArchitectSlices, "cap cleared");

            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("capped") { MaxArchitectSlices = 3 }, ct);
            AssertEqual(3, (await db.Voyages.ReadAsync(voyage.Id, ct))!.MaxArchitectSlices, "voyage cap");
            Voyage read = (await db.Voyages.ReadAsync(voyage.Id, ct))!;
            read.MaxArchitectSlices = null;
            await db.Voyages.UpdateAsync(read, ct);
            AssertNull((await db.Voyages.ReadAsync(voyage.Id, ct))!.MaxArchitectSlices, "voyage cap cleared");
        }

        private static async Task ProbeRoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            Mission architect = await db.Missions.CreateAsync(new Mission("[Architect] plan") { EmployeeName = "Architect" }, ct);

            SizeProbeResult probe = new SizeProbeResult
            {
                MissionId = architect.Id,
                SizeClass = SizeClassEnum.Medium,
                RecommendedCap = 2,
                SliceCap = 2,
                CapSource = SliceCapSourceEnum.Probe,
                NamedFiles = 2,
                NewFiles = 1,
                CoveredLines = 130,
                RepositoryFiles = 14,
                RecentDiffLines = 120,
                RecentDiffSamples = 4,
                Evidence = new List<string> { "tally/orders.py (103 lines)", "tally/money.py (27 lines)", "tally/discounts.py (new)" },
                ProbeMs = 42,
                CreatedUtc = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc)
            };
            await db.Missions.WriteSizeProbeAsync(probe, ct);
            SizeProbeResult? read = await db.Missions.ReadSizeProbeAsync(architect.Id, ct);
            AssertNotNull(read, "probe reads");
            AssertEqual(SizeClassEnum.Medium, read!.SizeClass, "size class");
            AssertEqual(2, read.RecommendedCap, "recommended cap");
            AssertEqual(2, read.SliceCap, "slice cap");
            AssertEqual(SliceCapSourceEnum.Probe, read.CapSource, "cap source");
            AssertEqual(2, read.NamedFiles, "named files");
            AssertEqual(1, read.NewFiles, "new files");
            AssertEqual(130, read.CoveredLines, "covered lines");
            AssertEqual(14, read.RepositoryFiles, "repository files");
            AssertEqual(120, read.RecentDiffLines, "recent diff lines");
            AssertEqual(4, read.RecentDiffSamples, "recent diff samples");
            AssertEqual(3, read.Evidence.Count, "evidence");
            AssertEqual("tally/discounts.py (new)", read.Evidence[2], "evidence order");
            AssertEqual(42L, read.ProbeMs, "probe ms");
            AssertEqual(0, read.CapBounces, "no bounces");
            AssertEqual(probe.CreatedUtc, read.CreatedUtc, "created");

            read.CapBounces = 1;
            read.SliceCap = null;
            read.CapSource = SliceCapSourceEnum.Unlimited;
            read.RecentDiffLines = null;
            await db.Missions.WriteSizeProbeAsync(read, ct);
            SizeProbeResult? replaced = await db.Missions.ReadSizeProbeAsync(architect.Id, ct);
            AssertEqual(1, replaced!.CapBounces, "bounce recorded");
            AssertNull(replaced.SliceCap, "unlimited cap is null");
            AssertEqual(SliceCapSourceEnum.Unlimited, replaced.CapSource, "unlimited source");
            AssertNull(replaced.RecentDiffLines, "no history");

            await db.Missions.DeleteAsync(architect.Id, ct);
            AssertNull(await db.Missions.ReadSizeProbeAsync(architect.Id, ct), "probe goes with its mission");
        }

        private static Task OutOfRangeAsync(CancellationToken ct)
        {
            AssertThrows<ArgumentOutOfRangeException>(() => new Pipeline { MaxArchitectSlices = -1 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Pipeline { MaxArchitectSlices = 51 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { ArchitectSliceCapSmall = 0 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { ArchitectSliceCapLarge = 51 });
            Pipeline edges = new Pipeline { MaxArchitectSlices = 50 };
            AssertEqual(50, edges.MaxArchitectSlices, "upper bound accepted");
            Armada.Core.Settings.ArmadaSettings defaults = new Armada.Core.Settings.ArmadaSettings();
            AssertEqual(1, defaults.ArchitectSliceCapSmall, "Small default");
            AssertEqual(2, defaults.ArchitectSliceCapMedium, "Medium default");
            AssertEqual(4, defaults.ArchitectSliceCapLarge, "Large default");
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
