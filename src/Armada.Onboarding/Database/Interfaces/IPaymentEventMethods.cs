namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Processed payment provider events (webhook idempotency).
    /// </summary>
    public interface IPaymentEventMethods
    {
        /// <summary>
        /// Record an event id; false when it was already recorded.
        /// </summary>
        /// <param name="eventId">Provider event id.</param>
        /// <param name="kind">Event type.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when new.</returns>
        Task<bool> TryRecordAsync(string eventId, string kind, DateTime now, CancellationToken token = default);

        /// <summary>
        /// Forget an event (its processing failed, so a redelivery is processed).
        /// </summary>
        /// <param name="eventId">Provider event id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string eventId, CancellationToken token = default);
    }
}
