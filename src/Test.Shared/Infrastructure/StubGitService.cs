namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Stub git service for testing that records calls but does not execute git, with
    /// result controls and failure-injection flags so suites can exercise both success and
    /// error paths deterministically without a real repository.
    /// </summary>
    public class StubGitService : IGitService
    {
        // R17-3.3: no longer default interface methods; the behavior a double without its own answer had.
        public Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default) => CreateWorktreeAsync(repoPath, worktreePath, branchName, baseBranch, token);
        public Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default) => FetchRemotesAsync(repoPath, token);
        public Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<GitWorktreeEntry>?>(null);
        public Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default) => Task.FromResult(new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Failed, "This git service cannot merge commits."));
        public Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default) => Task.FromResult(new List<string>());
        public Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default) => Task.CompletedTask;

        public Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default)
            => PushBranchAsync(worktreePath, token: token);

        public Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default)
            => MergeBranchLocalAsync(targetWorkDir, sourceRepoPath, "main", targetBranch, token: token);

        // Call tracking
        public List<string> CloneCalls { get; } = new List<string>();
        public List<string> WorktreeCalls { get; } = new List<string>();
        /// <summary>Base branch of every created worktree, in call order.</summary>
        public List<string> WorktreeBases { get; } = new List<string>();
        public List<string> DeleteBranchCalls { get; } = new List<string>();
        public List<string> RemoveWorktreeCalls { get; } = new List<string>();
        public List<string> MergeBranchCalls { get; } = new List<string>();
        public List<string> PushCalls { get; } = new List<string>();
        public List<string> PrCalls { get; } = new List<string>();
        public List<string> PullCalls { get; } = new List<string>();
        public List<string> DiffCalls { get; } = new List<string>();
        public List<string> OperationCalls { get; } = new List<string>();

        // Result controls
        public bool IsRepositoryResult { get; set; } = true;
        public PullRequestStateEnum PullRequestState { get; set; } = PullRequestStateEnum.Merged;
        public string CreatePrResult { get; set; } = "https://github.com/test/repo/pull/1";
        public string DiffResult { get; set; } = "";

        /// <summary>
        /// Worktree paths passed to GetBranchChangesAsync.
        /// </summary>
        public List<string> BranchChangesCalls { get; } = new List<string>();

        /// <summary>
        /// Changed files returned by GetBranchChangesAsync.
        /// </summary>
        public List<GitChangedFile> BranchChangesResult { get; set; } = new List<GitChangedFile>();
        public IReadOnlyList<string> ChangedFilesSinceResult { get; set; } = Array.Empty<string>();
        public bool DefaultBranchExistsResult { get; set; } = true;
        public HashSet<string> ExistingBranches { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "main" };

        // Failure injection
        public bool ShouldThrowOnWorktree { get; set; } = false;

        /// <summary>
        /// HEAD commit reported for every worktree.
        /// </summary>
        public string? HeadCommitResult { get; set; } = "abc123def456";

        /// <summary>
        /// Result of every ancestry check (null: a ref did not resolve).
        /// </summary>
        public bool? IsAncestorResult { get; set; } = null;

        /// <summary>
        /// Worktrees passed to CommitAllAsync (Armada's commit of work a captain left uncommitted).
        /// </summary>
        public List<string> CommitAllCalls { get; } = new List<string>();
        public bool ShouldThrowOnPush { get; set; } = false;
        public bool ShouldThrowOnCreatePr { get; set; } = false;
        public bool ShouldThrowOnMergeLocal { get; set; } = false;
        public bool ShouldThrowOnDeleteBranch { get; set; } = false;

        public Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default)
        {
            CloneCalls.Add(repoUrl + " -> " + localPath);
            OperationCalls.Add("clone:" + localPath);
            return Task.CompletedTask;
        }

        public Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default)
        {
            if (ShouldThrowOnWorktree) throw new InvalidOperationException("Simulated worktree failure");
            ExistingBranches.Add(branchName);
            WorktreeCalls.Add(worktreePath);
            WorktreeBases.Add(baseBranch);
            OperationCalls.Add("create-worktree:" + worktreePath);
            return Task.CompletedTask;
        }

        public Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default)
        {
            RemoveWorktreeCalls.Add(worktreePath);
            OperationCalls.Add("remove-worktree:" + worktreePath);
            return Task.CompletedTask;
        }
        public Func<Task>? OnFetch { get; set; }
        public List<string> FetchCalls { get; } = new List<string>();
        public bool ShouldThrowOnFetch { get; set; } = false;
        public Task FetchAsync(string repoPath, CancellationToken token = default)
        {
            lock (FetchCalls) FetchCalls.Add(repoPath);
            if (ShouldThrowOnFetch) throw new InvalidOperationException("Stub fetch failure");
            return OnFetch?.Invoke() ?? Task.CompletedTask;
        }

        public Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default)
        {
            if (ShouldThrowOnPush) throw new InvalidOperationException("Simulated push failure");
            PushCalls.Add(worktreePath);
            OperationCalls.Add("push:" + worktreePath);
            return Task.CompletedTask;
        }

        public Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default)
        {
            if (ShouldThrowOnCreatePr) throw new InvalidOperationException("Simulated PR creation failure");
            PrCalls.Add(title);
            OperationCalls.Add("create-pr:" + title);
            return Task.FromResult(CreatePrResult);
        }

        public Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default) => Task.CompletedTask;
        public Task<bool> IsRepositoryAsync(string path, CancellationToken token = default) => Task.FromResult(IsRepositoryResult);

        public Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            if (ShouldThrowOnDeleteBranch) throw new InvalidOperationException("Simulated branch delete failure");
            DeleteBranchCalls.Add(repoPath + ":" + branchName);
            OperationCalls.Add("delete-local-branch:" + branchName);
            return Task.CompletedTask;
        }

        public Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            DeleteBranchCalls.Add("remote:" + branchName);
            OperationCalls.Add("delete-remote-branch:" + branchName);
            return Task.CompletedTask;
        }

        public Task PruneWorktreesAsync(string repoPath, CancellationToken token = default) => Task.CompletedTask;
        public Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default) => Task.CompletedTask;

        public Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default)
        {
            if (ShouldThrowOnMergeLocal) throw new InvalidOperationException("Simulated merge failure");
            MergeBranchCalls.Add(branchName + " -> " + targetWorkDir);
            OperationCalls.Add("merge-local:" + branchName);
            return Task.CompletedTask;
        }

        public Task PullAsync(string workingDirectory, CancellationToken token = default)
        {
            PullCalls.Add(workingDirectory);
            return Task.CompletedTask;
        }

        public Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default)
        {
            DiffCalls.Add(worktreePath);
            return Task.FromResult(DiffResult);
        }

        /// <summary>
        /// Return <see cref="BranchChangesResult"/> and record the call.
        /// </summary>
        public Task<IReadOnlyList<GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default)
        {
            BranchChangesCalls.Add(worktreePath);
            return Task.FromResult<IReadOnlyList<GitChangedFile>>(BranchChangesResult);
        }

        public Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default)
            => Task.FromResult(ChangedFilesSinceResult);

        /// <summary>Conflicted files returned by <see cref="GetConflictedFilesAsync"/> and <see cref="ListConflictedFilesAsync"/>.</summary>
        public IReadOnlyList<string> ConflictedFilesResult { get; set; } = new List<string>();

        public Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default)
            => Task.FromResult(ConflictedFilesResult);

        public Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default)
            => Task.FromResult(ConflictedFilesResult);

        public Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default) => Task.FromResult(PullRequestState);
        public Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default) => Task.FromResult<string?>(HeadCommitResult);
        public Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            if (ExistingBranches.Contains(branchName)) return Task.FromResult(true);
            if (branchName == "main") return Task.FromResult(DefaultBranchExistsResult);
            return Task.FromResult(false);
        }
        public Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default)
            => BranchExistsAsync(repoPath, branchName, token);
        public Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) => Task.FromResult(false);
        public Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());
        public Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default) => Task.FromResult<IReadOnlyList<string>>(new List<string>());

        public Task<IReadOnlyList<BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<BranchInfo>>(new List<BranchInfo>());

        public Task<IReadOnlyList<BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<BranchInfo>>(new List<BranchInfo>());

        public Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<BranchInfo> branches, CancellationToken token = default)
            => Task.CompletedTask;

        public Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default)
        {
            PushCalls.Add(repoPath + ":" + branchName);
            OperationCalls.Add("push-local-branch:" + branchName);
            return Task.CompletedTask;
        }

        public Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default)
        {
            MergeBranchCalls.Add(sourceBranch + " -> " + targetBranch);
            OperationCalls.Add("merge-branches:" + sourceBranch + "->" + targetBranch);
            return Task.CompletedTask;
        }

        /// <summary>
        /// Runs inside FetchRemotesAsync (the first git step of landing's target synchronization), so a test can act
        /// while a landing is in progress.
        /// </summary>
        public Func<Task>? OnFetchRemotes { get; set; }

        public Task FetchRemotesAsync(string repoPath, CancellationToken token = default)
        {
            OperationCalls.Add("fetch-remotes:" + repoPath);
            lock (FetchCalls) FetchCalls.Add(repoPath);
            if (ShouldThrowOnFetch) throw new InvalidOperationException("Stub fetch failure");
            return OnFetchRemotes?.Invoke() ?? Task.CompletedTask;
        }

        public Task<GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default)
            => Task.FromResult<GitDivergenceCounts?>(new GitDivergenceCounts(0, 0));

        /// <summary>
        /// When set, answers IsAncestorAsync per (ancestorRef, descendantRef) instead of <see cref="IsAncestorResult"/>.
        /// </summary>
        public Func<string, string, bool?>? IsAncestorHandler { get; set; }

        public Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default)
            => Task.FromResult<bool?>(IsAncestorHandler != null ? IsAncestorHandler(ancestorRef, descendantRef) : IsAncestorResult);

        public List<string> TrailerSearchCalls { get; } = new List<string>();

        /// <summary>
        /// When set, answers FindCommitsByTrailerAsync per trailer value; otherwise no commit matches.
        /// </summary>
        public Func<string, IReadOnlyList<string>>? TrailerCommitsHandler { get; set; }

        public Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default)
        {
            lock (TrailerSearchCalls) TrailerSearchCalls.Add(revision + "|" + trailerKey + ": " + trailerValue);
            IReadOnlyList<string> result = TrailerCommitsHandler != null ? TrailerCommitsHandler(trailerValue) : new List<string>();
            return Task.FromResult(result);
        }

        public Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default)
        {
            lock (CommitAllCalls) CommitAllCalls.Add(worktreePath);
            return Task.FromResult(true);
        }

        /// <summary>What SetAsideChangesAsync says it set aside, or null for a clean worktree.</summary>
        public GitWorkingTreeStatus? SetAsideResult { get; set; } = null;
        public Task<GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default) => Task.FromResult(SetAsideResult);

        public GitWorkingTreeStatus WorkingTreeStatusResult { get; set; } = new();
        public Task<GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default)
            => Task.FromResult(WorkingTreeStatusResult);

        public Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default)
            => Task.FromResult<string?>("main");

        public Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default)
            => Task.FromResult<DateTime?>(DateTime.UtcNow);

        public Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default)
            => Task.FromResult<IReadOnlyList<string>>(new List<string>());

        public Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default)
            => Task.FromResult(false);

        public string? ResolveBranchTipResult { get; set; }

        public Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default)
            => Task.FromResult(ResolveBranchTipResult);

        public Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default)
            => Task.FromResult(new VesselCommitActivity { Branch = branch });

        public Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default)
            => Task.FromResult(new GitCommitLogPage());

        /// <summary>
        /// Answer for GetMergeBaseAsync (null by default: no common ancestor).
        /// </summary>
        public string? MergeBaseResult { get; set; }

        /// <summary>
        /// Forensic reads (merge-base and commit-range calls), kept apart from OperationCalls.
        /// </summary>
        public List<string> ForensicCalls { get; } = new List<string>();

        public Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default)
        {
            lock (ForensicCalls) ForensicCalls.Add("merge-base:" + a + "|" + b);
            return Task.FromResult(MergeBaseResult);
        }

        /// <summary>
        /// When set, answers GetCommitRangeAsync per (fromRef, toRef); otherwise <see cref="CommitRangeResult"/>.
        /// </summary>
        public Func<string, string, GitCommitRange?>? CommitRangeHandler { get; set; }

        /// <summary>
        /// Answer for GetCommitRangeAsync (null by default: a revision does not resolve).
        /// </summary>
        public GitCommitRange? CommitRangeResult { get; set; }

        public Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default)
        {
            lock (ForensicCalls) ForensicCalls.Add("commit-range:" + fromRef + ".." + toRef);
            return Task.FromResult(CommitRangeHandler != null ? CommitRangeHandler(fromRef, toRef) : CommitRangeResult);
        }
    }
}
