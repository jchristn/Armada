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
    /// Lands a batch of queued entries that share a target in one integration: test once, land all, and fall back to
    /// one at a time when the batch fails. Split from MergeQueueService (R17-3.2).
    /// Thread safety: called by the queue processor, one group at a time.
    /// </summary>
    internal sealed class MergeQueueBatchLander
    {
        #region Private-Members

        private readonly string _Header = "[MergeQueueBatchLander] ";
        private readonly MergeQueueService _Queue;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal MergeQueueBatchLander(MergeQueueService admiral)
        {
            _Queue = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        // An entry joins a batch when it is processed in the same repository with the same test command. An entry whose
        // own command differs would be verified with the wrong checks.
        internal static bool CanJoinBatch(MergeEntry first, MergeQueueHost firstHost, MergeEntry next, MergeQueueHost nextHost)
        {
            return String.Equals(firstHost.HarborId, nextHost.HarborId, StringComparison.Ordinal)
                && String.Equals(firstHost.RepoPath, nextHost.RepoPath, StringComparison.Ordinal)
                && String.Equals(first.TestCommand, next.TestCommand, StringComparison.Ordinal);
        }

        internal async Task ProcessBatchAsync(List<MergeEntry> batch, MergeQueueHost host, MergeQueueGroupState state, CancellationToken token)
        {
            List<MergeEntry> testing = await MarkTestingAsync(batch, token).ConfigureAwait(false);
            if (testing.Count == 0) return;
            _Queue.Logging.Info(_Header + "landing a batch of " + testing.Count + " entries into " + testing[0].TargetBranch + ": " + String.Join(", ", testing.Select(e => e.Id)));
            await LandBatchAsync(testing, host, state, 0, token).ConfigureAwait(false);
        }

        // Mark each entry Testing; an entry that changed meanwhile drops out.
        internal async Task<List<MergeEntry>> MarkTestingAsync(List<MergeEntry> entries, CancellationToken token)
        {
            List<MergeEntry> testing = new List<MergeEntry>();
            foreach (MergeEntry entry in entries)
            {
                entry.Status = MergeStatusEnum.Testing;
                entry.TestOutput = null;
                entry.TestExitCode = null;
                entry.TestStartedUtc = DateTime.UtcNow;
                if (await _Queue.Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) testing.Add(entry);
            }
            return testing;
        }

        // Every entry passed in is Testing. One entry takes the ordinary path.
        internal async Task LandBatchAsync(List<MergeEntry> entries, MergeQueueHost host, MergeQueueGroupState state, int requeues, CancellationToken token)
        {
            if (entries.Count == 0) return;
            if (entries.Count == 1)
            {
                await _Queue.ProcessResolvedEntryAsync(entries[0], host, state, token).ConfigureAwait(false);
                return;
            }

            MergeEntry first = entries[0];
            string worktreeId = "mq_batch_" + first.Id + "_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
            string integrationBranch = MergeQueueService.IntegrationBranchPrefix + worktreeId;
            string integrationPath = host.IntegrationPath(worktreeId);
            _Queue.ActiveIntegrationBranches.TryAdd(integrationBranch, 0);
            bool worktreeCreated = false;
            List<MergeEntry> merged = new List<MergeEntry>();
            try
            {
                string? targetCommit;
                string verifiedCommit;
                try
                {
                    await _Queue.GitRunner.CreateIntegrationWorktreeAsync(host, state, integrationPath, integrationBranch, first.TargetBranch, token).ConfigureAwait(false);
                    worktreeCreated = true;
                    targetCommit = await _Queue.GitRunner.ResolveHeadAsync(host, integrationPath).ConfigureAwait(false);
                    foreach (MergeEntry entry in entries)
                    {
                        string landingRef = await _Queue.GitRunner.LandingRefAsync(entry, token).ConfigureAwait(false);
                        string? landedCommit = await _Queue.AlreadyLandedCommitAsync(entry, host, integrationPath, landingRef, token).ConfigureAwait(false);
                        if (landedCommit != null)
                        {
                            await _Queue.CompleteAlreadyLandedAsync(entry, landedCommit, token).ConfigureAwait(false);
                            continue;
                        }

                        // An entry that conflicts with the target or with an earlier entry of the batch fails as it would
                        // have when landed after that entry; the merge is aborted and the batch goes on without it.
                        MergeQueueMergeResult merge = await _Queue.MergeBranchAsync(host, integrationPath, landingRef, token).ConfigureAwait(false);
                        if (!merge.Merged)
                        {
                            await _Queue.FailMergeAsync(entry, merge, targetCommit, token).ConfigureAwait(false);
                            continue;
                        }
                        merged.Add(entry);
                    }

                    if (merged.Count < 2)
                    {
                        await _Queue.GitRunner.CleanupWorktreeAsync(host, host.RepoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                        worktreeCreated = false;
                        if (merged.Count == 1) await _Queue.ProcessResolvedEntryAsync(merged[0], host, state, token).ConfigureAwait(false);
                        return;
                    }
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    await FallBackToSingleAsync(StillTesting(entries), host, state, "preparing the batch failed: " + ex.Message, integrationPath, integrationBranch, worktreeCreated, token).ConfigureAwait(false);
                    worktreeCreated = false;
                    return;
                }

                try
                {
                    verifiedCommit = await _Queue.VerifyIntegrationAsync(merged[0], host, integrationPath, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    if (_Queue.Hosts.HarborGone(host))
                    {
                        await FallBackToSingleAsync(merged, host, state, "the Harbor disconnected during verification", integrationPath, integrationBranch, worktreeCreated, token).ConfigureAwait(false);
                        worktreeCreated = false;
                        return;
                    }

                    // Bisect: land each half on its own; the half with the failing entry splits again.
                    _Queue.Logging.Info(_Header + "batch of " + merged.Count + " failed verification (" + ex.Message + "); splitting it");
                    await _Queue.GitRunner.CleanupWorktreeAsync(host, host.RepoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                    worktreeCreated = false;
                    int half = merged.Count / 2;
                    await LandBatchAsync(merged.Take(half).ToList(), host, state, 0, token).ConfigureAwait(false);
                    await LandBatchAsync(merged.Skip(half).ToList(), host, state, 0, token).ConfigureAwait(false);
                    return;
                }

                MergeQueuePushResult push;
                Dictionary<string, string?> commits = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (MergeEntry entry in merged) commits[entry.Id] = (await _Queue.ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false))?.CommitHash;
                try
                {
                    await _Queue.Hosts.HostGit(host).ValidatePublishedAncestryAsync(integrationPath, host.RepoPath, first.TargetBranch, verifiedCommit, token).ConfigureAwait(false);
                    foreach (MergeEntry entry in merged)
                    {
                        // On its own each entry is held or lands.
                        if (await _Queue.FindSecretAsync(entry, host, verifiedCommit, targetCommit, token).ConfigureAwait(false) != null)
                            throw new InvalidOperationException("the commits of the batch did not pass the look for secrets");
                    }
                    foreach (MergeEntry entry in merged)
                    {
                        if (!await _Queue.PrepareLandingAsync(entry, verifiedCommit, token).ConfigureAwait(false))
                            throw new InvalidOperationException("merge entry " + entry.Id + " changed before the batch was published");
                    }
                    push = await _Queue.PushVerifiedAsync(host, verifiedCommit, first.TargetBranch, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    foreach (MergeEntry entry in merged) await _Queue.RestoreCommitAsync(entry, commits[entry.Id], verifiedCommit, token).ConfigureAwait(false);
                    if (ex is RemoteUnavailableException) state.MarkUnreachable(host, ex.Message);
                    await FallBackToSingleAsync(StillTesting(merged), host, state, "publishing the batch failed: " + ex.Message, integrationPath, integrationBranch, worktreeCreated, token).ConfigureAwait(false);
                    worktreeCreated = false;
                    return;
                }

                await _Queue.GitRunner.CleanupWorktreeAsync(host, host.RepoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                worktreeCreated = false;
                if (push.Outcome != MergeQueuePushOutcomeEnum.Pushed)
                    foreach (MergeEntry entry in merged) await _Queue.RestoreCommitAsync(entry, commits[entry.Id], verifiedCommit, token).ConfigureAwait(false);
                if (push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward && requeues < _Queue.Settings.MergeQueueRequeueLimit)
                {
                    List<MergeEntry> requeued = new List<MergeEntry>();
                    foreach (MergeEntry entry in merged)
                        if (await _Queue.RequeueAfterTargetMovedAsync(entry, host, state, requeues, token).ConfigureAwait(false)) requeued.Add(entry);
                    await LandBatchAsync(await MarkTestingAsync(requeued, token).ConfigureAwait(false), host, state, requeues + 1, token).ConfigureAwait(false);
                    return;
                }

                if (push.Outcome != MergeQueuePushOutcomeEnum.Pushed)
                {
                    if (push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward) state.MarkStale(host);
                    string reason = push.Outcome == MergeQueuePushOutcomeEnum.NonFastForward
                        ? "Landing failed: " + first.TargetBranch + " moved before the batch push " + (requeues + 1) + " time(s) in a row (mergeQueueRequeueLimit "
                            + _Queue.Settings.MergeQueueRequeueLimit + "); the push was not a fast-forward. " + push.Message
                        : "Landing failed: the remote refused the batch push: " + push.Message;
                    foreach (MergeEntry entry in merged) await _Queue.FailLandingAsync(entry, reason.Trim(), null, targetCommit, token).ConfigureAwait(false);
                    return;
                }

                foreach (MergeEntry entry in merged) await _Queue.CompleteLandedEntryAsync(entry, token).ConfigureAwait(false);
                _Queue.Logging.Info(_Header + "landed a batch of " + merged.Count + " entries as " + verifiedCommit);
            }
            finally
            {
                if (worktreeCreated) await _Queue.GitRunner.CleanupWorktreeAsync(host, host.RepoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
                _Queue.ActiveIntegrationBranches.TryRemove(integrationBranch, out byte _);
            }
        }

        internal static List<MergeEntry> StillTesting(List<MergeEntry> entries)
        {
            return entries.Where(e => e.Status == MergeStatusEnum.Testing).ToList();
        }

        // Something other than a failing check went wrong with the batch: land each remaining entry on its own, where
        // the failure is classified as it would be without batching. A Harbor that went away leaves them Queued.
        internal async Task FallBackToSingleAsync(List<MergeEntry> entries, MergeQueueHost host, MergeQueueGroupState state, string reason, string integrationPath, string integrationBranch, bool worktreeCreated, CancellationToken token)
        {
            _Queue.Logging.Warn(_Header + "batch of " + entries.Count + " entries: " + reason + "; landing them one at a time");
            if (worktreeCreated) await _Queue.GitRunner.CleanupWorktreeAsync(host, host.RepoPath, integrationPath, integrationBranch, token).ConfigureAwait(false);
            foreach (MergeEntry entry in entries)
            {
                if (_Queue.Hosts.HarborGone(host))
                {
                    await _Queue.Hosts.WaitForHarborAsync(entry, await _Queue.Hosts.HarborWaitReasonAsync(entry, host.HarborId!, host.RepoPath, token).ConfigureAwait(false), token).ConfigureAwait(false);
                    continue;
                }
                await _Queue.ProcessResolvedEntryAsync(entry, host, state, token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
