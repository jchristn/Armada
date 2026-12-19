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
    /// Merges for GitService: local merges into a working checkout with restore on failure, commit merges, branch
    /// merges and forced branch advances. Split from GitService (R17-3.2).
    /// Thread safety: safe to call from any thread; callers serialize work on one checkout.
    /// </summary>
    internal sealed class GitMergeOperations
    {
        #region Private-Members

        private readonly string _Header = "[GitMergeOperations] ";
        private readonly GitService _Git;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal GitMergeOperations(GitService admiral)
        {
            _Git = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Merge a branch from a source repository into a target branch of a working directory (often the user's own
        /// checkout). The checkout must have no uncommitted changes to tracked files. When a target branch is given:
        /// the branch the checkout was on (or its detached commit) is recorded, the target branch is checked out, it is
        /// fast-forwarded to origin's copy when it is only behind it, the branch is merged, and the checkout is then
        /// switched back to the recorded branch, after a failed merge too. With a commit message the merge always makes a
        /// merge commit (--no-ff), so the message is not lost to a fast-forward.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when targetWorkDir, sourceRepoPath, or branchName is null or empty.</exception>
        /// <exception cref="GitDirtyCheckoutException">Thrown when the checkout has uncommitted changes to tracked files.</exception>
        /// <exception cref="GitMergeConflictException">Thrown when git reports conflicted files merging the branch.</exception>
        /// <exception cref="InvalidOperationException">Thrown when git cannot check out the target or merge the branch.</exception>
        public async Task MergeBranchLocalAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch = null, string? commitMessage = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(targetWorkDir)) throw new ArgumentNullException(nameof(targetWorkDir));
            if (String.IsNullOrEmpty(sourceRepoPath)) throw new ArgumentNullException(nameof(sourceRepoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            _Git.Logging.Debug(_Header + "merging branch " + branchName + " from " + sourceRepoPath + " into " + targetWorkDir);
            await EnsureTrackedFilesCleanAsync(targetWorkDir, token).ConfigureAwait(false);

            // Record where the checkout is so it can be put back: landing must not leave the user's checkout on a
            // different branch than the one they were working on.
            string? originalBranch = null;
            string? originalHead = null;
            if (!String.IsNullOrEmpty(targetBranch))
            {
                originalBranch = await _Git.GetCurrentBranchAsync(targetWorkDir, token).ConfigureAwait(false);
                if (originalBranch == null) originalHead = await _Git.GetHeadCommitHashAsync(targetWorkDir, token).ConfigureAwait(false);
            }

            try
            {
                // Ensure we are on the correct target branch before merging.
                // Without this, a previous fetch/merge could leave HEAD on a different branch,
                // causing subsequent merges to target the wrong branch.
                if (!String.IsNullOrEmpty(targetBranch))
                {
                    await EnsureTargetBranchCheckedOutAsync(targetWorkDir, sourceRepoPath, targetBranch, token).ConfigureAwait(false);
                    await FastForwardTargetFromOriginAsync(targetWorkDir, targetBranch, token).ConfigureAwait(false);
                }

                // Fetch the specific branch from the bare repo using explicit refspec
                // Branch names with slashes (e.g. armada/claude-code-1/msn_xxx) require
                // the full refs/heads/ prefix to resolve correctly from bare repos.
                string fetchedBranchRef = await FetchBranchIntoLocalRefAsync(targetWorkDir, sourceRepoPath, branchName, token).ConfigureAwait(false);

                // Merge the fetched local ref into the current branch.
                // Using a concrete ref avoids FETCH_HEAD resolution issues across separate git
                // invocations and keeps landing stable even when the target checkout is a worktree.
                string message = commitMessage ?? ("Merge armada mission: " + branchName);
                bool noFastForward = !String.IsNullOrWhiteSpace(commitMessage);
                try
                {
                    await MergeFetchedBranchAsync(targetWorkDir, sourceRepoPath, branchName, targetBranch, fetchedBranchRef, message, noFastForward, token).ConfigureAwait(false);
                }
                finally
                {
                    // The armada-landing/* ref only carries the fetched branch into the merge; leaving it would add one
                    // branch to the user's checkout for every landed mission.
                    // Not cancellable: it must not replace the merge's own exception or leave the ref behind on cancel.
                    await DeleteLocalRefQuietlyAsync(targetWorkDir, fetchedBranchRef, CancellationToken.None).ConfigureAwait(false);
                }
            }
            finally
            {
                if (!String.IsNullOrEmpty(targetBranch))
                {
                    // Not cancellable: the checkout must go back even when the landing was cancelled.
                    await RestoreOriginalCheckoutAsync(targetWorkDir, targetBranch, originalBranch, originalHead).ConfigureAwait(false);
                }
            }

            _Git.Logging.Debug(_Header + "merged " + branchName + " into " + targetWorkDir + (String.IsNullOrEmpty(targetBranch) ? "" : " (target: " + targetBranch + ")"));
        }

        internal async Task MergeFetchedBranchAsync(string targetWorkDir, string sourceRepoPath, string branchName, string? targetBranch, string fetchedBranchRef, string message, bool noFastForward, CancellationToken token)
        {
            try
            {
                List<string> args = new List<string> { "merge", fetchedBranchRef, "--no-edit" };
                if (noFastForward) args.Add("--no-ff");

                // Decide up front from git merge-base's exit code (1 = no common ancestor) instead of
                // retrying after matching git's error wording.
                GitProcessResult mergeBase = await _Git.Processes.ExecuteProcessAsync(targetWorkDir, "git", GitService.NoMatch, token, "merge-base", "HEAD", fetchedBranchRef).ConfigureAwait(false);
                if (mergeBase.ExitCode == 1)
                {
                    _Git.Logging.Warn(_Header + "no merge base between target and " + branchName + ", merging with --allow-unrelated-histories");
                    args.Add("--allow-unrelated-histories");
                }

                args.Add("-m");
                args.Add(message);
                await _Git.Processes.RunGitAsync(targetWorkDir, token, args.ToArray()).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                string failure = "Merge conflict or merge failure: " + ex.Message;
                IReadOnlyList<string> conflicts = Array.Empty<string>();
                try
                {
                    conflicts = await _Git.GetConflictedFilesAsync(targetWorkDir, CancellationToken.None).ConfigureAwait(false);
                    if (conflicts.Count > 0) failure += " Conflicted files: " + String.Join(", ", conflicts) + ".";
                    if (await ChangelogLandingConflict.TryResolveAsync(_Git.CommandsExecutor ?? new LocalHostCommandExecutor(), targetWorkDir, _Git.IsWindowsHost(targetWorkDir), token).ConfigureAwait(false)) return;
                }
                catch (Exception secondary)
                {
                    failure += " Conflict resolution failed: " + secondary.Message;
                }
                finally
                {
                    try { await RestoreAfterFailedMergeAsync(targetWorkDir, sourceRepoPath, targetBranch, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception secondary) { failure += " Merge cleanup failed: " + secondary.Message; }
                }
                // Only a merge git reports as conflicted is a landing conflict; any other merge failure is not.
                if (conflicts.Count > 0) throw new GitMergeConflictException(failure, conflicts, ex as GitCommandException);
                if (ex is GitCommandException gitFailure)
                    throw new GitCommandException(gitFailure.Executable, gitFailure.Arguments, gitFailure.ExitCode, gitFailure.StandardOutput, failure);
                throw new InvalidOperationException(failure, ex);
            }
        }

        /// <summary>
        /// Bring the checked-out target branch up to origin's copy when it is only behind it (git merge --ff-only), so
        /// the landing merge is made on top of what is on the remote and a later push is a fast-forward. Best effort:
        /// a checkout without an origin, a failed fetch, or a target that has its own commits is left as it is.
        /// </summary>
        internal async Task FastForwardTargetFromOriginAsync(string targetWorkDir, string targetBranch, CancellationToken token)
        {
            GitProcessResult origin = await _Git.Processes.ExecuteProcessAsync(targetWorkDir, "git", new int[] { 2 }, token, "remote", "get-url", "origin").ConfigureAwait(false);
            if (!origin.Succeeded)
            {
                _Git.Logging.Debug(_Header + "no origin remote in " + targetWorkDir + "; not fast-forwarding " + targetBranch);
                return;
            }

            string originRef = "refs/remotes/origin/" + targetBranch;
            GitProcessResult fetched = await _Git.Processes.ExecuteProcessAsync(targetWorkDir, "git", token, "fetch", "--quiet", "origin", "+refs/heads/" + targetBranch + ":" + originRef).ConfigureAwait(false);
            if (!fetched.Succeeded)
            {
                _Git.Logging.Warn(_Header + "could not fetch " + targetBranch + " from origin in " + targetWorkDir + ": " + fetched.StandardError.Trim());
                return;
            }

            bool? behind = await _Git.IsAncestorAsync(targetWorkDir, "HEAD", originRef, token).ConfigureAwait(false);
            if (behind != true)
            {
                if (behind == false) _Git.Logging.Debug(_Header + targetBranch + " in " + targetWorkDir + " has commits that are not on origin; merging without fast-forwarding it");
                return;
            }

            string head = (await _Git.Processes.RunGitAsync(targetWorkDir, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
            string tip = (await _Git.Processes.RunGitAsync(targetWorkDir, token, "rev-parse", originRef).ConfigureAwait(false)).Trim();
            if (String.Equals(head, tip, StringComparison.Ordinal)) return;

            await _Git.Processes.RunGitAsync(targetWorkDir, token, "merge", "--ff-only", originRef).ConfigureAwait(false);
            _Git.Logging.Info(_Header + "fast-forwarded " + targetBranch + " in " + targetWorkDir + " to origin before landing");
        }

        /// <summary>
        /// Switch the checkout back to the branch (or detached commit) it was on before landing switched it to the target.
        /// </summary>
        internal async Task RestoreOriginalCheckoutAsync(string targetWorkDir, string targetBranch, string? originalBranch, string? originalHead)
        {
            if (originalBranch == null && originalHead == null) return;
            if (originalBranch != null && String.Equals(originalBranch, targetBranch, StringComparison.Ordinal)) return;

            try
            {
                string? current = await _Git.GetCurrentBranchAsync(targetWorkDir, CancellationToken.None).ConfigureAwait(false);
                if (originalBranch != null)
                {
                    if (String.Equals(current, originalBranch, StringComparison.Ordinal)) return;
                    await _Git.Processes.RunGitAsync(targetWorkDir, CancellationToken.None, "checkout", originalBranch).ConfigureAwait(false);
                    _Git.Logging.Info(_Header + "returned " + targetWorkDir + " to branch " + originalBranch + " after landing into " + targetBranch);
                }
                else
                {
                    await _Git.Processes.RunGitAsync(targetWorkDir, CancellationToken.None, "checkout", "--detach", originalHead!).ConfigureAwait(false);
                    _Git.Logging.Info(_Header + "returned " + targetWorkDir + " to commit " + originalHead + " after landing into " + targetBranch);
                }
            }
            catch (Exception ex)
            {
                _Git.Logging.Warn(_Header + "landing into " + targetBranch + " could not switch " + targetWorkDir + " back to "
                    + (originalBranch ?? originalHead) + "; it is still on " + targetBranch + ": " + ex.Message);
            }
        }

        /// <inheritdoc />
        public async Task<GitCommitMergeResult> MergeCommitAsync(string worktreePath, string commitHash, string? fetchBranch, string message, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath)) throw new ArgumentNullException(nameof(worktreePath));
            if (String.IsNullOrEmpty(commitHash)) throw new ArgumentNullException(nameof(commitHash));
            if (String.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));

            if (!await _Git.RefResolvesAsync(worktreePath, commitHash, token).ConfigureAwait(false))
            {
                if (!String.IsNullOrWhiteSpace(fetchBranch))
                    await _Git.Processes.ExecuteProcessAsync(worktreePath, "git", GitService.NotARepository, token, "fetch", "origin", "refs/heads/" + fetchBranch!.Trim()).ConfigureAwait(false);
                if (!await _Git.RefResolvesAsync(worktreePath, commitHash, token).ConfigureAwait(false))
                    return new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Missing, "Commit " + commitHash + " is not in this repository"
                        + (String.IsNullOrWhiteSpace(fetchBranch) ? "." : " and branch " + fetchBranch + " on origin does not provide it."));
            }

            if (await _Git.IsAncestorAsync(worktreePath, commitHash, "HEAD", token).ConfigureAwait(false) == true)
                return new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.AlreadyContained);

            GitProcessResult merge = await _Git.Processes.ExecuteProcessAsync(worktreePath, "git", GitService.NoMatch, token, "merge", "--no-ff", "--no-edit", "-m", message, commitHash).ConfigureAwait(false);
            string failure = (merge.StandardError + "\n" + merge.StandardOutput).Trim();
            if (!merge.Succeeded && !await MergeInProgressAsync(worktreePath, token).ConfigureAwait(false)
                && (failure.Contains("user.email", StringComparison.OrdinalIgnoreCase) || failure.Contains("user.name", StringComparison.OrdinalIgnoreCase)
                    || failure.Contains("identity", StringComparison.OrdinalIgnoreCase)))
            {
                // No git identity on this host: merge as Armada.
                merge = await _Git.Processes.ExecuteProcessAsync(worktreePath, "git", GitService.NoMatch, token, "-c", "user.name=Armada", "-c", "user.email=armada@localhost",
                    "merge", "--no-ff", "--no-edit", "-m", message, commitHash).ConfigureAwait(false);
                failure = (merge.StandardError + "\n" + merge.StandardOutput).Trim();
            }
            if (merge.Succeeded) return new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Merged);
            IReadOnlyList<string> conflicted = Array.Empty<string>();
            bool resolved = false;
            try
            {
                conflicted = await _Git.GetConflictedFilesAsync(worktreePath, CancellationToken.None).ConfigureAwait(false);
                resolved = await ChangelogLandingConflict.TryResolveAsync(_Git.CommandsExecutor ?? new LocalHostCommandExecutor(), worktreePath, _Git.IsWindowsHost(worktreePath), token).ConfigureAwait(false);
            }
            catch (Exception secondary)
            {
                failure += " Merge conflict resolution failed: " + secondary.Message;
            }
            finally
            {
                // Cleanup must run even if the resolver or conflict listing throws.
                if (!resolved)
                {
                    // Abort whenever a merge may be in progress; a failed probe is not proof that none is.
                    bool mergeInProgress = true;
                    try { mergeInProgress = await MergeInProgressAsync(worktreePath, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception) { }
                    try { if (mergeInProgress) await _Git.Processes.RunGitAsync(worktreePath, CancellationToken.None, "merge", "--abort").ConfigureAwait(false); }
                    catch (Exception secondary) { failure += " Merge abort failed: " + secondary.Message; }
                }
            }
            if (resolved) return new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Merged);

            if (conflicted.Count > 0)
            {
                GitCommitMergeResult result = new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Conflicted, failure);
                result.ConflictedFiles = new List<string>(conflicted);
                return result;
            }
            return new GitCommitMergeResult(Armada.Core.Enums.GitCommitMergeOutcomeEnum.Failed, failure.Length > 0 ? failure : "git merge exited with code " + merge.ExitCode + ".");
        }

        /// <summary>
        /// Merge one branch into another within a repository using a temporary worktree, then optionally push
        /// the updated target. A merge conflict or a refused push throws with the git error, leaving the target branch unchanged.
        /// </summary>
        /// <param name="repoPath">Bare repository path.</param>
        /// <param name="sourceBranch">Branch to merge from.</param>
        /// <param name="targetBranch">Branch to merge into.</param>
        /// <param name="push">Whether to push the target branch to the remote after a successful merge.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task MergeBranchesAsync(string repoPath, string sourceBranch, string targetBranch, bool push, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(repoPath)) throw new ArgumentNullException(nameof(repoPath));
            if (String.IsNullOrEmpty(sourceBranch)) throw new ArgumentNullException(nameof(sourceBranch));
            if (String.IsNullOrEmpty(targetBranch)) throw new ArgumentNullException(nameof(targetBranch));
            if (String.Equals(sourceBranch, targetBranch, StringComparison.Ordinal))
                throw new InvalidOperationException("Cannot merge a branch into itself.");

            string mergeDirName = "merge-" + Guid.NewGuid().ToString("N");
            string worktreePath = Path.Combine(Path.GetDirectoryName(repoPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                ?? Path.GetTempPath(), mergeDirName);

            _Git.Logging.Debug(_Header + "merging " + sourceBranch + " into " + targetBranch + " via " + worktreePath);
            try
            {
                await _Git.Processes.RunGitAsync(repoPath, "worktree", "add", worktreePath, targetBranch).ConfigureAwait(false);
                string before = await _Git.ResolveCommitAsync(worktreePath, "HEAD").ConfigureAwait(false);

                try
                {
                    await _Git.Processes.RunGitAsync(worktreePath, "merge", "--no-edit", sourceBranch).ConfigureAwait(false);
                }
                catch
                {
                    try { await _Git.Processes.RunGitAsync(worktreePath, "merge", "--abort").ConfigureAwait(false); } catch { }
                    throw;
                }

                if (push)
                {
                    try
                    {
                        await _Git.Processes.PushAsync(worktreePath, token, "origin", "HEAD:refs/heads/" + targetBranch).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is GitCommandException || ex is TimeoutException || ex is OperationCanceledException)
                    {
                        // A push that was stopped may still have arrived; then the merge is landed.
                        if (!(ex is GitCommandException) && await RemoteHoldsHeadAsync(worktreePath, targetBranch).ConfigureAwait(false)) return;
                        // The merge was asked for with its push. Left in this clone alone it would count as landed.
                        await _Git.Processes.RunGitAsync(worktreePath, "reset", "--hard", before).ConfigureAwait(false);
                        throw;
                    }
                }
            }
            finally
            {
                try { await _Git.Processes.RunGitAsync(repoPath, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false); } catch { }
                try { if (_Git.CommandsExecutor == null && Directory.Exists(worktreePath)) Directory.Delete(worktreePath, true); } catch { }
            }
        }

        private async Task<bool> RemoteHoldsHeadAsync(string worktreePath, string targetBranch)
        {
            try
            {
                string head = await _Git.ResolveCommitAsync(worktreePath, "HEAD").ConfigureAwait(false);
                string listed = await _Git.Processes.RunGitAsync(worktreePath, "ls-remote", "origin", "refs/heads/" + targetBranch).ConfigureAwait(false);
                return listed.StartsWith(head.Trim(), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is GitCommandException || ex is TimeoutException)
            {
                _Git.Logging.Warn(_Header + "could not read " + targetBranch + " from the remote after a stopped push: " + ex.Message);
                return false;
            }
        }

        internal async Task RestoreAfterFailedMergeAsync(string targetWorkDir, string sourceRepoPath, string? targetBranch, CancellationToken token)
        {
            List<string> cleanupErrors = new List<string>();
            bool mergeInProgress = false;
            try
            {
                GitProcessResult mergeHead = await _Git.Processes.ExecuteProcessAsync(targetWorkDir, "git", GitService.NoMatch, token, "rev-parse", "-q", "--verify", "MERGE_HEAD").ConfigureAwait(false);
                mergeInProgress = mergeHead.Succeeded;
            }
            catch (Exception ex)
            {
                mergeInProgress = true; // Still attempt abort when the state probe fails.
                cleanupErrors.Add(ex.Message);
                _Git.Logging.Warn(_Header + "unable to check merge state in " + targetWorkDir + ": " + ex.Message);
            }

            if (!mergeInProgress)
            {
                _Git.Logging.Debug(_Header + "no merge in progress to abort in " + targetWorkDir);
            }
            else
            {
                try
                {
                    await _Git.Processes.RunGitAsync(targetWorkDir, token, "merge", "--abort").ConfigureAwait(false);
                    _Git.Logging.Warn(_Header + "aborted failed merge in " + targetWorkDir);
                }
                catch (Exception ex)
                {
                    cleanupErrors.Add(ex.Message);
                    _Git.Logging.Warn(_Header + "unable to abort failed merge in " + targetWorkDir + ": " + ex.ToString());
                }
            }

            try
            {
                await _Git.Processes.RunGitAsync(targetWorkDir, token, "reset", "--merge").ConfigureAwait(false);
                _Git.Logging.Warn(_Header + "reset merge state in " + targetWorkDir);
            }
            catch (Exception ex)
            {
                cleanupErrors.Add(ex.Message);
                _Git.Logging.Warn(_Header + "unable to reset merge state in " + targetWorkDir + ": " + ex.ToString());
            }

            if (!String.IsNullOrEmpty(targetBranch))
            {
                try
                {
                    await EnsureTargetBranchCheckedOutAsync(targetWorkDir, sourceRepoPath, targetBranch, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    cleanupErrors.Add(ex.Message);
                    _Git.Logging.Warn(_Header + "unable to return to target branch " + targetBranch + " after failed merge in " + targetWorkDir + ": " + ex.ToString());
                }
            }
            if (cleanupErrors.Count > 0) throw new InvalidOperationException(String.Join("; ", cleanupErrors));
        }

        internal async Task EnsureTargetBranchCheckedOutAsync(string targetWorkDir, string sourceRepoPath, string targetBranch, CancellationToken token)
        {
            if (String.IsNullOrEmpty(targetWorkDir)) throw new ArgumentNullException(nameof(targetWorkDir));
            if (String.IsNullOrEmpty(sourceRepoPath)) throw new ArgumentNullException(nameof(sourceRepoPath));
            if (String.IsNullOrEmpty(targetBranch)) throw new ArgumentNullException(nameof(targetBranch));

            if (await _Git.BranchExistsAsync(targetWorkDir, targetBranch, token).ConfigureAwait(false))
            {
                await _Git.Processes.RunGitAsync(targetWorkDir, token, "checkout", targetBranch).ConfigureAwait(false);
                return;
            }

            if (await _Git.Worktrees.TryEnsureLocalBranchAsync(targetWorkDir, targetBranch, token).ConfigureAwait(false))
            {
                await _Git.Processes.RunGitAsync(targetWorkDir, token, "checkout", targetBranch).ConfigureAwait(false);
                return;
            }

            try
            {
                string fetchedTargetBranchRef = await FetchBranchIntoLocalRefAsync(targetWorkDir, sourceRepoPath, targetBranch, token).ConfigureAwait(false);
                await _Git.Processes.RunGitAsync(targetWorkDir, token, "checkout", "-B", targetBranch, fetchedTargetBranchRef).ConfigureAwait(false);
                await DeleteLocalRefQuietlyAsync(targetWorkDir, fetchedTargetBranchRef, token).ConfigureAwait(false);
                return;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Unable to materialize target branch " + targetBranch + " in " + targetWorkDir +
                    " using origin or source repo " + sourceRepoPath + ": " + ex.Message,
                    ex);
            }
        }

        internal async Task<string> FetchBranchIntoLocalRefAsync(string targetWorkDir, string sourceRepoPath, string branchName, CancellationToken token)
        {
            if (String.IsNullOrEmpty(targetWorkDir)) throw new ArgumentNullException(nameof(targetWorkDir));
            if (String.IsNullOrEmpty(sourceRepoPath)) throw new ArgumentNullException(nameof(sourceRepoPath));
            if (String.IsNullOrEmpty(branchName)) throw new ArgumentNullException(nameof(branchName));

            string localRef = "refs/heads/armada-landing/" + branchName;
            string remoteRef = "refs/heads/" + branchName;
            string refspec = "+" + remoteRef + ":" + localRef;

            await _Git.Processes.RunGitAsync(targetWorkDir, token, "fetch", sourceRepoPath, refspec).ConfigureAwait(false);
            return localRef;
        }

        internal async Task DeleteLocalRefQuietlyAsync(string repoPath, string localRef, CancellationToken token)
        {
            GitProcessResult result = await _Git.Processes.ExecuteProcessAsync(repoPath, "git", token, "update-ref", "-d", localRef).ConfigureAwait(false);
            if (!result.Succeeded) _Git.Logging.Debug(_Header + "could not delete " + localRef + " in " + repoPath + ": " + result.StandardError.Trim());
        }

        internal async Task<bool> MergeInProgressAsync(string worktreePath, CancellationToken token)
        {
            GitProcessResult result = await _Git.Processes.ExecuteProcessAsync(worktreePath, "git", GitService.NoMatch, token, "rev-parse", "-q", "--verify", "MERGE_HEAD").ConfigureAwait(false);
            return result.Succeeded;
        }

        internal async Task EnsureTrackedFilesCleanAsync(string worktreePath, CancellationToken token)
        {
            // Keep the leading status columns (" M path"): only trailing whitespace is trimmed.
            string status = (await _Git.Processes.RunGitAsync(
                worktreePath,
                token,
                "status",
                "--porcelain",
                "--untracked-files=no").ConfigureAwait(false)).TrimEnd();

            if (String.IsNullOrWhiteSpace(status))
            {
                return;
            }

            throw new GitDirtyCheckoutException(worktreePath, status);
        }

        /// <inheritdoc />
        public async Task<bool> ForceAdvanceBranchAsync(string worktreePath, string branchName, string commitHash, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(worktreePath) || String.IsNullOrEmpty(branchName) || String.IsNullOrEmpty(commitHash))
                return false;

            try
            {
                string proposed = (await _Git.Processes.RunGitAsync(worktreePath, token, "rev-parse", "--verify", commitHash + "^{commit}").ConfigureAwait(false)).Trim();
                string branchRef = "refs/heads/" + branchName;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    string current = await _Git.RefResolvesAsync(worktreePath, branchRef, token).ConfigureAwait(false)
                        ? (await _Git.Processes.RunGitAsync(worktreePath, token, "rev-parse", "--verify", branchRef).ConfigureAwait(false)).Trim()
                        : new string('0', proposed.Length);
                    if (current == proposed || (current != new string('0', proposed.Length) && await _Git.IsAncestorAsync(worktreePath, proposed, current, token).ConfigureAwait(false) == true))
                        return true; // A late read-only stage must never rewind newer integrated work.
                    if (current != new string('0', proposed.Length) && await _Git.IsAncestorAsync(worktreePath, current, proposed, token).ConfigureAwait(false) != true)
                    {
                        await _Git.Processes.RunGitAsync(worktreePath, token, "update-ref", "refs/armada/stage-commits/" + proposed, proposed).ConfigureAwait(false);
                        _Git.Logging.Warn(_Header + "refusing divergent pipeline branch update for " + branchName + "; preserved stage commit " + proposed);
                        return false;
                    }
                    try
                    {
                        // Compare-and-swap protects against a writer advancing the ref after our ancestry check.
                        await _Git.Processes.RunGitAsync(worktreePath, token, "update-ref", branchRef, proposed, current).ConfigureAwait(false);
                        return true;
                    }
                    catch (GitCommandException) when (!token.IsCancellationRequested && attempt < 2)
                    {
                        // Re-read the ref before retrying; never overwrite a concurrent writer blindly.
                    }
                }
                return false;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Git.Logging.Warn(_Header + "safe branch advance for " + branchName + " to " + commitHash + " failed: " + ex.ToString());
                return false;
            }
        }

        #endregion
    }
}
