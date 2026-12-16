namespace Armada.Onboarding.Payments
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A subscription as the payment provider reports it.
    /// </summary>
    public class ProviderSubscription
    {
        /// <summary>
        /// Provider subscription id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Provider customer id.
        /// </summary>
        public string CustomerId { get; set; } = "";

        /// <summary>
        /// Price id of the first item.
        /// </summary>
        public string? PriceId { get; set; } = null;

        /// <summary>
        /// Status mapped to the onboarding statuses.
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
        /// Account id from the subscription metadata, when set.
        /// </summary>
        public string? AccountId { get; set; } = null;
    }
}
