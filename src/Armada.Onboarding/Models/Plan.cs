namespace Armada.Onboarding.Models
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A plan: price and the limits it grants.
    /// </summary>
    public class Plan
    {
        /// <summary>
        /// Unique name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Display name.
        /// </summary>
        public string? DisplayName { get; set; } = null;

        /// <summary>
        /// Description.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Monthly price in cents (0 for free).
        /// </summary>
        public long MonthlyPriceCents { get; set; } = 0;

        /// <summary>
        /// ISO currency code.
        /// </summary>
        public string Currency { get; set; } = "usd";

        /// <summary>
        /// Price id at the payment provider.
        /// </summary>
        [JsonIgnore]
        public string? ProviderPriceId { get; set; } = null;

        /// <summary>
        /// Limits granted.
        /// </summary>
        public PlanEntitlements Entitlements { get; set; } = new PlanEntitlements();

        /// <summary>
        /// Listed and selectable by customers.
        /// </summary>
        public bool Public { get; set; } = true;
    }
}
