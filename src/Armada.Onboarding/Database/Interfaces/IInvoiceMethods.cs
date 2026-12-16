namespace Armada.Onboarding.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Invoice mirror.
    /// </summary>
    public interface IInvoiceMethods
    {
        /// <summary>
        /// Read by provider id.
        /// </summary>
        /// <param name="providerInvoiceId">Provider invoice id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invoice or null.</returns>
        Task<Invoice?> ReadByProviderIdAsync(string providerInvoiceId, CancellationToken token = default);

        /// <summary>
        /// Insert or update by provider id.
        /// </summary>
        /// <param name="invoice">Invoice.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The invoice.</returns>
        Task<Invoice> UpsertAsync(Invoice invoice, CancellationToken token = default);

        /// <summary>
        /// An account's invoices, newest first.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invoices.</returns>
        Task<List<Invoice>> ListByAccountAsync(string accountId, CancellationToken token = default);
    }
}
