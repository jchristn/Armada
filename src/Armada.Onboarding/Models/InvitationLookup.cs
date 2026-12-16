namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// What an invitation link is for.
    /// </summary>
    public class InvitationLookup
    {
        /// <summary>
        /// Invitee email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string TenantName { get; set; } = "";

        /// <summary>
        /// Expiry.
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;
    }
}
