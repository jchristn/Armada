namespace Armada.Onboarding.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An invitation to join a tenant.
    /// </summary>
    public class Invitation
    {
        /// <summary>
        /// Identifier (ivt_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account id.
        /// </summary>
        [JsonIgnore]
        public string AccountId { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        [JsonIgnore]
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Invitee email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Invitee first name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Invitee last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// Whether the invitee becomes a tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// SHA-256 of the invitation token.
        /// </summary>
        [JsonIgnore]
        public string TokenHash { get; set; } = "";

        /// <summary>
        /// Inviter email.
        /// </summary>
        public string? CreatedBy { get; set; } = null;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Expiry.
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Accept time.
        /// </summary>
        public DateTime? AcceptedUtc { get; set; } = null;

        /// <summary>
        /// Revoke time.
        /// </summary>
        [JsonIgnore]
        public DateTime? RevokedUtc { get; set; } = null;
    }
}
