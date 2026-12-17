namespace Armada.Core.Database
{
    /// <summary>
    /// A persona name on the rows of one table and tenant, and how many rows carry it.
    /// </summary>
    internal sealed class LegacyNameUse
    {
        /// <summary>
        /// Tenant of the rows, or null.
        /// </summary>
        internal string? TenantId { get; init; } = null;

        /// <summary>
        /// Persona name as stored.
        /// </summary>
        internal string Name { get; init; } = "";

        /// <summary>
        /// How many rows.
        /// </summary>
        internal long Rows { get; init; } = 0;
    }
}
