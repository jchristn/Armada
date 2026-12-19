namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Budget API calls (<c>/api/v1/budgets</c>). No budget exists until a person sets one.
    /// </summary>
    public sealed class BudgetsClient
    {
        #region Private-Members

        private const string Root = "/api/v1/budgets";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal BudgetsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/budgets: set a budget, or change the limit of the one with the same scope, measure, login, period and
        /// action. It takes a signed-in person.
        /// </summary>
        /// <param name="request">The budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget with how much of it is used.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setBudget")]
        public Task<Budget?> SetAsync(BudgetRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Budget>(Root, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/budgets/enumerate: one page of the budgets the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateBudgets")]
        public Task<EnumerationResult<Budget>?> EnumerateAsync(BudgetEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Budget>>(Root + "/enumerate", query ?? new BudgetEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/budgets/{id}: a budget with how much of it is used.
        /// </summary>
        /// <param name="id">Budget id (bdg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getBudget")]
        public Task<Budget?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Budget>(Item(id), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/budgets/{id}: clear a budget. A freeze it placed stays. It takes a signed-in person.
        /// </summary>
        /// <param name="id">Budget id (bdg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget that was cleared; Status.FreezeId names the freeze it left.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("clearBudget")]
        public Task<Budget?> ClearAsync(string id, CancellationToken token = default)
        {
            return _Transport.DeleteAsync<Budget>(Item(id), null, token);
        }

        #endregion

        #region Private-Methods

        private static string Item(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return Root + "/" + ArmadaQueryString.Escape(id);
        }

        #endregion
    }
}
