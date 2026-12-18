namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The task.changed event: a task was made or changed state.
    /// </summary>
    public class AgentTaskChange
    {
        /// <summary>
        /// Event type.
        /// </summary>
        public const string EventType = "task.changed";

        /// <summary>
        /// Task id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What it asks for.
        /// </summary>
        public AgentTaskKindEnum Kind { get; set; } = AgentTaskKindEnum.Question;

        /// <summary>
        /// The state it has now.
        /// </summary>
        public AgentTaskStateEnum State { get; set; } = AgentTaskStateEnum.Submitted;

        /// <summary>
        /// Employee that does it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Employee that asked.
        /// </summary>
        public string? CallerEmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The change of a task.
        /// </summary>
        /// <param name="task">Task.</param>
        /// <returns>The change.</returns>
        public static AgentTaskChange Of(AgentTask task)
        {
            return new AgentTaskChange
            {
                Id = task.Id, TenantId = task.TenantId, Kind = task.Kind, State = task.State, EmployeeId = task.EmployeeId, CallerEmployeeId = task.CallerEmployeeId, LineageId = task.LineageId
            };
        }
    }
}
