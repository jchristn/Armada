namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Sign-up form.
    /// </summary>
    public class SignupRequest
    {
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
        /// Password (at least 8 characters).
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// Tenant (organization) name.
        /// </summary>
        public string? TenantName { get; set; } = null;

        /// <summary>
        /// Sign-up code.
        /// </summary>
        public string? Code { get; set; } = null;
    }
}
