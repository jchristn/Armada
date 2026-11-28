namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>The account id of a Codex login's <c>auth.json</c> token block. Token values are deliberately not modeled.</summary>
    internal sealed class CodexAuthTokens
    {
        [JsonPropertyName("account_id")]
        public string? AccountId { get; set; } = null;
    }
}
