namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A single-use token for a password reset or an email change. Only its SHA-256 is stored.
    /// </summary>
    public class OneTimeToken
    {
        /// <summary>
        /// Identifier (tok_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Purpose.
        /// </summary>
        public OneTimeTokenPurposeEnum Purpose { get; set; } = OneTimeTokenPurposeEnum.PasswordReset;

        /// <summary>
        /// SHA-256 of the token.
        /// </summary>
        public string TokenHash { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Admiral user id.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Email of the user when issued.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// New email (email change).
        /// </summary>
        public string? NewEmail { get; set; } = null;

        /// <summary>
        /// Expiry.
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was used.
        /// </summary>
        public DateTime? UsedUtc { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
