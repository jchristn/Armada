namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Email change.
    /// </summary>
    public class EmailChangeRequest
    {
        /// <summary>
        /// New email.
        /// </summary>
        public string? NewEmail { get; set; } = null;

        /// <summary>
        /// Current password.
        /// </summary>
        public string? Password { get; set; } = null;
    }
}
