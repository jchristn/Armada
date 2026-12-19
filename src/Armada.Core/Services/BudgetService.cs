namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Sets, lists and clears budgets for a caller (AG-7.16). Only a signed-in person sets or clears one, and only where that
    /// person may release a freeze: an admin anywhere in reach, the approvers of an executive for it and its team, and the people
    /// a lineage without an executive runs for. No budget exists until then, and nothing here proposes a figure. A budget of
    /// the tenant is visible to all its members; any other one to whoever may set it, the members of the office above it, and
    /// the runs it counts.
    /// </summary>
    public sealed class BudgetService
    {
        private const int _MaxReason = 500;
        private const decimal _MaxTokens = 1000000000000m;
        private const decimal _MaxCost = 1000000000m;
        private readonly string _Header = "[BudgetService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly BudgetMeter _Meter;
        private readonly FreezeService _Freezes;
        private readonly FreezeApprovers _Approvers;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="meter">Measures a budget (LoopGuard.Meter).</param>
        /// <param name="freezes">Knows who approves for a scope.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public BudgetService(DatabaseDriver database, LoggingModule logging, BudgetMeter meter, FreezeService freezes)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Meter = meter ?? throw new ArgumentNullException(nameof(meter));
            _Approvers = new FreezeApprovers(database);
            _Freezes = freezes ?? throw new ArgumentNullException(nameof(freezes));
        }

        /// <summary>
        /// Set a budget. One with the same scope, measure, login, period and action gets the new limit; otherwise one is created.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget with how much of it is used.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="ArgumentException">A value is missing or does not fit the others.</exception>
        /// <exception cref="KeyNotFoundException">The employee, the lineage or the login does not exist or is not visible.</exception>
        /// <exception cref="PersonOnlyException">The caller is not a signed-in person.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not set a budget there.</exception>
        public async Task<Budget> SetAsync(AuthContext caller, BudgetRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequirePerson(caller);
            Budget wanted = await BuildAsync(caller, request, token).ConfigureAwait(false);
            await RequireApproverAsync(caller, wanted, token).ConfigureAwait(false);
            Budget? existing = (await _Database.Budgets.EnumerateAsync(wanted.TenantId, token).ConfigureAwait(false))
                .FirstOrDefault(b => b.Scope == wanted.Scope && b.ScopeId == wanted.ScopeId && b.Measure == wanted.Measure && b.LoginId == wanted.LoginId && b.Period == wanted.Period && b.Action == wanted.Action);
            if (existing == null)
            {
                await _Database.Budgets.CreateAsync(wanted, token).ConfigureAwait(false);
            }
            else
            {
                wanted.Id = existing.Id;
                wanted.CreatedUtc = existing.CreatedUtc;
                await _Database.Budgets.UpdateAsync(wanted, token).ConfigureAwait(false);
            }

            _Database.Changes.Raise(new RecordChange(RecordChange.BudgetChanged, wanted.TenantId, wanted.Id));
            _Logging.Info(_Header + "budget " + wanted.Id + (existing == null ? " set" : " changed from " + BudgetText.Amount(existing.Measure, existing.Limit)) + ": " + wanted.Scope + " " + (wanted.ScopeId ?? wanted.TenantId) + ", "
                + BudgetText.Amount(wanted.Measure, wanted.Limit) + " " + BudgetText.Period(wanted.Period) + ", " + wanted.Action + ", by " + caller.UserId);
            wanted.Status = await _Meter.MeasureAsync(wanted, token).ConfigureAwait(false);
            return wanted;
        }

        /// <summary>
        /// Read a budget with how much of it is used.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Budget id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget.</returns>
        /// <exception cref="ArgumentNullException">caller is null or id is empty.</exception>
        /// <exception cref="KeyNotFoundException">No such budget, or the caller may not see it.</exception>
        public async Task<Budget> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Budget budget = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            budget.Status = await _Meter.MeasureAsync(budget, token).ConfigureAwait(false);
            return budget;
        }

        /// <summary>
        /// Clear a budget. A freeze it placed stays until a person releases it, and the answer names it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Budget id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget that was cleared, with the freeze it left.</returns>
        /// <exception cref="ArgumentNullException">caller is null or id is empty.</exception>
        /// <exception cref="KeyNotFoundException">No such budget, or the caller may not see it.</exception>
        /// <exception cref="PersonOnlyException">The caller is not a signed-in person.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller may not clear it.</exception>
        public async Task<Budget> ClearAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Budget budget = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            RequirePerson(caller);
            await RequireApproverAsync(caller, budget, token).ConfigureAwait(false);
            budget.Status = await _Meter.MeasureAsync(budget, token).ConfigureAwait(false);
            await _Database.Budgets.DeleteAsync(budget.Id, token).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.BudgetChanged, budget.TenantId, budget.Id));
            _Logging.Info(_Header + "budget " + budget.Id + " cleared by " + caller.UserId);
            return budget;
        }

        /// <summary>
        /// One page of the budgets the caller may see, newest first, each with how much of it is used.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page. It is empty until a person sets a budget.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<EnumerationResult<Budget>> EnumerateAsync(AuthContext caller, BudgetEnumerateRequest query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            List<Budget> visible = new List<Budget>();
            // Budgets are set by hand, so a tenant has few of them.
            foreach (Budget budget in await _Database.Budgets.EnumerateAsync(caller.IsAdmin ? null : caller.TenantId ?? Constants.DefaultTenantId, token).ConfigureAwait(false))
            {
                if (query.Scope != null && budget.Scope != query.Scope) continue;
                if (query.ScopeId != null && budget.ScopeId != query.ScopeId) continue;
                if (query.Measure != null && budget.Measure != query.Measure) continue;
                if (query.CreatedAfter != null && budget.CreatedUtc <= query.CreatedAfter) continue;
                if (query.CreatedBefore != null && budget.CreatedUtc >= query.CreatedBefore) continue;
                if (await IsVisibleAsync(caller, budget, token).ConfigureAwait(false)) visible.Add(budget);
            }

            if (query.Order == EnumerationOrderEnum.CreatedAscending) visible.Reverse();
            query.BindTo(caller.TenantId, query.Scope, query.ScopeId, query.Measure);
            List<Budget> page = visible.Skip(query.Offset).Take(query.Limit).ToList();
            foreach (Budget budget in page) budget.Status = await _Meter.MeasureAsync(budget, token).ConfigureAwait(false);
            return EnumerationResult<Budget>.Create(query, page, visible.Count);
        }

        /// <summary>
        /// Whether a caller may see a budget.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="budget">Budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public async Task<bool> IsVisibleAsync(AuthContext caller, Budget budget, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(budget);
            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, budget.TenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin || budget.Scope == BudgetScopeEnum.Tenant) return true;
            if (budget.Scope == BudgetScopeEnum.Lineage)
            {
                Lineage? root = await _Database.Lineages.ReadAsync(budget.ScopeId!, token).ConfigureAwait(false);
                if (root == null) return false;
                if (caller.LineageId != null && (await _Database.Lineages.ReadAsync(caller.LineageId, token).ConfigureAwait(false))?.RootLineageId == root.Id) return true;
                if (CallerKinds.IsRun(caller)) return false;
                if (root.People.Any(p => p.UserId == caller.UserId)) return true;
                return root.RootEmployeeId != null && await _Freezes.BelongsToAnOfficeAsync(caller, await ChainAsync(budget.TenantId, root.RootEmployeeId, token).ConfigureAwait(false), token).ConfigureAwait(false);
            }

            if (caller.EmployeeId != null)
            {
                // A run sees the budgets that count it and those of the employees below it.
                List<Employee> above = await ChainAsync(budget.TenantId, caller.EmployeeId, token).ConfigureAwait(false);
                if (budget.Scope == BudgetScopeEnum.Subtree ? above.Any(e => e.Id == budget.ScopeId) : budget.ScopeId == caller.EmployeeId) return true;
                return (await ChainAsync(budget.TenantId, budget.ScopeId!, token).ConfigureAwait(false)).Any(e => e.Id == caller.EmployeeId);
            }

            return !CallerKinds.IsRun(caller) && await _Freezes.BelongsToAnOfficeAsync(caller, await ChainAsync(budget.TenantId, budget.ScopeId!, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        private static void RequirePerson(AuthContext caller)
        {
            if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a person signed in to Armada sets or clears a budget. A token cannot.");
        }

        private async Task RequireApproverAsync(AuthContext caller, Budget budget, CancellationToken token)
        {
            Freeze wouldBe = new Freeze { TenantId = budget.TenantId, Scope = BudgetText.FreezeScopeOf(budget.Scope), ScopeId = budget.ScopeId };
            if (await _Approvers.WhyNotAsync(caller, wouldBe, token).ConfigureAwait(false) == null) return;
            throw new UnauthorizedAccessException(budget.Scope == BudgetScopeEnum.Tenant ? "Only a tenant admin sets or clears a budget of the whole tenant."
                : budget.Scope == BudgetScopeEnum.Lineage ? "You cannot set or clear a budget on this lineage. Its approvers, the people it runs for when it has no executive, and the tenant admins can."
                : "You cannot set or clear a budget on this employee. The owner of its executive, the members of that office who may approve, and the tenant admins can.");
        }

        private async Task<Budget> ReadVisibleAsync(AuthContext caller, string id, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            Budget? budget = await _Database.Budgets.ReadAsync(id, token).ConfigureAwait(false);
            if (budget == null || !await IsVisibleAsync(caller, budget, token).ConfigureAwait(false)) throw new KeyNotFoundException("Budget not found: " + id);
            return budget;
        }

        private async Task<List<Employee>> ChainAsync(string tenantId, string employeeId, CancellationToken token)
        {
            return await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
        }

        private async Task<Budget> BuildAsync(AuthContext caller, BudgetRequest request, CancellationToken token)
        {
            if (request.Scope == null) throw new ArgumentException("Say what the budget counts in Scope: " + Names<BudgetScopeEnum>() + ".", nameof(request));
            if (request.Measure == null) throw new ArgumentException("Say what it counts in, in Measure: " + Names<BudgetMeasureEnum>() + ".", nameof(request));
            if (request.Period == null) throw new ArgumentException("Say when it starts again at zero, in Period: " + Names<BudgetPeriodEnum>() + ".", nameof(request));
            if (request.Action == null) throw new ArgumentException("Say what happens when it is used up, in Action: " + Names<BudgetActionEnum>() + ".", nameof(request));
            if (request.Limit == null) throw new ArgumentException("Limit is required. Armada suggests no figure.", nameof(request));

            BudgetMeasureEnum measure = request.Measure.Value;
            decimal limit = request.Limit.Value;
            string? reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            string? scopeId = String.IsNullOrWhiteSpace(request.ScopeId) ? null : request.ScopeId.Trim();
            string? loginId = String.IsNullOrWhiteSpace(request.LoginId) ? null : request.LoginId.Trim();
            if (reason != null && reason.Length > _MaxReason) throw new ArgumentException("Reason is at most " + _MaxReason + " characters.", nameof(request));
            if (measure == BudgetMeasureEnum.Tokens && (limit < 1 || limit > _MaxTokens || limit != Math.Floor(limit))) throw new ArgumentException("A limit in tokens is a whole number from 1 to " + BudgetText.Amount(measure, _MaxTokens) + ".", nameof(request));
            if (measure == BudgetMeasureEnum.Cost && (limit < 0.01m || limit > _MaxCost)) throw new ArgumentException("A limit in US dollars is from 0.01 to " + BudgetText.Amount(measure, _MaxCost) + ".", nameof(request));
            if (measure == BudgetMeasureEnum.Allowance && (limit < 1 || limit > 100)) throw new ArgumentException("A limit in allowance is a percent of the login's window, from 1 to 100.", nameof(request));
            bool window = request.Period == BudgetPeriodEnum.FiveHours || request.Period == BudgetPeriodEnum.Week;
            if (measure == BudgetMeasureEnum.Allowance && !window) throw new ArgumentException("A budget in allowance follows a window of the login: Period is FiveHours or Week.", nameof(request));
            if (measure != BudgetMeasureEnum.Allowance && request.Period == BudgetPeriodEnum.FiveHours) throw new ArgumentException("The period FiveHours goes with the measure Allowance only.", nameof(request));
            if (measure == BudgetMeasureEnum.Allowance && loginId == null) throw new ArgumentException("A budget in allowance needs LoginId, the runtime login whose window it follows.", nameof(request));
            if (measure != BudgetMeasureEnum.Allowance && loginId != null) throw new ArgumentException("LoginId goes with the measure Allowance only.", nameof(request));
            if (request.Scope == BudgetScopeEnum.Tenant && scopeId != null) throw new ArgumentException("A budget of scope Tenant takes no ScopeId.", nameof(request));
            if (request.Scope != BudgetScopeEnum.Tenant && scopeId == null) throw new ArgumentException("A budget of scope " + request.Scope + " needs ScopeId.", nameof(request));

            DateTime now = DateTime.UtcNow;
            Budget budget = new Budget
            {
                TenantId = caller.TenantId ?? Constants.DefaultTenantId, Scope = request.Scope.Value, ScopeId = scopeId, Measure = measure, LoginId = loginId, Period = request.Period.Value, Limit = limit, Action = request.Action.Value,
                Reason = reason, SetByUserId = caller.UserId, CreatedUtc = now, LastUpdateUtc = now
            };
            if (budget.Scope == BudgetScopeEnum.Lineage)
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(scopeId!, token).ConfigureAwait(false);
                if (lineage == null || (!caller.IsAdmin && lineage.TenantId != caller.TenantId)) throw new KeyNotFoundException("Lineage not found: " + scopeId);
                if (lineage.State == LineageStateEnum.Closed) throw new ArgumentException("The lineage is closed, so there is nothing left to count.", nameof(request));
                budget.TenantId = lineage.TenantId ?? budget.TenantId;
                budget.ScopeId = lineage.RootLineageId;
            }
            else if (budget.Scope != BudgetScopeEnum.Tenant)
            {
                Employee? employee = await _Database.Employees.ReadAsync(scopeId!, token).ConfigureAwait(false);
                if (employee == null || employee.TenantId == null || (!caller.IsAdmin && employee.TenantId != caller.TenantId)) throw new KeyNotFoundException("Employee not found: " + scopeId);
                if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired and does no work.", nameof(request));
                budget.TenantId = employee.TenantId;
            }

            if (loginId != null && await _Database.RuntimeLogins.ReadAsync(budget.TenantId, loginId, token).ConfigureAwait(false) == null) throw new KeyNotFoundException("Runtime login not found: " + loginId);
            return budget;
        }

        private static string Names<T>() where T : struct, Enum
        {
            return String.Join(", ", Enum.GetNames<T>());
        }
    }
}
