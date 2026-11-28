namespace Armada.Runtimes.Logins
{
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A saved Claude Code login document. Holds secrets: never log it or send it off the host. Unknown top-level fields
    /// are kept in <see cref="Extra"/>. Not thread safe.
    /// </summary>
    public class ClaudeCredentialDocument
    {
        /// <summary>The subscription OAuth login, or null.</summary>
        [JsonPropertyName("claudeAiOauth")]
        public ClaudeOAuthCredential? ClaudeAiOauth { get; set; } = null;

        /// <summary>Fields this version does not model, preserved verbatim on rewrite.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? Extra { get; set; } = null;
    }
}
