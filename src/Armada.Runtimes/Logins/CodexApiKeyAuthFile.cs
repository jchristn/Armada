namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The API-key form of Codex's <c>auth.json</c>, written into an API-key login's directory so Codex reads the key from
    /// its own credential file.
    /// </summary>
    public class CodexApiKeyAuthFile
    {
        /// <summary>
        /// The key.
        /// </summary>
        [JsonPropertyName("OPENAI_API_KEY")]
        public string OpenAiApiKey { get; set; } = string.Empty;
    }
}
