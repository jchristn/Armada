namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The delivery log of notification endpoints (AG-5.11).
    /// </summary>
    public interface INotificationDeliveryMethods
    {
        /// <summary>
        /// Store a delivery unless one with the same endpoint and dedupe key is there.
        /// </summary>
        /// <param name="delivery">Delivery.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the occurrence was stored for that endpoint before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when delivery is null.</exception>
        Task<bool> TryCreateAsync(NotificationDelivery delivery, CancellationToken token = default);

        /// <summary>
        /// Read a delivery.
        /// </summary>
        /// <param name="id">Delivery id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The delivery, or null.</returns>
        Task<NotificationDelivery?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Store the result of an attempt: state, attempts, next attempt, status and error.
        /// </summary>
        /// <param name="delivery">Delivery.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when delivery is null.</exception>
        Task UpdateAsync(NotificationDelivery delivery, CancellationToken token = default);

        /// <summary>
        /// Pending deliveries whose attempt is due, oldest first.
        /// </summary>
        /// <param name="nowUtc">Now, UTC.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The deliveries.</returns>
        Task<List<NotificationDelivery>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// One page of an endpoint's deliveries, newest first.
        /// </summary>
        /// <param name="endpointId">Endpoint id.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<NotificationDelivery>> EnumerateAsync(string endpointId, NotificationDeliveryQuery query, CancellationToken token = default);

        /// <summary>
        /// When the same event about the same subject last went to an endpoint, delivered or under way, UTC.
        /// </summary>
        /// <param name="endpointId">Endpoint id.</param>
        /// <param name="eventName">Event name.</param>
        /// <param name="subjectId">Subject id, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The time, or null.</returns>
        Task<DateTime?> LastSentUtcAsync(string endpointId, string eventName, string? subjectId, CancellationToken token = default);

        /// <summary>
        /// Remove the deliveries of endpoints that are gone, and finished deliveries made before a time.
        /// </summary>
        /// <param name="beforeUtc">Time, UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were removed.</returns>
        Task<int> DeleteFinishedBeforeAsync(DateTime beforeUtc, CancellationToken token = default);
    }
}
