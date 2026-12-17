namespace Armada.Core.Database
{
    /// <summary>
    /// What the upgrade to 2.0 does with the configDirectory option of one captain (AG-1.5).
    /// </summary>
    internal sealed class MuxDirectoryBinding
    {
        /// <summary>
        /// Id of the captain.
        /// </summary>
        internal string CaptainId { get; init; } = "";

        /// <summary>
        /// Tenant of the captain, or null.
        /// </summary>
        internal string? TenantId { get; init; } = null;

        /// <summary>
        /// Harbor the directory is on, or null for the Admiral's own host.
        /// </summary>
        internal string? HarborId { get; init; } = null;

        /// <summary>
        /// Directory the captain is to have a login for, or null when it keeps the login it has.
        /// </summary>
        internal string? Directory { get; init; } = null;

        /// <summary>
        /// The captain's options without the directory.
        /// </summary>
        internal string OptionsJson { get; init; } = "";
    }
}
