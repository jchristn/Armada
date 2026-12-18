namespace Armada.Core.Services.Organization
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

    /// <summary>
    /// Organization advice (AG-3.15): employees with no work in thirty days, two employees with the same definition, employees
    /// no captain may serve, and what the registered <see cref="IOrganizationAdviceSource"/>s add (managers at their span
    /// limit, cards that fail the lint). Advice is a suggestion and changes nothing. Thread safe once configured.
    /// </summary>
    public sealed class OrganizationAdviceService
    {
        #region Public-Members

        /// <summary>
        /// Days without work after which an employee is idle.
        /// </summary>
        public const int IdleDays = 30;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly List<IOrganizationAdviceSource> _Sources = new List<IOrganizationAdviceSource>();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public OrganizationAdviceService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a source of advice. Call it while the server starts.
        /// </summary>
        /// <param name="source">Source.</param>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public void Register(IOrganizationAdviceSource source)
        {
            ArgumentNullException.ThrowIfNull(source);
            lock (_Sources) _Sources.Add(source);
        }

        /// <summary>
        /// One page of the advice about the employees the caller may see. A run of an employee sees advice about its own
        /// subtree.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, by kind and then by employee name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee of the filter is not one the caller may see.</exception>
        public async Task<EnumerationResult<OrganizationAdvice>> ReadAsync(AuthContext caller, OrganizationAdviceQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            List<Employee> employees = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForEmployees(caller), new EmployeeCriteria { ExcludeRetired = true }, token).ConfigureAwait(false))
                .Where(e => String.Equals(e.TenantId, tenantId, StringComparison.Ordinal) && e.Status != EmployeeStatusEnum.Retired).ToList();
            string? top = !String.IsNullOrWhiteSpace(query.EmployeeId) ? query.EmployeeId!.Trim() : CallerKinds.IsRun(caller) ? caller.EmployeeId : null;
            if (top != null)
            {
                if (!employees.Any(e => e.Id == top)) throw new KeyNotFoundException("Employee not found: " + top + ". List the employees to see their names and ids.");
                HashSet<string> below = new HashSet<string>((await _Database.Employees.EnumerateSubtreeAsync(tenantId, top, token).ConfigureAwait(false)).Select(e => e.Id), StringComparer.Ordinal);
                employees = employees.Where(e => below.Contains(e.Id)).ToList();
            }

            List<OrganizationAdvice> advice = new List<OrganizationAdvice>();
            if (employees.Count > 0)
            {
                if (query.Kind == null || query.Kind == OrganizationAdviceKindEnum.Idle) advice.AddRange(await IdleAsync(tenantId, employees, token).ConfigureAwait(false));
                if (query.Kind == null || query.Kind == OrganizationAdviceKindEnum.DuplicateDefinition) advice.AddRange(await DuplicatesAsync(tenantId, employees, token).ConfigureAwait(false));
                if (query.Kind == null || query.Kind == OrganizationAdviceKindEnum.NoCaptain) advice.AddRange(NoCaptain(employees, await _Database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false)));
                List<IOrganizationAdviceSource> sources;
                lock (_Sources) sources = _Sources.ToList();
                HashSet<string> ids = new HashSet<string>(employees.Select(e => e.Id), StringComparer.Ordinal);
                foreach (IOrganizationAdviceSource source in sources)
                    advice.AddRange((await source.ReadAsync(tenantId, employees, token).ConfigureAwait(false)).Where(a => ids.Contains(a.EmployeeId) && (query.Kind == null || a.Kind == query.Kind)));
            }

            List<OrganizationAdvice> ordered = advice.OrderBy(a => a.Kind).ThenBy(a => a.EmployeeName, StringComparer.OrdinalIgnoreCase).ThenBy(a => a.RelatedEmployeeName, StringComparer.OrdinalIgnoreCase).ToList();
            return EnumerationResult<OrganizationAdvice>.Page(query, ordered);
        }

        /// <summary>
        /// Whether some captain may serve an employee: one allowed one of its duties that its captain priorities accept, or its
        /// default captain.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="captains">Captains of its tenant.</param>
        /// <returns>True when one may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool CanBeServed(Employee employee, IReadOnlyList<Captain> captains)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(captains);
            List<DutyEnum> duties = employee.Duties.Count > 0 ? employee.Duties : new List<DutyEnum> { DutyEnum.General };
            List<Captain> allowed = captains.Where(c => duties.Any(d => DutyResolver.Allows(c, d))).ToList();
            if (allowed.Count == 0) return false;
            if (employee.DefaultCaptainId != null && allowed.Any(c => c.Id == employee.DefaultCaptainId)) return true;
            if (EmployeeCaptainPrioritySelector.AllowsGeneralFallback(employee)) return true;
            return employee.CaptainPriorities.Any(p => allowed.Any(c => EmployeeCaptainPrioritySelector.Matches(p, c)));
        }

        #endregion

        #region Private-Methods

        private async Task<List<OrganizationAdvice>> IdleAsync(string tenantId, List<Employee> employees, CancellationToken token)
        {
            DateTime since = DateTime.UtcNow.AddDays(-IdleDays);
            Dictionary<string, DateTime> last = await _Database.Organization.ReadLastWorkAsync(tenantId, since, token).ConfigureAwait(false);
            return employees.Where(e => !e.IsBuiltIn && e.CreatedUtc < since && !last.ContainsKey(e.Id)).Select(e => new OrganizationAdvice
            {
                Kind = OrganizationAdviceKindEnum.Idle,
                EmployeeId = e.Id,
                EmployeeName = e.Name,
                Message = e.Name + " had no work in the last " + IdleDays + " days.",
                Suggestion = "Give it work, put its duties in a pipeline, or retire it."
            }).ToList();
        }

        private async Task<List<OrganizationAdvice>> DuplicatesAsync(string tenantId, List<Employee> employees, CancellationToken token)
        {
            Dictionary<string, string> hashes = await _Database.Organization.ReadContentHashesAsync(tenantId, token).ConfigureAwait(false);
            List<OrganizationAdvice> advice = new List<OrganizationAdvice>();
            foreach (IGrouping<string, Employee> same in employees.Where(e => hashes.ContainsKey(e.Id)).GroupBy(e => hashes[e.Id]).Where(g => g.Count() > 1))
            {
                List<Employee> group = same.OrderBy(e => e.CreatedUtc).ThenBy(e => e.Id, StringComparer.Ordinal).ToList();
                foreach (Employee copy in group.Skip(1))
                {
                    advice.Add(new OrganizationAdvice
                    {
                        Kind = OrganizationAdviceKindEnum.DuplicateDefinition,
                        EmployeeId = copy.Id,
                        EmployeeName = copy.Name,
                        RelatedEmployeeId = group[0].Id,
                        RelatedEmployeeName = group[0].Name,
                        Message = copy.Name + " has the same definition as " + group[0].Name + ": duties, instructions and routing.",
                        Suggestion = "Give the work of one to the other and retire it, or change what makes it different."
                    });
                }
            }

            return advice;
        }

        private static List<OrganizationAdvice> NoCaptain(List<Employee> employees, List<Captain> captains)
        {
            return employees.Where(e => !CanBeServed(e, captains)).Select(e => new OrganizationAdvice
            {
                Kind = OrganizationAdviceKindEnum.NoCaptain,
                EmployeeId = e.Id,
                EmployeeName = e.Name,
                Message = "No captain may run the work of " + e.Name + ": none is allowed its duties (" + String.Join(", ", e.Duties) + ")"
                    + (e.CaptainPriorities.Count > 0 ? " and matches its captain priorities." : "."),
                Suggestion = "Add a captain allowed one of its duties, allow the duty on a captain, or change its captain priorities."
            }).ToList();
        }

        #endregion
    }
}
