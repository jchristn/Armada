namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A tenant and its entitlements as <see cref="TenantAdmission"/> last read them (1.8.0).
    /// </summary>
    internal sealed class CachedTenant
    {
        internal TenantMetadata? Tenant { get; set; } = null;

        internal TenantEntitlements? Entitlements { get; set; } = null;

        internal DateTime ReadUtc { get; set; } = DateTime.UtcNow;
    }
}
