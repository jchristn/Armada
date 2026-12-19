namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Dock and worktree operations: the shared bare clone, worktrees (docks), a dock's own commits and local branches, and repository shape checks. One of the four parts of <see cref="IGitService"/> (R17-3.3); a consumer that needs only this part depends
    /// on it alone.
    /// </summary>
    public interface IDockGitOperations
    {
        /// <summary>
        /// Clone a repository as a bare repo.
        /// </summary>
        /// <param name="repoUrl">Remote repository URL.</param>
        /// <param name="localPath">Local path for the bare clone.</param>
        /// <param name="token">Cancellation token.</param>
        Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default);

        /// <summary>
        /// Create a git worktree from a bare repository.
        /// </summary>
        /// <param name="repoPath">Path to the bare repository.</param>
        /// <param name="worktreePath">Path for the new worktree.</param>
        /// <param name="branchName">Branch name to create and checkout.</param>
        /// <param name="baseBranch">Base branch to create from.</param>
        /// <param name="token">Cancellation token.</param>
        Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default);

        /// <summary>
        /// Create a git worktree like <see cref="CreateWorktreeAsync"/>, but from refs the caller fetched already: the
        /// repository is not fetched again. The merge queue fetches once per vessel and target branch in a pass and
        /// builds each entry's integration worktree with this. Implementations without a separate fetch step create the
        /// worktree the usual way.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="worktreePath">Path for the new worktree.</param>
        /// <param name="branchName">Branch name to create and checkout.</param>
        /// <param name="baseBranch">Base branch to create from.</param>
        /// <param name="token">Cancellation token.</param>
        Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default);

        /// <summary>
        /// Remove a git worktree.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree to remove.</param>
        /// <param name="token">Cancellation token.</param>
        Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// Repair a worktree by resetting it to a clean state.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="token">Cancellation token.</param>
        Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// Check if a path is a valid git repository.
        /// </summary>
        /// <param name="path">Path to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the path is a git repository.</returns>
        Task<bool> IsRepositoryAsync(string path, CancellationToken token = default);

        /// <summary>
        /// Delete a local branch from a repository.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="branchName">Branch name to delete.</param>
        /// <param name="token">Cancellation token.</param>
        Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default);

        /// <summary>
        /// Prune stale worktree registrations (entries for worktrees whose directories no longer exist).
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="token">Cancellation token.</param>
        Task PruneWorktreesAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Ensure a local branch exists in the repository.
        /// If the matching remote branch exists, sync from it. Otherwise create the branch
        /// from the repository's effective default branch or another available base ref.
        /// Returns false only when the repository has no usable branch history yet.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="branchName">Branch name to ensure.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the branch exists or was created; false if the repo has no commits/branches.</returns>
        Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default);

        /// <summary>
        /// Check if a path is registered as a git worktree.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="worktreePath">Path to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the path is a registered worktree.</returns>
        Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default);

        /// <summary>
        /// List the worktrees registered in a repository (git worktree list --porcelain), including the main entry.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registered worktrees, or null when this git service cannot list them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git fails.</exception>
        Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Summarize the working tree (git status --porcelain): modified tracked files and untracked files.
        /// </summary>
        /// <param name="repoPath">Working tree path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The working tree status.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git status fails (for example on a bare repository).</exception>
        Task<GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Remove untracked files that are not ignored (git clean -fd) and return their paths. Tracked changes and ignored
        /// files are left as they are. Landing uses it for scratch a review stage leaves in its dock.
        /// </summary>
        /// <param name="worktreePath">Working tree path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removed paths, relative to the working tree.</returns>
        /// <exception cref="ArgumentNullException">Thrown when worktreePath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git fails.</exception>
        Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// Stage and commit every change in a worktree (respecting .gitignore and the repository's exclude rules), so
        /// work a captain left uncommitted is not lost. Untracked scratch files (see <see cref="ScratchFileMatcher"/>)
        /// are left in the worktree, uncommitted. Uses the repository's git identity, falling back to "Armada" when
        /// none is configured.
        /// </summary>
        /// <param name="worktreePath">Worktree path.</param>
        /// <param name="message">Commit message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a commit was made; false when there was nothing to commit, or only scratch files.</returns>
        /// <exception cref="ArgumentNullException">Thrown when worktreePath or message is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git cannot commit (for example a failing hook).</exception>
        Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default);

        /// <summary>
        /// Take every uncommitted change out of a worktree without losing it: store the changes, scratch files included, as a
        /// commit on top of HEAD under a ref of its own, then return the worktree to HEAD. Ignored files stay. The branch does not
        /// change.
        /// </summary>
        /// <param name="worktreePath">Worktree path.</param>
        /// <param name="refName">Full name of the ref that keeps them, such as refs/armada/left/msn_x.</param>
        /// <param name="message">Commit message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was set aside, or null when the worktree was clean.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git fails. The changes are then still in the worktree.</exception>
        Task<GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default);

        /// <summary>
        /// Get the checked-out branch name (git symbolic-ref --short HEAD).
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branch name, or null when HEAD is detached or cannot be read.</returns>
        Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Check whether a path is a bare git repository (git rev-parse --is-bare-repository).
        /// </summary>
        /// <param name="path">Path to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for a bare repository; false for a working tree or a non-repository.</returns>
        Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default);
    }
}
