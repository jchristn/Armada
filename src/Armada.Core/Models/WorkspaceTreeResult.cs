namespace Armada.Core.Models
{
    using Armada.Core.Services;

    /// <summary>
    /// Result of listing one workspace directory: one page of its direct children (directories first, then files, each
    /// by name). The page is cut on the host that has the checkout (the Admiral or a Harbor).
    /// </summary>
    public class WorkspaceTreeResult : PagedReply
    {
        /// <summary>
        /// Vessel identifier.
        /// </summary>
        public string VesselId { get; set; } = string.Empty;

        /// <summary>
        /// Absolute workspace root path.
        /// </summary>
        public string RootPath { get; set; } = string.Empty;

        /// <summary>
        /// Current directory relative path using forward slashes.
        /// Empty means the workspace root.
        /// </summary>
        public string CurrentPath { get; set; } = string.Empty;

        /// <summary>
        /// Parent directory relative path, or null at root.
        /// </summary>
        public string? ParentPath { get; set; }

        /// <summary>
        /// One page of the direct child entries of the current directory.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page; MaxResults, Skip, ContinuationToken, TotalRecords describe the rest")]
        public List<WorkspaceTreeEntry> Entries { get; set; } = new List<WorkspaceTreeEntry>();
    }
}
