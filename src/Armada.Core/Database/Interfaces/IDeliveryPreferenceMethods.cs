namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The delivery preferences and quiet hours of people (AG-5.12).
    /// </summary>
    public interface IDeliveryPreferenceMethods
    {
        /// <summary>
        /// What a person chose: the tiers and kinds they set and their quiet hours. Tiers they did not set are absent.
        /// </summary>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The choices.</returns>
        Task<DeliveryPreferences> ReadAsync(string userId, CancellationToken token = default);

        /// <summary>
        /// Replace a person's choices.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="preferences">Choices: the tiers and kinds set, and the quiet hours or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        Task ReplaceAsync(string tenantId, DeliveryPreferences preferences, CancellationToken token = default);
    }
}
