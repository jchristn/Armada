namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What AuthorityService answers about one act.
    /// </summary>
    public class AuthorityDecision
    {
        /// <summary>
        /// Allowed, NeedsApproval or Refused.
        /// </summary>
        public AuthorityOutcomeEnum Outcome { get; set; } = AuthorityOutcomeEnum.Refused;

        /// <summary>
        /// Why.
        /// </summary>
        public AuthorityReasonEnum Reason { get; set; } = AuthorityReasonEnum.Undeclared;

        /// <summary>
        /// Error code of the refusal (ErrorCodeRegistry), or null when the act is allowed or the refusal has no code of its own.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// What was asked for: a tool, a route or a command.
        /// </summary>
        public string Act { get; set; } = "";

        /// <summary>
        /// The answer in plain words.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// Items that allow the act (aui_).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> ItemIds { get; set; } = new List<string>();

        /// <summary>
        /// Authority kind that is missing, or null.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// Scope the missing authority would need, as narrow as the act.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityScope> MissingScopes { get; set; } = new List<AuthorityScope>();

        /// <summary>
        /// Whether the employee directs others, so that what it may not do becomes a proposal instead of an error.
        /// </summary>
        [JsonIgnore]
        public bool Directs { get; set; } = false;

        /// <summary>
        /// Who can approve the act, nearest first. Empty unless the outcome is NeedsApproval.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<AuthorityApprover> Approvers { get; set; } = new List<AuthorityApprover>();

        /// <summary>
        /// Kind of approval a lent token gave, or null.
        /// </summary>
        public LendableApprovalEnum? LentKind { get; set; } = null;

        /// <summary>
        /// Whether the act runs.
        /// </summary>
        [JsonIgnore]
        public bool IsAllowed
        {
            get { return Outcome == AuthorityOutcomeEnum.Allowed; }
        }
    }
}
