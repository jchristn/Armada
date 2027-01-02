namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Worktree and local branch provisioning for GitService: creating a dock's worktree from the best available
    /// branch source, keeping local branches in step with the remote, and reading registered worktrees. Split from
    /// GitService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class GitWorktreeProvisioner
    {
        #region Private-Members

        private readonly string _Header = "[GitWorktreeProvisioner] ";
        private readonly GitService _Git;

        // Git 2.42 and later say the first.
        private static readonly string[] _HolderPhrases = new[] { "is already used by worktree at '", "is already checked out at '" };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal GitWorktreeProvisioner(GitService admiral)
        {
            _Git = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        internal async Task CreateWorktreeCoreAsync(string repoPath, string worktreePath, string branchName, string baseBranch, bool fetch, CancellationToken token)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            _Git.Logging.Debug(_Header + "creating worktree: " + worktreePath + " branch: " + branchName);

            string normalizedRepoPath = Path.GetFullPath(repoPath);
            SemaphoreSlim repoLock = GitService.RepoLocks.GetOrAdd(normalizedRepoPath, _ => new SemaphoreSlim(1, 1));
            await repoLock.WaitAsync(token).ConfigureAwait(false);
            bool createdBranchRef = false;

            try
            {
                bool hasBaseBranch = await EnsureLocalBranchCoreAsync(repoPath, baseBranch, fetch, token).ConfigureAwait(false);
                if (!hasBaseBranch)
                {
                    throw new InvalidOperationException("Unable to prepare base branch " + baseBranch + " in repository " + repoPath);
                }

                bool branchExists = await _Git.BranchExistsAsync(repoPath, branchName, token).ConfigureAwait(false);
                if (branchExists)
                {
                    await SyncLocalBranchFromRemoteAsync(repoPath, branchName).ConfigureAwait(false);
                }
                else
                {
                    branchExists = await SyncLocalBranchFromRemoteAsync(repoPath, branchName).ConfigureAwait(false);
                }

                if (branchExists)
                {
                    _Git.Logging.Debug(_Header + "attaching worktree to existing branch: " + branchName);
                    await _Git.Processes.RunGitAsync(repoPath, "worktree", "add", worktreePath, branchName).ConfigureAwait(false);
                }
                else
                {
                    string baseRef = "refs/heads/" + baseBranch;
                    string baseCommit = await _Git.ResolveCommitAsync(repoPath, baseRef).ConfigureAwait(false);

                    // Create the branch ref in the bare repo first, then attach the worktree to
                    // that branch by name. This keeps HEAD on the named branch and avoids the
                    // detach/rebind sequence that can materialize an unborn branch under load.
                    await _Git.Processes.RunGitAsync(repoPath, "branch", branchName, baseCommit).ConfigureAwait(false);
                    createdBranchRef = true;
                    await _Git.Processes.RunGitAsync(repoPath, "worktree", "add", worktreePath, branchName).ConfigureAwait(false);

                    string createdHead = await _Git.ResolveCommitAsync(worktreePath, "HEAD").ConfigureAwait(false);
                    if (!String.Equals(createdHead, baseCommit, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("New worktree branch " + branchName +
                            " was expected to start at " + baseCommit + " from " + baseRef +
                            " but HEAD resolved to " + createdHead);
                    }
                }

                string currentBranch = (await _Git.Processes.RunGitAsync(worktreePath, "rev-parse", "--abbrev-ref", "HEAD").ConfigureAwait(false)).Trim();
                if (!String.Equals(currentBranch, branchName, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException("Worktree " + worktreePath +
                        " was expected to be on branch " + branchName +
                        " but is on " + currentBranch);
                }

                await _Git.Merges.EnsureTrackedFilesCleanAsync(worktreePath, token).ConfigureAwait(false);

                // Agent-driven plain `git push` should publish the current branch rather than
                // attempting to update the inherited base-branch upstream (commonly `main`).
                await _Git.Processes.RunGitAsync(worktreePath, "config", "push.default", "current").ConfigureAwait(false);
            }
            catch
            {
                try
                {
                    if (_Git.CommandsExecutor != null || Directory.Exists(worktreePath))
                    {
                        await _Git.Processes.RunGitAsync(repoPath, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
                    }
                }
                catch
                {
                }

                if (createdBranchRef)
                {
                    try
                    {
                        await _Git.Processes.RunGitAsync(repoPath, "branch", "-D", branchName).ConfigureAwait(false);
                    }
                    catch
                    {
                    }
                }

                throw;
            }
            finally
            {
                repoLock.Release();
            }
        }

        internal async Task<bool> EnsureLocalBranchCoreAsync(string repoPath, string branchName, bool fetch, CancellationToken token)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            if (fetch) await _Git.FetchAsync(repoPath, token).ConfigureAwait(false);

            if (await SyncLocalBranchFromRemoteAsync(repoPath, branchName).ConfigureAwait(false))
            {
                return true;
            }

            if (await _Git.BranchExistsAsync(repoPath, branchName, token).ConfigureAwait(false))
            {
                return true;
            }

            string? baseRef = await ResolveFallbackBranchSourceAsync(repoPath).ConfigureAwait(false);
            if (String.IsNullOrEmpty(baseRef))
            {
                return false;
            }

            _Git.Logging.Debug(_Header + "creating local branch " + branchName + " from " + baseRef);
            await _Git.Processes.RunGitAsync(repoPath, "branch", branchName, baseRef).ConfigureAwait(false);
            return true;
        }

        internal async Task<string?> ResolveFallbackBranchSourceAsync(string repoPath)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));

            string? remoteHeadRef = await TryResolveRemoteHeadRefAsync(repoPath).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(remoteHeadRef))
            {
                return remoteHeadRef;
            }

            string[] preferredRefs =
            {
                "refs/remotes/origin/main",
                "refs/remotes/origin/master",
                "refs/heads/main",
                "refs/heads/master"
            };

            foreach (string gitRef in preferredRefs)
            {
                if (await RefExistsAsync(repoPath, gitRef).ConfigureAwait(false))
                {
                    return gitRef;
                }
            }

            string? firstRemoteRef = await GetFirstBranchRefAsync(repoPath, "refs/remotes/origin").ConfigureAwait(false);
            if (!String.IsNullOrEmpty(firstRemoteRef))
            {
                return firstRemoteRef;
            }

            return await GetFirstBranchRefAsync(repoPath, "refs/heads").ConfigureAwait(false);
        }

        internal async Task<string?> TryResolveRemoteHeadRefAsync(string repoPath)
        {
            GitProcessResult result = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", GitService.NoMatch, CancellationToken.None, "symbolic-ref", "-q", "refs/remotes/origin/HEAD").ConfigureAwait(false);
            if (!result.Succeeded) return null;

            string remoteHead = result.StandardOutput.Trim();
            if (!String.IsNullOrEmpty(remoteHead) && await RefExistsAsync(repoPath, remoteHead).ConfigureAwait(false))
            {
                return remoteHead;
            }

            return null;
        }

        internal async Task<bool> RefExistsAsync(string repoPath, string gitRef)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(gitRef)) throw new ArgumentNullException(nameof(gitRef));

            GitProcessResult result = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", GitService.NoMatch, CancellationToken.None, "rev-parse", "--verify", "--quiet", gitRef).ConfigureAwait(false);
            return result.Succeeded;
        }

        internal async Task<string?> GetFirstBranchRefAsync(string repoPath, string refPrefix)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(refPrefix)) throw new ArgumentNullException(nameof(refPrefix));

            string refs;
            try
            {
                refs = await _Git.Processes.RunGitAsync(repoPath, "for-each-ref", "--format=%(refname)", refPrefix).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                return null;
            }

            foreach (string line in refs.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string gitRef = line.Trim();
                if (String.IsNullOrEmpty(gitRef)) continue;
                if (gitRef.EndsWith("/HEAD", StringComparison.Ordinal)) continue;
                return gitRef;
            }

            return null;
        }

        internal async Task<bool> SyncLocalBranchFromRemoteAsync(string repoPath, string branchName)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            if (!await _Git.ShowRefExistsAsync(repoPath, "refs/remotes/origin/" + branchName, CancellationToken.None).ConfigureAwait(false))
            {
                return false;
            }

            if (await IsBranchCheckedOutInWorktreeAsync(repoPath, branchName).ConfigureAwait(false))
            {
                _Git.Logging.Debug(_Header + "skipping local ref sync for " + branchName + " because it is checked out in a worktree");
                return await _Git.BranchExistsAsync(repoPath, branchName).ConfigureAwait(false);
            }

            if (await _Git.BranchExistsAsync(repoPath, branchName).ConfigureAwait(false))
            {
                await FastForwardLocalBranchAsync(repoPath, branchName).ConfigureAwait(false);
            }
            else
            {
                await _Git.Processes.RunGitAsync(repoPath, "branch", branchName, "refs/remotes/origin/" + branchName).ConfigureAwait(false);
            }

            return true;
        }

        // Move an existing local branch to origin's tip only when that is a fast-forward (the local tip is a strict ancestor
        // of the remote tip). A branch that is ahead of origin, has diverged from it, or cannot be compared keeps its tip, so
        // no local commit is ever discarded; the branch is left as it is and a warning names both commits.
        internal async Task FastForwardLocalBranchAsync(string repoPath, string branchName)
        {
            string localRef = "refs/heads/" + branchName;
            string remoteRef = "refs/remotes/origin/" + branchName;
            string localCommit = await _Git.ResolveCommitAsync(repoPath, localRef).ConfigureAwait(false);
            string remoteCommit = await _Git.ResolveCommitAsync(repoPath, remoteRef).ConfigureAwait(false);
            if (String.Equals(localCommit, remoteCommit, StringComparison.OrdinalIgnoreCase)) return;

            // Ahead counts commits only on the remote ref, Behind commits only on the local ref.
            GitDivergenceCounts? divergence = await _Git.GetDivergenceAsync(repoPath, localRef, remoteRef, CancellationToken.None).ConfigureAwait(false);
            if (divergence != null && divergence.Behind == 0 && divergence.Ahead > 0)
            {
                // update-ref with the expected old value refuses the move if the branch changed since it was read.
                await _Git.Processes.RunGitAsync(repoPath, "update-ref", "-m", "armada: fast-forward to origin/" + branchName, localRef, remoteCommit, localCommit).ConfigureAwait(false);
                _Git.Logging.Debug(_Header + "fast-forwarded " + branchName + " from " + localCommit + " to origin " + remoteCommit);
                return;
            }

            string state = divergence == null
                ? "could not be compared with"
                : divergence.Ahead == 0 ? "is ahead of" : "has diverged from";
            _Git.Logging.Warn(_Header + "keeping local branch " + branchName + " at " + localCommit + ": it " + state + " origin/" + branchName + " at " + remoteCommit
                + (divergence == null ? "" : " (" + divergence.Behind + " local-only, " + divergence.Ahead + " remote-only commits)")
                + "; it was not reset, so its local commits are kept");
        }

        internal async Task<bool> IsBranchCheckedOutInWorktreeAsync(string repoPath, string branchName)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            List<GitWorktreeEntry> worktrees = await ListWorktreesAsync(repoPath, CancellationToken.None).ConfigureAwait(false);
            string targetRef = "refs/heads/" + branchName;

            foreach (GitWorktreeEntry entry in worktrees)
            {
                if (String.Equals(entry.BranchRef, targetRef, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The worktree git names when it refuses a branch because another worktree has it, also one that only an unfinished
        /// rebase or bisect ties to the branch, which git's worktree list does not show. Null when the text is another failure.
        /// </summary>
        internal static string? ParseBranchHolder(string? text)
        {
            foreach (string phrase in _HolderPhrases)
            {
                int at = (text ?? String.Empty).IndexOf(phrase, StringComparison.Ordinal);
                if (at < 0) continue;
                int start = at + phrase.Length;
                // A path may hold a quote itself, so the closing one is the last of the line.
                int line = text!.IndexOfAny(new[] { '\r', '\n' }, start);
                int end = text.LastIndexOf('\'', (line < 0 ? text.Length : line) - 1);
                if (end > start) return text.Substring(start, end - start);
            }

            return null;
        }

        internal async Task<bool> TryEnsureLocalBranchAsync(string repoPath, string branchName, CancellationToken token)
        {
            try
            {
                return await _Git.EnsureLocalBranchAsync(repoPath, branchName, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Git.Logging.Warn(_Header + "unable to sync target branch " + branchName + " from origin in " + repoPath + ": " + ex.ToString());
                return false;
            }
        }

        internal async Task<List<GitWorktreeEntry>> ListWorktreesAsync(string repoPath, CancellationToken token)
        {
            GitProcessResult nul = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", GitService.UsageError, token, "worktree", "list", "--porcelain", "-z").ConfigureAwait(false);
            if (nul.Succeeded) return GitMachineOutputParser.ParseWorktreeList(nul.StandardOutput, true);

            // git older than 2.36 rejects -z as a usage error (exit 129); use the newline form there.
            if (nul.ExitCode == 129)
            {
                string output = await _Git.Processes.RunGitAsync(repoPath, token, "worktree", "list", "--porcelain").ConfigureAwait(false);
                return GitMachineOutputParser.ParseWorktreeList(output, false);
            }

            throw new GitCommandException("git", new List<string> { "worktree", "list", "--porcelain", "-z" }, nul.ExitCode, nul.StandardOutput, nul.StandardError);
        }

        /// <summary>
        /// Check if a path is registered as a git worktree.
        /// </summary>
        public async Task<bool> IsWorktreeRegisteredAsync(string repoPath, string worktreePath, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            try
            {
                List<GitWorktreeEntry> worktrees = await ListWorktreesAsync(repoPath, token).ConfigureAwait(false);
                // git reports symlink-resolved paths (e.g. /private/var on macOS), so compare canonical forms.
                string normalizedTarget = PathCanonicalizer.Canonicalize(worktreePath);

                foreach (GitWorktreeEntry entry in worktrees)
                {
                    string normalizedRegistered = PathCanonicalizer.Canonicalize(entry.Path);
                    if (String.Equals(normalizedRegistered, normalizedTarget, StringComparison.OrdinalIgnoreCase))
                        return true;
                }

                return false;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is TimeoutException)
            {
                return false;
            }
        }

        internal async Task<string> ResolveWorktreeRepoPathAsync(string worktreePath)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));

            string commonDir = (await _Git.Processes.RunGitAsync(worktreePath, "rev-parse", "--git-common-dir").ConfigureAwait(false)).Trim();
            if (String.IsNullOrEmpty(commonDir))
            {
                throw new InvalidOperationException("Unable to resolve common git dir for worktree " + worktreePath);
            }

            if (!Path.IsPathRooted(commonDir))
            {
                commonDir = Path.GetFullPath(Path.Combine(worktreePath, commonDir));
            }

            return commonDir;
        }

        #endregion
    }
}
