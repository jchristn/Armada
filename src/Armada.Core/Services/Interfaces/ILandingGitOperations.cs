namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Landing and branch publication: verified pushes and fast-forwards, merges, pull requests and auto-merge, and remote branch cleanup. One of the four parts of <see cref="IGitService"/> (R17-3.3); a consumer that needs only this part depends
    /// on it alone.
    /// </summary>
    public interface ILandingGitOperations
    {
        /// <summary>Refuse publication when the candidate inherits unpublished commits from a mapped developer checkout.</summary>
        Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default);

        /// <summary>Publish exactly a verified commit, without merging or modifying a developer checkout.</summary>
        Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default);

        /// <summary>Fast-forward a clean target checkout to exactly the verified commit; never create a new merge.</summary>
        Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default);

        /// <summary>
        /// Push a branch to the remote.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="remoteName">Remote name.</param>
        /// <param name="token">Cancellation token.</param>
        Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default);

        /// <summary>
        /// Create a pull request using the gh CLI.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="title">PR title.</param>
        /// <param name="body">PR body.</param>
        /// <param name="baseBranch">Branch to merge into, or null for the repository's default branch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>PR URL; the URL of the open pull request when the branch has one already.</returns>
        Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default);

        /// <summary>
        /// Delete a branch from the remote origin.
        /// Executes: git push origin --delete {branchName}
        /// </summary>
        /// <param name="repoPath">Path to a repository with the remote configured.</param>
        /// <param name="branchName">Remote branch name to delete.</param>
        /// <param name="token">Cancellation token.</param>
        Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default);

        /// <summary>
        /// Enable auto-merge on a pull request using the gh CLI.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree (for gh context).</param>
        /// <param name="prUrl">PR URL to auto-merge.</param>
        /// <param name="token">Cancellation token.</param>
        Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default);

        /// <summary>
        /// Merge a branch from a source repository into the current branch of a target working directory.
        /// Fetches the branch from sourceRepoPath and merges it into targetWorkDir.
        /// </summary>
        /// <param name="targetWorkDir">The user's local working directory.</param>
        /// <param name="sourceRepoPath">Path to the bare repo containing the branch.</param>
        /// <param name="branchName">Branch name to fetch and merge.</param>
        /// <param name="targetBranch">Target branch to checkout before merging (e.g. "main", "develop"). If null, uses current branch.</param>
        /// <param name="commitMessage">Optional custom merge commit message. If null, uses default.</param>
        /// <param name="token">Cancellation token.</param>
        Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default);

        /// <summary>
        /// Get the list of files with unresolved merge conflicts (unmerged paths) in a worktree.
        /// Returns an empty list when the working tree is clean, and also when git cannot list the files; use
        /// <see cref="ListConflictedFilesAsync"/> to tell the two apart.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Repository-relative paths of conflicted files.</returns>
        Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// List the files with unresolved merge conflicts (unmerged paths) in a worktree, and throw when git cannot
        /// list them.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Repository-relative paths of conflicted files; empty when there are none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when worktreePath is null or empty.</exception>
        /// <exception cref="GitCommandException">Thrown when git fails.</exception>
        Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// Read the state of a pull request using the gh CLI. Any failure to read it is Unknown.
        /// </summary>
        /// <param name="workingDirectory">Path to a repo for gh context.</param>
        /// <param name="prUrl">PR URL to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state.</returns>
        Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default);

        /// <summary>
        /// Push a named local branch to the remote.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="branchName">Branch to push.</param>
        /// <param name="remoteName">Remote name.</param>
        /// <param name="token">Cancellation token.</param>
        Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default);

        /// <summary>
        /// Merge one branch into another within a repository, optionally pushing the updated target.
        /// </summary>
        /// <param name="repoPath">Bare repository path.</param>
        /// <param name="sourceBranch">Branch to merge from.</param>
        /// <param name="targetBranch">Branch to merge into.</param>
        /// <param name="push">Whether to push the target branch after a successful merge.</param>
        /// <param name="token">Cancellation token.</param>
        Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default);

        /// <summary>
        /// Advance a local branch to include a produced commit without rewinding newer work. Divergent work is
        /// preserved under refs/armada/stage-commits/&lt;commit&gt; and the update is refused. Unlike <c>git branch -f</c>, this uses
        /// <c>git update-ref</c>, which tolerates a branch that is currently checked out (or detached) in a
        /// worktree that shares the same repository. Used by pipeline stage handoff to lift a prior stage's
        /// produced commit -- resolved from a detached dock's live HEAD -- onto the shared branch ref so the
        /// next stage's checkout sees the work.
        /// </summary>
        /// <param name="worktreePath">A worktree (or repository) path that shares the target branch's repository.</param>
        /// <param name="branchName">Branch name to advance (without the refs/heads/ prefix).</param>
        /// <param name="commitHash">Commit hash the branch ref should point to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the commit is included (possibly already); false when inputs were missing, commits diverged, or the update failed.</returns>
        Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default);

        /// <summary>
        /// Merge one commit into the worktree's current branch with a merge commit. A commit the branch already contains
        /// changes nothing. A commit the repository lacks is fetched from origin's <paramref name="fetchBranch"/> first,
        /// when one is given. A conflicting merge is aborted, so the worktree is never left mid-merge; the conflicted
        /// files are reported. Uses the repository's git identity, falling back to "Armada" when none is configured.
        /// </summary>
        /// <param name="worktreePath">Worktree path.</param>
        /// <param name="commitHash">Commit to merge.</param>
        /// <param name="fetchBranch">Branch on origin that holds the commit, or null.</param>
        /// <param name="message">Merge commit message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened.</returns>
        /// <exception cref="ArgumentNullException">Thrown when worktreePath, commitHash or message is null or empty.</exception>
        Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default);
    }
}
