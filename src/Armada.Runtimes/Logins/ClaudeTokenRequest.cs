namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Body of Claude Code's OAuth refresh request (JSON, as Claude Code 2.1.332 sends it). Holds a secret: never log it.
    /// </summary>
    public class ClaudeTokenRequest
    {
        /// <summary>Grant type; always <c>refresh_token</c>.</summary>
        [JsonPropertyName("grant_type")]
        public string GrantType { get; set; } = "refresh_token";

        /// <summary>The saved refresh token.</summary>
        [JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = "";

        /// <summary>OAuth client the login was issued to.</summary>
        [JsonPropertyName("client_id")]
        public string ClientId { get; set; } = "";

        /// <summary>Space-separated scopes the login holds, or null to let the server keep the granted scopes.</summary>
        [JsonPropertyName("scope")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Scope { get; set; } = null;
    }
}
