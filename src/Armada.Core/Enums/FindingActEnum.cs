namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// One step in the life of a finding.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum FindingActEnum
    {
        /// <summary>
        /// The author raised it.
        /// </summary>
        Filed,

        /// <summary>
        /// The addressee answered it.
        /// </summary>
        Disposed,

        /// <summary>
        /// The author agreed with the answer.
        /// </summary>
        Verified,

        /// <summary>
        /// The author did not agree with the answer.
        /// </summary>
        Reopened,

        /// <summary>
        /// A manager or a person decided a dispute over it.
        /// </summary>
        Decided,

        /// <summary>
        /// The planner was given a run to change the plan.
        /// </summary>
        AmendmentStarted,

        /// <summary>
        /// The plan had been amended as often as it may be, or the amendment run could not be started. It waits for a decision.
        /// </summary>
        AmendmentRefused,

        /// <summary>
        /// The work had every review round it gets, so a manager decides the finding as a dispute.
        /// </summary>
        Escalated
    }
}
