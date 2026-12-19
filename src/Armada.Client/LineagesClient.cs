namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Lineage API calls (<c>/api/v1/lineages</c>).
    /// </summary>
    public sealed class LineagesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/lineages";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal LineagesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/lineages/enumerate: one page of the lineages the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateLineages")]
        public Task<EnumerationResult<Lineage>?> EnumerateAsync(LineageEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Lineage>>(Root + "/enumerate", query ?? new LineageEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/lineages/{id}: a lineage with its work, the totals of its root and the freeze that holds it.
        /// </summary>
        /// <param name="id">Lineage id (lin_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getLineage")]
        public Task<LineageDetail?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<LineageDetail>(Item(id), null, token);
        }

        /// <summary>
        /// GET /api/v1/lineages/{id}/retrospective: what a lineage took, stored when it closed or counted now while it is open.
        /// </summary>
        /// <param name="id">Lineage id (lin_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getLineageRetrospective")]
        public Task<LineageRetrospective?> GetRetrospectiveAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<LineageRetrospective>(Item(id) + "/retrospective", null, token);
        }

        /// <summary>
        /// GET /api/v1/lineages/{id}/summary: one lineage in numbers, stored when it closed or counted now while it is open.
        /// </summary>
        /// <param name="id">Lineage id (lin_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getLineageSummary")]
        public Task<LineageSummary?> GetSummaryAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<LineageSummary>(Item(id) + "/summary", null, token);
        }

        /// <summary>
        /// GET /api/v1/lineages/{id}/timeline: one page of what happened in a lineage, oldest first.
        /// </summary>
        /// <param name="id">Lineage id (lin_ prefix).</param>
        /// <param name="query">Paging, or null for the first 100.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateLineageTimeline")]
        public Task<EnumerationResult<LineageTimelineEntry>?> EnumerateTimelineAsync(string id, ArmadaPageQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<LineageTimelineEntry>>(Item(id) + "/timeline" + ArmadaQueryString.FromPage(query), null, token);
        }

        /// <summary>
        /// POST /api/v1/lineages/{id}/close: close a lineage whose work is finished.
        /// </summary>
        /// <param name="id">Lineage id (lin_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The closed lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("closeLineage")]
        public Task<Lineage?> CloseAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<Lineage>(Item(id) + "/close", null, null, token);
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
