namespace Armada.Core.Models
{
    /// <summary>
    /// Wire values of <see cref="InboxItem.Kind"/>. The kind is serialized as these snake_case strings (stable API
    /// contract), so producers and consumers compare against these constants rather than literals.
    /// </summary>
    public static class InboxItemKinds
    {
        #region Public-Members

        /// <summary>A release waits for its version, or for a person to take it back (AG-8.11, AG-8.15).</summary>
        public const string ReleaseApproval = "release_approval";

        /// <summary>The key of a registry expires, expired, or was refused (AG-8.9).</summary>
        public const string KeyExpiry = "key_expiry";

        /// <summary>A release updated its dependents and left some of them for a person (AG-8.17).</summary>
        public const string PropagationLeft = "propagation_left";

        /// <summary>A mission is awaiting review.</summary>
        public const string Review = "review";

        /// <summary>A mission's landing failed.</summary>
        public const string LandingFailed = "landing_failed";

        /// <summary>A mission failed.</summary>
        public const string Failed = "failed";

        /// <summary>A captain is stalled.</summary>
        public const string StalledCaptain = "stalled_captain";

        /// <summary>A merge queue entry failed.</summary>
        public const string MergeFailed = "merge_failed";

        /// <summary>A deployment is awaiting approval.</summary>
        public const string DeploymentApproval = "deployment_approval";

        /// <summary>A deployment failed.</summary>
        public const string DeploymentFailed = "deployment_failed";

        /// <summary>A proposal is waiting for approval.</summary>
        public const string Proposal = "proposal";

        /// <summary>A CLI captain's permission prompt (for example a shell command) is waiting for an approver.</summary>
        public const string CliPermission = "cli_permission";

        /// <summary>A model scorecard alert threshold was crossed (advisory; carries suggested actions).</summary>
        public const string ModelAlert = "model_alert";

        /// <summary>The latest attempt of background work failed and needs intervention.</summary>
        public const string BackgroundJobFailed = "background_job_failed";

        /// <summary>A Pending mission has waited for captain selection for a reason an operator must fix.</summary>
        public const string SelectionBlocked = "selection_blocked";

        /// <summary>
        /// Another person's message to an executive has waited for minutes because no captain may answer it, or its login is
        /// signed out, and only an administrator can change that.
        /// </summary>
        public const string TurnWaiting = "turn_waiting";

        /// <summary>A wake of a standing order found something a person must look at; the order is held until it is answered.</summary>
        public const string WakeAttention = "wake_attention";

        /// <summary>A question an employee could not settle has reached a person.</summary>
        public const string Escalation = "escalation";

        /// <summary>An employee asked the person in a conversation, which goes on with the answer.</summary>
        public const string Question = "question";

        /// <summary>Two employees disagree about a finding, and a person decides.</summary>
        public const string Dispute = "dispute";

        /// <summary>A guard stopped work, and only a person releases it.</summary>
        public const string GuardFreeze = "guard_freeze";

        /// <summary>One piece of work has run for longer than its guard allows, and a person says whether it goes on.</summary>
        public const string LineageRenewal = "lineage_renewal";

        /// <summary>A budget that only warns is used up. A notice: work goes on and nothing needs an answer.</summary>
        public const string BudgetWarning = "budget_warning";

        /// <summary>
        /// Something about an organization its owners should know (AG-9.11). A notice: it goes when its condition ends.
        /// </summary>
        public const string OrgAlert = "org_alert";

        /// <summary>
        /// A remote employee's agent published another Agent Card, and the employee takes no work until a person accepts it.
        /// </summary>
        public const string CardChanged = "card_changed";

        #endregion
    }
}
