namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Password change.
    /// </summary>
    public class PasswordChangeBody
    {
        /// <summary>
        /// Current password.
        /// </summary>
        public string? CurrentPassword { get; set; } = null;

        /// <summary>
        /// New password.
        /// </summary>
        public string? NewPassword { get; set; } = null;
    }
}
