namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A task with its history, oldest step first.
    /// </summary>
    public class AgentTaskDetail
    {
        /// <summary>
        /// The task.
        /// </summary>
        public AgentTask Task { get; set; } = new AgentTask();

        /// <summary>
        /// Its history, at most 200 steps, oldest first.
        /// </summary>
        [CollectionBound(AgentTaskService.MaxEvents)]
        public List<AgentTaskEvent> Events { get; set; } = new List<AgentTaskEvent>();

        /// <summary>
        /// The fan-out the task is a branch of, or null.
        /// </summary>
        public AgentTaskFanOut? FanOut { get; set; } = null;
    }
}
