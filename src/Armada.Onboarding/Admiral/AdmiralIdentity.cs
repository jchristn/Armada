namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Who an Admiral session token belongs to.
    /// </summary>
    public class AdmiralIdentity
    {
        /// <summary>
        /// User id.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Tenant name.
        /// </summary>
        public string TenantName { get; set; } = "";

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
        /// Tenant admin (or global admin).
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Global admin.
        /// </summary>
        public bool IsAdmin { get; set; } = false;
    }
}
