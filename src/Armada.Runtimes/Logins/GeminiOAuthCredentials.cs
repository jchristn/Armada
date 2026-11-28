namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Gemini CLI's <c>.gemini/oauth_creds.json</c>, read only to check an import's shape (a refresh token, optionally an
    /// access token). Values are secrets: never log them or copy them into a result. Not thread safe.
    /// </summary>
    public sealed class GeminiOAuthCredentials
    {
        /// <summary>
        /// Access token.
        /// </summary>
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; } = null;

        /// <summary>
        /// Refresh token.
        /// </summary>
        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; } = null;
    }
}
