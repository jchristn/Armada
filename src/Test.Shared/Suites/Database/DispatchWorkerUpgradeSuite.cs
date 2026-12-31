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
    /// Migration 325: triggers and standing orders stored before a worker could be named keep their pipeline and read without a
    /// worker, and a worker written after the upgrade is read back and can be cleared, on every provider.
    /// </summary>
    public sealed class DispatchWorkerUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.DispatchWorker";
        private const int _Version = DispatchWorkerSchema.Version;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Who does dispatched work (migration 325)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "rows_before_keep_their_pipeline", "Rows of the schema before the migration keep their pipeline and name no worker; a worker round-trips on them", UpgradeAsync, tags: new List<string> { TestTags.Positive, TestTags.Database })
            });
        }

        private static async Task UpgradeAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("dispatchworker325", token: ct);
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
                await ExecuteAsync(connection, "INSERT INTO triggers(id,tenant_id,name,kind,target_kind,employee_id,pipeline_id,vessel_id,created_utc,last_update_utc) VALUES('trg_before','default','before','Webhook','Pipeline','emp_head','ppl_before','vsl_a'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO standing_orders(id,tenant_id,employee_id,title,objective,schedule,min_interval_minutes,max_interval_minutes,action,vessel_id,pipeline,catch_up,state,origin,created_utc,last_update_utc) VALUES('sto_before','default','emp_head','Before','Look','Interval',15,1440,'Dispatch','vsl_a','Reviewed','Skip','Paused','Person'," + at + "," + at + ");", ct);
                await ExecuteAsync(connection, "INSERT INTO standing_order_revisions(standing_order_id,revision_number,tenant_id,origin,change_text,state,definition_json,created_utc) VALUES('sto_before',1,'default','Person','Created','Paused','{\"Title\":\"Before\",\"Objective\":\"Look\",\"Action\":\"Dispatch\",\"VesselId\":\"vsl_a\",\"Pipeline\":\"Reviewed\"}'," + at + ");", ct);
            }

            AssertEqual(_Version - 1, await db.GetSchemaVersionAsync(ct), provider);
            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= _Version, provider + " reaches the migration");

            Trigger trigger = (await db.Triggers.ReadByIdAsync("trg_before", ct))!;
            AssertEqual("emp_head/ppl_before//", trigger.EmployeeId + "/" + trigger.PipelineId + "/" + trigger.WorkEmployeeId + "/" + trigger.WorkDuty, provider + " trigger");
            StandingOrder order = (await db.StandingOrders.ReadAsync("sto_before", ct))!;
            AssertEqual("Dispatch/vsl_a/Reviewed//", Shape(order.Definition), provider + " standing order");
            StandingOrderRevision revision = (await db.StandingOrders.EnumerateRevisionsAsync(order.Id, new EnumerationQuery { MaxResults = 5 }, ct)).Objects.Single(r => r.Number == 1);
            AssertEqual("Dispatch/vsl_a/Reviewed//", Shape(revision.Definition), provider + " revision");

            trigger.PipelineId = null;
            trigger.WorkEmployeeId = "emp_worker";
            trigger.WorkDuty = DutyEnum.Operate;
            await db.Triggers.UpdateAsync(trigger, ct);
            trigger = (await db.Triggers.ReadByIdAsync(trigger.Id, ct))!;
            AssertEqual("emp_head//emp_worker/Operate", trigger.EmployeeId + "/" + trigger.PipelineId + "/" + trigger.WorkEmployeeId + "/" + trigger.WorkDuty, provider + " a worker is stored");
            trigger.WorkEmployeeId = null;
            trigger.WorkDuty = null;
            await db.Triggers.UpdateAsync(trigger, ct);
            trigger = (await db.Triggers.ReadByIdAsync(trigger.Id, ct))!;
            AssertNull(trigger.WorkEmployeeId, provider + " cleared");
            AssertNull(trigger.WorkDuty, provider + " cleared");
        }

        private static string Shape(StandingOrderDefinition d)
        {
            return d.Action + "/" + d.VesselId + "/" + d.Pipeline + "/" + d.WorkEmployeeId + "/" + d.WorkDuty;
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
