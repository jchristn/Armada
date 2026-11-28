namespace Armada.Runtimes.Logins
{
    /// <summary>
    /// The freshest saved Claude Code login of a directory, read from its scoped Keychain item or its
    /// <c>.credentials.json</c>. Holds secrets: never log it or send it off the host. Not thread safe.
    /// </summary>
    public class ClaudeStoredLogin
    {
        /// <summary>
        /// The raw saved document, exactly as stored.
        /// </summary>
        public string Text { get; set; } = "";

        /// <summary>
        /// The parsed document.
        /// </summary>
        public ClaudeCredentialDocument Document { get; set; } = new ClaudeCredentialDocument();

        /// <summary>
        /// Access-token expiry in Unix milliseconds (0 when the document records none), or null when the login cannot sign
        /// in (no access or refresh token).
        /// </summary>
        public long? Freshness { get; set; } = null;

        /// <summary>
        /// Whether the document came from the Keychain item rather than the file.
        /// </summary>
        public bool FromKeychain { get; set; } = false;
    }
}
