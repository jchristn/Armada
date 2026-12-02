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
    /// Migration 152 (R17-4.1): pipeline stages, personas, captains and missions stored at schema 151 upgrade with no
    /// stage time settings, an empty budget clock and no captain exclusions, and the settings round-trip through create
    /// and update on every provider.
    /// </summary>
    public sealed class StageTimeSettingsUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.StageTimeSettings";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_leaves_everything_unset", "Upgrading from schema 151 reads every stage time setting as unset and the budget clock as empty", UpgradeLeavesUnsetAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "settings_round_trip", "Stage time settings round-trip on pipeline stages, personas, captains and missions", RoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "out_of_range_rejected", "Out-of-range first-response timeouts and budgets are rejected on every level", OutOfRangeAsync, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Stage time settings (migration 152)", cases);
        }

        private static async Task UpgradeLeavesUnsetAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("stagetime152", token: ct);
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
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < StageTimeSettingsSchema.Version))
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
                await ExecuteAsync(connection, "INSERT INTO vessels(id,name,repo_url,created_utc,last_update_utc) VALUES('vsl_time','time','https://example.invalid/repo'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO missions(id,title,vessel_id,status,persona,created_utc,last_update_utc) "
                    + "VALUES('msn_legacy','legacy','vsl_time','InProgress','Worker'," + at + "," + at + ");", ct);
            }

            AssertEqual(StageTimeSettingsSchema.Version - 1, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= StageTimeSettingsSchema.Version, provider + " reaches migration 152");

            Mission? legacy = await db.Missions.ReadAsync("msn_legacy", ct);
            AssertNotNull(legacy, provider + " legacy mission reads");
            AssertNull(legacy!.StageFirstResponseTimeoutMs, provider + " no stage first response");
            AssertNull(legacy.StageBudgetMinutes, provider + " no stage budget");
            AssertNull(legacy.StageOverrunAction, provider + " no stage overrun action");
            AssertEqual(0L, legacy.StageElapsedMs, provider + " empty clock");
            AssertNull(legacy.StageSegmentStartedUtc, provider + " no running segment");
            AssertEqual(0, legacy.FirstResponseTimeouts, provider + " no first-response timeouts");

            legacy.StageBudgetMinutes = 20;
            await db.Missions.UpdateAsync(legacy, ct);
            Mission? updated = await db.Missions.ReadAsync("msn_legacy", ct);
            AssertEqual(20, updated!.StageBudgetMinutes, provider + " upgraded row updates");

            foreach (Persona persona in await db.Personas.EnumerateAsync(ct))
            {
                AssertNull(persona.FirstResponseTimeoutMs, provider + " seeded persona " + persona.Name + " has no first response");
                AssertNull(persona.StageBudgetMinutes, provider + " seeded persona " + persona.Name + " has no budget");
                AssertNull(persona.OverrunAction, provider + " seeded persona " + persona.Name + " has no overrun action");
            }
        }

        private static async Task RoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;

            Pipeline pipeline = new Pipeline("time-round-trip");
            pipeline.Stages = new List<PipelineStage>
            {
                new PipelineStage(1, "Worker") { FirstResponseTimeoutMs = 300000, StageBudgetMinutes = 20, OverrunAction = StageOverrunActionEnum.WarnOnly },
                new PipelineStage(2, "Judge")
            };
            Pipeline created = await db.Pipelines.CreateAsync(pipeline, ct);
            Pipeline? readPipeline = await db.Pipelines.ReadAsync(created.Id, ct);
            List<PipelineStage> stages = readPipeline!.Stages.OrderBy(s => s.Order).ToList();
            AssertEqual(300000, stages[0].FirstResponseTimeoutMs, "stage first response");
            AssertEqual(20, stages[0].StageBudgetMinutes, "stage budget");
            AssertEqual(StageOverrunActionEnum.WarnOnly, stages[0].OverrunAction, "stage overrun action");
            AssertNull(stages[1].FirstResponseTimeoutMs, "unset stage first response");
            AssertNull(stages[1].StageBudgetMinutes, "unset stage budget");
            AssertNull(stages[1].OverrunAction, "unset stage overrun action");

            Persona persona = await db.Personas.CreateAsync(new Persona("TimedPersona", "persona.worker") { FirstResponseTimeoutMs = 60000, StageBudgetMinutes = 45, OverrunAction = StageOverrunActionEnum.Fail }, ct);
            Persona? readPersona = await db.Personas.ReadAsync(persona.Id, ct);
            AssertEqual(60000, readPersona!.FirstResponseTimeoutMs, "persona first response");
            AssertEqual(45, readPersona.StageBudgetMinutes, "persona budget");
            AssertEqual(StageOverrunActionEnum.Fail, readPersona.OverrunAction, "persona overrun action");
            readPersona.StageBudgetMinutes = null;
            await db.Personas.UpdateAsync(readPersona, ct);
            AssertNull((await db.Personas.ReadAsync(persona.Id, ct))!.StageBudgetMinutes, "persona budget cleared");

            Captain captain = await db.Captains.CreateAsync(new Captain("timed-captain") { FirstResponseTimeoutMs = 120000, OverrunAction = StageOverrunActionEnum.RerouteThenEscalate }, ct);
            Captain? readCaptain = await db.Captains.ReadAsync(captain.Id, ct);
            AssertEqual(120000, readCaptain!.FirstResponseTimeoutMs, "captain first response");
            AssertNull(readCaptain.StageBudgetMinutes, "captain budget unset");
            AssertEqual(StageOverrunActionEnum.RerouteThenEscalate, readCaptain.OverrunAction, "captain overrun action");
            readCaptain.StageBudgetMinutes = 90;
            await db.Captains.UpdateAsync(readCaptain, ct);
            AssertEqual(90, (await db.Captains.ReadAsync(captain.Id, ct))!.StageBudgetMinutes, "captain budget updated");

            DateTime segment = new DateTime(2026, 12, 1, 10, 30, 15, DateTimeKind.Utc);
            Mission mission = await db.Missions.CreateAsync(new Mission("timed stage")
            {
                StageFirstResponseTimeoutMs = 300000,
                StageBudgetMinutes = 20,
                StageOverrunAction = StageOverrunActionEnum.RerouteThenEscalate,
                StageElapsedMs = 123456,
                StageSegmentStartedUtc = segment,
                FirstResponseTimeouts = 1
            }, ct);
            Mission? readMission = await db.Missions.ReadAsync(mission.Id, ct);
            AssertEqual(300000, readMission!.StageFirstResponseTimeoutMs, "mission stage first response");
            AssertEqual(20, readMission.StageBudgetMinutes, "mission stage budget");
            AssertEqual(StageOverrunActionEnum.RerouteThenEscalate, readMission.StageOverrunAction, "mission stage overrun action");
            AssertEqual(123456L, readMission.StageElapsedMs, "mission elapsed");
            AssertEqual(segment, readMission.StageSegmentStartedUtc, "mission segment start");
            AssertEqual(DateTimeKind.Utc, readMission.StageSegmentStartedUtc!.Value.Kind, "segment start is UTC");
            AssertEqual(1, readMission.FirstResponseTimeouts, "mission first-response timeouts");
            readMission.StageSegmentStartedUtc = null;
            readMission.StageElapsedMs = 200000;
            readMission.FirstResponseTimeouts = 0;
            await db.Missions.UpdateAsync(readMission, ct);
            Mission? updated = await db.Missions.ReadAsync(mission.Id, ct);
            AssertNull(updated!.StageSegmentStartedUtc, "segment closed");
            AssertEqual(200000L, updated.StageElapsedMs, "elapsed updated");
            AssertEqual(0, updated.FirstResponseTimeouts, "timeouts reset");
        }

        private static Task OutOfRangeAsync(CancellationToken ct)
        {
            AssertThrows<ArgumentOutOfRangeException>(() => new PipelineStage { FirstResponseTimeoutMs = 999 });
            AssertThrows<ArgumentOutOfRangeException>(() => new PipelineStage { StageBudgetMinutes = 0 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Persona { FirstResponseTimeoutMs = 1800001 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Persona { StageBudgetMinutes = 1441 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Captain { FirstResponseTimeoutMs = 0 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Captain { StageBudgetMinutes = -1 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Mission { StageBudgetMinutes = 2000 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { FirstResponseTimeoutMs = 500 });
            AssertThrows<ArgumentOutOfRangeException>(() => new Armada.Core.Settings.ArmadaSettings { FirstResponseTimeoutsPerOverrun = 0 });
            PipelineStage edges = new PipelineStage { FirstResponseTimeoutMs = 1000, StageBudgetMinutes = 1440 };
            AssertEqual(1000, edges.FirstResponseTimeoutMs, "lower bound accepted");
            AssertEqual(1440, edges.StageBudgetMinutes, "upper bound accepted");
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
