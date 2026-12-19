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
    using Armada.Core.Services.Pricing;

    /// <summary>
    /// Says how much of a budget is used (AG-7.16). It reads the recorded token usage and changes nothing. A team counts as it
    /// stands now, and a root executive also for what was recorded under it before somebody left. Thread-safe.
    /// </summary>
    public sealed class BudgetMeter
    {
        /// <summary>
        /// Prices tokens, or null when nothing does. Without it a budget in US dollars counts only what harnesses reported.
        /// </summary>
        public IUsageCostEstimator? Pricing { get; set; } = null;

        private static readonly TimeSpan _FiveHours = TimeSpan.FromHours(5);
        private static readonly TimeSpan _Week = TimeSpan.FromDays(7);
        private readonly DatabaseDriver _Database;
        private readonly Func<DateTime> _UtcNow;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="utcNow">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public BudgetMeter(DatabaseDriver database, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Start of the calendar period that a time falls in.
        /// </summary>
        /// <param name="period">Day, Week, Month or Total.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <returns>The start (UTC), or null for Total and for FiveHours, which a login's window decides.</returns>
        public static DateTime? CalendarStart(BudgetPeriodEnum period, DateTime nowUtc)
        {
            DateTime day = DateTime.SpecifyKind(nowUtc.Date, DateTimeKind.Utc);
            switch (period)
            {
                case BudgetPeriodEnum.Day: return day;
                case BudgetPeriodEnum.Week: return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
                case BudgetPeriodEnum.Month: return day.AddDays(1 - day.Day);
                default: return null;
            }
        }

        /// <summary>
        /// Measure a budget.
        /// </summary>
        /// <param name="budget">The budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How much is used, with the limit in force and the freeze it holds.</returns>
        /// <exception cref="ArgumentNullException">budget is null.</exception>
        public async Task<BudgetStatus> MeasureAsync(Budget budget, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(budget);
            BudgetStatus status = new BudgetStatus { Limit = budget.Limit };
            BudgetUsageFilter filter = await FilterAsync(budget, token).ConfigureAwait(false);
            if (budget.Measure == BudgetMeasureEnum.Allowance)
            {
                await MeasureAllowanceAsync(budget, filter, status, token).ConfigureAwait(false);
            }
            else
            {
                DateTime? start = CalendarStart(budget.Period, _UtcNow());
                status.PeriodStartUtc = start;
                status.PeriodEndUtc = start == null ? null : budget.Period == BudgetPeriodEnum.Day ? start.Value.AddDays(1) : budget.Period == BudgetPeriodEnum.Week ? start.Value.AddDays(7) : start.Value.AddMonths(1);
                filter.FromUtc = start;
                if (budget.Measure == BudgetMeasureEnum.Tokens) status.Used = await _Database.Budgets.SumTokensAsync(filter, token).ConfigureAwait(false);
                else await MeasureCostAsync(filter, status, token).ConfigureAwait(false);
            }

            if (budget.Action == BudgetActionEnum.Freeze)
            {
                // Releasing the freeze of a guard grants one more allowance, as for every other guard.
                status.Limit = budget.Limit * (1 + await _Database.Freezes.CountBudgetReleasesAsync(budget.Id, status.PeriodStartUtc ?? DateTime.MinValue, token).ConfigureAwait(false));
                status.FreezeId = (await _Database.Freezes.EnumerateActiveAsync(budget.TenantId, token).ConfigureAwait(false)).FirstOrDefault(f => f.BudgetId == budget.Id)?.Id;
            }

            status.Reached = status.Used.HasValue && status.Used.Value >= status.Limit;
            return status;
        }

        private async Task<BudgetUsageFilter> FilterAsync(Budget budget, CancellationToken token)
        {
            BudgetUsageFilter filter = new BudgetUsageFilter { TenantId = budget.TenantId };
            switch (budget.Scope)
            {
                case BudgetScopeEnum.Employee:
                    filter.EmployeeIds = new List<string> { budget.ScopeId! };
                    break;
                case BudgetScopeEnum.Subtree:
                    filter.EmployeeIds = (await _Database.Employees.EnumerateSubtreeAsync(budget.TenantId, budget.ScopeId!, token).ConfigureAwait(false)).Select(e => e.Id).ToList();
                    filter.ExecutiveId = budget.ScopeId;
                    break;
                case BudgetScopeEnum.Lineage:
                    filter.RootLineageId = budget.ScopeId;
                    break;
            }

            return filter;
        }

        private async Task MeasureCostAsync(BudgetUsageFilter filter, BudgetStatus status, CancellationToken token)
        {
            List<BudgetUsageRow> rows = await _Database.Budgets.EnumerateUsageAsync(filter, token).ConfigureAwait(false);
            IUsageCostEstimator? pricing = Pricing;
            if (pricing != null && rows.Count > 0) await pricing.PrepareAsync(rows.Select(r => r.Usage).ToList(), token).ConfigureAwait(false);
            Dictionary<string, bool> metered = new Dictionary<string, bool>(StringComparer.Ordinal);
            decimal used = 0;
            long unpriced = 0;
            foreach (BudgetUsageRow row in rows)
            {
                TokenUsageRecord usage = row.Usage;
                decimal? reported = usage.ReportedCost >= 0 && String.Equals(usage.CostCurrency, "USD", StringComparison.Ordinal) ? (decimal)usage.ReportedCost.Value : null;
                decimal? cost = reported ?? pricing?.Estimate(usage).DisplayedCost;
                if (cost == null)
                {
                    // Usage with no tokens costs nothing whatever its price is.
                    if (usage.TotalTokens > 0) unpriced += row.Records;
                    continue;
                }

                used += cost.Value;
                // A harness under a subscription reports a cost too, and nobody is billed for it.
                if (cost.Value > 0 && (reported == null || !await IsMeteredAsync(usage, metered, token).ConfigureAwait(false))) status.Estimated = true;
            }

            status.Used = Math.Round(used, 6);
            List<string> notes = new List<string>();
            if (status.Estimated) notes.Add("An estimate: what these tokens cost at published API prices. A subscription does not bill them.");
            if (unpriced > 0) notes.Add(unpriced.ToString(CultureInfo.InvariantCulture) + (unpriced == 1 ? " usage record has" : " usage records have") + " no known price and " + (unpriced == 1 ? "is" : "are") + " not counted."
                + (pricing == null || !pricing.Enabled ? " Turn on Weathertop pricing in the settings to price them." : ""));
            status.Note = notes.Count == 0 ? null : String.Join(" ", notes);
        }

        // Whether the work was paid for by the token: an API key login, or a model endpoint that Armada calls itself.
        private async Task<bool> IsMeteredAsync(TokenUsageRecord usage, Dictionary<string, bool> known, CancellationToken token)
        {
            if (String.IsNullOrEmpty(usage.LoginId)) return String.Equals(usage.Runtime, AgentRuntimeEnum.ApiEndpoint.ToString(), StringComparison.OrdinalIgnoreCase);
            if (known.TryGetValue(usage.LoginId, out bool metered)) return metered;
            RuntimeLogin? login = await _Database.RuntimeLogins.ReadAsync(usage.TenantId!, usage.LoginId, token).ConfigureAwait(false);
            metered = login?.Mode == RuntimeLoginModeEnum.ApiKey;
            known[usage.LoginId] = metered;
            return metered;
        }

        // The provider says how much of the window is used. The part of a scope is its part of the tokens Armada recorded under the
        // login in that window, which is why it is an estimate.
        private async Task MeasureAllowanceAsync(Budget budget, BudgetUsageFilter filter, BudgetStatus status, CancellationToken token)
        {
            status.Estimated = budget.Scope != BudgetScopeEnum.Tenant;
            UsageSnapshotView? snapshot = await _Database.Budgets.ReadLoginSnapshotAsync(budget.TenantId, budget.LoginId!, token).ConfigureAwait(false);
            RuntimeLoginUsageSummary? usage = snapshot == null ? null : new RuntimeLoginUsageSummaryBuilder().Build(new[] { snapshot });
            bool fiveHours = budget.Period == BudgetPeriodEnum.FiveHours;
            double? percent = fiveHours ? usage?.FiveHourUsedPercent : usage?.WeeklyUsedPercent;
            if (percent == null)
            {
                status.Note = "Armada has no reading of this login's " + (fiveHours ? "five-hour" : "weekly") + " window, so the budget cannot be measured yet. Turn on usage capture for a captain of the login.";
                return;
            }

            TimeSpan length = fiveHours ? _FiveHours : _Week;
            DateTime now = _UtcNow();
            DateTime end = (fiveHours ? usage!.FiveHourResetsUtc : usage!.WeeklyResetsUtc) ?? snapshot!.CapturedUtc + length;
            if (end <= now)
            {
                status.PeriodStartUtc = end;
                status.Used = 0;
                status.Note = "The window started again and the login has not been read since.";
                return;
            }

            status.PeriodEndUtc = end;
            status.PeriodStartUtc = end - length;
            if (budget.Scope == BudgetScopeEnum.Tenant)
            {
                status.Used = Math.Round((decimal)percent.Value, 2);
                return;
            }

            filter.LoginId = budget.LoginId;
            filter.FromUtc = status.PeriodStartUtc;
            long all = await _Database.Budgets.SumTokensAsync(new BudgetUsageFilter { TenantId = budget.TenantId, LoginId = budget.LoginId, FromUtc = status.PeriodStartUtc }, token).ConfigureAwait(false);
            long mine = all == 0 ? 0 : await _Database.Budgets.SumTokensAsync(filter, token).ConfigureAwait(false);
            status.Used = all == 0 ? 0 : Math.Round((decimal)percent.Value * mine / all, 2);
            status.Note = "An estimate: the window's reading, shared out by the tokens Armada recorded under the login.";
        }
    }
}
