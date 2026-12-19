namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One step in the life of a finding: who did what, and what it says.
    /// </summary>
    public class FindingEvent
    {
        /// <summary>
        /// Unique identifier (fne_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.FindingEventIdPrefix, 24);

        /// <summary>
        /// The finding (fnd_).
        /// </summary>
        public string FindingId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Position in the history, from 1.
        /// </summary>
        public int Sequence { get; set; } = 0;

        /// <summary>
        /// What was done.
        /// </summary>
        public FindingActEnum Act { get; set; } = FindingActEnum.Filed;

        /// <summary>
        /// State after the step.
        /// </summary>
        public FindingStateEnum State { get; set; } = FindingStateEnum.Open;

        /// <summary>
        /// The answer, when the step is one.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// What the step says.
        /// </summary>
        public string? Text { get; set; } = null;

        /// <summary>
        /// Employee that did it (emp_), or null.
        /// </summary>
        public string? ActorEmployeeId { get; set; } = null;

        /// <summary>
        /// Person that did it (usr_), or null.
        /// </summary>
        public string? ActorUserId { get; set; } = null;

        /// <summary>
        /// Mission in which it was done (msn_), or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// When (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
