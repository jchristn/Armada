namespace Armada.Onboarding.Models
{
    /// <summary>
    /// A new portal session and the cookie token that identifies it (the token is never stored).
    /// </summary>
    public class SessionIssue
    {
        /// <summary>
        /// Cookie token.
        /// </summary>
        public string Token { get; set; } = "";

        /// <summary>
        /// Session.
        /// </summary>
        public PortalSession Session { get; set; } = new PortalSession();
    }
}
