namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A sign-up code. Only the SHA-256 of the code is stored.
    /// </summary>
    public class SignupCode
    {
        /// <summary>
        /// Identifier (cod_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// SHA-256 (hex) of the normalized code.
        /// </summary>
        [JsonIgnore]
        public string CodeHash { get; set; } = "";

        /// <summary>
        /// Label for staff.
        /// </summary>
        public string? Label { get; set; } = null;

        /// <summary>
        /// Plan the code grants, or null for the default plan.
        /// </summary>
        public string? PlanName { get; set; } = null;

        /// <summary>
        /// Uses allowed, or null for unlimited.
        /// </summary>
        public int? MaxUses { get; set; } = null;

        /// <summary>
        /// Uses so far.
        /// </summary>
        public int Uses { get; set; } = 0;

        /// <summary>
        /// Expiry, or null for none.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether the code can be used.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Staff email that created it.
        /// </summary>
        public string? CreatedBy { get; set; } = null;
    }
}
