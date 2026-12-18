namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A finding that its author and its addressee disagree about (AG-7.6). Their lowest common manager decides it once, and the decision binds both. Its id is the id of the finding.
    /// </summary>
    public class Dispute : AttributedRecord
    {
        /// <summary>
        /// Id of the finding (fnd_ prefix).
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public DisputeStateEnum State { get; set; } = DisputeStateEnum.Open;

        /// <summary>
        /// What the finding is about, in one line.
        /// </summary>
        public string Subject { get; set; } = String.Empty;

        /// <summary>
        /// Whether the finding blocks the work.
        /// </summary>
        public bool Blocking { get; set; } = true;

        /// <summary>
        /// The employee that raised the finding, and why it stands.
        /// </summary>
        public DisputePosition Author { get; set; } = new DisputePosition();

        /// <summary>
        /// The employee it was addressed to, and why it does not.
        /// </summary>
        public DisputePosition Addressee { get; set; } = new DisputePosition();

        /// <summary>
        /// Who it waits for, or who decided it.
        /// </summary>
        public EscalationLevelEnum Level { get; set; } = EscalationLevelEnum.Person;

        /// <summary>
        /// The employee it waits for, or null when it waits for a person.
        /// </summary>
        public string? HolderEmployeeId { get; set; } = null;

        /// <summary>
        /// When it reached the one it waits for (UTC).
        /// </summary>
        public DateTime HeldSinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The mission whose work the finding is about, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Voyage, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// The person the work runs for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// What makes it the same finding if it is raised again, or null.
        /// </summary>
        public string? FindingKey { get; set; } = null;

        /// <summary>
        /// The decision, or null while it is open.
        /// </summary>
        public DisputeDecisionEnum? Decision { get; set; } = null;

        /// <summary>
        /// Why, or null.
        /// </summary>
        public string? DecisionReason { get; set; } = null;

        /// <summary>
        /// The employee that decided, or null.
        /// </summary>
        public string? DecidedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who decided, or null.
        /// </summary>
        public string? DecidedByUserId { get; set; } = null;

        /// <summary>
        /// When it was decided or cancelled (UTC), or null.
        /// </summary>
        public DateTime? DecidedUtc { get; set; } = null;

        /// <summary>
        /// When it was opened (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
