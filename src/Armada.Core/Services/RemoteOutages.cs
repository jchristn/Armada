namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Remotes that git cannot reach. The merge queue holds the entries of such a repository and tries again after a pause
    /// that doubles from one minute to thirty; Needs You names the repository when it lasts.
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class RemoteOutages
    {
        private const int _MaxPauseMinutes = 30;
        private const int _MaxErrorLength = 300;
        private static readonly TimeSpan _Kept = TimeSpan.FromDays(30);
        private readonly DatabaseDriver _Database;
        private readonly RecoveryStateStore _Store;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        internal RemoteOutages(DatabaseDriver database, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Store = new RecoveryStateStore(database, logging);
        }

        /// <summary>
        /// The outage of a host's repository, or null when its remote answered last time.
        /// </summary>
        internal async Task<RemoteOutage?> ReadAsync(MergeQueueHost host, CancellationToken token)
        {
            Dictionary<string, RemoteOutage> all = await LoadAsync(token).ConfigureAwait(false);
            return all.TryGetValue(KeyOf(host), out RemoteOutage? outage) ? outage : null;
        }

        /// <summary>
        /// Record a failed try. Two groups that fail together count once.
        /// </summary>
        internal async Task<RemoteOutage> RecordAsync(MergeQueueHost host, string? vesselId, string error, DateTime utcNow, CancellationToken token)
        {
            RemoteOutage outage = await ReadAsync(host, token).ConfigureAwait(false) ?? new RemoteOutage { SinceUtc = utcNow, NextTryUtc = utcNow };
            string said = error.Trim();
            outage.Error = said.Length > _MaxErrorLength ? said.Substring(0, _MaxErrorLength) : said;
            outage.VesselId = vesselId;
            if (outage.NextTryUtc <= utcNow)
            {
                outage.NextTryUtc = utcNow.AddMinutes(PauseMinutes(outage.Tries));
                outage.Tries++;
            }

            await _Store.SaveAsync(RecoveryStateKinds.RemoteOutage, KeyOf(host), outage, utcNow + _Kept, token).ConfigureAwait(false);
            return outage;
        }

        /// <summary>
        /// Forget the outage: the remote answered.
        /// </summary>
        internal Task ClearAsync(MergeQueueHost host, CancellationToken token)
        {
            return _Store.DeleteAsync(RecoveryStateKinds.RemoteOutage, KeyOf(host), token);
        }

        /// <summary>
        /// The oldest waiting merge of each repository whose remote has not answered for the given time.
        /// </summary>
        internal async Task<List<RemoteOutageWait>> ReadLongAsync(int minutes, DateTime utcNow, CancellationToken token)
        {
            List<RemoteOutageWait> waits = new List<RemoteOutageWait>();
            if (minutes <= 0) return waits;
            List<RemoteOutage> outages = (await LoadAsync(token).ConfigureAwait(false)).Values
                .Where(o => !String.IsNullOrEmpty(o.VesselId) && o.SinceUtc.AddMinutes(minutes) <= utcNow).OrderBy(o => o.SinceUtc).ToList();
            if (outages.Count == 0) return waits;
            List<MergeEntry> queued = await _Database.MergeEntries.EnumerateByStatusAsync(MergeStatusEnum.Queued, token).ConfigureAwait(false);
            foreach (IGrouping<string, RemoteOutage> vessel in outages.GroupBy(o => o.VesselId!, StringComparer.Ordinal))
            {
                MergeEntry? oldest = queued.Where(e => e.VesselId == vessel.Key).OrderBy(e => e.CreatedUtc).FirstOrDefault();
                if (oldest != null) waits.Add(new RemoteOutageWait { Entry = oldest, Outage = vessel.First() });
            }

            return waits;
        }

        /// <summary>
        /// Why an entry waits.
        /// </summary>
        internal static string Reason(RemoteOutage outage)
        {
            return "Waiting for the remote repository: git could not reach it since " + outage.SinceUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                + " UTC (" + outage.Error + "). The queue tries again at " + outage.NextTryUtc.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC.";
        }

        /// <summary>
        /// Minutes to wait after a number of earlier failures: 1, 2, 4, 8, 16, then 30.
        /// </summary>
        internal static int PauseMinutes(int tries)
        {
            return tries >= 5 ? _MaxPauseMinutes : 1 << Math.Max(0, tries);
        }

        private Task<Dictionary<string, RemoteOutage>> LoadAsync(CancellationToken token)
        {
            return _Store.LoadAsync<RemoteOutage>(RecoveryStateKinds.RemoteOutage, token, purge: false);
        }

        private static string KeyOf(MergeQueueHost host)
        {
            return (host.HarborId ?? "admiral") + "|" + host.RepoPath;
        }
    }
}
