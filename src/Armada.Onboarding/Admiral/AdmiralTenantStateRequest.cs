namespace Armada.Onboarding.Admiral
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// PUT /api/v1/tenants/{id}/state body.
    /// </summary>
    public class AdmiralTenantStateRequest
    {
        /// <summary>
        /// State.
        /// </summary>
        public AdmiralTenantStateEnum State { get; set; } = AdmiralTenantStateEnum.Active;

        /// <summary>
        /// Reason.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// Required for PendingDeletion.
        /// </summary>
        public DateTime? DeletionScheduledUtc { get; set; } = null;
    }
}
