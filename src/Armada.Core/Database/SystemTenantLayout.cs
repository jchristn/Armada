namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// The tables of a database as <see cref="SystemTenantMoveStep"/> needs them: every table with its columns, and the unique
    /// keys that hold a tenant id. Read by introspection, so that a table added by any migration before the step is moved
    /// too. Not thread safe; it belongs to one run of the step.
    /// </summary>
    internal sealed class SystemTenantLayout
    {
        #region Public-Members

        /// <summary>
        /// Columns of every table, by table name.
        /// </summary>
        internal Dictionary<string, HashSet<string>> Columns { get; } = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        /// <summary>
        /// Unique keys that hold tenant_id, by table name: the other columns of each key.
        /// </summary>
        internal Dictionary<string, List<List<string>>> TenantKeys { get; } = new Dictionary<string, List<List<string>>>(StringComparer.Ordinal);

        #endregion

        #region Private-Members

        private const string _Tenant = "tenant_id";
        private readonly List<string[]> _DroppedForeignKeys = new List<string[]>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the layout.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The layout.</returns>
        internal static async Task<SystemTenantLayout> ReadAsync(SchemaStepContext context, CancellationToken token)
        {
            SystemTenantLayout layout = new SystemTenantLayout();
            string columns = context.Provider == DatabaseTypeEnum.Sqlite
                ? "SELECT m.name, p.name FROM sqlite_master m, pragma_table_info(m.name) p WHERE m.type = 'table' AND m.name NOT LIKE 'sqlite_%'"
                : "SELECT c.table_name, c.column_name FROM information_schema.columns c JOIN information_schema.tables t ON t.table_schema = c.table_schema AND t.table_name = c.table_name "
                    + "WHERE c.table_schema = current_schema() AND t.table_type = 'BASE TABLE'";
            foreach (string[] row in await context.QueryAsync(columns, reader => new[] { Text(reader[0]), Text(reader[1]) }, token).ConfigureAwait(false))
            {
                if (!layout.Columns.TryGetValue(row[0], out HashSet<string>? set)) layout.Columns[row[0]] = set = new HashSet<string>(StringComparer.Ordinal);
                set.Add(row[1]);
            }

            // Partial and expression indexes do not exist in this schema; they are left out rather than read wrongly.
            string keys = context.Provider == DatabaseTypeEnum.Sqlite
                ? "SELECT m.name, il.name, ii.name FROM sqlite_master m, pragma_index_list(m.name) il, pragma_index_info(il.name) ii "
                    + "WHERE m.type = 'table' AND il.\"unique\" = 1 AND il.partial = 0 AND ii.name IS NOT NULL ORDER BY m.name, il.name, ii.seqno"
                : "SELECT t.relname, i.relname, a.attname FROM pg_index x JOIN pg_class t ON t.oid = x.indrelid JOIN pg_class i ON i.oid = x.indexrelid "
                    + "JOIN pg_namespace n ON n.oid = t.relnamespace JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY(x.indkey) "
                    + "WHERE n.nspname = current_schema() AND x.indisunique AND NOT x.indisprimary AND x.indpred IS NULL AND x.indexprs IS NULL ORDER BY t.relname, i.relname";
            Dictionary<string, List<string>> byIndex = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            Dictionary<string, string> tableOf = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string[] row in await context.QueryAsync(keys, reader => new[] { Text(reader[0]), Text(reader[1]), Text(reader[2]) }, token).ConfigureAwait(false))
            {
                string index = row[0] + "." + row[1];
                if (!byIndex.TryGetValue(index, out List<string>? list)) byIndex[index] = list = new List<string>();
                list.Add(row[2]);
                tableOf[index] = row[0];
            }

            foreach (KeyValuePair<string, List<string>> index in byIndex)
            {
                if (!index.Value.Contains(_Tenant)) continue;
                List<string> others = index.Value.Where(c => c != _Tenant).ToList();

                // A key of the tenant and a row id never meets a row of another tenant: the id is unique by itself.
                if (others.Count == 0 || (others.Count == 1 && others[0] == "id")) continue;
                string table = tableOf[index.Key];
                if (!layout.TenantKeys.TryGetValue(table, out List<List<string>>? tableKeys)) layout.TenantKeys[table] = tableKeys = new List<List<string>>();
                tableKeys.Add(others);
            }

            return layout;
        }

        /// <summary>
        /// Whether a table exists and has a column.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="column">Column.</param>
        /// <returns>True when it has.</returns>
        internal bool Has(string table, string column)
        {
            return Columns.TryGetValue(table, out HashSet<string>? set) && set.Contains(column);
        }

        /// <summary>
        /// Tables that have a tenant id, in name order.
        /// </summary>
        /// <returns>Table names.</returns>
        internal List<string> TenantTables()
        {
            return Columns.Where(t => t.Value.Contains(_Tenant)).Select(t => t.Key).OrderBy(t => t, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// SQL that is true for a row of the table named <paramref name="table"/> whose unique keys would meet a row of
        /// <paramref name="tenant"/>. Empty when the table has no such key.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="tenant">Tenant the row would move to, as a SQL literal.</param>
        /// <returns>The condition, or an empty string.</returns>
        internal string Collides(string table, string tenant)
        {
            if (!TenantKeys.TryGetValue(table, out List<List<string>>? keys)) return "";
            IEnumerable<string> each = keys.Select(key => "EXISTS (SELECT 1 FROM " + table + " d WHERE d.tenant_id = " + tenant + " AND "
                + String.Join(" AND ", key.Select(c => "d." + c + " = " + table + "." + c)) + ")");
            return "(" + String.Join(" OR ", each) + ")";
        }

        /// <summary>
        /// Let the rows of a tenant change their tenant while a foreign key of two columns, the tenant id and a row of the
        /// same tenant, would refuse every order of the updates: SQLite checks such keys at the commit, and PostgreSQL drops
        /// them until <see cref="RestoreForeignKeysAsync"/> adds them again under their own name.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task SuspendForeignKeysAsync(SchemaStepContext context, CancellationToken token)
        {
            if (context.Provider == DatabaseTypeEnum.Sqlite)
            {
                await context.ExecuteAsync("PRAGMA defer_foreign_keys = ON", token).ConfigureAwait(false);
                return;
            }

            List<string[]> keys = await context.QueryAsync("SELECT t.relname, c.conname, pg_get_constraintdef(c.oid) FROM pg_constraint c JOIN pg_class t ON t.oid = c.conrelid "
                + "JOIN pg_namespace n ON n.oid = c.connamespace WHERE c.contype = 'f' AND n.nspname = current_schema() AND cardinality(c.conkey) > 1 "
                + "AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.conrelid AND a.attnum = ANY(c.conkey) AND a.attname = '" + _Tenant + "') ORDER BY t.relname, c.conname",
                reader => new[] { Text(reader[0]), Text(reader[1]), Text(reader[2]) }, token).ConfigureAwait(false);
            foreach (string[] key in keys)
            {
                await context.ExecuteAsync("ALTER TABLE " + key[0] + " DROP CONSTRAINT \"" + key[1] + "\"", token).ConfigureAwait(false);
                _DroppedForeignKeys.Add(key);
            }
        }

        /// <summary>
        /// Add the foreign keys that <see cref="SuspendForeignKeysAsync"/> dropped, which checks every row against them.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task RestoreForeignKeysAsync(SchemaStepContext context, CancellationToken token)
        {
            foreach (string[] key in _DroppedForeignKeys)
                await context.ExecuteAsync("ALTER TABLE " + key[0] + " ADD CONSTRAINT \"" + key[1] + "\" " + key[2], token).ConfigureAwait(false);
            _DroppedForeignKeys.Clear();
        }

        #endregion

        #region Private-Methods

        private static string Text(object value)
        {
            return value == null || value == DBNull.Value ? "" : Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
        }

        #endregion
    }
}
