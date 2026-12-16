namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Full user body for PUT /api/v1/users/{id} or POST /api/v1/users (the Admiral replaces every field).
    /// </summary>
    public class AdmiralUserUpdate
    {
        /// <summary>
        /// Tenant id (create only).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Email.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// New password, or null to keep.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// Current password (own password change).
        /// </summary>
        public string? CurrentPassword { get; set; } = null;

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
        /// Active.
        /// </summary>
        public bool Active { get; set; } = true;
    }
}
