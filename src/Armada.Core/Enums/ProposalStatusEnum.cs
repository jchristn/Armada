namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Lifecycle status of a proposal.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProposalStatusEnum
    {
        /// <summary>
        /// Waiting for the user's decision.
        /// </summary>
        [EnumMember(Value = "Pending")]
        Pending,

        /// <summary>
        /// Approved and about to execute.
        /// </summary>
        [EnumMember(Value = "Approved")]
        Approved,

        /// <summary>
        /// Denied by the user; never executed. The stored value stays Rejected.
        /// </summary>
        [EnumMember(Value = "Rejected")]
        Rejected,

        /// <summary>
        /// The offer lapsed: its executive gave it a deadline, and that passed. Nobody denied it, and it never ran.
        /// </summary>
        [EnumMember(Value = "Expired")]
        Expired,

        /// <summary>
        /// Executed successfully.
        /// </summary>
        [EnumMember(Value = "Executed")]
        Executed,

        /// <summary>
        /// Executed and failed, or could not be executed.
        /// </summary>
        [EnumMember(Value = "Failed")]
        Failed,

        /// <summary>
        /// What the proposal was based on moved before it was answered, or its tool no longer exists, so nothing ran.
        /// </summary>
        [EnumMember(Value = "Stale")]
        Stale
    }
}
