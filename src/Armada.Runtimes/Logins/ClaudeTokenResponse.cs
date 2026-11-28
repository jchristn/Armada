namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Claude Code's OAuth token endpoint answer: a success carries the new tokens, a failure carries <see cref="Error"/>.
    /// Holds secrets: never log it.
    /// </summary>
    public class ClaudeTokenResponse
    {
        /// <summary>New access token, or null.</summary>
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; set; } = null;

        /// <summary>Rotated refresh token, or null when the server keeps the existing one.</summary>
        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; set; } = null;

        /// <summary>Access-token lifetime in seconds, or null.</summary>
        [JsonPropertyName("expires_in")]
        public long? ExpiresIn { get; set; } = null;

        /// <summary>Refresh-token lifetime in seconds, or null.</summary>
        [JsonPropertyName("refresh_token_expires_in")]
        public long? RefreshTokenExpiresIn { get; set; } = null;

        /// <summary>Granted scopes, space separated, or null.</summary>
        [JsonPropertyName("scope")]
        public string? Scope { get; set; } = null;

        /// <summary>OAuth error code (for example <c>invalid_grant</c>), or null on success.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;
    }
}
