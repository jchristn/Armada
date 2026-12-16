namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// An onboarding account: one tenant on one Admiral.
    /// </summary>
    public class Account
    {
        /// <summary>
        /// Identifier (acc_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Admiral tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string TenantName { get; set; } = "";

        /// <summary>
        /// Admiral the tenant lives on (adm_ prefix).
        /// </summary>
        public string AdmiralId { get; set; } = "";

        /// <summary>
        /// Admiral user id of the owner.
        /// </summary>
        public string? OwnerUserId { get; set; } = null;

        /// <summary>
        /// Owner email.
        /// </summary>
        public string OwnerEmail { get; set; } = "";

        /// <summary>
        /// Current plan.
        /// </summary>
        public string PlanName { get; set; } = "";

        /// <summary>
        /// Account state.
        /// </summary>
        public AccountStateEnum State { get; set; } = AccountStateEnum.Active;

        /// <summary>
        /// Why the state was last changed.
        /// </summary>
        public string? StateReason { get; set; } = null;

        /// <summary>
        /// Suspended by staff: billing events do not make the account active again until staff do.
        /// </summary>
        public bool StaffHold { get; set; } = false;

        /// <summary>
        /// Subscription status (filled for API responses).
        /// </summary>
        public SubscriptionStatusEnum? SubscriptionStatus { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
