namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A state-changing action in a conversation: either proposed by the captain through a conversation-scoped MCP
    /// call (waiting for approval) or submitted through a quick action form. Executed
    /// in-process through the same MCP tool handler as a direct call.
    /// </summary>
    public class Proposal
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (aap_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant that owns the record.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The person whose conversation the proposal was made in.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Conversation (ath_ prefix). Empty for a proposal made outside a conversation.
        /// </summary>
        public string ConversationId
        {
            get => _ConversationId;
            set => _ConversationId = value ?? String.Empty;
        }

        /// <summary>
        /// Employee (emp_ prefix) that proposed the act, or null for a person's own action and for a proposal from before 2.0.0.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Turn (trn_ prefix) the act was proposed in, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Lineage (lin_ prefix) of that turn, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// ActionProposal message (amg_ prefix) that renders the confirm card, or null.
        /// </summary>
        public string? MessageId { get; set; } = null;

        /// <summary>
        /// MCP tool name (same names as the MCP API).
        /// </summary>
        public string ToolName
        {
            get => _ToolName;
            set => _ToolName = value ?? String.Empty;
        }

        /// <summary>
        /// Exact tool arguments (JSON object text). Never null; defaults to {}.
        /// </summary>
        public string ArgumentsText
        {
            get => _ArgumentsText;
            set => _ArgumentsText = String.IsNullOrWhiteSpace(value) ? "{}" : value;
        }

        /// <summary>
        /// One-line human description of what the action does.
        /// </summary>
        public string SummaryText
        {
            get => _SummaryText;
            set => _SummaryText = value ?? String.Empty;
        }

        /// <summary>
        /// Where the proposal came from.
        /// </summary>
        public ProposalSourceEnum Source { get; set; } = ProposalSourceEnum.Captain;

        /// <summary>
        /// Lifecycle status.
        /// </summary>
        public ProposalStatusEnum Status { get; set; } = ProposalStatusEnum.Pending;

        /// <summary>
        /// Tool result (JSON text) after execution, or null.
        /// </summary>
        public string? ResultText { get; set; } = null;

        /// <summary>
        /// Error text when the action failed or was refused, or null.
        /// </summary>
        public string? ErrorText { get; set; } = null;

        /// <summary>
        /// User that approved or denied the proposal, or null.
        /// </summary>
        public string? DecidedByUserId { get; set; } = null;

        /// <summary>
        /// The manager that took the request on for its team, or null. The employee that asked is in EmployeeId.
        /// </summary>
        public string? DecidedByEmployeeId { get; set; } = null;

        /// <summary>
        /// UTC time of the decision, or null.
        /// </summary>
        public DateTime? DecidedUtc { get; set; } = null;

        /// <summary>
        /// UTC time the action executed, or null.
        /// </summary>
        public DateTime? ExecutedUtc { get; set; } = null;

        /// <summary>
        /// UTC creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// UTC last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Until when a Pending offer is useful, or null: a proposal has no deadline unless its executive gives it one. Null
        /// once decided.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// The executive (emp_ prefix) whose owner and approvers are asked: the employee that proposed, or the one it works
        /// under. Null for a person's own action.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Mission (msn_ prefix) that proposed the act or whose landing it is, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Why the employee could not act on its own, or null.
        /// </summary>
        public AuthorityReasonEnum? Reason { get; set; } = null;

        /// <summary>
        /// The authority that is missing, or null when no kind covers the act.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// The executive's reason for the act, in its words, or null.
        /// </summary>
        public string? ReasonText { get; set; } = null;

        /// <summary>
        /// What an approval is based on, or null when nothing it names can move.
        /// </summary>
        public ProposalBasisEnum? BasisKind { get; set; } = null;

        /// <summary>
        /// Id of the mission or employee the basis belongs to, or null.
        /// </summary>
        public string? BasisReference { get; set; } = null;

        /// <summary>
        /// The commit, start time or revision the proposal was made against, or null.
        /// </summary>
        public string? BasisValue { get; set; } = null;

        /// <summary>
        /// A short hash of the tool and its arguments, as this copy holds them. A client that shows the proposal sends it back
        /// with an approval, and the approval is refused with ProposalChanged when the proposal asks for something else by then.
        /// </summary>
        public string ArgumentsBasis => ArgumentsBasisOf(ToolName, ArgumentsText);

        /// <summary>
        /// What the proposal waits for, or null once decided.
        /// </summary>
        public ProposalWaitEnum? WaitReason
        {
            get
            {
                if (Status != ProposalStatusEnum.Pending) return null;
                return Reason == AuthorityReasonEnum.PersonBehindCannot ? ProposalWaitEnum.WaitingForApprover : ProposalWaitEnum.WaitingForApproval;
            }
        }

        /// <summary>
        /// The client the answer came from, or null.
        /// </summary>
        public CredentialClientEnum? DecidedClient { get; set; } = null;

        /// <summary>
        /// The token that answered for its owner, or null when the person answered.
        /// </summary>
        public string? DecidedCredentialId { get; set; } = null;

        /// <summary>
        /// Why it was answered so, in the approver's words, or why it became stale. Null when nobody said.
        /// </summary>
        public string? DecisionReason { get; set; } = null;

        /// <summary>
        /// The authority item (aui_ prefix) the answer created, when it was "approve and allow from now on".
        /// </summary>
        public string? GrantedItemId { get; set; } = null;

        /// <summary>
        /// The standing approval (sap_ prefix) that approved it at once in the name of the person who turned it on
        /// (DecidedByUserId), or null when somebody answered it.
        /// </summary>
        public string? StandingApprovalId { get; set; } = null;

        /// <summary>
        /// What keeps the same request from being filed twice, or null.
        /// </summary>
        [JsonIgnore]
        public string? OriginKey { get; set; } = null;

        /// <summary>
        /// For a landing: the diff, shortened when it is long. Only in the read of one proposal.
        /// </summary>
        public string? DiffText { get; set; } = null;

        /// <summary>
        /// For a landing: files changed.
        /// </summary>
        public int FilesChanged { get; set; } = 0;

        /// <summary>
        /// For a landing: lines added.
        /// </summary>
        public int LinesAdded { get; set; } = 0;

        /// <summary>
        /// For a landing: lines removed.
        /// </summary>
        public int LinesRemoved { get; set; } = 0;

        /// <summary>
        /// Who may answer. Only in the read of one proposal.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<AuthorityApprover>? Approvers { get; set; } = null;

        /// <summary>
        /// The authority item that "approve and allow from now on" would create. Only in the read of one proposal, and null
        /// when no item would cover the act.
        /// </summary>
        public StandingAllowPreview? StandingAllow { get; set; } = null;

        /// <summary>
        /// For a pending proposal whose permission does not reach the act (Reason OutOfScope): the place it does not reach,
        /// as narrow as the act, each part with its display name. Only in reads for a person; null otherwise.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<AuthorityPlace>? MissingPlace { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.AskActionProposalIdPrefix, 24);
        private string _ConversationId = String.Empty;
        private string _ToolName = String.Empty;
        private string _ArgumentsText = "{}";
        private string _SummaryText = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Proposal()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The basis of a tool and its arguments: the first 8 bytes of the SHA-256 of both, as upper-case hex.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="argumentsText">Arguments as JSON text.</param>
        /// <returns>16 hex digits.</returns>
        public static string ArgumentsBasisOf(string? toolName, string? argumentsText)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes((toolName ?? String.Empty) + "\n" + (argumentsText ?? String.Empty)));
            return Convert.ToHexString(hash, 0, 8);
        }

        #endregion
    }
}
