namespace Armada.Core.Models
{
    /// <summary>
    /// Wire values of <see cref="PushMessageData.Kind"/>: the inbox kinds (<see cref="InboxItemKinds"/>) a push can
    /// announce, plus voyage_finished, tiered up, recovery_exhausted, and test.
    /// </summary>
    public static class PushNotificationKinds
    {
        #region Public-Members

        /// <summary>A proposal is waiting for approval.</summary>
        public const string Proposal = InboxItemKinds.Proposal;

        /// <summary>A CLI captain's permission prompt is waiting for an approver.</summary>
        public const string CliPermission = InboxItemKinds.CliPermission;

        /// <summary>A question an employee could not settle reached a person.</summary>
        public const string Escalation = InboxItemKinds.Escalation;

        /// <summary>An employee asked the person in a conversation.</summary>
        public const string Question = InboxItemKinds.Question;

        /// <summary>A finding two employees disagree about reached a person.</summary>
        public const string Dispute = InboxItemKinds.Dispute;

        /// <summary>A guard stopped work.</summary>
        public const string GuardFreeze = InboxItemKinds.GuardFreeze;

        /// <summary>Work that ran for too long needs a person to let it go on.</summary>
        public const string LineageRenewal = InboxItemKinds.LineageRenewal;

        /// <summary>A mission is awaiting review.</summary>
        public const string Review = InboxItemKinds.Review;

        /// <summary>A deployment is awaiting approval.</summary>
        public const string DeploymentApproval = InboxItemKinds.DeploymentApproval;

        /// <summary>A mission failed.</summary>
        public const string Failed = InboxItemKinds.Failed;

        /// <summary>A mission's landing failed.</summary>
        public const string LandingFailed = InboxItemKinds.LandingFailed;

        /// <summary>A captain is stalled.</summary>
        public const string StalledCaptain = InboxItemKinds.StalledCaptain;

        /// <summary>A voyage finished (completed or failed).</summary>
        public const string VoyageFinished = "voyage_finished";

        /// <summary>A model scorecard alert was raised or reopened.</summary>
        public const string ModelAlert = InboxItemKinds.ModelAlert;

        /// <summary>A release waits for its version or its withdrawal.</summary>
        public const string ReleaseApproval = InboxItemKinds.ReleaseApproval;

        /// <summary>The key of a registry needs to be replaced.</summary>
        public const string KeyExpiry = InboxItemKinds.KeyExpiry;

        /// <summary>A release was published (category ReleaseResult); opens the release.</summary>
        public const string ReleasePublished = "release_published";

        /// <summary>A release failed, or stopped until a person acts (category ReleaseResult); opens the release.</summary>
        public const string ReleaseFailed = "release_failed";

        /// <summary>A mission moved to another captain up its employee tier-up ladder.</summary>
        public const string TieredUp = "tiered_up";

        /// <summary>A failed mission used up its autonomous rescue budget.</summary>
        public const string RecoveryExhausted = "recovery_exhausted";

        /// <summary>A runtime login signed out or expired (category RuntimeLogin); opens the login.</summary>
        public const string LoginSignedOut = "login_signed_out";

        /// <summary>A runtime login's automatic renewal failed twice in a row (category RuntimeLogin); opens the login.</summary>
        public const string LoginRenewalFailed = "login_renewal_failed";

        /// <summary>A test push sent from POST /api/v1/push/devices/{id}/test.</summary>
        public const string Test = "test";

        /// <summary>A brief filed for its owner.</summary>
        public const string Brief = "brief";

        /// <summary>A wake needs a person (category WakeAttention); opens the standing order.</summary>
        public const string WakeAttention = "wake_attention";

        /// <summary>Armada paused a standing order whose wakes kept failing (category WakeAttention); opens the order.</summary>
        public const string StandingOrderPaused = "standing_order_paused";

        /// <summary>A data-only message that withdraws an earlier push answered on another device.</summary>
        public const string Withdrawn = "withdrawn";

        /// <summary>The iOS notification category the app registers with Approve and Deny actions.</summary>
        public const string ApproveDenyCategoryId = "armada_approve_deny";

        #endregion
    }
}
