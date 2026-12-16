namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A request carrying only an email.
    /// </summary>
    public class EmailRequest
    {
        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;
    }
}
