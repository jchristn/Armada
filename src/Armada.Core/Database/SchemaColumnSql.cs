namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Cross-provider SQL fragments for additive migrations: nullable column types, an idempotent ADD COLUMN, and a
    /// column or table existence check. Stateless and thread safe.
    /// </summary>
    internal static class SchemaColumnSql
    {
        internal static string Text(DatabaseTypeEnum provider, int length)
        {
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                case DatabaseTypeEnum.Postgresql:
                    return "TEXT";
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }
        }

        internal static string Integer(DatabaseTypeEnum provider)
            => "INTEGER";

        internal static string Percent(DatabaseTypeEnum provider)
            => provider == DatabaseTypeEnum.Sqlite ? "REAL" : "DECIMAL(18,6)";

        internal static string AddColumn(DatabaseTypeEnum provider, string table, string column, string type)
        {
            switch (provider)
            {
                case DatabaseTypeEnum.Sqlite:
                    return "ALTER TABLE " + table + " ADD COLUMN " + column + " " + type + " NULL;";
                case DatabaseTypeEnum.Postgresql:
                    return "ALTER TABLE " + table + " ADD COLUMN IF NOT EXISTS " + column + " " + type + " NULL;";
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider), provider, "Unsupported database provider.");
            }
        }

        internal static string ColumnExists(DatabaseTypeEnum provider, string table, string column)
        {
            if (provider == DatabaseTypeEnum.Sqlite)
                return "SELECT COUNT(*) FROM pragma_table_info('" + table + "') WHERE name = '" + column + "'";
            string schema = "table_schema = current_schema()";
            return "SELECT COUNT(*) FROM information_schema.columns WHERE table_name = '" + table + "' AND column_name = '" + column + "' AND " + schema;
        }

        internal static string TableExists(DatabaseTypeEnum provider, string table)
        {
            if (provider == DatabaseTypeEnum.Sqlite)
                return "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = '" + table + "'";
            string schema = "table_schema = current_schema()";
            return "SELECT COUNT(*) FROM information_schema.tables WHERE table_name = '" + table + "' AND " + schema;
        }
    }
}
