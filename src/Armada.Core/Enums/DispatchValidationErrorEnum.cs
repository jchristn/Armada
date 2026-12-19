namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Reason a voyage-dispatch request failed shared validation. Both the REST and MCP dispatch surfaces
    /// map these to their own error shapes (HTTP status codes vs. structured error objects), but they agree
    /// on what is valid.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum DispatchValidationErrorEnum
    {
        /// <summary>
        /// The request is valid.
        /// </summary>
        None,

        /// <summary>
        /// A linked objective id was supplied but no such objective exists.
        /// </summary>
        ObjectiveNotFound,

        /// <summary>
        /// A pipeline id or name was supplied but no such pipeline exists (dispatch does not fall back to a default).
        /// </summary>
        PipelineNotFound,

        /// <summary>
        /// A full dispatch (not a bare voyage) requires a target vessel.
        /// </summary>
        MissingVessel,

        /// <summary>
        /// A full dispatch (not a bare voyage) requires at least one mission.
        /// </summary>
        NoMissions,

        /// <summary>
        /// A draft (a bare voyage) was sent with missions, which it would not create.
        /// </summary>
        DraftWithMissions
    }
}
