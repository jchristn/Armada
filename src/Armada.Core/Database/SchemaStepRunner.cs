namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Runs the schema steps that one fixed statement cannot express (AG-1.4): a data step, a rename, which neither
    /// provider can guard with <c>IF EXISTS</c> on the target, and the removals of the closing phase. Both migration loops
    /// use it. Stateless and thread safe.
    /// </summary>
    internal static class SchemaStepRunner
    {
        /// <summary>
        /// Run one statement of a migration when its step needs more than the statement.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="migration">Migration.</param>
        /// <param name="index">Index of the statement.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the step ran, false when the caller should execute the statement.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="SchemaVerificationException">A data step found that what it wrote does not match what it read.</exception>
        internal static async Task<bool> TryRunAsync(SchemaStepContext context, SchemaMigration migration, int index, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(migration);
            if (migration.Operations.Count == 0) return false;
            SchemaOperation operation = migration.Operations[index];
            switch (operation.Kind)
            {
                case SchemaOperationKindEnum.AddColumn:
                case SchemaOperationKindEnum.CreateTable:
                case SchemaOperationKindEnum.CreateIndex:
                    return false;
                case SchemaOperationKindEnum.DataStep:
                    await operation.DataStep!.RunAsync(context, token).ConfigureAwait(false);
                    return true;
                default:
                    await RunAsync(context, operation, token).ConfigureAwait(false);
                    return true;
            }
        }

        /// <summary>
        /// Whether a step other than a data step has already been applied.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="operation">The step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when there is nothing left to do.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal static async Task<bool> IsAppliedAsync(SchemaStepContext context, SchemaOperation operation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            return await context.CountAsync(SchemaSqlGenerator.AppliedCheck(context.Provider, operation), token).ConfigureAwait(false) != 0;
        }

        /// <summary>
        /// Run a rename or a drop unless it has already been applied.
        /// </summary>
        /// <param name="context">Connection, open transaction and provider.</param>
        /// <param name="operation">The step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="InvalidOperationException">On SQLite, the table to drop or rebuild is still referred to by
        /// another table, or the column cannot be taken out of it.</exception>
        internal static async Task RunAsync(SchemaStepContext context, SchemaOperation operation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(operation);
            if (await IsAppliedAsync(context, operation, token).ConfigureAwait(false)) return;
            if (context.Provider == DatabaseTypeEnum.Sqlite)
            {
                if (operation.Kind == SchemaOperationKindEnum.DropTable)
                {
                    await RequireUnreferencedAsync(context, operation.Table, token).ConfigureAwait(false);
                }
                else if (operation.Kind == SchemaOperationKindEnum.DropColumn)
                {
                    await DropSqliteColumnAsync(context, operation.Table, operation.Name!, token).ConfigureAwait(false);
                    return;
                }
            }

            await context.ExecuteAsync(SchemaSqlGenerator.Statement(context.Provider, operation), token).ConfigureAwait(false);
        }

        private static async Task DropSqliteColumnAsync(SchemaStepContext context, string table, string column, CancellationToken token)
        {
            List<string> stored = await context.ReadColumnAsync("SELECT sql FROM sqlite_master WHERE type = 'table' AND name = '" + table + "'", token).ConfigureAwait(false);
            SqliteTableDefinition definition = new SqliteTableDefinition(table, stored[0]);
            if (!definition.NeedsRebuild(column))
            {
                List<string> names = await context.ReadColumnAsync("SELECT name FROM sqlite_master WHERE type = 'index' AND tbl_name = '" + table + "' AND sql IS NOT NULL ORDER BY name", token).ConfigureAwait(false);
                foreach (string name in names)
                {
                    List<string> sql = await context.ReadColumnAsync("SELECT sql FROM sqlite_master WHERE type = 'index' AND name = '" + name.Replace("'", "''", StringComparison.Ordinal) + "'", token).ConfigureAwait(false);
                    if (IndexUses(sql[0], column)) await context.ExecuteAsync("DROP INDEX " + SqlIdentifiers.Quote(name) + ";", token).ConfigureAwait(false);
                }

                await context.ExecuteAsync(SchemaSqlGenerator.DropColumn(context.Provider, table, column), token).ConfigureAwait(false);
                return;
            }

            // The rebuild drops the old table, which deletes its rows and would follow ON DELETE CASCADE into any table
            // that refers to it. It would also lose the table's triggers, of which Armada has none.
            await RequireUnreferencedAsync(context, table, token).ConfigureAwait(false);
            if (await context.CountAsync("SELECT COUNT(*) FROM sqlite_master WHERE type = 'trigger' AND tbl_name = '" + table + "'", token).ConfigureAwait(false) > 0)
                throw new InvalidOperationException("Table '" + table + "' has a trigger, so it cannot be rebuilt to drop column '" + column + "'.");

            List<string> columns = (await context.ReadColumnAsync("SELECT name FROM pragma_table_info('" + table + "') ORDER BY cid", token).ConfigureAwait(false))
                .Where(name => !string.Equals(name, column, StringComparison.OrdinalIgnoreCase)).ToList();
            List<string> indexes = (await context.ReadColumnAsync("SELECT sql FROM sqlite_master WHERE type = 'index' AND tbl_name = '" + table + "' AND sql IS NOT NULL ORDER BY name", token).ConfigureAwait(false))
                .Where(sql => !IndexUses(sql, column)).ToList();
            string broken = "SELECT COUNT(*) FROM pragma_foreign_key_check('" + table + "')";
            string rows = "SELECT COUNT(*) FROM " + table;
            long brokenBefore = await context.CountAsync(broken, token).ConfigureAwait(false);
            long rowsBefore = await context.CountAsync(rows, token).ConfigureAwait(false);
            foreach (string statement in SchemaSqlGenerator.RebuildWithoutColumn(definition, column, columns, indexes))
                await context.ExecuteAsync(statement, token).ConfigureAwait(false);
            long rowsAfter = await context.CountAsync(rows, token).ConfigureAwait(false);
            if (rowsAfter != rowsBefore)
                throw new InvalidOperationException("The rebuild of table '" + table + "' kept " + rowsAfter + " of " + rowsBefore + " rows.");

            // Rows that were already broken before the rebuild are not its fault and do not stop the upgrade.
            long brokenAfter = await context.CountAsync(broken, token).ConfigureAwait(false);
            if (brokenAfter > brokenBefore)
                throw new InvalidOperationException("The rebuild of table '" + table + "' broke " + (brokenAfter - brokenBefore) + " foreign keys.");
        }

        internal static async Task RequireUnreferencedAsync(SchemaStepContext context, string table, CancellationToken token)
        {
            List<string> users = await context.ReadColumnAsync(
                "SELECT DISTINCT m.name FROM sqlite_master m JOIN pragma_foreign_key_list(m.name) f WHERE m.type = 'table' AND f.\"table\" = '" + table + "' COLLATE NOCASE ORDER BY m.name",
                token).ConfigureAwait(false);
            if (users.Count > 0)
                throw new InvalidOperationException("Table '" + table + "' cannot be dropped or rebuilt while a foreign key refers to it from: " + string.Join(", ", users) + ". Drop those first.");
        }

        private static bool IndexUses(string createSql, string column)
        {
            // Read from the column list on, so that an index or table named like the column does not count.
            int list = createSql.IndexOf('(', StringComparison.Ordinal);
            return SqlIdentifiers.Mentions(createSql.Substring(list), column);
        }
    }
}
