namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for scratch workspaces (AG-6.8).
    /// </summary>
    public interface IScratchWorkspaceMethods
    {
        /// <summary>
        /// Store a scratch workspace.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace.</returns>
        Task<ScratchWorkspace> CreateAsync(ScratchWorkspace workspace, CancellationToken token = default);

        /// <summary>
        /// Store a changed scratch workspace.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace.</returns>
        Task<ScratchWorkspace> UpdateAsync(ScratchWorkspace workspace, CancellationToken token = default);

        /// <summary>
        /// Read a scratch workspace by id, in a tenant, or in any tenant when the tenant is null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for any.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace, or null.</returns>
        Task<ScratchWorkspace?> ReadAsync(string? tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The scratch workspace a mission made, or null.
        /// </summary>
        /// <param name="missionId">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace, or null.</returns>
        Task<ScratchWorkspace?> ReadByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// An employee's persistent scratch workspace that is not cleaned, or null.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace, or null.</returns>
        Task<ScratchWorkspace?> ReadPersistentAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// Workspaces of a lineage that are not cleaned.
        /// </summary>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspaces.</returns>
        Task<List<ScratchWorkspace>> EnumerateOpenByLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// Workspaces that are not cleaned, oldest first, at most <paramref name="limit"/>.
        /// </summary>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspaces.</returns>
        Task<List<ScratchWorkspace>> EnumerateOpenAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Workspaces past their expiry that are not cleaned, oldest first, at most <paramref name="limit"/>.
        /// </summary>
        /// <param name="utcNow">Now.</param>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspaces.</returns>
        Task<List<ScratchWorkspace>> EnumerateExpiredAsync(DateTime utcNow, int limit, CancellationToken token = default);

        /// <summary>
        /// Bytes the tenant's workspaces that are not cleaned held when last measured.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bytes.</returns>
        Task<long> SumBytesAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// One page of scratch workspaces. Filters: Status, MissionId, Employee (an employee id), VoyageId, created dates.
        /// </summary>
        /// <param name="query">Query.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ScratchWorkspace>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default);
    }
}
