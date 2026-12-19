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

        /// <summary>
        /// GET /api/v1/employees/{id}/next-wake: when an employee wakes by itself next and why, or that nothing wakes it.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The next wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getNextWake")]
        public Task<NextWake?> GetNextAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<NextWake>("/api/v1/employees/" + ArmadaQueryString.Escape(employeeId) + "/next-wake", null, token);
        }

        /// <summary>
        /// POST /api/v1/wakes: ask for a one-time wake of an employee.
        /// </summary>
        /// <param name="request">The employee, the time or the delay, and what to look at.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake, in the state Waiting.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("scheduleWake")]
        public Task<Wake?> ScheduleAsync(ScheduleWakeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Wake>(Root, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/wakes/{id}/cancel: cancel a one-time wake that still waits.
        /// </summary>
        /// <param name="id">Wake id (wak_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("cancelWake")]
        public Task<Wake?> CancelAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<Wake>(Root + "/" + ArmadaQueryString.Escape(id) + "/cancel", null, null, token);
        }

        #endregion
    }
}
