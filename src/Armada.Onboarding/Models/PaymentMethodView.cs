namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A saved card.
    /// </summary>
    public class PaymentMethodView
    {
        /// <summary>
        /// Provider payment method id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Card brand.
        /// </summary>
        public string? Brand { get; set; } = null;

        /// <summary>
        /// Last four digits.
        /// </summary>
        public string? Last4 { get; set; } = null;

        /// <summary>
        /// Expiry month.
        /// </summary>
        public long ExpMonth { get; set; } = 0;

        /// <summary>
        /// Expiry year.
        /// </summary>
        public long ExpYear { get; set; } = 0;

        /// <summary>
        /// Default for invoices.
        /// </summary>
        public bool IsDefault { get; set; } = false;
    }
}
