namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A request carrying only a token.
    /// </summary>
    public class TokenRequest
    {
        /// <summary>
        /// Token from an email link.
        /// </summary>
        public string? Token { get; set; } = null;
    }
}
