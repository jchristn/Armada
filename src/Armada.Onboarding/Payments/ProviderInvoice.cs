namespace Armada.Onboarding.Payments
{
    using System;

    /// <summary>
    /// An invoice as the payment provider reports it.
    /// </summary>
    public class ProviderInvoice
    {
        /// <summary>
        /// Provider invoice id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Provider customer id.
        /// </summary>
        public string CustomerId { get; set; } = "";

        /// <summary>
        /// Provider subscription id.
        /// </summary>
        public string? SubscriptionId { get; set; } = null;

        /// <summary>
        /// Number.
        /// </summary>
        public string? Number { get; set; } = null;

        /// <summary>
        /// Status.
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// Amount due.
        /// </summary>
        public long AmountDueCents { get; set; } = 0;

        /// <summary>
        /// Amount paid.
        /// </summary>
        public long AmountPaidCents { get; set; } = 0;

        /// <summary>
        /// Currency.
        /// </summary>
        public string Currency { get; set; } = "usd";

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Period start.
        /// </summary>
        public DateTime? PeriodStartUtc { get; set; } = null;

        /// <summary>
        /// Period end.
        /// </summary>
        public DateTime? PeriodEndUtc { get; set; } = null;

        /// <summary>
        /// PDF URL.
        /// </summary>
        public string? PdfUrl { get; set; } = null;

        /// <summary>
        /// Hosted page URL.
        /// </summary>
        public string? HostedUrl { get; set; } = null;
    }
}
