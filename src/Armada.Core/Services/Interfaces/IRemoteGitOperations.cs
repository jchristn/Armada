namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Remote and fetch operations: fetching and pulling, and what branches the remote and clone have and how far they diverge. One of the four parts of <see cref="IGitService"/> (R17-3.3); a consumer that needs only this part depends
    /// on it alone.
    /// </summary>
    public interface IRemoteGitOperations
    {
        /// <summary>
        /// Fetch latest changes from remote.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="token">Cancellation token.</param>
        Task FetchAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Pull latest changes from remote into a working directory.
        /// </summary>
        /// <param name="workingDirectory">Path to the working directory.</param>
        /// <param name="token">Cancellation token.</param>
        Task PullAsync(string workingDirectory, CancellationToken token = default);

        /// <summary>
        /// Check if a local branch exists in the repository.
        /// </summary>
        /// <param name="repoPath">Path to the repository.</param>
        /// <param name="branchName">Branch name to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if the branch exists.</returns>
        Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default);

        /// <summary>
        /// List local branches with their tip commit and ahead/behind position relative to the default branch.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch to measure divergence against.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branches, default branch first, then by name.</returns>
        Task<IReadOnlyList<BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default);

        /// <summary>
        /// List local branches with their tip commit, without measuring divergence (Ahead and Behind stay zero).
        /// Each name is the path under refs/heads.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch, flagged in the result.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branches, default branch first, then by name.</returns>
        Task<IReadOnlyList<BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default);

        /// <summary>
        /// Fill Ahead and Behind on each branch relative to the default branch (one git command per non-default branch).
        /// The comparison uses the refs/heads form of each name. A branch whose divergence cannot be read keeps zeros.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch to measure against.</param>
        /// <param name="branches">Branches to measure.</param>
        /// <param name="token">Cancellation token.</param>
        Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<BranchInfo> branches, CancellationToken token = default);

        /// <summary>
        /// Fetch every configured remote with pruning (git fetch --all --prune) without changing any repository
        /// configuration. Intended for a user's own checkout, where Armada must not rewrite the remote refspec.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the fetch fails.</exception>
        /// <exception cref="TimeoutException">Thrown when the fetch does not finish in time.</exception>
        Task FetchRemotesAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Fetch one branch from origin into its remote-tracking ref (refs/remotes/origin/{branch}) and nothing else.
        /// Landing uses this instead of <see cref="FetchRemotesAsync"/> because docks of every vessel on one repository
        /// share one clone: a full fetch rewrites every other vessel's remote-tracking refs and fails with "cannot lock
        /// ref" when another vessel lands at the same moment. Falls back to a full fetch when the narrow one cannot run.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="branch">Branch name on origin.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when repoPath or branch is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when neither fetch succeeds.</exception>
        Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default);

        /// <summary>
        /// Resolve a branch to the full SHA of its tip commit, trying refs/heads/{branch}, then
        /// refs/remotes/origin/{branch}, then the name as given (a full commit id, a tag, HEAD). Works on bare
        /// repositories as well as working trees.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="branch">Branch name or full commit id (see <see cref="Armada.Core.Services.GitRevisionNames"/>).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The full commit SHA, or null when nothing resolves to a commit (unknown branch, empty repository).</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath or branch is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when branch is not a safe branch name or commit id.</exception>
        Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default);
    }
}
