namespace Armada.Core.Services.Containment
{
    using Armada.Core.Models;

    /// <summary>
    /// A connected Harbor and the account it reported.
    /// </summary>
    public sealed class ContainmentHarbor
    {
        /// <summary>
        /// Harbor (hbr_).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant of the Harbor, or null.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Name of the Harbor.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Where it runs, or null when the Harbor does not say (it is older than 2.0.0's containment levels).
        /// </summary>
        public HostIdentity? Host { get; set; } = null;
    }
}
