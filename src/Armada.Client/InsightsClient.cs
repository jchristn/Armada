namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Insights calls (<c>/api/v1/insights</c>). Every value keeps its counts, its interval and the reason it is unavailable.
    /// </summary>
    public sealed class InsightsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal InsightsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Any view of Insights.
        /// </summary>
        /// <param name="view">View.</param>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsights")]
        public Task<InsightsReport?> GetAsync(InsightViewEnum view, InsightsQuery? query = null, CancellationToken token = default)
        {
            switch (view)
            {
                case InsightViewEnum.Attention: return GetAttentionAsync(query, token);
                case InsightViewEnum.Organization: return GetOrganizationAsync(query, token);
                case InsightViewEnum.People: return GetPeopleAsync(query, token);
                case InsightViewEnum.Feedback: return GetFeedbackAsync(query, token);
                case InsightViewEnum.Escalations: return GetEscalationsAsync(query, token);
                case InsightViewEnum.Guards: return GetGuardsAsync(query, token);
                case InsightViewEnum.Wakes: return GetWakesAsync(query, token);
                case InsightViewEnum.A2a: return GetA2aAsync(query, token);
                case InsightViewEnum.Publishing: return GetPublishingAsync(query, token);
                case InsightViewEnum.Capacity: return GetCapacityAsync(query, token);
                default: return GetCostAsync(query, token);
            }
        }

        /// <summary>
        /// GET /api/v1/insights/attention: what the work took from people.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsAttention")]
        public Task<InsightsReport?> GetAttentionAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/attention" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/organization: how the organizations do.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsOrganization")]
        public Task<InsightsReport?> GetOrganizationAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/organization" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/people: a scorecard per employee.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsPeople")]
        public Task<InsightsReport?> GetPeopleAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/people" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/feedback: findings and what became of them.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsFeedback")]
        public Task<InsightsReport?> GetFeedbackAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/feedback" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/escalations: questions that went up.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsEscalations")]
        public Task<InsightsReport?> GetEscalationsAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/escalations" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/guards: guards that stopped work.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsGuards")]
        public Task<InsightsReport?> GetGuardsAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/guards" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/wakes: wakes of standing orders.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsWakes")]
        public Task<InsightsReport?> GetWakesAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/wakes" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/a2a: tasks to and from other teams.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsA2a")]
        public Task<InsightsReport?> GetA2aAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/a2a" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/publishing: releases and what followed.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsPublishing")]
        public Task<InsightsReport?> GetPublishingAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/publishing" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/capacity: seats, allowance and waiting.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsCapacity")]
        public Task<InsightsReport?> GetCapacityAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/capacity" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/cost: tokens and their API-equivalent cost.
        /// </summary>
        /// <param name="query">Range and filters, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsCost")]
        public Task<InsightsReport?> GetCostAsync(InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/cost" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/definitions: what every value means.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The definitions.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsDefinitions")]
        public Task<List<InsightDefinition>?> GetDefinitionsAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<List<InsightDefinition>>("/api/v1/insights/definitions", null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/status: how far the rollups of the caller's tenant are behind.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getInsightsStatus")]
        public Task<InsightsRollupStatus?> GetStatusAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<InsightsRollupStatus>("/api/v1/insights/status", null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/{view}/export: every row of the tables of a view, as CSV.
        /// </summary>
        /// <param name="view">View.</param>
        /// <param name="query">Range, filters and perhaps one table, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>CSV text with a header row.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("exportInsights")]
        public Task<string?> ExportCsvAsync(InsightViewEnum view, InsightsQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<string>("/api/v1/insights/" + view.ToString().ToLowerInvariant() + "/export" + Text(query), null, token);
        }

        /// <summary>
        /// GET /api/v1/insights/{view}/export?format=json: every row of the tables of a view.
        /// </summary>
        /// <param name="view">View.</param>
        /// <param name="query">Range, filters and perhaps one table, or null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view with whole tables.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("exportInsightsJson")]
        public Task<InsightsReport?> ExportAsync(InsightViewEnum view, InsightsQuery? query = null, CancellationToken token = default)
        {
            string filters = Text(query);
            return _Transport.GetAsync<InsightsReport>("/api/v1/insights/" + view.ToString().ToLowerInvariant() + "/export" + (filters.Length == 0 ? "?" : filters + "&") + "format=json", null, token);
        }

        /// <summary>
        /// POST /api/v1/insights/rollup: count a range of days again. It takes a tenant administrator.
        /// </summary>
        /// <param name="request">The range.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was rolled up.</returns>
        /// <exception cref="ArgumentNullException">Thrown when request is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("rollUpInsights")]
        public Task<InsightsRollupResult?> RollUpAsync(InsightsRollupRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<InsightsRollupResult>("/api/v1/insights/rollup", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/insights/time-zone: set where the days of the tenant begin. It takes a tenant administrator.
        /// </summary>
        /// <param name="timeZone">IANA name, or UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state of the rollups, with the time zone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when timeZone is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setInsightsTimeZone")]
        public Task<InsightsRollupStatus?> SetTimeZoneAsync(string timeZone, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(timeZone);
            return _Transport.PutAsync<InsightsRollupStatus>("/api/v1/insights/time-zone", new InsightsTimeZoneRequest { TimeZone = timeZone }, null, token);
        }

        #endregion

        #region Private-Methods

        private static string Text(InsightsQuery? query)
        {
            if (query == null) return String.Empty;
            List<string> parts = new List<string>();
            Add(parts, "range", query.Range);
            Add(parts, "from", query.From);
            Add(parts, "to", query.To);
            Add(parts, "bucket", query.Bucket?.ToString());
            Add(parts, "executiveId", query.ExecutiveId);
            Add(parts, "subtreeId", query.SubtreeId);
            Add(parts, "employeeId", query.EmployeeId);
            Add(parts, "duty", query.Duty?.ToString());
            Add(parts, "captainId", query.CaptainId);
            Add(parts, "loginId", query.LoginId);
            Add(parts, "vesselId", query.VesselId);
            Add(parts, "table", query.Table);
            Add(parts, "viewerTimeZone", query.ViewerTimeZone);
            if (query.Limit != new InsightsQuery().Limit) Add(parts, "limit", query.Limit.ToString(CultureInfo.InvariantCulture));
            return parts.Count == 0 ? String.Empty : "?" + String.Join("&", parts);
        }

        private static void Add(List<string> parts, string name, string? value)
        {
            if (!String.IsNullOrEmpty(value)) parts.Add(name + "=" + ArmadaQueryString.Escape(value));
        }

        #endregion
    }
}
