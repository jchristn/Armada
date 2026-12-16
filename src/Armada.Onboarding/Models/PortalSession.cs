namespace Armada.Onboarding.Models
{
    using System;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// A portal session. The cookie carries a random token; only its SHA-256 is stored.
    /// </summary>
    public class PortalSession
    {
        /// <summary>
        /// Identifier (ses_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// SHA-256 of the cookie token.
        /// </summary>
        public string TokenHash { get; set; } = "";

        /// <summary>
        /// User or staff.
        /// </summary>
        public SessionKindEnum Kind { get; set; } = SessionKindEnum.User;

        /// <summary>
        /// Admiral user id.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string? TenantName { get; set; } = null;

        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// First name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// Tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Account id.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Admiral id.
        /// </summary>
        public string? AdmiralId { get; set; } = null;

        /// <summary>
        /// The Admiral session token for user-scoped calls, encrypted; never sent to the browser.
        /// </summary>
        public string? AdmiralTokenEncrypted { get; set; } = null;

        /// <summary>
        /// Signed in while the tenant is not active: no Admiral token, billing, data and support only.
        /// </summary>
        public bool Restricted { get; set; } = false;

        /// <summary>
        /// Why the tenant is suspended or pending deletion, as the Admiral reported at sign-in (restricted sessions).
        /// </summary>
        public string? StateReason { get; set; } = null;

        /// <summary>
        /// Staff user id.
        /// </summary>
        public string? StaffUserId { get; set; } = null;

        /// <summary>
        /// CSRF token.
        /// </summary>
        public string CsrfToken { get; set; } = "";

        /// <summary>
        /// Client address at sign-in.
        /// </summary>
        public string? IpAddress { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last use.
        /// </summary>
        public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Expiry (sliding).
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;
    }
}
