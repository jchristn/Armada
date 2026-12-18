namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reads of employee revisions. A revision is written with its employee, through <see cref="IEmployeeMethods"/>.
    /// </summary>
    public interface IEmployeeRevisionMethods
    {
        /// <summary>
        /// Read a revision by id.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Revision id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revision, or null.</returns>
        Task<EmployeeRevision?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a revision of an employee by number.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="number">Revision number.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revision, or null.</returns>
        Task<EmployeeRevision?> ReadByNumberAsync(string tenantId, string employeeId, int number, CancellationToken token = default);

        /// <summary>
        /// One page of an employee's revisions by number, in the query's direction: newest first unless it asks for
        /// CreatedAscending. CreatedAfter and CreatedBefore apply.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page with exact totals.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when query is null.</exception>
        Task<EnumerationResult<EmployeeRevision>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default);
    
        /// <summary>
        /// Store a revision that is not in use: a draft, or one under trial. It gets the employee's next number; the
        /// employee and its active revision do not change.
        /// </summary>
        /// <param name="revision">Revision, with its tenant, employee and state (Draft or Trial).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revision, numbered.</returns>
        Task<EmployeeRevision> CreateDraftAsync(EmployeeRevision revision, CancellationToken token = default);

        /// <summary>
        /// Set the state of a revision that is not in use: Trial, Draft or RolledBack. The active revision changes only
        /// through an update of its employee.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Revision id.</param>
        /// <param name="state">New state.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a revision that is not active was changed.</returns>
        Task<bool> SetDraftStateAsync(string tenantId, string id, EmployeeRevisionStateEnum state, CancellationToken token = default);
    }
}
