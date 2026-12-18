namespace Armada.Server.Mcp.Tools
{
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of the tool server tools (AG-6.10). The fields of <see cref="ToolServerRequest"/> are read from the same
    /// object.
    /// </summary>
    public class ToolServerToolArgs : ToolServerRequest
    {
        /// <summary>
        /// Tool server id (tls_) or name.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// Employee id (emp_) or name.
        /// </summary>
        public string? EmployeeId { get; set; } = null;
    }
}
