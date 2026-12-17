namespace Armada.Core.Database
{
    using System;

    /// <summary>
    /// One step of a <see cref="SchemaMigrationDefinition"/> (R17-7.1, AG-1.4): add a column, create a table or
    /// an index, rename a table or a column, drop an index, or run a data step. The closing phase uses the same steps to
    /// drop what <see cref="SchemaRemovals"/> lists. Only the members its kind needs are set. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaOperation
    {
        #region Public-Members

        /// <summary>
        /// What the step does.
        /// </summary>
        internal SchemaOperationKindEnum Kind { get; }

        /// <summary>
        /// Table the step changes, creates or drops; empty for a data step.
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

        /// <summary>
        /// Name of the column or index that is dropped or of the column that is renamed; otherwise null.
        /// </summary>
        internal string? Name { get; private init; }

        /// <summary>
        /// New name of a renamed table or column; otherwise null.
        /// </summary>
        internal string? NewName { get; private init; }

        /// <summary>
        /// Step to run, for <see cref="SchemaOperationKindEnum.DataStep"/>; otherwise null.
        /// </summary>
        internal ISchemaDataStep? DataStep { get; private init; }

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

        /// <summary>
        /// A step that drops a table.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentException">The name is not a lower snake case identifier.</exception>
        internal static SchemaOperation DropTable(string table)
        {
            SqlIdentifiers.Require(table, nameof(table));
            return new SchemaOperation(SchemaOperationKindEnum.DropTable, table, null, null, null);
        }

        /// <summary>
        /// A step that drops a column, with the indexes and table constraints that use it.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column name.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        internal static SchemaOperation DropColumn(string table, string column)
        {
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(column, nameof(column));
            return new SchemaOperation(SchemaOperationKindEnum.DropColumn, table, null, null, null) { Name = column };
        }

        /// <summary>
        /// A step that drops an index.
        /// </summary>
        /// <param name="table">Table the index is on.</param>
        /// <param name="index">Index name.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        internal static SchemaOperation DropIndex(string table, string index)
        {
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(index, nameof(index));
            return new SchemaOperation(SchemaOperationKindEnum.DropIndex, table, null, null, null) { Name = index };
        }

        /// <summary>
        /// A step that renames a table.
        /// </summary>
        /// <param name="table">Present name.</param>
        /// <param name="newName">New name.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier, or both are the same.</exception>
        internal static SchemaOperation RenameTable(string table, string newName)
        {
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(newName, nameof(newName));
            if (table == newName) throw new ArgumentException("Table '" + table + "' is renamed to itself.", nameof(newName));
            return new SchemaOperation(SchemaOperationKindEnum.RenameTable, table, null, null, null) { NewName = newName };
        }

        /// <summary>
        /// A step that renames a column.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Present column name.</param>
        /// <param name="newName">New column name.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier, or both are the same.</exception>
        internal static SchemaOperation RenameColumn(string table, string column, string newName)
        {
            SqlIdentifiers.Require(table, nameof(table));
            SqlIdentifiers.Require(column, nameof(column));
            SqlIdentifiers.Require(newName, nameof(newName));
            if (column == newName) throw new ArgumentException("Column '" + table + "." + column + "' is renamed to itself.", nameof(newName));
            return new SchemaOperation(SchemaOperationKindEnum.RenameColumn, table, null, null, null) { Name = column, NewName = newName };
        }

        /// <summary>
        /// A step that runs application code in the migration's transaction.
        /// </summary>
        /// <param name="step">The step to run.</param>
        /// <returns>The step.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        /// <exception cref="ArgumentException">Its name is empty or spans lines, or its revision is below 1.</exception>
        internal static SchemaOperation RunDataStep(ISchemaDataStep step)
        {
            ArgumentNullException.ThrowIfNull(step);
            if (string.IsNullOrWhiteSpace(step.Name) || step.Name.IndexOfAny(new[] { '\r', '\n' }) >= 0)
                throw new ArgumentException("A data step needs a name on one line.", nameof(step));
            if (step.Revision < 1) throw new ArgumentException("Data step '" + step.Name + "' needs a revision of 1 or more.", nameof(step));
            return new SchemaOperation(SchemaOperationKindEnum.DataStep, string.Empty, null, null, null) { DataStep = step };
        }

        #endregion
    }
}
