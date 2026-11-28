namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>One window of a rate-limit snapshot Codex recorded in a session log (snake_case).</summary>
    internal sealed class CodexSessionRateLimitWindow
    {
        [JsonPropertyName("used_percent")]
        public double? UsedPercent { get; set; } = null;

        [JsonPropertyName("window_minutes")]
        public long? WindowMinutes { get; set; } = null;

        [JsonPropertyName("resets_at")]
        public long? ResetsAt { get; set; } = null;

        [JsonPropertyName("resets_in_seconds")]
        public long? ResetsInSeconds { get; set; } = null;
    }
}
