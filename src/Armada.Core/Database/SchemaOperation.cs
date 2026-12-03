namespace Armada.Core.Database
{
    using System;

    /// <summary>
    /// One step of a <see cref="SchemaMigrationDefinition"/> (R17-7.1): add a column, create a table or create an
    /// index. Exactly the member its kind needs is set. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaOperation
    {
        #region Public-Members

        /// <summary>
        /// What the step does.
        /// </summary>
        internal SchemaOperationKindEnum Kind { get; }

        /// <summary>
        /// Table the step changes or creates.
        /// </summary>
        internal string Table { get; }

        /// <summary>
        /// Column added, for <see cref="SchemaOperationKindEnum.AddColumn"/>; otherwise null.
        /// </summary>
        internal SchemaColumn? Column { get; }

        /// <summary>
        /// Table created, for <see cref="SchemaOperationKindEnum.CreateTable"/>; otherwise null.
        /// </summary>
        internal SchemaTable? CreatedTable { get; }

        /// <summary>
        /// Index created, for <see cref="SchemaOperationKindEnum.CreateIndex"/>; otherwise null.
        /// </summary>
        internal SchemaIndex? Index { get; }

        #endregion

        #region Constructors-and-Factories

        private SchemaOperation(SchemaOperationKindEnum kind, string table, SchemaColumn? column, SchemaTable? createdTable, SchemaIndex? index)
        {
            Kind = kind;
            Table = table;
            Column = column;
            CreatedTable = createdTable;
            Index = index;
        }

        /// <summary>
        /// A step that adds a column to an existing table.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column to add.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentNullException">The table or column is missing.</exception>
        /// <exception cref="InvalidOperationException">The column is NOT NULL without a default, or is a primary key,
        /// which an existing table cannot gain.</exception>
        internal static SchemaOperation AddColumn(string table, SchemaColumn column)
        {
            if (string.IsNullOrEmpty(table)) throw new ArgumentNullException(nameof(table));
            ArgumentNullException.ThrowIfNull(column);
            if (column.PrimaryKey)
                throw new InvalidOperationException("Column '" + column.Name + "' cannot be added to '" + table + "' as a primary key.");
            if (!column.Nullable && column.DefaultSql == null)
                throw new InvalidOperationException("Column '" + column.Name + "' added to '" + table + "' must be nullable or have a default.");
            return new SchemaOperation(SchemaOperationKindEnum.AddColumn, table, column, null, null);
        }

        /// <summary>
        /// A step that creates a table.
        /// </summary>
        /// <param name="table">Table definition.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentNullException">The table is missing.</exception>
        internal static SchemaOperation CreateTable(SchemaTable table)
        {
            ArgumentNullException.ThrowIfNull(table);
            return new SchemaOperation(SchemaOperationKindEnum.CreateTable, table.Name, null, table, null);
        }

        /// <summary>
        /// A step that creates an index.
        /// </summary>
        /// <param name="index">Index definition.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentNullException">The index is missing.</exception>
        internal static SchemaOperation CreateIndex(SchemaIndex index)
        {
            ArgumentNullException.ThrowIfNull(index);
            return new SchemaOperation(SchemaOperationKindEnum.CreateIndex, index.Table, null, null, index);
        }

        #endregion
    }
}
