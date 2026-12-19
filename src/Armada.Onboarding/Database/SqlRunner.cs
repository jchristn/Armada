namespace Armada.Onboarding.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.Postgresql;
    using Armada.Onboarding.Enums;
    using Microsoft.Data.Sqlite;
    using Npgsql;

    /// <summary>
    /// Runs parameterized SQL against SQLite or PostgreSQL. The SQL text is shared by both providers: parameters are
    /// <c>@name</c>, booleans are 0 or 1, timestamps are ISO 8601 UTC text (so they sort and compare as text), and
    /// <see cref="Dialect"/> covers the few differences. Thread-safe: every call opens its own pooled connection.
    /// </summary>
    public class SqlRunner
    {
        #region Public-Members

        /// <summary>
        /// Provider.
        /// </summary>
        public DatabaseTypeEnum Type { get; }

        /// <summary>
        /// Provider-specific SQL fragments.
        /// </summary>
        public SqlDialect Dialect { get; }

        /// <summary>
        /// Text format of stored timestamps.
        /// </summary>
        public const string TimeFormat = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        #endregion

        #region Private-Members

        private readonly string _ConnectionString;
        private readonly NpgsqlDataSource? _PgSource;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="type">Provider.</param>
        /// <param name="connectionString">Connection string.</param>
        /// <exception cref="ArgumentNullException">The connection string is empty.</exception>
        public SqlRunner(DatabaseTypeEnum type, string connectionString)
        {
            if (String.IsNullOrWhiteSpace(connectionString)) throw new ArgumentNullException(nameof(connectionString));
            Type = type;
            Dialect = new SqlDialect(type);
            _ConnectionString = connectionString;
            if (type == DatabaseTypeEnum.Postgresql) _PgSource = NpgsqlDataSource.Create(connectionString);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Wait until PostgreSQL answers. SQLite needs no wait.
        /// </summary>
        /// <param name="limit">How long to try.</param>
        /// <param name="waiting">Called once, with the reason, when the first attempt fails. Null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="Armada.Core.Database.DatabaseUnreachableException">The database did not answer in time, or refused for good.</exception>
        public Task WaitUntilReachableAsync(TimeSpan limit, Action<string>? waiting = null, CancellationToken token = default)
        {
            if (Type != DatabaseTypeEnum.Postgresql) return Task.CompletedTask;
            return PostgresqlReadiness.WaitAsync(_ConnectionString, limit, waiting, token);
        }

        /// <summary>
        /// Open a connection.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Open connection; dispose it.</returns>
        public async Task<DbConnection> OpenAsync(CancellationToken token = default)
        {
            if (_PgSource != null) return await _PgSource.OpenConnectionAsync(token).ConfigureAwait(false);
            SqliteConnection connection = new SqliteConnection(_ConnectionString);
            await connection.OpenAsync(token).ConfigureAwait(false);
            using (SqliteCommand pragma = connection.CreateCommand())
            {
                pragma.CommandText = "PRAGMA busy_timeout = 15000; PRAGMA foreign_keys = ON;";
                await pragma.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }

            return connection;
        }

        /// <summary>
        /// Run a statement.
        /// </summary>
        /// <param name="sql">SQL.</param>
        /// <param name="parameters">Parameters by name (without @), or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows affected.</returns>
        public async Task<int> ExecuteAsync(string sql, Dictionary<string, object?>? parameters, CancellationToken token = default)
        {
            using (DbConnection connection = await OpenAsync(token).ConfigureAwait(false))
            using (DbCommand command = CreateCommand(connection, sql, parameters))
            {
                return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Run a query and map each row.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL.</param>
        /// <param name="parameters">Parameters, or null.</param>
        /// <param name="map">Row mapper.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows.</returns>
        public async Task<List<T>> QueryAsync<T>(string sql, Dictionary<string, object?>? parameters, Func<DbDataReader, T> map, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(map);
            List<T> rows = new List<T>();
            using (DbConnection connection = await OpenAsync(token).ConfigureAwait(false))
            using (DbCommand command = CreateCommand(connection, sql, parameters))
            using (DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(token).ConfigureAwait(false)) rows.Add(map(reader));
            }

            return rows;
        }

        /// <summary>
        /// Run a query and map the first row, or return default.
        /// </summary>
        /// <typeparam name="T">Row type.</typeparam>
        /// <param name="sql">SQL.</param>
        /// <param name="parameters">Parameters, or null.</param>
        /// <param name="map">Row mapper.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Row or default.</returns>
        public async Task<T?> QueryFirstAsync<T>(string sql, Dictionary<string, object?>? parameters, Func<DbDataReader, T> map, CancellationToken token = default) where T : class
        {
            List<T> rows = await QueryAsync(sql, parameters, map, token).ConfigureAwait(false);
            return rows.Count > 0 ? rows[0] : null;
        }

        /// <summary>
        /// Run a scalar query returning a number.
        /// </summary>
        /// <param name="sql">SQL.</param>
        /// <param name="parameters">Parameters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Value, or 0 for null.</returns>
        public async Task<long> ScalarLongAsync(string sql, Dictionary<string, object?>? parameters, CancellationToken token = default)
        {
            using (DbConnection connection = await OpenAsync(token).ConfigureAwait(false))
            using (DbCommand command = CreateCommand(connection, sql, parameters))
            {
                object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                if (value == null || value is DBNull) return 0;
                return Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Create a command on an open connection.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="sql">SQL.</param>
        /// <param name="parameters">Parameters, or null.</param>
        /// <param name="transaction">Transaction, or null.</param>
        /// <returns>Command; dispose it.</returns>
        public DbCommand CreateCommand(DbConnection connection, string sql, Dictionary<string, object?>? parameters, DbTransaction? transaction = null)
        {
            ArgumentNullException.ThrowIfNull(connection);
            DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = transaction;
            if (parameters != null)
            {
                foreach (KeyValuePair<string, object?> parameter in parameters)
                {
                    DbParameter p = command.CreateParameter();
                    p.ParameterName = "@" + parameter.Key;
                    p.Value = ToDbValue(parameter.Value);
                    command.Parameters.Add(p);
                }
            }

            return command;
        }

        /// <summary>
        /// Convert a CLR value to its stored form.
        /// </summary>
        /// <param name="value">Value.</param>
        /// <returns>Stored value.</returns>
        public static object ToDbValue(object? value)
        {
            if (value == null) return DBNull.Value;
            if (value is DateTime time) return FormatTime(time);
            if (value is bool flag) return flag ? 1 : 0;
            if (value is Enum) return value.ToString()!;
            return value;
        }

        /// <summary>
        /// Format a timestamp as stored text (UTC).
        /// </summary>
        /// <param name="time">Time.</param>
        /// <returns>Text.</returns>
        public static string FormatTime(DateTime time)
        {
            DateTime utc = time.Kind == DateTimeKind.Local ? time.ToUniversalTime() : DateTime.SpecifyKind(time, DateTimeKind.Utc);
            return utc.ToString(TimeFormat, CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
