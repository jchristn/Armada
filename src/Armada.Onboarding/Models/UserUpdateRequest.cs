namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Tenant admin change to a user.
    /// </summary>
    public class UserUpdateRequest
    {
        /// <summary>
        /// Active.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Tenant admin.
        /// </summary>
        public bool? IsTenantAdmin { get; set; } = null;
    }
}
