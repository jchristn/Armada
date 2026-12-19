namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the trigger list and the fire list.
    /// </summary>
    public class TriggerCriteria
    {
        /// <summary>
        /// Triggers that are enabled (true) or disabled (false).
        /// </summary>
        public bool? Enabled { get; set; } = null;

        /// <summary>
        /// Triggers whose runs use this employee's authority.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Triggers of this kind.
        /// </summary>
        public TriggerKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Fires of this trigger.
        /// </summary>
        public string? TriggerId { get; set; } = null;

        /// <summary>
        /// Fires received with this outcome.
        /// </summary>
        public TriggerFireOutcomeEnum? Outcome { get; set; } = null;
    }
}
