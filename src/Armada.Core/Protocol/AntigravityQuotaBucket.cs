namespace Armada.Core.Protocol
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One limit of an <see cref="AntigravityQuotaGroup"/>.
    /// </summary>
    public class AntigravityQuotaBucket
    {
        /// <summary>
        /// Limit id: gemini-weekly, gemini-5h, 3p-weekly or 3p-5h, or null.
        /// </summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>
        /// Window length ("weekly" or "5h"), or null.
        /// </summary>
        [JsonPropertyName("window")]
        public string? Window { get; set; } = null;

        /// <summary>
        /// Part of the limit that is left (0 to 1), or null when <c>agy</c> does not know it.
        /// </summary>
        [JsonPropertyName("remaining_fraction")]
        public double? RemainingFraction { get; set; } = null;

        /// <summary>
        /// When the limit refreshes (ISO 8601, UTC), or null when nothing of it was used.
        /// </summary>
        [JsonPropertyName("reset_time")]
        public string? ResetTime { get; set; } = null;
    }
}
