namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// The agent audit: what employees and peers did, for whom and with what result (2.0.0).
    /// </summary>
    public sealed class AgentAuditClient
    {
        private readonly ArmadaTransport _Transport;

        internal AgentAuditClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// POST /api/v1/audit/agents/enumerate: one page of acts, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateAgentActs")]
        public Task<EnumerationResult<AgentAct>?> EnumerateAsync(AgentActQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<AgentAct>>("/api/v1/audit/agents/enumerate", query ?? new AgentActQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/audit/agents/{id}: one act.
        /// </summary>
        /// <param name="id">Act (aga_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The act.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getAgentAct")]
        public Task<AgentAct?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<AgentAct>("/api/v1/audit/agents/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// GET /api/v1/audit/agents/export: the acts the filters select, as CSV, oldest first.
        /// </summary>
        /// <param name="query">Filters. Its paging and order are not used.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>CSV text with a header row.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="query"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 when the filters select more than one
        /// export holds), timeout, or transport failure.</exception>
        [DashboardExport("exportAgentActs")]
        public Task<string?> ExportAsync(AgentActQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<string> parts = new List<string>();
            Add(parts, "employeeId", query.EmployeeId);
            Add(parts, "userId", query.UserId);
            Add(parts, "turnId", query.TurnId);
            Add(parts, "missionId", query.MissionId);
            Add(parts, "lineageId", query.LineageId);
            Add(parts, "tool", query.Tool);
            Add(parts, "decision", query.Decision?.ToString());
            Add(parts, "result", query.Result?.ToString());
            Add(parts, "includeReads", query.IncludeReads ? "true" : null);
            Add(parts, "createdAfter", query.CreatedAfter?.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            Add(parts, "createdBefore", query.CreatedBefore?.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture));
            return _Transport.GetAsync<string>("/api/v1/audit/agents/export" + (parts.Count == 0 ? String.Empty : "?" + String.Join("&", parts)), null, token);
        }

        private static void Add(List<string> parts, string name, string? value)
        {
            if (!String.IsNullOrEmpty(value)) parts.Add(name + "=" + ArmadaQueryString.Escape(value));
        }
    }
}
