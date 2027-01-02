namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A worktree that kept a mission from its branch and that the dock rows do not show, so that the mission waits for it
    /// without asking for a dock again on every dispatch pass.
    /// </summary>
    internal sealed class RememberedBranchHold
    {
        /// <summary>Harbor whose host has the worktree, or null for the Admiral's own host.</summary>
        internal string? HarborId { get; set; } = null;

        /// <summary>The worktree.</summary>
        internal BranchHolder Holder { get; set; } = null!;

        /// <summary>Path of the worktree on its host, as git gave it. Never shown.</summary>
        internal string? Path { get; set; } = null;

        /// <summary>
        /// Whether the dock's row says itself that it has the branch. Then the row is read again, and git is not asked.
        /// </summary>
        internal bool FromRow { get; set; } = false;

        /// <summary>
        /// Whether only git's refusal named the worktree. Git's list does not show a branch that an unfinished rebase holds, so
        /// only another attempt can tell when it is free.
        /// </summary>
        internal bool FromRefusalOnly { get; set; } = false;

        /// <summary>When this was last confirmed (UTC).</summary>
        internal DateTime ConfirmedUtc { get; set; } = DateTime.UtcNow;
    }
}
