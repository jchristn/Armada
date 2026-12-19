namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for employees. Writes check the organization tree and number revisions in the same transaction,
    /// one writer per tenant at a time. Callers outside Core write through EmployeeService, which checks who may do what.
    /// There is no delete: an employee is retired, and a tenant's employees go when the tenant is purged.
    /// </summary>
    public interface IEmployeeMethods
    {
        /// <summary>
        /// Create an employee with its first revision.
        /// </summary>
        /// <param name="employee">Employee. TenantId is required.</param>
        /// <param name="revision">First revision. Its number and state are set here.</param>
        /// <param name="maxDepth">Most levels below a root, or null for no limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an argument or the tenant id is null.</exception>
        /// <exception cref="Armada.Core.Services.OrganizationTreeException">Thrown when the tree would break.</exception>
        /// <exception cref="Armada.Core.Services.DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        Task<Employee> CreateAsync(Employee employee, EmployeeRevision revision, int? maxDepth, CancellationToken token = default);

        /// <summary>
        /// Create an employee with its first revision and its authority, all or nothing.
        /// </summary>
        /// <param name="employee">Employee. TenantId is required.</param>
        /// <param name="revision">First revision. Its number and state are set here.</param>
        /// <param name="authority">Authority items of this employee.</param>
        /// <param name="maxDepth">Most levels below a root, or null for no limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when an argument or the tenant id is null.</exception>
        /// <exception cref="System.ArgumentException">Thrown when an item belongs to another employee.</exception>
        /// <exception cref="Armada.Core.Services.OrganizationTreeException">Thrown when the tree would break.</exception>
        /// <exception cref="Armada.Core.Services.DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        Task<Employee> CreateAsync(Employee employee, EmployeeRevision revision, IReadOnlyList<AuthorityItem> authority, int? maxDepth, CancellationToken token = default);

        /// <summary>
        /// Update an employee and, when its definition changed, add a revision that becomes the active one.
        /// </summary>
        /// <param name="employee">Employee, as read and then changed.</param>
        /// <param name="revision">The new revision, or null. Its number and state are set here. When it names a restored
        /// revision, the one it replaces becomes RolledBack and otherwise Superseded.</param>
        /// <param name="maxDepth">Most levels below a root, or null for no limit. Checked only when the manager changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the stored employee changed since this one was read, or is gone. Nothing was written then.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when employee or its tenant id is null.</exception>
        /// <exception cref="Armada.Core.Services.OrganizationTreeException">Thrown when the tree would break.</exception>
        /// <exception cref="Armada.Core.Services.DuplicateEntityException">Thrown when the name is taken in the tenant.</exception>
        Task<bool> UpdateAsync(Employee employee, EmployeeRevision? revision, int? maxDepth, CancellationToken token = default);

        /// <summary>
        /// Set or clear the policy for tools that need permission. The change number rises.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Employee.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the employee does not exist.</returns>
        /// <exception cref="ArgumentNullException">The tenant or the id is missing.</exception>
        Task<bool> UpdateCliPermissionPolicyAsync(string tenantId, string id, CliPermissionPolicyEnum? policy, CancellationToken token = default);

        /// <summary>
        /// Retire an employee and move its direct reports, in one transaction. With no successor they move to its manager.
        /// A successor that is itself a direct report takes the retiring employee's place.
        /// </summary>
        /// <param name="employee">Employee, as read.</param>
        /// <param name="successorId">Employee that takes over the direct reports, or null.</param>
        /// <param name="maxDepth">Most levels below a root, or null for no limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the stored employee changed since this one was read, or is gone. Nothing was written then.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when employee or its tenant id is null.</exception>
        /// <exception cref="Armada.Core.Services.OrganizationTreeException">Thrown when the tree would break, or a root has direct reports and no successor.</exception>
        Task<bool> RetireAsync(Employee employee, string? successorId, int? maxDepth, CancellationToken token = default);

        /// <summary>
        /// Read an employee by id, in any tenant.
        /// </summary>
        /// <param name="id">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        Task<Employee?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read an employee of a tenant by id.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        Task<Employee?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read an employee of a tenant by name.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="name">Employee name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        Task<Employee?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Every employee visible through a filter, by name.
        /// </summary>
        /// <param name="filter">Caller visibility.</param>
        /// <param name="criteria">Which employees, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employees.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when filter is null.</exception>
        Task<List<Employee>> EnumerateAsync(ScopedEnumerationFilter filter, EmployeeCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// One page of the employees visible through a filter, counted and cut in the database, by creation time in the
        /// query's direction. CreatedAfter and CreatedBefore apply.
        /// </summary>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="filter">Caller visibility.</param>
        /// <param name="criteria">Which employees, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page with exact totals.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when query or filter is null.</exception>
        Task<EnumerationResult<Employee>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, EmployeeCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// An employee and everyone below it, in no particular order, retired employees included.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Employee at the top.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employees. Empty when the tenant has no such employee.</returns>
        Task<List<Employee>> EnumerateSubtreeAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// An employee and everyone above it, in no particular order.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Employee at the bottom.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employees. Empty when the tenant has no such employee.</returns>
        Task<List<Employee>> EnumerateChainAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The names of several employees, for a page that shows who asked. One query for each 500.
        /// </summary>
        /// <param name="ids">Employee identifiers.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Names by identifier. An employee that does not exist is left out.</returns>
        /// <exception cref="ArgumentNullException">Thrown when ids is null.</exception>
        Task<Dictionary<string, string>> ReadNamesAsync(IReadOnlyCollection<string> ids, CancellationToken token = default);

        /// <summary>
        /// The prompt templates that employees name, retired ones left out.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Distinct template names.</returns>
        Task<List<string>> EnumerateTemplateNamesAsync(CancellationToken token = default);

        /// <summary>
        /// The employees of every tenant in numbers, for telemetry. It returns groups and never a row per employee.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The census.</returns>
        Task<EmployeeCensus> ReadCensusAsync(CancellationToken token = default);

        /// <summary>
        /// Employees of every tenant that name a template and whose current revision holds another text of it, or none.
        /// Retired employees are left out.
        /// </summary>
        /// <param name="templateName">Template name.</param>
        /// <param name="contentHash">Hash of the template's present text (<see cref="EmployeeDefinition.HashText"/>).</param>
        /// <param name="afterId">Continue after this employee id, or an empty string to begin.</param>
        /// <param name="limit">Ids to return at most.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Employee ids in order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the name or the hash is missing.</exception>
        Task<List<string>> EnumerateTemplateDriftAsync(string templateName, string contentHash, string afterId, int limit, CancellationToken token = default);
    }
}
