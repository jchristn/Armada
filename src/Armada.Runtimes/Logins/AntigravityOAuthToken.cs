namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The <c>token</c> object of Antigravity's <c>antigravity-oauth-token</c> file, read only to check an import's shape.
    /// Values are secrets: never log them or copy them into a result. Not thread safe.
    /// </summary>
    public sealed class AntigravityOAuthToken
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
