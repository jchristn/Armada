namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// POST /api/v1/users/verify-password body (1.8.0, sysadmin).
    /// </summary>
    public class VerifyPasswordRequest
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Password.
        /// </summary>
        public string? Password { get; set; } = null;
    }
}
