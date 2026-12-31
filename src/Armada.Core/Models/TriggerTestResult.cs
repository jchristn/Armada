namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a sample payload would start and under which part of the authority, and the fire when the test fired.
    /// </summary>
    public class TriggerTestResult
    {
        /// <summary>
        /// The trigger.
        /// </summary>
        public string TriggerId { get; set; } = String.Empty;

        /// <summary>
        /// Whether the sample would be taken: Accepted, or Ignored with the reason in Explanation.
        /// </summary>
        public TriggerFireOutcomeEnum Outcome { get; set; } = TriggerFireOutcomeEnum.Accepted;

        /// <summary>
        /// What would start.
        /// </summary>
        public TriggerStartKindEnum? WouldStart { get; set; } = null;

        /// <summary>
        /// The employee whose authority it runs under.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee's name.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The employee that would do the dispatched work, when the trigger names one.
        /// </summary>
        public string? WorkEmployeeName { get; set; } = null;

        /// <summary>
        /// The part of the authority its runs may use.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AuthorityKindEnum> AuthorityKinds { get; set; } = new List<AuthorityKindEnum>();

        /// <summary>
        /// For an intake rule, the objective the sample becomes: its source id, title, kind and priority.
        /// </summary>
        public string? ObjectiveSourceId { get; set; } = null;

        /// <summary>
        /// Title of that objective.
        /// </summary>
        public string? ObjectiveTitle { get; set; } = null;

        /// <summary>
        /// Kind of that objective after the label mappings.
        /// </summary>
        public ObjectiveKindEnum? ObjectiveKind { get; set; } = null;

        /// <summary>
        /// Priority of that objective after the label mappings.
        /// </summary>
        public ObjectivePriorityEnum? ObjectivePriority { get; set; } = null;

        /// <summary>
        /// The text the employee would receive, wrapped as untrusted content.
        /// </summary>
        public string? Delivered { get; set; } = null;

        /// <summary>
        /// One sentence on what would happen, or why nothing would.
        /// </summary>
        public string Explanation { get; set; } = String.Empty;

        /// <summary>
        /// The fire, when the test fired.
        /// </summary>
        public TriggerFire? Fire { get; set; } = null;
    }
}
