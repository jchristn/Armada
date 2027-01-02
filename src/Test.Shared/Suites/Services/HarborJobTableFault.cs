namespace Test.Shared.Suites.Services
{
    using System;
    using System.Data.Common;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// Makes the test database refuse one kind of access to the Harbor job table, on both providers, until it is lifted. The
    /// statement of the product fails; nothing of the product is replaced. Dispose lifts it, so a shared server database stays
    /// usable for the next case.
    /// </summary>
    public sealed class HarborJobTableFault : IAsyncDisposable
    {
        private const string _Trigger = "armada_test_refuse_harbor_job";

        private readonly string _ConnectionString;
        private readonly string _Access;
        private bool _Lifted = false;

        private HarborJobTableFault(string connectionString, string access)
        {
            _ConnectionString = connectionString;
            _Access = access;
        }

        /// <summary>
        /// Start refusing.
        /// </summary>
        /// <param name="database">Test database.</param>
        /// <param name="access">INSERT, UPDATE, or SELECT (which refuses every access).</param>
        /// <returns>The fault; lift or dispose it to end it.</returns>
        public static async Task<HarborJobTableFault> StartAsync(TestDatabase database, string access)
        {
            HarborJobTableFault fault = new HarborJobTableFault(database.ConnectionString, access);
            if (access == "SELECT") await fault.ExecuteAsync("ALTER TABLE harbor_jobs RENAME TO harbor_jobs_away;").ConfigureAwait(false);
            else if (TestDatabaseConfig.Type == DatabaseTypeEnum.Sqlite)
                await fault.ExecuteAsync("CREATE TRIGGER " + _Trigger + " BEFORE " + access + " ON harbor_jobs BEGIN SELECT RAISE(ABORT, 'harbor job refused'); END;").ConfigureAwait(false);
            else
                await fault.ExecuteAsync("CREATE OR REPLACE FUNCTION " + _Trigger + "_fn() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'harbor job refused'; END $$; CREATE TRIGGER "
                    + _Trigger + " BEFORE " + access + " ON harbor_jobs FOR EACH ROW EXECUTE FUNCTION " + _Trigger + "_fn();").ConfigureAwait(false);
            return fault;
        }

        /// <summary>
        /// Stop refusing. Does nothing the second time.
        /// </summary>
        /// <returns>Task.</returns>
        public async Task LiftAsync()
        {
            if (_Lifted) return;
            _Lifted = true;
            if (_Access == "SELECT") await ExecuteAsync("ALTER TABLE harbor_jobs_away RENAME TO harbor_jobs;").ConfigureAwait(false);
            else if (TestDatabaseConfig.Type == DatabaseTypeEnum.Sqlite) await ExecuteAsync("DROP TRIGGER " + _Trigger + ";").ConfigureAwait(false);
            else await ExecuteAsync("DROP TRIGGER " + _Trigger + " ON harbor_jobs; DROP FUNCTION " + _Trigger + "_fn();").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            await LiftAsync().ConfigureAwait(false);
        }

        private async Task ExecuteAsync(string sql)
        {
            using DbConnection connection = TestDatabaseConfig.Type == DatabaseTypeEnum.Sqlite ? new SqliteConnection(_ConnectionString) : new NpgsqlConnection(_ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }
    }
}
