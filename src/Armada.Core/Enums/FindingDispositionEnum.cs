namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// How the addressee answered a finding.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingDispositionEnum
    {
        /// <summary>
        /// It was right and is fixed.
        /// </summary>
        Fixed,

        /// <summary>
        /// The addressee does not agree, and says why.
        /// </summary>
        Rejected,

        /// <summary>
        /// It is right and is left for later, as an objective in the backlog.
        /// </summary>
        Deferred,

        /// <summary>
        /// Another finding says the same.
        /// </summary>
        Duplicate
    }
}
