namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Reports and briefs (AG-5.10): what employees filed, and the briefs a root executive writes its owner.
    /// </summary>
    public sealed class ReportsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ReportsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/reports/enumerate: one page of the reports the caller may read, newest first.
        /// </summary>
        /// <param name="query">Paging and filters (employee, below an employee, kind, health, audience), or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateReports")]
        public Task<EnumerationResult<Report>?> EnumerateAsync(ReportEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Report>>("/api/v1/reports/enumerate", query ?? new ReportEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/reports/{id}: one report or brief.
        /// </summary>
        /// <param name="id">Report id (rpt_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getReport")]
        public Task<Report?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Report>($"/api/v1/reports/{ArmadaQueryString.Escape(id)}", null, token);
        }

        #endregion
    }
}
