namespace Armada.Runtimes.Usage
{
    using System.Text.Json.Serialization;

    /// <summary>One line of a Codex session log (<c>sessions/**/*.jsonl</c>); only the timestamp and payload are read.</summary>
    internal sealed class CodexSessionLogLine
    {
        [JsonPropertyName("timestamp")]
        public string? Timestamp { get; set; } = null;

        [JsonPropertyName("payload")]
        public CodexSessionLogPayload? Payload { get; set; } = null;
    }
}
