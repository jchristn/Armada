namespace Armada.Core.Enums
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A kind of approval that a person can lend to a harness token of their own.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum LendableApprovalEnum
    {
        /// <summary>A proposal for one act.</summary>
        Proposal,

        /// <summary>A deployment.</summary>
        Deployment,

        /// <summary>The review of a mission.</summary>
        MissionReview,

        /// <summary>One call of a command permission request.</summary>
        CommandRequest
    }
}
