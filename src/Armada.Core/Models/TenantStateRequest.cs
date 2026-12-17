namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Body of PUT /api/v1/tenants/{id}/state (2.0.0).
    /// </summary>
    public class TenantStateRequest
    {
        /// <summary>The new state.</summary>
        public TenantStateEnum State { get; set; } = TenantStateEnum.Active;

        /// <summary>Why, up to 1024 characters.</summary>
        public string? Reason { get; set; } = null;

        /// <summary>When to purge; required for PendingDeletion, ignored otherwise.</summary>
        public DateTime? DeletionScheduledUtc { get; set; } = null;
    }
}
