namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Invite a user.
    /// </summary>
    public class InvitationCreateRequest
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
        /// Tenant admin.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;
    }
}
