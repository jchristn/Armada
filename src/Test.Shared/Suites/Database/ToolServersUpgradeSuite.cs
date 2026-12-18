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
    /// Migrations 248 to 250 (AG-6.10, AG-6.13): a database at schema 247 upgrades with its employees unchanged, and tool
    /// servers, tool grants and an employee's schemas and checks round-trip on every provider.
    /// </summary>
    public sealed class ToolServersUpgradeSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Database.ToolServers";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "upgrade_from_247", "Upgrading from schema 247 adds the tables and leaves an employee's row as it was, with no schema and no checks", UpgradeAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "round_trip", "Every field of a tool server, a grant and an employee's contract round-trips", RoundTripAsync, tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "tenant_scoped", "Lists, names and grants stay inside their tenant", TenantAsync, tags: new List<string> { TestTags.Negative })
            };
            return new TestSuiteDescriptor(SuiteId, "Tool servers and employee contracts (migrations 248 to 250)", cases);
        }

        private static async Task UpgradeAsync(CancellationToken ct)
        {
            using IsolatedTestDatabase isolated = await IsolatedTestDatabase.CreateAsync("tools248", token: ct);
            LoggingModule log = new LoggingModule();
            log.Settings.EnableConsole = false;
            using DatabaseDriver db = DatabaseDriverFactory.Create(isolated.Settings, log);
            string provider = isolated.Type.ToString();
            string name;
            using (DbConnection connection = Connection(isolated))
            {
                await connection.OpenAsync(ct);
                using IDisposable? lease = isolated.Type == DatabaseTypeEnum.Sqlite ? await SqliteWriteGate.ForConnectionString(isolated.ConnectionString).EnterAsync(ct) : null;
                string ddl = isolated.Type == DatabaseTypeEnum.Sqlite
                    ? "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TEXT NOT NULL);"
                    : "CREATE TABLE IF NOT EXISTS schema_migrations(version INTEGER NOT NULL PRIMARY KEY,description TEXT NOT NULL,applied_utc TIMESTAMP NOT NULL);";
                await ExecuteAsync(connection, ddl, ct);
                foreach (SchemaMigration migration in db.GetMigrationsForVerification().Where(m => m.Version < 248))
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
                name = "Kept through the upgrade";
                await ExecuteAsync(connection, "INSERT INTO employees(id,tenant_id,scope,name,status,runtime_kind,exposure,prompt_template_name,priority_availability,priority_exhaustion,created_utc,last_update_utc) VALUES('emp_legacy','default','"
                    + ScopeEnum.TenantWide + "','" + name + "','" + EmployeeStatusEnum.Active + "','" + default(EmployeeRuntimeKindEnum) + "','" + default(EmployeeExposureEnum) + "','employee.worker','"
                    + default(EmployeePriorityAvailabilityEnum) + "','" + default(EmployeePriorityExhaustionEnum) + "'," + at + "," + at + ");", ct);
            }

            await db.InitializeAsync(ct);
            AssertTrue(await db.GetSchemaVersionAsync(ct) >= 250, provider + " reaches migration 250");
            Employee legacy = (await db.Employees.ReadAsync("emp_legacy", ct))!;
            AssertEqual(name, legacy.Name, provider);
            AssertNull(legacy.InputSchema, provider + " no input schema");
            AssertNull(legacy.ResultSchema, provider + " no result schema");
            AssertEqual(0, legacy.OutputChecks.Count, provider + " no checks");
            AssertEqual(0L, (await db.ToolServers.EnumerateAsync(new EnumerationQuery(), null, ct)).TotalRecords, provider + " no tool servers");
            AssertFalse(EmployeeDefinition.From(legacy).ToJson().Contains("ResultSchema", StringComparison.Ordinal), "a revision written before the upgrade keeps its hash");
        }

        private static async Task RoundTripAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            DateTime at = new DateTime(2026, 12, 2, 9, 0, 0, DateTimeKind.Utc);
            ToolServer server = new ToolServer
            {
                TenantId = Constants.DefaultTenantId, Name = "docs", Description = "Finds documents", Transport = ToolServerTransportEnum.Stdio, Command = "docs-server",
                Arguments = new List<string> { "--root", "/a b" }, Environment = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "KEY", Secret = "sec_a" } },
                AllowedTools = new List<string> { "find" }, Hosts = new List<string> { ToolServer.AdmiralHost, "hbr_a" }, EffectClass = ToolServerEffectClassEnum.Outward,
                Health = ToolServerHealthEnum.Healthy, HealthMessage = "2 tool(s)", ProbedTools = new List<string> { "erase", "find" }, LastProbeUtc = at, CreatedByUserId = "usr_a", CreatedUtc = at, LastUpdateUtc = at
            };
            await db.ToolServers.CreateAsync(server, ct);
            ToolServer read = (await db.ToolServers.ReadAsync(server.TenantId, server.Id, ct))!;
            AssertEqual(System.Text.Json.JsonSerializer.Serialize(server), System.Text.Json.JsonSerializer.Serialize(read), "every field");
            read.Transport = ToolServerTransportEnum.Http;
            read.Command = null;
            read.Arguments = new List<string>();
            read.Environment = new List<ToolServerSecretReference>();
            read.Url = "https://tools.example.com/mcp";
            read.Headers = new List<ToolServerSecretReference> { new ToolServerSecretReference { Name = "X-Key", Secret = "sec_b" } };
            await db.ToolServers.UpdateAsync(read, ct);
            AssertEqual(System.Text.Json.JsonSerializer.Serialize(read), System.Text.Json.JsonSerializer.Serialize(await db.ToolServers.ReadByNameAsync(server.TenantId, "docs", ct)), "after an update");
            AssertEqual(1L, (await db.ToolServers.EnumerateAsync(new EnumerationQuery { Status = "Healthy" }, server.TenantId, ct)).TotalRecords, "by health");
            AssertEqual(0L, (await db.ToolServers.EnumerateAsync(new EnumerationQuery { Status = "Unhealthy" }, server.TenantId, ct)).TotalRecords, "by another health");

            Employee employee = new Employee("Contracted", "employee.worker")
            {
                TenantId = Constants.DefaultTenantId, InputSchema = "{\"type\":\"object\"}", ResultSchema = "{\"type\":\"object\",\"required\":[\"summary\"]}",
                OutputChecks = new List<StageOutputCheck> { new StageOutputCheck { Kind = StageOutputCheckKindEnum.SchemaValid }, new StageOutputCheck { Kind = StageOutputCheckKindEnum.LengthWithin, Limit = 500 } }
            };
            await db.Employees.CreateAsync(employee, ct);
            Employee stored = (await db.Employees.ReadAsync(employee.Id, ct))!;
            AssertEqual(employee.InputSchema, stored.InputSchema);
            AssertEqual(employee.ResultSchema, stored.ResultSchema);
            AssertEqual(500, stored.OutputChecks.Single(c => c.Kind == StageOutputCheckKindEnum.LengthWithin).Limit);
            stored.ResultSchema = null;
            stored.OutputChecks = new List<StageOutputCheck>();
            await db.Employees.UpdateAsync(stored, ct);
            AssertNull((await db.Employees.ReadAsync(employee.Id, ct))!.ResultSchema, "cleared");

            await db.EmployeeToolGrants.GrantAsync(new EmployeeToolGrant { TenantId = server.TenantId, EmployeeId = employee.Id, ToolServerId = server.Id, GrantedByUserId = "usr_a", CreatedUtc = at }, ct);
            EmployeeToolGrant grant = (await db.EmployeeToolGrants.ListByEmployeeAsync(server.TenantId, employee.Id, ct)).Single();
            AssertEqual("docs", grant.ToolServerName, "the grant shows the server's name");
            AssertEqual(ToolServerEffectClassEnum.Outward, grant.EffectClass);
            AssertEqual("usr_a", grant.GrantedByUserId);
            AssertEqual(at, grant.CreatedUtc);
        }

        private static async Task TenantAsync(CancellationToken ct)
        {
            using TestDatabase fixture = await TestDatabaseHelper.CreateDatabaseAsync();
            DatabaseDriver db = fixture.Driver;
            foreach (string tenant in new[] { "ten_toola", "ten_toolb" })
                await db.ToolServers.CreateAsync(new ToolServer { TenantId = tenant, Name = "same", Command = tenant, Hosts = new List<string> { ToolServer.AdmiralHost } }, ct);
            ToolServer mine = (await db.ToolServers.ReadByNameAsync("ten_toola", "same", ct))!;
            AssertEqual("ten_toola", mine.Command);
            AssertNull(await db.ToolServers.ReadAsync("ten_toolb", mine.Id, ct), "another tenant's id");
            AssertFalse(await db.ToolServers.DeleteAsync("ten_toolb", mine.Id, ct), "another tenant removes nothing");
            AssertEqual(1L, (await db.ToolServers.EnumerateAsync(new EnumerationQuery(), "ten_toola", ct)).TotalRecords);
            await db.EmployeeToolGrants.GrantAsync(new EmployeeToolGrant { TenantId = "ten_toola", EmployeeId = "emp_a", ToolServerId = mine.Id }, ct);
            AssertEqual(0, (await db.EmployeeToolGrants.ListByEmployeeAsync("ten_toolb", "emp_a", ct)).Count);
            AssertFalse(await db.EmployeeToolGrants.RevokeAsync("ten_toolb", "emp_a", mine.Id, ct));
            AssertTrue(await db.ToolServers.DeleteAsync("ten_toola", mine.Id, ct));
            AssertEqual(0, (await db.EmployeeToolGrants.ListByEmployeeAsync("ten_toola", "emp_a", ct)).Count, "its grants go with it");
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
