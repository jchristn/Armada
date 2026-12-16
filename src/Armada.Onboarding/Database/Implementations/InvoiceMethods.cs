namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Invoice mirror on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class InvoiceMethods : IInvoiceMethods
    {
        private const string _Table = "invoices";
        private const string _Columns = "id, account_id, provider_invoice_id, number, status, amount_due_cents, amount_paid_cents, currency, created_utc, period_start_utc, period_end_utc, pdf_url, hosted_url, provider_updated_utc";
        private const string _InsertSql = "INSERT INTO invoices (id, account_id, provider_invoice_id, number, status, amount_due_cents, amount_paid_cents, currency, created_utc, period_start_utc, period_end_utc, pdf_url, hosted_url, provider_updated_utc) VALUES (@id, @account_id, @provider_invoice_id, @number, @status, @amount_due_cents, @amount_paid_cents, @currency, @created_utc, @period_start_utc, @period_end_utc, @pdf_url, @hosted_url, @provider_updated_utc)";
        private const string _UpdateSql = "UPDATE invoices SET account_id = @account_id, provider_invoice_id = @provider_invoice_id, number = @number, status = @status, amount_due_cents = @amount_due_cents, amount_paid_cents = @amount_paid_cents, currency = @currency, created_utc = @created_utc, period_start_utc = @period_start_utc, period_end_utc = @period_end_utc, pdf_url = @pdf_url, hosted_url = @hosted_url, provider_updated_utc = @provider_updated_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public InvoiceMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public Task<Invoice?> ReadByProviderIdAsync(string providerInvoiceId, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE provider_invoice_id = @p", new Dictionary<string, object?> { { "p", providerInvoiceId } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<Invoice> UpsertAsync(Invoice invoice, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(invoice);
            Invoice? existing = await ReadByProviderIdAsync(invoice.ProviderInvoiceId, token).ConfigureAwait(false);
            if (existing == null)
            {
                string sql = _InsertSql + " ON CONFLICT (provider_invoice_id) DO NOTHING";
                await _Runner.ExecuteAsync(sql, Params(invoice), token).ConfigureAwait(false);
                return invoice;
            }

            invoice.Id = existing.Id;
            await _Runner.ExecuteAsync(_UpdateSql, Params(invoice), token).ConfigureAwait(false);
            return invoice;
        }

        /// <inheritdoc />
        public Task<List<Invoice>> ListByAccountAsync(string accountId, CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE account_id = @account ORDER BY created_utc DESC", new Dictionary<string, object?> { { "account", accountId } }, Map, token);
        }

        private static Invoice Map(DbDataReader r)
        {
            return new Invoice
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.Text(r, "account_id"),
                ProviderInvoiceId = Row.Text(r, "provider_invoice_id"),
                Number = Row.TextOrNull(r, "number"),
                Status = Row.Text(r, "status"),
                AmountDueCents = Row.Long(r, "amount_due_cents"),
                AmountPaidCents = Row.Long(r, "amount_paid_cents"),
                Currency = Row.Text(r, "currency"),
                CreatedUtc = Row.Time(r, "created_utc"),
                PeriodStartUtc = Row.TimeOrNull(r, "period_start_utc"),
                PeriodEndUtc = Row.TimeOrNull(r, "period_end_utc"),
                PdfUrl = Row.TextOrNull(r, "pdf_url"),
                HostedUrl = Row.TextOrNull(r, "hosted_url"),
                ProviderUpdatedUtc = Row.TimeOrNull(r, "provider_updated_utc")
            };
        }

        private static Dictionary<string, object?> Params(Invoice x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "provider_invoice_id", x.ProviderInvoiceId },
                { "number", x.Number },
                { "status", x.Status },
                { "amount_due_cents", x.AmountDueCents },
                { "amount_paid_cents", x.AmountPaidCents },
                { "currency", x.Currency },
                { "created_utc", x.CreatedUtc },
                { "period_start_utc", x.PeriodStartUtc },
                { "period_end_utc", x.PeriodEndUtc },
                { "pdf_url", x.PdfUrl },
                { "hosted_url", x.HostedUrl },
                { "provider_updated_utc", x.ProviderUpdatedUtc }
            };
        }
    }
}
