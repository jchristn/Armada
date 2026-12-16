namespace Armada.Onboarding.Models
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Public configuration for the portal.
    /// </summary>
    public class PortalConfig
    {
        /// <summary>
        /// Sign-up mode.
        /// </summary>
        public SignupModeEnum SignupMode { get; set; } = SignupModeEnum.CodeRequired;

        /// <summary>
        /// Whether billing is enabled.
        /// </summary>
        public bool BillingEnabled { get; set; } = false;

        /// <summary>
        /// Payment provider publishable key.
        /// </summary>
        public string? PaymentPublishableKey { get; set; } = null;

        /// <summary>
        /// App Store link.
        /// </summary>
        public string? AppStoreUrl { get; set; } = null;

        /// <summary>
        /// Google Play link.
        /// </summary>
        public string? PlayStoreUrl { get; set; } = null;

        /// <summary>
        /// Support address.
        /// </summary>
        public string? SupportEmail { get; set; } = null;

        /// <summary>
        /// Admiral URL for new sign-ups.
        /// </summary>
        public string? DefaultAdmiralUrl { get; set; } = null;

        /// <summary>
        /// GitHub releases page.
        /// </summary>
        public string? ReleasesUrl { get; set; } = null;

        /// <summary>
        /// Deletion grace period in days.
        /// </summary>
        public int DeletionGraceDays { get; set; } = 14;
    }
}
