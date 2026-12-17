namespace Armada.Core.Database
{
    using System;
    using System.Data.Common;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Npgsql;
    using Armada.Core.Enums;
    using Armada.Core.Settings;

    /// <summary>
    /// A connection that cannot change the database it reads, for the upgrade check (AG-1.7). Create it with
    /// <see cref="OpenAsync"/> and dispose it. Not thread safe.
    /// </summary>
    internal sealed class ReadOnlyDatabase : IAsyncDisposable
    {
        private readonly DbConnection _Connection;
        private readonly DbTransaction? _Transaction;

        /// <summary>
        /// Runs queries on the connection.
        /// </summary>
        internal SchemaStepContext Context { get; }

        private ReadOnlyDatabase(DbConnection connection, DbTransaction? transaction, DatabaseTypeEnum provider)
        {
            _Connection = connection;
            _Transaction = transaction;
            Context = new SchemaStepContext(connection, transaction, provider);
        }

        /// <summary>
        /// Open the database.
        /// </summary>
        /// <param name="armada">Settings of the installation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The open database, or null when the SQLite file does not exist.</returns>
        /// <exception cref="DbException">The database cannot be opened.</exception>
        internal static async Task<ReadOnlyDatabase?> OpenAsync(ArmadaSettings armada, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(armada);
            DatabaseSettings settings = armada.Database;
            if (settings.Type == DatabaseTypeEnum.Sqlite)
            {
                string path = Path.GetFullPath(Path.Combine(armada.DataDirectory, settings.Filename));
                if (!File.Exists(path)) return null;

                // A reader of a database in WAL mode creates the -wal and -shm files when they are not there. Without them
                // no process has the database open, so it can be read as a file that does not change.
                string source = File.Exists(path + "-wal") ? path : new Uri(path).AbsoluteUri + "?immutable=1";
                SqliteConnection sqlite = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = source, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
                try
                {
                    await sqlite.OpenAsync(token).ConfigureAwait(false);
                    return new ReadOnlyDatabase(sqlite, null, settings.Type);
                }
                catch (DbException)
                {
                    await sqlite.DisposeAsync().ConfigureAwait(false);
                    throw;
                }
            }

            NpgsqlConnection connection = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(settings.GetConnectionString()) { MinPoolSize = 0, Pooling = false }.ToString());
            try
            {
                await connection.OpenAsync(token).ConfigureAwait(false);
                ReadOnlyDatabase database = new ReadOnlyDatabase(connection, await connection.BeginTransactionAsync(token).ConfigureAwait(false), settings.Type);
                await database.Context.ExecuteAsync("SET TRANSACTION READ ONLY", token).ConfigureAwait(false);
                return database;
            }
            catch (DbException)
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            if (_Transaction != null) await _Transaction.DisposeAsync().ConfigureAwait(false);
            await _Connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}
