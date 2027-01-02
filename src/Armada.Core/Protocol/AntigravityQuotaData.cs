namespace Armada.Core.Protocol
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The <c>data</c> object of an <see cref="AntigravityQuotaCommand"/>.
    /// </summary>
    public class AntigravityQuotaData
    {
        /// <summary>
        /// Model groups, each with limits of its own, or null.
        /// </summary>
        [JsonPropertyName("groups")]
        public List<AntigravityQuotaGroup?>? Groups { get; set; } = null;
    }
}
