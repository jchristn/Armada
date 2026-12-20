namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Standing approvals of commands on hosts. Only StandingApprovalService writes them.
    /// </summary>
    public interface IStandingApprovalMethods
    {
        /// <summary>
        /// Every standing approval of a tenant, newest first, revoked ones included.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approvals.</returns>
        Task<List<StandingApproval>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// The standing approvals of a tenant that are on.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approvals that are on.</returns>
        Task<List<StandingApproval>> EnumerateActiveAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Read one.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approval, or null.</returns>
        Task<StandingApproval?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Store a new one.
        /// </summary>
        /// <param name="approval">Standing approval.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored standing approval.</returns>
        Task<StandingApproval> CreateAsync(StandingApproval approval, CancellationToken token = default);

        /// <summary>
        /// Revoke one that is on.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Identifier.</param>
        /// <param name="userId">Who revokes it, or null.</param>
        /// <param name="revokedUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was on and is now revoked.</returns>
        Task<bool> RevokeAsync(string tenantId, string id, string? userId, DateTime revokedUtc, CancellationToken token = default);

        /// <summary>
        /// Count one use.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Identifier.</param>
        /// <param name="usedUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkUsedAsync(string tenantId, string id, DateTime usedUtc, CancellationToken token = default);
    }
}
