namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Consult API calls (<c>/api/v1/consults</c>): the questions employees asked each other. Asking is an employee's act, through the MCP tool
    /// consult_employee.
    /// </summary>
    public sealed class ConsultsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ConsultsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/consults/enumerate: one page of the consults the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateConsults")]
        public Task<EnumerationResult<Consult>?> EnumerateAsync(ConsultEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Consult>>("/api/v1/consults/enumerate", query ?? new ConsultEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/consults/{id}: a consult with its answer.
        /// </summary>
        /// <param name="id">Consult id (cns_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consult.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getConsult")]
        public Task<Consult?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<Consult>("/api/v1/consults/" + ArmadaQueryString.Escape(id), null, token);
        }

        #endregion
    }
}
