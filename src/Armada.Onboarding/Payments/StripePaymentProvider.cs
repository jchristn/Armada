namespace Armada.Onboarding.Payments
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using BillingDetails = Armada.Onboarding.Models.BillingDetails;
    using PaymentMethodView = Armada.Onboarding.Models.PaymentMethodView;
    using Armada.Onboarding.Settings;
    using Stripe;

    /// <summary>
    /// <see cref="IPaymentProvider"/> on Stripe (Stripe.net). Thread-safe.
    /// </summary>
    public class StripePaymentProvider : IPaymentProvider
    {
        #region Public-Members

        /// <inheritdoc />
        public bool Enabled
        {
            get { return true; }
        }

        /// <inheritdoc />
        public string? PublishableKey { get; }

        #endregion

        #region Private-Members

        private readonly StripeClient _Client;
        private readonly string? _WebhookSecret;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Payment settings with a secret key.</param>
        /// <exception cref="ArgumentNullException">The settings are null.</exception>
        /// <exception cref="ArgumentException">No secret key is set.</exception>
        public StripePaymentProvider(PaymentSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(settings.SecretKey)) throw new ArgumentException("A Stripe secret key is required.", nameof(settings));
            _Client = new StripeClient(settings.SecretKey);
            PublishableKey = settings.PublishableKey;
            _WebhookSecret = settings.WebhookSecret;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<string> CreateCustomerAsync(string email, string name, string accountId, CancellationToken token = default)
        {
            CustomerCreateOptions options = new CustomerCreateOptions
            {
                Email = email,
                Name = name,
                Metadata = new Dictionary<string, string> { { "account_id", accountId } }
            };
            Customer customer = await CallAsync(() => new CustomerService(_Client).CreateAsync(options, null, token)).ConfigureAwait(false);
            return customer.Id;
        }

        /// <inheritdoc />
        public async Task<string> CreateSetupIntentAsync(string customerId, CancellationToken token = default)
        {
            SetupIntentCreateOptions options = new SetupIntentCreateOptions
            {
                Customer = customerId,
                Usage = "off_session"
            };
            SetupIntent intent = await CallAsync(() => new SetupIntentService(_Client).CreateAsync(options, null, token)).ConfigureAwait(false);
            return intent.ClientSecret;
        }

        /// <inheritdoc />
        public async Task<List<PaymentMethodView>> ListPaymentMethodsAsync(string customerId, CancellationToken token = default)
        {
            Customer customer = await CallAsync(() => new CustomerService(_Client).GetAsync(customerId, null, null, token)).ConfigureAwait(false);
            string? defaultId = customer.InvoiceSettings?.DefaultPaymentMethodId;
            PaymentMethodListOptions options = new PaymentMethodListOptions { Customer = customerId, Type = "card", Limit = 100 };
            StripeList<PaymentMethod> methods = await CallAsync(() => new PaymentMethodService(_Client).ListAsync(options, null, token)).ConfigureAwait(false);
            return methods.Data.Select(m => new PaymentMethodView
            {
                Id = m.Id,
                Brand = m.Card?.Brand,
                Last4 = m.Card?.Last4,
                ExpMonth = m.Card?.ExpMonth ?? 0,
                ExpYear = m.Card?.ExpYear ?? 0,
                IsDefault = String.Equals(m.Id, defaultId, StringComparison.Ordinal)
            }).ToList();
        }

        /// <inheritdoc />
        public async Task SetDefaultPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default)
        {
            await RequireOwnedAsync(customerId, paymentMethodId, token).ConfigureAwait(false);
            CustomerUpdateOptions options = new CustomerUpdateOptions { InvoiceSettings = new CustomerInvoiceSettingsOptions { DefaultPaymentMethod = paymentMethodId } };
            await CallAsync(() => new CustomerService(_Client).UpdateAsync(customerId, options, null, token)).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task DetachPaymentMethodAsync(string customerId, string paymentMethodId, CancellationToken token = default)
        {
            await RequireOwnedAsync(customerId, paymentMethodId, token).ConfigureAwait(false);
            await CallAsync(() => new PaymentMethodService(_Client).DetachAsync(paymentMethodId, null, null, token)).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<ProviderSubscription> CreateSubscriptionAsync(string customerId, string priceId, string accountId, string idempotencyKey, CancellationToken token = default)
        {
            SubscriptionCreateOptions options = new SubscriptionCreateOptions
            {
                Customer = customerId,
                Items = new List<SubscriptionItemOptions> { new SubscriptionItemOptions { Price = priceId } },
                Metadata = new Dictionary<string, string> { { "account_id", accountId } }
            };
            Subscription subscription = await CallAsync(() => new SubscriptionService(_Client).CreateAsync(options, new RequestOptions { IdempotencyKey = idempotencyKey }, token)).ConfigureAwait(false);
            return ToProvider(subscription);
        }

        /// <inheritdoc />
        public async Task<ProviderSubscription> ChangePriceAsync(string subscriptionId, string priceId, CancellationToken token = default)
        {
            SubscriptionService service = new SubscriptionService(_Client);
            Subscription current = await CallAsync(() => service.GetAsync(subscriptionId, null, null, token)).ConfigureAwait(false);
            string? itemId = current.Items?.Data?.FirstOrDefault()?.Id;
            SubscriptionUpdateOptions options = new SubscriptionUpdateOptions
            {
                Items = new List<SubscriptionItemOptions> { new SubscriptionItemOptions { Id = itemId, Price = priceId } },
                ProrationBehavior = "create_prorations",
                CancelAtPeriodEnd = false
            };
            Subscription updated = await CallAsync(() => service.UpdateAsync(subscriptionId, options, null, token)).ConfigureAwait(false);
            return ToProvider(updated);
        }

        /// <inheritdoc />
        public async Task<ProviderSubscription> SetCancelAtPeriodEndAsync(string subscriptionId, bool cancel, CancellationToken token = default)
        {
            SubscriptionUpdateOptions options = new SubscriptionUpdateOptions { CancelAtPeriodEnd = cancel };
            Subscription updated = await CallAsync(() => new SubscriptionService(_Client).UpdateAsync(subscriptionId, options, null, token)).ConfigureAwait(false);
            return ToProvider(updated);
        }

        /// <inheritdoc />
        public async Task CancelNowAsync(string subscriptionId, CancellationToken token = default)
        {
            try
            {
                await new SubscriptionService(_Client).CancelAsync(subscriptionId, null, null, token).ConfigureAwait(false);
            }
            catch (StripeException e) when (e.HttpStatusCode == HttpStatusCode.NotFound)
            {
            }
            catch (StripeException e)
            {
                throw new PaymentProviderException("The payment provider refused the request: " + e.Message, false, e);
            }
        }

        /// <inheritdoc />
        public async Task<ProviderSubscription?> GetSubscriptionAsync(string subscriptionId, CancellationToken token = default)
        {
            try
            {
                Subscription subscription = await new SubscriptionService(_Client).GetAsync(subscriptionId, null, null, token).ConfigureAwait(false);
                return ToProvider(subscription);
            }
            catch (StripeException e) when (e.HttpStatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            catch (StripeException e)
            {
                throw new PaymentProviderException("The payment provider refused the request: " + e.Message, false, e);
            }
        }

        /// <inheritdoc />
        public async Task<List<ProviderInvoice>> ListInvoicesAsync(string customerId, CancellationToken token = default)
        {
            InvoiceListOptions options = new InvoiceListOptions { Customer = customerId, Limit = 100 };
            StripeList<Invoice> invoices = await CallAsync(() => new InvoiceService(_Client).ListAsync(options, null, token)).ConfigureAwait(false);
            return invoices.Data.Select(ToProvider).ToList();
        }

        /// <inheritdoc />
        public async Task UpdateCustomerDetailsAsync(string customerId, BillingDetails details, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(details);
            CustomerUpdateOptions options = new CustomerUpdateOptions
            {
                Name = details.Name,
                Email = details.Email,
                Address = new AddressOptions
                {
                    Line1 = details.Line1,
                    Line2 = details.Line2,
                    City = details.City,
                    State = details.State,
                    PostalCode = details.PostalCode,
                    Country = details.Country
                },
                Metadata = new Dictionary<string, string> { { "tax_id", details.TaxId ?? "" } }
            };
            await CallAsync(() => new CustomerService(_Client).UpdateAsync(customerId, options, null, token)).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public PaymentEvent ParseWebhook(string payload, string? signatureHeader)
        {
            if (String.IsNullOrWhiteSpace(_WebhookSecret)) throw new PaymentSignatureException("No webhook secret is configured.");
            if (String.IsNullOrWhiteSpace(signatureHeader)) throw new PaymentSignatureException("The Stripe-Signature header is missing.");
            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(payload, signatureHeader, _WebhookSecret, 300, false);
            }
            catch (StripeException e)
            {
                throw new PaymentSignatureException("The webhook signature is not valid.", e);
            }

            PaymentEvent result = new PaymentEvent
            {
                Id = stripeEvent.Id,
                Type = stripeEvent.Type,
                CreatedUtc = DateTime.SpecifyKind(stripeEvent.Created, DateTimeKind.Utc)
            };
            if (stripeEvent.Data?.Object is Subscription subscription)
            {
                result.Subscription = ToProvider(subscription);
                result.Kind = stripeEvent.Type == "customer.subscription.deleted" ? PaymentEventKindEnum.SubscriptionDeleted : PaymentEventKindEnum.SubscriptionUpdated;
            }
            else if (stripeEvent.Data?.Object is Invoice invoice)
            {
                result.Invoice = ToProvider(invoice);
                result.Kind = PaymentEventKindEnum.InvoiceUpdated;
            }

            return result;
        }

        /// <summary>
        /// Map a Stripe subscription status to the onboarding status.
        /// </summary>
        /// <param name="status">Stripe status.</param>
        /// <returns>Status.</returns>
        public static SubscriptionStatusEnum MapStatus(string? status)
        {
            switch (status)
            {
                case "active": return SubscriptionStatusEnum.Active;
                case "trialing": return SubscriptionStatusEnum.Trialing;
                case "past_due": return SubscriptionStatusEnum.PastDue;
                case "incomplete": return SubscriptionStatusEnum.PastDue;
                case "unpaid": return SubscriptionStatusEnum.Unpaid;
                case "paused": return SubscriptionStatusEnum.Unpaid;
                case "canceled": return SubscriptionStatusEnum.Canceled;
                case "incomplete_expired": return SubscriptionStatusEnum.Canceled;
                default: return SubscriptionStatusEnum.PastDue;
            }
        }

        #endregion

        #region Private-Methods

        private async Task RequireOwnedAsync(string customerId, string paymentMethodId, CancellationToken token)
        {
            PaymentMethod method = await CallAsync(() => new PaymentMethodService(_Client).GetAsync(paymentMethodId, null, null, token)).ConfigureAwait(false);
            if (!String.Equals(method.CustomerId, customerId, StringComparison.Ordinal)) throw new PaymentProviderException("That card does not belong to this account.", true);
        }

        private static async Task<T> CallAsync<T>(Func<Task<T>> call)
        {
            try
            {
                return await call().ConfigureAwait(false);
            }
            catch (StripeException e)
            {
                bool userFacing = e.StripeError?.Type == "card_error" || e.StripeError?.Type == "invalid_request_error";
                throw new PaymentProviderException(userFacing ? e.Message : "The payment provider refused the request.", userFacing, e);
            }
        }

        private static ProviderSubscription ToProvider(Subscription subscription)
        {
            SubscriptionItem? item = subscription.Items?.Data?.FirstOrDefault();
            string? accountId = null;
            if (subscription.Metadata != null && subscription.Metadata.TryGetValue("account_id", out string? value)) accountId = value;
            return new ProviderSubscription
            {
                Id = subscription.Id,
                CustomerId = subscription.CustomerId,
                PriceId = item?.Price?.Id,
                Status = MapStatus(subscription.Status),
                CurrentPeriodEndUtc = item != null ? DateTime.SpecifyKind(item.CurrentPeriodEnd, DateTimeKind.Utc) : null,
                CancelAtPeriodEnd = subscription.CancelAtPeriodEnd,
                AccountId = accountId
            };
        }

        private static ProviderInvoice ToProvider(Invoice invoice)
        {
            return new ProviderInvoice
            {
                Id = invoice.Id,
                CustomerId = invoice.CustomerId,
                SubscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId,
                Number = invoice.Number,
                Status = invoice.Status ?? "",
                AmountDueCents = invoice.AmountDue,
                AmountPaidCents = invoice.AmountPaid,
                Currency = invoice.Currency ?? "usd",
                CreatedUtc = DateTime.SpecifyKind(invoice.Created, DateTimeKind.Utc),
                PeriodStartUtc = DateTime.SpecifyKind(invoice.PeriodStart, DateTimeKind.Utc),
                PeriodEndUtc = DateTime.SpecifyKind(invoice.PeriodEnd, DateTimeKind.Utc),
                PdfUrl = invoice.InvoicePdf,
                HostedUrl = invoice.HostedInvoiceUrl
            };
        }

        #endregion
    }
}
