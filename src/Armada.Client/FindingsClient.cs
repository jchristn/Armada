namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Finding API calls (<c>/api/v1/findings</c>). Raising a finding is an employee's act, through its review or the MCP tool
    /// file_finding.
    /// </summary>
    public sealed class FindingsClient
    {
        #region Private-Members

        private const string Root = "/api/v1/findings";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal FindingsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/findings/enumerate: one page of the findings the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateFindings")]
        public Task<EnumerationResult<Finding>?> EnumerateAsync(FindingEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Finding>>(Root + "/enumerate", query ?? new FindingEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/findings/{id}: a finding with its history.
        /// </summary>
        /// <param name="id">Finding id (fnd_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding with its history.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getFinding")]
        public Task<FindingDetail?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<FindingDetail>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// POST /api/v1/findings/{id}/dispose: answer a finding that waits for it.
        /// </summary>
        /// <param name="id">Finding id (fnd_ prefix).</param>
        /// <param name="request">The answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("disposeFinding")]
        public Task<Finding?> DisposeAsync(string id, FindingDisposeRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Finding>(Root + "/" + ArmadaQueryString.Escape(id) + "/dispose", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/findings/{id}/verify: agree with the answer to a finding, which closes it.
        /// </summary>
        /// <param name="id">Finding id (fnd_ prefix).</param>
        /// <param name="request">What was checked, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("verifyFinding")]
        public Task<Finding?> VerifyAsync(string id, FindingVerifyRequest? request = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<Finding>(Root + "/" + ArmadaQueryString.Escape(id) + "/verify", request ?? new FindingVerifyRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/findings/{id}/reopen: object to the answer to a finding.
        /// </summary>
        /// <param name="id">Finding id (fnd_ prefix).</param>
        /// <param name="request">What is still wrong.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("reopenFinding")]
        public Task<Finding?> ReopenAsync(string id, FindingVerifyRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Finding>(Root + "/" + ArmadaQueryString.Escape(id) + "/reopen", request, null, token);
        }

        #endregion
    }
}
