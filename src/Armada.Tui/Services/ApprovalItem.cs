namespace Armada.Tui.Services
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One item in the approvals queue.
    /// </summary>
    public class ApprovalItem
    {
        #region Public-Members

        /// <summary>
        /// Stable key (kind plus entity id).
        /// </summary>
        public string Key
        {
            get { return Kind + ":" + EntityId; }
        }

        /// <summary>
        /// Kind.
        /// </summary>
        public ApprovalKindEnum Kind { get; set; } = ApprovalKindEnum.Proposal;

        /// <summary>
        /// Entity id (proposal, mission, deployment, captain).
        /// </summary>
        public string EntityId { get; set; } = "";

        /// <summary>
        /// Title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Detail.
        /// </summary>
        public string Detail { get; set; } = "";

        /// <summary>
        /// Route opened by Enter.
        /// </summary>
        public string? Route { get; set; } = null;

        /// <summary>
        /// Urgency (higher first). Default 0.
        /// </summary>
        public int Urgency { get; set; } = 0;

        /// <summary>
        /// When the item appeared.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Parent id: the conversation of a proposal, or null.
        /// </summary>
        public string? ParentId { get; set; } = null;

        /// <summary>
        /// Tool name of an Ask proposal or a CLI permission request, or null.
        /// </summary>
        public string? ToolName { get; set; } = null;

        /// <summary>
        /// Exact arguments of an Ask proposal (JSON text), or null.
        /// </summary>
        public string? Arguments { get; set; } = null;

        /// <summary>
        /// Expiry of an Ask proposal or a CLI permission request, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>Default answer applied when a tool or review countdown expires.</summary>
        public ApprovalTimeoutDecisionEnum? TimeoutDecision { get; set; } = null;

        /// <summary>
        /// Display name of the entity (mission title, captain name, deployment title), or null.
        /// </summary>
        public string? EntityName { get; set; } = null;

        /// <summary>
        /// Source of the item (English): the executive, Needs You, or Live.
        /// </summary>
        public string Source { get; set; } = "";

        /// <summary>
        /// The CLI permission request of a <see cref="ApprovalKindEnum.CliPermission"/> item (tool, command, captain,
        /// vessel, mission or conversation, expiry, and whether the user may decide it), or null for other kinds.
        /// </summary>
        public CliPermissionRequest? CliPermission { get; set; } = null;

        /// <summary>
        /// The inbox item this came from, or null for one that was built from an event.
        /// </summary>
        public InboxItem? Inbox { get; set; } = null;

        /// <summary>
        /// The proposal with the details only its own page carries, or null until it was read.
        /// </summary>
        public Proposal? Proposal { get; set; } = null;

        /// <summary>
        /// For a proposal: the ArgumentsBasis of the arguments this item shows, which an approval sends back, or null.
        /// </summary>
        public string? ArgumentsBasis
        {
            get
            {
                if (Kind != ApprovalKindEnum.Proposal) return null;
                if (Proposal != null) return Proposal.ArgumentsBasis;
                if (!String.IsNullOrEmpty(ToolName) && Arguments != null) return Proposal.ArgumentsBasisOf(ToolName, Arguments);
                return Inbox?.ArgumentsBasis;
            }
        }

        /// <summary>
        /// The agent outside Armada whose task waits for the answer, or null when none does or the details were not read.
        /// </summary>
        public string? WaitingPeerName { get; set; } = null;

        /// <summary>
        /// What is asked of the person: a decision, a problem to look at, or a notice.
        /// </summary>
        public InboxTierEnum Tier
        {
            get
            {
                switch (Kind)
                {
                    case ApprovalKindEnum.Proposal:
                    case ApprovalKindEnum.MissionReview:
                    case ApprovalKindEnum.DeploymentApproval:
                    case ApprovalKindEnum.CliPermission: return InboxTierEnum.Decision;
                    case ApprovalKindEnum.ModelAlert: return InboxTierEnum.Notice;
                    case ApprovalKindEnum.Other: return Inbox != null ? Inbox.Tier : InboxTierEnum.Problem;
                    default: return InboxTierEnum.Problem;
                }
            }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ApprovalItem()
        {
        }

        #endregion
    }
}
