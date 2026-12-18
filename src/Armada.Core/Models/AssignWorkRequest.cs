namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What a manager assigns to one of its direct reports with <c>assign_work</c>.
    /// </summary>
    public class AssignWorkRequest
    {
        /// <summary>
        /// The direct report, by id (emp_) or name.
        /// </summary>
        public string Employee { get; set; } = String.Empty;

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
