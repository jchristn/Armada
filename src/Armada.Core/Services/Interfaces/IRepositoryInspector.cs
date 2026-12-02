namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// Read-only repository inspection: diffs, commit history and ranges, ancestry, merge bases and tracked files. One of the four parts of <see cref="IGitService"/> (R17-3.3); a consumer that needs only this part depends
    /// on it alone.
    /// </summary>
    public interface IRepositoryInspector
    {
        /// <summary>
        /// Get the diff of all changes in a worktree against the base branch.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="baseBranch">Base branch to diff against.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Unified diff output.</returns>
        Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default);

        /// <summary>
        /// List the files the worktree's HEAD changes relative to the base branch, from git's machine formats
        /// (diff --name-status -z --no-renames and diff --numstat -z --no-renames over base...HEAD, or base..HEAD
        /// when the histories share no merge base). Deletions are reported, and a rename appears as a deletion
        /// plus an addition, so both paths are visible to path rules.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="baseBranch">Base branch to compare against.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Changed files with kinds and line counts.</returns>
        Task<IReadOnlyList<GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default);

        /// <summary>
        /// Get the HEAD commit hash of a worktree.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The full SHA-1 commit hash, or null if it cannot be determined.</returns>
        Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default);

        /// <summary>
        /// List repository-relative files changed during a mission since the worktree was provisioned.
        /// Includes committed changes plus current tracked and untracked working tree changes.
        /// </summary>
        /// <param name="worktreePath">Path to the worktree.</param>
        /// <param name="startCommit">Commit hash recorded when the dock was provisioned.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Normalized changed file paths.</returns>
        Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default);

        /// <summary>
        /// Return recent commit summaries touching the given repository paths, as "path: shorthash subject"
        /// lines, so a mission brief can state what changed under the paths it names. Best-effort: unknown
        /// paths and git failures yield fewer (or no) entries rather than throwing.
        /// </summary>
        /// <param name="worktreePath">Worktree/repository path.</param>
        /// <param name="paths">Repository-relative paths the mission names.</param>
        /// <param name="maxPerPath">Maximum commits to report per path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Formatted recent-commit lines.</returns>
        Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default);

        /// <summary>
        /// Return the subset of the given subject terms that already appear in the tracked tree (as a path
        /// substring or in file contents), so a mission brief can tell a captain which terms already exist.
        /// Best-effort: git failures yield an empty set rather than throwing.
        /// </summary>
        /// <param name="worktreePath">Worktree/repository path.</param>
        /// <param name="terms">Candidate subject terms.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The terms found in the tree.</returns>
        Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default);

        /// <summary>
        /// Count commits between two refs (git rev-list --left-right --count baseRef...headRef). Ahead is the number
        /// of commits on headRef that are not on baseRef; Behind is the number of commits on baseRef that are not on
        /// headRef.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="baseRef">Base ref (for example "origin/main" or "@{u}").</param>
        /// <param name="headRef">Head ref (for example "HEAD").</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The counts, or null when either ref does not resolve.</returns>
        Task<GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default);

        /// <summary>
        /// Whether ancestorRef is an ancestor of (contained in) descendantRef, from the exit code of
        /// git merge-base --is-ancestor (0 yes, 1 no). Used to detect a branch that was merged by hand.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="ancestorRef">Candidate ancestor (a branch name or commit hash).</param>
        /// <param name="descendantRef">Candidate descendant (for example the target branch).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True or false, or null when either ref does not resolve or git fails.</returns>
        Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default);

        /// <summary>
        /// Find commits reachable from a revision whose message carries a trailer with exactly the given key and value
        /// (for example <c>Armada-Mission-Id: msn_...</c>), newest first. The search is a bounded
        /// <c>git log &lt;revision&gt; --fixed-strings --grep</c> narrowed by <c>--since</c>, and each candidate's parsed
        /// trailers must match the value exactly, so a message that only mentions the value in prose does not count.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="revision">Revision to search from (for example refs/remotes/origin/main).</param>
        /// <param name="trailerKey">Trailer key, without the colon.</param>
        /// <param name="trailerValue">Exact trailer value.</param>
        /// <param name="sinceUtc">Only commits committed at or after this time, or null for no bound.</param>
        /// <param name="maxCount">Maximum number of commits to return (at least 1).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The matching commit hashes; empty when none match, the revision does not resolve, or git fails.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath, revision, trailerKey, or trailerValue is null or empty.</exception>
        Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default);

        /// <summary>
        /// Get the committer timestamp of the HEAD commit (git log -1 --format=%cI) in UTC.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The timestamp, or null when the repository has no commits.</returns>
        Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// List repository-relative paths of every file tracked at HEAD (git ls-tree -r --name-only HEAD). Works on
        /// bare repositories as well as working trees.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tracked file paths with forward slashes; empty when the repository has no commits.</returns>
        Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default);

        /// <summary>
        /// Per-day commit counts on a branch for the history heatmap. Counts come from one git log pass bounded by
        /// --since/--until around the range; each commit is bucketed by its committer date shifted by the offset. Days
        /// holds one zero-filled entry per day from fromDate to toDate inclusive. FirstCommitUtc is the oldest committer
        /// date among the branch's root commits and the commits in the range; LastCommitUtc the newest among the tip
        /// and the commits in the range. VesselId is left empty for the caller.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repository or working tree).</param>
        /// <param name="branch">Branch name (resolved as by <see cref="IRemoteGitOperations.ResolveBranchTipAsync"/>).</param>
        /// <param name="fromDate">First calendar day (time of day ignored).</param>
        /// <param name="toDate">Last calendar day, inclusive (time of day ignored).</param>
        /// <param name="utcOffsetMinutes">UTC offset in minutes to bucket days in (-840 to 840).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The activity; Error is set (with zero-filled days) when the branch does not resolve.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath or branch is null or empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when toDate is before fromDate or the offset is out of range.</exception>
        Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default);

        /// <summary>
        /// Read one page of history from a fixed tip commit, newest commit date first (git log --date-order), in one
        /// git invocation: each commit with its changed files from --raw --numstat -z (renames detected, merge
        /// commits diffed against their first parent, root commits against the empty tree), files capped at
        /// <see cref="Armada.Core.Constants.VesselHistoryMaxFilesPerCommit"/>.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repository or working tree).</param>
        /// <param name="tipSha">Full SHA of the tip commit (from <see cref="IRemoteGitOperations.ResolveBranchTipAsync"/>); pinning it keeps paging stable while the branch moves.</param>
        /// <param name="untilUnixSeconds">Inclusive upper bound on committer dates in Unix seconds, or null for none.</param>
        /// <param name="skip">Commits to skip (returned by earlier pages).</param>
        /// <param name="limit">Page size, 1 or more.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; HasMore is true when older commits follow.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath or tipSha is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when tipSha is not a full commit id.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when skip is negative or limit is below 1.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git fails (for example the tip commit no longer exists).</exception>
        Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default);

        /// <summary>
        /// The best common ancestor of two revisions (git merge-base a b).
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="a">First revision (branch, commit or ref).</param>
        /// <param name="b">Second revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The full SHA of the merge base, or null when either revision does not resolve, they share no history,
        /// or git fails.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath, a, or b is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when a or b starts with '-'.</exception>
        Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default);

        /// <summary>
        /// Read the commits reachable from <paramref name="toRef"/> but not from <paramref name="fromRef"/>
        /// (git log fromRef..toRef --date-order), newest first, at most <paramref name="limit"/>: each with its author,
        /// dates, subject, trailers (parsed from the message, for example Armada-Mission-Id) and changed paths (merges
        /// diffed against their first parent; capped at <see cref="GitCommitRange.MaxPathsPerCommit"/> per commit).
        /// TotalCount is the full size of the range. On a Harbor-hosted repository the same commands run on the Harbor.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="fromRef">Lower bound, excluded (for example the mission's start commit).</param>
        /// <param name="toRef">Upper bound, included (for example the target tip).</param>
        /// <param name="limit">Most commits to return, 1 to <see cref="GitCommitRange.MaxLimit"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The range, or null when either revision does not resolve or git fails.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath, fromRef, or toRef is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when fromRef or toRef starts with '-'.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when limit is outside 1 to <see cref="GitCommitRange.MaxLimit"/>.</exception>
        Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default);
    }
}
