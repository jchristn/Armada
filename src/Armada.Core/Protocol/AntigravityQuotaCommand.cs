namespace Armada.Core.Protocol
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The <c>command</c> object of an <see cref="AntigravityQuotaReport"/>.
    /// </summary>
    public class AntigravityQuotaCommand
    {
        /// <summary>name of the quota command.</summary>
        public const string NameUsage = "usage";

        /// <summary>
        /// Command name, or null.
        /// </summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Command data, or null.
        /// </summary>
        [JsonPropertyName("data")]
        public AntigravityQuotaData? Data { get; set; } = null;
    }
}
