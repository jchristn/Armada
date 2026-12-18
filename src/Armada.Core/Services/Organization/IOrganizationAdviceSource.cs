namespace Armada.Core.Services.Organization
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Adds advice about the employees of a tenant beside what <see cref="OrganizationAdviceService"/> finds itself, such as
    /// managers at their span limit or Agent Cards that fail the lint.
    /// </summary>
    public interface IOrganizationAdviceSource
    {
        /// <summary>
        /// Advice about some of the employees.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employees">Employees the caller may see that are not retired.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Advice, each about one of the employees given.</returns>
        Task<List<OrganizationAdvice>> ReadAsync(string tenantId, IReadOnlyList<Employee> employees, CancellationToken token = default);
    }
}
