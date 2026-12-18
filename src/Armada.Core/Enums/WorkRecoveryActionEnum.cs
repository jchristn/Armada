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
        /// Send the mission to a different captain of the same employee.
        /// </summary>
        [EnumMember(Value = "Reroute")]
        Reroute,

        /// <summary>
        /// Send the mission to a stronger captain (the tier-up ladder).
        /// </summary>
        [EnumMember(Value = "TierUp")]
        TierUp,

        /// <summary>
        /// Keep the work and flag it for a person; nothing is discarded.
        /// </summary>
        [EnumMember(Value = "HoldForPerson")]
        HoldForPerson,

        /// <summary>
        /// A freeze holds the stopped stage: commit its work to its branch, give back its dock and captain, and leave it
        /// Pending, where the dispatcher holds it as Frozen until the freeze is released. No allowance is spent.
        /// </summary>
        [EnumMember(Value = "HoldWhileFrozen")]
        HoldWhileFrozen,

        /// <summary>
        /// Fail the mission with a reason that names the cause that ran out.
        /// </summary>
        [EnumMember(Value = "Fail")]
        Fail,

        /// <summary>
        /// Nothing to do for this situation.
        /// </summary>
        [EnumMember(Value = "NoAction")]
        NoAction,

        /// <summary>
        /// Complete a mission that has no dock (workspace kind Scratch or None): its run finished, and there is no branch to
        /// preserve and nothing to land (AG-6.7).
        /// </summary>
        [EnumMember(Value = "FinishWithoutLanding")]
        FinishWithoutLanding
    }
}
