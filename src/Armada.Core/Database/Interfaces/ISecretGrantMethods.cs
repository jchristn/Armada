namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Secret grants (AG-8.4).
    /// </summary>
    public interface ISecretGrantMethods
    {
        /// <summary>
        /// Store a grant with its scopes.
        /// </summary>
        /// <param name="grant">Grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant.</returns>
        Task<SecretGrant> CreateAsync(SecretGrant grant, CancellationToken token = default);

        /// <summary>
        /// Read a grant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Grant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant, or null.</returns>
        Task<SecretGrant?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The grants that were not revoked and belong to an employee, its tool servers included.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grants, oldest first.</returns>
        Task<List<SecretGrant>> ListByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The grants that were not revoked and belong to a workflow profile.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="workflowProfileId">Workflow profile.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grants, oldest first.</returns>
        Task<List<SecretGrant>> ListByWorkflowProfileAsync(string tenantId, string workflowProfileId, CancellationToken token = default);

        /// <summary>
        /// Every grant that was not revoked, for the containment checks.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grants.</returns>
        Task<List<SecretGrant>> ListOpenAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// One page of grants.
        /// </summary>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<SecretGrant>> EnumerateAsync(SecretGrantQuery query, CancellationToken token = default);

        /// <summary>
        /// Revoke a grant. One that was revoked before is kept as it is.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Grant id.</param>
        /// <param name="userId">The person who revokes it, or null.</param>
        /// <param name="employeeId">The manager who revokes it, or null.</param>
        /// <param name="nowUtc">When, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was in force until now.</returns>
        Task<bool> RevokeAsync(string tenantId, string id, string? userId, string? employeeId, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Record when a grant last gave a value.
        /// </summary>
        /// <param name="id">Grant id.</param>
        /// <param name="nowUtc">When, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task TouchAsync(string id, DateTime nowUtc, CancellationToken token = default);
    }
}
