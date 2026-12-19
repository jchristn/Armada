namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Standing order API calls (<c>/api/v1/standing-orders</c>): what an employee looks after, when it wakes, and the
    /// revisions of each change.
    /// </summary>
    public sealed class StandingOrdersClient
    {
        #region Private-Members

        private const string Root = "/api/v1/standing-orders";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal StandingOrdersClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/standing-orders: set a standing order on an employee.
        /// </summary>
        /// <param name="request">The order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createStandingOrder")]
        public Task<StandingOrder?> CreateAsync(StandingOrderRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<StandingOrder>(Root, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-orders/enumerate: one page of the standing orders the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateStandingOrders")]
        public Task<EnumerationResult<StandingOrder>?> EnumerateAsync(StandingOrderEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<StandingOrder>>(Root + "/enumerate", query ?? new StandingOrderEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/standing-orders/{id}: an order with its bounds, the wake that runs and its latest wakes.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getStandingOrder")]
        public Task<StandingOrderDetail?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<StandingOrderDetail>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// PUT /api/v1/standing-orders/{id}: change the fields given.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="request">The fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateStandingOrder")]
        public Task<StandingOrder?> UpdateAsync(string id, StandingOrderRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<StandingOrder>(Root + "/" + ArmadaQueryString.Escape(id), request, null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-orders/{id}/pause: stop the order coming due.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("pauseStandingOrder")]
        public Task<StandingOrder?> PauseAsync(string id, string? reason = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<StandingOrder>(Root + "/" + ArmadaQueryString.Escape(id) + "/pause", new StandingOrderActRequest { Reason = reason }, null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-orders/{id}/resume: resume a paused order or activate a draft.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("resumeStandingOrder")]
        public Task<StandingOrder?> ResumeAsync(string id, string? reason = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<StandingOrder>(Root + "/" + ArmadaQueryString.Escape(id) + "/resume", new StandingOrderActRequest { Reason = reason }, null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-orders/{id}/wake: wake the order now, as a manual wake.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="note">A note the wake turn reads, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("wakeStandingOrder")]
        public Task<Wake?> WakeAsync(string id, string? note = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<Wake>(Root + "/" + ArmadaQueryString.Escape(id) + "/wake", new StandingOrderActRequest { Reason = note }, null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-orders/{id}/revisions/enumerate: the changes of an order, oldest first.
        /// </summary>
        /// <param name="id">Order id (sor_ prefix).</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateStandingOrderRevisions")]
        public Task<EnumerationResult<StandingOrderRevision>?> EnumerateRevisionsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<EnumerationResult<StandingOrderRevision>>(Root + "/" + ArmadaQueryString.Escape(id) + "/revisions/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        #endregion
    }
}
