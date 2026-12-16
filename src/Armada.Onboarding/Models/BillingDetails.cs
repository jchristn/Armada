namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Billing address and tax id.
    /// </summary>
    public class BillingDetails
    {
        /// <summary>
        /// Name.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Billing email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Address line 1.
        /// </summary>
        public string? Line1 { get; set; } = null;

        /// <summary>
        /// Address line 2.
        /// </summary>
        public string? Line2 { get; set; } = null;

        /// <summary>
        /// City.
        /// </summary>
        public string? City { get; set; } = null;

        /// <summary>
        /// State or region.
        /// </summary>
        public string? State { get; set; } = null;

        /// <summary>
        /// Postal code.
        /// </summary>
        public string? PostalCode { get; set; } = null;

        /// <summary>
        /// Country (ISO code).
        /// </summary>
        public string? Country { get; set; } = null;

        /// <summary>
        /// Tax id.
        /// </summary>
        public string? TaxId { get; set; } = null;
    }
}
