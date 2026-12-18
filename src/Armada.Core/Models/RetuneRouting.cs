namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The Routing class of a retune: captain priorities, ladder, default captain, strategy and time limits. A member left null keeps
    /// the value in use. An empty string clears DefaultCaptainId, and an empty list clears CaptainPriorities or Ladder.
    /// </summary>
    public class RetuneRouting
    {
        /// <summary>
        /// Preferred captain; an empty string clears it.
        /// </summary>
        public string? DefaultCaptainId { get; set; } = null;

        /// <summary>
        /// Ordered captain classes.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// Ordered ladder rungs.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? Ladder { get; set; } = null;

        /// <summary>
        /// Selection strategy.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// What to do when a captain class is unavailable.
        /// </summary>
        public EmployeePriorityAvailabilityEnum? PriorityAvailability { get; set; } = null;

        /// <summary>
        /// What to do when every captain class is exhausted.
        /// </summary>
        public EmployeePriorityExhaustionEnum? PriorityExhaustion { get; set; } = null;

        /// <summary>
        /// First-response timeout in milliseconds, 1000 to 1800000.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Stage budget in minutes, 1 to 1440.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// What to do when a stage exceeds its budget.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;
    }
}
