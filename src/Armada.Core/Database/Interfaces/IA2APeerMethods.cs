namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for peers (AG-4.12) and the tasks they send.
    /// </summary>
    public interface IA2APeerMethods
    {
        /// <summary>
        /// Store a peer with its scopes.
        /// </summary>
        /// <param name="peer">Peer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer.</returns>
        Task<A2APeer> CreateAsync(A2APeer peer, CancellationToken token = default);

        /// <summary>
        /// Read a peer with its scopes.
        /// </summary>
        /// <param name="id">Peer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer or null.</returns>
        Task<A2APeer?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read the peer whose credential is this vault secret.
        /// </summary>
        /// <param name="secretId">ID of the PeerCredential secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer or null.</returns>
        Task<A2APeer?> ReadBySecretIdAsync(string secretId, CancellationToken token = default);

        /// <summary>
        /// Change a peer: its name, description, state, rates and scopes.
        /// </summary>
        /// <param name="peer">Peer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer.</returns>
        Task<A2APeer> UpdateAsync(A2APeer peer, CancellationToken token = default);

        /// <summary>
        /// Record that a peer called.
        /// </summary>
        /// <param name="id">Peer id.</param>
        /// <param name="whenUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task TouchAsync(string id, DateTime whenUtc, CancellationToken token = default);

        /// <summary>
        /// One page of a tenant's peers.
        /// </summary>
        /// <param name="query">Paging and order.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="state">Only this state; null lists every state but Removed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<A2APeer>> EnumeratePageAsync(EnumerationQuery query, string tenantId, A2APeerStateEnum? state, CancellationToken token = default);

        /// <summary>
        /// Peers of a tenant that are not removed.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountLiveAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Record the peer an agent task came from.
        /// </summary>
        /// <param name="taskId">Agent task id.</param>
        /// <param name="peerId">Peer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task SetTaskPeerAsync(string taskId, string peerId, CancellationToken token = default);

        /// <summary>
        /// Tasks a peer sent since a time.
        /// </summary>
        /// <param name="peerId">Peer id.</param>
        /// <param name="sinceUtc">Since.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountTasksSinceAsync(string peerId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Tasks of a peer that have not ended.
        /// </summary>
        /// <param name="peerId">Peer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountOpenTasksAsync(string peerId, CancellationToken token = default);

        /// <summary>
        /// Tasks all peers of a tenant sent since a time.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="sinceUtc">Since.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountTenantTasksSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default);
    }
}
