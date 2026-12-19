namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The tool servers a run gets and the granted ones it does not (AG-6.10).
    /// </summary>
    public class ToolServerLaunchSet
    {
        /// <summary>
        /// What the run's MCP configuration receives.
        /// </summary>
        [CollectionBound(EmployeeToolGrant.MaxPerEmployee, Reason = "One per grant of the employee")]
        public List<ToolServerLaunchEntry> Entries { get; set; } = new List<ToolServerLaunchEntry>();

        /// <summary>
        /// Granted servers left out, with the reason.
        /// </summary>
        [CollectionBound(EmployeeToolGrant.MaxPerEmployee, Reason = "One per grant of the employee")]
        public List<ToolServerLaunchSkip> Skipped { get; set; } = new List<ToolServerLaunchSkip>();
    }
}
