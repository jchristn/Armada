namespace Armada.Core.Models
{
    /// <summary>
    /// The answer to withdrawing an employee's MCP tool (AG-4.15).
    /// </summary>
    public class EmployeeToolWithdrawal
    {
        /// <summary>
        /// Whether the employee was offered as a tool.
        /// </summary>
        public bool Withdrawn { get; set; } = false;
    }
}
