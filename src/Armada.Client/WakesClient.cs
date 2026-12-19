namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Wake API calls (<c>/api/v1/wakes</c>): one row per standing order and due instant, and its outcome.
    /// </summary>
    public sealed class WakesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/wakes";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal WakesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/wakes/enumerate: one page of the wakes the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateWakes")]
        public Task<EnumerationResult<Wake>?> EnumerateAsync(WakeEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Wake>>(Root + "/enumerate", query ?? new WakeEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/wakes/{id}: a wake.
        /// </summary>
        /// <param name="id">Wake id (wak_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getWake")]
        public Task<Wake?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<Wake>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        #endregion
    }
}
