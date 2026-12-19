namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a wake turn reports once, through armada_submit_wake_outcome (AG-5.9).
    /// </summary>
    public class WakeOutcomeRequest
    {
        /// <summary>
        /// The wake (wak_ prefix). It may be left out when the run holds one wake.
        /// </summary>
        public string? WakeId { get; set; } = null;

        /// <summary>
        /// Quiet, Acted, Attention, Escalated or Failed. Skipped and Unreported are the server's to record.
        /// </summary>
        public WakeOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// What it found and did, in a short paragraph. Required.
        /// </summary>
        public string? Summary { get; set; } = null;

        /// <summary>
        /// For Attention or Escalated: the condition that needs a person or a manager. Required for those two.
        /// </summary>
        public string? Condition { get; set; } = null;

        /// <summary>
        /// When to wake next, in minutes from now. It is kept within the order's minimum and maximum interval.
        /// </summary>
        public int? NextWakeMinutes { get; set; } = null;

        /// <summary>
        /// When to wake next, as an instant. It is kept within the order's minimum and maximum interval.
        /// </summary>
        public DateTime? NextWakeUtc { get; set; } = null;
    }
}
