namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finds failed usage captures that no new attempt will ever replace. An attempt replaces an earlier one of the same name,
    /// and the name holds the runtime login or custom command of the captains it captures. When the last captain is bound to
    /// another login, nothing runs under the old name again, and its last failure would wait for a person for good.
    /// </summary>
    internal sealed class SettledUsageFailures
    {
        // A failure of the host itself, whatever login was read on it.
        private const string _HostUnavailable = "HostUnavailable";
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        internal SettledUsageFailures(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Read the failures that are settled: no captain is captured under that name any more, or the host could not be reached
        /// and a later capture of the same tenant, host and runtime has succeeded. The success of another login settles no other
        /// failure, because the sign-in of the first can still be broken.
        /// </summary>
        /// <param name="scope">Whose jobs to look at.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Job ids. At most one page of failures is looked at; there is one for each name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when scope is null.</exception>
        internal async Task<List<string>> ReadIdsAsync(JobQuery scope, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(scope);
            List<string> settled = new List<string>();
            JobQuery query = new JobQuery { NeedsAttentionOnly = true, Kind = JobKindEnum.UsageProbe, TenantId = scope.TenantId, UserId = scope.UserId, MaxResults = CollectionLimits.MaxPageSize };
            Dictionary<string, List<Captain>> captains = new Dictionary<string, List<Captain>>(StringComparer.Ordinal);
            foreach (Job job in (await _Database.Jobs.EnumeratePageAsync(query, token).ConfigureAwait(false)).Objects)
            {
                string[]? parts = JobActivity.UsageParts(job);
                if (parts == null || String.IsNullOrEmpty(job.TenantId)) continue;
                if (!captains.TryGetValue(job.TenantId, out List<Captain>? owned))
                {
                    owned = await _Database.Captains.EnumerateAsync(job.TenantId, token).ConfigureAwait(false);
                    captains[job.TenantId] = owned;
                }

                if (!owned.Any(captain => IsTarget(captain, parts)) || await HostAnsweredSinceAsync(job, parts, token).ConfigureAwait(false)) settled.Add(job.Id);
            }

            return settled;
        }

        // Asks only what the captain itself says. A server switch that is off, or a dock that decides the host, settles nothing.
        private static bool IsTarget(Captain captain, string[] parts)
        {
            if (!String.Equals(captain.Runtime.ToString(), parts[2], StringComparison.Ordinal)) return false;
            bool bound = !String.IsNullOrWhiteSpace(captain.LoginId);
            if (!bound && captain.UsageCaptureHarborId != null && !String.Equals(captain.UsageCaptureHarborId, parts[1], StringComparison.Ordinal)) return false;
            if (captain.UsageCaptureActive && Names(parts, UsageAccountResolver.CaptureFingerprint(captain))) return true;
            // A bound captain is also read without its own command, when only its login is refreshed.
            return bound && Names(parts, UsageAccountResolver.CaptureFingerprint(UsageCaptureModeEnum.Auto, null, captain.LoginId));
        }

        private static bool Names(string[] parts, string? fingerprint)
        {
            return String.Equals(parts[3], String.IsNullOrWhiteSpace(fingerprint) ? "-" : fingerprint, StringComparison.Ordinal);
        }

        private async Task<bool> HostAnsweredSinceAsync(Job job, string[] parts, CancellationToken token)
        {
            if (!String.Equals(job.ErrorReason, _HostUnavailable, StringComparison.Ordinal)) return false;
            JobQuery later = new JobQuery
            {
                TenantId = job.TenantId,
                Kind = JobKindEnum.UsageProbe,
                Statuses = new List<JobStatusEnum> { JobStatusEnum.Succeeded },
                NamePrefix = UsageAccountResolver.JobName(parts[0] + "|" + parts[1] + "|" + parts[2] + "|"),
                CreatedAfterJobId = job.Id,
                MaxResults = CollectionLimits.MinPageSize
            };
            return (await _Database.Jobs.EnumeratePageAsync(later, token).ConfigureAwait(false)).TotalRecords > 0;
        }
    }
}
