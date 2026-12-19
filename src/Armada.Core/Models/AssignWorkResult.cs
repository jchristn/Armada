namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What <c>assign_work</c> did: the task it made, or why it made none.
    /// </summary>
    public class AssignWorkResult
    {
        /// <summary>
        /// Ok, or what kind of refusal.
        /// </summary>
        public EmployeeWriteStatusEnum Status { get; set; } = EmployeeWriteStatusEnum.Ok;

        /// <summary>
        /// The task, when one was made.
        /// </summary>
        public AgentTask? Task { get; set; } = null;

        /// <summary>
        /// The fan-out, when the act named several direct reports.
        /// </summary>
        public AgentTaskFanOut? FanOut { get; set; } = null;

        /// <summary>
        /// Every task the act made: one, or one for each branch of a fan-out.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AgentTask> Tasks { get; set; } = new List<AgentTask>();

        /// <summary>
        /// Why nothing was made.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// Code of the refusal from the error registry, or null.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// The authority decision that refused the dispatch, or null.
        /// </summary>
        public AuthorityDecision? Decision { get; set; } = null;
    }
}
