namespace Armada.Onboarding.Payments
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A verified provider webhook event, normalized.
    /// </summary>
    public class PaymentEvent
    {
        /// <summary>
        /// Provider event id (idempotency key).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Provider event type, for example customer.subscription.updated.
        /// </summary>
        public string Type { get; set; } = "";

        /// <summary>
        /// What the service does with it.
        /// </summary>
        public PaymentEventKindEnum Kind { get; set; } = PaymentEventKindEnum.Ignored;

        /// <summary>
        /// Provider time of the event (orders out-of-order deliveries).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Subscription for subscription events.
        /// </summary>
        public ProviderSubscription? Subscription { get; set; } = null;

        /// <summary>
        /// Invoice for invoice events.
        /// </summary>
        public ProviderInvoice? Invoice { get; set; } = null;
    }
}
