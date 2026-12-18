namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the task list.
    /// </summary>
    public class AgentTaskCriteria
    {
        /// <summary>
        /// Tasks in this state.
        /// </summary>
        public AgentTaskStateEnum? State { get; set; } = null;

        /// <summary>
        /// Tasks of this kind.
        /// </summary>
        public AgentTaskKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Tasks this employee was given or gave.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Tasks of this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Tasks that stand for this voyage.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Tasks that stand for this mission.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Tasks about this objective.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;
    }
}
