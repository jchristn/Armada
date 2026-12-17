namespace Armada.Onboarding.Admiral
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// POST /api/v1/users/verify-password result (2.0.0): checks the password whatever the tenant state.
    /// </summary>
    public class VerifyPasswordResult
    {
        /// <summary>
        /// Whether the password is right for an active user.
        /// </summary>
        public bool Valid { get; set; } = false;

        /// <summary>
        /// User id.
        /// </summary>
        public string? UserId { get; set; } = null;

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
        /// Tenant state.
        /// </summary>
        public AdmiralTenantStateEnum? TenantState { get; set; } = null;

        /// <summary>
        /// Tenant active flag.
        /// </summary>
        public bool TenantActive { get; set; } = false;
    }
}
