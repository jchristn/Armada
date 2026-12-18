namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// A data step that lets a column be null. PostgreSQL drops the NOT NULL; SQLite has no such statement, so the table is
    /// rebuilt in the migration's transaction with every row and index. A second run finds the column nullable and does
    /// nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class NullableColumnStep : ISchemaDataStep
    {
        private readonly string _Table;
        private readonly string _Column;

        /// <summary>
        /// Table.
        /// </summary>
        internal string Table => _Table;

        /// <summary>
        /// Column that may be null afterwards.
        /// </summary>
        internal string Column => _Column;

        /// <inheritdoc />
        public string Name
        {
            get { return "let " + _Table + "." + _Column + " be null"; }
        }

        /// <inheritdoc />
        public int Revision => 1;

        internal NullableColumnStep(string table, string column)
        {
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(column, nameof(column));
            _Table = table;
            _Column = column;
        }

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (context.Provider != DatabaseTypeEnum.Sqlite)
            {
                await context.ExecuteAsync("ALTER TABLE " + _Table + " ALTER COLUMN " + _Column + " DROP NOT NULL;", token).ConfigureAwait(false);
                return;
            }

            if (await context.CountAsync("SELECT COUNT(*) FROM pragma_table_info('" + _Table + "') WHERE name = '" + _Column + "' AND \"notnull\" = 1", token).ConfigureAwait(false) == 0) return;
            await SchemaStepRunner.RequireUnreferencedAsync(context, _Table, token).ConfigureAwait(false);
            string rebuilt = _Table + "_rebuild";
            string rows = "SELECT COUNT(*) FROM " + _Table;
            SqliteTableDefinition definition = new SqliteTableDefinition(_Table, (await context.ReadColumnAsync("SELECT sql FROM sqlite_master WHERE type = 'table' AND name = '" + _Table + "'", token).ConfigureAwait(false))[0]);
            List<string> indexes = await context.ReadColumnAsync("SELECT sql FROM sqlite_master WHERE type = 'index' AND tbl_name = '" + _Table + "' AND sql IS NOT NULL ORDER BY name", token).ConfigureAwait(false);
            string columns = string.Join(", ", (await context.ReadColumnAsync("SELECT name FROM pragma_table_info('" + _Table + "') ORDER BY cid", token).ConfigureAwait(false)).Select(SqlIdentifiers.Quote));
            long before = await context.CountAsync(rows, token).ConfigureAwait(false);
            await context.ExecuteAsync(definition.CreateWithNullable(_Column, rebuilt), token).ConfigureAwait(false);
            await context.ExecuteAsync("INSERT INTO " + rebuilt + " (" + columns + ") SELECT " + columns + " FROM " + _Table + " ORDER BY rowid;", token).ConfigureAwait(false);
            await context.ExecuteAsync("DROP TABLE " + _Table + ";", token).ConfigureAwait(false);
            await context.ExecuteAsync("ALTER TABLE " + rebuilt + " RENAME TO " + _Table + ";", token).ConfigureAwait(false);
            foreach (string index in indexes) await context.ExecuteAsync(index, token).ConfigureAwait(false);
            long after = await context.CountAsync(rows, token).ConfigureAwait(false);
            if (after != before) throw new InvalidOperationException("The rebuild of table '" + _Table + "' kept " + after + " of " + before + " rows.");
        }
    }
}
