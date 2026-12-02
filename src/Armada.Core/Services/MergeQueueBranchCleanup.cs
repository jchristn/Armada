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
    /// Removes a landed entry's branch by the vessel's branch cleanup policy, locally and on the remote, only once
    /// the branch is merged. Split from MergeQueueService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class MergeQueueBranchCleanup
    {
        #region Private-Members

        private readonly string _Header = "[MergeQueueBranchCleanup] ";
        private readonly MergeQueueService _Queue;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal MergeQueueBranchCleanup(MergeQueueService admiral)
        {
            _Queue = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Delete the entry's mission branch when git shows that its work is in the target branch.
        /// A landed entry follows the vessel branch cleanup policy, or the global policy when the vessel
        /// does not set one. None keeps both refs. LocalOnly deletes the local ref. LocalAndRemote deletes
        /// both refs. A cancelled entry deletes both refs when git shows that the branch is merged. A failed
        /// entry keeps its branch. Best effort: git problems are logged and the entry is still deleted.
        /// </summary>
        internal async Task CleanupEntryBranchAsync(MergeEntry entry, CancellationToken token)
        {
            if (String.IsNullOrEmpty(entry.BranchName)) return;
            if (entry.Status != MergeStatusEnum.Landed && entry.Status != MergeStatusEnum.Cancelled)
            {
                _Queue.Logging.Info(_Header + "keeping branch " + entry.BranchName + " of " + entry.Status + " entry " + entry.Id
                    + ": its work has not landed, and the branch may be the only copy of it");
                return;
            }

            MergeQueueHost? host;
            try
            {
                Mission? mission = await _Queue.ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
                Dock? dock = await _Queue.Hosts.FindBranchDockAsync(entry, mission, token).ConfigureAwait(false);
                if (_Queue.Hosts.IsWaitingOnHarbor(dock))
                {
                    _Queue.Logging.Info(_Header + "keeping branch " + entry.BranchName + " of entry " + entry.Id + ": Harbor " + dock!.HarborId + " is not connected");
                    return;
                }

                host = await _Queue.Hosts.ResolveHostAsync(entry, dock, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Queue.Logging.Debug(_Header + "branch cleanup for " + entry.Id + " skipped: " + ex.Message);
                return;
            }

            if (host == null) return;

            bool? merged = null;
            try
            {
                merged = await _Queue.GitRunner.IsBranchMergedAsync(host, entry.BranchName, entry.TargetBranch, true, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Queue.Logging.Debug(_Header + "could not check whether " + entry.BranchName + " is merged: " + ex.Message);
            }

            bool delete = entry.Status == MergeStatusEnum.Landed ? merged != false : merged == true;
            if (!delete)
            {
                _Queue.Logging.Info(_Header + "keeping branch " + entry.BranchName + " of " + entry.Status + " entry " + entry.Id
                    + ": it is not merged into " + entry.TargetBranch);
                return;
            }

            bool deleteRemote = true;
            if (entry.Status == MergeStatusEnum.Landed)
            {
                BranchCleanupPolicyEnum policy = await ResolveLandedBranchCleanupPolicyAsync(entry, token).ConfigureAwait(false);
                if (policy == BranchCleanupPolicyEnum.None)
                {
                    _Queue.Logging.Info(_Header + "keeping branch " + entry.BranchName + " of landed entry " + entry.Id
                        + ": branch cleanup policy is None");
                    return;
                }

                deleteRemote = policy == BranchCleanupPolicyEnum.LocalAndRemote;
            }

            if (deleteRemote)
            {
                try
                {
                    await _Queue.GitRunner.RunGitAsync(host, host.RepoPath, token, "push", "origin", "--delete", entry.BranchName).ConfigureAwait(false);
                    _Queue.Logging.Debug(_Header + "deleted remote branch " + entry.BranchName);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Queue.Logging.Debug(_Header + "remote branch delete for " + entry.BranchName + " skipped: " + ex.Message);
                }
            }

            try
            {
                await _Queue.GitRunner.RunGitAsync(host, host.RepoPath, token, "branch", "-D", entry.BranchName).ConfigureAwait(false);
                _Queue.Logging.Debug(_Header + "deleted local branch " + entry.BranchName);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Queue.Logging.Debug(_Header + "local branch delete for " + entry.BranchName + " skipped: " + ex.Message);
            }
        }

        /// <summary>
        /// Vessel branch cleanup policy for a landed entry, or the global policy when the vessel does not set one.
        /// </summary>
        /// <param name="entry">Landed merge-queue entry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The policy that applies to the entry.</returns>
        internal async Task<BranchCleanupPolicyEnum> ResolveLandedBranchCleanupPolicyAsync(MergeEntry entry, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(entry.VesselId))
            {
                Vessel? vessel = !String.IsNullOrEmpty(entry.TenantId)
                    ? await _Queue.Database.Vessels.ReadAsync(entry.TenantId, entry.VesselId, token).ConfigureAwait(false)
                    : await _Queue.Database.Vessels.ReadAsync(entry.VesselId, token).ConfigureAwait(false);
                if (vessel != null && vessel.BranchCleanupPolicy.HasValue)
                    return vessel.BranchCleanupPolicy.Value;
            }

            return _Queue.Settings.BranchCleanupPolicy;
        }

        #endregion
    }
}
