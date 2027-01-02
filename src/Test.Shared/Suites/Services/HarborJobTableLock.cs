namespace Test.Shared.Suites.Services
{
    using System;
    using System.Data.Common;
    using System.Threading.Tasks;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// Makes writes to the Harbor job table wait, so that they neither succeed nor fail: on PostgreSQL by a table lock of
    /// another session, on SQLite by another writer of this process that holds the write gate. Dispose ends it. A lock that
    /// another process holds on the SQLite file is a different case, because it blocks the calling thread inside SQLite:
    /// <see cref="StartOutsideAsync"/> makes that one.
    /// </summary>
    public sealed class HarborJobTableLock : IAsyncDisposable
    {
        private readonly DbConnection? _Connection;
        private readonly SqliteWriteLease? _Lease;

        private HarborJobTableLock(DbConnection? connection, SqliteWriteLease? lease)
        {
            _Connection = connection;
            _Lease = lease;
        }

        /// <summary>
        /// Take the lock.
        /// </summary>
        /// <param name="database">Test database.</param>
        /// <returns>The held lock.</returns>
        public static async Task<HarborJobTableLock> StartAsync(TestDatabase database)
        {
            if (TestDatabaseConfig.Type == DatabaseTypeEnum.Sqlite)
            {
                // Taken in a flow of its own: the gate refuses a second entry from the flow that holds it.
                SqliteWriteGate gate = SqliteWriteGate.ForConnectionString(database.ConnectionString);
                return new HarborJobTableLock(null, await Task.Run(async () => await gate.EnterAsync().ConfigureAwait(false)).ConfigureAwait(false));
            }

            NpgsqlConnection connection = new NpgsqlConnection(database.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await ExecuteAsync(connection, "BEGIN; LOCK TABLE harbor_jobs IN EXCLUSIVE MODE;").ConfigureAwait(false);
            return new HarborJobTableLock(connection, null);
        }

        /// <summary>
        /// Take the lock as another process would: on SQLite a connection that does not use the write gate of this process
        /// holds the write lock of the file. On PostgreSQL this is the same lock as <see cref="StartAsync"/>.
        /// </summary>
        /// <param name="database">Test database.</param>
        /// <returns>The held lock.</returns>
        public static async Task<HarborJobTableLock> StartOutsideAsync(TestDatabase database)
        {
            if (TestDatabaseConfig.Type != DatabaseTypeEnum.Sqlite) return await StartAsync(database).ConfigureAwait(false);

            SqliteConnection connection = new SqliteConnection(database.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await ExecuteAsync(connection, "BEGIN IMMEDIATE;").ConfigureAwait(false);
            return new HarborJobTableLock(connection, null);
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            _Lease?.Dispose();
            if (_Connection == null) return;
            await ExecuteAsync(_Connection, "ROLLBACK;").ConfigureAwait(false);
            await _Connection.DisposeAsync().ConfigureAwait(false);
        }

        private static async Task ExecuteAsync(DbConnection connection, string sql)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }
    }
}
