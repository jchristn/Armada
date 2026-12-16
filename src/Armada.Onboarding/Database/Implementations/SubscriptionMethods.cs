namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Subscriptions on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SubscriptionMethods : ISubscriptionMethods
    {
        private const string _Table = "subscriptions";
        private const string _Columns = "id, account_id, plan_name, provider_customer_id, provider_subscription_id, status, current_period_end_utc, cancel_at_period_end, past_due_since_utc, last_reminder_utc, provider_updated_utc, created_utc, last_update_utc";
        private const string _InsertSql = "INSERT INTO subscriptions (id, account_id, plan_name, provider_customer_id, provider_subscription_id, status, current_period_end_utc, cancel_at_period_end, past_due_since_utc, last_reminder_utc, provider_updated_utc, created_utc, last_update_utc) VALUES (@id, @account_id, @plan_name, @provider_customer_id, @provider_subscription_id, @status, @current_period_end_utc, @cancel_at_period_end, @past_due_since_utc, @last_reminder_utc, @provider_updated_utc, @created_utc, @last_update_utc)";
        private const string _UpdateSql = "UPDATE subscriptions SET account_id = @account_id, plan_name = @plan_name, provider_customer_id = @provider_customer_id, provider_subscription_id = @provider_subscription_id, status = @status, current_period_end_utc = @current_period_end_utc, cancel_at_period_end = @cancel_at_period_end, past_due_since_utc = @past_due_since_utc, last_reminder_utc = @last_reminder_utc, provider_updated_utc = @provider_updated_utc, created_utc = @created_utc, last_update_utc = @last_update_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SubscriptionMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<Subscription> CreateAsync(Subscription subscription, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(subscription);
            await _Runner.ExecuteAsync(_InsertSql, Params(subscription), token).ConfigureAwait(false);
            return subscription;
        }

        /// <inheritdoc />
        public Task<Subscription?> ReadByAccountAsync(string accountId, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE account_id = @p", new Dictionary<string, object?> { { "p", accountId } }, Map, token);
        }

        /// <inheritdoc />
        public Task<Subscription?> ReadByProviderSubscriptionAsync(string providerSubscriptionId, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE provider_subscription_id = @p", new Dictionary<string, object?> { { "p", providerSubscriptionId } }, Map, token);
        }

        /// <inheritdoc />
        public Task<Subscription?> ReadByCustomerAsync(string providerCustomerId, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE provider_customer_id = @p", new Dictionary<string, object?> { { "p", providerCustomerId } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<Subscription> UpdateAsync(Subscription subscription, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(subscription);
            await _Runner.ExecuteAsync(_UpdateSql, Params(subscription), token).ConfigureAwait(false);
            return subscription;
        }

        /// <inheritdoc />
        public Task<List<Subscription>> ListAsync(CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " ORDER BY created_utc", null, Map, token);
        }

        /// <inheritdoc />
        public async Task<BillingDetails> ReadBillingDetailsAsync(string accountId, CancellationToken token = default)
        {
            string sql = "SELECT billing_name, billing_email, billing_line1, billing_line2, billing_city, billing_state, billing_postal_code, billing_country, billing_tax_id FROM " + _Table + " WHERE account_id = @account";
            BillingDetails? details = await _Runner.QueryFirstAsync(sql, new Dictionary<string, object?> { { "account", accountId } }, r => new BillingDetails
            {
                Name = Row.TextOrNull(r, "billing_name"),
                Email = Row.TextOrNull(r, "billing_email"),
                Line1 = Row.TextOrNull(r, "billing_line1"),
                Line2 = Row.TextOrNull(r, "billing_line2"),
                City = Row.TextOrNull(r, "billing_city"),
                State = Row.TextOrNull(r, "billing_state"),
                PostalCode = Row.TextOrNull(r, "billing_postal_code"),
                Country = Row.TextOrNull(r, "billing_country"),
                TaxId = Row.TextOrNull(r, "billing_tax_id")
            }, token).ConfigureAwait(false);
            return details ?? new BillingDetails();
        }

        /// <inheritdoc />
        public Task UpdateBillingDetailsAsync(string accountId, BillingDetails details, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(details);
            Dictionary<string, object?> p = new Dictionary<string, object?>
            {
                { "account", accountId }, { "name", details.Name }, { "email", details.Email }, { "line1", details.Line1 }, { "line2", details.Line2 },
                { "city", details.City }, { "state", details.State }, { "postal", details.PostalCode }, { "country", details.Country }, { "tax", details.TaxId }
            };
            string sql = "UPDATE " + _Table + " SET billing_name = @name, billing_email = @email, billing_line1 = @line1, billing_line2 = @line2, billing_city = @city, billing_state = @state, billing_postal_code = @postal, billing_country = @country, billing_tax_id = @tax WHERE account_id = @account";
            return _Runner.ExecuteAsync(sql, p, token);
        }

        private static Subscription Map(DbDataReader r)
        {
            return new Subscription
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.Text(r, "account_id"),
                PlanName = Row.Text(r, "plan_name"),
                ProviderCustomerId = Row.TextOrNull(r, "provider_customer_id"),
                ProviderSubscriptionId = Row.TextOrNull(r, "provider_subscription_id"),
                Status = Row.Enum(r, "status", SubscriptionStatusEnum.Active),
                CurrentPeriodEndUtc = Row.TimeOrNull(r, "current_period_end_utc"),
                CancelAtPeriodEnd = Row.Bool(r, "cancel_at_period_end"),
                PastDueSinceUtc = Row.TimeOrNull(r, "past_due_since_utc"),
                LastReminderUtc = Row.TimeOrNull(r, "last_reminder_utc"),
                ProviderUpdatedUtc = Row.TimeOrNull(r, "provider_updated_utc"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastUpdateUtc = Row.Time(r, "last_update_utc")
            };
        }

        private static Dictionary<string, object?> Params(Subscription x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "plan_name", x.PlanName },
                { "provider_customer_id", x.ProviderCustomerId },
                { "provider_subscription_id", x.ProviderSubscriptionId },
                { "status", x.Status },
                { "current_period_end_utc", x.CurrentPeriodEndUtc },
                { "cancel_at_period_end", x.CancelAtPeriodEnd },
                { "past_due_since_utc", x.PastDueSinceUtc },
                { "last_reminder_utc", x.LastReminderUtc },
                { "provider_updated_utc", x.ProviderUpdatedUtc },
                { "created_utc", x.CreatedUtc },
                { "last_update_utc", x.LastUpdateUtc }
            };
        }
    }
}
