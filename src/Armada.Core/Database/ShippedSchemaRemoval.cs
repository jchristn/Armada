namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A removal that a numbered migration of an earlier release made, before removals moved to the closing phase (AG-1.4).
    /// </summary>
    internal sealed class ShippedSchemaRemoval
    {
        /// <summary>
        /// Migration that made the removal.
        /// </summary>
        internal int Version { get; }

        /// <summary>
        /// Provider whose migration made it, or null for both.
        /// </summary>
        internal DatabaseTypeEnum? Provider { get; }

        /// <summary>
        /// What was removed, in the form every removal is declared in.
        /// </summary>
        internal SchemaRemoval Removal { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="version">Migration that made the removal.</param>
        /// <param name="provider">Provider whose migration made it, or null for both.</param>
        /// <param name="removal">What was removed.</param>
        /// <exception cref="ArgumentNullException">The removal is missing.</exception>
        internal ShippedSchemaRemoval(int version, DatabaseTypeEnum? provider, SchemaRemoval removal)
        {
            Version = version;
            Provider = provider;
            Removal = removal ?? throw new ArgumentNullException(nameof(removal));
        }
    }
}
