namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Answers questions about the organization tree: the trees of a tenant, a subtree, an employee's managers, its root and
    /// the lowest common manager of two employees. Methods that take a caller show only what the caller may see. The others
    /// take a tenant id and serve the server's own decisions. Thread-safe once configured.
    /// </summary>
    public class OrganizationTreeService
    {
        #region Public-Members

        /// <summary>
        /// Trees in a page when the caller names no size. A new tenant has one root for each built-in employee, so the usual
        /// ten would cut the first answer short.
        /// </summary>
        public const int DefaultPageSize = 100;

        /// <summary>
        /// Most levels below a root employee, or null for no limit. The default is 5 and the minimum is 1. A tree that is
        /// already deeper stays as it is.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is below 1.</exception>
        public int? MaxDepth
        {
            get => _MaxDepth;
            set => _MaxDepth = value is null or >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(MaxDepth), value, "MaxDepth must be 1 or more.");
        }

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private int? _MaxDepth = 5;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public OrganizationTreeService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the trees the caller may see, by the name of the root. An employee whose manager the caller may not
        /// see stands at the top of a tree of its own.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="query">Page number and page size, counted in trees. Null is the first page of <see cref="DefaultPageSize"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, each tree complete.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a manager has more reports than one answer may hold, which only retired employees can cause.</exception>
        public Task<EnumerationResult<OrganizationTreeNode>> ReadTreesAsync(AuthContext caller, bool includeRetired = false, EnumerationQuery? query = null, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            return ReadTreesAsync(ScopedEnumerationFilter.ForEmployees(caller), includeRetired, query, token);
        }

        /// <summary>
        /// One page of the trees of a tenant, by the name of the root.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="query">Page number and page size, counted in trees. Null is the first page of <see cref="DefaultPageSize"/>.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, each tree complete.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a manager has more reports than one answer may hold, which only retired employees can cause.</exception>
        public Task<EnumerationResult<OrganizationTreeNode>> ReadTreesAsync(string tenantId, bool includeRetired = false, EnumerationQuery? query = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return ReadTreesAsync(ScopedEnumerationFilter.ForTenant(tenantId), includeRetired, query, token);
        }

        /// <summary>
        /// An employee with everyone below it that the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee at the top.</param>
        /// <param name="includeRetired">Whether retired employees below it are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The subtree, or null when the caller sees no such employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a manager has more reports than one answer may hold, which only retired employees can cause.</exception>
        public async Task<OrganizationTreeNode?> ReadSubtreeAsync(AuthContext caller, string employeeId, bool includeRetired = false, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (String.IsNullOrEmpty(employeeId)) return null;
            Employee? top = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            if (top == null || !ScopedVisibility.CanView(caller, top.Scope, top.TenantId, top.UserId)) return null;
            List<Employee> employees = await _Database.Employees.EnumerateSubtreeAsync(top.TenantId!, employeeId, token).ConfigureAwait(false);
            return Subtree(employees.Where(e => ScopedVisibility.CanView(caller, e.Scope, e.TenantId, e.UserId)), employeeId, includeRetired);
        }

        /// <summary>
        /// An employee with everyone below it.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee at the top.</param>
        /// <param name="includeRetired">Whether retired employees below it are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The subtree, or null when the tenant has no such employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null or empty.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when a manager has more reports than one answer may hold, which only retired employees can cause.</exception>
        public async Task<OrganizationTreeNode?> ReadSubtreeAsync(string tenantId, string employeeId, bool includeRetired = false, CancellationToken token = default)
        {
            return Subtree(await _Database.Employees.EnumerateSubtreeAsync(tenantId, employeeId, token).ConfigureAwait(false), employeeId, includeRetired);
        }

        /// <summary>
        /// The managers above an employee, its own manager first and the root last.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The managers. Empty for a root and for an employee the tenant does not have.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null or empty.</exception>
        public async Task<List<Employee>> ReadAncestorsAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            List<Employee> chain = await ReadChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            return chain.Skip(1).ToList();
        }

        /// <summary>
        /// The root of the tree an employee stands in, which is the employee itself when it has no manager.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The root, or null when the tenant has no such employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null or empty.</exception>
        public async Task<Employee?> ReadRootAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            List<Employee> chain = await ReadChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            return chain.LastOrDefault();
        }

        /// <summary>
        /// The lowest employee that manages both employees, directly or through others. Neither of the two is the answer: for
        /// a manager and someone below it, the answer is above that manager, because nobody decides its own dispute.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="firstEmployeeId">One employee.</param>
        /// <param name="secondEmployeeId">The other employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manager, or null when no employee manages both, in which case a person decides.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an id is null or empty.</exception>
        public async Task<Employee?> ReadLowestCommonManagerAsync(string tenantId, string firstEmployeeId, string secondEmployeeId, CancellationToken token = default)
        {
            List<Employee> first = await ReadAncestorsAsync(tenantId, firstEmployeeId, token).ConfigureAwait(false);
            List<Employee> second = await ReadAncestorsAsync(tenantId, secondEmployeeId, token).ConfigureAwait(false);
            HashSet<string> managers = second.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
            return first.FirstOrDefault(e => managers.Contains(e.Id));
        }

        #endregion

        #region Private-Methods

        private async Task<EnumerationResult<OrganizationTreeNode>> ReadTreesAsync(ScopedEnumerationFilter filter, bool includeRetired, EnumerationQuery? query, CancellationToken token)
        {
            EmployeeCriteria criteria = new EmployeeCriteria { ExcludeRetired = !includeRetired };
            List<Employee> employees = await _Database.Employees.EnumerateAsync(filter, criteria, token).ConfigureAwait(false);
            HashSet<string> present = employees.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
            ILookup<string, Employee> reports = ByManager(employees);
            HashSet<string> placed = new HashSet<string>(StringComparer.Ordinal);
            List<OrganizationTreeNode> trees = employees
                .Where(e => e.ParentEmployeeId == null || !present.Contains(e.ParentEmployeeId))
                .Select(e => Build(e, 0, reports, placed)).ToList();

            // A cycle written by hand has no root. Its employees are shown all the same.
            foreach (Employee employee in employees)
            {
                if (!placed.Contains(employee.Id)) trees.Add(Build(employee, 0, reports, placed));
            }

            query ??= new EnumerationQuery { MaxResults = DefaultPageSize };
            query.BindTo(includeRetired);
            return EnumerationResult<OrganizationTreeNode>.Page(query, trees);
        }

        private static OrganizationTreeNode? Subtree(IEnumerable<Employee> employees, string topId, bool includeRetired)
        {
            List<Employee> shown = employees.Where(e => includeRetired || e.Status != Armada.Core.Enums.EmployeeStatusEnum.Retired || String.Equals(e.Id, topId, StringComparison.Ordinal)).ToList();
            Employee? top = shown.FirstOrDefault(e => String.Equals(e.Id, topId, StringComparison.Ordinal));
            return top == null ? null : Build(top, 0, ByManager(shown), new HashSet<string>(StringComparer.Ordinal));
        }

        private static ILookup<string, Employee> ByManager(IEnumerable<Employee> employees)
        {
            return employees.Where(e => e.ParentEmployeeId != null)
                .OrderBy(e => e.Name, StringComparer.Ordinal).ThenBy(e => e.Id, StringComparer.Ordinal)
                .ToLookup(e => e.ParentEmployeeId!, StringComparer.Ordinal);
        }

        private static OrganizationTreeNode Build(Employee employee, int depth, ILookup<string, Employee> reports, HashSet<string> placed)
        {
            placed.Add(employee.Id);
            OrganizationTreeNode node = new OrganizationTreeNode(employee, depth);
            foreach (Employee report in reports[employee.Id])
            {
                if (!placed.Contains(report.Id)) node.Reports.Add(Build(report, depth + 1, reports, placed));
            }

            // Retired employees do not count when someone is hired, so a read that shows them can pass the limit.
            CollectionLimits.Require(node.Reports, nameof(OrganizationTreeNode.Reports), CollectionLimits.MaxDirectReports);

            return node;
        }

        // The employee first, then each manager in turn up to the root.
        private async Task<List<Employee>> ReadChainAsync(string tenantId, string employeeId, CancellationToken token)
        {
            List<Employee> employees = await _Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = employees.ToDictionary(e => e.Id, StringComparer.Ordinal);
            List<Employee> chain = new List<Employee>();
            string? next = employeeId;
            while (next != null && byId.Remove(next, out Employee? employee))
            {
                chain.Add(employee);
                next = employee.ParentEmployeeId;
            }

            return chain;
        }

        #endregion
    }
}
