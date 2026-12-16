namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Sign-up code check.
    /// </summary>
    public class CodeCheckRequest
    {
        /// <summary>
        /// The code.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// Optional email, counted for rate limiting.
        /// </summary>
        public string? Email { get; set; } = null;
    }
}
