namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the recovery owner does about interrupted or unlanded work (R17-2.2).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WorkRecoveryActionEnum
    {
        /// <summary>
        /// Run the stage again with the same captain, in the same dock when it still exists.
        /// </summary>
        [EnumMember(Value = "Relaunch")]
        Relaunch,

        /// <summary>
        /// Send the mission back to Pending for a fresh dispatch.
        /// </summary>
        [EnumMember(Value = "Requeue")]
        Requeue,

        /// <summary>
        /// Run the lost landing again (MergeQueue: enqueue it again).
        /// </summary>
        [EnumMember(Value = "ResumeLanding")]
        ResumeLanding,

        /// <summary>
        /// Send the mission to a different captain of the same persona.
        /// </summary>
        [EnumMember(Value = "Reroute")]
        Reroute,

        /// <summary>
        /// Send the mission to a stronger captain (the escalation ladder).
        /// </summary>
        [EnumMember(Value = "Escalate")]
        Escalate,

        /// <summary>
        /// Keep the work and flag it for a person; nothing is discarded.
        /// </summary>
        [EnumMember(Value = "HoldForPerson")]
        HoldForPerson,

        /// <summary>
        /// Fail the mission with a reason that names the cause that ran out.
        /// </summary>
        [EnumMember(Value = "Fail")]
        Fail,

        /// <summary>
        /// Nothing to do for this situation.
        /// </summary>
        [EnumMember(Value = "NoAction")]
        NoAction
    }
}
