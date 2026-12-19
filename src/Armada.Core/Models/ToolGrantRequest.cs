namespace Armada.Core.Models
{
    /// <summary>
    /// Grants a tool server to an employee (AG-6.10).
    /// </summary>
    public class ToolGrantRequest
    {
        /// <summary>
        /// The server, by id (tls_) or name.
        /// </summary>
        public string? ToolServerId { get; set; } = null;
    }
}
