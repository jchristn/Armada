namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text;
    using Armada.Core.Enums;

    /// <summary>
    /// Generates SQLite and PostgreSQL SQL from a shared schema definition (R17-7.1). It is the only place that knows the
    /// dialect differences of the shared definition: column types, <c>ADD COLUMN IF NOT EXISTS</c> and the
    /// already-applied checks. Migrations shipped before 1.7.0 keep their hand-written SQL and do not use it.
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
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, "Unsupported schema operation.");
            }
        }

        /// <summary>
        /// Query that returns a positive count when a step has already been applied: the column, table or index exists.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="operation">The step.</param>
        /// <returns>The query.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider or step kind.</exception>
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
                    return provider == DatabaseTypeEnum.Sqlite
                        ? "SELECT COUNT(*) FROM sqlite_master WHERE type = 'index' AND name = '" + operation.Index!.Name + "'"
                        : "SELECT COUNT(*) FROM pg_indexes WHERE indexname = '" + operation.Index!.Name + "' AND schemaname = current_schema()";
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, "Unsupported schema operation.");
            }
        }

        private static void RequireProvider(DatabaseTypeEnum provider)
        {
            if (provider != DatabaseTypeEnum.Sqlite && provider != DatabaseTypeEnum.Postgresql)
                throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
        }
    }
}
