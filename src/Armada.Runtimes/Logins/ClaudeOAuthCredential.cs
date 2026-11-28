namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The <c>claudeAiOauth</c> object of a saved Claude Code login (<c>.credentials.json</c> or the Keychain item). Holds
    /// secrets: never log, serialize into a result, or send it off the host. Fields Armada does not know are kept in
    /// <see cref="Extra"/> so a rewrite preserves them. Not thread safe.
    /// </summary>
    public class ClaudeOAuthCredential
    {
        /// <summary>OAuth access token, or null.</summary>
        [JsonPropertyName("accessToken")]
        public string? AccessToken { get; set; } = null;

        /// <summary>OAuth refresh token, or null.</summary>
        [JsonPropertyName("refreshToken")]
        public string? RefreshToken { get; set; } = null;

        /// <summary>Access-token expiry in Unix milliseconds, or null when not recorded.</summary>
        [JsonPropertyName("expiresAt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? ExpiresAt { get; set; } = null;

        /// <summary>Refresh-token expiry in Unix milliseconds, or null when not recorded.</summary>
        [JsonPropertyName("refreshTokenExpiresAt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? RefreshTokenExpiresAt { get; set; } = null;

        /// <summary>Granted scopes, or null.</summary>
        [JsonPropertyName("scopes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Scopes { get; set; } = null;

        /// <summary>OAuth client the login was issued to, or null for Claude Code's default client.</summary>
        [JsonPropertyName("clientId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ClientId { get; set; } = null;

        /// <summary>Subscription type (for example max or pro), or null.</summary>
        [JsonPropertyName("subscriptionType")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? SubscriptionType { get; set; } = null;

        /// <summary>Rate limit tier, or null.</summary>
        [JsonPropertyName("rateLimitTier")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RateLimitTier { get; set; } = null;

        /// <summary>Fields this version does not model, preserved verbatim on rewrite.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extra { get; set; } = null;
    }
}
