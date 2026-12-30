namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a person's act was about.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AttentionItemKindEnum
    {
        /// <summary>A proposal of an employee.</summary>
        Proposal,

        /// <summary>A command permission request.</summary>
        CliPermission,

        /// <summary>The review of a mission.</summary>
        MissionReview,

        /// <summary>A deployment.</summary>
        Deployment,

        /// <summary>A model alert.</summary>
        ModelAlert,

        /// <summary>A mission.</summary>
        Mission,

        /// <summary>A voyage.</summary>
        Voyage,

        /// <summary>A conversation.</summary>
        Conversation,

        /// <summary>An entry of the merge queue.</summary>
        MergeEntry,

        /// <summary>An employee.</summary>
        Employee,

        /// <summary>A freeze.</summary>
        Freeze,

        /// <summary>A lineage.</summary>
        Lineage,

        /// <summary>
        /// The version or the withdrawal of a release.
        /// </summary>
        ReleaseApproval,

        /// <summary>The repositories a release left for a person.</summary>
        Propagation,

        /// <summary>A standing order that a wake holds until a person answers, or one a person pauses or resumes.</summary>
        StandingOrder,

        /// <summary>A question an employee could not settle.</summary>
        Escalation,

        /// <summary>A finding two employees disagree about.</summary>
        Dispute,

        /// <summary>
        /// A finding (fnd_).
        /// </summary>
        Finding,

        /// <summary>
        /// An alert of an organization (oal_). It waits to be read and takes no answer.
        /// </summary>
        OrgAlert,

        /// <summary>
        /// The questions an employee asked in a conversation.
        /// </summary>
        Question
    }
}
