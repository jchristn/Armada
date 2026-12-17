namespace Armada.Server.Mcp
{
    /// <summary>
    /// Arguments for the list_vessel_dependencies MCP tool.
    /// </summary>
    public class VesselDependencyListArgs : PagingArgs
    {
        /// <summary>
        /// Vessel identifier (vsl_ prefix).
        /// </summary>
        public string VesselId { get; set; } = string.Empty;
    }
}
