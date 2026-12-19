namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Disputes over findings, by the id of the finding.
    /// </summary>
    public sealed class DisputesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/disputes";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal DisputesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Enumerate disputes, newest first.
        /// </summary>
        /// <param name="query">Paging and filters; null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        [DashboardExport("enumerateDisputes")]
        public Task<EnumerationResult<Dispute>?> EnumerateAsync(DisputeEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Dispute>>(Root + "/enumerate", query ?? new DisputeEnumerateRequest(), null, token);
        }

        /// <summary>
        /// Read one.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It, or null.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        [DashboardExport("getDispute")]
        public Task<Dispute?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<Dispute>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// Decide one.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It afterwards.</returns>
        /// <exception cref="ArgumentException">Thrown when id is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        [DashboardExport("decideDispute")]
        public Task<Dispute?> DecideAsync(string id, DisputeDecisionRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Dispute>(Root + "/" + ArmadaQueryString.Escape(id) + "/decide", request, null, token);
        }

        #endregion
    }
}
