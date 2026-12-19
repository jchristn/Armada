namespace Armada.Onboarding.Payments
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Payment provider (Stripe in production). Card numbers never reach the service: cards are added in the
    /// provider's hosted fields with a SetupIntent. Calls throw <see cref="PaymentProviderException"/>.
    /// </summary>
    public interface IPaymentProvider
    {
        /// <summary>
        /// Whether billing is enabled.
        /// </summary>
        bool Enabled { get; }

        /// <summary>
        /// Publishable key for the portal.
        /// </summary>
        string? PublishableKey { get; }

        /// <summary>
        /// Create a customer.
        /// </summary>
        /// <param name="email">Billing email.</param>
        /// <param name="name">Name (tenant).</param>
        /// <param name="accountId">Account id, stored as metadata.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Customer id.</returns>
        Task<string> CreateCustomerAsync(string email, string name, string accountId, CancellationToken token = default);

        /// <summary>
        /// Create a SetupIntent for adding a card.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Client secret.</returns>
        Task<string> CreateSetupIntentAsync(string customerId, CancellationToken token = default);

        /// <summary>
        /// A customer's cards.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Cards.</returns>
        Task<List<PaymentMethodView>> ListPaymentMethodsAsync(string customerId, CancellationToken token = default);

        /// <summary>
        /// Make a card the default for invoices.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="paymentMethodId">Card id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetDefaultPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default);

        /// <summary>
        /// Remove a card from a customer (only a card that belongs to the customer).
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="paymentMethodId">Card id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DetachPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default);

        /// <summary>
        /// Start a subscription to a price, charged to the default card.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="priceId">Price id.</param>
        /// <param name="accountId">Account id, stored as metadata.</param>
        /// <param name="idempotencyKey">Two calls with the same key make one subscription and return it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription.</returns>
        Task<ProviderSubscription> CreateSubscriptionAsync(string customerId, string priceId, string accountId, string idempotencyKey, CancellationToken token = default);

        /// <summary>
        /// Move a subscription to another price (prorated).
        /// </summary>
        /// <param name="subscriptionId">Subscription id.</param>
        /// <param name="priceId">Price id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription.</returns>
        Task<ProviderSubscription> ChangePriceAsync(string subscriptionId, string priceId, CancellationToken token = default);

        /// <summary>
        /// Set or clear cancel-at-period-end.
        /// </summary>
        /// <param name="subscriptionId">Subscription id.</param>
        /// <param name="cancel">True to cancel at period end, false to resume.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription.</returns>
        Task<ProviderSubscription> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel, CancellationToken token = default);

        /// <summary>
        /// Cancel a subscription now.
        /// </summary>
        /// <param name="subscriptionId">Subscription id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CancelNowAsync(string subscriptionId, CancellationToken token = default);

        /// <summary>
        /// Read a subscription; null when it does not exist.
        /// </summary>
        /// <param name="subscriptionId">Subscription id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Subscription or null.</returns>
        Task<ProviderSubscription?> GetSubscriptionAsync(string subscriptionId, CancellationToken token = default);

        /// <summary>
        /// A customer's invoices, newest first.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invoices.</returns>
        Task<List<ProviderInvoice>> ListInvoicesAsync(string customerId, CancellationToken token = default);

        /// <summary>
        /// Store billing details on the customer.
        /// </summary>
        /// <param name="customerId">Customer id.</param>
        /// <param name="details">Details.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateCustomerDetailsAsync(string customerId, BillingDetails details, CancellationToken token = default);

        /// <summary>
        /// Verify a webhook's signature and normalize the event.
        /// </summary>
        /// <param name="payload">Raw body.</param>
        /// <param name="signatureHeader">Signature header (Stripe-Signature).</param>
        /// <returns>Event.</returns>
        /// <exception cref="PaymentSignatureException">The signature is missing or wrong.</exception>
        PaymentEvent ParseWebhook(string payload, string? signatureHeader);
    }
}
