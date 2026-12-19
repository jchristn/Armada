namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One mapping of an intake rule (AG-5.8): an issue or pull request label that sets the kind or the priority of the
    /// objective it becomes.
    /// </summary>
    public class TriggerLabelMapping
    {
        /// <summary>
        /// The label, matched without regard to case.
        /// </summary>
        public string Label { get; set; } = String.Empty;

        /// <summary>
        /// The objective's kind when the label is present, or null to leave it.
        /// </summary>
        public ObjectiveKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// The objective's priority when the label is present, or null to leave it.
        /// </summary>
        public ObjectivePriorityEnum? Priority { get; set; } = null;
    }
}
