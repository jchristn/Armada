namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Propagations and their targets (AG-8.16).
    /// </summary>
    public interface IPropagationMethods
    {
        /// <summary>
        /// Store a propagation with its targets, unless its release already has one. True when it was stored.
        /// </summary>
        /// <param name="propagation">Propagation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<bool> TryCreateAsync(Propagation propagation, CancellationToken token = default);

        /// <summary>
        /// Store where a propagation stands.
        /// </summary>
        /// <param name="propagation">Propagation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(Propagation propagation, CancellationToken token = default);

        /// <summary>
        /// Store where a target stands.
        /// </summary>
        /// <param name="target">Target.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateTargetAsync(PropagationTarget target, CancellationToken token = default);

        /// <summary>
        /// A propagation with its targets, or null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<Propagation?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The propagation of a release with its targets, or null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<Propagation?> ReadByReleaseAsync(string tenantId, string releaseId, CancellationToken token = default);

        /// <summary>
        /// The open propagations with their targets, oldest first.
        /// </summary>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<Propagation>> ListOpenAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// The target whose update runs in a lineage, or null.
        /// </summary>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<PropagationTarget?> FindTargetByLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// One page of propagations, without their targets.
        /// </summary>
        /// <param name="query">Paging and filters.</param>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EnumerationResult<Propagation>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? releaseId, CancellationToken token = default);

        /// <summary>
        /// One page of the propagations that left a repository for a person, newest first, with their targets.
        /// </summary>
        /// <param name="query">Paging and the ids to leave out.</param>
        /// <param name="tenantId">Tenant, or null for all.</param>
        /// <param name="userId">Only those this user is accountable for, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Propagation>> EnumerateLeftForPersonAsync(EnumerationQuery query, string? tenantId, string? userId, CancellationToken token = default);
    }
}
