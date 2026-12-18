namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A private address or range a tenant admin lets the Admiral reach on the tenant's behalf (AG-4.3).
    /// </summary>
    public class OutboundAllowedNetwork
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// An address (<c>10.0.0.5</c>, <c>::1</c>) or a CIDR range (<c>10.1.0.0/16</c>).
        /// </summary>
        public string Network { get; set; } = "";

        /// <summary>
        /// Why it is allowed, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The admin who allowed it.
        /// </summary>
        public string AddedByUserId { get; set; } = "";

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
