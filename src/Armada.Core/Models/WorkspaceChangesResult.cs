namespace Armada.Core.Models
{
    using Armada.Core.Services;

    /// <summary>
    /// Working tree change summary for a vessel workspace: branch state and one page of changed files in git status
    /// order. git status has no paging of its own, so the whole status is read and the page is cut from it;
    /// TotalRecords is exact.
    /// </summary>
    public class WorkspaceChangesResult : PagedReply
    {
        /// <summary>
        /// Current branch name, if available.
        /// </summary>
        public string BranchName { get; set; } = string.Empty;

        /// <summary>
        /// True if the working tree has any local changes.
        /// </summary>
        public bool IsDirty { get; set; }

        /// <summary>
        /// Number of commits ahead of the remote tracking branch.
        /// </summary>
        public int CommitsAhead { get; set; }

        /// <summary>
        /// Number of commits behind the remote tracking branch.
        /// </summary>
        public int CommitsBehind { get; set; }

        /// <summary>
        /// One page of changed files.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxPageSize, Reason = "One page; MaxResults, Skip, ContinuationToken, TotalRecords describe the rest")]
        public List<WorkspaceChangeEntry> Changes { get; set; } = new List<WorkspaceChangeEntry>();

        /// <summary>
        /// Optional git inspection error.
        /// </summary>
        public string? Error { get; set; }
    }
}
