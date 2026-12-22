namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A hire request: a hire outside the hirer's limits, stored as a proposal that a person approves, edits or denies.
    /// </summary>
    public class HireRequestRecord
    {
        /// <summary>
        /// Id of the proposal (aap_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// State.
        /// </summary>
        public ProposalStatusEnum Status { get; set; } = ProposalStatusEnum.Pending;

        /// <summary>
        /// The employee that asked to hire.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Its name, when it still exists.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Conversation it was asked in, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Lineage it was asked in, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The hire asked for.
        /// </summary>
        public HireRequest Hire { get; set; } = new HireRequest();

        /// <summary>
        /// One line on what it asks.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// The ArgumentsBasis of the hire as it is asked now. An approval sends it back, so it runs only the hire that was read.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;

        /// <summary>
        /// Why it needs a person: the guard or the missing authority.
        /// </summary>
        public string? ReasonText { get; set; } = null;

        /// <summary>
        /// The authority it lacked, when that is why.
        /// </summary>
        public AuthorityKindEnum? MissingKind { get; set; } = null;

        /// <summary>
        /// Who answered it, or null.
        /// </summary>
        public string? DecidedByUserId { get; set; } = null;

        /// <summary>
        /// When it was answered, or null.
        /// </summary>
        public DateTime? DecidedUtc { get; set; } = null;

        /// <summary>
        /// The answer's reason, or null.
        /// </summary>
        public string? DecisionReason { get; set; } = null;

        /// <summary>
        /// What the approved hire returned, or why it failed.
        /// </summary>
        public string? ResultText { get; set; } = null;

        /// <summary>
        /// When it was asked.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
