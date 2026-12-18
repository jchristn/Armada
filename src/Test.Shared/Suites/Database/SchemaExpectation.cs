namespace Test.Shared.Suites.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Database;
    using Armada.Core.Enums;

    /// <summary>
    /// The schema an upgrade should leave (AG-1.4): a snapshot taken before it, with every declared step and removal
    /// applied. Items are the lines of <see cref="SchemaSourceSuite.SnapshotAsync"/>: <c>table|t</c>,
    /// <c>column|t.c|type|null|default</c>, <c>index|i|t</c> and <c>indexdef|i|sql</c>.
    /// </summary>
    internal sealed class SchemaExpectation
    {
        private readonly DatabaseTypeEnum _Provider;
        private HashSet<string> _Items;

        /// <summary>
        /// Items the schema should hold after the steps applied so far.
        /// </summary>
        internal HashSet<string> Items
        {
            get { return _Items; }
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="before">Snapshot before the upgrade.</param>
        internal SchemaExpectation(DatabaseTypeEnum provider, IEnumerable<string> before)
        {
            _Provider = provider;
            _Items = new HashSet<string>(before, StringComparer.Ordinal);
        }

        /// <summary>
        /// Apply steps in order.
        /// </summary>
        /// <param name="operations">Steps of migrations or removals.</param>
        /// <returns>This expectation.</returns>
        internal SchemaExpectation Apply(IEnumerable<SchemaOperation> operations)
        {
            foreach (SchemaOperation operation in operations) Apply(operation);
            return this;
        }

        private void Apply(SchemaOperation operation)
        {
            string table = operation.Table;
            switch (operation.Kind)
            {
                case SchemaOperationKindEnum.AddColumn:
                    _Items.Add(ColumnItem(table, operation.Column!));
                    break;
                case SchemaOperationKindEnum.CreateTable:
                    _Items.Add("table|" + table);
                    foreach (SchemaColumn column in operation.CreatedTable!.Columns) _Items.Add(ColumnItem(table, column));
                    break;
                case SchemaOperationKindEnum.CreateIndex:
                    _Items.Add("index|" + operation.Index!.Name + "|" + table);
                    break;
                case SchemaOperationKindEnum.DropTable:
                    foreach (string index in IndexesOf(table)) RemoveIndex(index);
                    _Items.Remove("table|" + table);
                    _Items.RemoveWhere(item => item.StartsWith("column|" + table + ".", StringComparison.Ordinal));
                    break;
                case SchemaOperationKindEnum.DropColumn:
                    foreach (string index in IndexesOf(table).Where(index => IndexUses(index, operation.Name!))) RemoveIndex(index);
                    _Items.RemoveWhere(item => item.StartsWith("column|" + table + "." + operation.Name + "|", StringComparison.Ordinal));
                    break;
                case SchemaOperationKindEnum.DropIndex:
                    RemoveIndex(operation.Name!);
                    break;
                case SchemaOperationKindEnum.RenameTable:
                    // The text of an index definition names its table, so after a rename only its name and table are compared.
                    foreach (string index in IndexesOf(table)) ForgetDefinition(index);
                    Replace("table|" + table, "table|" + operation.NewName, true);
                    Replace("column|" + table + ".", "column|" + operation.NewName + ".", false);
                    _Items = new HashSet<string>(_Items.Select(item => item.StartsWith("index|", StringComparison.Ordinal) && item.EndsWith("|" + table, StringComparison.Ordinal)
                        ? item.Substring(0, item.Length - table.Length) + operation.NewName : item), StringComparer.Ordinal);
                    break;
                case SchemaOperationKindEnum.RenameColumn:
                    foreach (string index in IndexesOf(table).Where(index => IndexUses(index, operation.Name!))) ForgetDefinition(index);
                    Replace("column|" + table + "." + operation.Name + "|", "column|" + table + "." + operation.NewName + "|", false);
                    break;
                case SchemaOperationKindEnum.DataStep:
                    if (operation.DataStep is NullableColumnStep loosened)
                    {
                        string column = "column|" + loosened.Table + "." + loosened.Column + "|";
                        _Items = new HashSet<string>(_Items.Select(item => item.StartsWith(column, StringComparison.Ordinal) ? item.Replace("|NOT NULL|", "|NULL|", StringComparison.Ordinal) : item), StringComparer.Ordinal);
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation), operation.Kind, "Unsupported schema operation.");
            }
        }

        private List<string> IndexesOf(string table)
        {
            return _Items.Where(item => item.StartsWith("index|", StringComparison.Ordinal) && item.EndsWith("|" + table, StringComparison.Ordinal)).Select(item => item.Split('|')[1]).ToList();
        }

        private bool IndexUses(string index, string column)
        {
            string? definition = _Items.FirstOrDefault(item => item.StartsWith("indexdef|" + index + "|", StringComparison.Ordinal));
            if (definition == null) return false;
            return SqlIdentifiers.Mentions(definition.Substring(definition.IndexOf('(', StringComparison.Ordinal)), column);
        }

        private void RemoveIndex(string index)
        {
            _Items.RemoveWhere(item => item.StartsWith("index|" + index + "|", StringComparison.Ordinal));
            ForgetDefinition(index);
        }

        private void ForgetDefinition(string index)
        {
            _Items.RemoveWhere(item => item.StartsWith("indexdef|" + index + "|", StringComparison.Ordinal));
        }

        private void Replace(string prefix, string replacement, bool whole)
        {
            _Items = new HashSet<string>(_Items.Select(item => (whole ? item == prefix : item.StartsWith(prefix, StringComparison.Ordinal)) ? replacement + item.Substring(prefix.Length) : item), StringComparer.Ordinal);
        }

        private string ColumnItem(string table, SchemaColumn column)
        {
            string type = SchemaSqlGenerator.ColumnType(_Provider, column.Type);
            if (_Provider == DatabaseTypeEnum.Postgresql) type = PostgresTypeName(type);
            bool nullable = column.Nullable && !column.PrimaryKey;
            // PostgreSQL reports the default of a text column with its cast.
            string defaultSql = column.DefaultSql ?? "";
            if (_Provider == DatabaseTypeEnum.Postgresql && defaultSql.StartsWith('\'')) defaultSql += "::text";
            return "column|" + table + "." + column.Name + "|" + type.ToUpperInvariant() + "|" + (nullable ? "NULL" : "NOT NULL") + "|" + defaultSql;
        }

        private static string PostgresTypeName(string sqlType)
        {
            switch (sqlType)
            {
                case "TIMESTAMP": return "timestamp without time zone";
                case "DECIMAL(18,6)": return "numeric";
                default: return sqlType.ToLowerInvariant();
            }
        }
    }
}
