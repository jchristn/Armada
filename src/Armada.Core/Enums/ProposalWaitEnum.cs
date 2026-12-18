namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What a pending proposal waits for.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ProposalWaitEnum
    {
        /// <summary>
        /// An answer from one of its approvers.
        /// </summary>
        WaitingForApproval,

        /// <summary>
        /// Someone who may do the act, because a person whose request raised it may not.
        /// </summary>
        WaitingForApprover
    }
}
