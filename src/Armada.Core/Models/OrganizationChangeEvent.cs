namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What the WebSocket sends when an employee is retuned (employee.retuned) or a trial changes (trial.changed). Ids and
    /// counts only: a client reads the record for the rest.
    /// </summary>
    public class OrganizationChangeEvent
    {
        /// <summary>
        /// Event type when an employee is retuned.
        /// </summary>
        public const string RetunedEventType = "employee.retuned";

        /// <summary>
        /// Event type when a trial or shadow run starts, counts or ends.
        /// </summary>
        public const string TrialChangedEventType = "trial.changed";

        /// <summary>
        /// employee.retuned or trial.changed.
        /// </summary>
        public string EventType { get; set; } = RetunedEventType;

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owner of the employee.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Revision written or tried, or null.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Origin of the revision.
        /// </summary>
        public EmployeeRevisionOriginEnum? Origin { get; set; } = null;

        /// <summary>
        /// Classes the retune touched.
        /// </summary>
        [CollectionBound(16, Reason = "One per retune class")]
        public List<RetuneClassEnum> Classes { get; set; } = new List<RetuneClassEnum>();

        /// <summary>
        /// What the retune did.
        /// </summary>
        public RetuneEffectEnum? Effect { get; set; } = null;

        /// <summary>
        /// Trial id (trl_), or null.
        /// </summary>
        public string? TrialId { get; set; } = null;

        /// <summary>
        /// State of the trial, or null.
        /// </summary>
        public RetuneTrialStateEnum? TrialState { get; set; } = null;

        /// <summary>
        /// Outcome of the trial, or null.
        /// </summary>
        public RetuneTrialOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// When (UTC).
        /// </summary>
        public DateTime ChangedUtc { get; set; } = DateTime.UtcNow;
    }
}
