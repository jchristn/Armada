namespace Armada.Onboarding.Admiral
{
    using System;

    /// <summary>
    /// A user as the Admiral returns it (redacted).
    /// </summary>
    public class AdmiralUser
    {
        /// <summary>
        /// User id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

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
        /// Global admin.
        /// </summary>
        public bool IsAdmin { get; set; } = false;

        /// <summary>
        /// Tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Protected.
        /// </summary>
        public bool IsProtected { get; set; } = false;

        /// <summary>
        /// Active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
