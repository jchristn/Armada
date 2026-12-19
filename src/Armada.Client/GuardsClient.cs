namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Guard API calls (<c>/api/v1/guards</c>).
    /// </summary>
    public sealed class GuardsClient
    {
        private const string Root = "/api/v1/guards";
        private readonly ArmadaTransport _Transport;

        internal GuardsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// GET /api/v1/guards: every guard with the server's limits, and the limits that people set over them.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The guards.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getGuards")]
        public Task<GuardTable?> GetAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<GuardTable>(Root, null, token);
        }

        /// <summary>
        /// PUT /api/v1/guards: set a limit for the tenant or for the team of an executive.
        /// </summary>
        /// <param name="request">The limit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit as stored.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setGuardLimit")]
        public Task<GuardLimit?> SetAsync(GuardSetRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<GuardLimit>(Root, request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/guards/{setting}: remove a limit, so that the one above it applies again.
        /// </summary>
        /// <param name="setting">Name of the limit.</param>
        /// <param name="employeeId">The executive whose team it was set for, or null for the tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The limit in force now.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="setting"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("clearGuardLimit")]
        public Task<GuardLimitInForce?> ClearAsync(string setting, string? employeeId = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(setting);
            return _Transport.DeleteAsync<GuardLimitInForce>(Root + "/" + ArmadaQueryString.Escape(setting) + ArmadaQueryString.FromPairs(new List<KeyValuePair<string, string?>> { new KeyValuePair<string, string?>("employeeId", employeeId) }), null, token);
        }

        /// <summary>
        /// GET /api/v1/guards/effective: the limits that apply to an employee or a lineage, and how much of each is used.
        /// </summary>
        /// <param name="guard">One guard, or null for all.</param>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The guards in force.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEffectiveGuards")]
        public Task<GuardsInForce?> ExplainAsync(string? guard = null, string? employeeId = null, string? lineageId = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<GuardsInForce>(Root + "/effective" + ArmadaQueryString.FromPairs(new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("guard", guard),
                new KeyValuePair<string, string?>("employeeId", employeeId),
                new KeyValuePair<string, string?>("lineageId", lineageId)
            }), null, token);
        }

        /// <summary>
        /// POST /api/v1/guards/events/enumerate: one page of the guard trips the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateGuardEvents")]
        public Task<EnumerationResult<GuardEvent>?> EnumerateEventsAsync(GuardEventEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<GuardEvent>>(Root + "/events/enumerate", query ?? new GuardEventEnumerateRequest(), null, token);
        }
    }
}
