namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Which captains run the work of an employee in a manifest. Captains and logins are named by name, so that a file moves between Admirals.
    /// </summary>
    public class ManifestRouting
    {
        /// <summary>
        /// Name or id of the captain that runs its work when nothing else decides.
        /// </summary>
        public string? DefaultCaptain { get; set; } = null;

        /// <summary>
        /// How a captain is chosen among those that fit.
        /// </summary>
        public CaptainSelectionStrategyEnum? SelectionStrategy { get; set; } = null;

        /// <summary>
        /// What happens when the captains of a priority are busy.
        /// </summary>
        public EmployeePriorityAvailabilityEnum? PriorityAvailability { get; set; } = null;

        /// <summary>
        /// What happens when no priority has a captain.
        /// </summary>
        public EmployeePriorityExhaustionEnum? PriorityExhaustion { get; set; } = null;

        /// <summary>
        /// Captain priorities, in order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ManifestCaptainMatcher> CaptainPriorities { get; set; } = new List<ManifestCaptainMatcher>();

        /// <summary>
        /// Captains to move up to when a stage fails, in order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ManifestCaptainMatcher> Ladder { get; set; } = new List<ManifestCaptainMatcher>();

        /// <summary>
        /// Time to wait for the first output of a run, in milliseconds.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Time budget of a stage, in minutes.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// What happens when a stage runs over its budget.
        /// </summary>
        public StageOverrunActionEnum? OverrunAction { get; set; } = null;
    }
}
