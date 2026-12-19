namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What became of a finding, as a retrospective counts it.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingOutcomeKindEnum
    {
        /// <summary>
        /// Nobody answered it.
        /// </summary>
        Open,

        /// <summary>
        /// The addressee fixed it.
        /// </summary>
        Fixed,

        /// <summary>
        /// The addressee rejected it.
        /// </summary>
        Rejected,

        /// <summary>
        /// It went to the backlog.
        /// </summary>
        Deferred,

        /// <summary>
        /// It says the same as another finding.
        /// </summary>
        Duplicate
    }
}
