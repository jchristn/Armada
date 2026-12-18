namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One secret that a tenant admin lets a personal token reveal (AG-4.2).
    /// </summary>
    public class SecretRevealScope
    {
        /// <summary>
        /// The personal token.
        /// </summary>
        public string CredentialId { get; set; } = "";

        /// <summary>
        /// The secret.
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// Tenant of both.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The admin who set the scope.
        /// </summary>
        public string ScopedByUserId { get; set; } = "";

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime ScopedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the token last revealed the secret, in UTC, or null.
        /// </summary>
        public DateTime? LastRevealedUtc { get; set; } = null;

        /// <summary>
        /// True when the admin who set it is no longer an admin of the tenant. The token reveals nothing through a suspended
        /// scope until another admin confirms it by setting the scope again. Filled when read.
        /// </summary>
        public bool Suspended { get; set; } = false;
    }
}
