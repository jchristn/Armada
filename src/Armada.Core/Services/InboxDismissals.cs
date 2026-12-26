namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Whether a person's dismissal of a failed merge entry or deployment still covers its failure. A dismissal covers the
    /// failure that was seen: when the same entry or deployment fails again later, it comes back. The time of a failure is
    /// the time the entity was completed, which an unrelated update does not move. A mission has no such time, so its
    /// dismissal is deleted when it leaves its failed state (<see cref="MissionTransitions"/>).
    /// </summary>
    internal sealed class InboxDismissals
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        internal InboxDismissals(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The ids to leave out of a kind's section: what the person snoozed, and what they dismissed whose failure has not
        /// happened again since.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="kind">Kind, <see cref="InboxItemKinds.MergeFailed"/> or <see cref="InboxItemKinds.DeploymentFailed"/>.</param>
        /// <param name="snoozed">What the person put away in the kind, dismissals included.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ids to leave out.</returns>
        internal async Task<HashSet<string>> LeaveOutAsync(string userId, string kind, HashSet<string> snoozed, CancellationToken token)
        {
            if (snoozed.Count == 0) return snoozed;
            List<InboxSnooze> dismissals = await _Database.InboxSnoozes.ReadDismissalsAsync(userId, kind, token).ConfigureAwait(false);
            if (dismissals.Count == 0) return snoozed;
            HashSet<string> result = new HashSet<string>(snoozed, StringComparer.Ordinal);
            foreach (InboxSnooze dismissal in dismissals)
            {
                DateTime? failedUtc = await FailedUtcAsync(kind, dismissal.EntityId, token).ConfigureAwait(false);
                if (failedUtc == null || failedUtc.Value > dismissal.CreatedUtc) result.Remove(dismissal.EntityId);
            }

            return result;
        }

        private async Task<DateTime?> FailedUtcAsync(string kind, string entityId, CancellationToken token)
        {
            if (kind == InboxItemKinds.MergeFailed)
            {
                MergeEntry? entry = await _Database.MergeEntries.ReadAsync(entityId, token).ConfigureAwait(false);
                return entry?.Status == MergeStatusEnum.Failed ? entry.CompletedUtc ?? entry.LastUpdateUtc : null;
            }

            if (kind == InboxItemKinds.DeploymentFailed)
            {
                Deployment? deployment = await _Database.Deployments.ReadAsync(entityId, null, token).ConfigureAwait(false);
                return deployment?.Status == DeploymentStatusEnum.Failed || deployment?.Status == DeploymentStatusEnum.VerificationFailed
                    ? deployment.CompletedUtc ?? deployment.LastUpdateUtc
                    : null;
            }

            return null;
        }
    }
}
