namespace Armada.Tui.Services
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Kind of item waiting on the user in the Approvals center.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum ApprovalKindEnum
    {
        /// <summary>
        /// A proposal of an executive or an employee awaiting an answer.
        /// </summary>
        Proposal = 0,

        /// <summary>
        /// A mission in Review.
        /// </summary>
        MissionReview = 1,

        /// <summary>
        /// A deployment pending approval.
        /// </summary>
        DeploymentApproval = 2,

        /// <summary>
        /// A mission whose landing failed.
        /// </summary>
        FailedLanding = 3,

        /// <summary>
        /// A stalled captain.
        /// </summary>
        StalledCaptain = 4,

        /// <summary>
        /// A captain's CLI tool permission prompt (for example a shell command) awaiting allow or deny.
        /// </summary>
        CliPermission = 5,

        /// <summary>
        /// A failed mission that can be restarted.
        /// </summary>
        FailedMission = 6,

        /// <summary>
        /// A model that does worse than expected, with suggested actions.
        /// </summary>
        ModelAlert = 7,

        /// <summary>
        /// Any other item of Needs You, which opens its page.
        /// </summary>
        Other = 8
    }
}
