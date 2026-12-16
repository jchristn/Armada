namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// Create a sign-up code.
    /// </summary>
    public class CodeCreateRequest
    {
        /// <summary>
        /// Label.
        /// </summary>
        public string? Label { get; set; } = null;

        /// <summary>
        /// Plan.
        /// </summary>
        public string? PlanName { get; set; } = null;

        /// <summary>
        /// Uses allowed, or null for unlimited.
        /// </summary>
        public int? MaxUses { get; set; } = null;

        /// <summary>
        /// Expiry.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;
    }
}
