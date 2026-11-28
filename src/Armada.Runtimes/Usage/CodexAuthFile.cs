namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>The account part of a Codex login's <c>auth.json</c>. Token fields are deliberately not modeled.</summary>
    internal sealed class CodexAuthFile
    {
        [JsonPropertyName("tokens")]
        public CodexAuthTokens? Tokens { get; set; } = null;
    }
}
