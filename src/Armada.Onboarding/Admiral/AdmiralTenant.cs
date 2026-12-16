namespace Armada.Onboarding.Admiral
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Tenant as the 1.8.0 Admiral returns it, with its state.
    /// </summary>
    public class AdmiralTenant
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Active flag.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Protected.
        /// </summary>
        public bool IsProtected { get; set; } = false;

        /// <summary>
        /// State.
        /// </summary>
        public AdmiralTenantStateEnum State { get; set; } = AdmiralTenantStateEnum.Active;

        /// <summary>
        /// Reason.
        /// </summary>
        public string? StateReason { get; set; } = null;

        /// <summary>
        /// State change time.
        /// </summary>
        public DateTime? StateChangedUtc { get; set; } = null;

        /// <summary>
        /// Purge time for PendingDeletion.
        /// </summary>
        public DateTime? DeletionScheduledUtc { get; set; } = null;
    }
}
