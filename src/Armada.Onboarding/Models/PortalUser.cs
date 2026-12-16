namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// A tenant user as the portal shows it.
    /// </summary>
    public class PortalUser
    {
        /// <summary>
        /// User id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Email.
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
        /// Tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Active.
        /// </summary>
        public bool Active { get; set; } = false;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
