namespace Armada.Onboarding.Admiral
{
    /// <summary>
    /// Owner of a new tenant (POST /api/v1/tenants, 1.8.0).
    /// </summary>
    public class AdmiralOwnerRequest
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
        /// Password.
        /// </summary>
        public string? Password { get; set; } = null;
    }
}
