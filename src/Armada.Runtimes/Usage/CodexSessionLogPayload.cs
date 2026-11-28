namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>The payload of one Codex session log line; only rate limits are read.</summary>
    internal sealed class CodexSessionLogPayload
    {
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        [JsonPropertyName("rate_limits")]
        public CodexSessionRateLimits? RateLimits { get; set; } = null;
    }
}
