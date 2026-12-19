namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Responses;

    /// <summary>
    /// The doctor's lines on the wake scheduler (AG-5.28): whether an Admiral holds its lease, and how far behind the oldest
    /// due wake is.
    /// </summary>
    internal sealed class WakeDoctorCheck
    {
        /// <summary>
        /// The line on the lease.
        /// </summary>
        internal const string LeaseCheck = "Wake Scheduler";

        /// <summary>
        /// The line on the lag.
        /// </summary>
        internal const string LagCheck = "Wake Lag";

        /// <summary>
        /// Lag above which the line warns.
        /// </summary>
        internal static readonly TimeSpan WarnLag = TimeSpan.FromMinutes(5);

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public WakeDoctorCheck(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Inspect the lease and the lag.
        /// </summary>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The two lines.</returns>
        public async Task<List<DoctorCheckResult>> InspectAsync(DateTime nowUtc, CancellationToken token = default)
        {
            List<DoctorCheckResult> results = new List<DoctorCheckResult>();
            bool anyOrder = (await _Database.StandingOrders.EnumerateInForceAsync(null, 1, token).ConfigureAwait(false)).Count > 0;
            CoordinationLease? lease = await _Database.CoordinationLeases.ReadAsync(WakeScheduler.LeaseName, token).ConfigureAwait(false);
            bool held = lease != null && lease.ExpiresUtc > nowUtc;
            if (held) results.Add(Line(LeaseCheck, DoctorCheckStatusEnum.Pass, "Held by " + lease!.Holder + " until " + lease.ExpiresUtc.ToString("u") + "."));
            else if (anyOrder) results.Add(Line(LeaseCheck, DoctorCheckStatusEnum.Warn, "No Admiral holds the wake-scheduler lease, so no standing order wakes. Check that wakes.enabled is true and that the Admiral's scheduler is running."));
            else results.Add(Line(LeaseCheck, DoctorCheckStatusEnum.Pass, "No standing orders are in force."));

            DateTime? oldest = await _Database.StandingOrders.ReadNextDueAsync(token).ConfigureAwait(false);
            Wake? claimed = (await _Database.Wakes.EnumerateOpenAsync(50, token).ConfigureAwait(false)).Where(w => w.State == WakeStateEnum.Claimed).OrderBy(w => w.DueUtc).FirstOrDefault();
            if (claimed != null && (!oldest.HasValue || claimed.DueUtc < oldest.Value)) oldest = claimed.DueUtc;
            TimeSpan lag = oldest.HasValue && oldest.Value < nowUtc ? nowUtc - oldest.Value : TimeSpan.Zero;
            if (lag > WarnLag)
                results.Add(Line(LagCheck, DoctorCheckStatusEnum.Warn, "The oldest due wake is " + (int)lag.TotalMinutes + " minutes late. Wakes wait for the tenant's limit (wakes.maxConcurrent), a freeze, or a scheduler that is not running."));
            else
                results.Add(Line(LagCheck, DoctorCheckStatusEnum.Pass, lag > TimeSpan.Zero ? "The oldest due wake is " + (int)lag.TotalSeconds + " seconds late." : "No wake is late."));
            return results;
        }

        private static DoctorCheckResult Line(string name, DoctorCheckStatusEnum status, string message)
        {
            return new DoctorCheckResult { Name = name, Status = status, Message = message };
        }
    }
}
