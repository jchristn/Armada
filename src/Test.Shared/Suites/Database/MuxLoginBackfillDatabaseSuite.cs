namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.SqlClient;
    using Microsoft.Data.Sqlite;
    using MySqlConnector;
    using Npgsql;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Migration 145 (ML-2.6) on the configured provider, so the parity run covers SQLite, PostgreSQL, MySQL and SQL
    /// Server: Mux captains with a configDirectory option get one runtime login per distinct tenant, launch host and
    /// directory and are bound to it; captains without the option, already bound captains and other runtimes are left
    /// alone; a second run creates nothing.
    /// </summary>
    public sealed class MuxLoginBackfillDatabaseSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string _SuiteId = "Database.MuxLoginBackfill";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(_SuiteId, "backfill_binds_mux_captains", "One Mux login per distinct directory and host, bound to its captains; others untouched; idempotent", async ct =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver db = testDb.Driver;
                Harbor harbor = await db.Harbors.CreateAsync(new Harbor { Name = "Mux laptop" }, ct).ConfigureAwait(false);
                RuntimeLogin existing = await db.RuntimeLogins.CreateAsync(new RuntimeLogin { Name = "kept", Runtime = AgentRuntimeEnum.Mux, Mode = RuntimeLoginModeEnum.ConfigDirectory, ConfigDirectory = "/srv/mux-kept" }, ct).ConfigureAwait(false);

                Captain first = await Mux(db, "mux-first", "/srv/mux-a", null, null, ct).ConfigureAwait(false);
                Captain second = await Mux(db, "mux-second", "/srv/mux-a", null, null, ct).ConfigureAwait(false);
                Captain other = await Mux(db, "mux-other", "/srv/mux-b", null, null, ct).ConfigureAwait(false);
                Captain remote = await Mux(db, "mux-remote", "/srv/mux-a", harbor.Id, null, ct).ConfigureAwait(false);
                Captain plain = await db.Captains.CreateAsync(new Captain("mux-plain", AgentRuntimeEnum.Mux), ct).ConfigureAwait(false);
                Captain bound = await Mux(db, "mux-bound", "/srv/mux-c", null, existing.Id, ct).ConfigureAwait(false);
                Captain reuse = await Mux(db, "mux-reuse", "/srv/mux-kept", null, null, ct).ConfigureAwait(false);
                Captain codex = await db.Captains.CreateAsync(new Captain("codex-option", AgentRuntimeEnum.Codex) { RuntimeOptionsJson = "{\"schemaVersion\":1,\"configDirectory\":\"/srv/mux-a\"}" }, ct).ConfigureAwait(false);

                await RunAsync(testDb, ct).ConfigureAwait(false);

                string? firstLogin = (await db.Captains.ReadAsync(first.Id, ct).ConfigureAwait(false))!.LoginId;
                string? secondLogin = (await db.Captains.ReadAsync(second.Id, ct).ConfigureAwait(false))!.LoginId;
                string? otherLogin = (await db.Captains.ReadAsync(other.Id, ct).ConfigureAwait(false))!.LoginId;
                string? remoteLogin = (await db.Captains.ReadAsync(remote.Id, ct).ConfigureAwait(false))!.LoginId;
                AssertNotNull(firstLogin, "a Mux captain with the option is bound");
                AssertEqual(firstLogin, secondLogin, "captains sharing a directory share one login");
                AssertNotNull(otherLogin, "another directory is bound");
                AssertNotEqual(firstLogin, otherLogin, "another directory gets its own login");
                AssertNotNull(remoteLogin, "a captain on a Harbor is bound");
                AssertNotEqual(firstLogin, remoteLogin, "the same directory on another host is another login");
                AssertNull((await db.Captains.ReadAsync(plain.Id, ct).ConfigureAwait(false))!.LoginId, "no option, no login");
                AssertEqual(existing.Id, (await db.Captains.ReadAsync(bound.Id, ct).ConfigureAwait(false))!.LoginId, "an already bound captain is never rebound");
                AssertEqual(existing.Id, (await db.Captains.ReadAsync(reuse.Id, ct).ConfigureAwait(false))!.LoginId, "a directory that already has a Mux login reuses it");
                AssertNull((await db.Captains.ReadAsync(codex.Id, ct).ConfigureAwait(false))!.LoginId, "other runtimes are left alone");

                RuntimeLogin? login = await db.RuntimeLogins.ReadAsync(firstLogin!, ct).ConfigureAwait(false);
                AssertNotNull(login, "the login row is readable through the model");
                AssertEqual(AgentRuntimeEnum.Mux, login!.Runtime);
                AssertEqual(RuntimeLoginModeEnum.ConfigDirectory, login.Mode);
                AssertEqual("/srv/mux-a", login.ConfigDirectory);
                AssertEqual(RuntimeLoginStatusEnum.Unverified, login.Status);
                AssertNull(login.HarborId, "an Admiral-host captain gets an Admiral-host login");
                AssertStartsWith("rlg_", login.Id);
                AssertStartsWith("Mux ", login.Name);
                AssertTrue(login.Name.Length <= 64, "the name fits the model");
                AssertTrue(login.Active, "active");
                AssertEqual(harbor.Id, (await db.RuntimeLogins.ReadAsync(remoteLogin!, ct).ConfigureAwait(false))!.HarborId, "a Harbor captain's login lives on that Harbor");

                int before = (await db.RuntimeLogins.EnumerateAsync(null, ct).ConfigureAwait(false)).Count;
                await RunAsync(testDb, ct).ConfigureAwait(false);
                AssertEqual(before, (await db.RuntimeLogins.EnumerateAsync(null, ct).ConfigureAwait(false)).Count, "a second run creates nothing");
                AssertEqual(4, before, "the kept login plus three backfilled logins");
            }, tags: new List<string> { TestTags.Positive }));

            return new TestSuiteDescriptor(_SuiteId, "Mux login backfill (migration 145)", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<Captain> Mux(DatabaseDriver db, string name, string directory, string? harborId, string? loginId, CancellationToken ct)
        {
            Captain captain = new Captain(name, AgentRuntimeEnum.Mux)
            {
                RuntimeOptionsJson = "{\"schemaVersion\":1,\"configDirectory\":\"" + directory + "\",\"endpoint\":\"local\"}",
                UsageCaptureHarborId = harborId,
                LoginId = loginId
            };
            return await db.Captains.CreateAsync(captain, ct).ConfigureAwait(false);
        }

        private static async Task RunAsync(TestDatabase testDb, CancellationToken ct)
        {
            SchemaMigration migration = MuxLoginBackfillSchema.Migration(TestDatabaseConfig.Type);
            using DbConnection connection = CreateConnection(testDb);
            await connection.OpenAsync(ct).ConfigureAwait(false);
            foreach (string statement in migration.Statements)
            {
                using DbCommand command = connection.CreateCommand();
                command.CommandText = statement;
                await command.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
            }
        }

        private static DbConnection CreateConnection(TestDatabase testDb)
        {
            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Sqlite:
                    return new SqliteConnection(testDb.ConnectionString);
                case DatabaseTypeEnum.Postgresql:
                    return new NpgsqlConnection(testDb.ConnectionString);
                case DatabaseTypeEnum.Mysql:
                    return new MySqlConnection(testDb.ConnectionString);
                case DatabaseTypeEnum.SqlServer:
                    return new SqlConnection(testDb.ConnectionString);
                default:
                    throw new NotSupportedException("The configured database provider is not supported by this suite.");
            }
        }

        #endregion
    }
}
