namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The worktree that has the branch a mission needs. Git checks a branch out in one worktree only, so the mission waits for
    /// it. Either a dock of Armada, or any other worktree, which is known by its path only.
    /// </summary>
    public class BranchHolder
    {
        /// <summary>
        /// Branch.
        /// </summary>
        public string BranchName { get; set; } = "";

        /// <summary>
        /// The dock that has the branch, or null for a worktree that is no dock the reader may see.
        /// </summary>
        public Dock? Dock { get; set; } = null;

        /// <summary>
        /// The mission the dock was made for, or null when it is not known.
        /// </summary>
        public MissionSummary? Mission { get; set; } = null;

        /// <summary>
        /// Name of the Harbor whose host has the worktree, or null for the Admiral's own host.
        /// </summary>
        public string? HarborName { get; set; } = null;

        /// <summary>
        /// Path of the worktree relative to the docks folder of its host, or null when a dock names it.
        /// </summary>
        public string? RelativePath { get; set; } = null;

        /// <summary>
        /// Why Armada does not remove the worktree by itself, or null.
        /// </summary>
        public string? KeptBecause { get; set; } = null;

        /// <summary>
        /// Since when the branch is known to be held (UTC).
        /// </summary>
        public DateTime SinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether the worktree was released just now, so the request can be repeated.
        /// </summary>
        public bool Released { get; set; } = false;
    }
}
