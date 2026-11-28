namespace Armada.Core.Protocol
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Token usage carried by an Antigravity <c>step_update</c> or <c>result</c> event (<c>agy</c> 1.5.18 stream-json).
    /// </summary>
    public class AntigravityUsage
    {
        #region Public-Members

        /// <summary>
        /// Input tokens, or null.
        /// </summary>
        [JsonPropertyName("input_tokens")]
        public long? InputTokens { get; set; } = null;

        /// <summary>
        /// Output tokens, or null.
        /// </summary>
        [JsonPropertyName("output_tokens")]
        public long? OutputTokens { get; set; } = null;

        /// <summary>
        /// Thinking tokens, or null.
        /// </summary>
        [JsonPropertyName("thinking_tokens")]
        public long? ThinkingTokens { get; set; } = null;

        /// <summary>
        /// Cache read tokens, or null.
        /// </summary>
        [JsonPropertyName("cache_read_tokens")]
        public long? CacheReadTokens { get; set; } = null;

        /// <summary>
        /// Total tokens, or null.
        /// </summary>
        [JsonPropertyName("total_tokens")]
        public long? TotalTokens { get; set; } = null;

        #endregion
    }
}
