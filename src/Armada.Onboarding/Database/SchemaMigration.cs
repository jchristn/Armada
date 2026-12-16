namespace Armada.Onboarding.Database
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One schema migration.
    /// </summary>
    public class SchemaMigration
    {
        /// <summary>
        /// Version (ascending).
        /// </summary>
        public int Version { get; }

        /// <summary>
        /// Description.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Statements, run in one transaction.
        /// </summary>
        public IReadOnlyList<string> Statements { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="version">Version.</param>
        /// <param name="description">Description.</param>
        /// <param name="statements">Statements.</param>
        /// <exception cref="ArgumentNullException">Statements are null.</exception>
        public SchemaMigration(int version, string description, List<string> statements)
        {
            Version = version;
            Description = description ?? "";
            Statements = statements ?? throw new ArgumentNullException(nameof(statements));
        }
    }
}
