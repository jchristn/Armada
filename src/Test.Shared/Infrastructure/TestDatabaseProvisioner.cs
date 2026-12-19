namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Npgsql;

    /// <summary>
    /// Creates and drops uniquely-named databases on a configured server (PostgreSQL)
    /// so each test case gets a fully isolated database that is torn down afterward. Only used for the
    /// non-SQLite providers; SQLite isolation is handled by <see cref="TestDatabaseHelper"/> with temp files.
    /// </summary>
    public static class TestDatabaseProvisioner
    {
        private const int _ResetAttempts = 5;

        #region Public-Members

        /// <summary>
        /// Command timeout, in seconds, for the harness's own CREATE/DROP/inspection statements. Default 120; override
        /// with ARMADA_TEST_DB_COMMAND_TIMEOUT. Clamped to 30-600.
        /// </summary>
        public static int CommandTimeoutSeconds
        {
            get
            {
                string? value = Environment.GetEnvironmentVariable("ARMADA_TEST_DB_COMMAND_TIMEOUT");
                int seconds = Int32.TryParse(value, out int parsed) ? parsed : 120;
                return Math.Min(600, Math.Max(30, seconds));
            }
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create an empty database named <paramref name="databaseName"/> on the configured server, connecting
        /// through the provider's maintenance database.
        /// </summary>
        /// <param name="databaseName">Database name to create (a generated safe identifier).</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="NotSupportedException">Thrown when the configured provider is not a server provider.</exception>
        public static async Task CreateDatabaseAsync(string databaseName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(databaseName)) throw new ArgumentNullException(nameof(databaseName));

            string maintenance = MaintenanceConnectionString();
            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Postgresql:
                    await ExecutePostgresAsync(maintenance, "CREATE DATABASE \"" + databaseName + "\";", token).ConfigureAwait(false);
                    break;
                default:
                    throw new NotSupportedException("CreateDatabaseAsync is only supported for server providers, not " + TestDatabaseConfig.Type + ".");
            }
        }

        /// <summary>
        /// Create a database as a copy of another one on the configured PostgreSQL server.
        /// </summary>
        /// <param name="sourceName">Database to copy. Its pooled connections are closed first.</param>
        /// <param name="databaseName">Database name to create (a generated safe identifier).</param>
        /// <param name="token">Cancellation token.</param>
        public static async Task CopyDatabaseAsync(string sourceName, string databaseName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(sourceName)) throw new ArgumentNullException(nameof(sourceName));
            if (String.IsNullOrEmpty(databaseName)) throw new ArgumentNullException(nameof(databaseName));
            NpgsqlConnection.ClearAllPools();
            await ExecutePostgresAsync(MaintenanceConnectionString(), "CREATE DATABASE \"" + databaseName + "\" TEMPLATE \"" + sourceName + "\";", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Drop the database named <paramref name="databaseName"/>, forcibly closing any lingering pooled
        /// connections first so the drop is not blocked. Best effort: no-op for SQLite.
        /// </summary>
        /// <param name="databaseName">Database name to drop.</param>
        /// <param name="token">Cancellation token.</param>
        public static async Task DropDatabaseAsync(string databaseName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(databaseName)) throw new ArgumentNullException(nameof(databaseName));

            string maintenance = MaintenanceConnectionString();
            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Postgresql:
                    NpgsqlConnection.ClearAllPools();
                    // FORCE closes the connections as it drops: an Admiral that is stopping could open another in between.
                    await ExecutePostgresAsync(maintenance, "DROP DATABASE IF EXISTS \"" + databaseName + "\" WITH (FORCE);", token).ConfigureAwait(false);
                    break;
                default:
                    break;
            }
        }

        /// <summary>
        /// Enumerate the base-table names in the database reached by <paramref name="connectionString"/>,
        /// excluding the <c>schema_migrations</c> bookkeeping table. Used to build the per-case reset for the
        /// shared server database.
        /// </summary>
        /// <param name="connectionString">Connection string pointing at the target (non-maintenance) database.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The base-table names, excluding <c>schema_migrations</c>.</returns>
        public static async Task<List<string>> GetTableNamesAsync(string connectionString, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionString)) throw new ArgumentNullException(nameof(connectionString));

            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Postgresql:
                    return await QueryPostgresStringsAsync(connectionString, "SELECT tablename FROM pg_tables WHERE schemaname = 'public' AND tablename <> 'schema_migrations';", token).ConfigureAwait(false);
                default:
                    throw new NotSupportedException("GetTableNamesAsync is only supported for server providers, not " + TestDatabaseConfig.Type + ".");
            }
        }

        /// <summary>
        /// Empty every table in <paramref name="tables"/> in the database reached by
        /// <paramref name="connectionString"/>, temporarily suspending foreign-key enforcement so the order
        /// does not matter. <c>schema_migrations</c> is intentionally not in the list, so the schema stays
        /// migrated; the caller re-seeds default data afterward. This is the per-case reset that lets a single
        /// migrated server database be reused across every test case.
        /// </summary>
        /// <param name="connectionString">Connection string pointing at the target (non-maintenance) database.</param>
        /// <param name="tables">Base-table names to empty (from <see cref="GetTableNamesAsync"/>).</param>
        /// <param name="token">Cancellation token.</param>
        public static async Task ResetDatabaseAsync(string connectionString, IReadOnlyList<string> tables, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(connectionString)) throw new ArgumentNullException(nameof(connectionString));
            if (tables == null) throw new ArgumentNullException(nameof(tables));
            if (tables.Count == 0) return;

            switch (TestDatabaseConfig.Type)
            {
                case DatabaseTypeEnum.Postgresql:
                {
                    StringBuilder list = new StringBuilder();
                    for (int i = 0; i < tables.Count; i++)
                    {
                        if (i > 0) list.Append(", ");
                        list.Append('"').Append(tables[i]).Append('"');
                    }
                    // The Admiral of the case before may still be saving (token usage, for one) in the order its work locks rows;
                    // TRUNCATE locks every table, so PostgreSQL can choose it to end the deadlock. The late write then finishes.
                    for (int attempt = 1; ; attempt++)
                    {
                        try
                        {
                            await ExecutePostgresAsync(connectionString, "TRUNCATE " + list + " RESTART IDENTITY CASCADE;", token).ConfigureAwait(false);
                            break;
                        }
                        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.DeadlockDetected && attempt < _ResetAttempts)
                        {
                            await Task.Delay(50 * attempt, token).ConfigureAwait(false);
                        }
                    }

                    break;
                }
                default:
                    throw new NotSupportedException("ResetDatabaseAsync is only supported for server providers, not " + TestDatabaseConfig.Type + ".");
            }
        }

        #endregion

        #region Private-Methods

        private static string MaintenanceConnectionString()
        {
            return TestDatabaseConfig.BuildSettings(TestDatabaseConfig.MaintenanceDatabaseName()).GetConnectionString();
        }

        private static async Task ExecutePostgresAsync(string connectionString, string sql, CancellationToken token)
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.CommandTimeout = CommandTimeoutSeconds;
                    await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        private static async Task<List<string>> QueryPostgresStringsAsync(string connectionString, string sql, CancellationToken token)
        {
            List<string> results = new List<string>();
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                await connection.OpenAsync(token).ConfigureAwait(false);
                using (NpgsqlCommand command = connection.CreateCommand())
                {
                    command.CommandText = sql;
                    command.CommandTimeout = CommandTimeoutSeconds;
                    using (NpgsqlDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false)) results.Add(reader.GetString(0));
                    }
                }
            }
            return results;
        }

        #endregion
    }
}
