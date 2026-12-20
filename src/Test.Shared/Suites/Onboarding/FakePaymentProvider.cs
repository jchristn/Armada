namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Payments;
    using Armada.Onboarding.Settings;

    /// <summary>
    /// An in-memory payment provider. Webhooks are parsed by the real <see cref="StripePaymentProvider"/> so the
    /// signature check is the production one; <see cref="Sign"/> builds a valid <c>Stripe-Signature</c> header.
    /// </summary>
    public sealed class FakePaymentProvider : IPaymentProvider
    {
        #region Public-Members

        /// <summary>
        /// Whether cancelling a subscription is refused.
        /// </summary>
        public bool FailCancel { get; set; } = false;

        /// <summary>
        /// When true, creating a subscription is refused because of the card.
        /// </summary>
        public bool DeclineCreate { get; set; } = false;

        /// <summary>
        /// Webhook signing secret.
        /// </summary>
        public const string WebhookSecret = "whsec_test_onboarding";

        /// <inheritdoc />
        public bool Enabled { get; } = true;

        /// <inheritdoc />
        public string? PublishableKey { get; } = "pk_test_onboarding";

        /// <summary>
        /// Cards by customer.
        /// </summary>
        public Dictionary<string, List<PaymentMethodView>> Cards { get; } = new Dictionary<string, List<PaymentMethodView>>(StringComparer.Ordinal);

        /// <summary>
        /// Subscriptions by id.
        /// </summary>
        public Dictionary<string, ProviderSubscription> Subscriptions { get; } = new Dictionary<string, ProviderSubscription>(StringComparer.Ordinal);

        /// <summary>
        /// Subscriptions canceled immediately.
        /// </summary>
        public List<string> CanceledNow { get; } = new List<string>();

        /// <summary>
        /// Runs before a cancellation returns, as a webhook of the real provider may, or null.
        /// </summary>
        public Func<string, Task>? Canceling { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly StripePaymentProvider _Parser;
        private readonly object _Lock = new object();
        private int _Sequence = 0;
        private readonly HashSet<string> _Refused = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, ProviderSubscription> _Keys = new Dictionary<string, ProviderSubscription>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public FakePaymentProvider()
        {
            _Parser = new StripePaymentProvider(new PaymentSettings { SecretKey = "sk_test_onboarding_fake", WebhookSecret = WebhookSecret });
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build a Stripe-Signature header for a payload.
        /// </summary>
        /// <param name="payload">Body.</param>
        /// <param name="secret">Secret.</param>
        /// <returns>Header value.</returns>
        public static string Sign(string payload, string secret = WebhookSecret)
        {
            string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(timestamp + "." + payload));
                return "t=" + timestamp + ",v1=" + Convert.ToHexString(hash).ToLowerInvariant();
            }
        }

        /// <summary>
        /// A customer.subscription.* event body.
        /// </summary>
        /// <param name="eventId">Event id.</param>
        /// <param name="type">Event type.</param>
        /// <param name="created">Event time.</param>
        /// <param name="subscriptionId">Subscription id.</param>
        /// <param name="customerId">Customer id.</param>
        /// <param name="status">Stripe status (active, past_due, unpaid, canceled).</param>
        /// <param name="priceId">Price id.</param>
        /// <returns>JSON.</returns>
        public static string SubscriptionEvent(string eventId, string type, DateTime created, string subscriptionId, string customerId, string status, string priceId)
        {
            long createdUnix = new DateTimeOffset(created).ToUnixTimeSeconds();
            long periodEnd = createdUnix + 30 * 86400;
            return "{\"id\":\"" + eventId + "\",\"object\":\"event\",\"api_version\":\"2025-01-27.acacia\",\"created\":" + createdUnix +
                ",\"type\":\"" + type + "\",\"livemode\":false,\"pending_webhooks\":1,\"data\":{\"object\":{\"id\":\"" + subscriptionId +
                "\",\"object\":\"subscription\",\"customer\":\"" + customerId + "\",\"status\":\"" + status +
                "\",\"cancel_at_period_end\":false,\"metadata\":{},\"items\":{\"object\":\"list\",\"data\":[{\"id\":\"si_1\",\"object\":\"subscription_item\",\"current_period_end\":" + periodEnd +
                ",\"price\":{\"id\":\"" + priceId + "\",\"object\":\"price\"}}]}}}}";
        }

        /// <summary>
        /// Give a customer a card.
        /// </summary>
        /// <param name="customerId">Customer.</param>
        public void AddCard(string customerId)
        {
            lock (_Lock)
            {
                if (!Cards.ContainsKey(customerId)) Cards[customerId] = new List<PaymentMethodView>();
                Cards[customerId].Add(new PaymentMethodView { Id = "pm_" + Next(), Brand = "visa", Last4 = "4242", ExpMonth = 12, ExpYear = 2030, IsDefault = true });
            }
        }

        /// <inheritdoc />
        public Task<string> CreateCustomerAsync(string email, string name, string accountId, CancellationToken token = default)
        {
            lock (_Lock) return Task.FromResult("cus_" + Next());
        }

        /// <inheritdoc />
        public Task<string> CreateSetupIntentAsync(string customerId, CancellationToken token = default)
        {
            return Task.FromResult("seti_secret_" + customerId);
        }

        /// <inheritdoc />
        public Task<List<PaymentMethodView>> ListPaymentMethodsAsync(string customerId, CancellationToken token = default)
        {
            lock (_Lock) return Task.FromResult(Cards.TryGetValue(customerId, out List<PaymentMethodView>? cards) ? new List<PaymentMethodView>(cards) : new List<PaymentMethodView>());
        }

        /// <inheritdoc />
        public Task SetDefaultPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task DetachPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default)
        {
            lock (_Lock)
            {
                if (Cards.TryGetValue(customerId, out List<PaymentMethodView>? cards)) cards.RemoveAll(c => c.Id == paymentMethodId);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<ProviderSubscription> CreateSubscriptionAsync(string customerId, string priceId, string accountId, string idempotencyKey, CancellationToken token = default)
        {
            lock (_Lock)
            {
                if (_Keys.TryGetValue(idempotencyKey, out ProviderSubscription? made)) return Task.FromResult(made);
                // As the real provider does, the answer to a key is kept, a refusal included.
                if (DeclineCreate) _Refused.Add(idempotencyKey);
                if (_Refused.Contains(idempotencyKey)) throw new PaymentProviderException("Your card was declined.", true);
                ProviderSubscription subscription = new ProviderSubscription { Id = "sub_" + Next(), CustomerId = customerId, PriceId = priceId, Status = SubscriptionStatusEnum.Active, AccountId = accountId, CurrentPeriodEndUtc = DateTime.UtcNow.AddDays(30) };
                Subscriptions[subscription.Id] = subscription;
                _Keys[idempotencyKey] = subscription;
                return Task.FromResult(subscription);
            }
        }

        /// <inheritdoc />
        public Task<ProviderSubscription> ChangePriceAsync(string subscriptionId, string priceId, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Subscriptions[subscriptionId].PriceId = priceId;
                return Task.FromResult(Subscriptions[subscriptionId]);
            }
        }

        /// <inheritdoc />
        public Task<ProviderSubscription> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel, CancellationToken token = default)
        {
            lock (_Lock)
            {
                Subscriptions[subscriptionId].CancelAtPeriodEnd = cancel;
                return Task.FromResult(Subscriptions[subscriptionId]);
            }
        }

        /// <inheritdoc />
        public async Task CancelNowAsync(string subscriptionId, CancellationToken token = default)
        {
            if (FailCancel) throw new PaymentProviderException("The payment provider refused the request.");
            lock (_Lock)
            {
                CanceledNow.Add(subscriptionId);
                if (Subscriptions.TryGetValue(subscriptionId, out ProviderSubscription? found)) found.Status = SubscriptionStatusEnum.Canceled;
            }

            if (Canceling != null) await Canceling(subscriptionId).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<ProviderSubscription?> GetSubscriptionAsync(string subscriptionId, CancellationToken token = default)
        {
            lock (_Lock) return Task.FromResult(Subscriptions.TryGetValue(subscriptionId, out ProviderSubscription? found) ? found : null);
        }

        /// <inheritdoc />
        public Task<List<ProviderInvoice>> ListInvoicesAsync(string customerId, CancellationToken token = default)
        {
            return Task.FromResult(new List<ProviderInvoice>());
        }

        /// <inheritdoc />
        public Task UpdateCustomerDetailsAsync(string customerId, BillingDetails details, CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public PaymentEvent ParseWebhook(string payload, string? signatureHeader)
        {
            return _Parser.ParseWebhook(payload, signatureHeader);
        }

        #endregion

        #region Private-Methods

        private string Next()
        {
            _Sequence++;
            return _Sequence.ToString("D6");
        }

        #endregion
    }
}
