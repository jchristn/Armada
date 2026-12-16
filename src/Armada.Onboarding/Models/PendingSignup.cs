namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A sign-up waiting for email verification or for provisioning.
    /// </summary>
    public class PendingSignup
    {
        /// <summary>
        /// Identifier (psu_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Lowercased email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// First name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// Tenant name to create.
        /// </summary>
        public string TenantName { get; set; } = "";

        /// <summary>
        /// The chosen password, encrypted at rest; cleared once provisioned.
        /// </summary>
        public string? PasswordEncrypted { get; set; } = null;

        /// <summary>
        /// Sign-up code held for this sign-up (cod_ prefix).
        /// </summary>
        public string? CodeId { get; set; } = null;

        /// <summary>
        /// Whether the code was redeemed (so a retry does not redeem it again).
        /// </summary>
        public bool CodeRedeemed { get; set; } = false;

        /// <summary>
        /// Plan the account starts on.
        /// </summary>
        public string PlanName { get; set; } = "";

        /// <summary>
        /// SHA-256 of the verification token; cleared once provisioned.
        /// </summary>
        public string? VerificationTokenHash { get; set; } = null;

        /// <summary>
        /// When the verification link expires.
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Idempotency-Key sent to the Admiral when creating the tenant.
        /// </summary>
        public string IdempotencyKey { get; set; } = "";

        /// <summary>
        /// Provisioning attempts.
        /// </summary>
        public int Attempts { get; set; } = 0;

        /// <summary>
        /// Status.
        /// </summary>
        public PendingSignupStatusEnum Status { get; set; } = PendingSignupStatusEnum.Pending;

        /// <summary>
        /// Last provisioning error.
        /// </summary>
        public string? LastError { get; set; } = null;

        /// <summary>
        /// When the email was verified.
        /// </summary>
        public DateTime? VerifiedUtc { get; set; } = null;

        /// <summary>
        /// When a worker claimed it for provisioning.
        /// </summary>
        public DateTime? ClaimUtc { get; set; } = null;

        /// <summary>
        /// Account created for it.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Client address of the sign-up.
        /// </summary>
        public string? IpAddress { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
