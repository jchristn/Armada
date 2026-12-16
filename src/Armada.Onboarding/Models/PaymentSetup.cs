namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Data for the provider's hosted card fields.
    /// </summary>
    public class PaymentSetup
    {
        /// <summary>
        /// SetupIntent client secret.
        /// </summary>
        public string ClientSecret { get; set; } = "";

        /// <summary>
        /// Publishable key.
        /// </summary>
        public string? PublishableKey { get; set; } = null;
    }
}
