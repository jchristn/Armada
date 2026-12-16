namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Mirror of a provider invoice for the billing history page.
    /// </summary>
    public class Invoice
    {
        /// <summary>
        /// Identifier (inv_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account id.
        /// </summary>
        [JsonIgnore]
        public string AccountId { get; set; } = "";

        /// <summary>
        /// Invoice id at the provider.
        /// </summary>
        [JsonIgnore]
        public string ProviderInvoiceId { get; set; } = "";

        /// <summary>
        /// Invoice number.
        /// </summary>
        public string? Number { get; set; } = null;

        /// <summary>
        /// Provider status (draft, open, paid, uncollectible, void).
        /// </summary>
        public string Status { get; set; } = "";

        /// <summary>
        /// Amount due in cents.
        /// </summary>
        public long AmountDueCents { get; set; } = 0;

        /// <summary>
        /// Amount paid in cents.
        /// </summary>
        public long AmountPaidCents { get; set; } = 0;

        /// <summary>
        /// Currency.
        /// </summary>
        public string Currency { get; set; } = "usd";

        /// <summary>
        /// Creation time at the provider.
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
        /// PDF download URL.
        /// </summary>
        public string? PdfUrl { get; set; } = null;

        /// <summary>
        /// Hosted invoice page URL.
        /// </summary>
        public string? HostedUrl { get; set; } = null;

        /// <summary>
        /// Provider time of the newest update applied.
        /// </summary>
        [JsonIgnore]
        public DateTime? ProviderUpdatedUtc { get; set; } = null;
    }
}
