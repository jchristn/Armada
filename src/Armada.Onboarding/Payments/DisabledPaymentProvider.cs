namespace Armada.Onboarding.Payments
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Used when no payment secret key is configured: billing is off, every provider call is refused and webhooks are
    /// rejected.
    /// </summary>
    public class DisabledPaymentProvider : IPaymentProvider
    {
        private const string _Message = "Billing is not enabled on this service.";

        /// <inheritdoc />
        public bool Enabled
        {
            get { return false; }
        }

        /// <inheritdoc />
        public string? PublishableKey
        {
            get { return null; }
        }

        /// <inheritdoc />
        public Task<string> CreateCustomerAsync(string email, string name, string accountId, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task<string> CreateSetupIntentAsync(string customerId, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task<List<PaymentMethodView>> ListPaymentMethodsAsync(string customerId, CancellationToken token = default) { return Task.FromResult(new List<PaymentMethodView>()); }

        /// <inheritdoc />
        public Task SetDefaultPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task DetachPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task<ProviderSubscription> CreateSubscriptionAsync(string customerId, string priceId, string accountId, string idempotencyKey, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task<ProviderSubscription> ChangePriceAsync(string subscriptionId, string priceId, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task<ProviderSubscription> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel, CancellationToken token = default) { throw new PaymentProviderException(_Message, true); }

        /// <inheritdoc />
        public Task CancelNowAsync(string subscriptionId, CancellationToken token = default) { return Task.CompletedTask; }

        /// <inheritdoc />
        public Task<ProviderSubscription?> GetSubscriptionAsync(string subscriptionId, CancellationToken token = default) { return Task.FromResult<ProviderSubscription?>(null); }

        /// <inheritdoc />
        public Task<List<ProviderInvoice>> ListInvoicesAsync(string customerId, CancellationToken token = default) { return Task.FromResult(new List<ProviderInvoice>()); }

        /// <inheritdoc />
        public Task UpdateCustomerDetailsAsync(string customerId, BillingDetails details, CancellationToken token = default) { return Task.CompletedTask; }

        /// <inheritdoc />
        public PaymentEvent ParseWebhook(string payload, string? signatureHeader) { throw new PaymentSignatureException(_Message); }
    }
}
