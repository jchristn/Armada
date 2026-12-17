namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// What a driver does to a schema beyond its own migration list (AG-1.4): the removals of its closing phase, and
    /// further migrations. Armada always runs <see cref="Shipped"/>; tests give a driver a plan of their own to prove data
    /// steps and the closing phase without touching the shipped lists. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaPlan
    {
        /// <summary>
        /// The plan every Armada process runs: <see cref="SchemaRemovals.All"/> and no further migration.
        /// </summary>
        internal static readonly SchemaPlan Shipped = new SchemaPlan(SchemaRemovals.All);

        /// <summary>
        /// What the closing phase drops, in order.
        /// </summary>
        internal IReadOnlyList<SchemaRemoval> Removals { get; }

        /// <summary>
        /// Migrations that run after the driver's own.
        /// </summary>
        internal IReadOnlyList<SchemaMigrationDefinition> FurtherMigrations { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="removals">What the closing phase drops, in order.</param>
        /// <param name="furtherMigrations">Migrations that run after the driver's own, in order.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal SchemaPlan(IReadOnlyList<SchemaRemoval> removals, params SchemaMigrationDefinition[] furtherMigrations)
        {
            Removals = removals ?? throw new ArgumentNullException(nameof(removals));
            FurtherMigrations = furtherMigrations ?? throw new ArgumentNullException(nameof(furtherMigrations));
        }

        /// <summary>
        /// The driver's migrations followed by the further ones.
        /// </summary>
        /// <param name="provider">Database provider.</param>
        /// <param name="migrations">The driver's own migrations; the list is extended and returned.</param>
        /// <returns>The migrations to apply, in order.</returns>
        /// <exception cref="ArgumentNullException">The list is missing.</exception>
        internal List<SchemaMigration> Extend(DatabaseTypeEnum provider, List<SchemaMigration> migrations)
        {
            ArgumentNullException.ThrowIfNull(migrations);
            migrations.AddRange(FurtherMigrations.Select(d => d.Build(provider)));
            return migrations;
        }
    }
}
