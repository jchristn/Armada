namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;

    /// <summary>
    /// Generates SQLite and PostgreSQL SQL from a shared schema definition (R17-7.1). It is the only place that knows the
    /// dialect differences of the shared definition: column types, <c>ADD COLUMN IF NOT EXISTS</c>, the
    /// already-applied checks, and how a column is dropped (AG-1.4). Migrations shipped before 1.7.0 keep their hand-written SQL and do not use it.
    /// Stateless and thread safe.
    /// </summary>
    internal static class SchemaSqlGenerator
    {
        /// <summary>
        /// SQL type of a logical column type on a provider.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="type">Logical type.</param>
        /// <returns>The provider's SQL type.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider or type.</exception>
        internal static string ColumnType(DatabaseTypeEnum provider, SchemaColumnTypeEnum type)
        {
            RequireProvider(provider);
            bool postgres = provider == DatabaseTypeEnum.Postgresql;
            switch (type)
            {
                case SchemaColumnTypeEnum.Text:
                    return "TEXT";
                case SchemaColumnTypeEnum.Integer:
                    return "INTEGER";
                case SchemaColumnTypeEnum.BigInteger:
                    return postgres ? "BIGINT" : "INTEGER";
                case SchemaColumnTypeEnum.Timestamp:
                    return postgres ? "TIMESTAMP" : "TEXT";
                case SchemaColumnTypeEnum.Decimal:
                    return postgres ? "DECIMAL(18,6)" : "REAL";
                case SchemaColumnTypeEnum.Blob:
                    return postgres ? "BYTEA" : "BLOB";
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported schema column type.");
            }
        }

        /// <summary>
        /// Column clause of a CREATE TABLE or ADD COLUMN: name, type, nullability, default and an inline primary key.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="column">Column definition.</param>
        /// <returns>The clause, without a trailing separator.</returns>
        /// <exception cref="ArgumentNullException">The column is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider or type.</exception>
        internal static string ColumnClause(DatabaseTypeEnum provider, SchemaColumn column)
        {
            ArgumentNullException.ThrowIfNull(column);
            StringBuilder sb = new StringBuilder();
            sb.Append(column.Name).Append(' ').Append(ColumnType(provider, column.Type));
            sb.Append(column.Nullable ? " NULL" : " NOT NULL");
            if (column.DefaultSql != null) sb.Append(" DEFAULT ").Append(column.DefaultSql);
            if (column.PrimaryKey) sb.Append(" PRIMARY KEY");
            return sb.ToString();
        }

        /// <summary>
        /// Statement that adds a column to an existing table. PostgreSQL uses <c>IF NOT EXISTS</c>; SQLite relies on the
        /// migration's already-applied check.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column definition.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">The table or column is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider or type.</exception>
        internal static string AddColumn(DatabaseTypeEnum provider, string table, SchemaColumn column)
        {
            if (string.IsNullOrEmpty(table)) throw new ArgumentNullException(nameof(table));
            string clause = ColumnClause(provider, column);
            return provider == DatabaseTypeEnum.Postgresql
                ? "ALTER TABLE " + table + " ADD COLUMN IF NOT EXISTS " + clause + ";"
                : "ALTER TABLE " + table + " ADD COLUMN " + clause + ";";
        }

        /// <summary>
        /// Statement that creates a table if it does not exist.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Table definition.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">The table is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider or type.</exception>
        internal static string CreateTable(DatabaseTypeEnum provider, SchemaTable table)
        {
            ArgumentNullException.ThrowIfNull(table);
            List<string> clauses = new List<string>();
            foreach (SchemaColumn column in table.Columns) clauses.Add(ColumnClause(provider, column));
            if (table.CompositeKey.Count > 0) clauses.Add("PRIMARY KEY (" + string.Join(", ", table.CompositeKey) + ")");
            return "CREATE TABLE IF NOT EXISTS " + table.Name + " (" + string.Join(", ", clauses) + ");";
        }

        /// <summary>
        /// Statement that creates an index if it does not exist.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="index">Index definition.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">The index is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string CreateIndex(DatabaseTypeEnum provider, SchemaIndex index)
        {
            ArgumentNullException.ThrowIfNull(index);
            RequireProvider(provider);
            return "CREATE " + (index.Unique ? "UNIQUE " : "") + "INDEX IF NOT EXISTS " + index.Name + " ON " + index.Table
                + " (" + string.Join(", ", index.Columns) + ");";
        }

        /// <summary>
        /// Statement that drops a table if it exists. It has no CASCADE on purpose: PostgreSQL then refuses while another
        /// table refers to it, and <see cref="SchemaStepRunner"/> refuses the same on SQLite.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Table name.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentException">The name is not a lower snake case identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string DropTable(DatabaseTypeEnum provider, string table)
        {
            RequireProvider(provider);
            SqlIdentifiers.Require(table, nameof(table));
            return "DROP TABLE IF EXISTS " + table + ";";
        }

        /// <summary>
        /// Statement that drops a column. On PostgreSQL the column takes its indexes and constraints along. SQLite has no
        /// <c>IF EXISTS</c> for a column and refuses one that is indexed, unique, in a check or in a foreign key, so there
        /// <see cref="SchemaStepRunner"/> looks first and either drops its indexes and runs this statement, or runs
        /// <see cref="RebuildWithoutColumn"/>.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column name.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string DropColumn(DatabaseTypeEnum provider, string table, string column)
        {
            RequireProvider(provider);
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(column, nameof(column));
            return "ALTER TABLE " + table + " DROP COLUMN " + (provider == DatabaseTypeEnum.Postgresql ? "IF EXISTS " : "") + column + ";";
        }

        /// <summary>
        /// Statement that drops an index if it exists.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="index">Index name.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentException">The name is not a lower snake case identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string DropIndex(DatabaseTypeEnum provider, string index)
        {
            RequireProvider(provider);
            SqlIdentifiers.Require(index, nameof(index));
            return "DROP INDEX IF EXISTS " + index + ";";
        }

        /// <summary>
        /// Statement that renames a table. Both providers carry its indexes and the foreign keys that refer to it along.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Present name.</param>
        /// <param name="newName">New name.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string RenameTable(DatabaseTypeEnum provider, string table, string newName)
        {
            RequireProvider(provider);
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(newName, nameof(newName));
            return "ALTER TABLE " + table + " RENAME TO " + newName + ";";
        }

        /// <summary>
        /// Statement that renames a column. Both providers carry its indexes and foreign keys along.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="table">Table name.</param>
        /// <param name="column">Present column name.</param>
        /// <param name="newName">New column name.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal static string RenameColumn(DatabaseTypeEnum provider, string table, string column, string newName)
        {
            RequireProvider(provider);
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(column, nameof(column));
            SqlIdentifiers.Require(newName, nameof(newName));
            return "ALTER TABLE " + table + " RENAME COLUMN " + column + " TO " + newName + ";";
        }

        /// <summary>
        /// Comment that stands for a data step among a migration's statements, so the hash of the migration covers it.
        /// </summary>
        /// <param name="step">The step.</param>
        /// <returns>The comment.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        internal static string DataStepComment(ISchemaDataStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            return "-- data step: " + step.Name + ", revision " + step.Revision.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// SQLite statements that rebuild a table without one column: create the new table, copy every row, drop the old
        /// table, take its name and create the remaining indexes again. The table constraints that use the column go with
        /// it, as they do on PostgreSQL. Run them in one transaction, and only for a table no other table refers to.
        /// </summary>
        /// <param name="definition">Present definition of the table.</param>
        /// <param name="column">Column to leave out.</param>
        /// <param name="columns">Columns to copy, without the one left out.</param>
        /// <param name="indexes">CREATE INDEX statements of the indexes to keep.</param>
        /// <returns>The statements in order.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="InvalidOperationException">The column is in the primary key, or another column's definition uses it.</exception>
        internal static List<string> RebuildWithoutColumn(SqliteTableDefinition definition, string column, IReadOnlyList<string> columns, IReadOnlyList<string> indexes)
        {
            ArgumentNullException.ThrowIfNull(definition);
            ArgumentNullException.ThrowIfNull(columns);
            ArgumentNullException.ThrowIfNull(indexes);
            string rebuilt = definition.Name + "_rebuild";
            string list = string.Join(", ", columns.Select(SqlIdentifiers.Quote));
            string table = SqlIdentifiers.Quote(definition.Name);
            List<string> statements = new List<string>
            {
                definition.CreateWithoutColumn(column, rebuilt),
                "INSERT INTO " + rebuilt + " (" + list + ") SELECT " + list + " FROM " + table + (definition.WithoutRowId ? "" : " ORDER BY rowid") + ";",
                "DROP TABLE " + table + ";",
                "ALTER TABLE " + rebuilt + " RENAME TO " + table + ";"
            };
            statements.AddRange(indexes);
            return statements;
        }

        /// <summary>
        /// Whether a step leaves something behind that shows it ran: a column, a table or an index. Dropping and running
        /// a data step do not, because a schema that never held the thing looks the same.
        /// </summary>
        /// <param name="operation">The step.</param>
        /// <returns>True when its applied check proves that the step ran.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        internal static bool LeavesEvidence(SchemaOperation operation)
        {
            ArgumentNullException.ThrowIfNull(operation);
            switch (operation.Kind)
            {
                case SchemaOperationKindEnum.AddColumn:
                case SchemaOperationKindEnum.CreateTable:
                case SchemaOperationKindEnum.CreateIndex:
                case SchemaOperationKindEnum.RenameTable:
                case SchemaOperationKindEnum.RenameColumn:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Statement for one step of a migration definition.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="operation">The step.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider, type or step kind.</exception>
        internal static string Statement(DatabaseTypeEnum provider, SchemaOperation operation)
        {
            ArgumentNullException.ThrowIfNull(operation);
            switch (operation.Kind)
            {
                case SchemaOperationKindEnum.AddColumn:
                    return AddColumn(provider, operation.Table, operation.Column!);
                case SchemaOperationKindEnum.CreateTable:
                    return CreateTable(provider, operation.CreatedTable!);
                case SchemaOperationKindEnum.CreateIndex:
                    return CreateIndex(provider, operation.Index!);
                case SchemaOperationKindEnum.DropTable:
                    return DropTable(provider, operation.Table);
                case SchemaOperationKindEnum.DropColumn:
                    return DropColumn(provider, operation.Table, operation.Name!);
                case SchemaOperationKindEnum.DropIndex:
                    return DropIndex(provider, operation.Name!);
                case SchemaOperationKindEnum.RenameTable:
                    return RenameTable(provider, operation.Table, operation.NewName!);
                case SchemaOperationKindEnum.RenameColumn:
                    return RenameColumn(provider, operation.Table, operation.Name!, operation.NewName!);
                case SchemaOperationKindEnum.DataStep:
                    return DataStepComment(operation.DataStep!);
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, "Unsupported schema operation.");
            }
        }

        /// <summary>
        /// Query that returns a positive count when a step has already been applied: what it adds or
        /// renames to exists, or what it drops does not.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="operation">The step.</param>
        /// <returns>The query.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider, or a data step, which has no check.</exception>
        internal static string AppliedCheck(DatabaseTypeEnum provider, SchemaOperation operation)
        {
            ArgumentNullException.ThrowIfNull(operation);
            RequireProvider(provider);
            switch (operation.Kind)
            {
                case SchemaOperationKindEnum.AddColumn:
                    return SchemaColumnSql.ColumnExists(provider, operation.Table, operation.Column!.Name);
                case SchemaOperationKindEnum.CreateTable:
                    return SchemaColumnSql.TableExists(provider, operation.Table);
                case SchemaOperationKindEnum.CreateIndex:
                    return IndexExists(provider, operation.Index!.Name);
                case SchemaOperationKindEnum.DropTable:
                    return Absent(SchemaColumnSql.TableExists(provider, operation.Table));
                case SchemaOperationKindEnum.DropColumn:
                    return Absent(SchemaColumnSql.ColumnExists(provider, operation.Table, operation.Name!));
                case SchemaOperationKindEnum.DropIndex:
                    return Absent(IndexExists(provider, operation.Name!));
                case SchemaOperationKindEnum.RenameTable:
                    return SchemaColumnSql.TableExists(provider, operation.NewName!);
                case SchemaOperationKindEnum.RenameColumn:
                    return SchemaColumnSql.ColumnExists(provider, operation.Table, operation.NewName!);
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, "Unsupported schema operation.");
            }
        }

        private static string IndexExists(DatabaseTypeEnum provider, string index)
        {
            return provider == DatabaseTypeEnum.Sqlite
                ? "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = '" + index + "'"
                : "SELECT COUNT(*) FROM pg_indexes WHERE indexname = '" + index + "' AND schemaname = current_schema()";
        }

        private static string Absent(string existsSql)
        {
            return "SELECT CASE WHEN (" + existsSql + ") = 0 THEN 1 ELSE 0 END";
        }

        private static void RequireProvider(DatabaseTypeEnum provider)
        {
            if (provider != DatabaseTypeEnum.Sqlite && provider != DatabaseTypeEnum.Postgresql)
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
        }
    }
}
