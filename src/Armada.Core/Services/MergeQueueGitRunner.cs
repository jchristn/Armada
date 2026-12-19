namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// git for the merge queue: commands on the entry's host with captured output, integration worktrees and their
    /// cleanup, leftover integration pruning, and ref queries. Split from MergeQueueService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class MergeQueueGitRunner
    {
        #region Private-Members

        private readonly string _Header = "[MergeQueueGitRunner] ";
        private readonly MergeQueueService _Queue;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal MergeQueueGitRunner(MergeQueueService admiral)
        {
            _Queue = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Run git on the host and return its result without treating a nonzero exit as an error.
        /// </summary>
        /// <exception cref="TimeoutException">Thrown when git does not finish in time.</exception>
        internal async Task<HostCommandResult> RunGitCaptureAsync(MergeQueueHost host, string workingDir, CancellationToken token, params string[] args)
        {
            string display = String.Join(" ", args);
            if (host.IsHarbor)
            {
                HostCommandResult result = await host.Commands!.RunAsync(new HostCommandRequest
                {
                    Executable = "git",
                    WorkingDirectory = workingDir,
                    Arguments = new List<string>(args),
                    TimeoutMs = (int)MergeQueueService.OperationTimeout.TotalMilliseconds,
                    Label = "Merge queue: git " + (args.Length > 0 ? args[0] : "")
                }, token).ConfigureAwait(false);
                if (result.TimedOut)
                    throw new TimeoutException("git " + display + " timed out after " + MergeQueueService.OperationTimeout.TotalSeconds.ToString("0") + "s on Harbor " + host.HarborId);
                return result;
            }

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            GitProcessEnvironment.Apply(startInfo);
            foreach (string arg in args) startInfo.ArgumentList.Add(arg);

            using (SharedCloneLockHandle? held = await LockCloneIfWritingRefsAsync(workingDir, args, token).ConfigureAwait(false))
            using (CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                cts.CancelAfter(MergeQueueService.OperationTimeout);
                using (Process process = new Process { StartInfo = startInfo })
                {
                    process.Start();
                    try
                    {
                        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cts.Token);
                        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cts.Token);
                        await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
                        HostCommandResult local = new HostCommandResult();
                        local.ExitCode = process.ExitCode;
                        local.StandardOutput = await stdoutTask.ConfigureAwait(false);
                        local.StandardError = await stderrTask.ConfigureAwait(false);
                        return local;
                    }
                    catch (OperationCanceledException)
                    {
                        // A cancel of the caller (shutdown) kills git too, so it cannot keep a ref or index lock.
                        try { process.Kill(entireProcessTree: true); } catch { }
                        if (token.IsCancellationRequested) throw;
                        throw new TimeoutException("git " + display + " timed out after " +
                            MergeQueueService.OperationTimeout.TotalSeconds.ToString("0") + "s and was killed");
                    }
                }
            }
        }

        internal async Task RunGitAsync(MergeQueueHost host, string workingDir, CancellationToken token, params string[] args)
        {
            if (!host.IsHarbor)
            {
                await RunGitAsync(workingDir, token, args).ConfigureAwait(false);
                return;
            }

            HostCommandResult result = await host.Commands!.RunAsync(new HostCommandRequest
            {
                Executable = "git",
                WorkingDirectory = workingDir,
                Arguments = new List<string>(args),
                TimeoutMs = (int)MergeQueueService.OperationTimeout.TotalMilliseconds,
                Label = "Merge queue: git " + (args.Length > 0 ? args[0] : "")
            }, token).ConfigureAwait(false);
            string display = String.Join(" ", args);
            if (result.TimedOut)
                throw new TimeoutException("git " + display + " timed out after " + MergeQueueService.OperationTimeout.TotalSeconds.ToString("0") + "s on Harbor " + host.HarborId);
            if (result.ExitCode != 0)
                throw new InvalidOperationException("git " + display + " failed on Harbor " + host.HarborId + ": " + (result.StandardError ?? "").Trim());
        }

        internal async Task RunGitAsync(string workingDir, CancellationToken token, params string[] args)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = "git",
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            GitProcessEnvironment.Apply(startInfo);

            foreach (string arg in args)
            {
                startInfo.ArgumentList.Add(arg);
            }

            string argsDisplay = String.Join(" ", args);

            using (SharedCloneLockHandle? held = await LockCloneIfWritingRefsAsync(workingDir, args, token).ConfigureAwait(false))
            using (CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                cts.CancelAfter(MergeQueueService.OperationTimeout);
                using (Process process = new Process { StartInfo = startInfo })
                {
                    process.Start();
                    try
                    {
                        // Both are read: git stops when one of the pipes is full, as with the file list of a large merge.
                        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cts.Token);
                        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cts.Token);
                        await process.WaitForExitAsync(cts.Token).ConfigureAwait(false);
                        await stdoutTask.ConfigureAwait(false);
                        string stderr = await stderrTask.ConfigureAwait(false);

                        if (process.ExitCode != 0)
                        {
                            throw new InvalidOperationException("git " + argsDisplay + " failed: " + stderr);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // A cancel of the caller (shutdown) kills git too, so it cannot keep a ref or index lock.
                        try { process.Kill(entireProcessTree: true); } catch { }
                        if (token.IsCancellationRequested) throw;
                        throw new TimeoutException("git " + argsDisplay + " timed out after " +
                            MergeQueueService.OperationTimeout.TotalSeconds.ToString("0") + "s and was killed");
                    }
                }
            }
        }

        internal async Task CleanupWorktreeAsync(MergeQueueHost host, string repoPath, string worktreePath, string integrationBranch, CancellationToken token)
        {
            if (!host.IsHarbor)
            {
                try
                {
                    await _Queue.Git.RemoveWorktreeAsync(worktreePath, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Queue.Logging.Warn(_Header + "cleanup error for " + worktreePath + ": " + ex.ToString());
                }

                // Integration branch names carry the time to the second, so an entry requeued within the same second
                // gets the same name: a branch left behind here would be reattached, still built on the old target.
                try
                {
                    await _Queue.Git.DeleteLocalBranchAsync(repoPath, integrationBranch, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Queue.Logging.Debug(_Header + "integration branch " + integrationBranch + " not deleted: " + ex.Message);
                }

                return;
            }

            try
            {
                await RunGitAsync(host, repoPath, token, "worktree", "remove", "--force", worktreePath).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Queue.Logging.Warn(_Header + "cleanup error for " + worktreePath + " on Harbor " + host.HarborId + ": " + ex.Message);
            }

            try
            {
                await RunGitAsync(host, repoPath, token, "branch", "-D", integrationBranch).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Queue.Logging.Debug(_Header + "integration branch " + integrationBranch + " not deleted on Harbor " + host.HarborId + ": " + ex.Message);
            }
        }

        /// <summary>
        /// Build an integration worktree from the target branch, fetching the repository first only when this group has
        /// not fetched it yet in this pass (RS-9.3).
        /// </summary>
        internal async Task CreateIntegrationWorktreeAsync(MergeQueueHost host, MergeQueueGroupState state, string integrationPath, string integrationBranch, string targetBranch, CancellationToken token)
        {
            bool fetch = state.NeedsFetch(host);
            if (host.IsHarbor)
            {
                // The Harbor's repository is often the user's own checkout: leave its branches alone and build the
                // integration worktree straight from the remote's target branch.
                if (fetch) await FetchAsync(host, state, t => RunGitAsync(host, host.RepoPath, t, "fetch", "origin"), token).ConfigureAwait(false);
                await RunGitAsync(host, host.RepoPath, token, "worktree", "add", "-b", integrationBranch, integrationPath, "origin/" + targetBranch).ConfigureAwait(false);
                return;
            }

            if (fetch)
            {
                // Fetch latest so the target branch ref is up to date
                await FetchAsync(host, state, t => _Queue.Git.FetchAsync(host.RepoPath, t), token).ConfigureAwait(false);
            }

            // Create a temporary worktree from the current target branch, without fetching again.
            await _Queue.Git.CreateWorktreeFromFetchedRefsAsync(host.RepoPath, integrationPath, integrationBranch, targetBranch, token).ConfigureAwait(false);
        }

        // A fetch that fails while the remote does not answer says nothing about the work; the entry waits. Any other
        // failure of a fetch (a locked ref, a full disk) fails the entry as before.
        private async Task FetchAsync(MergeQueueHost host, MergeQueueGroupState state, Func<CancellationToken, Task> fetch, CancellationToken token)
        {
            string? unreachable = state.UnreachableReason(host);
            if (unreachable != null) throw new RemoteUnavailableException(unreachable);
            try
            {
                await fetch(token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested) && !_Queue.Hosts.HarborGone(host))
            {
                if (!host.IsHarbor && !Directory.Exists(host.RepoPath)) throw;
                if (!(ex is TimeoutException) && await RemoteAnswersAsync(host, token).ConfigureAwait(false)) throw;
                throw new RemoteUnavailableException(ex.Message, ex);
            }

            _Queue.MarkFetched(host, state);
            await _Queue.Outages.ClearAsync(host, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether the remote of a repository answers git at all.
        /// </summary>
        internal async Task<bool> RemoteAnswersAsync(MergeQueueHost host, CancellationToken token)
        {
            try
            {
                return (await RunGitCaptureAsync(host, host.RepoPath, token, "ls-remote", "--heads", "origin").ConfigureAwait(false)).ExitCode == 0;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Remove integration worktrees and armada/merge-queue/* branches an earlier run left on this host (for example
        /// when its Harbor disconnected mid-run, so the cleanup could not run): once per host per pass, skipping branches
        /// in use by this instance, made during this pass, or belonging to an entry another instance is testing now.
        /// </summary>
        internal async Task PruneLeftoverIntegrationsAsync(MergeQueueHost host, MergeQueuePass pass, CancellationToken token)
        {
            if (!pass.TryClaimPrune((host.HarborId ?? "admiral") + "|" + host.RepoPath)) return;

            try
            {
                await RunGitCaptureAsync(host, host.RepoPath, token, "worktree", "prune").ConfigureAwait(false);

                HostCommandResult listed = await RunGitCaptureAsync(host, host.RepoPath, token, "worktree", "list", "--porcelain").ConfigureAwait(false);
                if (!listed.Success) return;

                HashSet<string> stillCheckedOut = new HashSet<string>(StringComparer.Ordinal);
                foreach (GitWorktreeEntry worktree in GitMachineOutputParser.ParseWorktreeList(listed.StandardOutput, false))
                {
                    string? branch = BranchFromRef(worktree.BranchRef);
                    if (branch == null || !branch.StartsWith(MergeQueueService.IntegrationBranchPrefix, StringComparison.Ordinal)) continue;
                    if (!await IsLeftoverAsync(branch, pass, token).ConfigureAwait(false))
                    {
                        stillCheckedOut.Add(branch);
                        continue;
                    }

                    HostCommandResult removed = await RunGitCaptureAsync(host, host.RepoPath, token, "worktree", "remove", "--force", worktree.Path).ConfigureAwait(false);
                    if (removed.Success) _Queue.Logging.Info(_Header + "removed leftover integration worktree " + worktree.Path + (host.IsHarbor ? " on Harbor " + host.HarborId : ""));
                    else stillCheckedOut.Add(branch);
                }

                HostCommandResult branches = await RunGitCaptureAsync(host, host.RepoPath, token, "for-each-ref", "--format=%(refname)", "refs/heads/" + MergeQueueService.IntegrationBranchPrefix).ConfigureAwait(false);
                if (!branches.Success) return;

                foreach (string line in branches.StandardOutput.Replace("\r\n", "\n").Split('\n'))
                {
                    string? branch = BranchFromRef(line.Trim());
                    if (branch == null || stillCheckedOut.Contains(branch)) continue;
                    if (!await IsLeftoverAsync(branch, pass, token).ConfigureAwait(false)) continue;

                    HostCommandResult deleted = await RunGitCaptureAsync(host, host.RepoPath, token, "branch", "-D", branch).ConfigureAwait(false);
                    if (deleted.Success) _Queue.Logging.Info(_Header + "deleted leftover integration branch " + branch + (host.IsHarbor ? " on Harbor " + host.HarborId : ""));
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Queue.Logging.Warn(_Header + "could not prune leftover integration worktrees in " + host.RepoPath + ": " + ex.Message);
            }
        }

        internal async Task<bool> IsLeftoverAsync(string integrationBranch, MergeQueuePass pass, CancellationToken token)
        {
            if (_Queue.ActiveIntegrationBranches.ContainsKey(integrationBranch)) return false;

            // armada/merge-queue/mq_{entryId}_{yyyyMMddHHmmss}
            string name = integrationBranch.Substring(MergeQueueService.IntegrationBranchPrefix.Length);
            int cut = name.LastIndexOf('_');
            if (!name.StartsWith("mq_", StringComparison.Ordinal) || cut <= 3) return false;
            if (!DateTime.TryParseExact(name.Substring(cut + 1), "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime createdUtc))
            {
                return false;
            }

            if (createdUtc >= pass.StartedUtc.AddSeconds(-1)) return false;

            string entryId = name.Substring(3, cut - 3);
            MergeEntry? owner = await _Queue.Database.MergeEntries.ReadAsync(entryId, token).ConfigureAwait(false);
            if (owner != null && owner.Status == MergeStatusEnum.Testing && owner.TestStartedUtc.HasValue
                && owner.TestStartedUtc.Value > DateTime.UtcNow - MergeQueueService.OperationTimeout - MergeQueueService.OperationTimeout)
            {
                // Another instance may be testing it right now.
                return false;
            }

            return true;
        }

        internal static string? BranchFromRef(string? gitRef)
        {
            if (String.IsNullOrEmpty(gitRef) || !gitRef.StartsWith("refs/heads/", StringComparison.Ordinal)) return null;
            return gitRef.Substring("refs/heads/".Length);
        }

        // The parent's entry of a ContinueParent chain lands the commit its handoff produced, not the shared branch head,
        // which may already carry the child's work: unfinished, refused, or waiting for its own landing. Any other entry lands
        // its branch.
        internal async Task<string> LandingRefAsync(MergeEntry entry, CancellationToken token)
        {
            Mission? mission = await _Queue.ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
            if (mission == null || String.IsNullOrWhiteSpace(mission.CommitHash) || String.IsNullOrEmpty(mission.VoyageId)) return entry.BranchName;
            List<Mission> voyage = await _Queue.Database.Missions.EnumerateByVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false);
            bool shared = voyage.Any(m => m.Id != mission.Id && m.BranchStrategy == MissionBranchStrategyEnum.ContinueParent
                && String.Equals(m.BranchName, entry.BranchName, StringComparison.Ordinal)
                && m.Status != MissionStatusEnum.Complete);
            if (!shared) return entry.BranchName;
            _Queue.Logging.Info(_Header + "entry " + entry.Id + " lands mission commit " + mission.CommitHash + " instead of " + entry.BranchName + ", which a continuing child shares");
            return mission.CommitHash!;
        }

        internal async Task<string?> ResolveHeadAsync(MergeQueueHost host, string worktreePath)
        {
            try
            {
                HostCommandResult head = await RunGitCaptureAsync(host, worktreePath, CancellationToken.None, "rev-parse", "HEAD").ConfigureAwait(false);
                string sha = (head.StandardOutput ?? "").Trim();
                return head.ExitCode == 0 && sha.Length > 0 ? sha : null;
            }
            catch (Exception ex)
            {
                _Queue.Logging.Debug(_Header + "unable to resolve the integration base in " + worktreePath + ": " + ex.Message);
                return null;
            }
        }

        internal async Task<List<string>> ReadConflictedFilesAsync(MergeQueueHost host, string worktreePath)
        {
            try
            {
                HostCommandResult listing = await RunGitCaptureAsync(host, worktreePath, CancellationToken.None, "diff", "--name-only", "-z", "--diff-filter=U").ConfigureAwait(false);
                if (listing.ExitCode == 0) return GitMachineOutputParser.ParsePathListZ(listing.StandardOutput);
            }
            catch (Exception ex)
            {
                _Queue.Logging.Debug(_Header + "unable to list conflicted files in " + worktreePath + ": " + ex.Message);
            }
            return new List<string>();
        }

        internal async Task<bool> RefResolvesAsync(MergeQueueHost host, string gitRef, CancellationToken token)
        {
            HostCommandResult result = await RunGitCaptureAsync(host, host.RepoPath, token, "rev-parse", "--verify", "--quiet", gitRef + "^{commit}").ConfigureAwait(false);
            return result.Success;
        }

        /// <summary>
        /// Whether a branch is contained in the target branch in the host's repository (checked against both the
        /// remote-tracking and the local target). Null when the branch or the target cannot be found there.
        /// </summary>
        internal async Task<bool?> IsBranchMergedAsync(MergeQueueHost host, string branchName, string targetBranch, bool fetch, CancellationToken token)
        {
            if (fetch)
            {
                HostCommandResult fetched = await RunGitCaptureAsync(host, host.RepoPath, token, "fetch", "--quiet", "origin").ConfigureAwait(false);
                if (!fetched.Success) _Queue.Logging.Debug(_Header + "fetch before merged check failed in " + host.RepoPath + ": " + fetched.StandardError.Trim());
            }

            string? branchRef = null;
            foreach (string candidate in new string[] { "refs/heads/" + branchName, "refs/remotes/origin/" + branchName })
            {
                if (await RefResolvesAsync(host, candidate, token).ConfigureAwait(false))
                {
                    branchRef = candidate;
                    break;
                }
            }

            if (branchRef == null) return null;

            bool anyTarget = false;
            foreach (string targetRef in new string[] { "refs/remotes/origin/" + targetBranch, "refs/heads/" + targetBranch })
            {
                if (!await RefResolvesAsync(host, targetRef, token).ConfigureAwait(false)) continue;
                anyTarget = true;
                HostCommandResult ancestor = await RunGitCaptureAsync(host, host.RepoPath, token, "merge-base", "--is-ancestor", branchRef, targetRef).ConfigureAwait(false);
                if (ancestor.ExitCode == 0) return true;
            }

            return anyTarget ? false : (bool?)null;
        }

        internal string TruncateOutput(string output)
        {
            if (String.IsNullOrEmpty(output)) return "";
            if (output.Length > 4096) return output.Substring(0, 4096) + "\n... (truncated)";
            return output;
        }

        #endregion

        #region Private-Methods

        // A command on the Admiral's host that writes the clone's refs holds the clone's lock, as GitService's do (R17-1.1):
        // the queue's push, fetch, prune and branch deletion never race a dock's fetch on the same shared clone.
        private async Task<SharedCloneLockHandle?> LockCloneIfWritingRefsAsync(string workingDir, string[] args, CancellationToken token)
        {
            if (!GitRefWriteClassifier.WritesSharedRefs(args) || _Queue.Git is not GitService git) return null;
            string clonePath = await git.Processes.ResolveClonePathAsync(workingDir, token).ConfigureAwait(false);
            return await git.CloneLock.AcquireAsync(clonePath, "git " + String.Join(" ", args.Take(2)), token).ConfigureAwait(false);
        }

        #endregion
    }
}
