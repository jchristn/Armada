namespace Armada.Core.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Kind of occurrence a push notification announces. A device receives a push only when its category is enabled
    /// on the device (and the device is active).
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum PushCategoryEnum
    {
        /// <summary>
        /// A proposal is waiting for the approval of the conversation's owner.
        /// </summary>
        [EnumMember(Value = "Proposal")]
        Proposal,

        /// <summary>
        /// A CLI captain's permission prompt is waiting for an approver.
        /// </summary>
        [EnumMember(Value = "CliPermission")]
        CliPermission,

        /// <summary>
        /// A mission is awaiting review.
        /// </summary>
        [EnumMember(Value = "MissionReview")]
        MissionReview,

        /// <summary>
        /// A deployment is awaiting approval.
        /// </summary>
        [EnumMember(Value = "DeploymentApproval")]
        DeploymentApproval,

        /// <summary>
        /// A mission failed.
        /// </summary>
        [EnumMember(Value = "MissionFailed")]
        MissionFailed,

        /// <summary>
        /// A mission's work could not be landed.
        /// </summary>
        [EnumMember(Value = "LandingFailed")]
        LandingFailed,

        /// <summary>
        /// A captain is stalled.
        /// </summary>
        [EnumMember(Value = "CaptainStalled")]
        CaptainStalled,

        /// <summary>
        /// A voyage finished (completed or failed).
        /// </summary>
        [EnumMember(Value = "VoyageFinished")]
        VoyageFinished,

        /// <summary>
        /// A model scorecard alert was raised or reopened (sent only when ModelAlerts.PushEnabled is true; default false).
        /// </summary>
        [EnumMember(Value = "ModelAlert")]
        ModelAlert,

        /// <summary>
        /// A mission moved to another captain up its employee tier-up ladder.
        /// </summary>
        [EnumMember(Value = "MissionTieredUp")]
        MissionTieredUp,

        /// <summary>
        /// A failed mission used up its autonomous rescue budget and needs a human.
        /// </summary>
        [EnumMember(Value = "RecoveryExhausted")]
        RecoveryExhausted,

        /// <summary>
        /// A runtime login signed out or expired, or its automatic sign-in renewal failed twice in a row (1.6.0).
        /// </summary>
        [EnumMember(Value = "RuntimeLogin")]
        RuntimeLogin,

        /// <summary>
        /// A release waits for its version, or for a person to take it back (2.0.0).
        /// </summary>
        [EnumMember(Value = "ReleaseApproval")]
        ReleaseApproval,

        /// <summary>
        /// The key of a registry is in its last three days, expired, or was refused (2.0.0).
        /// </summary>
        [EnumMember(Value = "KeyExpiry")]
        KeyExpiry,

        /// <summary>
        /// A release was published, failed, or stopped until a person acts (2.0.0).
        /// </summary>
        [EnumMember(Value = "ReleaseResult")]
        ReleaseResult,

        /// <summary>
        /// A root executive filed a brief for its owner (2.0.0, AG-5.10).
        /// </summary>
        [EnumMember(Value = "Brief")]
        Brief,

        /// <summary>
        /// A wake of a standing order found something a person must look at, or Armada paused the order (2.0.0, AG-5.9).
        /// </summary>
        [EnumMember(Value = "WakeAttention")]
        WakeAttention
    }
}
