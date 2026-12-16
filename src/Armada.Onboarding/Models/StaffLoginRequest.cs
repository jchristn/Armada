namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Staff sign-in.
    /// </summary>
    public class StaffLoginRequest
    {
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
