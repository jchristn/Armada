namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A fan-out with the tasks of its branches.
    /// </summary>
    public class AgentTaskFanOutDetail
    {
        /// <summary>
        /// The fan-out.
        /// </summary>
        public AgentTaskFanOut FanOut { get; set; } = new AgentTaskFanOut();

        /// <summary>
        /// One task for each branch, in the order the employees were named.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AgentTask> Tasks { get; set; } = new List<AgentTask>();
    }
}
