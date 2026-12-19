namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a report is.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ReportKindEnum
    {
        /// <summary>
        /// How things stand.
        /// </summary>
        Status,

        /// <summary>
        /// Something went wrong and what was done about it.
        /// </summary>
        Incident,

        /// <summary>
        /// A decision taken, and why.
        /// </summary>
        Decision,

        /// <summary>
        /// Work handed to someone else, with what they need to carry on.
        /// </summary>
        Handoff,

        /// <summary>
        /// A root executive's summary for its owner: what the organization did without asking, then what waits.
        /// </summary>
        Brief
    }
}
