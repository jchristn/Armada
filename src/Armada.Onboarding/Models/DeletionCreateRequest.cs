namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Request deletion.
    /// </summary>
    public class DeletionCreateRequest
    {
        /// <summary>
        /// The tenant name, typed to confirm.
        /// </summary>
        public string? ConfirmTenantName { get; set; } = null;

        /// <summary>
        /// The requester's password.
        /// </summary>
        public string? Password { get; set; } = null;
    }
}
