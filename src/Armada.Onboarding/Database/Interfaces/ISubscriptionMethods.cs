namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Subscriptions.
    /// </summary>
    public interface ISubscriptionMethods
    {
        /// <summary>
        /// Insert a subscription.
        /// </summary>
        /// <param name="subscription">Subscription.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The subscription.</returns>
        Task<Subscription> CreateAsync(Subscription subscription, CancellationToken token = default);

        /// <summary>
        /// Read an account's subscription.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription or null.</returns>
        Task<Subscription?> ReadByAccountAsync(string accountId, CancellationToken token = default);

        /// <summary>
        /// Read by provider subscription id.
        /// </summary>
        /// <param name="providerSubscriptionId">Provider subscription id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription or null.</returns>
        Task<Subscription?> ReadByProviderSubscriptionAsync(string providerSubscriptionId, CancellationToken token = default);

        /// <summary>
        /// Read by provider customer id.
        /// </summary>
        /// <param name="providerCustomerId">Provider customer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription or null.</returns>
        Task<Subscription?> ReadByCustomerAsync(string providerCustomerId, CancellationToken token = default);

        /// <summary>
        /// Update a subscription.
        /// </summary>
        /// <param name="subscription">Subscription.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The subscription.</returns>
        Task<Subscription> UpdateAsync(Subscription subscription, CancellationToken token = default);

        /// <summary>
        /// Every subscription.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscriptions.</returns>
        Task<List<Subscription>> ListAsync(CancellationToken token = default);

        /// <summary>
        /// Billing details stored with the subscription.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Details (empty when none).</returns>
        Task<BillingDetails> ReadBillingDetailsAsync(string accountId, CancellationToken token = default);

        /// <summary>
        /// Store billing details.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="details">Details.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateBillingDetailsAsync(string accountId, BillingDetails details, CancellationToken token = default);
    }
}
