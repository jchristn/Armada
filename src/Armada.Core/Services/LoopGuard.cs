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
        /// Refuse a message or a consult that is further from the root of its lineage than the hop limit.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that sends.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="hop">Hop the message or consult would have.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The hop is over the limit.</exception>
        public async Task CheckHopAsync(string? tenantId, string employeeId, string? lineageId, int hop, CancellationToken token = default)
        {
            GuardLimitSettings guard = _Settings.Guards.HopLimit;
            if (!guard.Enabled || hop <= guard.Limit) return;
            await TripAsync(GuardEnum.HopLimit, guard, tenantId, employeeId, lineageId, hop, null,
                "This would be hop " + hop + " from the request that started the work and the limit is " + guard.Limit + ". Finish with what you know, and put what is missing in your result.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a consult nested deeper than the consult stack allows, or one that asks an employee that is already waiting
        /// for an answer in the same chain.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that asks.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="depth">Depth the consult would have, from 1.</param>
        /// <param name="repeated">Name of the employee that would appear twice, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The chain is too deep or closes on itself.</exception>
        public async Task CheckConsultStackAsync(string? tenantId, string employeeId, string? lineageId, int depth, string? repeated, CancellationToken token = default)
        {
            GuardLimitSettings guard = _Settings.Guards.ConsultStack;
            if (!guard.Enabled || (depth <= guard.Limit && repeated == null)) return;
            await TripAsync(GuardEnum.ConsultStack, guard, tenantId, employeeId, lineageId, depth, null, repeated != null
                ? repeated + " already takes part in this chain of consults, so asking it again would wait on itself. Answer with what you know."
                : "This consult would be " + depth + " consults deep and the limit is " + guard.Limit + ". Answer with what you know, and say what you could not check.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a message to a thread that is full. Every refusal after the first finds the thread closed.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that sends, or null for a person.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="used">Messages the thread would hold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="GuardTrippedException">The thread is full.</exception>
        public async Task CheckThreadSizeAsync(string? tenantId, string? employeeId, string? lineageId, int used, CancellationToken token = default)
        {
            GuardLimitSettings guard = _Settings.Guards.ThreadSize;
            if (!guard.Enabled || used <= guard.Limit) return;
            await TripAsync(GuardEnum.ThreadSize, guard, tenantId, employeeId, lineageId, used, null,
                "The thread holds " + guard.Limit + " messages, which is its limit, and is now closed. Say where it stands in your result, or ask your manager to decide.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a message or a consult of an employee that sent its limit in the last minute.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that sends.</param>
        /// <param name="lineageId">Its lineage, or null.</param>
        /// <param name="count">Reads how many it sent since a time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">count is null.</exception>
        /// <exception cref="GuardTrippedException">The limit is reached.</exception>
        public async Task CheckSendRateAsync(string? tenantId, string employeeId, string? lineageId, Func<DateTime, Task<long>> count, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(count);
            GuardLimitSettings guard = _Settings.Guards.SendRate;
            if (!guard.Enabled) return;
            DateTime since = _UtcNow().AddMinutes(-1);
            long used = await count(since).ConfigureAwait(false) + 1;
            if (used <= guard.Limit) return;
            await TripAsync(GuardEnum.SendRate, guard, tenantId, employeeId, lineageId, used, since,
                "You sent " + (used - 1) + " messages and consults in the last minute and the limit is " + guard.Limit + ". Wait a minute, and put several points in one message.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Minutes a consult may take, or null when the guard is off.
        /// </summary>
        /// <returns>The limit.</returns>
        public int? ConsultMinutes()
        {
            GuardLimitSettings guard = _Settings.Guards.ConsultTime;
            return guard.Enabled ? guard.Limit : null;
        }

        /// <summary>
        /// Record that a consult ran out of time. It is closed as unanswered, and nothing is thrown: its asker reads the state.
        /// </summary>
        /// <param name="consult">The consult.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip.</returns>
        /// <exception cref="ArgumentNullException">consult is null.</exception>
        public async Task<GuardEvent> RecordConsultTimeAsync(Consult consult, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(consult);
            GuardLimitSettings guard = _Settings.Guards.ConsultTime;
            return await BuildAndWriteAsync(GuardEnum.ConsultTime, guard, consult.TenantId, consult.AskerEmployeeId, consult.LineageId, guard.Limit, null,
                "No answer came within " + guard.Limit + " minutes, so the consult is closed. Go on without it, or ask a smaller question.", token).ConfigureAwait(false);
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

        /// <summary>
        /// The four guards on a hire by an employee (tree depth, span, headcount and hire rate), each with its limit and what it
        /// would count with the hire. Writes nothing.
        /// </summary>
        /// <param name="facts">What the guards count.</param>
        /// <returns>One line for each guard, in the order they are checked.</returns>
        /// <exception cref="ArgumentNullException">facts is null.</exception>
        public List<HireGuardLine> DescribeHire(HireGuardFacts facts)
        {
            ArgumentNullException.ThrowIfNull(facts);
            GuardSettings guards = _Settings.Guards;
            return new List<HireGuardLine>
            {
                Line(GuardEnum.TreeDepth, guards.TreeDepth, facts.Depth),
                Line(GuardEnum.Span, guards.Span, facts.Reports + 1),
                Line(GuardEnum.Headcount, guards.Headcount, facts.Headcount + 1),
                Line(GuardEnum.HireRate, guards.HireRate, facts.HiresToday + 1)
            };
        }

        /// <summary>
        /// The first guard a hire by an employee would trip, as the event to record, or null when it passes them all. Tree depth
        /// and span refuse the hire; headcount and hire rate turn it into a hire request. Writes nothing.
        /// </summary>
        /// <param name="facts">What the guards count.</param>
        /// <returns>The trip, or null.</returns>
        /// <exception cref="ArgumentNullException">facts is null.</exception>
        public GuardEvent? EvaluateHire(HireGuardFacts facts)
        {
            ArgumentNullException.ThrowIfNull(facts);
            HireGuardLine? tripped = DescribeHire(facts).FirstOrDefault(l => !l.Passes);
            if (tripped == null) return null;
            string detail;
            switch (tripped.Guard)
            {
                case GuardEnum.TreeDepth: detail = "The new employee would stand " + tripped.Used + " levels below the root executive and the limit is " + tripped.Limit + ". Hire under a manager higher up."; break;
                case GuardEnum.Span: detail = "The manager would have " + tripped.Used + " direct reports and the limit is " + tripped.Limit + ". Hire under another manager."; break;
                case GuardEnum.Headcount: detail = "The organization would have " + tripped.Used + " employees and the limit is " + tripped.Limit + ". A person decides on the hire."; break;
                default: detail = "This would be hire " + tripped.Used + " today and the limit is " + tripped.Limit + ". A person decides on the hire."; break;
            }

            return new GuardEvent
            {
                TenantId = facts.TenantId, Guard = tripped.Guard, Action = tripped.Action, LineageId = facts.LineageId, EmployeeId = facts.HirerEmployeeId,
                Limit = tripped.Limit, Used = tripped.Used, Detail = detail, CreatedUtc = _UtcNow()
            };
        }

        /// <summary>
        /// Record a trip that a caller found with an Evaluate method: the guard event, the log line and the counter.
        /// </summary>
        /// <param name="trip">The trip.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">trip is null.</exception>
        public Task RecordAsync(GuardEvent trip, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(trip);
            return WriteAsync(trip, token);
        }

        private static HireGuardLine Line(GuardEnum guard, GuardLimitSettings settings, long used)
        {
            return new HireGuardLine
            {
                Guard = guard, Enabled = settings.Enabled, Limit = settings.Limit, Used = used, Passes = !settings.Enabled || used <= settings.Limit, Action = GuardDecisionTable.For(guard).Action
            };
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

        private async Task TripAsync(GuardEnum guard, GuardLimitSettings settings, string? tenantId, string? employeeId, string? lineageId, long used, DateTime? onceSinceUtc, string detail, CancellationToken token)
        {
            throw new GuardTrippedException(await BuildAndWriteAsync(guard, settings, tenantId, employeeId, lineageId, used, onceSinceUtc, detail, token).ConfigureAwait(false));
        }

        // With onceSinceUtc, only the first trip of the employee since then is written; the others repeat it.
        private async Task<GuardEvent> BuildAndWriteAsync(GuardEnum guard, GuardLimitSettings settings, string? tenantId, string? employeeId, string? lineageId, long used, DateTime? onceSinceUtc, string detail, CancellationToken token)
        {
            Lineage? lineage = String.IsNullOrEmpty(lineageId) ? null : await _Database.Lineages.ReadAsync(lineageId, token).ConfigureAwait(false);
            GuardEvent trip = new GuardEvent
            {
                TenantId = tenantId, Guard = guard, Action = GuardDecisionTable.For(guard).Action, LineageId = lineageId, RootLineageId = lineage?.RootLineageId, EmployeeId = employeeId,
                Limit = settings.Limit, Used = used, CreatedUtc = _UtcNow(), Detail = detail
            };
            if (onceSinceUtc == null || employeeId == null || !await _Database.GuardEvents.ExistsSinceAsync(guard, employeeId, onceSinceUtc.Value, token).ConfigureAwait(false)) await WriteAsync(trip, token).ConfigureAwait(false);
            return trip;
        }

        private async Task WriteAsync(GuardEvent trip, CancellationToken token)
        {
            _Logging.Warn(_Header + trip.Guard + " tripped: " + trip.Detail);
            await _Database.GuardEvents.CreateAsync(trip, token).ConfigureAwait(false);
            LineageTelemetry.Tripped(trip);
        }
    }
}
