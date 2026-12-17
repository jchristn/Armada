namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP arguments for list_handoff_artifacts.
    /// </summary>
    public class HandoffArtifactListArgs : PagingArgs
    {
        /// <summary>
        /// Mission ID (msn_ prefix).
        /// </summary>
        public string MissionId { get; set; } = "";
    }
}
