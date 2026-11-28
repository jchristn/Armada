namespace Armada.Runtimes.Logins
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The JSON <c>claude auth status</c> prints (Claude Code 2.1.332: <c>loggedIn</c>, <c>authMethod</c>,
    /// <c>apiProvider</c>, <c>configDirectory</c>, <c>loginExpiresAt</c>; a signed-in account adds its email, organization
    /// and subscription type). Only identity fields are read; the CLI prints no token here. Not thread safe.
    /// </summary>
    public sealed class ClaudeAuthStatus
    {
        /// <summary>
        /// Whether the CLI considers the directory signed in.
        /// </summary>
        [JsonPropertyName("loggedIn")]
        public bool? LoggedIn { get; set; } = null;

        /// <summary>
        /// How the CLI authenticates (<c>none</c> when signed out; for example <c>claude.ai</c> or an API key).
        /// </summary>
        [JsonPropertyName("authMethod")]
        public string? AuthMethod { get; set; } = null;

        /// <summary>
        /// API provider (for example <c>firstParty</c>).
        /// </summary>
        [JsonPropertyName("apiProvider")]
        public string? ApiProvider { get; set; } = null;

        /// <summary>
        /// Account email.
        /// </summary>
        [JsonPropertyName("email")]
        public string? Email { get; set; } = null;

        /// <summary>
        /// Organization name.
        /// </summary>
        [JsonPropertyName("orgName")]
        public string? OrgName { get; set; } = null;

        /// <summary>
        /// Subscription type (for example a plan tier).
        /// </summary>
        [JsonPropertyName("subscriptionType")]
        public string? SubscriptionType { get; set; } = null;

        /// <summary>
        /// Config directory the CLI used (echoes the login directory).
        /// </summary>
        [JsonPropertyName("configDirectory")]
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// When the sign-in expires, or null.
        /// </summary>
        [JsonPropertyName("loginExpiresAt")]
        [JsonConverter(typeof(FlexibleUtcJsonConverter))]
        public DateTime? LoginExpiresAt { get; set; } = null;
    }
}
