namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data;
    using System.Data.Common;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Npgsql;
    using Armada.Core.Database.Postgresql.Implementations;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Security;

    /// <summary>
    /// What a schema step, a data step or a verification works with (AG-1.4): the open connection, the transaction and the
    /// provider. Not thread safe; it belongs to the migration that created it.
    /// </summary>
    internal sealed class SchemaStepContext
    {
        #region Public-Members

        /// <summary>
        /// Open connection.
        /// </summary>
        internal DbConnection Connection { get; }

        /// <summary>
        /// Open transaction. Null only where the schema is inspected without changing it.
        /// </summary>
        internal DbTransaction? Transaction { get; }

        /// <summary>
        /// Database provider.
        /// </summary>
        internal DatabaseTypeEnum Provider { get; }

        /// <summary>
        /// Encrypts values a data step has to keep readable, or null when this process has no master key.
        /// </summary>
        internal ISecretProtector? Secrets { get; init; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="connection">Open connection.</param>
        /// <param name="transaction">Open transaction, or null to inspect only.</param>
        /// <param name="provider">Database provider.</param>
        /// <exception cref="ArgumentNullException">The connection is missing.</exception>
        internal SchemaStepContext(DbConnection connection, DbTransaction? transaction, DatabaseTypeEnum provider)
        {
            Connection = connection ?? throw new ArgumentNullException(nameof(connection));
            Transaction = transaction;
            Provider = provider;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a command in the transaction.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <returns>The command; the caller disposes it.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal DbCommand CreateCommand(string sql)
        {
            if (string.IsNullOrEmpty(sql)) throw new ArgumentNullException(nameof(sql));
            DbCommand command = Connection.CreateCommand();
            command.Transaction = Transaction;
            command.CommandText = sql;
            // A step over a large table may take longer than the provider's default.
            command.CommandTimeout = 0;
            return command;
        }

        /// <summary>
        /// Run a statement.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows affected.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal async Task<int> ExecuteAsync(string sql, CancellationToken token = default)
        {
            using (DbCommand command = CreateCommand(sql))
            {
                return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Run a query that returns one number.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number, or 0 when the query returns nothing.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal async Task<long> CountAsync(string sql, CancellationToken token = default)
        {
            using (DbCommand command = CreateCommand(sql))
            {
                object? value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
                return value == null || value == DBNull.Value ? 0L : Convert.ToInt64(value, CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Run a query and read its first column as text.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The values, with null read as an empty string.</returns>
        /// <exception cref="ArgumentNullException">The text is missing.</exception>
        internal async Task<List<string>> ReadColumnAsync(string sql, CancellationToken token = default)
        {
            List<string> values = new List<string>();
            using (DbCommand command = CreateCommand(sql))
            using (DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(token).ConfigureAwait(false))
                    values.Add(reader.IsDBNull(0) ? string.Empty : Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture) ?? string.Empty);
            }

            return values;
        }

        /// <summary>
        /// Run a statement with parameters.
        /// </summary>
        /// <param name="sql">SQL text.</param>
        /// <param name="bind">Adds the parameters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows affected.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal async Task<int> ExecuteAsync(string sql, Action<DbCommand> bind, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(bind);
            using (DbCommand command = CreateCommand(sql))
            {
                bind(command);
                return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Run a query and map every row.
        /// </summary>
        /// <typeparam name="T">Type of a mapped row.</typeparam>
        /// <param name="sql">SQL text.</param>
        /// <param name="map">Maps the current row.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The mapped rows.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal async Task<List<T>> QueryAsync<T>(string sql, Func<DbDataReader, T> map, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(map);
            List<T> rows = new List<T>();
            using (DbCommand command = CreateCommand(sql))
            using (DbDataReader reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(token).ConfigureAwait(false)) rows.Add(map(reader));
            }

            return rows;
        }

        /// <summary>
        /// Whether a table exists.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        internal async Task<bool> TableExistsAsync(string table, CancellationToken token = default)
        {
            return await CountAsync(SchemaColumnSql.TableExists(Provider, table), token).ConfigureAwait(false) > 0;
        }

        /// <summary>
        /// Whether a column exists.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it does.</returns>
        internal async Task<bool> ColumnExistsAsync(string table, string column, CancellationToken token = default)
        {
            return await CountAsync(SchemaColumnSql.ColumnExists(Provider, table, column), token).ConfigureAwait(false) > 0;
        }

        /// <summary>
        /// Add a text or number parameter.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <param name="name">Parameter name.</param>
        /// <param name="value">Value, or null.</param>
        internal static void Add(DbCommand command, string name, object? value)
        {
            ArgumentNullException.ThrowIfNull(command);
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value ?? DBNull.Value;

            // PostgreSQL cannot infer the type of a null in a SELECT list.
            if (value == null || value is string) parameter.DbType = DbType.String;
            command.Parameters.Add(parameter);
        }

        /// <summary>
        /// Add a null parameter of a type other than text.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <param name="name">Parameter name.</param>
        /// <param name="type">Type of the column.</param>
        internal static void AddNull(DbCommand command, string name, DbType type)
        {
            Add(command, name, null);
            command.Parameters[command.Parameters.Count - 1].DbType = type;
        }

        /// <summary>
        /// Add a time parameter in the form the provider stores.
        /// </summary>
        /// <param name="command">Command.</param>
        /// <param name="name">Parameter name.</param>
        /// <param name="value">Time in UTC, or null.</param>
        internal void AddDate(DbCommand command, string name, DateTime? value)
        {
            if (Provider == DatabaseTypeEnum.Sqlite) Add(command, name, value.HasValue ? SqliteDatabaseDriver.ToIso8601(value.Value) : null);
            else PostgresqlCommandHelper.AddDate((NpgsqlCommand)command, name, value);
        }

        /// <summary>
        /// Read a stored time.
        /// </summary>
        /// <param name="value">Column value.</param>
        /// <returns>The time in UTC, or null.</returns>
        internal DateTime? ReadDate(object value)
        {
            return Provider == DatabaseTypeEnum.Sqlite ? SqliteDatabaseDriver.FromIso8601Nullable(value) : PostgresqlCommandHelper.ReadNullableDate(value);
        }

        #endregion
    }
}
