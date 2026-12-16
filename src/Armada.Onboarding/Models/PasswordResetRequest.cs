namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Password reset.
    /// </summary>
    public class PasswordResetRequest
    {
        /// <summary>
        /// Token from the email.
        /// </summary>
        public string? Token { get; set; } = null;

        /// <summary>
        /// New password.
        /// </summary>
        public string? NewPassword { get; set; } = null;
    }
}
