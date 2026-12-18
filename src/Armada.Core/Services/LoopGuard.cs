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
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The single owner of the guards. It counts, compares with the limit in force, writes every trip to guard_events and takes
    /// the action of the guard's row in <see cref="GuardDecisionTable"/>. A guard applies where an executive runs the work or an
    /// employee handed it on, and never to work that a person dispatched directly. Releasing a freeze that a guard placed
    /// grants that guard one more allowance on the same scope.
    /// </summary>
    public sealed class LoopGuard
    {
        private const int _MaxRootsPerSweep = 500;

        /// <summary>
        /// The stored turns that count as work.
        /// </summary>
        public ILineageTurns Turns { get; set; } = new NoLineageTurns();

        private readonly string _Header = "[LoopGuard] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly FreezeRegistry _Freezes;
        private readonly Func<DateTime> _UtcNow;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings with the limits.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="freezes">Where a freeze is placed.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public LoopGuard(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, FreezeRegistry freezes, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Freezes = freezes ?? throw new ArgumentNullException(nameof(freezes));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Refuse a lineage that an organization opens by itself when it opened its limit today.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootEmployeeId">The executive of the organization.</param>
        /// <param name="causedByLineageId">The lineage whose run opens it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The limit is reached.</exception>
        public async Task CheckRootsOpenedAsync(string? tenantId, string rootEmployeeId, string? causedByLineageId, CancellationToken token = default)
        {
            GuardLimitSettings guard = _Settings.Guards.RootsOpened;
            if (!guard.Enabled) return;
            DateTime today = _UtcNow().Date;
            long used = await _Database.Lineages.CountOpenedAsync(tenantId, rootEmployeeId, today, token).ConfigureAwait(false);
            if (used < guard.Limit) return;
            GuardEvent trip = new GuardEvent
            {
                TenantId = tenantId, Guard = GuardEnum.RootsOpened, Action = GuardDecisionTable.For(GuardEnum.RootsOpened).Action, LineageId = causedByLineageId, EmployeeId = rootEmployeeId,
                Limit = guard.Limit, Used = used, CreatedUtc = _UtcNow(),
                Detail = "The organization opened " + used + " lineages by itself today and its limit is " + guard.Limit + ". It opens no more until the day ends (UTC)."
            };
            // The first refusal of the day is the trip; the others repeat it.
            if (!await _Database.GuardEvents.ExistsSinceAsync(GuardEnum.RootsOpened, rootEmployeeId, today, token).ConfigureAwait(false)) await WriteAsync(trip, token).ConfigureAwait(false);
            throw new GuardTrippedException(trip);
        }

        /// <summary>
        /// Refuse an assignment nested deeper than the delegation depth allows. Every refusal is a trip: each is one act an
        /// employee tried, and a person reads them in the lineage.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that assigns.</param>
        /// <param name="lineageId">The lineage of the run that assigns, or null.</param>
        /// <param name="depth">Depth the new assignment would have: one for an assignment made outside any other.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The depth is over the limit.</exception>
        public async Task CheckDelegationDepthAsync(string? tenantId, string employeeId, string? lineageId, int depth, CancellationToken token = default)
        {
            GuardLimitSettings guard = _Settings.Guards.DelegationDepth;
            if (!guard.Enabled || depth <= guard.Limit) return;
            Lineage? lineage = String.IsNullOrEmpty(lineageId) ? null : await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            GuardEvent trip = new GuardEvent
            {
                TenantId = tenantId, Guard = GuardEnum.DelegationDepth, Action = GuardDecisionTable.For(GuardEnum.DelegationDepth).Action, LineageId = lineageId, RootLineageId = lineage?.RootLineageId, EmployeeId = employeeId,
                Limit = guard.Limit, Used = depth, CreatedUtc = _UtcNow(),
                Detail = "This assignment would be " + depth + " assignments deep and the limit is " + guard.Limit + ". Do the work yourself, or tell the employee that assigned it to you."
            };
            await WriteAsync(trip, token).ConfigureAwait(false);
            throw new GuardTrippedException(trip);
        }

        /// <summary>
        /// Check the guards that count work, after work was added to a lineage.
        /// </summary>
        /// <param name="lineage">The lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">lineage is null.</exception>
        public async Task AfterWorkAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            GuardLimitSettings work = _Settings.Guards.LineageWork;
            if (work.Enabled)
            {
                LineageTotals totals = await _Database.Lineages.ReadTotalsAsync(lineage.RootLineageId, token).ConfigureAwait(false);
                if (totals.Work > work.Limit && (lineage.RootEmployeeId != null || totals.HighestHop > 0 || totals.Lineages > 1))
                {
                    long limit = await AllowanceAsync(GuardEnum.LineageWork, lineage.RootLineageId, work.Limit, DateTime.MinValue, token).ConfigureAwait(false);
                    if (totals.Work > limit)
                        await FreezeAsync(GuardEnum.LineageWork, lineage, limit, totals.Work, "The lineage has used " + totals.Work + " turns and missions and its limit is " + limit + ". Extend it, or close it and cancel its work.", token).ConfigureAwait(false);
                }
            }

            GuardLimitSettings runs = _Settings.Guards.RunsPerDay;
            if (runs.Enabled && lineage.RootEmployeeId != null)
            {
                DateTime today = _UtcNow().Date;
                long used = await _Database.Lineages.CountMissionsAsync(lineage.TenantId, lineage.RootEmployeeId, today, token).ConfigureAwait(false)
                    + await Turns.CountAsync(lineage.TenantId, lineage.RootEmployeeId, today, token).ConfigureAwait(false);
                if (used <= runs.Limit) return;
                long limit = await AllowanceAsync(GuardEnum.RunsPerDay, lineage.RootEmployeeId, runs.Limit, today, token).ConfigureAwait(false);
                if (used > limit)
                    await FreezeAsync(GuardEnum.RunsPerDay, lineage, limit, used, "The organization ran " + used + " turns and missions today and its limit is " + limit + ". Release it to allow as many again.", token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Freeze the roots that have been open longer than their limit. The health check calls it.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were frozen.</returns>
        public async Task<int> CheckAgesAsync(CancellationToken token = default)
        {
            GuardSettings guards = _Settings.Guards;
            if (!guards.LineageAge.Enabled) return 0;
            DateTime now = _UtcNow();
            int frozen = 0;
            foreach (Lineage root in await _Database.Lineages.EnumerateRootsAsync(now.AddDays(-Math.Min(guards.LineageAge.Limit, guards.ObjectiveAge.Limit)), _MaxRootsPerSweep, token).ConfigureAwait(false))
            {
                int days = root.RootKind == LineageRootKindEnum.Objective ? guards.ObjectiveAge.Limit : guards.LineageAge.Limit;
                long age = (long)(now - root.CreatedUtc).TotalDays;
                if (age < days) continue;
                long limit = await AllowanceAsync(GuardEnum.LineageAge, root.Id, days, DateTime.MinValue, token).ConfigureAwait(false);
                if (age < limit) continue;
                if (await FreezeAsync(GuardEnum.LineageAge, root, limit, age, "The lineage has been open for " + age + " days and its limit is " + limit + ". Extend it, or close it.", token).ConfigureAwait(false)) frozen++;
            }
            return frozen;
        }

        private async Task<long> AllowanceAsync(GuardEnum guard, string scopeId, int limit, DateTime sinceUtc, CancellationToken token)
        {
            return limit * (1 + await _Database.Freezes.CountGuardReleasesAsync(guard, scopeId, sinceUtc, token).ConfigureAwait(false));
        }

        private async Task<bool> FreezeAsync(GuardEnum guard, Lineage lineage, long limit, long used, string detail, CancellationToken token)
        {
            GuardActionEnum action = GuardDecisionTable.For(guard).Action;
            bool organization = action == GuardActionEnum.FreezeOrganization;
            string scopeId = organization ? lineage.RootEmployeeId! : lineage.RootLineageId;
            if ((await _Database.Freezes.EnumerateActiveAsync(lineage.TenantId, token).ConfigureAwait(false)).Any(f => f.Guard == guard && f.ScopeId == scopeId)) return false;
            Freeze freeze = await _Freezes.PlaceAsync(new Freeze
            {
                TenantId = lineage.TenantId, Scope = organization ? FreezeScopeEnum.Subtree : FreezeScopeEnum.Lineage, ScopeId = scopeId, Reason = detail, PlacedBy = FreezePlacerEnum.Guard, Guard = guard, CreatedUtc = _UtcNow()
            }, token).ConfigureAwait(false);
            await WriteAsync(new GuardEvent
            {
                TenantId = lineage.TenantId, Guard = guard, Action = action, LineageId = lineage.Id, RootLineageId = lineage.RootLineageId, EmployeeId = lineage.RootEmployeeId, FreezeId = freeze.Id,
                Limit = limit, Used = used, Detail = detail, CreatedUtc = _UtcNow()
            }, token).ConfigureAwait(false);
            return true;
        }

        private async Task WriteAsync(GuardEvent trip, CancellationToken token)
        {
            _Logging.Warn(_Header + trip.Guard + " tripped: " + trip.Detail);
            await _Database.GuardEvents.CreateAsync(trip, token).ConfigureAwait(false);
            LineageTelemetry.Tripped(trip);
        }
    }
}
