namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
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
    }
}
