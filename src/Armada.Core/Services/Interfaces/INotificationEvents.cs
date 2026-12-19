namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Raises a notification event (AG-5.11): every active endpoint of the tenant that wants it, at or under its severity, gets
    /// one signed delivery, logged and retried. The wake scheduler (wake.attention), hiring and retunes (hire.applied,
    /// retune.applied, trial.rolled_back), releases and the vault raise their events here.
    /// </summary>
    public interface INotificationEvents
    {
        /// <summary>
        /// Raise an event. A second raise with the same dedupe key reaches no endpoint again.
        /// </summary>
        /// <param name="occurrence">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many deliveries were queued.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when occurrence is null.</exception>
        /// <exception cref="System.ArgumentException">Thrown when the event is not in the catalog.</exception>
        Task<int> RaiseAsync(NotificationOccurrence occurrence, CancellationToken token = default);
    }
}
