namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One call an employee or a peer made, as the agent audit keeps it: who made it, for whom, under which authority, what
    /// the Admiral decided and how it ended. It never holds the arguments or the answer of the call.
    /// </summary>
    public class AgentAct
    {
        #region Public-Members

        /// <summary>
        /// Most characters kept of <see cref="Summary"/>.
        /// </summary>
        public const int MaxSummaryLength = 500;

        /// <summary>
        /// Unique identifier (aga_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant of the actor.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee that acted (emp_), or null when a peer did.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Peer that acted, or null when an employee did.
        /// </summary>
        public string? PeerId { get; set; } = null;

        /// <summary>
        /// Person the actor acted for (usr_), or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Run token the call was made with (rtk_), or null.
        /// </summary>
        public string? RunTokenId { get; set; } = null;

        /// <summary>
        /// Turn the call belongs to (trn_), or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Mission the call belongs to (msn_), or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Lineage the call belongs to (lin_), or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Tool that was called.
        /// </summary>
        public string Tool { get; set; } = String.Empty;

        /// <summary>
        /// Whether the call only read. Every other call is one the run made in the world.
        /// </summary>
        public bool ReadOnly { get; set; } = false;

        /// <summary>
        /// What the Admiral decided.
        /// </summary>
        public AgentActDecisionEnum Decision { get; set; } = AgentActDecisionEnum.Allowed;

        /// <summary>
        /// Authority item that allowed the call, or null when none was needed or recorded.
        /// </summary>
        public string? AuthorityItemId { get; set; } = null;

        /// <summary>
        /// Proposal the call became, or null.
        /// </summary>
        public string? ProposalId { get; set; } = null;

        /// <summary>
        /// How the call ended.
        /// </summary>
        public AgentActResultEnum Result { get; set; } = AgentActResultEnum.Started;

        /// <summary>
        /// Code of the refusal or the failure, or null.
        /// </summary>
        public string? ErrorCode { get; set; } = null;

        /// <summary>
        /// Identifier of what the call made or changed, or null when the call names none.
        /// </summary>
        public string? SubjectId { get; set; } = null;

        /// <summary>
        /// One line that says what was asked, as a proposal would show it. Null for a read.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// Milliseconds the call took, or null while no end is recorded.
        /// </summary>
        public long? DurationMs { get; set; } = null;

        /// <summary>
        /// When the call arrived (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.AgentActIdPrefix, 24);

        #endregion
    }
}
