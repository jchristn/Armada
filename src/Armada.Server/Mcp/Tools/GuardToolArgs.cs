namespace Armada.Server.Mcp.Tools
{
    /// <summary>
    /// Arguments of explain_guard.
    /// </summary>
    internal sealed class GuardToolArgs
    {
        /// <summary>
        /// One guard, or null for all.
        /// </summary>
        public string? Guard { get; set; } = null;

        /// <summary>
        /// Employee it is about.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage it is about.
        /// </summary>
        public string? LineageId { get; set; } = null;
    }
}
