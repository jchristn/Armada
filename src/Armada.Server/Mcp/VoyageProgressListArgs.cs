namespace Armada.Server.Mcp
{
    /// <summary>
    /// MCP tool arguments for list_voyage_progress.
    /// </summary>
    public class VoyageProgressListArgs : PagingArgs
    {
        /// <summary>
        /// Optional voyage status. Null for the active voyages (InProgress, then Open).
        /// </summary>
        public string? Status { get; set; }

        /// <summary>
        /// CreatedDescending (default) or CreatedAscending.
        /// </summary>
        public string? Order { get; set; }

        /// <summary>
        /// True to add Blockers (VoyageBlockerReport, R17-6.3): why the voyage is not finished.
        /// </summary>
        public bool? IncludeBlockers { get; set; }
    }
}
