namespace Armada.Core.Protocol
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One model group of <c>agy usage</c>: models that share a five-hour and a weekly limit.
    /// </summary>
    public class AntigravityQuotaGroup
    {
        /// <summary>
        /// Display name (for example "Gemini Models"), or null.
        /// </summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// The group's limits, or null (a plan can list a group that is not metered).
        /// </summary>
        [JsonPropertyName("buckets")]
        public List<AntigravityQuotaBucket?>? Buckets { get; set; } = null;
    }
}
