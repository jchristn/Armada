namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// A user the service has seen sign in to, or join, an account's tenant (email to tenant and user map).
    /// </summary>
    public class AccountUser
    {
        /// <summary>
        /// Lowercased email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Admiral user id.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Account id, when the tenant has one.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// Last sign-in or update.
        /// </summary>
        public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;
    }
}
