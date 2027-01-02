namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Git service stub for suites that assign missions: it creates the worktree directory so mission
    /// instructions can be written during dock provisioning, and treats every other git operation as a no-op
    /// success. Shared so assignment/dispatch suites do not each carry their own copy.
    /// </summary>
    public sealed class DirCreatingGitService : IGitService
    {
        // R17-3.3: no longer default interface methods; the behavior a double without its own answer had.
        public Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default) => Task.FromResult(false);
        public Task<Armada.Core.Models.GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitWorkingTreeStatus?>(null);
        public Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default) => CreateWorktreeAsync(repoPath, worktreePath, branchName, baseBranch, token);
        public Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot fast-forward a verified commit.");
        public Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default) => FetchRemotesAsync(repoPath, token);
        public Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
        public Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<GitWorktreeEntry>?>(null);
        public Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default) => Task.FromResult(new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Failed, "This git service cannot merge commits."));
        public Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default) => throw new NotSupportedException("This git service cannot publish a verified commit.");
        public Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult(new List<string>());
        public Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default) => Task.CompletedTask;

        private readonly HashSet<string> _Branches = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "main" };

        /// <summary>Clone a bare repository (no-op).</summary>
        public Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Create a worktree, materializing the directory so instructions can be written into it.</summary>
        public Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default)
        {
            Directory.CreateDirectory(worktreePath);
            _Branches.Add(branchName);
            return Task.CompletedTask;
        }

        /// <summary>Remove a worktree (no-op).</summary>
        public Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Fetch a repository (no-op).</summary>
        public Task FetchAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Push a branch (no-op).</summary>
        public Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Create a pull request, returning a fixed URL.</summary>
        public Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default)
            => Task.FromResult("https://github.com/test/repo/pull/1");

        /// <summary>Repair a worktree (no-op).</summary>
        public Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Report whether a path is a repository (always true).</summary>
        public Task<bool> IsRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(true);

        /// <summary>Delete a local branch (no-op).</summary>
        public Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Delete a remote branch (no-op).</summary>
        public Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Prune worktrees (no-op).</summary>
        public Task PruneWorktreesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Enable auto-merge on a pull request (no-op).</summary>
        public Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Merge a branch locally (no-op).</summary>
        public Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Pull the latest changes (no-op).</summary>
        public Task PullAsync(string workingDirectory, CancellationToken token = default) => Task.CompletedTask;

        /// <summary>Return a diff (empty).</summary>
        public Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default) => Task.FromResult(String.Empty);

        /// <summary>Return branch changes (none).</summary>
        public Task<IReadOnlyList<Armada.Core.Models.GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<Armada.Core.Models.GitChangedFile>>(Array.Empty<Armada.Core.Models.GitChangedFile>());

        /// <summary>Return files changed since a commit (none).</summary>
        public Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        /// <summary>Return conflicted files (none).</summary>
        public Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        /// <summary>List conflicted files (none).</summary>
        public Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        /// <summary>Report whether a pull request is merged (always true).</summary>
        public Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default) => Task.FromResult(PullRequestStateEnum.Merged);

        /// <summary>Return the HEAD commit hash (fixed).</summary>
        public Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<string?>("abc123def456");

        /// <summary>Report whether a branch exists (tracked in-memory).</summary>
        public Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default)
            => Task.FromResult(_Branches.Contains(branchName));

        /// <summary>Ensure a local branch exists (delegates to <see cref="BranchExistsAsync"/>).</summary>
        public Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default)
            => BranchExistsAsync(repoPath, branchName, token);

        /// <summary>Report whether a worktree is registered (always false).</summary>
        public Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) => Task.FromResult(false);
        public Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
        public Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
        public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
        public Task<IReadOnlyList<Armada.Core.Models.BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => Task.FromResult<IReadOnlyList<Armada.Core.Models.BranchInfo>>(new List<Armada.Core.Models.BranchInfo>());
        public Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<Armada.Core.Models.BranchInfo> branches, CancellationToken token = default) => Task.CompletedTask;
        public Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default) => Task.CompletedTask;
        public Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default) => Task.CompletedTask;
        /// <summary>Fetch remotes (no-op).</summary>
        public Task FetchRemotesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
        /// <summary>Report divergence (always even).</summary>
        public Task<Armada.Core.Models.GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default) => Task.FromResult<Armada.Core.Models.GitDivergenceCounts?>(new Armada.Core.Models.GitDivergenceCounts(0, 0));
        /// <summary>Report no ancestry (refs do not resolve).</summary>
        public Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default) => Task.FromResult<bool?>(null);
        /// <summary>Report a clean working tree.</summary>
        public Task<Armada.Core.Models.GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default) => Task.FromResult(new Armada.Core.Models.GitWorkingTreeStatus());
        /// <summary>Report the current branch (always main).</summary>
        public Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default) => Task.FromResult<string?>("main");
        /// <summary>Report the last commit time (now).</summary>
        public Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default) => Task.FromResult<DateTime?>(DateTime.UtcNow);
        /// <summary>List tracked files (none).</summary>
        public Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
        /// <summary>Report whether a path is bare (always false).</summary>
        public Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(false);
        /// <summary>Resolve a branch tip (always null).</summary>
        public Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default) => Task.FromResult<string?>(null);
        /// <summary>Read commit activity (always empty).</summary>
        public Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default) => Task.FromResult(new VesselCommitActivity { Branch = branch });
        /// <summary>Read a commit page (always empty).</summary>
        public Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default) => Task.FromResult(new GitCommitLogPage());
        /// <summary>Find a merge base (always null).</summary>
        public Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default) => Task.FromResult<string?>(null);
        /// <summary>Read a commit range (always null).</summary>
        public Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default) => Task.FromResult<GitCommitRange?>(null);
    }
}
