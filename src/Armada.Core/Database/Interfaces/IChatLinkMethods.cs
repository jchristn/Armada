namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for channel links (AG-16.3).
    /// </summary>
    public interface IChatLinkMethods
    {
        /// <summary>
        /// Store a link.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link.</returns>
        Task<ChatLink> CreateAsync(ChatLink link, CancellationToken token = default);

        /// <summary>
        /// Read a link.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link or null.</returns>
        Task<ChatLink?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The links of a channel.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The links, oldest first.</returns>
        Task<List<ChatLink>> EnumerateByChannelAsync(string connectionId, string channelId, CancellationToken token = default);

        /// <summary>
        /// Store the settings of a link. Its connection, channel and kind stay.
        /// </summary>
        /// <param name="link">Link.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The link.</returns>
        Task<ChatLink> UpdateAsync(ChatLink link, CancellationToken token = default);

        /// <summary>
        /// One page of the links of a tenant.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="connectionId">Connection, or null for all.</param>
        /// <param name="employeeId">Employee, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ChatLink>> EnumerateAsync(EnumerationQuery query, string? tenantId, string? connectionId, string? employeeId, CancellationToken token = default);

        /// <summary>
        /// Count the links of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Delete a link and the threads that belong to it. The conversations stay.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);
    }
}
