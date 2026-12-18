namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An employee offered as a tool on the Admiral's MCP server (AG-4.15), under a name of its own.
    /// </summary>
    public class EmployeeTool
    {
        /// <summary>
        /// The employee.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The tool name: employee_ and the handle unless renamed, never beginning armada_.
        /// </summary>
        public string ToolName { get; set; } = String.Empty;

        /// <summary>
        /// The description of the tool. Null takes the employee's.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// The person who named it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
