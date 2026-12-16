namespace Armada.Onboarding.Email
{
    /// <summary>
    /// A plain-text email.
    /// </summary>
    public class EmailMessage
    {
        /// <summary>
        /// Recipient address.
        /// </summary>
        public string To { get; set; } = "";

        /// <summary>
        /// Subject.
        /// </summary>
        public string Subject { get; set; } = "";

        /// <summary>
        /// Plain-text body.
        /// </summary>
        public string Body { get; set; } = "";

        /// <summary>
        /// Template name (for logs and tests), for example signup-verify.
        /// </summary>
        public string Template { get; set; } = "";
    }
}
