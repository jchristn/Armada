namespace Armada.Core.Database
{
    /// <summary>
    /// Represents a versioned database schema migration.
    /// </summary>
    public class SchemaMigration
    {
        #region Public-Members

        /// <summary>
        /// Schema version number. Must be sequential starting from 1.
        /// </summary>
        public int Version { get; }

        /// <summary>
        /// Human-readable description of what this migration does.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// SQL statements to execute for this migration.
        /// </summary>
        public IReadOnlyList<string> Statements { get; }

        /// <summary>
        /// Optional scalar query that detects whether the schema already contains this migration's change. When it
        /// returns a non-zero number the statements are skipped (the version is still recorded). Set it on
        /// migrations whose statements are not naturally re-runnable (for example a SQLite table rebuild), so that
        /// re-applying the migration, after a partial failure or during verification, cannot damage the schema.
        /// Null (the default) means the statements always run.
        /// </summary>
        public string? AlreadyAppliedCheckSql { get; set; } = null;

        /// <summary>
        /// Steps the statements were generated from, one per statement in the same order. Empty for a migration written
        /// by hand. <see cref="SchemaStepRunner"/> uses it for the steps that one fixed statement cannot express.
        /// </summary>
        internal IReadOnlyList<SchemaOperation> Operations { get; init; } = Array.Empty<SchemaOperation>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Create a schema migration.
        /// </summary>
        /// <param name="version">Version number (must be >= 1).</param>
        /// <param name="description">Description of the migration.</param>
        /// <param name="statements">SQL statements to execute.</param>
        public SchemaMigration(int version, string description, params string[] statements)
        {
            if (version < 1) throw new ArgumentOutOfRangeException(nameof(version), "Version must be >= 1");
            if (string.IsNullOrEmpty(description)) throw new ArgumentNullException(nameof(description));
            if (statements == null || statements.Length == 0) throw new ArgumentException("At least one SQL statement is required", nameof(statements));

            Version = version;
            Description = description;
            Statements = statements;
        }

        #endregion
    }
}
