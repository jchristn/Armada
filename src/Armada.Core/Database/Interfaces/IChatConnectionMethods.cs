namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for chat connections (AG-16.2) and the lease of the one Admiral that holds each.
    /// </summary>
    public interface IChatConnectionMethods
    {
        /// <summary>
        /// Store a connection.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        Task<ChatConnection> CreateAsync(ChatConnection connection, CancellationToken token = default);

        /// <summary>
        /// Read a connection.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection or null.</returns>
        Task<ChatConnection?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a connection by its name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection or null.</returns>
        Task<ChatConnection?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Store what a person changed: the name, the way of delivery, whether it is on, its ids and its secrets. What the Admiral
        /// that holds it reports is stored with <see cref="RecordStateAsync"/>.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        Task<ChatConnection> UpdateAsync(ChatConnection connection, CancellationToken token = default);

        /// <summary>
        /// Store what the Admiral that holds the connection found: its state, its last error and who it is at the provider. Nothing
        /// is stored when another Admiral holds it by now, or when a person changed it after this record was read: the ids in
        /// the record are then the old ones.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="owner">The Admiral that holds it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when another Admiral holds it or a person changed it since.</returns>
        Task<bool> RecordStateAsync(ChatConnection connection, string owner, CancellationToken token = default);

        /// <summary>
        /// Record that something arrived, and where the provider wants its answers.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="serviceUrl">Where Teams takes messages, or null to keep it.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task RecordEventAsync(string id, string? serviceUrl, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Take or renew the lease of a connection that is on. Only one Admiral holds it: the one that has it, until it runs out.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="owner">The Admiral that asks.</param>
        /// <param name="nowUtc">The time (UTC).</param>
        /// <param name="untilUtc">Until when it holds it (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it holds the connection.</returns>
        Task<bool> TryLeaseAsync(string id, string owner, DateTime nowUtc, DateTime untilUtc, CancellationToken token = default);

        /// <summary>
        /// Give up the lease.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="owner">The Admiral that held it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReleaseLeaseAsync(string id, string owner, CancellationToken token = default);

        /// <summary>
        /// Every connection that is on, in every tenant.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connections.</returns>
        Task<List<ChatConnection>> EnumerateEnabledAsync(CancellationToken token = default);

        /// <summary>
        /// One page of the connections of a tenant.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="provider">Service, or null for both.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ChatConnection>> EnumerateAsync(EnumerationQuery query, string? tenantId, ChatProviderEnum? provider, CancellationToken token = default);

        /// <summary>
        /// Count the connections of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Delete a connection with its links, linked accounts, threads, events and posts.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);
    }
}
