namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for stored employee templates. The built-in ones are not stored.
    /// </summary>
    public interface IEmployeeTemplateMethods
    {
        /// <summary>
        /// Store a template.
        /// </summary>
        /// <param name="template">Template, with its tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template.</returns>
        Task<EmployeeTemplate> CreateAsync(EmployeeTemplate template, CancellationToken token = default);

        /// <summary>
        /// Read a template of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Template id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template, or null.</returns>
        Task<EmployeeTemplate?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a template of a tenant by name.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="name">Template name, in any case.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The template, or null.</returns>
        Task<EmployeeTemplate?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Read a page of a tenant's templates.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="offset">Rows to skip.</param>
        /// <param name="limit">Rows to read.</param>
        /// <param name="source">Only this source, or null.</param>
        /// <param name="newestFirst">Order by creation, newest first, or oldest first.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rows.</returns>
        Task<List<EmployeeTemplate>> EnumerateAsync(string tenantId, int offset, int limit, EmployeeTemplateSourceEnum? source, bool newestFirst, CancellationToken token = default);

        /// <summary>
        /// Count a tenant's templates.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="source">Only this source, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountAsync(string tenantId, EmployeeTemplateSourceEnum? source, CancellationToken token = default);

        /// <summary>
        /// The library names a tenant has added.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The names.</returns>
        Task<HashSet<string>> ReadLibraryNamesAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Store the changed fields of a template.
        /// </summary>
        /// <param name="template">Template.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was found.</returns>
        Task<bool> UpdateAsync(EmployeeTemplate template, CancellationToken token = default);

        /// <summary>
        /// Delete a template. Employees hired from it keep what they were given.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Template id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was found.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Count the employees an employee created since a moment, retired ones included.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">The employee that hired.</param>
        /// <param name="sinceUtc">Start of the window.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountHiresSinceAsync(string tenantId, string employeeId, DateTime sinceUtc, CancellationToken token = default);
    }
}
