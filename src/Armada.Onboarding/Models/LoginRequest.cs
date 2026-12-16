namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Sign-in.
    /// </summary>
    public class LoginRequest
    {
        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Password.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// Tenant, when the email is in several.
        /// </summary>
        public string? TenantId { get; set; } = null;
    }
}
