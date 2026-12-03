namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// A numbered migration defined once for every provider (R17-7.1): an ordered list of steps (add column, create
    /// table, create index) that <see cref="SchemaSqlGenerator"/> turns into SQLite or PostgreSQL SQL. The
    /// already-applied check is the last step's: when it exists, every earlier step of the migration ran. Migrations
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
        /// Generate the migration for a provider.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <returns>The migration, with the last step's already-applied check.</returns>
        /// <exception cref="InvalidOperationException">The definition has no step.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Unknown provider.</exception>
        internal SchemaMigration Build(DatabaseTypeEnum provider)
        {
            if (_Operations.Count == 0) throw new InvalidOperationException("Migration " + Version + " defines no step.");
            string[] statements = _Operations.Select(o => SchemaSqlGenerator.Statement(provider, o)).ToArray();
            return new SchemaMigration(Version, Description, statements)
            {
                AlreadyAppliedCheckSql = SchemaSqlGenerator.AppliedCheck(provider, _Operations[_Operations.Count - 1])
            };
        }

        #endregion
    }
}
