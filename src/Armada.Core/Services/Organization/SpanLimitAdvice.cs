namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Advice of kind <see cref="OrganizationAdviceKindEnum.AtSpanLimit"/>: managers with as many active direct reports as
    /// the Span guard allows, so a hire or a move under them would be refused. Reads the guard from the settings on each
    /// call; with the guard off there is no such advice.
    /// </summary>
    public sealed class SpanLimitAdvice : IOrganizationAdviceSource
    {
        private readonly ArmadaSettings _Settings;
        private readonly GuardPolicy? _Policy;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">The Admiral's settings, whose <see cref="GuardSettings.Span"/> is the limit.</param>
        /// <param name="policy">The limits that people set over it, or null for the Admiral's alone.</param>
        /// <exception cref="ArgumentNullException">Thrown when settings is null.</exception>
        public SpanLimitAdvice(ArmadaSettings settings, GuardPolicy? policy = null)
        {
            _Policy = policy;
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Register a span source over the given settings with an advice service.
        /// </summary>
        /// <param name="advice">Advice service.</param>
        /// <param name="settings">The Admiral's settings.</param>
        /// <returns>The advice service.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static OrganizationAdviceService Registered(OrganizationAdviceService advice, ArmadaSettings settings)
        {
            ArgumentNullException.ThrowIfNull(advice);
            advice.Register(new SpanLimitAdvice(settings));
            return advice;
        }

        /// <summary>
        /// One piece of advice for each manager at its span limit.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employees">Employees the caller may see that are not retired.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Advice.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public async Task<List<OrganizationAdvice>> ReadAsync(string tenantId, IReadOnlyList<Employee> employees, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employees);
            return (await ReadAtLimitAsync(tenantId, employees, token).ConfigureAwait(false)).Select(m => new OrganizationAdvice
            {
                Kind = OrganizationAdviceKindEnum.AtSpanLimit,
                EmployeeId = m.Manager.Id,
                EmployeeName = m.Manager.Name,
                Message = m.Manager.Name + " has " + m.Reports + " direct reports and the span limit is " + m.Limit + "; a hire or a move under it is refused.",
                Suggestion = "Move some reports under a new manager (armada employee move), or raise Guards.Span in the settings."
            }).ToList();
        }

        internal async Task<List<ManagerAtLimit>> ReadAtLimitAsync(string tenantId, IReadOnlyList<Employee> employees, CancellationToken token)
        {
            List<ManagerAtLimit> managers = new List<ManagerAtLimit>();
            List<Employee> active = employees.Where(e => e.Status != EmployeeStatusEnum.Retired).ToList();
            Dictionary<string, int> reports = active.Where(e => !String.IsNullOrEmpty(e.ParentEmployeeId))
                .GroupBy(e => e.ParentEmployeeId!, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
            foreach (Employee manager in active)
            {
                if (!reports.TryGetValue(manager.Id, out int count)) continue;
                GuardLimitSettings span = _Policy == null ? _Settings.Guards.Span : (await _Policy.EffectiveAsync(tenantId, manager.Id, null, token).ConfigureAwait(false)).Span;
                if (!span.Enabled || count < span.Limit) continue;
                managers.Add(new ManagerAtLimit(manager, count, (int)span.Limit));
            }

            return managers;
        }
    }
}
