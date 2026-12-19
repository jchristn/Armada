namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One step in the history of an escalation.
    /// </summary>
    public class EscalationStep
    {
        /// <summary>
        /// Step id (ess_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.EscalationStepIdPrefix, 24);

        /// <summary>
        /// Escalation.
        /// </summary>
        public string EscalationId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Position, from 1.
        /// </summary>
        public int Sequence { get; set; } = 0;

        /// <summary>
        /// What happened.
        /// </summary>
        public EscalationStepEnum Step { get; set; } = EscalationStepEnum.Raised;

        /// <summary>
        /// The employee that did it, or null.
        /// </summary>
        public string? ByEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who did it, or null.
        /// </summary>
        public string? ByUserId { get; set; } = null;

        /// <summary>
        /// The employee it went to, or null for a person or an end.
        /// </summary>
        public string? ToEmployeeId { get; set; } = null;

        /// <summary>
        /// The reason or the answer, or null.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// When (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
