namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One employee offered to a caller as an MCP tool (AG-4.15).
    /// </summary>
    public class EmployeeToolOffer
    {
        /// <summary>
        /// Tool name.
        /// </summary>
        public string ToolName { get; set; } = String.Empty;

        /// <summary>
        /// Tool description.
        /// </summary>
        public string Description { get; set; } = String.Empty;

        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;
    }
}
