namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Gemini CLI's <c>&lt;home&gt;/.gemini/google_accounts.json</c>: the active Google account email and earlier ones. It
    /// holds no credential. Not thread safe.
    /// </summary>
    public sealed class GeminiGoogleAccounts
    {
        /// <summary>
        /// The active account email, or null.
        /// </summary>
        [JsonPropertyName("active")]
        public string? Active { get; set; } = null;

        /// <summary>
        /// Earlier account emails.
        /// </summary>
        [JsonPropertyName("old")]
        public List<string>? Old { get; set; } = null;
    }
}
