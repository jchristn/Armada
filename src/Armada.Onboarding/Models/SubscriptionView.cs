namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Subscription page data.
    /// </summary>
    public class SubscriptionView
    {
        /// <summary>
        /// Plan.
        /// </summary>
        public string PlanName { get; set; } = "";

        /// <summary>
        /// Status.
        /// </summary>
        public SubscriptionStatusEnum Status { get; set; } = SubscriptionStatusEnum.Active;

        /// <summary>
        /// Period end.
        /// </summary>
        public DateTime? CurrentPeriodEndUtc { get; set; } = null;

        /// <summary>
        /// Ends at period end.
        /// </summary>
        public bool CancelAtPeriodEnd { get; set; } = false;

        /// <summary>
        /// Limits.
        /// </summary>
        public PlanEntitlements Entitlements { get; set; } = new PlanEntitlements();

        /// <summary>
        /// Usage from the Admiral, when reachable.
        /// </summary>
        public TenantUsage? Usage { get; set; } = null;

        /// <summary>
        /// Past due and in the grace period.
        /// </summary>
        public bool PaymentWarning { get; set; } = false;

        /// <summary>
        /// When a past-due account is suspended.
        /// </summary>
        public DateTime? GraceEndsUtc { get; set; } = null;
    }
}
