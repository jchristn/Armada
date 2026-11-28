namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>The rate-limit snapshot of a Codex session log <c>token_count</c> event (snake_case).</summary>
    internal sealed class CodexSessionRateLimits
    {
        [JsonPropertyName("limit_id")]
        public string? LimitId { get; set; } = null;

        [JsonPropertyName("limit_name")]
        public string? LimitName { get; set; } = null;

        [JsonPropertyName("plan_type")]
        public string? PlanType { get; set; } = null;

        [JsonPropertyName("primary")]
        public CodexSessionRateLimitWindow? Primary { get; set; } = null;

        [JsonPropertyName("secondary")]
        public CodexSessionRateLimitWindow? Secondary { get; set; } = null;
    }
}
