namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Release approvals (AG-8.11).
    /// </summary>
    public interface IReleaseApprovalMethods
    {
        /// <summary>
        /// Add an approval with its lines.
        /// </summary>
        /// <param name="approval">The approval.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored approval.</returns>
        Task<ReleaseApproval> CreateAsync(ReleaseApproval approval, CancellationToken token = default);

        /// <summary>
        /// Read an approval with its lines.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="id">The approval.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval, or null.</returns>
        Task<ReleaseApproval?> ReadAsync(string? tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Every approval of a release with its lines.
        /// </summary>
        /// <param name="releaseId">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals, newest first.</returns>
        Task<List<ReleaseApproval>> EnumerateByReleaseAsync(string releaseId, CancellationToken token = default);

        /// <summary>
        /// Write the answer, or the end, of an approval that is still open.
        /// </summary>
        /// <param name="approval">The approval with its new state.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when somebody answered it first.</returns>
        Task<bool> TryCloseAsync(ReleaseApproval approval, CancellationToken token = default);

        /// <summary>
        /// A page of approvals with their lines.
        /// </summary>
        /// <param name="query">Page and created range.</param>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="requestedByUserId">Only cards that ask this person, or null for all.</param>
        /// <param name="state">Only this state.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ReleaseApproval>> EnumerateAsync(EnumerationQuery query, string? tenantId, ReleaseApprovalStateEnum? state, string? requestedByUserId = null, CancellationToken token = default);
    }
}
