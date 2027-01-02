namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Git operations via the git CLI. By default git and gh run as processes on this machine; constructed with an
    /// <see cref="IHostCommandExecutor"/> they run through it instead (for a Harbor-hosted dock, on the Harbor's machine),
    /// so the same operations serve docks wherever they live.
    /// </summary>
    public class GitService : IGitService
    {
        #region Public-Members

        private const string _SafeFetchRefspec = "+refs/heads/*:refs/remotes/origin/*";
        private const int _FetchBranchAttempts = 3;

        /// <summary>
        /// The per-clone lock every ref-writing git command (fetch, push, pull, prune, update-ref, branch and worktree
        /// changes; see <see cref="GitRefWriteClassifier"/>) holds while it runs. Default <see cref="SharedCloneLock.Default"/>,
        /// shared by every GitService in the process, so vessels on one clone never write its refs at the same moment.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public SharedCloneLock CloneLock
        {
            get
            {
                return _CloneLock;
            }
            set
            {
                _CloneLock = value ?? throw new ArgumentNullException(nameof(CloneLock));
            }
        }

        /// <summary>
        /// The GitHub CLI executable pull request operations run. Default "gh" from PATH; tests point it at a local shim.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null or empty.</exception>
        internal string GhExecutable
        {
            get { return _GhExecutable; }
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(GhExecutable));
                _GhExecutable = value;
            }
        }

        #endregion

        #region Internal-Members

        /// <summary>
        /// Attempts <see cref="PushVerifiedCommitAsync"/> makes while the target can still fast-forward to the verified
        /// commit. Default 3; at least 1.
        /// </summary>
        internal int PushAttempts
        {
            get { return _PushAttempts; }
            set { _PushAttempts = value < 1 ? 1 : value; }
        }

        /// <summary>Wait between push attempts. Default 5 seconds; tests set it to zero.</summary>
        internal TimeSpan PushRetryDelay { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>git and gh process execution (R17-3.2).</summary>
        internal GitProcessRunner Processes { get; }

        /// <summary>Merge operations (R17-3.2).</summary>
        internal GitMergeOperations Merges { get; }

        /// <summary>Worktree and local branch provisioning (R17-3.2).</summary>
        internal GitWorktreeProvisioner Worktrees { get; }

        /// <summary>History queries (R17-3.2).</summary>
        internal GitHistoryReader History { get; }

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal IHostCommandExecutor? CommandsExecutor => _Commands;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal static string HeadsRefPrefix => _HeadsRefPrefix;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal LoggingModule Logging => _Logging;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal static int[] NoMatch => _NoMatch;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal static int[] NotARepository => _NotARepository;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal static System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> RepoLocks => _RepoLocks;

        /// <summary>Shared with the GitService collaborators (R17-3.2).</summary>
        internal static int[] UsageError => _UsageError;

        #endregion

        #region Private-Members

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _RepoLocks =
            new System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        // One fetch at a time per repository, and the Stopwatch timestamp at which the last successful one started. A
        // caller whose request predates that start skips its own fetch: the refs it would get are no newer.
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _FetchLocks =
            new System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _FetchStarted =
            new System.Collections.Concurrent.ConcurrentDictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        private const string _HeadsRefPrefix = "refs/heads/";
        private string _Header = "[GitService] ";
        private int _PushAttempts = 3;
        private string _GhExecutable = "gh";
        private LoggingModule _Logging;
        private IHostCommandExecutor? _Commands = null;
        private SharedCloneLock _CloneLock = SharedCloneLock.Default;

        // Exit codes that answer a probe rather than report a failure, declared to the host executor so a Harbor does not
        // show them as failures: 1 for no match (a ref, an ancestor, a grep hit, a pull request), 128 for a directory that
        // is not a repository, and 129 for a usage error from an older git (worktree list -z).
        private static readonly int[] _NoMatch = new int[] { 1 };
        private static readonly int[] _NotARepository = new int[] { 128 };
        private static readonly int[] _UsageError = new int[] { 129 };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        public GitService(LoggingModule logging)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            Processes = new GitProcessRunner(this);
            Merges = new GitMergeOperations(this);
            Worktrees = new GitWorktreeProvisioner(this);
            History = new GitHistoryReader(this);
        }

        /// <summary>
        /// Instantiate with an executor that runs every git and gh command (for example on a Harbor's machine). Paths
        /// passed to this instance are paths on that machine; it never touches this machine's filesystem.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="commands">Executor for git and gh commands.</param>
        public GitService(LoggingModule logging, IHostCommandExecutor commands)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Header = "[GitService remote] ";
            Processes = new GitProcessRunner(this);
            Merges = new GitMergeOperations(this);
            Worktrees = new GitWorktreeProvisioner(this);
            History = new GitHistoryReader(this);
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task ValidatePublishedAncestryAsync(string worktreePath, string checkoutPath, string targetBranch, string commitHash, CancellationToken token = default)
        {
            if (!await BranchExistsAsync(checkoutPath, targetBranch, token).ConfigureAwait(false)) return;
            // Fetch only the mapped target into FETCH_HEAD. Neither the checkout nor its branches are changed.
            await Processes.RunGitAsync(worktreePath, token, "fetch", "--no-tags", checkoutPath, "refs/heads/" + targetBranch).ConfigureAwait(false);
            GitProcessResult shared = await Processes.ExecuteProcessAsync(worktreePath, "git", _NoMatch, token,
                "merge-base", commitHash, "FETCH_HEAD").ConfigureAwait(false);
            if (shared.ExitCode == 1) return; // Disjoint histories cannot contribute unpublished ancestors.
            if (!shared.Succeeded) throw new InvalidOperationException("Cannot establish the candidate's ancestry against the developer checkout.");
            bool? published = await IsAncestorAsync(worktreePath, shared.StandardOutput.Trim(), "refs/remotes/origin/" + targetBranch, token).ConfigureAwait(false);
            if (published != true)
                throw new GitUnpublishedCommitsException("Not published: the candidate includes checkout commits that are not on origin/" + targetBranch
                    + ". Publish or reconcile those commits explicitly, then retry landing. The mission branch is preserved.");
        }

        /// <inheritdoc />
        public async Task PushVerifiedCommitAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token = default)
        {
            if (await GetHeadCommitHashAsync(worktreePath, token).ConfigureAwait(false) != commitHash)
                throw new InvalidOperationException("The verified landing commit changed before push; rerun verification.");
            // An ordinary push refuses a concurrently advanced, divergent target. No force push and no new merge.
            // A refusal for any other reason (a remote that failed the update, a dropped connection) is retried while the
            // remote target can still fast-forward to the commit; the remote's state decides, never git's message text.
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    await Processes.PushAsync(worktreePath, token, "origin", commitHash + ":refs/heads/" + targetBranch).ConfigureAwait(false);
                    return;
                }
                catch (GitCommandException)
                {
                    bool? remote = await ReadPushTargetStateAsync(worktreePath, commitHash, targetBranch, token).ConfigureAwait(false);
                    if (remote == true)
                    {
                        _Logging.Info(_Header + "push of " + commitHash + " to " + targetBranch + " reported a failure, but the remote already holds it");
                        return;
                    }

                    if (remote == false || attempt >= _PushAttempts) throw;
                    _Logging.Warn(_Header + "push of " + commitHash + " to " + targetBranch + " failed (attempt " + attempt + " of " + _PushAttempts
                        + "); the target can still fast-forward, retrying");
                }

                if (PushRetryDelay > TimeSpan.Zero) await Task.Delay(PushRetryDelay, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task FastForwardVerifiedCommitAsync(string targetWorkDir, string sourceRepoPath, string commitHash, string targetBranch, CancellationToken token = default)
        {
            // Untracked files also block the fast-forward, so the porcelain listing includes them. Keep the leading
            // status columns (" M path"): only trailing whitespace is trimmed so ModifiedPaths parses exactly.
            string porcelain = (await Processes.RunGitAsync(targetWorkDir, token, "status", "--porcelain", "--untracked-files=all").ConfigureAwait(false)).TrimEnd();
            if (!String.IsNullOrWhiteSpace(porcelain))
                throw new GitDirtyCheckoutException(targetWorkDir, porcelain);
            string? original = await GetCurrentBranchAsync(targetWorkDir, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(original)) throw new InvalidOperationException("Cannot land into a detached target checkout.");
            await Processes.RunGitAsync(targetWorkDir, token, "fetch", sourceRepoPath, commitHash).ConfigureAwait(false);
            try
            {
                if (original != targetBranch) await Processes.RunGitAsync(targetWorkDir, token, "checkout", targetBranch).ConfigureAwait(false);
                await Processes.RunGitAsync(targetWorkDir, token, "merge", "--ff-only", commitHash).ConfigureAwait(false);
                if (await GetHeadCommitHashAsync(targetWorkDir, token).ConfigureAwait(false) != commitHash)
                    throw new InvalidOperationException("Target contains newer work; verified landing did not update it.");
            }
            finally
            {
                if (original != targetBranch) await Processes.RunGitAsync(targetWorkDir, token, "checkout", original).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Clone a repository as a bare repo.
        /// </summary>
        public async Task CloneBareAsync(string repoUrl, string localPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoUrl)) throw new ArgumentNullException(nameof(repoUrl));
            if (String.IsNullOrEmpty(localPath)) throw new ArgumentNullException(nameof(localPath));

            _Logging.Debug(_Header + "cloning bare: " + repoUrl + " -> " + localPath);
            await Processes.RunGitAsync(null, "clone", "--bare", "--", repoUrl, localPath).ConfigureAwait(false);

            // Keep fetches on remote-tracking refs so active mission branches checked out
            // in worktrees are not overwritten by background refreshes.
            await EnsureSafeFetchRefspecAsync(localPath).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a git worktree from a bare repository.
        /// </summary>
        public Task CreateWorktreeAsync(string repoPath, string worktreePath, string branchName, string baseBranch = "main", CancellationToken token = default)
        {
            return Worktrees.CreateWorktreeCoreAsync(repoPath, worktreePath, branchName, baseBranch, true, token);
        }

        /// <inheritdoc />
        public Task CreateWorktreeFromFetchedRefsAsync(string repoPath, string worktreePath, string branchName, string baseBranch, CancellationToken token = default)
        {
            return Worktrees.CreateWorktreeCoreAsync(repoPath, worktreePath, branchName, baseBranch, false, token);
        }

        /// <summary>
        /// Remove a git worktree.
        /// </summary>
        public async Task RemoveWorktreeAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            _Logging.Debug(_Header + "removing worktree: " + worktreePath);
            string repoPath = await Worktrees.ResolveWorktreeRepoPathAsync(worktreePath).ConfigureAwait(false);
            await Processes.RunGitAsync(repoPath, token, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
        }

        /// <summary>
        /// Fetch latest changes from remote. Fetches of one repository run one at a time, and a caller that was waiting
        /// while a fetch started after its request skips its own, since that fetch already brought the refs up to date.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        public async Task FetchAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            long requested = System.Diagnostics.Stopwatch.GetTimestamp();
            string key = Path.GetFullPath(repoPath);
            SemaphoreSlim fetchLock = _FetchLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
            await fetchLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_FetchStarted.TryGetValue(key, out long started) && started > requested)
                {
                    _Logging.Debug(_Header + "fetch skipped, a fetch that started after this request just finished: " + repoPath);
                    return;
                }

                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                await FetchCoreAsync(repoPath).ConfigureAwait(false);
                _FetchStarted[key] = start;
            }
            finally
            {
                fetchLock.Release();
            }
        }

        /// <summary>
        /// Push a branch to the remote.
        /// </summary>
        public async Task PushBranchAsync(string worktreePath, string remoteName = "origin", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            _Logging.Debug(_Header + "pushing branch from: " + worktreePath);
            await Processes.RunGitAsync(worktreePath, "push", "-u", remoteName, "HEAD").ConfigureAwait(false);
        }

        /// <summary>
        /// Create a pull request using the gh CLI.
        /// </summary>
        public async Task<string> CreatePullRequestAsync(string worktreePath, string title, string body, string? baseBranch = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(title)) throw new ArgumentNullException(nameof(title));

            _Logging.Debug(_Header + "creating PR: " + title);

            List<string> create = new List<string> { "pr", "create", "--title", title, "--body", body ?? "" };
            if (!String.IsNullOrWhiteSpace(baseBranch)) create.AddRange(new[] { "--base", baseBranch });
            string createOutput;
            try
            {
                createOutput = await Processes.RunProcessAsync(worktreePath, _GhExecutable, create.ToArray()).ConfigureAwait(false);
            }
            catch (GitCommandException)
            {
                // An earlier landing that was cut off may have opened it.
                GitProcessResult existing = await Processes.ExecuteProcessAsync(worktreePath, _GhExecutable, _NoMatch, token, "pr", "view", "--json", "url,state").ConfigureAwait(false);
                GhPullRequestView? open = existing.Succeeded ? DeserializeGh(existing.StandardOutput) : null;
                if (open == null || !String.Equals(open.State, "OPEN", StringComparison.OrdinalIgnoreCase) || !IsAbsoluteHttpUrl(open.Url)) throw;
                _Logging.Info(_Header + "the branch has an open PR already: " + open.Url);
                return open.Url!.Trim();
            }

            // Read the URL back as structured data rather than from the create command's console text.
            string? prUrl = null;
            GitProcessResult view = await Processes.ExecuteProcessAsync(worktreePath, _GhExecutable, _NoMatch, token, "pr", "view", "--json", "url").ConfigureAwait(false);
            if (view.Succeeded)
            {
                GhPullRequestView? parsed = DeserializeGh(view.StandardOutput);
                if (parsed != null && IsAbsoluteHttpUrl(parsed.Url)) prUrl = parsed.Url!.Trim();
            }

            if (prUrl == null)
            {
                // gh documents that pr create prints the new pull request URL; accept it only as a valid URL.
                string[] createLines = createOutput.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
                for (int i = createLines.Length - 1; i >= 0 && prUrl == null; i--)
                {
                    if (IsAbsoluteHttpUrl(createLines[i])) prUrl = createLines[i].Trim();
                }
            }

            if (prUrl == null)
            {
                throw new GitCommandException("gh", new List<string> { "pr", "view", "--json", "url" }, view.Succeeded ? 1 : view.ExitCode, view.StandardOutput, view.StandardError);
            }

            _Logging.Debug(_Header + "PR created: " + prUrl);
            return prUrl;
        }

        /// <summary>
        /// Repair a worktree by resetting it to a clean state.
        /// </summary>
        public async Task RepairWorktreeAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            _Logging.Debug(_Header + "repairing worktree: " + worktreePath);

            // Reset any uncommitted changes
            await Processes.RunGitAsync(worktreePath, "checkout", "--", ".").ConfigureAwait(false);

            // Remove untracked files
            await Processes.RunGitAsync(worktreePath, "clean", "-fd").ConfigureAwait(false);

            _Logging.Debug(_Header + "worktree repaired: " + worktreePath);
        }

        /// <inheritdoc />
        public async Task<List<string>> RemoveUntrackedFilesAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            string listed = await Processes.RunGitAsync(worktreePath, token, "ls-files", "--others", "--exclude-standard", "-z").ConfigureAwait(false);
            List<string> removed = GitMachineOutputParser.SplitNul(listed).Where(p => !String.IsNullOrEmpty(p)).ToList();
            if (removed.Count == 0) return removed;
            await Processes.RunGitAsync(worktreePath, token, "clean", "-fd").ConfigureAwait(false);
            _Logging.Info(_Header + "removed " + removed.Count + " untracked file(s) from " + worktreePath + ": " + String.Join(", ", removed.Take(10)));
            return removed;
        }

        /// <summary>
        /// Prune stale worktree registrations.
        /// </summary>
        public async Task PruneWorktreesAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            _Logging.Debug(_Header + "pruning stale worktrees in " + repoPath);
            await Processes.RunGitAsync(repoPath, "worktree", "prune").ConfigureAwait(false);
        }

        /// <summary>
        /// Enable auto-merge on a pull request using the gh CLI.
        /// </summary>
        public async Task EnableAutoMergeAsync(string worktreePath, string prUrl, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(prUrl)) throw new ArgumentNullException(nameof(prUrl));

            _Logging.Debug(_Header + "enabling auto-merge for PR: " + prUrl);
            await Processes.RunProcessAsync(worktreePath, _GhExecutable, "pr", "merge", prUrl, "--merge", "--auto").ConfigureAwait(false);
        }

        /// <summary>
        /// Pull latest changes from remote into a working directory.
        /// </summary>
        public async Task PullAsync(string workingDirectory, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));

            _Logging.Debug(_Header + "pulling latest in " + workingDirectory);
            await Processes.RunGitAsync(workingDirectory, "pull").ConfigureAwait(false);
        }

        /// <summary>
        /// Read the state of a pull request using the gh CLI.
        /// </summary>
        public async Task<PullRequestStateEnum> ReadPullRequestStateAsync(string workingDirectory, string prUrl, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (String.IsNullOrEmpty(prUrl)) throw new ArgumentNullException(nameof(prUrl));

            try
            {
                string result = await Processes.RunProcessAsync(workingDirectory, _GhExecutable, "pr", "view", prUrl, "--json", "state").ConfigureAwait(false);
                GhPullRequestView? view = DeserializeGh(result);
                return Enum.TryParse(view?.State, true, out PullRequestStateEnum state) && Enum.IsDefined(state) ? state : PullRequestStateEnum.Unknown;
            }
            catch
            {
                return PullRequestStateEnum.Unknown;
            }
        }

        /// <summary>
        /// Get the diff of all changes in a worktree against the base branch.
        /// </summary>
        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> GetConflictedFilesAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            try
            {
                return await ListConflictedFilesAsync(worktreePath, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not list conflicted files in " + worktreePath + ": " + ex.Message);
                return new List<string>();
            }
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> ListConflictedFilesAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            string output = await Processes.RunGitAsync(worktreePath, token, "diff", "--name-only", "-z", "--diff-filter=U").ConfigureAwait(false);
            return GitMachineOutputParser.ParsePathListZ(output);
        }

        /// <inheritdoc />
        public async Task<string> DiffAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            _Logging.Debug(_Header + "diffing worktree " + worktreePath + " against " + baseBranch);

            // Diff committed changes on the current branch vs the base branch. Branches with unrelated
            // history (merge-base exit code 1) use a direct tree-to-tree comparison against the base tip.
            string? range = await ResolveDiffRangeAsync(worktreePath, baseBranch, token).ConfigureAwait(false);
            if (range != null)
            {
                try
                {
                    return await Processes.RunGitAsync(worktreePath, token, BuildDiffArgs(range)).ConfigureAwait(false);
                }
                catch (GitCommandException ex)
                {
                    _Logging.Debug(_Header + "diff " + range + " failed (exit " + ex.ExitCode + "), diffing working tree instead");
                }
            }

            // Fallback: diff against working tree (uncommitted changes)
            return await Processes.RunGitAsync(worktreePath, token, BuildDiffArgs("HEAD")).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<GitChangedFile>> GetBranchChangesAsync(string worktreePath, string baseBranch = "main", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(baseBranch)) throw new ArgumentNullException(nameof(baseBranch));

            string? range = await ResolveDiffRangeAsync(worktreePath, baseBranch, token).ConfigureAwait(false);
            if (range == null)
                throw new InvalidOperationException("Base branch " + baseBranch + " or HEAD does not resolve in " + worktreePath);

            string nameStatus = await Processes.RunGitAsync(worktreePath, token,
                "diff", "--no-color", "--no-ext-diff", "--no-renames", "--name-status", "-z", range).ConfigureAwait(false);
            string numstat = await Processes.RunGitAsync(worktreePath, token,
                "diff", "--no-color", "--no-ext-diff", "--no-renames", "--numstat", "-z", range).ConfigureAwait(false);

            return GitMachineOutputParser.MergeNameStatusAndNumstat(
                GitMachineOutputParser.ParseNameStatusZ(nameStatus),
                GitMachineOutputParser.ParseNumstatZ(numstat));
        }

        /// <summary>
        /// Get the HEAD commit hash of a worktree.
        /// </summary>
        public async Task<string?> GetHeadCommitHashAsync(string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) return null;

            try
            {
                string result = await Processes.RunGitAsync(worktreePath, "rev-parse", "HEAD").ConfigureAwait(false);
                return result.Trim();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Delete a local branch from a repository.
        /// </summary>
        public async Task DeleteLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            _Logging.Debug(_Header + "deleting branch " + branchName + " from " + repoPath);
            await Processes.RunGitAsync(repoPath, "branch", "-D", branchName).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DeleteRemoteBranchAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            _Logging.Debug(_Header + "deleting remote branch " + branchName + " from origin");
            await Processes.RunGitAsync(repoPath, "push", "origin", "--delete", branchName).ConfigureAwait(false);
        }

        /// <summary>
        /// Check if a path is a valid git repository.
        /// </summary>
        public async Task<bool> IsRepositoryAsync(string path, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(path)) return false;

            if (_Commands == null && !Directory.Exists(path)) return false;
            try
            {
                GitProcessResult result = await Processes.ExecuteProcessAsync(path, "git", _NotARepository, token, "rev-parse", "--git-dir").ConfigureAwait(false);
                return result.Succeeded;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Check if a local branch exists in the repository.
        /// </summary>
        public async Task<bool> BranchExistsAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            // show-ref --verify matches the exact ref; branch --list treats the name as a glob pattern.
            return await ShowRefExistsAsync(repoPath, "refs/heads/" + branchName, token).ConfigureAwait(false);
        }

        /// <summary>
        /// List the local branches in a repository with their tip commit and their position (ahead/behind)
        /// relative to the given default branch. The default branch is flagged and marked at zero divergence.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="defaultBranch">Default branch to measure divergence against (for example "main").</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branches, default branch first, then by name.</returns>
        public async Task<IReadOnlyList<BranchInfo>> ListBranchesAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            IReadOnlyList<BranchInfo> branches = await History.ListBranchTipsAsync(repoPath, defaultBranch, token).ConfigureAwait(false);
            await History.MeasureBranchDivergenceAsync(repoPath, defaultBranch, branches, token).ConfigureAwait(false);
            return branches;
        }

        /// <summary>
        /// Push a named local branch to the remote.
        /// </summary>
        /// <param name="repoPath">Repository path (bare repo or worktree).</param>
        /// <param name="branchName">Branch to push.</param>
        /// <param name="remoteName">Remote name (default "origin").</param>
        /// <param name="token">Cancellation token.</param>
        public async Task PushLocalBranchAsync(string repoPath, string branchName, string remoteName = "origin", CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            _Logging.Debug(_Header + "pushing branch " + branchName + " to " + remoteName + " from " + repoPath);
            await Processes.PushAsync(repoPath, token, remoteName, "refs/heads/" + branchName + ":refs/heads/" + branchName).ConfigureAwait(false);
        }

        /// <summary>
        /// Ensure a local branch exists, preferring the matching remote branch and otherwise
        /// creating it from the repository's default available history.
        /// </summary>
        public Task<bool> EnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token = default)
        {
            return Worktrees.EnsureLocalBranchCoreAsync(repoPath, branchName, true, token);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<GitWorktreeEntry>?> ListWorktreeEntriesAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            return await Worktrees.ListWorktreesAsync(repoPath, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fetch every configured remote with pruning without changing any repository configuration.
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the fetch fails.</exception>
        /// <exception cref="TimeoutException">Thrown when the fetch does not finish in time.</exception>
        public async Task FetchRemotesAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            _Logging.Debug(_Header + "fetching remotes: " + repoPath);
            await Processes.RunGitAsync(repoPath, token, "fetch", "--all", "--prune", "--quiet").ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task FetchBranchAsync(string repoPath, string branch, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branch)) throw new ArgumentNullException(nameof(branch));
            GitProcessResult origin = await Processes.ExecuteProcessAsync(repoPath, "git", new int[] { 2 }, token, "remote", "get-url", "origin").ConfigureAwait(false);
            if (origin.Succeeded)
            {
                string refspec = "+refs/heads/" + branch + ":refs/remotes/origin/" + branch;
                string lastError = "";
                for (int attempt = 1; attempt <= _FetchBranchAttempts; attempt++)
                {
                    GitProcessResult fetched = await Processes.ExecuteProcessAsync(repoPath, "git", token, "fetch", "--no-tags", "--quiet", "origin", refspec).ConfigureAwait(false);
                    if (fetched.Succeeded) return;
                    lastError = fetched.StandardError.Trim();
                    if (attempt < _FetchBranchAttempts) await Task.Delay(250 * attempt, token).ConfigureAwait(false);
                }

                _Logging.Warn(_Header + "could not fetch " + branch + " from origin in " + repoPath + " after " + _FetchBranchAttempts + " attempts, fetching all remotes: " + lastError);
            }

            await FetchRemotesAsync(repoPath, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Count commits between two refs (git rev-list --left-right --count baseRef...headRef).
        /// </summary>
        /// <param name="repoPath">Repository path (working tree or bare repository).</param>
        /// <param name="baseRef">Base ref.</param>
        /// <param name="headRef">Head ref.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The counts, or null when either ref does not resolve.</returns>
        public async Task<GitDivergenceCounts?> GetDivergenceAsync(string repoPath, string baseRef, string headRef, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(baseRef)) throw new ArgumentNullException(nameof(baseRef));
            if (String.IsNullOrEmpty(headRef)) throw new ArgumentNullException(nameof(headRef));

            if (!await RefResolvesAsync(repoPath, baseRef, token).ConfigureAwait(false)) return null;
            if (!await RefResolvesAsync(repoPath, headRef, token).ConfigureAwait(false)) return null;

            string counts;
            try
            {
                counts = await Processes.RunGitAsync(repoPath, token, "rev-list", "--left-right", "--count", baseRef + "..." + headRef).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                return null;
            }

            string[] parts = counts.Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return null;
            if (!Int32.TryParse(parts[0], out int behind)) return null;
            if (!Int32.TryParse(parts[1], out int ahead)) return null;
            return new GitDivergenceCounts(ahead, behind);
        }

        /// <inheritdoc />
        public async Task<bool?> IsAncestorAsync(string repoPath, string ancestorRef, string descendantRef, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(ancestorRef)) throw new ArgumentNullException(nameof(ancestorRef));
            if (String.IsNullOrEmpty(descendantRef)) throw new ArgumentNullException(nameof(descendantRef));

            if (!await RefResolvesAsync(repoPath, ancestorRef, token).ConfigureAwait(false)) return null;
            if (!await RefResolvesAsync(repoPath, descendantRef, token).ConfigureAwait(false)) return null;

            GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "merge-base", "--is-ancestor", ancestorRef, descendantRef).ConfigureAwait(false);
            if (result.ExitCode == 0) return true;
            if (result.ExitCode == 1) return false;
            return null;
        }

        /// <inheritdoc />
        public async Task<bool> CommitAllAsync(string worktreePath, string message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));

            string status = (await Processes.RunGitAsync(worktreePath, token, "status", "--porcelain", "--untracked-files=all").ConfigureAwait(false)).Trim();
            if (status.Length == 0) return false;

            // Untracked scratch files (README.md.backup, *.orig) are not the captain's work: leave them in the worktree.
            List<string> scratch = new List<string>();
            string untracked = await Processes.RunGitAsync(worktreePath, token, "ls-files", "--others", "--exclude-standard", "-z").ConfigureAwait(false);
            foreach (string path in GitMachineOutputParser.ParsePathListZ(untracked))
                if (ScratchFileMatcher.IsScratchFile(path)) scratch.Add(path);

            await Processes.RunGitAsync(worktreePath, token, "add", "-A").ConfigureAwait(false);
            if (scratch.Count > 0)
            {
                for (int i = 0; i < scratch.Count; i += 100)
                {
                    List<string> args = new List<string> { "reset", "-q", "--" };
                    foreach (string path in scratch.Skip(i).Take(100)) args.Add(":(literal)" + path);
                    await Processes.RunGitAsync(worktreePath, token, args.ToArray()).ConfigureAwait(false);
                }

                string staged = await Processes.RunGitAsync(worktreePath, token, "diff", "--cached", "--name-only", "-z").ConfigureAwait(false);
                if (GitMachineOutputParser.ParsePathListZ(staged).Count == 0) return false;
            }

            try
            {
                await Processes.RunGitAsync(worktreePath, token, "commit", "--no-verify", "-m", message).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                // No git identity on this host: commit as Armada rather than lose the work. Any other failure is rethrown.
                if (await HasCommitIdentityAsync(worktreePath, token).ConfigureAwait(false)) throw;
                await Processes.RunGitAsync(worktreePath, token, "-c", "user.name=Armada", "-c", "user.email=armada@localhost", "commit", "--no-verify", "-m", message).ConfigureAwait(false);
            }

            return true;
        }

        /// <inheritdoc />
        public async Task<GitWorkingTreeStatus?> SetAsideChangesAsync(string worktreePath, string refName, string message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(refName)) throw new ArgumentNullException(nameof(refName));
            if (String.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));

            GitWorkingTreeStatus status = await GetWorkingTreeStatusAsync(worktreePath, token).ConfigureAwait(false);
            if (status.IsClean) return null;
            await Processes.RunGitAsync(worktreePath, token, "add", "-A").ConfigureAwait(false);
            string tree = (await Processes.RunGitAsync(worktreePath, token, "write-tree").ConfigureAwait(false)).Trim();
            List<string> commit = new List<string> { "commit-tree", tree, "-p", "HEAD", "-m", message };
            if (!await HasCommitIdentityAsync(worktreePath, token).ConfigureAwait(false)) commit.InsertRange(0, new[] { "-c", "user.name=Armada", "-c", "user.email=armada@localhost" });
            string stored = (await Processes.RunGitAsync(worktreePath, token, commit.ToArray()).ConfigureAwait(false)).Trim();
            await Processes.RunGitAsync(worktreePath, token, "update-ref", refName, stored).ConfigureAwait(false);

            // Only now, with the ref written, may the worktree lose them.
            await Processes.RunGitAsync(worktreePath, token, "reset", "--hard", "-q", "HEAD").ConfigureAwait(false);
            return status;
        }

        /// <summary>
        /// Summarize the working tree (git status --porcelain).
        /// </summary>
        /// <param name="repoPath">Working tree path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The working tree status.</returns>
        /// <exception cref="ArgumentNullException">Thrown when repoPath is null or empty.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git status fails.</exception>
        public async Task<GitWorkingTreeStatus> GetWorkingTreeStatusAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            string output = await Processes.RunGitAsync(repoPath, token, "status", "--porcelain=v2", "-z", "--untracked-files=all").ConfigureAwait(false);
            GitWorkingTreeStatus status = new GitWorkingTreeStatus();
            // Porcelain v2 separates a record's fields with spaces and ends it with the path, which may hold spaces itself.
            void AddPath(string record, int fieldsBefore)
            {
                string[] parts = record.Split(' ', fieldsBefore + 1);
                if (parts.Length > fieldsBefore && status.Paths.Count < GitWorkingTreeStatus.MaxPaths) status.Paths.Add(parts[fieldsBefore]);
            }

            int modified = 0;
            int untracked = 0;
            List<string> fields = GitMachineOutputParser.SplitNul(output);
            for (int i = 0; i < fields.Count; i++)
            {
                string field = fields[i];
                if (field.Length < 2 || field[1] != ' ') continue;
                switch (field[0])
                {
                    case '1':
                    case 'u':
                        modified++;
                        AddPath(field, field[0] == '1' ? 8 : 10);
                        break;
                    case '2':
                        // A rename or copy record is followed by its original path as a separate field.
                        modified++;
                        AddPath(field, 9);
                        i++;
                        break;
                    case '?':
                        untracked++;
                        if (status.Paths.Count < GitWorkingTreeStatus.MaxPaths) status.Paths.Add(field.Substring(2));
                        break;
                }
            }

            status.ModifiedCount = modified;
            status.UntrackedCount = untracked;
            return status;
        }

        /// <summary>
        /// Get the checked-out branch name.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The branch name, or null when HEAD is detached or cannot be read.</returns>
        public async Task<string?> GetCurrentBranchAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "symbolic-ref", "--short", "-q", "HEAD").ConfigureAwait(false);
            if (!result.Succeeded) return null;
            string trimmed = result.StandardOutput.Trim();
            return String.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        /// <summary>
        /// Get the committer timestamp of the HEAD commit in UTC.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The timestamp, or null when the repository has no commits.</returns>
        public async Task<DateTime?> GetLastCommitUtcAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (!await RefResolvesAsync(repoPath, "HEAD", token).ConfigureAwait(false)) return null;

            try
            {
                string output = await Processes.RunGitAsync(repoPath, token, "log", "-1", "--format=%cI", "HEAD").ConfigureAwait(false);
                if (DateTimeOffset.TryParse(output.Trim(), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTimeOffset parsed))
                    return parsed.UtcDateTime;
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        /// <summary>
        /// List repository-relative paths of every file tracked at HEAD.
        /// </summary>
        /// <param name="repoPath">Repository path.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tracked file paths with forward slashes; empty when the repository has no commits.</returns>
        public async Task<IReadOnlyList<string>> ListTrackedFilesAsync(string repoPath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (!await RefResolvesAsync(repoPath, "HEAD", token).ConfigureAwait(false)) return new List<string>();

            string output = await Processes.RunGitAsync(repoPath, token, "ls-tree", "-r", "-z", "--name-only", "HEAD").ConfigureAwait(false);
            return GitMachineOutputParser.ParsePathListZ(output);
        }

        /// <summary>
        /// Check whether a path is a bare git repository.
        /// </summary>
        /// <param name="path">Path to check.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True for a bare repository; false otherwise.</returns>
        public async Task<bool> IsBareRepositoryAsync(string path, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(path)) return false;
            if (_Commands == null && !Directory.Exists(path)) return false;
            GitProcessResult result = await Processes.ExecuteProcessAsync(path, "git", _NotARepository, token, "rev-parse", "--is-bare-repository").ConfigureAwait(false);
            return result.Succeeded && String.Equals(result.StandardOutput.Trim(), "true", StringComparison.Ordinal);
        }

        /// <inheritdoc />
        public async Task<string?> ResolveBranchTipAsync(string repoPath, string branch, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branch)) throw new ArgumentNullException(nameof(branch));
            if (!GitRevisionNames.IsSafeBranchName(branch)) throw new ArgumentException("Branch is not a valid branch name: " + branch, nameof(branch));

            List<string> candidates = new List<string>();
            if (!GitRevisionNames.IsFullCommitId(branch) && !branch.StartsWith("refs/", StringComparison.Ordinal))
            {
                candidates.Add("refs/heads/" + branch);
                candidates.Add("refs/remotes/origin/" + branch);
            }
            candidates.Add(branch);

            foreach (string candidate in candidates)
            {
                GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "rev-parse", "--verify", "--quiet", candidate + "^{commit}").ConfigureAwait(false);
                if (!result.Succeeded) continue;
                string sha = result.StandardOutput.Trim();
                if (GitRevisionNames.IsFullCommitId(sha)) return sha;
            }

            return null;
        }

        /// <inheritdoc />
        public async Task<string?> GetMergeBaseAsync(string repoPath, string a, string b, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(a)) throw new ArgumentNullException(nameof(a));
            if (String.IsNullOrEmpty(b)) throw new ArgumentNullException(nameof(b));
            RequireRevision(a, nameof(a));
            RequireRevision(b, nameof(b));

            try
            {
                if (!await RefResolvesAsync(repoPath, a, token).ConfigureAwait(false)) return null;
                if (!await RefResolvesAsync(repoPath, b, token).ConfigureAwait(false)) return null;
                GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "merge-base", a, b).ConfigureAwait(false);
                if (!result.Succeeded) return null;
                string sha = result.StandardOutput.Trim();
                return GitRevisionNames.IsFullCommitId(sha) ? sha : null;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "merge-base failed in " + repoPath + ": " + ex.Message);
                return null;
            }
        }

        #endregion

        #region Forwarded-Methods

        /// <inheritdoc />
        public Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default) => Merges.MergeBranchLocalAsync(targetWorkDir, sourceRepoPath, branchName, targetBranch, commitMessage, token);

        /// <inheritdoc />
        public Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default) => Merges.MergeCommitAsync(worktreePath, commitHash, fetchBranch, message, token);

        /// <inheritdoc />
        public Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default) => Merges.MergeBranchesAsync(repoPath, sourceBranch, targetBranch, push, token);

        /// <inheritdoc />
        public Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default) => Merges.ForceAdvanceBranchAsync(worktreePath, branchName, commitHash, token);

        /// <inheritdoc />
        public Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default) => Worktrees.IsWorktreeRegisteredAsync(repoPath, worktreePath, token);

        /// <inheritdoc />
        public Task<VesselCommitActivity> GetCommitActivityAsync(string repoPath, string branch, DateTime fromDate, DateTime toDate, int utcOffsetMinutes, CancellationToken token = default) => History.GetCommitActivityAsync(repoPath, branch, fromDate, toDate, utcOffsetMinutes, token);

        /// <inheritdoc />
        public Task<GitCommitLogPage> GetCommitLogAsync(string repoPath, string tipSha, long? untilUnixSeconds, int skip, int limit, CancellationToken token = default) => History.GetCommitLogAsync(repoPath, tipSha, untilUnixSeconds, skip, limit, token);

        /// <inheritdoc />
        public Task<GitCommitRange?> GetCommitRangeAsync(string repoPath, string fromRef, string toRef, int limit, CancellationToken token = default) => History.GetCommitRangeAsync(repoPath, fromRef, toRef, limit, token);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> FindCommitsByTrailerAsync(string repoPath, string revision, string trailerKey, string trailerValue, DateTime? sinceUtc, int maxCount, CancellationToken token = default) => History.FindCommitsByTrailerAsync(repoPath, revision, trailerKey, trailerValue, sinceUtc, maxCount, token);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> GetRecentCommitsForPathsAsync(string worktreePath, IReadOnlyList<string> paths, int maxPerPath, CancellationToken token = default) => History.GetRecentCommitsForPathsAsync(worktreePath, paths, maxPerPath, token);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> FindExistingSubjectTermsAsync(string worktreePath, IReadOnlyList<string> terms, CancellationToken token = default) => History.FindExistingSubjectTermsAsync(worktreePath, terms, token);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> GetChangedFilesSinceAsync(string worktreePath, string startCommit, CancellationToken token = default) => History.GetChangedFilesSinceAsync(worktreePath, startCommit, token);

        /// <inheritdoc />
        public Task<IReadOnlyList<BranchInfo>> ListBranchTipsAsync(string repoPath, string defaultBranch = "main", CancellationToken token = default) => History.ListBranchTipsAsync(repoPath, defaultBranch, token);

        /// <inheritdoc />
        public Task MeasureBranchDivergenceAsync(string repoPath, string defaultBranch, IReadOnlyList<BranchInfo> branches, CancellationToken token = default) => History.MeasureBranchDivergenceAsync(repoPath, defaultBranch, branches, token);

        #endregion

        #region Private-Methods

        // True when the remote target already holds the commit, false when it moved to history the commit does not
        // descend from (a retry would be refused again), null when it can still fast-forward or could not be read.
        private async Task<bool?> ReadPushTargetStateAsync(string worktreePath, string commitHash, string targetBranch, CancellationToken token)
        {
            GitProcessResult fetched = await Processes.ExecuteProcessAsync(worktreePath, "git", token,
                "fetch", "--no-tags", "origin", "refs/heads/" + targetBranch).ConfigureAwait(false);
            if (!fetched.Succeeded) return null;
            GitProcessResult head = await Processes.ExecuteProcessAsync(worktreePath, "git", token, "rev-parse", "FETCH_HEAD").ConfigureAwait(false);
            if (!head.Succeeded) return null;
            string remoteHead = head.StandardOutput.Trim();
            if (String.Equals(remoteHead, commitHash, StringComparison.OrdinalIgnoreCase)) return true;
            bool? fastForward = await IsAncestorAsync(worktreePath, remoteHead, commitHash, token).ConfigureAwait(false);
            return fastForward == false ? false : null;
        }


        internal static string LocalBranchName(string refName)
        {
            if (refName.StartsWith(_HeadsRefPrefix, StringComparison.Ordinal))
                return refName.Substring(_HeadsRefPrefix.Length);
            return refName;
        }

        private async Task FetchCoreAsync(string repoPath)
        {
            // Ensure the fetch refspec is configured (bare repos cloned before the fix may lack it)
            try
            {
                string currentRefspec = await Processes.RunGitAsync(repoPath, "config", "--get", "remote.origin.fetch").ConfigureAwait(false);
                if (String.IsNullOrWhiteSpace(currentRefspec) || !String.Equals(currentRefspec.Trim(), _SafeFetchRefspec, StringComparison.Ordinal))
                {
                    await EnsureSafeFetchRefspecAsync(repoPath).ConfigureAwait(false);
                }
            }
            catch
            {
                // Config key missing entirely: set it
                await EnsureSafeFetchRefspecAsync(repoPath).ConfigureAwait(false);
            }

            // Prune stale worktree registrations before fetching to avoid
            // "refusing to fetch into branch checked out at ..." errors
            // from worktrees that no longer exist on disk.
            try
            {
                await Processes.RunGitAsync(repoPath, "worktree", "prune").ConfigureAwait(false);
            }
            catch
            {
                // Best effort: don't let prune failure block fetch
            }

            _Logging.Debug(_Header + "fetching: " + repoPath);
            try
            {
                await Processes.RunGitAsync(repoPath, "fetch", "--all", "--prune").ConfigureAwait(false);
            }
            catch (GitCommandException ex)
            {
                // Some remote's configured refspec could not be applied (for example a refspec that targets a
                // branch checked out in a worktree). Fetch origin with an explicit remote-tracking refspec,
                // which never writes to refs/heads and so cannot be refused for a checked-out branch.
                _Logging.Warn(_Header + "full fetch failed (exit " + ex.ExitCode + "), fetching origin into remote-tracking refs: " + ex.StandardError.Trim());
                await Processes.RunGitAsync(repoPath, "fetch", "--prune", "origin", _SafeFetchRefspec).ConfigureAwait(false);
            }
        }

        internal static void RequireRevision(string revision, string name)
        {
            if (revision.StartsWith("-", StringComparison.Ordinal)) throw new ArgumentException(name + " must not start with '-'.", name);
        }

        internal async Task<string?> ResolveCommitShaAsync(string repoPath, string gitRef, CancellationToken token)
        {
            GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "rev-parse", "--verify", "--quiet", gitRef + "^{commit}").ConfigureAwait(false);
            if (!result.Succeeded) return null;
            string sha = result.StandardOutput.Trim();
            return GitRevisionNames.IsFullCommitId(sha) ? sha : null;
        }

        internal async Task<bool> RefResolvesAsync(string repoPath, string gitRef, CancellationToken token)
        {
            GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "rev-parse", "--verify", "--quiet", gitRef + "^{commit}").ConfigureAwait(false);
            return result.Succeeded;
        }

        // git var exits non-zero when it cannot determine an author or committer identity, as git commit would.
        private async Task<bool> HasCommitIdentityAsync(string worktreePath, CancellationToken token)
        {
            try
            {
                await Processes.RunGitAsync(worktreePath, token, "var", "GIT_AUTHOR_IDENT").ConfigureAwait(false);
                await Processes.RunGitAsync(worktreePath, token, "var", "GIT_COMMITTER_IDENT").ConfigureAwait(false);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        internal static void AddChangedPaths(string gitOutput, HashSet<string> changedFiles)
        {
            foreach (string path in GitMachineOutputParser.ParsePathListZ(gitOutput))
            {
                changedFiles.Add(path);
            }
        }

        internal async Task<string> ResolveCommitAsync(string workingDirectory, string gitRef)
        {
            if (String.IsNullOrEmpty(workingDirectory)) throw new ArgumentNullException(nameof(workingDirectory));
            if (String.IsNullOrEmpty(gitRef)) throw new ArgumentNullException(nameof(gitRef));

            string result = await Processes.RunGitAsync(workingDirectory, "rev-parse", "--verify", gitRef).ConfigureAwait(false);
            return result.Trim();
        }

        private async Task EnsureSafeFetchRefspecAsync(string repoPath)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            await Processes.RunGitAsync(repoPath, "config", "--replace-all", "remote.origin.fetch", _SafeFetchRefspec).ConfigureAwait(false);
        }

        internal bool IsWindowsHost(string workDir)
        {
            // A remote (Harbor) dock runs on its own OS; infer it from the dock path rather than this process.
            if (_Commands == null) return OperatingSystem.IsWindows();
            return workDir.Contains('\\') || (workDir.Length >= 2 && workDir[1] == ':' && Char.IsLetter(workDir[0]));
        }

        internal async Task<bool> ShowRefExistsAsync(string repoPath, string fullRef, CancellationToken token)
        {
            GitProcessResult result = await Processes.ExecuteProcessAsync(repoPath, "git", _NoMatch, token, "show-ref", "--verify", "--quiet", fullRef).ConfigureAwait(false);
            return result.Succeeded;
        }

        /// <summary>
        /// Choose the diff range for HEAD against a base branch from git merge-base's exit code:
        /// 0 = base...HEAD, 1 (no common ancestor) = base..HEAD, anything else = the base does not resolve here, and
        /// origin's branch of that name is asked the same way. Null when neither resolves.
        /// </summary>
        private async Task<string?> ResolveDiffRangeAsync(string worktreePath, string baseBranch, CancellationToken token)
        {
            // Only a branch name has a counterpart on origin: a commit id, a full ref or an expression (HEAD~1) means itself.
            bool isBranchName = GitRevisionNames.IsSafeBranchName(baseBranch)
                && !GitRevisionNames.IsFullCommitId(baseBranch)
                && !baseBranch.StartsWith("refs/", StringComparison.Ordinal);
            string? remote = isBranchName ? "refs/remotes/origin/" + baseBranch : null;

            GitProcessResult mergeBase = await Processes.ExecuteProcessAsync(worktreePath, "git", _NoMatch, token, "merge-base", baseBranch, "HEAD").ConfigureAwait(false);
            if (mergeBase.ExitCode == 1) return baseBranch + "..HEAD";
            if (remote == null) return mergeBase.ExitCode == 0 ? baseBranch + "...HEAD" : null;

            GitProcessResult remoteBase = await Processes.ExecuteProcessAsync(worktreePath, "git", _NoMatch, token, "merge-base", remote, "HEAD").ConfigureAwait(false);
            if (mergeBase.ExitCode == 0)
            {
                // A local base branch that nobody pulled lags its remote, and the diff would then show everything that landed
                // since. The remote's branch is the base when HEAD left it later than it left the local one.
                if (remoteBase.ExitCode == 0 && remoteBase.StandardOutput.Trim() != mergeBase.StandardOutput.Trim())
                {
                    GitProcessResult later = await Processes.ExecuteProcessAsync(worktreePath, "git", _NoMatch, token,
                        "merge-base", "--is-ancestor", mergeBase.StandardOutput.Trim(), remoteBase.StandardOutput.Trim()).ConfigureAwait(false);
                    if (later.ExitCode == 0) return remote + "...HEAD";
                }
                return baseBranch + "...HEAD";
            }

            // A checkout can hold the base only as origin's branch, when nobody made a local copy of it.
            if (remoteBase.ExitCode == 0) return remote + "...HEAD";
            if (remoteBase.ExitCode == 1) return remote + "..HEAD";
            return null;
        }

        private static string[] BuildDiffArgs(string range)
        {
            // Fixed prefixes and no external diff/color so the snapshot is canonical regardless of user config.
            return new string[] { "diff", "--no-color", "--no-ext-diff", "--src-prefix=a/", "--dst-prefix=b/", range };
        }

        private static GhPullRequestView? DeserializeGh(string json)
        {
            if (String.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonSerializer.Deserialize<GhPullRequestView>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static bool IsAbsoluteHttpUrl(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return false;
            return Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        }

        #endregion
    }
}
