namespace Armada.Runtimes.Logins
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Codex's <c>auth.json</c>, read only to check an import's shape: a ChatGPT sign-in (<c>tokens</c> with an access and a
    /// refresh token) or an API key. Values are secrets: never log them or copy them into a result. Not thread safe.
    /// </summary>
    public sealed class CodexAuthDocument
    {
        /// <summary>
        /// API key, when the login uses one.
        /// </summary>
        [JsonPropertyName("OPENAI_API_KEY")]
        public string? OpenAiApiKey { get; set; } = null;

        /// <summary>
        /// ChatGPT sign-in tokens.
        /// </summary>
        [JsonPropertyName("tokens")]
        public CodexAuthTokens? Tokens { get; set; } = null;
    }
}
