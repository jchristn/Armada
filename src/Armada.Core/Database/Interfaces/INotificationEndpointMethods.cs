namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Notification endpoints and the events each one wants (AG-5.11).
    /// </summary>
    public interface INotificationEndpointMethods
    {
        /// <summary>
        /// Store a new endpoint with its events.
        /// </summary>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when endpoint is null.</exception>
        /// <exception cref="Armada.Core.Services.DuplicateEntityException">The tenant has an endpoint of that name.</exception>
        Task<NotificationEndpoint> CreateAsync(NotificationEndpoint endpoint, CancellationToken token = default);

        /// <summary>
        /// Read an endpoint of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for any.</param>
        /// <param name="id">Endpoint id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint, or null.</returns>
        Task<NotificationEndpoint?> ReadAsync(string? tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Store an endpoint's changes and its events.
        /// </summary>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoint.</returns>
        /// <exception cref="ArgumentNullException">Thrown when endpoint is null.</exception>
        /// <exception cref="Armada.Core.Services.DuplicateEntityException">The tenant has another endpoint of that name.</exception>
        Task<NotificationEndpoint> UpdateAsync(NotificationEndpoint endpoint, CancellationToken token = default);

        /// <summary>
        /// Delete an endpoint, its events and its deliveries.
        /// </summary>
        /// <param name="id">Endpoint id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        Task<bool> DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of a tenant's endpoints, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<NotificationEndpoint>> EnumerateAsync(string? tenantId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// The active endpoints of a tenant that want an event, by name or by "*".
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="eventName">Event name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The endpoints.</returns>
        Task<List<NotificationEndpoint>> EnumerateSubscribedAsync(string tenantId, string eventName, CancellationToken token = default);
    }
}
