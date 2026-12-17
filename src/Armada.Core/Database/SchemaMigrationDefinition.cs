namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// A numbered migration defined once for every provider (R17-7.1, AG-1.4): an ordered list of steps (add
    /// column, create table, create index, rename, drop index, data step) that <see cref="SchemaSqlGenerator"/> turns into
    /// SQLite or PostgreSQL SQL. A definition has no way to drop a table or a column: that belongs to the closing phase,
    /// declared in <see cref="SchemaRemovals"/>. When the last step leaves something behind (a column, a table, an index),
    /// its check is the already-applied check: when it exists, every earlier step of the migration ran. After a last
    /// step that leaves nothing to look for (a data step, a dropped index) there is no check, and every step runs again,
    /// which each of them supports. Migrations
    /// from 1.7.0 on use it; migrations shipped earlier keep their hand-written SQL byte for byte. Build the definition
    /// once and treat it as read-only afterwards; reading and <see cref="Build"/> are thread safe.
    /// </summary>
    internal sealed class SchemaMigrationDefinition
    {
        #region Public-Members

        /// <summary>
        /// Migration version, the same on every provider.
        /// </summary>
        internal int Version { get; }

        /// <summary>
        /// Migration description, the same on every provider.
        /// </summary>
        internal string Description { get; }

        /// <summary>
        /// Steps in the order they run.
        /// </summary>
        internal IReadOnlyList<SchemaOperation> Operations
        {
            get { return _Operations; }
        }

        #endregion

        #region Private-Members

        private readonly List<SchemaOperation> _Operations = new List<SchemaOperation>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Start a migration definition.
        /// </summary>
        /// <param name="version">Migration version, 1 or more.</param>
        /// <param name="description">Migration description.</param>
        /// <exception cref="ArgumentOutOfRangeException">The version is below 1.</exception>
        /// <exception cref="ArgumentNullException">The description is missing.</exception>
        internal SchemaMigrationDefinition(int version, string description)
        {
            if (version < 1) throw new ArgumentOutOfRangeException(nameof(version), version, "Version must be 1 or more.");
            if (string.IsNullOrEmpty(description)) throw new ArgumentNullException(nameof(description));
            Version = version;
            Description = description;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a column to an existing table.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column to add.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentNullException">The table or column is missing.</exception>
        /// <exception cref="InvalidOperationException">The column could not be added to existing rows.</exception>
        internal SchemaMigrationDefinition AddColumn(string table, SchemaColumn column)
        {
            _Operations.Add(SchemaOperation.AddColumn(table, column));
            return this;
        }

        /// <summary>
        /// Create a table.
        /// </summary>
        /// <param name="table">Table definition.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentNullException">The table is missing.</exception>
        internal SchemaMigrationDefinition CreateTable(SchemaTable table)
        {
            _Operations.Add(SchemaOperation.CreateTable(table));
            return this;
        }

        /// <summary>
        /// Create an index.
        /// </summary>
        /// <param name="index">Index definition.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentNullException">The index is missing.</exception>
        internal SchemaMigrationDefinition CreateIndex(SchemaIndex index)
        {
            _Operations.Add(SchemaOperation.CreateIndex(index));
            return this;
        }

        /// <summary>
        /// Rename a table. Its rows, indexes and the foreign keys that refer to it stay.
        /// </summary>
        /// <param name="table">Present name.</param>
        /// <param name="newName">New name.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier, or both are the same.</exception>
        internal SchemaMigrationDefinition RenameTable(string table, string newName)
        {
            _Operations.Add(SchemaOperation.RenameTable(table, newName));
            return this;
        }

        /// <summary>
        /// Rename a column. Its values, indexes and foreign keys stay.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Present column name.</param>
        /// <param name="newName">New column name.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier, or both are the same.</exception>
        internal SchemaMigrationDefinition RenameColumn(string table, string column, string newName)
        {
            _Operations.Add(SchemaOperation.RenameColumn(table, column, newName));
            return this;
        }

        /// <summary>
        /// Drop an index, for example to create it again under a new name after a rename.
        /// </summary>
        /// <param name="table">Table the index is on.</param>
        /// <param name="index">Index name.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        internal SchemaMigrationDefinition DropIndex(string table, string index)
        {
            _Operations.Add(SchemaOperation.DropIndex(table, index));
            return this;
        }

        /// <summary>
        /// Run application code between two schema steps, in this migration's transaction. Its name and revision are part
        /// of the migration's statements, so they are pinned with it.
        /// </summary>
        /// <param name="step">The step.</param>
        /// <returns>This definition.</returns>
        /// <exception cref="ArgumentNullException">The step is missing.</exception>
        /// <exception cref="ArgumentException">Its name is empty or spans lines, or its revision is below 1.</exception>
        internal SchemaMigrationDefinition DataStep(ISchemaDataStep step)
        {
            _Operations.Add(SchemaOperation.RunDataStep(step));
            return this;
        }

        /// <summary>
        /// Generate the migration for a provider.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <returns>The migration, with the last step's already-applied check when it has one.</returns>
        /// <exception cref="InvalidOperationException">The definition has no step.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal SchemaMigration Build(DatabaseTypeEnum provider)
        {
            if (_Operations.Count == 0) throw new InvalidOperationException("Migration " + Version + " defines no step.");
            string[] statements = _Operations.Select(o => SchemaSqlGenerator.Statement(provider, o)).ToArray();
            SchemaOperation last = _Operations[_Operations.Count - 1];
            return new SchemaMigration(Version, Description, statements)
            {
                AlreadyAppliedCheckSql = SchemaSqlGenerator.LeavesEvidence(last) ? SchemaSqlGenerator.AppliedCheck(provider, last) : null,
                Operations = _Operations.ToArray()
            };
        }

        #endregion
    }
}
