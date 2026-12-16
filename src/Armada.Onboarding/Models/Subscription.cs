namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// An account's subscription.
    /// </summary>
    public class Subscription
    {
        /// <summary>
        /// Identifier (sub_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account id.
        /// </summary>
        public string AccountId { get; set; } = "";

        /// <summary>
        /// Plan.
        /// </summary>
        public string PlanName { get; set; } = "";

        /// <summary>
        /// Customer id at the payment provider.
        /// </summary>
        public string? ProviderCustomerId { get; set; } = null;

        /// <summary>
        /// Subscription id at the payment provider (null for free or granted plans).
        /// </summary>
        public string? ProviderSubscriptionId { get; set; } = null;

        /// <summary>
        /// Status.
        /// </summary>
        public SubscriptionStatusEnum Status { get; set; } = SubscriptionStatusEnum.Active;

        /// <summary>
        /// End of the current period.
        /// </summary>
        public DateTime? CurrentPeriodEndUtc { get; set; } = null;

        /// <summary>
        /// Whether it ends at the end of the period.
        /// </summary>
        public bool CancelAtPeriodEnd { get; set; } = false;

        /// <summary>
        /// When it became past due.
        /// </summary>
        public DateTime? PastDueSinceUtc { get; set; } = null;

        /// <summary>
        /// When the last payment reminder was sent.
        /// </summary>
        public DateTime? LastReminderUtc { get; set; } = null;

        /// <summary>
        /// Provider time of the newest event applied (older events are ignored).
        /// </summary>
        public DateTime? ProviderUpdatedUtc { get; set; } = null;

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
