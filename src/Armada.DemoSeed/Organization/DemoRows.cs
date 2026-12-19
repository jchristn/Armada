namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;

    /// <summary>
    /// Writes past records into the demo database, with the times they would have had. Services stamp what they write with
    /// the present, so history cannot go through them. A column the schema does not have is an error, so the seeder fails
    /// when the schema changes instead of writing something else.
    /// </summary>
    public sealed class DemoRows : IDisposable
    {
        private readonly SqliteConnection _Connection;
        private readonly SqliteTransaction _Transaction;
        private readonly string _Tenant;
        private readonly DateTime _Now;
        private readonly Dictionary<string, List<DemoColumn>> _Tables = new Dictionary<string, List<DemoColumn>>(StringComparer.Ordinal);

        /// <summary>
        /// Open the database. Nothing is kept before <see cref="CommitAsync"/>.
        /// </summary>
        /// <param name="path">Database file.</param>
        /// <param name="tenant">Tenant of the rows.</param>
        /// <param name="now">Time for what has no time of its own.</param>
        public DemoRows(string path, string tenant, DateTime now)
        {
            ArgumentException.ThrowIfNullOrEmpty(path);
            _Tenant = tenant;
            _Now = now;
            _Connection = new SqliteConnection("Data Source=" + path);
            _Connection.Open();
            _Transaction = _Connection.BeginTransaction();
        }

        /// <summary>
        /// Write a row. The tenant and the required times are filled in.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="row">Values.</param>
        /// <param name="by">Attribution: each value is written when the table has the column and the row does not set it.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the table lacks a column of the row.</exception>
        public async Task AddAsync(string table, Row row, Row? by = null)
        {
            ArgumentNullException.ThrowIfNull(table);
            ArgumentNullException.ThrowIfNull(row);
            List<DemoColumn> columns = await ColumnsAsync(table).ConfigureAwait(false);
            string? unknown = row.Keys.FirstOrDefault(k => columns.All(c => c.Name != k));
            if (unknown != null) throw new InvalidOperationException("Table " + table + " has no column " + unknown + ".");

            Row full = new Row();
            foreach (DemoColumn column in columns)
            {
                if (row.TryGetValue(column.Name, out object? value) || (by != null && by.TryGetValue(column.Name, out value))) full[column.Name] = value;
                else if (column.Name == "tenant_id") full[column.Name] = _Tenant;
                else if (column.Name == "last_update_utc") full[column.Name] = row.GetValueOrDefault("last_update_utc") ?? row.GetValueOrDefault("completed_utc") ?? row.GetValueOrDefault("created_utc") ?? _Now;
                else if (column.Required) full[column.Name] = column.Name.EndsWith("_utc", StringComparison.Ordinal) ? row.GetValueOrDefault("created_utc") ?? _Now : throw new InvalidOperationException("Table " + table + " needs a value for " + column.Name + ".");
            }

            await ExecuteAsync("INSERT INTO " + table + " (" + String.Join(", ", full.Keys) + ") VALUES (" + String.Join(", ", full.Keys.Select(k => "@" + k)) + ")", full).ConfigureAwait(false);
        }

        /// <summary>
        /// Run a statement.
        /// </summary>
        /// <param name="sql">Statement.</param>
        /// <param name="values">Its parameters.</param>
        /// <returns>Rows it changed.</returns>
        public async Task<int> ExecuteAsync(string sql, Row values)
        {
            ArgumentNullException.ThrowIfNull(values);
            using SqliteCommand command = Command(sql, values);
            return await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Read the first value of a query.
        /// </summary>
        /// <param name="sql">Query.</param>
        /// <param name="values">Its parameters.</param>
        /// <returns>The value as text, or null.</returns>
        public async Task<string?> ReadAsync(string sql, Row values)
        {
            ArgumentNullException.ThrowIfNull(values);
            using SqliteCommand command = Command(sql, values);
            object? value = await command.ExecuteScalarAsync().ConfigureAwait(false);
            return value == null || value is DBNull ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Keep what was written.
        /// </summary>
        /// <returns>Task.</returns>
        public Task CommitAsync()
        {
            return _Transaction.CommitAsync();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Transaction.Dispose();
            _Connection.Dispose();
        }

        private SqliteCommand Command(string sql, Row values)
        {
            SqliteCommand command = _Connection.CreateCommand();
            command.Transaction = _Transaction;
            command.CommandText = sql;
            foreach (KeyValuePair<string, object?> value in values) command.Parameters.AddWithValue("@" + value.Key, Stored(value.Value));
            return command;
        }

        private static object Stored(object? value)
        {
            return value switch
            {
                null => DBNull.Value,
                DateTime time => time.ToString("yyyy-MM-ddTHH:mm:ss.fffffffZ", CultureInfo.InvariantCulture),
                bool flag => flag ? 1 : 0,
                Enum name => name.ToString(),
                _ => value
            };
        }

        private async Task<List<DemoColumn>> ColumnsAsync(string table)
        {
            if (_Tables.TryGetValue(table, out List<DemoColumn>? known)) return known;
            List<DemoColumn> columns = new List<DemoColumn>();
            using SqliteCommand command = Command("SELECT name, \"notnull\" = 1 AND dflt_value IS NULL FROM pragma_table_info(@name)", new Row { ["name"] = table });
            using SqliteDataReader reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
            while (await reader.ReadAsync().ConfigureAwait(false)) columns.Add(new DemoColumn { Name = reader.GetString(0), Required = reader.GetInt64(1) == 1 });
            if (columns.Count == 0) throw new InvalidOperationException("There is no table " + table + ".");
            _Tables[table] = columns;
            return columns;
        }
    }
}
