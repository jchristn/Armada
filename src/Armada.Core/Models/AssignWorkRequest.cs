namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a manager assigns to one of its direct reports with <c>assign_work</c>.
    /// </summary>
    public class AssignWorkRequest
    {
        /// <summary>
        /// The direct report, by id (emp_) or name. Leave it empty when <see cref="Employees"/> names several.
        /// </summary>
        public string Employee { get; set; } = String.Empty;

        /// <summary>
        /// Several direct reports, by id or name, for a fan-out: each gets the same assignment, up to the fan-out width, and the
        /// results come back as one completion notice. Null or empty for a single assignment.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string>? Employees { get; set; } = null;

        /// <summary>
        /// How a fan-out joins: All (default), Any, or Quorum of <see cref="Quorum"/>.
        /// </summary>
        public JoinPolicyEnum? Join { get; set; } = null;

        /// <summary>
        /// Assignments that must complete for a Quorum join.
        /// </summary>
        public int? Quorum { get; set; } = null;

        /// <summary>
        /// Minutes the fan-out waits for its join before it times out and cancels what is still running. Default 1440 (a day).
        /// </summary>
        public int? TimeLimitMinutes { get; set; } = null;

        /// <summary>
        /// What is assigned: Objective, Voyage, Mission or Question.
        /// </summary>
        public AgentTaskKindEnum Kind { get; set; } = AgentTaskKindEnum.Question;

        /// <summary>
        /// Short title. A question without one takes its first line.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What to do or answer.
        /// </summary>
        public string? Instructions { get; set; } = null;

        /// <summary>
        /// Objective (obj_), required for an objective, optional otherwise.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Vessel (vsl_), required for a voyage or a mission.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Pipeline id or name for a voyage. Null takes the vessel's.
        /// </summary>
        public string? Pipeline { get; set; } = null;
    }
}
